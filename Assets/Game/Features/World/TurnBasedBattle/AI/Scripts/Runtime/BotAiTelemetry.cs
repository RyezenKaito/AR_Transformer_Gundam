using System;
using System.Collections.Generic;
using UnityEngine;

namespace TurnBasedBattle.AI
{
    /// <summary>
    /// Tracks real-time player dodge timing habits, rolling 6-turn player history,
    /// per-enemy tactical cooldowns/buffs, and cross-battle Dynamic Difficulty Adjustment (DDA).
    /// </summary>
    public sealed class BotAiTelemetry
    {
        public const int MaxEnemies = 3;
        public const int NumActions = 6;
        public const int HistoryLen = 6;
        public const int HistoryDim = 6;

        const string PrefLossStreakKey = "Gundam.BotAI.LossStreak";
        const string PrefLastStageKey = "Gundam.BotAI.LastStage";
        const string PrefDominantWinStreakKey = "Gundam.BotAI.DomWinStreak";

        readonly List<float> recentDodges = new List<float>(16);
        readonly List<float> recentEarly = new List<float>(16);
        readonly List<float> recentLate = new List<float>(16);
        readonly float[] oppHistory = new float[HistoryLen * HistoryDim];

        readonly int[,] cooldowns = new int[MaxEnemies, NumActions];
        readonly bool[] tacticalGuard = new bool[MaxEnemies];
        readonly bool[] overdriveBuff = new bool[MaxEnemies];
        readonly int[] lastAction = new int[MaxEnemies];
        readonly int[] repeatCount = new int[MaxEnemies];

        public int GuardTurns { get; private set; }
        public int SkillTurns { get; private set; }
        public int TotalDecisions { get; private set; }
        public float CumulativeInferenceMs { get; private set; }
        public float AverageInferenceMs => TotalDecisions > 0 ? CumulativeInferenceMs / TotalDecisions : 0f;
        public BotDecisionResult LastDecision { get; private set; }
        public bool HasDecision { get; private set; }
        public float DdaTemperatureOffset { get; private set; }

        public float RecentDodgeRate => RecentAverage(recentDodges, 5);
        public float RecentEarlyRate => RecentAverage(recentEarly, 5);
        public float RecentLateRate => RecentAverage(recentLate, 5);

        public void ResetBattle(string stageKey)
        {
            recentDodges.Clear();
            recentEarly.Clear();
            recentLate.Clear();
            Array.Clear(oppHistory, 0, oppHistory.Length);
            Array.Clear(cooldowns, 0, cooldowns.Length);
            Array.Clear(tacticalGuard, 0, tacticalGuard.Length);
            Array.Clear(overdriveBuff, 0, overdriveBuff.Length);
            for (int i = 0; i < MaxEnemies; i++)
            {
                lastAction[i] = -1;
                repeatCount[i] = 0;
            }
            GuardTurns = 0;
            SkillTurns = 0;
            HasDecision = false;
            RefreshDdaOffset(stageKey);
        }

        public void RefreshDdaOffset(string stageKey)
        {
            string lastStage = PlayerPrefs.GetString(PrefLastStageKey, "");
            int losses = lastStage == stageKey ? PlayerPrefs.GetInt(PrefLossStreakKey, 0) : 0;
            int domWins = PlayerPrefs.GetInt(PrefDominantWinStreakKey, 0);
            float offset = 0f;
            if (losses >= 2) offset += 0.25f;
            if (domWins >= 3) offset -= 0.10f;
            DdaTemperatureOffset = offset;
        }

        public void RecordBattleOutcome(string stageKey, bool playerWon, float playerHpRatio)
        {
            if (playerWon)
            {
                PlayerPrefs.SetInt(PrefLossStreakKey, 0);
                int domWins = playerHpRatio >= 0.70f ? PlayerPrefs.GetInt(PrefDominantWinStreakKey, 0) + 1 : 0;
                PlayerPrefs.SetInt(PrefDominantWinStreakKey, domWins);
            }
            else
            {
                string lastStage = PlayerPrefs.GetString(PrefLastStageKey, "");
                int losses = (lastStage == stageKey ? PlayerPrefs.GetInt(PrefLossStreakKey, 0) : 0) + 1;
                PlayerPrefs.SetString(PrefLastStageKey, stageKey);
                PlayerPrefs.SetInt(PrefLossStreakKey, losses);
                PlayerPrefs.SetInt(PrefDominantWinStreakKey, 0);
            }
            PlayerPrefs.Save();
            RefreshDdaOffset(stageKey);
        }

        public void RecordPlayerAction(BattleActionKind kind)
        {
            if (kind == BattleActionKind.Guard) GuardTurns++;
            else if (kind == BattleActionKind.Skill) SkillTurns++;

            // Shift history window left by 1 turn (6 floats)
            Array.Copy(oppHistory, HistoryDim, oppHistory, 0, (HistoryLen - 1) * HistoryDim);
            int baseIdx = (HistoryLen - 1) * HistoryDim;
            oppHistory[baseIdx + 0] = kind == BattleActionKind.Attack ? 1f : 0f;
            oppHistory[baseIdx + 1] = kind == BattleActionKind.Skill ? 1f : 0f;
            oppHistory[baseIdx + 2] = kind == BattleActionKind.Guard ? 1f : 0f;
            oppHistory[baseIdx + 3] = kind == BattleActionKind.EarthPrison ? 1f : 0f;
            oppHistory[baseIdx + 4] = RecentDodgeRate;
            oppHistory[baseIdx + 5] = RecentEarlyRate;
        }

        public void ClearAllEnemyTacticalGuards()
        {
            Array.Clear(tacticalGuard, 0, tacticalGuard.Length);
        }

        public void RecordDodgeTelemetry(bool dodged, bool pressedEarly, bool pressedLate)
        {
            recentDodges.Add(dodged ? 1f : 0f);
            recentEarly.Add(pressedEarly ? 1f : 0f);
            recentLate.Add(pressedLate ? 1f : 0f);
            if (recentDodges.Count > 12)
            {
                recentDodges.RemoveAt(0);
                recentEarly.RemoveAt(0);
                recentLate.RemoveAt(0);
            }
            int baseIdx = (HistoryLen - 1) * HistoryDim;
            oppHistory[baseIdx + 4] = RecentDodgeRate;
            oppHistory[baseIdx + 5] = RecentEarlyRate;
        }

        public void CopyHistoryTo(float[] destination)
        {
            Array.Copy(oppHistory, destination, Math.Min(oppHistory.Length, destination.Length));
        }

        public int GetCooldown(int slot, BotTacticalAction action)
        {
            if (slot < 0 || slot >= MaxEnemies) return 0;
            return cooldowns[slot, (int)action];
        }

        public bool IsTacticalGuarding(int slot)
        {
            return slot >= 0 && slot < MaxEnemies && tacticalGuard[slot];
        }

        public bool ConsumeOverdriveBuff(int slot)
        {
            if (slot < 0 || slot >= MaxEnemies || !overdriveBuff[slot]) return false;
            overdriveBuff[slot] = false;
            return true;
        }

        public void TickEnemyCooldowns(int slot)
        {
            if (slot < 0 || slot >= MaxEnemies) return;
            for (int a = 0; a < NumActions; a++)
                if (cooldowns[slot, a] > 0) cooldowns[slot, a]--;
        }

        public void RegisterEnemyAction(int slot, BotTacticalAction action, BattleActor[] enemies)
        {
            if (slot < 0 || slot >= MaxEnemies) return;
            int a = (int)action;
            if (lastAction[slot] == a) repeatCount[slot]++;
            else { lastAction[slot] = a; repeatCount[slot] = 1; }

            switch (action)
            {
                case BotTacticalAction.HeavyCombo:
                    cooldowns[slot, a] = 2;
                    break;
                case BotTacticalAction.DelayedFeint:
                    cooldowns[slot, a] = 2;
                    break;
                case BotTacticalAction.GuardBreakShot:
                    cooldowns[slot, a] = 2;
                    break;
                case BotTacticalAction.TacticalGuard:
                    cooldowns[slot, a] = 3;
                    tacticalGuard[slot] = true;
                    break;
                case BotTacticalAction.SquadOverdrive:
                    cooldowns[slot, a] = 3;
                    int buffed = 0;
                    if (enemies != null)
                    {
                        for (int i = slot + 1; i < enemies.Length && i < MaxEnemies; i++)
                        {
                            if (enemies[i] != null && enemies[i].gameObject.activeSelf && !enemies[i].Dead)
                            {
                                overdriveBuff[i] = true;
                                buffed++;
                            }
                        }
                    }
                    if (buffed == 0) overdriveBuff[slot] = true;
                    break;
            }
        }

        public void RecordDecision(BotDecisionResult decision)
        {
            LastDecision = decision;
            HasDecision = true;
            TotalDecisions++;
            CumulativeInferenceMs += decision.inferenceMs;
        }

        static float RecentAverage(List<float> buffer, int k)
        {
            int count = buffer.Count;
            if (count == 0) return 0f;
            int start = Math.Max(0, count - k);
            float sum = 0f;
            for (int i = start; i < count; i++) sum += buffer[i];
            return sum / (count - start);
        }
    }
}
