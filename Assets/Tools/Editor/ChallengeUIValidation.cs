using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using GundamGame;
using GundamGame.Challenge;
using GundamGame.CombatDemo;
using GundamGame.Story;
using GundamLobby;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Retained regression check for navigation, bindings, raycasts, responsive layout and five deployments.
[InitializeOnLoad]
public static class ChallengeUIValidation
{
    const string Flag="Challenge.UI.Validation",Folder="Docs/Reports/ChallengeUI";
    const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
    static readonly List<string> lines=new();
    static readonly Stack<IEnumerator> stack=new();
    static double deadline;
    static bool finished;
    static string[] IntKeys=>new[]{ChallengeProgress.Key}.Concat(Enumerable.Range(0,5).Select(i=>"Gundam.Challenge.Cleared."+i)).ToArray();
    static ChallengeUIValidation(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Mode;}

    [MenuItem("Gundam/Challenge/UI/Validate Full Flow")]
    public static void Start()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play Mode first.");
        if(SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Save the open scene first.");
        Directory.CreateDirectory(Folder);
        foreach(string key in IntKeys){SessionState.SetBool(Flag+key+".had",PlayerPrefs.HasKey(key));SessionState.SetInt(Flag+key,PlayerPrefs.GetInt(key,0));}
        foreach(string key in new[]{PlayerSelectionData.PreferenceKey,PlayerProgress.SaveKey,CloudSyncClient.UrlPrefKey,CloudSyncClient.PlayerIdPrefKey})
        {SessionState.SetBool(Flag+key+".had",PlayerPrefs.HasKey(key));SessionState.SetString(Flag+key,PlayerPrefs.GetString(key,""));}
        SessionState.SetBool(Flag,true);
        PlayerPrefs.SetString(CloudSyncClient.UrlPrefKey,"http://127.0.0.1:18761");
        PlayerPrefs.SetString(CloudSyncClient.PlayerIdPrefKey,"local_qa");PlayerPrefs.Save();
        PlayerSelectionData.Equip("Unicorn");PlayerPrefs.SetInt(ChallengeProgress.Key,0);
        for(int i=0;i<5;i++)PlayerPrefs.DeleteKey("Gundam.Challenge.Cleared."+i);
        SetSize(new(1920,1080));EditorSceneManager.OpenScene(StoryStage.LobbyScenePath);EditorApplication.isPlaying=true;
    }
    static void Mode(PlayModeStateChange mode)
    {
        if(!SessionState.GetBool(Flag,false))return;
        if(mode==PlayModeStateChange.EnteredPlayMode)
        {
            lines.Clear();stack.Clear();finished=false;deadline=EditorApplication.timeSinceStartup+260;
            Application.logMessageReceived+=Log;stack.Push(Run());
        }
        if(mode==PlayModeStateChange.EnteredEditMode)
        {
            Application.logMessageReceived-=Log;
            foreach(string key in IntKeys){if(SessionState.GetBool(Flag+key+".had",false))PlayerPrefs.SetInt(key,SessionState.GetInt(Flag+key,0));else PlayerPrefs.DeleteKey(key);}
            foreach(string key in new[]{PlayerSelectionData.PreferenceKey,PlayerProgress.SaveKey,CloudSyncClient.UrlPrefKey,CloudSyncClient.PlayerIdPrefKey})
            {if(SessionState.GetBool(Flag+key+".had",false))PlayerPrefs.SetString(key,SessionState.GetString(Flag+key,""));else PlayerPrefs.DeleteKey(key);}
            PlayerPrefs.Save();PlayerProgress.Reload();SessionState.SetBool(Flag,false);stack.Clear();
            if(!finished){lines.Add("FAIL: validation was interrupted");File.WriteAllLines(Folder+"/Validation.txt",lines);}
            RestoreSize();
        }
    }
    static void Log(string text,string trace,LogType type)
    {if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)lines.Add("UNITY ERROR: "+text);}
    static void Check(bool value,string text)
    {if(!value)throw new InvalidOperationException(text);lines.Add("PASS: "+text);}
    static void Tick()
    {
        if(!SessionState.GetBool(Flag,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling||stack.Count==0)return;
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Challenge UI validation timed out");
            var current=stack.Peek();
            if(!current.MoveNext()){stack.Pop();if(stack.Count==0)Finish(true);return;}
            if(current.Current is IEnumerator nested)stack.Push(nested);
        }
        catch(Exception e){lines.Add(e.ToString());Finish(false);}
    }
    static IEnumerator Wait(float seconds)
    {double until=EditorApplication.timeSinceStartup+seconds;while(EditorApplication.timeSinceStartup<until)yield return null;}
    static void Click(Button button)
    {
        Check(button&&button.interactable&&button.gameObject.activeInHierarchy,"Interactive button: "+(button?button.name:"missing"));
        Canvas.ForceUpdateCanvases();var rect=(RectTransform)button.transform;
        var pointer=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center))};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
        Check(hits.Count>0&&(hits[0].gameObject==button.gameObject||hits[0].gameObject.transform.IsChildOf(button.transform)),"Top raycast belongs to "+button.name);
        ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerClickHandler);
    }
    static IEnumerator Run()
    {
        yield return Wait(1);
        var battle=UnityEngine.Object.FindAnyObjectByType<BattleController>();
        Check(battle&&battle.challengeFlow&&battle.challengeFlow.screenPrefab,"Lobby has the authored Challenge prefab");
        yield return ValidateMergedLobby(battle);
        battle.Open();battle.SelectMode(2);battle.Launch();yield return Wait(.5f);
        var ui=battle.challengeFlow;var view=ui.View;
        Check(ui.IsOpen&&view,"Battle Challenge launches Solar Conquest");
        Check(battle.launchLabel.text=="START","Battle launch button says START");
        Check(view.GetComponentInChildren<CanvasGroup>().ignoreParentGroups,"Root ignores inherited CanvasGroups");
        var backdrop=view.transform.Find("Opaque space backdrop").GetComponent<Image>();
        Check(backdrop.raycastTarget&&Mathf.Approximately(backdrop.color.a,1),"Opaque backdrop blocks Lobby and raycasts");
        Click(view.planetButtons[4]);yield return Wait(.2f);
        Check(ui.SelectedPlanet==4&&view.deployButton.interactable&&view.deployLabel.text=="START","Saturn is immediately playable on a fresh save with START");
        Check(ChallengeProgress.HighestUnlocked==0,"Opening later planets does not fake progression");
        Check(view.planetImages.All(i=>i.enabled&&i.gameObject.activeInHierarchy),"All five planet artworks remain visible");
        PlayerPrefs.SetInt("Gundam.Challenge.Cleared.0",1);
        Click(view.planetButtons[0]);yield return Wait(.2f);
        Check(view.progress.text.Contains("01 / 05"),"Clear counter reads clear flags rather than highest-unlocked index");
        for(int p=0;p<5;p++)
        {
            Click(view.planetButtons[p]);yield return Wait(.15f);
            Check(ui.CanStartPlanet(p)&&view.deployButton.interactable&&view.deployLabel.text=="START","Planet "+p+" is available without previous clears");
            Check(!view.planetStates[p].text.Contains("LOCKED"),"Planet "+p+" has no obsolete locked label");
            var def=ui.SelectedStage.challengeBoss;
            Check(view.bossName.text==def.displayName&&view.bossArt.sprite==ui.theme.At(p).bossArt,"Planet "+p+" binds matching boss name and artwork");
            int[] expected={def.maxHP,def.attack,def.defense,def.speed,def.breakDamage,def.maxArmor};
            for(int i=0;i<6;i++)Check(view.stats[i].text.EndsWith(expected[i].ToString("N0")),"Planet "+p+" stat "+i+" matches combat data");
            for(int s=0;s<4;s++)
            {
                Click(view.skillButtons[s]);
                Check(view.skillPopup.activeSelf&&view.skillTitle.text==def.skills[s].name.ToUpperInvariant(),"Planet "+p+" skill "+s+" reads boss definition");
                Check(view.skillCosts[s].text==def.skills[s].burstCost+" BURST","Skill Burst cost is data-bound");
                ui.Close();Check(!view.skillPopup.activeSelf&&ui.IsOpen,"Back dismisses skill inspector before closing Challenge");
            }
        }
        foreach(Vector2Int size in new[]{new Vector2Int(1920,1080),new Vector2Int(2400,1080),new Vector2Int(1440,1080)})
        {
            SetSize(size);yield return Wait(.7f);ui.SelectPlanet(size.x==2400?4:0);yield return Wait(.2f);
            Check(Screen.width==size.x&&Screen.height==size.y,"Game View is "+size);
            var corners=new Vector3[4];view.frame.GetWorldCorners(corners);
            Check(corners.All(c=>c.x>=-1&&c.y>=-1&&c.x<=Screen.width+1&&c.y<=Screen.height+1),"Composition fits "+size);
            Check(view.unitName.text==GameSessionManager.EquippedGundam.displayName,"Equipped unit reads current session");
            ScreenCapture.CaptureScreenshot(Folder+"/SolarConquest_"+size.x+"x"+size.y+".png");yield return Wait(.4f);
        }
        SetSize(new(1920,1080));yield return Wait(.4f);
        for(int i=0;i<3;i++)
        {
            ui.Close();yield return Wait(.35f);Check(!ui.IsOpen&&battle.IsOpen,"Close returns exactly to Battle");
            battle.Launch();yield return Wait(.35f);Check(ui.IsOpen,"Challenge reopens without blocked input");
        }
        PlayerSelectionData.Equip("StrikeRouge");ui.SelectPlanet(0);
        Check(view.unitName.text==GameSessionManager.EquippedGundam.displayName,"Strike Rouge session data appears in the equipped strip");
        PlayerSelectionData.Equip("Unicorn");
        for(int p=0;p<5;p++)
        {
            if(p>0){battle=UnityEngine.Object.FindAnyObjectByType<BattleController>();battle.Open();battle.SelectMode(2);battle.Launch();yield return Wait(.35f);ui=battle.challengeFlow;}
            ui.SelectPlanet(p);string target=ui.SelectedStage.scenePath;
            PlayerPrefs.SetInt(ChallengeProgress.Key,0);
            for(int q=0;q<5;q++)PlayerPrefs.DeleteKey("Gundam.Challenge.Cleared."+q);
            ui.SelectPlanet(p);
            Check(ui.CanStartPlanet(p)&&ui.View.deployLabel.text=="START","Fresh progress can start planet "+p);
            Check(EditorBuildSettings.scenes.Any(s=>s.enabled&&s.path==target),"Scene enabled for planet "+p);
            Click(ui.View.deployButton);ui.DeploySelected(); // Double activation must remain guarded.
            yield return Wait(1);
            StoryBattleController stage=null;
            while(!(stage=UnityEngine.Object.FindAnyObjectByType<StoryBattleController>())||!stage.ActivePackage)yield return null;
            Check(SceneManager.GetActiveScene().path==target,"Deploy loads the selected planet "+p);
            var pack=stage.ActivePackage;
            var boss=UnityEngine.Object.FindAnyObjectByType<ChallengeBossController>();
            Check(boss&&boss.definition.planetId==p&&pack.Opponents.Length==1,"Expected boss package is loaded for planet "+p);
            Check(UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length==1,"One EventSystem in planet "+p);
            while(!pack.unicorn.CanChooseAction)yield return null;
            pack.SetEnemiesFrozenForTest(p%2==0);
            // Resolve a real turn so the combat state machine reaches its terminal phase.
            // Execution minigame behavior is covered by the existing combat regression suite.
            if(p%2==0)boss.fighter.ApplyBossVitals(1,0,0,false);
            else pack.player.ApplyBossVitals(1,0,0,false);
            Check(pack.unicorn.SelectSkill(0)&&pack.unicorn.ExecuteSkill(),"Actual basic skill starts the result test");
            while(p%2==0?!pack.Victory:!pack.Defeat)yield return null;
            yield return Wait(.3f);
            var title=(TMPro.TMP_Text)typeof(StoryBattleController).GetField("resultTitle",Private).GetValue(stage);
            Check(title.text==(p%2==0?"Victory":"Defeat"),"Result panel works for planet "+p+": "+title.text);
            if(p%2==0)Check(PlayerPrefs.GetInt("Gundam.Challenge.Cleared."+p,0)==1,"Victory updates challenge clear flag");
            var lobby=(Button)typeof(StoryBattleController).GetField("lobbyButton",Private).GetValue(stage);
            Click(lobby);yield return Wait(1);
            while(!UnityEngine.Object.FindAnyObjectByType<BattleController>())yield return null;
            Check(SceneManager.GetActiveScene().path==StoryStage.LobbyScenePath,"Result returns to Lobby for planet "+p);
        }
        battle=UnityEngine.Object.FindAnyObjectByType<BattleController>();battle.Open();battle.SelectMode(2);battle.Launch();yield return Wait(.3f);
        Check(battle.challengeFlow.View.GetComponentsInChildren<MonoBehaviour>(true).All(m=>m),"Final Challenge view has no missing scripts");
    }
    static void Finish(bool passed)
    {
        finished=true;stack.Clear();if(lines.Any(s=>s.StartsWith("UNITY ERROR:")))passed=false;
        lines.Add("RESULT: "+(passed?"PASS":"FAIL"));File.WriteAllLines(Folder+"/Validation.txt",lines);
        Debug.Log("CHALLENGE_UI_VALIDATION_"+(passed?"PASS":"FAIL"));EditorApplication.isPlaying=false;
    }
    static IEnumerator ValidateMergedLobby(BattleController battle)
    {
        if(CloudSyncClient.Instance)
        {
            Check(CloudSyncClient.BaseUrl=="http://127.0.0.1:18761","Merge QA uses an isolated loopback cloud endpoint");
            UnityEngine.Object.Destroy(CloudSyncClient.Instance.gameObject);
            yield return Wait(.1f);
        }
        var dash=battle.dashboard;
        Check(UnityEngine.Object.FindFirstObjectByType<LobbyStatUpgradePanel>(FindObjectsInactive.Include),"New Lobby stat-upgrade panel is bound");
        Check(SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MonoBehaviour>(true)).All(m=>m),"Merged Lobby has no missing scripts");
        var weapon=dash.weaponry;float originalFov=weapon.previewCamera.fieldOfView;
        weapon.Open();yield return Wait(.5f);
        Check(weapon.IsOpen&&weapon.PreviewModel&&weapon.Loadout,"Merged Weaponry creates the model and equipment UI");
        float overview=weapon.previewCamera.fieldOfView;
        weapon.FocusPart(EquipmentSlot.Head);yield return Wait(.7f);
        Check(weapon.IsPartFocused&&weapon.previewCamera.fieldOfView<overview-1,"Weaponry focuses a body part and zooms in");
        weapon.ResetCameraToOverview();yield return Wait(.7f);
        Check(!weapon.IsPartFocused&&Mathf.Abs(weapon.previewCamera.fieldOfView-overview)<.5f,"Weaponry restores the overview");
        weapon.Close();yield return Wait(.1f);
        Check(!weapon.IsOpen&&Mathf.Approximately(weapon.previewCamera.fieldOfView,originalFov),"Weaponry closes and restores the Lobby camera");
        var journal=GundamStoryJournal.For(dash);journal.Open("Unicorn");yield return Wait(.2f);
        Check(GundamStoryJournal.IsOpen,"New Story Journal opens with the Unicorn preview");
        journal.Close();yield return Wait(.1f);Check(!GundamStoryJournal.IsOpen,"Story Journal closes without blocking navigation");
        var squad=OnlineSquadPanel.For(dash);squad.Open("PVP ARENA","PVP_ARENA",()=>{});yield return Wait(.3f);
        Check(OnlineSquadPanel.IsOpen&&OnlineSquadPanel.BlocksInput,"Online room UI opens and owns input");
        Check(squad.GetComponentsInChildren<Button>(true).Any(b=>b.name=="Create Room"),"Online room UI includes the Create Room action");
        squad.Close();yield return Wait(.1f);Check(!OnlineSquadPanel.IsOpen&&!OnlineSquadPanel.BlocksInput,"Online room UI closes and releases input");
        var actor=new GameObject("Remote sync merge QA").AddComponent<DemoFighter>();actor.ResetFighter();
        actor.ApplyBossVitals(50,10,0,false);actor.RestoreArmor(15);
        Check(Mathf.Approximately(actor.Armor,25),"Local Armor recovery survives the network merge");
        int events=0;bool remoteFlag=false;actor.ImpactReceived+=(f,d,b)=>{events++;remoteFlag=f.IsApplyingRemoteSync;};
        actor.ApplyRemoteSync(70,20,4,false);
        Check(actor.Health==70&&Mathf.Approximately(actor.Armor,20)&&events==1&&remoteFlag&&!actor.IsApplyingRemoteSync,"Remote vitals apply once with the anti-echo flag scoped to the event");
        UnityEngine.Object.Destroy(actor.gameObject);
    }
    public static void SetSize(Vector2Int size)
    {
        const BindingFlags flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
        var assembly=typeof(UnityEditor.Editor).Assembly;var type=assembly.GetType("UnityEditor.GameViewSizes");
        var singleton=typeof(ScriptableSingleton<>).MakeGenericType(type);var sizes=singleton.GetProperty("instance",flags).GetValue(null);
        var group=type.GetProperty("currentGroup",flags).GetValue(sizes);var groupType=group.GetType();
        int count=(int)groupType.GetMethod("GetTotalCount",flags).Invoke(group,null),found=-1;
        var sizeType=assembly.GetType("UnityEditor.GameViewSize");
        for(int i=0;i<count;i++)
        {
            var item=groupType.GetMethod("GetGameViewSize",flags).Invoke(group,new object[]{i});
            if((int)sizeType.GetProperty("width",flags).GetValue(item)==size.x&&(int)sizeType.GetProperty("height",flags).GetValue(item)==size.y){found=i;break;}
        }
        if(found<0)
        {
            var item=Activator.CreateInstance(sizeType,flags,null,new object[]{Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),size.x,size.y,"Challenge QA "+size.x+"x"+size.y},null);
            groupType.GetMethod("AddCustomSize",flags).Invoke(group,new[]{item});found=count;
        }
        var viewType=assembly.GetType("UnityEditor.GameView");var window=EditorWindow.GetWindow(viewType);
        if(!SessionState.GetBool(Flag+"sizeSaved",false))
        {SessionState.SetInt(Flag+"originalSize",(int)viewType.GetProperty("selectedSizeIndex",flags).GetValue(window));SessionState.SetBool(Flag+"sizeSaved",true);}
        viewType.GetProperty("selectedSizeIndex",flags).SetValue(window,found);window.Show();window.Repaint();
    }
    static void RestoreSize()
    {
        if(!SessionState.GetBool(Flag+"sizeSaved",false))return;
        var type=typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView");
        type.GetProperty("selectedSizeIndex",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).SetValue(EditorWindow.GetWindow(type),SessionState.GetInt(Flag+"originalSize",0));
        SessionState.SetBool(Flag+"sizeSaved",false);
    }
}
