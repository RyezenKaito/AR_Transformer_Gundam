using System;
using System.IO;
using System.Linq;
using GundamGame.CombatDemo;
using GundamLobby;
using UnityEditor;
using UnityEngine;

namespace GundamGame.EditorValidation
{
    internal static class ExtremeHudAuthoring
    {
        const string Root="Assets/Game/Features/Characters/Extreme";
        [MenuItem("Gundam/Combat/Rebuild Extreme HUD Art")]
        public static void Build()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play Mode before rebuilding art.");
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Prefabs/Extreme Battle.prefab");
            var package=prefab.GetComponent<ExtremeBattle>();
            var original=AssetDatabase.LoadAssetAtPath<RougeHudArt>("Assets/Game/Features/Characters/Unicorn/UI/Unicorn HUD Art.asset");
            string artPath=Root+"/UI/Extreme HUD Art.asset";
            var art=AssetDatabase.LoadAssetAtPath<RougeHudArt>(artPath);
            if(!art){art=ScriptableObject.CreateInstance<RougeHudArt>();AssetDatabase.CreateAsset(art,artPath);}
            art.enemyPortraits=original.enemyPortraits.ToArray();
            art.playerPortrait=original.enemyPortraits[2];
            var model=UnityEngine.Object.Instantiate(package.modelPrefab);
            var cameraObject=new GameObject("Extreme Skill Icon Camera");
            var lightObject=new GameObject("Extreme Skill Icon Light");
            try
            {
                model.transform.position=new Vector3(1000,1000,1000);
                foreach(var tr in model.GetComponentsInChildren<Transform>(true))tr.gameObject.layer=31;
                var motion=model.GetComponent<LobbyPreviewAnimation>();
                var camera=cameraObject.AddComponent<Camera>();
                camera.cullingMask=1<<31;camera.clearFlags=CameraClearFlags.SolidColor;
                camera.backgroundColor=Color.clear;camera.fieldOfView=30;camera.nearClipPlane=.001f;camera.farClipPlane=10000;
                var light=lightObject.AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.8f;light.cullingMask=1<<31;
                lightObject.transform.rotation=Quaternion.Euler(35,-35,0);
                var profile=Resources.Load<CharacterCombatProfile>("CombatProfiles/Extreme/Profile");
                art.weaponIcons=new Sprite[4];
                for(int i=0;i<4;i++)
                {
                    motion.PlayCombatClip(profile.skills[i].animation,true);
                    motion.SampleCombatClip(i==1?.48f:.25f);
                    var renderers=model.GetComponentsInChildren<Renderer>();
                    var bounds=renderers[0].bounds;
                    foreach(var r in renderers)bounds.Encapsulate(r.bounds);
                    float extent=Mathf.Max(bounds.size.y,bounds.size.x);
                    camera.transform.position=bounds.center+new Vector3(-.8f,.27f,-1.8f).normalized*extent*2.6f;
                    camera.transform.LookAt(bounds.center+Vector3.up*bounds.size.y*.05f);
                    string path=Root+"/UI/Skill Artwork "+(i+1)+".png";
                    Bake(camera,path,i);
                    art.weaponIcons[i]=AssetDatabase.LoadAssetAtPath<Sprite>(path);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(model);
                UnityEngine.Object.DestroyImmediate(cameraObject);
                UnityEngine.Object.DestroyImmediate(lightObject);
            }
            EditorUtility.SetDirty(art);
            string prefabPath=AssetDatabase.GetAssetPath(prefab);
            var contents=PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var battle=contents.GetComponent<ExtremeBattle>();
                battle.hudArt=art;
                battle.hudPrefab=AssetDatabase.LoadAssetAtPath<MechaBattleHUD>("Assets/Game/Features/Combat/UI/Shared/Prefabs/StrikeRougeMechaHUD.prefab");
                PrefabUtility.SaveAsPrefabAsset(contents,prefabPath);
            }
            finally{PrefabUtility.UnloadPrefabContents(contents);}
            AssetDatabase.SaveAssets();
            Debug.Log("Extreme HUD art and shared MechaBattleHUD prefab configured.");
        }

        static void Bake(Camera camera,string path,int skill)
        {
            const int size=512;
            var target=RenderTexture.GetTemporary(size,size,24,RenderTextureFormat.ARGB32);
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);
            var previous=RenderTexture.active;
            try
            {
                camera.targetTexture=target;camera.Render();RenderTexture.active=target;
                texture.ReadPixels(new Rect(0,0,size,size),0,0);texture.Apply();
                var pixels=texture.GetPixels();
                var accent=skill==2?new Color(.7f,.4f,1):skill==3?new Color(1,.66f,.18f):new Color(.2f,.9f,1);
                for(int y=0;y<size;y++)
                    for(int x=0;x<size;x++)
                    {
                        int at=y*size+x;
                        var model=pixels[at];
                        float dx=(x-256)/256f,dy=(y-235)/256f;
                        float radius=Mathf.Sqrt(dx*dx+dy*dy);
                        var bg=Color.Lerp(new Color(.015f,.025f,.05f),accent*.22f,Mathf.Clamp01(1-radius));
                        if(x%48==0 || y%48==0)bg+=accent*.05f;
                        float ring=Mathf.Exp(-Mathf.Abs(radius-.67f)*75);
                        bg+=accent*ring*.55f;
                        var color=Color.Lerp(bg,model,model.a);
                        if(skill==1)
                        {
                            float shield=Mathf.Abs(Mathf.Abs(dx)*.62f+Mathf.Abs(dy)*.45f-.45f);
                            color+=accent*Mathf.Exp(-shield*130)*.7f;
                        }
                        if(skill==2)
                        {
                            float beam=Mathf.Min(Mathf.Abs(dy-dx*.75f),Mathf.Abs(dy+dx*.75f));
                            color+=accent*Mathf.Exp(-beam*65)*.8f;
                        }
                        if(skill==3)
                        {
                            float beam=Mathf.Abs(dx);
                            color+=accent*Mathf.Exp(-beam*30)*(.5f+.4f*Mathf.Abs(dy));
                            color+=new Color(1,.92f,.65f)*Mathf.Exp(-(dx*dx+dy*dy)*50);
                        }
                        color.a=Mathf.Clamp01((y-2)/32f);
                        pixels[at]=color;
                    }
                texture.SetPixels(pixels);texture.Apply();
                File.WriteAllBytes(path,texture.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture=null;RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.DestroyImmediate(texture);
            }
            AssetDatabase.ImportAsset(path);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.maxTextureSize=512;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }
}
