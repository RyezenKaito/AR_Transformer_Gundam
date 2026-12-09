using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GundamLobby
{
    /// <summary>
    /// AAA Forced-Click Spotlight Overlay:
    /// - 4-Quad physical hole mask dimming & blocking all non-target buttons while passing clicks to the real target button.
    /// - 3-Layer Pulsing Neon Glow (Breathing Cyan<->Gold Frame + 2 Expanding Ripple Rings + Gold Corner Brackets + Sheen Sweep + Bouncing Arrow).
    /// - Operator Note Card with step badge, Vietnamese description, enemy/boss intel, and blocked-click surge feedback.
    /// - Anti-soft-lock watchdog + Always-on top-right Skip button (sortingOrder 361) + Compact Quest Tracker.
    /// </summary>
    public sealed class TutorialSpotlightUi : MonoBehaviour
    {
        public static TutorialSpotlightUi Instance { get; private set; }

        /// <summary>True ONLY during fullscreen InfoNote modals (no hole). False during 4-quad hole ForcedAction so real buttons (incl. WeaponryLoadout) accept clicks!</summary>
        public static bool IsModalBlocking => Instance != null && Instance.spotlightRoot != null && Instance.spotlightRoot.activeSelf && !Instance.holeMode;

        /// <summary>True whenever any spotlight (InfoNote or ForcedAction) is visible.</summary>
        public static bool IsSpotlightActive => Instance != null && Instance.spotlightRoot != null && Instance.spotlightRoot.activeSelf;

        static readonly Color DimColor = new Color(0.006f, 0.016f, 0.032f, 0.76f);
        static readonly Color Cyan = new Color(0.16f, 0.90f, 1.0f, 1f);
        static readonly Color Gold = new Color(1.0f, 0.84f, 0.29f, 1f);
        static readonly Color Green = new Color(0.28f, 0.94f, 0.65f, 1f);
        static readonly Color WarnAmber = new Color(1.0f, 0.72f, 0.24f, 1f);
        static readonly Color Muted = new Color(0.72f, 0.85f, 0.92f, 1f);
        static readonly Color CardBg = new Color(0.018f, 0.052f, 0.088f, 0.97f);

        static readonly Vector3[] WorldCorners = new Vector3[4];

        TMP_FontAsset font;
        Canvas mainCanvas;
        RectTransform canvasRect;
        GameObject spotlightRoot;

        // 4-Quad Hole Mask + Fullscreen Scrim (InfoNote mode)
        Image fullScrim;
        Image topQuad, bottomQuad, leftQuad, rightQuad;

        // 3-Layer AAA Pulsing Glow around target hole
        RectTransform glowGroup;
        LobbyShape breathingFrame;
        LobbyShape ripple1, ripple2;
        LobbyShape cornerBrackets;
        RectTransform sheenMaskRect;
        LobbyShape sheenStrip;
        RectTransform arrowRoot;
        LobbyShape arrowHead, arrowStem;

        // Operator Note Card
        const float NoteCardWidth = 620f;
        const float NoteInnerWidth = 568f;
        RectTransform noteCard;
        LobbyShape noteCardShape, noteAccentBar, noteDivider;
        TMP_Text noteBadge, noteTitle, noteBody, noteEnemy, noteAction, noteWarning;
        Button noteContinueBtn, noteSecondaryBtn;
        TMP_Text noteContinueLabel, noteSecondaryLabel;

        // Always-on-top Skip Bar (sortingOrder 361)
        GameObject skipCanvasGo;
        Button globalSkipBtn;

        // Compact Top-Right Quest Tracker
        GameObject trackerRoot;
        TMP_Text trackerHeader;
        TMP_Text[] questLabels = new TMP_Text[3];
        Button[] questJumpBtns = new Button[3];
        TMP_Text[] questJumpLabels = new TMP_Text[3];
        LobbyShape trackerFrame;

        // Runtime State
        RectTransform currentTarget;
        float holePadding = 8f;
        bool holeMode;
        Action onContinue;
        Action onSecondary;
        Action onTargetLost;
        Action onSkipRequested;
        Action<int> onQuestJump;
        float surgeUntil;
        float shakeUntil;
        float warnUntil;
        float targetMissingTimer;

        public static TutorialSpotlightUi EnsureInstance()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("Tutorial Spotlight UI");
            Instance = go.AddComponent<TutorialSpotlightUi>();
            return Instance;
        }

        public static void HideImmediate()
        {
            if (Instance == null) return;
            Instance.HideSpotlight();
            Instance.HideTracker();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void EnsureBuilt()
        {
            if (mainCanvas != null) return;
            font = AuthSession.FindVietnameseFont();

            // Main Spotlight + Tracker Canvas (sortingOrder 360)
            var canvasGo = new GameObject("Tutorial Spotlight Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            mainCanvas = canvasGo.GetComponent<Canvas>();
            mainCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            mainCanvas.sortingOrder = 360;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasRect = (RectTransform)canvasGo.transform;

            // Spotlight Root
            spotlightRoot = new GameObject("Spotlight Root", typeof(RectTransform));
            spotlightRoot.transform.SetParent(canvasGo.transform, false);
            var sr = (RectTransform)spotlightRoot.transform;
            sr.anchorMin = Vector2.zero;
            sr.anchorMax = Vector2.one;
            sr.offsetMin = sr.offsetMax = Vector2.zero;

            // Fullscreen Scrim (used for InfoNote mode)
            fullScrim = CreateDimQuad("Full Scrim", spotlightRoot.transform, OnInfoScrimClicked);
            var fsr = fullScrim.rectTransform;
            fsr.anchorMin = Vector2.zero;
            fsr.anchorMax = Vector2.one;
            fsr.offsetMin = fsr.offsetMax = Vector2.zero;

            // 4-Quad Hole Mask (used for ForcedAction mode)
            topQuad = CreateDimQuad("Dim Top", spotlightRoot.transform, OnBlockedDimClicked);
            bottomQuad = CreateDimQuad("Dim Bottom", spotlightRoot.transform, OnBlockedDimClicked);
            leftQuad = CreateDimQuad("Dim Left", spotlightRoot.transform, OnBlockedDimClicked);
            rightQuad = CreateDimQuad("Dim Right", spotlightRoot.transform, OnBlockedDimClicked);

            // 3-Layer Pulsing Glow Container (non-raycast!)
            var gg = new GameObject("Pulsing Glow Group", typeof(RectTransform));
            gg.transform.SetParent(spotlightRoot.transform, false);
            glowGroup = (RectTransform)gg.transform;
            glowGroup.anchorMin = glowGroup.anchorMax = glowGroup.pivot = new Vector2(0.5f, 0.5f);

            ripple2 = CreateGlowShape("Ripple Ring 2", glowGroup, LobbyShape.Geometry.Panel, Color.clear, Cyan, 10f, 1.8f);
            ripple1 = CreateGlowShape("Ripple Ring 1", glowGroup, LobbyShape.Geometry.Panel, Color.clear, Cyan, 10f, 2.2f);
            breathingFrame = CreateGlowShape("Breathing Neon Frame", glowGroup, LobbyShape.Geometry.Panel, new Color(0.16f, 0.88f, 1f, 0.08f), Cyan, 10f, 2.8f);
            cornerBrackets = CreateGlowShape("Gold Corner Brackets", glowGroup, LobbyShape.Geometry.Corners, Gold, Color.clear, 16f, 3.0f);

            // Diagonal Sheen Sweep clipped strictly to target frame
            var maskGo = new GameObject("Sheen Mask", typeof(RectTransform), typeof(RectMask2D));
            maskGo.transform.SetParent(glowGroup, false);
            sheenMaskRect = (RectTransform)maskGo.transform;
            sheenMaskRect.anchorMin = Vector2.zero;
            sheenMaskRect.anchorMax = Vector2.one;
            sheenMaskRect.offsetMin = sheenMaskRect.offsetMax = Vector2.zero;

            sheenStrip = CreateGlowShape("Sheen Strip", sheenMaskRect, LobbyShape.Geometry.Slant, new Color(1f, 0.98f, 0.86f, 0.26f), Color.clear, 26f, 0f);
            sheenStrip.rectTransform.anchorMin = sheenStrip.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            sheenStrip.rectTransform.sizeDelta = new Vector2(72f, 220f);

            // Animated Bouncing Pointer Arrow
            var arrowGo = new GameObject("Pointer Arrow", typeof(RectTransform));
            arrowGo.transform.SetParent(spotlightRoot.transform, false);
            arrowRoot = (RectTransform)arrowGo.transform;
            arrowRoot.anchorMin = arrowRoot.anchorMax = arrowRoot.pivot = new Vector2(0.5f, 0.5f);
            arrowRoot.sizeDelta = new Vector2(44f, 44f);

            arrowStem = CreateGlowShape("Arrow Stem", arrowRoot, LobbyShape.Geometry.Box, Gold, Color.clear, 0f, 0f);
            arrowStem.rectTransform.anchorMin = arrowStem.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            arrowStem.rectTransform.anchoredPosition = new Vector2(0f, 14f);
            arrowStem.rectTransform.sizeDelta = new Vector2(8f, 22f);

            arrowHead = CreateGlowShape("Arrow Head", arrowRoot, LobbyShape.Geometry.Triangle, Gold, Cyan, 0f, 1.5f);
            arrowHead.rectTransform.anchorMin = arrowHead.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            arrowHead.rectTransform.anchoredPosition = new Vector2(0f, -6f);
            arrowHead.rectTransform.sizeDelta = new Vector2(28f, 20f);

            BuildNoteCard(spotlightRoot.transform);
            BuildQuestTracker(canvasGo.transform);
            BuildGlobalSkipBar();

            spotlightRoot.SetActive(false);
            trackerRoot.SetActive(false);
            skipCanvasGo.SetActive(false);
        }

        void BuildNoteCard(Transform parent)
        {
            var cardGo = new GameObject("Operator Note Card", typeof(RectTransform));
            cardGo.transform.SetParent(parent, false);
            noteCard = (RectTransform)cardGo.transform;
            noteCard.anchorMin = noteCard.anchorMax = noteCard.pivot = new Vector2(0.5f, 0.5f);
            noteCard.sizeDelta = new Vector2(NoteCardWidth, 320f);

            noteCardShape = cardGo.AddComponent<LobbyShape>();
            noteCardShape.geometry = LobbyShape.Geometry.Panel;
            noteCardShape.color = CardBg;
            noteCardShape.border = Cyan;
            noteCardShape.cut = 16f;
            noteCardShape.thickness = 2.0f;
            noteCardShape.raycastTarget = true;

            noteAccentBar = ProgressionUi.Shape("Note Accent", noteCard, 0, 0, 6, 320, Gold, Color.clear);
            noteAccentBar.geometry = LobbyShape.Geometry.Box;

            noteBadge = MakeText("Badge", noteCard, 26, 16, NoteInnerWidth, 24, 14.5f, Gold, FontStyles.Bold);
            noteTitle = MakeText("Title", noteCard, 26, 42, NoteInnerWidth, 34, 22f, Color.white, FontStyles.Bold, wrap: true);
            noteDivider = ProgressionUi.Shape("Divider", noteCard, 26, 82, NoteInnerWidth, 1.5f, new Color(0.16f, 0.62f, 0.78f, 0.48f), Color.clear);
            noteDivider.geometry = LobbyShape.Geometry.Box;

            noteBody = MakeText("Body", noteCard, 26, 94, NoteInnerWidth, 90, 16.5f, Muted, FontStyles.Normal, wrap: true);
            noteEnemy = MakeText("EnemyIntel", noteCard, 26, 190, NoteInnerWidth, 50, 15.5f, new Color(1.0f, 0.78f, 0.45f, 1f), FontStyles.Bold, wrap: true);
            noteAction = MakeText("ActionLine", noteCard, 26, 248, NoteInnerWidth, 34, 16f, Cyan, FontStyles.Bold, wrap: true);
            noteWarning = MakeText("WarningLine", noteCard, 26, 286, NoteInnerWidth, 28, 15.5f, WarnAmber, FontStyles.Bold, wrap: true);

            noteContinueBtn = CreateCardButton("ContinueBtn", "ĐÃ HIỂU · TIẾP TỤC >", noteCard, 320, 260, 274, 44, () =>
            {
                var cb = onContinue;
                cb?.Invoke();
            }, primary: true, out noteContinueLabel);

            noteSecondaryBtn = CreateCardButton("SecondaryBtn", "ĐÓNG NOTE", noteCard, 26, 260, 274, 44, () =>
            {
                var cb = onSecondary;
                cb?.Invoke();
            }, primary: false, out noteSecondaryLabel);
        }

        void BuildQuestTracker(Transform parent)
        {
            var rt = ProgressionUi.Rect("Tutorial Quest Tracker", parent, 1920 - 388, 128, 364, 232);
            trackerRoot = rt.gameObject;

            trackerFrame = rt.gameObject.AddComponent<LobbyShape>();
            trackerFrame.geometry = LobbyShape.Geometry.Panel;
            trackerFrame.color = new Color(0.015f, 0.048f, 0.080f, 0.94f);
            trackerFrame.border = new Color(0.16f, 0.76f, 0.96f, 0.85f);
            trackerFrame.cut = 14f;
            trackerFrame.thickness = 1.6f;
            trackerFrame.raycastTarget = true;

            ProgressionUi.Shape("Tracker Top", rt, 0, 0, 364, 4, Gold, Color.clear).geometry = LobbyShape.Geometry.Box;
            trackerHeader = MakeText("Header", rt, 16, 10, 332, 26, 15.5f, Gold, FontStyles.Bold);
            trackerHeader.text = "NHIỆM VỤ TÂN THỦ (0 / 3)";

            string[] jumpCaptions = { "ĐẤU THỬ", "MỞ SHOP", "GÁN ĐỒ" };
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                float y = 46 + i * 50;
                questLabels[i] = MakeText("Quest " + i, rt, 16, y + 6, 226, 36, 15.5f, Color.white, FontStyles.Normal, wrap: true);
                questJumpBtns[i] = CreateCardButton("Jump " + i, jumpCaptions[i], rt, 248, y + 4, 102, 34, () => onQuestJump?.Invoke(idx), primary: true, out questJumpLabels[i]);
                if (questJumpLabels[i]) questJumpLabels[i].fontSize = 13.5f;
            }

            CreateCardButton("Tracker Skip", "BỎ QUA HƯỚNG DẪN", rt, 16, 194, 332, 28, () => onSkipRequested?.Invoke(), primary: false, out var skipLbl);
            if (skipLbl) { skipLbl.fontSize = 13f; skipLbl.color = Muted; }
        }

        void BuildGlobalSkipBar()
        {
            // Separate Canvas at sortingOrder = 361 so Skip is ALWAYS clickable on top of every spotlight!
            skipCanvasGo = new GameObject("Tutorial Skip Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            skipCanvasGo.transform.SetParent(transform, false);
            var canvas = skipCanvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 361;
            var scaler = skipCanvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            globalSkipBtn = CreateCardButton("Global Skip Tutorial", "BỎ QUA HƯỚNG DẪN [X]", skipCanvasGo.transform, 1920 - 260, 16, 240, 42,
                () => onSkipRequested?.Invoke(), primary: false, out var lbl);
            var shape = globalSkipBtn.GetComponent<LobbyShape>();
            if (shape)
            {
                shape.color = new Color(0.14f, 0.04f, 0.06f, 0.94f);
                shape.border = new Color(1f, 0.55f, 0.36f, 0.92f);
                shape.thickness = 1.6f;
                shape.SetVerticesDirty();
            }
            if (lbl) { lbl.fontSize = 15f; lbl.color = new Color(1f, 0.86f, 0.78f, 1f); }
        }

        public void SetCallbacks(Action skipHandler, Action<int> questJumpHandler)
        {
            onSkipRequested = skipHandler;
            onQuestJump = questJumpHandler;
        }

        /// <summary>
        /// Shows a ForcedAction spotlight with physical 4-quad hole over the target button + 3-layer pulsing glow + Operator Note Card.
        /// No "Continue" button is shown — the player MUST click the real glowing target button!
        /// </summary>
        public void ShowForcedSpotlight(
            RectTransform target,
            string badge,
            string title,
            string body,
            string actionHint,
            string enemyIntel = "",
            float padding = 8f,
            Action targetLostCallback = null)
        {
            EnsureBuilt();
            if (target == null || !target.gameObject.activeInHierarchy)
            {
                targetLostCallback?.Invoke();
                return;
            }

            currentTarget = target;
            holePadding = Mathf.Max(2f, padding);
            holeMode = true;
            onContinue = null;
            onSecondary = null;
            onTargetLost = targetLostCallback;
            targetMissingTimer = 0f;
            warnUntil = 0f;

            spotlightRoot.SetActive(true);
            skipCanvasGo.SetActive(true);
            fullScrim.gameObject.SetActive(false);
            topQuad.gameObject.SetActive(true);
            bottomQuad.gameObject.SetActive(true);
            leftQuad.gameObject.SetActive(true);
            rightQuad.gameObject.SetActive(true);
            glowGroup.gameObject.SetActive(true);
            arrowRoot.gameObject.SetActive(true);

            PopulateNote(badge, title, body, enemyIntel, actionHint, showContinue: false, continueText: null, showSecondary: false, secondaryText: null);
            UpdateSpotlightGeometry();
        }

        /// <summary>
        /// Shows an explanatory InfoNote modal (either centered or highlighting a target visually without forcing a click through it).
        /// </summary>
        public void ShowInfoNote(
            string badge,
            string title,
            string body,
            string enemyIntel,
            string actionHint,
            string continueText,
            Action continueCallback,
            string secondaryText = null,
            Action secondaryCallback = null,
            RectTransform visualHighlightTarget = null)
        {
            EnsureBuilt();
            currentTarget = visualHighlightTarget;
            holeMode = false;
            onContinue = continueCallback;
            onSecondary = secondaryCallback;
            onTargetLost = null;
            warnUntil = 0f;

            spotlightRoot.SetActive(true);
            skipCanvasGo.SetActive(true);
            fullScrim.gameObject.SetActive(true);
            topQuad.gameObject.SetActive(false);
            bottomQuad.gameObject.SetActive(false);
            leftQuad.gameObject.SetActive(false);
            rightQuad.gameObject.SetActive(false);

            bool hasVisual = visualHighlightTarget != null && visualHighlightTarget.gameObject.activeInHierarchy;
            glowGroup.gameObject.SetActive(hasVisual);
            arrowRoot.gameObject.SetActive(false);

            PopulateNote(badge, title, body, enemyIntel, actionHint,
                showContinue: true, continueText: string.IsNullOrEmpty(continueText) ? "ĐÃ HIỂU · TIẾP TỤC >" : continueText,
                showSecondary: !string.IsNullOrEmpty(secondaryText), secondaryText: secondaryText);

            if (hasVisual)
            {
                UpdateSpotlightGeometry();
            }
            else
            {
                noteCard.anchoredPosition = Vector2.zero;
            }
        }

        public void HideSpotlight()
        {
            currentTarget = null;
            holeMode = false;
            onContinue = null;
            onSecondary = null;
            onTargetLost = null;
            if (spotlightRoot) spotlightRoot.SetActive(false);
            if (skipCanvasGo) skipCanvasGo.SetActive(false);
        }

        public void UpdateQuestTracker(bool visible, bool battleDone, bool shopDone, bool equipDone)
        {
            EnsureBuilt();
            if (!trackerRoot) return;
            trackerRoot.SetActive(visible);
            if (!visible) return;

            int doneCount = (battleDone ? 1 : 0) + (shopDone ? 1 : 0) + (equipDone ? 1 : 0);
            trackerHeader.text = $"NHIỆM VỤ TÂN THỦ ({doneCount} / 3)";

            SetQuestRow(0, battleDone, "1. Đấu thử 1 Map tập huấn", "ĐẤU THỬ");
            SetQuestRow(1, shopDone, "2. Vào SHOP mua thử trang bị", "MỞ SHOP");
            SetQuestRow(2, equipDone, "3. Vào WEAPONRY gán trang bị", "GÁN ĐỒ");
        }

        public void HideTracker()
        {
            if (trackerRoot) trackerRoot.SetActive(false);
        }

        void SetQuestRow(int index, bool done, string text, string btnText)
        {
            questLabels[index].text = (done ? "<color=#47F0A6>[OK] " : "<color=#FFD64A>[ ] </color>") + text + (done ? "</color>" : "");
            questJumpBtns[index].interactable = !done;
            questJumpLabels[index].text = done ? "XONG" : btnText;
            var shape = questJumpBtns[index].GetComponent<LobbyShape>();
            if (shape)
            {
                shape.color = done ? new Color(0.04f, 0.16f, 0.12f, 0.9f) : new Color(0.04f, 0.42f, 0.58f, 1f);
                shape.border = done ? Green : Cyan;
                shape.SetVerticesDirty();
            }
        }

        void PopulateNote(string badge, string title, string body, string enemyIntel, string actionHint,
            bool showContinue, string continueText, bool showSecondary, string secondaryText)
        {
            noteBadge.text = string.IsNullOrEmpty(badge) ? "HƯỚNG DẪN TÂN THỦ  ·  [NOTE]" : badge;
            noteTitle.text = title ?? "";
            noteBody.text = body ?? "";

            bool hasEnemy = !string.IsNullOrEmpty(enemyIntel);
            noteEnemy.gameObject.SetActive(hasEnemy);
            noteEnemy.text = hasEnemy ? enemyIntel : "";

            bool hasAction = !string.IsNullOrEmpty(actionHint);
            noteAction.gameObject.SetActive(hasAction);
            noteAction.text = hasAction ? (">> " + actionHint) : "";

            noteWarning.text = "";

            // Dynamically measure every block so Vietnamese multi-line text NEVER overlaps!
            float y = 16f;
            noteBadge.rectTransform.anchoredPosition = new Vector2(26f, -y);
            noteBadge.rectTransform.sizeDelta = new Vector2(NoteInnerWidth, 22f);
            y += 26f;

            float titleH = Mathf.Max(28f, Mathf.Ceil(noteTitle.GetPreferredValues(noteTitle.text, NoteInnerWidth, 0f).y) + 4f);
            noteTitle.rectTransform.anchoredPosition = new Vector2(26f, -y);
            noteTitle.rectTransform.sizeDelta = new Vector2(NoteInnerWidth, titleH);
            y += titleH + 8f;

            if (noteDivider)
            {
                noteDivider.rectTransform.anchoredPosition = new Vector2(26f, -y);
                noteDivider.rectTransform.sizeDelta = new Vector2(NoteInnerWidth, 1.5f);
                y += 12f;
            }

            if (!string.IsNullOrEmpty(noteBody.text))
            {
                noteBody.gameObject.SetActive(true);
                float bodyH = Mathf.Max(26f, Mathf.Ceil(noteBody.GetPreferredValues(noteBody.text, NoteInnerWidth, 0f).y) + 6f);
                noteBody.rectTransform.anchoredPosition = new Vector2(26f, -y);
                noteBody.rectTransform.sizeDelta = new Vector2(NoteInnerWidth, bodyH);
                y += bodyH + 10f;
            }
            else
            {
                noteBody.gameObject.SetActive(false);
            }

            if (hasEnemy)
            {
                float enemyH = Mathf.Max(24f, Mathf.Ceil(noteEnemy.GetPreferredValues(noteEnemy.text, NoteInnerWidth, 0f).y) + 6f);
                noteEnemy.rectTransform.anchoredPosition = new Vector2(26f, -y);
                noteEnemy.rectTransform.sizeDelta = new Vector2(NoteInnerWidth, enemyH);
                y += enemyH + 10f;
            }

            if (hasAction)
            {
                float actionH = Mathf.Max(24f, Mathf.Ceil(noteAction.GetPreferredValues(noteAction.text, NoteInnerWidth, 0f).y) + 6f);
                noteAction.rectTransform.anchoredPosition = new Vector2(26f, -y);
                noteAction.rectTransform.sizeDelta = new Vector2(NoteInnerWidth, actionH);
                y += actionH + 12f;
            }

            noteContinueBtn.gameObject.SetActive(showContinue);
            if (showContinue && noteContinueLabel) noteContinueLabel.text = continueText;
            noteSecondaryBtn.gameObject.SetActive(showSecondary);
            if (showSecondary && noteSecondaryLabel) noteSecondaryLabel.text = secondaryText;

            if (showContinue || showSecondary)
            {
                noteWarning.gameObject.SetActive(false);
                if (showSecondary && showContinue)
                {
                    var secRt = (RectTransform)noteSecondaryBtn.transform;
                    secRt.anchoredPosition = new Vector2(26f, -y);
                    secRt.sizeDelta = new Vector2(274f, 44f);
                    var contRt = (RectTransform)noteContinueBtn.transform;
                    contRt.anchoredPosition = new Vector2(320f, -y);
                    contRt.sizeDelta = new Vector2(274f, 44f);
                }
                else if (showContinue)
                {
                    var contRt = (RectTransform)noteContinueBtn.transform;
                    contRt.anchoredPosition = new Vector2(NoteCardWidth - 26f - 290f, -y);
                    contRt.sizeDelta = new Vector2(290f, 44f);
                }
                else
                {
                    var secRt = (RectTransform)noteSecondaryBtn.transform;
                    secRt.anchoredPosition = new Vector2(26f, -y);
                    secRt.sizeDelta = new Vector2(274f, 44f);
                }
                y += 44f + 18f;
            }
            else
            {
                noteWarning.gameObject.SetActive(true);
                noteWarning.rectTransform.anchoredPosition = new Vector2(26f, -y);
                noteWarning.rectTransform.sizeDelta = new Vector2(NoteInnerWidth, 28f);
                y += 30f + 14f;
            }

            float cardH = Mathf.Max(210f, y);
            noteCard.sizeDelta = new Vector2(NoteCardWidth, cardH);
            noteAccentBar.rectTransform.sizeDelta = new Vector2(6f, cardH);
            noteCardShape.SetVerticesDirty();
            noteAccentBar.SetVerticesDirty();
        }

        void OnBlockedDimClicked()
        {
            if (!holeMode) return;
            surgeUntil = Time.unscaledTime + 0.42f;
            shakeUntil = Time.unscaledTime + 0.40f;
            warnUntil = Time.unscaledTime + 2.4f;
            if (noteWarning)
            {
                noteWarning.text = "[!] Hãy nhấn vào nút đang phát sáng để tiếp tục!";
                noteWarning.color = WarnAmber;
            }
        }

        void OnInfoScrimClicked()
        {
            // Keep InfoNote strictly deliberate — user clicks Continue button or Skip
            surgeUntil = Time.unscaledTime + 0.25f;
        }

        void LateUpdate()
        {
            if (!IsSpotlightActive) return;

            // Anti-Soft-Lock Watchdog: if target vanished during ForcedAction, release dim mask safely!
            if (holeMode)
            {
                if (currentTarget == null || !currentTarget.gameObject.activeInHierarchy)
                {
                    targetMissingTimer += Time.unscaledDeltaTime;
                    if (targetMissingTimer >= 0.15f)
                    {
                        var lostCb = onTargetLost;
                        HideSpotlight();
                        lostCb?.Invoke();
                        return;
                    }
                    return;
                }
                targetMissingTimer = 0f;
            }

            if (currentTarget != null && currentTarget.gameObject.activeInHierarchy)
            {
                UpdateSpotlightGeometry();
                AnimatePulsingGlow();
            }

            if (noteWarning && holeMode && warnUntil > 0f && Time.unscaledTime > warnUntil)
            {
                noteWarning.text = "";
                warnUntil = 0f;
            }
        }

        void UpdateSpotlightGeometry()
        {
            if (currentTarget == null || canvasRect == null) return;

            Canvas targetCanvas = currentTarget.GetComponentInParent<Canvas>();
            Camera srcCam = (targetCanvas != null && targetCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                ? targetCanvas.worldCamera
                : null;

            currentTarget.GetWorldCorners(WorldCorners);
            float minX = float.MaxValue, minY = float.MaxValue;
            float maxX = float.MinValue, maxY = float.MinValue;
            for (int i = 0; i < 4; i++)
            {
                Vector2 screenPt = RectTransformUtility.WorldToScreenPoint(srcCam, WorldCorners[i]);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPt, null, out Vector2 localPt);
                if (localPt.x < minX) minX = localPt.x;
                if (localPt.x > maxX) maxX = localPt.x;
                if (localPt.y < minY) minY = localPt.y;
                if (localPt.y > maxY) maxY = localPt.y;
            }

            Rect cr = canvasRect.rect;
            float hMinX = Mathf.Clamp(minX - holePadding, cr.xMin, cr.xMax);
            float hMaxX = Mathf.Clamp(maxX + holePadding, cr.xMin, cr.xMax);
            float hMinY = Mathf.Clamp(minY - holePadding, cr.yMin, cr.yMax);
            float hMaxY = Mathf.Clamp(maxY + holePadding, cr.yMin, cr.yMax);

            float hW = Mathf.Max(20f, hMaxX - hMinX);
            float hH = Mathf.Max(20f, hMaxY - hMinY);
            float hCx = (hMinX + hMaxX) * 0.5f;
            float hCy = (hMinY + hMaxY) * 0.5f;

            if (holeMode)
            {
                SetQuadBounds(topQuad.rectTransform, cr.xMin, cr.xMax, hMaxY, cr.yMax);
                SetQuadBounds(bottomQuad.rectTransform, cr.xMin, cr.xMax, cr.yMin, hMinY);
                SetQuadBounds(leftQuad.rectTransform, cr.xMin, hMinX, hMinY, hMaxY);
                SetQuadBounds(rightQuad.rectTransform, hMaxX, cr.xMax, hMinY, hMaxY);
            }

            // Position 3-Layer Pulsing Glow centered on hole
            glowGroup.anchoredPosition = new Vector2(hCx, hCy);
            glowGroup.sizeDelta = new Vector2(hW + 8f, hH + 8f);

            // Position Bouncing Pointer Arrow (above target unless target is near top edge)
            if (arrowRoot.gameObject.activeSelf)
            {
                bool targetNearTop = hMaxY > cr.yMax - 120f;
                float bounce = Mathf.Sin(Time.unscaledTime * 6.5f) * 8f;
                float shakeX = Time.unscaledTime < shakeUntil ? Mathf.Sin(Time.unscaledTime * 58f) * 10f : 0f;
                if (targetNearTop)
                {
                    arrowRoot.localRotation = Quaternion.Euler(0f, 0f, 180f); // point UP toward top nav button
                    arrowRoot.anchoredPosition = new Vector2(hCx + shakeX, hMinY - 34f - bounce);
                }
                else
                {
                    arrowRoot.localRotation = Quaternion.identity; // point DOWN toward target
                    arrowRoot.anchoredPosition = new Vector2(hCx + shakeX, hMaxY + 34f + bounce);
                }
            }

            // Auto-position Operator Note Card cleanly away from the hole (zero overlap!)
            PositionNoteCard(cr, hMinX, hMaxX, hMinY, hMaxY, hCx, hCy);
        }

        void PositionNoteCard(Rect cr, float hMinX, float hMaxX, float hMinY, float hMaxY, float hCx, float hCy)
        {
            float cw = noteCard.sizeDelta.x;
            float ch = noteCard.sizeDelta.y;
            float safeMinX = cr.xMin + 28f + cw * 0.5f;
            float safeMaxX = cr.xMax - 28f - cw * 0.5f;
            float safeMinY = cr.yMin + 28f + ch * 0.5f;
            float safeMaxY = cr.yMax - 78f - ch * 0.5f; // keep below Global Skip Bar

            float gap = 36f;
            Vector2 chosen;

            float spaceBelow = hMinY - cr.yMin;
            float spaceAbove = (cr.yMax - 74f) - hMaxY;
            float spaceRight = cr.xMax - hMaxX;
            float spaceLeft = hMinX - cr.xMin;

            if (spaceBelow >= ch + gap + 32f && hCy > 0f)
            {
                chosen = new Vector2(hCx, hMinY - gap - ch * 0.5f - (hMaxY > cr.yMax - 120f ? 42f : 0f));
            }
            else if (spaceAbove >= ch + gap + 32f && hCy <= 0f)
            {
                chosen = new Vector2(hCx, hMaxY + gap + ch * 0.5f + 36f);
            }
            else if (spaceLeft >= cw + gap + 20f && spaceLeft >= spaceRight)
            {
                chosen = new Vector2(hMinX - gap - cw * 0.5f, hCy);
            }
            else if (spaceRight >= cw + gap + 20f)
            {
                chosen = new Vector2(hMaxX + gap + cw * 0.5f, hCy);
            }
            else if (spaceBelow >= spaceAbove)
            {
                chosen = new Vector2(hCx, hMinY - gap - ch * 0.5f);
            }
            else
            {
                chosen = new Vector2(hCx, hMaxY + gap + ch * 0.5f);
            }

            chosen.x = Mathf.Clamp(chosen.x, safeMinX, safeMaxX);
            chosen.y = Mathf.Clamp(chosen.y, safeMinY, safeMaxY);
            noteCard.anchoredPosition = chosen;
        }

        void AnimatePulsingGlow()
        {
            float t = Time.unscaledTime;
            bool surging = t < surgeUntil;
            float breath = 0.5f + 0.5f * Mathf.Sin(t * 4.4f);

            // Layer 1: Breathing Neon Frame (Cyan <-> Gold)
            Color neon = surging ? Gold : Color.Lerp(Cyan, Gold, breath);
            float scale = surging ? 1.09f : Mathf.Lerp(1.00f, 1.035f, breath);
            breathingFrame.rectTransform.localScale = Vector3.one * scale;
            breathingFrame.border = neon;
            breathingFrame.color = new Color(neon.r, neon.g, neon.b, surging ? 0.22f : Mathf.Lerp(0.05f, 0.14f, breath));
            breathingFrame.thickness = surging ? 4.4f : Mathf.Lerp(2.2f, 3.6f, breath);
            breathingFrame.SetVerticesDirty();

            // Layer 2: 2 Phase-Offset Expanding Pulse Ripple Rings
            AnimateRipple(ripple1, (t * 0.85f) % 1f, neon);
            AnimateRipple(ripple2, ((t * 0.85f) + 0.5f) % 1f, Cyan);

            // Layer 3: 4 Gold Corner Target Brackets breathing outward
            float cornerPad = surging ? 16f : Mathf.Lerp(6f, 13f, breath);
            cornerBrackets.rectTransform.anchorMin = Vector2.zero;
            cornerBrackets.rectTransform.anchorMax = Vector2.one;
            cornerBrackets.rectTransform.offsetMin = new Vector2(-cornerPad, -cornerPad);
            cornerBrackets.rectTransform.offsetMax = new Vector2(cornerPad, cornerPad);
            cornerBrackets.color = surging ? Color.white : Color.Lerp(Gold, Cyan, 0.25f * (1f - breath));
            cornerBrackets.thickness = surging ? 4.0f : 3.0f;
            cornerBrackets.SetVerticesDirty();

            // Diagonal Sheen Sweep every 1.8s
            float sheenCycle = (t % 1.8f) / 1.8f;
            float halfW = glowGroup.sizeDelta.x * 0.5f + 90f;
            float sx = Mathf.Lerp(-halfW, halfW, Mathf.Clamp01(sheenCycle * 1.45f));
            sheenStrip.rectTransform.anchoredPosition = new Vector2(sx, 0f);
            sheenStrip.rectTransform.sizeDelta = new Vector2(68f, Mathf.Max(80f, glowGroup.sizeDelta.y + 40f));

            // Pulse Note Card accent border lightly
            if (noteCardShape)
            {
                noteCardShape.border = surging ? WarnAmber : Color.Lerp(Cyan, Gold, breath * 0.45f);
                noteCardShape.SetVerticesDirty();
            }
        }

        static void AnimateRipple(LobbyShape ring, float phase, Color tint)
        {
            float expand = Mathf.Lerp(2f, 22f, phase);
            float alpha = (1f - phase) * (1f - phase) * 0.78f;
            ring.rectTransform.anchorMin = Vector2.zero;
            ring.rectTransform.anchorMax = Vector2.one;
            ring.rectTransform.offsetMin = new Vector2(-expand, -expand);
            ring.rectTransform.offsetMax = new Vector2(expand, expand);
            ring.border = new Color(tint.r, tint.g, tint.b, alpha);
            ring.thickness = Mathf.Lerp(2.4f, 1.0f, phase);
            ring.SetVerticesDirty();
        }

        static void SetQuadBounds(RectTransform rt, float minX, float maxX, float minY, float maxY)
        {
            float w = Mathf.Max(0f, maxX - minX);
            float h = Mathf.Max(0f, maxY - minY);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);
            rt.sizeDelta = new Vector2(w, h);
        }

        static Image CreateDimQuad(string name, Transform parent, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = DimColor;
            img.raycastTarget = true;
            var btn = go.GetComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);
            return img;
        }

        static LobbyShape CreateGlowShape(string name, Transform parent, LobbyShape.Geometry geom, Color fill, Color border, float cut, float thickness)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(LobbyShape));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var shape = go.GetComponent<LobbyShape>();
            shape.geometry = geom;
            shape.color = fill;
            shape.border = border;
            shape.cut = cut;
            shape.thickness = thickness;
            shape.raycastTarget = false;
            return shape;
        }

        TMP_Text MakeText(string name, Transform parent, float x, float y, float w, float h, float size, Color color, FontStyles style, bool wrap = false)
        {
            var t = ProgressionUi.Text(name, "", parent, font, x, y, w, h, size, color);
            t.enableAutoSizing = false;
            t.fontSize = size;
            t.fontStyle = style;
            t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            return t;
        }

        Button CreateCardButton(string name, string label, Transform parent, float x, float y, float w, float h,
            UnityEngine.Events.UnityAction onClick, bool primary, out TMP_Text text)
        {
            var shape = ProgressionUi.Shape(name, parent, x, y, w, h,
                primary ? new Color(0.04f, 0.44f, 0.62f, 1f) : new Color(0.025f, 0.08f, 0.12f, 0.96f),
                primary ? Cyan : new Color(0.18f, 0.40f, 0.50f, 0.9f));
            shape.cut = 8f;
            shape.thickness = primary ? 1.8f : 1.3f;
            shape.raycastTarget = true;

            var btn = shape.gameObject.AddComponent<Button>();
            btn.targetGraphic = shape;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(onClick);

            var hover = shape.gameObject.AddComponent<LobbyHover>();
            hover.surface = shape;
            hover.normal = shape.color;
            hover.hover = primary ? new Color(0.07f, 0.54f, 0.74f, 1f) : new Color(0.05f, 0.22f, 0.30f, 1f);
            hover.pressed = new Color(0.10f, 0.60f, 0.80f, 1f);

            text = ProgressionUi.Text("Label", label, shape.transform, font, 10, 0, w - 20, h, 16f, Color.white);
            text.enableAutoSizing = true;
            text.fontSizeMin = 12f;
            text.fontSizeMax = 16.5f;
            text.alignment = TextAlignmentOptions.Center;
            text.fontStyle = FontStyles.Bold;
            var tr = text.rectTransform;
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(10f, 2f);
            tr.offsetMax = new Vector2(-10f, -2f);
            return btn;
        }
    }
}
