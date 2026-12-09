using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GundamLobby
{
    [RequireComponent(typeof(Button))]
    public class BattleMapPin : MonoBehaviour
    {
        public BattleController owner;
        public int index;
        public TMP_Text label;
        public LobbyHover hover;
        public Transform floatingBeacon;
        public Transform orbitalRing;

        bool floatingBaseCaptured;
        Vector3 floatingBasePos;
        bool chromeBuilt;
        bool isSelected;
        bool isSelectable = true;
        Button cachedButton;
        LobbyShape accentBar;
        LobbyShape stemLine;
        LobbyShape plateShape;

        void Awake()
        {
            cachedButton = GetComponent<Button>();
            cachedButton.onClick.AddListener(() => owner.SelectLocation(index));
        }

        void EnsureChrome()
        {
            if (chromeBuilt) return;
            chromeBuilt = true;
            plateShape = GetComponent<LobbyShape>();
            var rt = (RectTransform)transform;
            if (rt) rt.sizeDelta = new Vector2(index == 5 ? 276f : 268f, 40f);

            Color accent = BiomeAccent();
            var barGo = new GameObject("Biome Accent", typeof(RectTransform), typeof(CanvasRenderer), typeof(LobbyShape));
            barGo.transform.SetParent(transform, false);
            var barRt = (RectTransform)barGo.transform;
            barRt.anchorMin = new Vector2(0f, 0.16f);
            barRt.anchorMax = new Vector2(0f, 0.84f);
            barRt.pivot = new Vector2(0f, 0.5f);
            barRt.anchoredPosition = new Vector2(7f, 0f);
            barRt.sizeDelta = new Vector2(4f, 0f);
            accentBar = barGo.GetComponent<LobbyShape>();
            accentBar.geometry = LobbyShape.Geometry.Box;
            accentBar.color = accent;
            accentBar.border = Color.clear;
            accentBar.thickness = 0f;
            accentBar.raycastTarget = false;

            var stemGo = new GameObject("Pin Stem", typeof(RectTransform), typeof(CanvasRenderer), typeof(LobbyShape));
            stemGo.transform.SetParent(transform, false);
            var stemRt = (RectTransform)stemGo.transform;
            stemRt.anchorMin = stemRt.anchorMax = new Vector2(0.5f, 0f);
            stemRt.pivot = new Vector2(0.5f, 1f);
            stemRt.anchoredPosition = new Vector2(0f, -1f);
            stemRt.sizeDelta = new Vector2(2f, 16f);
            stemLine = stemGo.GetComponent<LobbyShape>();
            stemLine.geometry = LobbyShape.Geometry.Box;
            stemLine.color = new Color(accent.r, accent.g, accent.b, 0.72f);
            stemLine.border = Color.clear;
            stemLine.thickness = 0f;
            stemLine.raycastTarget = false;

            if (label)
            {
                label.enableAutoSizing = true;
                label.fontSizeMin = 12f;
                label.fontSizeMax = 15.8f;
                label.fontStyle = FontStyles.Bold;
                label.alignment = TextAlignmentOptions.MidlineLeft;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                var lrt = label.rectTransform;
                lrt.anchorMin = Vector2.zero;
                lrt.anchorMax = Vector2.one;
                lrt.offsetMin = new Vector2(18f, 0f);
                lrt.offsetMax = new Vector2(-10f, 0f);
            }
        }

        Color BiomeAccent()
        {
            if (index >= 0 && index < BattleHologramEnhancer.BiomeColors.Length)
                return BattleHologramEnhancer.BiomeColors[index];
            return new Color(0.16f, 0.88f, 1f, 1f);
        }

        public void SetSelected(bool selected) => SetMapSelectable(isSelectable, selected);

        public void SetMapSelectable(bool selectable, bool selected)
        {
            EnsureChrome();
            isSelectable = selectable;
            isSelected = selectable && selected;
            if (!cachedButton) cachedButton = GetComponent<Button>();
            if (cachedButton) cachedButton.interactable = selectable;

            Color accent = BiomeAccent();
            bool isOrbital = index == 5 || (owner && owner.catalog && owner.catalog.locationPoints != null && index >= 0 && index < owner.catalog.locationPoints.Length && owner.catalog.locationPoints[index].y > 2.2f);

            if (!selectable)
            {
                Color lockedBg = new Color(.018f, .052f, .078f, .64f);
                if (hover)
                {
                    hover.normal = lockedBg;
                    hover.hover = lockedBg;
                    if (hover.surface) hover.surface.color = lockedBg;
                }
                if (plateShape)
                {
                    plateShape.border = new Color(accent.r * .45f, accent.g * .45f, accent.b * .45f, 0.28f);
                    plateShape.thickness = 1.0f;
                    plateShape.cut = 10f;
                    plateShape.SetVerticesDirty();
                }
                if (accentBar) accentBar.color = new Color(accent.r * .55f, accent.g * .55f, accent.b * .55f, 0.45f);
                if (stemLine) stemLine.color = new Color(accent.r * .45f, accent.g * .45f, accent.b * .45f, 0.28f);
                if (label) label.color = new Color(.56f, .68f, .76f, 0.72f);
                transform.localScale = Vector3.one * 0.94f;
                return;
            }

            if (isOrbital)
                hover.normal = isSelected ? new Color(.05f, .34f, .52f, .98f) : new Color(.025f, .14f, .24f, .94f);
            else
                hover.normal = isSelected ? new Color(.03f, .27f, .38f, .97f) : new Color(.02f, .09f, .14f, .92f);
            hover.hover = new Color(Mathf.Min(1f, hover.normal.r + .06f), Mathf.Min(1f, hover.normal.g + .14f), Mathf.Min(1f, hover.normal.b + .18f), .99f);
            if (hover.surface) hover.surface.color = hover.normal;
            if (plateShape)
            {
                plateShape.border = isSelected ? Color.Lerp(accent, Color.white, 0.25f) : new Color(accent.r, accent.g, accent.b, 0.65f);
                plateShape.thickness = isSelected ? 2.0f : 1.25f;
                plateShape.cut = 10f;
                plateShape.SetVerticesDirty();
            }
            if (accentBar) accentBar.color = isSelected ? new Color(1f, 0.85f, 0.30f, 1f) : accent;
            if (stemLine) stemLine.color = isSelected ? new Color(1f, 0.85f, 0.30f, 0.95f) : new Color(accent.r, accent.g, accent.b, 0.65f);
            if (label) label.color = isSelected ? Color.white : (isOrbital ? new Color(.84f, .97f, 1f) : new Color(.78f, .92f, .98f));
            transform.localScale = isSelected ? Vector3.one * 1.07f : Vector3.one;
            if (isSelected) transform.SetAsLastSibling();
        }
        void LateUpdate()
        {
            if(!owner||!owner.IsOpen||!owner.catalog||owner.catalog.locationPoints==null||index<0||index>=owner.catalog.locationPoints.Length)return;
            Vector3 localPt = owner.catalog.locationPoints[index];
            bool isOrbital = localPt.y > 2.2f;
            float bob = isOrbital ? Mathf.Sin(Time.unscaledTime * 2.1f) * 0.10f : 0f;

            if (floatingBeacon)
            {
                if (!floatingBaseCaptured) { floatingBasePos = floatingBeacon.localPosition; floatingBaseCaptured = true; }
                floatingBeacon.localPosition = floatingBasePos + Vector3.up * bob;
            }
            if (orbitalRing)
                orbitalRing.Rotate(0f, 28f * Time.unscaledDeltaTime, 0f, Space.Self);

            Vector3 world=owner.mapPivot.TransformPoint(localPt + Vector3.up * ((isOrbital ? 0.38f : 0.88f) + bob));
            var screen=owner.previewCamera.WorldToScreenPoint(world);
            var rt=(RectTransform)transform;
            var parentRt = (RectTransform)transform.parent;
            if(screen.z>0&&RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRt,screen,null,out var local))
            {
                float halfW = rt.sizeDelta.x * 0.5f + 10f;
                float halfH = rt.sizeDelta.y * 0.5f + 18f;
                Rect pr = parentRt.rect;
                float cx = Mathf.Clamp(local.x, pr.xMin + halfW, pr.xMax - halfW);
                float cy = Mathf.Clamp(local.y, pr.yMin + halfH, pr.yMax - halfH - 28f);
                rt.localPosition = new Vector3(cx, cy, 0f);
            }
        }
    }
}
