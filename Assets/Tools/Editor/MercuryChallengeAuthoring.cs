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

public static class MercuryChallengeAuthoring
{
    public const string Root="Assets/Game/Features/Challenge";
    public const string ScenePath="Assets/Game/Scenes/Challenge/Challenger_01_Mercury.unity";
    public const string StagePath=Root+"/Data/CH-01 Mercury.asset";
    static readonly string[] Names={"Azure Beam Rifle","Mercury Dash Slash","Cryo-Plasma Surge","BLUE NOVA OVERLOAD"};
    [MenuItem("Gundam/Challenge/Build Map 1 - Mercury")]
    public static void Build()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode first.");
        foreach(string d in new[]{"Data","Prefabs","Animations","Geometry","Materials","Textures","Maps/Mercury"})Directory.CreateDirectory(Root+"/"+d);
        Directory.CreateDirectory("Assets/Game/Scenes/Challenge");Directory.CreateDirectory("Docs/Reports/ChallengeMercury");AssetDatabase.Refresh();
        var def=Load<ChallengeBossDefinition>(Root+"/Data/Blue Flame Boss.asset");
        def.bossId="BlueFlame";def.displayName="BLUE FLAME";def.planetName="MERCURY";def.planetId=0;
        def.maxHP=1600;def.maxArmor=280;def.attack=130;def.defense=95;def.speed=156;def.breakDamage=125;
        def.waveDuration=2.5f;def.beatTargetTime=2;def.skills=new ChallengeSkill[4];
        float[][] factors={new[]{1f},new[]{.7f,.7f},new[]{1.2f},new[]{.7f,.7f,.9f}};
        float[][] times={new[]{.42f},new[]{.8f,1.3f},new[]{.95f},new[]{1.2f,1.7f,2.25f}};
        float[] a={1,.9f,1.2f,1.5f},b={1,1.3f,1.2f,1.6f},duration={1.8f,2.6f,2.5f,4f};int[] cost={0,1,2,5};
        var profile=Load<EnemyProfile>(Root+"/Data/Blue Flame Enemy.asset");profile.role=EnemyProfile.Role.Ranged;profile.hp=1600;profile.armor=280;profile.attack=130;profile.defense=95;profile.speed=156;profile.breakDamage=125;profile.moves=new EnemyProfile.Move[4];
        profile.portrait=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Features/MainMenu/Lobby/Striker/Portraits/BlueFlame.png");
        for(int i=0;i<4;i++)
        {
            string path=Root+"/Animations/BlueFlame_Challenge_"+i+".anim";
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);if(!clip){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,path);}clip.name="BlueFlame_Challenge_"+i;clip.frameRate=30;
            AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(Transform),"m_LocalScale.x"),AnimationCurve.Linear(0,1,duration[i],1));
            var events=new List<AnimationEvent>{new(){time=.02f,functionName="OnChallengeCue",intParameter=(int)EnemyProfile.Cue.Warn},new(){time=duration[i]-.6f,functionName="OnChallengeCue",intParameter=(int)EnemyProfile.Cue.Recover}};
            for(int h=0;h<times[i].Length;h++){events.Add(new(){time=times[i][h]-1/30f,functionName="OnChallengeCue",intParameter=(int)EnemyProfile.Cue.Fire});events.Add(new(){time=times[i][h],functionName="OnChallengeCue",intParameter=(int)EnemyProfile.Cue.Hit});}
            AnimationUtility.SetAnimationEvents(clip,events.OrderBy(e=>e.time).ToArray());
            def.skills[i]=new ChallengeSkill{name=Names[i],burstCost=cost[i],hitMultipliers=factors[i],armorAttackScale=a[i],armorBreakScale=b[i],hitTimes=times[i],animation=clip,duration=duration[i],recovery=.6f,drainBurst=i==2?1:0,speedBuff=i==1?6:0,melee=i==1||i==3,dash=i==1||i==3};
            profile.moves[i]=new EnemyProfile.Move{label=Names[i],hits=times[i].Length,damage=Mathf.RoundToInt(130*factors[i].Sum()),telegraph=times[i][0],recovery=.6f,range=6,armorMultiplier=1,timeline=clip};
            EditorUtility.SetDirty(clip);
        }
        var bossRoot=new GameObject("Blue Flame Challenge Boss");bossRoot.SetActive(false);
        try
        {
            var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/BlueFlame/Prefabs/BlueFlame_Detailed.prefab");
            var visual=(GameObject)PrefabUtility.InstantiatePrefab(source,bossRoot.transform);PrefabUtility.UnpackPrefabInstance(visual,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);visual.name="Blue Flame Visual";
            foreach(var script in visual.GetComponentsInChildren<MonoBehaviour>(true))UnityEngine.Object.DestroyImmediate(script);
            var renderers=visual.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
            float scale=2.65f/bounds.size.y;visual.transform.localScale*=scale;visual.transform.position-=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)*scale;visual.transform.localRotation=Quaternion.Euler(0,180,0);
            var all=visual.GetComponentsInChildren<Transform>(true);
            Transform Find(string text)=>all.FirstOrDefault(t=>t.name.Contains(text));
            var left=Find("07 L / Shoulder");var right=Find("08 R / Shoulder");var torso=Find("01 / Thorax");var leftLeg=Find("05 L / Leg");var rightLeg=Find("06 R / Leg");
            var groups=new[]{left,right,leftLeg,rightLeg,torso,visual.transform};var used=new HashSet<MeshRenderer>();for(int i=0;i<groups.Length;i++)if(groups[i])Combine(groups[i],i,used);
            foreach(var collider in visual.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(collider);
            var fighter=bossRoot.AddComponent<DemoFighter>();fighter.visual=visual.transform;fighter.displayName="BLUE FLAME";fighter.height=2.65f;fighter.lowerImportedArmsAtRest=false;fighter.rightArm=right;fighter.leftArm=left;fighter.torso=torso;fighter.maxHealth=1600;fighter.maxArmor=280;fighter.attack=130;fighter.defense=95;fighter.speed=156;fighter.breakDamage=125;fighter.accent=new Color(.15f,.65f,1);
            var boss=bossRoot.AddComponent<ChallengeBossController>();boss.definition=def;boss.profile=profile;boss.fighter=fighter;boss.model=visual.transform;boss.rightArm=right;boss.leftArm=left;boss.torso=torso;boss.leftLeg=leftLeg;boss.rightLeg=rightLeg;boss.rifleMuzzle=Find("Open muzzle -1");
            var grip=right.GetComponentsInChildren<Transform>().First(t=>t.name=="Hand / articulated knuckles");
            var sword=new GameObject("Azure beam saber");sword.transform.SetParent(grip,false);
            var core=GameObject.CreatePrimitive(PrimitiveType.Cylinder);core.name="Saber core";core.transform.SetParent(sword.transform,false);core.transform.localPosition=new Vector3(0,-1.2f,0);core.transform.localScale=new Vector3(.07f,1.2f,.07f);UnityEngine.Object.DestroyImmediate(core.GetComponent<Collider>());core.GetComponent<Renderer>().sharedMaterial=Material("Azure Saber",new Color(.3f,.85f,1),true);
            boss.bladeBase=new GameObject("Blade origin").transform;boss.bladeBase.SetParent(sword.transform,false);boss.bladeTip=new GameObject("Blade tip").transform;boss.bladeTip.SetParent(sword.transform,false);boss.bladeTip.localPosition=new Vector3(0,-2.4f,0);boss.saber=sword;sword.SetActive(false);
            boss.ai=bossRoot.AddComponent<DeepBossAIController>();boss.presentation=bossRoot.AddComponent<ChallengeSkillVfx>();boss.presentation.boss=boss;
            var brain=bossRoot.AddComponent<EnemyBrain>();brain.profile=profile;brain.fighter=fighter;brain.animatedModel=visual;
            Bake(boss);bossRoot.SetActive(true);profile.prefab=PrefabUtility.SaveAsPrefabAsset(bossRoot,Root+"/Prefabs/Blue Flame Challenge Boss.prefab");
        }
        finally{UnityEngine.Object.DestroyImmediate(bossRoot);}
        EditorUtility.SetDirty(def);EditorUtility.SetDirty(profile);
        var map=BuildMap();
        var stage=Load<StoryStage>(StagePath);stage.stageId="CH-01";stage.locationName="Mercury / Caloris Scar";stage.scenePath=ScenePath;stage.battlefieldPrefab=map;stage.opponents=new[]{profile};stage.challengeBoss=def;stage.creditReward=0;stage.fCoreReward=0;stage.nextStage=null;stage.briefing="Defeat Blue Flame. Time your Dodge or Parry, protect Burst from Cryo-Plasma, and complete the execution rhythm.";EditorUtility.SetDirty(stage);AssetDatabase.SaveAssets();
        if(!File.Exists(ScenePath))AssetDatabase.CopyAsset("Assets/Game/Scenes/Story/Stage_1_3.unity",ScenePath);
        var scene=EditorSceneManager.OpenScene(ScenePath);var controller=UnityEngine.Object.FindAnyObjectByType<StoryBattleController>();var so=new SerializedObject(controller);
        var old=(GameObject)so.FindProperty("battlefield").objectReferenceValue;if(old)UnityEngine.Object.DestroyImmediate(old);
        var field=(GameObject)PrefabUtility.InstantiatePrefab(map,scene);so.FindProperty("battlefield").objectReferenceValue=field;so.FindProperty("stage").objectReferenceValue=stage;
        so.FindProperty("cameraFocus").vector3Value=new Vector3(0,1,0);so.FindProperty("cameraPitchYaw").vector2Value=new Vector2(19,65);so.FindProperty("cameraDistance").floatValue=13.8f;
        var playerSlots=so.FindProperty("playerSlots");var enemySlots=so.FindProperty("opponentSlots");
        for(int i=0;i<3;i++){((Transform)playerSlots.GetArrayElementAtIndex(i).objectReferenceValue).SetPositionAndRotation(new Vector3(-2.8f,0,(i-1)*2.3f),Quaternion.Euler(0,90,0));((Transform)enemySlots.GetArrayElementAtIndex(i).objectReferenceValue).SetPositionAndRotation(new Vector3(2.8f,0,i==0?0:(i-1)*2.3f),Quaternion.Euler(0,-90,0));}
        so.ApplyModifiedPropertiesWithoutUndo();var orbital=controller.GetComponent<GundamGame.Story.Boss.OrbitalStageSetup>();if(orbital)UnityEngine.Object.DestroyImmediate(orbital);
        if(!UnityEngine.Object.FindObjectsByType<Light>().Any(l=>l.type==LightType.Directional))new GameObject("Mercury cold sunlight").AddComponent<Light>().type=LightType.Directional;
        foreach(var light in UnityEngine.Object.FindObjectsByType<Light>())if(light.type==LightType.Directional){light.color=new Color(.67f,.80f,1);light.intensity=2.5f;light.shadows=LightShadows.Soft;light.transform.rotation=Quaternion.Euler(25,-35,0);}
        RenderSettings.fog=true;RenderSettings.fogColor=new Color(.025f,.04f,.075f);RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.0055f;RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.25f,.33f,.48f);RenderSettings.ambientEquatorColor=new Color(.12f,.15f,.23f);RenderSettings.ambientGroundColor=new Color(.045f,.065f,.10f);RenderSettings.skybox=BuildSky();
        var preview=CapturePreview();stage=AssetDatabase.LoadAssetAtPath<StoryStage>(StagePath);stage.thumbnail=preview;
        so=new SerializedObject(controller);so.FindProperty("stage").objectReferenceValue=stage;so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(stage);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        var build=EditorBuildSettings.scenes.ToList();if(!build.Any(s=>s.path==ScenePath))build.Add(new EditorBuildSettingsScene(ScenePath,true));EditorBuildSettings.scenes=build.ToArray();
        var lobby=EditorSceneManager.OpenScene(StoryStage.LobbyScenePath);var battle=UnityEngine.Object.FindAnyObjectByType<GundamLobby.BattleController>();
        var flow=UnityEngine.Object.FindAnyObjectByType<ChallengeSelectionUI>();if(!flow)flow=new GameObject("Challenge Mode Flow").AddComponent<ChallengeSelectionUI>();flow.mercuryStage=AssetDatabase.LoadAssetAtPath<StoryStage>(StagePath);battle.challengeFlow=flow;EditorSceneManager.MarkSceneDirty(lobby);EditorSceneManager.SaveScene(lobby);
        AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(ScenePath);Debug.Log("MERCURY_CHALLENGE_AUTHORING_PASS");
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
        {var mesh=new Mesh{indexFormat=IndexFormat.UInt32,name="BlueFlame_G"+group+"_"+n};mesh.CombineMeshes(item.Value.ToArray());string p=Root+"/Geometry/"+mesh.name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(p);if(old){EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);mesh=old;}else AssetDatabase.CreateAsset(mesh,p);n++;var go=new GameObject("Batched articulated armor");go.transform.SetParent(pivot,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=item.Key;}
    }
    static void Bake(ChallengeBossController boss)
    {
        var target=new GameObject("Pose target");try
        {
            target.transform.position=Vector3.forward*5;boss.PreparePoseBake(target.AddComponent<DemoFighter>());
            var joints=new[]{boss.rightArm,boss.leftArm,boss.torso,boss.rightLeg,boss.leftLeg}.Where(t=>t).ToArray();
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
        var root=new GameObject("Mercury / Caloris Scar");var random=new System.Random(704);
        try
        {
            var data=AssetDatabase.LoadAssetAtPath<TerrainData>(Root+"/Maps/Mercury/Caloris Terrain.asset");if(!data){data=new TerrainData();AssetDatabase.CreateAsset(data,Root+"/Maps/Mercury/Caloris Terrain.asset");}data.heightmapResolution=257;data.size=new Vector3(120,12,120);
            var craters=new List<Vector3>();for(int i=0;i<22;i++){float x=(float)random.NextDouble()*104+8,z=(float)random.NextDouble()*104+8;if(Vector2.Distance(new Vector2(x,z),new Vector2(60,60))<13){i--;continue;}craters.Add(new Vector3(x,z,2+(float)random.NextDouble()*5));}
            float[,] height=new float[257,257];for(int z=0;z<257;z++)for(int x=0;x<257;x++)
            {
                float wx=x/256f*120,wz=z/256f*120;float h=1/6f+Mathf.PerlinNoise(wx*.055f,wz*.055f)*.075f+Mathf.PerlinNoise(wx*.4f,wz*.4f)*.009f;
                foreach(var crater in craters){float d=Vector2.Distance(new Vector2(wx,wz),new Vector2(crater.x,crater.y))/crater.z;h+=Mathf.Exp(-Mathf.Pow((d-1)*6,2))*.045f;if(d<1)h-=.10f*(1-d*d);}
                float center=Vector2.Distance(new Vector2(wx,wz),new Vector2(60,60));height[z,x]=Mathf.Clamp01(Mathf.Lerp(1/6f,h,Mathf.SmoothStep(0,1,Mathf.InverseLerp(6,11,center))));
            }data.SetHeights(0,0,height);
            var tex=Texture("Mercury regolith",512,(x,y)=>{float n=Mathf.PerlinNoise(x*.08f,y*.08f)*.6f+Mathf.PerlinNoise(x*.39f,y*.39f)*.4f;return Color.Lerp(new Color(.11f,.13f,.17f),new Color(.39f,.41f,.45f),n);});
            string layerPath=Root+"/Maps/Mercury/Regolith.terrainlayer";var layer=AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);if(!layer){layer=new TerrainLayer();AssetDatabase.CreateAsset(layer,layerPath);}layer.diffuseTexture=tex;layer.tileSize=new Vector2(9,9);layer.smoothness=.1f;data.terrainLayers=new[]{layer};EditorUtility.SetDirty(layer);EditorUtility.SetDirty(data);
            var terrain=Terrain.CreateTerrainGameObject(data);terrain.name="Crater terrain";terrain.transform.SetParent(root.transform,false);terrain.transform.localPosition=new Vector3(-60,-2,-60);terrain.GetComponent<Terrain>().materialTemplate=TerrainMaterial();terrain.layer=2;
            var rockMat=Material("Cold basalt",new Color(.17f,.21f,.29f));rockMat.SetTexture("_BaseMap",tex);
            Mesh rock=RockMesh();for(int i=0;i<65;i++)
            {
                float angle=(float)random.NextDouble()*Mathf.PI*2,radius=9+(float)random.NextDouble()*38;Vector3 p=new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius);p.y=terrain.GetComponent<Terrain>().SampleHeight(p)-2;
                var go=new GameObject("Basalt ejecta "+i);go.transform.SetParent(root.transform,false);go.transform.position=p;go.transform.rotation=Quaternion.Euler(0,(float)random.NextDouble()*360,0);float size=.5f+(float)random.NextDouble()*3;go.transform.localScale=new Vector3(size,size*(.5f+(float)random.NextDouble()),size*.8f);go.AddComponent<MeshFilter>().sharedMesh=rock;go.AddComponent<MeshRenderer>().sharedMaterial=rockMat;
            }
            var accent=Material("Survey beacon light",new Color(.05f,.65f,1),true);var dark=Material("Survey beacon metal",new Color(.055f,.075f,.11f));
            for(int i=0;i<6;i++)
            {
                float angle=i*Mathf.PI/3;Vector3 p=new Vector3(Mathf.Cos(angle)*7.5f,.18f,Mathf.Sin(angle)*7.5f);
                Primitive(root.transform,"Survey beacon",PrimitiveType.Cylinder,p,new Vector3(.15f,.3f,.15f),dark);
                Primitive(root.transform,"Beacon cyan lens",PrimitiveType.Sphere,p+Vector3.up*.32f,Vector3.one*.22f,accent);
            }
            return PrefabUtility.SaveAsPrefabAsset(root,Root+"/Maps/Mercury/Mercury Caloris Arena.prefab");
        }finally{UnityEngine.Object.DestroyImmediate(root);}
    }
    static Material TerrainMaterial(){string p=Root+"/Materials/Mercury terrain.mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit"));AssetDatabase.CreateAsset(m,p);}return m;}
    static Texture2D Texture(string name,int size,Func<int,int,Color> color)
    {var texture=new Texture2D(size,size,TextureFormat.RGB24,false);var pixels=new Color[size*size];for(int y=0;y<size;y++)for(int x=0;x<size;x++)pixels[y*size+x]=color(x,y);texture.SetPixels(pixels);texture.Apply();string p=Root+"/Textures/"+name+".png";File.WriteAllBytes(p,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(p);return AssetDatabase.LoadAssetAtPath<Texture2D>(p);}
    static Material BuildSky()
    {
        var random=new System.Random(234);var tex=new Texture2D(1024,512,TextureFormat.RGB24,false);var colors=Enumerable.Repeat(new Color(.004f,.008f,.018f),1024*512).ToArray();for(int i=0;i<1600;i++){int x=random.Next(1024),y=random.Next(512);float value=.15f+(float)random.NextDouble()*.7f;colors[y*1024+x]=new Color(value*.8f,value*.9f,value);}tex.SetPixels(colors);tex.Apply();string p=Root+"/Textures/Mercury starfield.png";File.WriteAllBytes(p,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);AssetDatabase.ImportAsset(p);var sky=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/Mercury sky.mat");if(!sky){sky=new Material(Shader.Find("Skybox/Panoramic"));AssetDatabase.CreateAsset(sky,Root+"/Materials/Mercury sky.mat");}sky.SetTexture("_MainTex",AssetDatabase.LoadAssetAtPath<Texture2D>(p));sky.SetFloat("_Exposure",1);EditorUtility.SetDirty(sky);return sky;
    }
    static Mesh RockMesh()
    {
        string p=Root+"/Maps/Mercury/Basalt ejecta.asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(p);if(old)return old;
        int rings=10,segments=15;var vertices=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
        for(int y=0;y<=rings;y++)for(int x=0;x<=segments;x++){float a=x/(float)segments*Mathf.PI*2,b=y/(float)rings*Mathf.PI;Vector3 v=new Vector3(Mathf.Sin(b)*Mathf.Cos(a),Mathf.Cos(b),Mathf.Sin(b)*Mathf.Sin(a));v*=.7f+Mathf.PerlinNoise(v.x*3+7,v.z*3+4)*.45f;vertices.Add(v);uv.Add(new Vector2(x/(float)segments,y/(float)rings));}
        for(int y=0;y<rings;y++)for(int x=0;x<segments;x++){int a=y*(segments+1)+x,b=a+segments+1;tris.AddRange(new[]{a,a+1,b,a+1,b+1,b});}
        var mesh=new Mesh{name="Basalt ejecta"};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,p);return mesh;
    }
    static void Primitive(Transform parent,string name,PrimitiveType type,Vector3 p,Vector3 scale,Material material)
    {var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=p;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=material;UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());}
    static Sprite CapturePreview()
    {
        var go=new GameObject("Mercury preview camera");var cam=go.AddComponent<Camera>();cam.clearFlags=CameraClearFlags.Skybox;cam.farClipPlane=180;cam.fieldOfView=48;cam.transform.position=new Vector3(-9,6,-12);cam.transform.LookAt(new Vector3(1,0,4));var rt=new RenderTexture(1024,576,24);rt.Create();var previous=RenderTexture.active;
        try{RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});RenderTexture.active=rt;var tex=new Texture2D(1024,576,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1024,576),0,0);tex.Apply();string p=Root+"/Data/Mercury Preview.png";File.WriteAllBytes(p,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);AssetDatabase.ImportAsset(p);var importer=(TextureImporter)AssetImporter.GetAtPath(p);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.SaveAndReimport();return AssetDatabase.LoadAllAssetsAtPath(p).OfType<Sprite>().FirstOrDefault();}finally{RenderTexture.active=previous;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(go);}
    }
}
