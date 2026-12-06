using System;
using System.IO;
using System.Linq;
using GundamGame.Challenge;
using GundamGame.CombatDemo;
using GundamGame.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class ChallengeUIAuthoring
{
    public const string Root="Assets/Game/Features/Challenge/Presentation";
    public const string ThemePath=Root+"/Solar Conquest Theme.asset";
    public const string PrefabPath=Root+"/Prefabs/ChallengeScreen.prefab";
    static readonly string[] Names={"Mercury","Venus","Mars","Jupiter","Saturn"};
    static readonly Color[] Accents={new(.35f,.84f,1),new(1,.70f,.31f),new(1,.35f,.21f),new(.79f,.73f,.50f),new(.57f,.90f,.91f)};

    [MenuItem("Gundam/Challenge/UI/Rebuild Solar Conquest")]
    public static void Build()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode first.");
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
            throw new InvalidOperationException("Save the current scene before rebuilding the Challenge screen.");
        Directory.CreateDirectory(Root+"/Art");Directory.CreateDirectory(Root+"/Prefabs");AssetDatabase.Refresh();
        var theme=AssetDatabase.LoadAssetAtPath<ChallengeSelectionTheme>(ThemePath);
        if(!theme){theme=ScriptableObject.CreateInstance<ChallengeSelectionTheme>();AssetDatabase.CreateAsset(theme,ThemePath);}
        theme.planets=new ChallengeSelectionTheme.Planet[5];
        string[] roles={"HIGH-SPEED PRESSURE / BURST DISRUPTION","GOLDEN LOTUS / ARMORED SUSTAIN","BURNING MARTIAL / ARMOR BREAKER","FATUM-00 / TWIN-SABER ASSAULT","HEAVY ORDNANCE / SHIELD FUNNELS"};
        for(int i=0;i<5;i++)
        {
            string path=Root+"/Art/"+Names[i]+".png";
            MakePlanet(i,path);
            var stage=AssetDatabase.LoadAssetAtPath<StoryStage>(PlanetChallengeAuthoring.StagePath(i));
            var bossArt=CaptureBoss(stage,Root+"/Art/"+Names[i]+" Boss.png");
            theme.planets[i]=new ChallengeSelectionTheme.Planet{accent=Accents[i],planetArt=ImportSprite(path),bossArt=bossArt,tacticalRole=roles[i]};
        }
        theme.skillGlyphs=new Sprite[4];
        for(int i=0;i<4;i++)theme.skillGlyphs[i]=MakeGlyph(i);
        EditorUtility.SetDirty(theme);AssetDatabase.SaveAssets();
        var view=ChallengeScreenView.Create(null,theme);
        ChallengeScreenView prefab;
        try{prefab=PrefabUtility.SaveAsPrefabAsset(view.gameObject,PrefabPath).GetComponent<ChallengeScreenView>();}
        finally{UnityEngine.Object.DestroyImmediate(view.gameObject);}
        var scene=EditorSceneManager.OpenScene(StoryStage.LobbyScenePath);
        var flow=UnityEngine.Object.FindAnyObjectByType<ChallengeSelectionUI>();
        if(!flow)throw new InvalidOperationException("HomeLobby is missing ChallengeSelectionUI.");
        flow.theme=theme;flow.screenPrefab=prefab;
        EditorUtility.SetDirty(flow);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        Debug.Log("CHALLENGE_UI_AUTHORING_PASS: five planets, five transparent boss renders, skill glyphs, editable prefab and Lobby binding.");
    }

    static Sprite ImportSprite(string path)
    {
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
        importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.maxTextureSize=1024;
        importer.textureCompression=TextureImporterCompression.Compressed;importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static void MakePlanet(int id,string path)
    {
        const int size=384;var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);var pixels=new Color[size*size];
        var light=new Vector3(-.65f,.55f,.55f).normalized;
        var random=new System.Random(90+id);var craters=new Vector3[28];
        for(int i=0;i<craters.Length;i++)craters[i]=new((float)random.NextDouble()*1.5f-.75f,(float)random.NextDouble()*1.5f-.75f,.025f+(float)random.NextDouble()*.10f);
        float radius=id==4?.57f:.78f;
        for(int y=0;y<size;y++)for(int x=0;x<size;x++)
        {
            float u=(x+.5f)/size*2-1,v=(y+.5f)/size*2-1;
            Color result=Color.clear;
            if(id==4)
            {
                float tiltedX=u*.97f+v*.24f,tiltedY=-u*.24f+v*.97f;
                float ring=Mathf.Sqrt(tiltedX*tiltedX+tiltedY*tiltedY*10);
                if(ring>.67f&&ring<.99f)
                {
                    float streak=.6f+.4f*Mathf.Sin(ring*330);
                    result=Color.Lerp(new(.28f,.36f,.40f),new(.77f,.73f,.54f),streak);
                    result.a=Mathf.SmoothStep(0,1,(ring-.67f)*40)*Mathf.SmoothStep(0,1,(.99f-ring)*50)*.85f;
                }
            }
            float distance=Mathf.Sqrt(u*u+v*v)/radius;
            if(distance<1)
            {
                float nx=u/radius,ny=v/radius,nz=Mathf.Sqrt(Mathf.Max(0,1-nx*nx-ny*ny));
                float longitude=Mathf.Atan2(nx,nz),latitude=Mathf.Asin(ny);
                float noise=0,weight=.55f;
                for(int octave=0;octave<5;octave++)
                {float f=Mathf.Pow(2,octave)*3;noise+=Mathf.PerlinNoise(longitude*f+id*23+42,latitude*f+83)*weight;weight*=.5f;}
                Color baseColor;
                if(id==0)baseColor=Color.Lerp(new(.14f,.20f,.25f),new(.60f,.66f,.69f),noise);
                else if(id==1)
                {float cloud=Mathf.PerlinNoise(longitude*5+noise*4+30,latitude*9+noise*2+30);baseColor=Color.Lerp(new(.43f,.21f,.055f),new(.93f,.75f,.43f),cloud);}
                else if(id==2)baseColor=Color.Lerp(new(.22f,.065f,.025f),new(.80f,.35f,.15f),noise);
                else
                {float bands=.5f+.5f*Mathf.Sin(latitude*45+noise*8);baseColor=Color.Lerp(new(.38f,.26f,.17f),new(.90f,.80f,.62f),bands*.55f+noise*.4f);}
                if(id==0||id==2)
                {
                    float craterShade=1;
                    foreach(var c in craters)
                    {
                        float d=Vector2.Distance(new(nx,ny),new(c.x,c.y))/c.z;
                        if(d<1.18f)craterShade*=d<.75f?.72f:1.15f;
                    }
                    baseColor*=craterShade;
                }
                float diffuse=Mathf.Max(0,Vector3.Dot(new(nx,ny,nz),light));
                float shade=.075f+.925f*Mathf.Pow(diffuse,.75f);
                baseColor*=shade;
                float rim=Mathf.Pow(1-nz,5)*.25f;baseColor+=Accents[id]*rim;
                baseColor.a=Mathf.Clamp01((1-distance)*size*.5f);
                result=baseColor;
            }
            else if(distance<1.06f&&result.a<.05f)
            {result=Accents[id]*.65f;result.a=Mathf.Pow(1-(distance-1)/.06f,2)*.16f;}
            pixels[y*size+x]=result;
        }
        texture.SetPixels(pixels);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);
    }

    static Sprite CaptureBoss(StoryStage stage,string path)
    {
        if(!stage||stage.opponents.Length==0||!stage.opponents[0]||!stage.opponents[0].prefab)return null;
        var actor=(GameObject)PrefabUtility.InstantiatePrefab(stage.opponents[0].prefab);actor.transform.position=Vector3.up*2000;
        foreach(var t in actor.GetComponentsInChildren<Transform>(true))t.gameObject.layer=31;
        var renderers=actor.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray();
        Bounds bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
        var cameraGo=new GameObject("Challenge UI portrait camera");var cam=cameraGo.AddComponent<Camera>();
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.clear;cam.cullingMask=1<<31;
        int width=512,height=Mathf.Clamp(Mathf.RoundToInt(512*bounds.size.y/Mathf.Max(.01f,bounds.size.x)),256,768);
        cam.orthographic=true;cam.orthographicSize=Mathf.Max(bounds.extents.y,bounds.extents.x*height/width)*1.09f;
        cam.nearClipPlane=.1f;cam.farClipPlane=100;cam.transform.position=bounds.center+new Vector3(.16f,.08f,1).normalized*(bounds.size.magnitude*2+5);cam.transform.LookAt(bounds.center);
        cam.GetUniversalAdditionalCameraData().renderPostProcessing=false;
        var lightGo=new GameObject("Challenge UI key light");var key=lightGo.AddComponent<Light>();key.type=LightType.Directional;key.intensity=2.5f;key.color=new(.83f,.93f,1);key.cullingMask=1<<31;key.transform.rotation=Quaternion.Euler(35,155,0);
        var rt=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32);rt.Create();var previous=RenderTexture.active;
        try
        {
            RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});
            RenderTexture.active=rt;var tex=new Texture2D(width,height,TextureFormat.RGBA32,false);
            tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);
        }
        finally
        {RenderTexture.active=previous;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(actor);UnityEngine.Object.DestroyImmediate(cameraGo);UnityEngine.Object.DestroyImmediate(lightGo);}
        return ImportSprite(path);
    }

    static Sprite MakeGlyph(int id)
    {
        const int size=96;var tex=new Texture2D(size,size,TextureFormat.RGBA32,false);var pixels=new Color[size*size];
        for(int y=0;y<size;y++)for(int x=0;x<size;x++)
        {
            Vector2 p=new((x+.5f)/size*2-1,(y+.5f)/size*2-1);float r=p.magnitude;
            float a=Mathf.Atan2(p.y,p.x);float d;
            if(id==0)d=Mathf.Min(Mathf.Abs(r-.56f),Mathf.Min(Mathf.Abs(p.x),Mathf.Abs(p.y))+(r<.28f||r>.83f?1:0));
            else if(id==1)d=Mathf.Min(Mathf.Abs(Mathf.Abs(p.x)+Mathf.Abs(p.y)-.8f)*.7f,Mathf.Abs(r-.30f));
            else if(id==2)d=Mathf.Abs(r-(.50f+.16f*Mathf.Sin(a*3)));
            else d=Mathf.Min(Mathf.Abs(r-.38f),Mathf.Abs(Mathf.Sin(a*4))*r+(r<.16f||r>.83f?1:0));
            float alpha=Mathf.Clamp01((.055f-d)*45);pixels[y*size+x]=new(1,1,1,alpha);
        }
        tex.SetPixels(pixels);tex.Apply();string path=Root+"/Art/Skill Glyph "+(id+1)+".png";File.WriteAllBytes(path,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);return ImportSprite(path);
    }
}
