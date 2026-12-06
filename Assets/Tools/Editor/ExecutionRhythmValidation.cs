using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using GundamGame.Challenge;
using GundamGame.Combat.Rhythm;
using GundamGame.CombatDemo;
using GundamGame.Story;
using GundamGame.Story.Boss;
using GundamLobby;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class ExecutionRhythmValidation
{
    const string Flag="Execution.Rhythm.QA",Folder="Docs/Reports/ExecutionRhythm";
    static readonly List<string> log=new();
    static readonly Stack<IEnumerator> stack=new();
    static bool finished;
    static double deadline;
    static string[] IntKeys=>new[]{ChallengeProgress.Key,"Gundam.Story.Cleared.1-3"}.Concat(Enumerable.Range(0,5).Select(i=>"Gundam.Challenge.Cleared."+i)).ToArray();
    static ExecutionRhythmValidation(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Mode;}
    static void Check(bool ok,string text)
    {if(!ok)throw new InvalidOperationException(text);log.Add("PASS: "+text);File.WriteAllText(Folder+"/Progress.txt",text);}
    [MenuItem("Gundam/Combat/Execution Rhythm/Validate Core")]
    public static void Core()
    {
        Directory.CreateDirectory(Folder);var lines=new List<string>();
        try
        {
            ExecutionRhythmCoreValidation.Run((ok,text)=>{if(!ok)throw new InvalidOperationException(text);lines.Add("PASS: "+text);});
            lines.Add("RESULT: PASS");File.WriteAllLines(Folder+"/CoreValidation.txt",lines);Debug.Log("RHYTHM_CORE_PASS / "+(lines.Count-1)+" assertions");
        }
        catch(Exception e){lines.Add("FAIL: "+e);File.WriteAllLines(Folder+"/CoreValidation.txt",lines);throw;}
    }
    [MenuItem("Gundam/Combat/Execution Rhythm/Validate All Bosses and Players")]
    public static void Start()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play Mode first.");
        if(SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Save the current scene first.");
        Core();Directory.CreateDirectory(Folder);
        foreach(string key in IntKeys){SessionState.SetBool(Flag+key+".had",PlayerPrefs.HasKey(key));SessionState.SetInt(Flag+key,PlayerPrefs.GetInt(key,0));}
        foreach(string key in new[]{PlayerSelectionData.PreferenceKey,PlayerProgress.SaveKey,CloudSyncClient.UrlPrefKey,CloudSyncClient.PlayerIdPrefKey})
        {SessionState.SetBool(Flag+key+".had",PlayerPrefs.HasKey(key));SessionState.SetString(Flag+key,PlayerPrefs.GetString(key,""));}
        SessionState.SetBool(Flag,true);
        PlayerPrefs.SetString(CloudSyncClient.UrlPrefKey,"http://127.0.0.1:18761");
        PlayerPrefs.SetString(CloudSyncClient.PlayerIdPrefKey,"local_qa");PlayerPrefs.Save();PlayerSelectionData.Equip("Unicorn");
        ChallengeUIValidation.SetSize(new(1920,1080));EditorSceneManager.OpenScene(SkyDefenderStageAuthoring.ScenePath);EditorApplication.isPlaying=true;
    }
    static void Mode(PlayModeStateChange state)
    {
        if(!SessionState.GetBool(Flag,false))return;
        if(state==PlayModeStateChange.EnteredPlayMode)
        {log.Clear();stack.Clear();finished=false;deadline=EditorApplication.timeSinceStartup+1000;Application.runInBackground=true;Application.logMessageReceived+=OnLog;stack.Push(Run());}
        if(state==PlayModeStateChange.EnteredEditMode)
        {
            Application.logMessageReceived-=OnLog;stack.Clear();Time.timeScale=1;
            foreach(string key in IntKeys){if(SessionState.GetBool(Flag+key+".had",false))PlayerPrefs.SetInt(key,SessionState.GetInt(Flag+key,0));else PlayerPrefs.DeleteKey(key);}
            foreach(string key in new[]{PlayerSelectionData.PreferenceKey,PlayerProgress.SaveKey,CloudSyncClient.UrlPrefKey,CloudSyncClient.PlayerIdPrefKey})
            {if(SessionState.GetBool(Flag+key+".had",false))PlayerPrefs.SetString(key,SessionState.GetString(Flag+key,""));else PlayerPrefs.DeleteKey(key);}
            PlayerPrefs.Save();PlayerProgress.Reload();SessionState.SetBool(Flag,false);
            if(!finished){log.Add("FAIL: interrupted");File.WriteAllLines(Folder+"/IntegrationValidation.txt",log);}
            EditorApplication.delayCall+=()=>{if(!EditorApplication.isPlaying)EditorSceneManager.OpenScene(StoryStage.LobbyScenePath);};
        }
    }
    static void OnLog(string message,string trace,LogType type)
    {if(type==LogType.Exception||type==LogType.Error||type==LogType.Assert)log.Add("UNITY ERROR: "+message);}
    static void Tick()
    {
        if(!SessionState.GetBool(Flag,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling||stack.Count==0)return;
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Rhythm integration timed out");
            var current=stack.Peek();if(!current.MoveNext()){stack.Pop();if(stack.Count==0)Finish(true);return;}
            if(current.Current is IEnumerator next)stack.Push(next);
        }
        catch(Exception e){log.Add(e.ToString());Finish(false);}
    }
    static IEnumerator Wait(float seconds)
    {double end=EditorApplication.timeSinceStartup+seconds;while(EditorApplication.timeSinceStartup<end)yield return null;}
    static bool Ready(CharacterBattlePackage package)=>package.unicorn?package.unicorn.CanChooseAction:package.rouge.CanUseSkill(0);
    // EditorApplication.update is outside the player input loop. Drive the
    // installed package's Dynamic update explicitly, like InputTestFixture.
    static void FlushTestInput()=>typeof(InputSystem).GetMethod("Update",BindingFlags.Static|BindingFlags.NonPublic,null,new[]{typeof(InputUpdateType)},null)
        .Invoke(null,new object[]{InputUpdateType.Dynamic});
    static IEnumerator Run()
    {
        string[] scenes=new[]{SkyDefenderStageAuthoring.ScenePath}.Concat(Enumerable.Range(0,5).Select(PlanetChallengeAuthoring.ScenePath)).ToArray();
        foreach(string unit in new[]{"Unicorn","StrikeRouge"})
        for(int sceneIndex=0;sceneIndex<scenes.Length;sceneIndex++)
        foreach(bool lose in new[]{false,true})
        {
            PlayerSelectionData.Equip(unit);
            if(SceneManager.GetActiveScene().path!=scenes[sceneIndex]||sceneIndex>0||lose||unit!="Unicorn")
            {var load=SceneManager.LoadSceneAsync(scenes[sceneIndex]);while(!load.isDone)yield return null;}
            yield return Wait(.25f);
            StoryBattleController stage=null;
            while(!(stage=UnityEngine.Object.FindAnyObjectByType<StoryBattleController>())||!stage.ActivePackage)yield return null;
            var package=stage.ActivePackage;
            var challenge=UnityEngine.Object.FindAnyObjectByType<ExecutionClashController>();
            var sky=UnityEngine.Object.FindAnyObjectByType<SkyBossEncounter>();
            var sequence=challenge?challenge.Sequence:sky.Sequence;
            var fighter=challenge?challenge.Boss.fighter:sky.Boss.fighter;
            var model=challenge?challenge.Boss.model:sky.Boss.model;
            if(challenge){challenge.DeveloperFrozen=true;challenge.DeveloperUnlimitedHP=true;challenge.DeveloperFullBurst=false;}
            else {sky.DeveloperFrozen=true;sky.DeveloperUnlimitedHP=true;sky.DeveloperFullBurst=false;}
            package.SetEnemiesFrozenForTest(true);package.player.InfiniteHealthForTest=true;
            while(!Ready(package))yield return null;
            string label=unit+" / "+Path.GetFileNameWithoutExtension(scenes[sceneIndex])+" / "+(lose?"FAIL":"WIN");
            if(unit=="StrikeRouge"&&sceneIndex==0&&!lose)
            {
                for(int skill=0;skill<3;skill++)
                {
                    package.ChargeBurstForTest();int before=package.rouge.ActionsResolved;
                    Check(package.rouge.TryUseSkill(skill),"Rouge skill "+(skill+1)+" still starts after coroutine refactor");
                    double limit=EditorApplication.timeSinceStartup+30;
                    while(package.rouge.ActionsResolved==before||!Ready(package))
                    {if(EditorApplication.timeSinceStartup>limit)throw new TimeoutException("Rouge ordinary skill did not recover");yield return null;}
                    Check(package.rouge.ActionsResolved==before+1&&!package.Cinematic,"Rouge skill "+(skill+1)+" recovers and completes once");
                    Check(Vector3.Distance(package.player.visual.position,package.player.RestVisualWorldPosition)<.1f,"Rouge skill "+(skill+1)+" returns to its home position");
                }
            }
            Check(package.IsPaused==false&&sequence&&!sequence.Active,"Ready: "+label);
            // Boundary and resource tests use the actual damage adapter before the real cast.
            fighter.ApplyBossVitals(fighter.maxHealth/2,0,0,false);fighter.SetPlayerUltimateActive(true);
            fighter.ReceivePreciseCombatHit(1,0,1,1);
            Check(!sequence.Active,"Exactly 50 percent cannot open execution: "+label);
            fighter.SetPlayerUltimateActive(false);fighter.ApplyBossVitals(Mathf.RoundToInt(fighter.maxHealth*.45f),0,0,false);
            fighter.ReceivePreciseCombatHit(1,0,1,1);Check(!sequence.Active,"Basic damage below half cannot open execution: "+label);
            fighter.ApplyBossVitals(Mathf.RoundToInt(fighter.maxHealth*.45f),0,0,false);
            package.ChargeBurstForTest();
            int completions=package.unicorn?package.unicorn.SkillCompletions:package.rouge.ActionsResolved;
            Check(package.unicorn?package.unicorn.SelectSkill(3)&&package.unicorn.ExecuteSkill():package.rouge.TryUseSkill(3),"Real five-cell Full Burst starts: "+label);
            while(!sequence.Running)yield return null;
            int held=fighter.Health;int spent=package.unicorn?package.unicorn.Burst:package.rouge.Burst;
            Check(spent==0&&package.IsPaused&&Mathf.Approximately(Time.timeScale,.15f),"All five cells spent; battle paused: "+label);
            fighter.ReceiveCombatHit(999999,999999);Check(fighter.Health==held,"Execution locks incoming damage: "+label);
            var session=sequence.Rhythm;
            int expectedCount=sceneIndex<=1?15:sceneIndex<=3?18:22;
            Check(session.Round.Chart.Notes.Length==expectedCount,"Correct difficulty tier and note count: "+label);
            Check(session.View.notes.Length==22,"Pooled note capacity is bounded: "+label);
            Check(UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length==1,"One EventSystem: "+label);
            if(!lose)
            {
                session.Suspend();double frozen=session.Elapsed;yield return Wait(.15f);
                Check(session.Suspended&&Math.Abs(session.Elapsed-frozen)<.001,"Application interruption freezes rhythm clock: "+label);
                session.Resume();yield return Wait(.75f);Check(!session.Suspended,"Countdown resumes without skipping notes: "+label);
                // Touch the actual lane hit area through the EventSystem at the first note time.
                var note=session.Round.Chart.Notes[0];session.SetElapsedForTest(note.TargetTime);
                var lane=session.View.lanes[note.Lane];Canvas.ForceUpdateCanvases();
                var pointer=new PointerEventData(EventSystem.current){pointerId=10,position=RectTransformUtility.WorldToScreenPoint(null,lane.TransformPoint(lane.rect.center))};
                var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
                Check(hits.Count>0&&(hits[0].gameObject==lane.gameObject||hits[0].gameObject.transform.IsChildOf(lane)),"Correct lane owns the top touch raycast: "+label);
                ExecuteEvents.Execute(lane.gameObject,pointer,ExecuteEvents.pointerDownHandler);
                session.EvaluateForTest(note.TargetTime);
                Check(session.Round.Perfects==1,"PointerDown resolves a PERFECT without waiting for release: "+label);
                if(unit=="Unicorn")
                {
                    session.EvaluateForTest(note.TargetTime);yield return Wait(.12f);
                    ScreenCapture.CaptureScreenshot(Folder+"/"+Path.GetFileNameWithoutExtension(scenes[sceneIndex])+"_Rhythm.png");yield return Wait(.2f);
                }
                if(unit=="Unicorn"&&sceneIndex==1)
                {
                    foreach(var size in new[]{new Vector2Int(2400,1080),new Vector2Int(1440,1080)})
                    {
                        ChallengeUIValidation.SetSize(size);yield return Wait(.7f);Canvas.ForceUpdateCanvases();session.View.ApplySafeArea();Canvas.ForceUpdateCanvases();
                        var corners=new Vector3[4];session.View.cockpit.GetWorldCorners(corners);
                        ScreenCapture.CaptureScreenshot(Folder+"/Rhythm_"+size.x+"x"+size.y+".png");yield return Wait(.2f);
                        Check(corners.All(p=>p.x>=-1&&p.y>=-1&&p.x<=Screen.width+1&&p.y<=Screen.height+1),"Cockpit fits "+size+" screen="+Screen.width+"x"+Screen.height+" corners="+string.Join(";",corners.Select(p=>p.ToString())));
                    }
                    ChallengeUIValidation.SetSize(new(1920,1080));yield return Wait(.3f);
                }
                if(unit=="Unicorn"&&sceneIndex==0)
                {
                    var background=InputSystem.settings.backgroundBehavior;
                    var editorInput=InputSystem.settings.editorInputBehaviorInPlayMode;
                    InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                    InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    var keyboard=InputSystem.AddDevice<Keyboard>();
                    try
                    {
                        Key[] wasd={Key.A,Key.S,Key.W,Key.D},arrows={Key.LeftArrow,Key.DownArrow,Key.UpArrow,Key.RightArrow};
                        for(int i=1;i<=8;i++)
                        {
                            var upcoming=session.Round.Chart.Notes[i];Key key=(i<=4?wasd:arrows)[upcoming.Lane];
                            InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));FlushTestInput();
                            session.EvaluateForTest(upcoming.TargetTime,true);
                            InputSystem.QueueStateEvent(keyboard,new KeyboardState());FlushTestInput();
                            Check(session.Round.States[i]==RhythmNoteState.Hit,"Real InputSystem "+key+" maps to lane "+upcoming.Lane);
                        }
                    }
                    finally
                    {
                        InputSystem.RemoveDevice(keyboard);
                        InputSystem.settings.backgroundBehavior=background;
                        InputSystem.settings.editorInputBehaviorInPlayMode=editorInput;
                    }
                }
                if(unit=="StrikeRouge")
                {
                    yield return Wait(2);
                    Check(package.rouge.Burst==0&&package.rouge.ActionsResolved==completions,"Rouge cannot refund Burst or end the turn during execution: "+label);
                }
            }
            RhythmValidationSupport.Drive(session,lose);
            Check(session.Round.Finished&&session.Round.Won!=lose,"Score threshold determines outcome: "+label);
            while(sequence.Active)yield return null;
            yield return Wait(.15f);
            Check(Mathf.Approximately(Time.timeScale,1)&&!package.IsPaused&&!session.View.gameObject.activeSelf,"Time, combat input and overlay restored: "+label);
            Check(!package.Cinematic,"Ultimate cinematic cannot remain locked after execution: "+label);
            if(lose)
            {
                while(!Ready(package))yield return null;
                Check(fighter.Health==Mathf.Min(fighter.maxHealth,held+Mathf.RoundToInt(fighter.maxHealth*.1f)),"Failure ADDS ten percent maximum HP: "+label);
                Check(Mathf.Approximately(fighter.Armor,fighter.maxArmor)&&model.gameObject.activeSelf,"Failure restores full Armor and live model: "+label);
                int burst=package.unicorn?package.unicorn.Burst:package.rouge.Burst;
                Check(burst==1,"No Burst refund; exactly one end-turn cell: "+label);
                int resolved=package.unicorn?package.unicorn.SkillCompletions:package.rouge.ActionsResolved;
                Check(resolved==completions+1,"Ultimate completes only once: "+label);
            }
            else
            {
                while(!package.Victory)yield return null;
                Check(fighter.Health==0&&!model.gameObject.activeSelf,"Win destroys boss once: "+label);
                var title=(TMPro.TMP_Text)typeof(StoryBattleController).GetField("resultTitle",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(stage);
                Check(title.text=="Victory","Battle result reaches Victory: "+label);
            }
            Check(package.GetComponentsInChildren<MonoBehaviour>(true).All(c=>c),"No missing scripts after result: "+label);
        }
    }
    static void Finish(bool passed)
    {
        finished=true;stack.Clear();if(log.Any(s=>s.StartsWith("UNITY ERROR:")))passed=false;
        log.Add("RESULT: "+(passed?"PASS":"FAIL"));File.WriteAllLines(Folder+"/IntegrationValidation.txt",log);
        Debug.Log("RHYTHM_INTEGRATION_"+(passed?"PASS":"FAIL"));EditorApplication.isPlaying=false;
    }
}
