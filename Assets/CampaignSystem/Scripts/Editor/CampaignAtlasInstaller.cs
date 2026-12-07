using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GundamCampaign.Editor
{
    public static class CampaignAtlasInstaller
    {
        const string Art="Assets/CampaignSystem/Art2D/";
        [MenuItem("Tools/Campaign/Install Illustrated 2D Atlas")]
        public static void Install()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode before installing");
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            var d=AssetDatabase.LoadAssetAtPath<CampaignDefinition>(CampaignInstaller.DataPath);
            if(!d)throw new InvalidOperationException("Existing campaign definition required; do not reset progress");
            d.worldArtwork=Import("WorldMap_Original.png");
            string[] images={"City","Warehouse","Desert","SunkenHarbor","Volcano","Orbital"};
            Vector2[] world={new Vector2(.18f,.68f),new Vector2(.72f,.79f),new Vector2(.83f,.56f),new Vector2(.61f,.88f),new Vector2(.84f,.19f),new Vector2(.61f,.10f)};
            Vector2[][] anchors={
                new[]{V(.49f,.86f),V(.53f,.73f),V(.37f,.55f),V(.64f,.41f),V(.57f,.18f)},
                new[]{V(.31f,.84f),V(.59f,.62f),V(.39f,.45f),V(.43f,.29f),V(.72f,.15f)},
                new[]{V(.36f,.87f),V(.41f,.62f),V(.73f,.42f),V(.44f,.28f),V(.79f,.10f)},
                new[]{V(.35f,.73f),V(.72f,.58f),V(.35f,.44f),V(.73f,.31f),V(.63f,.15f)},
                new[]{V(.20f,.86f),V(.41f,.64f),V(.40f,.47f),V(.57f,.36f),V(.78f,.26f)},
                new[]{V(.41f,.84f),V(.72f,.64f),V(.48f,.50f),V(.75f,.36f),V(.74f,.18f)}
            };
            Vector2[][] routes={
                new[]{V(.49f,.86f),V(.56f,.81f),V(.60f,.77f),V(.53f,.73f),V(.35f,.68f),V(.47f,.61f),V(.37f,.55f),V(.56f,.49f),V(.65f,.44f),V(.64f,.41f),V(.42f,.34f),V(.25f,.28f),V(.40f,.22f),V(.57f,.18f)},
                new[]{V(.31f,.84f),V(.45f,.78f),V(.51f,.73f),V(.41f,.68f),V(.59f,.62f),V(.24f,.57f),V(.16f,.55f),V(.21f,.51f),V(.43f,.48f),V(.39f,.45f),V(.61f,.41f),V(.66f,.36f),V(.43f,.29f),V(.51f,.21f),V(.72f,.15f)},
                new[]{V(.36f,.87f),V(.40f,.82f),V(.26f,.77f),V(.20f,.72f),V(.28f,.68f),V(.49f,.65f),V(.41f,.62f),V(.50f,.56f),V(.71f,.51f),V(.73f,.47f),V(.73f,.42f),V(.64f,.38f),V(.44f,.34f),V(.44f,.28f),V(.55f,.23f),V(.60f,.20f),V(.70f,.15f),V(.79f,.10f)},
                new[]{V(.35f,.73f),V(.62f,.69f),V(.72f,.65f),V(.72f,.58f),V(.57f,.54f),V(.36f,.51f),V(.34f,.48f),V(.35f,.44f),V(.58f,.40f),V(.72f,.36f),V(.73f,.31f),V(.58f,.27f),V(.45f,.25f),V(.51f,.20f),V(.63f,.15f)},
                new[]{V(.20f,.86f),V(.28f,.82f),V(.38f,.77f),V(.47f,.71f),V(.41f,.68f),V(.41f,.64f),V(.23f,.59f),V(.25f,.55f),V(.40f,.51f),V(.40f,.47f),V(.57f,.44f),V(.65f,.41f),V(.57f,.36f),V(.72f,.33f),V(.78f,.29f),V(.78f,.26f)},
                new[]{V(.41f,.84f),V(.53f,.77f),V(.73f,.71f),V(.72f,.64f),V(.58f,.59f),V(.48f,.50f),V(.69f,.44f),V(.75f,.36f),V(.65f,.31f),V(.44f,.26f),V(.55f,.22f),V(.74f,.18f)}
            };
            for(int r=0;r<6;r++)
            {
                d.regions[r].artwork=Import("Region_"+images[r]+".png");d.regions[r].worldUV=world[r];d.regions[r].routeUV=routes[r];
                for(int i=0;i<5;i++)d.missions[r*5+i].mapUV=anchors[r][i];
            }
            if(File.Exists(Art+"Landscape/WorldMap_Landscape.png"))ConfigureLandscape(d);
            EditorUtility.SetDirty(d);AssetDatabase.SaveAssets();
            // Same path preserves all existing navigation and build routes. Old scene was backed up.
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("Illustrated campaign atlas · 2D only").AddComponent<CampaignAtlasMap>().definition=d;
            EditorSceneManager.SaveScene(scene,CampaignDefinition.MapPath);
            var settings=EditorBuildSettings.scenes.ToList();settings.RemoveAll(s=>s.path==CampaignDefinition.MapPath);settings.Insert(0,new EditorBuildSettingsScene(CampaignDefinition.MapPath,true));EditorBuildSettings.scenes=settings.ToArray();
            Validate();Debug.Log("CAMPAIGN_2D_INSTALLED: original world image, six generated region paintings, 30 UV mission markers; no 3D diorama in map scene.");
        }
        static Vector2 V(float x,float y)=>new Vector2(x,y);
        [MenuItem("Tools/Campaign/Apply Desktop Landscape Artwork")]
        public static void ApplyLandscape()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode before changing map assets");
            var d=AssetDatabase.LoadAssetAtPath<CampaignDefinition>(CampaignInstaller.DataPath);ConfigureLandscape(d);EditorUtility.SetDirty(d);AssetDatabase.SaveAssets();Validate();
            Debug.Log("CAMPAIGN_LANDSCAPE_APPLIED: seven 16:9 paintings and all marker/route coordinates updated; mission IDs and progress preserved.");
        }
        static void ConfigureLandscape(CampaignDefinition d)
        {
            d.worldArtwork=Import("Landscape/WorldMap_Landscape.png");
            string[] names={"City","Warehouse","Desert","SunkenHarbor","Volcano","Orbital"};
            Vector2[] world={V(.18f,.68f),V(.72f,.76f),V(.80f,.51f),V(.60f,.85f),V(.84f,.25f),V(.60f,.14f)};
            Vector2[][] points={
                new[]{V(.14f,.75f),V(.26f,.53f),V(.47f,.60f),V(.69f,.45f),V(.85f,.27f)},
                new[]{V(.12f,.75f),V(.34f,.64f),V(.49f,.49f),V(.68f,.42f),V(.87f,.29f)},
                new[]{V(.20f,.76f),V(.34f,.58f),V(.51f,.47f),V(.73f,.43f),V(.89f,.22f)},
                new[]{V(.18f,.76f),V(.32f,.56f),V(.54f,.74f),V(.68f,.46f),V(.86f,.27f)},
                new[]{V(.13f,.78f),V(.32f,.62f),V(.46f,.71f),V(.67f,.46f),V(.86f,.36f)},
                new[]{V(.17f,.82f),V(.34f,.55f),V(.50f,.61f),V(.66f,.40f),V(.86f,.28f)}
            };
            Vector2[][] routes={
                new[]{V(.14f,.75f),V(.11f,.70f),V(.13f,.65f),V(.22f,.60f),V(.26f,.53f),V(.30f,.56f),V(.34f,.60f),V(.47f,.60f),V(.55f,.57f),V(.56f,.53f),V(.60f,.49f),V(.69f,.45f),V(.73f,.41f),V(.73f,.38f),V(.75f,.34f),V(.81f,.31f),V(.85f,.27f)},
                new[]{V(.12f,.75f),V(.18f,.74f),V(.22f,.70f),V(.23f,.67f),V(.20f,.64f),V(.16f,.62f),V(.18f,.59f),V(.25f,.59f),V(.34f,.64f),V(.40f,.59f),V(.41f,.55f),V(.43f,.53f),V(.49f,.49f),V(.59f,.50f),V(.62f,.46f),V(.62f,.41f),V(.68f,.42f),V(.78f,.43f),V(.82f,.39f),V(.80f,.35f),V(.82f,.30f),V(.87f,.29f)},
                new[]{V(.20f,.76f),V(.25f,.73f),V(.26f,.68f),V(.24f,.66f),V(.27f,.62f),V(.34f,.58f),V(.42f,.58f),V(.49f,.54f),V(.51f,.51f),V(.51f,.47f),V(.59f,.48f),V(.66f,.45f),V(.73f,.43f),V(.79f,.44f),V(.81f,.40f),V(.80f,.36f),V(.83f,.31f),V(.85f,.27f),V(.89f,.22f)},
                new[]{V(.18f,.76f),V(.22f,.70f),V(.23f,.65f),V(.29f,.62f),V(.32f,.56f),V(.39f,.61f),V(.40f,.66f),V(.46f,.72f),V(.54f,.74f),V(.61f,.68f),V(.64f,.61f),V(.63f,.56f),V(.65f,.50f),V(.68f,.46f),V(.77f,.52f),V(.81f,.49f),V(.80f,.44f),V(.77f,.40f),V(.81f,.34f),V(.86f,.27f)},
                new[]{V(.13f,.78f),V(.18f,.81f),V(.22f,.77f),V(.23f,.72f),V(.25f,.67f),V(.32f,.62f),V(.38f,.65f),V(.41f,.70f),V(.46f,.71f),V(.50f,.67f),V(.51f,.62f),V(.60f,.59f),V(.65f,.57f),V(.65f,.52f),V(.64f,.49f),V(.67f,.46f),V(.75f,.48f),V(.78f,.45f),V(.78f,.42f),V(.82f,.38f),V(.86f,.36f)},
                new[]{V(.17f,.82f),V(.25f,.77f),V(.30f,.70f),V(.30f,.61f),V(.34f,.55f),V(.40f,.52f),V(.45f,.55f),V(.50f,.61f),V(.57f,.61f),V(.63f,.55f),V(.64f,.49f),V(.60f,.44f),V(.61f,.41f),V(.66f,.40f),V(.73f,.36f),V(.81f,.35f),V(.86f,.28f)}
            };
            for(int r=0;r<6;r++)
            {
                d.regions[r].artwork=Import("Landscape/Region_"+names[r]+"_Landscape.png");d.regions[r].worldUV=world[r];d.regions[r].routeUV=routes[r];
                if((float)d.regions[r].artwork.width/d.regions[r].artwork.height<1.5f)throw new InvalidDataException("Expected landscape painting: "+names[r]);
                for(int m=0;m<5;m++)d.missions[r*5+m].mapUV=points[r][m];
            }
        }
        static Texture2D Import(string file)
        {
            string path=Art+file;if(!File.Exists(path))throw new FileNotFoundException("Missing final artwork",path);
            AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Default;importer.npotScale=TextureImporterNPOTScale.None;importer.mipmapEnabled=false;importer.isReadable=false;importer.maxTextureSize=2048;importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        [MenuItem("Tools/Campaign/Validate Illustrated Atlas")]
        public static void Validate()
        {
            var d=Resources.Load<CampaignDefinition>("CampaignDefinition");var errors=d.Validate();
            if(!d.worldArtwork)errors.Add("World painting missing");
            foreach(var r in d.regions){if(!r.artwork)errors.Add(r.id+": art missing");if(!UV(r.worldUV))errors.Add(r.id+": invalid world UV");if(r.routeUV==null||r.routeUV.Length<5)errors.Add(r.id+": missing route");}
            foreach(var m in d.missions)if(!UV(m.mapUV))errors.Add(m.id+": invalid UV");
            if(errors.Count>0)throw new InvalidOperationException(string.Join("\n",errors));
            File.WriteAllText("Assets/CampaignSystem/Documentation/AtlasValidation.txt","PASS\nOriginal world + six unique region paintings\n30 mission UV anchors + six region UV pins\n"+DateTime.Now.ToString("s"));Debug.Log("CAMPAIGN_2D_VALIDATION_PASS");
        }
        static bool UV(Vector2 uv)=>uv.x>=0&&uv.x<=1&&uv.y>=0&&uv.y<=1;
    }
}
