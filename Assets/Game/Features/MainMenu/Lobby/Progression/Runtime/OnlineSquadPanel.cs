using System;
using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace GundamLobby
{
    [DefaultExecutionOrder(495)]
    public sealed class OnlineSquadPanel : MonoBehaviour
    {
        public HomeLobbyDashboard dashboard;

        static OnlineSquadPanel instance;
        static int closedFrame = -1;
        static string pendingReopenCode = "";
        static string pendingReopenMode = "";
        static string pendingReopenStageId = "";

        public static bool HasPendingReopen => !string.IsNullOrEmpty(pendingReopenCode);

        public static void ScheduleReopenRoomOnLobbyLoad(string code, string mode, string stageId)
        {
            pendingReopenCode = (code ?? "").Trim().ToUpperInvariant();
            pendingReopenMode = string.IsNullOrEmpty(mode) ? "CHALLENGE" : mode.Trim().ToUpperInvariant();
            pendingReopenStageId = string.IsNullOrEmpty(stageId) ? "CH-6" : stageId.Trim();
        }

        public void TryReopenScheduledRoom()
        {
            if (string.IsNullOrEmpty(pendingReopenCode)) return;
            StartCoroutine(ReopenScheduledRoomRoutine());
        }

        public static bool IsOpen => instance && instance.root && instance.root.activeSelf;
        public static bool BlocksInput => IsOpen || closedFrame == Time.frameCount;
        public static string ActiveRoomCode => instance ? instance.activeRoomCode : "";
        public static RoomDto LastLaunchedRoom { get; private set; }
        public static int ResolveNativeStageIndex(string id)
        {
            string clean=(id??"").Trim();
            if(clean.StartsWith("CH-",StringComparison.OrdinalIgnoreCase)&&int.TryParse(clean.Substring(3),out int n))clean="CH-"+n;
            return Array.FindIndex(GundamGame.Story.StoryCampaignCatalog.Stages,p=>string.Equals(p.stageId,clean,StringComparison.OrdinalIgnoreCase));
        }
        public static int ResolvePvpMapIndex(string stageId, int fallback = 0)
        {
            string s = (stageId ?? "").Trim().ToUpperInvariant();
            int maxMaps = GundamGame.Story.StoryCampaignCatalog.MapsCount;
            if (s.StartsWith("PVP_MAP_", StringComparison.Ordinal) && int.TryParse(s.Substring(8), out int mapNum))
                return Mathf.Clamp(mapNum - 1, 0, maxMaps - 1);
            if (int.TryParse(s, out int oneBased))
                return Mathf.Clamp(oneBased - 1, 0, maxMaps - 1);
            return Mathf.Clamp(fallback, 0, maxMaps - 1);
        }
        public static string PvpMapDisplayName(string stageId)
        {
            int idx = ResolvePvpMapIndex(stageId, 0);
            int stageIdx = idx * GundamGame.Story.StoryCampaignCatalog.LevelsPerMap;
            var stages = GundamGame.Story.StoryCampaignCatalog.Stages;
            return stages != null && stageIdx >= 0 && stageIdx < stages.Length
                ? stages[stageIdx].locationName
                : "ĐẠI LỘ THÀNH PHỐ";
        }
        public static bool LastLaunchedRoomIsActive()=>!string.IsNullOrEmpty(SortieSession.OnlineRoomCode);
        public static bool IsAllAdminCoopDemoRoom()
        {
            if (SortieSession.IsPvP) return false;
            if (OnlineBattleSync.IsAllAdminCoopDemo) return true;
            if (LastLaunchedRoom != null && LastLaunchedRoom.allAdminDemo) return true;
            if (LastLaunchedRoom != null && LastLaunchedRoom.members != null && LastLaunchedRoom.members.Length > 0)
            {
                foreach (var m in LastLaunchedRoom.members)
                    if (m == null || !m.isAdmin) return false;
                return true;
            }
            return false;
        }
        // "CH-01", "ch-1" and "CH-1" name the same Challenge tier.
        public static string NormalizeStageId(string id)
        {
            string clean=(id??"").Trim().ToUpperInvariant();
            if(clean.StartsWith("CH-",StringComparison.Ordinal)&&int.TryParse(clean.Substring(3),out int n))clean="CH-"+n;
            return clean;
        }
        public static bool SameStage(string a,string b)=>NormalizeStageId(a)==NormalizeStageId(b);
        static bool IsStageBound(string mode)=>!IsPvpMode(mode);
        static bool IsCrossServerMode(string mode)=>string.Equals((mode??"").Trim(),"CHALLENGE",StringComparison.OrdinalIgnoreCase);
        static string MyServerCode()=>string.IsNullOrEmpty(AuthSession.ActiveServerCode)?AuthSession.SelectedServerCode:AuthSession.ActiveServerCode;
        // 1v1 PvP is strictly two players, whatever an older server reports as maxPlayers.
        public const int PvpMaxPlayers = 2;
        static bool IsPvpMode(string mode)=>!string.IsNullOrEmpty(mode)&&mode.IndexOf("PVP",StringComparison.OrdinalIgnoreCase)>=0;
        static int RoomCap(RoomDto room)=>room==null?4:IsPvpMode(room.mode)?PvpMaxPlayers:(room.maxPlayers>0?Mathf.Min(room.maxPlayers,4):4);
        // The room's map is authoritative: every member fights this stage.
        public static string ActiveRoomStageId => instance && instance.currentRoom != null && !string.IsNullOrEmpty(instance.activeRoomCode) && IsStageBound(instance.currentRoom.mode) ? instance.currentRoom.stageId : "";
        public static bool ActiveRoomIsHost => instance && instance.currentRoom != null && instance.currentRoom.hostPlayerId == CloudSyncClient.PlayerId;
        public static int ActivePlayerCount => instance && instance.currentRoom != null && instance.currentRoom.members != null
            ? Mathf.Max(1, instance.currentRoom.members.Length)
            : 1;
        public static event Action SquadChanged;

        [Serializable]
        public class RoomMemberDto
        {
            public string playerId;
            public string commanderName;
            public string unitId;
            public int level;
            public int power;
            public string serverCode;
            public bool ready;
            public bool isHost;
            public bool isAdmin;
        }

        [Serializable]
        public class RoomDto
        {
            public string code;
            public string mode;
            public string stageId;
            public string serverCode;
            public bool crossServer;
            public bool allAdminDemo;
            public string hostPlayerId;
            public string status;
            public int maxPlayers;
            public int playerCount;
            public RoomMemberDto[] members;
        }

        [Serializable] class RoomEnvelope { public RoomDto room; public string closedCode; public string detail,errorCode; }
        [Serializable] class RoomListEnvelope { public RoomDto[] rooms; public int maxPlayers; }

        GameObject root;
        TMP_FontAsset font;
        TMP_Text headingLabel, headerSub, cloudBadge, noticeLabel, squadCountLabel;
        TMP_Text inviteCodeValue, roomMetaLabel, hostDescLabel, createBtnLabel, roomTipLabel;
        GameObject noRoomGroup, inRoomGroup;
        TMP_InputField joinCodeInput;
        Button createBtn, joinBtn, refreshBtn, copyCodeBtn, readyBtn, leaveBtn, deployBtn;
        TMP_Text readyBtnLabel, deployBtnLabel;

        readonly LobbyShape[] slotShapes = new LobbyShape[4];
        readonly TMP_Text[] slotBadges = new TMP_Text[4];
        readonly TMP_Text[] slotNames = new TMP_Text[4];
        readonly TMP_Text[] slotUnits = new TMP_Text[4];
        readonly TMP_Text[] slotStates = new TMP_Text[4];

        readonly Button[] publicRoomBtns = new Button[3];
        readonly TMP_Text[] publicRoomLabels = new TMP_Text[3];
        readonly string[] publicRoomCodes = new string[3];

        RoomDto currentRoom;
        string activeRoomCode = "";
        string currentMode = "CHALLENGE";
        string currentStageId = "CH-01";
        int currentMaxPlayers = 4;
        Action launchCallback;
        bool busy;
        bool guestLaunchTriggered;
        float noticeUntil, nextRoomPollAt, nextPublicPollAt;

        static readonly Color Cyan = new Color(.125f, .785f, .965f, 1f);
        static readonly Color BrightCyan = new Color(.44f, .90f, 1f, 1f);
        static readonly Color Muted = new Color(.51f, .67f, .76f, 1f);
        static readonly Color Green = new Color(.35f, .95f, .66f, 1f);
        static readonly Color Amber = new Color(1f, .78f, .38f, 1f);

        public static OnlineSquadPanel For(HomeLobbyDashboard d)
        {
            if (!instance)
            {
                instance = FindFirstObjectByType<OnlineSquadPanel>(FindObjectsInactive.Include);
                if (!instance)
                {
                    var host = d ? d.gameObject : new GameObject("Online Squad Manager");
                    instance = host.AddComponent<OnlineSquadPanel>();
                }
            }
            if (instance && d) instance.dashboard = d;
            return instance;
        }

        void Awake()
        {
            instance = this;
            if (!dashboard) dashboard = FindFirstObjectByType<HomeLobbyDashboard>(FindObjectsInactive.Include);
        }

        void OnEnable()
        {
            CloudSyncClient.RoomEventReceived += OnRoomWsEvent;
            CloudSyncClient.StateChanged += RefreshStatusOnly;
        }

        void OnDisable()
        {
            CloudSyncClient.RoomEventReceived -= OnRoomWsEvent;
            CloudSyncClient.StateChanged -= RefreshStatusOnly;
        }

        public void Open(string modeName, string stageId, Action onLaunchMatch, int maxPlayers = 4)
        {
            if (!dashboard) dashboard = FindFirstObjectByType<HomeLobbyDashboard>(FindObjectsInactive.Include);
            string nextMode = string.IsNullOrEmpty(modeName) ? "CHALLENGE" : modeName.Trim().ToUpperInvariant();
            if (nextMode == "THỬ THÁCH") nextMode = "CHALLENGE";
            else if (nextMode == "CHIẾN DỊCH") nextMode = "CAMPAIGN";
            else if (nextMode == "ĐẤU TRƯỜNG PVP" || nextMode == "PVP") nextMode = "PVP ARENA";
            string nextStage = string.IsNullOrEmpty(stageId) ? "CH-01" : stageId;
            bool modeChanged = currentRoom != null && !string.Equals(currentRoom.mode, nextMode, StringComparison.OrdinalIgnoreCase);
            // A co-op room is locked to the map it was opened on. Selecting another
            // map and opening the squad panel again leaves the old room instead of
            // keeping members whose clients would load different bosses.
            bool stageChanged = !modeChanged && currentRoom != null && !SameStage(currentRoom.stageId, nextStage) &&
                (IsStageBound(nextMode) || currentRoom.hostPlayerId == CloudSyncClient.PlayerId);
            string leftNotice = stageChanged
                ? (IsPvpMode(nextMode)
                    ? $"ĐÃ RỜI PHÒNG PVP {activeRoomCode} VÌ BẠN ĐÃ ĐỔI SANG BẢN ĐỒ {PvpMapDisplayName(nextStage).ToUpperInvariant()}"
                    : $"ĐÃ RỜI PHÒNG {activeRoomCode} ({NormalizeStageId(currentRoom.stageId)}) VÌ BẠN ĐÃ ĐỔI SANG {NormalizeStageId(nextStage)}")
                : null;
            if (modeChanged || stageChanged)
            {
                string staleCode = activeRoomCode;
                currentRoom = null;
                activeRoomCode = "";
                if (!string.IsNullOrEmpty(staleCode))
                    StartCoroutine(LeaveRoomSilentlyRoutine(staleCode));
            }
            guestLaunchTriggered = false;
            currentMode = nextMode;
            currentStageId = nextStage;
            currentMaxPlayers = currentMode == "PVP ARENA" ? 2 : Mathf.Clamp(maxPlayers, 2, 4);
            launchCallback = onLaunchMatch;

            BuildUi();
            root.SetActive(true);
            RefreshUi();
            if (leftNotice != null) ShowNotice(leftNotice, Amber);
            nextRoomPollAt = Time.unscaledTime + 1.0f;
            nextPublicPollAt = Time.unscaledTime + 3.5f;
            if (!string.IsNullOrEmpty(activeRoomCode))
                StartCoroutine(FetchRoomRoutine(activeRoomCode));
            else
                StartCoroutine(FetchOpenRoomsRoutine());
        }

        public void Close()
        {
            if (!root || !root.activeSelf) return;
            root.SetActive(false);
            closedFrame = Time.frameCount;
        }

        public static void ClearSession()
        {
            LastLaunchedRoom=null;SortieSession.OnlineRoomCode="";SortieSession.OnlineSquadCount=1;
            if(!instance)return;instance.StopAllCoroutines();instance.Close();instance.currentRoom=null;instance.activeRoomCode="";
        }

        public void NotifyExternalDeploy()
        {
            if (!string.IsNullOrEmpty(activeRoomCode) && currentRoom != null && currentRoom.hostPlayerId == CloudSyncClient.PlayerId)
                StartCoroutine(LaunchRoomRoutine(false));
        }

        void BuildUi()
        {
            if (root) return;
            font = AuthSession.FindVietnameseFont(dashboard && dashboard.unitLabel ? dashboard.unitLabel.font : null);
            if (!font) font = Resources.FindObjectsOfTypeAll<TMP_FontAsset>()[0];

            root = new GameObject("Online Squad Panel", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 320;

            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;

            var dim = ProgressionUi.Shape("Squad Backdrop", root.transform, 0, 0, 1920, 1080, new Color(.010f, .026f, .048f, .96f), Color.clear);
            dim.geometry = LobbyShape.Geometry.Box;
            dim.raycastTarget = true;
            Stretch(dim.rectTransform);

            var frame = ProgressionUi.Shape("Squad Modal", root.transform, 176, 98, 1568, 864, new Color(.020f, .054f, .086f, .99f), Cyan);
            frame.geometry = LobbyShape.Geometry.Panel;
            frame.cut = 22f;
            frame.thickness = 1.5f;

            var topBar = ProgressionUi.Shape("Top Accent", frame.transform, 0, 0, 1568, 4, Cyan, Color.clear);
            topBar.geometry = LobbyShape.Geometry.Box;

            headingLabel = MakeText("Heading", "ONLINE SQUAD  //  INVITE FRIENDS", frame.transform, 42, 26, 860, 48, 36, Color.white);
            headingLabel.enableAutoSizing = false;
            headerSub = MakeText("Sub", "", frame.transform, 44, 76, 860, 26, 17, Cyan);
            headerSub.enableAutoSizing = false;

            cloudBadge = MakeText("Cloud Badge", "CHECKING CONNECTION...", frame.transform, 948, 34, 524, 30, 18, BrightCyan);
            cloudBadge.alignment = TextAlignmentOptions.MidlineRight;
            cloudBadge.enableAutoSizing = false;

            var closeX = ProgressionUi.Button("Close X", "X", frame.transform, font, 1494, 24, 48, 48, Close, false);
            var xShape = closeX.GetComponent<LobbyShape>();
            if (xShape)
            {
                xShape.color = new Color(.24f, .06f, .09f, .96f);
                xShape.border = new Color(.95f, .42f, .44f, .95f);
                xShape.cut = 8f;
                xShape.SetVerticesDirty();
            }
            var xHover = closeX.GetComponent<LobbyHover>();
            if (xHover)
            {
                xHover.normal = new Color(.24f, .06f, .09f, .96f);
                xHover.hover = new Color(.42f, .11f, .15f, 1f);
                xHover.pressed = new Color(.56f, .14f, .18f, 1f);
            }
            var xLbl = closeX.GetComponentInChildren<TMP_Text>();
            if (xLbl)
            {
                xLbl.enableAutoSizing = false;
                xLbl.fontSize = 22f;
                xLbl.fontStyle = FontStyles.Bold;
                xLbl.color = Color.white;
            }

            var divider = ProgressionUi.Shape("Header Divider", frame.transform, 42, 114, 1484, 1, new Color(.125f, .785f, .965f, .42f), Color.clear);
            divider.geometry = LobbyShape.Geometry.Box;

            // Left Column: 4 Player Slots
            var slotsHeading = MakeText("Slots Heading", "SQUAD ROSTER", frame.transform, 42, 134, 420, 30, 22, Color.white);
            slotsHeading.enableAutoSizing = false;
            squadCountLabel = MakeText("Squad Count", "1 / 4 PLAYERS", frame.transform, 520, 134, 340, 30, 20, BrightCyan);
            squadCountLabel.alignment = TextAlignmentOptions.MidlineRight;
            squadCountLabel.enableAutoSizing = false;

            for (int i = 0; i < 4; i++)
            {
                float y = 180 + i * 142;
                var card = ProgressionUi.Shape("Slot " + i, frame.transform, 42, y, 820, 126, new Color(.028f, .080f, .120f, .95f), new Color(.14f, .34f, .44f, .8f));
                card.geometry = LobbyShape.Geometry.Panel;
                card.cut = 12f;
                card.thickness = 1.2f;
                slotShapes[i] = card;

                var num = MakeText("Slot Num", "0" + (i + 1), card.transform, 18, 16, 54, 40, 28, new Color(.125f, .785f, .965f, .65f));
                num.enableAutoSizing = false;

                slotBadges[i] = MakeText("Badge", "EMPTY SLOT", card.transform, 82, 16, 260, 24, 15, Muted);
                slotBadges[i].enableAutoSizing = false;

                slotNames[i] = MakeText("Commander", "WAITING FOR PILOT...", card.transform, 82, 44, 480, 36, 26, Color.white);
                slotNames[i].enableAutoSizing = false;

                slotUnits[i] = MakeText("Unit", "Share Invite Code so friends can join this slot", card.transform, 82, 84, 540, 26, 17, Muted);
                slotUnits[i].enableAutoSizing = false;

                slotStates[i] = MakeText("State", "OPEN", card.transform, 620, 42, 176, 40, 20, Muted);
                slotStates[i].alignment = TextAlignmentOptions.MidlineRight;
                slotStates[i].enableAutoSizing = false;
            }

            // Right Column: Room Create / Join / Active Room Invite Controls
            var rightRule = ProgressionUi.Shape("Column Divider", frame.transform, 896, 136, 1, 616, new Color(.125f, .785f, .965f, .30f), Color.clear);
            rightRule.geometry = LobbyShape.Geometry.Box;

            var rightPanel = ProgressionUi.Rect("Room Controls", frame.transform, 932, 134, 594, 640);

            // --- State A: Not in a room ---
            noRoomGroup = ProgressionUi.Rect("No Room Group", rightPanel, 0, 0, 594, 620).gameObject;
            var hostTitle = MakeText("Host Title", "HOST A NEW ONLINE ROOM", noRoomGroup.transform, 0, 0, 594, 28, 20, BrightCyan);
            hostTitle.enableAutoSizing = false;
            hostDescLabel = MakeText("Host Desc", "Create a Co-op room (MAX 4) and share the 4-character Invite Code with up to 3 friends.", noRoomGroup.transform, 0, 32, 594, 50, 17, Muted);
            hostDescLabel.textWrappingMode = TextWrappingModes.Normal;
            hostDescLabel.enableAutoSizing = false;

            createBtn = MakeButton("Create Room", "+  CREATE ONLINE ROOM (MAX 4)", noRoomGroup.transform, 0, 92, 594, 56,
                () => StartCoroutine(CreateRoomRoutine()), new Color(.035f, .36f, .49f, .98f), Cyan);
            createBtnLabel = createBtn.GetComponentInChildren<TMP_Text>();

            var joinHeading = MakeText("Join Heading", "JOIN FRIEND'S ROOM BY CODE", noRoomGroup.transform, 0, 176, 594, 28, 20, BrightCyan);
            joinHeading.enableAutoSizing = false;

            joinCodeInput = MakeInput("Room Code Input", "ENTER CODE (E.G. A7K9)", noRoomGroup.transform, 0, 212, 376, 50);
            joinBtn = MakeButton("Join Room", "JOIN ROOM", noRoomGroup.transform, 392, 212, 202, 50,
                () => StartCoroutine(JoinRoomRoutine(joinCodeInput.text)), new Color(.03f, .24f, .34f, .98f), Cyan);

            var pubHeading = MakeText("Public Rooms Heading", "ACTIVE PUBLIC ROOMS", noRoomGroup.transform, 0, 294, 410, 28, 20, Color.white);
            pubHeading.enableAutoSizing = false;
            refreshBtn = MakeButton("Refresh Rooms", "REFRESH", noRoomGroup.transform, 444, 288, 150, 36,
                () => StartCoroutine(FetchOpenRoomsRoutine()), new Color(.025f, .10f, .14f, .95f), new Color(.18f, .42f, .52f));

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var b = MakeButton("Public Room " + i, "No active rooms", noRoomGroup.transform, 0, 338 + i * 68, 594, 56,
                    () => { if (!string.IsNullOrEmpty(publicRoomCodes[idx])) StartCoroutine(JoinRoomRoutine(publicRoomCodes[idx])); },
                    new Color(.025f, .085f, .125f, .94f), new Color(.14f, .34f, .44f, .75f));
                publicRoomBtns[i] = b;
                publicRoomLabels[i] = b.GetComponentInChildren<TMP_Text>();
                publicRoomLabels[i].alignment = TextAlignmentOptions.MidlineLeft;
                publicRoomLabels[i].rectTransform.anchoredPosition = new Vector2(18, 0);
                publicRoomLabels[i].rectTransform.sizeDelta = new Vector2(558, 56);
                publicRoomLabels[i].enableAutoSizing = true;
                publicRoomLabels[i].fontSizeMin = 13f;
                publicRoomLabels[i].fontSizeMax = 17.5f;
                publicRoomLabels[i].textWrappingMode = TextWrappingModes.NoWrap;
                publicRoomLabels[i].overflowMode = TextOverflowModes.Ellipsis;
                publicRoomLabels[i].margin = new Vector4(0, 0, 10, 0);
            }

            // --- State B: Inside a room ---
            inRoomGroup = ProgressionUi.Rect("In Room Group", rightPanel, 0, 0, 594, 620).gameObject;
            var codeBox = ProgressionUi.Shape("Invite Code Box", inRoomGroup.transform, 0, 0, 594, 152, new Color(.025f, .14f, .20f, .98f), Cyan);
            codeBox.geometry = LobbyShape.Geometry.Panel;
            codeBox.cut = 14f;
            codeBox.thickness = 1.5f;

            var codeCaption = MakeText("Invite Caption", "SHARE THIS INVITE CODE WITH FRIENDS", codeBox.transform, 22, 16, 550, 24, 16, Cyan);
            codeCaption.enableAutoSizing = false;
            inviteCodeValue = MakeText("Invite Value", "----", codeBox.transform, 22, 44, 330, 62, 50, Color.white);
            inviteCodeValue.enableAutoSizing = false;

            copyCodeBtn = MakeButton("Copy Code", "COPY CODE", codeBox.transform, 382, 48, 188, 50, CopyInviteCode,
                new Color(.04f, .36f, .49f, .98f), BrightCyan);
            roomMetaLabel = MakeText("Room Meta", "ONLINE CO-OP BONUS: +15% REWARDS WITH FRIENDS", codeBox.transform, 22, 114, 550, 24, 15, Green);
            roomMetaLabel.enableAutoSizing = false;

            readyBtn = MakeButton("Ready Toggle", "READY", inRoomGroup.transform, 0, 178, 286, 52,
                () => StartCoroutine(ToggleReadyRoutine()), new Color(.03f, .24f, .34f, .98f), Cyan);
            readyBtnLabel = readyBtn.GetComponentInChildren<TMP_Text>();

            leaveBtn = MakeButton("Leave Room", "LEAVE ROOM", inRoomGroup.transform, 308, 178, 286, 52,
                () => StartCoroutine(LeaveRoomRoutine()), new Color(.22f, .06f, .08f, .95f), new Color(.72f, .26f, .30f, .9f));

            roomTipLabel = MakeText("Room Tip",
                "• Friends open Challenge → Invite Co-op and enter this code.\n" +
                "• Maximum 4 players per room, playing live online.\n" +
                "• When Host clicks START MATCH, all squad members launch together!",
                inRoomGroup.transform, 4, 256, 586, 150, 18, Muted);
            roomTipLabel.textWrappingMode = TextWrappingModes.Normal;
            roomTipLabel.lineSpacing = 8f;
            roomTipLabel.enableAutoSizing = false;

            // Primary Deploy button inside modal
            deployBtn = MakeButton("Deploy Online", "START   >", frame.transform, 932, 742, 594, 62, OnDeployClicked,
                new Color(.05f, .48f, .64f, .99f), BrightCyan);
            deployBtnLabel = deployBtn.GetComponentInChildren<TMP_Text>();
            deployBtnLabel.fontSize = 24;

            noticeLabel = MakeText("Notice", "", frame.transform, 42, 774, 840, 32, 18, Amber);
            noticeLabel.enableAutoSizing = false;

            // Exact Battle-standard bottom-right Esc BACK button
            var backShape = ProgressionUi.Shape("Squad Return", root.transform, 1680, 1038, 212, 33,
                new Color(7f / 255f, 17f / 255f, 23f / 255f, 1f), new Color(33f / 255f, 70f / 255f, 84f / 255f, 1f));
            backShape.geometry = LobbyShape.Geometry.Panel;
            backShape.cut = 14f;
            backShape.thickness = 1f;
            backShape.raycastTarget = true;
            var backBtn = backShape.gameObject.AddComponent<Button>();
            backBtn.targetGraphic = backShape;
            backBtn.transition = Selectable.Transition.None;
            backBtn.onClick.AddListener(Close);
            var backHover = backShape.gameObject.AddComponent<LobbyHover>();
            backHover.surface = backShape;
            backHover.normal = backShape.color;
            backHover.hover = new Color(.08f, .37f, .47f);
            backHover.pressed = new Color(.10f, .46f, .60f);
            var backLbl = MakeText("Label", "Esc   BACK", backShape.transform, 12, 0, 188, 33, 21, Color.white);
            backLbl.alignment = TextAlignmentOptions.Center;
            backLbl.enableAutoSizing = false;
        }

        void Update()
        {
            if (!root || !root.activeSelf) return;
            if (!busy && !string.IsNullOrEmpty(activeRoomCode) && Time.unscaledTime >= nextRoomPollAt)
            {
                nextRoomPollAt = Time.unscaledTime + 1.2f;
                StartCoroutine(FetchRoomRoutine(activeRoomCode));
            }
            else if (!busy && string.IsNullOrEmpty(activeRoomCode) && Time.unscaledTime >= nextPublicPollAt)
            {
                nextPublicPollAt = Time.unscaledTime + 3.5f;
                StartCoroutine(FetchOpenRoomsRoutine());
            }
            if (noticeLabel && noticeUntil > 0 && Time.unscaledTime > noticeUntil)
            {
                noticeLabel.text = "";
                noticeUntil = 0;
            }
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
                Close();
        }

        void ShowNotice(string text, Color? color = null)
        {
            if (!noticeLabel) return;
            noticeLabel.text = text ?? "";
            noticeLabel.color = color ?? Amber;
            noticeUntil = Time.unscaledTime + 4.0f;
        }

        void RefreshStatusOnly()
        {
            if (!cloudBadge) return;
            bool live = CloudSyncClient.IsOnline;
            string srv = MyServerCode();
            cloudBadge.text = live
                ? $"ONLINE  ·  {srv}  ·  ID: {CloudSyncClient.PlayerId}"
                : $"OFFLINE ({srv})  ·  KIỂM TRA KẾT NỐI";
            cloudBadge.color = live ? Green : Amber;
        }

        void RefreshUi()
        {
            if (!root) return;
            RefreshStatusOnly();
            bool inRoom = currentRoom != null && !string.IsNullOrEmpty(currentRoom.code);
            noRoomGroup.SetActive(!inRoom);
            inRoomGroup.SetActive(inRoom);

            bool vi = VietnameseLocalizer.IsVietnamese;
            bool isPvp = currentMode == "PVP ARENA";
            bool isBossCross = IsCrossServerMode(currentMode);
            string mySrv = MyServerCode();
            int count = inRoom && currentRoom.members != null ? currentRoom.members.Length : 1;
            int max = isPvp ? PvpMaxPlayers : (inRoom ? RoomCap(currentRoom) : currentMaxPlayers);
            if (headingLabel)
                headingLabel.text = isPvp
                    ? (vi ? "ĐẤU TRƯỜNG PVP  //  ĐẤU TAY ĐÔI 1V1" : "PVP ARENA  //  1v1 REAL-TIME DUEL")
                    : (isBossCross
                        ? (vi ? "ĐÁNH BOSS LIÊN SERVER  //  ĐỘI SĂN BOSS" : "CROSS-SERVER BOSS RAID  //  CO-OP SQUAD")
                        : (vi ? "VƯỢT ẢI CHIẾN DỊCH  //  PHÒNG CÙNG SERVER" : "CAMPAIGN CO-OP  //  SAME-SERVER SQUAD"));
            string activeMapName = isPvp ? PvpMapDisplayName(inRoom ? currentRoom.stageId : currentStageId).ToUpperInvariant() : currentStageId;
            headerSub.text = isPvp
                ? (vi ? $"ĐẤU 1V1 TRỰC TUYẾN  ·  {activeMapName}  ·  MÁY CHỦ {mySrv}" : $"1v1 DUEL  ·  {activeMapName}  ·  SERVER {mySrv}")
                : (isBossCross
                    ? (vi ? $"SĂN BOSS LIÊN SERVER (S1 ↔ S2)  ·  {currentStageId}  ·  TỐI ĐA {max} NGƯỜI" : $"CROSS-SERVER BOSS RAID (S1 ↔ S2)  ·  {currentStageId}  ·  MAX {max} PLAYERS")
                    : (vi ? $"VƯỢT ẢI NHỎ  ·  CHỈ CÙNG MÁY CHỦ {mySrv}  ·  {currentStageId}  ·  TỐI ĐA {max} NGƯỜI" : $"CAMPAIGN  ·  SERVER {mySrv} ONLY  ·  {currentStageId}  ·  MAX {max} PLAYERS"));
            squadCountLabel.text = vi ? $"{count} / {max} NGƯỜI CHƠI" : $"{count} / {max} PLAYERS";
            if (hostDescLabel)
                hostDescLabel.text = isPvp
                    ? (vi ? $"Tạo phòng PvP 1v1 tại máy chủ {mySrv} (chỉ người cùng máy chủ {mySrv} mới thấy và vào được)." : $"Create a 1v1 PvP room on {mySrv} (only players on {mySrv} can see and join).")
                    : (isBossCross
                        ? (vi ? "Tạo phòng Đánh Boss LIÊN SERVER (tối đa 4 người) — người chơi ở S1 và S2 đều thấy và vào đánh Boss chung!" : "Create a Cross-Server Boss room (MAX 4) — pilots from both S1 and S2 can see and join!")
                        : (vi ? $"Tạo phòng Vượt ải nhỏ tại máy chủ {mySrv} (chỉ người cùng máy chủ {mySrv} mới vào được, không gặp khác server)." : $"Create a Campaign room on {mySrv} (same server {mySrv} only)."));
            if (createBtnLabel)
                createBtnLabel.text = isPvp
                    ? (vi ? $"+  TẠO PHÒNG PVP 1V1 [{mySrv}]" : $"+  CREATE 1v1 PVP ROOM [{mySrv}]")
                    : (isBossCross
                        ? (vi ? "+  TẠO PHÒNG ĐÁNH BOSS (LIÊN SERVER)" : "+  CREATE BOSS ROOM (CROSS-SERVER)")
                        : (vi ? $"+  TẠO PHÒNG VƯỢT ẢI [{mySrv}]" : $"+  CREATE CAMPAIGN ROOM [{mySrv}]"));
            if (roomTipLabel)
                roomTipLabel.text = isPvp
                    ? (vi ? $"• Đối thủ phải chọn cùng máy chủ {mySrv} khi đăng nhập mới thấy & vào phòng.\n• Tối thiểu 2 người (2/2) mới được bấm BẮT ĐẦU ĐẤU 1V1.\n• Chỉ chế độ Đánh Boss (Thử Thách) mới ghép được liên server!"
                          : $"• Opponent must be on the same server ({mySrv}) to see and join.\n• Requires 2 players (2/2) to launch.\n• Only Boss Challenge supports cross-server rooms!")
                    : (isBossCross
                        ? (vi ? "• Phòng Đánh Boss mở LIÊN SERVER: người chơi S1 và S2 đều thấy và vào đánh chung!\n• Cần tối thiểu 2 người trong phòng để bắt đầu săn Boss Co-op.\n• Khi Chủ phòng bấm BẮT ĐẦU, cả đội cùng vào chiến trường Boss!"
                              : "• Cross-Server Boss Raid: pilots from both S1 and S2 can see and join!\n• Requires at least 2 players to launch.\n• When Host clicks START, the whole squad enters together!")
                        : (vi ? $"• Vượt ải nhỏ bị tách theo máy chủ: chỉ người cùng {mySrv} mới thấy & vào phòng.\n• Người ở máy chủ khác không thể gặp nhau ở ải nhỏ (chỉ gặp khi Đánh Boss).\n• Cần tối thiểu 2 người trong phòng để xuất kích cùng nhau!"
                              : $"• Campaign stages are server-isolated: only pilots on {mySrv} can join.\n• Players on other servers cannot meet in small stages (Boss Challenge only).\n• Requires at least 2 players to launch!"));

            SortieSession.OnlineRoomCode = inRoom ? currentRoom.code : "";
            SortieSession.OnlineSquadCount = count;

            string myId = CloudSyncClient.PlayerId;
            var activeUnit = dashboard ? dashboard.ActiveUnit : null;
            string myUnitName = activeUnit != null ? activeUnit.displayName : "UNICORN";
            string myUnitId = activeUnit != null ? activeUnit.id : "Unicorn";
            int myLv = PlayerProgress.UnitLevel(myUnitId);

            bool amHost = !inRoom || currentRoom.hostPlayerId == myId;
            bool amReady = true;

            for (int i = 0; i < 4; i++)
            {
                bool showSlot = i < max;
                slotShapes[i].gameObject.SetActive(showSlot);
                if (!showSlot) continue;

                RoomMemberDto m = null;
                if (inRoom && currentRoom.members != null && i < currentRoom.members.Length)
                    m = currentRoom.members[i];

                if (m != null)
                {
                    bool isMe = m.playerId == myId;
                    if (isMe) amReady = m.ready;
                    slotShapes[i].color = isMe ? new Color(.035f, .21f, .29f, .97f) : new Color(.030f, .13f, .19f, .96f);
                    slotShapes[i].border = m.isHost ? Cyan : (isPvp ? Amber : BrightCyan);
                    slotShapes[i].SetVerticesDirty();
                    string mSrv = string.IsNullOrEmpty(m.serverCode) ? (string.IsNullOrEmpty(currentRoom.serverCode) ? mySrv : currentRoom.serverCode) : m.serverCode;
                    slotBadges[i].text = (isPvp ? (m.isHost ? "PLAYER 1  ·  HOST" : "PLAYER 2  ·  RIVAL") : (m.isHost ? "HOST" : "CO-OP ALLY")) + $"  ·  [{mSrv}]" + (isMe ? "  ·  YOU" : "");
                    slotBadges[i].color = m.isHost ? Cyan : (isPvp ? Amber : Green);
                    slotNames[i].text = $"{m.commanderName}  ({m.playerId})";
                    slotNames[i].color = Color.white;
                    slotUnits[i].text = $"{FormatUnit(m.unitId)}  ·  LV. {m.level}  ·  PWR {m.power:N0}";
                    slotUnits[i].color = BrightCyan;
                    slotStates[i].text = m.ready ? "READY" : "PREPARING";
                    slotStates[i].color = m.ready ? Green : Amber;
                }
                else if (!inRoom && i == 0)
                {
                    slotShapes[i].color = new Color(.035f, .19f, .26f, .96f);
                    slotShapes[i].border = Cyan;
                    slotShapes[i].SetVerticesDirty();
                    slotBadges[i].text = isPvp ? "PLAYER 1  ·  YOU" : "SQUAD LEADER  ·  YOU";
                    slotBadges[i].color = Cyan;
                    slotNames[i].text = $"{PlayerProgress.CommanderName}  ({myId})";
                    slotNames[i].color = Color.white;
                    slotUnits[i].text = $"{myUnitName}  ·  LV. {myLv}";
                    slotUnits[i].color = BrightCyan;
                    slotStates[i].text = "READY";
                    slotStates[i].color = Green;
                }
                else
                {
                    slotShapes[i].color = new Color(.020f, .055f, .082f, .86f);
                    slotShapes[i].border = new Color(.12f, .26f, .34f, .50f);
                    slotShapes[i].SetVerticesDirty();
                    slotBadges[i].text = isPvp ? "PLAYER 2  ·  WAITING FOR CHALLENGER" : "OPEN CO-OP SLOT";
                    slotBadges[i].color = Muted;
                    slotNames[i].text = isPvp ? "WAITING FOR OPPONENT..." : "INVITE A FRIEND";
                    slotNames[i].color = new Color(.45f, .58f, .66f);
                    slotUnits[i].text = inRoom ? $"Share Invite Code: {currentRoom.code}" : "Create a room on the right to generate an Invite Code";
                    slotUnits[i].color = Muted;
                    slotStates[i].text = "EMPTY";
                    slotStates[i].color = new Color(.35f, .48f, .56f);
                }
            }

            bool canLaunchOnline = inRoom && amHost && count >= 2 && !busy;
            if (inRoom)
            {
                inviteCodeValue.text = currentRoom.code;
                roomMetaLabel.text = isPvp
                    ? (count >= 2 ? (vi ? "ĐỐI THỦ ĐÃ SẴN SÀNG (2/2)  ·  ĐẤU 1V1 TRỰC TUYẾN" : "CHALLENGER READY (2/2)  ·  REAL-TIME 1v1 DUEL")
                                  : (vi ? "ĐANG CHỜ NGƯỜI CHƠI 2 VÀO PHÒNG (1/2) — CHƯA THỂ BẮT ĐẦU" : "WAITING FOR PLAYER 2 TO JOIN (1/2) — CANNOT START ALONE"))
                    : (count >= 2 ? (vi ? $"ĐỘI SĂN BOSS ({count}/{max})  ·  ĐỒNG BỘ MÁU BOSS TRỰC TIẾP" : $"CO-OP BOSS RAID ({count}/{max})  ·  SHARED BOSS HP LIVE")
                                  : (vi ? $"ĐANG CHỜ ĐỒNG ĐỘI VÀO PHÒNG (1/{max}) — CẦN TỐI THIỂU 2 NGƯỜI" : $"WAITING FOR TEAMMATES (1/{max}) — NEED AT LEAST 2 PLAYERS"));
                readyBtnLabel.text = amReady ? (vi ? "HỦY SẴN SÀNG" : "CANCEL READY") : (vi ? "SẴN SÀNG" : "MARK READY");
                deployBtn.interactable = canLaunchOnline;
                deployBtnLabel.text = amHost
                    ? (count < 2
                        ? (isPvp ? (vi ? "CHỜ ĐỐI THỦ VÀO PHÒNG (1/2)" : "WAITING FOR OPPONENT (1/2)")
                                 : (vi ? $"CHỜ ĐỒNG ĐỘI VÀO PHÒNG (1/{max})" : $"WAITING FOR TEAMMATES (1/{max})"))
                        : (isPvp ? (vi ? "BẮT ĐẦU ĐẤU 1V1 (2/2)   >" : "START 1v1 DUEL (2/2)   >")
                                 : (vi ? $"BẮT ĐẦU SĂN BOSS ({count}/{max})   >" : $"START CO-OP RAID ({count}/{max})   >")))
                    : (vi ? "CHỜ CHỦ PHÒNG BẮT ĐẦU..." : "WAITING FOR HOST TO START...");
            }
            else
            {
                deployBtn.interactable = false;
                deployBtnLabel.text = isPvp
                    ? (vi ? "TẠO HOẶC VÀO PHÒNG ĐỂ ĐẤU 1V1 (CẦN 2 NGƯỜI)" : "CREATE OR JOIN A ROOM FIRST (NEED 2 PLAYERS)")
                    : (vi ? "TẠO HOẶC VÀO PHÒNG ĐỂ ĐẤU CO-OP (CẦN ≥ 2 NGƯỜI)" : "CREATE OR JOIN A ROOM FIRST (NEED 2+ PLAYERS)");
            }

            deployBtnLabel.enableAutoSizing = true;
            deployBtnLabel.fontSizeMin = 16f;
            deployBtnLabel.fontSizeMax = 22f;
            deployBtnLabel.textWrappingMode = TextWrappingModes.NoWrap;
            var dShape = deployBtn ? deployBtn.GetComponent<LobbyShape>() : null;
            var dHover = deployBtn ? deployBtn.GetComponent<LobbyHover>() : null;
            if (dShape)
            {
                dShape.color = canLaunchOnline ? new Color(.05f, .48f, .64f, .99f) : new Color(.035f, .085f, .12f, .88f);
                dShape.border = canLaunchOnline ? BrightCyan : new Color(.20f, .32f, .40f, .70f);
                dShape.SetVerticesDirty();
            }
            if (dHover)
            {
                dHover.enabled = canLaunchOnline;
                if (canLaunchOnline) dHover.normal = new Color(.05f, .48f, .64f, .99f);
            }
            if (deployBtnLabel)
                deployBtnLabel.color = canLaunchOnline ? Color.white : new Color(.58f, .69f, .76f, .92f);

            SquadChanged?.Invoke();
        }

        void CopyInviteCode()
        {
            if (currentRoom == null || string.IsNullOrEmpty(currentRoom.code)) return;
            GUIUtility.systemCopyBuffer = currentRoom.code;
            ShowNotice($"COPIED INVITE CODE: {currentRoom.code} — SEND TO FRIENDS!", Green);
        }

        void OnDeployClicked()
        {
            if (busy) return;
            bool vi = VietnameseLocalizer.IsVietnamese;
            if (currentRoom == null || string.IsNullOrEmpty(currentRoom.code))
            {
                ShowNotice(vi ? "Hãy TẠO PHÒNG hoặc NHẬP MÃ PHÒNG trước khi đấu Online!" : "Create or join an online room first!", Amber);
                return;
            }
            if (currentRoom.hostPlayerId != CloudSyncClient.PlayerId)
            {
                ShowNotice(vi ? "Chỉ Chủ phòng mới có thể bấm bắt đầu trận đấu." : "Only the Room Host can launch deployment.", Amber);
                return;
            }
            int memberCount = currentRoom.members != null ? currentRoom.members.Length : 1;
            if (memberCount < 2)
            {
                ShowNotice(vi ? "Cần tối thiểu 2 người trong phòng mới được bắt đầu đấu Online!" : "At least 2 players must be in the room to start an online match!", Amber);
                return;
            }
            StartCoroutine(LaunchRoomRoutine(true));
        }

        void OnRoomWsEvent(string evt, string rawJson)
        {
            if (evt != "room_updated" && evt != "room_launched") return;
            RoomEnvelope env = null;
            try { env = JsonUtility.FromJson<RoomEnvelope>(rawJson); } catch { }
            if (env == null) return;

            if (!string.IsNullOrEmpty(env.closedCode) && env.closedCode == activeRoomCode)
            {
                currentRoom = null;
                activeRoomCode = "";
                RefreshUi();
                return;
            }

            if (env.room != null && !string.IsNullOrEmpty(env.room.code))
            {
                if (!string.IsNullOrEmpty(activeRoomCode) && string.Equals(env.room.code, activeRoomCode, StringComparison.OrdinalIgnoreCase))
                {
                    currentRoom = env.room;
                    activeRoomCode = env.room.code;
                    RefreshUi();

                    if (evt == "room_launched" || string.Equals(currentRoom.status, "deployed", StringComparison.OrdinalIgnoreCase))
                        TryLaunchAsGuest(currentRoom);
                }
            }
        }

        void TryLaunchAsGuest(RoomDto room)
        {
            if (room == null || guestLaunchTriggered) return;
            if (string.IsNullOrEmpty(activeRoomCode) || !string.Equals(room.code, activeRoomCode, StringComparison.OrdinalIgnoreCase)) return;
            if (room.hostPlayerId == CloudSyncClient.PlayerId) return;

            guestLaunchTriggered = true;
            LastLaunchedRoom = room;
            SortieSession.OnlineRoomCode = room.code;
            SortieSession.OnlineSquadCount = room.members != null ? Mathf.Max(1, room.members.Length) : 1;

            bool roomIsPvp = string.Equals(room.mode, "PVP ARENA", StringComparison.OrdinalIgnoreCase);
            bool callbackMatches = string.Equals(currentMode, room.mode, StringComparison.OrdinalIgnoreCase) && launchCallback != null;
            currentRoom = null;
            activeRoomCode = "";

            if (roomIsPvp)
            {
                int mapIdx = ResolvePvpMapIndex(room.stageId, 0);
                SortieSession.Mode = 1;
                SortieSession.LocationIndex = mapIdx;
                SortieSession.LocationName = PvpMapDisplayName(room.stageId);
            }
            else
            {
                SortieSession.Mode = 2;
            }

            ShowNotice("HOST LAUNCHED ONLINE MATCH!", Green);
            Close();

            int nativeStage=ResolveNativeStageIndex(room.stageId);
            if(!roomIsPvp&&nativeStage>=0)
            {
                SortieSession.Mode=nativeStage>=GundamGame.Story.StoryCampaignCatalog.MapsCount*GundamGame.Story.StoryCampaignCatalog.LevelsPerMap?2:0;
                GundamGame.Story.StoryArenaSession.Launch(nativeStage);
            }
            else if (roomIsPvp)
            {
                int mapIdx = ResolvePvpMapIndex(room.stageId, 0);
                var flow = FindFirstObjectByType<LobbyStoryFlow>(FindObjectsInactive.Include);
                if (flow) flow.DeployQuickSortie(mapIdx);
            }
            else if (callbackMatches)
            {
                launchCallback.Invoke();
            }
            else
            {
                var chal = FindFirstObjectByType<GundamGame.Challenge.ChallengeSelectionUI>(FindObjectsInactive.Include);
                if (chal) chal.DeployFromOnlineRoom();
            }
        }

        void ExecuteRoomDeployment(RoomDto room)
        {
            if (room == null) return;
            bool roomIsPvp = IsPvpMode(room.mode);
            int nativeStage = ResolveNativeStageIndex(room.stageId);
            if (!roomIsPvp && nativeStage >= 0)
            {
                SortieSession.Mode = nativeStage >= GundamGame.Story.StoryCampaignCatalog.MapsCount * GundamGame.Story.StoryCampaignCatalog.LevelsPerMap ? 2 : 0;
                GundamGame.Story.StoryArenaSession.Launch(nativeStage);
            }
            else if (roomIsPvp)
            {
                int mapIdx = ResolvePvpMapIndex(room.stageId, 0);
                SortieSession.Mode = 1;
                SortieSession.LocationIndex = mapIdx;
                SortieSession.LocationName = PvpMapDisplayName(room.stageId);
                var flow = FindFirstObjectByType<LobbyStoryFlow>(FindObjectsInactive.Include);
                if (flow) flow.DeployQuickSortie(mapIdx);
            }
            else
            {
                var chal = FindFirstObjectByType<GundamGame.Challenge.ChallengeSelectionUI>(FindObjectsInactive.Include);
                if (chal) chal.DeployFromOnlineRoom();
            }
        }

        IEnumerator ReopenScheduledRoomRoutine()
        {
            string code = pendingReopenCode;
            string fallbackMode = pendingReopenMode;
            string fallbackStage = pendingReopenStageId;
            pendingReopenCode = "";
            pendingReopenMode = "";
            pendingReopenStageId = "";
            if (string.IsNullOrEmpty(code)) yield break;

            yield return null;
            if (!dashboard) dashboard = FindFirstObjectByType<HomeLobbyDashboard>(FindObjectsInactive.Include);
            if (dashboard) dashboard.OpenLaboratory();

            string url = CloudSyncClient.BaseUrl + "/api/rooms/" + UnityWebRequest.EscapeURL(code);
            using (var req = UnityWebRequest.Get(url))
            {
                req.timeout = 8;
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    var env = JsonUtility.FromJson<RoomEnvelope>(req.downloadHandler.text);
                    if (env != null && env.room != null && !string.IsNullOrEmpty(env.room.code))
                    {
                        currentRoom = env.room;
                        activeRoomCode = env.room.code;
                        guestLaunchTriggered = false;
                        currentMode = string.IsNullOrEmpty(env.room.mode) ? fallbackMode : env.room.mode.Trim().ToUpperInvariant();
                        currentStageId = string.IsNullOrEmpty(env.room.stageId) ? fallbackStage : env.room.stageId;
                        currentMaxPlayers = RoomCap(env.room);
                        LastLaunchedRoom = null;
                        launchCallback = () => ExecuteRoomDeployment(LastLaunchedRoom);

                        BuildUi();
                        root.SetActive(true);
                        RefreshUi();
                        ShowNotice($"ĐÃ QUAY LẠI TỔ ĐỘI [{activeRoomCode}] CÙNG ĐỒNG ĐỘI — SẴN SÀNG XUẤT KÍCH LẠI!", Green);
                        nextRoomPollAt = Time.unscaledTime + 1.0f;
                        nextPublicPollAt = Time.unscaledTime + 3.5f;
                        yield break;
                    }
                }
            }

            Open(fallbackMode, fallbackStage, () => ExecuteRoomDeployment(LastLaunchedRoom), IsPvpMode(fallbackMode) ? 2 : 4);
            ShowNotice($"Không thể mở lại phòng {code} — bạn có thể tạo hoặc vào phòng mới.", Amber);
        }

        IEnumerator LeaveRoomSilentlyRoutine(string code)
        {
            if (string.IsNullOrEmpty(code)) yield break;
            string url = CloudSyncClient.BaseUrl + "/api/rooms/" + UnityWebRequest.EscapeURL(code) + "/leave";
            string body = $"{{\"playerId\":\"{EscapeJson(CloudSyncClient.PlayerId)}\"}}";
            using (var req = PostJson(url, body))
                yield return req.SendWebRequest();
        }

        string BuildMemberJson(bool includeRoomMeta)
        {
            var unit = dashboard ? dashboard.ActiveUnit : null;
            string unitId = unit != null ? unit.id : "Unicorn";
            int lv = PlayerProgress.UnitLevel(unitId);
            int pwr = unit != null
                ? PlayerProgress.Scaled(unitId, unit.hp, "hp")
                  + PlayerProgress.Scaled(unitId, unit.attack, "attack") * 4
                  + PlayerProgress.Scaled(unitId, unit.defense, "defense") * 3
                  + PlayerProgress.Scaled(unitId, unit.speed, "speed") * 2
                : 2000;
            string pid = EscapeJson(CloudSyncClient.PlayerId);
            string cname = EscapeJson(PlayerProgress.CommanderName);
            string uid = EscapeJson(unitId);
            string srv = EscapeJson(MyServerCode());
            if (!includeRoomMeta)
                return $"{{\"playerId\":\"{pid}\",\"commanderName\":\"{cname}\",\"unitId\":\"{uid}\",\"level\":{lv},\"power\":{pwr},\"serverCode\":\"{srv}\",\"expectedMode\":\"{EscapeJson(currentMode)}\",\"expectedStageId\":\"{(IsStageBound(currentMode) ? EscapeJson(currentStageId) : "")}\"}}";
            return $"{{\"playerId\":\"{pid}\",\"commanderName\":\"{cname}\",\"unitId\":\"{uid}\",\"level\":{lv},\"power\":{pwr},\"serverCode\":\"{srv}\",\"mode\":\"{EscapeJson(currentMode)}\",\"stageId\":\"{EscapeJson(currentStageId)}\",\"maxPlayers\":{currentMaxPlayers}}}";
        }

        IEnumerator CreateRoomRoutine()
        {
            if (busy) yield break;
            bool vi = VietnameseLocalizer.IsVietnamese;
            if (AuthSession.IsGuest || AuthSession.IsOfflineAccount || string.IsNullOrEmpty(CloudSyncClient.AuthToken))
            {
                ShowNotice(vi
                    ? "Chế độ Khách / Offline không thể tạo phòng Online. Hãy đăng nhập tài khoản trực tuyến!"
                    : "Guest / Offline accounts cannot host Online rooms. Please sign in with an online account!", Amber);
                yield break;
            }
            busy = true;
            ShowNotice(vi ? "Đang tạo phòng trực tuyến..." : "Creating an online room...", BrightCyan);
            string url = CloudSyncClient.BaseUrl + "/api/rooms";
            using (var req = PostJson(url, BuildMemberJson(true)))
            {
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    var env = JsonUtility.FromJson<RoomEnvelope>(req.downloadHandler.text);
                    if (env != null && env.room != null)
                    {
                        currentRoom = env.room;
                        activeRoomCode = env.room.code;
                        ShowNotice(vi ? $"ĐÃ TẠO PHÒNG! MÃ MỜI: {activeRoomCode}" : $"ROOM CREATED! INVITE CODE: {activeRoomCode}", Green);
                    }
                }
                else
                {
                    string fallback = req.responseCode == 0 || req.result == UnityWebRequest.Result.ConnectionError
                        ? (vi ? "Không kết nối được máy chủ. Hãy kiểm tra mạng Internet." : "Unable to connect to the server. Check your internet connection.")
                        : (vi ? "Không thể tạo phòng Online." : "Unable to create online room.");
                    ShowNotice(ExtractError(req.downloadHandler?.text, fallback), Amber);
                }
            }
            busy = false;
            RefreshUi();
        }

        IEnumerator JoinRoomRoutine(string rawCode)
        {
            bool vi = VietnameseLocalizer.IsVietnamese;
            if (AuthSession.IsGuest || AuthSession.IsOfflineAccount || string.IsNullOrEmpty(CloudSyncClient.AuthToken))
            {
                ShowNotice(vi
                    ? "Chế độ Khách / Offline không thể vào phòng Online. Hãy đăng nhập tài khoản trực tuyến!"
                    : "Guest / Offline accounts cannot join Online rooms. Please sign in with an online account!", Amber);
                yield break;
            }
            string code = (rawCode ?? "").Trim().ToUpperInvariant();
            if (code.Length < 4)
            {
                ShowNotice(vi ? "Hãy nhập đủ mã phòng gồm 4 ký tự trước khi vào." : "Enter a 4-character Room Code first.", Amber);
                yield break;
            }
            if (busy) yield break;
            busy = true;
            ShowNotice(vi ? $"Đang vào phòng {code}..." : $"Joining room {code}...", BrightCyan);
            string url = CloudSyncClient.BaseUrl + "/api/rooms/" + UnityWebRequest.EscapeURL(code) + "/join";
            using (var req = PostJson(url, BuildMemberJson(false)))
            {
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    var env = JsonUtility.FromJson<RoomEnvelope>(req.downloadHandler.text);
                    if (env != null && env.room != null)
                    {
                        bool wrongStage = IsStageBound(currentMode) && !SameStage(env.room.stageId, currentStageId);
                        if (wrongStage)
                        {
                            // Older servers do not check the map; refuse on the client too.
                            string leaveUrl = CloudSyncClient.BaseUrl + "/api/rooms/" + UnityWebRequest.EscapeURL(env.room.code) + "/leave";
                            string leaveBody = $"{{\"playerId\":\"{EscapeJson(CloudSyncClient.PlayerId)}\"}}";
                            using (var leaveReq = PostJson(leaveUrl, leaveBody))
                                yield return leaveReq.SendWebRequest();
                            currentRoom = null;
                            activeRoomCode = "";
                            ShowNotice($"PHÒNG {env.room.code} ĐANG ĐÁNH {NormalizeStageId(env.room.stageId)} — HÃY CHỌN {NormalizeStageId(env.room.stageId)} RỒI VÀO LẠI", Amber);
                        }
                        else if (!string.IsNullOrEmpty(env.room.mode) &&
                            !string.Equals(env.room.mode, currentMode, StringComparison.OrdinalIgnoreCase))
                        {
                            string wrongMode = env.room.mode.ToUpperInvariant();
                            string leaveUrl = CloudSyncClient.BaseUrl + "/api/rooms/" + UnityWebRequest.EscapeURL(env.room.code) + "/leave";
                            string leaveBody = $"{{\"playerId\":\"{EscapeJson(CloudSyncClient.PlayerId)}\"}}";
                            using (var leaveReq = PostJson(leaveUrl, leaveBody))
                                yield return leaveReq.SendWebRequest();
                            currentRoom = null;
                            activeRoomCode = "";
                            ShowNotice($"ROOM {env.room.code} IS {wrongMode} — OPEN {wrongMode} TO JOIN!", Amber);
                        }
                        else if (IsPvpMode(env.room.mode) && env.room.members != null && env.room.members.Length > PvpMaxPlayers)
                        {
                            // Older servers did not cap PvP rooms; never let a third player into a 1v1.
                            string leaveUrl = CloudSyncClient.BaseUrl + "/api/rooms/" + UnityWebRequest.EscapeURL(env.room.code) + "/leave";
                            string leaveBody = $"{{\"playerId\":\"{EscapeJson(CloudSyncClient.PlayerId)}\"}}";
                            using (var leaveReq = PostJson(leaveUrl, leaveBody))
                                yield return leaveReq.SendWebRequest();
                            currentRoom = null;
                            activeRoomCode = "";
                            ShowNotice(GundamGame.Loc.Error("ROOM_FULL", "ROOM IS FULL (2/2 PLAYERS)"), Amber);
                        }
                        else if (!IsCrossServerMode(env.room.mode) && !string.IsNullOrEmpty(env.room.serverCode) &&
                            !string.Equals(env.room.serverCode, MyServerCode(), StringComparison.OrdinalIgnoreCase))
                        {
                            string leaveUrl = CloudSyncClient.BaseUrl + "/api/rooms/" + UnityWebRequest.EscapeURL(env.room.code) + "/leave";
                            string leaveBody = $"{{\"playerId\":\"{EscapeJson(CloudSyncClient.PlayerId)}\"}}";
                            using (var leaveReq = PostJson(leaveUrl, leaveBody))
                                yield return leaveReq.SendWebRequest();
                            currentRoom = null;
                            activeRoomCode = "";
                            ShowNotice(GundamGame.Loc.Error("ROOM_SERVER_MISMATCH"), Amber);
                        }
                        else
                        {
                            currentRoom = env.room;
                            activeRoomCode = env.room.code;
                            ShowNotice($"JOINED ONLINE ROOM {activeRoomCode}!", Green);
                        }
                    }
                }
                else
                {
                    string err = ExtractError(req.downloadHandler.text, $"Failed to join room {code}");
                    ShowNotice(err.ToUpperInvariant(), Amber);
                }
            }
            busy = false;
            RefreshUi();
        }

        IEnumerator FetchRoomRoutine(string code)
        {
            string url = CloudSyncClient.BaseUrl + "/api/rooms/" + UnityWebRequest.EscapeURL(code);
            using (var req = UnityWebRequest.Get(url))
            {
                req.timeout = 6;
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    var env = JsonUtility.FromJson<RoomEnvelope>(req.downloadHandler.text);
                    if (env != null && env.room != null)
                    {
                        currentRoom = env.room;
                        activeRoomCode = env.room.code;
                        if (string.Equals(currentRoom.status, "deployed", StringComparison.OrdinalIgnoreCase) &&
                            currentRoom.hostPlayerId != CloudSyncClient.PlayerId)
                        {
                            TryLaunchAsGuest(currentRoom);
                            yield break;
                        }
                    }
                }
                else if (req.responseCode == 404)
                {
                    currentRoom = null;
                    activeRoomCode = "";
                }
            }
            RefreshUi();
        }

        IEnumerator FetchOpenRoomsRoutine()
        {
            string mySrv = MyServerCode();
            string url = CloudSyncClient.BaseUrl + "/api/rooms?mode=" + UnityWebRequest.EscapeURL(currentMode)
                       + "&serverCode=" + UnityWebRequest.EscapeURL(mySrv);
            using (var req = UnityWebRequest.Get(url))
            {
                req.timeout = 6;
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    var env = JsonUtility.FromJson<RoomListEnvelope>(req.downloadHandler.text);
                    var rooms = env != null && env.rooms != null ? env.rooms : Array.Empty<RoomDto>();
                    bool vi = VietnameseLocalizer.IsVietnamese;
                    int shown = 0;
                    for (int i = 0; i < rooms.Length && shown < publicRoomBtns.Length; i++)
                    {
                        var r = rooms[i];
                        if (r.status == "deployed") continue;
                        if (!string.IsNullOrEmpty(r.mode) && !string.IsNullOrEmpty(currentMode) &&
                            !string.Equals(r.mode, currentMode, StringComparison.OrdinalIgnoreCase))
                            continue;
                        bool cross = r.crossServer || IsCrossServerMode(r.mode);
                        string rSrv = string.IsNullOrEmpty(r.serverCode) ? "S1" : r.serverCode.ToUpperInvariant();
                        if (!cross && !string.Equals(rSrv, mySrv, StringComparison.OrdinalIgnoreCase))
                            continue;
                        publicRoomCodes[shown] = r.code;
                        int cap = RoomCap(r);
                        bool full = r.playerCount >= cap;
                        publicRoomBtns[shown].interactable = !full;
                        string srvTag = cross
                            ? (vi ? $"{rSrv} · LIÊN SV" : $"{rSrv} · X-SRV")
                            : rSrv;
                        string stageTag = IsPvpMode(r.mode)
                            ? $" · {PvpMapDisplayName(r.stageId).ToUpperInvariant()}"
                            : (IsStageBound(r.mode) && !string.IsNullOrEmpty(r.stageId) ? $" {r.stageId}" : "");
                        publicRoomLabels[shown].text = $"[{r.code}]  [{srvTag}]{stageTag}  ·  {Mathf.Min(r.playerCount, cap)}/{cap}  {(full ? (vi ? "(ĐẦY)" : "(FULL)") : (vi ? "→ BẤM ĐỂ VÀO" : "→ JOIN"))}";
                        shown++;
                    }
                    string modeShort = currentMode == "PVP ARENA"
                        ? (vi ? $"PVP 1V1 ({mySrv})" : $"PVP ({mySrv})")
                        : (IsCrossServerMode(currentMode) ? (vi ? "ĐÁNH BOSS LIÊN SERVER" : "CROSS-SERVER BOSS") : (vi ? $"VƯỢT ẢI ({mySrv})" : $"CAMPAIGN ({mySrv})"));
                    for (int i = shown; i < publicRoomBtns.Length; i++)
                    {
                        publicRoomCodes[i] = "";
                        publicRoomBtns[i].interactable = false;
                        publicRoomLabels[i].text = i == 0
                            ? (vi ? $"Chưa có phòng {modeShort} — nhấn TẠO PHÒNG ở trên" : $"No open {modeShort} rooms — click CREATE ROOM above")
                            : "—";
                    }
                }
                else
                {
                    for (int i = 0; i < publicRoomBtns.Length; i++)
                    {
                        publicRoomCodes[i] = "";
                        publicRoomBtns[i].interactable = false;
                        publicRoomLabels[i].text = i == 0 ? "Cannot connect — check your connection" : "—";
                    }
                }
            }
        }

        IEnumerator ToggleReadyRoutine()
        {
            if (busy || currentRoom == null) yield break;
            bool curReady = true;
            if (currentRoom.members != null)
                foreach (var m in currentRoom.members)
                    if (m.playerId == CloudSyncClient.PlayerId) curReady = m.ready;

            busy = true;
            string url = CloudSyncClient.BaseUrl + "/api/rooms/" + UnityWebRequest.EscapeURL(activeRoomCode) + "/ready";
            string body = $"{{\"playerId\":\"{EscapeJson(CloudSyncClient.PlayerId)}\",\"ready\":{(!curReady ? "true" : "false")}}}";
            using (var req = PostJson(url, body))
            {
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    var env = JsonUtility.FromJson<RoomEnvelope>(req.downloadHandler.text);
                    if (env != null && env.room != null) currentRoom = env.room;
                }
            }
            busy = false;
            RefreshUi();
        }

        IEnumerator LeaveRoomRoutine()
        {
            if (busy || string.IsNullOrEmpty(activeRoomCode)) yield break;
            busy = true;
            string url = CloudSyncClient.BaseUrl + "/api/rooms/" + UnityWebRequest.EscapeURL(activeRoomCode) + "/leave";
            string body = $"{{\"playerId\":\"{EscapeJson(CloudSyncClient.PlayerId)}\"}}";
            using (var req = PostJson(url, body))
            {
                yield return req.SendWebRequest();
            }
            currentRoom = null;
            activeRoomCode = "";
            busy = false;
            ShowNotice("Left online room.", Muted);
            RefreshUi();
            StartCoroutine(FetchOpenRoomsRoutine());
        }

        IEnumerator LaunchRoomRoutine(bool triggerCallback)
        {
            if (busy || string.IsNullOrEmpty(activeRoomCode)) yield break;
            if (currentRoom == null || currentRoom.members == null || currentRoom.members.Length < 2)
            {
                ShowNotice(VietnameseLocalizer.IsVietnamese
                    ? "Chưa có đối thủ/đồng đội vào phòng (cần ≥ 2 người)!"
                    : "Need at least 2 players in the room to launch!", Amber);
                RefreshUi();
                yield break;
            }
            busy = true;
            string url = CloudSyncClient.BaseUrl + "/api/rooms/" + UnityWebRequest.EscapeURL(activeRoomCode) + "/launch";
            string body = $"{{\"playerId\":\"{EscapeJson(CloudSyncClient.PlayerId)}\"}}";
            using (var req = PostJson(url, body))
            {
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    busy = false;
                    ShowNotice(ExtractError(req.downloadHandler.text, VietnameseLocalizer.IsVietnamese
                        ? "Không thể bắt đầu trận (cần tối thiểu 2 người trong phòng)."
                        : "Cannot launch match (need at least 2 players)."), Amber);
                    RefreshUi();
                    yield break;
                }
            }
            int sqCount = ActivePlayerCount;
            string code = activeRoomCode;
            LastLaunchedRoom = currentRoom;
            currentRoom = null;
            activeRoomCode = "";
            SortieSession.OnlineRoomCode = code;
            SortieSession.OnlineSquadCount = sqCount;
            busy = false;
            if (triggerCallback)
            {
                Close();
                launchCallback?.Invoke();
            }
        }

        static UnityWebRequest PostJson(string url, string json)
        {
            var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST);
            req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            if(!string.IsNullOrEmpty(CloudSyncClient.AuthToken))req.SetRequestHeader("Authorization","Bearer "+CloudSyncClient.AuthToken);
            req.timeout = 8;
            return req;
        }

        static string ExtractError(string body, string fallback)
        {
            try
            {
                var env = JsonUtility.FromJson<RoomEnvelope>(body);
                if (env != null && (!string.IsNullOrEmpty(env.errorCode) || !string.IsNullOrEmpty(env.detail)))
                {
                    string code = !string.IsNullOrEmpty(env.errorCode) ? env.errorCode : env.detail;
                    return GundamGame.Loc.Error(code, env.detail);
                }
            }
            catch { }
            return fallback;
        }

        static string FormatUnit(string id) => id == "StrikeRouge" ? "STRIKE ROUGE OOTORI" : id == "Extreme" ? "EXTREME GUNDAM (ONEX)" : "UNICORN GUNDAM";

        static string EscapeJson(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", " ").Replace("\r", " ");
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        TMP_Text MakeText(string name, string value, Transform parent, float x, float y, float w, float h, float size, Color color)
        {
            return ProgressionUi.Text(name, value, parent, font, x, y, w, h, size, color);
        }

        Button MakeButton(string name, string label, Transform parent, float x, float y, float w, float h, UnityEngine.Events.UnityAction action, Color fill, Color border)
        {
            var s = ProgressionUi.Shape(name, parent, x, y, w, h, fill, border);
            s.geometry = LobbyShape.Geometry.Panel;
            s.cut = 10f;
            s.thickness = 1.2f;
            s.raycastTarget = true;
            var b = s.gameObject.AddComponent<Button>();
            b.targetGraphic = s;
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(action);
            var hover = s.gameObject.AddComponent<LobbyHover>();
            hover.surface = s;
            hover.normal = fill;
            hover.hover = new Color(Mathf.Min(1f, fill.r + .06f), Mathf.Min(1f, fill.g + .16f), Mathf.Min(1f, fill.b + .22f), 1f);
            hover.pressed = new Color(Mathf.Min(1f, fill.r + .10f), Mathf.Min(1f, fill.g + .24f), Mathf.Min(1f, fill.b + .32f), 1f);
            var t = MakeText("Label", label, s.transform, 12, 0, w - 24, h, 19, Color.white);
            t.alignment = TextAlignmentOptions.Center;
            t.enableAutoSizing = false;
            return b;
        }

        TMP_InputField MakeInput(string name, string placeholder, Transform parent, float x, float y, float w, float h)
        {
            var box = ProgressionUi.Shape(name, parent, x, y, w, h, new Color(.016f, .048f, .072f, .98f), new Color(.16f, .44f, .56f, .9f));
            box.geometry = LobbyShape.Geometry.Panel;
            box.cut = 8f;
            box.thickness = 1.2f;
            box.raycastTarget = true;

            var vp = ProgressionUi.Rect("Text Area", box.transform, 14, 4, w - 28, h - 8);
            vp.gameObject.AddComponent<RectMask2D>();
            var ph = MakeText("Placeholder", placeholder, vp, 0, 0, w - 28, h - 8, 18, new Color(.40f, .54f, .62f));
            ph.alignment = TextAlignmentOptions.MidlineLeft;
            ph.enableAutoSizing = false;
            var txt = MakeText("Text", "", vp, 0, 0, w - 28, h - 8, 22, Color.white);
            txt.alignment = TextAlignmentOptions.MidlineLeft;
            txt.enableAutoSizing = false;

            var field = box.gameObject.AddComponent<TMP_InputField>();
            field.textViewport = vp;
            field.textComponent = txt;
            field.placeholder = ph;
            field.characterLimit = 8;
            field.characterValidation = TMP_InputField.CharacterValidation.Alphanumeric;
            field.onValueChanged.AddListener(v =>
            {
                string up = v.ToUpperInvariant();
                if (up != v) field.text = up;
            });
            return field;
        }
    }
}
