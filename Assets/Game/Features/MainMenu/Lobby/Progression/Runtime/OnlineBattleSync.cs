using System;
using System.Collections;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using GundamGame.CombatDemo;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GundamLobby
{
    /// <summary>
    /// Real-time Cloud Battle Synchronization over WebSocket + REST:
    /// - PVP ARENA (1v1, 2 players): Both real player 3D Gundams stand face-to-face and clash in real time
    ///   (every skill hit triggers 3D lunge + glowing laser beam + live HP/Armor deduction on the rival's screen).
    /// - CHALLENGE CO-OP (up to 4 players): Teammates' real 3D Gundams fight beside you against a shared-HP Planet Boss.
    /// </summary>
    public sealed class OnlineBattleSync : MonoBehaviour
    {
        [Serializable]
        class EnemyStateDto
        {
            public int index;
            public string name;
            public int hp;
            public int maxHp;
            public float armor;
            public float maxArmor;
        }

        [Serializable]
        class PlayerStateDto
        {
            public string playerId;
            public string commanderName;
            public string unitId;
            public int hp;
            public int maxHp;
            public float armor;
            public float maxArmor;
            public int totalDamage;
            public bool alive;
        }

        [Serializable]
        class ActionMetaDto
        {
            public int actionSeq;
            public string actorId;
            public string actorName;
            public string actorUnitId;
            public int skillSlot;
            public string skillName;
            public int targetIndex;
            public string targetPlayerId;
        }

        [Serializable]
        class BattleStateDto
        {
            public string code;
            public string mode;
            public string winner;
            public int seq;
            public string activeTurnPlayerId;
            public int turnNumber;
            public bool aborted;
            public string abortedBy;
            public EnemyStateDto[] enemies;
            public PlayerStateDto[] players;
            public string[] feed;
            public ActionMetaDto lastAction;
        }

        [Serializable]
        class HitMetaDto
        {
            public string actorId;
            public string actorName;
            public string actorUnitId;
            public int targetIndex;
            public string targetPlayerId;
            public int damage;
            public float armorDamage;
            public bool armorBroken;
            public string skillName;
            public int skillSlot;
        }

        [Serializable]
        class BattleSyncEnvelope
        {
            public BattleStateDto battle;
            public HitMetaDto hit;
            public ActionMetaDto action;
        }

        public static bool IsPvpTurnLocked { get; private set; }
        public static bool PvpReactionActive { get; private set; }
        public static bool PvpCanDefend { get; private set; }
        public static float PvpReactionDuration => 1.15f;
        public static float PvpReactionRemaining { get; private set; }
        public static float PvpDodgeWindow => 0.36f;
        public static float PvpParryWindow => 0.36f;
        public static string PvpIncomingMove { get; private set; } = "";
        public static DemoFighter PvpIncomingAttacker { get; private set; }
        public static event Action<BattleReactionResult> PvpReactionResolved;

        static OnlineBattleSync activeInstance;
        static readonly HttpClient abortHttpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(4) };

        public static void NotifyLocalLeaveBattle(bool waitBriefly = false)
        {
            if (!activeInstance || string.IsNullOrEmpty(activeInstance.roomCode)) return;
            if (activeInstance.localLeaving || activeInstance.remoteAbortExitTriggered) return;
            activeInstance.localLeaving = true;
            string url = CloudSyncClient.BaseUrl + "/api/rooms/" + Uri.EscapeDataString(activeInstance.roomCode) + "/battle/abort";
            string payload = $"{{\"playerId\":\"{EscapeJson(CloudSyncClient.PlayerId)}\",\"commanderName\":\"{EscapeJson(PlayerProgress.CommanderName)}\"}}";
            var task = Task.Run(async () =>
            {
                try
                {
                    using var content = new StringContent(payload, Encoding.UTF8, "application/json");
                    await abortHttpClient.PostAsync(url, content);
                }
                catch { }
            });
            if (waitBriefly)
            {
                try { task.Wait(1200); } catch { }
            }
        }

        public static void TriggerPvpDefend(bool parry)
        {
            if (activeInstance) activeInstance.HandlePvpDefend(parry);
        }

        public static void NotifyLocalActionStarted(int skillSlot = 0, string skillName = "")
        {
            if (!activeInstance) return;
            activeInstance.lastCastSkillSlot = skillSlot;
            if (!string.IsNullOrEmpty(skillName))
                activeInstance.lastCastSkillName = skillName;
            activeInstance.StartCoroutine(activeInstance.SendActionRoutine(skillSlot, activeInstance.lastCastSkillName));

            if (!activeInstance.isTurnSynced || activeInstance.localActionInProgress) return;
            activeInstance.localActionInProgress = true;
            activeInstance.sawActionBusy = !activeInstance.package || !activeInstance.package.PlayerReady;
            activeInstance.awaitingTurnFlip = true;
            activeInstance.awaitingTurnFlipSince = Time.unscaledTime;
            IsPvpTurnLocked = true;
            if (!activeInstance.isPvp && activeInstance.package)
                activeInstance.package.SetEnemiesFrozenForTest(false);
            activeInstance.UpdateTurnBanner(null);
        }

        string roomCode;
        bool isPvp;
        bool isTurnSynced;
        CharacterBattlePackage package;
        DemoFighter playerFighter;
        DemoFighter[] opponents;
        Dictionary<string, DemoFighter> allyActors = new Dictionary<string, DemoFighter>();
        readonly string[] pvpTargetPlayerIds = new string[4];
        float[] prevOpponentArmor;
        int lastAppliedSeq;
        int lastPlayedActionSeq;
        int lastCastSkillSlot = -1;
        string lastCastSkillName = "";
        bool initialized;
        bool localLeaving;
        bool remoteAbortExitTriggered;
        float nextPollAt;

        // PvP turn-based state
        string activeTurnPlayerId = "";
        int currentTurnNumber = 1;
        bool wasPlayerReady;
        bool localActionInProgress;
        bool sawActionBusy;
        bool awaitingTurnFlip;
        bool endTurnInFlight;
        float awaitingTurnFlipSince;

        // Real-time PvP Dodge / Parry reaction state (same Campaign Tactical Reaction HUD!)
        bool pvpReactionRunning;
        bool pvpDefenseConsumed;
        float pvpDefenseMultiplier = 1f;
        BattleReactionResult pvpDefenseOutcome = BattleReactionResult.Hit;
        int pvpPendingRawDmg;
        float pvpPendingRawArmor;
        bool pvpPendingArmorBroken;
        string pvpPendingActorName = "";
        string pvpPendingSkillName = "";
        float pvpPostDefendGraceUntil;

        // Live Online Squad / PvP HUD + Turn banner + real-time clash banner
        LobbyShape turnBannerShape;
        TMP_Text hudHeader, hudFeed, clashBannerText, turnBannerText;
        CanvasGroup clashBannerGroup;
        float clashBannerUntil;
        readonly GameObject[] rowObjs = new GameObject[4];
        readonly TMP_Text[] rowNames = new TMP_Text[4];
        readonly TMP_Text[] rowStats = new TMP_Text[4];
        readonly RectTransform[] rowHpFills = new RectTransform[4];

        public void Bind(string code, CharacterBattlePackage battlePackage, TMP_FontAsset font, Dictionary<string, DemoFighter> allies = null)
        {
            activeInstance = this;
            roomCode = (code ?? "").Trim().ToUpperInvariant();
            package = battlePackage;
            if (allies != null) allyActors = allies;
            if (string.IsNullOrEmpty(roomCode) || !package || !package.player)
            {
                IsPvpTurnLocked = false;
                enabled = false;
                return;
            }

            var launched = OnlineSquadPanel.LastLaunchedRoom;
            isPvp = SortieSession.IsPvP || (launched != null && string.Equals(launched.mode, "PVP ARENA", StringComparison.OrdinalIgnoreCase));
            int memberCount = launched != null && launched.members != null ? launched.members.Length : SortieSession.OnlineSquadCount;
            isTurnSynced = isPvp || memberCount > 1;
            playerFighter = package.player;
            opponents = package.Opponents ?? Array.Empty<DemoFighter>();
            prevOpponentArmor = new float[opponents.Length];

            BindPvpRivalTarget();

            if (isTurnSynced)
            {
                string myId = CloudSyncClient.PlayerId;
                activeTurnPlayerId = launched != null && launched.members != null && launched.members.Length > 0
                    ? launched.members[0].playerId
                    : myId;
                currentTurnNumber = 1;
                IsPvpTurnLocked = !string.IsNullOrEmpty(activeTurnPlayerId) && activeTurnPlayerId != myId;
                if (!isPvp && package)
                    package.SetEnemiesFrozenForTest(true);
            }
            else
            {
                IsPvpTurnLocked = false;
            }
            wasPlayerReady = package.PlayerReady;

            for (int i = 0; i < opponents.Length; i++)
            {
                var opp = opponents[i];
                if (!opp) continue;
                prevOpponentArmor[i] = opp.Armor;
                int capturedIdx = i;
                opp.ImpactReceived += (fighter, dmg, broken) => OnOpponentImpact(capturedIdx, fighter, dmg, broken);
            }
            playerFighter.ImpactReceived += OnPlayerImpact;

            BuildOnlineHud(font);
            UpdateTurnBanner(null);
            CloudSyncClient.RoomEventReceived += OnWsEvent;
            StartCoroutine(InitBattleOnServerRoutine());
        }

        void OnApplicationQuit()
        {
            NotifyLocalLeaveBattle(waitBriefly: true);
        }

        void OnDestroy()
        {
            if (activeInstance == this) activeInstance = null;
            IsPvpTurnLocked = false;
            PvpReactionActive = false;
            PvpCanDefend = false;
            PvpReactionRemaining = 0f;
            PvpIncomingMove = "";
            PvpIncomingAttacker = null;
            CloudSyncClient.RoomEventReceived -= OnWsEvent;
        }

        void BindPvpRivalTarget()
        {
            if (!isPvp) return;
            var launched = OnlineSquadPanel.LastLaunchedRoom;
            if (launched == null || launched.members == null || launched.members.Length <= 1) return;

            string myId = CloudSyncClient.PlayerId;
            int slot = 0;
            foreach (var m in launched.members)
            {
                if (m == null || m.playerId == myId) continue;
                if (slot < pvpTargetPlayerIds.Length)
                {
                    pvpTargetPlayerIds[slot] = m.playerId;
                    if (slot < opponents.Length && opponents[slot])
                        opponents[slot].displayName = $"[PVP] {m.commanderName}";
                    slot++;
                }
            }
        }

        void OnOpponentImpact(int index, DemoFighter fighter, int damage, bool armorBroken)
        {
            if (!fighter || fighter.IsApplyingRemoteSync) return;
            float armorDelta = Mathf.Max(0f, prevOpponentArmor[index] - fighter.Armor);
            prevOpponentArmor[index] = fighter.Armor;
            if (damage <= 0 && armorDelta <= 0.1f && !armorBroken) return;

            string targetPid = isPvp && index < pvpTargetPlayerIds.Length ? (pvpTargetPlayerIds[index] ?? "") : "";
            string skillTag = !string.IsNullOrEmpty(lastCastSkillName)
                ? lastCastSkillName
                : (armorBroken ? "ARMOR BREAK STRIKE" : (damage >= 260 ? "FULL BURST" : "BEAM STRIKE"));
            StartCoroutine(SendHitRoutine(index, targetPid, damage, armorDelta, armorBroken, skillTag, lastCastSkillSlot));
        }

        void OnPlayerImpact(DemoFighter fighter, int damage, bool armorBroken)
        {
            if (!fighter || fighter.IsApplyingRemoteSync) return;
            StartCoroutine(SendSelfSyncRoutine());
        }

        void Update()
        {
            if (clashBannerGroup)
            {
                float goal = Time.unscaledTime < clashBannerUntil ? 1f : 0f;
                clashBannerGroup.alpha = Mathf.MoveTowards(clashBannerGroup.alpha, goal, Time.unscaledDeltaTime * 6f);
            }

            if (isTurnSynced && package)
            {
                bool readyNow = package.PlayerReady;
                if (!localActionInProgress && wasPlayerReady && !readyNow && !IsPvpTurnLocked)
                {
                    // Local player just started casting a skill (attack or buff): lock extra actions until turn passes
                    localActionInProgress = true;
                    sawActionBusy = true;
                    awaitingTurnFlip = true;
                    awaitingTurnFlipSince = Time.unscaledTime;
                    IsPvpTurnLocked = true;
                    if (!isPvp) package.SetEnemiesFrozenForTest(false);
                    UpdateTurnBanner(null);
                }
                else if (localActionInProgress)
                {
                    bool playerDown = playerFighter && !playerFighter.IsAlive;
                    if (!readyNow && !playerDown) sawActionBusy = true;
                    else if (playerDown || sawActionBusy || Time.unscaledTime - awaitingTurnFlipSince > 0.4f)
                    {
                        // Local turn cycle (skill + Boss counter-turn in Challenge) completed: pass turn to next pilot!
                        localActionInProgress = false;
                        sawActionBusy = false;
                        awaitingTurnFlipSince = Time.unscaledTime;
                        if (!isPvp) package.SetEnemiesFrozenForTest(true);
                        UpdateTurnBanner(null);
                        if (!endTurnInFlight) StartCoroutine(SendEndTurnRoutine());
                    }
                }
                if (awaitingTurnFlip && !localActionInProgress && !endTurnInFlight && Time.unscaledTime - awaitingTurnFlipSince >= 2.2f)
                {
                    // Guaranteed retry: if /battle/end-turn timed out or failed, re-send until server flips turn!
                    awaitingTurnFlipSince = Time.unscaledTime;
                    string myId = CloudSyncClient.PlayerId;
                    if (string.IsNullOrEmpty(activeTurnPlayerId) || activeTurnPlayerId == myId)
                        StartCoroutine(SendEndTurnRoutine());
                    else
                        StartCoroutine(PollBattleRoutine());
                }
                wasPlayerReady = readyNow;
            }

            if (!initialized || string.IsNullOrEmpty(roomCode)) return;
            if (Time.unscaledTime >= nextPollAt)
            {
                nextPollAt = Time.unscaledTime + (isTurnSynced ? 1.0f : 2.5f);
                StartCoroutine(PollBattleRoutine());
            }
        }

        void OnWsEvent(string evt, string rawJson)
        {
            if (evt != "battle_sync") return;
            BattleSyncEnvelope env = null;
            try { env = JsonUtility.FromJson<BattleSyncEnvelope>(rawJson); } catch { }
            if (env == null || env.battle == null) return;
            if (!string.Equals(env.battle.code, roomCode, StringComparison.OrdinalIgnoreCase)) return;
            ApplyServerBattleState(env.battle, env.hit, env.action);
        }

        void ApplyServerBattleState(BattleStateDto state, HitMetaDto hit, ActionMetaDto action = null)
        {
            if (state == null) return;
            if (state.aborted && !localLeaving && !remoteAbortExitTriggered)
            {
                StartCoroutine(RemoteAbortReturnToLobbyRoutine(state.abortedBy));
                return;
            }
            if (state.seq > 0 && state.seq < lastAppliedSeq) return;
            lastAppliedSeq = Mathf.Max(lastAppliedSeq, state.seq);

            string myId = CloudSyncClient.PlayerId;
            bool isRemoteAction = hit != null && !string.IsNullOrEmpty(hit.actorId) && hit.actorId != myId;

            ActionMetaDto incomingAction = (action != null && action.actionSeq > 0) ? action : state.lastAction;
            if (incomingAction != null && incomingAction.actionSeq > lastPlayedActionSeq)
            {
                lastPlayedActionSeq = incomingAction.actionSeq;
                if (!string.IsNullOrEmpty(incomingAction.actorId) && incomingAction.actorId != myId)
                    TriggerRemoteSkillPresentation(incomingAction);
            }

            if (isTurnSynced && state.players != null)
            {
                if (!string.IsNullOrEmpty(state.activeTurnPlayerId))
                    activeTurnPlayerId = state.activeTurnPlayerId;
                if (state.turnNumber > 0)
                    currentTurnNumber = state.turnNumber;

                if (!string.IsNullOrEmpty(state.winner))
                {
                    IsPvpTurnLocked = true;
                    awaitingTurnFlip = false;
                }
                else if (!string.IsNullOrEmpty(activeTurnPlayerId))
                {
                    if (activeTurnPlayerId != myId)
                    {
                        awaitingTurnFlip = false;
                        IsPvpTurnLocked = true;
                    }
                    else if (!localActionInProgress && !awaitingTurnFlip && !pvpReactionRunning)
                    {
                        IsPvpTurnLocked = false;
                    }
                }
            }

            if (isPvp && state.players != null)
            {
                // Ensure rival target mapping is filled even if room metadata arrived late
                if (string.IsNullOrEmpty(pvpTargetPlayerIds[0]))
                {
                    foreach (var p in state.players)
                    {
                        if (p.playerId != myId) { pvpTargetPlayerIds[0] = p.playerId; break; }
                    }
                }

                // Sync rival 3D Gundam HP/Armor
                for (int i = 0; i < opponents.Length; i++)
                {
                    string rpid = i < pvpTargetPlayerIds.Length ? pvpTargetPlayerIds[i] : "";
                    if (string.IsNullOrEmpty(rpid) || !opponents[i]) continue;
                    foreach (var p in state.players)
                    {
                        if (p.playerId != rpid) continue;
                        if (opponents[i].maxHealth != p.maxHp && p.maxHp > 0)
                            opponents[i].SetRemotePool(p.maxHp, p.maxArmor);
                        int dmgVis = (isRemoteAction && hit.targetPlayerId == rpid) ? hit.damage : 0;
                        bool brkVis = isRemoteAction && hit.targetPlayerId == rpid && hit.armorBroken;
                        if (opponents[i].Health != p.hp || Mathf.Abs(opponents[i].Armor - p.armor) > 0.5f || dmgVis > 0)
                        {
                            opponents[i].ApplyRemoteSync(p.hp, p.armor, dmgVis, brkVis);
                            prevOpponentArmor[i] = opponents[i].Armor;
                        }
                        break;
                    }
                }

                // Real-time incoming attack with Campaign-style Parry / Dodge Reaction Window!
                if (playerFighter)
                {
                    foreach (var p in state.players)
                    {
                        if (p.playerId != myId) continue;
                        bool directHit = isRemoteAction && hit.targetPlayerId == myId;
                        int hpDrop = Mathf.Max(0, playerFighter.Health - p.hp);
                        float armorDrop = Mathf.Max(0f, playerFighter.Armor - p.armor);
                        bool inGrace = Time.unscaledTime < pvpPostDefendGraceUntil;

                        if (directHit)
                        {
                            DemoFighter rivalActor = opponents.Length > 0 ? opponents[0] : null;
                            QueuePvpIncomingHit(rivalActor, hit.actorName, hit.skillName, Mathf.Max(0, hit.damage), Mathf.Max(0f, hit.armorDamage), hit.armorBroken);
                        }
                        else if (hpDrop > 0 && !pvpReactionRunning && !inGrace)
                        {
                            DemoFighter rivalActor = opponents.Length > 0 ? opponents[0] : null;
                            string rivalName = rivalActor ? rivalActor.displayName.Replace("[PVP] ", "") : "RIVAL";
                            QueuePvpIncomingHit(rivalActor, rivalName, "BEAM STRIKE", hpDrop, armorDrop, p.armor <= 0.01f && playerFighter.Armor > 0.01f);
                        }
                        else if (!pvpReactionRunning && !inGrace && (playerFighter.Health != p.hp || Mathf.Abs(playerFighter.Armor - p.armor) > 0.5f))
                        {
                            playerFighter.ApplyRemoteSync(p.hp, p.armor, 0, false);
                        }
                        break;
                    }
                }
            }
            else if (state.enemies != null)
            {
                // Challenge Boss Co-op: shared Boss HP/Armor across all 1-4 teammates
                foreach (var e in state.enemies)
                {
                    if (e.index < 0 || e.index >= opponents.Length || !opponents[e.index]) continue;
                    var boss = opponents[e.index];
                    if (boss.maxHealth != e.maxHp && e.maxHp > 0)
                        boss.SetRemotePool(e.maxHp, e.maxArmor);

                    bool hitThisBoss = isRemoteAction && hit.targetIndex == e.index;
                    int dmgVis = hitThisBoss ? hit.damage : 0;
                    bool brkVis = hitThisBoss && hit.armorBroken;

                    if (hitThisBoss && allyActors.TryGetValue(hit.actorId, out var allyActor) && allyActor)
                        StartCoroutine(PlayRemoteAttackVisual(allyActor, boss, hit.actorName, hit.skillName, hit.damage, false, hit.skillSlot, hit.actorUnitId));

                    if (boss.Health != e.hp || Mathf.Abs(boss.Armor - e.armor) > 0.5f || dmgVis > 0)
                    {
                        boss.ApplyRemoteSync(e.hp, e.armor, dmgVis, brkVis);
                        prevOpponentArmor[e.index] = boss.Armor;
                    }
                }

                // Sync teammate ally 3D Gundams' knocked-out state if a teammate falls
                if (state.players != null)
                {
                    foreach (var p in state.players)
                    {
                        if (p.playerId == myId) continue;
                        if (allyActors.TryGetValue(p.playerId, out var ally) && ally)
                            ally.ApplyRemoteSync(p.hp, p.armor, 0, false);
                    }
                }
            }

            RefreshHud(state);
        }

        void QueuePvpIncomingHit(DemoFighter rivalActor, string actorName, string skillName, int rawDmg, float rawArmor, bool armorBroken)
        {
            pvpPendingRawDmg += Mathf.Max(0, rawDmg);
            pvpPendingRawArmor += Mathf.Max(0f, rawArmor);
            pvpPendingArmorBroken |= armorBroken;
            if (!string.IsNullOrEmpty(actorName)) pvpPendingActorName = actorName;
            if (!string.IsNullOrEmpty(skillName)) pvpPendingSkillName = skillName;

            if (!pvpReactionRunning)
                StartCoroutine(PvpReactionWindowRoutine(rivalActor));
        }

        void HandlePvpDefend(bool parry)
        {
            if (!pvpReactionRunning || pvpDefenseConsumed || !playerFighter) return;
            pvpDefenseConsumed = true;
            PvpCanDefend = false;

            float window = parry ? PvpParryWindow : PvpDodgeWindow;
            bool inWindow = PvpReactionRemaining <= window + 0.04f;
            if (!inWindow)
            {
                pvpDefenseMultiplier = 1f;
                pvpDefenseOutcome = BattleReactionResult.Hit;
                return;
            }

            DemoFighter rival = PvpIncomingAttacker;
            int rivalAtk = rival ? rival.CombatAttack : 100;
            int rivalSpd = rival ? rival.speed : 144;

            if (parry)
            {
                bool fullBlock = RougeBattleDemo.ParryMultiplier(playerFighter.defense, rivalAtk) <= 0.01f;
                pvpDefenseMultiplier = fullBlock ? 0f : 0.5f;
                pvpDefenseOutcome = fullBlock ? BattleReactionResult.FullBlock : BattleReactionResult.HalfBlock;
            }
            else
            {
                bool evaded = playerFighter.speed > rivalSpd || UnityEngine.Random.value < 0.5f;
                pvpDefenseMultiplier = evaded ? 0f : 1f;
                pvpDefenseOutcome = evaded ? BattleReactionResult.Dodge : BattleReactionResult.Hit;
            }
        }

        IEnumerator PvpReactionWindowRoutine(DemoFighter rivalActor)
        {
            pvpReactionRunning = true;
            pvpDefenseConsumed = false;
            pvpDefenseMultiplier = 1f;
            pvpDefenseOutcome = BattleReactionResult.Hit;
            IsPvpTurnLocked = true;

            PvpIncomingAttacker = rivalActor;
            PvpIncomingMove = string.IsNullOrEmpty(pvpPendingSkillName) ? "BEAM STRIKE" : pvpPendingSkillName;
            PvpReactionRemaining = PvpReactionDuration;
            PvpReactionActive = true;
            PvpCanDefend = true;

            if (rivalActor && rivalActor.IsAlive)
            {
                var rivalMotion = rivalActor.GetComponent<MechaIdleMotion>();
                if (!rivalMotion || !rivalMotion.IsPlayingSkill)
                {
                    rivalActor.IsRemoteAttacking = true;
                    rivalActor.Pose(Vector3.zero, new Vector3(-5f, 0f, 0f), -35f, -8f);
                }
            }

            while (PvpReactionRemaining > 0f)
            {
                PvpReactionRemaining = Mathf.Max(0f, PvpReactionRemaining - Time.unscaledDeltaTime);
                yield return null;
            }

            PvpReactionActive = false;
            PvpCanDefend = false;

            int finalDmg = Mathf.RoundToInt(pvpPendingRawDmg * pvpDefenseMultiplier);
            float finalArmor = pvpPendingRawArmor * pvpDefenseMultiplier;
            bool wasArmored = playerFighter && playerFighter.Armor > 0.01f;
            float newArmor = playerFighter ? Mathf.Max(0f, playerFighter.Armor - finalArmor) : 0f;
            bool broken = wasArmored && newArmor <= 0.01f && pvpDefenseMultiplier > 0.01f;
            int newHp = playerFighter ? Mathf.Max(0, playerFighter.Health - finalDmg) : 0;

            string reactionTag = pvpDefenseOutcome switch
            {
                BattleReactionResult.Dodge => "DODGED!",
                BattleReactionResult.FullBlock => "PARRY BLOCK!",
                BattleReactionResult.HalfBlock => "50% PARRIED",
                _ => ""
            };
            string bannerSkill = string.IsNullOrEmpty(reactionTag)
                ? pvpPendingSkillName
                : $"{pvpPendingSkillName} · {reactionTag}";

            if (playerFighter)
                playerFighter.ApplyRemoteSync(newHp, newArmor, finalDmg, broken);

            PvpReactionResolved?.Invoke(pvpDefenseOutcome);
            StartCoroutine(PlayRemoteAttackVisual(rivalActor, playerFighter, pvpPendingActorName, bannerSkill, finalDmg, true));

            pvpPendingRawDmg = 0;
            pvpPendingRawArmor = 0f;
            pvpPendingArmorBroken = false;
            pvpReactionRunning = false;

            if (playerFighter)
            {
                pvpPostDefendGraceUntil = Time.unscaledTime + 2.2f;
                StartCoroutine(SendSelfSyncRoutine());
            }

            // Re-evaluate turn lock immediately after reaction resolves so our skills pop up if it's now our turn!
            string myId = CloudSyncClient.PlayerId;
            if (!localActionInProgress && !awaitingTurnFlip && activeTurnPlayerId == myId && playerFighter && playerFighter.IsAlive)
                IsPvpTurnLocked = false;
            UpdateTurnBanner(null);
        }

        void TriggerRemoteSkillPresentation(ActionMetaDto act)
        {
            if (act == null) return;
            DemoFighter attacker = null;
            DemoFighter target = null;

            if (isPvp)
            {
                for (int i = 0; i < pvpTargetPlayerIds.Length && i < opponents.Length; i++)
                {
                    if (pvpTargetPlayerIds[i] == act.actorId && opponents[i]) { attacker = opponents[i]; break; }
                }
                if (!attacker && opponents.Length > 0) attacker = opponents[0];
                target = playerFighter;
            }
            else
            {
                allyActors.TryGetValue(act.actorId, out attacker);
                if (opponents.Length > 0)
                {
                    int tIdx = Mathf.Clamp(act.targetIndex, 0, opponents.Length - 1);
                    target = opponents[tIdx];
                    if (!target || !target.IsAlive)
                    {
                        foreach (var o in opponents) if (o && o.IsAlive) { target = o; break; }
                    }
                }
            }

            if (!attacker) return;
            var motion = attacker.GetComponent<MechaIdleMotion>();
            string unitId = !string.IsNullOrEmpty(act.actorUnitId) ? act.actorUnitId : (motion ? motion.unitId : "Unicorn");
            bool isRouge = string.Equals(unitId, "StrikeRouge", StringComparison.OrdinalIgnoreCase);
            bool isSelfBuff = act.skillSlot == 1 && !isRouge;
            bool isMelee = act.skillSlot == 1 && isRouge;

            float animDur = motion
                ? motion.PlaySkillAnimation(act.skillSlot, isSelfBuff ? null : (target ? target.transform : null), isMelee)
                : 1.0f;

            string label = $"{(string.IsNullOrEmpty(act.actorName) ? "PILOT" : act.actorName.ToUpperInvariant())}  ·  {(string.IsNullOrEmpty(act.skillName) ? "SKILL" : act.skillName.ToUpperInvariant())}";
            ShowClashBanner(label, isPvp && !isSelfBuff);
            StartCoroutine(PlayRemoteSkillVfx(attacker, target, unitId, act.skillSlot, isPvp, animDur));
        }

        IEnumerator PlayRemoteAttackVisual(DemoFighter attacker, DemoFighter target, string actorName, string skillName, int damage, bool hostile, int skillSlot = -1, string actorUnitId = "")
        {
            ShowClashBanner($"{(string.IsNullOrEmpty(actorName) ? "PILOT" : actorName.ToUpperInvariant())}  ·  {(string.IsNullOrEmpty(skillName) ? "BEAM STRIKE" : skillName.ToUpperInvariant())}   (-{damage} HP)", hostile);
            if (!attacker || !target) yield break;

            var motion = attacker.GetComponent<MechaIdleMotion>();
            if (motion && motion.IsPlayingSkill)
            {
                // Real skill animation & per-skill VFX are already playing from /battle/action — only spawn a crisp hit-impact ring!
                Color hitCol = hostile ? new Color(1f, .32f, .38f, 1f) : new Color(.25f, .92f, 1f, 1f);
                StartCoroutine(SpawnPulseRing(target.AimPoint, hitCol, 0.25f, 1.35f, 0.34f));
                yield break;
            }

            // Fallback if hit arrived without an earlier /battle/action event: play real animation clip + per-skill VFX!
            string unitId = !string.IsNullOrEmpty(actorUnitId) ? actorUnitId : (motion ? motion.unitId : "Unicorn");
            int resolvedSlot = skillSlot >= 0 ? skillSlot : (damage >= 240 ? 3 : (damage >= 140 ? 2 : 0));
            bool isRouge = string.Equals(unitId, "StrikeRouge", StringComparison.OrdinalIgnoreCase);
            bool isMelee = resolvedSlot == 1 && isRouge;
            float dur = motion ? motion.PlaySkillAnimation(resolvedSlot, target.transform, isMelee) : 0.95f;
            yield return StartCoroutine(PlayRemoteSkillVfx(attacker, target, unitId, resolvedSlot, hostile, dur));
        }

        IEnumerator PlayRemoteSkillVfx(DemoFighter attacker, DemoFighter target, string unitId, int skillSlot, bool hostile, float animDuration)
        {
            if (!attacker) yield break;
            bool isRouge = string.Equals(unitId, "StrikeRouge", StringComparison.OrdinalIgnoreCase);
            bool isExtreme = string.Equals(unitId, "Extreme", StringComparison.OrdinalIgnoreCase);
            bool isSelfBuff = skillSlot == 1 && !isRouge;

            Color primary = isExtreme
                ? new Color(.56f, .36f, 1f, 1f)
                : isRouge
                    ? new Color(1f, .42f, .66f, 1f)
                    : (hostile ? new Color(1f, .28f, .42f, 1f) : new Color(.22f, .92f, 1f, 1f));
            Color accent = isExtreme
                ? new Color(.14f, .94f, 1f, 1f)
                : isRouge
                    ? new Color(1f, .78f, .28f, 1f)
                    : new Color(1f, .24f, .44f, 1f);

            if (isSelfBuff)
            {
                // Unicorn Psycho-Frame Awakening (crimson NT-D rising streaks + ground rings) / Extreme Resonance Guard (cyan-violet)
                Color aura = isExtreme ? new Color(.18f, .94f, 1f, 1f) : new Color(1f, .18f, .34f, 1f);
                Vector3 groundPos = attacker.transform.position + Vector3.up * 0.08f;
                for (int r = 0; r < 3; r++)
                {
                    StartCoroutine(SpawnPulseRing(groundPos + Vector3.up * (r * 0.25f), aura, 0.55f, 1.95f, 0.72f));
                    for (int s = 0; s < 5; s++)
                    {
                        float ang = ((r * 5 + s) / 15f) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.2f, 0.2f);
                        float rad = UnityEngine.Random.Range(0.45f, 1.15f);
                        Vector3 foot = attacker.transform.position + new Vector3(Mathf.Cos(ang) * rad, 0.08f, Mathf.Sin(ang) * rad);
                        StartCoroutine(SpawnRisingAuraStreak(foot, aura, UnityEngine.Random.Range(1.6f, 2.5f), 0.55f));
                    }
                    yield return new WaitForSecondsRealtime(0.22f);
                }
                yield break;
            }

            if (!target) yield break;

            if (skillSlot == 0)
            {
                // Slot 0: Rapid Twin Vulcan / V-Fin Pulse / EXA Pulse (4 fast twin pulse bolts)
                yield return new WaitForSecondsRealtime(Mathf.Min(0.18f, animDuration * 0.2f));
                for (int i = 0; i < 4; i++)
                {
                    if (!attacker || !target) yield break;
                    Vector3 side = attacker.transform.right * (i % 2 == 0 ? 0.22f : -0.22f);
                    StartCoroutine(SpawnEnergyBeam(attacker.MuzzlePoint + side, target.AimPoint + side * 0.5f, i % 2 == 0 ? primary : accent, 0.08f, 0.14f, 0.16f));
                    yield return new WaitForSecondsRealtime(0.10f);
                }
            }
            else if (skillSlot == 1 && isRouge)
            {
                // Slot 1 Strike Rouge: Anti-Ship Grand Slam Melee Saber Slash!
                yield return new WaitForSecondsRealtime(Mathf.Min(0.32f, animDuration * 0.35f));
                if (!attacker || !target) yield break;
                StartCoroutine(SpawnSaberArc(target.AimPoint, attacker.transform.right, new Color(1f, .34f, .62f, 1f), 0.38f));
                StartCoroutine(SpawnPulseRing(target.AimPoint, new Color(.25f, .92f, 1f, 1f), 0.3f, 1.8f, 0.40f));
                yield return new WaitForSecondsRealtime(0.22f);
                if (target) StartCoroutine(SpawnSaberArc(target.AimPoint + Vector3.up * 0.18f, -attacker.transform.right, new Color(.35f, .95f, 1f, 1f), 0.34f));
            }
            else if (skillSlot == 2)
            {
                if (isRouge)
                {
                    // Slot 2 Strike Rouge: Ootori 5-Missile Homing Volley!
                    yield return new WaitForSecondsRealtime(Mathf.Min(0.24f, animDuration * 0.25f));
                    for (int m = 0; m < 5; m++)
                    {
                        if (!attacker || !target) yield break;
                        float spread = (m - 2) * 0.55f;
                        StartCoroutine(SpawnMissileArc(attacker.MuzzlePoint + attacker.transform.right * (spread * 0.4f), target.AimPoint, spread, new Color(1f, .72f, .24f, 1f), 0.44f));
                        yield return new WaitForSecondsRealtime(0.07f);
                    }
                }
                else
                {
                    // Slot 2 Unicorn Beam Magnum / Extreme Prism Crossfire: Heavy charged mega beam + impact shockwave
                    StartCoroutine(SpawnPulseRing(attacker.MuzzlePoint, accent, 0.15f, 0.95f, 0.28f));
                    yield return new WaitForSecondsRealtime(Mathf.Min(0.28f, animDuration * 0.30f));
                    if (!attacker || !target) yield break;
                    StartCoroutine(SpawnEnergyBeam(attacker.MuzzlePoint, target.AimPoint, accent, 0.34f, 0.48f, 0.42f));
                    if (isExtreme)
                    {
                        StartCoroutine(SpawnEnergyBeam(attacker.MuzzlePoint + attacker.transform.right * 0.45f, target.AimPoint, primary, 0.18f, 0.26f, 0.40f));
                        StartCoroutine(SpawnEnergyBeam(attacker.MuzzlePoint - attacker.transform.right * 0.45f, target.AimPoint, primary, 0.18f, 0.26f, 0.40f));
                    }
                    StartCoroutine(SpawnPulseRing(target.AimPoint, accent, 0.35f, 2.25f, 0.45f));
                }
            }
            else
            {
                // Slot 3 Ultimate: Full Burst / EXA Full Burst — dramatic charge aura + multi-beam barrage!
                Vector3 casterPos = attacker.transform.position + Vector3.up * 1.0f;
                StartCoroutine(SpawnPulseRing(casterPos, accent, 0.4f, 2.4f, 0.42f));
                yield return new WaitForSecondsRealtime(Mathf.Min(0.32f, animDuration * 0.28f));
                for (int b = 0; b < 5; b++)
                {
                    if (!attacker || !target) yield break;
                    Vector3 offset = attacker.transform.right * ((b - 2) * 0.35f) + Vector3.up * (b % 2 == 0 ? 0.25f : -0.15f);
                    Color c = b % 2 == 0 ? accent : primary;
                    StartCoroutine(SpawnEnergyBeam(attacker.MuzzlePoint + offset, target.AimPoint + offset * 0.35f, c, 0.20f, 0.32f, 0.36f));
                    if (b == 2 || b == 4)
                        StartCoroutine(SpawnPulseRing(target.AimPoint, c, 0.4f, 2.6f, 0.45f));
                    yield return new WaitForSecondsRealtime(0.11f);
                }
            }
        }

        IEnumerator SpawnRisingAuraStreak(Vector3 basePos, Color color, float riseHeight, float duration)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            var go = new GameObject("Online Aura Streak");
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.useWorldSpace = true;
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            lr.material = mat;
            lr.startColor = color;
            lr.endColor = Color.white;

            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float p = t / Mathf.Max(0.01f, duration);
                float bottomY = Mathf.Lerp(0f, riseHeight * 0.55f, p);
                float topY = Mathf.Lerp(0.45f, riseHeight, p);
                float w = Mathf.Sin(p * Mathf.PI) * 0.11f;
                lr.startWidth = Mathf.Max(0.01f, w * 0.35f);
                lr.endWidth = Mathf.Max(0.01f, w);
                lr.SetPosition(0, basePos + Vector3.up * bottomY);
                lr.SetPosition(1, basePos + Vector3.up * topY);
                yield return null;
            }
            Destroy(go);
            Destroy(mat);
        }

        IEnumerator SpawnEnergyBeam(Vector3 start, Vector3 end, Color color, float startWidth, float endWidth, float duration)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            var go = new GameObject("Online Skill Beam");
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.useWorldSpace = true;
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            lr.material = mat;
            lr.startColor = Color.white;
            lr.endColor = color;
            lr.SetPosition(0, start);
            lr.SetPosition(1, end);

            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float p = t / Mathf.Max(0.01f, duration);
                float fade = 1f - p;
                lr.startWidth = Mathf.Max(0.01f, startWidth * fade);
                lr.endWidth = Mathf.Max(0.01f, endWidth * fade);
                yield return null;
            }
            Destroy(go);
            Destroy(mat);
        }

        IEnumerator SpawnPulseRing(Vector3 center, Color color, float startRadius, float endRadius, float duration)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            var go = new GameObject("Online Skill Ring");
            var lr = go.AddComponent<LineRenderer>();
            const int segs = 28;
            lr.positionCount = segs + 1;
            lr.useWorldSpace = true;
            lr.loop = true;
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            lr.material = mat;
            lr.startColor = color;
            lr.endColor = Color.white;

            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float p = t / Mathf.Max(0.01f, duration);
                float r = Mathf.Lerp(startRadius, endRadius, p);
                float w = Mathf.Lerp(0.14f, 0.01f, p);
                lr.startWidth = w;
                lr.endWidth = w;
                for (int i = 0; i <= segs; i++)
                {
                    float a = (i / (float)segs) * Mathf.PI * 2f;
                    lr.SetPosition(i, center + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(p * Mathf.PI) * 0.12f, Mathf.Sin(a) * r));
                }
                yield return null;
            }
            Destroy(go);
            Destroy(mat);
        }

        IEnumerator SpawnSaberArc(Vector3 center, Vector3 sweepAxis, Color color, float duration)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            var go = new GameObject("Online Saber Slash");
            var lr = go.AddComponent<LineRenderer>();
            const int pts = 16;
            lr.positionCount = pts;
            lr.useWorldSpace = true;
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            lr.material = mat;
            lr.startColor = Color.white;
            lr.endColor = color;

            Vector3 right = sweepAxis.sqrMagnitude > 0.01f ? sweepAxis.normalized : Vector3.right;
            Vector3 up = Vector3.up;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float p = t / Mathf.Max(0.01f, duration);
                float w = Mathf.Sin(p * Mathf.PI) * 0.28f;
                lr.startWidth = Mathf.Max(0.01f, w * 0.3f);
                lr.endWidth = Mathf.Max(0.01f, w);
                for (int i = 0; i < pts; i++)
                {
                    float u = (i / (float)(pts - 1)) * Mathf.Lerp(0.25f, 1f, p);
                    float ang = Mathf.Lerp(-1.2f, 1.2f, u);
                    Vector3 pos = center + (right * Mathf.Sin(ang) + up * Mathf.Cos(ang) * 0.65f) * 1.45f;
                    lr.SetPosition(i, pos);
                }
                yield return null;
            }
            Destroy(go);
            Destroy(mat);
        }

        IEnumerator SpawnMissileArc(Vector3 start, Vector3 end, float lateralSpread, Color color, float duration)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            var go = new GameObject("Online Missile Trail");
            var lr = go.AddComponent<LineRenderer>();
            const int trailPts = 6;
            lr.positionCount = trailPts;
            lr.useWorldSpace = true;
            lr.startWidth = 0.04f;
            lr.endWidth = 0.16f;
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            lr.material = mat;
            lr.startColor = color;
            lr.endColor = Color.white;

            Vector3 mid = (start + end) * 0.5f + Vector3.up * (1.6f + Mathf.Abs(lateralSpread) * 0.45f) + Vector3.right * lateralSpread;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float head = Mathf.Clamp01(t / Mathf.Max(0.01f, duration));
                for (int i = 0; i < trailPts; i++)
                {
                    float u = Mathf.Clamp01(head - (trailPts - 1 - i) * 0.055f);
                    Vector3 a = Vector3.Lerp(start, mid, u);
                    Vector3 b = Vector3.Lerp(mid, end, u);
                    lr.SetPosition(i, Vector3.Lerp(a, b, u));
                }
                yield return null;
            }
            StartCoroutine(SpawnPulseRing(end, color, 0.12f, 0.85f, 0.24f));
            Destroy(go);
            Destroy(mat);
        }

        void ShowClashBanner(string text, bool hostile)
        {
            if (!clashBannerText || !clashBannerGroup) return;
            clashBannerText.text = text;
            clashBannerText.color = hostile ? new Color(1f, .52f, .46f) : new Color(.45f, .95f, 1f);
            clashBannerUntil = Time.unscaledTime + 1.85f;
        }

        IEnumerator InitBattleOnServerRoutine()
        {
            yield return null;
            string myId = EscapeJson(CloudSyncClient.PlayerId);
            string cname = EscapeJson(PlayerProgress.CommanderName);
            string unitId = EscapeJson(PlayerSelectionData.EquippedId);

            var enemiesJson = new StringBuilder("[");
            for (int i = 0; i < opponents.Length; i++)
            {
                var o = opponents[i];
                if (!o) continue;
                if (enemiesJson.Length > 1) enemiesJson.Append(',');
                enemiesJson.Append($"{{\"index\":{i},\"name\":\"{EscapeJson(o.displayName)}\",\"maxHp\":{Mathf.Max(1, o.maxHealth)},\"maxArmor\":{Mathf.Max(0, o.maxArmor)}}}");
            }
            enemiesJson.Append(']');

            string payload = $"{{\"playerId\":\"{myId}\",\"commanderName\":\"{cname}\",\"unitId\":\"{unitId}\"," +
                             $"\"maxHp\":{Mathf.Max(1, playerFighter.maxHealth)},\"maxArmor\":{Mathf.Max(0, playerFighter.maxArmor)},\"enemies\":{enemiesJson}}}";

            string url = CloudSyncClient.BaseUrl + "/api/rooms/" + UnityWebRequest.EscapeURL(roomCode) + "/battle/init";
            using (var req = PostJson(url, payload))
            {
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    var env = JsonUtility.FromJson<BattleSyncEnvelope>(req.downloadHandler.text);
                    if (env != null && env.battle != null)
                        ApplyServerBattleState(env.battle, null);
                }
                else if (hudFeed)
                {
                    hudFeed.text = $"CLOUD BATTLE SYNC ERROR ({req.responseCode}) — CHECK RENDER DEPLOY";
                }
            }
            initialized = true;
            nextPollAt = Time.unscaledTime + (isPvp ? 1.25f : 2.5f);
        }

        IEnumerator SendActionRoutine(int skillSlot, string skillName)
        {
            if (string.IsNullOrEmpty(roomCode)) yield break;
            int targetIdx = 0;
            string targetPid = isPvp && pvpTargetPlayerIds.Length > 0 ? (pvpTargetPlayerIds[0] ?? "") : "";
            string url = CloudSyncClient.BaseUrl + "/api/rooms/" + UnityWebRequest.EscapeURL(roomCode) + "/battle/action";
            string payload = $"{{\"playerId\":\"{EscapeJson(CloudSyncClient.PlayerId)}\",\"commanderName\":\"{EscapeJson(PlayerProgress.CommanderName)}\"," +
                             $"\"unitId\":\"{EscapeJson(PlayerSelectionData.EquippedId)}\",\"skillSlot\":{skillSlot}," +
                             $"\"skillName\":\"{EscapeJson(skillName)}\",\"targetIndex\":{targetIdx},\"targetPlayerId\":\"{EscapeJson(targetPid)}\"}}";
            using (var req = PostJson(url, payload))
            {
                yield return req.SendWebRequest();
            }
        }

        IEnumerator SendHitRoutine(int targetIndex, string targetPlayerId, int damage, float armorDamage, bool armorBroken, string skillName, int skillSlot = -1)
        {
            string url = CloudSyncClient.BaseUrl + "/api/rooms/" + UnityWebRequest.EscapeURL(roomCode) + "/battle/hit";
            string payload = $"{{\"playerId\":\"{EscapeJson(CloudSyncClient.PlayerId)}\",\"commanderName\":\"{EscapeJson(PlayerProgress.CommanderName)}\"," +
                             $"\"unitId\":\"{EscapeJson(PlayerSelectionData.EquippedId)}\",\"targetIndex\":{targetIndex}," +
                             $"\"targetPlayerId\":\"{EscapeJson(targetPlayerId)}\",\"damage\":{Mathf.Max(0, damage)}," +
                             $"\"armorDamage\":{armorDamage.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}," +
                             $"\"armorBroken\":{(armorBroken ? "true" : "false")},\"skillName\":\"{EscapeJson(skillName)}\",\"skillSlot\":{skillSlot}}}";
            using (var req = PostJson(url, payload))
            {
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    var env = JsonUtility.FromJson<BattleSyncEnvelope>(req.downloadHandler.text);
                    if (env != null && env.battle != null)
                        ApplyServerBattleState(env.battle, null);
                }
                else if (req.responseCode == 404 && initialized && !localLeaving && !remoteAbortExitTriggered)
                {
                    StartCoroutine(RemoteAbortReturnToLobbyRoutine("PARTNER"));
                }
                else if (hudFeed)
                {
                    hudFeed.text = $"CLOUD BATTLE SYNC ERROR ({req.responseCode}) — CHECK RENDER DEPLOY";
                }
            }
        }

        IEnumerator SendSelfSyncRoutine()
        {
            if (!playerFighter) yield break;
            string url = CloudSyncClient.BaseUrl + "/api/rooms/" + UnityWebRequest.EscapeURL(roomCode) + "/battle/self";
            string payload = $"{{\"playerId\":\"{EscapeJson(CloudSyncClient.PlayerId)}\",\"hp\":{Mathf.Max(0, playerFighter.Health)}," +
                             $"\"maxHp\":{Mathf.Max(1, playerFighter.maxHealth)},\"armor\":{playerFighter.Armor.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}," +
                             $"\"maxArmor\":{Mathf.Max(0, playerFighter.maxArmor)}}}";
            using (var req = PostJson(url, payload))
            {
                yield return req.SendWebRequest();
            }
        }

        IEnumerator SendEndTurnRoutine()
        {
            if (!playerFighter || endTurnInFlight) yield break;
            endTurnInFlight = true;
            string url = CloudSyncClient.BaseUrl + "/api/rooms/" + UnityWebRequest.EscapeURL(roomCode) + "/battle/end-turn";
            string payload = $"{{\"playerId\":\"{EscapeJson(CloudSyncClient.PlayerId)}\",\"commanderName\":\"{EscapeJson(PlayerProgress.CommanderName)}\"," +
                             $"\"skillName\":\"TURN COMPLETE\",\"hp\":{Mathf.Max(0, playerFighter.Health)}," +
                             $"\"maxHp\":{Mathf.Max(1, playerFighter.maxHealth)},\"armor\":{playerFighter.Armor.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}," +
                             $"\"maxArmor\":{Mathf.Max(0, playerFighter.maxArmor)}}}";
            using (var req = PostJson(url, payload))
            {
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    var env = JsonUtility.FromJson<BattleSyncEnvelope>(req.downloadHandler.text);
                    if (env != null && env.battle != null)
                        ApplyServerBattleState(env.battle, null);
                }
                else if (hudFeed)
                {
                    hudFeed.text = $"PASSING TURN RETRY ({req.responseCode})...";
                }
            }
            endTurnInFlight = false;
        }

        IEnumerator PollBattleRoutine()
        {
            string url = CloudSyncClient.BaseUrl + "/api/rooms/" + UnityWebRequest.EscapeURL(roomCode) + "/battle";
            using (var req = UnityWebRequest.Get(url))
            {
                req.timeout = 10;
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    var env = JsonUtility.FromJson<BattleSyncEnvelope>(req.downloadHandler.text);
                    if (env != null && env.battle != null)
                        ApplyServerBattleState(env.battle, null);
                }
                else if (req.responseCode == 404 && initialized && !localLeaving && !remoteAbortExitTriggered)
                {
                    StartCoroutine(RemoteAbortReturnToLobbyRoutine("PARTNER"));
                }
                else if (hudFeed)
                {
                    hudFeed.text = $"CLOUD BATTLE SYNC ERROR ({req.responseCode}) — CHECK RENDER DEPLOY";
                }
            }
        }

        IEnumerator RemoteAbortReturnToLobbyRoutine(string who)
        {
            if (remoteAbortExitTriggered) yield break;
            remoteAbortExitTriggered = true;
            IsPvpTurnLocked = true;
            PvpReactionActive = false;
            PvpCanDefend = false;
            if (package) package.SetPaused(true);

            string pilot = string.IsNullOrWhiteSpace(who) ? "PARTNER" : who.Trim().ToUpperInvariant();
            string msg = $"{pilot} LEFT THE MATCH  ·  RETURNING TO LOBBY...";
            if (turnBannerText && turnBannerShape)
            {
                Color red = new Color(1f, .42f, .42f);
                turnBannerText.text = msg;
                turnBannerText.color = red;
                turnBannerShape.border = red;
                turnBannerShape.SetVerticesDirty();
            }
            ShowClashBanner(msg, true);
            if (hudFeed) hudFeed.text = msg;

            yield return new WaitForSecondsRealtime(1.3f);
            SortieSession.OnlineRoomCode = "";
            SortieSession.OnlineSquadCount = 1;
            SceneManager.LoadSceneAsync(GundamGame.Story.StoryStage.LobbyScenePath);
        }

        void BuildOnlineHud(TMP_FontAsset font)
        {
            if (!font) font = Resources.FindObjectsOfTypeAll<TMP_FontAsset>()[0];
            if (!font) return;

            var canvasGo = new GameObject("Online Battle Sync HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 155;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;

            // Turn Ownership Banner: top-center in PvP 1v1; compact top-left in Challenge Co-op (never blocks Boss HP or Boss 3D!)
            if (isTurnSynced)
            {
                float turnX = isPvp ? 640f : 28f;
                float turnY = isPvp ? 18f : 24f;
                float turnW = isPvp ? 640f : 410f;
                float turnH = isPvp ? 48f : 44f;
                turnBannerShape = ProgressionUi.Shape("Online Turn Banner", canvasGo.transform, turnX, turnY, turnW, turnH,
                    new Color(.018f, .052f, .084f, .94f), ProgressionUi.Cyan);
                turnBannerShape.geometry = LobbyShape.Geometry.Panel;
                turnBannerShape.cut = 10f;
                turnBannerShape.thickness = 1.6f;
                turnBannerText = ProgressionUi.Text("Turn Text", "SYNCING TURN...", turnBannerShape.transform, font, 14, 0, turnW - 28f, turnH, isPvp ? 22 : 17, ProgressionUi.Cyan);
                turnBannerText.alignment = TextAlignmentOptions.Center;
                turnBannerText.enableAutoSizing = true;
                turnBannerText.fontSizeMin = 12;
                turnBannerText.fontSizeMax = isPvp ? 22 : 17;
            }

            // Real-time attack callout banner: below Turn Banner (top-center in PvP, compact top-left in Challenge)
            float clashX = isPvp ? 640f : (SortieSession.IsChallenge ? 28f : 640f);
            float clashY = isPvp ? 74f : (SortieSession.IsChallenge ? (isTurnSynced ? 76f : 24f) : 22f);
            float clashW = isPvp ? 640f : (SortieSession.IsChallenge ? 410f : 640f);
            float clashH = isPvp ? 42f : (SortieSession.IsChallenge ? 38f : 42f);
            var banner = ProgressionUi.Shape("RealTime Clash Banner", canvasGo.transform, clashX, clashY, clashW, clashH,
                new Color(.018f, .052f, .084f, .92f), ProgressionUi.Cyan);
            banner.geometry = LobbyShape.Geometry.Panel;
            banner.cut = 10f;
            banner.thickness = 1.2f;
            clashBannerText = ProgressionUi.Text("Clash Text", "", banner.transform, font, 14, 0, clashW - 28f, clashH, isPvp ? 19 : 15, Color.white);
            clashBannerText.alignment = TextAlignmentOptions.Center;
            clashBannerText.enableAutoSizing = true;
            clashBannerText.fontSizeMin = 11;
            clashBannerText.fontSizeMax = isPvp ? 19 : 16;
            clashBannerGroup = banner.gameObject.AddComponent<CanvasGroup>();
            clashBannerGroup.alpha = 0f;
            clashBannerGroup.blocksRaycasts = false;
            clashBannerGroup.interactable = false;

            float panelH = isPvp ? 188f : 268f;
            var panel = ProgressionUi.Shape("Online Panel", canvasGo.transform, 1510, 96, 386, panelH,
                new Color(.018f, .052f, .084f, .88f), isPvp ? new Color(1f, .74f, .34f, .85f) : new Color(.125f, .785f, .965f, .75f));
            panel.geometry = LobbyShape.Geometry.Panel;
            panel.cut = 12f;
            panel.thickness = 1.2f;

            hudHeader = ProgressionUi.Text("Header", $"{(isPvp ? "REAL-TIME 1v1 PVP" : "CO-OP BOSS RAID")}  ·  {roomCode}",
                panel.transform, font, 14, 10, 358, 24, 16, isPvp ? new Color(1f, .80f, .40f) : ProgressionUi.Cyan);
            hudHeader.enableAutoSizing = false;

            var rule = ProgressionUi.Shape("Rule", panel.transform, 14, 38, 358, 1, new Color(.125f, .785f, .965f, .38f), Color.clear);
            rule.geometry = LobbyShape.Geometry.Box;

            int maxRows = isPvp ? 2 : 4;
            for (int i = 0; i < 4; i++)
            {
                float y = 46 + i * 40;
                var row = ProgressionUi.Rect("Pilot " + i, panel.transform, 14, y, 358, 36).gameObject;
                rowObjs[i] = row;

                rowNames[i] = ProgressionUi.Text("Name", "", row.transform, font, 0, 0, 205, 20, 14, Color.white);
                rowNames[i].enableAutoSizing = false;
                rowStats[i] = ProgressionUi.Text("Stats", "", row.transform, font, 185, 0, 173, 20, 13, new Color(.45f, .92f, 1f));
                rowStats[i].alignment = TextAlignmentOptions.MidlineRight;
                rowStats[i].enableAutoSizing = false;

                var track = ProgressionUi.Shape("Track", row.transform, 0, 24, 358, 7, new Color(.06f, .14f, .20f, .95f), Color.clear);
                track.geometry = LobbyShape.Geometry.Box;
                var fill = ProgressionUi.Shape("Fill", track.transform, 0, 0, 358, 7, new Color(.22f, .90f, .64f, 1f), Color.clear);
                fill.geometry = LobbyShape.Geometry.Box;
                rowHpFills[i] = fill.rectTransform;
                row.SetActive(false);
            }

            float feedY = 46 + maxRows * 40 + 6;
            var feedRule = ProgressionUi.Shape("Feed Rule", panel.transform, 14, feedY, 358, 1, new Color(.125f, .785f, .965f, .30f), Color.clear);
            feedRule.geometry = LobbyShape.Geometry.Box;

            hudFeed = ProgressionUi.Text("Live Feed", "REAL-TIME CLOUD SYNC ACTIVE", panel.transform, font, 14, feedY + 6, 358, 44, 13, new Color(1f, .80f, .40f));
            hudFeed.textWrappingMode = TextWrappingModes.Normal;
            hudFeed.enableAutoSizing = false;
        }

        void RefreshHud(BattleStateDto state)
        {
            if (!hudHeader || state == null) return;
            int max = isPvp ? 2 : 4;
            int n = state.players != null ? state.players.Length : 1;
            hudHeader.text = $"{(isPvp ? "REAL-TIME 1v1 PVP" : "CO-OP BOSS RAID")}  ·  {roomCode}  ({n}/{max})";

            string myId = CloudSyncClient.PlayerId;
            for (int i = 0; i < 4; i++)
            {
                if (i < max && state.players != null && i < state.players.Length)
                {
                    var p = state.players[i];
                    rowObjs[i].SetActive(true);
                    bool isMe = p.playerId == myId;
                    string tag = isMe ? " [YOU]" : (isPvp ? " [RIVAL]" : " [ALLY]");
                    int shownHp = (isMe && playerFighter) ? playerFighter.Health : p.hp;
                    int shownMaxHp = (isMe && playerFighter) ? Mathf.Max(1, playerFighter.maxHealth) : Mathf.Max(1, p.maxHp);
                    bool shownAlive = (isMe && playerFighter) ? playerFighter.IsAlive : (p.alive && p.hp > 0);
                    rowNames[i].text = $"{p.commanderName}{tag}";
                    rowNames[i].color = shownAlive ? Color.white : new Color(.55f, .45f, .45f);
                    rowStats[i].text = shownAlive ? $"HP {shownHp}  ·  DMG {p.totalDamage:N0}" : $"KO  ·  DMG {p.totalDamage:N0}";
                    float ratio = Mathf.Clamp01(shownHp / (float)shownMaxHp);
                    rowHpFills[i].sizeDelta = new Vector2(358f * ratio, 7f);
                }
                else
                {
                    rowObjs[i].SetActive(false);
                }
            }

            if (state.feed != null && state.feed.Length > 0)
                hudFeed.text = state.feed.Length > 1 ? state.feed[0] + "\n" + state.feed[1] : state.feed[0];
            UpdateTurnBanner(state);
        }

        void UpdateTurnBanner(BattleStateDto state)
        {
            if (!isTurnSynced || !turnBannerText || !turnBannerShape) return;
            string myId = CloudSyncClient.PlayerId;
            if (state != null && !string.IsNullOrEmpty(state.winner))
            {
                bool iWon = isPvp ? state.winner == "PVP:" + myId : state.winner == "SQUAD_VICTORY";
                turnBannerText.text = isPvp
                    ? (iWon ? "PVP VICTORY  ·  TARGET NEUTRALIZED" : "PVP DEFEAT  ·  UNIT DOWN")
                    : (iWon ? "SQUAD VICTORY  ·  BOSS NEUTRALIZED" : "MISSION FAILED");
                Color c = iWon ? new Color(.35f, .95f, .66f) : new Color(1f, .42f, .42f);
                turnBannerText.color = c;
                turnBannerShape.border = c;
                turnBannerShape.SetVerticesDirty();
                return;
            }

            if (localActionInProgress || awaitingTurnFlip)
            {
                turnBannerText.text = localActionInProgress
                    ? $"EXECUTING ACTION  ·  TURN {currentTurnNumber:00}"
                    : $"PASSING TURN  ·  SYNCING...";
                turnBannerText.color = ProgressionUi.Cyan;
                turnBannerShape.border = ProgressionUi.Cyan;
                turnBannerShape.SetVerticesDirty();
                return;
            }

            bool myTurn = !IsPvpTurnLocked && (string.IsNullOrEmpty(activeTurnPlayerId) || activeTurnPlayerId == myId);
            if (myTurn)
            {
                turnBannerText.text = $"YOUR TURN  ·  TURN {currentTurnNumber:00}  ·  SELECT SKILL";
                turnBannerText.color = ProgressionUi.Cyan;
                turnBannerShape.border = ProgressionUi.Cyan;
            }
            else
            {
                string otherName = isPvp ? "OPPONENT" : "ALLY";
                if (state != null && state.players != null)
                {
                    foreach (var p in state.players)
                        if (p.playerId == activeTurnPlayerId) { otherName = p.commanderName.ToUpperInvariant(); break; }
                }
                else if (isPvp && opponents != null && opponents.Length > 0 && opponents[0])
                {
                    otherName = opponents[0].displayName.Replace("[PVP] ", "").ToUpperInvariant();
                }
                else if (!isPvp && OnlineSquadPanel.LastLaunchedRoom?.members != null)
                {
                    foreach (var m in OnlineSquadPanel.LastLaunchedRoom.members)
                        if (m != null && m.playerId == activeTurnPlayerId) { otherName = m.commanderName.ToUpperInvariant(); break; }
                }
                Color amber = new Color(1f, .76f, .32f);
                turnBannerText.text = $"{(isPvp ? "OPPONENT'S TURN" : "ALLY'S TURN")}  ·  WAITING FOR {otherName}";
                turnBannerText.color = amber;
                turnBannerShape.border = amber;
            }
            turnBannerShape.SetVerticesDirty();
        }

        static UnityWebRequest PostJson(string url, string json)
        {
            var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST);
            req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.timeout = 12;
            return req;
        }

        static string EscapeJson(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", " ").Replace("\r", " ");
        }
    }
}
