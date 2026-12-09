using UnityEngine;
using TurnBasedBattle;

namespace GundamCampaign
{
    public static class CampaignSession
    {
        public static CampaignMission Mission {get;private set;}
        public static bool Active=>Mission!=null;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset(){Mission=null;}
        public static void Set(CampaignMission mission){Mission=mission;}
        public static void Configure(TurnBattleManager battle)
        {
            if(!Active)return;
            var flow=CampaignFlow.Ensure();var region=flow.Definition.regions[Mission.region];
            var env=Resources.Load<ProjectEnvironments.EnvironmentCatalog>("EnvironmentCatalog").Find(region.environmentId);
            if(env==null||battle.gameObject.scene.path!=env.ScenePath)return;
            if(battle.GetComponent<CampaignBattleBridge>())return;
            var bridge=battle.gameObject.AddComponent<CampaignBattleBridge>();bridge.Bind(battle,Mission,region);
        }
    }
    public sealed class CampaignBattleBridge : MonoBehaviour
    {
        TurnBattleManager battle;
        BattleTuning clone;
        CampaignMission mission;
        bool recorded;
        public void Bind(TurnBattleManager b,CampaignMission m,CampaignRegion r)
        {
            battle=b;mission=m;clone=Instantiate(b.tuning);clone.name=b.tuning.name+" · "+m.id;
            if(!m.Preview)clone.enemyCombos=m.level>=2; b.tuning=clone;
            b.campaignEnemyCount=m.EnemyCount;b.campaignHealth=new float[b.enemies.Length];b.campaignDamage=new float[b.enemies.Length];
            for(int i=0;i<b.enemies.Length;i++)
            {
                b.campaignHealth[i]=m.Health(i)*(m.Preview?1:r.difficulty);
                b.campaignDamage[i]=m.Damage(i)*(m.Preview?1:r.difficulty);
                if(!m.Preview && m.level==5)b.enemies[i].actorName=i==0?"CHỈ HUY · "+r.title:"HỘ VỆ "+i;
            }
            b.gameObject.AddComponent<CampaignBattlePresentation>().Bind(b,m);
            TurnBasedBattle.AI.BotAiController.AttachTo(b).ConfigureCampaign(m.region,m.level,r.difficulty,!m.Preview,m.id);
            b.BattleFinished+=Finished;
        }
        void Finished(bool won)
        {
            if(recorded)return;recorded=true;
            if(won && CampaignSession.Mission==mission)CampaignFlow.Ensure().Progress.Complete(mission);
        }
        public void ResetAttempt(){recorded=false;}
        void OnDestroy(){if(battle)battle.BattleFinished-=Finished;if(clone)Destroy(clone);}
    }
}
