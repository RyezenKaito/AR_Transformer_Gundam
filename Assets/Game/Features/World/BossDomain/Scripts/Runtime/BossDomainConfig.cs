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
        public string bossSubtitle = "TRÙM CUỐI QUỸ ĐẠO // AI SÂU CẤP 30";
        [Header("Custom Boss Model Override (Optional — leave null for RX-78-X fallback)")]
        public EnemyProfile bossEnemyProfile;
        [Range(1.0f, 1.8f)] public float customBossScale = 1.15f;
        [Range(1.2f, 2.0f)] public float bossScale = 1.58f;
        [Range(0.2f, 0.8f)] public float domainTriggerHpRatio = 0.50f;

        [Header("Factory Domain Scene")]
        public string factoryDomainScenePath = "Assets/Game/Features/World/BossDomain/Scenes/FactoryAuditionDomain.unity";
        public Vector3 additiveSceneOffset = new Vector3(0f, -200f, 0f);

        [Header("Audition Rhythm Rules")]
        [Range(60f, 150f)] public float bpm = 100f;
        [Range(4, 10)] public int beatsPerPhrase = 8; // 8 beats (2 bars) = ~4.8s per arrow sequence
        [Range(10f, 60f)] public float durationSeconds = 30f;
        [Range(1, 6)] public int maxAllowedMistakes = 3; // Fail on mistake > 3 (4th mistake)
        public bool enableChanceArrows = true;

        [Header("Judgement Timing Windows (seconds from Sweet Spot)")]
        public float perfectWindow = 0.14f;
        public float greatWindow = 0.24f;
        public float coolWindow = 0.36f;
        public float badWindow = 0.48f;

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
