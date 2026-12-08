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
    /// Real-time Cloud Battle Synchronization over WebSocket + REST for Online Co-op (max 4) and Online PvP (max 4).
    /// Synchronizes shared Enemy HP/Armor in Co-op, real Player-vs-Player HP/Armor in PvP,
    /// live teammate HP/Damage HUD, and real-time combat feed across all devices in the same room.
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
            public EnemyStateDto[] enemies;
            public PlayerStateDto[] players;
            public string[] feed;
        }

        [Serializable]
        class HitMetaDto
        {
            public string actorId;
            public string actorName;
            public int targetIndex;
            public string targetPlayerId;
            public int damage;
            public float armorDamage;
            public bool armorBroken;
        }

        [Serializable]
        class BattleSyncEnvelope
        {
            public BattleStateDto battle;
            public HitMetaDto hit;
        }

        string roomCode;
        bool isPvp;
        CharacterBattlePackage package;
        DemoFighter playerFighter;
        DemoFighter[] opponents;
        readonly string[] pvpTargetPlayerIds = new string[4];
        float[] prevOpponentArmor;
        int lastAppliedSeq;
        bool initialized;
        float nextPollAt;

        // Live Online Squad / PvP HUD
        TMP_Text hudHeader, hudFeed;
        readonly GameObject[] rowObjs = new GameObject[4];
        readonly TMP_Text[] rowNames = new TMP_Text[4];
        readonly TMP_Text[] rowStats = new TMP_Text[4];
        readonly RectTransform[] rowHpFills = new RectTransform[4];

        public void Bind(string code, CharacterBattlePackage battlePackage, TMP_FontAsset font)
        {
            roomCode = (code ?? "").Trim().ToUpperInvariant();
            package = battlePackage;
            if (string.IsNullOrEmpty(roomCode) || !package || !package.player)
            {
                enabled = false;
                return;
            }

            isPvp = SortieSession.IsPvP;
            playerFighter = package.player;
            opponents = package.Opponents ?? Array.Empty<DemoFighter>();
            prevOpponentArmor = new float[opponents.Length];

            ConfigurePvpOpponentsIfNeeded();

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
            CloudSyncClient.RoomEventReceived += OnWsEvent;
            StartCoroutine(InitBattleOnServerRoutine());
        }

        void OnDestroy()
        {
            CloudSyncClient.RoomEventReceived -= OnWsEvent;
        }

        void ConfigurePvpOpponentsIfNeeded()
        {
            if (!isPvp) return;
            var launched = OnlineSquadPanel.LastLaunchedRoom;
            if (launched == null || launched.members == null || launched.members.Length <= 1) return;

            string myId = CloudSyncClient.PlayerId;
            var rivals = new List<OnlineSquadPanel.RoomMemberDto>();
            foreach (var m in launched.members)
                if (m != null && m.playerId != myId)
                    rivals.Add(m);

            if (rivals.Count == 0) return;
            for (int i = 0; i < opponents.Length; i++)
            {
                var opp = opponents[i];
                if (!opp) continue;
                if (i < rivals.Count)
                {
                    var rv = rivals[i];
                    pvpTargetPlayerIds[i] = rv.playerId;
                    opp.displayName = $"[PVP] {rv.commanderName}";
                }
                else
                {
                    pvpTargetPlayerIds[i] = "";
                    // Hide unused rival slots in 1v1 / 3-player PvP so only real opponents stand on the field
                    opp.ApplyRemoteSync(0, 0f, 0, false);
                    if (opp.visual) opp.visual.gameObject.SetActive(false);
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
            StartCoroutine(SendHitRoutine(index, targetPid, damage, armorDelta, armorBroken));
        }

        void OnPlayerImpact(DemoFighter fighter, int damage, bool armorBroken)
        {
            if (!fighter || fighter.IsApplyingRemoteSync) return;
            StartCoroutine(SendSelfSyncRoutine());
        }

        void Update()
        {
            if (!initialized || string.IsNullOrEmpty(roomCode)) return;
            if (Time.unscaledTime >= nextPollAt)
            {
                nextPollAt = Time.unscaledTime + 3.0f;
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
                // Sync every rival's real HP/Armor onto our battlefield opponent fighters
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
                        opponents[i].ApplyRemoteSync(p.hp, p.armor, dmgVis, brkVis);
                        prevOpponentArmor[i] = opponents[i].Armor;
                        break;
                    }
                }

                // If a rival hit US, apply that exact synced damage live onto our own Gundam!
                if (isRemoteAction && hit.targetPlayerId == myId && playerFighter)
                {
                    foreach (var p in state.players)
                    {
                        if (p.playerId != myId) continue;
                        playerFighter.ApplyRemoteSync(p.hp, p.armor, hit.damage, hit.armorBroken);
                        break;
                    }
                }
            }
            else if (state.enemies != null)
            {
                // Co-op shared enemy HP/Armor pool across all 1-4 teammates
                foreach (var e in state.enemies)
                {
                    if (e.index < 0 || e.index >= opponents.Length || !opponents[e.index]) continue;
                    var opp = opponents[e.index];
                    if (opp.maxHealth != e.maxHp && e.maxHp > 0)
                        opp.SetRemotePool(e.maxHp, e.maxArmor);
                    int dmgVis = (isRemoteAction && hit.targetIndex == e.index) ? hit.damage : 0;
                    bool brkVis = isRemoteAction && hit.targetIndex == e.index && hit.armorBroken;
                    if (opp.Health != e.hp || Mathf.Abs(opp.Armor - e.armor) > 0.5f || dmgVis > 0)
                    {
                        opp.ApplyRemoteSync(e.hp, e.armor, dmgVis, brkVis);
                        prevOpponentArmor[e.index] = opp.Armor;
                    }
                }
            }

            RefreshHud(state);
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
            }
            initialized = true;
            nextPollAt = Time.unscaledTime + 3.0f;
        }

        IEnumerator SendHitRoutine(int targetIndex, string targetPlayerId, int damage, float armorDamage, bool armorBroken)
        {
            string url = CloudSyncClient.BaseUrl + "/api/rooms/" + UnityWebRequest.EscapeURL(roomCode) + "/battle/hit";
            string payload = $"{{\"playerId\":\"{EscapeJson(CloudSyncClient.PlayerId)}\",\"commanderName\":\"{EscapeJson(PlayerProgress.CommanderName)}\"," +
                             $"\"unitId\":\"{EscapeJson(PlayerSelectionData.EquippedId)}\",\"targetIndex\":{targetIndex}," +
                             $"\"targetPlayerId\":\"{EscapeJson(targetPlayerId)}\",\"damage\":{Mathf.Max(0, damage)}," +
                             $"\"armorDamage\":{armorDamage.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}," +
                             $"\"armorBroken\":{(armorBroken ? "true" : "false")},\"skillName\":\"COMBAT HIT\"}}";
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
            }
        }

        void BuildOnlineHud(TMP_FontAsset font)
        {
            font = AuthSession.FindVietnameseFont(font);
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

            var panel = ProgressionUi.Shape("Online Panel", canvasGo.transform, 1510, 72, 386, 268,
                new Color(.018f, .052f, .084f, .88f), new Color(.125f, .785f, .965f, .75f));
            panel.geometry = LobbyShape.Geometry.Panel;
            panel.cut = 12f;
            panel.thickness = 1.2f;

            hudHeader = ProgressionUi.Text("Header", $"{(isPvp ? "PVP TRỰC TUYẾN" : "CO-OP TRỰC TUYẾN")}  ·  PHÒNG {roomCode}",
                panel.transform, font, 14, 10, 358, 24, 16, ProgressionUi.Cyan);
            hudHeader.enableAutoSizing = false;

            var rule = ProgressionUi.Shape("Rule", panel.transform, 14, 38, 358, 1, new Color(.125f, .785f, .965f, .38f), Color.clear);
            rule.geometry = LobbyShape.Geometry.Box;

            for (int i = 0; i < 4; i++)
            {
                float y = 46 + i * 40;
                var row = ProgressionUi.Rect("Pilot " + i, panel.transform, 14, y, 358, 36).gameObject;
                rowObjs[i] = row;

                rowNames[i] = ProgressionUi.Text("Name", "", row.transform, font, 0, 0, 210, 20, 14, Color.white);
                rowNames[i].enableAutoSizing = false;
                rowStats[i] = ProgressionUi.Text("Stats", "", row.transform, font, 190, 0, 168, 20, 13, new Color(.45f, .92f, 1f));
                rowStats[i].alignment = TextAlignmentOptions.MidlineRight;
                rowStats[i].enableAutoSizing = false;

                var track = ProgressionUi.Shape("Track", row.transform, 0, 24, 358, 7, new Color(.06f, .14f, .20f, .95f), Color.clear);
                track.geometry = LobbyShape.Geometry.Box;
                var fill = ProgressionUi.Shape("Fill", track.transform, 0, 0, 358, 7, new Color(.22f, .90f, .64f, 1f), Color.clear);
                fill.geometry = LobbyShape.Geometry.Box;
                rowHpFills[i] = fill.rectTransform;
                row.SetActive(false);
            }

            var feedRule = ProgressionUi.Shape("Feed Rule", panel.transform, 14, 212, 358, 1, new Color(.125f, .785f, .965f, .30f), Color.clear);
            feedRule.geometry = LobbyShape.Geometry.Box;

            hudFeed = ProgressionUi.Text("Live Feed", "ĐỒNG BỘ CLOUD THỜI GIAN THỰC ĐANG BẬT", panel.transform, font, 14, 218, 358, 44, 13, new Color(1f, .80f, .40f));
            hudFeed.textWrappingMode = TextWrappingModes.Normal;
            hudFeed.enableAutoSizing = false;
        }

        void RefreshHud(BattleStateDto state)
        {
            if (!hudHeader || state == null) return;
            int n = state.players != null ? state.players.Length : 1;
            hudHeader.text = $"{(isPvp ? "PVP TRỰC TUYẾN" : "CO-OP TRỰC TUYẾN")}  ·  PHÒNG {roomCode}  ({n}/4 TRỰC TUYẾN)";

            string myId = CloudSyncClient.PlayerId;
            for (int i = 0; i < 4; i++)
            {
                if (state.players != null && i < state.players.Length)
                {
                    var p = state.players[i];
                    rowObjs[i].SetActive(true);
                    string tag = p.playerId == myId ? " [BẠN]" : "";
                    rowNames[i].text = $"{p.commanderName}{tag}";
                    rowNames[i].color = p.alive ? Color.white : new Color(.55f, .45f, .45f);
                    rowStats[i].text = p.alive ? $"HP {p.hp}  ·  ST {p.totalDamage:N0}" : $"HẠ GỤC  ·  ST {p.totalDamage:N0}";
                    float ratio = p.maxHp > 0 ? Mathf.Clamp01(p.hp / (float)p.maxHp) : 0f;
                    rowHpFills[i].sizeDelta = new Vector2(358f * ratio, 7f);
                }
                else
                {
                    rowObjs[i].SetActive(false);
                }
            }

            if (state.feed != null && state.feed.Length > 0)
            {
                hudFeed.text = state.feed.Length > 1 ? state.feed[0] + "\n" + state.feed[1] : state.feed[0];
            }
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
