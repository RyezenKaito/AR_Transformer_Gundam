using System.Diagnostics;

namespace TurnBasedBattle.AI
{
    /// <summary>
    /// Baseline 1: Original TurnBattleManager.cs deterministic modulo rule.
    /// Also serves as guaranteed zero-dependency fallback if ONNX assets are absent.
    /// </summary>
    public sealed class RuleBasedBotPolicy : IBotDecisionPolicy
    {
        public BotPolicyKind Kind => BotPolicyKind.RuleBasedModulo;
        public string DisplayName => "Rule-Based Modulo";
        public bool IsModelLoaded => true;

        public BotDecisionResult ChooseAction(BotBattleObservation obs)
        {
            bool combo = obs.enemyCombosEnabled
                && obs.actionMask[(int)BotTacticalAction.HeavyCombo] >= 0.5f
                && obs.playerTurn >= 2
                && ((obs.playerTurn + obs.enemySlot) % 2 == 0);

            var chosen = combo ? BotTacticalAction.HeavyCombo : BotTacticalAction.QuickStrike;
            var probs = new float[BotBattleObservation.NumActions];
            probs[(int)chosen] = 1f;
            return new BotDecisionResult
            {
                action = chosen,
                probabilities = probs,
                stateValue = 0f,
                temperature = 0f,
                opponentAlpha = 0f,
                mctsSimulations = 0,
                inferenceMs = 0.01f,
                policyName = DisplayName,
                usedFallback = false
            };
        }

        public void Dispose() { }
    }

    /// <summary>
    /// Baseline 2: 1-step Myopic Heuristic Greedy policy maximizing immediate expected damage.
    /// Demonstrates why greedy struggles against EarthPrison (never chooses TacticalGuard).
    /// </summary>
    public sealed class GreedyBotPolicy : IBotDecisionPolicy
    {
        public BotPolicyKind Kind => BotPolicyKind.HeuristicGreedy;
        public string DisplayName => "Heuristic Greedy (1-Step)";
        public bool IsModelLoaded => true;

        public BotDecisionResult ChooseAction(BotBattleObservation obs)
        {
            var sw = Stopwatch.StartNew();
            float guardMult = obs.playerGuarding ? 0.5f : 1f;
            float bestScore = -1f;
            BotTacticalAction best = BotTacticalAction.QuickStrike;
            var scores = new float[BotBattleObservation.NumActions];

            for (int i = 0; i < BotBattleObservation.NumActions; i++)
            {
                if (obs.actionMask[i] < 0.5f) continue;
                float s = (BotTacticalAction)i switch
                {
                    BotTacticalAction.QuickStrike => 80f * guardMult,
                    BotTacticalAction.HeavyCombo => 110f * guardMult,
                    BotTacticalAction.DelayedFeint => 88f * guardMult,
                    BotTacticalAction.GuardBreakShot => obs.playerGuarding ? 120f : 52f,
                    BotTacticalAction.TacticalGuard => 0f,
                    BotTacticalAction.SquadOverdrive => 45f * guardMult,
                    _ => 0f
                };
                scores[i] = s;
                if (s > bestScore)
                {
                    bestScore = s;
                    best = (BotTacticalAction)i;
                }
            }

            var probs = new float[BotBattleObservation.NumActions];
            probs[(int)best] = 1f;
            sw.Stop();
            return new BotDecisionResult
            {
                action = best,
                probabilities = probs,
                stateValue = 0f,
                temperature = 0f,
                opponentAlpha = 0f,
                mctsSimulations = 0,
                inferenceMs = (float)sw.Elapsed.TotalMilliseconds,
                policyName = DisplayName,
                usedFallback = false
            };
        }

        public void Dispose() { }
    }
}
