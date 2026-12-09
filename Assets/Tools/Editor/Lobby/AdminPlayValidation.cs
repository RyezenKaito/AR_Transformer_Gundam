using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using GundamGame;
using GundamGame.Administration;
using GundamGame.Challenge;
using GundamGame.CombatDemo;
using GundamGame.Story;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GundamLobby.Editor
{
    // Exercises the real runtime adapters. Original account/preferences are restored even on failure.
    [InitializeOnLoad] public static class AdminPlayValidation
    {
        const string Flag="Gundam.Admin.QA",Folder="Docs/Reports/Admin";
        static readonly Stack<IEnumerator> stack=new();static readonly List<string> log=new();
        static double deadline;static bool done;
        [Serializable]sealed class Backup{public List<Pref> strings=new();public List<Pref> ints=new();public string settingsPath;public bool settingsHad;}
        [Serializable]sealed class Pref{public string key,value;public bool had;public int number;}
        static AdminPlayValidation(){EditorApplication.playModeStateChanged+=Mode;EditorApplication.update+=Tick;}
        [MenuItem("Gundam/Admin/Provision Local Admin")]
        public static void Provision(){AuthSession.ProvisionLocalAdmin();Debug.Log("Local Admin provisioned; existing player profile preserved.");}
        static string[] Strings=>new[]{CloudSyncClient.UrlPrefKey,CloudSyncClient.PlayerIdPrefKey,PlayerProgress.SaveKey+"."+SessionState.GetString(Flag+".pid",""),PlayerSelectionData.LegacyPreferenceKey+"."+SessionState.GetString(Flag+".pid",""),"Gundam.Settings.Json","Gundam.Auth.Token","Gundam.Auth.PlayerId","Gundam.Auth.Username","Gundam.Auth.CommanderName"};
        static readonly string[] Ints={"Gundam.Auth.Remember","Gundam.Auth.IsOffline","Gundam.Settings.Language"};
        [MenuItem("Gundam/Admin/Run Admin Play Validation")]
        public static void Run()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Stop Play and fix compilation first.");
            if(SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Save the current scene first.");
            if(!AuthSession.TryLocalLogin("admin","admin@2005",out var account,out _))throw new InvalidOperationException("Provision local Admin first.");
            SessionState.SetString(Flag+".pid",account.playerId);Directory.CreateDirectory(Folder);Directory.CreateDirectory("work/AdminImplementation");
            foreach(var key in Strings){SessionState.SetBool(Flag+key+".had",PlayerPrefs.HasKey(key));SessionState.SetString(Flag+key,PlayerPrefs.GetString(key));}
            foreach(var key in Ints){SessionState.SetBool(Flag+key+".had",PlayerPrefs.HasKey(key));SessionState.SetInt(Flag+key,PlayerPrefs.GetInt(key));}
            SessionState.SetBool(Flag+".settingsHad",File.Exists(GameSettingsManager.PathName));SessionState.SetString(Flag+".settingsPath",GameSettingsManager.PathName);
            if(File.Exists(GameSettingsManager.PathName))File.Copy(GameSettingsManager.PathName,"work/AdminImplementation/SettingsBeforeQA.json",true);
            var backup=new Backup{settingsPath=GameSettingsManager.PathName,settingsHad=File.Exists(GameSettingsManager.PathName)};
            foreach(var key in Strings)backup.strings.Add(new Pref{key=key,had=PlayerPrefs.HasKey(key),value=PlayerPrefs.GetString(key)});
            foreach(var key in Ints)backup.ints.Add(new Pref{key=key,had=PlayerPrefs.HasKey(key),number=PlayerPrefs.GetInt(key)});
            File.WriteAllText("work/AdminImplementation/PrefsBeforeQA.json",JsonUtility.ToJson(backup));
            PlayerPrefs.SetString(CloudSyncClient.UrlPrefKey,"http://127.0.0.1:18761");PlayerPrefs.SetInt("Gundam.Auth.Remember",0);PlayerPrefs.Save();
            SessionState.SetBool(Flag,true);EditorSceneManager.OpenScene("Assets/Game/Scenes/HomeLobby.unity");EditorApplication.isPlaying=true;
        }
        static void Mode(PlayModeStateChange state)
        {
            if(!SessionState.GetBool(Flag,false))return;
            if(state==PlayModeStateChange.EnteredPlayMode){log.Clear();stack.Clear();done=false;deadline=EditorApplication.timeSinceStartup+420;Application.logMessageReceived+=Errors;stack.Push(Flow());return;}
            if(state!=PlayModeStateChange.EnteredEditMode)return;
            Application.logMessageReceived-=Errors;
            foreach(var key in Strings){if(SessionState.GetBool(Flag+key+".had",false))PlayerPrefs.SetString(key,SessionState.GetString(Flag+key,""));else PlayerPrefs.DeleteKey(key);}
            foreach(var key in Ints){if(SessionState.GetBool(Flag+key+".had",false))PlayerPrefs.SetInt(key,SessionState.GetInt(Flag+key,0));else PlayerPrefs.DeleteKey(key);}
            string path=SessionState.GetString(Flag+".settingsPath","");if(SessionState.GetBool(Flag+".settingsHad",false))File.Copy("work/AdminImplementation/SettingsBeforeQA.json",path,true);else if(File.Exists(path))File.Delete(path);
            PlayerPrefs.Save();PlayerProgress.Reload();SessionState.SetBool(Flag,false);stack.Clear();
            log.Add(done?"RESTORED: original profile, selection and settings.":"INTERRUPTED: original profile, selection and settings restored.");File.WriteAllLines(Folder+"/Validation.txt",log);EditorSceneManager.OpenScene("Assets/Game/Scenes/HomeLobby.unity");
        }
        [MenuItem("Gundam/Admin/Restore Last QA Backup")]
        public static void RestoreBackup()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play first");
            var b=JsonUtility.FromJson<Backup>(File.ReadAllText("work/AdminImplementation/PrefsBeforeQA.json"));
            foreach(var p in b.strings){if(p.had)PlayerPrefs.SetString(p.key,p.value);else PlayerPrefs.DeleteKey(p.key);}
            foreach(var p in b.ints){if(p.had)PlayerPrefs.SetInt(p.key,p.number);else PlayerPrefs.DeleteKey(p.key);}
            if(b.settingsHad)File.Copy("work/AdminImplementation/SettingsBeforeQA.json",b.settingsPath,true);
            PlayerPrefs.Save();PlayerProgress.Reload();SessionState.SetBool(Flag,false);
        }
        static void Errors(string text,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)log.Add("UNITY ERROR: "+text);}
        static void Check(bool value,string message){if(!value)throw new InvalidOperationException(message);log.Add("PASS: "+message);File.WriteAllLines(Folder+"/Validation.txt",log);}
        static void Tick()
        {
            if(!SessionState.GetBool(Flag,false)||!EditorApplication.isPlaying||stack.Count==0)return;
            try{if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Admin QA timed out");var current=stack.Peek();if(!current.MoveNext()){stack.Pop();if(stack.Count==0){done=true;File.WriteAllLines(Folder+"/Validation.txt",log);EditorApplication.isPlaying=false;}}else if(current.Current is IEnumerator nested)stack.Push(nested);}
            catch(Exception ex){log.Add("FAIL: "+ex);File.WriteAllLines(Folder+"/Validation.txt",log);stack.Clear();EditorApplication.isPlaying=false;}
        }
        static IEnumerator Delay(double seconds){double until=EditorApplication.timeSinceStartup+seconds;while(EditorApplication.timeSinceStartup<until)yield return null;}
        static IEnumerator Wait(Func<bool> predicate,string label,double seconds=25){double until=EditorApplication.timeSinceStartup+seconds;while(!predicate()&&EditorApplication.timeSinceStartup<until)yield return null;Check(predicate(),label);}
        static void Login()
        {
            Check(AuthSession.TryLocalLogin("admin","admin@2005",out var a,out _),"Requested credentials authenticate against hashed Local Vault");
            AuthSession.ApplyLoginSuccess(a.playerId,a.username,a.commanderName,a.token,null,3,false,false,true,false,a.role);
            AuthSession.ClearOnboardingChoiceFlag();TutorialDirector.ResetSessionUi();
            if(AuthOverlayUi.Instance)typeof(AuthOverlayUi).GetMethod("CloseOverlay",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(AuthOverlayUi.Instance,null);
        }
        static IEnumerator Shot(string name){Canvas.ForceUpdateCanvases();Check(!UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude).Any(t=>t.text.Contains("[MISSING:")||t.text.Contains("@text.")),"Localized UI resolves: "+name);ScreenCapture.CaptureScreenshot(Folder+"/"+name+".png");yield return Delay(.3);}
        static IEnumerator Tabs(string prefix,BattleDebugSession battle=null)
        {
            AdminPanelUI.Open(battle);yield return Delay(.3);Check(AdminPanelUI.IsOpen,"Admin panel opens: "+prefix);
            var panel=UnityEngine.Object.FindFirstObjectByType<AdminPanelUI>();
            for(int i=0;i<4;i++){typeof(AdminPanelUI).GetField("tab",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(panel,i);typeof(AdminPanelUI).GetMethod("Render",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(panel,null);yield return Delay(.15);yield return Shot(prefix+"_Tab"+i);}
            AdminPanelUI.Close();yield return Delay(.2);
        }
        static IEnumerator Load(string scene)
        {
            SortieSession.Mode=0;SortieSession.IsTutorialTrial=false;SortieSession.OnlineRoomCode="";
            // Release previous model/texture sets before loading the next large character fixture.
            var empty=SceneManager.CreateScene("Admin QA transition");SceneManager.SetActiveScene(empty);
            var scenes=new List<Scene>();for(int i=0;i<SceneManager.sceneCount;i++){var s=SceneManager.GetSceneAt(i);if(s!=empty)scenes.Add(s);}
            foreach(var s in scenes){var unload=SceneManager.UnloadSceneAsync(s);if(unload!=null)while(!unload.isDone)yield return null;}
            var cleanup=Resources.UnloadUnusedAssets();while(!cleanup.isDone)yield return null;GC.Collect();
            var load=SceneManager.LoadSceneAsync(scene);while(!load.isDone)yield return null;
            yield return Wait(()=>BattleDebugSession.Current&&BattleDebugSession.Current.Package&&BattleDebugSession.Current.Package.player,"Canonical battle and Admin adapter loaded");yield return Delay(.6);
        }
        static int Completed(CharacterBattlePackage p)=>p.extreme?p.extreme.SkillCompletions:p.unicorn?p.unicorn.SkillCompletions:p.rouge.ActionsResolved;
        static IEnumerator Flow()
        {
            yield return Delay(1);
            Check(!AuthSession.TryLocalLogin("admin","incorrect",out _,out _),"Wrong Admin password is rejected");
            AuthSession.ApplyLoginSuccess(SessionState.GetString(Flag+".pid",""),"admin","Admin","invalid",null,3,false,false,true,false,"admin");
            Check(!AdminAuthorizationService.IsAdmin,"Offline role requires matching Local Vault token, not username or role string");
            bool denied=false;try{PlayerProgress.AdminCommand("currency","credits",1);}catch(UnauthorizedAccessException){denied=true;}Check(denied,"Ordinary session cannot invoke Admin data command");
            AdminPanelUI.Open();Check(!AdminPanelUI.IsOpen,"Ordinary session cannot open Admin UI");
            AuthSession.Logout(UnityEngine.Object.FindAnyObjectByType<HomeLobbyDashboard>());yield return Delay(.3);
            var auth=AuthOverlayUi.Instance;var flags=BindingFlags.NonPublic|BindingFlags.Instance;
            ((TMP_InputField)typeof(AuthOverlayUi).GetField("usernameInput",flags).GetValue(auth)).text="admin";
            ((TMP_InputField)typeof(AuthOverlayUi).GetField("passwordInput",flags).GetValue(auth)).text="admin@2005";
            var localButton=UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Exclude).FirstOrDefault(b=>b.name=="LocalAdminLogin");
            Check(localButton,"Local Admin login button is visible");localButton.onClick.Invoke();yield return Delay(.3);
            Check(AdminAuthorizationService.IsAdmin&&AuthSession.IsOfflineAccount,"Actual login UI enters offline Admin without contacting cloud");
            Login();Check(AdminAuthorizationService.IsAdmin,"Provisioned local account has Admin permission");
            int money=PlayerProgress.Credits;PlayerProgress.AdminCommand("currency","credits",123);Check(PlayerProgress.Credits==money+123,"Admin currency grant updates profile");
            money=PlayerProgress.Crystals;PlayerProgress.AdminCommand("currency","crystals",456);Check(PlayerProgress.Crystals==money+456,"Admin crystal grant updates profile");
            int item=PlayerProgress.Count("xp_chip");PlayerProgress.AdminCommand("item","xp_chip",3);Check(PlayerProgress.Count("xp_chip")==Mathf.Min(9999,item+3),"Admin item grant updates Inventory");
            AdminAuthorizationService.FreePurchase=true;money=PlayerProgress.Credits;Check(PlayerProgress.BuyItem("repair_gel",1,out _),"Admin free purchase succeeds");Check(PlayerProgress.Credits==money,"Free purchase spends no Credits");
            AuthSession.Logout(UnityEngine.Object.FindAnyObjectByType<HomeLobbyDashboard>());Check(!AdminAuthorizationService.IsAdmin&&!AdminAuthorizationService.FreePurchase,"Logout clears Admin and free-purchase permission");Login();
            PlayerProgress.AdminCommand("unlock","",0);Check(new[]{"Extreme","Unicorn","StrikeRouge"}.All(PlayerProgress.OwnsGundam),"Admin unlocks all three supported units");
            PlayerProgress.AdminCommand("level","Extreme",21);Check(PlayerProgress.UnitLevel("Extreme")==21,"Admin max-level command uses current progression cap");PlayerProgress.AdminCommand("level","Extreme",1);
            GameSettingsManager.Current.language=1;GameSettingsManager.Apply(false);yield return Tabs("01_Lobby_VI");
            foreach(string unit in new[]{"Extreme","Unicorn","StrikeRouge"})
            {
                PlayerProgress.SetActiveGundam(unit);yield return Load("Assets/Game/Scenes/Story/Stage_1_1.unity");var d=BattleDebugSession.Current;var p=d.Package;
                d.Preset(0);yield return Wait(()=>d.CanChoose,unit+" skill-test preset gives Player control");
                int hp=p.player.Health;float armor=p.player.Armor;d.SetFlag("armor",true);p.player.ReceivePreciseCombatHit(9999,9999,1,0);Check(p.player.Health==hp&&p.player.Armor==armor,unit+" infinite HP and Armor prevent real incoming damage");
                d.PlayerVitals(hp,Mathf.RoundToInt(armor),0);yield return Delay(.15);Check(d.Burst==5,unit+" infinite Burst refills at runtime");
                for(int slot=0;slot<4;slot++){yield return Wait(()=>d.CanChoose,unit+" ready for skill "+(slot+1));int completed=Completed(p);Check(d.Cast(slot),unit+" DEV cast starts skill "+(slot+1));yield return Wait(()=>Completed(p)>completed,unit+" skill "+(slot+1)+" completes",25);}
                Check(p.Opponents.All(e=>e.Health>=1),unit+" enemy immortality keeps targets available");
                money=PlayerProgress.Credits;Check(!PlayerProgress.AwardVictory(100,1,"admin_qa")&&PlayerProgress.Credits==money,unit+" DEV battle suppresses rewards");
                if(unit=="Extreme")yield return Tabs("02_Battle_VI",d);
                float speed=GameSettingsManager.Current.battleSpeed;d.SetSpeed(.5f);d.ResetFlags();Check(!p.player.InfiniteHealthForTest&&p.Opponents.All(e=>e.MinimumHealthForTest==0)&&GameSettingsManager.Current.battleSpeed==speed,unit+" reset clears immunity and restores speed");
                Check(BattleDebugSession.SuppressRewards,unit+" clearing DEV flags cannot re-enable rewards for same battle");
                if(unit=="Extreme")
                {
                    SortieSession.OnlineRoomCode="admin_qa_online";Check(!d.Allowed,"DEV tools are disabled in online room context");float scale=Time.timeScale;AdminPanelUI.Open(d);yield return Delay(.1);Check(!AdminPanelUI.IsOpen&&Time.timeScale==scale,"Blocked online DEV panel cannot pause online combat");SortieSession.OnlineRoomCode="";
                }
            }
            PlayerProgress.SetActiveGundam("Extreme");yield return Load("Assets/Game/Scenes/Challenge/Challenger_01_Mercury.unity");
            var session=BattleDebugSession.Current;var package=session.Package;session.Preset(0);yield return Wait(()=>session.CanChoose,"Boss test is ready");
            var boss=UnityEngine.Object.FindFirstObjectByType<ChallengeBossController>();Check(boss,"Authored challenge boss exists");
            int turns=boss.CompletedTurns;session.NextBossSkill(0);session.StepEnemy();yield return Wait(()=>boss.CompletedTurns>turns&&session.CanChoose,"DEV step executes one boss turn",30);yield return Delay(.8);Check(boss.CompletedTurns==turns+1,"Single-step does not allow additional enemy turns");
            session.StartExecution();var clash=UnityEngine.Object.FindFirstObjectByType<ExecutionClashController>();yield return Wait(()=>clash.Running,"DEV enters real execution rhythm pipeline");yield return Tabs("03_Execution_VI",session);
            int before=boss.fighter.Health;session.FinishExecution(false);yield return Delay(.5);Check(boss.fighter.Health==Mathf.Min(boss.fighter.maxHealth,before+Mathf.RoundToInt(boss.fighter.maxHealth*.1f))&&boss.fighter.Armor==boss.fighter.maxArmor,"Forced execution loss restores 10% boss HP and full Armor");
            yield return Wait(()=>session.CanChoose,"Control returns after execution loss");session.StartExecution();yield return Wait(()=>clash.Running,"Execution can restart after loss");money=PlayerProgress.Credits;session.FinishExecution(true);yield return Delay(1);Check(package.Victory&&PlayerProgress.Credits==money,"Forced execution win ends fight without reward");
            session.SetFlag("hp",true);AuthSession.Logout(UnityEngine.Object.FindAnyObjectByType<HomeLobbyDashboard>());yield return Delay(.3);Check(!AdminAuthorizationService.IsAdmin&&!package.player.InfiniteHealthForTest&&!AdminPanelUI.IsOpen,"Logout revokes live DEV state and closes UI");
            Check(!log.Any(s=>s.StartsWith("UNITY ERROR:")),"No Unity runtime errors during Admin validation");
            yield return Resources.UnloadUnusedAssets();GC.Collect();
        }
    }
}

