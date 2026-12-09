using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GundamGame;
using GundamGame.CombatDemo;
using GundamGame.Story;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GundamLobby.Editor
{
    [InitializeOnLoad] public static class BetaPlayValidation
    {
        const string Flag="Gundam.Beta.PlayQA",Folder="Docs/Reports/Beta/Play",Account="beta_play_qa";
        static readonly string[] strings={CloudSyncClient.UrlPrefKey,CloudSyncClient.PlayerIdPrefKey,PlayerProgress.SaveKey+"."+Account,PlayerSelectionData.LegacyPreferenceKey+"."+Account,"Gundam.Settings.Json","Gundam.Auth.Token","Gundam.Auth.PlayerId","Gundam.Auth.Username","Gundam.Auth.CommanderName"};
        static readonly string[] integers={"Gundam.Auth.Remember","Gundam.Auth.IsOffline","Gundam.Settings.Language","Gundam.Cloud.Pending."+Account};
        static readonly Stack<IEnumerator> stack=new();static readonly List<string> log=new();
        static double deadline;static bool done;
        static BetaPlayValidation(){EditorApplication.playModeStateChanged+=Mode;EditorApplication.update+=Tick;}
        [MenuItem("Gundam/Beta/Run Beta Play Flow Validation")]
        public static void Run()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Stop Play and fix compilation first.");
            if(SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Save the open scene first.");
            Directory.CreateDirectory(Folder);
            foreach(var key in strings){SessionState.SetBool(Flag+key+".had",PlayerPrefs.HasKey(key));SessionState.SetString(Flag+key,PlayerPrefs.GetString(key));}
            foreach(var key in integers){SessionState.SetBool(Flag+key+".had",PlayerPrefs.HasKey(key));SessionState.SetInt(Flag+key,PlayerPrefs.GetInt(key));}
            string settings=GameSettingsManager.PathName;SessionState.SetString(Flag+".settingsPath",settings);
            SessionState.SetBool(Flag+".settingsHad",File.Exists(settings));if(File.Exists(settings))File.Copy(settings,Folder+"/SettingsBefore.json",true);
            PlayerPrefs.SetString(CloudSyncClient.UrlPrefKey,"http://127.0.0.1:18761");PlayerPrefs.SetInt("Gundam.Auth.Remember",0);PlayerPrefs.Save();
            SessionState.SetBool(Flag,true);EditorSceneManager.OpenScene("Assets/Game/Scenes/HomeLobby.unity");EditorApplication.isPlaying=true;
        }
        static void Mode(PlayModeStateChange state)
        {
            if(!SessionState.GetBool(Flag,false))return;
            if(state==PlayModeStateChange.EnteredPlayMode){log.Clear();stack.Clear();done=false;deadline=EditorApplication.timeSinceStartup+200;Application.logMessageReceived+=Errors;stack.Push(Flow());return;}
            if(state!=PlayModeStateChange.EnteredEditMode)return;
            Application.logMessageReceived-=Errors;
            foreach(var key in strings){if(SessionState.GetBool(Flag+key+".had",false))PlayerPrefs.SetString(key,SessionState.GetString(Flag+key,""));else PlayerPrefs.DeleteKey(key);}
            foreach(var key in integers){if(SessionState.GetBool(Flag+key+".had",false))PlayerPrefs.SetInt(key,SessionState.GetInt(Flag+key,0));else PlayerPrefs.DeleteKey(key);}
            string settings=SessionState.GetString(Flag+".settingsPath","");if(SessionState.GetBool(Flag+".settingsHad",false))File.Copy(Folder+"/SettingsBefore.json",settings,true);else if(File.Exists(settings))File.Delete(settings);
            PlayerPrefs.Save();PlayerProgress.Reload();SessionState.SetBool(Flag,false);stack.Clear();
            log.Add(done?"RESTORED: original settings and account preferences.":"INTERRUPTED: original settings and account preferences restored.");File.WriteAllLines(Folder+"/Validation.txt",log);EditorSceneManager.OpenScene("Assets/Game/Scenes/HomeLobby.unity");
        }
        static void Errors(string text,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)log.Add("UNITY ERROR: "+text);}
        static void Check(bool value,string message){if(!value)throw new InvalidOperationException(message);log.Add("PASS: "+message);}
        static void Tick()
        {
            if(!SessionState.GetBool(Flag,false)||!EditorApplication.isPlaying||stack.Count==0)return;
            try
            {
                if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Beta play validation timed out.");
                var current=stack.Peek();if(!current.MoveNext()){stack.Pop();if(stack.Count==0){done=true;File.WriteAllLines(Folder+"/Validation.txt",log);EditorApplication.isPlaying=false;}}else if(current.Current is IEnumerator nested)stack.Push(nested);
            }
            catch(Exception ex){log.Add("FAIL: "+ex);File.WriteAllLines(Folder+"/Validation.txt",log);EditorApplication.isPlaying=false;stack.Clear();}
        }
        static IEnumerator Delay(double seconds){double until=EditorApplication.timeSinceStartup+seconds;while(EditorApplication.timeSinceStartup<until)yield return null;}
        static IEnumerator Shot(string name)
        {
            var unresolved=UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude).Where(t=>t.text.Contains("[MISSING:")||t.text.Contains("@text.")||t.text.Contains("@legacy.")).Select(t=>t.name+": "+t.text).ToArray();
            Check(unresolved.Length==0,"No unresolved localization markers in "+name+(unresolved.Length>0?" / "+string.Join("; ",unresolved):""));
            ScreenCapture.CaptureScreenshot(Folder+"/"+name+".png");yield return Delay(.35);
        }
        static IEnumerator Flow()
        {
            yield return Delay(1);
            AuthSession.ApplyLoginSuccess(Account,"Beta QA","Beta QA","",null,3,true,false,true,false);
            PlayerProgress.SetTutorialStatus(3);AuthSession.ClearOnboardingChoiceFlag();TutorialDirector.ResetSessionUi();yield return Delay(.8);
            if(AuthOverlayUi.Instance)typeof(AuthOverlayUi).GetMethod("CloseOverlay",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(AuthOverlayUi.Instance,null);
            var dashboard=UnityEngine.Object.FindFirstObjectByType<HomeLobbyDashboard>();Check(dashboard&&dashboard.ActiveUnit.id=="Extreme","Fresh ONEX equipped in Lobby");
            Check(AudioManager.Instance&&UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude).Any(s=>s.isPlaying),"Lobby background music is playing");
            GameSettingsManager.Current.language=0;GameSettingsManager.Apply();yield return Delay(.4);yield return Shot("01_Lobby_EN");
            Check(!GameItems.Find("xp_chip").name.Contains("CHIP DỮ"),"Item data resolves in English");
            dashboard.inventory.Open();yield return Delay(.6);Check(dashboard.inventory.PreviewModel,"ONEX Inventory preview opens");yield return Shot("02_Inventory_EN");dashboard.inventory.Close();
            SettingsPanelUI.Open();yield return Delay(.5);Check(SettingsPanelUI.IsOpen,"Shared settings panel opens");yield return Shot("03_Settings_EN");
            GameSettingsManager.Current.language=1;GameSettingsManager.Apply();yield return Delay(.4);Check(GameItems.Find("xp_chip").name.Contains("CHIP DỮ"),"Item data hot-swaps to Vietnamese");SettingsPanelUI.Close();
            dashboard.striker.Open();dashboard.striker.Select(0);yield return Delay(.3);Check(!PlayerProgress.OwnsGundam("Unicorn"),"Unicorn remains locked");dashboard.striker.ConfirmSelection();yield return Delay(.4);Check(dashboard.shopPanel.IsOpen&&!PlayerProgress.OwnsGundam("Unicorn"),"Locked unit opens Shop without automatic purchase");dashboard.shopPanel.Close();
            yield return Shot("04_Lobby_VI");
            SortieSession.Mode=0;SortieSession.IsTutorialTrial=false;
            var load=SceneManager.LoadSceneAsync("Assets/Game/Scenes/Story/Stage_1_1.unity");while(!load.isDone)yield return null;
            StoryBattleController story;do{yield return null;story=UnityEngine.Object.FindFirstObjectByType<StoryBattleController>();}while(!story||!story.ActivePackage);
            yield return Delay(.8);var package=story.ActivePackage;
            Check(package.extreme&&UnityEngine.Object.FindFirstObjectByType<StoryBattleHud>(),"ONEX uses the shared Story HUD");
            foreach(var enemy in package.Opponents)enemy.MinimumHealthForTest=1;
            BattlePauseOverlay.Show();yield return Delay(.2);Check(Time.timeScale==0&&package.IsPaused,"Pause freezes battle and gameplay state");
            SettingsPanelUI.Open();yield return Delay(.3);Check(SettingsPanelUI.IsOpen,"Settings opens from paused battle");SettingsPanelUI.Close();UnityEngine.Object.FindFirstObjectByType<BattlePauseOverlay>().Resume();
            Check(Time.timeScale>0&&!package.IsPaused,"Resume restores battle state");yield return Delay(.15);yield return Shot("05_ONEX_Story_VI");
            package.SetEnemiesFrozenForTest(true);
            for(int i=0;i<4;i++)
            {
                double wait=EditorApplication.timeSinceStartup+12;while(!package.extreme.Ready&&EditorApplication.timeSinceStartup<wait)yield return null;
                package.FillBurst();int before=package.extreme.SkillCompletions;Check(package.extreme.Cast(i),"ONEX skill "+(i+1)+" starts");
                wait=EditorApplication.timeSinceStartup+16;while(package.extreme.SkillCompletions==before&&EditorApplication.timeSinceStartup<wait)yield return null;
                Check(package.extreme.SkillCompletions>before,"ONEX skill "+(i+1)+" completes");
            }
            Check(!UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude).Any(t=>t.text.Contains("[MISSING:")),"No missing localization keys in live battle");
            ExecutionRhythmCoreValidation.Run(Check);
            yield return Shot("06_ONEX_AfterSkills");
            PlayerProgress.GrantTutorialBonus(18000,1000,null,0,"Isolated QA funds");
            Check(PlayerProgress.BuyGundam("Unicorn",out _),"QA unlocks Unicorn through purchase");Check(PlayerProgress.BuyGundam("StrikeRouge",out _),"QA unlocks Rouge through purchase");
            foreach(string id in new[]{"Unicorn","StrikeRouge"})
            {
                PlayerProgress.SetActiveGundam(id);load=SceneManager.LoadSceneAsync("Assets/Game/Scenes/Story/Stage_1_1.unity");while(!load.isDone)yield return null;
                do{yield return null;story=UnityEngine.Object.FindFirstObjectByType<StoryBattleController>();}while(!story||!story.ActivePackage);
                package=story.ActivePackage;package.SetEnemiesFrozenForTest(true);foreach(var enemy in package.Opponents)enemy.MinimumHealthForTest=1;
                for(int slot=0;slot<4;slot++)
                {
                    double until=EditorApplication.timeSinceStartup+15;while(!(package.unicorn?package.unicorn.CanChooseAction:package.rouge.Phase==RougeBattleDemo.BattlePhase.PlayerTurn)&&EditorApplication.timeSinceStartup<until)yield return null;
                    package.FillBurst();int before=package.unicorn?package.unicorn.SkillCompletions:package.rouge.ActionsResolved;
                    bool cast=package.unicorn?package.unicorn.SelectSkill(slot)&&package.unicorn.ExecuteSkill():package.rouge.TryUseSkill(slot);Check(cast,id+" skill "+(slot+1)+" starts");
                    until=EditorApplication.timeSinceStartup+18;while((package.unicorn?package.unicorn.SkillCompletions:package.rouge.ActionsResolved)==before&&EditorApplication.timeSinceStartup<until)yield return null;
                    Check((package.unicorn?package.unicorn.SkillCompletions:package.rouge.ActionsResolved)>before,id+" skill "+(slot+1)+" completes");
                }
                yield return Shot("07_"+id+"_Skills");
            }
            PlayerProgress.SetActiveGundam("Extreme");load=SceneManager.LoadSceneAsync("Assets/Game/Scenes/Challenge/Challenger_01_Mercury.unity");while(!load.isDone)yield return null;
            do{yield return null;story=UnityEngine.Object.FindFirstObjectByType<StoryBattleController>();}while(!story||!story.ActivePackage);
            package=story.ActivePackage;package.player.InfiniteHealthForTest=true;
            var boss=UnityEngine.Object.FindFirstObjectByType<GundamGame.Challenge.ChallengeBossController>();Check(boss&&boss.Package==package,"Mercury boss binds ONEX without Rouge fallback");
            double readyAt=EditorApplication.timeSinceStartup+15;while(!package.extreme.Ready&&EditorApplication.timeSinceStartup<readyAt)yield return null;
            Check(boss.CompletedTurns>0,"ONEX uses the authored boss AI/timeline for an enemy turn");
            package.SetEnemiesFrozenForTest(true);boss.fighter.ApplyBossVitals(Mathf.RoundToInt(boss.fighter.maxHealth*.45f),0,0,false);package.FillBurst();Check(package.extreme.Cast(3),"ONEX Ultimate starts against weakened boss");
            var clash=UnityEngine.Object.FindFirstObjectByType<GundamGame.Challenge.ExecutionClashController>();
            readyAt=EditorApplication.timeSinceStartup+12;while(!clash.Running&&EditorApplication.timeSinceStartup<readyAt)yield return null;
            Check(clash.Running,"ONEX Ultimate opens execution rhythm");yield return Shot("08_ONEX_Mercury_Rhythm");
            BattlePauseOverlay.Show();yield return Delay(.15);Check(clash.Rhythm.Suspended,"Shared pause suspends the rhythm clock");UnityEngine.Object.FindFirstObjectByType<BattlePauseOverlay>().Resume();yield return Delay(.8);
            int beforeFail=boss.fighter.Health;clash.Finish(false);yield return Delay(.3);
            Check(boss.fighter.Health==Mathf.Min(boss.fighter.maxHealth,beforeFail+Mathf.RoundToInt(boss.fighter.maxHealth*.1f))&&boss.fighter.Armor==boss.fighter.maxArmor,"Failed execution restores 10% boss HP and full Armor");
            int afterFail=boss.fighter.Health;yield return Delay(.7);Check(boss.fighter.Health==afterFail&&!package.extreme.IsCasting,"ONEX drops remaining Ultimate hits after execution");
            readyAt=EditorApplication.timeSinceStartup+12;while(!package.extreme.Ready&&EditorApplication.timeSinceStartup<readyAt)yield return null;
            boss.fighter.ApplyBossVitals(Mathf.RoundToInt(boss.fighter.maxHealth*.45f),0,0,false);package.FillBurst();Check(package.extreme.Cast(3),"ONEX can retry execution");
            readyAt=EditorApplication.timeSinceStartup+12;while(!clash.Running&&EditorApplication.timeSinceStartup<readyAt)yield return null;Check(clash.Running,"Second execution starts");clash.Finish(true);yield return Delay(.4);
            Check(!boss.fighter.IsAlive&&package.Victory,"Successful ONEX execution wins the boss encounter");yield return Shot("09_ONEX_Mercury_Victory");
        }
    }
}
