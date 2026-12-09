#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using TurnBasedBattle;

namespace GundamCampaign
{
    // Runs only when explicitly attached in Play Mode; saves are isolated in Temp.
    public sealed class CampaignBattleViewsVerification : MonoBehaviour
    {
        public static string Status="Idle";
        public int onlyRegion=-1;
        const string Folder="Assets/Game/Features/World/CampaignSystem/Documentation/ReviewBattleViews";
        CampaignFlow flow;CampaignProgress original;
        readonly List<string> report=new List<string>();
        int checks,framingIssues;
        void Check(bool condition,string message){if(!condition)throw new InvalidOperationException(message);checks++;}
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            // Drive the enumerator so exceptions still restore the real progress object.
            var run=Run();
            while(true)
            {
                object current=null;bool next=false;Exception error=null;
                try{next=run.MoveNext();if(next)current=run.Current;}catch(Exception e){error=e;}
                if(error!=null){Status="FAIL: "+error;report.Add(Status);Write();Debug.LogError(Status);Restore();yield break;}
                if(!next)break;yield return current;
            }
            Restore();Destroy(gameObject);
        }
        IEnumerator Run()
        {
            Directory.CreateDirectory(Folder);flow=CampaignFlow.Ensure();
            var sandbox=new CampaignProgress(Path.GetFullPath("Temp/CampaignVerification/views-"+Guid.NewGuid().ToString("N")+".json"));
            original=flow.UseVerificationProgress(sandbox);var d=flow.Definition;
            report.Add("30 views: load / 1v1 / base stats / Home / orbit / repeated retry / visual props / viewport / action return.");
            int first=onlyRegion<0?0:Mathf.Clamp(onlyRegion,0,5)*5;int last=onlyRegion<0?d.missions.Length:first+5;
            for(int i=first;i<last;i++)
            {
                var m=d.missions[i];Status="Checking "+m.id;
                for(int j=0;j<i;j++)sandbox.Complete(d.missions[j]);
                Check(flow.Enter(m),"Cannot enter "+m.id);float deadline=Time.realtimeSinceStartup+120;
                while(flow.Busy&&Time.realtimeSinceStartup<deadline)yield return null;
                Check(!flow.Busy,"Load timed out "+m.id);Check(string.IsNullOrEmpty(flow.Error),flow.Error);
                var b=FindAnyObjectByType<TurnBattleManager>();Check(b,"Missing battle "+m.id);b.manualSimulation=true;
                var p=b.GetComponent<CampaignBattlePresentation>();var o=b.battleCamera.GetComponent<BattleOrbitCamera>();
                Check(p&&p.Ready&&p.ViewId==m.battleView.id,"Presentation not ready "+m.id);
                Check(o&&!o.ExternallyDriven,"Missing desktop camera "+m.id);o.inputEnabled=false;
                Check(b.initialEnemies==1&&b.enemies.Count(e=>e.gameObject.activeSelf)==1,"Preview roster changed "+m.id);
                Check(Mathf.Approximately(b.enemies[0].maxHP,b.tuning.enemyHealth),"HP changed "+m.id);
                Check(b.campaignDamage.All(v=>Mathf.Approximately(v,1)),"Damage changed "+m.id);
                Check(!UnityEditor.AssetDatabase.Contains(b.tuning),"Shared tuning used "+m.id);
                Check(Mathf.Abs(o.homeYaw-m.battleView.yaw)<.01f&&Mathf.Abs(o.homePitch-m.battleView.pitch)<.01f&&Mathf.Abs(o.homeDistance-m.battleView.distance)<.01f,"Wrong preset "+m.id);
                o.ResetView(true);var home=o.transform.position;int props=p.DecorationCount;
                var playerAnchor=b.player.transform.position;var enemyAnchor=b.enemies[0].transform.position;
                var rear=Vector3.ProjectOnPlane(home-playerAnchor,Vector3.up).normalized;
                var facing=Vector3.ProjectOnPlane(b.player.transform.forward,Vector3.up).normalized;
                var cameraHeading=Vector3.ProjectOnPlane(o.transform.forward,Vector3.up).normalized;
                Check(Vector3.Dot(rear,facing)<-.85f&&Mathf.Abs(Vector3.Angle(facing,cameraHeading)-Mathf.Abs(90-o.homeYaw))<.1f,"Camera left the original rear angle "+m.id);
                Check(Vector3.Dot((enemyAnchor-playerAnchor).normalized,facing)>.99f,"Gundam does not face opponent "+m.id);
                Check(m.battleView.rotateFormation&&Mathf.Abs(Mathf.DeltaAngle(o.arenaRoot.localEulerAngles.y,m.battleView.formationYaw))<.01f,"Wrong formation orientation "+m.id);
                o.Orbit(360,25);o.Zoom(5);for(int k=0;k<90;k++)o.Step(1f/60);
                Check(o.Distance>m.battleView.distance+4.5f,"Zoom unavailable "+m.id);
                Check(Mathf.Abs(o.Yaw-o.homeYaw-360)<.02f,"Full orbit unavailable "+m.id);
                o.ResetView(true);Check(Vector3.Distance(home,o.transform.position)<.02f,"Home changed pose "+m.id);
                for(int retry=0;retry<3;retry++){b.Restart(3);Check(b.initialEnemies==1,"Retry enabled 1v3 "+m.id);Check(p.DecorationCount==props,"Retry duplicated props "+m.id);Check(Vector3.Distance(home,o.transform.position)<.02f,"Retry lost pose "+m.id);Check(Vector3.Distance(playerAnchor,b.player.transform.position)<.01f&&Vector3.Distance(enemyAnchor,b.enemies[0].transform.position)<.01f,"Retry moved formation "+m.id);}
                Check(FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(a=>a.enabled)==1,"Duplicate audio "+m.id);
                if(i%5==0)
                {
                    foreach(var kind in new[]{BattleActionKind.Attack,BattleActionKind.Skill,BattleActionKind.Guard,BattleActionKind.EarthPrison})
                    {
                        b.Restart(1);if(kind==BattleActionKind.EarthPrison)b.FillUltimate();b.Select(kind);Check(b.Confirm(),"Action rejected "+m.id+" "+kind);
                        int step=0;while(b.InAction&&step++<2400){b.AdvanceForTest(.025f);o.Step(.025f);}
                        Check(!b.InAction,"Action stuck "+m.id+" "+kind);
                        b.Restart(1);Check(Vector3.Distance(home,o.transform.position)<.02f,"Action retry lost Home "+m.id);
                    }
                }
                yield return null;yield return new WaitForEndOfFrame();
                var a=b.battleCamera.WorldToViewportPoint(b.player.AimPoint);var e0=b.battleCamera.WorldToViewportPoint(b.enemies[0].AimPoint);
                var head=b.battleCamera.WorldToViewportPoint(b.player.HealthBarPoint);var feet=b.battleCamera.WorldToViewportPoint(b.player.transform.position);
                bool framed=Inside(a)&&Inside(e0)&&head.y<.91f&&feet.y>.16f;
                if(!framed)framingIssues++;
                report.Add(m.id+" | "+(framed?"FRAME_OK":"FRAME_REVIEW")+" | player="+a.ToString("F3")+" enemy="+e0.ToString("F3")+" headY="+head.y.ToString("F3")+" feetY="+feet.y.ToString("F3")+" | props="+props+" | "+Screen.width+"x"+Screen.height);
                var image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Folder+"/"+m.id+".png",image.EncodeToPNG());Destroy(image);
                Status="Captured "+(i-first+1)+"/"+(last-first)+" · "+checks+" checks · "+framingIssues+" framing reviews";Write();Debug.Log("CAMPAIGN_VIEW_REVIEW: "+Status);
            }
            flow.ReturnToMap();float end=Time.realtimeSinceStartup+120;while(flow.Busy&&Time.realtimeSinceStartup<end)yield return null;
            Check(!flow.Busy,"Return to map timeout");Check(!CampaignSession.Active,"Session leaked into map");
            Check(framingIssues==0,"Views need framing adjustment: "+framingIssues);
            Status="PASS · "+checks+" assertions · "+(last-first)+" captures · "+framingIssues+" framing reviews";report.Add(Status);Write();Debug.Log("CAMPAIGN_VIEWS_TEST: "+Status);
        }
        static bool Inside(Vector3 p)=>p.z>0&&p.x>.08f&&p.x<.92f&&p.y>.18f&&p.y<.84f;
        void Write()=>File.WriteAllText(Folder+(onlyRegion<0?"/PlayVerification.txt":"/Region"+onlyRegion+"Verification.txt"),string.Join("\n",report)+"\nStatus: "+Status+"\nPlayer save untouched. "+DateTime.Now.ToString("s"));
        void Restore(){if(original!=null&&flow){flow.UseVerificationProgress(original);original=null;var atlas=FindAnyObjectByType<CampaignAtlasMap>();if(atlas)atlas.ShowWorldImmediate();}}
        void OnDestroy()=>Restore();
    }
}
#endif
