using System;
using UnityEngine;

namespace GundamGame.CombatDemo
{
    /// <summary>Demo actor. Keep the imported model inside visual; the outer transform is its battlefield slot.</summary>
    public sealed class DemoFighter : MonoBehaviour
    {
        public string displayName = "Gundam";
        public Transform visual;
        public Transform rightArm;
        public Transform leftArm;
        public Transform torso;
        public Transform muzzle;
        public bool lowerImportedArmsAtRest = true;
        public int maxHealth = 180;
        [Header("Combat attributes")]
        public int maxArmor = 300;
        public int attack = 100;
        public int defense = 80;
        [Range(120,160)] public int speed = 144;
        public int breakDamage = 60;
        [SerializeField] float armor;
        public float height = 1.65f;
        public Color accent = Color.cyan;
        [SerializeField] int health;
        Vector3 homeVisualPosition;
        Quaternion homeVisualRotation, rightRest, leftRest, torsoRest;
        bool captured;
        float rightMotionSign = 1, leftMotionSign = 1;

        public int Health => health;
        public bool InfiniteHealthForTest { get; set; }
        public bool InfiniteArmorForTest { get; set; }
        public int MinimumHealthForTest { get; set; }

        public void RestoreVitalsForTest()
        {
            health=maxHealth;
            armor=maxArmor;
            RestorePose();
        }
        public float Armor => armor;
        public bool ArmorBroken => armor <= .001f;
        public int ArmorBreakCount { get; private set; }
        public event Action<DemoFighter,int,bool> ImpactReceived;
        public bool IsAlive => health > 0;
        public GundamGame.Story.Boss.SkyDefenderBoss StoryBoss {get;private set;}
        public GundamGame.Challenge.ChallengeBossController ChallengeBoss {get;private set;}
        public int ExecutionCount=>StoryBoss?StoryBoss.ClashCount:ChallengeBoss?ChallengeBoss.ClashCount:0;
        public bool ExecutionActive=>StoryBoss?StoryBoss.ClashActive:ChallengeBoss&&ChallengeBoss.ClashActive;
        public void SetPlayerUltimateActive(bool active){if(StoryBoss)StoryBoss.PlayerUltimateActive=active;if(ChallengeBoss)ChallengeBoss.PlayerUltimateActive=active;}
        void Awake(){StoryBoss=GetComponent<GundamGame.Story.Boss.SkyDefenderBoss>();ChallengeBoss=GetComponent<GundamGame.Challenge.ChallengeBossController>();}
        public void ApplyBossVitals(int hp,float shield,int dealt,bool broken)
        {
            health=Mathf.Clamp(hp,0,maxHealth);armor=Mathf.Clamp(shield,0,maxArmor);
            if(broken)ArmorBreakCount++;
            if(dealt>0||broken)ImpactReceived?.Invoke(this,dealt,broken);
        }
        public int CombatAttack=>ChallengeBoss?ChallengeBoss.EffectiveAttack:attack;
        public Vector3 AimPoint => transform.TransformPoint(Vector3.up * height * 0.62f);
        public Vector3 MuzzlePoint => muzzle != null ? muzzle.position : transform.TransformPoint(new Vector3(0.25f, height * 0.68f, 0.38f));

        public void CaptureRestPose()
        {
            if (captured) return;
            if (visual == null && transform.childCount > 0) visual = transform.GetChild(0);
            if (visual == null) visual = transform;
            foreach (Transform joint in visual.GetComponentsInChildren<Transform>(true))
            {
                if (rightArm == null && joint.name.StartsWith("upper_arm.R")) rightArm = joint;
                if (leftArm == null && joint.name.StartsWith("upper_arm.L")) leftArm = joint;
                if (torso == null && joint.name.StartsWith("chest_")) torso = joint;
            }
            homeVisualPosition = visual.localPosition;
            homeVisualRotation = visual.localRotation;
            if (rightArm != null) rightRest = rightArm.localRotation;
            if (leftArm != null) leftRest = leftArm.localRotation;
            if (lowerImportedArmsAtRest && rightArm != null && rightArm.name.StartsWith("upper_arm.R"))
            {
                rightRest *= Quaternion.Euler(-65, 0, 0);
                rightMotionSign = -1;
            }
            if (lowerImportedArmsAtRest && leftArm != null && leftArm.name.StartsWith("upper_arm.L"))
            {
                leftRest *= Quaternion.Euler(-65, 0, 0);
                leftMotionSign = -1;
            }
            if (torso != null) torsoRest = torso.localRotation;
            captured = true;
        }

        public void ResetFighter()
        {
            CaptureRestPose();
            health = maxHealth;
            armor = Mathf.Max(0,maxArmor); ArmorBreakCount=0;
            RestorePose();
            visual.gameObject.SetActive(true);
        }

        public int TakeDamage(int amount)
        {
            int dealt=ApplyDamage(amount);
            if(dealt>0)ImpactReceived?.Invoke(this,dealt,false);
            return dealt;
        }

        public void RestoreArmor(float amount)
        {
            if(IsAlive) armor=Mathf.Min(maxArmor,armor+Mathf.Max(0,amount));
        }

        public bool IsApplyingRemoteSync { get; private set; }
        public bool IsRemoteAttacking { get; set; }

        public void SetRemotePool(int newMaxHealth, float newMaxArmor)
        {
            maxHealth = Mathf.Max(1, newMaxHealth);
            maxArmor = Mathf.Max(0, Mathf.RoundToInt(newMaxArmor));
            health = Mathf.Clamp(health > 0 ? newMaxHealth : 0, 0, maxHealth);
            armor = Mathf.Clamp(newMaxArmor, 0f, maxArmor);
        }

        public void ApplyRemoteSync(int newHealth, float newArmor, int impactDamage, bool armorBroken)
        {
            IsApplyingRemoteSync = true;
            try
            {
                bool wasAlive = health > 0;
                health = Mathf.Clamp(newHealth, 0, maxHealth);
                armor = Mathf.Clamp(newArmor, 0f, Mathf.Max(0f, maxArmor));
                if (wasAlive && health <= 0)
                    Pose(Vector3.zero, new Vector3(0, 0, -63), 0, 0);
                if (impactDamage > 0 || armorBroken)
                    ImpactReceived?.Invoke(this, impactDamage, armorBroken);
            }
            finally
            {
                IsApplyingRemoteSync = false;
            }
        }

        int ApplyDamage(int amount)
        {
            int dealt = InfiniteHealthForTest ? 0 : Mathf.Clamp(amount, 0, Mathf.Max(0,health-MinimumHealthForTest));
            health -= dealt;
            if (health <= 0) Pose(Vector3.zero, new Vector3(0, 0, -63), 0, 0);
            return dealt;
        }

        // Demo rule: the hit that breaks armor still gets its initial armor reduction.
        // Existing per-skill HP totals remain tuning data until the HP/Def formula is decided.
        public int ReceiveCombatHit(int hpDamage,float armorDamage,float defenseMultiplier=1)
            => ApplyCombatHit(hpDamage,armorDamage,defenseMultiplier,0,false);

        public int ReceivePreciseCombatHit(float hpDamage,float armorDamage,float defenseMultiplier,int healthFloor)
            => ApplyCombatHit(hpDamage,armorDamage,defenseMultiplier,healthFloor,true);

        int ApplyCombatHit(float hpDamage,float armorDamage,float defenseMultiplier,int healthFloor,bool minimumDamage)
        {
            if(!IsAlive)return 0;
            if(StoryBoss)return StoryBoss.Receive(hpDamage,armorDamage,defenseMultiplier,healthFloor,minimumDamage);
            if(ChallengeBoss)return ChallengeBoss.Receive(hpDamage,armorDamage,defenseMultiplier,healthFloor,minimumDamage);
            float protection=ArmorBroken?1:.5f;
            bool wasArmored=!ArmorBroken;
            float multiplier=Mathf.Clamp01(defenseMultiplier);
            if(!InfiniteArmorForTest)armor=Mathf.Max(0,armor-Mathf.Max(0,armorDamage)*multiplier);
            bool broken=wasArmored && ArmorBroken;
            if(broken)ArmorBreakCount++;
            int hp=Mathf.RoundToInt(hpDamage*protection*multiplier);
            if(minimumDamage && hpDamage>0 && multiplier>0)hp=Mathf.Max(1,hp);
            int dealt=ApplyDamage(Mathf.Min(hp,health-healthFloor));
            if(dealt>0 || broken)ImpactReceived?.Invoke(this,dealt,broken);
            return dealt;
        }

        /// <summary>Offsets use battlefield units and local visual rotations, preserving the source model's orientation.</summary>
        public void Pose(Vector3 offset, Vector3 euler, float armAngle = 0, float torsoAngle = 0)
        {
            CaptureRestPose();
            visual.localPosition = homeVisualPosition + offset;
            visual.localRotation = homeVisualRotation * Quaternion.Euler(euler);
            if (rightArm != null) rightArm.localRotation = rightRest * Quaternion.Euler(armAngle * rightMotionSign, 0, 0);
            if (leftArm != null) leftArm.localRotation = leftRest * Quaternion.Euler(armAngle * 0.25f * leftMotionSign, 0, 0);
            if (torso != null) torso.localRotation = torsoRest * Quaternion.Euler(0, torsoAngle, 0);
        }

        public void RestorePose()
        {
            CaptureRestPose();
            if (visual != null) { visual.localPosition = homeVisualPosition; visual.localRotation = homeVisualRotation; }
            if (rightArm != null) rightArm.localRotation = rightRest;
            if (leftArm != null) leftArm.localRotation = leftRest;
            if (torso != null) torso.localRotation = torsoRest;
        }

        public void MoveVisualToWorld(Vector3 worldPosition)
        {
            CaptureRestPose();
            visual.position = worldPosition;
        }

        public Vector3 RestVisualWorldPosition
        {
            get { CaptureRestPose(); return visual.parent != null ? visual.parent.TransformPoint(homeVisualPosition) : homeVisualPosition; }
        }
    }
}
