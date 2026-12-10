using System;
using System.Collections;
using GundamGame.CombatDemo;
using GundamLobby;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GundamGame.Story
{
    // Animated victory screen shown when a Story / Challenge battle is won.
    public sealed class StoryVictoryScreen : MonoBehaviour
    {
        public sealed class Data
        {
            public string stageHeader;
            public int defeated, total, credits, cores;
            public bool rewarded, tutorial, challenge, hasNext;
            public float autoExitSeconds;
            public bool autoLobbyPrimary;
            public DemoFighter player;
        }

        static readonly Color Deep = new(.006f, .016f, .034f);
        static readonly Color Cyan = new(.37f, .88f, 1);
        static readonly Color Line = new(.18f, .39f, .48f);
        static readonly Color White = new(.93f, .97f, 1);
        static readonly Color Muted = new(.55f, .70f, .78f);
        static readonly Color Gold = new(1, .80f, .36f);
        static readonly Color Green = new(.45f, .96f, .74f);

        Data data;
        TMP_FontAsset font;
        CanvasGroup group, panelGroup, buttonGroup;
        RectTransform title, titleGlow, burst, burstInner, lineLeft, lineRight, panel;
        TMP_Text creditsText, coresText, autoExitNote;
        Action onLobbyAction;
        LobbyShape[] stars = new LobbyShape[3];
        Button[] buttons = Array.Empty<Button>();
        bool locked;

        public static bool Show(Transform parent, Data data, Action next, Action retry, Action lobby)
        {
            try
            {
                var go = new GameObject("Victory Screen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                go.transform.SetParent(parent, false);
                var screen = go.AddComponent<StoryVictoryScreen>();
                screen.Build(data, next, retry, lobby);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return false;
            }
        }

        int Rating()
        {
            if (!data.player || data.player.maxHealth <= 0) return 3;
            float hp = data.player.Health / (float)data.player.maxHealth;
            return hp >= .6f ? 3 : hp >= .3f ? 2 : 1;
        }

        void Build(Data source, Action next, Action retry, Action lobby)
        {
            data = source;
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 400;
            UiCanvasScalerHelper.Fit16x9(GetComponent<CanvasScaler>());
            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            font = LocFontResolver.Resolve();
            var root = (RectTransform)transform;

            var shade = Box("Backdrop", root, 0, 0, 1, 1, new Color(Deep.r, Deep.g, Deep.b, .96f));
            shade.raycastTarget = true;
            Gradient(Area("Top glow", root, 0, .55f, 1, 1), new Color(.10f, .45f, .65f, .30f), new Color(.10f, .45f, .65f, 0));
            Shape("Grid", root, 0, 0, 1, 1, new Color(.30f, .80f, 1, .04f), Color.clear, 0).geometry = LobbyShape.Geometry.Grid;

            // Emblem burst behind the title
            burst = Area("Burst", root, .5f, .73f, .5f, .73f);
            burst.sizeDelta = new Vector2(520, 520);
            var outer = Shape("Burst ring", burst, 0, 0, 1, 1, Color.clear, new Color(Gold.r, Gold.g, Gold.b, .35f), 0);
            outer.geometry = LobbyShape.Geometry.Ring; outer.thickness = 3;
            for (int i = 0; i < 8; i++)
            {
                var ray = Area("Ray", burst, .5f, .5f, .5f, .5f);
                ray.sizeDelta = new Vector2(6, 620);
                ray.localRotation = Quaternion.Euler(0, 0, i * 22.5f);
                var core = Box("Ray core", ray, 0, .30f, 1, .70f, new Color(Gold.r, Gold.g, Gold.b, .10f));
                core.raycastTarget = false;
            }
            burstInner = Area("Burst inner", burst, .18f, .18f, .82f, .82f);
            var hex = Shape("Emblem", burstInner, 0, 0, 1, 1, new Color(.05f, .10f, .14f, .55f), new Color(Gold.r, Gold.g, Gold.b, .55f), 0);
            hex.geometry = LobbyShape.Geometry.Hexagon; hex.thickness = 2;

            // Title
            titleGlow = Text("Title glow", Loc.Get("victory.title"), root, .10f, .66f, .90f, .84f, 150, new Color(Gold.r, Gold.g, Gold.b, .22f), TextAlignmentOptions.Center, true).rectTransform;
            var t = Text("Title", Loc.Get("victory.title"), root, .10f, .66f, .90f, .84f, 132, White, TextAlignmentOptions.Center, true);
            t.characterSpacing = 10;
            t.enableVertexGradient = true;
            t.colorGradient = new VertexGradient(White, White, Gold, Gold);
            title = t.rectTransform;
            lineLeft = Box("Accent left", root, .18f, .645f, .40f, .648f, Gold).rectTransform;
            lineRight = Box("Accent right", root, .60f, .645f, .82f, .648f, Gold).rectTransform;
            lineLeft.pivot = new Vector2(1, .5f); lineRight.pivot = new Vector2(0, .5f);
            Text("Subtitle", Loc.Get(data.challenge ? "victory.subtitleChallenge" : "victory.subtitle"), root, .30f, .615f, .70f, .66f, 30, Gold, TextAlignmentOptions.Center, true).characterSpacing = 6;

            // Result panel
            panel = Area("Result panel", root, .27f, .17f, .73f, .595f);
            panelGroup = panel.gameObject.AddComponent<CanvasGroup>();
            var plate = Shape("Plate", panel, 0, 0, 1, 1, new Color(.025f, .06f, .10f, 1f), Line, 22);
            plate.raycastTarget = true;
            Box("Plate accent", panel, .03f, .985f, .30f, .993f, Cyan);
            Text("Stage", data.stageHeader ?? "", panel, .05f, .86f, .95f, .96f, 30, White, TextAlignmentOptions.Center, true);

            // Rating stars
            int rating = Rating();
            for (int i = 0; i < 3; i++)
            {
                var slot = Area("Star " + (i + 1), panel, .5f, .755f, .5f, .755f);
                slot.sizeDelta = new Vector2(i == 1 ? 74 : 62, i == 1 ? 74 : 62);
                slot.anchoredPosition = new Vector2((i - 1) * 92, i == 1 ? 8 : 0);
                var star = Shape("Diamond", slot, 0, 0, 1, 1, i < rating ? Gold : new Color(.12f, .20f, .26f), i < rating ? White : Line, 0);
                star.geometry = LobbyShape.Geometry.Diamond; star.thickness = 2;
                slot.localScale = Vector3.zero;
                stars[i] = star;
            }
            Text("Rating", Loc.Get("victory.rating" + rating), panel, .05f, .62f, .95f, .69f, 24, rating == 3 ? Gold : Cyan, TextAlignmentOptions.Center, true);

            // Stat rows
            Row("victory.targets", data.defeated + " / " + data.total, .50f, White);
            int hpPct = data.player && data.player.maxHealth > 0 ? Mathf.RoundToInt(100f * data.player.Health / data.player.maxHealth) : 100;
            Row("victory.hpLeft", hpPct + "%", .415f, hpPct >= 60 ? Green : hpPct >= 30 ? Gold : new Color(1, .45f, .40f));

            // Rewards
            var reward = Shape("Reward strip", panel, .05f, .215f, .95f, .345f, new Color(.04f, .11f, .16f, .95f), new Color(Gold.r, Gold.g, Gold.b, .55f), 10);
            if (data.rewarded)
            {
                Text("Reward label", Loc.Get("victory.rewards"), reward.transform, .03f, .05f, .30f, .95f, 22, Gold, TextAlignmentOptions.MidlineLeft, true);
                creditsText = Text("Credits", "+0 CREDITS", reward.transform, .30f, .05f, .66f, .95f, 30, White, TextAlignmentOptions.Center, true);
                coresText = Text("Cores", "+0 F-CORE", reward.transform, .66f, .05f, .97f, .95f, 30, Cyan, TextAlignmentOptions.Center, true);
            }
            else
            {
                Text("Reward note", Loc.Get(data.tutorial ? "victory.tutorialReward" : "victory.noReward"), reward.transform, .03f, .05f, .97f, .95f, 24, data.tutorial ? Gold : Muted, TextAlignmentOptions.Center, true)
                    .textWrappingMode = TextWrappingModes.Normal;
            }

            // Buttons
            onLobbyAction = lobby;
            var row = Area("Buttons", panel, .05f, .045f, .95f, .17f);
            buttonGroup = row.gameObject.AddComponent<CanvasGroup>();
            var list = new System.Collections.Generic.List<Button>();
            if (data.hasNext && next != null) list.Add(MakeButton(row, Loc.Get(data.challenge ? "victory.nextChallenge" : "victory.next"), true, next));
            if (retry != null) list.Add(MakeButton(row, Loc.Get("victory.retry"), false, retry));
            list.Add(MakeButton(row, Loc.Get("victory.lobby"), data.autoLobbyPrimary || !data.hasNext, lobby));
            buttons = list.ToArray();
            float step = 1f / buttons.Length;
            for (int i = 0; i < buttons.Length; i++)
            {
                var rect = (RectTransform)buttons[i].transform;
                rect.anchorMin = new Vector2(step * i + .012f, 0);
                rect.anchorMax = new Vector2(step * (i + 1) - .012f, 1);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
            }
            if (data.autoExitSeconds > 0f)
            {
                autoExitNote = Text("Auto Exit Note", $"TỰ ĐỘNG THOÁT RA SẢNH SAU {Mathf.CeilToInt(data.autoExitSeconds)}s...", panel, .08f, .175f, .92f, .23f, 20, Cyan, TextAlignmentOptions.Center, true);
            }
            StartCoroutine(Play());
        }

        void Row(string key, string value, float y, Color valueColor)
        {
            var strip = Area("Row " + key, panel, .08f, y - .07f, .92f, y);
            Box("Divider", strip, 0, 0, 1, .02f, new Color(Line.r, Line.g, Line.b, .6f));
            Text("Label", Loc.Get(key), strip, 0, .05f, .65f, 1, 24, Muted);
            Text("Value", value, strip, .55f, .05f, 1, 1, 28, valueColor, TextAlignmentOptions.MidlineRight, true);
        }

        Button MakeButton(Transform parent, string label, bool primary, Action action)
        {
            var shape = Shape(label, parent, 0, 0, 1, 1, primary ? new Color(.05f, .32f, .44f) : new Color(.03f, .08f, .12f, .96f), primary ? Cyan : Line, 12);
            shape.raycastTarget = true;
            if (primary) { shape.gradient = shape.gradientVertical = true; shape.gradientEnd = new Color(.03f, .20f, .29f); }
            var button = shape.gameObject.AddComponent<Button>();
            button.targetGraphic = shape;
            button.transition = Selectable.Transition.None;
            var hover = shape.gameObject.AddComponent<LobbyHover>();
            hover.surface = shape; hover.normal = shape.color; hover.hover = new Color(.08f, .37f, .47f); hover.pressed = new Color(.10f, .46f, .60f);
            button.onClick.AddListener(() =>
            {
                if (locked) return;
                locked = true;
                foreach (var b in buttons) if (b) b.interactable = false;
                action?.Invoke();
            });
            Text("Label", label, shape.transform, .05f, .05f, .95f, .95f, 26, White, TextAlignmentOptions.Center, true);
            return button;
        }

        IEnumerator Play()
        {
            panelGroup.alpha = 0; buttonGroup.alpha = 0; buttonGroup.interactable = false;
            lineLeft.localScale = lineRight.localScale = new Vector3(0, 1, 1);
            for (float e = 0; e < .30f; e += Time.unscaledDeltaTime) { group.alpha = e / .30f; Spin(); yield return null; }
            group.alpha = 1;
            for (float e = 0; e < .45f; e += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, e / .45f);
                title.localScale = Vector3.one * Mathf.Lerp(1.7f, 1f, k);
                titleGlow.localScale = Vector3.one * Mathf.Lerp(2.2f, 1.05f, k);
                burst.localScale = Vector3.one * Mathf.Lerp(.2f, 1f, k);
                lineLeft.localScale = lineRight.localScale = new Vector3(k, 1, 1);
                Spin(); yield return null;
            }
            title.localScale = Vector3.one; burst.localScale = Vector3.one; lineLeft.localScale = lineRight.localScale = Vector3.one;
            for (float e = 0; e < .30f; e += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, e / .30f);
                panelGroup.alpha = k; panel.anchoredPosition = new Vector2(0, -40 * (1 - k));
                Spin(); yield return null;
            }
            panelGroup.alpha = 1; panel.anchoredPosition = Vector2.zero;
            for (int i = 0; i < 3; i++)
            {
                var slot = (RectTransform)stars[i].transform.parent;
                for (float e = 0; e < .18f; e += Time.unscaledDeltaTime) { slot.localScale = Vector3.one * Mathf.Lerp(0, 1.25f, e / .18f); Spin(); yield return null; }
                slot.localScale = Vector3.one;
                if (i < Rating()) GundamGame.AudioManager.Play("ui/confirm");
            }
            if (creditsText)
            {
                for (float e = 0; e < .8f; e += Time.unscaledDeltaTime)
                {
                    float k = Mathf.SmoothStep(0, 1, e / .8f);
                    creditsText.text = "+" + Mathf.RoundToInt(data.credits * k).ToString("N0") + " CREDITS";
                    coresText.text = "+" + Mathf.RoundToInt(data.cores * k) + " F-CORE";
                    Spin(); yield return null;
                }
                creditsText.text = "+" + data.credits.ToString("N0") + " CREDITS";
                coresText.text = "+" + data.cores + " F-CORE";
            }
            for (float e = 0; e < .25f; e += Time.unscaledDeltaTime) { buttonGroup.alpha = e / .25f; Spin(); yield return null; }
            buttonGroup.alpha = 1; buttonGroup.interactable = true;
            if (buttons.Length > 0 && EventSystem.current) EventSystem.current.SetSelectedGameObject(buttons[0].gameObject);
            if (data.autoExitSeconds > 0f && onLobbyAction != null)
            {
                float remain = data.autoExitSeconds;
                while (remain > 0f && !locked)
                {
                    if (autoExitNote)
                        autoExitNote.text = $"TỰ ĐỘNG THOÁT RA SẢNH SAU {Mathf.Max(1, Mathf.CeilToInt(remain))}s...";
                    remain -= Time.unscaledDeltaTime;
                    Spin();
                    yield return null;
                }
                if (!locked)
                {
                    locked = true;
                    foreach (var b in buttons) if (b) b.interactable = false;
                    onLobbyAction.Invoke();
                    yield break;
                }
            }
            while (true) { Spin(); yield return null; }
        }

        void Spin()
        {
            float now = Time.unscaledTime;
            if (burst) burst.localRotation = Quaternion.Euler(0, 0, now * 12f);
            if (burstInner) burstInner.localRotation = Quaternion.Euler(0, 0, -now * 30f);
            if (titleGlow)
            {
                var label = titleGlow.GetComponent<TMP_Text>();
                var c = label.color; c.a = .14f + Mathf.PingPong(now * .4f, .14f); label.color = c;
            }
        }

        // --- helpers ---------------------------------------------------------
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
        static void Gradient(RectTransform rect, Color from, Color to)
        {
            var shape = rect.gameObject.AddComponent<LobbyShape>();
            shape.color = from; shape.border = Color.clear; shape.cut = 0; shape.thickness = 0; shape.raycastTarget = false;
            shape.gradient = shape.gradientVertical = true; shape.gradientEnd = to;
        }
        static void Gradient(RectTransform rect, Color from, Color to, bool vertical)
        {
            Gradient(rect, from, to);
            rect.GetComponent<LobbyShape>().gradientVertical = vertical;
        }
        TMP_Text Text(string name, string value, Transform parent, float x0, float y0, float x1, float y1, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft, bool bold = false)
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
