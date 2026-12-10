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
            public bool left;
        }

        [Serializable]
        class ActionMetaDto
        {
            public int actionSeq;
            public string actorId;
            public string actorName;
            public string actorUnitId;
            public string actorRole;
            public int skillSlot;
            public string skillName;
            public int targetIndex;
            public string targetPlayerId;
        }

        [Serializable]
        public sealed class DomainStateDto
        {
            public bool active;
            public bool triggered;
            public bool resolved;
            public int winnersCount;
            public int totalCount;
            public int reportedCount;
            public int bossDamageApplied;
            public string summary;
            public int timeoutSeconds;
            public string[] participants;
        }

        [Serializable]
        public class RetryRequestDto
        {
            public bool active;
            public int requestId;
            public string requesterId;
            public string requesterName;
            public string[] pendingIds;
            public string[] declinedIds;
            public string[] acceptedIds;
            public string[] exitingPlayerIds;
            public bool allDeclined;
            public string returnRoomCode;
        }

        [Serializable]
        class BattleStateDto
        {
            public string code;
            public string mode;
            public string winner;
            public string winnerName;
            public string forfeitPlayerId;
            public string forfeitByName;
            public int seq;
            public bool allAdminDemo;
            public string activeTurnPlayerId;
            public int turnNumber;
            public bool aborted;
            public string abortedBy;
            public EnemyStateDto[] enemies;
            public PlayerStateDto[] players;
            public string[] feed;
            public ActionMetaDto lastAction;
            public DomainStateDto domain;
            public RetryRequestDto retryRequest;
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

        // Synchronized Co-op Boss Domain (Audition) bridge
        public static bool IsCoopOnline => activeInstance != null && !activeInstance.isPvp && !string.IsNullOrEmpty(activeInstance.roomCode);
        public static bool IsPvpMatch => activeInstance != null && activeInstance.isPvp && !string.IsNullOrEmpty(activeInstance.roomCode);
        public static bool PvpResultHandled { get; private set; }
        public static bool IsAllAdminCoopDemo => IsCoopOnline && activeInstance.isAllAdminCoopDemo;
        public static void TriggerLocalPvpForfeitExit()
        {
            if (activeInstance == null)
            {
                SortieSession.OnlineRoomCode = "";
                SortieSession.OnlineSquadCount = 1;
                GundamGame.Story.StoryArenaSession.Clear();
                if (!GundamGame.GameLoadingScreen.Load(GundamGame.Story.StoryStage.LobbyScenePath,
                        GundamGame.Loc.Get("loadscreen.lobby"), GundamGame.Loc.Get("loadscreen.lobbySub"), GundamGame.Loc.Get("loadscreen.tag.return")))
                    SceneManager.LoadSceneAsync(GundamGame.Story.StoryStage.LobbyScenePath);
                return;
            }
            if (activeInstance.localLeaving || activeInstance.remoteAbortExitTriggered) return;
            activeInstance.StartCoroutine(activeInstance.LocalPvpForfeitExitRoutine());
        }
        public static bool CoopDomainRunning { get; set; }
        public static bool CoopDomainResultSent { get; private set; }
        public static bool CoopDomainResultFailed { get; private set; }
        public static DomainStateDto LatestDomainState => activeInstance != null ? activeInstance.latestDomain : null;
        public static int AliveCoopParticipantCount
        {
            get
            {
                if (!activeInstance) return 1;
                string myId = CloudSyncClient.PlayerId;
                bool localDead = activeInstance.playerFighter && !activeInstance.playerFighter.IsAlive;
                var dom = activeInstance.latestDomain;
                if (dom != null && dom.active && dom.participants != null && dom.participants.Length > 0)
                {
                    int domAlive = 0;
                    foreach (var pid in dom.participants)
                        if (!string.IsNullOrEmpty(pid) && !(localDead && pid == myId)) domAlive++;
                    return domAlive;
                }
                if (activeInstance.latestBattle != null && activeInstance.latestBattle.players != null)
                {
                    int alive = 0;
                    foreach (var p in activeInstance.latestBattle.players)
                    {
                        if (p == null || p.left || !p.alive || p.hp <= 0) continue;
                        if (localDead && p.playerId == myId) continue;
                        alive++;
                    }
                    return alive;
                }
                return activeInstance.playerFighter && activeInstance.playerFighter.IsAlive ? 1 : 0;
            }
        }
        public static bool IsCoopRetryBusy => activeInstance != null && (activeInstance.retryVoteInFlight || activeInstance.retryExitTriggered);
        public static bool IsLocalPilotInDomain(DomainStateDto dom)
        {
            if (activeInstance && activeInstance.playerFighter && !activeInstance.playerFighter.IsAlive)
                return false;
            if (dom != null && dom.participants != null && dom.participants.Length > 0)
            {
                string myId = CloudSyncClient.PlayerId;
                foreach (var pid in dom.participants)
                    if (pid == myId) return true;
                return false;
            }
            return true;
        }
        public static event Action<DomainStateDto> DomainStartReceived;
        public static event Action<DomainStateDto> DomainResolvedReceived;
        public static event Action<string, bool> CoopRetryStatusChanged;

        public static void RequestCoopRetry()
        {
            if (!IsCoopOnline || activeInstance.retryVoteInFlight || activeInstance.retryExitTriggered) return;
            activeInstance.StartCoroutine(activeInstance.SendRetryRequestRoutine());
        }

        public static void SetCoopHudVisible(bool visible)
        {
            if (activeInstance && activeInstance.onlineHudCanvas)
                activeInstance.onlineHudCanvas.enabled = visible;
        }

        public static void NotifyCoopDomainStart(bool force = false, float triggerRatio = 0.50f)
        {
            if (!IsCoopOnline) return;
            activeInstance.StartCoroutine(activeInstance.SendDomainStartRoutine(force, triggerRatio));
        }

        public static void SubmitCoopDomainResult(bool won, int score, int mistakes)
        {
            if (!IsCoopOnline) return;
            CoopDomainResultSent = false;
            CoopDomainResultFailed = false;
            activeInstance.StartCoroutine(activeInstance.SendDomainResultRoutine(won, score, mistakes));
        }

        static OnlineBattleSync activeInstance;
        static readonly HttpClient abortHttpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(4) };

        public static void NotifyLocalLeaveBattle(bool waitBriefly = false)
        {
            if (!activeInstance || string.IsNullOrEmpty(activeInstance.roomCode)) return;
            if (activeInstance.localLeaving || activeInstance.remoteAbortExitTriggered || activeInstance.retryExitTriggered) return;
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
        // Stage this client actually loaded; the server refuses it if it is not the room's map.
        [NonSerialized] public string stageId;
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
        bool isAllAdminCoopDemo;
        bool coopStandaloneFallback;
        readonly HashSet<string> notifiedLeavers = new HashSet<string>();
        float lastBossActionSentAt = -10f;
        float nextPollAt;
        DomainStateDto latestDomain;
        BattleStateDto latestBattle;
        bool localDomainStartFired;
        bool localDomainResolvedFired;
        Canvas onlineHudCanvas;

        // Co-op Boss Victory & Retry Vote state
        bool squadVictoryReached;
        float squadVictoryAt;
        bool coopEndExitTriggered;
        bool retryVoteInFlight;
        bool retryExitTriggered;
        int votedRetryRequestId;
        int notifiedDeclinedRequestId;
        GameObject retryModalRoot;
        TMP_Text retryModalBody;
        Button retryAcceptButton, retryDeclineButton;
        TMP_FontAsset cachedHudFont;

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

            var launchedRoom = OnlineSquadPanel.LastLaunchedRoom;
            isAllAdminCoopDemo = !isPvp && launchedRoom != null && launchedRoom.allAdminDemo;
            BuildOnlineHud(font);
            UpdateTurnBanner(null);
            CloudSyncClient.RoomEventReceived += OnWsEvent;
            GundamGame.Challenge.ChallengeBossController.BossSkillStarted += OnLocalBossSkillStarted;
            StartCoroutine(InitBattleOnServerRoutine());
        }

        void OnApplicationQuit()
        {
            NotifyLocalLeaveBattle(waitBriefly: true);
        }

        void OnDestroy()
        {
            if (activeInstance == this) activeInstance = null;
            CoopDomainRunning = false;
            CoopDomainResultSent = false;
            CoopDomainResultFailed = false;
            IsPvpTurnLocked = false;
            PvpReactionActive = false;
            PvpCanDefend = false;
            PvpReactionRemaining = 0f;
            PvpIncomingMove = "";
            PvpIncomingAttacker = null;
            PvpResultHandled = false;
            CloudSyncClient.RoomEventReceived -= OnWsEvent;
            GundamGame.Challenge.ChallengeBossController.BossSkillStarted -= OnLocalBossSkillStarted;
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

        void OnLocalBossSkillStarted(int bossSlot, string bossSkillName)
        {
            if (isPvp || string.IsNullOrEmpty(roomCode)) return;
            lastBossActionSentAt = Time.unscaledTime;
            StartCoroutine(SendActionRoutine(bossSlot, bossSkillName, "BOSS"));
        }

        void OnPlayerImpact(DemoFighter fighter, int damage, bool armorBroken)
        {
            if (!fighter || fighter.IsApplyingRemoteSync) return;
            if (!isPvp && Time.unscaledTime - lastBossActionSentAt > 1.8f)
            {
                // Fallback when local pilot uses Extreme Gundam in Challenge (which doesn't run ChallengeBossController.Begin)
                lastBossActionSentAt = Time.unscaledTime;
                StartCoroutine(SendActionRoutine(0, "BOSS STRIKE", "BOSS"));
            }
            StartCoroutine(SendSelfSyncRoutine());
        }

        void Update()
        {
            if (clashBannerGroup)
            {
                float goal = Time.unscaledTime < clashBannerUntil ? 1f : 0f;
                clashBannerGroup.alpha = Mathf.MoveTowards(clashBannerGroup.alpha, goal, Time.unscaledDeltaTime * 6f);
            }

            if (!isPvp && package && !package.Victory && !CoopDomainRunning && !retryExitTriggered)
            {
                bool allOpponentsDown = opponents != null && opponents.Length > 0 && Array.TrueForAll(opponents, e => !e || !e.IsAlive);
                if (squadVictoryReached && (!package.Cinematic || Time.unscaledTime - squadVictoryAt >= 1.2f))
                    package.ForceOnlineVictory = true;
                else if (allOpponentsDown && !package.Cinematic)
                    package.ForceOnlineVictory = true;
            }

            if (isTurnSynced && package && !CoopDomainRunning)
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

            if (!initialized || coopStandaloneFallback || string.IsNullOrEmpty(roomCode)) return;
            if (Time.unscaledTime >= nextPollAt)
            {
                bool domainActive = CoopDomainRunning || (latestDomain != null && latestDomain.active);
                nextPollAt = Time.unscaledTime + (domainActive ? 0.75f : (isTurnSynced ? 1.0f : 2.5f));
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
            latestBattle = state;
            if (!isPvp) isAllAdminCoopDemo = state.allAdminDemo;
            if (state.aborted && isPvp && !localLeaving && !remoteAbortExitTriggered)
            {
                bool alreadyFinishedKo = package && (package.Victory || package.Defeat) && string.IsNullOrEmpty(state.forfeitPlayerId);
                if (alreadyFinishedKo) return;
                RefreshHud(state);
                StartCoroutine(RemoteAbortReturnToLobbyRoutine(state.abortedBy, state));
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

                // Sync teammate ally 3D Gundams' knocked-out / left state
                int remainingAliveCount = 0;
                if (state.players != null)
                {
                    foreach (var p in state.players)
                    {
                        if (!p.left && p.alive && p.hp > 0) remainingAliveCount++;
                        if (p.playerId == myId)
                        {
                            // Apply server-authoritative personal HP penalty once Co-op Domain resolves
                            if (state.domain != null && state.domain.resolved && !localDomainResolvedFired && playerFighter && p.hp >= 0 && playerFighter.Health != p.hp)
                                playerFighter.ApplyRemoteSync(p.hp, p.armor, Mathf.Max(0, playerFighter.Health - p.hp), false);
                            continue;
                        }
                        if (p.left && notifiedLeavers.Add(p.playerId))
                        {
                            string leftName = string.IsNullOrWhiteSpace(p.commanderName) ? "ĐỒNG ĐỘI" : p.commanderName.ToUpperInvariant();
                            if (playerFighter && playerFighter.IsAlive)
                                ShowClashBanner($"{leftName} ĐÃ RỜI TRẬN  ·  TIẾP TỤC CHIẾN ĐẤU!", false);
                            if (allyActors.TryGetValue(p.playerId, out var leftAlly) && leftAlly)
                                leftAlly.gameObject.SetActive(false);
                        }
                        else if (allyActors.TryGetValue(p.playerId, out var ally) && ally)
                        {
                            ally.ApplyRemoteSync(p.hp, p.armor, 0, false);
                        }
                    }
                }
                if (isTurnSynced && remainingAliveCount <= 1 && playerFighter && playerFighter.IsAlive)
                {
                    // Last pilot standing in Co-op: never stall waiting for a departed/down teammate
                    IsPvpTurnLocked = false;
                    awaitingTurnFlip = false;
                    if (package && !CoopDomainRunning) package.SetEnemiesFrozenForTest(false);
                }

                // Synchronized Co-op Boss Domain (Audition 50% HP) state notifications
                if (state.domain != null)
                {
                    latestDomain = state.domain;
                    if (state.domain.active && !localDomainStartFired)
                    {
                        localDomainStartFired = true;
                        DomainStartReceived?.Invoke(state.domain);
                    }
                    if (state.domain.resolved && !localDomainResolvedFired)
                    {
                        localDomainResolvedFired = true;
                        if (!string.IsNullOrEmpty(state.domain.summary))
                            ShowClashBanner(state.domain.summary, state.domain.winnersCount == 0);
                        DomainResolvedReceived?.Invoke(state.domain);
                    }
                }

                if (string.Equals(state.winner, "SQUAD_VICTORY", StringComparison.OrdinalIgnoreCase))
                {
                    if (!squadVictoryReached)
                    {
                        squadVictoryReached = true;
                        squadVictoryAt = Time.unscaledTime;
                    }
                    IsPvpTurnLocked = true;
                    HideRetryVoteModal();
                    if (opponents != null)
                    {
                        foreach (var boss in opponents)
                            if (boss && boss.IsAlive) boss.ApplyRemoteSync(0, 0f, 0, true);
                    }
                }
                else
                {
                    bool localDead = !playerFighter || !playerFighter.IsAlive;
                    bool isSquadDefeat = string.Equals(state.winner, "SQUAD_DEFEAT", StringComparison.OrdinalIgnoreCase);
                    bool zeroSurvivors = remainingAliveCount == 0 && initialized && state.players != null && state.players.Length > 0;
                    if (localDead && !squadVictoryReached && !coopEndExitTriggered && !retryExitTriggered && !localLeaving && (isSquadDefeat || state.aborted || zeroSurvivors))
                    {
                        string title = state.aborted && !string.IsNullOrWhiteSpace(state.abortedBy)
                            ? "TRẬN ĐẤU KẾT THÚC"
                            : "ĐỘI HÌNH THẤT BẠI";
                        string body = state.aborted && !string.IsNullOrWhiteSpace(state.abortedBy)
                            ? $"Đồng đội <color=#FF9E64><b>{state.abortedBy.Trim().ToUpperInvariant()}</b></color> đã rời trận — Không còn ai chiến đấu!\nCả đội sẽ tự động thoát ra Sảnh chính."
                            : "Toàn bộ đồng đội đã bị hạ gục trước Boss!\nĐang tự động đưa cả đội thoát ra Sảnh chính...";
                        StartCoroutine(CoopEndToLobbyForSpectatorRoutine(title, body));
                        RefreshHud(state);
                        return;
                    }
                }

                // Co-op Boss Retry Vote handling (when 1 fallen pilot requests "CHƠI LẠI")
                HandleRetryVoteState(state.retryRequest, myId);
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

            // Boss counter-attack in Online Challenge Co-op: replay the Boss's 100% authentic animation & VFX at the targeted Ally!
            if (string.Equals(act.actorRole, "BOSS", StringComparison.OrdinalIgnoreCase))
            {
                if (isPvp || opponents == null || opponents.Length == 0) return;
                GundamGame.Challenge.ChallengeBossController bossCtrl = null;
                foreach (var o in opponents)
                {
                    if (o && o.IsAlive && o.TryGetComponent<GundamGame.Challenge.ChallengeBossController>(out var cb))
                    { bossCtrl = cb; break; }
                }
                if (bossCtrl && allyActors.TryGetValue(act.actorId, out var targetedAlly) && targetedAlly)
                {
                    bossCtrl.PlayRemoteVisualSkill(act.skillSlot, targetedAlly);
                    string bossName = bossCtrl.definition ? bossCtrl.definition.displayName.ToUpperInvariant() : "BOSS";
                    string sk = string.IsNullOrEmpty(act.skillName) ? "BOSS ATTACK" : act.skillName.ToUpperInvariant();
                    string victim = string.IsNullOrEmpty(act.actorName) ? "ALLY" : act.actorName.ToUpperInvariant();
                    ShowClashBanner($"{bossName}  ·  {sk}  →  {victim}", true);
                }
                return;
            }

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

            DemoFighter[] allTargets = isPvp
                ? (playerFighter ? new[] { playerFighter } : Array.Empty<DemoFighter>())
                : opponents;

            if (motion)
                motion.PlayAuthenticSkill(act.skillSlot, isSelfBuff ? null : target, allTargets);

            string label = $"{(string.IsNullOrEmpty(act.actorName) ? "PILOT" : act.actorName.ToUpperInvariant())}  ·  {(string.IsNullOrEmpty(act.skillName) ? "SKILL" : act.skillName.ToUpperInvariant())}";
            ShowClashBanner(label, isPvp && !isSelfBuff);
        }

        IEnumerator PlayRemoteAttackVisual(DemoFighter attacker, DemoFighter target, string actorName, string skillName, int damage, bool hostile, int skillSlot = -1, string actorUnitId = "")
        {
            ShowClashBanner($"{(string.IsNullOrEmpty(actorName) ? "PILOT" : actorName.ToUpperInvariant())}  ·  {(string.IsNullOrEmpty(skillName) ? "BEAM STRIKE" : skillName.ToUpperInvariant())}   (-{damage} HP)", hostile);
            if (!attacker || !target) yield break;

            var motion = attacker.GetComponent<MechaIdleMotion>();
            if (motion && motion.IsPlayingSkill)
            {
                // 100% authentic local skill animation + authentic VFX are already playing from /battle/action!
                yield break;
            }

            // Fallback if hit arrived before /battle/action: trigger the exact same authentic local skill presentation!
            int resolvedSlot = skillSlot >= 0 ? skillSlot : (damage >= 240 ? 3 : (damage >= 140 ? 2 : 0));
            DemoFighter[] allTargets = isPvp
                ? (playerFighter ? new[] { playerFighter } : Array.Empty<DemoFighter>())
                : opponents;
            if (motion)
                motion.PlayAuthenticSkill(resolvedSlot, target, allTargets);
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
                             $"\"maxHp\":{Mathf.Max(1, playerFighter.maxHealth)},\"maxArmor\":{Mathf.Max(0, playerFighter.maxArmor)},\"enemies\":{enemiesJson}," +
                             $"\"stageId\":\"{(isPvp ? "" : EscapeJson(stageId ?? ""))}\"}}";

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
                    hudFeed.text = $"ONLINE BATTLE CONNECTION ERROR ({req.responseCode}) — CHECK YOUR CONNECTION";
                }
            }
            initialized = true;
            nextPollAt = Time.unscaledTime + (isPvp ? 1.25f : 2.5f);
        }

        IEnumerator SendActionRoutine(int skillSlot, string skillName, string actorRole = "PLAYER")
        {
            if (string.IsNullOrEmpty(roomCode)) yield break;
            int targetIdx = 0;
            string targetPid = isPvp && pvpTargetPlayerIds.Length > 0 ? (pvpTargetPlayerIds[0] ?? "") : "";
            string url = CloudSyncClient.BaseUrl + "/api/rooms/" + UnityWebRequest.EscapeURL(roomCode) + "/battle/action";
            string payload = $"{{\"playerId\":\"{EscapeJson(CloudSyncClient.PlayerId)}\",\"commanderName\":\"{EscapeJson(PlayerProgress.CommanderName)}\"," +
                             $"\"unitId\":\"{EscapeJson(PlayerSelectionData.EquippedId)}\",\"actorRole\":\"{EscapeJson(actorRole)}\",\"skillSlot\":{skillSlot}," +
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
                    if (isPvp) StartCoroutine(RemoteAbortReturnToLobbyRoutine("ĐỐI THỦ", null));
                    else if ((!playerFighter || !playerFighter.IsAlive) && !squadVictoryReached && !coopEndExitTriggered && !retryExitTriggered)
                        StartCoroutine(CoopEndToLobbyForSpectatorRoutine("TRẬN ĐẤU KẾT THÚC", "Đồng đội đã rời phòng — Không còn người chiến đấu!\nCả đội sẽ thoát ra Sảnh chính."));
                    else SwitchCoopToLocalSolo();
                }
                else if (hudFeed)
                {
                    hudFeed.text = $"ONLINE BATTLE CONNECTION ERROR ({req.responseCode}) — CHECK YOUR CONNECTION";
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

        IEnumerator SendDomainStartRoutine(bool force, float triggerRatio)
        {
            if (string.IsNullOrEmpty(roomCode)) yield break;
            // Wait briefly for /battle/init to register Boss enemies on server before triggering Co-op Audition
            float waitInitUntil = Time.unscaledTime + 3.0f;
            while (!initialized && Time.unscaledTime < waitInitUntil)
                yield return null;

            string url = CloudSyncClient.BaseUrl + "/api/rooms/" + UnityWebRequest.EscapeURL(roomCode) + "/battle/domain/start";
            string payload = $"{{\"playerId\":\"{EscapeJson(CloudSyncClient.PlayerId)}\",\"force\":{(force ? "true" : "false")},\"triggerRatio\":{triggerRatio.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)}}}";
            for (int attempt = 0; attempt < 2; attempt++)
            {
                using (var req = PostJson(url, payload))
                {
                    yield return req.SendWebRequest();
                    if (req.result == UnityWebRequest.Result.Success)
                    {
                        var env = JsonUtility.FromJson<BattleSyncEnvelope>(req.downloadHandler.text);
                        if (env != null && env.battle != null)
                            ApplyServerBattleState(env.battle, null);
                        if (latestDomain != null && (latestDomain.active || latestDomain.triggered))
                            yield break;
                    }
                    else
                    {
                        Debug.LogWarning($"[OnlineBattleSync] domain/start attempt {attempt + 1} failed: HTTP {req.responseCode} {req.error}");
                    }
                }
                if (attempt == 0) yield return new WaitForSecondsRealtime(0.6f);
            }
        }

        IEnumerator SendDomainResultRoutine(bool won, int score, int mistakes)
        {
            if (string.IsNullOrEmpty(roomCode))
            {
                CoopDomainResultFailed = true;
                CoopDomainResultSent = true;
                yield break;
            }
            string url = CloudSyncClient.BaseUrl + "/api/rooms/" + UnityWebRequest.EscapeURL(roomCode) + "/battle/domain/result";
            string payload = $"{{\"playerId\":\"{EscapeJson(CloudSyncClient.PlayerId)}\",\"won\":{(won ? "true" : "false")},\"score\":{Mathf.Max(0, score)},\"mistakes\":{Mathf.Max(0, mistakes)}}}";
            using (var req = PostJson(url, payload))
            {
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    var env = JsonUtility.FromJson<BattleSyncEnvelope>(req.downloadHandler.text);
                    if (env != null && env.battle != null)
                        ApplyServerBattleState(env.battle, null);
                    CoopDomainResultFailed = false;
                }
                else
                {
                    CoopDomainResultFailed = true;
                }
                CoopDomainResultSent = true;
            }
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
                    if (isPvp) StartCoroutine(RemoteAbortReturnToLobbyRoutine("ĐỐI THỦ", null));
                    else if ((!playerFighter || !playerFighter.IsAlive) && !squadVictoryReached && !coopEndExitTriggered && !retryExitTriggered)
                        StartCoroutine(CoopEndToLobbyForSpectatorRoutine("TRẬN ĐẤU KẾT THÚC", "Đồng đội đã rời phòng — Không còn người chiến đấu!\nCả đội sẽ thoát ra Sảnh chính."));
                    else SwitchCoopToLocalSolo();
                }
                else if (hudFeed)
                {
                    hudFeed.text = $"ONLINE BATTLE CONNECTION ERROR ({req.responseCode}) — CHECK YOUR CONNECTION";
                }
            }
        }

        void SwitchCoopToLocalSolo()
        {
            if (coopStandaloneFallback) return;
            coopStandaloneFallback = true;
            IsPvpTurnLocked = false;
            awaitingTurnFlip = false;
            if (package && !CoopDomainRunning) package.SetEnemiesFrozenForTest(false);
            ShowClashBanner("ĐỒNG ĐỘI ĐÃ RỜI PHÒNG  ·  TIẾP TỤC CHIẾN ĐẤU!", false);
            if (hudFeed) hudFeed.text = "ĐỒNG ĐỘI ĐÃ RỜI PHÒNG — BẠN TIẾP TỤC ĐÁNH BOSS ĐỘC LẬP";
        }

        GameObject pvpResultModalRoot;
        TMP_Text pvpResultModalCountdown;

        IEnumerator LocalPvpForfeitExitRoutine()
        {
            if (localLeaving || remoteAbortExitTriggered) yield break;
            localLeaving = true;
            remoteAbortExitTriggered = true;
            PvpResultHandled = true;
            IsPvpTurnLocked = true;
            PvpReactionActive = false;
            PvpCanDefend = false;
            if (package) package.SetEnemiesFrozenForTest(true);
            GundamBgmManager.PlayStinger(BgmState.Defeat);

            ShowPvpExitResultCard(
                won: false,
                titleText: "THẤT BẠI — XỬ THUA PVP",
                bodyText: "Bạn đã thoát khỏi trận đấu Solo PvP 1v1 giữa chừng.\nTheo luật đấu trường, bạn bị <color=#FF7878><b>XỬ THUA</b></color> và đối thủ được <color=#5CE1FF><b>XỬ THẮNG</b></color>.",
                countdownSeconds: 1.8f,
                allowImmediateClick: true);

            if (!string.IsNullOrEmpty(roomCode))
            {
                string url = CloudSyncClient.BaseUrl + "/api/rooms/" + UnityWebRequest.EscapeURL(roomCode) + "/battle/abort";
                string payload = $"{{\"playerId\":\"{EscapeJson(CloudSyncClient.PlayerId)}\",\"commanderName\":\"{EscapeJson(PlayerProgress.CommanderName)}\"}}";
                using (var req = PostJson(url, payload))
                {
                    req.timeout = 4;
                    yield return req.SendWebRequest();
                }
            }

            float wait = 1.6f;
            while (wait > 0f && !pvpExitStarted)
            {
                if (pvpResultModalCountdown)
                    pvpResultModalCountdown.text = $"ĐANG THOÁT RA SẢNH SAU {Mathf.Max(1, Mathf.CeilToInt(wait))}s...";
                wait -= Time.unscaledDeltaTime;
                yield return null;
            }
            ExitPvpToLobbyNow();
        }

        IEnumerator RemoteAbortReturnToLobbyRoutine(string who, BattleStateDto state)
        {
            if (remoteAbortExitTriggered) yield break;
            remoteAbortExitTriggered = true;
            PvpResultHandled = true;
            IsPvpTurnLocked = true;
            PvpReactionActive = false;
            PvpCanDefend = false;
            if (package) package.SetEnemiesFrozenForTest(true);

            string myId = CloudSyncClient.PlayerId;
            bool iWonByForfeit = state == null
                || string.Equals(state.winner, "PVP:" + myId, StringComparison.OrdinalIgnoreCase)
                || string.IsNullOrEmpty(state.forfeitPlayerId)
                || state.forfeitPlayerId != myId;

            string leaverName = !string.IsNullOrWhiteSpace(state?.forfeitByName) ? state.forfeitByName
                : (string.IsNullOrWhiteSpace(who) ? "ĐỐI THỦ" : who);
            string pilot = leaverName.Trim().ToUpperInvariant();

            if (iWonByForfeit && opponents != null)
            {
                foreach (var opp in opponents)
                    if (opp && opp.IsAlive) opp.ApplyRemoteSync(0, 0f, 0, true);
            }

            string msg = iWonByForfeit
                ? $"{pilot} RỜI TRẬN (XỬ THUA)  ·  BẠN XỬ THẮNG PVP!"
                : $"{pilot} ĐÃ RỜI TRẬN  ·  ĐANG THOÁT RA SẢNH...";
            if (turnBannerText && turnBannerShape)
            {
                Color c = iWonByForfeit ? new Color(.35f, .95f, .66f) : new Color(1f, .42f, .42f);
                turnBannerText.text = msg;
                turnBannerText.color = c;
                turnBannerShape.border = c;
                turnBannerShape.SetVerticesDirty();
            }
            ShowClashBanner(msg, !iWonByForfeit);
            if (hudFeed) hudFeed.text = msg;

            if (iWonByForfeit)
            {
                GundamBgmManager.PlayStinger(BgmState.Victory);
                int credits = SortieSession.Reward(1600);
                int cores = SortieSession.Reward(3);
                string runId = "pvp_" + roomCode + "_" + myId;
                bool rewarded = !SortieSession.Practice && PlayerProgress.AwardVictory(credits, cores, runId);
                if (rewarded)
                    CloudSyncClient.ReportVictory("PVP", credits, cores, runId);
                string rewardLine = rewarded
                    ? $"\n\n<color=#FFD166><b>PHẦN THƯỞNG:  +{credits:N0} CREDITS   /   +{cores} F-CORE</b></color>"
                    : "";
                ShowPvpExitResultCard(
                    won: true,
                    titleText: "CHIẾN THẮNG — XỬ THẮNG PVP!",
                    bodyText: $"Đối thủ <color=#FF9E64><b>{pilot}</b></color> đã thoát trận giữa chừng (bị XỬ THUA).\nBạn giành <color=#5CE1FF><b>CHIẾN THẮNG</b></color> trận đấu Solo PvP 1v1!{rewardLine}",
                    countdownSeconds: 3.2f,
                    allowImmediateClick: true);
            }
            else
            {
                GundamBgmManager.PlayStinger(BgmState.Defeat);
                ShowPvpExitResultCard(
                    won: false,
                    titleText: "THẤT BẠI — XỬ THUA PVP",
                    bodyText: "Bạn bị xử thua do thoát trận PvP 1v1.\nĐang đưa cả 2 về Sảnh chính...",
                    countdownSeconds: 2.0f,
                    allowImmediateClick: true);
            }

            float remain = iWonByForfeit ? 3.2f : 2.0f;
            while (remain > 0f && !pvpExitStarted)
            {
                if (pvpResultModalCountdown)
                    pvpResultModalCountdown.text = $"TỰ ĐỘNG THOÁT RA SẢNH SAU {Mathf.Max(1, Mathf.CeilToInt(remain))}s...";
                remain -= Time.unscaledDeltaTime;
                yield return null;
            }
            ExitPvpToLobbyNow();
        }

        bool pvpExitStarted;

        void ShowPvpExitResultCard(bool won, string titleText, string bodyText, float countdownSeconds, bool allowImmediateClick)
        {
            if (pvpResultModalRoot)
            {
                pvpResultModalRoot.SetActive(false);
                Destroy(pvpResultModalRoot);
            }
            var modalCanvasGo = new GameObject("PvP Forfeit Result Modal", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            modalCanvasGo.transform.SetParent(transform, false);
            var canvas = modalCanvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 225;
            var scaler = modalCanvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = .5f;
            pvpResultModalRoot = modalCanvasGo;

            var font = cachedHudFont ? cachedHudFont : Resources.FindObjectsOfTypeAll<TMP_FontAsset>()[0];
            Color accentCol = won ? new Color(.35f, .95f, .66f, 1f) : new Color(1f, .42f, .44f, 1f);

            var shade = ProgressionUi.Shape("Shade", modalCanvasGo.transform, 0, 0, 1920, 1080, new Color(.006f, .016f, .034f, .86f), Color.clear);
            shade.geometry = LobbyShape.Geometry.Box;
            shade.raycastTarget = true;

            var card = ProgressionUi.Shape("Card", modalCanvasGo.transform, 480, 290, 960, 500,
                new Color(.016f, .048f, .082f, .99f), accentCol);
            card.geometry = LobbyShape.Geometry.Panel;
            card.cut = 22f;
            card.thickness = 2.2f;
            card.raycastTarget = true;

            var accent = ProgressionUi.Shape("Accent", card.transform, 28, 8, 260, 5, accentCol, Color.clear);
            accent.geometry = LobbyShape.Geometry.Box;

            var title = ProgressionUi.Text("Title", titleText, card.transform, font, 40, 34, 880, 66, 38, accentCol);
            title.alignment = TextAlignmentOptions.Center;
            title.fontStyle = FontStyles.Bold;
            title.enableAutoSizing = true;
            title.fontSizeMin = 22;
            title.fontSizeMax = 38;

            var body = ProgressionUi.Text("Body", bodyText, card.transform, font, 52, 118, 856, 210, 25, Color.white);
            body.alignment = TextAlignmentOptions.Center;
            body.textWrappingMode = TextWrappingModes.Normal;
            body.enableAutoSizing = true;
            body.fontSizeMin = 17;
            body.fontSizeMax = 26;

            pvpResultModalCountdown = ProgressionUi.Text("Countdown",
                $"TỰ ĐỘNG THOÁT RA SẢNH SAU {Mathf.Max(1, Mathf.CeilToInt(countdownSeconds))}s...",
                card.transform, font, 60, 336, 840, 36, 20, ProgressionUi.Cyan);
            pvpResultModalCountdown.alignment = TextAlignmentOptions.Center;
            pvpResultModalCountdown.fontStyle = FontStyles.Bold;

            if (allowImmediateClick)
            {
                MakeRetryModalButton(card.transform, font, "VỀ SẢNH NGAY", 320, 392, 320, 74,
                    won ? new Color(.06f, .36f, .48f) : new Color(.30f, .09f, .12f),
                    accentCol, ExitPvpToLobbyNow);
            }
        }

        IEnumerator CoopEndToLobbyForSpectatorRoutine(string titleText, string bodyText)
        {
            if (coopEndExitTriggered || retryExitTriggered) yield break;
            coopEndExitTriggered = true;
            PvpResultHandled = true;
            HideRetryVoteModal();
            IsPvpTurnLocked = true;
            PvpReactionActive = false;
            PvpCanDefend = false;
            if (package) package.SetEnemiesFrozenForTest(true);
            GundamBgmManager.PlayStinger(BgmState.Defeat);

            ShowPvpExitResultCard(
                won: false,
                titleText: titleText,
                bodyText: bodyText,
                countdownSeconds: 3.0f,
                allowImmediateClick: true);

            NotifyLocalLeaveBattle(false);
            float remain = 3.0f;
            while (remain > 0f && !pvpExitStarted)
            {
                if (pvpResultModalCountdown)
                    pvpResultModalCountdown.text = $"TỰ ĐỘNG THOÁT RA SẢNH SAU {Mathf.Max(1, Mathf.CeilToInt(remain))}s...";
                remain -= Time.unscaledDeltaTime;
                yield return null;
            }
            ExitPvpToLobbyNow();
        }

        void ExitPvpToLobbyNow()
        {
            if (pvpExitStarted) return;
            pvpExitStarted = true;
            SortieSession.OnlineRoomCode = "";
            SortieSession.OnlineSquadCount = 1;
            GundamGame.Story.StoryArenaSession.Clear();
            GundamBgmManager.ClearBattleModifiers();
            GundamBgmManager.SetState(BgmState.Lobby, 1.1f);
            Time.timeScale = 1f;
            if (!GundamGame.GameLoadingScreen.Load(GundamGame.Story.StoryStage.LobbyScenePath,
                    GundamGame.Loc.Get("loadscreen.lobby"),
                    GundamGame.Loc.Get("loadscreen.lobbySub"),
                    GundamGame.Loc.Get("loadscreen.tag.return")))
                SceneManager.LoadSceneAsync(GundamGame.Story.StoryStage.LobbyScenePath);
        }

        void BuildOnlineHud(TMP_FontAsset font)
        {
            if (!font) font = Resources.FindObjectsOfTypeAll<TMP_FontAsset>()[0];
            if (!font) return;
            cachedHudFont = AuthSession.FindVietnameseFont(font) ?? font;

            var canvasGo = new GameObject("Online Battle Sync HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            onlineHudCanvas = canvas;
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
            float panelY = (!isPvp && SortieSession.IsChallenge) ? 164f : 96f;
            var panel = ProgressionUi.Shape("Online Panel", canvasGo.transform, 1510, panelY, 386, panelH,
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

            hudFeed = ProgressionUi.Text("Live Feed", "PLAYING LIVE ONLINE", panel.transform, font, 14, feedY + 6, 358, 44, 13, new Color(1f, .80f, .40f));
            hudFeed.textWrappingMode = TextWrappingModes.Normal;
            hudFeed.enableAutoSizing = false;
        }

        void HandleRetryVoteState(RetryRequestDto retry, string myId)
        {
            if (isPvp || retry == null) return;
            if (retry.exitingPlayerIds != null && Array.IndexOf(retry.exitingPlayerIds, myId) >= 0)
            {
                if (!retryExitTriggered)
                    StartCoroutine(ExitTogetherForRetryRoutine(retry.requesterName, retry.returnRoomCode));
                return;
            }

            if (retry.active && !string.IsNullOrEmpty(retry.requesterId) && retry.requesterId != myId && !localLeaving && !retryExitTriggered)
            {
                bool alreadyDeclined = retry.declinedIds != null && Array.IndexOf(retry.declinedIds, myId) >= 0;
                if (alreadyDeclined || votedRetryRequestId == retry.requestId)
                {
                    HideRetryVoteModal();
                    return;
                }
                ShowRetryVoteModal(retry.requestId, retry.requesterName);
                return;
            }

            HideRetryVoteModal();
            if (retry.requesterId == myId && retry.allDeclined && notifiedDeclinedRequestId != retry.requestId)
            {
                notifiedDeclinedRequestId = retry.requestId;
                CoopRetryStatusChanged?.Invoke("ĐỒNG ĐỘI TỪ CHỐI CHƠI LẠI!\nBạn có thể bấm VỀ SẢNH hoặc gửi lại yêu cầu.", true);
            }
        }

        void EnsureRetryVoteModal()
        {
            if (retryModalRoot) return;
            var modalCanvasGo = new GameObject("Coop Retry Vote Modal", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            modalCanvasGo.transform.SetParent(transform, false);
            var canvas = modalCanvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 220;
            var scaler = modalCanvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = .5f;

            retryModalRoot = modalCanvasGo;
            var font = cachedHudFont ? cachedHudFont : Resources.FindObjectsOfTypeAll<TMP_FontAsset>()[0];

            var shade = ProgressionUi.Shape("Shade", modalCanvasGo.transform, 0, 0, 1920, 1080, new Color(.006f, .016f, .034f, .82f), Color.clear);
            shade.geometry = LobbyShape.Geometry.Box;
            shade.raycastTarget = true;

            var card = ProgressionUi.Shape("Card", modalCanvasGo.transform, 520, 320, 880, 440,
                new Color(.016f, .048f, .082f, .98f), new Color(1f, .76f, .32f, .95f));
            card.geometry = LobbyShape.Geometry.Panel;
            card.cut = 22f;
            card.thickness = 2f;
            card.raycastTarget = true;

            var accent = ProgressionUi.Shape("Accent", card.transform, 28, 8, 220, 5, ProgressionUi.Cyan, Color.clear);
            accent.geometry = LobbyShape.Geometry.Box;

            var title = ProgressionUi.Text("Title", "YÊU CẦU CHƠI LẠI CÙNG ĐỒNG ĐỘI", card.transform, font, 40, 34, 800, 56, 34, new Color(1f, .82f, .38f));
            title.alignment = TextAlignmentOptions.Center;
            title.fontStyle = FontStyles.Bold;
            title.enableAutoSizing = true;
            title.fontSizeMin = 20;
            title.fontSizeMax = 34;

            retryModalBody = ProgressionUi.Text("Body", "", card.transform, font, 48, 108, 784, 175, 25, Color.white);
            retryModalBody.alignment = TextAlignmentOptions.Center;
            retryModalBody.textWrappingMode = TextWrappingModes.Normal;
            retryModalBody.enableAutoSizing = true;
            retryModalBody.fontSizeMin = 17;
            retryModalBody.fontSizeMax = 26;

            retryAcceptButton = MakeRetryModalButton(card.transform, font, "ĐỒNG Ý · THOÁT CÙNG ĐỘI", 56, 316, 366, 84,
                new Color(.06f, .36f, .48f), ProgressionUi.Cyan, () => SubmitRetryVote(true));
            retryDeclineButton = MakeRetryModalButton(card.transform, font, "Ở LẠI · TIẾP TỤC ĐÁNH", 458, 316, 366, 84,
                new Color(.05f, .10f, .16f), new Color(.35f, .52f, .64f), () => SubmitRetryVote(false));

            retryModalRoot.SetActive(false);
        }

        Button MakeRetryModalButton(Transform parent, TMP_FontAsset font, string label, float x, float y, float w, float h, Color fill, Color border, Action onClick)
        {
            var shape = ProgressionUi.Shape(label, parent, x, y, w, h, fill, border);
            shape.geometry = LobbyShape.Geometry.Panel;
            shape.cut = 12f;
            shape.thickness = 1.6f;
            shape.raycastTarget = true;
            var btn = shape.gameObject.AddComponent<Button>();
            btn.targetGraphic = shape;
            btn.onClick.AddListener(() => onClick?.Invoke());
            var txt = ProgressionUi.Text("Label", label, shape.transform, font, 14, 6, w - 28f, h - 12f, 22, Color.white);
            txt.alignment = TextAlignmentOptions.Center;
            txt.fontStyle = FontStyles.Bold;
            txt.enableAutoSizing = true;
            txt.fontSizeMin = 14;
            txt.fontSizeMax = 22;
            return btn;
        }

        void ShowRetryVoteModal(int requestId, string requesterName)
        {
            EnsureRetryVoteModal();
            if (!retryModalRoot) return;
            string who = string.IsNullOrWhiteSpace(requesterName) ? "ĐỒNG ĐỘI" : requesterName.Trim().ToUpperInvariant();
            if (retryModalBody)
            {
                retryModalBody.text = $"Người chơi <color=#5CE1FF><b>{who}</b></color> đã bị hạ và muốn CHƠI LẠI!\n\nBạn có đồng ý thoát ra khỏi trận cùng {who} không?\n<size=19><color=#9AB8C8>(Nếu ĐỒNG Ý, bạn và {who} sẽ cùng thoát ra Sảnh)</color></size>";
            }
            if (retryAcceptButton) retryAcceptButton.interactable = !retryVoteInFlight;
            if (retryDeclineButton) retryDeclineButton.interactable = !retryVoteInFlight;
            retryModalRoot.SetActive(true);
            activePromptRequestId = requestId;
        }

        int activePromptRequestId;

        void HideRetryVoteModal()
        {
            if (retryModalRoot && retryModalRoot.activeSelf)
                retryModalRoot.SetActive(false);
        }

        void SubmitRetryVote(bool accept)
        {
            if (retryVoteInFlight || retryExitTriggered) return;
            votedRetryRequestId = activePromptRequestId;
            if (retryAcceptButton) retryAcceptButton.interactable = false;
            if (retryDeclineButton) retryDeclineButton.interactable = false;
            StartCoroutine(SendRetryRespondRoutine(accept));
        }

        IEnumerator SendRetryRequestRoutine()
        {
            if (string.IsNullOrEmpty(roomCode)) yield break;
            retryVoteInFlight = true;
            string url = CloudSyncClient.BaseUrl + "/api/rooms/" + UnityWebRequest.EscapeURL(roomCode) + "/battle/retry/request";
            string payload = $"{{\"playerId\":\"{EscapeJson(CloudSyncClient.PlayerId)}\",\"commanderName\":\"{EscapeJson(PlayerProgress.CommanderName)}\"}}";
            using (var req = PostJson(url, payload))
            {
                yield return req.SendWebRequest();
                retryVoteInFlight = false;
                if (req.result == UnityWebRequest.Result.Success)
                {
                    var env = JsonUtility.FromJson<BattleSyncEnvelope>(req.downloadHandler.text);
                    if (env != null && env.battle != null)
                        ApplyServerBattleState(env.battle, null);
                }
                else
                {
                    CoopRetryStatusChanged?.Invoke($"Gửi yêu cầu chơi lại thất bại ({req.responseCode}). Vui lòng thử lại hoặc bấm VỀ SẢNH!", true);
                }
            }
        }

        IEnumerator SendRetryRespondRoutine(bool accept)
        {
            if (string.IsNullOrEmpty(roomCode)) yield break;
            retryVoteInFlight = true;
            string url = CloudSyncClient.BaseUrl + "/api/rooms/" + UnityWebRequest.EscapeURL(roomCode) + "/battle/retry/respond";
            string payload = $"{{\"playerId\":\"{EscapeJson(CloudSyncClient.PlayerId)}\",\"accept\":{(accept ? "true" : "false")}}}";
            using (var req = PostJson(url, payload))
            {
                yield return req.SendWebRequest();
                retryVoteInFlight = false;
                HideRetryVoteModal();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    var env = JsonUtility.FromJson<BattleSyncEnvelope>(req.downloadHandler.text);
                    if (env != null && env.battle != null)
                        ApplyServerBattleState(env.battle, null);
                }
            }
        }

        IEnumerator ExitTogetherForRetryRoutine(string requesterName, string returnRoomCode)
        {
            if (retryExitTriggered) yield break;
            retryExitTriggered = true;
            HideRetryVoteModal();
            IsPvpTurnLocked = true;
            PvpReactionActive = false;
            PvpCanDefend = false;
            if (package) package.SetEnemiesFrozenForTest(true);

            string targetRoom = !string.IsNullOrEmpty(returnRoomCode) ? returnRoomCode : roomCode;
            string roomMode = latestBattle != null && !string.IsNullOrEmpty(latestBattle.mode)
                ? latestBattle.mode
                : (SortieSession.IsChallenge ? "CHALLENGE" : "CAMPAIGN");
            string targetStage = string.IsNullOrEmpty(stageId) ? "CH-6" : stageId;
            OnlineSquadPanel.ScheduleReopenRoomOnLobbyLoad(targetRoom, roomMode, targetStage);

            string who = string.IsNullOrWhiteSpace(requesterName) ? "ĐỒNG ĐỘI" : requesterName.Trim().ToUpperInvariant();
            string msg = $"ĐỒNG Ý CHƠI LẠI CÙNG {who}  ·  ĐANG QUAY LẠI TỔ ĐỘI [{targetRoom}]...";
            CoopRetryStatusChanged?.Invoke($"ĐỒNG Ý CHƠI LẠI CÙNG {who}!\nĐang đưa cả đội quay lại tổ đội [{targetRoom}]...", false);
            ShowClashBanner(msg, false);
            if (hudFeed) hudFeed.text = msg;

            yield return new WaitForSecondsRealtime(0.85f);
            SortieSession.OnlineRoomCode = "";
            SortieSession.OnlineSquadCount = 1;
            GundamGame.Story.StoryArenaSession.Clear();
            GundamBgmManager.ClearBattleModifiers();
            GundamBgmManager.SetState(BgmState.Lobby, 1.1f);
            Time.timeScale = 1f;
            if (!GundamGame.GameLoadingScreen.Load(GundamGame.Story.StoryStage.LobbyScenePath,
                    GundamGame.Loc.Get("loadscreen.lobby"),
                    GundamGame.Loc.Get("loadscreen.lobbySub"),
                    GundamGame.Loc.Get("loadscreen.tag.return")))
                SceneManager.LoadSceneAsync(GundamGame.Story.StoryStage.LobbyScenePath);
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
                    bool shownAlive = !p.left && ((isMe && playerFighter) ? playerFighter.IsAlive : (p.alive && p.hp > 0));
                    rowNames[i].text = $"{p.commanderName}{tag}";
                    rowNames[i].color = shownAlive ? Color.white : new Color(.55f, .45f, .45f);
                    rowStats[i].text = p.left ? $"ĐÃ RỜI TRẬN  ·  DMG {p.totalDamage:N0}" : (shownAlive ? $"HP {shownHp}  ·  DMG {p.totalDamage:N0}" : $"KO  ·  DMG {p.totalDamage:N0}");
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
            if (!string.IsNullOrEmpty(CloudSyncClient.AuthToken))
                req.SetRequestHeader("Authorization", "Bearer " + CloudSyncClient.AuthToken);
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
