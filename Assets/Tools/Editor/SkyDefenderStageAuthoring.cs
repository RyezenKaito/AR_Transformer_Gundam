using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using GundamGame.CombatDemo;
using GundamGame.Story;
using GundamGame.Story.Boss;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;

public static class SkyDefenderStageAuthoring
{
    public const string Root="Assets/Game/Features/Story/Boss";
    public const string ScenePath="Assets/Game/Scenes/Story/Stage_1_3.unity";
    const string MapRoot="Assets/Game/Features/Story/Maps/OrbitalFrontierImport";
    static readonly string[] Names={"Twin Beam Volley","Aero-Wing Slash Dash","Sky Funnel Barrage","Aegis Wing Guard","Celestial Judgment"};
    [MenuItem("Gundam/Story/Build Stage 1-3 Sky Defender")]
    public static void Build()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode before building.");
        Directory.CreateDirectory(Root+"/Data");Directory.CreateDirectory(Root+"/Prefabs");Directory.CreateDirectory(Root+"/Animations");Directory.CreateDirectory(Root+"/Geometry");
        AssetDatabase.Refresh();
        var settings=LoadOrCreate<SkyDefenderSettings>(Root+"/Data/Sky Defender Settings.asset");
        var profile=LoadOrCreate<EnemyProfile>(Root+"/Data/Sky Defender Enemy.asset");
        profile.role=EnemyProfile.Role.Ranged;profile.hp=settings.maxHP;profile.armor=settings.maxShield;profile.attack=settings.attack;profile.defense=settings.defense;profile.speed=settings.speed;profile.breakDamage=55;
        var catalog=AssetDatabase.LoadAssetAtPath<GundamLobby.StrikerCatalog>("Assets/Game/Features/MainMenu/Lobby/Striker/StrikerCatalog.asset");
        profile.portrait=catalog.units.First(u=>u.id=="SkyDefender").CardPortrait;
        profile.moves=new EnemyProfile.Move[5];
        float[] lengths={2.2f,2.2f,4.5f,3.5f,5.6f},starts={.6f,.8f,1.2f,2.9f,2f},recoveries={.5f,1f,.8f,.6f,1.8f};
        int[] hits={3,1,4,1,3},damage={540,450,560,350,850},cooldowns={0,1,2,3,4};
        for(int i=0;i<5;i++)
        {
            string path=Root+"/Animations/SkyDefender_"+i+".anim";
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if(!clip){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,path);}
            clip.frameRate=30;clip.name="SkyDefender_"+i;
            // Establish duration first. Real joint curves are baked at 30 FPS below.
            var curve=AnimationCurve.Linear(0,1,lengths[i],1);
            AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(Transform),"m_LocalScale.x"),curve);
            var events=new List<AnimationEvent>{new(){time=.05f,functionName="OnBossCue",intParameter=(int)EnemyProfile.Cue.Warn},new(){time=lengths[i]-recoveries[i],functionName="OnBossCue",intParameter=(int)EnemyProfile.Cue.Recover}};
            if(i==3)events.Add(new AnimationEvent{time=.4f,functionName="OnBossCue",intParameter=(int)EnemyProfile.Cue.Guard});
            for(int k=0;k<hits[i];k++)
            {float t=starts[i]+k*(i==2?.32f:i==0?.16f:.24f);events.Add(new AnimationEvent{time=t-.025f,functionName="OnBossCue",intParameter=(int)EnemyProfile.Cue.Fire});events.Add(new AnimationEvent{time=t,functionName="OnBossCue",intParameter=(int)EnemyProfile.Cue.Hit});}
            AnimationUtility.SetAnimationEvents(clip,events.OrderBy(e=>e.time).ToArray());EditorUtility.SetDirty(clip);
            profile.moves[i]=new EnemyProfile.Move{label=Names[i],hits=hits[i],damage=damage[i],cooldownTurns=cooldowns[i],range=5,telegraph=starts[i],recovery=recoveries[i],armorMultiplier=i==4?1.8f:.65f,timeline=clip};
        }
        var root=new GameObject("Sky Defender Boss");root.SetActive(false);
        try
        {
            var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/SkyDefender/Prefabs/SkyDefender_Detailed.prefab");
            var model=(GameObject)PrefabUtility.InstantiatePrefab(source,root.transform);
            PrefabUtility.UnpackPrefabInstance(model,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            model.name="Sky Defender Visual";model.transform.localPosition=Vector3.zero;
            var renderers=model.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
            model.transform.localScale*=2.6f/Mathf.Max(.1f,bounds.size.y);
            model.transform.position-=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)*model.transform.localScale.x;
            // Authored Sky Defender faces -Z; normalize the boss wrapper to gameplay +Z.
            model.transform.localRotation=Quaternion.Euler(0,180,0);
            Transform Find(string n)=>model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==n);
            var right=Find("06 R shoulder gimbal");var left=Find("06 L shoulder gimbal");var torso=Find("03 Thorax armored core");
            var wings=model.GetComponentsInChildren<Transform>().Where(t=>t.name.Contains("detachable blade binder")).ToArray();
            var groups=new List<Transform>();if(right)groups.Add(right);if(left)groups.Add(left);groups.AddRange(wings);groups.Add(model.transform);
            var combined=new HashSet<MeshRenderer>();
            for(int i=0;i<groups.Count;i++)Combine(groups[i],i,combined);
            foreach(var col in model.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(col);
            var f=root.AddComponent<DemoFighter>();f.displayName="SKY DEFENDER";f.visual=model.transform;f.rightArm=right;f.leftArm=left;f.torso=torso;f.lowerImportedArmsAtRest=false;
            f.maxHealth=settings.maxHP;f.maxArmor=settings.maxShield;f.attack=settings.attack;f.defense=settings.defense;f.speed=settings.speed;f.breakDamage=55;f.height=2.6f;f.accent=new Color(.6f,.25f,1);
            var boss=root.AddComponent<SkyDefenderBoss>();boss.settings=settings;boss.fighter=f;boss.profile=profile;boss.model=model.transform;boss.rightArm=right;boss.leftArm=left;boss.torso=torso;boss.wings=wings;
            boss.presentation=root.AddComponent<SkyBossPresentation>();boss.presentation.boss=boss;
            boss.presentation.muzzles=new[]{Find("R wrist and segmented fingers"),Find("L wrist and segmented fingers")}.Where(t=>t).ToArray();
            var brain=root.AddComponent<EnemyBrain>();brain.profile=profile;brain.fighter=f;brain.animatedModel=model;
            BakePoses(boss,profile);
            root.SetActive(true);profile.prefab=PrefabUtility.SaveAsPrefabAsset(root,Root+"/Prefabs/Sky Defender Boss.prefab");
        }
        finally{UnityEngine.Object.DestroyImmediate(root);}
        EditorUtility.SetDirty(profile);EditorUtility.SetDirty(settings);
        var map=AssetDatabase.LoadAssetAtPath<GameObject>(MapRoot+"/Environments/OrbitalFrontier/Prefabs/OrbitalFrontier_Battlefield.prefab");
        if(!map)throw new InvalidOperationException("Orbital Frontier prefab missing.");
        foreach(string g in AssetDatabase.FindAssets("t:Material",new[]{MapRoot}))
        {
            var m=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));
            if(!m.shader||m.shader.name=="Hidden/InternalErrorShader")
            {var old=m.GetTexture("_MainTex");m.shader=Shader.Find("Universal Render Pipeline/Lit");if(old)m.SetTexture("_BaseMap",old);EditorUtility.SetDirty(m);}
        }
        var stage=LoadOrCreate<StoryStage>("Assets/Game/Features/Story/Data/Chapter 1 1-3.asset");stage.stageId="1-3";stage.locationName="Orbital Frontier";stage.scenePath=ScenePath;stage.battlefieldPrefab=map;
        stage.opponents=new[]{profile};stage.creditReward=3500;stage.fCoreReward=6;stage.briefing="Defeat Sky Defender in orbit. Break the Aegis shield and survive Overdrive.";stage.nextStage=null;
        string thumb=Root+"/Data/Orbital Preview.png";
        if(!File.Exists(thumb))File.Copy("Clone/MAP/Assets/Environments/OrbitalFrontier/Documentation/Review/Orbital_Gameplay.png",thumb);
        AssetDatabase.ImportAsset(thumb);var importer=(TextureImporter)AssetImporter.GetAtPath(thumb);importer.textureType=TextureImporterType.Sprite;importer.maxTextureSize=1024;importer.SaveAndReimport();stage.thumbnail=AssetDatabase.LoadAssetAtPath<Sprite>(thumb);
        var second=AssetDatabase.LoadAssetAtPath<StoryStage>("Assets/Game/Features/Story/Data/Chapter 1 1-2.asset");second.nextStage=stage;EditorUtility.SetDirty(second);EditorUtility.SetDirty(stage);AssetDatabase.SaveAssets();
        var active=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(active.isDirty)EditorSceneManager.SaveScene(active);
        if(!File.Exists(ScenePath)){AssetDatabase.CopyAsset("Assets/Game/Scenes/Story/Stage_1_2.unity",ScenePath);AssetDatabase.Refresh();}
        var scene=EditorSceneManager.OpenScene(ScenePath);
        var controller=UnityEngine.Object.FindAnyObjectByType<StoryBattleController>();var so=new SerializedObject(controller);
        var oldField=(GameObject)so.FindProperty("battlefield").objectReferenceValue;
        if(oldField)UnityEngine.Object.DestroyImmediate(oldField);
        so.FindProperty("stage").objectReferenceValue=stage;
        var field=(GameObject)PrefabUtility.InstantiatePrefab(map,scene);field.name="Orbital Frontier Battlefield";
        foreach(var collider in field.GetComponentsInChildren<Collider>(true))collider.enabled=false;
        foreach(var t in field.GetComponentsInChildren<Transform>(true))t.gameObject.layer=2;
        so.FindProperty("battlefield").objectReferenceValue=field;
        var ps=so.FindProperty("playerSlots");var es=so.FindProperty("opponentSlots");
        for(int i=0;i<3;i++)
        {
            var player=(Transform)ps.GetArrayElementAtIndex(i).objectReferenceValue;player.SetPositionAndRotation(new Vector3(-2.7f,0,(i-1)*2.3f),Quaternion.Euler(0,90,0));
            var enemy=(Transform)es.GetArrayElementAtIndex(i).objectReferenceValue;enemy.SetPositionAndRotation(new Vector3(2.8f,0,(i-1)*2.5f),Quaternion.Euler(0,-90,0));
        }
        // One boss occupies the center slot; two unused formation anchors remain available.
        ((Transform)es.GetArrayElementAtIndex(0).objectReferenceValue).position=new Vector3(2.8f,0,0);
        so.FindProperty("cameraFocus").vector3Value=new Vector3(0,1.0f,0);so.FindProperty("cameraPitchYaw").vector2Value=new Vector2(18,65);so.FindProperty("cameraDistance").floatValue=13.8f;
        so.ApplyModifiedPropertiesWithoutUndo();
        foreach(var light in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None)){light.color=new Color(.65f,.77f,1);light.intensity=1.5f;}
        RenderSettings.fog=false;RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.3f,.34f,.5f);RenderSettings.ambientEquatorColor=new Color(.15f,.2f,.3f);RenderSettings.ambientGroundColor=new Color(.08f,.09f,.15f);
        var sky=AssetDatabase.FindAssets("t:Material",new[]{MapRoot}).Select(g=>AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g))).FirstOrDefault(m=>m.shader&&m.shader.name.StartsWith("Skybox/"));
        if(sky)RenderSettings.skybox=sky;
        var stageConfig=controller.gameObject.GetComponent<OrbitalStageSetup>()??controller.gameObject.AddComponent<OrbitalStageSetup>();stageConfig.farClip=8000;
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        var build=EditorBuildSettings.scenes.ToList();if(!build.Any(s=>s.path==ScenePath))build.Add(new EditorBuildSettingsScene(ScenePath,true));EditorBuildSettings.scenes=build.ToArray();
        AssetDatabase.SaveAssets();Directory.CreateDirectory("Docs/Reports/Stage13");
        File.WriteAllText("Docs/Reports/Stage13/Authoring.txt","Stage 1-3 authored. Orbital Frontier dependency import, Sky Defender boss prefab, 5 event timelines, Settings SO, Stage data, next-stage chain and build scene.\n");
        Debug.Log("STAGE_1_3_BUILD_PASS");
    }
    static T LoadOrCreate<T>(string path) where T:ScriptableObject
    {var asset=AssetDatabase.LoadAssetAtPath<T>(path);if(!asset){asset=ScriptableObject.CreateInstance<T>();AssetDatabase.CreateAsset(asset,path);}return asset;}
    static void BakePoses(SkyDefenderBoss boss,EnemyProfile profile)
    {
        var dummy=new GameObject("Pose bake target");
        try
        {
            dummy.transform.position=boss.transform.position+Vector3.forward*5;
            var target=dummy.AddComponent<DemoFighter>();boss.PreparePoseBake(target);
            var joints=new[]{boss.rightArm,boss.leftArm,boss.torso}.Concat(boss.wings).Where(t=>t).ToArray();
            for(int skill=0;skill<profile.moves.Length;skill++)
            {
                boss.BeginSkill(skill);var clip=profile.moves[skill].timeline;float length=clip.length;
                foreach(var binding in AnimationUtility.GetCurveBindings(clip))AnimationUtility.SetEditorCurve(clip,binding,null);
                var curves=new AnimationCurve[joints.Length,4];
                for(int j=0;j<joints.Length;j++)for(int c=0;c<4;c++)curves[j,c]=new AnimationCurve();
                int frames=Mathf.RoundToInt(length*30);
                for(int frame=0;frame<=frames;frame++)
                {
                    float t=frame/30f;boss.Pose(t);
                    for(int j=0;j<joints.Length;j++)
                    {Quaternion q=joints[j].localRotation;curves[j,0].AddKey(t,q.x);curves[j,1].AddKey(t,q.y);curves[j,2].AddKey(t,q.z);curves[j,3].AddKey(t,q.w);}
                }
                for(int j=0;j<joints.Length;j++)for(int c=0;c<4;c++)
                    AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(AnimationUtility.CalculateTransformPath(joints[j],boss.model),typeof(Transform),"m_LocalRotation."+"xyzw"[c]),curves[j,c]);
                clip.EnsureQuaternionContinuity();EditorUtility.SetDirty(clip);boss.FinishAction(false);
            }
        }
        finally{UnityEngine.Object.DestroyImmediate(dummy);}
    }
    static void Combine(Transform pivot,int group,HashSet<MeshRenderer> handled)
    {
        var groups=new Dictionary<Material,List<CombineInstance>>();
        foreach(var r in pivot.GetComponentsInChildren<MeshRenderer>())
        {
            if(handled.Contains(r)||!r.TryGetComponent<MeshFilter>(out var filter)||!filter.sharedMesh)continue;
            handled.Add(r);
            var mesh=filter.sharedMesh;
            for(int s=0;s<Mathf.Min(mesh.subMeshCount,r.sharedMaterials.Length);s++)
            {var m=r.sharedMaterials[s];if(!m)continue;if(!groups.ContainsKey(m))groups[m]=new List<CombineInstance>();groups[m].Add(new CombineInstance{mesh=mesh,subMeshIndex=s,transform=pivot.worldToLocalMatrix*r.localToWorldMatrix});}
            r.enabled=false;
        }
        int index=0;
        foreach(var pair in groups)
        {
            var mesh=new Mesh{indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(pair.Value.ToArray(),true,true);mesh.RecalculateBounds();
            string path=Root+"/Geometry/Group_"+group+"_"+index+++".asset";
            mesh.name=Path.GetFileNameWithoutExtension(path);
            var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old){EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);mesh=old;}else AssetDatabase.CreateAsset(mesh,path);
            var obj=new GameObject("Batched armor");obj.transform.SetParent(pivot,false);obj.AddComponent<MeshFilter>().sharedMesh=mesh;obj.AddComponent<MeshRenderer>().sharedMaterial=pair.Key;
        }
    }
}
