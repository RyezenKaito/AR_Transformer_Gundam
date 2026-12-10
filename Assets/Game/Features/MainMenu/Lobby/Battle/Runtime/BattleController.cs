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
        [HideInInspector, System.Obsolete("Legacy authoring only; runtime uses campaignFlow.OpenChallengeMode().")] public GundamGame.Challenge.ChallengeSelectionUI challengeFlow;
        public int SelectedMode {get;private set;}
        public int SelectedLocation {get;private set;}
        public bool Advanced {get;private set;}
        public bool IsOpen=>battleCanvas&&battleCanvas.activeSelf;
        public bool IsMapPinSelectionAllowed => SelectedMode == TrainingModeIndex || SelectedMode == OnlinePvpModeIndex || TutorialDirector.IsExpectingMapPinClick;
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
        const int OnlinePvpModeIndex = 3;
        bool syncingSelection;
        Button onlinePvpButton;
        LobbyShape onlinePvpShape;
        LobbyHover onlinePvpHover;
        BattleModeIcon onlinePvpIcon;
        TMP_Text onlinePvpLabel;
        TMP_Text onlinePvpSubLabel;
        BattleHologramEnhancer hologramEnhancer;
        Button battleCloseXButton;

        void Awake(){battleCanvas.SetActive(false);stage.SetActive(false);}
        void OnEnable(){VietnameseLocalizer.LanguageChanged+=OnLanguageChanged;}
        void OnDisable(){VietnameseLocalizer.LanguageChanged-=OnLanguageChanged;}
        void OnDestroy(){OnlineSquadPanel.SquadChanged-=RefreshOnlinePvpLabel;VietnameseLocalizer.LanguageChanged-=OnLanguageChanged;}
        void OnLanguageChanged(){if(IsOpen){SyncPinLabels();RefreshOnlinePvpLabel();SelectMode(SelectedMode);}}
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
            Fit();EnsureOnlinePvpButton();EnsureBattleCloseXButton();RefreshOnlinePvpLabel();SyncPinLabels();SelectMode(SelectedMode);SetDifficulty(Advanced);toast.alpha=0;toastUntil=0;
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

        static readonly string[] EnglishLocations =
        {
            "CITY STREET",
            "WAREHOUSE SECTOR 09",
            "DESERT OUTPOST",
            "SUNKEN HARBOR",
            "VOLCANIC CALDERA",
            "ORBITAL FRONTIER"
        };

        string GetLocalizedLocation(int index)
        {
            bool vi = VietnameseLocalizer.IsVietnamese;
            if (index >= 0 && index < VietnameseLocations.Length)
                return vi ? VietnameseLocations[index] : EnglishLocations[index];
            if (catalog != null && catalog.locationNames != null && index >= 0 && index < catalog.locationNames.Length)
                return VietnameseLocalizer.Translate(catalog.locationNames[index]);
            return vi ? "ĐẠI LỘ THÀNH PHỐ" : "CITY STREET";
        }

        void EnsureOnlinePvpButton()
        {
            if(onlinePvpButton||!battleCanvas)return;
            var font=AuthSession.FindVietnameseFont(launchLabel?launchLabel.font:(modeLabel?modeLabel.font:null));
            if(!font)return;
            Transform host=battleCanvas.transform.Find("Battle Screen");
            if(!host)host=battleCanvas.transform;

            // Match exact position, size, spacing, typography, bevel and icon of BattleModeCard 01-03
            float x=1468f, w=424f, y=543f, h=108f, cut=12f;
            int modeCount=catalog&&catalog.modes!=null?catalog.modes.Length:0;
            BattleModeCard refCard=null;
            if(cards!=null&&modeCount>0)
            {
                RectTransform lastRt=null, prevRt=null;
                for(int i=Mathf.Min(cards.Length,modeCount)-1;i>=0;i--)
                {
                    if(!cards[i]||!cards[i].gameObject.activeSelf)continue;
                    if(lastRt==null){lastRt=(RectTransform)cards[i].transform;refCard=cards[i];}
                    else if(prevRt==null){prevRt=(RectTransform)cards[i].transform;break;}
                }
                if(lastRt)
                {
                    x=lastRt.anchoredPosition.x;
                    w=lastRt.sizeDelta.x>100f?lastRt.sizeDelta.x:424f;
                    h=lastRt.sizeDelta.y>50f?lastRt.sizeDelta.y:108f;
                    float gap=12f;
                    if(prevRt)
                    {
                        float prevBottom=-prevRt.anchoredPosition.y+prevRt.sizeDelta.y;
                        float lastTop=-lastRt.anchoredPosition.y;
                        if(lastTop>prevBottom)gap=lastTop-prevBottom;
                    }
                    float bottomY=-lastRt.anchoredPosition.y+h;
                    y=Mathf.Min(bottomY+gap,742f-h);
                    if(refCard&&refCard.hover&&refCard.hover.surface is LobbyShape refShape)cut=refShape.cut;
                }
            }

            onlinePvpButton=ProgressionUi.Button("Online PvP Arena","",host,font,x,y,w,h,OnOnlinePvpCardClicked,false);
            onlinePvpButton.transform.SetAsLastSibling();
            var defaultLbl=onlinePvpButton.GetComponentInChildren<TMP_Text>();
            if(defaultLbl)defaultLbl.gameObject.SetActive(false);

            onlinePvpShape=onlinePvpButton.GetComponent<LobbyShape>();
            if(onlinePvpShape)
            {
                onlinePvpShape.geometry=LobbyShape.Geometry.Panel;
                onlinePvpShape.cut=cut;
                onlinePvpShape.raycastTarget=true;
            }
            onlinePvpHover=onlinePvpButton.GetComponent<LobbyHover>();
            if(onlinePvpHover)
            {
                onlinePvpHover.surface=onlinePvpShape;
                onlinePvpHover.hover=new Color(.071f,.243f,.314f,.98f);
                onlinePvpHover.pressed=new Color(.090f,.384f,.486f,1f);
            }

            float numSize=refCard&&refCard.numberLabel?refCard.numberLabel.fontSize:28f;
            float titleSize=refCard&&refCard.titleLabel?refCard.titleLabel.fontSize:28f;
            float subSize=refCard&&refCard.subtitleLabel?refCard.subtitleLabel.fontSize:18f;
            Color numCol=refCard&&refCard.numberLabel?refCard.numberLabel.color:new Color(.125f,.785f,.965f,1f);
            Color titleCol=refCard&&refCard.titleLabel?refCard.titleLabel.color:new Color(.906f,.941f,.957f,1f);
            Color subCol=refCard&&refCard.subtitleLabel?refCard.subtitleLabel.color:new Color(.510f,.620f,.675f,1f);

            var numLbl=ProgressionUi.Text("Number",(modeCount+1).ToString("00"),onlinePvpButton.transform,font,17f,21f,44f,44f,numSize,numCol);
            numLbl.enableAutoSizing=false;numLbl.fontStyle=FontStyles.Normal;numLbl.alignment=TextAlignmentOptions.TopLeft;

            onlinePvpLabel=ProgressionUi.Text("Title","ĐẤU TRƯỜNG ONLINE 1V1",onlinePvpButton.transform,font,75f,15f,w-148f,42f,titleSize,titleCol);
            onlinePvpLabel.enableAutoSizing=true;onlinePvpLabel.fontSizeMin=17f;onlinePvpLabel.fontSizeMax=titleSize;
            onlinePvpLabel.fontStyle=FontStyles.Normal;onlinePvpLabel.alignment=TextAlignmentOptions.MidlineLeft;
            onlinePvpLabel.textWrappingMode=TextWrappingModes.NoWrap;

            onlinePvpSubLabel=ProgressionUi.Text("Subtitle","PHÒNG TRỰC TUYẾN 2 NGƯỜI  ·  ĐẤU TAY ĐÔI",onlinePvpButton.transform,font,76f,h-42f,w-148f,28f,subSize,subCol);
            onlinePvpSubLabel.enableAutoSizing=true;onlinePvpSubLabel.fontSizeMin=13f;onlinePvpSubLabel.fontSizeMax=subSize;
            onlinePvpSubLabel.fontStyle=FontStyles.Normal;onlinePvpSubLabel.alignment=TextAlignmentOptions.MidlineLeft;
            onlinePvpSubLabel.textWrappingMode=TextWrappingModes.NoWrap;

            var iconRt=ProgressionUi.Rect("Mode icon",onlinePvpButton.transform,w-65f,(h-48f)*0.5f,48f,48f);
            onlinePvpIcon=iconRt.gameObject.AddComponent<BattleModeIcon>();
            onlinePvpIcon.kind=BattleModeIcon.Kind.Arena;
            onlinePvpIcon.raycastTarget=false;

            StyleOnlinePvpCard(SelectedMode==OnlinePvpModeIndex);

            OnlineSquadPanel.SquadChanged-=RefreshOnlinePvpLabel;
            OnlineSquadPanel.SquadChanged+=RefreshOnlinePvpLabel;
        }
        void EnsureBattleCloseXButton()
        {
            if(battleCloseXButton||!battleCanvas)return;
            var screen=battleCanvas.transform.Find("Battle Screen");
            if(!screen)return;
            var font=AuthSession.FindVietnameseFont(modeLabel?modeLabel.font:null);
            if(!font)return;

            var header=screen.Find("Battle Command Header");
            if(header)
            {
                var nav=header.GetComponent<LobbyNavigationBar>();
                if(nav&&nav.resourceButtons!=null)
                {
                    for(int i=0;i<nav.resourceButtons.Length;i++)
                    {
                        if(!nav.resourceButtons[i])continue;
                        var rt=(RectTransform)nav.resourceButtons[i].transform;
                        rt.anchoredPosition+=new Vector2(-62f,0f);
                    }
                }
            }

            battleCloseXButton=ProgressionUi.Button("Battle Close X","X",screen,font,1852f,20f,48f,48f,Close,false);
            battleCloseXButton.transform.SetAsLastSibling();
            var xShape=battleCloseXButton.GetComponent<LobbyShape>();
            if(xShape)
            {
                xShape.color=new Color(.24f,.06f,.09f,.96f);
                xShape.border=new Color(.95f,.42f,.44f,.95f);
                xShape.cut=8f;
                xShape.thickness=1.6f;
                xShape.SetVerticesDirty();
            }
            var xHover=battleCloseXButton.GetComponent<LobbyHover>();
            if(xHover)
            {
                xHover.normal=new Color(.24f,.06f,.09f,.96f);
                xHover.hover=new Color(.42f,.11f,.15f,1f);
                xHover.pressed=new Color(.56f,.14f,.18f,1f);
            }
            var xLbl=battleCloseXButton.GetComponentInChildren<TMP_Text>();
            if(xLbl)
            {
                xLbl.enableAutoSizing=false;
                xLbl.fontSize=22f;
                xLbl.fontStyle=FontStyles.Bold;
                xLbl.color=Color.white;
            }
        }
        void StyleOnlinePvpCard(bool selected)
        {
            if(!onlinePvpShape||!onlinePvpHover)return;
            onlinePvpHover.normal=selected?new Color(.03f,.24f,.33f,.98f):new Color(.025f,.075f,.105f,.94f);
            onlinePvpShape.color=onlinePvpHover.normal;
            onlinePvpShape.border=selected?new Color(.18f,.84f,1f,1f):new Color(.13f,.30f,.38f,.85f);
            onlinePvpShape.thickness=selected?1.8f:1f;
            onlinePvpShape.SetVerticesDirty();
            if(onlinePvpIcon)
            {
                onlinePvpIcon.color=selected?new Color(.125f,.785f,.965f):new Color(.27f,.47f,.56f);
                onlinePvpIcon.SetVerticesDirty();
            }
        }
        void OnOnlinePvpCardClicked()
        {
            if(!IsOpen||(campaignFlow&&campaignFlow.IsOpen))return;
            if(SelectedMode!=OnlinePvpModeIndex)
            {
                SelectMode(OnlinePvpModeIndex);
                return;
            }
            OpenOnlinePvp();
        }
        void RefreshOnlinePvpLabel()
        {
            if(!onlinePvpLabel)return;
            bool vi = VietnameseLocalizer.IsVietnamese;
            string code=OnlineSquadPanel.ActiveRoomCode;
            int count=OnlineSquadPanel.ActivePlayerCount;
            if(string.IsNullOrEmpty(code))
            {
                onlinePvpLabel.text = vi ? "ĐẤU TRƯỜNG ONLINE 1V1" : "ONLINE PVP ARENA";
                if(onlinePvpSubLabel)onlinePvpSubLabel.text = vi ? "PHÒNG TRỰC TUYẾN 2 NGƯỜI  ·  ĐẤU TAY ĐÔI" : "ONLINE ROOM 2P  ·  1V1 DUEL";
            }
            else
            {
                onlinePvpLabel.text = vi ? $"PHÒNG ONLINE  [{code}]" : $"ONLINE ROOM  [{code}]";
                if(onlinePvpSubLabel)onlinePvpSubLabel.text = vi ? $"ĐỘI {count} / 2 NGƯỜI  ·  NHẤN ĐỂ MỞ" : $"SQUAD {count} / 2 PLAYERS  ·  CLICK TO OPEN";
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
            int mapIdx=Mathf.Clamp(SelectedLocation,0,MapsCount-1);
            OnlineSquadPanel.For(dashboard).Open("PVP ARENA",$"PVP_MAP_{mapIdx+1}",LaunchOnlinePvp,2);
        }
        void LaunchOnlinePvp()
        {
            if(!campaignFlow)return;
            int fallbackIdx=Mathf.Clamp(SelectedLocation,0,MapsCount-1);
            int mapIdx=OnlineSquadPanel.ResolvePvpMapIndex(OnlineSquadPanel.LastLaunchedRoom!=null?OnlineSquadPanel.LastLaunchedRoom.stageId:"",fallbackIdx);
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
            if(unit!=null)
            {
                unitLabel.text=unit.displayName+(VietnameseLocalizer.IsVietnamese?"\nCẤP ":"\nLV.")+PlayerProgress.UnitLevel(unit.id);
                var fullSprite=GundamFullBodyPortrait.Get(unit)??unit.CardPortrait;
                unitPortrait.sprite=fullSprite;
                unitPortrait.preserveAspect=true;
                unitPortrait.enabled=fullSprite!=null;
                var cardRt=unitPortrait.transform.parent as RectTransform;
                if(cardRt)
                {
                    float cw=cardRt.sizeDelta.x>100f?cardRt.sizeDelta.x:320f;
                    float ch=cardRt.sizeDelta.y>60f?cardRt.sizeDelta.y:134f;
                    float pw=Mathf.Clamp(cw*0.44f,110f,160f);
                    float ph=Mathf.Max(80f,ch-12f);
                    var prt=unitPortrait.rectTransform;
                    prt.anchorMin=prt.anchorMax=prt.pivot=new Vector2(0f,1f);
                    prt.anchoredPosition=new Vector2(cw-pw-10f,-6f);
                    prt.sizeDelta=new Vector2(pw,ph);
                }
            }
        }
        public void SelectMode(int index)
        {
            if(catalog==null||catalog.modes==null||catalog.modes.Length==0)return;
            int maxIndex=Mathf.Max(catalog.modes.Length-1,OnlinePvpModeIndex);
            index=Mathf.Clamp(index,0,maxIndex);
            SelectedMode=index;
            bool vi = VietnameseLocalizer.IsVietnamese;
            bool isCampaign = index == OrbitalModeIndex;
            bool isTraining = index == TrainingModeIndex;
            bool isChallenge = index == ChallengeModeIndex;
            bool isOnline = index == OnlinePvpModeIndex;
            var mode = index < catalog.modes.Length ? catalog.modes[index] : catalog.modes[0];

            modeLabel.text = isCampaign ? (vi ? "CHIẾN DỊCH" : "CAMPAIGN")
                : (isTraining ? (vi ? "TẬP LUYỆN" : "TRAINING")
                : (isChallenge ? (vi ? "THỬ THÁCH" : "CHALLENGE")
                : (isOnline ? (vi ? "ĐẤU TRƯỜNG ONLINE 1V1" : "ONLINE PVP ARENA") : VietnameseLocalizer.Translate(mode.title))));
            modeLabel.enableAutoSizing = true;
            modeLabel.fontSizeMin = 19f;
            modeLabel.fontSizeMax = 34f;
            modeLabel.textWrappingMode = TextWrappingModes.NoWrap;
            modeLabel.overflowMode = TextOverflowModes.Ellipsis;

            descriptionLabel.text = isCampaign
                ? (vi ? "Vượt qua 6 khu vực chiến trường (30 màn chơi) theo cốt truyện để nhận 100% Credits & Lõi F-Core. Nhấn CHỌN MÀN > để mở bản đồ vượt ải."
                      : "Progress through 6 story sectors (30 stages) for 100% Credits & F-Cores. Press SELECT STAGE > to open the Campaign map.")
                : (isTraining
                    ? (vi ? "Chế độ Tập luyện mở khóa toàn bộ 6 điểm bản đồ trên Hologram 3D! Nhấn chọn bất kỳ bản đồ nào (01–06) để luyện combo với 5/5 Burst & sát thương địch -35%."
                          : "Training unlocks all 6 maps on the 3D Hologram! Click any map pin (01–06) to practice freely with 5/5 Burst & -35% enemy damage.")
                    : (isChallenge
                        ? (vi ? "Chuỗi 6 bản đồ tăng độ khó Dễ -> Cực Khó với AI đối thủ thông minh, kết thúc tại Vành Đai Quỹ Đạo đấu Trùm Cuối có Lãnh Địa Vũ Điệu khi còn 50% HP!"
                              : "6-map gauntlet scaling Easy -> Extreme with smart AI enemies, ending at Orbital Frontier against the Final Boss and its Rhythm Domain at 50% HP!")
                        : (vi ? "Đấu trường Online PvP 1v1 mở sáng toàn bộ 6 bản đồ trên Hologram 3D! Nhấn chọn bản đồ (01–06) rồi mở phòng qua mã mời 4 ký tự để đấu tay đôi với bạn bè."
                              : "Online 1v1 PvP unlocks all 6 maps on the 3D Hologram! Pick any map (01–06) and open a room with a 4-char invite code to duel.")));

            codeLabel.text = (vi ? "CHIẾN ĐẤU THEO LƯỢT  /  " : "TURN-BASED COMBAT  /  ") +
                (isCampaign ? (vi ? "6 BẢN ĐỒ · 30 MÀN" : "6 SECTORS · 30 STAGES")
                : (isTraining ? (vi ? "CHỌN TỰ DO 6 BẢN ĐỒ" : "FREE MAP SELECT (01-06)")
                : (isChallenge ? (vi ? "6 BẢN ĐỒ · BOSS CUỐI" : "6 MAPS · FINAL BOSS")
                : (vi ? "PVP 1V1 · CHỌN TỰ DO 6 BẢN ĐỒ" : "ONLINE 1V1 PVP · FREE MAP (01-06)"))));
            codeLabel.enableAutoSizing = true;
            codeLabel.fontSizeMin = 11f;
            codeLabel.fontSizeMax = 15.5f;
            codeLabel.textWrappingMode = TextWrappingModes.NoWrap;
            codeLabel.overflowMode = TextOverflowModes.Ellipsis;

            energyLabel.text = isTraining
                ? (vi ? "5/5 BURST  ·  NHẤN CHỌN BẢN ĐỒ TRÊN HOLOGRAM" : "5/5 BURST  ·  CLICK ANY MAP ON HOLOGRAM")
                : (isChallenge
                    ? (vi ? "6 MAP DỄ -> BOSS  ·  THƯỞNG 1.5X" : "6 MAPS EASY -> BOSS  ·  1.5X REWARDS")
                    : (isOnline
                        ? (vi ? "CHỌN BẢN ĐỒ TRÊN HOLOGRAM  ·  2 NGƯỜI" : "CLICK ANY MAP ON HOLOGRAM  ·  2P ONLINE")
                        : (vi ? "6 BẢN ĐỒ CỐT TRUYỆN  ·  100% THƯỞNG" : "6 STORY MAPS  ·  100% REWARDS")));
            energyLabel.enableAutoSizing = true;
            energyLabel.fontSizeMin = 11.5f;
            energyLabel.fontSizeMax = 16f;
            energyLabel.textWrappingMode = TextWrappingModes.NoWrap;
            energyLabel.overflowMode = TextOverflowModes.Ellipsis;

            var preparation=GameItems.Find(PlayerProgress.PreparedItem(dashboard.ActiveUnit.id));
            if(preparation!=null)energyLabel.text=GameItems.Summary(preparation)+(isTraining?(vi?" (MIỄN PHÍ)":" (FREE)"):"");

            launchLabel.text = isTraining
                ? (vi ? "BẮT ĐẦU TẬP LUYỆN >" : "START TRAINING >")
                : (isChallenge
                    ? (vi ? "THỬ THÁCH >" : "CHALLENGE >")
                    : (isOnline
                        ? (vi ? "MỞ PHÒNG ONLINE >" : "OPEN ONLINE ROOM >")
                        : (vi ? "CHỌN MÀN >" : "SELECT STAGE >")));

            for(int i=0;i<cards.Length;i++)
                if(cards[i]&&i<catalog.modes.Length){cards[i].index=i;cards[i].Bind(catalog.modes[i],i==index);}
            StyleOnlinePvpCard(isOnline);

            RefreshHologramPinAccess();
            SetDifficulty(false);
            if(IsOpen&&!syncingSelection)ModeUserSelected?.Invoke(this,index);
        }

        public void RefreshHologramPinAccess()
        {
            bool canSelect = IsMapPinSelectionAllowed;
            bool vi = VietnameseLocalizer.IsVietnamese;
            SyncPinLabels();
            if(pins!=null)
            {
                for(int i=0;i<pins.Length;i++)
                    if(pins[i])pins[i].SetMapSelectable(canSelect, canSelect && i==SelectedLocation);
            }
            if(locationLabel)
            {
                if(canSelect)
                    locationLabel.text = GetLocalizedLocation(SelectedLocation);
                else if(SelectedMode == ChallengeModeIndex)
                    locationLabel.text = vi ? "THỬ THÁCH 6 BẢN ĐỒ · BOSS CUỐI" : "6-MAP CHALLENGE · FINAL BOSS";
                else if(SelectedMode == OnlinePvpModeIndex)
                    locationLabel.text = vi ? "PHÒNG TRỰC TUYẾN 2 NGƯỜI · ĐẤU TAY ĐÔI" : "ONLINE ROOM 2P · 1V1 DUEL";
                else
                    locationLabel.text = vi ? "VƯỢT ẢI CHIẾN DỊCH (MAP 01-06)" : "CAMPAIGN STAGES (MAP 01-06)";
                locationLabel.enableAutoSizing = true;
                locationLabel.fontSizeMin = 15f;
                locationLabel.fontSizeMax = 24f;
                locationLabel.textWrappingMode = TextWrappingModes.Normal;
            }
            if(hologramEnhancer)
                hologramEnhancer.SetSelectedLocation(canSelect ? SelectedLocation : (SelectedMode == ChallengeModeIndex ? 5 : 0));
        }

        public void SelectLocation(int index)
        {
            if(index<0||index>=catalog.locationNames.Length)return;
            if(!syncingSelection && !IsMapPinSelectionAllowed)
            {
                Notify(VietnameseLocalizer.IsVietnamese
                    ? "Chỉ chọn bản đồ tự do trên Hologram khi ở chế độ TẬP LUYỆN hoặc ĐẤU TRƯỜNG ONLINE 1V1!"
                    : "Free map selection on the Hologram is only available in TRAINING or ONLINE 1V1 PVP mode!");
                return;
            }
            SelectedLocation=index;
            RefreshHologramPinAccess();
            if(IsOpen&&!syncingSelection)LocationUserSelected?.Invoke(this,index);
        }
        public void NormalDifficulty(){SetDifficulty(false);}
        public void AdvancedDifficulty(){SetDifficulty(true);}
        public void SetDifficulty(bool advanced)
        {
            Advanced=advanced;
            bool vi = VietnameseLocalizer.IsVietnamese;
            if(difficultyLabel)difficultyLabel.text=advanced?(vi?"NÂNG CAO":"ADVANCED"):(vi?"TIÊU CHUẨN":"STANDARD");
            if(levelLabel&&catalog&&catalog.modes!=null)
            {
                if(SelectedMode>=0&&SelectedMode<catalog.modes.Length)
                    levelLabel.text=(catalog.modes[SelectedMode].recommendedLevel+(advanced?5:0)).ToString();
                else if(SelectedMode==OnlinePvpModeIndex)
                    levelLabel.text=(1+(advanced?5:0)).ToString();
            }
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
                Notify(VietnameseLocalizer.IsVietnamese
                    ? "Hãy chọn một Gundam chiến đấu trước khi xuất kích."
                    : "Select a playable Gundam before deploying.");
                return;
            }
            if(SelectedMode == OnlinePvpModeIndex)
            {
                OpenOnlinePvp();
                return;
            }
            bool isTraining = SelectedMode == TrainingModeIndex;
            bool isChallenge = SelectedMode == ChallengeModeIndex;
            int mapIdx = isTraining ? Mathf.Clamp(SelectedLocation, 0, MapsCount - 1) : (isChallenge ? 5 : 0);
            SortieSession.Mode = isTraining ? 3 : (isChallenge ? 2 : 0);
            SortieSession.Advanced = false;
            SortieSession.IsTutorialTrial = false;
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
                campaignFlow.OpenChapters();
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
            if(OnlineSquadPanel.BlocksInput)return;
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
