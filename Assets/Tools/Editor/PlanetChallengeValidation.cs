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
public static class PlanetChallengeValidation
{
    const string Flag="ChallengePlanets.QA";
    static int Planet=>SessionState.GetInt(Flag+"planet",2);
    static string Folder=>"Docs/Reports/Challenge"+PlanetChallengeAuthoring.Planets[Planet]+"/";
    static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static int step;
    static double deadline,next;
    static int held;
    static StringBuilder log=new();
    static PlanetChallengeValidation(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Mode;}
    [MenuItem("Gundam/Challenge/Validate All Remaining Planets")]
    public static void Run()=>RunSuite();
    public static void Start(int planet,string unit,bool lose=false,bool lobby=false)
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");
        SessionState.SetInt(Flag+"planet",planet);Directory.CreateDirectory(Folder);
        foreach(var key in new[]{GundamLobby.PlayerProgress.SaveKey,PlayerSelectionData.PreferenceKey}){SessionState.SetBool(Flag+key+".exists",PlayerPrefs.HasKey(key));SessionState.SetString(Flag+key,PlayerPrefs.GetString(key,""));}
        foreach(var key in IntKeys()){SessionState.SetBool(Flag+key+".exists",PlayerPrefs.HasKey(key));SessionState.SetInt(Flag+key,PlayerPrefs.GetInt(key,0));}
        SessionState.SetString(Flag+"unit",unit);SessionState.SetBool(Flag+"lose",lose);SessionState.SetBool(Flag+"lobby",lobby);SessionState.SetBool(Flag,true);
        PlayerPrefs.SetInt(ChallengeProgress.Key,4);PlayerSelectionData.Equip(unit);EditorSceneManager.OpenScene(lobby?StoryStage.LobbyScenePath:PlanetChallengeAuthoring.ScenePath(Planet));EditorApplication.isPlaying=true;
    }
    public static void RunSuite()
    {
        SessionState.SetInt(Flag+"suite",0);Start(2,"Unicorn",false,true);
    }
    static string[] IntKeys()=>new[]{ChallengeProgress.Key,"Gundam.Challenge.Cleared.0","Gundam.Challenge.Cleared.1","Gundam.Challenge.Cleared.2","Gundam.Challenge.Cleared.3","Gundam.Challenge.Cleared.4"};
    static string Report=>Folder+SessionState.GetString(Flag+"unit","")+(SessionState.GetBool(Flag+"lose",false)?"_Loss":"_Win")+".txt";
    static void Mode(PlayModeStateChange change)
    {
        if(!SessionState.GetBool(Flag,false))return;
        if(change==PlayModeStateChange.EnteredPlayMode){step=0;next=0;deadline=EditorApplication.timeSinceStartup+160;log=new();}
        if(change==PlayModeStateChange.EnteredEditMode)
        {
            foreach(var key in new[]{GundamLobby.PlayerProgress.SaveKey,PlayerSelectionData.PreferenceKey}){if(SessionState.GetBool(Flag+key+".exists",false))PlayerPrefs.SetString(key,SessionState.GetString(Flag+key,""));else PlayerPrefs.DeleteKey(key);}
            foreach(var key in IntKeys()){if(SessionState.GetBool(Flag+key+".exists",false))PlayerPrefs.SetInt(key,SessionState.GetInt(Flag+key,0));else PlayerPrefs.DeleteKey(key);}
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
                if(pending<12)Start(2+pending/4,pending%4<2?"Unicorn":"StrikeRouge",pending%2==1,pending%4==0);else SessionState.SetInt(Flag+"suite",-1);
            }
            return;
        }
        if(!EditorApplication.isPlaying||!SessionState.GetBool(Flag,false))return;
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Planet validation timeout at step "+step);
            if(EditorApplication.timeSinceStartup<next)return;
            if(SessionState.GetBool(Flag+"lobby",false)&&step==0)
            {
                var battle=UnityEngine.Object.FindAnyObjectByType<GundamLobby.BattleController>();if(!battle)return;
                battle.Open();battle.SelectMode(2);battle.Launch();Check(battle.challengeFlow&&battle.challengeFlow.IsOpen,"Battle Challenge opens planet selection instead of Story");
                ScreenCapture.CaptureScreenshot(Folder+"PlanetSelection.png");step=1;next=EditorApplication.timeSinceStartup+.6;return;
            }
            if(SessionState.GetBool(Flag+"lobby",false)&&step==1)
            {
                var ui=UnityEngine.Object.FindAnyObjectByType<ChallengeSelectionUI>();Check(ui&&ui.IsOpen,"Planet selection remains interactive");ui.SelectPlanet(Planet);Check(ui.SelectedStage&&ui.SelectedStage.challengeBoss.bossId==PlanetChallengeAuthoring.BossIds[Planet],"Planet selection binds the correct boss definition");ui.DeploySelected();step=2;return;
            }
            var stage=UnityEngine.Object.FindAnyObjectByType<StoryBattleController>();if(!stage||!stage.ActivePackage)return;
            var pack=stage.ActivePackage;var boss=UnityEngine.Object.FindAnyObjectByType<ChallengeBossController>();var encounter=UnityEngine.Object.FindAnyObjectByType<ExecutionClashController>();if(!boss||!encounter)return;
            encounter.DeveloperUnlimitedHP=encounter.DeveloperFullBurst=encounter.DeveloperFrozen=true;
            if(step<=2)
            {
                bool ready=pack.unicorn?pack.unicorn.CanChooseAction:pack.rouge.CanUseSkill(0);if(!ready)return;
                Check(pack.Opponents.Length==1&&pack.Opponents[0]==boss.fighter,"Only the configured planetary boss is loaded");
                int[] expected=Planet==2?new[]{2100,340,158,105,154,145}:Planet==3?new[]{2450,450,152,135,155,150}:new[]{3000,550,170,145,159,165};
                Check(new[]{boss.fighter.maxHealth,Mathf.RoundToInt(boss.fighter.maxArmor),boss.fighter.attack,boss.fighter.defense,boss.fighter.speed,boss.fighter.breakDamage}.SequenceEqual(expected),"All six boss stats match the approved plan without global difficulty scaling");
                Check(EditorBuildSettings.scenes.Any(s=>s.enabled&&s.path==PlanetChallengeAuthoring.ScenePath(Planet)),"Planet scene is enabled in Build Settings");
                Check(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path==PlanetChallengeAuthoring.ScenePath(Planet),"Correct planetary scene is loaded");
                ScreenCapture.CaptureScreenshot(Folder+"Battle_"+SessionState.GetString(Flag+"unit","")+".png");
                step=3;next=EditorApplication.timeSinceStartup+.3;return;
            }
            if(step==3)
            {
                pack.SetPaused(true);pack.player.InfiniteHealthForTest=true;
                Core(boss,pack,encounter);
                pack.SetPaused(false);pack.ChargeBurstForTest();boss.ResetBoss();boss.fighter.ApplyBossVitals(Mathf.RoundToInt(boss.fighter.maxHealth*.4f),0,0,false);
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
                    Check(boss.fighter.Health==Mathf.Min(boss.fighter.maxHealth,held+Mathf.RoundToInt(boss.fighter.maxHealth*.1f))&&Mathf.Approximately(boss.fighter.Armor,boss.fighter.maxArmor),"Loss ADDS ten percent maximum HP and restores full Armor without leftover Ultimate damage");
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
                    Check(ChallengeProgress.HighestUnlocked>=Mathf.Min(4,Planet+1)&&PlayerPrefs.GetInt("Gundam.Challenge.Cleared."+Planet,0)==1,"Victory records the correct planet clear and next unlock, including the final planet cap");
                }
                Check(!boss.HeavyActive,"No status lock remains after execution");
                File.WriteAllText(Report,log+"\nRESULT: PASS\n");Debug.Log("PLANET_CHALLENGE_VALIDATION_PASS");EditorApplication.isPlaying=false;
            }
        }
        catch(Exception e){File.WriteAllText(Report,log+"\nFAIL: "+e);Debug.LogException(e);Time.timeScale=1;EditorApplication.isPlaying=false;}
    }
    static void Core(ChallengeBossController boss,CharacterBattlePackage pack,ExecutionClashController encounter)
    {
        var def=boss.definition;var brain=boss.GetComponent<EnemyBrain>();int p=Planet;int hp=def.maxHP;float armorMax=def.maxArmor;
        Check(boss.Burst==2,"Boss starts at two of five Burst");for(int b=0;b<=5;b++)Check(DeepBossAIController.Affordable(DeepBossAIController.MaskedArgmax(new[]{0f,10f,20f,30f},b),b),"Legal action mask at Burst "+b);
        Check(DeepBossAIController.MaskedArgmax(new[]{float.NaN,float.NaN,float.NaN,float.NaN},5)==-1,"Non-finite policy outputs are rejected");
        var skin=boss.model.GetComponentInChildren<SkinnedMeshRenderer>();
        Check(new[]{boss.rightArm,boss.leftArm,boss.rightElbow,boss.leftElbow,boss.rightHand,boss.leftHand}.All(j=>j&&(j.GetComponentsInChildren<MeshRenderer>().Any(r=>r.enabled)||skin&&skin.bones.Contains(j))),"Shoulders, elbows and hands actually drive visible geometry");
        Check(boss.model.GetComponentsInChildren<Transform>(true).All(t=>!t.name.Contains('/')),"Clip binding paths contain no slash inside names");
        Vector3 home=boss.transform.localPosition;Quaternion homeRotation=boss.transform.localRotation;
        int oldMax=pack.player.maxArmor;pack.player.maxArmor=1000;
        float[][] factors={new[]{1.05f,1.5f,1.35f,2.5f},new[]{1f,1.4f,1.3f,2.4f},new[]{1.1f,1.25f,1.1f,2.6f}};
        float[][] a={new[]{1f,.9f,1.2f,1.7f},new[]{1f,1.1f,1.2f,1.6f},new[]{1.1f,.9f,1.1f,1.8f}},bScale={new[]{1.2f,1.5f,1.6f,2f},new[]{1f,1.3f,1.4f,1.8f},new[]{1.2f,1.7f,1.3f,2f}};
        for(int i=0;i<4;i++)
        {
            boss.ResetBoss();brain.Begin(pack.player);boss.fighter.ApplyBossVitals(hp,100,0,false);boss.SetBurstForTest(5);boss.BeginSkill(i);var s=boss.Skill;pack.player.RestoreVitalsForTest();pack.player.InfiniteHealthForTest=true;
            Check(boss.Burst==5-new[]{0,1,2,5}[i],s.name+" spends approved Burst cost");
            Check(Mathf.Abs(s.TotalMultiplier-factors[p-2][i])<.001f&&Mathf.Approximately(s.armorAttackScale,a[p-2][i])&&Mathf.Approximately(s.armorBreakScale,bScale[p-2][i]),s.name+" multipliers match the plan");
            Check(s.animation.frameRate==30&&AnimationUtility.GetCurveBindings(s.animation).Length>=44,s.name+" has native 30 FPS articulated animation");
            var rest=boss.rightArm.localRotation;s.animation.SampleAnimation(boss.model.gameObject,s.hitTimes[0]);Check(Quaternion.Angle(rest,boss.rightArm.localRotation)>10,s.name+" clip actually moves the shoulder at impact");boss.FinishAction(false);boss.BeginSkill(i,false);
            Check(s.animation.events.Count(e=>e.intParameter==(int)EnemyProfile.Cue.Hit)==s.hitTimes.Length,s.name+" has one damage event per impact");
            var cues=new List<EnemyProfile.Cue>();int hits=0;boss.Evaluate(.04f,c=>cues.Add(c));
            Check(Mathf.Approximately(boss.fighter.Armor,p==4&&i==2?240:100),s.name+" self restoration occurs at the configured anticipation phase");
            int expectedAtk=Mathf.RoundToInt(def.attack*(p==2&&i==2?1.2f:1));Check(boss.EffectiveAttack==expectedAtk&&boss.fighter.CombatAttack==expectedAtk,s.name+" uses the correct action-scoped Attack for damage and Parry");
            if(p==2&&i==2)Check(RougeBattleDemo.ParryMultiplier(130,boss.fighter.CombatAttack)==.5f,"Ignition buff raises the actual Parry threshold, not only HP damage");
            boss.Evaluate(boss.Duration,c=>{cues.Add(c);if(c==EnemyProfile.Cue.Hit)boss.ResolveHit(pack.player,hits++,1,pack.player.defense);});
            Check(hits==s.hitTimes.Length&&cues.Contains(EnemyProfile.Cue.Warn)&&cues.Contains(EnemyProfile.Cue.Recover),s.name+" skipped-frame evaluation catches all exact events");
            float expectedArmor=.5f*expectedAtk*a[p-2][i]+.5f*def.breakDamage*bScale[p-2][i];Check(Mathf.Abs(pack.player.Armor-(1000-expectedArmor))<.02f,s.name+" distributes approved total Armor damage across all hits");
            boss.FinishAction();Check(boss.EffectiveAttack==def.attack,s.name+" action-only Attack modifier expires on recovery");Check(boss.Burst==Mathf.Min(5,5-s.burstCost+1+(i==0?1:0)),s.name+" end-turn Burst gain is correct");
            Check(Vector3.Distance(home,boss.transform.localPosition)<.001f&&Quaternion.Angle(homeRotation,boss.transform.localRotation)<.01f,s.name+" returns exactly to its formation anchor");boss.presentation.ClearTransient();
        }
        if(p==3)
        {
            boss.ResetBoss();brain.Begin(pack.player);boss.BeginSkill(0,false);boss.Pose(boss.FirstHitTime);Check(boss.rifleMuzzle&&boss.rifleMuzzle!=boss.rightHand&&boss.fighter.muzzle==boss.rifleMuzzle,"Lupus beam originates from a dedicated rifle muzzle socket");Check(Vector3.Angle(boss.rifleMuzzle.position-boss.rightHand.position,pack.player.AimPoint-boss.rightHand.position)<.5f,"Rifle barrel axis is aligned with the locked target");boss.FinishAction(false);
            boss.ResetBoss();brain.Begin(pack.player);boss.SetBurstForTest(5);boss.BeginSkill(2);pack.player.ApplyBossVitals(pack.player.maxHealth,1,0,false);boss.ResolveHit(pack.player,0,1,pack.player.defense);Check(boss.Burst==4,"Lacerta armor break grants exactly one Burst");pack.player.ApplyBossVitals(pack.player.maxHealth,1,0,false);boss.ResolveHit(pack.player,0,1,pack.player.defense);Check(boss.Burst==4,"A repeated contact cannot grant a second break reward in the same action");boss.FinishAction(false);
            boss.BeginSkill(1,false);Vector3 initial=boss.backpack.position;boss.Pose(.7f);Check(Vector3.Distance(initial,boss.backpack.position)>.3f,"Fatum-00 visibly detaches for its support strike");Check(Vector3.Distance(home,boss.transform.localPosition)<.01f,"Justice waits for the support shot before starting its own approach");boss.FinishAction(false);Check(Vector3.Distance(initial,boss.backpack.position)<.001f,"Fatum-00 docks back after recovery");
        }
        if(p==4)
        {
            boss.ResetBoss();brain.Begin(pack.player);boss.BeginSkill(2,false);boss.fighter.ApplyBossVitals(hp,100,0,false);boss.Evaluate(.04f,c=>{});Check(boss.fighter.defense==160&&Mathf.Approximately(boss.fighter.Armor,240),"Shield guard restores 140 Armor and grants Defense +15");boss.Evaluate(boss.Duration,c=>{});Check(Mathf.Approximately(boss.fighter.Armor,240),"Shield restoration is not repeated at impact");boss.Pose(.7f);Check(boss.shieldNodes.Length==3&&boss.shieldNodes.All(t=>Vector3.Distance(t.position,boss.fighter.AimPoint)>1.2f),"Three actual shield meshes orbit around the boss");boss.FinishAction(false);brain.Begin(pack.player);Check(boss.fighter.defense==145&&!boss.DefenseGuard,"Defense bonus expires at the next boss turn");boss.FinishAction(false);
            Check(boss.heavyMuzzles.Length==2&&boss.rifleMuzzle,"Heavy weapons have dedicated real muzzle sockets");
        }
        boss.ResetBoss();brain.Begin(pack.player);Check(boss.ai.Observation.Length==14&&boss.ai.Observation.All(x=>x>=0&&x<=1),"All fourteen inference observations are normalized");Check(Mathf.Abs(boss.ai.Observation[12]-p/4f)<.001f,"Policy receives the correct normalized planet ID");boss.FinishAction(false);
        boss.ResetBoss();bool ult=false;for(int i=0;i<12;i++){brain.Begin(pack.player);ult|=boss.SkillIndex==3;boss.FinishAction();}Check(ult,"Heuristic charges and uses Ultimate within twelve legal turns");
        pack.player.maxArmor=oldMax;pack.player.RestoreVitalsForTest();boss.ResetBoss();boss.fighter.RestoreVitalsForTest();Rules();Check(pack.GetComponentsInChildren<MonoBehaviour>(true).All(c=>c!=null),"Package has no missing scripts");
    }
    static void Rules()
    {
        var r=new ExecutionBeatRound();for(int wave=0;wave<2;wave++){foreach(int key in (int[])r.Sequence.Clone())r.Arrow(key);r.Beat(0,.12f);}r.Timeout();Check(r.Finished&&r.Won&&r.Passed==2,"Any two of three beats win even if final wave misses");
        r=new();for(int wave=0;wave<3;wave++)r.Timeout();Check(r.Finished&&!r.Won,"Three failed waves lose");
        r=new();foreach(int key in (int[])r.Sequence.Clone())r.Arrow(key);r.Beat(.13f,.12f);Check(r.Passed==0&&r.Misses==1,"Beat beyond Great window fails");
        r=new();Check(r.Sequence.Length==4,"First wave contains four arrows");r.Timeout();Check(r.Sequence.Length==5,"Second wave contains five arrows");r.Timeout();Check(r.Sequence.Length==6,"Third wave contains six arrows");
    }
}

