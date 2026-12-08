using System;
using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GundamLobby
{
    /// <summary>
    /// Fullscreen sci-fi Login / Register modal + Post-Registration New Player vs Skip choice overlay.
    /// Runs procedurally on Canvas sortingOrder = 420 without modifying HomeLobby.unity.
    /// </summary>
    public sealed class AuthOverlayUi : MonoBehaviour
    {
        public static AuthOverlayUi Instance { get; private set; }
        public static bool IsBlocking => Instance != null && Instance.root != null && Instance.root.activeSelf;

        static readonly Color Cyan = new Color(0.16f, 0.88f, 1.0f, 1f);
        static readonly Color Gold = new Color(1.0f, 0.84f, 0.29f, 1f);
        static readonly Color Green = new Color(0.26f, 0.92f, 0.64f, 1f);
        static readonly Color ErrorRed = new Color(1.0f, 0.42f, 0.42f, 1f);
        static readonly Color Muted = new Color(0.62f, 0.76f, 0.84f, 1f);
        static readonly Color PanelBg = new Color(0.018f, 0.048f, 0.082f, 0.98f);
        static readonly Color InputBg = new Color(0.010f, 0.028f, 0.050f, 0.98f);

        GameObject root;
        GameObject authPanel;
        GameObject choicePanel;
        TMP_FontAsset font;

        // Auth controls
        Button loginTabBtn, registerTabBtn, submitBtn, rememberBtn, guestBtn, quickTestBtn;
        LobbyShape loginTabShape, registerTabShape, rememberBox;
        TMP_Text rememberCheckMark, submitLabel, statusLabel, modeBadgeLabel;
        TMP_Text commanderLabel, confirmLabel;
        TMP_InputField usernameInput, commanderInput, passwordInput, confirmInput;
        GameObject commanderRow, passwordRow, confirmRow;

        // Onboarding choice controls
        TMP_Text choiceGreeting;
        LobbyShape newPlayerCardShape;

        bool isRegisterMode;
        bool rememberMe = true;
        bool busy;
        float pulseTime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            TrySpawnInCurrentScene();
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            TrySpawnInCurrentScene();
        }

        static void TrySpawnInCurrentScene()
        {
            var dash = FindAnyObjectByType<HomeLobbyDashboard>(FindObjectsInactive.Include);
            if (!dash) return;

            if (AuthSession.TryAuthenticateFromCli())
            {
                TutorialDirector.EnsureForCurrentAccount(dash);
                return;
            }

            if (AuthSession.IsAuthenticated)
            {
                if (AuthSession.NeedsOnboardingChoice)
                {
                    EnsureInstance().OpenOnboardingChoice();
                }
                else
                {
                    TutorialDirector.EnsureForCurrentAccount(dash);
                }
                return;
            }

            EnsureInstance().BeginStartupFlow();
        }

        public static AuthOverlayUi EnsureInstance()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("Auth Overlay UI");
            Instance = go.AddComponent<AuthOverlayUi>();
            return Instance;
        }

        public static void ShowForLogin()
        {
            var ui = EnsureInstance();
            ui.EnsureUiBuilt();
            ui.OpenAuthForm(registerTab: false);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void BeginStartupFlow()
        {
            EnsureUiBuilt();
            OpenAuthForm(registerTab: false);

            if (AuthSession.HasRememberedSession)
            {
                StartCoroutine(AutoLoginRoutine());
            }
        }

        void EnsureUiBuilt()
        {
            if (root != null) return;
            font = AuthSession.FindVietnameseFont();

            root = new GameObject("Auth Overlay Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 420;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var scrim = ProgressionUi.Shape("Auth Scrim", root.transform, 0, 0, 1920, 1080, new Color(0.004f, 0.014f, 0.028f, 0.90f), Color.clear);
            scrim.geometry = LobbyShape.Geometry.Box;
            scrim.raycastTarget = true;
            var sr = scrim.rectTransform;
            sr.anchorMin = Vector2.zero;
            sr.anchorMax = Vector2.one;
            sr.offsetMin = sr.offsetMax = Vector2.zero;

            var grid = ProgressionUi.Shape("Tech Grid", root.transform, 0, 0, 1920, 1080, new Color(0.12f, 0.68f, 0.88f, 0.045f), Color.clear);
            grid.geometry = LobbyShape.Geometry.Grid;
            grid.raycastTarget = false;
            var gr = grid.rectTransform;
            gr.anchorMin = Vector2.zero;
            gr.anchorMax = Vector2.one;
            gr.offsetMin = gr.offsetMax = Vector2.zero;

            BuildAuthCard(root.transform);
            BuildChoiceCard(root.transform);
        }

        void BuildAuthCard(Transform parent)
        {
            var holder = ProgressionUi.Rect("Auth Panel", parent, 0, 0, 1140, 700);
            holder.anchorMin = holder.anchorMax = new Vector2(0.5f, 0.5f);
            holder.pivot = new Vector2(0.5f, 0.5f);
            holder.anchoredPosition = Vector2.zero;
            authPanel = holder.gameObject;

            var frame = ProgressionUi.Shape("Main Frame", holder, 0, 0, 1140, 700, PanelBg, new Color(0.16f, 0.72f, 0.92f, 0.90f));
            frame.cut = 22f;
            frame.thickness = 2f;
            frame.raycastTarget = true;

            var topBar = ProgressionUi.Shape("Top Accent", holder, 0, 0, 1140, 6, Cyan, Color.clear);
            topBar.geometry = LobbyShape.Geometry.Box;

            // Left Brand / Feature Column (width 430)
            var leftBg = ProgressionUi.Shape("Brand Column", holder, 14, 18, 412, 664, new Color(0.012f, 0.036f, 0.064f, 0.98f), new Color(0.12f, 0.36f, 0.48f, 0.75f));
            leftBg.cut = 16f;

            var corners = ProgressionUi.Shape("Brand Corners", holder, 28, 34, 384, 150, Gold, Color.clear);
            corners.geometry = LobbyShape.Geometry.Corners;
            corners.cut = 16f;
            corners.thickness = 2.2f;

            MakeLabel(holder, "TRUY CẬP HỆ THỐNG  /  LIÊN KẾT CHỈ HUY", 44, 48, 350, 26, 15, Cyan, FontStyles.Bold);
            MakeLabel(holder, "AR TRANSFORMER\nGUNDAM", 44, 78, 352, 92, 34, Color.white, FontStyles.Bold);

            ProgressionUi.Shape("Left Rule", holder, 44, 198, 348, 1.5f, new Color(0.16f, 0.62f, 0.78f, 0.55f), Color.clear).geometry = LobbyShape.Geometry.Box;

            MakeLabel(holder, "ĐỒNG BỘ TÀI KHOẢN & TIẾN TRÌNH", 44, 218, 350, 28, 17, Gold, FontStyles.Bold);
            MakeLabel(holder,
                "• Lưu trữ Credits, Crystals, Gundam, mô-đun & trang bị riêng biệt cho từng tài khoản.\n\n" +
                "• Tự động đồng bộ Cloud khi có mạng và chuyển dự phòng Local Vault khi mất kết nối.\n\n" +
                "• Hỗ trợ hướng dẫn tân thủ tương tác chi tiết: đấu thử 1 Map, mua thử Shop & lắp trang bị 3D.",
                44, 254, 348, 280, 17.5f, Muted, FontStyles.Normal, wrap: true);

            var statusPill = ProgressionUi.Shape("Connection Badge", holder, 44, 586, 348, 66, new Color(0.02f, 0.08f, 0.13f, 0.95f), new Color(0.18f, 0.75f, 0.62f, 0.75f));
            statusPill.cut = 10f;
            MakeLabel(statusPill.transform, "HỆ THỐNG XÁC THỰC LAI (HYBRID)", 16, 10, 316, 22, 13.5f, Green, FontStyles.Bold);
            modeBadgeLabel = MakeLabel(statusPill.transform, "CLOUD API + KHO MÁY SẴN SÀNG", 16, 34, 316, 24, 15, Color.white, FontStyles.Normal);

            // Right Form Column (x = 456, w = 650)
            MakeLabel(holder, "CỔNG ĐĂNG NHẬP CHỈ HUY", 464, 34, 620, 42, 30, Color.white, FontStyles.Bold);
            MakeLabel(holder, "Đăng nhập tài khoản sẵn có hoặc đăng ký mới để bắt đầu chiến dịch.", 464, 78, 630, 28, 16.5f, Muted, FontStyles.Normal);

            // Tabs: LOGIN / REGISTER
            loginTabBtn = MakeStyledButton("Tab Login", "ĐĂNG NHẬP", holder, 464, 122, 308, 48, () => SwitchTab(false), out loginTabShape, out _);
            registerTabBtn = MakeStyledButton("Tab Register", "ĐĂNG KÝ MỚI", holder, 786, 122, 308, 48, () => SwitchTab(true), out registerTabShape, out _);

            // Form fields
            MakeLabel(holder, "TÊN ĐĂNG NHẬP (3–24 ký tự không dấu)", 464, 186, 630, 24, 15.5f, Cyan, FontStyles.Bold);
            usernameInput = MakeInputField("UsernameInput", "Nhập tên đăng nhập (vd: pilot_01)...", holder, 464, 214, 630, 50, 24, false);

            commanderRow = ProgressionUi.Rect("CommanderRow", holder, 464, 274, 630, 82).gameObject;
            commanderLabel = MakeLabel(commanderRow.transform, "TÊN CHỈ HUY HIỂN THỊ (tùy chọn)", 0, 0, 630, 24, 15.5f, Cyan, FontStyles.Bold);
            commanderInput = MakeInputField("CommanderInput", "VD: Amuro, Kira, PilotVN...", commanderRow.transform, 0, 28, 630, 50, 20, false);

            passwordRow = ProgressionUi.Rect("PasswordRow", holder, 464, 366, 630, 82).gameObject;
            MakeLabel(passwordRow.transform, "MẬT KHẨU (tối thiểu 4 ký tự)", 0, 0, 630, 24, 15.5f, Cyan, FontStyles.Bold);
            passwordInput = MakeInputField("PasswordInput", "Nhập mật khẩu...", passwordRow.transform, 0, 28, 630, 50, 64, true);

            confirmRow = ProgressionUi.Rect("ConfirmRow", holder, 464, 454, 630, 82).gameObject;
            confirmLabel = MakeLabel(confirmRow.transform, "XÁC NHẬN MẬT KHẨU", 0, 0, 630, 24, 15.5f, Cyan, FontStyles.Bold);
            confirmInput = MakeInputField("ConfirmInput", "Nhập lại mật khẩu...", confirmRow.transform, 0, 28, 630, 50, 64, true);

            // Remember Me Checkbox
            rememberBtn = MakeStyledButton("RememberBtn", "", holder, 464, 544, 290, 32, ToggleRememberMe, out _, out _);
            var remBg = rememberBtn.GetComponent<LobbyShape>();
            if (remBg) { remBg.color = Color.clear; remBg.border = Color.clear; remBg.thickness = 0; remBg.SetVerticesDirty(); }
            var remHover = rememberBtn.GetComponent<LobbyHover>();
            if (remHover) remHover.enabled = false;
            rememberBox = ProgressionUi.Shape("CheckBox", rememberBtn.transform, 0, 4, 24, 24, new Color(0.03f, 0.24f, 0.34f, 1f), Cyan);
            rememberBox.geometry = LobbyShape.Geometry.Box;
            rememberBox.thickness = 1.6f;
            var checkFill = ProgressionUi.Shape("CheckFill", rememberBox.transform, 5, 5, 14, 14, Gold, Color.clear);
            checkFill.geometry = LobbyShape.Geometry.Box;
            rememberCheckMark = MakeLabel(checkFill.transform, "", 0, 0, 14, 14, 12, Gold, FontStyles.Bold, align: TextAlignmentOptions.Center);
            MakeLabel(rememberBtn.transform, "Ghi nhớ đăng nhập lần sau", 34, 2, 260, 28, 16, Muted, FontStyles.Normal);

            // Status / Error message
            statusLabel = MakeLabel(holder, "", 464, 578, 630, 34, 16.5f, ErrorRed, FontStyles.Bold, wrap: true);

            // Submit CTA
            submitBtn = MakeStyledButton("SubmitBtn", "ĐĂNG NHẬP NGAY", holder, 464, 616, 360, 56, OnSubmitClicked, out var subShape, out submitLabel);
            if (subShape)
            {
                subShape.color = new Color(0.04f, 0.44f, 0.62f, 1f);
                subShape.border = Cyan;
                subShape.thickness = 2f;
                subShape.SetVerticesDirty();
            }
            if (submitLabel) { submitLabel.fontSize = 21; submitLabel.fontStyle = FontStyles.Bold; }

            // Guest / Multi-window quick test buttons
            if (CloudSyncClient.IsSecondaryInstance)
            {
                quickTestBtn = MakeStyledButton("QuickTestBtn", "CHƠI THỬ NHANH", holder, 838, 616, 256, 56, OnQuickTestPilotClicked, out var qtShape, out var qtLbl);
                if (qtShape) { qtShape.border = Gold; qtShape.thickness = 1.6f; qtShape.SetVerticesDirty(); }
                if (qtLbl) { qtLbl.fontSize = 17.5f; qtLbl.color = Gold; qtLbl.fontStyle = FontStyles.Bold; }
            }
            else
            {
                guestBtn = MakeStyledButton("GuestBtn", "CHƠI KHÁCH (OFFLINE)", holder, 838, 616, 256, 56, OnGuestClicked, out _, out var gLbl);
                if (gLbl) { gLbl.fontSize = 17f; gLbl.color = Muted; }
            }
        }

        void BuildChoiceCard(Transform parent)
        {
            var holder = ProgressionUi.Rect("Onboarding Choice Panel", parent, 0, 0, 1020, 620);
            holder.anchorMin = holder.anchorMax = new Vector2(0.5f, 0.5f);
            holder.pivot = new Vector2(0.5f, 0.5f);
            holder.anchoredPosition = Vector2.zero;
            choicePanel = holder.gameObject;

            var frame = ProgressionUi.Shape("Choice Frame", holder, 0, 0, 1020, 620, PanelBg, Gold);
            frame.cut = 24f;
            frame.thickness = 2.2f;
            frame.raycastTarget = true;

            ProgressionUi.Shape("Choice Top Bar", holder, 0, 0, 1020, 6, Gold, Color.clear).geometry = LobbyShape.Geometry.Box;

            MakeLabel(holder, "CHÀO MỪNG GIA NHẬP  /  PHÂN LUỒNG TÂN THỦ", 48, 32, 920, 28, 16, Gold, FontStyles.Bold);
            choiceGreeting = MakeLabel(holder, "CHÀO MỪNG CHỈ HUY!", 48, 66, 920, 50, 36, Color.white, FontStyles.Bold);
            MakeLabel(holder,
                "Bạn là người chơi mới hay đã quen thuộc với hệ thống chiến đấu AR Transformer Gundam?\nHãy chọn chế độ phù hợp bên dưới:",
                48, 124, 924, 62, 19.5f, Muted, FontStyles.Normal, wrap: true);

            // Option 1: NEW PLAYER (Pulsing Cyan/Gold Card)
            var newBtn = MakeStyledButton("NewPlayerBtn", "", holder, 48, 206, 924, 210, OnChooseNewPlayer, out newPlayerCardShape, out _);
            if (newPlayerCardShape)
            {
                newPlayerCardShape.cut = 16f;
                newPlayerCardShape.color = new Color(0.03f, 0.22f, 0.34f, 0.98f);
                newPlayerCardShape.border = Gold;
                newPlayerCardShape.thickness = 2.6f;
                newPlayerCardShape.SetVerticesDirty();
            }
            var newHover = newBtn.GetComponent<LobbyHover>();
            if (newHover)
            {
                newHover.normal = new Color(0.03f, 0.22f, 0.34f, 0.98f);
                newHover.hover = new Color(0.05f, 0.32f, 0.48f, 1f);
                newHover.pressed = new Color(0.08f, 0.42f, 0.60f, 1f);
            }
            var badgeNew = ProgressionUi.Shape("RecBadge", newBtn.transform, 28, 22, 236, 30, Gold, Color.clear);
            badgeNew.cut = 6f;
            MakeLabel(badgeNew.transform, "KHUYÊN DÙNG · CÓ QUÀ TÂN THỦ", 6, 2, 224, 26, 13.5f, new Color(0.04f, 0.08f, 0.12f, 1f), FontStyles.Bold, align: TextAlignmentOptions.Center);

            MakeLabel(newBtn.transform, "TÔI LÀ NGƯỜI CHƠI MỚI  —  BẮT ĐẦU HƯỚNG DẪN", 28, 62, 868, 40, 26, Color.white, FontStyles.Bold);
            MakeLabel(newBtn.transform,
                "• Chiếu sáng & giải thích chi tiết từng nút, bản đồ và từng loại quái/Boss khi nhấn vào.\n" +
                "• 3 nhiệm vụ thực hành trực tiếp: Chơi thử 1 Map → Mua thử trang bị tại Shop → Gán trang bị 3D lên Gundam.\n" +
                "• Hoàn thành nhận thưởng +5,000 Credits, +50 Crystals & mô-đun vũ khí! (Có thể bỏ qua bất cứ lúc nào.)",
                28, 108, 868, 92, 17f, new Color(0.84f, 0.94f, 1f, 1f), FontStyles.Normal, wrap: true);

            // Option 2: SKIP TUTORIAL
            var skipBtn = MakeStyledButton("SkipTutorialBtn", "", holder, 48, 440, 924, 130, OnChooseSkipTutorial, out var skipShape, out _);
            if (skipShape)
            {
                skipShape.cut = 14f;
                skipShape.color = new Color(0.022f, 0.055f, 0.085f, 0.96f);
                skipShape.border = new Color(0.20f, 0.36f, 0.45f, 0.85f);
                skipShape.thickness = 1.5f;
                skipShape.SetVerticesDirty();
            }
            MakeLabel(skipBtn.transform, "ĐÃ QUEN GAME  —  BỎ QUA HƯỚNG DẪN", 28, 22, 868, 36, 23, Color.white, FontStyles.Bold);
            MakeLabel(skipBtn.transform,
                "Vào thẳng Sảnh chính và tự do trải nghiệm toàn bộ tính năng. Không hiển thị bất kỳ bảng chỉ dẫn hay màn mờ nào.\n(Bạn vẫn có thể mở lại Hướng dẫn Tân thủ sau này trong mục SETTINGS.)",
                28, 64, 868, 56, 16.5f, Muted, FontStyles.Normal, wrap: true);

            choicePanel.SetActive(false);
        }

        void OpenAuthForm(bool registerTab)
        {
            EnsureUiBuilt();
            root.SetActive(true);
            authPanel.SetActive(true);
            choicePanel.SetActive(false);
            busy = false;
            SetStatus("", Muted);

            string lastUser = AuthSession.RememberedUsername;
            if (!string.IsNullOrEmpty(lastUser) && string.IsNullOrEmpty(usernameInput.text))
            {
                usernameInput.text = lastUser;
            }
            passwordInput.text = "";
            confirmInput.text = "";
            SwitchTab(registerTab);
            RefreshRememberVisual();
        }

        public void OpenOnboardingChoice()
        {
            EnsureUiBuilt();
            root.SetActive(true);
            authPanel.SetActive(false);
            choicePanel.SetActive(true);
            busy = false;
            if (choiceGreeting)
            {
                choiceGreeting.text = $"CHÀO MỪNG CHỈ HUY {PlayerProgress.CommanderName.ToUpperInvariant()}!";
            }
        }

        void CloseOverlay()
        {
            if (root) root.SetActive(false);
            var dash = FindAnyObjectByType<HomeLobbyDashboard>(FindObjectsInactive.Include);
            if (dash)
            {
                if (dash.striker) dash.striker.SyncFromAccount();
                dash.Refresh();
            }
            var bars = FindObjectsByType<LobbyNavigationBar>(FindObjectsInactive.Include);
            for (int i = 0; i < bars.Length; i++)
            {
                if (bars[i]) bars[i].Refresh();
            }
        }

        void SwitchTab(bool register)
        {
            if (busy) return;
            isRegisterMode = register;
            commanderRow.SetActive(register);
            confirmRow.SetActive(register);

            // Shift Password & Remember rows cleanly so Login mode has zero awkward gap
            if (passwordRow) ((RectTransform)passwordRow.transform).anchoredPosition = new Vector2(464, register ? -366 : -286);
            if (rememberBtn) ((RectTransform)rememberBtn.transform).anchoredPosition = new Vector2(464, register ? -544 : -388);
            if (statusLabel) statusLabel.rectTransform.anchoredPosition = new Vector2(464, register ? -578 : -448);
            if (submitLabel) submitLabel.text = register ? "TẠO TÀI KHOẢN & TIẾP TỤC" : "ĐĂNG NHẬP NGAY";

            StyleTab(loginTabShape, !register);
            StyleTab(registerTabShape, register);
            SetStatus("", Muted);

            if (usernameInput)
            {
                usernameInput.Select();
                usernameInput.ActivateInputField();
            }
        }

        void StyleTab(LobbyShape shape, bool active)
        {
            if (!shape) return;
            shape.color = active ? new Color(0.04f, 0.34f, 0.48f, 1f) : new Color(0.02f, 0.06f, 0.10f, 0.96f);
            shape.border = active ? Cyan : new Color(0.14f, 0.28f, 0.36f, 0.85f);
            shape.thickness = active ? 2.0f : 1.2f;
            shape.SetVerticesDirty();
            var hover = shape.GetComponent<LobbyHover>();
            if (hover)
            {
                hover.normal = shape.color;
                hover.hover = active ? new Color(0.06f, 0.42f, 0.58f, 1f) : new Color(0.04f, 0.18f, 0.26f, 0.98f);
            }
        }

        void ToggleRememberMe()
        {
            if (busy) return;
            rememberMe = !rememberMe;
            RefreshRememberVisual();
        }

        void RefreshRememberVisual()
        {
            if (rememberCheckMark && rememberCheckMark.transform.parent)
                rememberCheckMark.transform.parent.gameObject.SetActive(rememberMe);
            if (rememberBox)
            {
                rememberBox.color = rememberMe ? new Color(0.04f, 0.32f, 0.44f, 1f) : InputBg;
                rememberBox.border = rememberMe ? Cyan : Muted;
                rememberBox.SetVerticesDirty();
            }
        }

        void SetStatus(string msg, Color color)
        {
            if (!statusLabel) return;
            statusLabel.text = msg ?? "";
            statusLabel.color = color;
        }

        void SetBusy(bool state, string msg = "")
        {
            busy = state;
            if (submitBtn) submitBtn.interactable = !state;
            if (loginTabBtn) loginTabBtn.interactable = !state;
            if (registerTabBtn) registerTabBtn.interactable = !state;
            if (guestBtn) guestBtn.interactable = !state;
            if (quickTestBtn) quickTestBtn.interactable = !state;
            if (!string.IsNullOrEmpty(msg)) SetStatus(msg, Cyan);
        }

        void Update()
        {
            if (!IsBlocking) return;

            pulseTime += Time.unscaledDeltaTime;
            if (choicePanel && choicePanel.activeSelf && newPlayerCardShape)
            {
                float s = 0.5f + 0.5f * Mathf.Sin(pulseTime * 3.8f);
                newPlayerCardShape.border = Color.Lerp(Cyan, Gold, s);
                newPlayerCardShape.thickness = Mathf.Lerp(2.2f, 3.6f, s);
                newPlayerCardShape.SetVerticesDirty();
            }

            if (!authPanel || !authPanel.activeSelf || busy) return;
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.tabKey.wasPressedThisFrame)
            {
                CycleInputFocus();
            }
            else if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
            {
                OnSubmitClicked();
            }
        }

        void CycleInputFocus()
        {
            var fields = isRegisterMode
                ? new[] { usernameInput, commanderInput, passwordInput, confirmInput }
                : new[] { usernameInput, passwordInput };
            var cur = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            int idx = -1;
            for (int i = 0; i < fields.Length; i++)
            {
                if (fields[i] && fields[i].gameObject == cur) { idx = i; break; }
            }
            int next = (idx + 1) % fields.Length;
            if (fields[next])
            {
                fields[next].Select();
                fields[next].ActivateInputField();
            }
        }

        void OnSubmitClicked()
        {
            if (busy) return;
            string user = (usernameInput.text ?? "").Trim();
            string pwd = passwordInput.text ?? "";

            if (!AuthSession.ValidateUsername(user, out string err))
            {
                SetStatus(err, ErrorRed);
                return;
            }
            if (!AuthSession.ValidatePassword(pwd, out err))
            {
                SetStatus(err, ErrorRed);
                return;
            }

            if (isRegisterMode)
            {
                string confirm = confirmInput.text ?? "";
                if (pwd != confirm)
                {
                    SetStatus("Mật khẩu xác nhận không khớp. Vui lòng nhập lại.", ErrorRed);
                    return;
                }
                string cmd = (commanderInput.text ?? "").Trim();
                StartCoroutine(SubmitRegisterRoutine(user, cmd, pwd));
            }
            else
            {
                StartCoroutine(SubmitLoginRoutine(user, pwd));
            }
        }

        void OnGuestClicked()
        {
            if (busy) return;
            string pid = "guest_" + (SystemInfo.deviceUniqueIdentifier.Length >= 8
                ? SystemInfo.deviceUniqueIdentifier.Substring(0, 8).ToLowerInvariant()
                : UnityEngine.Random.Range(1000, 9999).ToString());
            bool hasExistingLocal = PlayerPrefs.HasKey(PlayerProgress.SaveKey + "." + pid);

            AuthSession.ApplyLoginSuccess(
                playerId: pid,
                username: "Guest",
                commanderName: "Tân Binh",
                token: "",
                cloudSaveJson: null,
                tutorialStatusFromServer: hasExistingLocal ? 0 : 0,
                isNewAccount: !hasExistingLocal,
                isGuest: true,
                isOffline: true,
                rememberMe: false);

            FinishAuthTransition();
        }

        void OnQuickTestPilotClicked()
        {
            if (busy) return;
            int tag = 1000;
            try { tag = (Mathf.Abs(System.Diagnostics.Process.GetCurrentProcess().Id) % 9000) + 1000; }
            catch { tag = UnityEngine.Random.Range(1000, 9999); }
            string pid = "pilot_" + tag;

            AuthSession.ApplyLoginSuccess(
                playerId: pid,
                username: pid,
                commanderName: "Pilot_" + tag,
                token: "",
                cloudSaveJson: null,
                tutorialStatusFromServer: 3,
                isNewAccount: false,
                isGuest: false,
                isOffline: false,
                rememberMe: false);

            AuthSession.ClearOnboardingChoiceFlag();
            CloseOverlay();
        }

        void OnChooseNewPlayer()
        {
            PlayerProgress.SetTutorialStatus(1);
            AuthSession.ClearOnboardingChoiceFlag();
            AuthSession.SyncTutorialStatusToServer(CloudSyncClient.Instance, 1);
            CloseOverlay();

            var dash = FindAnyObjectByType<HomeLobbyDashboard>(FindObjectsInactive.Include);
            TutorialDirector.BeginOnboarding(dash);
        }

        void OnChooseSkipTutorial()
        {
            PlayerProgress.SetTutorialStatus(3);
            AuthSession.ClearOnboardingChoiceFlag();
            AuthSession.SyncTutorialStatusToServer(CloudSyncClient.Instance, 3);
            TutorialSpotlightUi.HideImmediate();
            TutorialDirector.ResetSessionUi();
            CloseOverlay();
        }

        void FinishAuthTransition()
        {
            if (AuthSession.NeedsOnboardingChoice)
            {
                OpenOnboardingChoice();
            }
            else
            {
                CloseOverlay();
                var dash = FindAnyObjectByType<HomeLobbyDashboard>(FindObjectsInactive.Include);
                TutorialDirector.EnsureForCurrentAccount(dash);
            }
        }

        // ─── Hybrid Auth HTTP Routines ───

        IEnumerator AutoLoginRoutine()
        {
            string savedToken = AuthSession.RememberedToken;
            if (string.IsNullOrEmpty(savedToken)) yield break;

            SetBusy(true, "Đang xác thực phiên đăng nhập đã lưu...");

            if (AuthSession.RememberedIsOffline || savedToken.StartsWith("local_", StringComparison.Ordinal))
            {
                if (AuthSession.TryLocalResumeByToken(savedToken, out var localAcc))
                {
                    AuthSession.ApplyLoginSuccess(
                        localAcc.playerId, localAcc.username, localAcc.commanderName, localAcc.token,
                        null, localAcc.tutorialStatus, isNewAccount: false, isGuest: false, isOffline: true, rememberMe: true);
                    SetBusy(false);
                    FinishAuthTransition();
                    yield break;
                }
                AuthSession.ClearRememberedSession();
                SetBusy(false);
                yield break;
            }

            string url = CloudSyncClient.BaseUrl + "/api/auth/me";
            using (var req = UnityWebRequest.Get(url))
            {
                req.SetRequestHeader("Authorization", "Bearer " + savedToken);
                req.timeout = 8;
                yield return req.SendWebRequest();

                if (req.result == UnityWebRequest.Result.Success)
                {
                    string body = req.downloadHandler.text;
                    string pid = JsonExtractString(body, "playerId");
                    string usr = JsonExtractString(body, "username");
                    string cmd = JsonExtractString(body, "commanderName");
                    int tut = AuthSession.ParseTutorialStatus(JsonExtractString(body, "tutorialStatus"), 0);
                    string saveObj = JsonExtractObject(body, "saveData");
                    if (!string.IsNullOrEmpty(pid))
                    {
                        AuthSession.ApplyLoginSuccess(pid, usr, cmd, savedToken, saveObj, tut, false, false, false, true);
                        SetBusy(false);
                        FinishAuthTransition();
                        yield break;
                    }
                }
                else if (IsCloudUnavailable(req))
                {
                    // Cloud temporarily down or /api/auth not deployed yet: resume last remembered identity offline!
                    string pid = AuthSession.RememberedPlayerId;
                    string usr = AuthSession.RememberedUsername;
                    string cmd = AuthSession.RememberedCommander;
                    if (!string.IsNullOrEmpty(pid))
                    {
                        AuthSession.ApplyLoginSuccess(pid, usr, cmd, savedToken, null, 0, false, false, true, true);
                        SetBusy(false);
                        FinishAuthTransition();
                        yield break;
                    }
                }
                else
                {
                    // 401 token expired
                    AuthSession.ClearRememberedSession();
                }
            }

            SetBusy(false);
            SetStatus("Phiên đăng nhập trước đã hết hạn. Vui lòng đăng nhập lại.", Gold);
        }

        IEnumerator SubmitRegisterRoutine(string username, string commanderName, string password)
        {
            SetBusy(true, "Đang khởi tạo tài khoản trên máy chủ...");
            string url = CloudSyncClient.BaseUrl + "/api/auth/register";
            string payload = "{\"username\":\"" + EscapeJson(username) +
                             "\",\"password\":\"" + EscapeJson(password) +
                             "\",\"commanderName\":\"" + EscapeJson(commanderName) + "\"}";

            using (var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(payload));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.timeout = 9;
                yield return req.SendWebRequest();

                if (req.result == UnityWebRequest.Result.Success)
                {
                    string body = req.downloadHandler.text;
                    string pid = JsonExtractString(body, "playerId");
                    string usr = JsonExtractString(body, "username");
                    string cmd = JsonExtractString(body, "commanderName");
                    string tok = JsonExtractString(body, "token");
                    string saveObj = JsonExtractObject(body, "saveData");
                    int tut = AuthSession.ParseTutorialStatus(JsonExtractString(body, "tutorialStatus"), 0);

                    AuthSession.ApplyLoginSuccess(pid, usr, cmd, tok, saveObj, tut, isNewAccount: true, isGuest: false, isOffline: false, rememberMe: rememberMe);
                    SetBusy(false);
                    FinishAuthTransition();
                    yield break;
                }

                if (IsCloudUnavailable(req))
                {
                    // Graceful Local Vault fallback
                    if (AuthSession.TryLocalRegister(username, commanderName, password, out var localAcc, out string localErr))
                    {
                        if (modeBadgeLabel) modeBadgeLabel.text = "OFFLINE VAULT MODE (TỰ ĐỘNG DỰ PHÒNG)";
                        AuthSession.ApplyLoginSuccess(
                            localAcc.playerId, localAcc.username, localAcc.commanderName, localAcc.token,
                            null, 0, isNewAccount: true, isGuest: false, isOffline: true, rememberMe: rememberMe);
                        SetBusy(false);
                        FinishAuthTransition();
                        yield break;
                    }
                    SetBusy(false);
                    SetStatus(localErr, ErrorRed);
                    yield break;
                }

                string detail = JsonExtractString(req.downloadHandler?.text, "detail");
                SetBusy(false);
                SetStatus(string.IsNullOrEmpty(detail) ? "Đăng ký thất bại. Vui lòng thử lại." : detail, ErrorRed);
            }
        }

        IEnumerator SubmitLoginRoutine(string username, string password)
        {
            SetBusy(true, "Đang kết nối và xác thực tài khoản...");
            string url = CloudSyncClient.BaseUrl + "/api/auth/login";
            string payload = "{\"username\":\"" + EscapeJson(username) +
                             "\",\"password\":\"" + EscapeJson(password) + "\"}";

            using (var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(payload));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.timeout = 9;
                yield return req.SendWebRequest();

                if (req.result == UnityWebRequest.Result.Success)
                {
                    string body = req.downloadHandler.text;
                    string pid = JsonExtractString(body, "playerId");
                    string usr = JsonExtractString(body, "username");
                    string cmd = JsonExtractString(body, "commanderName");
                    string tok = JsonExtractString(body, "token");
                    string saveObj = JsonExtractObject(body, "saveData");
                    int tut = AuthSession.ParseTutorialStatus(JsonExtractString(body, "tutorialStatus"), 0);

                    AuthSession.ApplyLoginSuccess(pid, usr, cmd, tok, saveObj, tut, isNewAccount: false, isGuest: false, isOffline: false, rememberMe: rememberMe);
                    SetBusy(false);
                    FinishAuthTransition();
                    yield break;
                }

                if (IsCloudUnavailable(req))
                {
                    if (AuthSession.TryLocalLogin(username, password, out var localAcc, out string localErr))
                    {
                        if (modeBadgeLabel) modeBadgeLabel.text = "OFFLINE VAULT MODE (TỰ ĐỘNG DỰ PHÒNG)";
                        AuthSession.ApplyLoginSuccess(
                            localAcc.playerId, localAcc.username, localAcc.commanderName, localAcc.token,
                            null, localAcc.tutorialStatus, isNewAccount: false, isGuest: false, isOffline: true, rememberMe: rememberMe);
                        SetBusy(false);
                        FinishAuthTransition();
                        yield break;
                    }
                    SetBusy(false);
                    SetStatus(localErr, ErrorRed);
                    yield break;
                }

                // Real 401/400 from Cloud: also check if account only exists locally? No, show exact error!
                string detail = JsonExtractString(req.downloadHandler?.text, "detail");
                SetBusy(false);
                SetStatus(string.IsNullOrEmpty(detail) ? "Sai tên đăng nhập hoặc mật khẩu." : detail, ErrorRed);
            }
        }

        static bool IsCloudUnavailable(UnityWebRequest req)
        {
            if (req.result == UnityWebRequest.Result.ConnectionError || req.result == UnityWebRequest.Result.DataProcessingError)
                return true;
            long code = req.responseCode;
            return code == 0 || code == 404 || code == 502 || code == 503 || code == 504;
        }

        // ─── UI Factory Helpers ───

        TMP_Text MakeLabel(Transform parent, string text, float x, float y, float w, float h, float size, Color color,
            FontStyles style = FontStyles.Normal, bool wrap = false, TextAlignmentOptions align = TextAlignmentOptions.TopLeft)
        {
            var t = ProgressionUi.Text("Label", text, parent, font, x, y, w, h, size, color);
            t.enableAutoSizing = false;
            t.fontSize = size;
            t.fontStyle = style;
            t.alignment = align;
            t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            return t;
        }

        TMP_InputField MakeInputField(string name, string placeholderText, Transform parent, float x, float y, float w, float h, int limit, bool password)
        {
            var bg = ProgressionUi.Shape(name, parent, x, y, w, h, InputBg, new Color(0.16f, 0.52f, 0.68f, 0.90f));
            bg.cut = 8f;
            bg.thickness = 1.5f;
            bg.raycastTarget = true;

            // Keep inactive while wiring TMP_InputField so OnEnable() initializes viewport/caret cleanly
            bg.gameObject.SetActive(false);

            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            viewport.SetParent(bg.transform, false);
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(14f, 4f);
            viewport.offsetMax = new Vector2(-14f, -4f);

            var ph = new GameObject("Placeholder", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            ph.rectTransform.SetParent(viewport, false);
            ph.rectTransform.anchorMin = Vector2.zero;
            ph.rectTransform.anchorMax = Vector2.one;
            ph.rectTransform.offsetMin = ph.rectTransform.offsetMax = Vector2.zero;
            ph.font = font;
            ph.text = placeholderText;
            ph.fontSize = 18.5f;
            ph.color = new Color(0.42f, 0.58f, 0.66f, 0.72f);
            ph.alignment = TextAlignmentOptions.MidlineLeft;
            ph.textWrappingMode = TextWrappingModes.NoWrap;
            ph.raycastTarget = false;

            var val = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            val.rectTransform.SetParent(viewport, false);
            val.rectTransform.anchorMin = Vector2.zero;
            val.rectTransform.anchorMax = Vector2.one;
            val.rectTransform.offsetMin = val.rectTransform.offsetMax = Vector2.zero;
            val.font = font;
            val.text = "";
            val.fontSize = 20f;
            val.color = Color.white;
            val.alignment = TextAlignmentOptions.MidlineLeft;
            val.textWrappingMode = TextWrappingModes.NoWrap;
            val.raycastTarget = true;

            var field = bg.gameObject.AddComponent<TMP_InputField>();
            field.textViewport = viewport;
            field.textComponent = val;
            field.placeholder = ph;
            field.fontAsset = font;
            field.targetGraphic = bg;
            field.characterLimit = limit;
            field.customCaretColor = true;
            field.caretColor = new Color(0f, 0f, 0f, 0f); // Driven by crisp glowing Sci-Fi caret below
            field.caretWidth = 2;
            field.caretBlinkRate = 1.15f;
            field.selectionColor = new Color(0.16f, 0.78f, 0.96f, 0.35f);
            field.contentType = password ? TMP_InputField.ContentType.Password : TMP_InputField.ContentType.Standard;

            var caretVisual = bg.gameObject.AddComponent<SciFiInputCaret>();
            caretVisual.Bind(field, bg, val, Cyan, Gold, InputBg);

            bg.gameObject.SetActive(true);
            return field;
        }

        Button MakeStyledButton(string name, string label, Transform parent, float x, float y, float w, float h,
            UnityEngine.Events.UnityAction action, out LobbyShape shape, out TMP_Text text)
        {
            shape = ProgressionUi.Shape(name, parent, x, y, w, h, new Color(0.025f, 0.08f, 0.12f, 0.98f), new Color(0.15f, 0.38f, 0.48f, 0.9f));
            shape.cut = 10f;
            shape.thickness = 1.5f;
            shape.raycastTarget = true;

            var btn = shape.gameObject.AddComponent<Button>();
            btn.targetGraphic = shape;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(action);

            var hover = shape.gameObject.AddComponent<LobbyHover>();
            hover.surface = shape;
            hover.normal = shape.color;
            hover.hover = new Color(0.06f, 0.32f, 0.44f, 1f);
            hover.pressed = new Color(0.09f, 0.44f, 0.58f, 1f);

            if (!string.IsNullOrEmpty(label))
            {
                text = ProgressionUi.Text("Label", label, shape.transform, font, 12, 0, w - 24, h, 19, Color.white);
                text.enableAutoSizing = false;
                text.alignment = TextAlignmentOptions.Center;
                text.fontStyle = FontStyles.Bold;
            }
            else
            {
                text = null;
            }
            return btn;
        }

        // ─── Minimal IL2CPP-safe JSON helpers ───

        static string EscapeJson(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "").Replace("\n", " ");
        }

        static int FindValueStart(string json, string key)
        {
            if (string.IsNullOrEmpty(json)) return -1;
            string token = "\"" + key + "\"";
            int idx = 0;
            while ((idx = json.IndexOf(token, idx, StringComparison.Ordinal)) >= 0)
            {
                int i = idx + token.Length;
                while (i < json.Length && char.IsWhiteSpace(json[i])) i++;
                if (i < json.Length && json[i] == ':')
                {
                    i++;
                    while (i < json.Length && char.IsWhiteSpace(json[i])) i++;
                    return i;
                }
                idx += token.Length;
            }
            return -1;
        }

        static string JsonExtractString(string json, string key)
        {
            int start = FindValueStart(json, key);
            if (start < 0 || start >= json.Length || json[start] != '"') return "";
            var sb = new StringBuilder();
            for (int i = start + 1; i < json.Length; i++)
            {
                char c = json[i];
                if (c == '\\' && i + 1 < json.Length)
                {
                    char next = json[++i];
                    if (next == 'u' && i + 4 < json.Length)
                    {
                        string hex = json.Substring(i + 1, 4);
                        if (int.TryParse(hex, System.Globalization.NumberStyles.HexNumber, null, out int code))
                        {
                            sb.Append((char)code);
                            i += 4;
                            continue;
                        }
                    }
                    sb.Append(next == 'n' ? '\n' : next == 't' ? '\t' : next);
                    continue;
                }
                if (c == '"') break;
                sb.Append(c);
            }
            return sb.ToString();
        }

        static string JsonExtractObject(string json, string key)
        {
            int start = FindValueStart(json, key);
            if (start < 0 || start >= json.Length || json[start] != '{') return null;
            int depth = 0;
            bool inString = false;
            for (int i = start; i < json.Length; i++)
            {
                char c = json[i];
                if (inString)
                {
                    if (c == '\\') { i++; continue; }
                    if (c == '"') inString = false;
                    continue;
                }
                if (c == '"') inString = true;
                else if (c == '{') depth++;
                else if (c == '}')
                {
                    depth--;
                    if (depth == 0) return json.Substring(start, i - start + 1);
                }
            }
            return null;
        }
    }

    /// <summary>
    /// Crisp glowing blinking caret bar + active focus border glow for procedural TMP_InputFields.
    /// Works reliably even when empty over placeholder text and in Password mode.
    /// </summary>
    internal sealed class SciFiInputCaret : MonoBehaviour
    {
        TMP_InputField field;
        LobbyShape frame;
        TextMeshProUGUI textComp;
        Image caretBar;
        Image caretGlow;
        Color cyan, gold, idleFill, idleBorder;

        string lastText = "";
        int lastCaretPos = -1;
        float solidUntil;
        bool wasFocused;

        public void Bind(TMP_InputField inputField, LobbyShape bgShape, TextMeshProUGUI text, Color accentCyan, Color accentGold, Color baseFill)
        {
            field = inputField;
            frame = bgShape;
            textComp = text;
            cyan = accentCyan;
            gold = accentGold;
            idleFill = baseFill;
            idleBorder = bgShape ? bgShape.border : accentCyan;

            var glowGo = new GameObject("Caret Glow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            glowGo.transform.SetParent(textComp.transform, false);
            caretGlow = glowGo.GetComponent<Image>();
            caretGlow.color = new Color(cyan.r, cyan.g, cyan.b, 0.32f);
            caretGlow.raycastTarget = false;
            var gr = caretGlow.rectTransform;
            gr.anchorMin = gr.anchorMax = gr.pivot = new Vector2(0.5f, 0.5f);
            gr.sizeDelta = new Vector2(7f, 28f);

            var barGo = new GameObject("Caret Bar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            barGo.transform.SetParent(textComp.transform, false);
            caretBar = barGo.GetComponent<Image>();
            caretBar.color = cyan;
            caretBar.raycastTarget = false;
            var br = caretBar.rectTransform;
            br.anchorMin = br.anchorMax = br.pivot = new Vector2(0.5f, 0.5f);
            br.sizeDelta = new Vector2(2.6f, 25f);

            caretGlow.enabled = false;
            caretBar.enabled = false;
        }

        void LateUpdate()
        {
            if (!field || !textComp || !caretBar) return;

            bool focused = field.isFocused;
            if (focused != wasFocused)
            {
                wasFocused = focused;
                if (focused)
                {
                    solidUntil = Time.unscaledTime + 0.38f;
                }
                else if (frame)
                {
                    frame.border = idleBorder;
                    frame.color = idleFill;
                    frame.thickness = 1.5f;
                    frame.SetVerticesDirty();
                }
            }

            if (!focused)
            {
                if (caretBar.enabled) caretBar.enabled = false;
                if (caretGlow && caretGlow.enabled) caretGlow.enabled = false;
                return;
            }

            // Focus glow on input frame border
            if (frame)
            {
                float s = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.2f);
                frame.border = Color.Lerp(cyan, gold, s * 0.35f);
                frame.color = new Color(idleFill.r + 0.012f, idleFill.g + 0.025f, idleFill.b + 0.036f, 0.99f);
                frame.thickness = 2.1f;
                frame.SetVerticesDirty();
            }

            string curText = field.text ?? "";
            int curPos = field.caretPosition;
            if (curText != lastText || curPos != lastCaretPos)
            {
                lastText = curText;
                lastCaretPos = curPos;
                solidUntil = Time.unscaledTime + 0.38f;
                textComp.ForceMeshUpdate(false, false);
            }

            // Compute exact caret X in textComp's local rect space
            float x = ComputeCaretLocalX(curText.Length, curPos);
            caretBar.rectTransform.anchoredPosition = new Vector2(x, 0f);
            if (caretGlow) caretGlow.rectTransform.anchoredPosition = new Vector2(x, 0f);

            // Smooth blink (~0.53s on / ~0.53s off), held solid immediately after typing/clicking
            bool visible = Time.unscaledTime < solidUntil || (Mathf.Repeat(Time.unscaledTime - solidUntil, 1.06f) < 0.56f);
            caretBar.enabled = visible;
            if (caretGlow) caretGlow.enabled = visible;
        }

        float ComputeCaretLocalX(int textLen, int caretPos)
        {
            float leftEdge = textComp.rectTransform.rect.xMin + 2f;
            if (textLen <= 0) return leftEdge;

            var info = textComp.textInfo;
            if (info == null || info.characterCount == 0) return leftEdge;

            int pos = Mathf.Clamp(caretPos, 0, textLen);
            if (pos == 0)
            {
                return info.characterInfo[0].origin;
            }

            if (pos < textLen && pos < info.characterCount)
            {
                return info.characterInfo[pos].origin;
            }

            int lastIdx = Mathf.Clamp(textLen - 1, 0, info.characterCount - 1);
            return info.characterInfo[lastIdx].xAdvance + 1.5f;
        }
    }
}
