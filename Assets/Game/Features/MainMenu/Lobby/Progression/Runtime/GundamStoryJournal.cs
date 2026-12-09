using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace GundamLobby
{
    [DefaultExecutionOrder(490)]
    public sealed class GundamStoryJournal : MonoBehaviour
    {
        public HomeLobbyDashboard dashboard;
        public Sprite unicornScrollSprite;
        public Sprite strikeRougeScrollSprite;

        static GundamStoryJournal instance;
        static int closedFrame = -1;
        const int PreviewLayer = 30;
        static readonly Vector3 StageOrigin = new Vector3(3500f, 0f, 0f);

        public static bool IsOpen => instance && instance.root && instance.root.activeSelf;
        public static bool BlocksInput => IsOpen || closedFrame == Time.frameCount;

        struct JournalEntry
        {
            public string id;
            public string listName;
            public string title;
            public string subtitle;
            public string sealCode;
            public string poem;
            public string quote;
            public string[] paragraphs;
            public bool classified;
        }

        static readonly JournalEntry[] Entries =
        {
            new JournalEntry
            {
                id = "Unicorn",
                listName = "Unicorn Gundam",
                title = "UNICORN GUNDAM",
                subtitle = "RX-0  ·  HẠNG HOÀN HẢO [PG]  ·  CÔNG THỦ TOÀN DIỆN",
                sealCode = "RX-0  //  KHUNG PSYCHO-FRAME",
                poem =
                    "Giữa sương bạc lạnh, độc giác kiêu hãnh rạch màn đêm im lặng,\n" +
                    "Ẩn mình trong lớp giáp trắng thuần khiết, đợi tia lửa đồng điệu.\n" +
                    "Khi mạch đỏ rực thức tỉnh từ lõi Psycho-Frame sâu thẳm,\n" +
                    "Không pháo đài sắt thép nào đứng vững trước luồng sáng ấy.",
                quote = "\"Dẫu vậy... nếu vẫn còn con đường hướng tới khả năng mới, tôi sẽ mở lối.\"",
                paragraphs = new[]
                {
                    "Được chế tạo bí mật bởi Anaheim Electronics thuộc Dự án UC, RX-0 Unicorn Gundam chưa bao giờ được thiết kế như một cỗ máy tiền tuyến thông thường. Toàn bộ khung xương bên trong được đúc bằng hợp kim Psycho-Frame — mạng lưới phát quang có khả năng đọc ý niệm của phi công ngay trước khi tay chạm cần điều khiển.",
                    "Ở trạng thái Unicorn Mode, cỗ máy khoác lớp giáp trắng nguyên khối trầm tĩnh, che giấu sức mạnh thật sau chiếc sừng duy nhất. Trang bị súng Twin Vulcan và pháo Beam Magnum uy lực, Unicorn giữ vững chiến tuyến với độ chính xác tuyệt đối, bắn ra luồng hạt nén xuyên phá giáp địch chỉ bằng dư chấn.",
                    "Thế nhưng khi chiến trường chạm ngưỡng sinh tử, hệ thống Newtype Destroyer sẽ mở khóa khung giáp. Các tấm giáp tách rời, chiếc sừng tách đôi thành cánh V-fin mạ vàng và ánh sáng đỏ thẫm bừng cháy khắp thân máy. Đóng quân với vai trò Đơn vị Tiên phong 01 tại Khu vực 07, Unicorn là trụ cột bất khuất của đội hình chỉ huy."
                }
            },
            new JournalEntry
            {
                id = "StrikeRouge",
                listName = "Strike Rouge Ootori",
                title = "STRIKE ROUGE OOTORI",
                subtitle = "MBF-02  ·  HẠNG THỰC CHIẾN [RG]  ·  ĐỘT KÍCH TẦM XA",
                sealCode = "MBF-02  //  GÓI CÁNH OOTORI",
                poem =
                    "Sinh ra từ tàn tro dưới bầu trời bất khuất của Liên minh Orb,\n" +
                    "Đôi cánh đỏ thẫm xé gió lao vút nơi chiến kỳ tung bay.\n" +
                    "Trước khi tiếng sấm vang rền, loạt tên lửa đã định đoạt chiến trường,\n" +
                    "Tia chớp hồng rực mà không lớp giáp nặng nào kịp chống đỡ.",
                quote = "\"Nếu đôi cánh này vẫn còn bảo vệ được chiến tuyến, tôi quyết không lùi bước.\"",
                paragraphs = new[]
                {
                    "Được các kỹ sư Morgenroete thuộc Liên minh Orb tái thiết từ khung Strike Gundam thu hồi, MBF-02 Strike Rouge tích hợp bộ khuếch đại năng lượng công suất cao Power Extender. Dòng điện áp tăng vọt đã biến lớp giáp Variable Phase Shift thành sắc đỏ hồng rực rỡ — biểu tượng của ý chí kiên định giữa bầu trời tuyệt vọng.",
                    "Kết hợp cùng gói trang bị đa nhiệm Ootori Striker Pack, Strike Rouge vượt xa giới hạn của các cỗ máy đơn nhiệm. Cánh đẩy khí động học mang lại tốc độ vượt trội trong thứ tự hành động, trong khi pháo ray gắn lưng, dàn tên lửa dẫn đường và Đại Đao Chống Chiến Hạm giúp phá tan đội hình thiết giáp từ xa trước khi lao vào kết liễu.",
                    "Được biên chế làm Đơn vị Trinh sát Cơ động & Hỏa lực 02 tại Khu vực 07, Strike Rouge chuyên săn lùng điểm yếu phòng ngự của địch. Nếu Unicorn trực diện chịu đựng cơn bão hỏa lực, thì Strike Rouge lao đi trước cơn bão — khóa mục tiêu bằng V-Fin Pulse và phá vỡ giáp địch trước khi chúng kịp nâng khiên."
                }
            },
            new JournalEntry { id = "locked_1", listName = "? ? ?", title = "HỒ SƠ BẢO MẬT", subtitle = "KHO LƯU TRỮ KHU 07  ·  MỤC 03", sealCode = "DỮ LIỆU NIÊM PHONG", classified = true },
            new JournalEntry { id = "locked_2", listName = "? ? ?", title = "HỒ SƠ BẢO MẬT", subtitle = "KHO LƯU TRỮ KHU 07  ·  MỤC 04", sealCode = "DỮ LIỆU NIÊM PHONG", classified = true },
            new JournalEntry { id = "locked_3", listName = "? ? ?", title = "HỒ SƠ BẢO MẬT", subtitle = "KHO LƯU TRỮ KHU 07  ·  MỤC 05", sealCode = "DỮ LIỆU NIÊM PHONG", classified = true },
            new JournalEntry { id = "locked_4", listName = "? ? ?", title = "HỒ SƠ BẢO MẬT", subtitle = "KHO LƯU TRỮ KHU 07  ·  MỤC 06", sealCode = "DỮ LIỆU NIÊM PHONG", classified = true }
        };

        // UI references
        GameObject root;
        TMP_FontAsset font;
        readonly Button[] listButtons = new Button[Entries.Length];
        readonly LobbyShape[] listShapes = new LobbyShape[Entries.Length];
        readonly LobbyShape[] listAccents = new LobbyShape[Entries.Length];
        readonly TMP_Text[] listLabels = new TMP_Text[Entries.Length];

        RectTransform bioColumn;
        TMP_Text titleLabel, subtitleLabel, poemLabel, quoteLabel, bodyLabel;
        RectTransform bioContent;
        ScrollRect bioScroll;
        Button expandButton, actionButton;
        TMP_Text expandLabel, actionLabel, statusNotice;

        RectTransform previewGroup;
        RawImage previewDisplay;
        GameObject classifiedOverlay;
        TMP_Text stageCaptionLabel, dragHintLabel;

        // 3D floating Gundam stage
        GameObject stageRoot;
        Transform hoverPivot;
        Camera stageCamera;
        RenderTexture stageTexture;
        GameObject spawnedUnit;
        string spawnedUnitId;
        float dragYaw;
        float hoverTime;

        int selectedIndex;
        bool expanded;
        int lastVersion = -1;
        float noticeUntil;

        // Laboratory Cyan & Deep Navy Palette
        static readonly Color LabCyan = new Color(.125f, .785f, .965f, 1f);
        static readonly Color LabBrightCyan = new Color(.44f, .90f, 1f, 1f);
        static readonly Color LabMuted = new Color(.51f, .67f, .76f, 1f);
        static readonly Color PoemColor = new Color(.60f, .78f, .87f, 1f);
        static readonly Color QuoteColor = new Color(.95f, .99f, 1f, 1f);
        static readonly Color BodyColor = new Color(.80f, .89f, .93f, 1f);
        static readonly Color ActiveRowFill = new Color(.035f, .29f, .40f, .96f);
        static readonly Color IdleRowFill = new Color(.035f, .095f, .14f, .88f);
        static readonly Color LockedRowFill = new Color(.025f, .065f, .10f, .68f);

        public static GundamStoryJournal For(HomeLobbyDashboard d)
        {
            if (!instance)
            {
                instance = FindFirstObjectByType<GundamStoryJournal>(FindObjectsInactive.Include);
                if (!instance && d)
                    instance = d.gameObject.AddComponent<GundamStoryJournal>();
            }
            if (instance && d) instance.dashboard = d;
            return instance;
        }

        void Awake()
        {
            instance = this;
            if (!dashboard) dashboard = FindFirstObjectByType<HomeLobbyDashboard>(FindObjectsInactive.Include);
        }

        void OnDestroy()
        {
            DestroyStage();
        }

        public void Open(string unitId = null)
        {
            if (!dashboard) dashboard = FindFirstObjectByType<HomeLobbyDashboard>(FindObjectsInactive.Include);
            BuildUi();
            EnsureStage();
            string targetId = string.IsNullOrEmpty(unitId)
                ? (dashboard && dashboard.ActiveUnit != null ? dashboard.ActiveUnit.id : "Unicorn")
                : unitId;
            int idx = Array.FindIndex(Entries, e => e.id == targetId);
            selectedIndex = idx >= 0 ? idx : 0;
            expanded = false;
            dragYaw = 0f;
            hoverTime = 0f;
            stageRoot.SetActive(true);
            root.SetActive(true);
            Render();
        }

        public void Close()
        {
            if (!root || !root.activeSelf) return;
            root.SetActive(false);
            if (stageRoot) stageRoot.SetActive(false);
            expanded = false;
            closedFrame = Time.frameCount;
        }

        public void RotatePreview(float deltaDegrees)
        {
            dragYaw += deltaDegrees;
        }

        void BuildUi()
        {
            if (root) return;
            font = AuthSession.FindVietnameseFont(dashboard && dashboard.unitLabel ? dashboard.unitLabel.font : null);

            root = new GameObject("Gundam Story Journal", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 290;

            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;

            // Full-screen Laboratory deep orbital navy backdrop
            var bg = ProgressionUi.Shape("Journal Backdrop", root.transform, 0, 0, 1920, 1080, new Color(.018f, .048f, .078f, .99f), Color.clear);
            bg.geometry = LobbyShape.Geometry.Box;
            bg.raycastTarget = true;
            Stretch(bg.rectTransform);

            // Subtle cyan top accent trim
            var topLine = ProgressionUi.Shape("Top Trim", root.transform, 0, 0, 1920, 3, new Color(.125f, .785f, .965f, .65f), Color.clear);
            topLine.geometry = LobbyShape.Geometry.Box;

            // Left sidebar panel in Laboratory navy
            var sideBg = ProgressionUi.Shape("Sidebar Backdrop", root.transform, 0, 0, 404, 1080, new Color(.024f, .064f, .102f, .96f), Color.clear);
            sideBg.geometry = LobbyShape.Geometry.Box;

            var sideRule = ProgressionUi.Shape("Sidebar Divider", root.transform, 404, 56, 1, 968, new Color(.125f, .785f, .965f, .32f), Color.clear);
            sideRule.geometry = LobbyShape.Geometry.Box;

            // Left column: Portraits header + entry list
            var header = MakeText("Portraits Heading", "HỒ SƠ GUNDAM", root.transform, 42, 74, 320, 46, 34, Color.white);
            header.enableAutoSizing = false;
            var subHeader = MakeText("Archives Sub", "BIÊN NIÊN SỬ GUNDAM  ·  KHU 07", root.transform, 44, 122, 324, 22, 14, LabCyan);
            subHeader.enableAutoSizing = false;
            var leftRule = ProgressionUi.Shape("Left Rule", root.transform, 42, 154, 328, 1, new Color(.125f, .785f, .965f, .38f), Color.clear);
            leftRule.geometry = LobbyShape.Geometry.Box;

            for (int i = 0; i < Entries.Length; i++)
            {
                int idx = i;
                float y = 176 + i * 58;
                var rowShape = ProgressionUi.Shape("Entry " + i, root.transform, 32, y, 344, 48, IdleRowFill, new Color(.12f, .30f, .38f, .55f));
                rowShape.geometry = LobbyShape.Geometry.Panel;
                rowShape.cut = 8;
                rowShape.thickness = 1f;
                rowShape.raycastTarget = true;

                var accent = ProgressionUi.Shape("Accent", rowShape.transform, 0, 0, 5, 48, LabCyan, Color.clear);
                accent.geometry = LobbyShape.Geometry.Box;

                var btn = rowShape.gameObject.AddComponent<Button>();
                btn.targetGraphic = rowShape;
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => SelectEntry(idx));

                var lbl = MakeText("Label", Entries[i].listName, rowShape.transform, 22, 0, 302, 48, 22, BodyColor);
                lbl.alignment = TextAlignmentOptions.MidlineLeft;
                lbl.enableAutoSizing = false;

                listButtons[i] = btn;
                listShapes[i] = rowShape;
                listAccents[i] = accent;
                listLabels[i] = lbl;
            }

            var navHint = MakeText("Nav Hint", "W / S  HOẶC  NHẤN ĐỂ CHỌN HỒ SƠ", root.transform, 42, 1038, 330, 26, 14, LabMuted);
            navHint.enableAutoSizing = false;

            // Center column: Biography
            bioColumn = ProgressionUi.Rect("Biography Column", root.transform, 456, 114, 624, 880);
            titleLabel = MakeText("Character Title", "", bioColumn, 0, 0, 624, 52, 42, LabBrightCyan);
            titleLabel.enableAutoSizing = false;

            subtitleLabel = MakeText("Character Subtitle", "", bioColumn, 2, 54, 620, 24, 15, LabCyan);
            subtitleLabel.enableAutoSizing = false;

            var titleRule = ProgressionUi.Shape("Title Rule", bioColumn, 0, 88, 624, 1, new Color(.125f, .785f, .965f, .52f), Color.clear);
            titleRule.geometry = LobbyShape.Geometry.Box;
            titleRule.rectTransform.anchorMin = new Vector2(0, 1);
            titleRule.rectTransform.anchorMax = new Vector2(1, 1);
            titleRule.rectTransform.sizeDelta = new Vector2(0, 1);

            // Scrollable chronicle viewport
            var scrollArea = ProgressionUi.Rect("Chronicle Scroll", bioColumn, 0, 108, 624, 676);
            scrollArea.anchorMin = new Vector2(0, 1);
            scrollArea.anchorMax = new Vector2(1, 1);
            scrollArea.sizeDelta = new Vector2(0, 676);
            bioScroll = scrollArea.gameObject.AddComponent<ScrollRect>();
            bioScroll.horizontal = false;
            bioScroll.vertical = true;
            bioScroll.scrollSensitivity = 36f;
            bioScroll.movementType = ScrollRect.MovementType.Clamped;

            var viewport = ProgressionUi.Rect("Viewport", scrollArea, 0, 0, 624, 676);
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            var vpHit = viewport.gameObject.AddComponent<Image>();
            vpHit.color = Color.clear;

            bioContent = ProgressionUi.Rect("Content", viewport, 0, 0, 608, 900);
            bioContent.anchorMin = new Vector2(0, 1);
            bioContent.anchorMax = new Vector2(1, 1);
            bioContent.pivot = new Vector2(0, 1);
            bioContent.sizeDelta = new Vector2(-12, 900);
            bioScroll.viewport = viewport;
            bioScroll.content = bioContent;

            poemLabel = MakeWrapped("Poem", bioContent, 0, 6, 21, PoemColor, FontStyles.Italic, 7f);
            quoteLabel = MakeWrapped("Quote", bioContent, 0, 170, 22, QuoteColor, FontStyles.Bold, 5f);
            bodyLabel = MakeWrapped("Body", bioContent, 0, 260, 20, BodyColor, FontStyles.Normal, 8f);

            // Bottom row under biography: Expand + Set Active / Unlock
            expandButton = MakeJournalButton("Expand Button", "MỞ RỘNG", bioColumn, 0, 804, 166, 38, ToggleExpand,
                new Color(.025f, .095f, .145f, .95f), new Color(.14f, .44f, .56f, .88f));
            expandLabel = expandButton.GetComponentInChildren<TMP_Text>();

            actionButton = MakeJournalButton("Action Button", "CHỌN DÙNG TẠI SẢNH", bioColumn, 184, 804, 244, 38, PerformUnitAction,
                new Color(.035f, .34f, .47f, .96f), LabCyan);
            actionLabel = actionButton.GetComponentInChildren<TMP_Text>();

            statusNotice = MakeText("Journal Notice", "", bioColumn, 0, 852, 624, 26, 16, LabBrightCyan);
            statusNotice.enableAutoSizing = false;

            // Right column: Large frameless floating 3D Gundam display (no box border, no pedestal)
            previewGroup = ProgressionUi.Rect("Holographic Gundam Display", root.transform, 1068, 8, 840, 1024);

            // Live transparent 3D RenderTexture viewport with drag-to-rotate
            var rawRt = ProgressionUi.Rect("3D Hover Viewport", previewGroup, 0, 0, 840, 996);
            previewDisplay = rawRt.gameObject.AddComponent<RawImage>();
            previewDisplay.color = Color.white;
            previewDisplay.raycastTarget = true;
            var dragger = rawRt.gameObject.AddComponent<StoryPreviewDrag>();
            dragger.owner = this;

            // Classified overlay for ??? entries
            classifiedOverlay = ProgressionUi.Rect("Classified Seal", previewGroup, 0, 0, 840, 996).gameObject;
            var qMark = MakeText("Question Mark", "? ? ?", classifiedOverlay.transform, 170, 360, 500, 90, 76, new Color(.125f, .785f, .965f, .45f));
            qMark.alignment = TextAlignmentOptions.Center;
            qMark.enableAutoSizing = false;
            var qSub = MakeText("Classified Label", "HỒ SƠ BẢO MẬT  ·  CHƯA GHI NHẬN GUNDAM", classifiedOverlay.transform, 120, 464, 600, 34, 18, new Color(.51f, .67f, .76f, .75f));
            qSub.alignment = TextAlignmentOptions.Center;
            qSub.enableAutoSizing = false;

            // Minimal caption under the floating Gundam (no border box)
            stageCaptionLabel = MakeText("Stage Caption", "", previewGroup, 48, 996, 420, 26, 16, LabBrightCyan);
            stageCaptionLabel.enableAutoSizing = false;
            dragHintLabel = MakeText("Drag Hint", "KÉO CHUỘT ĐỂ XOAY", previewGroup, 536, 996, 256, 26, 14, LabMuted);
            dragHintLabel.alignment = TextAlignmentOptions.MidlineRight;
            dragHintLabel.enableAutoSizing = false;

            // Exact Battle-standard bottom-right Esc BACK button (1680, -1038, 212x33)
            var backShape = ProgressionUi.Shape("Journal Return", root.transform, 1680, 1038, 212, 33,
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
            var backLbl = MakeText("Label", "Esc   QUAY LẠI", backShape.transform, 12, 0, 188, 33, 21, Color.white);
            backLbl.alignment = TextAlignmentOptions.Center;
            backLbl.enableAutoSizing = false;
        }

        void EnsureStage()
        {
            if (stageRoot) return;

            stageRoot = new GameObject("Story 3D Hover Stage");
            stageRoot.transform.position = StageOrigin;

            // RenderTexture matching the 840x996 viewport aspect with transparent background.
            // Keep antiAliasing = 1 so Unity 6 URP RenderGraph does not fail with a bindMS resolve error.
            stageTexture = new RenderTexture(1080, 1280, 24, RenderTextureFormat.ARGB32);
            stageTexture.antiAliasing = 1;
            stageTexture.Create();
            if (previewDisplay) previewDisplay.texture = stageTexture;

            // Dedicated URP camera framed very large on the floating Gundam (transparent background)
            var camGo = new GameObject("Story Hover Camera");
            camGo.transform.SetParent(stageRoot.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 4.35f, -11.4f);
            camGo.transform.LookAt(StageOrigin + new Vector3(0f, 4.35f, 0f));
            stageCamera = camGo.AddComponent<Camera>();
            stageCamera.clearFlags = CameraClearFlags.SolidColor;
            stageCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            stageCamera.fieldOfView = 42f;
            stageCamera.nearClipPlane = .3f;
            stageCamera.farClipPlane = 80f;
            stageCamera.allowMSAA = false;
            stageCamera.allowHDR = false;
            stageCamera.cullingMask = 1 << PreviewLayer;
            stageCamera.targetTexture = stageTexture;
            var urp = camGo.AddComponent<UniversalAdditionalCameraData>();
            urp.renderType = CameraRenderType.Base;
            urp.renderPostProcessing = false;
            urp.antialiasing = AntialiasingMode.None;
            urp.requiresColorOption = CameraOverrideOption.Off;
            urp.requiresDepthOption = CameraOverrideOption.Off;

            // Studio 3-point sci-fi lighting on Layer 30 (clean, balanced, no harsh blue wash)
            AddSpotLight("Key Light", new Vector3(-4.5f, 10.0f, -7.5f), new Vector3(0f, 3.8f, 0f), new Color(.94f, .97f, 1f), 46f, 60f);
            AddSpotLight("Rim Light", new Vector3(5.4f, 7.6f, 5.2f), new Vector3(0f, 4.0f, 0f), new Color(.25f, .86f, 1f), 28f, 62f);
            AddPointLight("Soft Under Fill", new Vector3(0f, 0.6f, -2.5f), new Color(.30f, .78f, 1f), 7f, 12f);
            AddPointLight("Front Fill Light", new Vector3(3.0f, 4.0f, -6.8f), new Color(.80f, .90f, 1f), 11f, 18f);

            // Hover pivot for the large floating 3D Gundam (no pedestal)
            var pivotGo = new GameObject("Hover Pivot");
            pivotGo.transform.SetParent(stageRoot.transform, false);
            hoverPivot = pivotGo.transform;
            pivotGo.transform.localPosition = new Vector3(0f, 0.50f, 0f);
        }

        void AddSpotLight(string name, Vector3 localPos, Vector3 lookTarget, Color color, float intensity, float angle)
        {
            var go = new GameObject(name);
            go.transform.SetParent(stageRoot.transform, false);
            go.transform.localPosition = localPos;
            go.transform.LookAt(StageOrigin + lookTarget);
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            l.color = color;
            l.intensity = intensity;
            l.range = 32f;
            l.spotAngle = angle;
            l.cullingMask = 1 << PreviewLayer;
        }

        void AddPointLight(string name, Vector3 localPos, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(stageRoot.transform, false);
            go.transform.localPosition = localPos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.cullingMask = 1 << PreviewLayer;
        }

        void SpawnPreviewGundam(string unitId)
        {
            EnsureStage();
            if (spawnedUnit && spawnedUnitId == unitId)
            {
                spawnedUnit.SetActive(true);
                return;
            }
            if (spawnedUnit)
            {
                spawnedUnit.SetActive(false);
                Destroy(spawnedUnit);
                spawnedUnit = null;
                spawnedUnitId = null;
            }
            if (string.IsNullOrEmpty(unitId) || !dashboard || !dashboard.striker || !dashboard.striker.catalog) return;

            var def = dashboard.striker.catalog.units.FirstOrDefault(u => u.id == unitId);
            if (def == null || !def.prefab) return;

            Quaternion savedRot = hoverPivot.localRotation;
            hoverPivot.localRotation = Quaternion.identity;

            spawnedUnit = Instantiate(def.prefab, hoverPivot);
            spawnedUnit.name = "Story Floating Gundam / " + unitId;
            spawnedUnit.transform.localPosition = Vector3.zero;
            spawnedUnit.transform.localRotation = Quaternion.identity;
            float unitScale = unitId == "StrikeRouge" ? 1.06f : .92f;
            spawnedUnit.transform.localScale = Vector3.one * unitScale;
            spawnedUnitId = unitId;

            foreach (var t in spawnedUnit.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = PreviewLayer;
            foreach (var col in spawnedUnit.GetComponentsInChildren<Collider>(true))
                col.enabled = false;

            var renderers = spawnedUnit.GetComponentsInChildren<Renderer>()
                .Where(r => !(r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) && !r.GetComponentInParent<PartAddon>())
                .ToArray();
            if (renderers.Length > 0)
            {
                Bounds b = renderers[0].bounds;
                foreach (var r in renderers) b.Encapsulate(r.bounds);
                // Center horizontally and align vertical center to the camera look height (localY = 3.85 => worldY = 4.35).
                Vector3 localCenter = hoverPivot.InverseTransformPoint(b.center);
                spawnedUnit.transform.localPosition += new Vector3(-localCenter.x, 3.85f - localCenter.y, -localCenter.z);
            }

            hoverPivot.localRotation = savedRot;

            if (PlayerProgress.OwnsGundam(unitId))
            {
                var skin = spawnedUnit.AddComponent<GundamSkinBinding>();
                skin.unitId = unitId;
            }
        }

        void DestroyStage()
        {
            if (stageCamera) stageCamera.targetTexture = null;
            if (previewDisplay) previewDisplay.texture = null;
            if (stageTexture)
            {
                stageTexture.Release();
                Destroy(stageTexture);
                stageTexture = null;
            }
            if (stageRoot)
            {
                Destroy(stageRoot);
                stageRoot = null;
            }
            spawnedUnit = null;
            spawnedUnitId = null;
        }

        void SelectEntry(int index)
        {
            if (index < 0 || index >= Entries.Length) return;
            selectedIndex = index;
            dragYaw = 0f;
            if (bioScroll) bioScroll.verticalNormalizedPosition = 1f;
            Render();
        }

        void ToggleExpand()
        {
            expanded = !expanded;
            Render();
        }

        void PerformUnitAction()
        {
            var entry = Entries[selectedIndex];
            if (entry.classified || !dashboard) return;
            if (PlayerProgress.OwnsGundam(entry.id))
            {
                if (dashboard.striker && dashboard.striker.EquipUnitById(entry.id))
                {
                    dashboard.Refresh();
                    ShowNotice("ĐÃ CHUYỂN GUNDAM XUẤT KÍCH SANG " + entry.title);
                    Render();
                }
            }
            else
            {
                Close();
                dashboard.Shop();
            }
        }

        void ShowNotice(string text)
        {
            if (!statusNotice) return;
            statusNotice.text = text ?? "";
            noticeUntil = Time.unscaledTime + 3.0f;
        }

        void Render()
        {
            lastVersion = PlayerProgress.Version;
            var entry = Entries[selectedIndex];

            // Update left list styling in Lab Cyan theme
            for (int i = 0; i < Entries.Length; i++)
            {
                bool sel = i == selectedIndex;
                bool cls = Entries[i].classified;
                listShapes[i].color = sel ? ActiveRowFill : cls ? LockedRowFill : IdleRowFill;
                listShapes[i].border = sel ? LabCyan : new Color(.14f, .34f, .44f, cls ? .22f : .52f);
                listShapes[i].SetVerticesDirty();
                listAccents[i].gameObject.SetActive(sel);
                listLabels[i].color = sel ? Color.white : cls ? new Color(.38f, .52f, .60f) : BodyColor;
                listLabels[i].fontStyle = sel ? FontStyles.Bold : FontStyles.Normal;
            }

            // Expand / normal width toggle
            float colWidth = expanded ? 1370f : 624f;
            bioColumn.sizeDelta = new Vector2(colWidth, 880f);
            titleLabel.rectTransform.sizeDelta = new Vector2(colWidth, 52f);
            subtitleLabel.rectTransform.sizeDelta = new Vector2(colWidth - 4f, 24f);
            previewGroup.gameObject.SetActive(!expanded);
            if (stageCamera) stageCamera.enabled = !expanded;
            expandLabel.text = expanded ? "THU GỌN" : "MỞ RỘNG";

            // Fill literary biography
            titleLabel.text = entry.title;
            subtitleLabel.text = entry.subtitle;

            if (entry.classified)
            {
                poemLabel.text = "Chưa có biên niên sử nào được ghi chép cho cỗ máy này.";
                quoteLabel.text = "";
                bodyLabel.text = "Hãy chạm trán hoặc mở khóa thêm các Gundam mới tại Khu vực 07 để giải mã toàn bộ lịch sử tác chiến và hồ sơ 3D.";
            }
            else
            {
                poemLabel.text = entry.poem;
                quoteLabel.text = entry.quote;
                bodyLabel.text = string.Join("\n\n", entry.paragraphs);
            }

            Canvas.ForceUpdateCanvases();
            float textWidth = colWidth - 18f;
            float y = 6f;
            y = PlaceWrapped(poemLabel, textWidth, y, 22f);
            if (!string.IsNullOrEmpty(quoteLabel.text))
                y = PlaceWrapped(quoteLabel, textWidth, y, 24f);
            else
                quoteLabel.gameObject.SetActive(false);
            y = PlaceWrapped(bodyLabel, textWidth, y, 28f);
            bioContent.sizeDelta = new Vector2(-12f, Mathf.Max(676f, y));

            // 3D floating Gundam preview
            if (entry.classified)
            {
                if (spawnedUnit) spawnedUnit.SetActive(false);
                classifiedOverlay.SetActive(true);
                dragHintLabel.gameObject.SetActive(false);
            }
            else
            {
                SpawnPreviewGundam(entry.id);
                classifiedOverlay.SetActive(false);
                dragHintLabel.gameObject.SetActive(true);
            }
            stageCaptionLabel.text = entry.sealCode;

            // Bottom action button
            if (entry.classified)
            {
                actionButton.gameObject.SetActive(false);
            }
            else
            {
                actionButton.gameObject.SetActive(true);
                bool owned = PlayerProgress.OwnsGundam(entry.id);
                string activeId = dashboard && dashboard.ActiveUnit != null ? dashboard.ActiveUnit.id : "";
                if (owned && activeId == entry.id)
                {
                    actionLabel.text = $"ĐANG DÙNG  ·  CẤP {PlayerProgress.UnitLevel(entry.id)}";
                    actionButton.interactable = false;
                }
                else if (owned)
                {
                    actionLabel.text = $"CHỌN DÙNG  ·  CẤP {PlayerProgress.UnitLevel(entry.id)}";
                    actionButton.interactable = true;
                }
                else
                {
                    actionLabel.text = "MỞ KHÓA Ở CỬA HÀNG";
                    actionButton.interactable = true;
                }
            }
        }

        static float PlaceWrapped(TMP_Text tmp, float width, float y, float bottomPadding)
        {
            tmp.gameObject.SetActive(true);
            tmp.rectTransform.anchoredPosition = new Vector2(0, -y);
            tmp.rectTransform.sizeDelta = new Vector2(width, 2000f);
            tmp.ForceMeshUpdate();
            float h = Mathf.Ceil(tmp.GetPreferredValues(tmp.text, width, 2000f).y) + 6f;
            tmp.rectTransform.sizeDelta = new Vector2(width, h);
            return y + h + bottomPadding;
        }

        void Update()
        {
            if (!root || !root.activeSelf) return;
            hoverTime += Time.unscaledDeltaTime;

            // Smooth levitation & aerial poise ("bay bay")
            if (hoverPivot)
            {
                float bobY = 0.50f + Mathf.Sin(hoverTime * 1.85f) * .24f;
                hoverPivot.localPosition = new Vector3(0f, bobY, 0f);
                float pitch = 5.0f + Mathf.Sin(hoverTime * 1.15f) * 2.5f;
                float roll = Mathf.Cos(hoverTime * 1.35f) * 2.3f;
                float yaw = -14f + dragYaw + Mathf.Sin(hoverTime * .52f) * 14f;
                hoverPivot.localRotation = Quaternion.Euler(pitch, yaw, roll);
            }

            if (statusNotice && noticeUntil > 0 && Time.unscaledTime > noticeUntil)
            {
                statusNotice.text = "";
                noticeUntil = 0;
            }
            if (lastVersion != PlayerProgress.Version) Render();
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (expanded) ToggleExpand();
                else Close();
                return;
            }
            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame)
                SelectEntry((selectedIndex - 1 + Entries.Length) % Entries.Length);
            else if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame)
                SelectEntry((selectedIndex + 1) % Entries.Length);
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

        TMP_Text MakeWrapped(string name, Transform parent, float x, float y, float size, Color color, FontStyles style, float lineSpacing)
        {
            var t = ProgressionUi.Rect(name, parent, x, y, 600, 100).gameObject.AddComponent<TextMeshProUGUI>();
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.fontStyle = style;
            t.lineSpacing = lineSpacing;
            t.enableAutoSizing = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.alignment = TextAlignmentOptions.TopLeft;
            t.raycastTarget = false;
            return t;
        }

        Button MakeJournalButton(string name, string label, Transform parent, float x, float y, float w, float h, UnityEngine.Events.UnityAction action, Color fill, Color border)
        {
            var s = ProgressionUi.Shape(name, parent, x, y, w, h, fill, border);
            s.geometry = LobbyShape.Geometry.Panel;
            s.cut = 8f;
            s.thickness = 1f;
            s.raycastTarget = true;
            var b = s.gameObject.AddComponent<Button>();
            b.targetGraphic = s;
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(action);
            var hover = s.gameObject.AddComponent<LobbyHover>();
            hover.surface = s;
            hover.normal = fill;
            hover.hover = new Color(Mathf.Min(1f, fill.r + .06f), Mathf.Min(1f, fill.g + .18f), Mathf.Min(1f, fill.b + .24f), 1f);
            hover.pressed = new Color(Mathf.Min(1f, fill.r + .10f), Mathf.Min(1f, fill.g + .28f), Mathf.Min(1f, fill.b + .36f), 1f);
            var t = MakeText("Label", label, s.transform, 10, 0, w - 20, h, 18, Color.white);
            t.alignment = TextAlignmentOptions.Center;
            t.enableAutoSizing = false;
            return b;
        }
    }

    public sealed class StoryPreviewDrag : MonoBehaviour, IDragHandler
    {
        public GundamStoryJournal owner;
        public void OnDrag(PointerEventData eventData)
        {
            if (owner) owner.RotatePreview(-eventData.delta.x * .35f);
        }
    }
}
