using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using GundamGame;
using GundamGame.Challenge;
using System.Text.RegularExpressions;
using UnityEngine.UI;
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
 [InitializeOnLoad]public static class LocaleChallengeValidation
 {
  const string Flag="Gundam.LocaleChallenge20261209.QA",Folder="Docs/Reports/LocaleChallenge20261209";
  static readonly Stack<IEnumerator> stack=new();static readonly List<string> log=new();static bool done;static double deadline;
  [Serializable]sealed class Backup{public List<Pref> strings=new();public List<Pref> ints=new();public string settingsPath;public bool hadSettings;}
  [Serializable]sealed class Pref{public string key,value;public int number;public bool had;}
  static LocaleChallengeValidation(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Mode;}
  [MenuItem("Gundam/Integration/Run Language Cosmetics Challenge QA")]
  public static void Run()
  {
   if(EditorApplication.isPlayingOrWillChangePlaymode||EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Stop Play and fix compilation first");
   Directory.CreateDirectory(Folder);Directory.CreateDirectory("work/LocaleChallenge20261209");
   if(!AuthSession.TryLocalLogin("admin","admin@2005",out var a,out _))throw new InvalidOperationException("Local Admin is needed for isolated QA");
   var b=new Backup{settingsPath=GameSettingsManager.PathName,hadSettings=File.Exists(GameSettingsManager.PathName)};
   foreach(var key in new[]{CloudSyncClient.UrlPrefKey,CloudSyncClient.PlayerIdPrefKey,PlayerProgress.SaveKey+"."+a.playerId,PlayerSelectionData.LegacyPreferenceKey+"."+a.playerId,"Gundam.Settings.Json","Gundam.Auth.Token","Gundam.Auth.PlayerId","Gundam.Auth.Username","Gundam.Auth.CommanderName","Gundam.Auth.RecentUsers","Gundam.Language"})b.strings.Add(new Pref{key=key,had=PlayerPrefs.HasKey(key),value=PlayerPrefs.GetString(key)});
   foreach(var key in new[]{"Gundam.Auth.Remember","Gundam.Auth.IsOffline","Gundam.Settings.Language","Gundam.Auth.ServerIndex"})b.ints.Add(new Pref{key=key,had=PlayerPrefs.HasKey(key),number=PlayerPrefs.GetInt(key)});
   File.WriteAllText("work/LocaleChallenge20261209/QAPrefsBackup.json",JsonUtility.ToJson(b));if(b.hadSettings)File.Copy(b.settingsPath,"work/LocaleChallenge20261209/QASettingsBackup.json",true);
   PlayerPrefs.SetInt("Gundam.Auth.Remember",0);PlayerPrefs.SetString(CloudSyncClient.UrlPrefKey,"http://127.0.0.1:18761");PlayerPrefs.Save();
   SessionState.SetBool(Flag,true);EditorSceneManager.OpenScene("Assets/Game/Scenes/HomeLobby.unity");EditorApplication.isPlaying=true;
  }
  [MenuItem("Gundam/Integration/Restore Language Challenge QA Backup")]
  public static void Restore()
  {
   var b=JsonUtility.FromJson<Backup>(File.ReadAllText("work/LocaleChallenge20261209/QAPrefsBackup.json"));
   foreach(var p in b.strings){if(p.had)PlayerPrefs.SetString(p.key,p.value);else PlayerPrefs.DeleteKey(p.key);}
   foreach(var p in b.ints){if(p.had)PlayerPrefs.SetInt(p.key,p.number);else PlayerPrefs.DeleteKey(p.key);}
   if(b.hadSettings)File.Copy("work/LocaleChallenge20261209/QASettingsBackup.json",b.settingsPath,true);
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

  static readonly List<string> unmapped=new();
  static IEnumerator AuditEnglish(string screen)
  {
   yield return Delay(.6);VietnameseLocalizer.Instance.SweepNow();yield return Delay(.3);
   foreach(var text in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude))
   {
    var input=text.GetComponentInParent<TMP_InputField>();if(input&&input.textComponent==text)continue;
    if(!string.IsNullOrEmpty(text.text)&&Regex.IsMatch(text.text,@"[ăâđêôơưĂÂĐÊÔƠƯ\u1ea0-\u1ef9]")&&!text.text.Contains("Tiếng Việt"))unmapped.Add(screen+" | "+text.name+" | "+text.text.Replace("\n"," / "));
   }
   File.WriteAllLines(Folder+"/EnglishUnmapped.txt",unmapped.Distinct());
  }
  static IEnumerator Flow()
  {
   unmapped.Clear();yield return Delay(2);
   AuthSession.SelectedServerIndex=2;var auth=AuthOverlayUi.Instance;
   ((TMP_InputField)Field(auth,"usernameInput")).text="admin";((TMP_InputField)Field(auth,"passwordInput")).text="admin@2005";
   auth.GetType().GetMethod("OnSubmitClicked",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(auth,null);
   yield return Wait(()=>AuthSession.IsAuthenticated&&!AuthOverlayUi.IsBlocking,"Local QA account authenticated");
   var dash=UnityEngine.Object.FindAnyObjectByType<HomeLobbyDashboard>();PlayerProgress.AdminCommand("unlock","",0);PlayerProgress.SetActiveGundam("Extreme");dash.striker.SyncFromAccount();dash.Refresh();
   GameSettingsManager.Current.quality=0;GameSettingsManager.Current.language=1;GameSettingsManager.Apply(false);yield return Delay(.3);
   dash.Settings();yield return Delay(.3);var settings=UnityEngine.Object.FindAnyObjectByType<SettingsPanelUI>();typeof(SettingsPanelUI).GetField("tab",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(settings,2);typeof(SettingsPanelUI).GetMethod("Render",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(settings,null);
   yield return Delay(.2);var languageValue=settings.GetComponentsInChildren<Button>().First(b=>b.name=="settings.language Value");languageValue.onClick.Invoke();yield return Delay(.4);
   Check(LocalizationManager.Language==GameLanguage.English&&!VietnameseLocalizer.IsVietnamese&&PlayerPrefs.GetString("Gundam.Language")=="en","Actual Settings language button updates both new and legacy UI");
   yield return AuditEnglish("Settings");yield return Shot("01_Settings_EN");SettingsPanelUI.Close();
   for(int cycle=0;cycle<4;cycle++)
   {
    GameSettingsManager.Current.language=1;GameSettingsManager.Apply(false);yield return Delay(.1);Check(VietnameseLocalizer.IsVietnamese&&Loc.Text("INVENTORY")=="KHO ĐỒ","Vietnamese switch "+cycle);
    GameSettingsManager.Current.language=0;GameSettingsManager.Apply(false);yield return Delay(.1);Check(!VietnameseLocalizer.IsVietnamese&&Loc.Text("KHO ĐỒ")=="INVENTORY","English switch "+cycle);
   }
   yield return AuditEnglish("Lobby");yield return Shot("02_Lobby_EN");
   dash.striker.Open();yield return AuditEnglish("Switch Gundam");yield return Shot("03_Roster_EN");dash.striker.Close();
   dash.inventory.Open();yield return AuditEnglish("Inventory");dash.inventory.Close();
   dash.shopPanel.Open();yield return AuditEnglish("Shop");var shop=dash.shopPanel;var skin=Array.FindIndex(shop.catalog.items,item=>shop.IsComingSoon(item));Check(skin>=0,"Shop contains upcoming cosmetic listings");shop.ShowItem(skin);yield return Delay(.3);
   Check(!shop.BuyActionButton.interactable,"Coming Soon cosmetic buy button is disabled");
   int balance=PlayerProgress.Crystals;string save=PlayerProgress.ExportJson();shop.Trade();Check(PlayerProgress.Crystals==balance&&PlayerProgress.ExportJson()==save,"Direct shop callback cannot spend currency on upcoming cosmetic");
   Check(!PlayerProgress.BuySkin("Extreme",1,out _)&&!PlayerProgress.EquipSkin("Extreme",1),"Domain API rejects buying and equipping unreleased cosmetics even for Admin");Check(PlayerProgress.Crystals==balance,"Rejected cosmetic purchase preserves currency");
   yield return AuditEnglish("Skin Detail");yield return Shot("04_Cosmetic_ComingSoon_EN");shop.Close();
   var design=UnityEngine.Object.FindAnyObjectByType<StrikerDesignController>();if(design){design.Open();yield return AuditEnglish("Strike Design");design.Close();}
   dash.battlePanel.Open();yield return AuditEnglish("Battle Modes");dash.battlePanel.Close();
   var flow=UnityEngine.Object.FindAnyObjectByType<LobbyStoryFlow>();flow.OpenChallengeMode();yield return Delay(.6);yield return AuditEnglish("Challenge Select");yield return Shot("05_Challenge_EN");flow.Back();yield return Delay(.5);flow.Back();yield return Delay(.4);
   var catalog=Resources.Load<ChallengeEncounterCatalog>("ChallengeEncounterCatalog");Check(catalog&&catalog.encounters.Length==6,"Six challenge encounters loaded from a single data catalog");
   for(int i=0;i<6;i++)
   {
    var entry=catalog.encounters[i];SortieSession.Mode=2;SortieSession.Advanced=false;SortieSession.OnlineRoomCode="";Check(StoryArenaSession.Launch(30+i),"Launch challenge "+entry.stageId);
    yield return Wait(()=>BattleDebugSession.Current&&BattleDebugSession.Current.Package&&UnityEngine.Object.FindAnyObjectByType<StoryArenaHost>(),"Challenge roster binds "+entry.stageId);
    yield return Delay(.7);var dev=BattleDebugSession.Current;dev.SetFlag("hp",true);dev.SetFlag("freeze",true);dev.SetFlag("immortal",true);var package=dev.Package;
    Check(package.Opponents.Length==(i==0?2:1),"Correct opponent count "+entry.stageId);
    for(int j=0;j<package.Opponents.Length;j++)
    {
     var fighter=package.Opponents[j];Check(fighter.maxHealth==entry.hp&&fighter.maxArmor==entry.armor&&fighter.attack==entry.attack&&fighter.defense==entry.defense&&fighter.speed==entry.speed&&fighter.breakDamage==entry.breakDamage,"Exact level stats with no double multiplier "+entry.stageId+" / "+j);
     var boss=fighter.GetComponent<ChallengeBossController>();
     if(i==0)Check(!boss&&fighter.GetComponent<EnemyBrain>(),"Easy map uses RX miniboss "+j);
     else
     {
      var source=entry.opponents[j].prefab.GetComponent<ChallengeBossController>();Check(boss&&boss.definition.bossId==source.definition.bossId,"Authored boss model and controller "+entry.stageId);
      Check(boss.definition.skills.Length==4&&boss.definition.skills.All(skill=>skill.animation&&skill.animation.events.Length>0&&skill.hitTimes.Length>0),"All four authored animation/VFX timelines present "+entry.stageId);
      boss.PlayRemoteVisualSkill(0,package.player);yield return Delay(Mathf.Max(2,boss.Duration)+.2f);
     }
    }
    yield return AuditEnglish(entry.stageId);yield return Shot("Challenge_"+(i+1));
    if(i==5){Check(UnityEngine.Object.FindAnyObjectByType<BossDomainController>(),"Final boss retains new Audition Domain");dev.SetFlag("immortal",false);yield return Wait(()=>dev.CanChoose,"Final boss ready for Audition test");dev.StartExecution();yield return Wait(()=>UnityEngine.Object.FindAnyObjectByType<AuditionMinigameController>()?.Running==true,"New Audition starts with restored boss");yield return AuditEnglish("Audition");yield return Shot("06_Audition_EN");dev.FinishExecution(false);yield return Wait(()=>!UnityEngine.Object.FindAnyObjectByType<BossDomainController>().IsDomainRunning,"Audition returns to battle");}
   }
   Check(!log.Any(s=>s.StartsWith("UNITY ERROR:")),"No Unity runtime errors in localization and six-map QA");
   log.Add("AUDIT: untranslated Vietnamese labels in English mode = "+unmapped.Distinct().Count());
  }
 }
}

