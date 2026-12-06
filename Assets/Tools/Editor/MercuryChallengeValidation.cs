using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using GundamGame.Challenge;
using GundamGame.CombatDemo;
using GundamGame.Story;

[InitializeOnLoad]
public static class MercuryChallengeValidation
{
    const string Flag="ChallengeMercury.QA",Folder="Docs/Reports/ChallengeMercury/";
    static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static int step;
    static double deadline,next;
    static int held;
    static StringBuilder log=new();
    static MercuryChallengeValidation(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Mode;}
    [MenuItem("Gundam/Challenge/Validate Map 1 - Mercury")]
    public static void Run()=>Start("Unicorn",false,false);
    public static void Start(string unit,bool lose=false,bool lobby=false)
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");
        Directory.CreateDirectory(Folder);
        foreach(var key in new[]{GundamLobby.PlayerProgress.SaveKey,PlayerSelectionData.PreferenceKey}){SessionState.SetBool(Flag+key+".exists",PlayerPrefs.HasKey(key));SessionState.SetString(Flag+key,PlayerPrefs.GetString(key,""));}
        foreach(var key in new[]{ChallengeProgress.Key,"Gundam.Challenge.Cleared.0"}){SessionState.SetBool(Flag+key+".exists",PlayerPrefs.HasKey(key));SessionState.SetInt(Flag+key,PlayerPrefs.GetInt(key,0));}
        SessionState.SetString(Flag+"unit",unit);SessionState.SetBool(Flag+"lose",lose);SessionState.SetBool(Flag+"lobby",lobby);SessionState.SetBool(Flag,true);
        PlayerSelectionData.Equip(unit);EditorSceneManager.OpenScene(lobby?StoryStage.LobbyScenePath:MercuryChallengeAuthoring.ScenePath);EditorApplication.isPlaying=true;
    }
    static string Report=>Folder+SessionState.GetString(Flag+"unit","")+(SessionState.GetBool(Flag+"lose",false)?"_Loss":"_Win")+".txt";
    static void Mode(PlayModeStateChange change)
    {
        if(!SessionState.GetBool(Flag,false))return;
        if(change==PlayModeStateChange.EnteredPlayMode){step=0;next=0;deadline=EditorApplication.timeSinceStartup+160;log=new();}
        if(change==PlayModeStateChange.EnteredEditMode)
        {
            foreach(var key in new[]{GundamLobby.PlayerProgress.SaveKey,PlayerSelectionData.PreferenceKey}){if(SessionState.GetBool(Flag+key+".exists",false))PlayerPrefs.SetString(key,SessionState.GetString(Flag+key,""));else PlayerPrefs.DeleteKey(key);}
            foreach(var key in new[]{ChallengeProgress.Key,"Gundam.Challenge.Cleared.0"}){if(SessionState.GetBool(Flag+key+".exists",false))PlayerPrefs.SetInt(key,SessionState.GetInt(Flag+key,0));else PlayerPrefs.DeleteKey(key);}
            PlayerPrefs.Save();GundamLobby.PlayerProgress.Reload();SessionState.SetBool(Flag,false);
        }
    }
    static void Check(bool ok,string message){if(!ok)throw new InvalidOperationException(message);log.AppendLine("PASS: "+message);}
    static void Tick()
    {
        if(!EditorApplication.isPlaying||!SessionState.GetBool(Flag,false))return;
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Mercury validation timeout at step "+step);
            if(EditorApplication.timeSinceStartup<next)return;
            if(SessionState.GetBool(Flag+"lobby",false)&&step==0)
            {
                var battle=UnityEngine.Object.FindAnyObjectByType<GundamLobby.BattleController>();if(!battle)return;
                battle.Open();battle.SelectMode(2);battle.Launch();Check(battle.challengeFlow&&battle.challengeFlow.IsOpen,"Battle Challenge opens planet selection instead of Story");
                ScreenCapture.CaptureScreenshot(Folder+"PlanetSelection.png");step=1;next=EditorApplication.timeSinceStartup+.6;return;
            }
            if(SessionState.GetBool(Flag+"lobby",false)&&step==1)
            {
                var ui=UnityEngine.Object.FindAnyObjectByType<ChallengeSelectionUI>();Check(ui&&ui.IsOpen,"Planet selection remains interactive");ui.DeployMercury();step=2;return;
            }
            var stage=UnityEngine.Object.FindAnyObjectByType<StoryBattleController>();if(!stage||!stage.ActivePackage)return;
            var pack=stage.ActivePackage;var boss=UnityEngine.Object.FindAnyObjectByType<ChallengeBossController>();var encounter=UnityEngine.Object.FindAnyObjectByType<ExecutionClashController>();if(!boss||!encounter)return;
            encounter.DeveloperUnlimitedHP=encounter.DeveloperFullBurst=encounter.DeveloperFrozen=true;
            if(step<=2)
            {
                bool ready=pack.unicorn?pack.unicorn.CanChooseAction:pack.rouge.CanUseSkill(0);if(!ready)return;
                Check(pack.Opponents.Length==1&&pack.Opponents[0]==boss.fighter,"Only Blue Flame is loaded from Mercury stage data");
                Check(boss.fighter.maxHealth==1600&&boss.fighter.maxArmor==280&&boss.fighter.attack==130&&boss.fighter.defense==95&&boss.fighter.speed==156&&boss.fighter.breakDamage==125,"All six Blue Flame stats match the plan without global Challenge scaling");
                Check(EditorBuildSettings.scenes.Any(s=>s.enabled&&s.path==MercuryChallengeAuthoring.ScenePath),"Mercury scene is enabled in Build Settings");
                Check(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path==MercuryChallengeAuthoring.ScenePath,"Selected scene is Challenger_01_Mercury");
                ScreenCapture.CaptureScreenshot(Folder+"Battle_"+SessionState.GetString(Flag+"unit","")+".png");
                step=3;next=EditorApplication.timeSinceStartup+.3;return;
            }
            if(step==3)
            {
                pack.SetPaused(true);pack.player.InfiniteHealthForTest=true;
                Core(boss,pack,encounter);
                pack.SetPaused(false);pack.ChargeBurstForTest();boss.ResetBoss();boss.fighter.ApplyBossVitals(700,0,0,false);
                Check(pack.unicorn?pack.unicorn.SelectSkill(3)&&pack.unicorn.ExecuteSkill():pack.rouge.TryUseSkill(3),"Actual player Full Burst can be cast");step=4;return;
            }
            if(step==4)
            {
                if(!encounter.Running)return;
                held=boss.fighter.Health;Check(held>0&&boss.ClashActive,"Nonlethal Full Burst below 50 percent opens execution and locks damage");
                Check(boss.PlayerBurst==0,"All five player Burst cells were spent before the minigame");
                int old=held;boss.fighter.ReceiveCombatHit(99999,99999);Check(boss.fighter.Health==old,"Boss is invulnerable during execution");
                ScreenCapture.CaptureScreenshot(Folder+"Execution_"+SessionState.GetString(Flag+"unit","")+".png");step=5;next=EditorApplication.timeSinceStartup+.3;return;
            }
            if(step==5)
            {
                if(SessionState.GetBool(Flag+"lose",false))encounter.InputArrow(2);
                else
                {
                    foreach(int key in (int[])encounter.Round.Sequence.Clone())encounter.InputArrow(key);
                    typeof(ExecutionClashController).GetField("start",Private).SetValue(encounter,Time.unscaledTime-boss.definition.beatTargetTime);encounter.Beat();
                }
                if(encounter.Round.Finished){Check(encounter.Round.Won!=SessionState.GetBool(Flag+"lose",false),"Runtime arrow and beat input produces the requested outcome");step=6;next=EditorApplication.timeSinceStartup+2;}
                return;
            }
            if(step==6)
            {
                if(SessionState.GetBool(Flag+"lose",false))
                {
                    bool ready=pack.unicorn?pack.unicorn.CanChooseAction:pack.rouge.CanUseSkill(0);if(!ready)return;
                    Check(boss.fighter.Health==Mathf.Min(1600,held+160)&&Mathf.Approximately(boss.fighter.Armor,280),"Loss ADDS ten percent maximum HP and restores full Armor without leftover Ultimate damage");
                    // Disable full-Burst cheat before reading the natural post-turn resource.
                    encounter.DeveloperFullBurst=false;
                    Check(!boss.ClashActive&&Mathf.Approximately(Time.timeScale,1),"Loss releases camera, time and combat locks");
                }
                else
                {
                    if(!pack.Victory)return;
                    Check(boss.fighter.Health==0&&!boss.ClashActive&&Mathf.Approximately(Time.timeScale,1),"Win kills boss and restores normal time");
                    var title=(TMPro.TMP_Text)typeof(StoryBattleController).GetField("resultTitle",Private).GetValue(stage);
                    Check(title.text=="Victory","Story HUD result controller reaches Victory");
                    Check(ChallengeProgress.HighestUnlocked>=1&&PlayerPrefs.GetInt("Gundam.Challenge.Cleared.0",0)==1,"Mercury clear unlocks Venus progress");
                }
                File.WriteAllText(Report,log+"\nRESULT: PASS\n");Debug.Log("MERCURY_CHALLENGE_VALIDATION_PASS");EditorApplication.isPlaying=false;
            }
        }
        catch(Exception e){File.WriteAllText(Report,log+"\nFAIL: "+e);Debug.LogException(e);Time.timeScale=1;EditorApplication.isPlaying=false;}
    }
    static void Core(ChallengeBossController boss,CharacterBattlePackage pack,ExecutionClashController encounter)
    {
        Check(boss.Burst==2,"Boss starts at 2/5 Burst");
        Check(DeepBossAIController.MaskedArgmax(new[]{0f,10f,20f,30f},0)==0,"Zero-Burst mask forces free skill");
        Check(DeepBossAIController.MaskedArgmax(new[]{0f,10f,20f,30f},1)==1,"One-Burst mask blocks skill 3 and Ultimate");
        Check(DeepBossAIController.MaskedArgmax(new[]{0f,10f,20f,30f},2)==2,"Two-Burst mask blocks Ultimate");
        Check(DeepBossAIController.MaskedArgmax(new[]{float.NaN,float.NaN,float.NaN,float.NaN},5)==-1,"Non-finite logits cannot execute an action");
        var brain=boss.GetComponent<EnemyBrain>();Vector3 home=boss.transform.localPosition;Quaternion rotation=boss.transform.localRotation;
        for(int skill=0;skill<4;skill++)
        {
            boss.ResetBoss();brain.Begin(pack.player);boss.SetBurstForTest(5);boss.BeginSkill(skill);pack.player.RestoreVitalsForTest();pack.player.InfiniteHealthForTest=true;
            var s=boss.Skill;Check(boss.Burst==5-s.burstCost,s.name+" spends its configured Burst cost");
            Check(AnimationUtility.GetCurveBindings(s.animation).Length>=20&&Mathf.Approximately(s.animation.frameRate,30),s.name+" contains native 30 FPS joint animation");
            int hit=0;var cues=new List<EnemyProfile.Cue>();float before=pack.player.Armor;
            boss.Evaluate(boss.Duration,c=>{cues.Add(c);if(c==EnemyProfile.Cue.Hit)boss.ResolveHit(pack.player,hit++,1,pack.player.defense);});
            Check(hit==s.hitTimes.Length&&cues.Contains(EnemyProfile.Cue.Warn)&&cues.Contains(EnemyProfile.Cue.Recover),s.name+" catches every exact pose/event after a skipped frame");
            float armor=.5f*130*s.armorAttackScale+.5f*125*s.armorBreakScale;
            Check(Mathf.Abs(pack.player.Armor-Mathf.Max(0,before-armor))<.01f,s.name+" uses distinct Attack/Break coefficients for total Armor damage");
            if(skill==1)Check(boss.fighter.speed==162,"Dash grants exactly +6 Speed for the next action interval");
            if(skill==2)Check(boss.LastBurstDrain==1,"Connected Cryo-Plasma removes one player Burst cell");
            brain.Finish();Check(boss.Burst==Mathf.Min(5,5-s.burstCost+1+(skill==0?1:0)),s.name+" grants correct end-turn Burst");
            Check(Vector3.Distance(home,boss.transform.localPosition)<.001f&&Quaternion.Angle(rotation,boss.transform.localRotation)<.01f,s.name+" returns to original formation");boss.presentation.ClearTransient();
        }
        boss.ResetBoss();brain.Begin(pack.player);Check(boss.ai.Observation.Length==14&&boss.ai.Observation.All(v=>v>=0&&v<=1),"All fourteen policy observations are normalized to [0,1]");Check(DeepBossAIController.Affordable(boss.SkillIndex,2),"Heuristic chooses an affordable action");brain.Finish();
        var fixture=AssetDatabase.LoadAssetAtPath<Unity.InferenceEngine.ModelAsset>("Assets/Sandbox/CombatTest/Fixtures/ChallengePolicyContract.onnx");
        if(fixture)
        {
            boss.ai.policy=fixture;boss.SetBurstForTest(0);Check(boss.ai.Choose(boss)==0&&boss.ai.Source.StartsWith("ONNX"),"Actual Sentis ONNX inference applies the zero-Burst action mask");
            boss.SetBurstForTest(5);Check(boss.ai.Choose(boss)==3,"Actual ONNX four-logit output selects affordable Ultimate");boss.ai.policy=null;
        }
        boss.ResetBoss();bool usedUltimate=false;
        for(int i=0;i<8;i++){brain.Begin(pack.player);usedUltimate|=boss.SkillIndex==3;brain.Finish();}
        Check(usedUltimate,"Fallback reserves enough Burst to use Ultimate within eight legal turns");
        Rules();boss.ResetBoss();pack.player.RestoreVitalsForTest();
        Check(pack.GetComponentsInChildren<MonoBehaviour>(true).All(c=>c!=null),"Battle roster has no missing scripts");
    }
    static void Rules()
    {
        var r=new ExecutionBeatRound();for(int wave=0;wave<2;wave++){foreach(int key in (int[])r.Sequence.Clone())r.Arrow(key);r.Beat(0,.12f);}r.Timeout();Check(r.Finished&&r.Won&&r.Passed==2,"Any two of three beats win even if final wave misses");
        r=new();for(int wave=0;wave<3;wave++)r.Timeout();Check(r.Finished&&!r.Won,"Three failed waves lose");
        r=new();foreach(int key in (int[])r.Sequence.Clone())r.Arrow(key);r.Beat(.13f,.12f);Check(r.Passed==0&&r.Misses==1,"Beat beyond Great window fails");
        r=new();Check(r.Sequence.Length==4,"First wave contains four arrows");r.Timeout();Check(r.Sequence.Length==5,"Second wave contains five arrows");r.Timeout();Check(r.Sequence.Length==6,"Third wave contains six arrows");
    }
}
