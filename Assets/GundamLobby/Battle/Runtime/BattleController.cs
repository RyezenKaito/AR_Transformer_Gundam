using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;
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
        public Button OnlinePvpButton => onlinePvpButton;
        public static event System.Action<BattleController> BattleOpened;
        public static event System.Action BattleClosed;
        public static event System.Action<BattleController,int> ModeUserSelected;
        public static event System.Action<BattleController,int> LocationUserSelected;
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
        TMP_Text onlinePvpSubLabel;
        BattleHologramEnhancer hologramEnhancer;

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
            previewCamera.transform.position=new Vector3(.45f,8.15f,-19.8f);previewCamera.transform.LookAt(new Vector3(.45f,3.25f,-.55f));previewCamera.fieldOfView=44f;
            ApplySharpCameraRendering();
            EnsureHologramEnhancer();
            ExpandPinLabelBounds();
            SyncModeCardIndices();
            Fit();EnsureOnlinePvpButton();RefreshOnlinePvpLabel();SyncPinLabels();SelectMode(SelectedMode);SelectLocation(SelectedLocation);SetDifficulty(Advanced);toast.alpha=0;toastUntil=0;
            BattleOpened?.Invoke(this);
        }
        void ApplySharpCameraRendering()
        {
            if(!previewCamera)return;
            var urp=previewCamera.GetComponent<UniversalAdditionalCameraData>();
            if(!urp)return;
            urp.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            urp.antialiasingQuality=AntialiasingQuality.High;
            urp.renderPostProcessing=true;
        }
        void EnsureHologramEnhancer()
        {
            if(!stage||!mapPivot)return;
            if(!hologramEnhancer)
            {
                hologramEnhancer=stage.GetComponent<BattleHologramEnhancer>();
                if(!hologramEnhancer)hologramEnhancer=stage.AddComponent<BattleHologramEnhancer>();
            }
            hologramEnhancer.EnsureBuilt(this);
        }
        void ExpandPinLabelBounds()
        {
            if(!battleCanvas)return;
            var screen=battleCanvas.transform.Find("Battle Screen");
            var pinArea=screen?screen.Find("Projected Location Labels") as RectTransform:null;
            if(!pinArea)return;
            pinArea.anchoredPosition=new Vector2(366f,-98f);
            pinArea.sizeDelta=new Vector2(1056f,920f);
            var mask=pinArea.GetComponent<RectMask2D>();
            if(mask)mask.enabled=false;
        }
        void SyncModeCardIndices()
        {
            int count=catalog&&catalog.modes!=null?catalog.modes.Length:0;
            if(cards!=null)
            {
                for(int i=0;i<cards.Length;i++)
                {
                    if(!cards[i])continue;
                    cards[i].index=i;
                    cards[i].gameObject.SetActive(i<count);
                }
            }
            if(battleCanvas)
            {
                var screen=battleCanvas.transform.Find("Battle Screen");
                var countTxt=screen?screen.Find("Mode count")?.GetComponent<TMP_Text>():null;
                if(countTxt)countTxt.text=(count+1).ToString("00");
            }
        }
        static readonly string[] VietnameseLocations =
        {
            "ĐẠI LỘ THÀNH PHỐ",
            "NHÀ KHO KHU 09",
            "TIỀN ĐỒN SA MẠC",
            "CẢNG CHÌM ĐÁY BIỂN",
            "MIỆNG NÚI LỬA",
            "VÀNH ĐAI QUỸ ĐẠO"
        };

        string GetLocalizedLocation(int index)
        {
            if (index >= 0 && index < VietnameseLocations.Length) return VietnameseLocations[index];
            if (catalog != null && catalog.locationNames != null && index >= 0 && index < catalog.locationNames.Length)
                return VietnameseLocalizer.Translate(catalog.locationNames[index]);
            return "ĐẠI LỘ THÀNH PHỐ";
        }

        void EnsureOnlinePvpButton()
        {
            if(onlinePvpButton||!battleCanvas)return;
            var font=AuthSession.FindVietnameseFont(launchLabel?launchLabel.font:(modeLabel?modeLabel.font:null));
            if(!font)return;
            Transform host=battleCanvas.transform.Find("Battle Screen");
            if(!host)host=battleCanvas.transform;

            // Place cleanly right below the last active Battle Mode card in the right-hand BATTLE MODES column
            float x=1468f, w=424f, y=492f, h=74f;
            int modeCount=catalog&&catalog.modes!=null?catalog.modes.Length:0;
            if(cards!=null&&modeCount>0)
            {
                RectTransform lastRt=null;
                for(int i=Mathf.Min(cards.Length,modeCount)-1;i>=0;i--)
                {
                    if(cards[i]&&cards[i].gameObject.activeSelf){lastRt=(RectTransform)cards[i].transform;break;}
                }
                if(lastRt)
                {
                    x=lastRt.anchoredPosition.x;
                    w=lastRt.sizeDelta.x>100f?lastRt.sizeDelta.x:424f;
                    float bottomY=-lastRt.anchoredPosition.y+lastRt.sizeDelta.y;
                    y=Mathf.Min(bottomY+18f,742f);
                    h=Mathf.Clamp(lastRt.sizeDelta.y,68f,86f);
                }
            }

            onlinePvpButton=ProgressionUi.Button("Online PvP Arena","",host,font,x,y,w,h,OpenOnlinePvp,false);
            onlinePvpButton.transform.SetAsLastSibling();
            var defaultLbl=onlinePvpButton.GetComponentInChildren<TMP_Text>();
            if(defaultLbl)defaultLbl.gameObject.SetActive(false);

            var shape=onlinePvpButton.GetComponent<LobbyShape>();
            if(shape){shape.geometry=LobbyShape.Geometry.Panel;shape.cut=12f;shape.color=new Color(.03f,.15f,.23f,.96f);shape.border=new Color(.18f,.84f,1f,1f);shape.thickness=1.6f;shape.raycastTarget=true;shape.SetVerticesDirty();}
            var hover=onlinePvpButton.GetComponent<LobbyHover>();
            if(hover){hover.normal=new Color(.03f,.15f,.23f,.96f);hover.hover=new Color(.05f,.27f,.38f,.99f);hover.pressed=new Color(.08f,.36f,.49f,1f);}

            var numLbl=ProgressionUi.Text("Number",(modeCount+1).ToString("00"),onlinePvpButton.transform,font,16f,0f,48f,h,24f,new Color(.18f,.84f,1f,1f));
            numLbl.enableAutoSizing=false;numLbl.fontStyle=FontStyles.Bold;numLbl.alignment=TextAlignmentOptions.MidlineLeft;

            onlinePvpLabel=ProgressionUi.Text("Title","ĐẤU TRƯỜNG ONLINE 4P",onlinePvpButton.transform,font,72f,10f,w-90f,32f,22f,Color.white);
            onlinePvpLabel.enableAutoSizing=false;onlinePvpLabel.fontStyle=FontStyles.Bold;onlinePvpLabel.alignment=TextAlignmentOptions.MidlineLeft;

            onlinePvpSubLabel=ProgressionUi.Text("Subtitle","PHÒNG CLOUD 4P  ·  PHỐI HỢP & PVP",onlinePvpButton.transform,font,72f,h-32f,w-90f,22f,14.5f,new Color(.58f,.84f,.94f,1f));
            onlinePvpSubLabel.enableAutoSizing=false;onlinePvpSubLabel.alignment=TextAlignmentOptions.MidlineLeft;

            OnlineSquadPanel.SquadChanged-=RefreshOnlinePvpLabel;
            OnlineSquadPanel.SquadChanged+=RefreshOnlinePvpLabel;
        }
        void RefreshOnlinePvpLabel()
        {
            if(!onlinePvpLabel)return;
            string code=OnlineSquadPanel.ActiveRoomCode;
            int count=OnlineSquadPanel.ActivePlayerCount;
            if(string.IsNullOrEmpty(code))
            {
                onlinePvpLabel.text="ĐẤU TRƯỜNG ONLINE 4P";
                if(onlinePvpSubLabel)onlinePvpSubLabel.text="PHÒNG CLOUD 4P  ·  PHỐI HỢP & PVP";
            }
            else
            {
                onlinePvpLabel.text=$"PHÒNG ONLINE  [{code}]";
                if(onlinePvpSubLabel)onlinePvpSubLabel.text=$"ĐỘI {count} / 4 NGƯỜI  ·  NHẤN ĐỂ MỞ";
            }
        }
        public void OpenOnlinePvp()
        {
            if(!IsOpen||(campaignFlow&&campaignFlow.IsOpen))return;
            var unit=dashboard.ActiveUnit;
            if(unit==null||!PlayerSelectionData.Supports(unit.id))
            {
                Notify("Hãy chọn một Gundam chiến đấu trước khi mở Đấu Trường Online.");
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
            SortieSession.LocationName=GetLocalizedLocation(mapIdx);
            var unit=dashboard.ActiveUnit;
            if(unit!=null&&PlayerSelectionData.Supports(unit.id))PlayerSelectionData.Equip(unit.id);
            LaunchCount++;
            campaignFlow.DeployQuickSortie(mapIdx);
        }
        void SyncPinLabels()
        {
            if(pins==null)return;
            var viFont = AuthSession.FindVietnameseFont();
            for(int i=0;i<pins.Length;i++)
            {
                if(!pins[i]||!pins[i].label)continue;
                if(viFont && pins[i].label.font != viFont) pins[i].label.font = viFont;
                pins[i].label.text=$"{i+1:00}  {GetLocalizedLocation(i)}";
            }
        }
        void SpawnPreview()
        {
            if(previewModel){previewModel.SetActive(false);Destroy(previewModel);}
            var unit=dashboard.ActiveUnit;var prefab=unit!=null?unit.prefab:dashboard.lobby.gundamPrefab;
            if(!prefab)return;
            previewModel=Instantiate(prefab,modelMount.transform);previewModel.name="Battle Gundam Preview";var skin=previewModel.AddComponent<GundamSkinBinding>();skin.dashboard=dashboard;previewModel.transform.localPosition=Vector3.zero;previewModel.transform.localRotation=Quaternion.identity;
            var renderers=previewModel.GetComponentsInChildren<Renderer>();if(renderers.Length>0){var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);previewModel.transform.localScale*=9f/Mathf.Max(.1f,bounds.size.y);}
            if(unit!=null){unitLabel.text=unit.displayName+"\nCẤP "+PlayerProgress.UnitLevel(unit.id);unitPortrait.sprite=unit.CardPortrait;unitPortrait.preserveAspect=true;unitPortrait.enabled=unit.CardPortrait;}
        }
        public void SelectMode(int index)
        {
            if(catalog==null||catalog.modes==null||catalog.modes.Length==0)return;
            index=Mathf.Clamp(index,0,catalog.modes.Length-1);
            SelectedMode=index;
            var mode=catalog.modes[index];
            bool isTraining = index == TrainingModeIndex;
            bool isChallenge = index == ChallengeModeIndex;
            modeLabel.text=VietnameseLocalizer.Translate(mode.title);
            descriptionLabel.text=VietnameseLocalizer.Translate(mode.description);
            codeLabel.text="CHIẾN ĐẤU THEO LƯỢT  /  "+VietnameseLocalizer.Translate(mode.code);
            energyLabel.text=isTraining
                ? "5/5 BURST  ·  TẬP LUYỆN MIỄN PHÍ"
                : (isChallenge ? "6 MAP DỄ→BOSS  ·  THƯỞNG 1.5X" : "5 MÀN CHƠI  ·  100% THƯỞNG");
            var preparation=GameItems.Find(PlayerProgress.PreparedItem(dashboard.ActiveUnit.id));
            if(preparation!=null)energyLabel.text=GameItems.Summary(preparation)+(isTraining?" (MIỄN PHÍ)":"");
            launchLabel.text=isTraining?"BẮT ĐẦU TẬP LUYỆN >":(isChallenge?"THỬ THÁCH >":"CHỌN MÀN >");
            for(int i=0;i<cards.Length;i++)
                if(cards[i]&&i<catalog.modes.Length){cards[i].index=i;cards[i].Bind(catalog.modes[i],i==index);}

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
            if(IsOpen&&!syncingSelection)ModeUserSelected?.Invoke(this,index);
        }
        public void SelectLocation(int index)
        {
            if(index<0||index>=catalog.locationNames.Length)return;
            SelectedLocation=index;
            locationLabel.text=GetLocalizedLocation(index);
            SyncPinLabels();
            for(int i=0;i<pins.Length;i++)
                if(pins[i])pins[i].SetSelected(i==index);
            if(hologramEnhancer)hologramEnhancer.SetSelectedLocation(index);
            if(IsOpen&&!syncingSelection)LocationUserSelected?.Invoke(this,index);
        }
        public void NormalDifficulty(){SetDifficulty(false);}
        public void AdvancedDifficulty(){SetDifficulty(true);}
        public void SetDifficulty(bool advanced)
        {
            Advanced=advanced;
            if(difficultyLabel)difficultyLabel.text=advanced?"NÂNG CAO":"TIÊU CHUẨN";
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
                Notify("Hãy chọn một Gundam chiến đấu trước khi xuất kích.");
                return;
            }
            bool isTraining = SelectedMode == TrainingModeIndex;
            bool isChallenge = SelectedMode == ChallengeModeIndex;
            int mapIdx = isTraining ? Mathf.Clamp(SelectedLocation, 0, MapsCount - 1) : 5;
            SortieSession.Mode = isTraining ? 3 : (isChallenge ? 2 : 0);
            SortieSession.Advanced = false;
            SortieSession.LocationIndex = mapIdx;
            SortieSession.LocationName = GetLocalizedLocation(mapIdx);
            PlayerSelectionData.Equip(unit.id);
            LaunchCount++;

            if(!campaignFlow)
            {
                Notify("Hệ thống mở bản đồ chiến đấu chưa sẵn sàng.");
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
            BattleClosed?.Invoke();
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
