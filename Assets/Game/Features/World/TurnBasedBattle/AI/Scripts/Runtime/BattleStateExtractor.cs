using System;
using UnityEngine;

namespace TurnBasedBattle.AI
{
    public sealed class BotBattleObservation
    {
        public const int StateDim = 32;
        public const int HistoryLen = 6;
        public const int HistoryDim = 6;
        public const int NumActions = 6;

        public readonly float[] state = new float[StateDim];
        public readonly float[] oppHistory = new float[HistoryLen * HistoryDim];
        public readonly float[] actionMask = new float[NumActions];

        public int levelGlobal = 1;
        public int regionIndex;
        public float regionDifficulty = 1f;
        public bool progressive = true;
        public int enemySlot;
        public bool isBoss;
        public bool playerGuarding;
        public float playerHpRatio = 1f;
        public float ultimateRatio;
        public float selfHpRatio = 1f;
        public float estimatedDodgeRate;
        public float earlyPressRate;
        public float ddaTempOffset;
        public int livingEnemies = 1;
        public int playerTurn = 1;
        public bool enemyCombosEnabled = true;
        public bool skillReady = true;
        public bool hasAllyActingAfter;
    }

    /// <summary>
    /// Extracts the exact 32-dim normalized State Vector, (6,6) Player History matrix,
    /// and 6-dim Action Mask matching Tools/BotAI/sim_env.py bit-for-bit.
    /// </summary>
    public static class BattleStateExtractor
    {
        public static readonly string[] ActionLabels =
        {
            "QuickStrike",
            "HeavyCombo",
            "DelayedFeint",
            "GuardBreakShot",
            "TacticalGuard",
            "SquadOverdrive"
        };

        public static float TemperatureForLevel(int levelGlobal, float ddaOffset = 0f)
        {
            int lvl = Mathf.Clamp(levelGlobal, 1, 30);
            float baseTemp = 0.15f + 1.85f * Mathf.Exp(-0.10f * (lvl - 1));
            return Mathf.Clamp(baseTemp + ddaOffset, 0.10f, 2.50f);
        }

        public static float OpponentAwarenessAlpha(int levelGlobal)
        {
            return Mathf.Clamp01((levelGlobal - 10f) / 15f);
        }

        public static int MctsSimulationsForLevel(int levelGlobal)
        {
            int lvl = Mathf.Clamp(levelGlobal, 1, 30);
            if (lvl <= 5) return 0;
            if (lvl <= 10) return 10;
            if (lvl <= 15) return 25;
            if (lvl <= 20) return 50;
            if (lvl <= 25) return 90;
            return 160;
        }

        public static BotBattleObservation Extract(
            TurnBattleManager battle,
            BattleActor enemy,
            BotAiTelemetry telemetry,
            int levelGlobal,
            int regionIndex,
            float regionDifficulty,
            bool progressive,
            bool isBoss,
            BotBattleObservation reuse = null)
        {
            var obs = reuse ?? new BotBattleObservation();
            Array.Clear(obs.state, 0, obs.state.Length);
            Array.Clear(obs.actionMask, 0, obs.actionMask.Length);

            int slot = Array.IndexOf(battle.enemies, enemy);
            if (slot < 0) slot = Mathf.Clamp(enemy ? enemy.actorId : 0, 0, 2);

            int livingCount = 0;
            bool allyAfter = false;
            float ally1Hp = 0f, ally2Hp = 0f;
            int allyCursor = 0;
            for (int i = 0; i < battle.enemies.Length; i++)
            {
                var e = battle.enemies[i];
                bool alive = e != null && e.gameObject.activeSelf && !e.Dead;
                if (alive)
                {
                    livingCount++;
                    if (i > slot) allyAfter = true;
                }
                if (i != slot)
                {
                    float ratio = alive ? Mathf.Clamp01(e.HP / Mathf.Max(1f, e.maxHP)) : 0f;
                    if (allyCursor == 0) ally1Hp = ratio;
                    else if (allyCursor == 1) ally2Hp = ratio;
                    allyCursor++;
                }
            }

            float playerHpRatio = battle.player ? Mathf.Clamp01(battle.player.HP / Mathf.Max(1f, battle.player.maxHP)) : 1f;
            float ultRatio = Mathf.Clamp01(battle.Ultimate / 100f);
            int skillWait = battle.SkillWait;
            float selfHpRatio = enemy ? Mathf.Clamp01(enemy.HP / Mathf.Max(1f, enemy.maxHP)) : 1f;
            int lvl = Mathf.Clamp(levelGlobal, 1, 30);
            int reg = Mathf.Clamp(regionIndex, 0, 5);
            float turns = Mathf.Max(1f, battle.PlayerTurn);

            // 1. Player Stats [0..5]
            obs.state[0] = playerHpRatio;
            obs.state[1] = ultRatio;
            obs.state[2] = battle.Guarding ? 1f : 0f;
            obs.state[3] = skillWait == 0 ? 1f : 0f;
            obs.state[4] = Mathf.Clamp01(skillWait / 3f);
            obs.state[5] = battle.EasyDodge ? 1f : 0f;

            // 2. Self & Squad [6..14]
            obs.state[6] = selfHpRatio;
            obs.state[7] = slot / 2f;
            obs.state[8] = Mathf.Clamp01(telemetry.GetCooldown(slot, BotTacticalAction.HeavyCombo) / 3f);
            obs.state[9] = Mathf.Clamp01(telemetry.GetCooldown(slot, BotTacticalAction.TacticalGuard) / 3f);
            obs.state[10] = ally1Hp;
            obs.state[11] = ally2Hp;
            obs.state[12] = livingCount / 3f;
            obs.state[13] = isBoss ? 1f : 0f;
            obs.state[14] = Mathf.Clamp01(battle.PlayerTurn / 20f);

            // 3. Player Habit Telemetry [15..20]
            obs.state[15] = telemetry.RecentDodgeRate;
            obs.state[16] = telemetry.RecentEarlyRate;
            obs.state[17] = telemetry.RecentLateRate;
            obs.state[18] = Mathf.Clamp01(telemetry.GuardTurns / turns);
            obs.state[19] = Mathf.Clamp01(telemetry.SkillTurns / turns);
            obs.state[20] = battle.Ultimate >= 100f ? 1f : Mathf.Clamp01((battle.Ultimate - 70f) / 30f);

            // 4. Map & Level Context [21..31]
            obs.state[21] = lvl / 30f;
            obs.state[22] = Mathf.Clamp01((regionDifficulty - 1f) / 0.25f);
            obs.state[23] = progressive ? 1f : 0f;
            obs.state[24 + reg] = 1f;
            obs.state[30] = (reg == 5 || (enemy && enemy.zeroGravity)) ? 1f : 0f;
            obs.state[31] = (livingCount >= 2 && allyAfter) ? 1f : 0f;

            telemetry.CopyHistoryTo(obs.oppHistory);

            // Action Mask matching sim_env.py
            bool combosOk = battle.tuning != null && battle.tuning.enemyCombos && battle.tuning.enemyCombo != null;
            obs.actionMask[(int)BotTacticalAction.QuickStrike] = 1f;
            if (combosOk && telemetry.GetCooldown(slot, BotTacticalAction.HeavyCombo) == 0)
                obs.actionMask[(int)BotTacticalAction.HeavyCombo] = 1f;
            if (lvl >= 6 && telemetry.GetCooldown(slot, BotTacticalAction.GuardBreakShot) == 0)
                obs.actionMask[(int)BotTacticalAction.GuardBreakShot] = 1f;
            if (lvl >= 11 && telemetry.GetCooldown(slot, BotTacticalAction.DelayedFeint) == 0)
                obs.actionMask[(int)BotTacticalAction.DelayedFeint] = 1f;
            if (lvl >= 11 && telemetry.GetCooldown(slot, BotTacticalAction.TacticalGuard) == 0)
                obs.actionMask[(int)BotTacticalAction.TacticalGuard] = 1f;
            if ((lvl >= 21 || isBoss) && (livingCount >= 2 || isBoss) && telemetry.GetCooldown(slot, BotTacticalAction.SquadOverdrive) == 0)
                obs.actionMask[(int)BotTacticalAction.SquadOverdrive] = 1f;

            obs.levelGlobal = lvl;
            obs.regionIndex = reg;
            obs.regionDifficulty = regionDifficulty;
            obs.progressive = progressive;
            obs.enemySlot = slot;
            obs.isBoss = isBoss;
            obs.playerGuarding = battle.Guarding;
            obs.playerHpRatio = playerHpRatio;
            obs.ultimateRatio = ultRatio;
            obs.selfHpRatio = selfHpRatio;
            obs.estimatedDodgeRate = telemetry.RecentDodgeRate;
            obs.earlyPressRate = telemetry.RecentEarlyRate;
            obs.ddaTempOffset = telemetry.DdaTemperatureOffset;
            obs.livingEnemies = livingCount;
            obs.playerTurn = battle.PlayerTurn;
            obs.enemyCombosEnabled = combosOk;
            obs.skillReady = skillWait == 0;
            obs.hasAllyActingAfter = allyAfter;
            return obs;
        }

        public static BotTacticalAction SampleFromLogits(
            float[] logits,
            float[] mask,
            float temperature,
            bool deterministic,
            out float[] probabilities)
        {
            probabilities = new float[BotBattleObservation.NumActions];
            float invTemp = 1f / Mathf.Max(0.05f, temperature);
            float maxLogit = float.NegativeInfinity;
            int validCount = 0;
            int singleValid = 0;

            for (int i = 0; i < probabilities.Length; i++)
            {
                if (mask[i] < 0.5f) continue;
                validCount++;
                singleValid = i;
                float scaled = logits[i] * invTemp;
                if (scaled > maxLogit) maxLogit = scaled;
            }

            if (validCount <= 1)
            {
                probabilities[singleValid] = 1f;
                return (BotTacticalAction)singleValid;
            }

            float sum = 0f;
            int bestIdx = singleValid;
            float bestProb = -1f;
            for (int i = 0; i < probabilities.Length; i++)
            {
                if (mask[i] < 0.5f) { probabilities[i] = 0f; continue; }
                float e = Mathf.Exp(Mathf.Clamp(logits[i] * invTemp - maxLogit, -30f, 0f));
                probabilities[i] = e;
                sum += e;
            }
            if (sum <= 1e-8f)
            {
                float u = 1f / validCount;
                for (int i = 0; i < probabilities.Length; i++) probabilities[i] = mask[i] >= 0.5f ? u : 0f;
                return (BotTacticalAction)singleValid;
            }
            for (int i = 0; i < probabilities.Length; i++)
            {
                probabilities[i] /= sum;
                if (probabilities[i] > bestProb) { bestProb = probabilities[i]; bestIdx = i; }
            }

            if (deterministic) return (BotTacticalAction)bestIdx;

            float roll = UnityEngine.Random.value;
            float acc = 0f;
            for (int i = 0; i < probabilities.Length; i++)
            {
                if (mask[i] < 0.5f) continue;
                acc += probabilities[i];
                if (roll <= acc) return (BotTacticalAction)i;
            }
            return (BotTacticalAction)bestIdx;
        }
    }
}
