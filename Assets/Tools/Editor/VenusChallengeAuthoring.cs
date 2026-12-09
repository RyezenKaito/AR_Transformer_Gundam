using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using GundamGame.Challenge;
using GundamGame.CombatDemo;
using GundamGame.Story;
public static class VenusChallengeAuthoring
{
    public const string Root="Assets/Game/Features/Challenge";
    public const string ScenePath="Assets/Game/Scenes/Challenge/Challenger_02_Venus.unity";
    public const string StagePath=Root+"/Data/CH-02 Venus.asset";
    [MenuItem("Gundam/Challenge/Build Map 2 - Venus")]
    public static void Build()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode first.");
        foreach(string dir in new[]{"Data","Animations","Prefabs","Geometry","Materials","Textures","Maps/Venus"})Directory.CreateDirectory(Root+"/"+dir);
        Directory.CreateDirectory("Docs/Reports/ChallengeVenus");AssetDatabase.Refresh();
        var def=Load<ChallengeBossDefinition>(Root+"/Data/Hao Ling Boss.asset");def.bossId="HaoLing";def.displayName="HAO LING";def.planetName="VENUS";def.planetId=1;def.visualStyle=ChallengeVisualStyle.GoldenLotus;
        def.maxHP=1850;def.maxArmor=380;def.attack=135;def.defense=120;def.speed=144;def.breakDamage=120;def.skills=new ChallengeSkill[4];
        var profile=Load<EnemyProfile>(Root+"/Data/Hao Ling Enemy.asset");profile.role=EnemyProfile.Role.Ranged;profile.hp=1850;profile.armor=380;profile.attack=135;profile.defense=120;profile.speed=144;profile.breakDamage=120;profile.moves=new EnemyProfile.Move[4];profile.portrait=AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Data/Hao Ling Portrait.png");if(!profile.portrait)profile.portrait=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Features/MainMenu/Lobby/Striker/Portraits/HaoLing.png");
        string[] names={"Solar Palm Strike","Golden Lotus Barrier","Venusian Gravity Bind","CELESTIAL STORM MANDALA"};
        float[][] factors={new[]{1f},new[]{.75f},new[]{1.15f},new[]{.65f,.7f,.9f}};
        float[][] hits={new[]{.7f},new[]{1.2f},new[]{1.3f},new[]{1.6f,2.15f,2.7f}};
        float[] a={1,.8f,1.3f,1.6f},b={1.1f,1,1.4f,1.6f},durations={1.8f,2.5f,2.6f,4.2f};int[] costs={0,1,2,5};
        for(int i=0;i<4;i++)
        {
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(Root+"/Animations/HaoLing_Challenge_"+i+".anim");if(!clip){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,Root+"/Animations/HaoLing_Challenge_"+i+".anim");}clip.name="HaoLing_Challenge_"+i;clip.frameRate=30;
            var events=new List<AnimationEvent>{new(){time=.0333333f,functionName="OnChallengeCue",intParameter=(int)EnemyProfile.Cue.Warn},new(){time=durations[i]-.6f,functionName="OnChallengeCue",intParameter=(int)EnemyProfile.Cue.Recover}};
            foreach(float t in hits[i]){events.Add(new(){time=t-1/30f,functionName="OnChallengeCue",intParameter=(int)EnemyProfile.Cue.Fire});events.Add(new(){time=t,functionName="OnChallengeCue",intParameter=(int)EnemyProfile.Cue.Hit});}
            AnimationUtility.SetAnimationEvents(clip,events.OrderBy(e=>e.time).ToArray());
            def.skills[i]=new ChallengeSkill{name=names[i],burstCost=costs[i],hitMultipliers=factors[i],armorAttackScale=a[i],armorBreakScale=b[i],hitTimes=hits[i],animation=clip,duration=durations[i],recovery=.6f,restoreArmor=i==1?110:i==3?150:0,restoreArmorOnWarn=i==1,speedDebuff=i==2?12:0,color=new Color(1,.65f,.12f)};
            profile.moves[i]=new EnemyProfile.Move{label=names[i],hits=hits[i].Length,damage=Mathf.RoundToInt(135*factors[i].Sum()),telegraph=hits[i][0],recovery=.6f,range=9,armorMultiplier=1,timeline=clip};EditorUtility.SetDirty(clip);
        }
        var root=new GameObject("Hao Ling Challenge Boss");root.SetActive(false);
        try
        {
            var visual=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/HaoLing/Prefabs/EMP02_HaoLing_Detailed.prefab"),root.transform);PrefabUtility.UnpackPrefabInstance(visual,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);visual.name="Hao Ling Visual";
            foreach(var script in visual.GetComponentsInChildren<MonoBehaviour>(true))UnityEngine.Object.DestroyImmediate(script);
            // Palm caster: retain source spear/shield intact in Models, hide only this encounter copy.
            foreach(var t in visual.GetComponentsInChildren<Transform>(true))if(t.name.StartsWith("09 ·")||t.name.StartsWith("10 ·"))t.gameObject.SetActive(false);
            var rs=visual.GetComponentsInChildren<Renderer>();var bounds=rs[0].bounds;foreach(var r in rs)bounds.Encapsulate(r.bounds);float scale=2.85f/bounds.size.y;visual.transform.localScale*=scale;visual.transform.position-=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)*scale;visual.transform.localRotation=Quaternion.Euler(0,180,0);
            var all=visual.GetComponentsInChildren<Transform>(true);Transform Find(string n)=>all.First(t=>t.name.Contains(n));
            var right=Find("Right shoulder gimbal");var left=Find("Left shoulder gimbal");var torso=Find("03 · Imperial");var rl=Find("Right hip / upper");var ll=Find("Left hip / upper");var re=Find("Right elbow hinge");var le=Find("Left elbow hinge");var rh=Find("Right wrist / hand");var lh=Find("Left wrist / hand");
            var groups=new[]{rh,lh,re,le,right,left,rl,ll,torso,visual.transform};var used=new HashSet<MeshRenderer>();for(int i=0;i<groups.Length;i++)Combine(groups[i],i,used);
            foreach(var c in visual.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(c);
            var fighter=root.AddComponent<DemoFighter>();fighter.visual=visual.transform;fighter.displayName="HAO LING";fighter.height=2.85f;fighter.lowerImportedArmsAtRest=false;fighter.rightArm=right;fighter.leftArm=left;fighter.torso=torso;fighter.maxHealth=1850;fighter.maxArmor=380;fighter.attack=135;fighter.defense=120;fighter.speed=144;fighter.breakDamage=120;fighter.accent=new Color(1,.65f,.12f);
            var boss=root.AddComponent<ChallengeBossController>();boss.definition=def;boss.profile=profile;boss.fighter=fighter;boss.model=visual.transform;boss.rightArm=right;boss.leftArm=left;boss.torso=torso;boss.rightLeg=rl;boss.leftLeg=ll;boss.rightHand=rh;boss.leftHand=lh;boss.rightElbow=re;boss.leftElbow=le;boss.clashGrip=rh;boss.rifleMuzzle=rh;
            boss.ai=root.AddComponent<DeepBossAIController>();boss.presentation=root.AddComponent<ChallengeSkillVfx>();boss.presentation.boss=boss;var brain=root.AddComponent<EnemyBrain>();brain.profile=profile;brain.fighter=fighter;brain.animatedModel=visual;
            foreach(var joint in all)joint.name=joint.name.Replace('/','_');
            Bake(boss);root.SetActive(true);profile.prefab=PrefabUtility.SaveAsPrefabAsset(root,Root+"/Prefabs/Hao Ling Challenge Boss.prefab");
        }finally{UnityEngine.Object.DestroyImmediate(root);}
        EditorUtility.SetDirty(def);EditorUtility.SetDirty(profile);AssetDatabase.SaveAssets();
        var map=BuildMap();var stage=Load<StoryStage>(StagePath);stage.stageId="CH-02";stage.locationName="Venus / Aureole Research Station";stage.scenePath=ScenePath;stage.battlefieldPrefab=map;stage.opponents=new[]{profile};stage.challengeBoss=def;stage.creditReward=stage.fCoreReward=0;stage.nextStage=null;stage.briefing="Armor regeneration / Heavy: Speed -12 for one player turn. Break the lotus guard and survive the celestial storm.";EditorUtility.SetDirty(stage);AssetDatabase.SaveAssets();
        if(!File.Exists(ScenePath))AssetDatabase.CopyAsset(MercuryChallengeAuthoring.ScenePath,ScenePath);
        var scene=EditorSceneManager.OpenScene(ScenePath);var controller=UnityEngine.Object.FindAnyObjectByType<StoryBattleController>();var so=new SerializedObject(controller);var old=(GameObject)so.FindProperty("battlefield").objectReferenceValue;if(old)UnityEngine.Object.DestroyImmediate(old);
        var field=(GameObject)PrefabUtility.InstantiatePrefab(map,scene);so.FindProperty("battlefield").objectReferenceValue=field;so.FindProperty("stage").objectReferenceValue=stage;so.FindProperty("cameraFocus").vector3Value=new Vector3(0,1,0);so.FindProperty("cameraPitchYaw").vector2Value=new Vector2(21,65);so.FindProperty("cameraDistance").floatValue=14.5f;
        so.ApplyModifiedPropertiesWithoutUndo();foreach(var light in UnityEngine.Object.FindObjectsByType<Light>())if(light.type==LightType.Directional){light.name="Venus warm storm sunlight";light.color=new Color(1,.81f,.57f);light.intensity=1.8f;light.transform.rotation=Quaternion.Euler(32,-32,0);light.shadows=LightShadows.Soft;}
        RenderSettings.fog=true;RenderSettings.fogColor=new Color(.36f,.23f,.105f);RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.008f;RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.65f,.48f,.28f);RenderSettings.ambientEquatorColor=new Color(.27f,.28f,.30f);RenderSettings.ambientGroundColor=new Color(.10f,.12f,.16f);RenderSettings.skybox=BuildSky();
        var preview=CapturePreview();stage=AssetDatabase.LoadAssetAtPath<StoryStage>(StagePath);stage.thumbnail=preview;EditorUtility.SetDirty(stage);so=new SerializedObject(controller);so.FindProperty("stage").objectReferenceValue=stage;so.ApplyModifiedPropertiesWithoutUndo();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        var build=EditorBuildSettings.scenes.ToList();if(!build.Any(s=>s.path==ScenePath))build.Add(new EditorBuildSettingsScene(ScenePath,true));EditorBuildSettings.scenes=build.ToArray();
        var lobby=EditorSceneManager.OpenScene(StoryStage.LobbyScenePath);var flow=UnityEngine.Object.FindAnyObjectByType<ChallengeSelectionUI>();if(!flow)throw new InvalidOperationException("Missing Challenge flow");flow.venusStage=AssetDatabase.LoadAssetAtPath<StoryStage>(StagePath);EditorUtility.SetDirty(flow);EditorSceneManager.MarkSceneDirty(lobby);EditorSceneManager.SaveScene(lobby);AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(ScenePath);Debug.Log("VENUS_CHALLENGE_AUTHORING_PASS");
    }
    [MenuItem("Gundam/Challenge/Polish Map 2 Environment")]
    public static void PolishEnvironment()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first");
        var map=BuildMap();var scene=EditorSceneManager.OpenScene(ScenePath);var controller=UnityEngine.Object.FindAnyObjectByType<StoryBattleController>();var so=new SerializedObject(controller);var old=(GameObject)so.FindProperty("battlefield").objectReferenceValue;if(old)UnityEngine.Object.DestroyImmediate(old);so.FindProperty("battlefield").objectReferenceValue=(GameObject)PrefabUtility.InstantiatePrefab(map,scene);so.ApplyModifiedPropertiesWithoutUndo();RenderSettings.skybox=BuildSky();RenderSettings.fogDensity=.0045f;
        var preview=CapturePreview();var stage=AssetDatabase.LoadAssetAtPath<StoryStage>(StagePath);stage.thumbnail=preview;stage.battlefieldPrefab=map;EditorUtility.SetDirty(stage);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log("VENUS_ENVIRONMENT_POLISH_PASS");
    }
    [MenuItem("Gundam/Challenge/Capture Hao Ling Portrait")]
    public static void CapturePortrait()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first");
        var actor=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Prefabs/Hao Ling Challenge Boss.prefab"));actor.transform.position=Vector3.up*2000;
        foreach(var t in actor.GetComponentsInChildren<Transform>(true))t.gameObject.layer=31;
        var go=new GameObject("Hao Ling portrait camera");var cam=go.AddComponent<Camera>();cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.025f,.045f,.075f);cam.cullingMask=1<<31;cam.fieldOfView=30;cam.nearClipPlane=.1f;cam.farClipPlane=12;cam.transform.position=new Vector3(1.6f,2002.2f,3.1f);cam.transform.LookAt(new Vector3(0,2002.05f,0));
        var lamp=new GameObject("Portrait key light");var light=lamp.AddComponent<Light>();light.type=LightType.Directional;light.intensity=2;light.color=new Color(.80f,.91f,1);light.cullingMask=1<<31;lamp.transform.rotation=Quaternion.Euler(30,150,0);
        var rt=new RenderTexture(512,512,24);rt.Create();var previous=RenderTexture.active;
        try
        {
            RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});RenderTexture.active=rt;var tex=new Texture2D(512,512,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,512,512),0,0);tex.Apply();string path=Root+"/Data/Hao Ling Portrait.png";File.WriteAllBytes(path,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.SaveAndReimport();var profile=AssetDatabase.LoadAssetAtPath<EnemyProfile>(Root+"/Data/Hao Ling Enemy.asset");profile.portrait=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First();EditorUtility.SetDirty(profile);AssetDatabase.SaveAssets();
        }
        finally{RenderTexture.active=previous;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(go);UnityEngine.Object.DestroyImmediate(actor);UnityEngine.Object.DestroyImmediate(lamp);}
    }
    static T Load<T>(string path)where T:ScriptableObject{var a=AssetDatabase.LoadAssetAtPath<T>(path);if(!a){a=ScriptableObject.CreateInstance<T>();AssetDatabase.CreateAsset(a,path);}return a;}
    static Material Material(string name,Color color,bool unlit=false)
    {string p=Root+"/Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);if(!m){m=new Material(Shader.Find(unlit?"Universal Render Pipeline/Unlit":"Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,p);}m.color=color;if(!unlit){m.SetFloat("_Smoothness",.15f);m.SetFloat("_Metallic",.1f);}EditorUtility.SetDirty(m);return m;}
    static void Combine(Transform pivot,int group,HashSet<MeshRenderer> handled)
    {
        var dict=new Dictionary<Material,List<CombineInstance>>();
        foreach(var r in pivot.GetComponentsInChildren<MeshRenderer>())
        {
            if(handled.Contains(r)||!r.enabled||!r.TryGetComponent<MeshFilter>(out var f)||!f.sharedMesh)continue;handled.Add(r);
            for(int s=0;s<Mathf.Min(f.sharedMesh.subMeshCount,r.sharedMaterials.Length);s++){var m=r.sharedMaterials[s];if(!m)continue;if(!dict.ContainsKey(m))dict[m]=new();dict[m].Add(new CombineInstance{mesh=f.sharedMesh,subMeshIndex=s,transform=pivot.worldToLocalMatrix*r.localToWorldMatrix});}r.enabled=false;
        }
        int n=0;foreach(var item in dict)
        {var mesh=new Mesh{indexFormat=IndexFormat.UInt32,name="HaoLing_G"+group+"_"+n};mesh.CombineMeshes(item.Value.ToArray());string p=Root+"/Geometry/"+mesh.name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(p);if(old){EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);mesh=old;}else AssetDatabase.CreateAsset(mesh,p);n++;var go=new GameObject("Batched articulated armor");go.transform.SetParent(pivot,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=item.Key;handled.Add(renderer);}
    }
    static void Bake(ChallengeBossController boss)
    {
        var target=new GameObject("Pose target");try
        {
            target.transform.position=Vector3.forward*5;boss.PreparePoseBake(target.AddComponent<DemoFighter>());
            var joints=boss.AnimatedJoints;
            for(int skill=0;skill<4;skill++)
            {
                boss.BeginSkill(skill,false);var clip=boss.Skill.animation;foreach(var b in AnimationUtility.GetCurveBindings(clip))AnimationUtility.SetEditorCurve(clip,b,null);
                var curves=new AnimationCurve[joints.Length,4];for(int j=0;j<joints.Length;j++)for(int c=0;c<4;c++)curves[j,c]=new();
                for(int frame=0;frame<=Mathf.RoundToInt(boss.Duration*30);frame++){float t=frame/30f;boss.Pose(t);for(int j=0;j<joints.Length;j++){var q=joints[j].localRotation;curves[j,0].AddKey(t,q.x);curves[j,1].AddKey(t,q.y);curves[j,2].AddKey(t,q.z);curves[j,3].AddKey(t,q.w);}}
                for(int j=0;j<joints.Length;j++)for(int c=0;c<4;c++)AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(AnimationUtility.CalculateTransformPath(joints[j],boss.model),typeof(Transform),"m_LocalRotation."+"xyzw"[c]),curves[j,c]);clip.EnsureQuaternionContinuity();EditorUtility.SetDirty(clip);boss.FinishAction(false);
            }
        }finally{UnityEngine.Object.DestroyImmediate(target);}
    }
    static GameObject BuildMap()
    {
        var root=new GameObject("Venus / Aureole Research Station");
        try
        {
            var metal=Material("Venus graphite alloy",new Color(.105f,.14f,.18f));var floor=Material("Venus titanium decking",new Color(.34f,.39f,.43f));var trim=Material("Venus champagne trim",new Color(.45f,.31f,.13f));var white=Material("Venus ceramic lab cladding",new Color(.61f,.62f,.57f));var amber=Material("Venus amber conduits",new Color(1.5f,.70f,.11f),true);var teal=Material("Venus teal instruments",new Color(.08f,.63f,.75f),true);
            var panels=Material("Venus inset deck panels",new Color(.30f,.35f,.39f));
            var deckTexture=Texture("Venus brushed deck",256,256,(u,v)=>{float noise=Mathf.PerlinNoise(u*95,v*11);float seam=Mathf.Min(Mathf.Min(u,1-u),Mathf.Min(v,1-v));float edge=seam<.025f?.35f:seam<.04f?.8f:1;return new Color(.66f,.71f,.75f)*(edge*(.84f+noise*.16f));});
            floor.SetTexture("_BaseMap",deckTexture);floor.SetFloat("_Metallic",.65f);floor.SetFloat("_Smoothness",.35f);panels.SetTexture("_BaseMap",deckTexture);panels.SetFloat("_Metallic",.5f);EditorUtility.SetDirty(floor);EditorUtility.SetDirty(panels);
            Primitive(root.transform,"Suspended station hull",PrimitiveType.Cylinder,new Vector3(0,-.65f,0),new Vector3(26,.6f,26),metal);
            Primitive(root.transform,"Combat deck",PrimitiveType.Cylinder,new Vector3(0,-.08f,0),new Vector3(25,.08f,25),floor);
            for(int x=-5;x<=5;x++)for(int z=-5;z<=5;z++)
            {
                if(x*x+z*z>30)continue;Vector3 p=new Vector3(x*1.9f,.012f,z*1.9f);
                Primitive(root.transform,"Lab deck panel",PrimitiveType.Cube,p,new Vector3(1.86f,.018f,1.86f),(x+z)%3==0?panels:floor);
                if((x+z)%4==0)Primitive(root.transform,"Panel service stripe",PrimitiveType.Cube,p+new Vector3(.65f,.014f,.4f),new Vector3(.08f,.01f,.45f),trim);
            }
            Arc(root.transform,"Reactor perimeter",11.9f,.035f,amber,.045f);Arc(root.transform,"Landing guidance",6.6f,.04f,trim,.025f);
            for(int i=0;i<24;i++)
            {
                float a=i*Mathf.PI/12;var p=new Vector3(Mathf.Cos(a)*12.1f,.5f,Mathf.Sin(a)*12.1f);
                Primitive(root.transform,"Rail support",PrimitiveType.Cube,p,new Vector3(.10f,1,.10f),metal);
                var rail=Primitive(root.transform,"Safety handrail",PrimitiveType.Cube,p+Vector3.up*.5f,new Vector3(3.15f,.07f,.07f),trim);rail.transform.localRotation=Quaternion.Euler(0,-a*Mathf.Rad2Deg-90,0);
                Primitive(root.transform,"Amber deck beacon",PrimitiveType.Sphere,p-Vector3.up*.28f,Vector3.one*.15f,amber);
            }
            // Raised laboratories and weather towers stay outside the readable combat footprint.
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 p=new Vector3(side*13.8f,0,10.5f);
                Primitive(root.transform,"Atmospheric laboratory foundation",PrimitiveType.Cube,p+Vector3.up*.55f,new Vector3(7,1.1f,8),metal);
                Primitive(root.transform,"Ceramic research module",PrimitiveType.Cube,p+Vector3.up*2.25f,new Vector3(5.8f,3.4f,6.5f),white);
                Primitive(root.transform,"Panoramic observation glass",PrimitiveType.Cube,p+new Vector3(0,2.5f,-3.27f),new Vector3(4.9f,1.3f,.06f),metal);
                for(int j=0;j<4;j++)Primitive(root.transform,"Research telemetry window",PrimitiveType.Cube,p+new Vector3(-1.8f+j*1.2f,2.5f,-3.32f),new Vector3(.95f,.85f,.025f),teal);
                Primitive(root.transform,"Lab roof cap",PrimitiveType.Cube,p+Vector3.up*4.05f,new Vector3(6.4f,.25f,7.1f),trim);
                for(int j=0;j<3;j++)
                {
                    Vector3 tank=p+new Vector3(side*4f,1.5f,-2+j*2);
                    Primitive(root.transform,"Atmospheric sample tank",PrimitiveType.Cylinder,tank,new Vector3(1.3f,1.7f,1.3f),metal);
                    Primitive(root.transform,"Tank indicator",PrimitiveType.Cylinder,tank+Vector3.up*.7f,new Vector3(1.32f,.05f,1.32f),amber);
                }
                for(int k=0;k<7;k++)
                {
                    Primitive(root.transform,"Facade ceramic rib",PrimitiveType.Cube,p+new Vector3(-2.7f+k*.9f,2.2f,-3.4f),new Vector3(.055f,2.7f,.2f),trim);
                    Primitive(root.transform,"Lab cooling louver",PrimitiveType.Cube,p+new Vector3(0,1.15f+k*.11f,-3.43f),new Vector3(4.7f,.035f,.08f),metal);
                }
                for(int k=0;k<4;k++)
                {
                    Vector3 corner=p+new Vector3(k%2==0?-2.8f:2.8f,2.1f,k<2?-3.05f:3.05f);
                    Primitive(root.transform,"Rounded module corner",PrimitiveType.Cylinder,corner,new Vector3(.55f,1.7f,.55f),white);
                }
                var tower=p+new Vector3(-side*2,4,1);Primitive(root.transform,"Weather spire",PrimitiveType.Cylinder,tower+Vector3.up*3,new Vector3(.32f,3,.32f),metal);
                Primitive(root.transform,"Telemetry mast",PrimitiveType.Cylinder,tower+Vector3.up*6,new Vector3(1.7f,.15f,1.7f),trim);Primitive(root.transform,"Mast beacon",PrimitiveType.Sphere,tower+Vector3.up*6.3f,Vector3.one*.3f,teal);
                var antenna=new GameObject("Rotating atmospheric radar");antenna.transform.SetParent(root.transform,false);antenna.transform.position=tower+Vector3.up*5.5f;
                Primitive(antenna.transform,"Radar receiver",PrimitiveType.Cube,Vector3.zero,new Vector3(2.3f,.65f,.13f),white);
                for(int j=0;j<3;j++)Primitive(root.transform,"Cryogenic pipe",PrimitiveType.Cylinder,new Vector3(side*(8+j*.38f),.23f,11),new Vector3(.18f,3,.18f),trim).transform.localRotation=Quaternion.Euler(90,0,0);
            }
            Primitive(root.transform,"Station bridge",PrimitiveType.Cube,new Vector3(0,-.1f,14),new Vector3(22,.4f,3),metal);
            for(int i=0;i<5;i++)
            {
                float x=-8+i*4;Primitive(root.transform,"Distant suspended observation pier",PrimitiveType.Cylinder,new Vector3(x,-4,31),new Vector3(2,7,2),metal);
                Primitive(root.transform,"Cloud research satellite",PrimitiveType.Cube,new Vector3(x,4,31),new Vector3(3.5f,1.2f,4),white);
                Primitive(root.transform,"Satellite navigation strip",PrimitiveType.Cube,new Vector3(x,4.3f,28.95f),new Vector3(2.8f,.1f,.05f),amber);
            }
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6;Vector3 rim=new Vector3(Mathf.Cos(a)*11.8f,-.7f,Mathf.Sin(a)*11.8f);
                var strut=Primitive(root.transform,"Hull exposed support rib",PrimitiveType.Cube,rim,new Vector3(.35f,1.3f,2.1f),trim);strut.transform.localRotation=Quaternion.Euler(0,-a*Mathf.Rad2Deg-90,0);
                Primitive(root.transform,"Hull ventilation recess",PrimitiveType.Cube,rim+Vector3.down*.2f,new Vector3(.4f,.35f,.4f),metal);
            }
            var cloud=CloudMaterial();var random=new System.Random(1082);
            for(int i=0;i<32;i++)
            {
                float a=(float)random.NextDouble()*Mathf.PI*2;float r=15+(float)random.NextDouble()*48;
                var p=new Vector3(Mathf.Cos(a)*r,-4-(float)random.NextDouble()*5,Mathf.Sin(a)*r);
                var quad=Primitive(root.transform,"Sulfur cloud bank",PrimitiveType.Quad,p,new Vector3(22+(float)random.NextDouble()*18,17+(float)random.NextDouble()*17,1),cloud);
                quad.transform.localRotation=Quaternion.Euler(90,0,(float)random.NextDouble()*360);
                var renderer=quad.GetComponent<Renderer>();renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            }
            for(int i=0;i<16;i++)
            {
                float x=-55+i*7f;var q=Primitive(root.transform,"Golden cloud horizon",PrimitiveType.Quad,new Vector3(x,-5+(i%3)*3,35+(i%4)*5),new Vector3(28,18+(i%3)*4,1),cloud);q.transform.localRotation=Quaternion.identity;q.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            }
            // Distant electrical storms, separated from combat telegraphs and outside the platform.
            for(int i=0;i<3;i++)
            {
                var go=new GameObject("Distant lightning "+i);go.transform.SetParent(root.transform,false);var l=go.AddComponent<LineRenderer>();l.sharedMaterial=amber;l.startWidth=.06f;l.endWidth=.02f;l.positionCount=7;
                for(int j=0;j<7;j++)l.SetPosition(j,new Vector3(-30+i*28+(j%2==0?0:1.5f),14-j*3,42+i*2));l.enabled=false;
            }
            BakeStationGeometry(root);
            root.AddComponent<VenusStormAmbience>();
            return PrefabUtility.SaveAsPrefabAsset(root,Root+"/Maps/Venus/Venus Aureole Station.prefab");
        }finally{UnityEngine.Object.DestroyImmediate(root);}
    }
    static void BakeStationGeometry(GameObject root)
    {
        var groups=new Dictionary<Material,List<CombineInstance>>();
        var radars=root.GetComponentsInChildren<Transform>().Where(t=>t.name=="Rotating atmospheric radar").ToArray();
        foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>())
        {
            var material=renderer.sharedMaterial;
            if(!material||material.HasProperty("_Surface")&&material.GetFloat("_Surface")==1||radars.Any(r=>renderer.transform.IsChildOf(r)))continue;
            var filter=renderer.GetComponent<MeshFilter>();if(!filter||!filter.sharedMesh)continue;
            if(!groups.ContainsKey(material))groups[material]=new();
            groups[material].Add(new CombineInstance{mesh=filter.sharedMesh,transform=root.transform.worldToLocalMatrix*renderer.localToWorldMatrix});renderer.enabled=false;
        }
        int index=0;
        foreach(var group in groups)
        {
            var mesh=new Mesh{name="Station Batch "+index,indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(group.Value.ToArray());
            string path=Root+"/Maps/Venus/Station Batch "+index+".asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(saved){EditorUtility.CopySerialized(mesh,saved);UnityEngine.Object.DestroyImmediate(mesh);mesh=saved;EditorUtility.SetDirty(saved);}else AssetDatabase.CreateAsset(mesh,path);
            var go=new GameObject(mesh.name);go.transform.SetParent(root.transform,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=group.Key;index++;
        }
    }
    static GameObject Primitive(Transform parent,string name,PrimitiveType type,Vector3 p,Vector3 scale,Material material)
    {var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=p;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=material;UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());return go;}
    static void Arc(Transform root,string name,float radius,float y,Material mat,float width)
    {var go=new GameObject(name);go.transform.SetParent(root,false);var l=go.AddComponent<LineRenderer>();l.sharedMaterial=mat;l.startWidth=l.endWidth=width;l.loop=true;l.positionCount=128;for(int i=0;i<128;i++){float a=i*Mathf.PI*2/128;l.SetPosition(i,new Vector3(Mathf.Cos(a)*radius,y,Mathf.Sin(a)*radius));}}
    static Texture2D Texture(string name,int width,int height,Func<float,float,Color> color)
    {var tex=new Texture2D(width,height,TextureFormat.RGBA32,false);var pixels=new Color[width*height];for(int y=0;y<height;y++)for(int x=0;x<width;x++)pixels[y*width+x]=color(x/(float)width,y/(float)height);tex.SetPixels(pixels);tex.Apply();string p=Root+"/Textures/"+name+".png";File.WriteAllBytes(p,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);AssetDatabase.ImportAsset(p);return AssetDatabase.LoadAssetAtPath<Texture2D>(p);}
    static Material CloudMaterial()
    {
        var tex=Texture("Venus sulfur vapor",256,256,(u,v)=>{float d=Vector2.Distance(new Vector2(u,v),Vector2.one*.5f)*2;float n=Mathf.PerlinNoise(u*7+12,v*7+8);return new Color(.76f,.55f,.28f,Mathf.Clamp01(1-d)*Mathf.SmoothStep(.18f,.8f,n)*.8f);});
        var m=Material("Venus cloud vapor",Color.white,true);m.SetTexture("_BaseMap",tex);m.SetFloat("_Surface",1);m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);m.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);m.SetFloat("_ZWrite",0);m.SetFloat("_Cull",0);m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.SetOverrideTag("RenderType","Transparent");m.renderQueue=3000;EditorUtility.SetDirty(m);return m;
    }
    static Material BuildSky()
    {
        var tex=Texture("Venus storm panorama",1024,512,(u,v)=>
        {
            // Periodic longitude prevents a visible panorama seam.
            float a=u*Mathf.PI*2,x=Mathf.Cos(a),z=Mathf.Sin(a);float n=0,amp=.58f,f=3;for(int octave=0;octave<5;octave++){n+=Mathf.PerlinNoise(x*f+10+v*2,z*f+v*f*2+19)*amp;f*=2.07f;amp*=.5f;}
            n=Mathf.SmoothStep(.26f,.72f,n);
            Color low=new Color(.045f,.045f,.065f),high=new Color(1,.75f,.36f);float horizon=Mathf.Exp(-Mathf.Pow((v-.52f)*3,2));return Color.Lerp(low,high,Mathf.Clamp01(n*horizon));
        });
        string p=Root+"/Materials/Venus storm sky.mat";var sky=AssetDatabase.LoadAssetAtPath<Material>(p);if(!sky){sky=new Material(Shader.Find("Skybox/Panoramic"));AssetDatabase.CreateAsset(sky,p);}sky.SetTexture("_MainTex",tex);sky.SetFloat("_Exposure",1.1f);EditorUtility.SetDirty(sky);return sky;
    }
    static Sprite CapturePreview()
    {
        var go=new GameObject("Venus preview camera");var cam=go.AddComponent<Camera>();cam.clearFlags=CameraClearFlags.Skybox;cam.farClipPlane=180;cam.fieldOfView=54;cam.transform.position=new Vector3(-17,9,-18);cam.transform.LookAt(new Vector3(1,1.5f,7));var rt=new RenderTexture(1024,576,24);rt.Create();var previous=RenderTexture.active;
        try{RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});RenderTexture.active=rt;var tex=new Texture2D(1024,576,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1024,576),0,0);tex.Apply();string p=Root+"/Data/Venus Preview.png";File.WriteAllBytes(p,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);AssetDatabase.ImportAsset(p);var importer=(TextureImporter)AssetImporter.GetAtPath(p);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.SaveAndReimport();return AssetDatabase.LoadAllAssetsAtPath(p).OfType<Sprite>().FirstOrDefault();}finally{RenderTexture.active=previous;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(go);}
    }
}
