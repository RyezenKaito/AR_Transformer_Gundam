using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace GundamCampaign.Editor
{
    public static class CampaignVerification
    {
        [MenuItem("Tools/Campaign/Verify Data and Save")]
        public static void Run()
        {
            var d=Resources.Load<CampaignDefinition>("CampaignDefinition");int checks=0;
            Action<bool,string> check=(value,message)=>{if(!value)throw new Exception(message);checks++;};
            check(d.Validate().Count==0,"Invalid campaign");
            string folder=Path.GetFullPath("Temp/CampaignVerification");Directory.CreateDirectory(folder);
            string path=Path.Combine(folder,Guid.NewGuid().ToString("N")+".json");var p=new CampaignProgress(path);p.Load();
            check(p.Unlocked(d.missions[0]),"First mission locked");check(!p.Unlocked(d.missions[1]),"Second mission initially open");
            foreach(var m in d.missions)
            {
                check(p.Unlocked(m),"Unreachable: "+m.id);p.Complete(m);check(p.Completed(m.id),"Completion missing: "+m.id);
                int count=p.Count(d);p.Complete(m);check(p.Count(d)==count,"Completion duplicated");
                check(m.EnemyCount>=1&&m.EnemyCount<=3,"Invalid roster");
                if(m.Preview){check(m.EnemyCount==1,"Preview must be 1v1");check(m.Health(0)==1&&m.Damage(0)==1,"Preview changes combat stats");check(m.battleView!=null,"Missing camera preset");}
                for(int i=0;i<m.EnemyCount;i++)check(m.Health(i)>0&&m.Damage(i)>0,"Invalid combat stats");
            }
            var loaded=new CampaignProgress(path);loaded.Load();check(loaded.Count(d)==30,"Save roundtrip lost progress");
            File.WriteAllText(path,"broken save");var recovery=new CampaignProgress(path);recovery.Load();check(recovery.Count(d)==30,"Backup recovery failed");
            var clone=UnityEngine.Object.Instantiate(d);clone.missions[0].prerequisite=clone.missions[29].id;check(clone.Validate().Count>0,"Cycle not rejected");UnityEngine.Object.DestroyImmediate(clone);
            File.WriteAllText("Assets/CampaignSystem/Documentation/DataVerification.txt","PASS · "+checks+" assertions\n"+DateTime.Now.ToString("s")+"\nSave tests used Temp/CampaignVerification; player save untouched.");
            Debug.Log("CAMPAIGN_DATA_TESTS_PASS: "+checks+" assertions");
        }
    }
}
