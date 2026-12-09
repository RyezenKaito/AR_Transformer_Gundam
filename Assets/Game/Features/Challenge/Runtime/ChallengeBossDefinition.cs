using UnityEngine;
using Unity.InferenceEngine;

namespace GundamGame.Challenge
{
    [System.Serializable]
    public sealed class ChallengeSkill
    {
        public string name;
        [Range(0,5)] public int burstCost;
        public float[] hitMultipliers={1};
        public float armorAttackScale=1,armorBreakScale=1;
        public AnimationClip animation;
        public float[] hitTimes={.6f};
        public float duration=2,recovery=.6f;
        public int restoreArmor,drainBurst,speedBuff,speedDebuff;
        public bool restoreArmorOnWarn;
        public float attackScale=1,dashStartTime=.15f;
        public int defenseBuff,burstOnArmorBreak,dashImpactIndex;
        public Color color=Color.cyan;
        public bool dash,melee;
        public float TotalMultiplier {get {float v=0;foreach(float m in hitMultipliers)v+=m;return v;}}
    }
    public enum ChallengeVisualStyle { Mercury, GoldenLotus, BurningMartial, JusticeAssault, FullArmorSalvo }
    [CreateAssetMenu(menuName="Gundam/Challenge/Boss Definition")]
    public sealed class ChallengeBossDefinition:ScriptableObject
    {
        public string bossId="BlueFlame",displayName="BLUE FLAME",planetName="MERCURY";
        [Range(0,4)]public int planetId;
        public ChallengeVisualStyle visualStyle;
        public int maxHP=1600,maxArmor=280,attack=130,defense=95,speed=156,breakDamage=125;
        public ChallengeSkill[] skills=new ChallengeSkill[4];
        [Header("Optional trained policy: observations [1,14] -> logits [1,4]")]
        public ModelAsset policy;
        [Header("Execution")]
        public float waveDuration=2.5f,beatTargetTime=2,perfectWindow=.06f,greatWindow=.12f,bpm=120;
    }
    public static class ChallengeProgress
    {
        public const string Key="Gundam.Challenge.HighestUnlocked";
        public static bool Cleared(int planet)=>GundamLobby.PlayerProgress.IsStageCleared("challenge:"+planet);
        public static int HighestUnlocked {get {int n=0;while(n<4&&Cleared(n))n++;return n;}}
        public static void Complete(int planet)
        {GundamLobby.PlayerProgress.MarkStageCleared("challenge:"+planet);}
    }
}
