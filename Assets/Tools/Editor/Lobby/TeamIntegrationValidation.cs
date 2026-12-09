using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using GundamGame.CombatDemo;
using GundamGame.Story;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GundamLobby.Editor
{
    [InitializeOnLoad]
    public static class TeamIntegrationValidation
    {
        const string Flag="TeamIntegration.QA", Folder="Docs/Reports/TeamIntegration20261208";
        static readonly string[] StringKeys={PlayerSelectionData.PreferenceKey,PlayerProgress.SaveKey,CloudSyncClient.UrlPrefKey,CloudSyncClient.PlayerIdPrefKey,
            "Gundam.Auth.Token","Gundam.Auth.PlayerId","Gundam.Auth.Username","Gundam.Auth.CommanderName",PlayerProgress.SaveKey+".mergeqa_alpha",PlayerProgress.SaveKey+".mergeqa_beta"};
        static readonly string[] IntKeys={"Gundam.Auth.Remember","Gundam.Auth.IsOffline"};
        static readonly List<string> log=new();
        static readonly Stack<IEnumerator> stack=new();
        static double deadline;
        static bool completed;
        static TeamIntegrationValidation(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Mode;}

        [MenuItem("Gundam/Integration/Validate Team Merge")]
        public static void Run()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Stop Play and resolve compiler errors first.");
            if(SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Save the scene first.");
            Directory.CreateDirectory(Folder);
            foreach(var k in StringKeys){SessionState.SetBool(Flag+k+".had",PlayerPrefs.HasKey(k));SessionState.SetString(Flag+k,PlayerPrefs.GetString(k,""));}
            foreach(var k in IntKeys){SessionState.SetBool(Flag+k+".had",PlayerPrefs.HasKey(k));SessionState.SetInt(Flag+k,PlayerPrefs.GetInt(k));}
            PlayerPrefs.SetInt("Gundam.Auth.Remember",0);PlayerPrefs.SetString(CloudSyncClient.UrlPrefKey,"http://127.0.0.1:18761");PlayerPrefs.Save();
            SessionState.SetBool(Flag,true);EditorSceneManager.OpenScene(UIIntegrationAuthoring.ScenePath);EditorApplication.isPlaying=true;
        }
        static void Mode(PlayModeStateChange state)
        {
            if(!SessionState.GetBool(Flag,false))return;
            if(state==PlayModeStateChange.EnteredPlayMode){log.Clear();stack.Clear();completed=false;deadline=EditorApplication.timeSinceStartup+220;Application.logMessageReceived+=Log;stack.Push(Flow());}
            if(state!=PlayModeStateChange.EnteredEditMode)return;
            Application.logMessageReceived-=Log;
            foreach(var k in StringKeys){if(SessionState.GetBool(Flag+k+".had",false))PlayerPrefs.SetString(k,SessionState.GetString(Flag+k,""));else PlayerPrefs.DeleteKey(k);}
            foreach(var k in IntKeys){if(SessionState.GetBool(Flag+k+".had",false))PlayerPrefs.SetInt(k,SessionState.GetInt(Flag+k,0));else PlayerPrefs.DeleteKey(k);}
            PlayerPrefs.Save();PlayerProgress.Reload();SessionState.SetBool(Flag,false);stack.Clear();
            log.Add(completed?"RESTORED: original profile, selected unit, remembered session and cloud settings.":"FAIL: interrupted; original preferences restored.");
            File.WriteAllLines(Folder+"/UnityValidation.txt",log);
            EditorSceneManager.OpenScene(UIIntegrationAuthoring.ScenePath);
        }
        static void Log(string message,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)log.Add("UNITY ERROR: "+message);}
        static void Check(bool ok,string message){if(!ok)throw new InvalidOperationException(message);log.Add("PASS: "+message);}
        static void Tick()
        {
            if(!SessionState.GetBool(Flag,false)||!EditorApplication.isPlaying||stack.Count==0)return;
            try{
                if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Team integration validation timed out.");
                var current=stack.Peek();if(!current.MoveNext())stack.Pop();else if(current.Current is IEnumerator nested)stack.Push(nested);
                if(stack.Count>0)return;
                Check(!log.Any(l=>l.StartsWith("UNITY ERROR:")),"No Unity errors in integration flow");log.Add("RESULT: PASS");completed=true;EditorApplication.isPlaying=false;
            }catch(Exception e){log.Add("FAIL: "+e);completed=true;stack.Clear();EditorApplication.isPlaying=false;}
            File.WriteAllLines(Folder+"/UnityValidation.txt",log);
        }
        static IEnumerator Delay(float seconds){double end=EditorApplication.timeSinceStartup+seconds;while(EditorApplication.timeSinceStartup<end)yield return null;}
        static void Login(string id,bool fresh,string json=null,int tutorial=3)
        {
            AuthSession.ApplyLoginSuccess(id,id,id,"",json,tutorial,fresh,false,true,false);
            AuthSession.ClearOnboardingChoiceFlag();
            if(AuthOverlayUi.Instance)typeof(AuthOverlayUi).GetMethod("CloseOverlay",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(AuthOverlayUi.Instance,null);
        }
        static IEnumerator Flow()
        {
            yield return Delay(1.5f);
            Check(AuthOverlayUi.IsBlocking&&!AuthSession.IsAuthenticated,"Login overlay opens before Lobby interaction");
            ScreenCapture.CaptureScreenshot(Folder+"/01_Login.png");yield return Delay(.3f);
            if(CloudSyncClient.Instance)UnityEngine.Object.Destroy(CloudSyncClient.Instance.gameObject);
            Check(AuthSession.ValidateUsername("mergeqa_alpha",out _)&&!AuthSession.ValidateUsername("bad user",out _),"Username validation accepts/rejects expected input");
            Check(AuthSession.ValidatePassword("test_secret",out _)&&!AuthSession.ValidatePassword("1",out _),"Password validation is active");
            Login("mergeqa_alpha",true);
            Check(PlayerProgress.CommanderLevel==1&&PlayerProgress.ActiveGundam=="Unicorn","New account starts at level 1 with Unicorn");
            Check(PlayerProgress.Credits==1500,"New account receives independent starting balance");
            PlayerProgress.GrantTutorialBonus(321,0,null,0,"Isolated integration test");
            PlayerProgress.SetTutorialStatus(3);
            PlayerProgress.SetActiveGundam("Extreme");
            PlayerProgress.MarkStageCleared("1-1");
            string alpha=PlayerProgress.ExportJson();int alphaCredits=PlayerProgress.Credits;
            Login("mergeqa_beta",true);
            Check(PlayerProgress.Credits==1500&&PlayerProgress.CommanderLevel==1&&!PlayerProgress.IsStageCleared("1-1"),"Second account does not inherit credits, level or cleared stages");
            Check(PlayerProgress.ActiveGundam=="Unicorn"&&PlayerSelectionData.EquippedId=="Unicorn","Second account does not inherit first account's equipped ONEX");
            Login("mergeqa_alpha",false,null);
            Check(PlayerProgress.Credits==alphaCredits&&PlayerProgress.IsStageCleared("1-1")&&PlayerSelectionData.EquippedId=="Extreme","Returning to account restores its own progression and Gundam");
            var dash=UnityEngine.Object.FindAnyObjectByType<HomeLobbyDashboard>();var selector=dash.striker;
            var upgrades=UnityEngine.Object.FindAnyObjectByType<LobbyStatUpgradePanel>();
            Check(upgrades&&upgrades.costLabel&&upgrades.ownedLabel&&upgrades.plusButtons.All(b=>b),"Upgrade UI has live bindings after merge");
            upgrades.Refresh();
            Check(upgrades.ownedLabel.text.Contains(alphaCredits.ToString("N0")),"Upgrade UI displays the current account's balance");
            Check(selector.catalog.units.Select(u=>u.id).SequenceEqual(new[]{"Unicorn","StrikeRouge","Extreme"}),"Playable roster retains Unicorn / Rouge / ONEX");
            selector.Open();selector.Select(2);yield return Delay(.5f);
            Check(selector.PreviewModel.GetComponent<LobbyPreviewAnimation>()?.unitId=="Extreme","ONEX preview remains animated after auth switch");
            ScreenCapture.CaptureScreenshot(Folder+"/02_ONEX_Vietnamese.png");yield return Delay(.3f);selector.Close();
            Check(GundamGame.Loc.Text("INVENTORY")!="INVENTORY","Vietnamese localizer translates core navigation");
            dash.inventory.Open();yield return Delay(.4f);
            Check(dash.inventory.IsOpen&&dash.inventory.PreviewModel,"Account inventory opens with a valid Gundam model");
            dash.inventory.Close();dash.shopPanel.Open();yield return Delay(.4f);
            Check(dash.shopPanel.IsOpen,"Localized Shop opens after account switch");dash.shopPanel.Close();
            dash.weaponry.Open();yield return Delay(.4f);
            Check(dash.weaponry.IsOpen&&dash.weaponry.PreviewModel,"Localized Weaponry opens with the selected Gundam");dash.weaponry.Close();
            dash.battlePanel.Open();yield return Delay(.3f);
            Check(dash.battlePanel.IsOpen&&dash.battlePanel.catalog.modes.Length==4,"Four-mode Battle navigation opens");
            dash.battlePanel.SelectMode(2);dash.battlePanel.Launch();yield return Delay(.5f);
            Check(dash.battlePanel.challengeFlow.IsOpen,"Challenge still opens Solar Conquest");
            for(int i=0;i<5;i++){dash.battlePanel.challengeFlow.SelectPlanet(i);Check(dash.battlePanel.challengeFlow.CanStartPlanet(i),"Challenge planet "+i+" remains startable");}
            dash.battlePanel.challengeFlow.Close();yield return Delay(.4f);dash.battlePanel.Close();
            var online=OnlineSquadPanel.For(dash);online.Open("PVP ARENA","PVP_ARENA",null);yield return Delay(.35f);
            Check(OnlineSquadPanel.IsOpen,"Online room UI opens with auth-enabled identity");
            typeof(OnlineSquadPanel).GetMethod("Close",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).Invoke(online,null);
            PlayerProgress.SetTutorialStatus(1);TutorialDirector.BeginOnboarding(dash);yield return Delay(.4f);
            Check(TutorialDirector.Instance&&TutorialDirector.IsTutorialActive&&TutorialSpotlightUi.IsModalBlocking,"Tutorial starts with spotlight and tracker");
            ScreenCapture.CaptureScreenshot(Folder+"/03_Tutorial.png");yield return Delay(.3f);
            TutorialDirector.ResetSessionUi();
            SortieSession.Mode=0;SortieSession.IsTutorialTrial=true;
            PlayerProgress.SetActiveGundam("Unicorn");
            var load=SceneManager.LoadSceneAsync("Assets/Game/Scenes/Story/Stage_1_2.unity");while(!load.isDone)yield return null;
            StoryBattleController story;
            do{yield return null;story=UnityEngine.Object.FindAnyObjectByType<StoryBattleController>();}while(!story||!story.ActivePackage);
            yield return Delay(1);
            var coach=UnityEngine.Object.FindAnyObjectByType<BattleTutorialCoach>();
            Check(coach&&story.ActivePackage.unicorn,"Tutorial trial starts on StreetCity with Unicorn and live combat coach");
            Check(story.ActivePackage.Opponents.Length==3&&story.ActivePackage.player.IsAlive,"Trial retains enemy formation and live player");
            ExecutionRhythmCoreValidation.Run(Check);
            ScreenCapture.CaptureScreenshot(Folder+"/04_TutorialBattle.png");yield return Delay(.3f);
        }
    }
}
