using System;using System.IO;using System.Linq;using System.Collections.Generic;
using UnityEngine;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using UnityEditor;using UnityEditor.SceneManagement;
using GundamGame.Challenge;using GundamGame.CombatDemo;using GundamGame.Story;
public static partial class PlanetChallengeAuthoring
{
 public const string Root="Assets/Game/Features/Challenge";
 public static readonly string[] Planets={"Mercury","Venus","Mars","Jupiter","Saturn"};
 public static readonly string[] BossIds={"BlueFlame","HaoLing","Kamiki","Justice","FullArmorUnicorn"};
 public static string ScenePath(int p)=>"Assets/Game/Scenes/Challenge/Challenger_0"+(p+1)+"_"+Planets[p]+".unity";
 public static string StagePath(int p)=>Root+"/Data/CH-0"+(p+1)+" "+Planets[p]+".asset";
 public static string DefPath(int p)=>Root+"/Data/"+BossIds[p]+" Boss.asset";
 static readonly Color[] Tints={Color.cyan,Color.yellow,new Color(1,.25f,.055f),new Color(.25f,1,.62f),new Color(.25f,.95f,1)};
 [MenuItem("Gundam/Challenge/Build Maps 3 - 5")]
 public static void BuildAll(){for(int p=2;p<5;p++)Build(p);FinalizeWeaponSockets();for(int p=2;p<5;p++)CapturePortrait(p);LinkFlow();Debug.Log("CHALLENGE_REMAINING_AUTHORING_PASS");}
 public static void Build(int p)
 {
  if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode");
  foreach(string d in new[]{"Data","Animations","Prefabs","Geometry","Materials","Textures","Maps/"+Planets[p]})Directory.CreateDirectory(Root+"/"+d);
  Directory.CreateDirectory("Docs/Reports/Challenge"+Planets[p]);AssetDatabase.Refresh();
  int[][] stats={new[]{2100,340,158,105,154,145},new[]{2450,450,152,135,155,150},new[]{3000,550,170,145,159,165}};var st=stats[p-2];
  var def=Load<ChallengeBossDefinition>(DefPath(p));def.bossId=BossIds[p];def.displayName=p==2?"KAMIKI BURNING":p==3?"JUSTICE GUNDAM":"FULL ARMOR UNICORN";def.planetId=p;def.planetName=Planets[p].ToUpperInvariant();def.visualStyle=(ChallengeVisualStyle)p;def.maxHP=st[0];def.maxArmor=st[1];def.attack=st[2];def.defense=st[3];def.speed=st[4];def.breakDamage=st[5];
  var profile=Load<EnemyProfile>(Root+"/Data/"+BossIds[p]+" Enemy.asset");profile.hp=st[0];profile.armor=st[1];profile.attack=st[2];profile.defense=st[3];profile.speed=st[4];profile.breakDamage=st[5];profile.role=p==2?EnemyProfile.Role.Melee:EnemyProfile.Role.Ranged;
  profile.portrait=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Features/MainMenu/Lobby/Striker/Portraits/"+(p==2?"Kamiki":p==3?"Justice":"Unicorn")+".png");
  string[][] names={new[]{"Jigen Haoh Jab","Flame Kick Combo","Crimson Aura Ignition","HOUOU HAOH-KEN"},new[]{"Lupus Beam Rifle","Fatum-00 Twin Assault","Lacerta Twin Saber","METEOR JUSTICE SALVO"},new[]{"Gatling & Beam Magnum","Hyper Bazooka Barrage","Triple Shield Funnel Guard","RAINBOW PSYCHO-FIELD ANNIHILATION"}};
  float[][][] mult={new[]{new[]{1.05f},new[]{.75f,.75f},new[]{1.35f},new[]{2.5f}},new[]{new[]{1f},new[]{.65f,.75f},new[]{1.3f},new[]{.6f,.8f,1f}},new[]{new[]{.25f,.25f,.6f},new[]{.625f,.625f},new[]{1.1f},new[]{.65f,.65f,.65f,.65f}}};
  float[][][] times={new[]{new[]{.8f},new[]{.8f,1.4f},new[]{1.3f},new[]{1.8f}},new[]{new[]{.7f},new[]{.7f,1.5f},new[]{1.1f},new[]{1.3f,1.9f,2.5f}},new[]{new[]{.6f,.9f,1.3f},new[]{1f,1.7f},new[]{1.2f},new[]{1.3f,1.8f,2.3f,2.8f}}};
  float[][] a={new[]{1f,.9f,1.2f,1.7f},new[]{1f,1.1f,1.2f,1.6f},new[]{1.1f,.9f,1.1f,1.8f}};float[][] b={new[]{1.2f,1.5f,1.6f,2f},new[]{1f,1.3f,1.4f,1.8f},new[]{1.2f,1.7f,1.3f,2f}};
  def.skills=new ChallengeSkill[4];profile.moves=new EnemyProfile.Move[4];
  for(int i=0;i<4;i++)
  {
   float duration=times[p-2][i][^1]+1.1f;var clip=LoadClip(Root+"/Animations/"+BossIds[p]+"_Challenge_"+i+".anim");clip.frameRate=30;
   var events=new List<AnimationEvent>{new(){time=1/30f,functionName="OnChallengeCue",intParameter=(int)EnemyProfile.Cue.Warn},new(){time=duration-.6f,functionName="OnChallengeCue",intParameter=(int)EnemyProfile.Cue.Recover}};
   foreach(float t in times[p-2][i]){events.Add(new(){time=t-(p==4&&i==1?.3f:1/30f),functionName="OnChallengeCue",intParameter=(int)EnemyProfile.Cue.Fire});events.Add(new(){time=t,functionName="OnChallengeCue",intParameter=(int)EnemyProfile.Cue.Hit});}AnimationUtility.SetAnimationEvents(clip,events.OrderBy(e=>e.time).ToArray());
   def.skills[i]=new ChallengeSkill{name=names[p-2][i],burstCost=new[]{0,1,2,5}[i],hitMultipliers=mult[p-2][i],hitTimes=times[p-2][i],armorAttackScale=a[p-2][i],armorBreakScale=b[p-2][i],duration=duration,recovery=.6f,animation=clip,color=Tints[p],dash=p==2||p==3&&(i==1||i==2),melee=p==2||p==3&&i>0,attackScale=p==2&&i==2?1.2f:1,burstOnArmorBreak=p==3&&i==2?1:0,restoreArmor=p==4&&i==2?140:0,defenseBuff=p==4&&i==2?15:0,restoreArmorOnWarn=p==4&&i==2,dashImpactIndex=p==3&&i==1?1:0,dashStartTime=p==3&&i==1?.85f:.15f};
   profile.moves[i]=new EnemyProfile.Move{label=names[p-2][i],hits=mult[p-2][i].Length,damage=Mathf.RoundToInt(st[2]*mult[p-2][i].Sum()),telegraph=times[p-2][i][0],recovery=.6f,range=10,timeline=clip,armorMultiplier=1};EditorUtility.SetDirty(clip);
  }
  var root=new GameObject(def.displayName+" Challenge Boss");root.SetActive(false);
  try
  {
   var fighter=root.AddComponent<DemoFighter>();fighter.displayName=def.displayName;fighter.height=2.85f;fighter.maxHealth=st[0];fighter.maxArmor=st[1];fighter.attack=st[2];fighter.defense=st[3];fighter.speed=st[4];fighter.breakDamage=st[5];fighter.accent=Tints[p];fighter.lowerImportedArmsAtRest=false;
   var boss=root.AddComponent<ChallengeBossController>();boss.fighter=fighter;boss.profile=profile;boss.definition=def;
   if(p==3)JusticeRig(root,boss);else RigidRig(root,boss,p);
   fighter.visual=boss.model;fighter.rightArm=boss.rightArm;fighter.leftArm=boss.leftArm;fighter.torso=boss.torso;boss.clashGrip=boss.rightHand;if(!boss.rifleMuzzle)boss.rifleMuzzle=boss.rightHand;fighter.muzzle=boss.rifleMuzzle;
   boss.ai=root.AddComponent<DeepBossAIController>();boss.presentation=root.AddComponent<ChallengeSkillVfx>();boss.presentation.boss=boss;var brain=root.AddComponent<EnemyBrain>();brain.profile=profile;brain.fighter=fighter;brain.animatedModel=boss.model.gameObject;
   Bake(boss);root.SetActive(true);profile.prefab=PrefabUtility.SaveAsPrefabAsset(root,Root+"/Prefabs/"+BossIds[p]+" Challenge Boss.prefab");
  }finally{UnityEngine.Object.DestroyImmediate(root);}
  EditorUtility.SetDirty(def);EditorUtility.SetDirty(profile);AssetDatabase.SaveAssets();
  var map=BuildMap(p);var stage=Load<StoryStage>(StagePath(p));stage.stageId="CH-0"+(p+1);stage.locationName=Planets[p]+" / "+(p==2?"Crimson Rift":p==3?"Tempest Orbital Dock":"Aegis Ice Ring Station");stage.scenePath=ScenePath(p);stage.battlefieldPrefab=map;stage.opponents=new[]{profile};stage.challengeBoss=def;stage.creditReward=stage.fCoreReward=0;stage.briefing=p==2?"Close-range fire combos / high Armor pressure. Respect the ignition punch.":p==3?"Fatum-00 support fire and twin sabers. An Armor break grants the boss extra Burst.":"Heavy ordnance / three shield funnels / temporary Defense +15. Break the fortress.";EditorUtility.SetDirty(stage);AssetDatabase.SaveAssets();
  if(!File.Exists(ScenePath(p)))AssetDatabase.CopyAsset(VenusChallengeAuthoring.ScenePath,ScenePath(p));
  var scene=EditorSceneManager.OpenScene(ScenePath(p));var controller=UnityEngine.Object.FindAnyObjectByType<StoryBattleController>();var so=new SerializedObject(controller);var old=(GameObject)so.FindProperty("battlefield").objectReferenceValue;if(old)UnityEngine.Object.DestroyImmediate(old);var field=(GameObject)PrefabUtility.InstantiatePrefab(map,scene);so.FindProperty("battlefield").objectReferenceValue=field;so.FindProperty("stage").objectReferenceValue=stage;so.FindProperty("cameraDistance").floatValue=14.8f;so.FindProperty("cameraPitchYaw").vector2Value=new Vector2(21,65);so.ApplyModifiedPropertiesWithoutUndo();
  if(!controller.GetComponent<PlanetaryArenaSettings>())controller.gameObject.AddComponent<PlanetaryArenaSettings>();
  foreach(var light in UnityEngine.Object.FindObjectsByType<Light>())if(light.type==LightType.Directional){light.color=p==2?new Color(1,.80f,.67f):new Color(.80f,.90f,1);light.intensity=p==2?2.1f:2.8f;light.transform.rotation=Quaternion.Euler(35,-35,0);}
  RenderSettings.fog=p==2;RenderSettings.fogColor=new Color(.28f,.12f,.075f);RenderSettings.fogDensity=.004f;RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=p==2?new Color(.45f,.28f,.22f):new Color(.25f,.32f,.45f);RenderSettings.ambientEquatorColor=new Color(.16f,.18f,.24f);RenderSettings.ambientGroundColor=new Color(.08f,.09f,.12f);RenderSettings.skybox=p==2?MarsSky():AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/Mercury sky.mat");
  Sprite preview=CapturePreview(p);stage=AssetDatabase.LoadAssetAtPath<StoryStage>(StagePath(p));stage.thumbnail=preview;EditorUtility.SetDirty(stage);so=new SerializedObject(controller);so.FindProperty("stage").objectReferenceValue=stage;so.ApplyModifiedPropertiesWithoutUndo();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
  var build=EditorBuildSettings.scenes.ToList();if(!build.Any(s=>s.path==ScenePath(p)))build.Add(new EditorBuildSettingsScene(ScenePath(p),true));EditorBuildSettings.scenes=build.ToArray();Debug.Log("CHALLENGE_MAP_"+(p+1)+"_BUILT");
 }
 public static void LinkFlow()
 {
  for(int p=0;p<5;p++){string path=p==0?MercuryChallengeAuthoring.StagePath:p==1?VenusChallengeAuthoring.StagePath:StagePath(p);var stage=AssetDatabase.LoadAssetAtPath<StoryStage>(path);stage.nextStage=p==4?null:AssetDatabase.LoadAssetAtPath<StoryStage>(p==0?VenusChallengeAuthoring.StagePath:StagePath(p+1));EditorUtility.SetDirty(stage);}
  AssetDatabase.SaveAssets();var lobby=EditorSceneManager.OpenScene(StoryStage.LobbyScenePath);var flow=UnityEngine.Object.FindAnyObjectByType<ChallengeSelectionUI>();flow.marsStage=AssetDatabase.LoadAssetAtPath<StoryStage>(StagePath(2));flow.jupiterStage=AssetDatabase.LoadAssetAtPath<StoryStage>(StagePath(3));flow.saturnStage=AssetDatabase.LoadAssetAtPath<StoryStage>(StagePath(4));EditorUtility.SetDirty(flow);EditorSceneManager.MarkSceneDirty(lobby);EditorSceneManager.SaveScene(lobby);AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(ScenePath(2));
 }
 static T Load<T>(string path)where T:ScriptableObject{var a=AssetDatabase.LoadAssetAtPath<T>(path);if(!a){a=ScriptableObject.CreateInstance<T>();AssetDatabase.CreateAsset(a,path);}return a;}
 static AnimationClip LoadClip(string path){var c=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);if(!c){c=new AnimationClip{name=Path.GetFileNameWithoutExtension(path)};AssetDatabase.CreateAsset(c,path);}return c;}
}
