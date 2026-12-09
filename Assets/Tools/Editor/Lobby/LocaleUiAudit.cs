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
 [InitializeOnLoad]public static class LocaleUiAudit
 {
  const string Flag="Gundam.LocaleUiAudit20261209.QA",Folder="Docs/Reports/LocaleUiAudit20261209";
  static readonly Stack<IEnumerator> stack=new();static readonly List<string> log=new();static bool done;static double deadline;
  [Serializable]sealed class Backup{public List<Pref> strings=new();public List<Pref> ints=new();public string settingsPath;public bool hadSettings;}
  [Serializable]sealed class Pref{public string key,value;public int number;public bool had;}
  static LocaleUiAudit(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Mode;}
  [MenuItem("Gundam/Integration/Run Full Menu Language QA")]
  public static void Run()
  {
   if(EditorApplication.isPlayingOrWillChangePlaymode||EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Stop Play and fix compilation first");
   Directory.CreateDirectory(Folder);Directory.CreateDirectory("work/LocaleUiAudit20261209");
   if(!AuthSession.TryLocalLogin("admin","admin@2005",out var a,out _))throw new InvalidOperationException("Local Admin is needed for isolated QA");
   var b=new Backup{settingsPath=GameSettingsManager.PathName,hadSettings=File.Exists(GameSettingsManager.PathName)};
   foreach(var key in new[]{CloudSyncClient.UrlPrefKey,CloudSyncClient.PlayerIdPrefKey,PlayerProgress.SaveKey+"."+a.playerId,PlayerSelectionData.LegacyPreferenceKey+"."+a.playerId,"Gundam.Settings.Json","Gundam.Auth.Token","Gundam.Auth.PlayerId","Gundam.Auth.Username","Gundam.Auth.CommanderName","Gundam.Auth.RecentUsers","Gundam.Language"})b.strings.Add(new Pref{key=key,had=PlayerPrefs.HasKey(key),value=PlayerPrefs.GetString(key)});
   foreach(var key in new[]{"Gundam.Auth.Remember","Gundam.Auth.IsOffline","Gundam.Settings.Language","Gundam.Auth.ServerIndex"})b.ints.Add(new Pref{key=key,had=PlayerPrefs.HasKey(key),number=PlayerPrefs.GetInt(key)});
   File.WriteAllText("work/LocaleUiAudit20261209/QAPrefsBackup.json",JsonUtility.ToJson(b));if(b.hadSettings)File.Copy(b.settingsPath,"work/LocaleUiAudit20261209/QASettingsBackup.json",true);
   PlayerPrefs.SetInt("Gundam.Auth.Remember",0);PlayerPrefs.SetString(CloudSyncClient.UrlPrefKey,"http://127.0.0.1:18761");PlayerPrefs.Save();
   SessionState.SetBool(Flag,true);EditorSceneManager.OpenScene("Assets/Game/Scenes/HomeLobby.unity");EditorApplication.isPlaying=true;
  }
  [MenuItem("Gundam/Integration/Restore Full Menu Language QA Backup")]
  public static void Restore()
  {
   var b=JsonUtility.FromJson<Backup>(File.ReadAllText("work/LocaleUiAudit20261209/QAPrefsBackup.json"));
   foreach(var p in b.strings){if(p.had)PlayerPrefs.SetString(p.key,p.value);else PlayerPrefs.DeleteKey(p.key);}
   foreach(var p in b.ints){if(p.had)PlayerPrefs.SetInt(p.key,p.number);else PlayerPrefs.DeleteKey(p.key);}
   if(b.hadSettings)File.Copy("work/LocaleUiAudit20261209/QASettingsBackup.json",b.settingsPath,true);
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
   unmapped.Clear();yield return Delay(2);AuthSession.SelectedServerIndex=2;var auth=AuthOverlayUi.Instance;((TMP_InputField)Field(auth,"usernameInput")).text="admin";((TMP_InputField)Field(auth,"passwordInput")).text="admin@2005";auth.GetType().GetMethod("OnSubmitClicked",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(auth,null);yield return Wait(()=>AuthSession.IsAuthenticated&&!AuthOverlayUi.IsBlocking,"Login completes");
   var dash=UnityEngine.Object.FindAnyObjectByType<HomeLobbyDashboard>();PlayerProgress.AdminCommand("unlock","",0);GameSettingsManager.Current.quality=0;GameSettingsManager.Current.language=0;GameSettingsManager.Apply(false);
   yield return AuditEnglish("Lobby");dash.Settings();yield return Delay(.2);var settings=UnityEngine.Object.FindAnyObjectByType<SettingsPanelUI>();
   for(int tab=0;tab<5;tab++)
   {
    typeof(SettingsPanelUI).GetField("tab",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(settings,tab);typeof(SettingsPanelUI).GetMethod("Render",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(settings,null);yield return AuditEnglish("Settings Tab "+tab);Check(!VietnameseLocalizer.IsVietnamese,"Settings tab retains English "+tab);
   }
   SettingsPanelUI.Close();dash.striker.Open();yield return AuditEnglish("Switch Gundam");dash.striker.Close();dash.inventory.Open();yield return AuditEnglish("Inventory");dash.inventory.Close();dash.shopPanel.Open();yield return AuditEnglish("Shop");dash.shopPanel.Close();
   var online=OnlineSquadPanel.For(dash);online.Open("PVP ARENA","PVP_ARENA",()=>{},2);yield return AuditEnglish("Online PvP");yield return Shot("01_Online_EN");online.Close();online.Open("CHALLENGE","CH-1",()=>{},4);yield return AuditEnglish("Online Coop");online.Close();
   var story=UnityEngine.Object.FindAnyObjectByType<LobbyStoryFlow>();story.OpenChallengeMode();yield return Delay(.5);
   for(int i=0;i<6;i++)
   {
    story.GetType().GetMethod("SelectMission",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(story,new object[]{i});yield return Delay(.2);yield return AuditEnglish("Challenge Intel "+i);
    var all=UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude);var expected=ChallengeEncounterCatalog.Find("CH-"+(i+1));string name=i==0?"RX-78-2":expected.opponents[0].prefab.GetComponent<DemoFighter>().displayName;
    Check(all.Any(t=>t&&t.text!=null&&t.text.Contains("× "+name)),"Mission briefing shows actual roster "+expected.stageId);
    if(i==5)yield return Shot("02_Challenge_Intel_EN");
   }
   story.Back();yield return Delay(.4);story.Back();yield return Delay(.4);
   GameSettingsManager.Current.language=1;GameSettingsManager.Apply(false);yield return Delay(.4);Check(VietnameseLocalizer.IsVietnamese&&Loc.Text("COMING SOON")=="SẮP RA MẮT","Vietnamese source is synchronized");dash.shopPanel.Open();yield return Delay(.5);var skin=Array.FindIndex(dash.shopPanel.catalog.items,x=>dash.shopPanel.IsComingSoon(x));dash.shopPanel.ShowItem(skin);yield return Delay(.5);Check(!dash.shopPanel.BuyActionButton.interactable&&dash.shopPanel.detailActionLabel.text=="SẮP RA MẮT","Vietnamese cosmetic shop shows Coming Soon and prevents purchase");yield return Shot("03_Shop_VI");dash.shopPanel.Close();
   dash.Settings();yield return Delay(.4);yield return Shot("04_Settings_VI");SettingsPanelUI.Close();
   online.Open("CHALLENGE","CH-1",()=>{},4);yield return Delay(.6);VietnameseLocalizer.Instance.SweepNow();yield return Delay(.3);yield return Shot("05_Online_VI");
   File.WriteAllLines(Folder+"/VietnameseOnlineLabels.txt",UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude).Where(t=>t&&!string.IsNullOrWhiteSpace(t.text)).Select(t=>t.name+" | "+t.text.Replace("\n"," / ")));online.Close();
   GameSettingsManager.Current.language=0;GameSettingsManager.Apply(false);yield return Delay(.2);Check(unmapped.Distinct().Count()==0,"No untranslated Vietnamese text in audited English UI");Check(!log.Any(s=>s.StartsWith("UNITY ERROR:")),"No runtime errors in menu language QA");
  }
 }
}

