using GundamGame.CombatDemo;
using UnityEngine;

namespace GundamGame.BossDomain
{
    public enum DomainHpPenaltyMode
    {
        PercentOfCurrentHp = 0,
        PercentOfMaxHp = 1
    }

    [CreateAssetMenu(menuName = "Gundam Boss/Boss Domain Config", fileName = "BossDomainConfig")]
    public sealed class BossDomainConfig : ScriptableObject
    {
        [Header("Boss Identity & Scale")]
        public string bossDisplayName = "FULL ARMOR UNICORN // OVERLORD";
        public string bossSubtitle = "ORBITAL FINAL BOSS // DEEP AI LV.30";
        [Header("Custom Boss Model Override (Optional — leave null for RX-78-X fallback)")]
        public EnemyProfile bossEnemyProfile;
        [Range(1.0f, 1.8f)] public float customBossScale = 1.15f;
        [Range(1.2f, 2.0f)] public float bossScale = 1.58f;
        [Range(0.2f, 0.8f)] public float domainTriggerHpRatio = 0.50f;

        [Header("Factory Domain Scene")]
        public string factoryDomainScenePath = "Assets/BossDomain/Scenes/FactoryAuditionDomain.unity";
        public Vector3 additiveSceneOffset = new Vector3(0f, -200f, 0f);

        [Header("Audition 15-Second Rules")]
        [Range(100f, 150f)] public float bpm = 124f;
        [Range(8f, 25f)] public float durationSeconds = 15f;
        [Range(1, 6)] public int maxAllowedMistakes = 3; // Fail on mistake > 3 (4th mistake)
        public bool enableChanceArrows = true;

        [Header("Judgement Timing Windows (seconds from Beat 4 Sweet Spot)")]
        public float perfectWindow = 0.068f;
        public float greatWindow = 0.125f;
        public float coolWindow = 0.185f;
        public float badWindow = 0.250f;

        [Header("Win / Lose -50% HP Rules")]
        [Range(0.1f, 0.9f)] public float hpPenaltyFraction = 0.50f;
        public DomainHpPenaltyMode playerPenaltyMode = DomainHpPenaltyMode.PercentOfCurrentHp;
        public DomainHpPenaltyMode bossPenaltyMode = DomainHpPenaltyMode.PercentOfCurrentHp;
        public int playerHealthFloor = 1;

        [Header("Optional Custom Music Override (leave null for procedural 124 BPM synth)")]
        public AudioClip customMusicLoop;

        public static BossDomainConfig CreateRuntimeDefault()
        {
            var cfg = CreateInstance<BossDomainConfig>();
            cfg.hideFlags = HideFlags.HideAndDontSave;
            return cfg;
        }
    }
}
