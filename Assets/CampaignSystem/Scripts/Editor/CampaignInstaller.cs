using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using ProjectEnvironments;

namespace GundamCampaign.Editor
{
    public static class CampaignInstaller
    {
        const string Root="Assets/CampaignSystem";
        public const string DataPath=Root+"/Resources/CampaignDefinition.asset";
        [MenuItem("Tools/Campaign/Install and Open Campaign")]
        public static void Install()
        {
            CampaignAtlasInstaller.Install();
        }
        // Retained only as reference for the backed-up 3D presentation.
        static void InstallLegacyDiorama()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode before installing campaign");
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            Directory.CreateDirectory(Root+"/Resources");Directory.CreateDirectory(Root+"/Scenes");Directory.CreateDirectory(Root+"/Generated");
            var definition=AssetDatabase.LoadAssetAtPath<CampaignDefinition>(DataPath);
            if(!definition)
            {
                definition=ScriptableObject.CreateInstance<CampaignDefinition>();Populate(definition);AssetDatabase.CreateAsset(definition,DataPath);
            }
            var errors=definition.Validate();if(errors.Count>0)throw new InvalidOperationException(string.Join("\n",errors));
            if(!File.Exists(CampaignDefinition.MapPath))
            {
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.53f,.60f,.61f);RenderSettings.fog=false;RenderSettings.skybox=null;
                var root=new GameObject("Campaign World · six regions");var map=root.AddComponent<CampaignMap>();map.definition=definition;map.BuildVisuals();
                PersistResources(root);EditorSceneManager.SaveScene(scene,CampaignDefinition.MapPath);
            }
            var settings=EditorBuildSettings.scenes.ToList();
            settings.RemoveAll(s=>s.path==CampaignDefinition.MapPath);settings.Insert(0,new EditorBuildSettingsScene(CampaignDefinition.MapPath,true));EditorBuildSettings.scenes=settings.ToArray();
            AssetDatabase.SaveAssets();AssetDatabase.Refresh();EditorSceneManager.OpenScene(CampaignDefinition.MapPath);
            Validate();Debug.Log("CAMPAIGN_INSTALLED: six regions, thirty missions. Open CampaignWorldMap and press Play.");
        }
        static void PersistResources(GameObject root)
        {
            int i=0;var unique=new HashSet<UnityEngine.Object>();
            foreach(var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh=filter.sharedMesh;if(mesh && string.IsNullOrEmpty(AssetDatabase.GetAssetPath(mesh)) && unique.Add(mesh))
                    AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(Root+"/Generated/Mesh_"+(i++).ToString("000")+".asset"));
            }
            i=0;
            foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))foreach(var material in renderer.sharedMaterials)
                if(material && string.IsNullOrEmpty(AssetDatabase.GetAssetPath(material)) && unique.Add(material))
                    AssetDatabase.CreateAsset(material,AssetDatabase.GenerateUniqueAssetPath(Root+"/Generated/Material_"+(i++).ToString("000")+".mat"));
        }
        static void Populate(CampaignDefinition d)
        {
            string[] ids={"city","warehouse","desert","harbor","volcano","orbital"};
            string[] names={"THÀNH PHỐ","SECTOR 09","SA MẠC","CẢNG CHÌM","NÚI LỬA","QUỸ ĐẠO"};
            string[] subtitles={"Đại lộ và khu đô thị đổ nát","Nhà kho, container và cảng phóng","Tiền đồn giữa hẻm núi đỏ","Phế tích dưới đáy biển","Chiến tuyến bên dòng dung nham","Trái Đất và vành mảnh vỡ"};
            string[] environments={"street-city","warehouse-sector09","desert-outpost","sunken-harbor","volcanic-caldera","orbital-frontier"};
            Color[] colors={new Color(.68f,.91f,.85f),new Color(.91f,.72f,.39f),new Color(.94f,.67f,.38f),new Color(.36f,.88f,.94f),new Color(1,.43f,.23f),new Color(.72f,.68f,1)};
            Vector3[] centers={new Vector3(-25,3,-21),new Vector3(7,3,-23),new Vector3(32,3,2),new Vector3(-34,1,17),new Vector3(16,5,31),new Vector3(8,5,2)};
            Vector3[][] positions={
                new[]{new Vector3(-34,2,-29),new Vector3(-29,3,-23),new Vector3(-23,3,-20),new Vector3(-18,3,-16),new Vector3(-12,3,-12)},
                new[]{new Vector3(-4,3,-28),new Vector3(2,3,-24),new Vector3(8,3,-20),new Vector3(13,3,-17),new Vector3(18,3,-13)},
                new[]{new Vector3(24,3,-8),new Vector3(28,3,-3),new Vector3(32,3,2),new Vector3(36,4,7),new Vector3(39,5,12)},
                new[]{new Vector3(-43,1,8),new Vector3(-39,1,13),new Vector3(-34,1,17),new Vector3(-29,1,21),new Vector3(-24,2,25)},
                new[]{new Vector3(6,2,24),new Vector3(9,3,28),new Vector3(12,6,31),new Vector3(21,6,32),new Vector3(17,8,36)},
                new[]{new Vector3(-8,2,-12),new Vector3(1,3,-8),new Vector3(12,3,-2),new Vector3(22,4,6),new Vector3(31,4,14)}
            };
            string[][] titles={
                new[]{"Cửa ngõ thành phố","Đại lộ đổ nát","Ngã tư giao tranh","Khu phong tỏa","Chỉ huy đô thị"},
                new[]{"Cổng Sector 09","Bãi container","Khu bồn chứa","Nhà xưởng bỏ hoang","Chỉ huy Sector 09"},
                new[]{"Tiền đồn cát","Làng bỏ hoang","Hẻm núi đỏ","Trạm liên lạc","Chỉ huy sa mạc"},
                new[]{"Cầu cảng gãy","Bãi hàng dưới nước","Khu cần cẩu","Phế tích cảng sâu","Chỉ huy đáy biển"},
                new[]{"Rìa basalt","Khe dung nham","Sườn núi cháy","Lòng chảo tro","Chỉ huy miệng núi lửa"},
                new[]{"Quỹ đạo thấp","Đoàn tàu hộ tống","Vùng mảnh vỡ","Vành thiên thạch","Đối đầu soái hạm"}
            };
            d.regions=new CampaignRegion[6];d.missions=new CampaignMission[30];string previous="";
            for(int r=0;r<6;r++)
            {
                d.regions[r]=new CampaignRegion{id=ids[r],title=names[r],subtitle=subtitles[r],environmentId=environments[r],color=colors[r],center=centers[r],orbit=r==5,difficulty=1+r*.04f};
                for(int j=0;j<5;j++){var m=new CampaignMission{id=ids[r]+"-"+(j+1).ToString("00"),title=titles[r][j],prerequisite=previous,region=r,level=j+1,anchor=positions[r][j]};d.missions[r*5+j]=m;previous=m.id;}
            }
            d.earthMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Environments/OrbitalFrontier/Materials/Earth surface.mat");
            if(!d.earthMaterial)
            {
                foreach(var guid in AssetDatabase.FindAssets("Earth t:Material",new[]{"Assets/Environments/OrbitalFrontier"}))
                {var path=AssetDatabase.GUIDToAssetPath(guid);if(path.IndexOf("cloud",StringComparison.OrdinalIgnoreCase)<0 && path.IndexOf("atmos",StringComparison.OrdinalIgnoreCase)<0){d.earthMaterial=AssetDatabase.LoadAssetAtPath<Material>(path);break;}}
            }
            d.skyMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Environments/OrbitalFrontier/Materials/Deep space sky.mat");
            d.shipPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Environments/OrbitalFrontier/Prefabs/AlienShip_3.prefab");
            d.asteroidPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Environments/OrbitalFrontier/Prefabs/Asteroids_3.prefab");
            d.blurShader=Shader.Find("Hidden/Campaign/TransitionBlur");
        }
        [MenuItem("Tools/Campaign/Validate Campaign")]
        public static void Validate()
        {
            var d=AssetDatabase.LoadAssetAtPath<CampaignDefinition>(DataPath);if(!d)throw new InvalidOperationException("Campaign missing");var errors=d.Validate();
            var cat=Resources.Load<EnvironmentCatalog>("EnvironmentCatalog");
            foreach(var region in d.regions){var env=cat.Find(region.environmentId);if(!env||!File.Exists(env.ScenePath))errors.Add("Missing environment "+region.environmentId);}
            if(!d.blurShader)errors.Add("Blur shader missing");if(!d.earthMaterial)errors.Add("Earth material missing");
            Directory.CreateDirectory(Root+"/Documentation");
            File.WriteAllText(Root+"/Documentation/Validation.txt",DateTime.Now.ToString("s")+"\n6 regions / 30 missions\n"+(errors.Count==0?"PASS":string.Join("\n",errors)));
            if(errors.Count>0)throw new InvalidOperationException(string.Join("\n",errors));Debug.Log("CAMPAIGN_VALIDATION_PASS: 6 regions, 30 unique reachable missions, all six scene routes valid.");
        }
    }
}
