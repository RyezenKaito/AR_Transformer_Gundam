using GundamLobby;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GundamGame.Administration
{
    // Small floating admin button, like a phone's assistive-touch bubble:
    // semi-transparent while idle, drag it anywhere, it snaps to the nearest side edge
    // and remembers its spot. Hovering shows "ROOT"; a click (not a drag) opens the panel.
    public sealed class AdminBubble : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        const float Size = 64f, EdgeMargin = 14f, IdleAlpha = .55f;
        const string PrefX = "Gundam.Admin.BubbleSide", PrefY = "Gundam.Admin.BubbleY";

        RectTransform rect, area;
        CanvasGroup group;
        RectTransform tip;
        TMP_Text tipLabel;
        bool hover, dragging, needsPlace = true;
        float snapTargetX = float.NaN;
        static Sprite circle;

        public static Button Create(Transform canvas, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject("Admin Bubble", typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button));
            go.transform.SetParent(canvas, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(.5f, .5f); rt.sizeDelta = new Vector2(Size, Size);

            var ring = go.GetComponent<Image>(); ring.sprite = Circle(); ring.color = new Color(.05f, .09f, .13f, .92f);
            AddCircle(go.transform, "Ring", Size, new Color(.22f, .78f, .97f, .9f), hollow: true);
            AddCircle(go.transform, "Core", Size * .5f, new Color(1f, 1f, 1f, .85f), hollow: false);
            AddCircle(go.transform, "Halo", Size * .72f, new Color(.22f, .78f, .97f, .35f), hollow: true);

            var button = go.GetComponent<Button>(); button.transition = Selectable.Transition.None;
            button.onClick.AddListener(onClick);

            var bubble = go.AddComponent<AdminBubble>();
            bubble.BuildTip();
            return button;
        }

        static void AddCircle(Transform parent, string name, float size, Color color, bool hollow)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f); rt.sizeDelta = new Vector2(size, size);
            var img = go.GetComponent<Image>(); img.sprite = hollow ? Ring() : Circle(); img.color = color; img.raycastTarget = false;
        }

        void BuildTip()
        {
            var go = new GameObject("Root Tip", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            tip = (RectTransform)go.transform; tip.sizeDelta = new Vector2(86, 34);
            var bg = go.GetComponent<Image>(); bg.color = new Color(.03f, .07f, .1f, .92f); bg.raycastTarget = false;
            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelGo.transform.SetParent(tip, false);
            var lr = (RectTransform)labelGo.transform; lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one; lr.offsetMin = lr.offsetMax = Vector2.zero;
            tipLabel = labelGo.GetComponent<TextMeshProUGUI>();
            tipLabel.text = "ROOT"; tipLabel.fontSize = 20; tipLabel.fontStyle = FontStyles.Bold; tipLabel.characterSpacing = 6;
            tipLabel.alignment = TextAlignmentOptions.Center; tipLabel.color = new Color(.4f, .88f, 1f); tipLabel.raycastTarget = false;
            var font = LocFontResolver.Resolve(); if (font) tipLabel.font = font;
            CodeLocalizedText.Mark(tipLabel);
            tip.gameObject.SetActive(false);
        }

        void Awake()
        {
            rect = (RectTransform)transform; area = (RectTransform)rect.parent; group = GetComponent<CanvasGroup>();
        }

        void OnEnable()
        {
            if (!rect) Awake();
            needsPlace = true;
            hover = dragging = false; snapTargetX = float.NaN;
            if (tip) tip.gameObject.SetActive(false);
        }

        void Update()
        {
            float target = hover || dragging ? 1f : IdleAlpha;
            group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime * 4f);
            var r = area.rect;
            if (needsPlace)
            {
                if (r.width < 2f) { group.alpha = 0; return; } // canvas not laid out yet
                // Default: left edge, low on the screen (free on Laboratory and Battle).
                bool right = PlayerPrefs.GetInt(PrefX, 0) == 1;
                float y = PlayerPrefs.GetFloat(PrefY, .87f);
                rect.anchoredPosition = new Vector2(right ? r.width - Size * .5f - EdgeMargin : Size * .5f + EdgeMargin, -Mathf.Clamp01(y) * r.height);
                needsPlace = false;
            }
            // Keep it inside the canvas when the window is resized.
            var p = rect.anchoredPosition;
            if (!dragging && float.IsNaN(snapTargetX))
            {
                bool onRight = p.x > r.width * .5f;
                p.x = onRight ? r.width - Size * .5f - EdgeMargin : Size * .5f + EdgeMargin;
            }
            p.y = Mathf.Clamp(p.y, -r.height + Size * .5f + EdgeMargin, -Size * .5f - EdgeMargin);
            if (!float.IsNaN(snapTargetX))
            {
                p.x = Mathf.Lerp(p.x, snapTargetX, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
                if (Mathf.Abs(p.x - snapTargetX) < .5f) { p.x = snapTargetX; snapTargetX = float.NaN; }
            }
            rect.anchoredPosition = p;
            if (tip && tip.gameObject.activeSelf)
            {
                bool onRight = p.x > r.width * .5f;
                tip.anchorMin = tip.anchorMax = new Vector2(onRight ? 0 : 1, .5f);
                tip.pivot = new Vector2(onRight ? 1 : 0, .5f);
                tip.anchoredPosition = new Vector2(onRight ? -10 : 10, 0);
            }
        }

        public void OnPointerEnter(PointerEventData e) { hover = true; if (tip) tip.gameObject.SetActive(true); }
        public void OnPointerExit(PointerEventData e) { hover = false; if (tip && !dragging) tip.gameObject.SetActive(false); }

        public void OnBeginDrag(PointerEventData e) { dragging = true; snapTargetX = float.NaN; }
        public void OnDrag(PointerEventData e)
        {
            var canvas = GetComponentInParent<Canvas>();
            float scale = canvas ? canvas.scaleFactor : 1f;
            rect.anchoredPosition += e.delta / Mathf.Max(.01f, scale);
        }
        public void OnEndDrag(PointerEventData e)
        {
            dragging = false;
            var r = area.rect; var p = rect.anchoredPosition;
            bool right = p.x > r.width * .5f;
            snapTargetX = right ? r.width - Size * .5f - EdgeMargin : Size * .5f + EdgeMargin;
            PlayerPrefs.SetInt(PrefX, right ? 1 : 0);
            PlayerPrefs.SetFloat(PrefY, Mathf.Clamp01(-p.y / Mathf.Max(1, r.height)));
            if (!hover && tip) tip.gameObject.SetActive(false);
        }

        static Sprite Circle() => circle ? circle : circle = MakeSprite(false);
        static Sprite ring;
        static Sprite Ring() => ring ? ring : ring = MakeSprite(true);

        static Sprite MakeSprite(bool hollow)
        {
            const int n = 128; var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = hollow ? "Admin Bubble Ring" : "Admin Bubble Circle" };
            var px = new Color32[n * n]; float c = (n - 1) * .5f, outer = n * .5f - 1f, inner = outer - 5f;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                float a = Mathf.Clamp01(outer - d + .5f);
                if (hollow) a *= Mathf.Clamp01(d - inner + .5f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100f);
        }
    }
}
