using System;

namespace TurnBasedBattle.AI
{
    public enum BotTacticalAction
    {
        QuickStrike = 0,
        HeavyCombo = 1,
        DelayedFeint = 2,
        GuardBreakShot = 3,
        TacticalGuard = 4,
        SquadOverdrive = 5
    }

    public enum BotPolicyKind
    {
        RuleBasedModulo = 0,
        HeuristicGreedy = 1,
        SentisPpoGru = 2,
        SentisAlphaZeroMcts = 3
    }

    public struct BotDecisionResult
    {
        public BotTacticalAction action;
        public float[] probabilities;
        public float stateValue;
        public float temperature;
        public float opponentAlpha;
        public int mctsSimulations;
        public float inferenceMs;
        public string policyName;
        public bool usedFallback;
    }

    public interface IBotDecisionPolicy : IDisposable
    {
        BotPolicyKind Kind { get; }
        string DisplayName { get; }
        bool IsModelLoaded { get; }
        BotDecisionResult ChooseAction(BotBattleObservation observation);
    }
}
