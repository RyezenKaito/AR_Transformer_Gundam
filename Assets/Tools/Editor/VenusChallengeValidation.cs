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
public static class VenusChallengeValidation
{
    const string Flag="ChallengeVenus.QA",Folder="Docs/Reports/ChallengeVenus/";
    static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static int step;
    static double deadline,next;
    static int held;
    static StringBuilder log=new();
    static VenusChallengeValidation(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Mode;}
    [MenuItem("Gundam/Challenge/Validate Map 2 - Venus")]
    public static void Run()=>Start("Unicorn",false,false);
    public static void Start(string unit,bool lose=false,bool lobby=false)
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");
        Directory.CreateDirectory(Folder);
        foreach(var key in new[]{GundamLobby.PlayerProgress.SaveKey,PlayerSelectionData.PreferenceKey}){SessionState.SetBool(Flag+key+".exists",PlayerPrefs.HasKey(key));SessionState.SetString(Flag+key,PlayerPrefs.GetString(key,""));}
        foreach(var key in new[]{ChallengeProgress.Key,"Gundam.Challenge.Cleared.1"}){SessionState.SetBool(Flag+key+".exists",PlayerPrefs.HasKey(key));SessionState.SetInt(Flag+key,PlayerPrefs.GetInt(key,0));}
        SessionState.SetString(Flag+"unit",unit);SessionState.SetBool(Flag+"lose",lose);SessionState.SetBool(Flag+"lobby",lobby);SessionState.SetBool(Flag,true);
        PlayerPrefs.SetInt(ChallengeProgress.Key,Mathf.Max(1,ChallengeProgress.HighestUnlocked));PlayerSelectionData.Equip(unit);EditorSceneManager.OpenScene(lobby?StoryStage.LobbyScenePath:VenusChallengeAuthoring.ScenePath);EditorApplication.isPlaying=true;
    }
    public static void RunSuite()
    {
        SessionState.SetInt(Flag+"suite",0);Start("Unicorn",false,true);
    }
    static string Report=>Folder+SessionState.GetString(Flag+"unit","")+(SessionState.GetBool(Flag+"lose",false)?"_Loss":"_Win")+".txt";
    static void Mode(PlayModeStateChange change)
    {
        if(!SessionState.GetBool(Flag,false))return;
        if(change==PlayModeStateChange.EnteredPlayMode){step=0;next=0;deadline=EditorApplication.timeSinceStartup+160;log=new();}
        if(change==PlayModeStateChange.EnteredEditMode)
        {
            foreach(var key in new[]{GundamLobby.PlayerProgress.SaveKey,PlayerSelectionData.PreferenceKey}){if(SessionState.GetBool(Flag+key+".exists",false))PlayerPrefs.SetString(key,SessionState.GetString(Flag+key,""));else PlayerPrefs.DeleteKey(key);}
            foreach(var key in new[]{ChallengeProgress.Key,"Gundam.Challenge.Cleared.1"}){if(SessionState.GetBool(Flag+key+".exists",false))PlayerPrefs.SetInt(key,SessionState.GetInt(Flag+key,0));else PlayerPrefs.DeleteKey(key);}
            PlayerPrefs.Save();GundamLobby.PlayerProgress.Reload();SessionState.SetBool(Flag,false);
            int suite=SessionState.GetInt(Flag+"suite",-1);
            if(suite>=0)SessionState.SetInt(Flag+"pendingSuite",File.ReadAllText(Report).Contains("RESULT: PASS")?suite+1:-1);
        }
    }
    static void Check(bool ok,string message){if(!ok)throw new InvalidOperationException(message);log.AppendLine("PASS: "+message);}
    static void Tick()
    {
        if(!EditorApplication.isPlaying&&!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            int pending=SessionState.GetInt(Flag+"pendingSuite",-1);
            if(pending>=0)
            {
                SessionState.SetInt(Flag+"pendingSuite",-1);SessionState.SetInt(Flag+"suite",pending);
                if(pending==1)Start("Unicorn",true,false);else if(pending==2)Start("StrikeRouge",false,false);else if(pending==3)Start("StrikeRouge",true,false);else SessionState.SetInt(Flag+"suite",-1);
            }
            return;
        }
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
                var ui=UnityEngine.Object.FindAnyObjectByType<ChallengeSelectionUI>();Check(ui&&ui.IsOpen,"Planet selection remains interactive");ui.SelectPlanet(1);Check(ui.SelectedStage&&ui.SelectedStage.challengeBoss.bossId=="HaoLing","Venus selection binds Hao Ling data");ui.DeploySelected();step=2;return;
            }
            var stage=UnityEngine.Object.FindAnyObjectByType<StoryBattleController>();if(!stage||!stage.ActivePackage)return;
            var pack=stage.ActivePackage;var boss=UnityEngine.Object.FindAnyObjectByType<ChallengeBossController>();var encounter=UnityEngine.Object.FindAnyObjectByType<ExecutionClashController>();if(!boss||!encounter)return;
            encounter.DeveloperUnlimitedHP=encounter.DeveloperFullBurst=encounter.DeveloperFrozen=true;
            if(step<=2)
            {
                bool ready=pack.unicorn?pack.unicorn.CanChooseAction:pack.rouge.CanUseSkill(0);if(!ready)return;
                Check(pack.Opponents.Length==1&&pack.Opponents[0]==boss.fighter,"Only Hao Ling is loaded from Venus stage data");
                Check(boss.fighter.maxHealth==1850&&boss.fighter.maxArmor==380&&boss.fighter.attack==135&&boss.fighter.defense==120&&boss.fighter.speed==144&&boss.fighter.breakDamage==120,"All six Hao Ling stats match the plan without global Challenge scaling");
                Check(EditorBuildSettings.scenes.Any(s=>s.enabled&&s.path==VenusChallengeAuthoring.ScenePath),"Venus scene is enabled in Build Settings");
                Check(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path==VenusChallengeAuthoring.ScenePath,"Selected scene is Challenger_02_Venus");
                ScreenCapture.CaptureScreenshot(Folder+"Battle_"+SessionState.GetString(Flag+"unit","")+".png");
                step=3;next=EditorApplication.timeSinceStartup+.3;return;
            }
            if(step==3)
            {
                pack.SetPaused(true);pack.player.InfiniteHealthForTest=true;
                Core(boss,pack,encounter);
                pack.SetPaused(false);pack.ChargeBurstForTest();boss.ResetBoss();boss.fighter.ApplyBossVitals(800,0,0,false);boss.ApplyHeavy(pack.player,12);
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
                    Check(boss.fighter.Health==Mathf.Min(1850,held+185)&&Mathf.Approximately(boss.fighter.Armor,380),"Loss ADDS ten percent maximum HP and restores full Armor without leftover Ultimate damage");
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
                    Check(ChallengeProgress.HighestUnlocked>=2&&PlayerPrefs.GetInt("Gundam.Challenge.Cleared.1",0)==1,"Venus clear unlocks Mars progress");
                }
                Check(!boss.HeavyActive,"Real player Full Burst completion clears the one-turn Heavy status");
                File.WriteAllText(Report,log+"\nRESULT: PASS\n");Debug.Log("VENUS_CHALLENGE_VALIDATION_PASS");EditorApplication.isPlaying=false;
            }
        }
        catch(Exception e){File.WriteAllText(Report,log+"\nFAIL: "+e);Debug.LogException(e);Time.timeScale=1;EditorApplication.isPlaying=false;}
    }
    static void Core(ChallengeBossController boss,CharacterBattlePackage pack,ExecutionClashController encounter)
    {
        Check(boss.Burst==2,"Boss starts at 2/5 Burst");
        for(int burst=0;burst<=5;burst++)Check(DeepBossAIController.Affordable(DeepBossAIController.MaskedArgmax(new[]{0f,10f,20f,30f},burst),burst),"Action mask is legal at Burst "+burst);
        Check(DeepBossAIController.MaskedArgmax(new[]{float.NaN,float.NaN,float.NaN,float.NaN},5)==-1,"Non-finite logits are rejected");
        var brain=boss.GetComponent<EnemyBrain>();Vector3 home=boss.transform.localPosition;Quaternion rotation=boss.transform.localRotation;
        Check(new[]{boss.rightArm,boss.leftArm,boss.rightElbow,boss.leftElbow,boss.rightHand,boss.leftHand}.All(j=>j.GetComponentsInChildren<MeshRenderer>().Any(r=>r.enabled)),"Enabled armor geometry stays attached to shoulders, elbows and hands instead of being merged into the root");
        Check(boss.model.GetComponentsInChildren<Transform>(true).All(t=>!t.name.Contains('/')),"Native animation binding paths contain no slash inside transform names");
        int baseSpeed=pack.player.speed;
        for(int skill=0;skill<4;skill++)
        {
            boss.ResetBoss();brain.Begin(pack.player);boss.fighter.ApplyBossVitals(1850,100,0,false);boss.SetBurstForTest(5);boss.BeginSkill(skill);pack.player.RestoreVitalsForTest();pack.player.InfiniteHealthForTest=true;
            var s=boss.Skill;
            Check(Mathf.Abs(s.TotalMultiplier-new[]{1f,.75f,1.15f,2.25f}[skill])<.001f&&Mathf.Approximately(s.armorAttackScale,new[]{1f,.8f,1.3f,1.6f}[skill])&&Mathf.Approximately(s.armorBreakScale,new[]{1.1f,1f,1.4f,1.6f}[skill]),s.name+" damage multipliers exactly match the approved plan");
            Check(s.burstCost==new[]{0,1,2,5}[skill]&&s.restoreArmor==new[]{0,110,0,150}[skill]&&s.speedDebuff==(skill==2?12:0),s.name+" resource, restoration and Heavy values match the plan");
            Check(boss.Burst==5-s.burstCost,s.name+" spends configured Burst");
            Quaternion restRight=boss.rightArm.localRotation;s.animation.SampleAnimation(boss.model.gameObject,s.hitTimes[0]);Check(Quaternion.Angle(restRight,boss.rightArm.localRotation)>20,s.name+" native clip actually moves the shoulder joint at impact");boss.FinishAction(false);boss.BeginSkill(skill,false);
            Check(AnimationUtility.GetCurveBindings(s.animation).Length>=36&&Mathf.Approximately(s.animation.frameRate,30),s.name+" has nine articulated joints baked at 30 FPS");
            Check(s.animation.events.Count(e=>e.intParameter==(int)EnemyProfile.Cue.Hit)==s.hitTimes.Length,s.name+" has exactly one damage event per active impact");
            int hit=0;var cues=new List<EnemyProfile.Cue>();float before=pack.player.Armor;
            boss.Evaluate(.04f,c=>cues.Add(c));
            Check(Mathf.Approximately(boss.fighter.Armor,skill==1?210:100),s.name+" anticipation applies only the instant Lotus restoration");
            boss.Evaluate(boss.Duration,c=>{cues.Add(c);if(c==EnemyProfile.Cue.Hit)boss.ResolveHit(pack.player,hit++,1,pack.player.defense);});
            Check(hit==s.hitTimes.Length&&cues.Contains(EnemyProfile.Cue.Warn)&&cues.Contains(EnemyProfile.Cue.Recover),s.name+" dispatches every event even after a skipped frame");
            float armor=.5f*135*s.armorAttackScale+.5f*120*s.armorBreakScale;
            Check(Mathf.Abs(pack.player.Armor-Mathf.Max(0,before-armor))<.01f,s.name+" uses its total Attack and Break coefficients");
            Check(Mathf.Approximately(boss.fighter.Armor,100+s.restoreArmor),s.name+" restores Armor exactly once, including multi-hit Ultimate");
            if(skill==2)
            {
                Check(pack.player.speed==baseSpeed-12&&boss.HeavyActive,"Gravity Bind applies exactly Speed -12 on connected impact");
                boss.ai.Choose(boss);Check(boss.ai.Observation[7]==1,"Policy observes the active Heavy debuff");
                boss.CompletePlayerTurn();Check(pack.player.speed==baseSpeed&&!boss.HeavyActive,"One completed player turn restores the original Speed");
                boss.ResolveHit(pack.player,0,0,pack.player.defense);Check(!boss.HeavyActive,"Fully dodged or fully parried Gravity Bind does not apply Heavy");
            }
            brain.Finish();Check(boss.Burst==Mathf.Min(5,5-s.burstCost+1+(skill==0?1:0)),s.name+" grants correct end-turn Burst");
            Check(Vector3.Distance(home,boss.transform.localPosition)<.001f&&Quaternion.Angle(rotation,boss.transform.localRotation)<.01f,s.name+" returns to original formation");boss.presentation.ClearTransient();
        }
        boss.ResetBoss();brain.Begin(pack.player);boss.BeginSkill(0,false);pack.player.RestoreVitalsForTest();pack.player.InfiniteHealthForTest=false;int beforeHP=pack.player.Health;
        boss.ResolveHit(pack.player,0,1,pack.player.defense);int expected=Mathf.RoundToInt(135*100f/(100+pack.player.defense)*.5f);Check(beforeHP-pack.player.Health==expected,"Intact Armor reduces HP damage by 50 percent rather than absorbing it entirely");pack.player.InfiniteHealthForTest=true;pack.player.RestoreVitalsForTest();brain.Finish();
        boss.ResetBoss();boss.fighter.ApplyBossVitals(1850,370,0,false);brain.Begin(pack.player);boss.BeginSkill(1,false);boss.Evaluate(.04f,c=>{});Check(Mathf.Approximately(boss.fighter.Armor,380),"Lotus healing clamps to Max Armor");brain.Finish();
        boss.ApplyHeavy(pack.player,12);boss.ApplyHeavy(pack.player,12);Check(pack.player.speed==baseSpeed-12,"Repeated Heavy refreshes instead of stacking");boss.ResetBoss();Check(pack.player.speed==baseSpeed,"Reset removes Heavy without touching base progression stats");
        // A slower next action must move later, while restoring the status must preserve elapsed initiative.
        var turn=new RougeTurnOrder();int originalBoss=boss.fighter.speed;
        pack.player.speed=150;boss.fighter.speed=144;turn.Reset(pack.player,new[]{boss.fighter});pack.player.speed=138;turn.SpeedChanged(pack.player,150);Check(turn.TakeNext()==boss.fighter,"Heavy reschedules pending initiative so 144 Speed boss overtakes 138 Speed player");
        Check(!RougeBattleDemo.DodgeEvades(138,144,.75f)&&RougeBattleDemo.DodgeEvades(150,144,.75f),"Heavy changes the guaranteed Dodge threshold to the 50 percent branch");pack.player.speed=baseSpeed;boss.fighter.speed=originalBoss;
        boss.ResetBoss();brain.Begin(pack.player);Check(boss.ai.Observation.Length==14&&boss.ai.Observation.All(v=>v>=0&&v<=1),"All fourteen policy features are normalized");Check(Mathf.Approximately(boss.ai.Observation[12],.25f),"Policy receives Venus planet ID 1 normalized by four");brain.Finish();
        boss.ResetBoss();boss.fighter.ApplyBossVitals(1850,0,0,false);boss.SetBurstForTest(1);Check(boss.ai.Choose(boss)==1,"Hao Ling heuristic prioritizes available Lotus repair at zero Armor");
        boss.ResetBoss();bool ult=false;for(int i=0;i<10;i++){brain.Begin(pack.player);ult|=boss.SkillIndex==3;brain.Finish();}Check(ult,"Heuristic reserves enough Burst to unleash the storm within ten turns");
        Rules();boss.ResetBoss();boss.fighter.RestoreVitalsForTest();pack.player.RestoreVitalsForTest();
        Check(pack.GetComponentsInChildren<MonoBehaviour>(true).All(c=>c!=null),"Battle roster contains no missing scripts");
    }
    static void Rules()
    {
        var r=new ExecutionBeatRound();for(int wave=0;wave<2;wave++){foreach(int key in (int[])r.Sequence.Clone())r.Arrow(key);r.Beat(0,.12f);}r.Timeout();Check(r.Finished&&r.Won&&r.Passed==2,"Any two of three beats win even if final wave misses");
        r=new();for(int wave=0;wave<3;wave++)r.Timeout();Check(r.Finished&&!r.Won,"Three failed waves lose");
        r=new();foreach(int key in (int[])r.Sequence.Clone())r.Arrow(key);r.Beat(.13f,.12f);Check(r.Passed==0&&r.Misses==1,"Beat beyond Great window fails");
        r=new();Check(r.Sequence.Length==4,"First wave contains four arrows");r.Timeout();Check(r.Sequence.Length==5,"Second wave contains five arrows");r.Timeout();Check(r.Sequence.Length==6,"Third wave contains six arrows");
    }
}
