using System;
using System.Collections.Generic;
using GundamGame.CombatDemo;
using UnityEngine;

namespace GundamGame.Challenge
{
    [Serializable] public sealed class ChallengeEncounter
    {
        public string stageId;
        public int level;
        public EnemyProfile[] opponents;
        public int hp,armor,attack,defense,speed,breakDamage;
    }
    [CreateAssetMenu(menuName="Gundam/Challenge/Encounter Catalog")]
    public sealed class ChallengeEncounterCatalog:ScriptableObject
    {
        public ChallengeEncounter[] encounters=Array.Empty<ChallengeEncounter>();
        public static ChallengeEncounter Find(string id)
        {
            var catalog=Resources.Load<ChallengeEncounterCatalog>("ChallengeEncounterCatalog");
            return catalog?Array.Find(catalog.encounters,e=>e.stageId==id):null;
        }
        public static void Configure(DemoFighter fighter,ChallengeEncounter encounter,int slot,List<ScriptableObject> owned)
        {
            // These values already represent the encounter level. Do not apply
            // the old global Challenge x1.25 multiplier a second time.
            float difficulty=GundamLobby.SortieSession.Advanced?1.15f:1f;
            int oldAttack=Mathf.Max(1,fighter.attack);
            fighter.maxHealth=Mathf.RoundToInt(encounter.hp*difficulty);fighter.maxArmor=Mathf.RoundToInt(encounter.armor*difficulty);
            fighter.attack=Mathf.RoundToInt(encounter.attack*difficulty);fighter.defense=encounter.defense;
            fighter.speed=encounter.speed;fighter.breakDamage=encounter.breakDamage;
            if(fighter.TryGetComponent<ChallengeBossController>(out var boss))
            {
                var def=Instantiate(boss.definition);owned.Add(def);
                float armorRatio=def.maxArmor>0?(float)fighter.maxArmor/def.maxArmor:1;
                def.skills=(ChallengeSkill[])def.skills.Clone();
                for(int i=0;i<def.skills.Length;i++)
                {
                    // Json clone retains authored animation references and arrays.
                    var skill=new ChallengeSkill();JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(def.skills[i]),skill);
                    skill.restoreArmor=Mathf.RoundToInt(skill.restoreArmor*armorRatio);def.skills[i]=skill;
                }
                def.maxHP=fighter.maxHealth;def.maxArmor=fighter.maxArmor;def.attack=fighter.attack;
                def.defense=fighter.defense;def.speed=fighter.speed;def.breakDamage=fighter.breakDamage;
                boss.definition=def;fighter.displayName=def.displayName;
            }
            else
            {
                fighter.displayName=slot==0?"RX-78-2 / RANGED MINI BOSS":"RX-78-2 / MELEE MINI BOSS";
                if(fighter.TryGetComponent<EnemyBrain>(out var brain))
                {
                    var profile=Instantiate(brain.profile);owned.Add(profile);profile.moves=(EnemyProfile.Move[])profile.moves.Clone();
                    for(int i=0;i<profile.moves.Length;i++)profile.moves[i].damage=Mathf.Max(1,Mathf.RoundToInt(profile.moves[i].damage*(float)fighter.attack/oldAttack));
                    brain.profile=profile;
                }
            }
        }
    }
}
