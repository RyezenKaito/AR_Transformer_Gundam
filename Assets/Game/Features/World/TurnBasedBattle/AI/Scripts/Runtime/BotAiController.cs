using System;
using System.Collections;
using Unity.InferenceEngine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace TurnBasedBattle.AI
{
    /// <summary>
    /// Orchestrates Deep Learning Progressive Bot AI inside TurnBattleManager,
    /// manages ONNX Workers lifecycle (zero leaks), maps campaign/arena level 1..30,
    /// and renders the F3 Live Telemetry & Policy Switcher Debug Overlay for thesis demos.
    /// </summary>
    public sealed class BotAiController : MonoBehaviour
    {
        public ModelAsset ppoModelOverride;
        public ModelAsset alphaZeroModelOverride;
        public BotPolicyKind activePolicy = BotPolicyKind.SentisPpoGru;
        [Range(1, 30)] public int levelGlobal = 15;
        [Range(0, 5)] public int regionIndex;
        public float regionDifficulty = 1f;
        public bool progressiveMode = true;
        public bool showDebugOverlay;

        public BotAiTelemetry Telemetry { get; } = new BotAiTelemetry();
        public bool Thinking { get; private set; }

        TurnBattleManager battle;
        RuleBasedBotPolicy rulePolicy;
        GreedyBotPolicy greedyPolicy;
        SentisPpoGruBotPolicy ppoPolicy;
        SentisAlphaZeroMctsPolicy alphaZeroPolicy;
        readonly BotBattleObservation obsBuffer = new BotBattleObservation();
        Coroutine pendingSearch;
        string currentStageKey = "arena";

        GUIStyle boxStyle, titleStyle, labelStyle, smallStyle, buttonStyle, activeButtonStyle, pillStyle;

        public static BotAiController AttachTo(TurnBattleManager manager)
        {
            if (!manager) return null;
            var ctrl = manager.GetComponent<BotAiController>();
            if (!ctrl) ctrl = manager.gameObject.AddComponent<BotAiController>();
            ctrl.Bind(manager);
            return ctrl;
        }

        public void Bind(TurnBattleManager manager)
        {
            if (battle == manager) return;
            if (battle != null)
            {
                battle.BattleFinished -= OnBattleFinished;
                battle.BattleRestarted -= OnBattleRestarted;
            }
            battle = manager;
            if (battle != null)
            {
                battle.BattleFinished += OnBattleFinished;
                battle.BattleRestarted += OnBattleRestarted;
                InferArenaContextFromScene();
            }
        }

        public void ConfigureCampaign(int region, int localLevel, float difficulty, bool progressive, string stageKey)
        {
            regionIndex = Mathf.Clamp(region, 0, 5);
            levelGlobal = Mathf.Clamp(regionIndex * 5 + Mathf.Clamp(localLevel, 1, 5), 1, 30);
            regionDifficulty = Mathf.Max(0.5f, difficulty);
            progressiveMode = progressive;
            currentStageKey = string.IsNullOrEmpty(stageKey) ? "campaign_" + levelGlobal : stageKey;
            if (!progressive) activePolicy = BotPolicyKind.RuleBasedModulo;
            else activePolicy = BotPolicyKind.SentisPpoGru;
            Telemetry.ResetBattle(currentStageKey);
        }

        void InferArenaContextFromScene()
        {
            string path = SceneManager.GetActiveScene().path;
            if (path.Contains("StreetCity")) { regionIndex = 0; levelGlobal = 4; regionDifficulty = 1.00f; }
            else if (path.Contains("Warehouse")) { regionIndex = 1; levelGlobal = 9; regionDifficulty = 1.04f; }
            else if (path.Contains("Desert")) { regionIndex = 2; levelGlobal = 14; regionDifficulty = 1.08f; }
            else if (path.Contains("SunkenHarbor")) { regionIndex = 3; levelGlobal = 19; regionDifficulty = 1.12f; }
            else if (path.Contains("Volcano")) { regionIndex = 4; levelGlobal = 24; regionDifficulty = 1.16f; }
            else if (path.Contains("OrbitalFrontier")) { regionIndex = 5; levelGlobal = 29; regionDifficulty = 1.20f; }
            else { regionIndex = 2; levelGlobal = 15; regionDifficulty = 1.08f; }
            currentStageKey = "arena_" + regionIndex;
        }

        void EnsurePolicies()
        {
            if (rulePolicy == null) rulePolicy = new RuleBasedBotPolicy();
            if (greedyPolicy == null) greedyPolicy = new GreedyBotPolicy();
            if (ppoPolicy == null) ppoPolicy = new SentisPpoGruBotPolicy(ppoModelOverride);
            if (alphaZeroPolicy == null) alphaZeroPolicy = new SentisAlphaZeroMctsPolicy(alphaZeroModelOverride);
        }

        IBotDecisionPolicy CurrentPolicy()
        {
            EnsurePolicies();
            if (battle != null && battle.manualSimulation) return rulePolicy;
            return activePolicy switch
            {
                BotPolicyKind.RuleBasedModulo => rulePolicy,
                BotPolicyKind.HeuristicGreedy => greedyPolicy,
                BotPolicyKind.SentisAlphaZeroMcts => alphaZeroPolicy,
                _ => ppoPolicy
            };
        }

        public void ResetForBattle()
        {
            CancelPendingSearch();
            Telemetry.ResetBattle(currentStageKey);
        }

        public void CancelPendingSearch()
        {
            if (pendingSearch != null)
            {
                StopCoroutine(pendingSearch);
                pendingSearch = null;
            }
            Thinking = false;
        }

        void OnBattleRestarted() => ResetForBattle();

        void OnBattleFinished(bool playerWon)
        {
            CancelPendingSearch();
            float hpRatio = battle && battle.player ? Mathf.Clamp01(battle.player.HP / Mathf.Max(1f, battle.player.maxHP)) : 0f;
            Telemetry.RecordBattleOutcome(currentStageKey, playerWon, hpRatio);
        }

        public void ChooseActionAsync(BattleActor enemy, Action<BotDecisionResult> onReady)
        {
            if (battle == null || enemy == null)
            {
                onReady?.Invoke(new BotDecisionResult { action = BotTacticalAction.QuickStrike, policyName = "None" });
                return;
            }

            int slot = Array.IndexOf(battle.enemies, enemy);
            if (slot < 0) slot = Mathf.Clamp(enemy.actorId, 0, 2);
            Telemetry.TickEnemyCooldowns(slot);

            bool isBoss = (levelGlobal % 5 == 0) && slot == 0;
            var obs = BattleStateExtractor.Extract(
                battle, enemy, Telemetry, levelGlobal, regionIndex, regionDifficulty, progressiveMode, isBoss, obsBuffer);

            var policy = CurrentPolicy();
            if (policy is SentisAlphaZeroMctsPolicy az && az.IsModelLoaded && !battle.manualSimulation &&
                BattleStateExtractor.MctsSimulationsForLevel(levelGlobal) > 0)
            {
                CancelPendingSearch();
                Thinking = true;
                pendingSearch = StartCoroutine(RunAlphaZeroCoroutine(az, obs, slot, onReady));
                return;
            }

            var decision = policy.ChooseAction(obs);
            Telemetry.RecordDecision(decision);
            Telemetry.RegisterEnemyAction(slot, decision.action, battle.enemies);
            onReady?.Invoke(decision);
        }

        IEnumerator RunAlphaZeroCoroutine(SentisAlphaZeroMctsPolicy az, BotBattleObservation obs, int slot, Action<BotDecisionResult> onReady)
        {
            BotDecisionResult result = default;
            yield return az.SearchCoroutine(obs, simsPerFrame: 4, onDone: r => result = r);
            Thinking = false;
            pendingSearch = null;
            if (battle == null || battle.Phase == BattlePhase.Victory || battle.Phase == BattlePhase.Defeat)
                yield break;
            Telemetry.RecordDecision(result);
            Telemetry.RegisterEnemyAction(slot, result.action, battle.enemies);
            onReady?.Invoke(result);
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && (kb.f3Key.wasPressedThisFrame || kb.bKey.wasPressedThisFrame))
                showDebugOverlay = !showDebugOverlay;
        }

        void OnDisable() => CancelPendingSearch();

        void OnDestroy()
        {
            CancelPendingSearch();
            if (battle != null)
            {
                battle.BattleFinished -= OnBattleFinished;
                battle.BattleRestarted -= OnBattleRestarted;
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
            if (battle == null || battle.manualSimulation) return;
            EnsurePolicies();
            EnsureStyles();

            // Always-visible compact toggle button at top-center (works even when laptop FnLock remaps F3)
            float pillW = 132f;
            float pillH = 28f;
            if (GUI.Button(new Rect((Screen.width - pillW) * 0.5f, 12f, pillW, pillH),
                showDebugOverlay ? "AI HUD [B/F3] ✓" : "AI HUD [B/F3]", pillStyle))
            {
                showDebugOverlay = !showDebugOverlay;
            }

            if (!showDebugOverlay) return;

            float panelW = 360f;
            float panelH = 385f;
            var rect = new Rect(14f, 68f, panelW, panelH);
            Color prev = GUI.color;
            GUI.color = new Color(0.03f, 0.06f, 0.11f, 0.93f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = prev;
            GUI.Box(rect, "", boxStyle);

            float x = rect.x + 12f;
            float y = rect.y + 8f;
            float w = panelW - 24f;

            GUI.Label(new Rect(x, y, w, 22f), "DEEP BOT AI TELEMETRY  [F3 TOGGLE]", titleStyle);
            y += 24f;

            // Live Policy Switcher buttons
            string[] names = { "Modulo", "Greedy", "PPO+GRU", "AlphaZero" };
            float bw = (w - 9f) / 4f;
            for (int i = 0; i < 4; i++)
            {
                bool sel = (int)activePolicy == i;
                if (GUI.Button(new Rect(x + i * (bw + 3f), y, bw, 24f), names[i], sel ? activeButtonStyle : buttonStyle))
                    activePolicy = (BotPolicyKind)i;
            }
            y += 30f;

            // Level slider (1..30) for live committee demo
            float tau = BattleStateExtractor.TemperatureForLevel(levelGlobal, Telemetry.DdaTemperatureOffset);
            float alpha = BattleStateExtractor.OpponentAwarenessAlpha(levelGlobal);
            int sims = BattleStateExtractor.MctsSimulationsForLevel(levelGlobal);
            GUI.Label(new Rect(x, y, w, 18f), $"Level: {levelGlobal}/30  |  τ={tau:F2}  |  α(GRU)={alpha:F2}  |  MCTS={sims}", labelStyle);
            y += 20f;
            levelGlobal = Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(x, y, w, 16f), levelGlobal, 1f, 30f));
            y += 20f;

            string ppoStatus = ppoPolicy.IsModelLoaded ? "ONNX OK" : "FALLBACK";
            string azStatus = alphaZeroPolicy.IsModelLoaded ? "ONNX OK" : "FALLBACK";
            GUI.Label(new Rect(x, y, w, 18f), $"Models: PPO [{ppoStatus}]  |  AZ [{azStatus}]  |  DDA Δτ={Telemetry.DdaTemperatureOffset:+0.00;-0.00;0.00}", smallStyle);
            y += 20f;

            GUI.Label(
                new Rect(x, y, w, 18f),
                $"Player Habits: Dodge {Telemetry.RecentDodgeRate * 100f:F0}% | Early {Telemetry.RecentEarlyRate * 100f:F0}% | Late {Telemetry.RecentLateRate * 100f:F0}%",
                smallStyle);
            y += 22f;

            if (Telemetry.HasDecision)
            {
                var d = Telemetry.LastDecision;
                GUI.Label(
                    new Rect(x, y, w, 20f),
                    $"Last: {d.action}  |  V(s)={d.stateValue:+0.00;-0.00}  |  {d.inferenceMs:F2} ms (avg {Telemetry.AverageInferenceMs:F2} ms)",
                    labelStyle);
                y += 22f;

                if (d.probabilities != null)
                {
                    for (int i = 0; i < d.probabilities.Length && i < BattleStateExtractor.ActionLabels.Length; i++)
                    {
                        float p = Mathf.Clamp01(d.probabilities[i]);
                        GUI.Label(new Rect(x, y, 125f, 18f), BattleStateExtractor.ActionLabels[i], smallStyle);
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
                GUI.Label(new Rect(x, y, w, 24f), Thinking ? "AlphaZero MCTS searching..." : "Waiting for enemy turn...", smallStyle);
            }
        }
    }
}
