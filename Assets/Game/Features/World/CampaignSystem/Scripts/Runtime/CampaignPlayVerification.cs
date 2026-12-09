#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using TurnBasedBattle;

namespace GundamCampaign
{
    // Explicit editor-only smoke test. Never touches the player's save.
    public sealed class CampaignPlayVerification : MonoBehaviour
    {
        CampaignFlow flow;
        CampaignProgress original;
        int checks;
        string status="";
        void Check(bool value,string message){if(!value)throw new Exception(message);checks++;}
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);flow=CampaignFlow.Ensure();
            var sandbox=new CampaignProgress(Path.GetFullPath("Temp/CampaignVerification/play-"+Guid.NewGuid().ToString("N")+".json"));original=flow.UseVerificationProgress(sandbox);
            var d=flow.Definition;
            for(int r=0;r<6;r++)
            {
                status="Testing region "+r;Debug.Log("CAMPAIGN_PLAY_TEST: "+d.regions[r].title);
                // Unlock only prerequisites in this sandbox; verify the final view is still 1v1.
                for(int i=0;i<r*5+4;i++)sandbox.Complete(d.missions[i]);
                var m=d.missions[r*5+4];
                Check(flow.Enter(m),"Enter rejected: "+m.id);Check(!flow.Enter(m),"Double click accepted");
                float deadline=Time.realtimeSinceStartup+90;
                while(flow.Busy && Time.realtimeSinceStartup<deadline)yield return null;
                Check(!flow.Busy,"Loading timeout");Check(string.IsNullOrEmpty(flow.Error),flow.Error);
                var b=FindAnyObjectByType<TurnBattleManager>();Check(b!=null,"Missing battle");
                b.manualSimulation=true;Check(b.initialEnemies==m.EnemyCount,"Roster not configured before init");
                Check(b.GetComponent<CampaignBattleBridge>()!=null,"Bridge missing");
                Check(!UnityEditor.AssetDatabase.Contains(b.tuning),"Shared tuning mutated");
                float hp=b.enemies[0].maxHP;Check(Mathf.Approximately(hp,b.tuning.enemyHealth),"Preview changed enemy HP");
                b.Restart(1);Check(b.initialEnemies==m.EnemyCount,"Retry changed mission roster");Check(Mathf.Approximately(hp,b.enemies[0].maxHP),"Retry multiplied stats");
                int count=sandbox.Count(d);b.Select(BattleActionKind.Guard);Check(b.Confirm(),"Cannot begin loss test");b.player.Damage(b.player.maxHP+10);b.AdvanceForTest(.1f);
                Check(b.Phase==BattlePhase.Defeat,"Loss not detected");Check(sandbox.Count(d)==count,"Loss opened mission");
                b.Restart(1);b.Select(BattleActionKind.Guard);Check(b.Confirm(),"Cannot begin win test");foreach(var e in b.enemies)e.Damage(e.maxHP+10);b.AdvanceForTest(b.Current.duration+.1f);
                Check(b.Phase==BattlePhase.Victory,"Victory not detected");Check(sandbox.Completed(m.id),"Win not saved");
                Check(FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length==1,"Duplicate audio listeners");
                flow.ReturnToMap();deadline=Time.realtimeSinceStartup+90;while(flow.Busy&&Time.realtimeSinceStartup<deadline)yield return null;
                Check(SceneManager.GetActiveScene().path==CampaignDefinition.MapPath,"Did not return to map");Check(!CampaignSession.Active,"Session leaked into map");
            }
            flow.UseVerificationProgress(original);original=null;
            var map=FindAnyObjectByType<CampaignAtlasMap>();if(map)map.ShowWorldImmediate();
            File.WriteAllText("Assets/Game/Features/World/CampaignSystem/Documentation/PlayVerification.txt","PASS · "+checks+" assertions\nSix scene transitions, fixed preview HP, retries, loss, victory, save, return, listener isolation.\n"+DateTime.Now.ToString("s"));
            Debug.Log("CAMPAIGN_PLAY_TESTS_PASS: "+checks+" assertions. Player save untouched.");Destroy(gameObject);
        }
        void OnDestroy(){if(original!=null && flow)flow.UseVerificationProgress(original);}
        void OnDisable(){if(!string.IsNullOrEmpty(status))Debug.Log("Campaign verification: "+status);}
    }
}
#endif
