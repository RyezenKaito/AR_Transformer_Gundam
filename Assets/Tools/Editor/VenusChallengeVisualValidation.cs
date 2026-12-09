using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using GundamGame.Challenge;
using GundamGame.CombatDemo;
using GundamGame.Story;
[InitializeOnLoad]
public static class VenusChallengeVisualValidation
{
    const string Flag="Venus.Visual.QA";
    static int step;static double next,deadline;static bool captured,awaitingClear;
    static VenusChallengeVisualValidation(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Mode;}
    public static void Start()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");
        SessionState.SetBool(Flag+"hadEquipped",PlayerPrefs.HasKey(PlayerSelectionData.PreferenceKey));SessionState.SetString(Flag+"equipped",PlayerPrefs.GetString(PlayerSelectionData.PreferenceKey,"Unicorn"));PlayerSelectionData.Equip("Unicorn");SessionState.SetBool(Flag,true);EditorSceneManager.OpenScene(VenusChallengeAuthoring.ScenePath);EditorApplication.isPlaying=true;
    }
    static void Mode(PlayModeStateChange change)
    {
        if(!SessionState.GetBool(Flag,false))return;
        if(change==PlayModeStateChange.EnteredPlayMode){step=0;captured=awaitingClear=false;next=0;deadline=EditorApplication.timeSinceStartup+100;}
        if(change==PlayModeStateChange.EnteredEditMode){Time.timeScale=1;if(SessionState.GetBool(Flag+"hadEquipped",false))PlayerSelectionData.Equip(SessionState.GetString(Flag+"equipped","Unicorn"));else PlayerPrefs.DeleteKey(PlayerSelectionData.PreferenceKey);SessionState.SetBool(Flag,false);}
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying||!SessionState.GetBool(Flag,false)||EditorApplication.timeSinceStartup<next)return;
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Venus visual inspection timed out");
            var stage=UnityEngine.Object.FindAnyObjectByType<StoryBattleController>();if(!stage||!stage.ActivePackage)return;
            var pack=stage.ActivePackage;var boss=UnityEngine.Object.FindAnyObjectByType<ChallengeBossController>();if(!boss)return;
            if(step==0&&!captured&&!awaitingClear&&!pack.unicorn.CanChooseAction)return;
            pack.SetPaused(true);Time.timeScale=0;
            if(step>=4){boss.FinishAction(false);boss.presentation.ClearTransient();Time.timeScale=1;File.WriteAllText("Docs/Reports/ChallengeVenus/VisualCapture.txt","Captured actual Unity Play Mode poses and VFX for all four Hao Ling skills. Screenshots are presentation evidence; functional assertions are in the four validation reports.");EditorApplication.isPlaying=false;return;}
            if(awaitingClear){boss.FinishAction(false);boss.presentation.ClearTransient();step++;captured=awaitingClear=false;next=EditorApplication.timeSinceStartup+.4;return;}
            if(!captured)
            {
                boss.GetComponent<EnemyBrain>().Begin(pack.player);boss.BeginSkill(step,false);boss.Evaluate(boss.FirstHitTime+.01f,c=>{});
                foreach(var motion in UnityEngine.Object.FindObjectsByType<ChallengeEnergyMotion>())typeof(ChallengeEnergyMotion).GetField("started",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(motion,Time.time-.10f);
                captured=true;next=EditorApplication.timeSinceStartup+.5;return;
            }
            ScreenCapture.CaptureScreenshot("Docs/Reports/ChallengeVenus/Skill_"+(step+1)+".png");awaitingClear=true;next=EditorApplication.timeSinceStartup+.5;
        }
        catch(Exception e){Time.timeScale=1;File.WriteAllText("Docs/Reports/ChallengeVenus/VisualCapture.txt",e.ToString());Debug.LogException(e);EditorApplication.isPlaying=false;}
    }
}
