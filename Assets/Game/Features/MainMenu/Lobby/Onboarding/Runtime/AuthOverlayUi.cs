using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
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
    /// AAA Full-Screen Gundam Splash Login & Register Launcher:
    /// - Full-screen painted Gundam key art with gentle breathing zoom, mouse parallax & floating psycho-frame embers
    /// - 100% responsive aspect-safe anchoring (Top header, Centered crest + frosted cyber-glass console, Bottom event ribbon)
    /// - Gates the entire 3D Hangar Lobby until Login or Register succeeds, then reveals Lobby via smooth fade transition
    /// - Login mode: Server selector (with live Cloud ping & status badge), Saved Accounts dropdown, Password + Cyber-Eye toggle,
    ///   Remember Me, Guest/2P Quick Pilot, and animated light-sweep "VÀO GAME" launch button
    /// - Register mode: Dedicated 4-field flow with live password strength meter & realtime password-match indicator
    /// - Post-Registration New Player vs Skip choice overlay.
    /// </summary>
    public sealed class AuthOverlayUi : MonoBehaviour
    {
        public static AuthOverlayUi Instance { get; private set; }
        public static bool IsBlocking => Instance != null && Instance.root != null && Instance.root.activeSelf;
        // Shown once on the next login form (e.g. "signed in on another device").
        public static string PendingNotice;

        const string SavedPasswordSentinel = "************";
        const string GameVersionLabel = "Phiên bản: 1.0.0";
        const int EmberCount = 26;

        static readonly Color Cyan = new Color(0.20f, 0.90f, 1.0f, 1f);
        static readonly Color BrightCyan = new Color(0.54f, 0.96f, 1.0f, 1f);
        static readonly Color Gold = new Color(1.0f, 0.85f, 0.34f, 1f);
        static readonly Color WarmGold = new Color(0.95f, 0.70f, 0.24f, 1f);
        static readonly Color DeepGold = new Color(0.70f, 0.44f, 0.12f, 1f);
        static readonly Color Green = new Color(0.24f, 0.94f, 0.64f, 1f);
        static readonly Color ErrorRed = new Color(1.0f, 0.40f, 0.42f, 1f);
        static readonly Color Muted = new Color(0.70f, 0.82f, 0.91f, 1f);
        static readonly Color DimText = new Color(0.54f, 0.68f, 0.78f, 1f);
        static readonly Color PanelBg = new Color(0.016f, 0.042f, 0.078f, 0.97f);
        static readonly Color InputBg = new Color(0.055f, 0.092f, 0.165f, 0.94f);
        static readonly Color InputBorder = new Color(0.26f, 0.62f, 0.78f, 0.72f);

        GameObject root;
        CanvasScaler rootScaler;
        CanvasGroup rootGroup;
        GameObject authPanel;
        GameObject choicePanel;
        GameObject modalDimOverlay;
        TMP_FontAsset font;

        // Splash background & ambient FX
        RectTransform splashRt;
        RawImage splashImage;
        Texture2D generatedFallbackBg;
        readonly List<UnityEngine.Object> ownedGraphics = new List<UnityEngine.Object>();
        Sprite vignetteSprite, panelGlassSprite, heroBtnSprite, sideBtnSprite, registerPillSprite, guestPillSprite, statusBadgeSprite, softGlowSprite, sheenSprite;
        Sprite arrowDownSprite, eyeOpenSprite, eyeClosedSprite, serverIconSprite, userIconSprite, lockIconSprite, starIconSprite;

        struct EmberParticle
        {
            public RectTransform rt;
            public Image img;
            public Vector2 pos;
            public float speedY;
            public float swayAmp;
            public float swayFreq;
            public float phase;
            public float baseAlpha;
        }
        readonly EmberParticle[] embers = new EmberParticle[EmberCount];
        Vector2 parallaxOffset;

        // Header live connection badge
        TMP_Text topCloudBadgeText;
        LobbyShape topCloudDot;
        TMP_Text topMusicBtnLabel;
        LobbyShape topMusicBtnShape;
        TMP_Text serverStatusPillText;
        LobbyShape serverStatusDot;
        bool cloudReachableKnown;
        bool cloudReachable;
        int lastPingMs = -1;

        // Lobby gating state
        bool lobbyHiddenByAuth;
        HomeLobbyDashboard gatedDashboard;
        bool savedLobbyCanvasActive = true;
        bool savedLobbyControllerEnabled = true;
        bool savedModelPivotActive = true;
        int lastScreenW, lastScreenH;

        // Auth Console Controls
        RectTransform consoleRootRt, crestRootRt;
        RectTransform consoleBgRt, consoleGlowRt, consoleCornersRt;
        Button loginTabBtn, registerTabBtn;
        LobbyShape loginTabBar, registerTabBar;
        TMP_Text loginTabText, registerTabText;

        GameObject serverRow, accountRow, commanderRow, passwordRow, confirmRow, strengthRow;
        RectTransform serverRowRt, accountRowRt, commanderRowRt, passwordRowRt, confirmRowRt, strengthRowRt;
        RectTransform utilityRowRt, submitHolderRt, subActionRowRt, statusPillRt;

        TMP_Text serverValueLabel;
        Button serverDropdownBtn, accountDropdownBtn, passEyeBtn, confirmEyeBtn;
        Image passEyeIcon, confirmEyeIcon;
        TMP_InputField usernameInput, commanderInput, passwordInput, confirmInput;

        // Live register password strength & match UI
        readonly Image[] strengthBars = new Image[3];
        TMP_Text strengthLabel, matchLabel;

        GameObject serverDropdownMenu, accountDropdownMenu;
        Button modeSwitchBtn, submitBtn, rememberBtn, guestBtn, quickTestBtn;
        TMP_Text modeSwitchLabel, submitLabel, statusLabel;
        Image submitBtnGlowImg;
        LobbyShape rememberBox;
        RectTransform submitSheenRt;
        GameObject rememberCheckFill;
        GameObject statusPillGo;

        // Onboarding choice controls
        TMP_Text choiceGreeting;
        LobbyShape newPlayerCardShape;
        Image newPlayerCardGlowImg;

        bool isRegisterMode;
        bool rememberMe = true;
        bool busy;
        bool usingSavedSessionToken;
        bool suppressInputEvents;
        bool showPassword;
        bool showConfirmPassword;
        bool fadingOut;
        float pulseTime;

        static bool applicationQuitting;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
            applicationQuitting = false;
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
                GundamBgmManager.SetState(BgmState.Lobby, 1.0f);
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
                    GundamBgmManager.SetState(BgmState.Lobby, 1.0f);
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

        void OnApplicationQuit() => applicationQuitting = true;

        void OnDestroy()
        {
            GundamBgmManager.StateChanged -= RefreshTopMusicButton;
            if (!applicationQuitting && gameObject.scene.isLoaded)
                RestoreLobbyVisibilityImmediate();
            else
            {
                lobbyHiddenByAuth = false;
                gatedDashboard = null;
            }
            if (generatedFallbackBg) Destroy(generatedFallbackBg);
            for (int i = 0; i < ownedGraphics.Count; i++)
            {
                if (ownedGraphics[i]) Destroy(ownedGraphics[i]);
            }
            ownedGraphics.Clear();
            if (Instance == this) Instance = null;
        }

        void BeginStartupFlow()
        {
            EnsureUiBuilt();
            OpenAuthForm(registerTab: false);
        }

        // ─── Lobby Gating (Lobby stays completely hidden until Auth completes!) ───

        void SetLobbyGated(bool hideLobby)
        {
            if (hideLobby)
            {
                if (lobbyHiddenByAuth) return;
                gatedDashboard = FindAnyObjectByType<HomeLobbyDashboard>(FindObjectsInactive.Include);
                if (!gatedDashboard) return;

                lobbyHiddenByAuth = true;
                if (gatedDashboard.striker && gatedDashboard.striker.lobbyCanvas)
                {
                    savedLobbyCanvasActive = gatedDashboard.striker.lobbyCanvas.activeSelf;
                    gatedDashboard.striker.lobbyCanvas.SetActive(false);
                }
                if (gatedDashboard.lobby)
                {
                    savedLobbyControllerEnabled = gatedDashboard.lobby.enabled;
                    gatedDashboard.lobby.enabled = false;
                    if (gatedDashboard.lobby.modelPivot)
                    {
                        savedModelPivotActive = gatedDashboard.lobby.modelPivot.gameObject.activeSelf;
                        gatedDashboard.lobby.modelPivot.gameObject.SetActive(false);
                    }
                }
            }
            else
            {
                RestoreLobbyVisibilityImmediate();
            }
        }

        void RestoreLobbyVisibilityImmediate()
        {
            if (!lobbyHiddenByAuth) return;
            lobbyHiddenByAuth = false;
            if (applicationQuitting) { gatedDashboard = null; return; }
            var dash = gatedDashboard ? gatedDashboard : FindAnyObjectByType<HomeLobbyDashboard>(FindObjectsInactive.Include);
            if (!dash || !dash.lobby || !dash.gameObject.scene.isLoaded) { gatedDashboard = null; return; }

            if (dash.striker && dash.striker.lobbyCanvas && dash.striker.lobbyCanvas.scene.isLoaded)
                dash.striker.lobbyCanvas.SetActive(savedLobbyCanvasActive || true);
            if (dash.lobby)
            {
                dash.lobby.enabled = savedLobbyControllerEnabled || true;
                if (dash.lobby.modelPivot)
                    dash.lobby.modelPivot.gameObject.SetActive(savedModelPivotActive || true);
            }
            gatedDashboard = null;
        }

        // ─── Responsive Canvas Fit ───

        void FitCanvasScaler()
        {
            if (!rootScaler) return;
            lastScreenW = Screen.width;
            lastScreenH = Screen.height;
            float aspect = lastScreenW / (float)Mathf.Max(1, lastScreenH);
            // Match height on widescreen (>=16:9) so bottom event ribbon is NEVER clipped; match width on narrow displays
            rootScaler.matchWidthOrHeight = aspect >= (16f / 9f) ? 1f : 0f;
        }

        // ─── Procedural UI Construction ───

        void EnsureUiBuilt()
        {
            if (root != null) return;
            font = AuthSession.FindVietnameseFont();
            BuildProceduralSprites();

            root = new GameObject("Auth Splash Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 520;
            rootScaler = root.GetComponent<CanvasScaler>();
            rootScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            rootScaler.referenceResolution = new Vector2(1920, 1080);
            FitCanvasScaler();
            rootGroup = root.GetComponent<CanvasGroup>();
            rootGroup.alpha = 1f;

            // 1. Opaque deep-space base (zero bleed-through from Lobby behind)
            var opaqueBase = ProgressionUi.Shape("Opaque Base", root.transform, 0, 0, 1920, 1080, new Color(0.014f, 0.024f, 0.055f, 1f), Color.clear);
            opaqueBase.geometry = LobbyShape.Geometry.Box;
            opaqueBase.raycastTarget = true;
            StretchFull(opaqueBase.rectTransform);

            // 2. Full-screen Gundam Key Art with subtle parallax overscan container
            var artFrame = new GameObject("Splash Art Container", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            artFrame.SetParent(root.transform, false);
            StretchFull(artFrame);

            var artGo = new GameObject("Splash Key Art", typeof(RectTransform), typeof(RawImage));
            artGo.transform.SetParent(artFrame, false);
            splashImage = artGo.GetComponent<RawImage>();
            splashImage.raycastTarget = false;
            splashRt = splashImage.rectTransform;
            StretchFull(splashRt);
            splashRt.localScale = Vector3.one * 1.05f; // Overscan for silky parallax & breathing zoom

            var tex = Resources.Load<Texture2D>("LoginSplashArt");
            if (tex != null)
            {
                splashImage.texture = tex;
                splashImage.color = Color.white;
                var fitter = artGo.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = tex.width / (float)Mathf.Max(1, tex.height);
            }
            else
            {
                generatedFallbackBg = CreateFallbackSpaceBackdrop();
                splashImage.texture = generatedFallbackBg;
                splashImage.color = Color.white;
            }

            // 3. Minimal clean top/bottom legibility gradient only (keeps 4K Gundam artwork crystal-clear)
            var vigGo = new GameObject("Atmospheric Vignette", typeof(RectTransform), typeof(Image));
            vigGo.transform.SetParent(root.transform, false);
            var vigImg = vigGo.GetComponent<Image>();
            vigImg.sprite = vignetteSprite;
            vigImg.color = Color.white;
            vigImg.raycastTarget = false;
            StretchFull(vigImg.rectTransform);

            // 4. Ambient floating ember dots disabled so 4K key art stays razor-clean without speckled particles
            // (Keep embers array empty so Update loop safely skips them)

            // 5. Invisible click catcher to dismiss dropdown menus cleanly
            var dismissGo = new GameObject("Dropdown Dismiss Catcher", typeof(RectTransform), typeof(Image), typeof(Button));
            dismissGo.transform.SetParent(root.transform, false);
            var dImg = dismissGo.GetComponent<Image>();
            dImg.color = Color.clear;
            dImg.raycastTarget = true;
            StretchFull(dImg.rectTransform);
            var dBtn = dismissGo.GetComponent<Button>();
            dBtn.transition = Selectable.Transition.None;
            dBtn.onClick.AddListener(CloseAllDropdowns);

            // 6. Responsive Top Header Strip (anchored to Top-Left & Top-Right)
            BuildTopHeaderStrip(root.transform);

            // 7. Main Auth Splash Panel (Center Emblem Crest + Layered Cyber-Glass Console + Bottom Event Ribbon)
            BuildAuthSplashPanel(root.transform);

            // 8. Dark dim scrim + Post-Registration Choice Card
            var dimShape = ProgressionUi.Shape("Choice Dim", root.transform, 0, 0, 1920, 1080, new Color(0.005f, 0.014f, 0.032f, 0.84f), Color.clear);
            dimShape.geometry = LobbyShape.Geometry.Box;
            dimShape.raycastTarget = true;
            StretchFull(dimShape.rectTransform);
            modalDimOverlay = dimShape.gameObject;
            modalDimOverlay.SetActive(false);

            BuildChoiceCard(root.transform);
        }

        void BuildAmbientEmbers(Transform parent)
        {
            var layer = new GameObject("Ambient Embers", typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(parent, false);
            StretchFull(layer);

            var rng = new System.Random(202608);
            for (int i = 0; i < EmberCount; i++)
            {
                var go = new GameObject("Ember_" + i, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(layer, false);
                var img = go.GetComponent<Image>();
                img.sprite = softGlowSprite;
                img.raycastTarget = false;
                bool warm = (i % 3) != 0;
                float sz = Mathf.Lerp(5f, 16f, (float)rng.NextDouble());
                float baseA = Mathf.Lerp(0.24f, 0.68f, (float)rng.NextDouble());
                img.color = warm ? new Color(1.0f, 0.78f, 0.32f, baseA) : new Color(0.26f, 0.92f, 1.0f, baseA);

                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(sz, sz);

                // Distribute mostly across left & right action zones so center stays clean
                float xNorm = (float)rng.NextDouble();
                float px = (xNorm < 0.5f)
                    ? Mathf.Lerp(-940f, -260f, xNorm * 2f)
                    : Mathf.Lerp(260f, 940f, (xNorm - 0.5f) * 2f);
                float py = Mathf.Lerp(-540f, 540f, (float)rng.NextDouble());
                rt.anchoredPosition = new Vector2(px, py);

                embers[i] = new EmberParticle
                {
                    rt = rt,
                    img = img,
                    pos = new Vector2(px, py),
                    speedY = Mathf.Lerp(18f, 52f, (float)rng.NextDouble()),
                    swayAmp = Mathf.Lerp(12f, 34f, (float)rng.NextDouble()),
                    swayFreq = Mathf.Lerp(0.6f, 1.6f, (float)rng.NextDouble()),
                    phase = (float)rng.NextDouble() * Mathf.PI * 2f,
                    baseAlpha = baseA
                };
            }
        }

        void BuildTopHeaderStrip(Transform parent)
        {
            // Top-Left: Game Title + subtle subtitle
            var tl = new GameObject("TopLeftHeader", typeof(RectTransform)).GetComponent<RectTransform>();
            tl.SetParent(parent, false);
            tl.anchorMin = tl.anchorMax = tl.pivot = new Vector2(0f, 1f);
            tl.anchoredPosition = new Vector2(28f, -16f);
            tl.sizeDelta = new Vector2(520f, 44f);

            var title = MakeShadowLabel(tl, "AR Transformer Gundam", 0, 0, 380, 36, 23f, Color.white, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            title.raycastTarget = false;

            // Top-Right: Music Toggle Pill + Live Cloud Status Pill + Version
            var tr = new GameObject("TopRightHeader", typeof(RectTransform)).GetComponent<RectTransform>();
            tr.SetParent(parent, false);
            tr.anchorMin = tr.anchorMax = tr.pivot = new Vector2(1f, 1f);
            tr.anchoredPosition = new Vector2(-28f, -16f);
            tr.sizeDelta = new Vector2(636f, 44f);

            topMusicBtnShape = ProgressionUi.Shape("TopMusicToggle", tr, 0, 3, 140, 28, new Color(0.05f, 0.14f, 0.24f, 0.90f), new Color(0.20f, 0.72f, 0.86f, 0.80f));
            topMusicBtnShape.cut = 8f;
            topMusicBtnShape.thickness = 1.2f;
            topMusicBtnShape.raycastTarget = true;
            var musBtn = topMusicBtnShape.gameObject.AddComponent<Button>();
            musBtn.targetGraphic = topMusicBtnShape;
            musBtn.navigation = new Navigation { mode = Navigation.Mode.None };
            musBtn.onClick.AddListener(GundamBgmManager.ToggleMute);
            topMusicBtnLabel = MakeLabel(topMusicBtnShape.transform, "[M] NHẠC: BẬT", 6, 0, 128, 28, 13.5f, BrightCyan, FontStyles.Bold, align: TextAlignmentOptions.Center);
            topMusicBtnLabel.raycastTarget = false;
            GundamBgmManager.StateChanged -= RefreshTopMusicButton;
            GundamBgmManager.StateChanged += RefreshTopMusicButton;
            RefreshTopMusicButton();

            var pill = ProgressionUi.Shape("TopCloudPill", tr, 152, 3, 252, 28, new Color(0.03f, 0.07f, 0.14f, 0.84f), new Color(0.20f, 0.72f, 0.86f, 0.65f));
            pill.cut = 8f;
            pill.thickness = 1.2f;
            pill.raycastTarget = false;

            topCloudDot = ProgressionUi.Shape("Dot", pill.transform, 12, 9, 10, 10, Cyan, Color.clear);
            topCloudDot.geometry = LobbyShape.Geometry.Diamond;
            topCloudDot.raycastTarget = false;

            topCloudBadgeText = MakeLabel(pill.transform, "Ping: ...", 30, 0, 212, 28, 13.5f, BrightCyan, FontStyles.Bold, align: TextAlignmentOptions.MidlineLeft);
            topCloudBadgeText.raycastTarget = false;

            var ver = MakeShadowLabel(tr, GameVersionLabel, 412, 0, 224, 34, 21f, new Color(0.92f, 0.96f, 1f, 0.96f), FontStyles.Bold, TextAlignmentOptions.MidlineRight);
            ver.raycastTarget = false;
        }

        void RefreshTopMusicButton()
        {
            if (!topMusicBtnLabel) return;
            bool muted = GundamBgmManager.IsMuted;
            topMusicBtnLabel.text = muted ? "[M] NHẠC: TẮT" : "[M] NHẠC: BẬT";
            topMusicBtnLabel.color = muted ? Muted : BrightCyan;
            if (topMusicBtnShape)
            {
                topMusicBtnShape.color = muted ? new Color(0.14f, 0.07f, 0.09f, 0.88f) : new Color(0.05f, 0.16f, 0.28f, 0.92f);
                topMusicBtnShape.border = muted ? new Color(0.70f, 0.32f, 0.34f, 0.78f) : new Color(0.20f, 0.72f, 0.86f, 0.80f);
                topMusicBtnShape.SetVerticesDirty();
            }
        }

        void BuildAuthSplashPanel(Transform parent)
        {
            var holder = new GameObject("Auth Splash Panel", typeof(RectTransform)).GetComponent<RectTransform>();
            holder.SetParent(parent, false);
            StretchFull(holder);
            authPanel = holder.gameObject;

            // ── CENTER-ANCHORED STAGE (keeps Crest + Console perfectly centered on ANY aspect ratio!) ──
            var centerStage = new GameObject("CenterStage", typeof(RectTransform)).GetComponent<RectTransform>();
            centerStage.SetParent(holder, false);
            centerStage.anchorMin = centerStage.anchorMax = centerStage.pivot = new Vector2(0.5f, 0.5f);
            centerStage.anchoredPosition = new Vector2(0f, 22f);
            centerStage.sizeDelta = new Vector2(920f, 900f);

            // 1. AAA GAME EMBLEM CREST (Top of CenterStage)
            crestRootRt = new GameObject("GameCrest", typeof(RectTransform)).GetComponent<RectTransform>();
            crestRootRt.SetParent(centerStage, false);
            crestRootRt.anchorMin = crestRootRt.anchorMax = crestRootRt.pivot = new Vector2(0.5f, 1f);
            crestRootRt.anchoredPosition = new Vector2(0f, 0f);
            crestRootRt.sizeDelta = new Vector2(920f, 228f);

            // Soft radial bloom behind crest
            var crestGlowGo = new GameObject("CrestBloom", typeof(RectTransform), typeof(Image));
            crestGlowGo.transform.SetParent(crestRootRt, false);
            var cgImg = crestGlowGo.GetComponent<Image>();
            cgImg.sprite = softGlowSprite;
            cgImg.color = new Color(0.14f, 0.62f, 0.96f, 0.24f);
            cgImg.raycastTarget = false;
            var cgr = cgImg.rectTransform;
            cgr.anchorMin = cgr.anchorMax = cgr.pivot = new Vector2(0.5f, 0.5f);
            cgr.sizeDelta = new Vector2(780f, 220f);

            // Top badge with symmetric metallic wing bars
            var wingL = ProgressionUi.Shape("WingL", crestRootRt, 114, 20, 124, 3, WarmGold, Color.clear);
            wingL.geometry = LobbyShape.Geometry.Box;
            wingL.raycastTarget = false;
            var wingR = ProgressionUi.Shape("WingR", crestRootRt, 682, 20, 124, 3, WarmGold, Color.clear);
            wingR.geometry = LobbyShape.Geometry.Box;
            wingR.raycastTarget = false;
            var gemL = ProgressionUi.Shape("GemL", crestRootRt, 244, 15, 12, 12, Gold, Color.clear);
            gemL.geometry = LobbyShape.Geometry.Diamond;
            gemL.raycastTarget = false;
            var gemR = ProgressionUi.Shape("GemR", crestRootRt, 664, 15, 12, 12, Gold, Color.clear);
            gemR.geometry = LobbyShape.Geometry.Diamond;
            gemR.raycastTarget = false;

            var topTag = ProgressionUi.Shape("TopTag", crestRootRt, 266, 6, 388, 30, new Color(0.03f, 0.08f, 0.16f, 0.88f), new Color(0.95f, 0.74f, 0.28f, 0.85f));
            topTag.cut = 9f;
            topTag.thickness = 1.3f;
            topTag.raycastTarget = false;
            MakeShadowLabel(topTag.transform, "HỌC VIỆN CƠ GIÁP  ·  CHIẾN TRƯỜNG QUỸ ĐẠO", 8, 0, 372, 30, 14.5f, Gold, FontStyles.Bold, TextAlignmentOptions.Center, shadowOffset: 1.4f);

            // Metallic Gradient Title: AR TRANSFORMER
            var titleTop = MakeShadowLabel(crestRootRt, "AR TRANSFORMER", 0, 38, 920, 68, 54f, Color.white, FontStyles.Bold, TextAlignmentOptions.Center, shadowOffset: 4f);
            titleTop.characterSpacing = 5f;
            titleTop.enableVertexGradient = true;
            titleTop.colorGradient = new VertexGradient(
                new Color(1.0f, 0.96f, 0.76f, 1f),
                new Color(1.0f, 0.96f, 0.76f, 1f),
                new Color(0.96f, 0.64f, 0.14f, 1f),
                new Color(0.96f, 0.64f, 0.14f, 1f));
            titleTop.raycastTarget = false;

            // Metallic Gradient Title: GUNDAM
            var titleMain = MakeShadowLabel(crestRootRt, "GUNDAM", 0, 102, 920, 76, 66f, Color.white, FontStyles.Bold, TextAlignmentOptions.Center, shadowOffset: 4.5f);
            titleMain.characterSpacing = 14f;
            titleMain.enableVertexGradient = true;
            titleMain.colorGradient = new VertexGradient(
                new Color(0.98f, 0.99f, 1.0f, 1f),
                new Color(0.98f, 0.99f, 1.0f, 1f),
                new Color(0.18f, 0.86f, 1.0f, 1f),
                new Color(0.18f, 0.86f, 1.0f, 1f));
            titleMain.raycastTarget = false;

            // Event Plaque beneath Logo
            var plaque = ProgressionUi.Shape("EventPlaque", crestRootRt, 240, 184, 440, 38, new Color(0.03f, 0.07f, 0.15f, 0.90f), Gold);
            plaque.cut = 11f;
            plaque.thickness = 1.6f;
            plaque.raycastTarget = false;
            var pBarL = ProgressionUi.Shape("PBarL", plaque.transform, 14, 15, 22, 8, Cyan, Color.clear);
            pBarL.cut = 3f;
            pBarL.raycastTarget = false;
            var pBarR = ProgressionUi.Shape("PBarR", plaque.transform, 404, 15, 22, 8, Cyan, Color.clear);
            pBarR.cut = 3f;
            pBarR.raycastTarget = false;
            MakeShadowLabel(plaque.transform, "ĐẠI CHIẾN LÃNH ĐỊA BOSS  ·  2026", 44, 0, 352, 38, 18.5f, Color.white, FontStyles.Bold, TextAlignmentOptions.Center, shadowOffset: 1.8f);

            // 2. ROOMY LAYERED CYBER-GLASS LOGIN/REGISTER CONSOLE (width 756px — generous breathing room for all labels & rounded pills!)
            const float cw = 756f;
            consoleRootRt = new GameObject("AuthConsole", typeof(RectTransform)).GetComponent<RectTransform>();
            consoleRootRt.SetParent(centerStage, false);
            consoleRootRt.anchorMin = consoleRootRt.anchorMax = consoleRootRt.pivot = new Vector2(0.5f, 1f);
            consoleRootRt.anchoredPosition = new Vector2(0f, -234f);
            consoleRootRt.sizeDelta = new Vector2(cw, 508f);

            // Soft ambient bloom behind console
            var glowGo = new GameObject("ConsoleOuterGlow", typeof(RectTransform), typeof(Image));
            glowGo.transform.SetParent(consoleRootRt, false);
            var glowImg = glowGo.GetComponent<Image>();
            glowImg.sprite = softGlowSprite;
            glowImg.color = new Color(0.10f, 0.56f, 0.88f, 0.24f);
            glowImg.raycastTarget = false;
            consoleGlowRt = glowImg.rectTransform;
            consoleGlowRt.anchorMin = consoleGlowRt.anchorMax = consoleGlowRt.pivot = new Vector2(0.5f, 1f);
            consoleGlowRt.anchoredPosition = new Vector2(0f, 24f);
            consoleGlowRt.sizeDelta = new Vector2(cw + 120f, 560f);

            // Frosted gradient glass body with smooth rounded corners + subtle scanlines
            var glassGo = new GameObject("ConsoleGlassBody", typeof(RectTransform), typeof(Image));
            glassGo.transform.SetParent(consoleRootRt, false);
            var glassImg = glassGo.GetComponent<Image>();
            glassImg.sprite = panelGlassSprite;
            glassImg.color = Color.white;
            glassImg.raycastTarget = true;
            consoleBgRt = glassImg.rectTransform;
            consoleBgRt.anchorMin = consoleBgRt.anchorMax = consoleBgRt.pivot = new Vector2(0.5f, 1f);
            consoleBgRt.anchoredPosition = Vector2.zero;
            consoleBgRt.sizeDelta = new Vector2(cw, 508f);

            // Top glowing accent bar inside rounded glass header
            var topAccent = ProgressionUi.Shape("TopAccent", consoleBgRt, 160, 2, cw - 320, 3.5f, Gold, Color.clear);
            topAccent.geometry = LobbyShape.Geometry.Box;
            topAccent.raycastTarget = false;

            // ── TOP MODE TABS inside Console: ĐĂNG NHẬP | ĐĂNG KÝ TÀI KHOẢN ──
            var tabStrip = ProgressionUi.Rect("ModeTabs", consoleRootRt, 34, 18, cw - 68, 46);
            var tabDivider = ProgressionUi.Shape("TabDivider", tabStrip, 0, 44, cw - 68, 1.5f, new Color(0.24f, 0.56f, 0.74f, 0.42f), Color.clear);
            tabDivider.geometry = LobbyShape.Geometry.Box;
            tabDivider.raycastTarget = false;

            float halfTabW = (cw - 68f) * 0.5f;
            loginTabBtn = MakeTabButton("LoginTab", "ĐĂNG NHẬP", tabStrip, 0, 0, halfTabW, 44, () => SwitchMode(false), out loginTabBar, out loginTabText);
            registerTabBtn = MakeTabButton("RegisterTab", "ĐĂNG KÝ TÀI KHOẢN", tabStrip, halfTabW, 0, halfTabW, 44, () => SwitchMode(true), out registerTabBar, out registerTabText);

            // ── ROOMY FORM ROWS ──
            const float rx = 34f;
            const float rw = cw - 68f; // 688px
            const float lblW = 136f;
            const float inpX = 150f;
            const float inpW = 474f;
            const float btnX = 634f;
            const float btnW = 54f;
            const float rowH = 54f;

            // Row 1: Máy chủ (Login mode)
            serverRowRt = ProgressionUi.Rect("ServerRow", consoleRootRt, rx, 84, rw, rowH);
            serverRow = serverRowRt.gameObject;
            MakeShadowLabel(serverRowRt, "Máy chủ:", 0, 0, lblW, rowH, 20.5f, new Color(0.92f, 0.96f, 1f, 1f), FontStyles.Bold, TextAlignmentOptions.MidlineRight, shadowOffset: 1.6f);

            var serverBar = ProgressionUi.Shape("ServerField", serverRowRt, inpX, 0, inpW, rowH, InputBg, InputBorder);
            serverBar.cut = 10f;
            serverBar.thickness = 1.6f;
            serverBar.raycastTarget = true;
            var sBtn = serverBar.gameObject.AddComponent<Button>();
            sBtn.targetGraphic = serverBar;
            sBtn.transition = Selectable.Transition.None;
            sBtn.onClick.AddListener(ToggleServerDropdown);
            var sHover = serverBar.gameObject.AddComponent<LobbyHover>();
            sHover.surface = serverBar;
            sHover.normal = InputBg;
            sHover.hover = new Color(0.09f, 0.16f, 0.27f, 0.98f);
            sHover.pressed = new Color(0.04f, 0.09f, 0.17f, 0.98f);

            AddFieldLeftIcon(serverBar.transform, serverIconSprite, Cyan);
            serverValueLabel = MakeLabel(serverBar.transform, AuthSession.Servers[AuthSession.SelectedServerIndex].Label, 48, 0, inpW - 166, rowH, 18.5f, Color.white, FontStyles.Bold, align: TextAlignmentOptions.MidlineLeft);
            serverValueLabel.raycastTarget = false;

            // Smooth rounded inline server status pill with generous right clearance
            var sPillRt = ProgressionUi.Rect("ServerHealthBadge", serverBar.transform, inpW - 108, 12, 96, 30);
            var sPillImg = sPillRt.gameObject.AddComponent<Image>();
            sPillImg.sprite = statusBadgeSprite;
            sPillImg.color = Color.white;
            sPillImg.raycastTarget = false;
            serverStatusDot = ProgressionUi.Shape("SDot", sPillRt, 10, 10, 9, 9, Green, Color.clear);
            serverStatusDot.geometry = LobbyShape.Geometry.Diamond;
            serverStatusDot.raycastTarget = false;
            serverStatusPillText = MakeLabel(sPillRt, "MƯỢT", 24, 0, 66, 30, 13f, Green, FontStyles.Bold, align: TextAlignmentOptions.MidlineLeft);
            serverStatusPillText.raycastTarget = false;

            serverDropdownBtn = MakeSquareIconButton("ServerDropBtn", serverRowRt, btnX, 0, btnW, rowH, arrowDownSprite, ToggleServerDropdown, out _);

            // Row 2: Tài khoản
            accountRowRt = ProgressionUi.Rect("AccountRow", consoleRootRt, rx, 154, rw, rowH);
            accountRow = accountRowRt.gameObject;
            MakeShadowLabel(accountRowRt, "Tài khoản:", 0, 0, lblW, rowH, 20.5f, new Color(0.92f, 0.96f, 1f, 1f), FontStyles.Bold, TextAlignmentOptions.MidlineRight, shadowOffset: 1.6f);
            usernameInput = MakeInputField("UsernameInput", "Nhập tài khoản (3–24 ký tự)...", accountRowRt, inpX, 0, inpW, rowH, 24, false, userIconSprite);
            usernameInput.onValueChanged.AddListener(OnUsernameChanged);
            accountDropdownBtn = MakeSquareIconButton("AccountDropBtn", accountRowRt, btnX, 0, btnW, rowH, arrowDownSprite, ToggleAccountDropdown, out _);

            // Row 3: Tên Chỉ huy (Register mode)
            commanderRowRt = ProgressionUi.Rect("CommanderRow", consoleRootRt, rx, 152, rw, rowH);
            commanderRow = commanderRowRt.gameObject;
            MakeShadowLabel(commanderRowRt, "Tên Chỉ huy:", 0, 0, lblW, rowH, 19.5f, new Color(0.92f, 0.96f, 1f, 1f), FontStyles.Bold, TextAlignmentOptions.MidlineRight, shadowOffset: 1.6f);
            commanderInput = MakeInputField("CommanderInput", "Tên hiển thị trong game (VD: Kira, Amuro...)", commanderRowRt, inpX, 0, inpW + 64f, rowH, 20, false, starIconSprite);

            // Row 4: Mật khẩu
            passwordRowRt = ProgressionUi.Rect("PasswordRow", consoleRootRt, rx, 224, rw, rowH);
            passwordRow = passwordRowRt.gameObject;
            MakeShadowLabel(passwordRowRt, "Mật khẩu:", 0, 0, lblW, rowH, 20.5f, new Color(0.92f, 0.96f, 1f, 1f), FontStyles.Bold, TextAlignmentOptions.MidlineRight, shadowOffset: 1.6f);
            passwordInput = MakeInputField("PasswordInput", "Nhập mật khẩu...", passwordRowRt, inpX, 0, inpW, rowH, 64, true, lockIconSprite);
            passwordInput.onValueChanged.AddListener(OnPasswordChanged);
            passEyeBtn = MakeSquareIconButton("PasswordEyeBtn", passwordRowRt, btnX, 0, btnW, rowH, eyeClosedSprite, TogglePasswordVisibility, out passEyeIcon);

            // Row 5: Nhập lại MK (Register mode)
            confirmRowRt = ProgressionUi.Rect("ConfirmRow", consoleRootRt, rx, 290, rw, rowH);
            confirmRow = confirmRowRt.gameObject;
            MakeShadowLabel(confirmRowRt, "Nhập lại MK:", 0, 0, lblW, rowH, 19.5f, new Color(0.92f, 0.96f, 1f, 1f), FontStyles.Bold, TextAlignmentOptions.MidlineRight, shadowOffset: 1.6f);
            confirmInput = MakeInputField("ConfirmInput", "Nhập lại mật khẩu để xác nhận...", confirmRowRt, inpX, 0, inpW, rowH, 64, true, lockIconSprite);
            confirmInput.onValueChanged.AddListener(_ => UpdateRegisterStrengthUi());
            confirmEyeBtn = MakeSquareIconButton("ConfirmEyeBtn", confirmRowRt, btnX, 0, btnW, rowH, eyeClosedSprite, ToggleConfirmVisibility, out confirmEyeIcon);

            // Row 5b: Live Password Strength & Match bar (Register mode only)
            strengthRowRt = ProgressionUi.Rect("StrengthRow", consoleRootRt, rx + inpX, 352, inpW + 64f, 26);
            strengthRow = strengthRowRt.gameObject;
            for (int i = 0; i < 3; i++)
            {
                var seg = new GameObject("StrBar_" + i, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                seg.rectTransform.SetParent(strengthRowRt, false);
                seg.rectTransform.anchorMin = seg.rectTransform.anchorMax = seg.rectTransform.pivot = new Vector2(0f, 1f);
                seg.rectTransform.anchoredPosition = new Vector2(i * 60f, -9f);
                seg.rectTransform.sizeDelta = new Vector2(54f, 6f);
                seg.color = new Color(0.18f, 0.26f, 0.34f, 0.7f);
                seg.raycastTarget = false;
                strengthBars[i] = seg;
            }
            strengthLabel = MakeLabel(strengthRowRt, "Độ mạnh: —", 186, 0, 174, 24, 14f, DimText, FontStyles.Bold, align: TextAlignmentOptions.MidlineLeft);
            matchLabel = MakeLabel(strengthRowRt, "", 362, 0, 176, 24, 14f, Green, FontStyles.Bold, align: TextAlignmentOptions.MidlineRight);

            // Row 6: Utility Row (Remember Me left | Bordered Rounded Pill Button for Register/Login right!)
            utilityRowRt = ProgressionUi.Rect("UtilityRow", consoleRootRt, rx + inpX, 294, inpW + 64f, 40);
            rememberBtn = MakeRememberToggle(utilityRowRt, 0, 3, 224, 34);
            modeSwitchBtn = MakeRoundedPillButton("ModeSwitchBtn", "Chưa có tài khoản? Đăng ký", utilityRowRt, 246, 2, 292, 36, 16f, Gold, registerPillSprite, () => SwitchMode(!isRegisterMode), out modeSwitchLabel);

            // Row 7: Hero Launch CTA Button ("VÀO GAME") — smooth rounded pill silhouette with animated light-sweep!
            submitHolderRt = ProgressionUi.Rect("SubmitHolder", consoleRootRt, (cw - 416f) * 0.5f, 354, 416f, 64f);
            submitBtn = MakeHeroLauncherButton("EnterGameBtn", "VÀO GAME", submitHolderRt, 0, 0, 416f, 64f, OnSubmitClicked, out submitBtnGlowImg, out submitLabel, out submitSheenRt);

            // Row 8: Clean Secondary Row (Rounded Guest / Quick Test Pill + Keyboard hint with ample spacing)
            subActionRowRt = ProgressionUi.Rect("SubActionRow", consoleRootRt, rx, 440, rw, 42);
            var dividerThin = ProgressionUi.Shape("SubDivider", subActionRowRt, 48, 0, rw - 96, 1, new Color(0.24f, 0.52f, 0.68f, 0.32f), Color.clear);
            dividerThin.geometry = LobbyShape.Geometry.Box;
            dividerThin.raycastTarget = false;

            if (CloudSyncClient.IsSecondaryInstance)
            {
                quickTestBtn = MakeRoundedPillButton("QuickTestBtn", "Chơi thử nhanh (2 người trực tuyến)", subActionRowRt, 12, 8, 266, 32, 15f, Gold, guestPillSprite, OnQuickTestPilotClicked, out _);
            }
            else
            {
                guestBtn = MakeRoundedPillButton("GuestBtn", "Chơi Khách (Offline)", subActionRowRt, 12, 8, 196, 32, 15f, BrightCyan, guestPillSprite, OnGuestClicked, out _);
            }
            var kbTip = MakeLabel(subActionRowRt, "Enter: Vào Game  ·  Tab: Chuyển ô", 356, 10, 320, 28, 14.5f, DimText, FontStyles.Normal, align: TextAlignmentOptions.MidlineRight);
            kbTip.raycastTarget = false;

            // Row 9: Status / Error Feedback Pill directly beneath Console
            var sPillErr = ProgressionUi.Shape("StatusPill", consoleRootRt, 28, 518, cw - 56, 62, new Color(0.04f, 0.06f, 0.13f, 0.94f), new Color(0.26f, 0.80f, 0.96f, 0.78f));
            sPillErr.cut = 10f;
            sPillErr.thickness = 1.4f;
            sPillErr.raycastTarget = false;
            statusPillGo = sPillErr.gameObject;
            statusPillRt = sPillErr.rectTransform;
            statusLabel = MakeShadowLabel(sPillErr.transform, "", 16, 4, cw - 88, 54, 15.5f, ErrorRed, FontStyles.Bold, TextAlignmentOptions.Center, wrap: true, shadowOffset: 1.2f);
            statusLabel.enableAutoSizing = true;
            statusLabel.fontSizeMin = 12f;
            statusLabel.fontSizeMax = 15.5f;
            statusPillGo.SetActive(false);

            // 3. BOTTOM EVENT RIBBON (anchored cleanly to BOTTOM-CENTER so it is NEVER clipped on any monitor!)
            var bottomRibbon = new GameObject("BottomEventRibbon", typeof(RectTransform)).GetComponent<RectTransform>();
            bottomRibbon.SetParent(holder, false);
            bottomRibbon.anchorMin = bottomRibbon.anchorMax = bottomRibbon.pivot = new Vector2(0.5f, 0f);
            bottomRibbon.anchoredPosition = new Vector2(0f, 16f);
            bottomRibbon.sizeDelta = new Vector2(1060f, 50f);

            var bPlate = ProgressionUi.Shape("RibbonPlate", bottomRibbon, 0, 0, 1060, 50, new Color(0.03f, 0.05f, 0.12f, 0.90f), Gold);
            bPlate.cut = 16f;
            bPlate.thickness = 2.0f;
            bPlate.raycastTarget = false;

            var bInner = ProgressionUi.Shape("RibbonInner", bPlate.transform, 9, 6, 1042, 38, Color.clear, new Color(0.22f, 0.86f, 1.0f, 0.42f));
            bInner.cut = 12f;
            bInner.thickness = 1.1f;
            bInner.raycastTarget = false;

            var bGemL = ProgressionUi.Shape("BGemL", bPlate.transform, 22, 15, 20, 20, Gold, Color.clear);
            bGemL.geometry = LobbyShape.Geometry.Diamond;
            bGemL.raycastTarget = false;
            var bGemR = ProgressionUi.Shape("BGemR", bPlate.transform, 1018, 15, 20, 20, Gold, Color.clear);
            bGemR.geometry = LobbyShape.Geometry.Diamond;
            bGemR.raycastTarget = false;

            var bottomText = MakeShadowLabel(bPlate.transform, "SỰ KIỆN: CHINH PHỤC VÀNH ĐAI QUỸ ĐẠO  ·  LÃNH ĐỊA BOSS VŨ ĐIỆU  ·  ONLINE", 54, 0, 952, 50, 20f, new Color(1.0f, 0.90f, 0.48f, 1f), FontStyles.Bold, TextAlignmentOptions.Center, shadowOffset: 1.8f);
            bottomText.raycastTarget = false;

            // 4. DROPDOWN POPUPS (parented inside consoleRootRt last so they render above all form fields!)
            serverDropdownMenu = BuildServerDropdownMenu(consoleRootRt, rx + inpX, 84 + rowH + 6, inpW + 64f);
            accountDropdownMenu = BuildAccountDropdownContainer(consoleRootRt, rx + inpX, 154 + rowH + 6, inpW + 64f);
            CloseAllDropdowns();
        }

        GameObject BuildServerDropdownMenu(Transform parent, float x, float y, float w)
        {
            float itemH = 48f;
            float totalH = AuthSession.Servers.Length * itemH + 12f;
            var box = ProgressionUi.Shape("ServerDropdownMenu", parent, x, y, w, totalH, new Color(0.025f, 0.055f, 0.115f, 0.99f), Gold);
            box.cut = 10f;
            box.thickness = 1.8f;
            box.raycastTarget = true;

            for (int i = 0; i < AuthSession.Servers.Length; i++)
            {
                int idx = i;
                var entry = AuthSession.Servers[i];
                var row = ProgressionUi.Shape("ServerOpt_" + i, box.transform, 6, 6 + i * itemH, w - 12, itemH - 4, new Color(0.06f, 0.11f, 0.20f, 0.96f), new Color(0.22f, 0.48f, 0.64f, 0.55f));
                row.cut = 7f;
                row.thickness = 1f;
                row.raycastTarget = true;

                var btn = row.gameObject.AddComponent<Button>();
                btn.targetGraphic = row;
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => SelectServer(idx));

                var hover = row.gameObject.AddComponent<LobbyHover>();
                hover.surface = row;
                hover.normal = row.color;
                hover.hover = new Color(0.12f, 0.26f, 0.39f, 1f);
                hover.pressed = new Color(0.18f, 0.36f, 0.50f, 1f);

                var dot = ProgressionUi.Shape("Dot", row.transform, 14, 16, 11, 11, entry.ForceOffline ? Gold : Green, Color.clear);
                dot.geometry = LobbyShape.Geometry.Diamond;
                dot.raycastTarget = false;

                var lbl = MakeLabel(row.transform, entry.Label, 34, 0, w - 134, itemH - 4, 17.5f, Color.white, FontStyles.Bold, align: TextAlignmentOptions.MidlineLeft);
                lbl.raycastTarget = false;

                var tag = MakeLabel(row.transform, entry.ForceOffline ? "CỤC BỘ" : "MƯỢT", w - 108, 0, 86, itemH - 4, 14f, entry.ForceOffline ? Gold : Green, FontStyles.Bold, align: TextAlignmentOptions.MidlineRight);
                tag.raycastTarget = false;
            }
            return box.gameObject;
        }

        GameObject BuildAccountDropdownContainer(Transform parent, float x, float y, float w)
        {
            var box = ProgressionUi.Shape("AccountDropdownMenu", parent, x, y, w, 60, new Color(0.025f, 0.055f, 0.115f, 0.99f), Gold);
            box.cut = 10f;
            box.thickness = 1.8f;
            box.raycastTarget = true;
            return box.gameObject;
        }

        void RebuildAccountDropdownItems()
        {
            if (!accountDropdownMenu) return;
            var rt = (RectTransform)accountDropdownMenu.transform;
            for (int i = rt.childCount - 1; i >= 0; i--)
                Destroy(rt.GetChild(i).gameObject);

            var users = AuthSession.GetSavedUsernames();
            float w = rt.sizeDelta.x;
            float itemH = 44f;

            if (users.Count == 0)
            {
                rt.sizeDelta = new Vector2(w, 54f);
                var emptyLbl = MakeLabel(rt, "Chưa có tài khoản nào được lưu trên máy", 16, 0, w - 32, 54f, 16.5f, Muted, FontStyles.Normal, align: TextAlignmentOptions.MidlineLeft);
                emptyLbl.raycastTarget = false;
                return;
            }

            int count = Mathf.Min(users.Count, 5);
            rt.sizeDelta = new Vector2(w, count * itemH + 12f);
            for (int i = 0; i < count; i++)
            {
                string picked = users[i];
                bool hasToken = AuthSession.CanResumeRememberedUser(picked);

                var row = ProgressionUi.Shape("AccOpt_" + i, rt, 6, 6 + i * itemH, w - 12, itemH - 4, new Color(0.06f, 0.11f, 0.20f, 0.96f), new Color(0.22f, 0.48f, 0.64f, 0.55f));
                row.cut = 7f;
                row.thickness = 1f;
                row.raycastTarget = true;

                var btn = row.gameObject.AddComponent<Button>();
                btn.targetGraphic = row;
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => SelectSavedAccount(picked));

                var hover = row.gameObject.AddComponent<LobbyHover>();
                hover.surface = row;
                hover.normal = row.color;
                hover.hover = new Color(0.12f, 0.26f, 0.39f, 1f);
                hover.pressed = new Color(0.18f, 0.36f, 0.50f, 1f);

                var lbl = MakeLabel(row.transform, picked, 16, 0, w - 144, itemH - 4, 18f, Color.white, FontStyles.Bold, align: TextAlignmentOptions.MidlineLeft);
                lbl.raycastTarget = false;

                if (hasToken)
                {
                    var badge = MakeLabel(row.transform, "ĐÃ GHI NHỚ", w - 142, 0, 120, itemH - 4, 13.5f, Green, FontStyles.Bold, align: TextAlignmentOptions.MidlineRight);
                    badge.raycastTarget = false;
                }
            }
        }

        void BuildChoiceCard(Transform parent)
        {
            const float modalW = 1040f, modalH = 656f;
            var holder = ProgressionUi.Rect("Onboarding Choice Panel", parent, 0, 0, modalW, modalH);
            holder.anchorMin = holder.anchorMax = new Vector2(0.5f, 0.5f);
            holder.pivot = new Vector2(0.5f, 0.5f);
            holder.anchoredPosition = Vector2.zero;
            choicePanel = holder.gameObject;

            // Soft outer rounded ambient shadow/glow behind modal
            var outerAura = ProgressionUi.Rect("Choice Outer Aura", holder, -14, -14, modalW + 28, modalH + 28).gameObject.AddComponent<Image>();
            outerAura.sprite = RegisterSprite(CreateRoundedRectTexture(534, 342, 22f,
                new Color(0.06f, 0.34f, 0.48f, 0.24f),
                new Color(0.02f, 0.14f, 0.24f, 0.20f),
                new Color(0.95f, 0.72f, 0.22f, 0.16f),
                new Color(0.96f, 0.76f, 0.28f, 0.28f), 2.5f, addTopSpecular: false));
            outerAura.raycastTarget = false;

            // Main smoothly rounded outer card (no jagged bevels or overhanging top bar)
            var frameImg = ProgressionUi.Rect("Choice Frame", holder, 0, 0, modalW, modalH).gameObject.AddComponent<Image>();
            frameImg.sprite = RegisterSprite(CreateRoundedRectTexture(520, 328, 18f,
                new Color(0.032f, 0.088f, 0.142f, 0.985f),
                new Color(0.020f, 0.056f, 0.096f, 0.99f),
                new Color(0.012f, 0.036f, 0.066f, 0.995f),
                new Color(0.96f, 0.76f, 0.28f, 0.95f), 2.0f, addTopSpecular: true));
            frameImg.raycastTarget = true;

            // Centered sleek rounded top gold accent pill inset neatly inside rounded corners
            var topAccent = ProgressionUi.Rect("Choice Top Accent", holder, (modalW - 220f) * 0.5f, 12f, 220f, 5f).gameObject.AddComponent<Image>();
            topAccent.sprite = RegisterSprite(CreateRoundedRectTexture(110, 6, 3f,
                new Color(1f, 0.88f, 0.48f, 1f), Gold, new Color(0.84f, 0.56f, 0.14f, 1f), Color.clear, 0f, addTopSpecular: false));
            topAccent.raycastTarget = false;

            MakeLabel(holder, "CHÀO MỪNG GIA NHẬP   ·   PHÂN LUỒNG TÂN THỦ", 48, 36, 944, 28, 16, Gold, FontStyles.Bold);
            choiceGreeting = MakeLabel(holder, "CHÀO MỪNG CHỈ HUY!", 48, 70, 944, 52, 37, Color.white, FontStyles.Bold);
            var subDesc = MakeLabel(holder,
                "Bạn là người chơi mới hay đã quen thuộc với hệ thống chiến đấu AR Transformer Gundam?\nHãy chọn chế độ phù hợp bên dưới:",
                48, 130, 944, 64, 19.5f, Muted, FontStyles.Normal, wrap: true);
            subDesc.lineSpacing = 6f;

            // ── Option 1: NEW PLAYER (smoothly rounded glowing card) ──
            const float cardX = 48f, cardW = 944f, newY = 212f, newH = 226f;

            newPlayerCardGlowImg = ProgressionUi.Rect("NewPlayerGlow", holder, cardX - 6f, newY - 6f, cardW + 12f, newH + 12f).gameObject.AddComponent<Image>();
            newPlayerCardGlowImg.sprite = RegisterSprite(CreateRoundedRectTexture(478, 119, 16f,
                new Color(0.18f, 0.82f, 1f, 0.22f),
                new Color(0.18f, 0.82f, 1f, 0.16f),
                new Color(0.96f, 0.76f, 0.28f, 0.22f),
                new Color(0.32f, 0.90f, 1f, 0.85f), 2.5f, addTopSpecular: false));
            newPlayerCardGlowImg.raycastTarget = false;

            var newCardRt = ProgressionUi.Rect("NewPlayerBtn", holder, cardX, newY, cardW, newH);
            var newCardImg = newCardRt.gameObject.AddComponent<Image>();
            newCardImg.sprite = RegisterSprite(CreateRoundedRectTexture(472, 113, 14f,
                new Color(0.055f, 0.29f, 0.44f, 0.99f),
                new Color(0.036f, 0.22f, 0.35f, 0.99f),
                new Color(0.022f, 0.15f, 0.25f, 0.995f),
                new Color(0.28f, 0.88f, 1f, 0.98f), 2.0f, addTopSpecular: true));
            newCardImg.raycastTarget = true;
            var newBtn = newCardRt.gameObject.AddComponent<Button>();
            newBtn.targetGraphic = newCardImg;
            newBtn.transition = Selectable.Transition.ColorTint;
            newBtn.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.08f, 1.12f, 1.16f, 1f),
                pressedColor = new Color(0.88f, 0.94f, 0.98f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.7f),
                colorMultiplier = 1f,
                fadeDuration = 0.12f
            };
            newBtn.onClick.AddListener(OnChooseNewPlayer);

            // Smooth rounded gold pill badge with clean breathing room
            var badgeNew = ProgressionUi.Rect("RecBadge", newBtn.transform, 32, 22, 296, 32).gameObject.AddComponent<Image>();
            badgeNew.sprite = RegisterSprite(CreateRoundedRectTexture(296, 32, 16f,
                new Color(1f, 0.86f, 0.40f, 1f),
                new Color(0.95f, 0.74f, 0.20f, 1f),
                new Color(0.84f, 0.58f, 0.12f, 1f),
                new Color(1f, 0.94f, 0.64f, 0.95f), 1.4f, addTopSpecular: true));
            badgeNew.raycastTarget = false;
            var badgeTxt = MakeLabel(badgeNew.transform, "★  KHUYÊN DÙNG · CÓ QUÀ TÂN THỦ", 12, 0, 272, 32, 13.5f, new Color(0.04f, 0.08f, 0.12f, 1f), FontStyles.Bold, align: TextAlignmentOptions.Center);
            badgeTxt.raycastTarget = false;

            var newTitle = MakeLabel(newBtn.transform, "TÔI LÀ NGƯỜI CHƠI MỚI  —  BẮT ĐẦU HƯỚNG DẪN", 32, 64, 824, 40, 25.5f, Color.white, FontStyles.Bold);
            newTitle.raycastTarget = false;
            var newBody = MakeLabel(newBtn.transform,
                "• Chiếu sáng & giải thích chi tiết từng nút, bản đồ và từng loại quái/Boss khi nhấn vào.\n" +
                "• 3 nhiệm vụ thực hành trực tiếp: Chơi thử 1 Map → Mua thử trang bị tại Cửa hàng → Gắn trang bị 3D lên Gundam.\n" +
                "• Hoàn thành nhận thưởng +5.000 Credits, +50 Crystals & mô-đun vũ khí! (Có thể bỏ qua bất cứ lúc nào.)",
                32, 110, 824, 100, 16.5f, new Color(0.86f, 0.95f, 1f, 1f), FontStyles.Normal, wrap: true);
            newBody.lineSpacing = 6f;
            newBody.raycastTarget = false;

            // Right circular chevron indicator on Option 1
            var newArrow = ProgressionUi.Rect("NewArrow", newBtn.transform, cardW - 68f, (newH - 42f) * 0.5f, 42f, 42f).gameObject.AddComponent<Image>();
            newArrow.sprite = RegisterSprite(CreateRoundedRectTexture(42, 42, 21f,
                new Color(0.10f, 0.44f, 0.62f, 0.95f), new Color(0.06f, 0.32f, 0.48f, 0.95f), new Color(0.04f, 0.24f, 0.36f, 0.95f),
                new Color(0.45f, 0.92f, 1f, 0.92f), 1.5f, addTopSpecular: true));
            newArrow.raycastTarget = false;
            var newArrowTxt = MakeLabel(newArrow.transform, "›", 0, -2, 42, 42, 28, Color.white, FontStyles.Bold, align: TextAlignmentOptions.Center);
            newArrowTxt.raycastTarget = false;

            // ── Option 2: SKIP TUTORIAL (smoothly rounded sleek card) ──
            const float skipY = 462f, skipH = 142f;
            var skipCardRt = ProgressionUi.Rect("SkipTutorialBtn", holder, cardX, skipY, cardW, skipH);
            var skipCardImg = skipCardRt.gameObject.AddComponent<Image>();
            skipCardImg.sprite = RegisterSprite(CreateRoundedRectTexture(472, 71, 14f,
                new Color(0.040f, 0.092f, 0.138f, 0.96f),
                new Color(0.026f, 0.064f, 0.100f, 0.97f),
                new Color(0.018f, 0.046f, 0.074f, 0.98f),
                new Color(0.24f, 0.44f, 0.56f, 0.88f), 1.6f, addTopSpecular: false));
            skipCardImg.raycastTarget = true;
            var skipBtn = skipCardRt.gameObject.AddComponent<Button>();
            skipBtn.targetGraphic = skipCardImg;
            skipBtn.transition = Selectable.Transition.ColorTint;
            skipBtn.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.14f, 1.18f, 1.24f, 1f),
                pressedColor = new Color(0.88f, 0.92f, 0.96f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.7f),
                colorMultiplier = 1f,
                fadeDuration = 0.12f
            };
            skipBtn.onClick.AddListener(OnChooseSkipTutorial);

            var skipTitle = MakeLabel(skipBtn.transform, "ĐÃ QUEN GAME  —  BỎ QUA HƯỚNG DẪN", 32, 24, 824, 38, 23, Color.white, FontStyles.Bold);
            skipTitle.raycastTarget = false;
            var skipBody = MakeLabel(skipBtn.transform,
                "Vào thẳng Sảnh chính và tự do trải nghiệm toàn bộ tính năng. Không hiển thị bất kỳ bảng chỉ dẫn hay màn mờ nào.\n(Bạn vẫn có thể mở lại Hướng dẫn Tân thủ sau này trong mục CÀI ĐẶT.)",
                32, 68, 824, 60, 16.5f, Muted, FontStyles.Normal, wrap: true);
            skipBody.lineSpacing = 5f;
            skipBody.raycastTarget = false;

            var skipArrow = ProgressionUi.Rect("SkipArrow", skipBtn.transform, cardW - 68f, (skipH - 42f) * 0.5f, 42f, 42f).gameObject.AddComponent<Image>();
            skipArrow.sprite = RegisterSprite(CreateRoundedRectTexture(42, 42, 21f,
                new Color(0.06f, 0.14f, 0.21f, 0.92f), new Color(0.04f, 0.10f, 0.16f, 0.92f), new Color(0.03f, 0.08f, 0.13f, 0.92f),
                new Color(0.32f, 0.54f, 0.66f, 0.80f), 1.4f, addTopSpecular: false));
            skipArrow.raycastTarget = false;
            var skipArrowTxt = MakeLabel(skipArrow.transform, "›", 0, -2, 42, 42, 28, Muted, FontStyles.Bold, align: TextAlignmentOptions.Center);
            skipArrowTxt.raycastTarget = false;

            choicePanel.SetActive(false);
        }

        // ─── State & Mode Switching ───

        void OpenAuthForm(bool registerTab)
        {
            EnsureUiBuilt();
            StopAllCoroutines();
            fadingOut = false;
            SetLobbyGated(true);
            FitCanvasScaler();
            GundamBgmManager.SetState(BgmState.Login, 0.9f);
            RefreshTopMusicButton();

            root.SetActive(true);
            if (rootGroup) { rootGroup.alpha = 1f; rootGroup.blocksRaycasts = true; rootGroup.interactable = true; }
            authPanel.SetActive(true);
            choicePanel.SetActive(false);
            if (modalDimOverlay) modalDimOverlay.SetActive(false);
            CloseAllDropdowns();

            busy = false;
            showPassword = false;
            showConfirmPassword = false;
            ApplyPasswordVisibility();
            SetStatus("", Muted);
            if (!string.IsNullOrEmpty(PendingNotice)) { SetStatus(PendingNotice, Gold); PendingNotice = null; }
            RefreshServerVisuals();

            suppressInputEvents = true;
            string lastUser = AuthSession.RememberedUsername;
            if (!registerTab && AuthSession.HasRememberedSession && !string.IsNullOrEmpty(lastUser))
            {
                usernameInput.text = lastUser;
                passwordInput.text = SavedPasswordSentinel;
                usingSavedSessionToken = true;
            }
            else
            {
                if (!string.IsNullOrEmpty(lastUser) && string.IsNullOrEmpty(usernameInput.text))
                    usernameInput.text = lastUser;
                passwordInput.text = "";
                usingSavedSessionToken = false;
            }
            confirmInput.text = "";
            commanderInput.text = "";
            suppressInputEvents = false;

            SwitchMode(registerTab);
            RefreshRememberVisual();
            StartPingProbe();
        }

        public void OpenOnboardingChoice()
        {
            EnsureUiBuilt();
            SetLobbyGated(true);
            GundamBgmManager.SetState(BgmState.Login, 0.9f);
            root.SetActive(true);
            if (rootGroup) { rootGroup.alpha = 1f; rootGroup.blocksRaycasts = true; rootGroup.interactable = true; }
            authPanel.SetActive(false);
            if (modalDimOverlay) modalDimOverlay.SetActive(true);
            choicePanel.SetActive(true);
            CloseAllDropdowns();
            busy = false;
            if (choiceGreeting)
            {
                choiceGreeting.text = $"CHÀO MỪNG CHỈ HUY {PlayerProgress.CommanderName.ToUpperInvariant()}!";
            }
        }

        void CloseOverlayWithFade(Action afterClosed = null)
        {
            if (fadingOut) return;
            RestoreLobbyVisibilityImmediate();
            SyncLobbyVisuals();
            GundamBgmManager.SetState(BgmState.Lobby, 1.25f);
            StartCoroutine(FadeOutSplashRoutine(afterClosed));
        }

        IEnumerator FadeOutSplashRoutine(Action afterClosed)
        {
            fadingOut = true;
            if (rootGroup) { rootGroup.blocksRaycasts = false; rootGroup.interactable = false; }
            float dur = 0.32f;
            for (float t = 0f; t < dur; t += Time.unscaledDeltaTime)
            {
                if (rootGroup) rootGroup.alpha = 1f - Mathf.SmoothStep(0f, 1f, t / dur);
                yield return null;
            }
            if (rootGroup) rootGroup.alpha = 0f;
            if (root) root.SetActive(false);
            fadingOut = false;
            afterClosed?.Invoke();
        }

        void SyncLobbyVisuals()
        {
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

        void SwitchMode(bool register)
        {
            if (busy) return;
            CloseAllDropdowns();
            isRegisterMode = register;

            if (register && usingSavedSessionToken)
            {
                suppressInputEvents = true;
                usingSavedSessionToken = false;
                passwordInput.text = "";
                confirmInput.text = "";
                suppressInputEvents = false;
            }

            serverRow.SetActive(!register);
            commanderRow.SetActive(register);
            confirmRow.SetActive(register);
            strengthRow.SetActive(register);
            if (accountDropdownBtn) accountDropdownBtn.gameObject.SetActive(!register);

            // Resize username input cleanly when account dropdown button is hidden in Register mode
            var uBgRt = (RectTransform)usernameInput.transform;
            uBgRt.sizeDelta = new Vector2(register ? 538f : 474f, 54f);

            const float cw = 756f;
            const float rx = 34f;
            const float inpX = 150f;

            if (!register)
            {
                float panelH = 508f;
                consoleRootRt.sizeDelta = new Vector2(cw, panelH);
                consoleBgRt.sizeDelta = new Vector2(cw, panelH);
                consoleGlowRt.sizeDelta = new Vector2(cw + 120f, panelH + 64f);

                serverRowRt.anchoredPosition = new Vector2(rx, -84f);
                accountRowRt.anchoredPosition = new Vector2(rx, -154f);
                passwordRowRt.anchoredPosition = new Vector2(rx, -224f);
                utilityRowRt.anchoredPosition = new Vector2(rx + inpX, -296f);
                submitHolderRt.anchoredPosition = new Vector2((cw - 416f) * 0.5f, -356f);
                subActionRowRt.anchoredPosition = new Vector2(rx, -442f);
                statusPillRt.anchoredPosition = new Vector2(28f, -(panelH + 10f));

                if (modeSwitchLabel) modeSwitchLabel.text = "Chưa có tài khoản? Đăng ký";
                if (submitLabel) submitLabel.text = "VÀO GAME";
            }
            else
            {
                float panelH = 602f;
                consoleRootRt.sizeDelta = new Vector2(cw, panelH);
                consoleBgRt.sizeDelta = new Vector2(cw, panelH);
                consoleGlowRt.sizeDelta = new Vector2(cw + 120f, panelH + 64f);

                accountRowRt.anchoredPosition = new Vector2(rx, -82f);
                commanderRowRt.anchoredPosition = new Vector2(rx, -150f);
                passwordRowRt.anchoredPosition = new Vector2(rx, -218f);
                confirmRowRt.anchoredPosition = new Vector2(rx, -286f);
                strengthRowRt.anchoredPosition = new Vector2(rx + inpX, -348f);
                utilityRowRt.anchoredPosition = new Vector2(rx + inpX, -384f);
                submitHolderRt.anchoredPosition = new Vector2((cw - 416f) * 0.5f, -442f);
                subActionRowRt.anchoredPosition = new Vector2(rx, -528f);
                statusPillRt.anchoredPosition = new Vector2(28f, -(panelH + 10f));

                if (modeSwitchLabel) modeSwitchLabel.text = "Đã có tài khoản? Đăng nhập";
                if (submitLabel) submitLabel.text = "ĐĂNG KÝ & VÀO GAME";
                UpdateRegisterStrengthUi();
            }

            StyleModeTabs();
            SetStatus("", Muted);

            if (usernameInput && string.IsNullOrEmpty(usernameInput.text))
            {
                usernameInput.Select();
                usernameInput.ActivateInputField();
            }
        }

        void StyleModeTabs()
        {
            if (loginTabText) loginTabText.color = !isRegisterMode ? Color.white : DimText;
            if (registerTabText) registerTabText.color = isRegisterMode ? Color.white : DimText;
            if (loginTabBar)
            {
                loginTabBar.gameObject.SetActive(!isRegisterMode);
                loginTabBar.color = Gold;
                loginTabBar.SetVerticesDirty();
            }
            if (registerTabBar)
            {
                registerTabBar.gameObject.SetActive(isRegisterMode);
                registerTabBar.color = Cyan;
                registerTabBar.SetVerticesDirty();
            }
        }

        void UpdateRegisterStrengthUi()
        {
            if (!isRegisterMode) return;
            string p = passwordInput ? (passwordInput.text ?? "") : "";
            string c = confirmInput ? (confirmInput.text ?? "") : "";

            int score = 0;
            if (p.Length >= 4) score = 1;
            bool hasDigit = false, hasLetter = false, hasUpperOrSym = false;
            for (int i = 0; i < p.Length; i++)
            {
                char ch = p[i];
                if (char.IsDigit(ch)) hasDigit = true;
                else if (char.IsLetter(ch))
                {
                    hasLetter = true;
                    if (char.IsUpper(ch)) hasUpperOrSym = true;
                }
                else hasUpperOrSym = true;
            }
            if (p.Length >= 6 && hasDigit && hasLetter) score = 2;
            if (p.Length >= 8 && hasDigit && hasLetter && hasUpperOrSym) score = 3;

            Color barCol = score == 1 ? ErrorRed : (score == 2 ? Gold : (score >= 3 ? Green : new Color(0.18f, 0.26f, 0.34f, 0.7f)));
            for (int i = 0; i < 3; i++)
            {
                if (strengthBars[i])
                    strengthBars[i].color = i < score ? barCol : new Color(0.18f, 0.26f, 0.34f, 0.65f);
            }
            if (strengthLabel)
            {
                strengthLabel.text = score == 0 ? "Độ mạnh: Tối thiểu 4 ký tự" : (score == 1 ? "Độ mạnh: Yếu" : (score == 2 ? "Độ mạnh: Khá" : "Độ mạnh: Mạnh"));
                strengthLabel.color = score == 0 ? DimText : barCol;
            }
            if (matchLabel)
            {
                if (string.IsNullOrEmpty(c))
                {
                    matchLabel.text = "";
                }
                else if (p == c)
                {
                    matchLabel.text = "Khớp mật khẩu [OK]";
                    matchLabel.color = Green;
                }
                else
                {
                    matchLabel.text = "Chưa khớp mật khẩu";
                    matchLabel.color = ErrorRed;
                }
            }
        }

        // ─── Server ping ───
        // The very first request to the server pays for DNS lookup + TCP + TLS handshake
        // (and, on a sleeping free-tier host, its wake-up). Measured on 2026-12-09 from the
        // dev laptop: first /health = ~600 ms, every following one = ~100 ms. Showing the
        // first request as "ping" made the game look laggy, so the first request only
        // warms the connection; the shown value is the best of three warm round-trips,
        // refreshed every few seconds while the login screen is open.
        Coroutine pingRoutine;
        void StartPingProbe()
        {
            if (pingRoutine != null) StopCoroutine(pingRoutine);
            pingRoutine = StartCoroutine(ProbeCloudHealthRoutine());
        }

        IEnumerator ProbeCloudHealthRoutine()
        {
            RefreshServerVisuals();
            bool warmed = false;
            while (true)
            {
                if (!warmed)
                {
                    using (var warm = UnityWebRequest.Get(CloudSyncClient.BaseUrl + "/health"))
                    {
                        warm.timeout = 8;
                        yield return warm.SendWebRequest();
                        warmed = warm.result == UnityWebRequest.Result.Success;
                        if (!warmed)
                        {
                            cloudReachableKnown = true; cloudReachable = false; lastPingMs = -1;
                            RefreshServerVisuals();
                            yield return new WaitForSecondsRealtime(6f);
                            continue;
                        }
                    }
                }
                int best = int.MaxValue;
                for (int i = 0; i < 3; i++)
                {
                    var sw = Stopwatch.StartNew();
                    using (var req = UnityWebRequest.Get(CloudSyncClient.BaseUrl + "/health"))
                    {
                        req.timeout = 5;
                        yield return req.SendWebRequest();
                        sw.Stop();
                        if (req.result == UnityWebRequest.Result.Success) best = Mathf.Min(best, (int)sw.ElapsedMilliseconds);
                    }
                }
                cloudReachableKnown = true;
                cloudReachable = best != int.MaxValue;
                if (!cloudReachable) warmed = false;
                lastPingMs = cloudReachable ? Mathf.Clamp(best, 1, 999) : -1;
                RefreshServerVisuals();
                yield return new WaitForSecondsRealtime(5f);
                if (!IsBlocking) { pingRoutine = null; yield break; }
            }
        }

        static Color PingColor(int ms) => ms <= 0 ? Gold : ms < 150 ? new Color(0.40f, 0.95f, 0.55f, 1f) : ms < 300 ? new Color(1f, 0.82f, 0.30f, 1f) : new Color(1f, 0.42f, 0.38f, 1f);

        void RefreshServerVisuals()
        {
            var entry = AuthSession.Servers[AuthSession.SelectedServerIndex];
            if (serverValueLabel) serverValueLabel.text = entry.Label;

            if (entry.ForceOffline)
            {
                if (serverStatusDot) { serverStatusDot.color = Gold; serverStatusDot.SetVerticesDirty(); }
                if (serverStatusPillText) { serverStatusPillText.text = "CỤC BỘ"; serverStatusPillText.color = Gold; }
                if (topCloudDot) { topCloudDot.color = Gold; topCloudDot.SetVerticesDirty(); }
                if (topCloudBadgeText) { topCloudBadgeText.text = "CHƠI OFFLINE"; topCloudBadgeText.color = Gold; }
                return;
            }

            if (!cloudReachableKnown)
            {
                if (serverStatusDot) { serverStatusDot.color = Cyan; serverStatusDot.SetVerticesDirty(); }
                if (serverStatusPillText) { serverStatusPillText.text = "..."; serverStatusPillText.color = BrightCyan; }
                if (topCloudDot) { topCloudDot.color = Cyan; topCloudDot.SetVerticesDirty(); }
                if (topCloudBadgeText) { topCloudBadgeText.text = "Ping: ..."; topCloudBadgeText.color = BrightCyan; }
            }
            else if (cloudReachable)
            {
                if (serverStatusDot) { serverStatusDot.color = Green; serverStatusDot.SetVerticesDirty(); }
                var pingColor = PingColor(lastPingMs);
                if (serverStatusPillText) { serverStatusPillText.text = lastPingMs > 0 ? $"{lastPingMs} ms" : "ONLINE"; serverStatusPillText.color = pingColor; }
                if (serverStatusDot) { serverStatusDot.color = pingColor; serverStatusDot.SetVerticesDirty(); }
                if (topCloudDot) { topCloudDot.color = pingColor; topCloudDot.SetVerticesDirty(); }
                if (topCloudBadgeText) { topCloudBadgeText.text = $"Ping: {lastPingMs} ms"; topCloudBadgeText.color = pingColor; }
            }
            else
            {
                if (serverStatusDot) { serverStatusDot.color = Gold; serverStatusDot.SetVerticesDirty(); }
                if (serverStatusPillText) { serverStatusPillText.text = "MẤT KẾT NỐI"; serverStatusPillText.color = Gold; }
                if (topCloudDot) { topCloudDot.color = Gold; topCloudDot.SetVerticesDirty(); }
                if (topCloudBadgeText) { topCloudBadgeText.text = "Mất kết nối · chơi offline"; topCloudBadgeText.color = Gold; }
            }
        }

        // ─── Dropdown & Toggle Handlers ───

        void CloseAllDropdowns()
        {
            if (serverDropdownMenu) serverDropdownMenu.SetActive(false);
            if (accountDropdownMenu) accountDropdownMenu.SetActive(false);
        }

        void ToggleServerDropdown()
        {
            if (busy || !serverDropdownMenu) return;
            bool next = !serverDropdownMenu.activeSelf;
            CloseAllDropdowns();
            serverDropdownMenu.SetActive(next);
            if (next) serverDropdownMenu.transform.SetAsLastSibling();
        }

        void SelectServer(int index)
        {
            AuthSession.SelectedServerIndex = index;
            RefreshServerVisuals();
            CloseAllDropdowns();
        }

        void ToggleAccountDropdown()
        {
            if (busy || !accountDropdownMenu) return;
            bool next = !accountDropdownMenu.activeSelf;
            CloseAllDropdowns();
            if (next)
            {
                RebuildAccountDropdownItems();
                accountDropdownMenu.SetActive(true);
                accountDropdownMenu.transform.SetAsLastSibling();
            }
        }

        void SelectSavedAccount(string username)
        {
            CloseAllDropdowns();
            suppressInputEvents = true;
            usernameInput.text = username;
            if (AuthSession.CanResumeRememberedUser(username))
            {
                passwordInput.text = SavedPasswordSentinel;
                usingSavedSessionToken = true;
            }
            else
            {
                passwordInput.text = "";
                usingSavedSessionToken = false;
            }
            suppressInputEvents = false;
            SetStatus("", Muted);
            if (!usingSavedSessionToken)
            {
                passwordInput.Select();
                passwordInput.ActivateInputField();
            }
        }

        void OnUsernameChanged(string value)
        {
            if (suppressInputEvents) return;
            if (usingSavedSessionToken && !AuthSession.CanResumeRememberedUser(value))
            {
                usingSavedSessionToken = false;
                suppressInputEvents = true;
                passwordInput.text = "";
                suppressInputEvents = false;
            }
        }

        void OnPasswordChanged(string value)
        {
            if (suppressInputEvents) return;
            if (usingSavedSessionToken && value != SavedPasswordSentinel)
            {
                usingSavedSessionToken = false;
            }
            UpdateRegisterStrengthUi();
        }

        void TogglePasswordVisibility()
        {
            if (busy) return;
            if (usingSavedSessionToken)
            {
                usingSavedSessionToken = false;
                suppressInputEvents = true;
                passwordInput.text = "";
                suppressInputEvents = false;
            }
            showPassword = !showPassword;
            ApplyPasswordVisibility();
        }

        void ToggleConfirmVisibility()
        {
            if (busy) return;
            showConfirmPassword = !showConfirmPassword;
            ApplyPasswordVisibility();
        }

        void ApplyPasswordVisibility()
        {
            if (passwordInput)
            {
                passwordInput.contentType = showPassword ? TMP_InputField.ContentType.Standard : TMP_InputField.ContentType.Password;
                passwordInput.ForceLabelUpdate();
            }
            if (passEyeIcon) passEyeIcon.sprite = showPassword ? eyeOpenSprite : eyeClosedSprite;

            if (confirmInput)
            {
                confirmInput.contentType = showConfirmPassword ? TMP_InputField.ContentType.Standard : TMP_InputField.ContentType.Password;
                confirmInput.ForceLabelUpdate();
            }
            if (confirmEyeIcon) confirmEyeIcon.sprite = showConfirmPassword ? eyeOpenSprite : eyeClosedSprite;
        }

        void ToggleRememberMe()
        {
            if (busy) return;
            rememberMe = !rememberMe;
            RefreshRememberVisual();
        }

        void RefreshRememberVisual()
        {
            if (rememberCheckFill) rememberCheckFill.SetActive(rememberMe);
            if (rememberBox)
            {
                rememberBox.color = rememberMe ? new Color(0.08f, 0.30f, 0.44f, 1f) : InputBg;
                rememberBox.border = rememberMe ? Gold : Muted;
                rememberBox.SetVerticesDirty();
            }
        }

        void SetStatus(string msg, Color color)
        {
            if (!statusLabel || !statusPillGo) return;
            bool has = !string.IsNullOrWhiteSpace(msg);
            statusPillGo.SetActive(has);
            statusLabel.text = msg ?? "";
            statusLabel.color = color;
        }

        void SetBusy(bool state, string msg = "")
        {
            busy = state;
            if (submitBtn) submitBtn.interactable = !state;
            if (loginTabBtn) loginTabBtn.interactable = !state;
            if (registerTabBtn) registerTabBtn.interactable = !state;
            if (modeSwitchBtn) modeSwitchBtn.interactable = !state;
            if (guestBtn) guestBtn.interactable = !state;
            if (quickTestBtn) quickTestBtn.interactable = !state;
            if (serverDropdownBtn) serverDropdownBtn.interactable = !state;
            if (accountDropdownBtn) accountDropdownBtn.interactable = !state;
            if (!string.IsNullOrEmpty(msg)) SetStatus(msg, Cyan);
        }

        void Update()
        {
            if (!IsBlocking) return;
            if (Screen.width != lastScreenW || Screen.height != lastScreenH) FitCanvasScaler();

            float dt = Time.unscaledDeltaTime;
            pulseTime += dt;

            AnimateBackgroundAndEmbers(dt);

            if (fadingOut) return;

            // Animate hero "VÀO GAME" soft aura pulse + periodic light-sweep shimmer!
            if (authPanel && authPanel.activeSelf && !busy)
            {
                if (submitBtnGlowImg)
                {
                    float s = 0.5f + 0.5f * Mathf.Sin(pulseTime * 3.2f);
                    submitBtnGlowImg.color = new Color(1.0f, 0.78f, 0.26f, Mathf.Lerp(0.26f, 0.54f, s));
                }
                if (submitSheenRt)
                {
                    float cycle = Mathf.Repeat(pulseTime, 3.4f);
                    if (cycle < 0.85f)
                    {
                        float u = cycle / 0.85f;
                        submitSheenRt.gameObject.SetActive(true);
                        submitSheenRt.anchoredPosition = new Vector2(Mathf.Lerp(-270f, 270f, u), 0f);
                    }
                    else
                    {
                        submitSheenRt.gameObject.SetActive(false);
                    }
                }
            }

            if (choicePanel && choicePanel.activeSelf)
            {
                float s = 0.5f + 0.5f * Mathf.Sin(pulseTime * 3.4f);
                if (newPlayerCardGlowImg)
                {
                    newPlayerCardGlowImg.color = Color.Lerp(
                        new Color(0.75f, 0.96f, 1f, 0.52f),
                        new Color(1f, 0.90f, 0.56f, 0.95f), s);
                }
                if (newPlayerCardShape)
                {
                    newPlayerCardShape.border = Color.Lerp(Cyan, Gold, s);
                    newPlayerCardShape.thickness = Mathf.Lerp(2.2f, 3.6f, s);
                    newPlayerCardShape.SetVerticesDirty();
                }
            }

            if (!authPanel || !authPanel.activeSelf || busy) return;
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.escapeKey.wasPressedThisFrame)
            {
                CloseAllDropdowns();
            }
            else if (kb.tabKey.wasPressedThisFrame)
            {
                CycleInputFocus();
            }
            else if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
            {
                OnSubmitClicked();
            }
        }

        void AnimateBackgroundAndEmbers(float dt)
        {
            // Subtle breathing zoom + mouse parallax on splash key art
            if (splashRt)
            {
                float breath = 1.052f + 0.014f * Mathf.Sin(pulseTime * 0.42f);
                splashRt.localScale = new Vector3(breath, breath, 1f);

                Vector2 targetParallax = Vector2.zero;
                if (Mouse.current != null && Screen.width > 0 && Screen.height > 0)
                {
                    Vector2 mp = Mouse.current.position.ReadValue();
                    float nx = Mathf.Clamp((mp.x / Screen.width) * 2f - 1f, -1f, 1f);
                    float ny = Mathf.Clamp((mp.y / Screen.height) * 2f - 1f, -1f, 1f);
                    targetParallax = new Vector2(-nx * 14f, -ny * 9f);
                }
                parallaxOffset = Vector2.Lerp(parallaxOffset, targetParallax, Mathf.Clamp01(dt * 3.2f));
                splashRt.anchoredPosition = parallaxOffset;
            }

            // Rising glowing embers along left & right flanks
            for (int i = 0; i < embers.Length; i++)
            {
                var e = embers[i];
                if (!e.rt) continue;
                e.pos.y += e.speedY * dt;
                if (e.pos.y > 570f) e.pos.y = -570f;
                float swayX = Mathf.Sin(pulseTime * e.swayFreq + e.phase) * e.swayAmp;
                e.rt.anchoredPosition = new Vector2(e.pos.x + swayX, e.pos.y);

                float edgeFade = Mathf.Clamp01(1f - Mathf.Abs(e.pos.y) / 560f);
                float twinkle = 0.65f + 0.35f * Mathf.Sin(pulseTime * 3.2f + e.phase);
                Color c = e.img.color;
                c.a = e.baseAlpha * edgeFade * twinkle;
                e.img.color = c;
                embers[i] = e;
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

        // ─── Auth Submissions ───

        void OnSubmitClicked()
        {
            if (busy) return;
            CloseAllDropdowns();
            string user = (usernameInput.text ?? "").Trim();
            string pwd = passwordInput.text ?? "";

            if (!isRegisterMode && usingSavedSessionToken && AuthSession.CanResumeRememberedUser(user))
            {
                StartCoroutine(ResumeSavedSessionRoutine());
                return;
            }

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
                if (cmd.Length > 0 && (cmd.Length < 2 || cmd.Length > 20))
                {
                    SetStatus(VietnameseLocalizer.IsVietnamese
                        ? "Tên hiển thị chỉ huy phải từ 2 đến 20 ký tự (hoặc để trống để dùng tên đăng nhập)."
                        : "Commander display name must be 2–20 characters (or leave blank to use username).", ErrorRed);
                    return;
                }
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
            CloseAllDropdowns();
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
                tutorialStatusFromServer: 0,
                isNewAccount: !hasExistingLocal,
                isGuest: true,
                isOffline: true,
                rememberMe: false);

            FinishAuthTransition();
        }

        void OnQuickTestPilotClicked()
        {
            if (busy) return;
            CloseAllDropdowns();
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
            LandInMainHall();
            CloseOverlayWithFade();
        }

        void OnChooseNewPlayer()
        {
            PlayerProgress.SetTutorialStatus(1);
            AuthSession.ClearOnboardingChoiceFlag();
            AuthSession.SyncTutorialStatusToServer(CloudSyncClient.Instance, 1);
            CloseOverlayWithFade(() =>
            {
                var dash = FindAnyObjectByType<HomeLobbyDashboard>(FindObjectsInactive.Include);
                TutorialDirector.BeginOnboarding(dash);
            });
        }

        void OnChooseSkipTutorial()
        {
            PlayerProgress.SetTutorialStatus(3);
            AuthSession.ClearOnboardingChoiceFlag();
            AuthSession.SyncTutorialStatusToServer(CloudSyncClient.Instance, 3);
            TutorialSpotlightUi.HideImmediate();
            TutorialDirector.ResetSessionUi();
            CloseOverlayWithFade();
        }

        // After any successful login the player always starts in the main hall
        // (Căn cứ / Sảnh chính), never on a Battle / Challenge / shop page left open
        // by a previous session or test run.
        static void LandInMainHall()
        {
            var flow = FindAnyObjectByType<LobbyStoryFlow>(FindObjectsInactive.Include);
            if (flow) flow.CloseImmediate();
            var dash = FindAnyObjectByType<HomeLobbyDashboard>(FindObjectsInactive.Include);
            if (dash) dash.OpenLaboratory();
        }

        void FinishAuthTransition()
        {
            LandInMainHall();
            if (AuthSession.NeedsOnboardingChoice)
            {
                OpenOnboardingChoice();
            }
            else
            {
                CloseOverlayWithFade(() =>
                {
                    var dash = FindAnyObjectByType<HomeLobbyDashboard>(FindObjectsInactive.Include);
                    TutorialDirector.EnsureForCurrentAccount(dash);
                });
            }
        }

        // ─── Hybrid Auth HTTP / Offline Vault Routines ───

        IEnumerator ResumeSavedSessionRoutine()
        {
            string savedToken = AuthSession.RememberedToken;
            if (string.IsNullOrEmpty(savedToken))
            {
                usingSavedSessionToken = false;
                passwordInput.text = "";
                SetStatus("Vui lòng nhập mật khẩu để đăng nhập.", Gold);
                yield break;
            }

            SetBusy(true, "Đang kết nối máy chủ & xác thực tài khoản...");

            // A local (offline vault) session only resumes on the OFFLINE server.
            // Resuming it while S1/S2 is selected loaded a second, unrelated profile
            // for the same username (e.g. Lv 2 locally vs Lv 20 on the cloud).
            if (!AuthSession.IsSelectedServerOffline && (AuthSession.RememberedIsOffline || savedToken.StartsWith("local_", StringComparison.Ordinal)))
            {
                AuthSession.ClearRememberedSession();
                usingSavedSessionToken = false;
                passwordInput.text = "";
                SetBusy(false);
                SetStatus("Phiên trước là tài khoản OFFLINE (cục bộ). Hãy nhập mật khẩu để đăng nhập tài khoản máy chủ.", Gold);
                yield break;
            }
            if (AuthSession.IsSelectedServerOffline)
            {
                if (AuthSession.TryLocalResumeByToken(savedToken, out var localAcc))
                {
                    AuthSession.ApplyLoginSuccess(
                        localAcc.playerId, localAcc.username, localAcc.commanderName, localAcc.token,
                        null, localAcc.tutorialStatus, isNewAccount: false, isGuest: false, isOffline: true, rememberMe: rememberMe);
                    SetBusy(false);
                    FinishAuthTransition();
                    yield break;
                }
                string pid = AuthSession.RememberedPlayerId;
                string usr = AuthSession.RememberedUsername;
                string cmd = AuthSession.RememberedCommander;
                if (!string.IsNullOrEmpty(pid) && AuthSession.IsSelectedServerOffline)
                {
                    AuthSession.ApplyLoginSuccess(pid, usr, cmd, savedToken, null, 0, false, false, true, rememberMe);
                    SetBusy(false);
                    FinishAuthTransition();
                    yield break;
                }
                AuthSession.ClearRememberedSession();
                usingSavedSessionToken = false;
                passwordInput.text = "";
                SetBusy(false);
                SetStatus("Phiên lưu cục bộ đã hết hạn. Vui lòng nhập mật khẩu.", Gold);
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
                        AuthSession.ApplyLoginSuccess(pid, usr, cmd, savedToken, saveObj, tut, false, false, false, rememberMe,JsonExtractString(body,"role"));
                        SetBusy(false);
                        FinishAuthTransition();
                        yield break;
                    }
                }
                else if (IsCloudUnavailable(req))
                {
                    // Render Cloud running legacy backend (404 / no /api/auth yet) -> resume cleanly via local vault
                    if (req.responseCode == 404 && AuthSession.TryLocalResumeByToken(savedToken, out var localAcc404))
                    {
                        AuthSession.ApplyLoginSuccess(
                            localAcc404.playerId, localAcc404.username, localAcc404.commanderName, localAcc404.token,
                            null, localAcc404.tutorialStatus, isNewAccount: false, isGuest: false, isOffline: false, rememberMe: rememberMe, role: localAcc404.role);
                        SetBusy(false);
                        FinishAuthTransition();
                        yield break;
                    }
                    usingSavedSessionToken = true;
                    SetBusy(false);
                    SetStatus(CloudUnavailableMessage(req), ErrorRed);
                    yield break;
                }
                else
                {
                    AuthSession.ClearRememberedSession();
                }
            }

            usingSavedSessionToken = false;
            suppressInputEvents = true;
            passwordInput.text = "";
            suppressInputEvents = false;
            SetBusy(false);
            SetStatus("Phiên đăng nhập trước đã hết hạn. Vui lòng nhập mật khẩu.", Gold);
        }

        void CompleteRegistrationRequireLogin(string registeredUsername)
        {
            SetBusy(false);
            SwitchMode(false);
            suppressInputEvents = true;
            usingSavedSessionToken = false;
            if (usernameInput) usernameInput.text = (registeredUsername ?? "").Trim();
            if (passwordInput) passwordInput.text = "";
            if (confirmInput) confirmInput.text = "";
            if (commanderInput) commanderInput.text = "";
            suppressInputEvents = false;
            RefreshServerVisuals();
            SetStatus(VietnameseLocalizer.IsVietnamese
                ? "Đăng ký thành công! Hãy chọn Máy chủ (S1 / S2) và đăng nhập để vào game."
                : "Registration successful! Please choose a Server (S1 / S2) and sign in.", Green);
            if (passwordInput)
            {
                passwordInput.Select();
                passwordInput.ActivateInputField();
            }
        }

        IEnumerator SubmitRegisterRoutine(string username, string commanderName, string password)
        {
            if (AuthSession.IsSelectedServerOffline)
            {
                if (AuthSession.TryLocalRegister(username, commanderName, password, out var localAcc, out string localErr))
                {
                    CompleteRegistrationRequireLogin(localAcc.username);
                    yield break;
                }
                SetStatus(localErr, ErrorRed);
                yield break;
            }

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
                    string usr = JsonExtractString(body, "username");
                    CompleteRegistrationRequireLogin(string.IsNullOrEmpty(usr) ? username : usr);
                    yield break;
                }

                if (IsCloudUnavailable(req))
                {
                    // If Cloud Server is live for Online Rooms but still running legacy Backend without /api/auth/* (404),
                    // register cleanly in Local Vault and require login.
                    if (req.responseCode == 404)
                    {
                        if (AuthSession.TryLocalRegister(username, commanderName, password, out var localReg, out string regErr))
                        {
                            CompleteRegistrationRequireLogin(localReg.username);
                            yield break;
                        }
                        SetBusy(false);
                        SetStatus(regErr, ErrorRed);
                        yield break;
                    }
                    SetBusy(false);
                    SetStatus(CloudUnavailableMessage(req), ErrorRed);
                    yield break;
                }

                string bodyText = req.downloadHandler?.text;
                string errCode = JsonExtractString(bodyText, "errorCode");
                string detail = JsonExtractString(bodyText, "detail");
                SetBusy(false);
                string fallback = VietnameseLocalizer.IsVietnamese
                    ? "Đăng ký thất bại. Vui lòng thử lại."
                    : "Registration failed. Please try again.";
                string friendly = (string.IsNullOrEmpty(errCode) && string.IsNullOrEmpty(detail))
                    ? fallback
                    : GundamGame.Loc.Error(errCode, detail);
                SetStatus(string.IsNullOrEmpty(friendly) ? fallback : friendly, ErrorRed);
            }
        }

        IEnumerator SubmitLoginRoutine(string username, string password)
        {
            if (AuthSession.IsSelectedServerOffline)
            {
                if (AuthSession.TryLocalLogin(username, password, out var localOff, out string offErr))
                {
                    AuthSession.ApplyLoginSuccess(
                        localOff.playerId, localOff.username, localOff.commanderName, localOff.token,
                        null, localOff.tutorialStatus, isNewAccount: localOff.tutorialStatus == 0, isGuest: false, isOffline: true, rememberMe: rememberMe, role: localOff.role);
                    FinishAuthTransition();
                    yield break;
                }
                SetStatus(offErr, ErrorRed);
                yield break;
            }

            SetBusy(true, "Đang kết nối máy chủ & xác thực tài khoản...");
            string failDetail = null, failCode = null;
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

                    // Server account already exists (e.g. bootstrap admin). Bring the old
                    // offline progress over only if the server copy has no progress yet,
                    // so existing server data is never overwritten.
                    if (AuthSession.TryGetLocalMigration(username, password, out var oldAcc, out string oldSave)
                        && !string.IsNullOrEmpty(oldSave) && AuthSession.IsFreshSave(saveObj) && !AuthSession.IsFreshSave(oldSave))
                    {
                        bool uploaded = false;
                        yield return UploadSaveRoutine(pid, tok, oldSave, ok => uploaded = ok);
                        if (uploaded) { saveObj = oldSave; AuthSession.MarkLocalMigrated(username, pid); }
                    }
                    else if (oldAcc != null) AuthSession.MarkLocalMigrated(username, pid);

                    AuthSession.ApplyLoginSuccess(pid, usr, cmd, tok, saveObj, tut, isNewAccount: false, isGuest: false, isOffline: false, rememberMe: rememberMe,role: JsonExtractString(body,"role"));
                    SetBusy(false);
                    FinishAuthTransition();
                    yield break;
                }

                if (IsCloudUnavailable(req))
                {
                    // If Cloud Server is live for Online Rooms but still running legacy Backend without /api/auth/* (404),
                    // authenticate seamlessly via Local Vault while keeping Online Rooms connected!
                    if (req.responseCode == 404)
                    {
                        if (AuthSession.TryLocalLogin(username, password, out var localLogin, out string loginErr))
                        {
                            AuthSession.ApplyLoginSuccess(
                                localLogin.playerId, localLogin.username, localLogin.commanderName, localLogin.token,
                                null, localLogin.tutorialStatus, isNewAccount: false, isGuest: false, isOffline: false, rememberMe: rememberMe, role: localLogin.role);
                            SetBusy(false);
                            FinishAuthTransition();
                            yield break;
                        }
                        SetBusy(false);
                        SetStatus(loginErr, ErrorRed);
                        yield break;
                    }
                    SetBusy(false);
                    SetStatus(CloudUnavailableMessage(req), ErrorRed);
                    yield break;
                }

                failDetail = JsonExtractString(req.downloadHandler?.text, "detail");
                failCode = JsonExtractString(req.downloadHandler?.text, "errorCode");
            }

            // Not on the server yet but known in the old offline vault with this exact
            // password: create the server account now and upload its progress.
            if (failDetail == "AUTH_INVALID_CREDENTIALS" && AuthSession.TryGetLocalMigration(username, password, out var localAcc, out string localSave))
            {
                yield return MigrateLocalAccountRoutine(localAcc, password, localSave);
                yield break;
            }

            SetBusy(false);
            SetStatus(string.IsNullOrEmpty(failDetail) ? "Sai tên đăng nhập hoặc mật khẩu." : GundamGame.Loc.Error(failCode, failDetail), ErrorRed);
        }

        IEnumerator MigrateLocalAccountRoutine(AuthSession.LocalAccount local, string password, string localSave)
        {
            SetBusy(true, "Đang chuyển tài khoản máy này lên máy chủ...");
            string url = CloudSyncClient.BaseUrl + "/api/auth/register";
            string payload = "{\"username\":\"" + EscapeJson(local.username) + "\",\"password\":\"" + EscapeJson(password) +
                             "\",\"commanderName\":\"" + EscapeJson(local.commanderName ?? "") + "\"}";
            string pid = null, usr = null, cmd = null, tok = null, role = "user", serverSave = null, error = null;
            using (var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(payload));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.timeout = 15;
                yield return req.SendWebRequest();
                string body = req.downloadHandler?.text;
                if (req.result == UnityWebRequest.Result.Success)
                {
                    pid = JsonExtractString(body, "playerId"); usr = JsonExtractString(body, "username");
                    cmd = JsonExtractString(body, "commanderName"); tok = JsonExtractString(body, "token");
                    serverSave = JsonExtractObject(body, "saveData");
                    string r = JsonExtractString(body, "role"); if (!string.IsNullOrEmpty(r)) role = r;
                }
                else error = IsCloudUnavailable(req) ? CloudUnavailableMessage(req) : GundamGame.Loc.Error(JsonExtractString(body, "errorCode"), JsonExtractString(body, "detail"));
            }
            if (string.IsNullOrEmpty(pid) || string.IsNullOrEmpty(tok))
            {
                SetBusy(false);
                SetStatus(string.IsNullOrEmpty(error) ? "Không chuyển được tài khoản lên máy chủ." : error, ErrorRed);
                yield break;
            }

            string finalSave = serverSave;
            if (!string.IsNullOrEmpty(localSave))
            {
                bool uploaded = false;
                yield return UploadSaveRoutine(pid, tok, localSave, ok => uploaded = ok);
                if (uploaded) finalSave = localSave;
            }
            AuthSession.MarkLocalMigrated(local.username, pid);
            int tut = Mathf.Clamp(local.tutorialStatus, 0, 3);
            AuthSession.ApplyLoginSuccess(pid, usr, cmd, tok, finalSave, tut, isNewAccount: false, isGuest: false, isOffline: false, rememberMe: rememberMe, role: role);
            if (tut > 0) AuthSession.SyncTutorialStatusToServer(this, tut);
            SetBusy(false);
            FinishAuthTransition();
        }

        // PUT the given save onto the server profile (optimistic version check).
        IEnumerator UploadSaveRoutine(string pid, string token, string saveJson, Action<bool> done)
        {
            string profileUrl = CloudSyncClient.BaseUrl + "/api/player/" + UnityWebRequest.EscapeURL(pid);
            int version = 0;
            using (var get = UnityWebRequest.Get(profileUrl))
            {
                get.SetRequestHeader("Authorization", "Bearer " + token);
                get.timeout = 10;
                yield return get.SendWebRequest();
                if (get.result == UnityWebRequest.Result.Success)
                    int.TryParse(JsonExtractNumber(get.downloadHandler.text, "version"), out version);
            }
            string body = "{\"expectedVersion\":" + version + ",\"saveData\":" + saveJson + ",\"summary\":\"Migrated offline account to server\"}";
            using (var put = new UnityWebRequest(profileUrl, UnityWebRequest.kHttpVerbPUT))
            {
                put.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                put.downloadHandler = new DownloadHandlerBuffer();
                put.SetRequestHeader("Content-Type", "application/json");
                put.SetRequestHeader("Authorization", "Bearer " + token);
                put.timeout = 15;
                yield return put.SendWebRequest();
                done?.Invoke(put.result == UnityWebRequest.Result.Success);
            }
        }

        static string JsonExtractNumber(string json, string key)
        {
            if (string.IsNullOrEmpty(json)) return "";
            int k = json.IndexOf("\"" + key + "\"", StringComparison.Ordinal);
            if (k < 0) return "";
            int i = json.IndexOf(':', k) + 1;
            while (i < json.Length && char.IsWhiteSpace(json[i])) i++;
            int j = i;
            while (j < json.Length && (char.IsDigit(json[j]) || json[j] == '-')) j++;
            return json.Substring(i, j - i);
        }

        static string CloudUnavailableMessage(UnityWebRequest req)
        {
            string host = CloudSyncClient.BaseUrl;
            if (req.responseCode == 404)
                return $"Máy chủ {host} chưa có API đăng nhập (bản server cũ). Hãy deploy lại Backend, hoặc chọn S3 (OFFLINE) để chơi tài khoản cục bộ.";
            return $"Không kết nối được máy chủ {host}. Server miễn phí có thể mất khoảng 1 phút để khởi động, hãy thử lại; hoặc chọn S3 (OFFLINE).";
        }

        static bool IsCloudUnavailable(UnityWebRequest req)
        {
            if (req.result == UnityWebRequest.Result.ConnectionError || req.result == UnityWebRequest.Result.DataProcessingError)
                return true;
            long code = req.responseCode;
            return code == 0 || code == 404 || code == 502 || code == 503 || code == 504;
        }

        // ─── UI Factory Helpers ───

        static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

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

        TMP_Text MakeShadowLabel(Transform parent, string text, float x, float y, float w, float h, float size, Color color,
            FontStyles style = FontStyles.Bold, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft, bool wrap = false, float shadowOffset = 2.0f)
        {
            var t = MakeLabel(parent, text, x, y, w, h, size, color, style, wrap, align);
            var shadow = t.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.01f, 0.015f, 0.04f, 0.94f);
            shadow.effectDistance = new Vector2(shadowOffset, -shadowOffset);
            var outline = t.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.015f, 0.025f, 0.06f, 0.72f);
            outline.effectDistance = new Vector2(1.1f, -1.1f);
            return t;
        }

        Button MakeTabButton(string name, string label, Transform parent, float x, float y, float w, float h,
            UnityEngine.Events.UnityAction action, out LobbyShape activeBar, out TMP_Text text)
        {
            var rt = ProgressionUi.Rect(name, parent, x, y, w, h);
            var hit = rt.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0.001f);
            hit.raycastTarget = true;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = hit;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(action);

            text = MakeShadowLabel(rt, label, 0, 0, w, h - 4, 19.5f, Color.white, FontStyles.Bold, TextAlignmentOptions.Center, shadowOffset: 1.5f);
            text.raycastTarget = false;

            activeBar = ProgressionUi.Shape("ActiveBar", rt, 32, h - 3, w - 64, 3.5f, Gold, Color.clear);
            activeBar.geometry = LobbyShape.Geometry.Box;
            activeBar.raycastTarget = false;
            return btn;
        }

        void AddFieldLeftIcon(Transform fieldParent, Sprite iconSprite, Color tint)
        {
            if (!iconSprite) return;
            var icGo = new GameObject("FieldIcon", typeof(RectTransform), typeof(Image));
            icGo.transform.SetParent(fieldParent, false);
            var img = icGo.GetComponent<Image>();
            img.sprite = iconSprite;
            img.color = tint;
            img.preserveAspect = true;
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(14f, 0f);
            rt.sizeDelta = new Vector2(21f, 21f);
        }

        Button MakeSquareIconButton(string name, Transform parent, float x, float y, float w, float h, Sprite iconSprite,
            UnityEngine.Events.UnityAction action, out Image iconImg)
        {
            var rt = ProgressionUi.Rect(name, parent, x, y, w, h);
            var bgImg = rt.gameObject.AddComponent<Image>();
            bgImg.sprite = sideBtnSprite;
            bgImg.color = Color.white;
            bgImg.raycastTarget = true;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = bgImg;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.16f, 1.12f, 1.04f, 1f);
            cb.pressedColor = new Color(0.82f, 0.78f, 0.72f, 1f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            btn.onClick.AddListener(action);

            var icGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            icGo.transform.SetParent(rt, false);
            iconImg = icGo.GetComponent<Image>();
            iconImg.sprite = iconSprite;
            iconImg.color = Color.white;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            var irt = iconImg.rectTransform;
            irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0.5f, 0.5f);
            irt.sizeDelta = new Vector2(w * 0.52f, h * 0.52f);

            return btn;
        }

        Button MakeHeroLauncherButton(string name, string label, Transform parent, float x, float y, float w, float h,
            UnityEngine.Events.UnityAction action, out Image glowImg, out TMP_Text text, out RectTransform sheenRt)
        {
            var rt = ProgressionUi.Rect(name, parent, x, y, w, h);

            // Soft golden bloom underneath rounded pill CTA
            var bloomGo = new GameObject("BtnBloom", typeof(RectTransform), typeof(Image));
            bloomGo.transform.SetParent(rt, false);
            glowImg = bloomGo.GetComponent<Image>();
            glowImg.sprite = softGlowSprite;
            glowImg.color = new Color(1.0f, 0.78f, 0.26f, 0.38f);
            glowImg.raycastTarget = false;
            var brt = glowImg.rectTransform;
            brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(0.5f, 0.5f);
            brt.sizeDelta = new Vector2(w + 76f, h + 48f);

            // Smooth anti-aliased rounded pill body with baked double metallic gold border + light-sweep mask
            var bodyGo = new GameObject("BtnBody", typeof(RectTransform), typeof(Image), typeof(Mask));
            bodyGo.transform.SetParent(rt, false);
            var bodyImg = bodyGo.GetComponent<Image>();
            bodyImg.sprite = heroBtnSprite;
            bodyImg.color = Color.white;
            bodyImg.raycastTarget = true;
            StretchFull(bodyImg.rectTransform);
            var mask = bodyGo.GetComponent<Mask>();
            mask.showMaskGraphic = true;

            // Diagonal light sweep sheen (clipped smoothly inside the rounded pill!)
            var sheenGo = new GameObject("LightSweep", typeof(RectTransform), typeof(Image));
            sheenGo.transform.SetParent(bodyGo.transform, false);
            var sImg = sheenGo.GetComponent<Image>();
            sImg.sprite = sheenSprite;
            sImg.color = new Color(1f, 0.98f, 0.88f, 0.52f);
            sImg.raycastTarget = false;
            sheenRt = sImg.rectTransform;
            sheenRt.anchorMin = sheenRt.anchorMax = sheenRt.pivot = new Vector2(0.5f, 0.5f);
            sheenRt.sizeDelta = new Vector2(130f, h + 28f);
            sheenRt.localRotation = Quaternion.Euler(0f, 0f, -18f);
            sheenRt.gameObject.SetActive(false);

            var btn = bodyGo.AddComponent<Button>();
            btn.targetGraphic = bodyImg;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.14f, 1.10f, 1.02f, 1f);
            cb.pressedColor = new Color(0.84f, 0.78f, 0.70f, 1f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            btn.onClick.AddListener(action);

            text = MakeShadowLabel(rt, label, 16, 0, w - 32, h, 26f, Color.white, FontStyles.Bold, TextAlignmentOptions.Center, shadowOffset: 2.2f);
            text.characterSpacing = 3.5f;
            text.raycastTarget = false;
            return btn;
        }

        Button MakeRoundedPillButton(string name, string label, Transform parent, float x, float y, float w, float h, float size, Color textColor,
            Sprite pillSprite, UnityEngine.Events.UnityAction action, out TMP_Text text)
        {
            var rt = ProgressionUi.Rect(name, parent, x, y, w, h);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = pillSprite;
            bg.color = Color.white;
            bg.raycastTarget = true;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.22f, 1.18f, 1.10f, 1f);
            cb.pressedColor = new Color(0.82f, 0.82f, 0.85f, 1f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            btn.onClick.AddListener(action);

            text = MakeShadowLabel(rt, label, 12, 0, w - 24, h, size, textColor, FontStyles.Bold, TextAlignmentOptions.Center, shadowOffset: 1.3f);
            text.raycastTarget = false;
            return btn;
        }

        Button MakeRememberToggle(Transform parent, float x, float y, float w, float h)
        {
            var rt = ProgressionUi.Rect("RememberBtn", parent, x, y, w, h);
            var hit = rt.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0.001f);
            hit.raycastTarget = true;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = hit;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(ToggleRememberMe);

            rememberBox = ProgressionUi.Shape("CheckBox", rt, 0, 6, 22, 22, new Color(0.08f, 0.28f, 0.40f, 1f), Gold);
            rememberBox.geometry = LobbyShape.Geometry.Box;
            rememberBox.thickness = 1.6f;
            rememberBox.raycastTarget = false;

            var fill = ProgressionUi.Shape("CheckFill", rememberBox.transform, 4, 4, 14, 14, Gold, Color.clear);
            fill.geometry = LobbyShape.Geometry.Box;
            fill.raycastTarget = false;
            rememberCheckFill = fill.gameObject;

            var lbl = MakeShadowLabel(rt, "Ghi nhớ tài khoản", 30, 0, w - 30, h, 16.5f, new Color(0.90f, 0.95f, 1f, 1f), FontStyles.Bold, TextAlignmentOptions.MidlineLeft, shadowOffset: 1.4f);
            lbl.raycastTarget = false;
            return btn;
        }

        TMP_InputField MakeInputField(string name, string placeholderText, Transform parent, float x, float y, float w, float h, int limit, bool password, Sprite leftIcon)
        {
            var bg = ProgressionUi.Shape(name, parent, x, y, w, h, InputBg, InputBorder);
            bg.cut = 9f;
            bg.thickness = 1.6f;
            bg.raycastTarget = true;

            bg.gameObject.SetActive(false);

            AddFieldLeftIcon(bg.transform, leftIcon, new Color(0.42f, 0.86f, 0.98f, 0.88f));

            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            viewport.SetParent(bg.transform, false);
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(44f, 4f);
            viewport.offsetMax = new Vector2(-14f, -4f);

            var ph = new GameObject("Placeholder", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            ph.rectTransform.SetParent(viewport, false);
            ph.rectTransform.anchorMin = Vector2.zero;
            ph.rectTransform.anchorMax = Vector2.one;
            ph.rectTransform.offsetMin = ph.rectTransform.offsetMax = Vector2.zero;
            ph.font = font;
            ph.text = placeholderText;
            ph.fontSize = 18f;
            ph.color = new Color(0.58f, 0.70f, 0.80f, 0.68f);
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
            val.fontStyle = FontStyles.Bold;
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
            field.caretColor = new Color(0f, 0f, 0f, 0f);
            field.caretWidth = 2;
            field.caretBlinkRate = 1.15f;
            field.selectionColor = new Color(0.20f, 0.82f, 1.0f, 0.36f);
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

        // ─── Procedural AAA Textures & Crisp Vector Icons ───

        void BuildProceduralSprites()
        {
            vignetteSprite = RegisterSprite(CreateCenterVignetteTexture());
            panelGlassSprite = RegisterSprite(CreateFrostedGlassPanelTexture());
            // Smooth rounded pill button for "VÀO GAME" (radius = 30px on 416x64 aspect -> true smooth capsule/rounded button!)
            heroBtnSprite = RegisterSprite(CreateRoundedRectTexture(416, 64, 24f,
                new Color(0.98f, 0.76f, 0.28f, 1f),
                new Color(0.84f, 0.54f, 0.14f, 1f),
                new Color(0.54f, 0.31f, 0.08f, 1f),
                new Color(1.0f, 0.92f, 0.56f, 1f), 2.6f, addTopSpecular: true));
            // Smooth rounded square icon buttons (radius = 14px on 54x54)
            sideBtnSprite = RegisterSprite(CreateRoundedRectTexture(64, 64, 16f,
                new Color(0.90f, 0.66f, 0.24f, 1f),
                new Color(0.72f, 0.46f, 0.14f, 1f),
                new Color(0.46f, 0.28f, 0.08f, 1f),
                new Color(1.0f, 0.86f, 0.44f, 0.96f), 2.2f, addTopSpecular: true));
            // Smooth rounded bordered pill for "Chưa có tài khoản? Đăng ký" / "Đã có tài khoản? Đăng nhập"
            registerPillSprite = RegisterSprite(CreateRoundedRectTexture(292, 36, 17f,
                new Color(0.14f, 0.12f, 0.07f, 0.86f),
                new Color(0.10f, 0.09f, 0.05f, 0.90f),
                new Color(0.06f, 0.06f, 0.04f, 0.94f),
                new Color(1.0f, 0.82f, 0.32f, 0.92f), 1.8f, addTopSpecular: false));
            // Subtle rounded pill for "Chơi Khách (Offline)"
            guestPillSprite = RegisterSprite(CreateRoundedRectTexture(240, 34, 16f,
                new Color(0.05f, 0.10f, 0.18f, 0.78f),
                new Color(0.04f, 0.08f, 0.15f, 0.84f),
                new Color(0.03f, 0.06f, 0.12f, 0.90f),
                new Color(0.32f, 0.68f, 0.84f, 0.65f), 1.4f, addTopSpecular: false));
            // Smooth rounded inline server ping badge
            statusBadgeSprite = RegisterSprite(CreateRoundedRectTexture(96, 30, 14f,
                new Color(0.04f, 0.17f, 0.14f, 0.94f),
                new Color(0.03f, 0.14f, 0.12f, 0.95f),
                new Color(0.02f, 0.11f, 0.09f, 0.96f),
                new Color(0.24f, 0.94f, 0.64f, 0.78f), 1.4f, addTopSpecular: false));
            softGlowSprite = RegisterSprite(CreateSoftRadialGlowTexture(128));
            sheenSprite = RegisterSprite(CreateLightSweepTexture(64, 16));

            arrowDownSprite = RegisterSprite(CreateDownArrowTexture());
            eyeOpenSprite = RegisterSprite(CreateEyeTexture(slashed: false));
            eyeClosedSprite = RegisterSprite(CreateEyeTexture(slashed: true));
            serverIconSprite = RegisterSprite(CreateServerIconTexture());
            userIconSprite = RegisterSprite(CreateUserIconTexture());
            lockIconSprite = RegisterSprite(CreateLockIconTexture());
            starIconSprite = RegisterSprite(CreateStarIconTexture());
        }

        Sprite RegisterSprite(Texture2D tex)
        {
            ownedGraphics.Add(tex);
            var sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            ownedGraphics.Add(sp);
            return sp;
        }

        static Texture2D CreateCenterVignetteTexture()
        {
            const int w = 512, h = 288;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                // Only ultra-subtle top/bottom header/footer readability strips; zero hazy fog over the 4K Gundams!
                float topEdge = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.91f, 1.0f, ny)) * 0.42f;
                float bottomEdge = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.10f, 0.0f, ny)) * 0.48f;
                for (int x = 0; x < w; x++)
                {
                    float a = Mathf.Clamp01(Mathf.Max(topEdge, bottomEdge));
                    px[y * w + x] = new Color(0.008f, 0.016f, 0.042f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        static Texture2D CreateFrostedGlassPanelTexture()
        {
            const int w = 512, h = 340;
            const float radius = 24f;
            const float borderThick = 2.2f;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[w * h];
            float halfW = w * 0.5f - 1f;
            float halfH = h * 0.5f - 1f;
            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                Color baseCol = Color.Lerp(new Color(0.014f, 0.030f, 0.068f, 0.88f), new Color(0.028f, 0.064f, 0.138f, 0.84f), ny);
                float topRim = Mathf.Pow(Mathf.Clamp01((ny - 0.86f) / 0.14f), 2f) * 0.07f;
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1);
                    float dx = Mathf.Abs(x - halfW) - (halfW - radius);
                    float dy = Mathf.Abs(y - halfH) - (halfH - radius);
                    float sdf = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f))
                                + Mathf.Min(Mathf.Max(dx, dy), 0f) - radius;

                    float alphaMask = Mathf.Clamp01(-sdf + 0.5f);
                    if (alphaMask <= 0.001f) { px[y * w + x] = Color.clear; continue; }

                    float cx = Mathf.Abs(nx - 0.5f) * 2f;
                    float topCenterGlow = topRim * (1f - cx * 0.7f);
                    Color fill = new Color(
                        baseCol.r + topCenterGlow * 0.5f,
                        baseCol.g + topCenterGlow * 1.1f,
                        baseCol.b + topCenterGlow * 1.4f,
                        baseCol.a);

                    // Crisp anti-aliased rounded cyan-gold border baked cleanly into panel edges
                    float borderBlend = Mathf.Clamp01(sdf + borderThick + 0.5f);
                    Color borderCol = Color.Lerp(new Color(0.24f, 0.76f, 0.96f, 0.82f), new Color(0.98f, 0.82f, 0.34f, 0.90f), Mathf.Pow(cx, 2f) * 0.65f);
                    Color outCol = Color.Lerp(fill, borderCol, borderBlend);
                    outCol.a = Mathf.Lerp(fill.a, borderCol.a, borderBlend) * alphaMask;
                    px[y * w + x] = outCol;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        static Texture2D CreateRoundedRectTexture(int w, int h, float radius, Color top, Color mid, Color bottom, Color borderCol, float borderThickness, bool addTopSpecular)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[w * h];
            float halfW = w * 0.5f - 1f;
            float halfH = h * 0.5f - 1f;
            float r = Mathf.Min(radius, Mathf.Min(halfW, halfH) - 1f);

            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                Color rowCol = ny < 0.5f ? Color.Lerp(bottom, mid, ny * 2f) : Color.Lerp(mid, top, (ny - 0.5f) * 2f);
                if (addTopSpecular && ny > 0.54f)
                {
                    float gloss = Mathf.SmoothStep(0f, 1f, (ny - 0.54f) / 0.46f) * 0.25f;
                    rowCol = Color.Lerp(rowCol, new Color(1f, 0.97f, 0.84f, rowCol.a), gloss);
                }
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x - halfW) - (halfW - r);
                    float dy = Mathf.Abs(y - halfH) - (halfH - r);
                    float sdf = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f))
                                + Mathf.Min(Mathf.Max(dx, dy), 0f) - r;

                    float alphaMask = Mathf.Clamp01(-sdf + 0.5f);
                    if (alphaMask <= 0.001f) { px[y * w + x] = Color.clear; continue; }

                    float nx = x / (float)(w - 1);
                    float centerBoost = addTopSpecular ? (1f - Mathf.Abs(nx - 0.5f) * 1.2f) * 0.07f : 0f;
                    Color fill = new Color(
                        Mathf.Clamp01(rowCol.r + centerBoost),
                        Mathf.Clamp01(rowCol.g + centerBoost * 0.9f),
                        Mathf.Clamp01(rowCol.b + centerBoost * 0.6f),
                        rowCol.a);

                    float borderBlend = borderThickness > 0.01f ? Mathf.Clamp01(sdf + borderThickness + 0.5f) : 0f;
                    Color outCol = Color.Lerp(fill, borderCol, borderBlend);
                    outCol.a = Mathf.Lerp(fill.a, borderCol.a, borderBlend) * alphaMask;
                    px[y * w + x] = outCol;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        static Texture2D CreateSoftRadialGlowTexture(int s)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[s * s];
            for (int y = 0; y < s; y++)
            {
                float ny = (y / (float)(s - 1)) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = (x / (float)(s - 1)) * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - r), 2.2f);
                    px[y * s + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        static Texture2D CreateLightSweepTexture(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = (x / (float)(w - 1)) * 2f - 1f;
                    float a = Mathf.Exp(-nx * nx * 6.5f);
                    px[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        static Texture2D CreateDownArrowTexture()
        {
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[s * s];
            for (int y = 0; y < s; y++)
            {
                float ny = (y / (float)(s - 1)) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = Mathf.Abs((x / (float)(s - 1)) * 2f - 1f);
                    float halfW = Mathf.Lerp(0f, 0.64f, Mathf.InverseLerp(-0.40f, 0.34f, ny));
                    float a = (ny >= -0.42f && ny <= 0.36f)
                        ? Mathf.Clamp01((halfW - nx) * 16f) * Mathf.Clamp01((0.36f - ny) * 18f) * Mathf.Clamp01((ny + 0.42f) * 18f)
                        : 0f;
                    px[y * s + x] = new Color(1f, 0.97f, 0.90f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        static Texture2D CreateEyeTexture(bool slashed)
        {
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[s * s];
            for (int y = 0; y < s; y++)
            {
                float ny = (y / (float)(s - 1)) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = (x / (float)(s - 1)) * 2f - 1f;
                    float curve = 0.56f * Mathf.Max(0f, 1f - (nx * nx) / (0.86f * 0.86f));
                    float rimA = (Mathf.Abs(nx) <= 0.86f) ? Mathf.Clamp01((0.105f - Mathf.Abs(Mathf.Abs(ny) - curve)) * 20f) : 0f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float irisRing = Mathf.Clamp01((0.085f - Mathf.Abs(r - 0.28f)) * 24f);
                    float pupil = Mathf.Clamp01((0.14f - r) * 28f);

                    Color col = new Color(1f, 0.96f, 0.90f, rimA);
                    if (irisRing > 0.01f)
                    {
                        Color ic = slashed ? new Color(1f, 0.88f, 0.72f, irisRing) : new Color(0.28f, 0.94f, 1f, irisRing);
                        col = Color.Lerp(col, ic, ic.a);
                        col.a = Mathf.Max(col.a, ic.a);
                    }
                    if (pupil > 0.01f)
                    {
                        Color pc = slashed ? new Color(1f, 0.92f, 0.82f, pupil) : new Color(1f, 0.36f, 0.30f, pupil);
                        col = Color.Lerp(col, pc, pc.a);
                        col.a = Mathf.Max(col.a, pc.a);
                    }
                    if (slashed && Mathf.Abs(nx) < 0.78f && Mathf.Abs(ny) < 0.78f)
                    {
                        float sA = Mathf.Clamp01((0.085f - Mathf.Abs(nx - ny) * 0.7071f) * 22f);
                        if (sA > 0.01f) { col = Color.Lerp(col, new Color(1f, 0.95f, 0.85f, 1f), sA); col.a = Mathf.Max(col.a, sA); }
                    }
                    px[y * s + x] = col;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        static Texture2D CreateServerIconTexture()
        {
            const int s = 48;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[s * s];
            for (int y = 0; y < s; y++)
            {
                float ny = (y / (float)(s - 1)) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = (x / (float)(s - 1)) * 2f - 1f;
                    // 3 crisp stacked server bars
                    bool bar = Mathf.Abs(nx) < 0.74f && (
                        Mathf.Abs(ny - 0.50f) < 0.16f ||
                        Mathf.Abs(ny) < 0.16f ||
                        Mathf.Abs(ny + 0.50f) < 0.16f);
                    bool led = nx > 0.36f && nx < 0.58f && (
                        Mathf.Abs(ny - 0.50f) < 0.06f ||
                        Mathf.Abs(ny) < 0.06f ||
                        Mathf.Abs(ny + 0.50f) < 0.06f);
                    px[y * s + x] = led ? new Color(0.05f, 0.12f, 0.22f, 1f) : (bar ? Color.white : Color.clear);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        static Texture2D CreateUserIconTexture()
        {
            const int s = 48;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[s * s];
            for (int y = 0; y < s; y++)
            {
                float ny = (y / (float)(s - 1)) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = (x / (float)(s - 1)) * 2f - 1f;
                    float headD = Mathf.Sqrt(nx * nx + (ny - 0.36f) * (ny - 0.36f));
                    float headA = Mathf.Clamp01((0.34f - headD) * 16f);
                    float bodyD = Mathf.Sqrt((nx / 0.72f) * (nx / 0.72f) + ((ny + 0.72f) / 0.62f) * ((ny + 0.72f) / 0.62f));
                    float bodyA = ny < -0.06f ? Mathf.Clamp01((1.0f - bodyD) * 12f) : 0f;
                    px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Max(headA, bodyA)));
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        static Texture2D CreateLockIconTexture()
        {
            const int s = 48;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[s * s];
            for (int y = 0; y < s; y++)
            {
                float ny = (y / (float)(s - 1)) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = (x / (float)(s - 1)) * 2f - 1f;
                    bool body = Mathf.Abs(nx) < 0.62f && ny > -0.78f && ny < 0.08f;
                    float shackleR = Mathf.Sqrt(nx * nx + (ny - 0.12f) * (ny - 0.12f));
                    bool shackle = ny >= 0.04f && shackleR >= 0.28f && shackleR <= 0.48f;
                    bool keyhole = Mathf.Sqrt(nx * nx + (ny + 0.34f) * (ny + 0.34f)) < 0.13f;
                    px[y * s + x] = (body && !keyhole) || shackle ? Color.white : Color.clear;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        static Texture2D CreateStarIconTexture()
        {
            const int s = 48;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[s * s];
            for (int y = 0; y < s; y++)
            {
                float ny = (y / (float)(s - 1)) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = (x / (float)(s - 1)) * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float ang = Mathf.Atan2(ny, nx);
                    float starR = 0.56f + 0.28f * Mathf.Cos(5f * (ang - Mathf.PI * 0.5f));
                    float a = Mathf.Clamp01((starR - r) * 14f);
                    px[y * s + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        static Texture2D CreateFallbackSpaceBackdrop()
        {
            const int w = 256, h = 144;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1);
                    float leftGlow = Mathf.Exp(-((nx - 0.16f) * (nx - 0.16f) * 14f + (ny - 0.45f) * (ny - 0.45f) * 8f));
                    float rightGlow = Mathf.Exp(-((nx - 0.84f) * (nx - 0.84f) * 14f + (ny - 0.42f) * (ny - 0.42f) * 8f));
                    float topHalo = Mathf.Exp(-((nx - 0.50f) * (nx - 0.50f) * 10f + (ny - 0.82f) * (ny - 0.82f) * 14f));
                    Color c = new Color(0.03f, 0.05f, 0.12f, 1f);
                    c += new Color(0.08f, 0.45f, 0.72f, 0f) * leftGlow * 0.75f;
                    c += new Color(0.55f, 0.16f, 0.48f, 0f) * rightGlow * 0.70f;
                    c += new Color(0.35f, 0.42f, 0.72f, 0f) * topHalo * 0.55f;
                    c.a = 1f;
                    px[y * w + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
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
            caretGlow.color = new Color(cyan.r, cyan.g, cyan.b, 0.34f);
            caretGlow.raycastTarget = false;
            var gr = caretGlow.rectTransform;
            gr.anchorMin = gr.anchorMax = gr.pivot = new Vector2(0.5f, 0.5f);
            gr.sizeDelta = new Vector2(7f, 26f);

            var barGo = new GameObject("Caret Bar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            barGo.transform.SetParent(textComp.transform, false);
            caretBar = barGo.GetComponent<Image>();
            caretBar.color = cyan;
            caretBar.raycastTarget = false;
            var br = caretBar.rectTransform;
            br.anchorMin = br.anchorMax = br.pivot = new Vector2(0.5f, 0.5f);
            br.sizeDelta = new Vector2(2.4f, 24f);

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
                    frame.thickness = 1.6f;
                    frame.SetVerticesDirty();
                }
            }

            if (!focused)
            {
                if (caretBar.enabled) caretBar.enabled = false;
                if (caretGlow && caretGlow.enabled) caretGlow.enabled = false;
                return;
            }

            if (frame)
            {
                float s = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.2f);
                frame.border = Color.Lerp(cyan, gold, s * 0.45f);
                frame.color = new Color(idleFill.r + 0.03f, idleFill.g + 0.05f, idleFill.b + 0.07f, 0.99f);
                frame.thickness = 2.2f;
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

            float x = ComputeCaretLocalX(curText.Length, curPos);
            caretBar.rectTransform.anchoredPosition = new Vector2(x, 0f);
            if (caretGlow) caretGlow.rectTransform.anchoredPosition = new Vector2(x, 0f);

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
            if (pos == 0) return info.characterInfo[0].origin;
            if (pos < textLen && pos < info.characterCount) return info.characterInfo[pos].origin;

            int lastIdx = Mathf.Clamp(textLen - 1, 0, info.characterCount - 1);
            return info.characterInfo[lastIdx].xAdvance + 1.5f;
        }
    }
}
