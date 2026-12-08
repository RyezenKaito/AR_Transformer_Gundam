using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using GundamGame.CombatDemo;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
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
        class BattleStateDto
        {
            public string code;
            public string mode;
            public string winner;
            public int seq;
            public string activeTurnPlayerId;
            public int turnNumber;
            public EnemyStateDto[] enemies;
            public PlayerStateDto[] players;
            public string[] feed;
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
        }

        [Serializable]
        class BattleSyncEnvelope
        {
            public BattleStateDto battle;
            public HitMetaDto hit;
        }

        public static bool IsPvpTurnLocked { get; private set; }

        string roomCode;
        bool isPvp;
        CharacterBattlePackage package;
        DemoFighter playerFighter;
        DemoFighter[] opponents;
        Dictionary<string, DemoFighter> allyActors = new Dictionary<string, DemoFighter>();
        readonly string[] pvpTargetPlayerIds = new string[4];
        float[] prevOpponentArmor;
        int lastAppliedSeq;
        bool initialized;
        float nextPollAt;

        // PvP turn-based state
        string activeTurnPlayerId = "";
        int currentTurnNumber = 1;
        bool wasPlayerReady;
        bool localActionInProgress;
        bool awaitingTurnFlip;
        float awaitingTurnFlipSince;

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
            roomCode = (code ?? "").Trim().ToUpperInvariant();
            package = battlePackage;
            if (allies != null) allyActors = allies;
            if (string.IsNullOrEmpty(roomCode) || !package || !package.player)
            {
                IsPvpTurnLocked = false;
                enabled = false;
                return;
            }

            isPvp = SortieSession.IsPvP;
            playerFighter = package.player;
            opponents = package.Opponents ?? Array.Empty<DemoFighter>();
            prevOpponentArmor = new float[opponents.Length];

            BindPvpRivalTarget();

            if (isPvp)
            {
                var launched = OnlineSquadPanel.LastLaunchedRoom;
                string myId = CloudSyncClient.PlayerId;
                activeTurnPlayerId = launched != null && launched.members != null && launched.members.Length > 0
                    ? launched.members[0].playerId
                    : myId;
                currentTurnNumber = 1;
                IsPvpTurnLocked = !string.IsNullOrEmpty(activeTurnPlayerId) && activeTurnPlayerId != myId;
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

        void OnDestroy()
        {
            IsPvpTurnLocked = false;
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
            string skillTag = armorBroken ? "ARMOR BREAK STRIKE" : (damage >= 260 ? "FULL BURST" : "BEAM STRIKE");
            StartCoroutine(SendHitRoutine(index, targetPid, damage, armorDelta, armorBroken, skillTag));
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

            if (isPvp && package)
            {
                bool readyNow = package.PlayerReady;
                if (!localActionInProgress && wasPlayerReady && !readyNow && !IsPvpTurnLocked)
                {
                    // Local player just started casting a skill (attack or buff): lock extra actions until turn passes
                    localActionInProgress = true;
                    awaitingTurnFlip = true;
                    awaitingTurnFlipSince = Time.unscaledTime;
                    IsPvpTurnLocked = true;
                    UpdateTurnBanner(null);
                }
                else if (localActionInProgress && readyNow)
                {
                    // Local skill animation just completed: pass the PvP turn to the rival on the server
                    localActionInProgress = false;
                    StartCoroutine(SendEndTurnRoutine());
                }
                if (awaitingTurnFlip && !localActionInProgress && Time.unscaledTime - awaitingTurnFlipSince > 4.5f)
                {
                    // Safety retry if turn-flip response was missed
                    awaitingTurnFlipSince = Time.unscaledTime;
                    StartCoroutine(PollBattleRoutine());
                }
                wasPlayerReady = readyNow;
            }

            if (!initialized || string.IsNullOrEmpty(roomCode)) return;
            if (Time.unscaledTime >= nextPollAt)
            {
                nextPollAt = Time.unscaledTime + (isPvp ? 1.0f : 2.5f);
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
            ApplyServerBattleState(env.battle, env.hit);
        }

        void ApplyServerBattleState(BattleStateDto state, HitMetaDto hit)
        {
            if (state == null) return;
            if (state.seq > 0 && state.seq < lastAppliedSeq) return;
            lastAppliedSeq = Mathf.Max(lastAppliedSeq, state.seq);

            string myId = CloudSyncClient.PlayerId;
            bool isRemoteAction = hit != null && !string.IsNullOrEmpty(hit.actorId) && hit.actorId != myId;

            if (isPvp && state.players != null)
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
                    else if (!localActionInProgress && !awaitingTurnFlip)
                    {
                        IsPvpTurnLocked = false;
                    }
                }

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

                // Real-time incoming attack & authoritative HP/Armor sync onto OUR Gundam!
                // Runs on BOTH instant WebSocket hits AND periodic REST polling fallback so HP always deducts reliably.
                if (playerFighter)
                {
                    foreach (var p in state.players)
                    {
                        if (p.playerId != myId) continue;
                        bool directHit = isRemoteAction && hit.targetPlayerId == myId;
                        int hpDrop = Mathf.Max(0, playerFighter.Health - p.hp);
                        bool armorChanged = Mathf.Abs(playerFighter.Armor - p.armor) > 0.5f;
                        int visDmg = directHit ? Mathf.Max(hit.damage, hpDrop) : hpDrop;
                        bool visBroken = directHit && hit.armorBroken;

                        if (directHit || hpDrop > 0)
                        {
                            DemoFighter rivalActor = opponents.Length > 0 ? opponents[0] : null;
                            string attackerLabel = directHit ? hit.actorName : (rivalActor ? rivalActor.displayName : "RIVAL");
                            string skillLabel = directHit ? hit.skillName : "BEAM STRIKE";
                            StartCoroutine(PlayRemoteAttackVisual(rivalActor, playerFighter, attackerLabel, skillLabel, Mathf.Max(1, visDmg), true));
                        }

                        if (playerFighter.Health != p.hp || armorChanged || visDmg > 0)
                            playerFighter.ApplyRemoteSync(p.hp, p.armor, visDmg, visBroken);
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
                        StartCoroutine(PlayRemoteAttackVisual(allyActor, boss, hit.actorName, hit.skillName, hit.damage, false));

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

        IEnumerator PlayRemoteAttackVisual(DemoFighter attacker, DemoFighter target, string actorName, string skillName, int damage, bool hostile)
        {
            ShowClashBanner($"{(string.IsNullOrEmpty(actorName) ? "PILOT" : actorName.ToUpperInvariant())}  ·  {(string.IsNullOrEmpty(skillName) ? "BEAM STRIKE" : skillName.ToUpperInvariant())}   (-{damage} HP)", hostile);

            if (!attacker || !target) yield break;

            // 1. Lunge the remote player's 3D Gundam forward & aim weapon arm
            Vector3 dir = (target.transform.position - attacker.transform.position);
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f) dir.Normalize();
            Vector3 localLunge = attacker.transform.InverseTransformDirection(dir) * 0.55f;
            attacker.Pose(localLunge, new Vector3(8f, 0f, 0f), 68f, -14f);

            // 2. Glowing 3D Laser Beam from attacker muzzle straight into target center
            var beamGo = new GameObject("Online RealTime Beam");
            var lr = beamGo.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.startWidth = 0.22f;
            lr.endWidth = 0.34f;
            lr.useWorldSpace = true;
            Shader beamShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            var beamMat = new Material(beamShader);
            Color beamColor = hostile ? new Color(1f, .28f, .36f, 1f) : new Color(.20f, .92f, 1f, 1f);
            if (beamMat.HasProperty("_BaseColor")) beamMat.SetColor("_BaseColor", beamColor);
            if (beamMat.HasProperty("_Color")) beamMat.SetColor("_Color", beamColor);
            lr.material = beamMat;
            lr.startColor = Color.white;
            lr.endColor = beamColor;

            // 3. Impact flash sphere on target
            var flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flash.name = "Online Beam Impact";
            Destroy(flash.GetComponent<Collider>());
            flash.transform.position = target.AimPoint;
            var flashMat = new Material(beamShader);
            if (flashMat.HasProperty("_BaseColor")) flashMat.SetColor("_BaseColor", Color.Lerp(beamColor, Color.white, .45f));
            flash.GetComponent<Renderer>().sharedMaterial = flashMat;

            float duration = 0.42f;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float p = t / duration;
                if (attacker && target)
                {
                    lr.SetPosition(0, attacker.MuzzlePoint);
                    lr.SetPosition(1, target.AimPoint);
                    float w = Mathf.Lerp(0.28f, 0.02f, p);
                    lr.startWidth = w * 0.75f;
                    lr.endWidth = w;
                    flash.transform.position = target.AimPoint;
                    float s = Mathf.Sin(p * Mathf.PI) * 1.15f;
                    flash.transform.localScale = Vector3.one * Mathf.Max(0.05f, s);
                }
                yield return null;
            }

            if (attacker && attacker.IsAlive) attacker.RestorePose();
            Destroy(beamGo);
            Destroy(flash);
            Destroy(beamMat);
            Destroy(flashMat);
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

        IEnumerator SendHitRoutine(int targetIndex, string targetPlayerId, int damage, float armorDamage, bool armorBroken, string skillName)
        {
            string url = CloudSyncClient.BaseUrl + "/api/rooms/" + UnityWebRequest.EscapeURL(roomCode) + "/battle/hit";
            string payload = $"{{\"playerId\":\"{EscapeJson(CloudSyncClient.PlayerId)}\",\"commanderName\":\"{EscapeJson(PlayerProgress.CommanderName)}\"," +
                             $"\"unitId\":\"{EscapeJson(PlayerSelectionData.EquippedId)}\",\"targetIndex\":{targetIndex}," +
                             $"\"targetPlayerId\":\"{EscapeJson(targetPlayerId)}\",\"damage\":{Mathf.Max(0, damage)}," +
                             $"\"armorDamage\":{armorDamage.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}," +
                             $"\"armorBroken\":{(armorBroken ? "true" : "false")},\"skillName\":\"{EscapeJson(skillName)}\"}}";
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
            if (!playerFighter) yield break;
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
            }
        }

        IEnumerator PollBattleRoutine()
        {
            string url = CloudSyncClient.BaseUrl + "/api/rooms/" + UnityWebRequest.EscapeURL(roomCode) + "/battle";
            using (var req = UnityWebRequest.Get(url))
            {
                req.timeout = 5;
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

            // Top-center PvP Turn Ownership Banner (always clear whose turn it is!)
            if (isPvp)
            {
                turnBannerShape = ProgressionUi.Shape("PvP Turn Banner", canvasGo.transform, 640, 18, 640, 48,
                    new Color(.018f, .052f, .084f, .94f), ProgressionUi.Cyan);
                turnBannerShape.geometry = LobbyShape.Geometry.Panel;
                turnBannerShape.cut = 12f;
                turnBannerShape.thickness = 1.6f;
                turnBannerText = ProgressionUi.Text("Turn Text", "SYNCING TURN...", turnBannerShape.transform, font, 16, 0, 608, 48, 22, ProgressionUi.Cyan);
                turnBannerText.alignment = TextAlignmentOptions.Center;
                turnBannerText.enableAutoSizing = false;
            }

            // Top-center real-time attack callout banner (below Turn Banner in PvP)
            float clashY = isPvp ? 74f : 22f;
            var banner = ProgressionUi.Shape("RealTime Clash Banner", canvasGo.transform, 640, clashY, 640, 42,
                new Color(.018f, .052f, .084f, .92f), ProgressionUi.Cyan);
            banner.geometry = LobbyShape.Geometry.Panel;
            banner.cut = 10f;
            banner.thickness = 1.2f;
            clashBannerText = ProgressionUi.Text("Clash Text", "", banner.transform, font, 16, 0, 608, 42, 19, Color.white);
            clashBannerText.alignment = TextAlignmentOptions.Center;
            clashBannerText.enableAutoSizing = false;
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
                    string tag = p.playerId == myId ? " [YOU]" : (isPvp ? " [RIVAL]" : " [ALLY]");
                    rowNames[i].text = $"{p.commanderName}{tag}";
                    rowNames[i].color = p.alive ? Color.white : new Color(.55f, .45f, .45f);
                    rowStats[i].text = p.alive ? $"HP {p.hp}  ·  DMG {p.totalDamage:N0}" : $"KO  ·  DMG {p.totalDamage:N0}";
                    float ratio = p.maxHp > 0 ? Mathf.Clamp01(p.hp / (float)p.maxHp) : 0f;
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
            if (!isPvp || !turnBannerText || !turnBannerShape) return;
            string myId = CloudSyncClient.PlayerId;
            if (state != null && !string.IsNullOrEmpty(state.winner))
            {
                bool iWon = state.winner == "PVP:" + myId;
                turnBannerText.text = iWon ? "PVP VICTORY  ·  TARGET NEUTRALIZED" : "PVP DEFEAT  ·  UNIT DOWN";
                Color c = iWon ? new Color(.35f, .95f, .66f) : new Color(1f, .42f, .42f);
                turnBannerText.color = c;
                turnBannerShape.border = c;
                turnBannerShape.SetVerticesDirty();
                return;
            }

            if (localActionInProgress)
            {
                turnBannerText.text = $"EXECUTING ACTION  ·  TURN {currentTurnNumber:00}";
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
                string rivalName = "OPPONENT";
                if (state != null && state.players != null)
                {
                    foreach (var p in state.players)
                        if (p.playerId == activeTurnPlayerId) { rivalName = p.commanderName.ToUpperInvariant(); break; }
                }
                else if (opponents != null && opponents.Length > 0 && opponents[0])
                {
                    rivalName = opponents[0].displayName.Replace("[PVP] ", "").ToUpperInvariant();
                }
                Color amber = new Color(1f, .76f, .32f);
                turnBannerText.text = $"OPPONENT'S TURN  ·  WAITING FOR {rivalName}";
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
            req.timeout = 6;
            return req;
        }

        static string EscapeJson(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", " ").Replace("\r", " ");
        }
    }
}
