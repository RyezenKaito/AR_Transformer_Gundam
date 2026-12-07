using TMPro;
using UnityEngine;
using UnityEngine.UI;
using GundamGame.CombatDemo;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace GundamLobby
{
    [DefaultExecutionOrder(220)]
    public class BattleController : MonoBehaviour
    {
        public HomeLobbyDashboard dashboard;
        public BattleModeCatalog catalog;
        public GameObject battleCanvas,stage,modelMount;
        public Transform mapPivot;
        public Camera previewCamera;
        public BattleModeCard[] cards;
        public BattleMapPin[] pins;
        public TMP_Text modeLabel,descriptionLabel,codeLabel,levelLabel,energyLabel,locationLabel,unitLabel,launchLabel,difficultyLabel;
        public Image unitPortrait;
        public Button normalButton,hardButton;
        public CanvasGroup toast;
        public TMP_Text toastLabel;
        [Header("Chapter and stage selection")]
        public LobbyStoryFlow campaignFlow;
        public int SelectedMode {get;private set;}
        public int SelectedLocation {get;private set;}
        public bool Advanced {get;private set;}
        public bool IsOpen=>battleCanvas&&battleCanvas.activeSelf;
        public GameObject PreviewModel=>previewModel;
        public int LaunchCount {get;private set;}
        GameObject previewModel;
        Vector3 savedCameraPosition;Quaternion savedCameraRotation;float savedFov,toastUntil,mapYaw;
        bool pivotWasActive,lobbyWasEnabled,resumeAfterStriker;
        int screenW,screenH;

        const int MapsCount = 6;
        const int OrbitalModeIndex = 0;
        const int TrainingModeIndex = 1;
        const int ChallengeModeIndex = 2;
        bool syncingSelection;
        Button onlinePvpButton;
        TMP_Text onlinePvpLabel;

        void Awake(){battleCanvas.SetActive(false);stage.SetActive(false);}
        void OnDestroy(){OnlineSquadPanel.SquadChanged-=RefreshOnlinePvpLabel;}
        public void Open()
        {
            if(IsOpen)return;
            dashboard.OpenLaboratory();
            savedCameraPosition=previewCamera.transform.position;savedCameraRotation=previewCamera.transform.rotation;savedFov=previewCamera.fieldOfView;
            pivotWasActive=dashboard.lobby.modelPivot.gameObject.activeSelf;lobbyWasEnabled=dashboard.lobby.enabled;
            dashboard.lobby.enabled=false;dashboard.lobby.modelPivot.gameObject.SetActive(false);dashboard.striker.lobbyCanvas.SetActive(false);
            stage.SetActive(true);battleCanvas.SetActive(true);SpawnPreview();
            previewCamera.transform.position=new Vector3(.6f,7.6f,-18.5f);previewCamera.transform.LookAt(new Vector3(.6f,2.8f,-.8f));previewCamera.fieldOfView=46;
            Fit();EnsureOnlinePvpButton();RefreshOnlinePvpLabel();SyncPinLabels();SelectMode(SelectedMode);SelectLocation(SelectedLocation);SetDifficulty(Advanced);toast.alpha=0;toastUntil=0;
        }
        void EnsureOnlinePvpButton()
        {
            if(onlinePvpButton||!battleCanvas)return;
            var font=launchLabel?launchLabel.font:(modeLabel?modeLabel.font:null);
            if(!font)return;
            onlinePvpButton=ProgressionUi.Button("Online PvP Arena","ONLINE PVP ARENA  ·  4P",battleCanvas.transform,font,32f,870f,320f,52f,OpenOnlinePvp,false);
            onlinePvpLabel=onlinePvpButton.GetComponentInChildren<TMP_Text>();
            if(onlinePvpLabel){onlinePvpLabel.enableAutoSizing=false;onlinePvpLabel.fontSize=19f;onlinePvpLabel.color=new Color(.82f,.97f,1f,1f);}
            var shape=onlinePvpButton.GetComponent<LobbyShape>();
            if(shape){shape.color=new Color(.03f,.16f,.24f,.96f);shape.border=new Color(.125f,.785f,.965f,1f);shape.thickness=2f;shape.SetVerticesDirty();}
            var hover=onlinePvpButton.GetComponent<LobbyHover>();
            if(hover){hover.normal=new Color(.03f,.16f,.24f,.96f);hover.hover=new Color(.05f,.27f,.38f,.99f);hover.pressed=new Color(.08f,.35f,.48f,1f);}
            OnlineSquadPanel.SquadChanged-=RefreshOnlinePvpLabel;
            OnlineSquadPanel.SquadChanged+=RefreshOnlinePvpLabel;
        }
        void RefreshOnlinePvpLabel()
        {
            if(!onlinePvpLabel)return;
            string code=OnlineSquadPanel.ActiveRoomCode;
            int count=OnlineSquadPanel.ActivePlayerCount;
            onlinePvpLabel.text=string.IsNullOrEmpty(code)
                ? "ONLINE PVP ARENA  ·  4P"
                : $"ONLINE ROOM  {count}/4  [{code}]";
        }
        public void OpenOnlinePvp()
        {
            if(!IsOpen||(campaignFlow&&campaignFlow.IsOpen))return;
            var unit=dashboard.ActiveUnit;
            if(unit==null||!PlayerSelectionData.Supports(unit.id))
            {
                Notify("Select a playable Gundam before opening Online PvP.");
                return;
            }
            PlayerSelectionData.Equip(unit.id);
            OnlineSquadPanel.For(dashboard).Open("PVP ARENA","PVP_ARENA",LaunchOnlinePvp);
        }
        void LaunchOnlinePvp()
        {
            if(!campaignFlow)return;
            int mapIdx=Mathf.Clamp(SelectedLocation,0,MapsCount-1);
            SortieSession.Mode=1;
            SortieSession.Advanced=false;
            SortieSession.LocationIndex=mapIdx;
            SortieSession.LocationName=catalog.locationNames!=null&&mapIdx>=0&&mapIdx<catalog.locationNames.Length?catalog.locationNames[mapIdx]:"CITY STREET";
            var unit=dashboard.ActiveUnit;
            if(unit!=null&&PlayerSelectionData.Supports(unit.id))PlayerSelectionData.Equip(unit.id);
            LaunchCount++;
            campaignFlow.DeployQuickSortie(mapIdx);
        }
        void SyncPinLabels()
        {
            if(pins==null||catalog==null||catalog.locationNames==null)return;
            for(int i=0;i<pins.Length&&i<catalog.locationNames.Length;i++)
                if(pins[i]&&pins[i].label)pins[i].label.text=catalog.locationNames[i];
        }
        void SpawnPreview()
        {
            if(previewModel){previewModel.SetActive(false);Destroy(previewModel);}
            var unit=dashboard.ActiveUnit;var prefab=unit!=null?unit.prefab:dashboard.lobby.gundamPrefab;
            if(!prefab)return;
            previewModel=Instantiate(prefab,modelMount.transform);previewModel.name="Battle Gundam Preview";var skin=previewModel.AddComponent<GundamSkinBinding>();skin.dashboard=dashboard;previewModel.transform.localPosition=Vector3.zero;previewModel.transform.localRotation=Quaternion.identity;
            var renderers=previewModel.GetComponentsInChildren<Renderer>();if(renderers.Length>0){var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);previewModel.transform.localScale*=9f/Mathf.Max(.1f,bounds.size.y);}
            if(unit!=null){unitLabel.text=unit.displayName+"\nLV. "+PlayerProgress.UnitLevel(unit.id);unitPortrait.sprite=unit.CardPortrait;unitPortrait.preserveAspect=true;unitPortrait.enabled=unit.CardPortrait;}
        }
        public void SelectMode(int index)
        {
            if(catalog==null||catalog.modes==null||catalog.modes.Length==0)return;
            index=Mathf.Clamp(index,0,catalog.modes.Length-1);
            SelectedMode=index;
            var mode=catalog.modes[index];
            bool isTraining = index == TrainingModeIndex;
            bool isChallenge = index == ChallengeModeIndex;
            modeLabel.text=mode.title;descriptionLabel.text=mode.description;codeLabel.text="TURN-BASED COMBAT  /  "+mode.code;
            energyLabel.text=isTraining
                ? "5/5 BURST  ·  FREE PRACTICE"
                : (isChallenge ? "6 MAPS EASY→BOSS  ·  1.5X REWARDS" : "5 PLAYABLE LEVELS  ·  100% REWARDS");
            var preparation=GameItems.Find(PlayerProgress.PreparedItem(dashboard.ActiveUnit.id));
            if(preparation!=null)energyLabel.text=GameItems.Summary(preparation)+(isTraining?" (FREE)":"");
            launchLabel.text=isTraining?"START TRAINING >":(isChallenge?"CHALLENGE >":"SELECT LEVEL >");
            for(int i=0;i<cards.Length;i++)
                if(cards[i]&&i<catalog.modes.Length)cards[i].Bind(catalog.modes[i],i==index);

            // Highlight Orbital Frontier pin on Map 6 / Challenge modes
            if(!syncingSelection)
            {
                if((index == OrbitalModeIndex || isChallenge) && catalog.locationNames.Length >= 6)
                {
                    syncingSelection=true;
                    SelectLocation(5);
                    syncingSelection=false;
                }
            }
            SetDifficulty(false);
        }
        public void SelectLocation(int index)
        {
            if(index<0||index>=catalog.locationNames.Length)return;
            SelectedLocation=index;
            locationLabel.text=catalog.locationNames[index];
            SyncPinLabels();
            for(int i=0;i<pins.Length;i++)
                if(pins[i])pins[i].SetSelected(i==index);
        }
        public void NormalDifficulty(){SetDifficulty(false);}
        public void AdvancedDifficulty(){SetDifficulty(true);}
        public void SetDifficulty(bool advanced)
        {
            Advanced=advanced;
            if(difficultyLabel)difficultyLabel.text=advanced?"ADVANCED":"STANDARD";
            if(levelLabel&&catalog&&catalog.modes!=null&&SelectedMode>=0&&SelectedMode<catalog.modes.Length)
                levelLabel.text=(catalog.modes[SelectedMode].recommendedLevel+(advanced?5:0)).ToString();
            StyleDifficulty(normalButton,!advanced);StyleDifficulty(hardButton,advanced);
        }
        void StyleDifficulty(Button b,bool selected)
        {
            if(!b)return;
            var hover=b.GetComponent<LobbyHover>();
            if(!hover||!hover.surface)return;
            hover.normal=selected?new Color(.03f,.36f,.48f):new Color(.025f,.075f,.105f);hover.surface.color=hover.normal;
        }
        public void RotateMap(float degrees){if(IsOpen){mapYaw=Mathf.Clamp(mapYaw+degrees,-28,28);mapPivot.localRotation=Quaternion.Euler(0,mapYaw,0);}}
        public void Launch()
        {
            if(!IsOpen||(campaignFlow&&campaignFlow.IsOpen)||OnlineSquadPanel.IsOpen)return;
            var unit=dashboard.ActiveUnit;
            if(unit==null||!PlayerSelectionData.Supports(unit.id))
            {
                Notify("Select a playable Gundam before deploying.");
                return;
            }
            bool isTraining = SelectedMode == TrainingModeIndex;
            bool isChallenge = SelectedMode == ChallengeModeIndex;
            int mapIdx = isTraining ? Mathf.Clamp(SelectedLocation, 0, MapsCount - 1) : 5;
            SortieSession.Mode = isTraining ? 3 : (isChallenge ? 2 : 0);
            SortieSession.Advanced = false;
            SortieSession.LocationIndex = mapIdx;
            SortieSession.LocationName = catalog.locationNames!=null&&mapIdx>=0&&mapIdx<catalog.locationNames.Length?catalog.locationNames[mapIdx]:"CITY STREET";
            PlayerSelectionData.Equip(unit.id);
            LaunchCount++;

            if(!campaignFlow)
            {
                Notify("Battle map launcher is unavailable.");
                return;
            }
            if(isTraining)
                campaignFlow.DeployQuickSortie(mapIdx);
            else if(isChallenge)
                campaignFlow.OpenChallengeMode();
            else
                campaignFlow.OpenMapLevels(mapIdx);
        }
        public void Notify(string message){toastLabel.text=message;toastUntil=Time.unscaledTime+3;}
        public void OpenStrikers(){if(!IsOpen)return;Close();resumeAfterStriker=true;dashboard.striker.Open();}
        public void Close()
        {
            if(!IsOpen)return;battleCanvas.SetActive(false);stage.SetActive(false);
            if(previewModel){previewModel.SetActive(false);Destroy(previewModel);previewModel=null;}
            previewCamera.transform.SetPositionAndRotation(savedCameraPosition,savedCameraRotation);previewCamera.fieldOfView=savedFov;
            dashboard.lobby.modelPivot.gameObject.SetActive(pivotWasActive);dashboard.lobby.enabled=lobbyWasEnabled;dashboard.striker.lobbyCanvas.SetActive(true);
        }
        void Fit(){screenW=Screen.width;screenH=Screen.height;battleCanvas.GetComponent<CanvasScaler>().matchWidthOrHeight=screenW/(float)Mathf.Max(1,screenH)>=16f/9f?1:0;}
        void Update()
        {
            if(LobbyServices.BlocksInput)return;
            if(campaignFlow&&campaignFlow.IsOpen)return;
            if(resumeAfterStriker&&!dashboard.striker.IsOpen){resumeAfterStriker=false;Open();return;}
            if(!IsOpen)return;if(screenW!=Screen.width||screenH!=Screen.height)Fit();
            toast.alpha=Mathf.MoveTowards(toast.alpha,Time.unscaledTime<toastUntil?1:0,Time.unscaledDeltaTime*7);
#if ENABLE_INPUT_SYSTEM
            if(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)Close();
#elif ENABLE_LEGACY_INPUT_MANAGER
            if(Input.GetKeyDown(KeyCode.Escape))Close();
#endif
        }
    }
}
