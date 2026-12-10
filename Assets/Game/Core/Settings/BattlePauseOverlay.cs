using System;
using GundamGame.CombatDemo;
using GundamLobby;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GundamGame
{
    public sealed class BattlePauseOverlay : MonoBehaviour
    {
        static BattlePauseOverlay instance;
        GameObject view;TMP_FontAsset font;CharacterBattlePackage package;
        TurnBasedBattle.TurnBattleManager turnBattle;
        bool wasPackagePaused;
        float savedScale=1;bool active,confirmLobby;
        public static bool IsPaused=>instance&&instance.active;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap(){if(!instance)new GameObject("Pause Controller").AddComponent<BattlePauseOverlay>();}
        void Awake(){instance=this;DontDestroyOnLoad(gameObject);SceneManager.sceneLoaded+=SceneLoaded;}
        void OnDestroy(){SceneManager.sceneLoaded-=SceneLoaded;if(instance==this)instance=null;}
        void SceneLoaded(Scene _,LoadSceneMode mode){if(active)Resume();}
        void Update()
        {
            if(GundamGame.Administration.AdminPanelUI.IsOpen)return;
            if(Keyboard.current==null||(!Keyboard.current.escapeKey.wasPressedThisFrame&&!Keyboard.current.pKey.wasPressedThisFrame))return;
            if(SettingsPanelUI.IsOpen){SettingsPanelUI.Close();return;}
            if(active){Resume();return;}
            package=FindFirstObjectByType<CharacterBattlePackage>();
            turnBattle=FindFirstObjectByType<TurnBasedBattle.TurnBattleManager>();
            if(package&&(!package.Cinematic||package.ExecutionActive)&&!package.Victory&&!package.Defeat || !package&&turnBattle)Open();
        }
        public static void Show(){if(instance)instance.Open();}
        void Open()
        {
            if(active)return;
            package=FindFirstObjectByType<CharacterBattlePackage>();
            turnBattle=FindFirstObjectByType<TurnBasedBattle.TurnBattleManager>();
            savedScale=Time.timeScale;Time.timeScale=0;active=true;
            wasPackagePaused=package&&package.IsPaused;
            if(package)package.SetPaused(true);if(turnBattle&&!turnBattle.Paused)turnBattle.TogglePause();AudioManager.PauseFilter(true);Build();
        }
        void Build()
        {
            if(view){view.SetActive(false);Destroy(view);}
            view=new GameObject("Pause Overlay",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));view.transform.SetParent(transform,false);
            var canvas=view.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=1800;
            UiCanvasScalerHelper.Fit16x9(view.GetComponent<CanvasScaler>());font=AuthSession.FindVietnameseFont(TMP_Settings.defaultFontAsset);

            // Translucent tactical backdrop so the frozen battle remains subtly visible behind
            var shade=ProgressionUi.Shape("Shade",view.transform,0,0,1920,1080,new Color(.008f,.022f,.040f,.80f),Color.clear);shade.raycastTarget=true;UiCanvasScalerHelper.Stretch(shade.rectTransform);

            bool isOnlinePvp = OnlineBattleSync.IsPvpMatch || (SortieSession.IsPvP && !string.IsNullOrEmpty(SortieSession.OnlineRoomCode));
            bool isOnline = isOnlinePvp || OnlineBattleSync.IsCoopOnline || !string.IsNullOrEmpty(SortieSession.OnlineRoomCode);

            const float cardW = 660f;
            float cardH = confirmLobby ? 372f : (isOnline ? 520f : 596f);
            float cardX = (1920f - cardW) * 0.5f;
            float cardY = (1080f - cardH) * 0.5f;

            Color accent = confirmLobby ? new Color(1f, .46f, .36f, .98f) : ProgressionUi.Cyan;
            Color cardBg = new Color(.026f, .068f, .112f, .97f);
            Color cardBorder = confirmLobby ? new Color(1f, .46f, .36f, .72f) : new Color(.18f, .78f, .96f, .72f);

            var panel = ProgressionUi.Rect("Pause Panel", view.transform, cardX, cardY, cardW, cardH);
            UiCanvasScalerHelper.CenterOn1080(panel);

            // Outer soft glow frame + main chamfered card
            var outerGlow = MakeShape("Outer Glow", panel, -4f, -4f, cardW + 8f, cardH + 8f, new Color(accent.r, accent.g, accent.b, .08f), new Color(accent.r, accent.g, accent.b, .24f), 20f, 1.5f);
            outerGlow.raycastTarget = false;
            var card = MakeShape("Card Body", panel, 0f, 0f, cardW, cardH, cardBg, cardBorder, 18f, 1.8f);
            card.raycastTarget = true;

            // Glowing top accent bar
            var topBar = MakeShape("Top Accent", panel, 20f, 0f, cardW - 40f, 4f, accent, Color.clear, 0f, 0f);
            topBar.raycastTarget = false;

            // Top-right X button (back or resume)
            var closeBtn = ProgressionUi.Button("Close X", "X", panel, font, cardW - 58f, 16f, 40f, 40f, () =>
            {
                if (confirmLobby) { confirmLobby = false; Build(); }
                else Resume();
            }, false);
            StyleButton(closeBtn, new Color(.14f, .06f, .09f, .90f), new Color(.28f, .10f, .14f, .98f), new Color(.95f, .42f, .44f, .82f), Color.white, 8f, 19f);

            // Eyebrow tag
            string eyebrowText = confirmLobby
                ? (isOnlinePvp ? "CẢNH BÁO ĐẤU TRƯỜNG PVP  //  XỬ THUA" : "XÁC NHẬN THAO TÁC  //  RỜI TRẬN")
                : (isOnline ? "HỆ THỐNG CHIẾN ĐẤU TRỰC TUYẾN  //  TẠM DỪNG" : "HỆ THỐNG CHIẾN ĐẤU  //  TẠM DỪNG");
            var eyebrow = MakeText("Eyebrow", eyebrowText, panel, 48f, 22f, cardW - 116f, 24f, 14f, new Color(accent.r, accent.g, accent.b, .88f), TextAlignmentOptions.Center, FontStyles.Bold);
            eyebrow.characterSpacing = 2.4f;

            // Main heading
            string titleText = confirmLobby
                ? (isOnlinePvp ? "THOÁT TRẬN PVP SẼ BỊ XỬ THUA!" : Loc.Get("pause.confirmLobby").ToUpperInvariant())
                : Loc.Get("pause.title").ToUpperInvariant();
            var heading = MakeText("Pause Title", titleText, panel, 42f, 52f, cardW - 84f, 48f, confirmLobby ? 27f : 32f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            heading.enableAutoSizing = true;
            heading.fontSizeMin = 20f;
            heading.fontSizeMax = confirmLobby ? 28f : 33f;
            heading.textWrappingMode = TextWrappingModes.NoWrap;

            // Subtle divider
            var divider = MakeShape("Divider", panel, 44f, 110f, cardW - 88f, 1.5f, new Color(accent.r, accent.g, accent.b, .32f), Color.clear, 0f, 0f);
            divider.raycastTarget = false;

            if(confirmLobby)
            {
                string subMsg = isOnlinePvp
                    ? "Nếu rời trận ngay bây giờ, đối thủ sẽ được xử thắng và cả hai người chơi sẽ trở về Sảnh chính."
                    : (isOnline
                        ? "Bạn sẽ rời khỏi trận phối hợp hiện tại và trở về Sảnh chính. Đồng đội còn sống vẫn tiếp tục chiến đấu."
                        : "Tiến trình trận đấu hiện tại sẽ không được lưu khi bạn quay về Sảnh chính.");
                var infoBox = MakeShape("Info Box", panel, 48f, 132f, cardW - 96f, 92f, new Color(accent.r, accent.g, accent.b, .09f), new Color(accent.r, accent.g, accent.b, .34f), 10f, 1.2f);
                infoBox.raycastTarget = false;
                var infoTxt = MakeText("Confirm Sub", subMsg, panel, 66f, 142f, cardW - 132f, 72f, 18f, new Color(.84f, .92f, .96f, .95f), TextAlignmentOptions.Center, FontStyles.Normal);
                infoTxt.textWrappingMode = TextWrappingModes.Normal;

                float halfW = (cardW - 96f - 18f) * 0.5f;
                var backBtn = ProgressionUi.Button("nav.back", Loc.Get("nav.back"), panel, font, 48f, 250f, halfW, 64f, () => { confirmLobby = false; Build(); }, false);
                StyleButton(backBtn, new Color(.06f, .15f, .22f, .95f), new Color(.10f, .24f, .34f, 1f), new Color(.35f, .76f, .92f, .78f), Color.white, 10f, 21f);

                var confirmBtn = ProgressionUi.Button("settings.confirm", Loc.Get("settings.confirm"), panel, font, 48f + halfW + 18f, 250f, halfW, 64f, ConfirmExitToLobby, false);
                StyleButton(confirmBtn, new Color(.52f, .12f, .16f, .96f), new Color(.70f, .16f, .21f, 1f), new Color(1f, .48f, .44f, .96f), Color.white, 10f, 22f);

                MakeText("Confirm Hint", "NHẤN ESC ĐỂ QUAY LẠI", panel, 48f, cardH - 36f, cardW - 96f, 22f, 13f, new Color(.58f, .72f, .80f, .80f), TextAlignmentOptions.Center, FontStyles.Normal);
                return;
            }

            float btnX = 52f;
            float btnW = cardW - 104f;
            float btnH = 62f;
            float step = 76f;
            float y = 134f;

            var resumeBtn = ProgressionUi.Button("pause.resume", Loc.Get("pause.resume"), panel, font, btnX, y, btnW, btnH, Resume, false);
            StyleButton(resumeBtn, new Color(.04f, .44f, .62f, .96f), new Color(.07f, .58f, .78f, 1f), new Color(.42f, .92f, 1f, .96f), Color.white, 11f, 23f);
            y += step;

            var settingsBtn = ProgressionUi.Button("settings.title", Loc.Get("settings.title"), panel, font, btnX, y, btnW, btnH, () => SettingsPanelUI.Open(), false);
            StyleButton(settingsBtn, new Color(.05f, .13f, .20f, .94f), new Color(.09f, .22f, .32f, 1f), new Color(.22f, .66f, .84f, .68f), new Color(.92f, .97f, 1f), 11f, 21f);
            y += step;

            if (!isOnline)
            {
                var restartBtn = ProgressionUi.Button("pause.restart", Loc.Get("pause.restart"), panel, font, btnX, y, btnW, btnH, () => Load(SceneManager.GetActiveScene().name), false);
                StyleButton(restartBtn, new Color(.05f, .13f, .20f, .94f), new Color(.09f, .22f, .32f, 1f), new Color(.22f, .66f, .84f, .68f), new Color(.92f, .97f, 1f), 11f, 21f);
                y += step;
            }

            var lobbyBtn = ProgressionUi.Button("pause.lobby", Loc.Get("pause.lobby"), panel, font, btnX, y, btnW, btnH, () => { confirmLobby = true; Build(); }, false);
            StyleButton(lobbyBtn, new Color(.24f, .07f, .10f, .94f), new Color(.38f, .11f, .15f, 1f), new Color(.95f, .42f, .44f, .82f), new Color(1f, .90f, .90f), 11f, 21f);
            y += step;

            var feedbackBtn = ProgressionUi.Button("settings.feedback", Loc.Get("settings.feedback"), panel, font, btnX, y, btnW, btnH, () => BetaFeedbackOverlay.Open(), false);
            StyleButton(feedbackBtn, new Color(.05f, .11f, .17f, .92f), new Color(.09f, .19f, .28f, 1f), new Color(.22f, .52f, .68f, .55f), new Color(.84f, .93f, .98f), 11f, 20f);

            MakeText("Pause Hint", "NHẤN ESC HOẶC P ĐỂ TIẾP TỤC CHIẾN ĐẤU", panel, 48f, cardH - 38f, cardW - 96f, 22f, 13f, new Color(.56f, .72f, .82f, .78f), TextAlignmentOptions.Center, FontStyles.Normal);
        }

        static LobbyShape MakeShape(string name, Transform parent, float x, float y, float w, float h, Color fill, Color border, float cut, float thickness)
        {
            var s = ProgressionUi.Shape(name, parent, x, y, w, h, fill, border);
            s.cut = cut;
            s.thickness = thickness;
            s.SetVerticesDirty();
            return s;
        }

        TMP_Text MakeText(string name, string text, Transform parent, float x, float y, float w, float h, float size, Color color, TextAlignmentOptions align, FontStyles style)
        {
            var t = ProgressionUi.Text(name, text, parent, font, x, y, w, h, size, color);
            t.alignment = align;
            t.fontStyle = style;
            return t;
        }

        static void StyleButton(Button btn, Color normal, Color hover, Color border, Color textColor, float cut, float fontSize)
        {
            if (!btn) return;
            var shape = btn.GetComponent<LobbyShape>();
            if (shape)
            {
                shape.color = normal;
                shape.border = border;
                shape.cut = cut;
                shape.thickness = 1.6f;
                shape.SetVerticesDirty();
            }
            var hv = btn.GetComponent<LobbyHover>();
            if (hv)
            {
                hv.normal = normal;
                hv.hover = hover;
                hv.pressed = Color.Lerp(hover, Color.white, 0.14f);
            }
            var lbl = btn.GetComponentInChildren<TMP_Text>();
            if (lbl)
            {
                lbl.color = textColor;
                lbl.enableAutoSizing = false;
                lbl.fontSize = fontSize;
                lbl.fontStyle = FontStyles.Bold;
                lbl.alignment = TextAlignmentOptions.Center;
            }
        }
        void ConfirmExitToLobby()
        {
            if(OnlineBattleSync.IsPvpMatch)
            {
                Resume();
                OnlineBattleSync.TriggerLocalPvpForfeitExit();
                return;
            }
            if(!string.IsNullOrEmpty(SortieSession.OnlineRoomCode))
            {
                OnlineBattleSync.NotifyLocalLeaveBattle(true);
                SortieSession.OnlineRoomCode="";
                SortieSession.OnlineSquadCount=1;
                Story.StoryArenaSession.Clear();
            }
            Load("HomeLobby");
        }
        void Button(Transform panel,string key,float y,Action action)=>ProgressionUi.Button(key,Loc.Get(key),panel,font,0,y,700,70,()=>action());
        public void Resume(){if(!active)return;if(view)view.SetActive(false);Time.timeScale=savedScale;active=false;confirmLobby=false;if(package)package.SetPaused(wasPackagePaused);if(turnBattle&&turnBattle.Paused)turnBattle.TogglePause();AudioManager.PauseFilter(false);}
        void Load(string scene){Resume();SceneLoadingOverlay.Load(scene);}
    }
}
