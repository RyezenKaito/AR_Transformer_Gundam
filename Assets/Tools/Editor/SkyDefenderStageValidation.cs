using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using GundamGame.Story;
using GundamGame.Story.Boss;
using GundamGame.CombatDemo;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
public static class SkyDefenderStageValidation
{
    const string Flag="Stage13.Validation.Active",Report="Docs/Reports/Stage13/Validation.txt";
    static double deadline;
    static int step;
    static StringBuilder log=new();
    static SkyDefenderStageValidation(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=OnMode;}
    [MenuItem("Gundam/Story/Validate Stage 1-3")]
    public static void Run()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");
        Directory.CreateDirectory("Docs/Reports/Stage13");
        SnapshotPrefs();
        SessionState.SetString(Flag+"Integration","");
        EditorSceneManager.OpenScene(SkyDefenderStageAuthoring.ScenePath);
        SessionState.SetBool(Flag,true);EditorApplication.isPlaying=true;
    }
    public static void RunIntegration(string unit,bool lose=false)
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");
        SnapshotPrefs();PlayerSelectionData.Equip(unit);SessionState.SetString(Flag+"Integration",unit);SessionState.SetBool(Flag+"Lose",lose);nextStep=0;
        EditorSceneManager.OpenScene("Assets/Game/Scenes/HomeLobby.unity");
        SessionState.SetBool(Flag,true);EditorApplication.isPlaying=true;
    }
    static void OnMode(PlayModeStateChange change)
    {
        if(change==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Flag,false))
        {step=0;log=new StringBuilder();deadline=EditorApplication.timeSinceStartup+70;}
        if(change==PlayModeStateChange.EnteredEditMode&&SessionState.GetBool(Flag,false)){RestorePrefs();SessionState.SetBool(Flag,false);}
    }
    static void Check(bool value,string message)
    {if(!value)throw new InvalidOperationException(message);log.AppendLine("PASS: "+message);}
    static void Tick()
    {
        if(!EditorApplication.isPlaying||!SessionState.GetBool(Flag,false))return;
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Stage start timeout.");
            if(!string.IsNullOrEmpty(SessionState.GetString(Flag+"Integration",""))){IntegrationTick();return;}
            var stage=UnityEngine.Object.FindAnyObjectByType<StoryBattleController>();
            if(!stage||!stage.ActivePackage)return;
            var pack=stage.ActivePackage;
            if(pack.unicorn&&!pack.unicorn.HasStarted)return;
            var boss=UnityEngine.Object.FindAnyObjectByType<SkyDefenderBoss>();
            if(!boss)throw new InvalidOperationException("Boss not instantiated.");
            var encounter=UnityEngine.Object.FindAnyObjectByType<SkyBossEncounter>();
            if(step==0)
            {
                Check(pack.Opponents.Length==1&&pack.Opponents[0]==boss.fighter,"One Sky Defender boss instantiated from stage data");
                Check(boss.fighter.Health==15000&&Mathf.Approximately(boss.fighter.Armor,4000),"15000 HP and 4000 Shield");
                Check(pack.battleCamera.farClipPlane>=8000,"Orbital map far clip retains planets and station");
                Check(EditorBuildSettings.scenes.Any(s=>s.enabled&&s.path==SkyDefenderStageAuthoring.ScenePath),"Stage 1-3 enabled in Build Settings");
                Check(AssetDatabase.LoadAssetAtPath<StoryStage>("Assets/Game/Features/Story/Data/Chapter 1 1-2.asset").nextStage.stageId=="1-3","1-2 next-stage link resolves to 1-3");
                Check(pack.GetComponentsInChildren<MonoBehaviour>(true).All(c=>c!=null),"Combat package has no missing scripts");
                foreach(var move in boss.profile.moves)
                {Check(AnimationUtility.GetCurveBindings(move.timeline).Length>=12&&Mathf.Approximately(move.timeline.frameRate,30),move.label+" has baked 30 FPS joint curves");}
                ScreenCapture.CaptureScreenshot("Docs/Reports/Stage13/Battle.png");
                step=1;deadline=EditorApplication.timeSinceStartup+60;return;
            }
            if(step==1)
            {
                if(pack.unicorn&&pack.unicorn.State==GundamGame.Unicorn.UnicornCombatDemo.Phase.Deploying)return;
                pack.SetPaused(true);
                var brain=boss.GetComponent<EnemyBrain>();Vector3 home=boss.transform.localPosition;Quaternion rotation=boss.transform.localRotation;
                for(int skill=0;skill<5;skill++)
                {
                    boss.ResetBoss();brain.Begin(pack.player);boss.BeginSkill(skill);
                    var cues=new List<EnemyProfile.Cue>();boss.Evaluate(boss.Duration,c=>cues.Add(c));
                    int expected=boss.ActiveMove.hits;
                    Check(cues.Count(c=>c==EnemyProfile.Cue.Hit)==(skill==3?0:expected),"Skill "+skill+" exact hit events dispatched even over a skipped frame");
                    Check(cues.Contains(EnemyProfile.Cue.Warn)&&cues.Contains(EnemyProfile.Cue.Recover),"Skill "+skill+" anticipation and recovery events exist");
                    brain.Finish();
                    Check(Vector3.Distance(home,boss.transform.localPosition)<.001f&&Quaternion.Angle(rotation,boss.transform.localRotation)<.01f,"Skill "+skill+" returns to original formation pose");
                }
                boss.ResetBoss();boss.fighter.ApplyBossVitals(15000,4000,0,false);
                boss.PlayerUltimateActive=false;boss.fighter.ReceiveCombatHit(100,10);
                Check(boss.fighter.Health==15000&&boss.fighter.Armor<4000,"Shield-first hits do not leak HP before Shield breaks");
                brain.Begin(pack.player);boss.BeginSkill(2);boss.Evaluate(.1f,c=>{});
                var funnel=boss.presentation.GetFunnel(0);Check(funnel&&funnel.Alive,"Funnel detaches as targetable unit");
                funnel.TakeHit(100);Check(funnel.Alive,"200 HP funnel survives one 100 damage interception");funnel.TakeHit(100);Check(!funnel.Alive,"Second interception destroys funnel");
                int hitCount=0;boss.Evaluate(boss.Duration,c=>{if(c==EnemyProfile.Cue.Hit)hitCount++;});Check(hitCount==3,"Destroyed funnel cancels its own beam hit");brain.Finish();boss.presentation.ClearTransient();
                boss.fighter.ApplyBossVitals(7499,0,0,false);boss.Observe(.1f);
                Check(boss.Overdrive,"Strictly below 50 percent enters Overdrive");
                brain.Begin(pack.player);boss.BeginSkill(0);Check(boss.ActiveMove.hits==5,"Overdrive Volley expands to five beams");
                boss.BeginSkill(2);Check(boss.ActiveMove.hits==6,"Overdrive Funnel expands to six emitters");brain.Finish();
                boss.fighter.ApplyBossVitals(100,0,0,false);boss.PlayerUltimateActive=true;boss.fighter.ReceivePreciseCombatHit(1,1,1,0);
                Check(!boss.ClashActive,"Nonlethal Ultimate never triggers Audition");
                boss.fighter.ApplyBossVitals(100,0,0,false);boss.PlayerUltimateActive=true;boss.fighter.ReceivePreciseCombatHit(1000,100,1,0);
                Check(boss.ClashActive&&encounter.Running&&boss.fighter.Health==1,"Lethal Ultimate below half locks boss at 1 HP and starts Audition");
                boss.fighter.ReceiveCombatHit(1000,1000);
                Check(boss.fighter.Health==1,"Boss cannot take damage during execution clash");
                ScreenCapture.CaptureScreenshot("Docs/Reports/Stage13/Audition.png");
                step=2;return;
            }
            if(step==2)
            {
                encounter.Finish(false);
                Check(boss.fighter.Health==1500&&Mathf.Approximately(boss.fighter.Armor,4000)&&boss.Overdrive,"Audition loss restores 10 percent max HP and full Shield in Overdrive");
                Check(!boss.ClashActive&&Mathf.Approximately(Time.timeScale,1),"Loss restores timescale and releases clash lock");
                boss.PlayerUltimateActive=true;boss.fighter.ApplyBossVitals(100,0,0,false);boss.fighter.ReceiveCombatHit(1000,1000);
                Check(!boss.ClashActive,"Five-second clash lockout prevents immediate retrigger");
                boss.Observe(5.1f);boss.fighter.ApplyBossVitals(100,0,0,false);boss.fighter.ReceiveCombatHit(1000,1000);
                Check(boss.ClashActive,"Clash can trigger again after lockout");
                encounter.Finish(true);Check(boss.fighter.Health==0&&!boss.ClashActive&&Mathf.Approximately(Time.timeScale,1),"Audition victory kills boss once and restores time");
                Rules();
                File.WriteAllText(Report,log.ToString()+"\nRESULT: PASS\n");
                Debug.Log("STAGE13_VALIDATION_PASS");EditorApplication.isPlaying=false;
                step=3;
            }
        }
        catch(Exception e)
        {
            string tag=SessionState.GetString(Flag+"Integration","");File.WriteAllText(tag.Length>0?"Docs/Reports/Stage13/Integration_"+tag+".txt":Report,log.ToString()+"\nFAIL: "+e);Debug.LogException(e);Time.timeScale=1;EditorApplication.isPlaying=false;
        }
    }
    static double nextStep;
    static void IntegrationTick()
    {
        const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        if(EditorApplication.timeSinceStartup<nextStep)return;
        if(step<4)
        {
            var flow=UnityEngine.Object.FindAnyObjectByType<GundamLobby.LobbyStoryFlow>();if(!flow)return;
            if(step==0){flow.Open();step++;nextStep=EditorApplication.timeSinceStartup+1;return;}
            if(step==1){Check(flow.CurrentPage==GundamLobby.LobbyStoryFlow.Page.Modes,"Lobby opens Battle mode view");typeof(GundamLobby.LobbyStoryFlow).GetMethod("ShowChapters",flags).Invoke(flow,null);step++;nextStep=EditorApplication.timeSinceStartup+1;return;}
            if(step==2){Check(flow.CurrentPage==GundamLobby.LobbyStoryFlow.Page.Chapters,"Story chapter map opens");typeof(GundamLobby.LobbyStoryFlow).GetMethod("ShowStages",flags).Invoke(flow,null);step++;nextStep=EditorApplication.timeSinceStartup+1;return;}
            if(step==3)
            {
                Check(flow.CurrentPage==GundamLobby.LobbyStoryFlow.Page.Stages,"Chapter stage drawer opens");
                var select=typeof(GundamLobby.LobbyStoryFlow).GetMethod("SelectMission",flags);
                for(int i=0;i<3;i++){select.Invoke(flow,new object[]{i});Check(flow.SelectedStage.stageId=="1-"+(i+1),"Stage selection resolves 1-"+(i+1));}
                ScreenCapture.CaptureScreenshot("Docs/Reports/Stage13/LobbyStages.png");
                typeof(GundamLobby.LobbyStoryFlow).GetMethod("Deploy",flags).Invoke(flow,null);step++;deadline=EditorApplication.timeSinceStartup+100;return;
            }
        }
        var stage=UnityEngine.Object.FindAnyObjectByType<StoryBattleController>();if(!stage||!stage.ActivePackage)return;
        var pack=stage.ActivePackage;var encounter=UnityEngine.Object.FindAnyObjectByType<SkyBossEncounter>();if(!encounter)return;var boss=encounter.Boss;
        encounter.DeveloperUnlimitedHP=encounter.DeveloperFullBurst=encounter.DeveloperFrozen=true;
        if(step==4)
        {
            bool ready=pack.unicorn?pack.unicorn.CanChooseAction:pack.rouge.CanUseSkill(3);if(!ready)return;
            Check(pack.player&&pack.Opponents.Length==1,"Selected character package loaded through Lobby deploy");
            ScreenCapture.CaptureScreenshot("Docs/Reports/Stage13/BattleReady_"+SessionState.GetString(Flag+"Integration","")+".png");
            boss.fighter.ApplyBossVitals(100,0,0,false);boss.Observe(.01f);pack.ChargeBurstForTest();
            Check(pack.unicorn?pack.unicorn.SelectSkill(3)&&pack.unicorn.ExecuteSkill():pack.rouge.TryUseSkill(3),"Real player Ultimate cast accepted");
            step++;return;
        }
        if(step==5)
        {
            if(!encounter.Running)return;
            Check(boss.ClashActive&&boss.fighter.Health==1,"Actual Ultimate hit opens Audition at 1 HP");
            ScreenCapture.CaptureScreenshot("Docs/Reports/Stage13/Clash_"+SessionState.GetString(Flag+"Integration","")+".png");
            step++;nextStep=EditorApplication.timeSinceStartup+.3;return;
        }
        if(step==6)
        {
            if(SessionState.GetBool(Flag+"Lose",false))
            {
                encounter.InputArrow(3);encounter.InputArrow(3);
                Check(encounter.Round.Finished&&!encounter.Round.Won,"Two incorrect runtime inputs lose Audition");
                step=8;nextStep=EditorApplication.timeSinceStartup+3;return;
            }
            var pattern=(int[])encounter.Round.Sequence.Clone();
            for(int i=0;i<pattern.Length;i++){int key=pattern[i];if(encounter.Round.RedFinal&&i==pattern.Length-1)key=key==0?3:key==3?0:key==1?2:1;encounter.InputArrow(key);}
            float duration=boss.settings.waveDuration/(encounter.Round.Wave==2?1.15f:1);
            typeof(SkyBossEncounter).GetField("start",flags).SetValue(encounter,Time.unscaledTime-duration*.88f);encounter.Beat();
            if(encounter.Round.Finished){Check(encounter.Round.Won,"Runtime Audition inputs and beat timing win");step++;nextStep=EditorApplication.timeSinceStartup+2;}
            return;
        }
        if(step==7)
        {
            if(!pack.Victory)return;
            Check(!boss.fighter.IsAlive&&!boss.ClashActive&&Mathf.Approximately(Time.timeScale,1),"Boss death and normal timescale restored after actual Ultimate");
            var title=(TMPro.TMP_Text)typeof(StoryBattleController).GetField("resultTitle",flags).GetValue(stage);
            Check(title.text=="Victory","Story controller displays Victory result");
            File.WriteAllText("Docs/Reports/Stage13/Integration_"+SessionState.GetString(Flag+"Integration","")+".txt",log+"\nRESULT: PASS\n");
            EditorApplication.isPlaying=false;
        }
        if(step==8)
        {
            bool ready=pack.unicorn?pack.unicorn.CanChooseAction:pack.rouge.CanUseSkill(0);if(!ready)return;
            Check(boss.fighter.Health==1500&&Mathf.Approximately(boss.fighter.Armor,4000),"Losing actual Ultimate restores 1500 HP and 4000 Shield without leftover Ultimate damage");
            Check(!boss.ClashActive&&boss.Overdrive&&Mathf.Approximately(Time.timeScale,1),"Overdrive combat resumes after lost finisher");
            File.WriteAllText("Docs/Reports/Stage13/Integration_"+SessionState.GetString(Flag+"Integration","")+"_Loss.txt",log+"\nRESULT: PASS\n");
            EditorApplication.isPlaying=false;
        }
    }
    static void Rules()
    {
        var a=new AuditionRules();
        for(int wave=0;wave<3;wave++)
        {
            var pattern=(int[])a.Sequence.Clone();
            for(int i=0;i<pattern.Length;i++)
            {int key=pattern[i];if(wave==2&&i==pattern.Length-1)key=key==0?3:key==3?0:key==1?2:1;Check(a.Arrow(key),"Audition input "+wave+" / "+i);}
            a.Beat(.06f,.12f);
        }
        Check(a.Finished&&a.Won&&a.Passed==3,"Three correct waves win with reversed red final key");
        var b=new AuditionRules();b.Timeout();b.Timeout();Check(b.Finished&&!b.Won,"Two misses lose");
        var c=new AuditionRules();for(int w=0;w<2;w++){foreach(int k in (int[])c.Sequence.Clone())c.Arrow(k);c.Beat(0,.12f);}c.Timeout();Check(c.Finished&&!c.Won,"Wave three is mandatory even after two passes");
    }
    static void SnapshotPrefs()
    {
        foreach(var key in new[]{"Gundam.Progression.v1","GundamLobby.ActiveStriker"})
        {SessionState.SetBool(Flag+key+"Exists",PlayerPrefs.HasKey(key));SessionState.SetString(Flag+key,PlayerPrefs.GetString(key,""));}
        const string clear="Gundam.Story.Cleared.1-3";SessionState.SetBool(Flag+clear+"Exists",PlayerPrefs.HasKey(clear));SessionState.SetInt(Flag+clear,PlayerPrefs.GetInt(clear,0));
    }
    static void RestorePrefs()
    {
        foreach(var key in new[]{"Gundam.Progression.v1","GundamLobby.ActiveStriker"})
        {if(SessionState.GetBool(Flag+key+"Exists",false))PlayerPrefs.SetString(key,SessionState.GetString(Flag+key,""));else PlayerPrefs.DeleteKey(key);}
        const string clear="Gundam.Story.Cleared.1-3";if(SessionState.GetBool(Flag+clear+"Exists",false))PlayerPrefs.SetInt(clear,SessionState.GetInt(Flag+clear,0));else PlayerPrefs.DeleteKey(clear);
        PlayerPrefs.Save();GundamLobby.PlayerProgress.Reload();
    }
}
