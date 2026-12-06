using UnityEngine;
namespace GundamGame.Story.Boss
{
    public static class BossDamageRules
    {
        public static float Project(float hpDamage,float breakDamage,float shield,float reduction,float bonus,out float shieldAfter)
        {
            shieldAfter=Mathf.Max(0,shield-breakDamage);
            float spill=shield>0?Mathf.Clamp01((breakDamage-shield)/Mathf.Max(1,breakDamage)):1;
            return Mathf.Max(0,hpDamage)*spill*(1-Mathf.Clamp01(reduction))*bonus;
        }
    }
}
