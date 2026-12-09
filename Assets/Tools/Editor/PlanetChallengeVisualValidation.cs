using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using GundamGame.Challenge;
using GundamGame.CombatDemo;
using GundamGame.Story;
[InitializeOnLoad]
public static class PlanetChallengeVisualValidation
{
    const string Flag="Planets.Visual.QA";
    static int Planet=>SessionState.GetInt(Flag+"planet",2);
    static string Folder=>"Docs/Reports/Challenge"+PlanetChallengeAuthoring.Planets[Planet]+"/";
    static int step;static double next,deadline;static bool captured,awaitingClear;
    static PlanetChallengeVisualValidation(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Mode;}
    public static void Start(int planet=2)
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");
        SessionState.SetInt(Flag+"planet",planet);SessionState.SetBool(Flag+"hadEquipped",PlayerPrefs.HasKey(PlayerSelectionData.PreferenceKey));SessionState.SetString(Flag+"equipped",PlayerPrefs.GetString(PlayerSelectionData.PreferenceKey,"Unicorn"));PlayerSelectionData.Equip("Unicorn");SessionState.SetBool(Flag,true);EditorSceneManager.OpenScene(PlanetChallengeAuthoring.ScenePath(Planet));EditorApplication.isPlaying=true;
    }
    static void Mode(PlayModeStateChange change)
    {
        if(!SessionState.GetBool(Flag,false))return;
        if(change==PlayModeStateChange.EnteredPlayMode){step=0;captured=awaitingClear=false;next=0;deadline=EditorApplication.timeSinceStartup+100;}
        if(change==PlayModeStateChange.EnteredEditMode){Time.timeScale=1;if(SessionState.GetBool(Flag+"hadEquipped",false))PlayerSelectionData.Equip(SessionState.GetString(Flag+"equipped","Unicorn"));else PlayerPrefs.DeleteKey(PlayerSelectionData.PreferenceKey);SessionState.SetBool(Flag,false);if(Planet<4)SessionState.SetInt(Flag+"pending",Planet+1);}
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying&&!EditorApplication.isPlayingOrWillChangePlaymode){int pending=SessionState.GetInt(Flag+"pending",-1);if(pending>=0){SessionState.SetInt(Flag+"pending",-1);Start(pending);}return;}
        if(!EditorApplication.isPlaying||!SessionState.GetBool(Flag,false)||EditorApplication.timeSinceStartup<next)return;
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Planet visual inspection timed out");
            var stage=UnityEngine.Object.FindAnyObjectByType<StoryBattleController>();if(!stage||!stage.ActivePackage)return;
            var pack=stage.ActivePackage;var boss=UnityEngine.Object.FindAnyObjectByType<ChallengeBossController>();if(!boss)return;
            if(step==0&&!captured&&!awaitingClear&&!pack.unicorn.CanChooseAction)return;
            pack.SetPaused(true);Time.timeScale=0;
            if(step>=4){boss.FinishAction(false);boss.presentation.ClearTransient();Time.timeScale=1;File.WriteAllText(Folder+"VisualCapture.txt","Captured actual Unity Play Mode poses and VFX for all four planetary boss skills. Screenshots are presentation evidence; functional assertions are in the four validation reports.");EditorApplication.isPlaying=false;return;}
            if(awaitingClear){boss.FinishAction(false);boss.presentation.ClearTransient();step++;captured=awaitingClear=false;next=EditorApplication.timeSinceStartup+.4;return;}
            if(!captured)
            {
                boss.GetComponent<EnemyBrain>().Begin(pack.player);boss.BeginSkill(step,false);boss.Evaluate(boss.FirstHitTime+.01f,c=>{});
                foreach(var motion in UnityEngine.Object.FindObjectsByType<ChallengeEnergyMotion>())typeof(ChallengeEnergyMotion).GetField("started",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(motion,Time.time-.10f);
                captured=true;next=EditorApplication.timeSinceStartup+.5;return;
            }
            ScreenCapture.CaptureScreenshot(Folder+"Skill_"+(step+1)+".png");awaitingClear=true;next=EditorApplication.timeSinceStartup+.5;
        }
        catch(Exception e){Time.timeScale=1;File.WriteAllText(Folder+"VisualCapture.txt",e.ToString());Debug.LogException(e);EditorApplication.isPlaying=false;}
    }
}
