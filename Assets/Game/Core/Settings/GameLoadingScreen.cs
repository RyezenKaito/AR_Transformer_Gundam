using System;
using System.Collections;
using GundamGame.CombatDemo;
using GundamLobby;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GundamGame
{
    // Full-screen sci-fi loading screen used for every scene hop: lobby -> battle,
    // battle -> next stage / retry, and battle -> lobby. It survives the scene swap,
    // then waits until the battle package exists before fading out, so the player
    // never sees the half-built arena.
    public sealed class GameLoadingScreen : MonoBehaviour
    {
        static GameLoadingScreen instance;
        public static bool Busy => instance;
        // Optional art for the next load (set by the lobby right before deploying).
        public static Sprite PendingPreview;

        static readonly Color Deep = new(.008f,.020f,.040f,1);
        static readonly Color Cyan = new(.37f,.88f,1);
        static readonly Color Line = new(.18f,.39f,.48f);
        static readonly Color White = new(.93f,.97f,1);
        static readonly Color Muted = new(.55f,.70f,.78f);
        static readonly Color Amber = new(1,.73f,.33f);

        const int Segments = 36;
        CanvasGroup group;
        RectTransform scanLine, spinnerOuter, spinnerInner, content;
        Image preview;
        Image[] segments;
        TMP_Text percent, status;
        float shown;

        public static bool Load(string scenePath, string title = null, string subtitle = null, string modeTag = null)
        {
            if (instance) return true;
            if (!Application.CanStreamedLevelBeLoaded(scenePath)) { Debug.LogError("Scene not in build: " + scenePath); return false; }
            var go = new GameObject("Game Loading Screen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            DontDestroyOnLoad(go);
            instance = go.AddComponent<GameLoadingScreen>();
            var sprite = PendingPreview; PendingPreview = null;
            instance.Build(title ?? Loc.Get("loading.title"), subtitle ?? "", modeTag ?? DefaultTag(), sprite);
            instance.StartCoroutine(instance.Travel(scenePath));
            return true;
        }

        static string DefaultTag()
        {
            if (SortieSession.IsTutorialTrial) return Loc.Get("loadscreen.tag.tutorial");
            if (SortieSession.IsChallenge) return Loc.Get("loadscreen.tag.challenge");
            if (SortieSession.IsTraining) return Loc.Get("loadscreen.tag.training");
            if (SortieSession.IsPvP) return Loc.Get("loadscreen.tag.online");
            return Loc.Get("loadscreen.tag.campaign");
        }

        void Build(string title, string subtitle, string modeTag, Sprite art)
        {
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 3000;
            UiCanvasScalerHelper.Fit16x9(GetComponent<CanvasScaler>());
            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            var font = LocFontResolver.Resolve();
            var root = (RectTransform)transform;

            Box("Backdrop", root, 0, 0, 1, 1, Deep).raycastTarget = true;
            if (art)
            {
                var frame = Area("Preview frame", root, 0, 0, 1, 1);
                frame.gameObject.AddComponent<RectMask2D>();
                preview = Box("Battlefield preview", frame, 0, 0, 1, 1, new Color(.55f, .70f, .80f, .38f));
                preview.sprite = art;
                var fit = preview.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = art.rect.width / Mathf.Max(1, art.rect.height);
            }
            Gradient(Area("Left shade", root, 0, 0, .70f, 1), new Color(.006f, .016f, .034f, .96f), new Color(.006f, .016f, .034f, 0), false);
            Gradient(Area("Bottom shade", root, 0, 0, 1, .45f), new Color(.006f, .016f, .034f, 0), new Color(.006f, .016f, .034f, .97f), true);
            var grid = Shape("Tactical grid", root, 0, 0, 1, 1, new Color(.30f, .80f, 1, .045f), Color.clear, 0);
            grid.geometry = LobbyShape.Geometry.Grid;
            scanLine = Box("Scan line", root, 0, .5f, 1, .5f, new Color(.40f, .92f, 1, .18f)).rectTransform;
            scanLine.sizeDelta = new Vector2(0, 3);

            content = Area("Content", root, 0, 0, 1, 1);
            var brackets = Shape("Frame brackets", content, .022f, .035f, .978f, .965f, new Color(.40f, .92f, 1, .55f), Color.clear, 34);
            brackets.geometry = LobbyShape.Geometry.Corners;

            // Header strip
            Box("Header line", content, .045f, .905f, .955f, .907f, new Color(.30f, .75f, .95f, .35f));
            Text("System id", "GN-LINK // TACTICAL TRANSFER", content, font, .045f, .912f, .50f, .950f, 20, Muted);
            Text("Clock", "SECURE CHANNEL  //  ONLINE", content, font, .55f, .912f, .955f, .950f, 20, Muted, TextAlignmentOptions.MidlineRight);

            // Title block
            var tagPlate = Shape("Mode tag", content, .045f, .735f, .045f + Mathf.Clamp(modeTag.Length * .0105f + .05f, .14f, .40f), .785f, new Color(.03f, .14f, .20f, .95f), Cyan, 8);
            Text("Mode tag text", modeTag, tagPlate.transform, font, .06f, 0, .94f, 1, 24, Cyan, TextAlignmentOptions.Center, true);
            Box("Title accent", content, .045f, .555f, .049f, .715f, Cyan);
            var heading = Text("Title", (title ?? "").ToUpperInvariant(), content, font, .062f, .600f, .70f, .720f, 92, White, TextAlignmentOptions.MidlineLeft, true);
            heading.characterSpacing = 3;
            Text("Subtitle", subtitle ?? "", content, font, .064f, .552f, .70f, .602f, 30, Muted);

            // Spinner (right side)
            var spinSlot = Area("Spinner slot", content, .770f, .50f, .930f, .785f);
            var spin = Area("Spinner", spinSlot, 0, 0, 1, 1);
            spin.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            spinnerOuter = Area("Outer ring", spin, 0, 0, 1, 1);
            var ring = Shape("Ring", spinnerOuter, 0, 0, 1, 1, Color.clear, new Color(.40f, .92f, 1, .45f), 0);
            ring.geometry = LobbyShape.Geometry.Ring; ring.thickness = 3;
            for (int i = 0; i < 3; i++)
            {
                var dot = Area("Orbit marker", spinnerOuter, .5f, .5f, .5f, .5f);
                float a = i * 120f * Mathf.Deg2Rad;
                dot.anchorMin = dot.anchorMax = new Vector2(.5f + Mathf.Cos(a) * .48f, .5f + Mathf.Sin(a) * .48f);
                dot.sizeDelta = new Vector2(16, 16);
                Shape("Marker", dot, 0, 0, 1, 1, i == 0 ? Cyan : new Color(.40f, .92f, 1, .45f), Color.clear, 0).geometry = LobbyShape.Geometry.Diamond;
            }
            spinnerInner = Area("Inner core", spin, .20f, .20f, .80f, .80f);
            var hex = Shape("Hex core", spinnerInner, 0, 0, 1, 1, new Color(.03f, .12f, .18f, .92f), Cyan, 0);
            hex.geometry = LobbyShape.Geometry.Hexagon; hex.thickness = 2;
            percent = Text("Percent", "0%", spin, font, .1f, .3f, .9f, .7f, 46, White, TextAlignmentOptions.Center, true);

            // Progress
            status = Text("Status", Loc.Get("loadscreen.status1"), content, font, .045f, .245f, .70f, .290f, 26, Cyan);
            var bar = Area("Segmented progress", content, .045f, .205f, .955f, .235f);
            segments = new Image[Segments];
            for (int i = 0; i < Segments; i++)
            {
                float x0 = i / (float)Segments, x1 = (i + 1) / (float)Segments - .004f;
                segments[i] = Box("Segment " + (i + 1), bar, x0, 0, x1, 1, new Color(.10f, .22f, .29f, .85f));
            }

            // Tip
            var tip = Shape("Tip plate", content, .045f, .075f, .955f, .170f, new Color(.02f, .06f, .10f, .88f), Line, 12);
            Text("Tip label", Loc.Get("loadscreen.tip"), tip.transform, font, .018f, .10f, .17f, .90f, 22, Amber, TextAlignmentOptions.MidlineLeft, true);
            var tipText = Text("Tip text", Loc.Get("loading.tip" + UnityEngine.Random.Range(1, 13)), tip.transform, font, .17f, .08f, .985f, .92f, 25, White);
            tipText.textWrappingMode = TextWrappingModes.Normal;
        }

        IEnumerator Travel(string scenePath)
        {
            Time.timeScale = 1;
            float start = Time.unscaledTime;
            for (float t = 0; t < .22f; t += Time.unscaledDeltaTime) { group.alpha = t / .22f; Animate(); yield return null; }
            group.alpha = 1;
            yield return null;

            var request = SceneManager.LoadSceneAsync(scenePath);
            if (request == null) { Finish(); yield break; }
            request.allowSceneActivation = false;
            while (shown < .70f || request.progress < .9f)
            {
                shown = Mathf.MoveTowards(shown, Mathf.Min(.70f, request.progress / .9f * .70f + .02f), Time.unscaledDeltaTime * .9f);
                Animate(); yield return null;
            }
            request.allowSceneActivation = true;
            while (!request.isDone) { Animate(); yield return null; }

            // Battle scenes build the arena over a few frames: hold until a combat package exists.
            float wait = Time.unscaledTime;
            while (Time.unscaledTime - wait < 12f && ArenaPending())
            {
                shown = Mathf.MoveTowards(shown, .96f, Time.unscaledDeltaTime * .35f);
                Animate(); yield return null;
            }
            while (shown < 1f || Time.unscaledTime - start < 1.4f)
            {
                shown = Mathf.MoveTowards(shown, 1f, Time.unscaledDeltaTime * 1.4f);
                Animate(); yield return null;
            }
            status.text = Loc.Get("loadscreen.ready");
            for (float t = 0; t < .35f; t += Time.unscaledDeltaTime)
            {
                float k = t / .35f;
                group.alpha = 1 - k;
                content.localScale = Vector3.one * (1 + k * .04f);
                Animate(); yield return null;
            }
            Finish();
        }

        static bool ArenaPending()
        {
            var host = FindAnyObjectByType<GundamGame.Story.StoryArenaHost>();
            if (!host) return false;
            var package = FindAnyObjectByType<CharacterBattlePackage>();
            return !package || !package.gameObject.activeInHierarchy;
        }

        void Finish()
        {
            if (instance == this) instance = null;
            Destroy(gameObject);
        }

        void Animate()
        {
            float now = Time.unscaledTime;
            if (spinnerOuter) spinnerOuter.localRotation = Quaternion.Euler(0, 0, -now * 70f);
            if (spinnerInner) spinnerInner.localRotation = Quaternion.Euler(0, 0, now * 35f);
            if (scanLine)
            {
                float y = 1 - Mathf.Repeat(now * .22f, 1f);
                scanLine.anchorMin = new Vector2(0, y); scanLine.anchorMax = new Vector2(1, y);
            }
            if (preview && !preview.sprite) preview.enabled = false;
            int lit = Mathf.RoundToInt(shown * Segments);
            for (int i = 0; i < segments.Length; i++)
            {
                bool on = i < lit;
                float pulse = i == lit - 1 ? .75f + Mathf.PingPong(now * 3, .25f) : 1f;
                segments[i].color = on ? new Color(Cyan.r * pulse, Cyan.g * pulse, Cyan.b * pulse, 1) : new Color(.10f, .22f, .29f, .85f);
            }
            percent.text = Mathf.RoundToInt(shown * 100) + "%";
            if (shown < 1f)
            {
                int phase = Mathf.Clamp(Mathf.FloorToInt(shown * 4f), 0, 3) + 1;
                string key = "loadscreen.status" + phase;
                string value = Loc.Get(key);
                if (status.text != value) status.text = value;
            }
        }

        void OnDestroy() { if (instance == this) instance = null; }

        // --- small UI helpers -------------------------------------------------
        static RectTransform Area(string name, Transform parent, float x0, float y0, float x1, float y1)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(x0, y0); rect.anchorMax = new Vector2(x1, y1);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }
        static Image Box(string name, Transform parent, float x0, float y0, float x1, float y1, Color color)
        {
            var image = Area(name, parent, x0, y0, x1, y1).gameObject.AddComponent<Image>();
            image.color = color; image.raycastTarget = false;
            return image;
        }
        static LobbyShape Shape(string name, Transform parent, float x0, float y0, float x1, float y1, Color fill, Color border, float cut)
        {
            var shape = Area(name, parent, x0, y0, x1, y1).gameObject.AddComponent<LobbyShape>();
            shape.color = fill; shape.border = border; shape.cut = cut; shape.thickness = 1.5f; shape.raycastTarget = false;
            return shape;
        }
        static void Gradient(RectTransform rect, Color from, Color to, bool vertical)
        {
            var shape = rect.gameObject.AddComponent<LobbyShape>();
            shape.color = from; shape.border = Color.clear; shape.cut = 0; shape.thickness = 0; shape.raycastTarget = false;
            shape.gradient = true; shape.gradientVertical = vertical; shape.gradientEnd = to;
        }
        static TMP_Text Text(string name, string value, Transform parent, TMP_FontAsset font, float x0, float y0, float x1, float y1,
            float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft, bool bold = false)
        {
            var label = Area(name, parent, x0, y0, x1, y1).gameObject.AddComponent<TextMeshProUGUI>();
            if (font) label.font = font;
            label.text = value; label.fontSize = size; label.color = color; label.alignment = align;
            label.enableAutoSizing = true; label.fontSizeMax = size; label.fontSizeMin = 12;
            label.textWrappingMode = TextWrappingModes.NoWrap; label.raycastTarget = false;
            if (bold) label.fontStyle = FontStyles.Bold;
            return label;
        }
    }
}
