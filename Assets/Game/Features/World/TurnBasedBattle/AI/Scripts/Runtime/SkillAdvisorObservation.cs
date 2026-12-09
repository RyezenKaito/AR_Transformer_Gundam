using System;
using GundamGame.CombatDemo;
using GundamGame.Unicorn;
using UnityEngine;

namespace TurnBasedBattle.AI
{
    public sealed class SkillAdvisorObservation
    {
        public const int StateDim = 40;
        public const int HistoryLen = 6;
        public const int HistoryDim = 6;
        public const int NumSkills = 4;
        public const int NumReasons = 6;

        public readonly float[] state = new float[StateDim];
        public readonly float[] bossHistory = new float[HistoryLen * HistoryDim];
        public readonly float[] actionMask = new float[NumSkills];

        public int gundamKind; // 0=Unicorn, 1=StrikeRouge, 2=Extreme
        public int targetSlot;
        public int livingEnemies = 1;
        public bool targetArmorBroken;
        public float playerHpRatio = 1f;
        public float playerArmorRatio = 1f;
        public int burst;
    }

    public sealed class SkillAdviceResult
    {
        public int recommendedSkillIndex;
        public int secondSkillIndex = -1;
        public int recommendedTargetIndex;
        public float[] skillProbabilities = new float[SkillAdvisorObservation.NumSkills];
        public float[] qValues = new float[SkillAdvisorObservation.NumSkills];
        public float winProbability;
        public int reasonIndex;
        public string reasonHeadline = "";
        public string reasonDetail = "";
        public bool isCloseDecision;
        public float calibratedTemperature = 0.68f;
        public int evaluatedTargets = 1;
        public float inferenceMs;
        public bool usedOnnxModel;
        public string policyLabel = "";
    }

    /// <summary>
    /// Extracts the exact 40-dim state vector, (6,6) boss_history matrix, and 4-dim action_mask
    /// matching Tools/SkillAdvisorAI/advisor_env.py bit-for-bit.
    /// </summary>
    public static class SkillAdvisorStateExtractor
    {
        static readonly float[] UnicornComboShares = { 0.12f, 0.12f, 0.22f, 0.54f };

        public static int DetectGundamKind(CharacterBattlePackage pkg)
        {
            if (pkg == null) return 0;
            if (pkg.extreme != null) return 2;
            if (pkg.rouge != null) return 1;
            return 0;
        }

        public static int GetBurst(CharacterBattlePackage pkg)
        {
            if (pkg == null) return 0;
            if (pkg.extreme != null) return pkg.extreme.Burst;
            if (pkg.unicorn != null) return pkg.unicorn.Burst;
            if (pkg.rouge != null) return pkg.rouge.Burst;
            return 0;
        }

        public static int GetBuffTurns(CharacterBattlePackage pkg)
        {
            if (pkg == null) return 0;
            if (pkg.unicorn != null) return Mathf.Max(0, pkg.unicorn.BuffTurns);
            return 0;
        }

        public static int GetEffectiveAttack(CharacterBattlePackage pkg)
        {
            if (pkg == null || pkg.player == null) return 100;
            if (pkg.unicorn != null) return pkg.unicorn.EffectiveAttack;
            return pkg.player.attack;
        }

        public static bool IsSkillBuff(int gundamKind, int slot) => (gundamKind == 0 || gundamKind == 2) && slot == 1;
        public static bool IsSkillArea(int gundamKind, int slot) => gundamKind == 2 ? slot >= 2 : (gundamKind == 1 && slot == 2);
        public static float SplashRatio(int gundamKind, int slot) => (gundamKind == 1 && slot == 3) ? 0.38f : 0f;

        public static void EstimateSkillImpact(
            CharacterBattlePackage pkg,
            CharacterCombatProfile profile,
            int gundamKind,
            int skillSlot,
            DemoFighter target,
            bool splash,
            out int hpDamage,
            out float armorDamageDealt,
            out bool breaksArmorNow)
        {
            hpDamage = 0;
            armorDamageDealt = 0f;
            breaksArmorNow = false;
            if (pkg == null || pkg.player == null || profile == null || profile.skills == null ||
                skillSlot < 0 || skillSlot >= profile.skills.Length || target == null || !target.IsAlive ||
                IsSkillBuff(gundamKind, skillSlot))
                return;

            var skill = profile.skills[skillSlot];
            float guard = 1f;
            if (target.TryGetComponent<EnemyBrain>(out var brain) && brain.Guarding &&
                Vector3.Dot(target.transform.forward, (pkg.player.transform.position - target.transform.position).normalized) > 0.25f)
                guard = 0.42f;

            float effAtk = GetEffectiveAttack(pkg);
            float raw = effAtk * skill.damageMultiplier * 100f / (100f + target.defense);
            float armorDmg = (effAtk * 0.5f + pkg.player.breakDamage * 0.5f) * skill.armorMultiplier * guard;
            if (splash)
            {
                float sp = SplashRatio(gundamKind, skillSlot);
                float f = sp > 0f ? sp : 0.5f;
                raw *= f;
                armorDmg *= f;
            }

            float armor = target.Armor;
            bool wasArmored = armor > 0.001f;
            int remaining = target.Health;
            float totalArmDealt = 0f;

            float[] shares = GetHitShares(gundamKind, skillSlot);
            for (int h = 0; h < shares.Length && remaining > 0; h++)
            {
                float share = shares[h];
                if (share <= 0f) continue;
                float mult = guard * (armor > 0.001f ? 0.5f : 1f);
                int hitHp = Mathf.Max(1, Mathf.RoundToInt(raw * share * mult));
                remaining = Mathf.Max(0, remaining - hitHp);
                float aStep = Mathf.Min(armor, armorDmg * share);
                armor = Mathf.Max(0f, armor - armorDmg * share);
                totalArmDealt += aStep;
            }

            hpDamage = target.Health - remaining;
            armorDamageDealt = totalArmDealt;
            breaksArmorNow = wasArmored && armor <= 0.001f;
        }

        static float[] GetHitShares(int gundamKind, int slot)
        {
            if (gundamKind == 0) // Unicorn
                return slot == 3 ? UnicornComboShares : SingleHit;
            if (gundamKind == 2) // Extreme
                return slot == 3 ? ExtremeUltShares : SingleHit;
            // Strike Rouge
            return slot switch
            {
                1 => TwoHits,
                3 => RougeUltShares,
                _ => ThreeHits
            };
        }

        static readonly float[] SingleHit = { 1f };
        static readonly float[] TwoHits = { 0.5f, 0.5f };
        static readonly float[] ThreeHits = { 1f / 3f, 1f / 3f, 1f / 3f };
        static readonly float[] ExtremeUltShares = { 0.30f, 0.70f };
        static readonly float[] RougeUltShares = { 1f / 3f, 1f / 6f, 1f / 6f, 1f / 6f, 1f / 6f };

        public static SkillAdvisorObservation Extract(
            CharacterBattlePackage pkg,
            CharacterCombatProfile profile,
            DemoFighter[] opponents,
            int targetSlot,
            float[] bossHistory36,
            bool[] externalLockedSkills,
            int turnNumber,
            float recentEnemyDmgRatio,
            int levelGlobal,
            bool isHighThreatTier,
            bool isFinalDomainBossBattle,
            bool domainTriggered,
            SkillAdvisorObservation reuse = null)
        {
            var obs = reuse ?? new SkillAdvisorObservation();
            Array.Clear(obs.state, 0, obs.state.Length);
            Array.Clear(obs.actionMask, 0, obs.actionMask.Length);

            int gundamKind = DetectGundamKind(pkg);
            obs.gundamKind = gundamKind;

            int livingCount = 0;
            int firstLiving = 0;
            int bossRefHp = 1;
            DemoFighter primaryBoss = null;

            if (opponents != null)
            {
                for (int i = 0; i < opponents.Length; i++)
                {
                    var e = opponents[i];
                    if (e != null && e.IsAlive)
                    {
                        if (livingCount == 0) firstLiving = i;
                        livingCount++;
                        if (e.maxHealth > bossRefHp) bossRefHp = e.maxHealth;
                        if (primaryBoss == null && (e.StoryBoss != null || e.ChallengeBoss != null))
                            primaryBoss = e;
                    }
                }
            }

            if (opponents == null || opponents.Length == 0 || targetSlot < 0 || targetSlot >= opponents.Length || opponents[targetSlot] == null || !opponents[targetSlot].IsAlive)
                targetSlot = firstLiving;

            DemoFighter target = (opponents != null && targetSlot >= 0 && targetSlot < opponents.Length) ? opponents[targetSlot] : null;
            if (primaryBoss == null) primaryBoss = target;

            var player = pkg != null ? pkg.player : null;
            float pHpRatio = player != null ? Mathf.Clamp01(player.Health / (float)Mathf.Max(1, player.maxHealth)) : 1f;
            float pArmRatio = player != null && player.maxArmor > 0 ? Mathf.Clamp01(player.Armor / player.maxArmor) : 0f;
            int burst = GetBurst(pkg);
            int buffTurns = GetBuffTurns(pkg);

            // [0..5] Player vitals
            obs.state[0] = pHpRatio;
            obs.state[1] = pArmRatio;
            obs.state[2] = (player != null && player.ArmorBroken) ? 1f : 0f;
            obs.state[3] = Mathf.Clamp01(burst / (float)CharacterCombatProfile.MaximumBurst);
            obs.state[4] = buffTurns > 0 ? 1f : 0f;
            obs.state[5] = Mathf.Clamp01(buffTurns / 3f);

            // [6..8] Gundam One-Hot
            obs.state[6 + Mathf.Clamp(gundamKind, 0, 2)] = 1f;

            // [9..12] Expected HP damage ratio, [13..16] Expected Armor break ratio
            for (int s = 0; s < SkillAdvisorObservation.NumSkills; s++)
            {
                if (IsSkillBuff(gundamKind, s))
                {
                    obs.state[9 + s] = 0f;
                    obs.state[13 + s] = 0f;
                    continue;
                }
                if (IsSkillArea(gundamKind, s))
                {
                    int totHp = 0;
                    float bestArm = 0f;
                    if (opponents != null)
                    {
                        for (int i = 0; i < opponents.Length; i++)
                        {
                            var e = opponents[i];
                            if (e == null || !e.IsAlive) continue;
                            EstimateSkillImpact(pkg, profile, gundamKind, s, e, false, out int hd, out float ad, out bool broke);
                            totHp += hd;
                            if (!e.ArmorBroken)
                                bestArm = Mathf.Max(bestArm, broke ? 1f : ad / Mathf.Max(1f, e.Armor));
                        }
                    }
                    obs.state[9 + s] = Mathf.Clamp01(totHp / (float)Mathf.Max(1, bossRefHp));
                    obs.state[13 + s] = Mathf.Clamp01(bestArm);
                }
                else if (target != null && target.IsAlive)
                {
                    EstimateSkillImpact(pkg, profile, gundamKind, s, target, false, out int hd, out float ad, out bool broke);
                    if (SplashRatio(gundamKind, s) > 0f && opponents != null)
                    {
                        for (int i = 0; i < opponents.Length; i++)
                        {
                            var e = opponents[i];
                            if (e != null && e.IsAlive && e != target)
                            {
                                EstimateSkillImpact(pkg, profile, gundamKind, s, e, true, out int shd, out _, out _);
                                hd += shd;
                            }
                        }
                    }
                    obs.state[9 + s] = Mathf.Clamp01(hd / (float)Mathf.Max(1, target.maxHealth));
                    obs.state[13 + s] = target.ArmorBroken ? 0f : Mathf.Clamp01(broke ? 1f : ad / Mathf.Max(1f, target.Armor));
                }
            }

            // [17..28] 3 Enemy slots x 4 dims [alive, hpRatio, armorRatio, isBossOrElite]
            for (int slot = 0; slot < 3; slot++)
            {
                int b = 17 + slot * 4;
                if (opponents != null && slot < opponents.Length && opponents[slot] != null && opponents[slot].IsAlive)
                {
                    var e = opponents[slot];
                    bool isBossUnit = e.StoryBoss != null || e.ChallengeBoss != null || isFinalDomainBossBattle;
                    obs.state[b + 0] = 1f;
                    obs.state[b + 1] = Mathf.Clamp01(e.Health / (float)Mathf.Max(1, e.maxHealth));
                    obs.state[b + 2] = e.maxArmor > 0 ? Mathf.Clamp01(e.Armor / e.maxArmor) : 0f;
                    obs.state[b + 3] = (isBossUnit || isHighThreatTier) ? 1f : 0.4f;
                }
            }

            // [29..35] Target & Boss context
            float bossHpRatio = primaryBoss != null ? Mathf.Clamp01(primaryBoss.Health / (float)Mathf.Max(1, primaryBoss.maxHealth)) : 1f;
            bool targetGuarding = target != null && target.TryGetComponent<EnemyBrain>(out var tb) && tb.Guarding;
            obs.state[29] = Mathf.Clamp01(targetSlot / 2f);
            obs.state[30] = (target != null && target.ArmorBroken) ? 1f : 0f;
            obs.state[31] = targetGuarding ? 1f : 0f;
            obs.state[32] = (isFinalDomainBossBattle && !domainTriggered && bossHpRatio >= 0.44f && bossHpRatio <= 0.65f) ? 1f : 0f;
            obs.state[33] = domainTriggered ? 1f : 0f;
            obs.state[34] = Mathf.Clamp01((turnNumber % 5) / 5f);
            obs.state[35] = Mathf.Clamp01(livingCount / 3f);

            // [36..39] Pressure & pacing
            obs.state[36] = Mathf.Clamp01(turnNumber / 20f);
            obs.state[37] = pHpRatio < 0.35f ? 1f : 0f;
            obs.state[38] = Mathf.Clamp01(recentEnemyDmgRatio);
            obs.state[39] = Mathf.Clamp01(Mathf.Clamp(levelGlobal, 1, 30) / 30f);

            // Copy boss_history [36]
            if (bossHistory36 != null && bossHistory36.Length == obs.bossHistory.Length)
                Array.Copy(bossHistory36, obs.bossHistory, obs.bossHistory.Length);
            else
                Array.Clear(obs.bossHistory, 0, obs.bossHistory.Length);

            // Action mask [4]
            float validSum = 0f;
            for (int s = 0; s < SkillAdvisorObservation.NumSkills; s++)
            {
                int cost = (profile != null && profile.skills != null && s < profile.skills.Length) ? profile.skills[s].burstCost : (s == 3 ? 5 : s);
                bool locked = externalLockedSkills != null && s < externalLockedSkills.Length && externalLockedSkills[s];
                bool ok = !locked && burst >= cost;
                obs.actionMask[s] = ok ? 1f : 0f;
                if (ok) validSum += 1f;
            }
            if (validSum < 0.5f) obs.actionMask[0] = 1f;

            obs.targetSlot = targetSlot;
            obs.livingEnemies = Mathf.Max(1, livingCount);
            obs.targetArmorBroken = target != null && target.ArmorBroken;
            obs.playerHpRatio = pHpRatio;
            obs.playerArmorRatio = pArmRatio;
            obs.burst = burst;
            return obs;
        }
    }
}
