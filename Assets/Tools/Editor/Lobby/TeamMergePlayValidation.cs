using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using GundamGame;
using GundamGame.Administration;
using GundamGame.BossDomain;
using GundamGame.CombatDemo;
using GundamGame.Story;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace GundamLobby.Editor
{
 [InitializeOnLoad]public static class TeamMergePlayValidation
 {
  const string Flag="Gundam.TeamMerge20261209.QA",Folder="Docs/Reports/TeamMerge20261209";
  static readonly Stack<IEnumerator> stack=new();static readonly List<string> log=new();static bool done;static double deadline;
  [Serializable]sealed class Backup{public List<Pref> strings=new();public List<Pref> ints=new();public string settingsPath;public bool hadSettings;}
  [Serializable]sealed class Pref{public string key,value;public int number;public bool had;}
  static TeamMergePlayValidation(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Mode;}
  [MenuItem("Gundam/Integration/Run Latest Duy Phuc Flow QA")]
  public static void Run()
  {
   if(EditorApplication.isPlayingOrWillChangePlaymode||EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Stop Play and fix compilation first");
   Directory.CreateDirectory(Folder);Directory.CreateDirectory("work/TeamMerge20261209");
   if(!AuthSession.TryLocalLogin("admin","admin@2005",out var a,out _))throw new InvalidOperationException("Local Admin is needed for isolated QA");
   var b=new Backup{settingsPath=GameSettingsManager.PathName,hadSettings=File.Exists(GameSettingsManager.PathName)};
   foreach(var key in new[]{CloudSyncClient.UrlPrefKey,CloudSyncClient.PlayerIdPrefKey,PlayerProgress.SaveKey+"."+a.playerId,PlayerSelectionData.LegacyPreferenceKey+"."+a.playerId,"Gundam.Settings.Json","Gundam.Auth.Token","Gundam.Auth.PlayerId","Gundam.Auth.Username","Gundam.Auth.CommanderName","Gundam.Auth.RecentUsers","Gundam.Language"})b.strings.Add(new Pref{key=key,had=PlayerPrefs.HasKey(key),value=PlayerPrefs.GetString(key)});
   foreach(var key in new[]{"Gundam.Auth.Remember","Gundam.Auth.IsOffline","Gundam.Settings.Language","Gundam.Auth.ServerIndex"})b.ints.Add(new Pref{key=key,had=PlayerPrefs.HasKey(key),number=PlayerPrefs.GetInt(key)});
   File.WriteAllText("work/TeamMerge20261209/QAPrefsBackup.json",JsonUtility.ToJson(b));if(b.hadSettings)File.Copy(b.settingsPath,"work/TeamMerge20261209/QASettingsBackup.json",true);
   PlayerPrefs.SetInt("Gundam.Auth.Remember",0);PlayerPrefs.SetString(CloudSyncClient.UrlPrefKey,"http://127.0.0.1:18761");PlayerPrefs.Save();
   SessionState.SetBool(Flag,true);EditorSceneManager.OpenScene("Assets/Game/Scenes/HomeLobby.unity");EditorApplication.isPlaying=true;
  }
  [MenuItem("Gundam/Integration/Restore Latest Flow QA Backup")]
  public static void Restore()
  {
   var b=JsonUtility.FromJson<Backup>(File.ReadAllText("work/TeamMerge20261209/QAPrefsBackup.json"));
   foreach(var p in b.strings){if(p.had)PlayerPrefs.SetString(p.key,p.value);else PlayerPrefs.DeleteKey(p.key);}
   foreach(var p in b.ints){if(p.had)PlayerPrefs.SetInt(p.key,p.number);else PlayerPrefs.DeleteKey(p.key);}
   if(b.hadSettings)File.Copy("work/TeamMerge20261209/QASettingsBackup.json",b.settingsPath,true);
   PlayerPrefs.Save();PlayerProgress.Reload();SessionState.SetBool(Flag,false);
  }
  static void Mode(PlayModeStateChange s)
  {
   if(!SessionState.GetBool(Flag,false))return;
   if(s==PlayModeStateChange.EnteredPlayMode){log.Clear();stack.Clear();done=false;deadline=EditorApplication.timeSinceStartup+480;Application.logMessageReceived+=Message;stack.Push(Flow());}
   if(s==PlayModeStateChange.EnteredEditMode){Application.logMessageReceived-=Message;Restore();stack.Clear();log.Add(done?"RESTORED: original profile, selected unit and Settings.":"INTERRUPTED: original profile and Settings restored.");File.WriteAllLines(Folder+"/PlayValidation.txt",log);EditorSceneManager.OpenScene("Assets/Game/Scenes/HomeLobby.unity");}
  }
  static void Message(string s,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)log.Add("UNITY ERROR: "+s);else if(s.Contains("SkillAdvisorParity"))log.Add(s);}
  static void Check(bool v,string label){if(!v)throw new InvalidOperationException(label);log.Add("PASS: "+label);File.WriteAllLines(Folder+"/PlayValidation.txt",log);}
  static void Tick()
  {
   if(!EditorApplication.isPlaying||!SessionState.GetBool(Flag,false)||stack.Count==0)return;
   try{if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Flow QA timeout");var e=stack.Peek();if(!e.MoveNext()){stack.Pop();if(stack.Count==0){done=true;EditorApplication.isPlaying=false;}}else if(e.Current is IEnumerator nested)stack.Push(nested);}
   catch(Exception e){log.Add("FAIL: "+e);File.WriteAllLines(Folder+"/PlayValidation.txt",log);stack.Clear();EditorApplication.isPlaying=false;}
  }
  static IEnumerator Delay(double n){var end=EditorApplication.timeSinceStartup+n;while(EditorApplication.timeSinceStartup<end)yield return null;}
  static IEnumerator Wait(Func<bool> f,string label,double n=30){var end=EditorApplication.timeSinceStartup+n;while(!f()&&EditorApplication.timeSinceStartup<end)yield return null;Check(f(),label);}
  static IEnumerator Shot(string name){Canvas.ForceUpdateCanvases();ScreenCapture.CaptureScreenshot(Folder+"/"+name+".png");yield return Delay(.35);}
  static object Field(object o,string n)=>o.GetType().GetField(n,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).GetValue(o);
  static IEnumerator Flow()
  {
   yield return Delay(3);Check(AuthOverlayUi.IsBlocking&&Resources.Load<Texture2D>("LoginSplashArt"),"Latest Phuc login splash loads and blocks Lobby");yield return Shot("01_Login_New");
   AuthSession.SelectedServerIndex=2;var auth=AuthOverlayUi.Instance;
   ((TMP_InputField)Field(auth,"usernameInput")).text="admin";((TMP_InputField)Field(auth,"passwordInput")).text="admin@2005";
   auth.GetType().GetMethod("OnSubmitClicked",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(auth,null);
   yield return Wait(()=>AuthSession.IsAuthenticated&&!AuthOverlayUi.IsBlocking,"New login UI authenticates existing local Admin");
   Check(AdminAuthorizationService.IsAdmin,"Admin role survives the UI merge");
   var dash=UnityEngine.Object.FindAnyObjectByType<HomeLobbyDashboard>();Check(dash&&dash.striker&&dash.battlePanel,"New Lobby binds its navigation controllers");
   GameSettingsManager.Current.language=1;GameSettingsManager.Current.quality=0;GameSettingsManager.Apply(false);
   PlayerProgress.AdminCommand("unlock","",0);PlayerProgress.SetActiveGundam("Extreme");dash.striker.SyncFromAccount();dash.Refresh();yield return Delay(.6);yield return Shot("02_Lobby_New");
   Check(dash.striker.catalog.units.All(x=>PlayerSelectionData.Supports(x.id)),"Every displayed unit has a playable combat profile");Check(dash.striker.catalog.units.Select(x=>x.id).OrderBy(x=>x).SequenceEqual(new[]{"Extreme","StrikeRouge","Unicorn"}),"Playable roster is ONEX, Rouge and Unicorn");
   dash.striker.Open();for(int i=0;i<3;i++){dash.striker.Select(i);yield return Delay(.25);Check(dash.striker.PreviewModel,"Gundam preview loads: "+dash.striker.catalog.units[i].id);yield return Shot("03_Unit_"+dash.striker.catalog.units[i].id);}dash.striker.Close();
   dash.inventory.Open();yield return Delay(.3);Check(dash.inventory.PreviewModel,"Latest Inventory preview loads");yield return Shot("04_Inventory_New");dash.inventory.Close();
   dash.shopPanel.Open();yield return Delay(.3);yield return Shot("05_Shop_New");dash.shopPanel.Close();
   dash.Settings();yield return Delay(.3);Check(SettingsPanelUI.IsOpen,"Lobby Settings button opens preserved Settings");yield return Shot("06_Settings_Preserved_VI");bool muted=GameSettingsManager.Current.muteBgm;GameSettingsManager.Current.muteBgm=true;GameSettingsManager.Apply(false);Check(GundamBgmManager.IsMuted,"New BGM engine follows preserved Settings mute control");GameSettingsManager.Current.muteBgm=muted;GameSettingsManager.Apply(false);
   GameSettingsManager.Current.language=0;GameSettingsManager.Apply(false);yield return Delay(.3);yield return Shot("07_Settings_Preserved_EN");SettingsPanelUI.Close();GameSettingsManager.Current.language=1;GameSettingsManager.Apply(false);
   dash.battlePanel.Open();dash.battlePanel.SelectMode(0);Check(!dash.battlePanel.IsMapPinSelectionAllowed,"New hologram pins are unavailable in Story mode");dash.battlePanel.SelectMode(1);Check(dash.battlePanel.IsMapPinSelectionAllowed,"New hologram pins are available in Training");yield return Shot("08_Battle_New");dash.battlePanel.Close();
   var flow=UnityEngine.Object.FindAnyObjectByType<LobbyStoryFlow>();flow.OpenChapters();yield return Delay(.6);Check(flow.IsOpen&&StoryCampaignCatalog.Stages.Length>=6,"New multi-map campaign route opens");yield return Shot("09_Campaign_New");flow.Back();yield return Delay(.6);flow.OpenChallengeMode();yield return Delay(.6);yield return Shot("10_Challenge_New");flow.Back();yield return Delay(.6);
   Check(OnlineSquadPanel.ResolveNativeStageIndex("1-1")==0&&OnlineSquadPanel.ResolveNativeStageIndex("CH-06")==35,"Online room stage IDs resolve to the same native stage on host and guest");TurnBasedBattle.AI.EditorTools.SkillAdvisorVerification.VerifyOnnxParity();Check(log.Any(s=>s.Contains("[PASS]")&&s.Contains("SkillAdvisorParity")),"Imported ONNX model matches all golden parity vectors");
   SortieSession.Mode=0;SortieSession.OnlineRoomCode="";SortieSession.IsTutorialTrial=false;
   yield return Wait(()=>!flow.IsOpen,"Campaign drawer closes cleanly before deploy",8);
   Check(StoryCampaignCatalog.Stages.All(s=>Application.CanStreamedLevelBeLoaded(s.scenePath)),"All native campaign maps are registered in Build Settings");
   Check(GameSessionManager.EquippedGundam,"Equipped combat profile resolves before deploy");flow.DeployQuickSortie(0);
   yield return Wait(()=>UnityEngine.Object.FindAnyObjectByType<StoryArenaHost>()&&BattleDebugSession.Current&&BattleDebugSession.Current.Package,"Campaign deploy creates Phuc StoryArenaHost and live combat package");yield return Delay(.6);
   var dev=BattleDebugSession.Current;dev.Preset(0);yield return Wait(()=>dev.CanChoose,"New arena reaches playable turn");
   Check(UnityEngine.Object.FindAnyObjectByType<TurnBasedBattle.AI.BossSkillAdvisorController>(),"New Skill Advisor binds to the active arena");Check(UnityEngine.Object.FindAnyObjectByType<StoryBattleHud>(),"New arena uses the integrated battle HUD");yield return Shot("11_Arena_New");
   Check(dev.Cast(0),"Existing playable skill starts in the new arena");yield return Wait(()=>dev.CanChoose&&!dev.Package.Cinematic,"Skill completes and control returns");
   BattlePauseOverlay.Show();yield return Delay(.2);SettingsPanelUI.Open();yield return Delay(.2);Check(BattlePauseOverlay.IsPaused&&SettingsPanelUI.IsOpen,"Preserved pause/Settings work inside new arena");SettingsPanelUI.Close();UnityEngine.Object.FindAnyObjectByType<BattlePauseOverlay>().Resume();
   var cleanup=Resources.UnloadUnusedAssets();while(!cleanup.isDone)yield return null;GC.Collect();
   int final=Array.FindLastIndex(StoryCampaignCatalog.Stages,s=>s.isFinalDomainBoss);Check(final>=0&&StoryArenaSession.Launch(final),"Deploy final Phuc boss arena from the new catalog");
   yield return Wait(()=>UnityEngine.Object.FindAnyObjectByType<BossDomainController>()&&BattleDebugSession.Current&&BattleDebugSession.Current.Package,"Native Phuc BossDomain binds at final stage");yield return Delay(.5);dev=BattleDebugSession.Current;dev.Preset(0);yield return Wait(()=>dev.CanChoose,"Boss arena is ready for DEV test");
   var domain=UnityEngine.Object.FindAnyObjectByType<BossDomainController>();dev.StartExecution();
   yield return Wait(()=>domain.IsDomainRunning&&UnityEngine.Object.FindAnyObjectByType<AuditionMinigameController>()?.Running==true,"DEV starts actual Phuc Audition, not old falling-arrow rhythm");yield return Delay(2.3);yield return Shot("12_Audition_New");
   Check(SceneManager.GetSceneByPath("Assets/Game/Features/World/BossDomain/Scenes/FactoryAuditionDomain.unity").isLoaded,"FactoryAuditionDomain scene is loaded additively");
   Check(!UnityEngine.Object.FindObjectsByType<GundamGame.Combat.Rhythm.ExecutionRhythmSession>(FindObjectsInactive.Exclude).Any(x=>x.Running),"Old rhythm session is not running behind new Audition");
   var audition=UnityEngine.Object.FindAnyObjectByType<AuditionMinigameController>();var music=(AudioSource)Field(audition,"musicSource");BattlePauseOverlay.Show();yield return Delay(.3);Check(!music.isPlaying,"Pause suspends native Audition music and clock");UnityEngine.Object.FindAnyObjectByType<BattlePauseOverlay>().Resume();yield return Delay(.3);Check(music.isPlaying,"Native Audition resumes after pause");
   dev.SetFlag("hp",false);int hp=dev.Package.player.Health;dev.FinishExecution(false);yield return Wait(()=>!domain.IsDomainRunning,"Native Audition failure returns to boss arena",20);Check(dev.Package.player.Health<hp,"Native Phuc failure penalty is applied");
   dev.SetFlag("hp",true);yield return Wait(()=>dev.CanChoose,"Control returns after native Audition");dev.StartExecution();yield return Wait(()=>domain.IsDomainRunning&&audition.Running,"DEV can restart native Audition");yield return Delay(2);int bossHp=dev.Enemy.Health;dev.FinishExecution(true);yield return Wait(()=>!domain.IsDomainRunning,"Native Audition victory returns to boss arena",20);Check(dev.Enemy.Health<bossHp,"Native Phuc victory damage is applied");yield return Shot("13_After_Audition");
   var lastRoom=typeof(OnlineSquadPanel).GetProperty("LastLaunchedRoom",BindingFlags.Public|BindingFlags.Static);
   var own=new OnlineSquadPanel.RoomMemberDto{playerId=CloudSyncClient.PlayerId,commanderName="QA Host",unitId="Extreme",ready=true,isHost=true};
   var peers=new[]{new OnlineSquadPanel.RoomMemberDto{playerId="qa_unicorn",commanderName="QA Unicorn",unitId="Unicorn",ready=true},new OnlineSquadPanel.RoomMemberDto{playerId="qa_rouge",commanderName="QA Rouge",unitId="StrikeRouge",ready=true},new OnlineSquadPanel.RoomMemberDto{playerId="qa_onex",commanderName="QA ONEX",unitId="Extreme",ready=true}};
   SortieSession.Mode=1;SortieSession.OnlineRoomCode="LOCAL_VISUAL_QA";SortieSession.OnlineSquadCount=2;lastRoom.SetValue(null,new OnlineSquadPanel.RoomDto{code="LOCAL_VISUAL_QA",mode="PVP ARENA",stageId="PVP_ARENA",hostPlayerId=own.playerId,status="started",members=new[]{own,peers[0]},maxPlayers=2});
   Check(StoryArenaSession.Launch(0),"Local PvP visual fixture deploys into native StreetCity");
   yield return Wait(()=>UnityEngine.Object.FindAnyObjectByType<OnlineBattleSync>()&&UnityEngine.Object.FindAnyObjectByType<CharacterBattlePackage>(),"New arena binds Duy online synchronization");yield return Delay(.6);
   var pvp=UnityEngine.Object.FindAnyObjectByType<CharacterBattlePackage>();Check(pvp.Opponents.Length==1&&pvp.Opponents[0].GetComponent<MechaIdleMotion>()?.unitId=="Unicorn","PvP rival uses actual selected Unicorn model, not NPC placeholder");Check(pvp.extreme.EnemiesFrozen,"DEV authorization does not unfreeze online NPC turns");yield return Shot("14_PvP_Avatar_LocalFixture");
   SortieSession.Mode=2;SortieSession.OnlineRoomCode="LOCAL_VISUAL_QA_COOP";SortieSession.OnlineSquadCount=4;lastRoom.SetValue(null,new OnlineSquadPanel.RoomDto{code="LOCAL_VISUAL_QA_COOP",mode="CHALLENGE",stageId="CH-1",hostPlayerId=own.playerId,status="started",members=new[]{own,peers[0],peers[1],peers[2]},maxPlayers=4});
   Check(StoryArenaSession.Launch(30),"Local four-player co-op visual fixture deploys into native Challenge");yield return Wait(()=>UnityEngine.Object.FindObjectsByType<MechaIdleMotion>(FindObjectsInactive.Exclude).Length>=3,"Co-op spawns three selected teammate Gundams");yield return Delay(.7);
   var co=UnityEngine.Object.FindAnyObjectByType<CharacterBattlePackage>();var motions=UnityEngine.Object.FindObjectsByType<MechaIdleMotion>(FindObjectsInactive.Exclude);Check(new[]{"Unicorn","StrikeRouge","Extreme"}.All(id=>motions.Any(m=>m.unitId==id)),"Co-op includes Unicorn, Rouge and ONEX teammate visuals");
   foreach(var motion in motions)for(int slot=0;slot<4;slot++){float duration=motion.PlayAuthenticSkill(slot,co.Opponents[0],co.Opponents);Check(duration>0&&motion.IsPlayingSkill,"Remote authored skill starts: "+motion.unitId+" / "+(slot+1));yield return Delay(.12);}yield return Shot("15_Coop_Avatars_LocalFixture");
   SortieSession.OnlineRoomCode="";SortieSession.Mode=0;lastRoom.SetValue(null,null);StoryArenaSession.Clear();
   var load=SceneManager.LoadSceneAsync("Assets/Game/Scenes/Story/Stage_1_3.unity");while(!load.isDone)yield return null;
   yield return Wait(()=>UnityEngine.Object.FindAnyObjectByType<BossDomainController>()&&BattleDebugSession.Current,"Legacy boss shortcut also binds new Audition controller");
   var legacyBoss=UnityEngine.Object.FindAnyObjectByType<GundamGame.Story.Boss.SkyDefenderBoss>();Check(legacyBoss&&legacyBoss.NativeAuditionBound,"Legacy boss cannot enter the unbound old finisher state");
   Check(!UnityEngine.Object.FindAnyObjectByType<GundamGame.Combat.Rhythm.ExecutionFinisherSequence>(),"Legacy boss scene no longer creates old rhythm finisher");
   Check(!log.Any(s=>s.StartsWith("UNITY ERROR:")),"No Unity runtime errors during new-flow QA");
  }
 }
}


