using System;
using GundamGame.CombatDemo;
using Unity.InferenceEngine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TurnBasedBattle.AI
{
    /// <summary>
    /// Bridges the trained ONNX Deep Bot AI (PPO+GRU & Expectimax-AlphaZero) and the
    /// F3 / B / clickable Telemetry Overlay directly into Story Campaign (01 CAMPAIGN — all 6 maps)
    /// where RX-78-2 EnemyBrain drives enemy turns.
    /// </summary>
    public sealed class StoryBotAiBridge : MonoBehaviour
    {
        public BotPolicyKind activePolicy = BotPolicyKind.SentisPpoGru;
        [Range(1, 30)] public int levelGlobal = 15;
        [Range(0, 5)] public int regionIndex = 2;
        public bool showDebugOverlay;

        CharacterBattlePackage package;
        DemoFighter[] opponents;
        RuleBasedBotPolicy rulePolicy;
        GreedyBotPolicy greedyPolicy;
        SentisPpoGruBotPolicy ppoPolicy;
        SentisAlphaZeroMctsPolicy alphaZeroPolicy;
        readonly BotAiTelemetry telemetry = new BotAiTelemetry();
        readonly BotBattleObservation obsBuffer = new BotBattleObservation();
        int turnCounter = 1;
        string lastMoveLabel = "";

        GUIStyle boxStyle, titleStyle, labelStyle, smallStyle, buttonStyle, activeButtonStyle, pillStyle;

        public void Bind(CharacterBattlePackage pkg, DemoFighter[] enemies, int stageIndex, string stageId)
        {
            int reg = Mathf.Clamp(stageIndex, 0, 5);
            Bind(pkg, enemies, reg, Mathf.Clamp((reg + 1) * 5, 1, 30), stageId);
        }

        public void Bind(CharacterBattlePackage pkg, DemoFighter[] enemies, int mapIdx, int globalLvl, string stageId)
        {
            package = pkg;
            opponents = enemies;
            regionIndex = Mathf.Clamp(mapIdx, 0, 5);
            levelGlobal = Mathf.Clamp(globalLvl, 1, 30);
            telemetry.ResetBattle("story_" + stageId);

            if (package != null)
            {
                if (package.extreme) package.extreme.ReactionResolved += OnPlayerReaction;
                else if (package.unicorn) package.unicorn.ReactionResolved += OnPlayerReaction;
                else if (package.rouge) package.rouge.ReactionResolved += OnPlayerReaction;
            }

            if (opponents != null)
            {
                for (int i = 0; i < opponents.Length; i++)
                {
                    if (!opponents[i]) continue;
                    if (opponents[i].TryGetComponent<EnemyBrain>(out var brain))
                        brain.DecisionOverride = DecideForStoryEnemy;
                    if (opponents[i].TryGetComponent<GundamGame.Story.Boss.SkyDefenderBoss>(out var skyBoss))
                    {
                        var capturedBrain = opponents[i].GetComponent<EnemyBrain>();
                        skyBoss.DecisionOverride = (target, cd, overdrive) => DecideForSkyBoss(capturedBrain, target, cd, overdrive);
                    }
                    if (opponents[i].TryGetComponent<GundamGame.Challenge.ChallengeBossController>(out var challengeBoss))
                    {
                        var capturedBrain = opponents[i].GetComponent<EnemyBrain>();
                        var capturedBoss = challengeBoss;
                        challengeBoss.DecisionOverride = (target, burst) => DecideForChallengeBoss(capturedBrain, capturedBoss, target, burst);
                    }
                }
            }
        }

        void OnPlayerReaction(BattleReactionResult reaction)
        {
            bool dodged = reaction == BattleReactionResult.Dodge || reaction == BattleReactionResult.FullBlock;
            bool guardLike = reaction == BattleReactionResult.FullBlock || reaction == BattleReactionResult.HalfBlock;
            telemetry.RecordDodgeTelemetry(dodged, pressedEarly: false, pressedLate: !dodged);
            if (guardLike) telemetry.RecordPlayerAction(BattleActionKind.Guard);
            else telemetry.RecordPlayerAction(BattleActionKind.Attack);
        }

        void EnsurePolicies()
        {
            if (rulePolicy == null) rulePolicy = new RuleBasedBotPolicy();
            if (greedyPolicy == null) greedyPolicy = new GreedyBotPolicy();
            if (ppoPolicy == null) ppoPolicy = new SentisPpoGruBotPolicy();
            if (alphaZeroPolicy == null) alphaZeroPolicy = new SentisAlphaZeroMctsPolicy();
        }

        IBotDecisionPolicy CurrentPolicy()
        {
            EnsurePolicies();
            return activePolicy switch
            {
                BotPolicyKind.RuleBasedModulo => rulePolicy,
                BotPolicyKind.HeuristicGreedy => greedyPolicy,
                BotPolicyKind.SentisAlphaZeroMcts => alphaZeroPolicy,
                _ => ppoPolicy
            };
        }

        int DecideForChallengeBoss(EnemyBrain brain, GundamGame.Challenge.ChallengeBossController boss, DemoFighter player, int burst)
        {
            if (brain == null || boss == null || boss.definition == null || player == null || brain.profile == null) return -1;

            int slot = opponents != null ? Array.IndexOf(opponents, brain.fighter) : 0;
            if (slot < 0) slot = 0;

            int[] pseudoCd = { 0, burst >= 1 ? 0 : 1, burst >= 2 ? 0 : 2 };
            var obs = ExtractStoryObservation(brain, player, slot, pseudoCd);
            var policy = CurrentPolicy();
            var decision = policy.ChooseAction(obs);
            telemetry.RecordDecision(decision);
            turnCounter++;

            // Reserve occasional basic attacks so Burst builds cleanly to 5 for Ultimate
            bool can1 = GundamGame.Challenge.DeepBossAIController.Affordable(1, burst);
            bool can2 = GundamGame.Challenge.DeepBossAIController.Affordable(2, burst);
            bool can3 = GundamGame.Challenge.DeepBossAIController.Affordable(3, burst);

            int mapped;
            if (can3)
            {
                mapped = 3; // Full Burst Ultimate (e.g. RAINBOW PSYCHO-FIELD ANNIHILATION)
            }
            else if (burst == 4)
            {
                mapped = 0; // Charge to 5 Burst for Ultimate next turn
            }
            else
            {
                switch (decision.action)
                {
                    case BotTacticalAction.TacticalGuard:
                        mapped = can2 ? 2 : 0;
                        break;
                    case BotTacticalAction.HeavyCombo:
                    case BotTacticalAction.GuardBreakShot:
                    case BotTacticalAction.SquadOverdrive:
                        mapped = can2 && boss.LastAction != 2 && turnCounter % 2 == 1 ? 2 : (can1 ? 1 : 0);
                        break;
                    case BotTacticalAction.DelayedFeint:
                        mapped = can1 ? 1 : 0;
                        break;
                    default:
                        mapped = 0;
                        break;
                }
            }

            if (mapped >= 0 && boss.definition.skills != null && mapped < boss.definition.skills.Length)
                lastMoveLabel = boss.definition.skills[mapped].name;
            return mapped;
        }

        int DecideForSkyBoss(EnemyBrain brain, DemoFighter player, int[] cd, bool overdrive)
        {
            if (brain == null || player == null || brain.profile == null || brain.profile.moves == null) return -1;

            int slot = opponents != null ? Array.IndexOf(opponents, brain.fighter) : 0;
            if (slot < 0) slot = 0;

            var obs = ExtractStoryObservation(brain, player, slot, cd);
            var policy = CurrentPolicy();
            var decision = policy.ChooseAction(obs);
            telemetry.RecordDecision(decision);
            turnCounter++;

            // Map 6 ONNX tactical actions cleanly onto Sky Defender's 5 authored boss skills:
            // 0=Twin Beam Volley, 1=Aero-Wing Slash Dash, 2=Sky Funnel Barrage, 3=Aegis Wing Guard, 4=Overdrive Ultimate
            bool ok1 = cd.Length > 1 && cd[1] == 0;
            bool ok2 = cd.Length > 2 && cd[2] == 0;
            bool ok3 = cd.Length > 3 && cd[3] == 0;
            bool ok4 = overdrive && cd.Length > 4 && cd[4] == 0;

            int mapped;
            switch (decision.action)
            {
                case BotTacticalAction.TacticalGuard:
                    mapped = ok3 ? 3 : (ok2 ? 2 : 0);
                    break;
                case BotTacticalAction.SquadOverdrive:
                    mapped = ok4 ? 4 : (ok2 ? 2 : (ok1 ? 1 : 0));
                    break;
                case BotTacticalAction.HeavyCombo:
                case BotTacticalAction.GuardBreakShot:
                    mapped = ok4 ? 4 : (ok2 ? 2 : (ok1 ? 1 : 0));
                    break;
                case BotTacticalAction.DelayedFeint:
                    mapped = ok1 ? 1 : (ok2 ? 2 : 0);
                    break;
                default:
                    mapped = ok1 && turnCounter % 2 == 0 ? 1 : 0;
                    break;
            }

            if (mapped >= 0 && mapped < brain.profile.moves.Length)
                lastMoveLabel = brain.profile.moves[mapped].label;
            return mapped;
        }

        int DecideForStoryEnemy(EnemyBrain brain, DemoFighter player, int[] moveCooldowns)
        {
            if (brain == null || player == null || brain.profile == null || brain.profile.moves == null) return -1;

            int slot = opponents != null ? Array.IndexOf(opponents, brain.fighter) : 0;
            if (slot < 0) slot = 0;

            var obs = ExtractStoryObservation(brain, player, slot, moveCooldowns);
            var policy = CurrentPolicy();
            var decision = policy.ChooseAction(obs);
            telemetry.RecordDecision(decision);
            turnCounter++;

            int mappedMove = MapTacticalActionToStoryMove(brain, decision.action, moveCooldowns);
            if (mappedMove >= 0 && mappedMove < brain.profile.moves.Length)
                lastMoveLabel = brain.profile.moves[mappedMove].label;
            return mappedMove;
        }

        BotBattleObservation ExtractStoryObservation(EnemyBrain brain, DemoFighter player, int slot, int[] moveCooldowns)
        {
            var obs = obsBuffer;
            Array.Clear(obs.state, 0, obs.state.Length);
            Array.Clear(obs.actionMask, 0, obs.actionMask.Length);

            int burst = package && package.extreme ? package.extreme.Burst : (package && package.unicorn ? package.unicorn.Burst : (package && package.rouge ? package.rouge.Burst : 2));
            float ultRatio = Mathf.Clamp01(burst / (float)CharacterCombatProfile.MaximumBurst);
            float playerHpRatio = Mathf.Clamp01(player.Health / (float)Mathf.Max(1, player.maxHealth));
            bool playerHighArmor = !player.ArmorBroken && player.Armor > player.maxArmor * 0.45f;
            float selfHpRatio = brain.fighter ? Mathf.Clamp01(brain.fighter.Health / (float)Mathf.Max(1, brain.fighter.maxHealth)) : 1f;

            int living = 0;
            float ally1 = 0f, ally2 = 0f;
            int aIdx = 0;
            if (opponents != null)
            {
                for (int i = 0; i < opponents.Length; i++)
                {
                    bool alive = opponents[i] && opponents[i].IsAlive;
                    if (alive) living++;
                    if (i != slot)
                    {
                        float r = alive ? Mathf.Clamp01(opponents[i].Health / (float)Mathf.Max(1, opponents[i].maxHealth)) : 0f;
                        if (aIdx == 0) ally1 = r;
                        else if (aIdx == 1) ally2 = r;
                        aIdx++;
                    }
                }
            }

            int lvl = Mathf.Clamp(levelGlobal, 1, 30);
            int reg = Mathf.Clamp(regionIndex, 0, 5);
            float regDiff = 1f + reg * 0.04f;

            obs.state[0] = playerHpRatio;
            obs.state[1] = ultRatio;
            obs.state[2] = playerHighArmor ? 1f : 0f;
            obs.state[3] = burst >= 2 ? 1f : 0f;
            obs.state[4] = burst >= 2 ? 0f : 0.5f;
            obs.state[6] = selfHpRatio;
            obs.state[7] = slot / 2f;
            obs.state[8] = moveCooldowns.Length > 1 ? Mathf.Clamp01(moveCooldowns[1] / 3f) : 0f;
            obs.state[9] = moveCooldowns.Length > 2 ? Mathf.Clamp01(moveCooldowns[2] / 3f) : 0f;
            obs.state[10] = ally1;
            obs.state[11] = ally2;
            obs.state[12] = living / 3f;
            obs.state[13] = (lvl >= 25 && slot == 0) ? 1f : 0f;
            obs.state[14] = Mathf.Clamp01(turnCounter / 20f);
            obs.state[15] = telemetry.RecentDodgeRate;
            obs.state[16] = telemetry.RecentEarlyRate;
            obs.state[17] = telemetry.RecentLateRate;
            obs.state[18] = playerHighArmor ? 0.5f : 0.1f;
            obs.state[19] = 0.4f;
            obs.state[20] = burst >= CharacterCombatProfile.MaximumBurst ? 1f : Mathf.Clamp01((ultRatio - 0.6f) / 0.4f);
            obs.state[21] = lvl / 30f;
            obs.state[22] = Mathf.Clamp01((regDiff - 1f) / 0.25f);
            obs.state[23] = 1f;
            obs.state[24 + reg] = 1f;
            obs.state[30] = reg == 5 ? 1f : 0f;
            obs.state[31] = living >= 2 ? 1f : 0f;

            telemetry.CopyHistoryTo(obs.oppHistory);

            obs.actionMask[0] = 1f;
            if (moveCooldowns.Length > 1 && moveCooldowns[1] == 0) obs.actionMask[1] = 1f;
            if (lvl >= 6) obs.actionMask[3] = 1f;
            if (lvl >= 11) obs.actionMask[2] = 1f;
            if (lvl >= 11 && moveCooldowns.Length > 2 && moveCooldowns[2] == 0) obs.actionMask[4] = 1f;
            if (lvl >= 21 && living >= 2) obs.actionMask[5] = 1f;

            obs.levelGlobal = lvl;
            obs.regionIndex = reg;
            obs.regionDifficulty = regDiff;
            obs.progressive = true;
            obs.enemySlot = slot;
            obs.isBoss = lvl >= 25 && slot == 0;
            obs.playerGuarding = playerHighArmor;
            obs.playerHpRatio = playerHpRatio;
            obs.ultimateRatio = ultRatio;
            obs.selfHpRatio = selfHpRatio;
            obs.estimatedDodgeRate = telemetry.RecentDodgeRate;
            obs.earlyPressRate = telemetry.RecentEarlyRate;
            obs.livingEnemies = living;
            obs.playerTurn = turnCounter;
            obs.enemyCombosEnabled = true;
            return obs;
        }

        static int MapTacticalActionToStoryMove(EnemyBrain brain, BotTacticalAction action, int[] cd)
        {
            int count = brain.profile.moves.Length;
            bool ok1 = count > 1 && cd[1] == 0;
            bool ok2 = count > 2 && cd[2] == 0;

            if (brain.IsRanged)
            {
                // Ranged RX-78-2: 0=Beam Rifle, 1=Hyper Bazooka, 2=Tactical Shield Guard
                switch (action)
                {
                    case BotTacticalAction.TacticalGuard:
                        if (ok2) return 2;
                        return ok1 ? 1 : 0;
                    case BotTacticalAction.HeavyCombo:
                    case BotTacticalAction.GuardBreakShot:
                    case BotTacticalAction.SquadOverdrive:
                        return ok1 ? 1 : 0;
                    default:
                        return 0;
                }
            }
            else
            {
                // Melee RX-78-2: 0=Beam Saber, 1=Mid-Range Pressure, 2=Beam Javelin Lunge
                switch (action)
                {
                    case BotTacticalAction.HeavyCombo:
                    case BotTacticalAction.GuardBreakShot:
                        if (ok2) return 2;
                        return ok1 ? 1 : 0;
                    case BotTacticalAction.TacticalGuard:
                    case BotTacticalAction.SquadOverdrive:
                    case BotTacticalAction.DelayedFeint:
                        if (ok1) return 1;
                        return ok2 ? 2 : 0;
                    default:
                        return 0;
                }
            }
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && (kb.f3Key.wasPressedThisFrame || kb.bKey.wasPressedThisFrame))
                showDebugOverlay = !showDebugOverlay;
        }

        void OnDestroy()
        {
            if (package != null)
            {
                if (package.extreme) package.extreme.ReactionResolved -= OnPlayerReaction;
                else if (package.unicorn) package.unicorn.ReactionResolved -= OnPlayerReaction;
                else if (package.rouge) package.rouge.ReactionResolved -= OnPlayerReaction;
            }
            if (opponents != null)
            {
                for (int i = 0; i < opponents.Length; i++)
                {
                    if (!opponents[i]) continue;
                    if (opponents[i].TryGetComponent<EnemyBrain>(out var brain))
                        brain.DecisionOverride = null;
                    if (opponents[i].TryGetComponent<GundamGame.Story.Boss.SkyDefenderBoss>(out var skyBoss))
                        skyBoss.DecisionOverride = null;
                    if (opponents[i].TryGetComponent<GundamGame.Challenge.ChallengeBossController>(out var challengeBoss))
                        challengeBoss.DecisionOverride = null;
                }
            }
            rulePolicy?.Dispose();
            greedyPolicy?.Dispose();
            ppoPolicy?.Dispose();
            alphaZeroPolicy?.Dispose();
        }

        void EnsureStyles()
        {
            if (boxStyle != null) return;
            boxStyle = new GUIStyle(GUI.skin.box);
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold };
            titleStyle.normal.textColor = new Color(0.28f, 0.90f, 1f);
            labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 12 };
            labelStyle.normal.textColor = Color.white;
            smallStyle = new GUIStyle(GUI.skin.label) { fontSize = 11 };
            smallStyle.normal.textColor = new Color(0.75f, 0.86f, 0.93f);
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 11, fontStyle = FontStyle.Bold };
            activeButtonStyle = new GUIStyle(buttonStyle);
            activeButtonStyle.normal.textColor = new Color(0.25f, 1f, 0.82f);
            pillStyle = new GUIStyle(GUI.skin.button) { fontSize = 12, fontStyle = FontStyle.Bold };
            pillStyle.normal.textColor = new Color(0.32f, 0.94f, 1f);
        }

        void OnGUI()
        {
            if (package == null || package.Cinematic || package.IsPaused || GundamGame.SettingsPanelUI.IsOpen || GundamGame.Administration.AdminPanelUI.IsOpen) return;
            EnsurePolicies();
            EnsureStyles();

            // Always-accessible clickable toggle button at top-center, scaled to stay strictly above the Boss HP bar
            float uiScale = Mathf.Clamp(Screen.height / 1080f, 0.62f, 1.15f);
            float pillW = Mathf.Round(132f * uiScale);
            float pillH = Mathf.Round(Mathf.Clamp(28f * uiScale, 20f, 30f));
            float pillY = GundamLobby.SortieSession.Practice ? Mathf.Round(56f * uiScale) : Mathf.Round(Mathf.Max(4f, 10f * uiScale));
            pillStyle.fontSize = Mathf.RoundToInt(Mathf.Clamp(12f * uiScale, 10f, 13f));
            if (GUI.Button(new Rect((Screen.width - pillW) * 0.5f, pillY, pillW, pillH),
                showDebugOverlay ? "AI HUD [B/F3] ✓" : "AI HUD [B/F3]", pillStyle))
            {
                showDebugOverlay = !showDebugOverlay;
            }

            if (!showDebugOverlay) return;

            float panelW = 370f;
            float panelH = 398f;
            var rect = new Rect(Screen.width - panelW - 16f, 68f, panelW, panelH);
            Color prev = GUI.color;
            GUI.color = new Color(0.03f, 0.06f, 0.11f, 0.93f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = prev;
            GUI.Box(rect, "", boxStyle);

            float x = rect.x + 12f;
            float y = rect.y + 8f;
            float w = panelW - 24f;

            GUI.Label(new Rect(x, y, w, 22f), GundamGame.Loc.Text("THÔNG SỐ AI CHIẾN THUẬT  [B / F3]"), titleStyle);
            y += 24f;

            string[] names = { "Modulo", "Greedy", "PPO+GRU", "AlphaZero" };
            float bw = (w - 9f) / 4f;
            for (int i = 0; i < 4; i++)
            {
                bool sel = (int)activePolicy == i;
                if (GUI.Button(new Rect(x + i * (bw + 3f), y, bw, 24f), names[i], sel ? activeButtonStyle : buttonStyle))
                    activePolicy = (BotPolicyKind)i;
            }
            y += 30f;

            float tau = BattleStateExtractor.TemperatureForLevel(levelGlobal, telemetry.DdaTemperatureOffset);
            float alpha = BattleStateExtractor.OpponentAwarenessAlpha(levelGlobal);
            int sims = BattleStateExtractor.MctsSimulationsForLevel(levelGlobal);
            GUI.Label(new Rect(x, y, w, 18f), GundamGame.Loc.Text($"Cấp AI: {levelGlobal}/30  |  τ={tau:F2}  |  α(GRU)={alpha:F2}  |  MCTS={sims}"), labelStyle);
            y += 20f;
            levelGlobal = Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(x, y, w, 16f), levelGlobal, 1f, 30f));
            y += 20f;

            string ppoStatus = ppoPolicy.IsModelLoaded ? "ONNX OK" : "FALLBACK";
            string azStatus = alphaZeroPolicy.IsModelLoaded ? "ONNX OK" : "FALLBACK";
            GUI.Label(new Rect(x, y, w, 18f), GundamGame.Loc.Text($"Mô hình: PPO [{ppoStatus}]  |  AlphaZero [{azStatus}]"), smallStyle);
            y += 20f;

            GUI.Label(new Rect(x, y, w, 18f),
                GundamGame.Loc.Text($"Đòn đánh địch: {(string.IsNullOrEmpty(lastMoveLabel) ? "Đang chờ lượt kẻ địch..." : lastMoveLabel)}"), smallStyle);
            y += 22f;

            if (telemetry.HasDecision)
            {
                var d = telemetry.LastDecision;
                GUI.Label(new Rect(x, y, w, 20f),
                    $"ONNX: {d.action}  |  V(s)={d.stateValue:+0.00;-0.00}  |  {d.inferenceMs:F2} ms", labelStyle);
                y += 22f;

                if (d.probabilities != null)
                {
                    for (int i = 0; i < d.probabilities.Length && i < BattleStateExtractor.ActionLabels.Length; i++)
                    {
                        float p = Mathf.Clamp01(d.probabilities[i]);
                        GUI.Label(new Rect(x, y, 125f, 18f), GundamGame.Loc.Text(BattleStateExtractor.ActionLabels[i]), smallStyle);
                        var barBg = new Rect(x + 126f, y + 3f, w - 172f, 12f);
                        GUI.color = new Color(0.12f, 0.20f, 0.28f, 1f);
                        GUI.DrawTexture(barBg, Texture2D.whiteTexture);
                        GUI.color = i == (int)d.action ? new Color(0.25f, 0.92f, 1f, 1f) : new Color(0.45f, 0.65f, 0.85f, 0.8f);
                        GUI.DrawTexture(new Rect(barBg.x, barBg.y, barBg.width * p, barBg.height), Texture2D.whiteTexture);
                        GUI.color = prev;
                        GUI.Label(new Rect(x + w - 42f, y, 42f, 18f), $"{p * 100f:F0}%", smallStyle);
                        y += 20f;
                    }
                }
            }
            else
            {
                GUI.Label(new Rect(x, y, w, 24f), GundamGame.Loc.Text("Đang chờ RX-78-2 ra đòn..."), smallStyle);
            }
        }
    }
}
