using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ProjectEnvironments;
using TurnBasedBattle;

namespace GundamCampaign.Editor
{
    public static class CampaignBattleViewsInstaller
    {
        [MenuItem("Tools/Campaign/Install 30 Camera Views · 1v1 Preview")]
        public static void Install()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode first");
            var d=AssetDatabase.LoadAssetAtPath<CampaignDefinition>(CampaignInstaller.DataPath);if(!d)throw new InvalidOperationException("Campaign data missing");
            var catalog=Resources.Load<EnvironmentCatalog>("EnvironmentCatalog");
            Vector3[][] poses={
                new[]{V(78,14,8.2f),V(65,18,8.9f),V(115,22,9.2f),V(50,12,8.6f),V(120,28,10.2f)},
                new[]{V(72,16,8),V(47,19,8.8f),V(112,25,9.2f),V(35,12,8.4f),V(65,28,10)},
                new[]{V(78,8,9),V(60,14,9.7f),V(110,20,10.1f),V(45,10,9.5f),V(120,28,10.6f)},
                new[]{V(78,8,9),V(60,13,9.9f),V(110,19,10.4f),V(45,9,9.5f),V(120,25,10.8f)},
                new[]{V(78,4,9),V(60,10,9.9f),V(110,17,10.4f),V(45,7,9.5f),V(120,26,10.8f)},
                new[]{V(65,18,10),V(40,22,11),V(110,24,11.5f),V(30,12,10.5f),V(75,32,12)}
            };
            string[][] titles={
                new[]{"Đại lộ trung tâm","Dãy phố bên trái","Góc phố mở rộng","Tầm nhìn sát đại lộ","Toàn cảnh đô thị"},
                new[]{"Sân kho chính","Hướng bãi hàng","Hướng thiết bị kho","Góc nhà xưởng","Toàn cảnh Sector 09"},
                new[]{"Đường cát tiền đồn","Hướng làng bỏ hoang","Hướng hẻm núi","Hướng tháp canh","Toàn cảnh tiền đồn"},
                new[]{"Lối vào cảng chìm","Hướng bãi hàng chìm","Hướng cần cẩu","Hướng phế tích sâu","Toàn cảnh đáy cảng"},
                new[]{"Sân đá basalt","Hướng dòng dung nham","Hướng sườn núi","Hướng khe lửa","Toàn cảnh lòng chảo"},
                new[]{"Quỹ đạo Trái Đất","Hướng đoàn tàu","Hướng vùng mảnh vỡ","Hướng thiên thạch","Toàn cảnh hạm đội"}
            };
            var report=new List<string>{"30 camera presets · presentation preview 1v1","Scene assets not rewritten; original mesh/material resources reused for optional props."};
            for(int r=0;r<6;r++)
            {
                string source="";Vector3 defaultView=Vector3.zero;var path=catalog.Find(d.regions[r].environmentId).ScenePath;
                var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
                try
                {
                    var battle=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<TurnBattleManager>(true)).First();
                    var camera=battle.battleCamera.GetComponent<BattleOrbitCamera>();
                    defaultView=V(camera.homeYaw,camera.homePitch,camera.homeDistance);
                    var candidates=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<MeshRenderer>(false))
                        .Where(m=>SafeSource(m,battle)).OrderBy(m=>Score(m.name)).ThenBy(m=>m.bounds.size.magnitude).ToArray();
                    if(candidates.Length>0)source=PathOf(candidates[0].transform);
                }
                finally{EditorSceneManager.CloseScene(scene,true);}
                report.Add(d.regions[r].id+" decoration source: "+(string.IsNullOrEmpty(source)?"none (camera only)":source));
                for(int j=0;j<5;j++)
                {
                    var m=d.missions[r*5+j];m.combatMode=CampaignCombatMode.PresentationPreview;m.title=titles[r][j];
                    m.battleView=new BattleViewDefinition{id=d.regions[r].id+"-view-"+(j+1).ToString("00"),rotateFormation=true,formationYaw=j==0?0:poses[r][j].x-defaultView.x,yaw=defaultView.x,pitch=defaultView.y,distance=defaultView.z,landmark=titles[r][j],decorationSourcePath=source,decorationCount=j==0||string.IsNullOrEmpty(source)?0:j%2==0?2:1,decorationOffset=new Vector3(j%2==0?-1.2f:1.2f,0,j%2==0?-1.5f:1.5f)};
                    report.Add(m.id+" | "+m.title+" | original rear camera="+defaultView+" | formation yaw="+m.battleView.formationYaw);
                }
            }
            EditorUtility.SetDirty(d);AssetDatabase.SaveAssets();var errors=d.Validate();if(errors.Count>0)throw new InvalidOperationException(string.Join("\n",errors));
            File.WriteAllText("Assets/CampaignSystem/Documentation/ReviewBattleViews/InstalledViews.txt",string.Join("\n",report));
            Debug.Log("CAMPAIGN_VIEWS_INSTALLED: 30 distinct presets, 1v1 preview, stable mission IDs and existing saves preserved.");
        }
        static Vector3 V(float yaw,float pitch,float distance)=>new Vector3(yaw,pitch,distance);
        static int Score(string name){var n=name.ToLowerInvariant();return n.Contains("crate")?0:n.Contains("barrel")?1:n.Contains("cactus")?2:3;}
        static bool SafeSource(MeshRenderer r,TurnBattleManager battle)
        {
            if(!r.enabled||!r.gameObject.activeInHierarchy||!r.GetComponent<MeshFilter>()||r.GetComponentInParent<BattleActor>())return false;
            string p=PathOf(r.transform).ToLowerInvariant();if(p.Contains("earthprison")||p.Contains("vfx")||p.Contains("review")||p.Contains("flyby")||p.Contains("flybys")||p.Contains("/aged supply crate/")||p.Contains("curved cactus arm"))return false;
            var n=r.name.ToLowerInvariant();if(!(n.Contains("crate")||n.Contains("barrel")||n.Contains("cactus")||n.Contains("rock")||n.Contains("asteroid")))return false;
            if(n.Contains("lid"))return false;
            float extent=r.bounds.size.magnitude;if(extent<.3f||extent>7)return false;
            if(Vector3.Distance(r.transform.position,battle.player.transform.position)<8)return false;
            foreach(var e in battle.enemies)if(Vector3.Distance(r.transform.position,e.transform.position)<8)return false;
            return true;
        }
        static string PathOf(Transform t){string path=t.name;while(t.parent){t=t.parent;path=t.name+"/"+path;}return path;}
    }
}
