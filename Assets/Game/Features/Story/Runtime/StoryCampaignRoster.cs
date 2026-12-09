using System;
using System.Collections.Generic;
using GundamGame.CombatDemo;
using UnityEngine;

namespace GundamGame.Story
{
    /// <summary>Base combat numbers for a campaign roster unit (before stage/sortie scaling).</summary>
    [Serializable]
    public sealed class StoryCombatStats
    {
        public int hp=300, armor=80, attack=85, defense=65, speed=135, breakDamage=45;
    }

    /// <summary>
    /// Enemy line-up for one campaign map (5 levels). Escorts replace the RX-78-2 squad on
    /// every level of the map; the boss takes slot 0 on the map's boss level (level 5).
    /// Leave escort or boss empty to keep the default RX-78-2 unit in that role.
    /// </summary>
    [Serializable]
    public sealed class StoryMapRoster
    {
        public int mapIndex;
        [Header("Escorts (levels 1-5)")]
        public EnemyProfile escort;
        public string escortName="";
        [Tooltip("Scaled by the level HP/ATK multipliers of StoryCampaignCatalog.")]
        public StoryCombatStats escortStats=new();
        public float escortScale=.88f;
        [Header("Boss (level 5)")]
        public EnemyProfile boss;
        public string bossName="";
        [Tooltip("Final numbers for the boss (only sortie difficulty modifiers apply).")]
        public StoryCombatStats bossStats=new();
        public float bossScale=1.1f;
    }

    [CreateAssetMenu(menuName="Gundam/Story/Campaign Roster")]
    public sealed class StoryCampaignRoster : ScriptableObject
    {
        public const string ResourcePath="StoryCampaignRoster";
        public StoryMapRoster[] maps=Array.Empty<StoryMapRoster>();

        static StoryCampaignRoster cached;

        public static StoryCampaignRoster Instance
        {
            get
            {
                if(!cached)cached=Resources.Load<StoryCampaignRoster>(ResourcePath);
                return cached;
            }
        }

        /// <summary>Static labels used by stage briefings (built before assets can be loaded).</summary>
        public static string EscortLabel(int mapIndex,string fallback) => mapIndex switch
        {
            1 => "JUSTICE GUNDAM",
            2 => "KAMIKI BURNING",
            _ => fallback
        };

        public static string BossLabel(int mapIndex) => mapIndex switch
        {
            0 => "UNICORN GUNDAM",
            1 => "BLUE FLAME",
            2 => "KAMIKI BURNING",
            _ => ""
        };

        public static bool TryGetMap(int mapIndex,out StoryMapRoster map)
        {
            map=null;
            var roster=Instance;
            if(!roster || roster.maps==null)return false;
            foreach(var entry in roster.maps)
                if(entry!=null && entry.mapIndex==mapIndex){map=entry;return true;}
            return false;
        }

        static bool Valid(EnemyProfile profile) => profile && profile.prefab;

        /// <summary>Replaces opponents of a regular campaign stage with the map roster. Returns true when anything changed.</summary>
        public static bool TryAssign(StoryStagePlan plan,EnemyProfile[] opponents)
        {
            if(plan==null || opponents==null || IsChallengePlan(plan))return false;
            if(!TryGetMap(plan.mapIndex,out var map))return false;
            bool changed=false;
            for(int i=0;i<opponents.Length;i++)
            {
                if(plan.isBoss && i==0 && Valid(map.boss)){opponents[i]=map.boss;changed=true;}
                else if(Valid(map.escort)){opponents[i]=map.escort;changed=true;}
            }
            return changed;
        }

        public static bool IsChallengePlan(StoryStagePlan plan) =>
            plan!=null && plan.stageId!=null && plan.stageId.StartsWith("CH-",StringComparison.Ordinal);

        /// <summary>Applies roster stats, name and scale to a spawned Challenge-style unit.</summary>
        public static void Configure(DemoFighter fighter,StoryStagePlan plan,StoryMapRoster map,bool boss,int slot,List<ScriptableObject> owned)
        {
            var stats=boss?map.bossStats:map.escortStats;
            float hpMult=boss?1f:plan.hpMult;
            float atkMult=boss?1f:plan.atkMult;
            // ChallengeEncounterCatalog.Configure applies the Advanced x1.15 itself; avoid doubling it.
            float advanced=GundamLobby.SortieSession.Advanced?1.15f:1f;
            hpMult/=advanced;atkMult/=advanced;
            var encounter=new GundamGame.Challenge.ChallengeEncounter
            {
                stageId=plan.stageId,
                level=plan.globalLevel,
                hp=Mathf.Max(1,Mathf.RoundToInt(stats.hp*hpMult*GundamLobby.SortieSession.EnemyHpScale)),
                armor=Mathf.Max(0,Mathf.RoundToInt(stats.armor*GundamLobby.SortieSession.EnemyArmorScale/advanced)),
                attack=Mathf.Max(1,Mathf.RoundToInt(stats.attack*atkMult*GundamLobby.SortieSession.EnemyAtkScale)),
                defense=stats.defense,
                speed=stats.speed,
                breakDamage=stats.breakDamage
            };
            GundamGame.Challenge.ChallengeEncounterCatalog.Configure(fighter,encounter,slot,owned);
            string name=boss?map.bossName:map.escortName;
            if(string.IsNullOrEmpty(name))name=fighter.displayName;
            fighter.displayName=boss?$"[BOSS] {name}":$"{name} {slot+1:00}";
            float scale=boss?map.bossScale:map.escortScale;
            if(scale>0 && !Mathf.Approximately(scale,1f))fighter.transform.localScale*=scale;
        }

        /// <summary>
        /// Campaign boss rule: every skill deals damage; the hit that would finish the boss opens the
        /// Audition domain ("lãnh địa vũ điệu"). Win = boss destroyed, lose = boss recovers 25% HP and full armor.
        /// </summary>
        public static void AttachFinisher(GundamGame.Challenge.ChallengeBossController boss,CharacterBattlePackage package,Canvas battleHudCanvas,TMPro.TMP_FontAsset font)
        {
            if(!boss || !package)return;
            var host=package.transform.root.gameObject;
            if(host.GetComponent<GundamGame.BossDomain.BossDomainController>())return;
            boss.LethalClashRecovery=.25f;
            host.AddComponent<GundamGame.BossDomain.BossDomainController>().BindFinisher(package,boss,battleHudCanvas,font);
        }
    }
}
