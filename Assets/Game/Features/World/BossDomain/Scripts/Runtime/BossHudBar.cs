using System.Linq;
using GundamGame.CombatDemo;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GundamGame.BossDomain
{
    /// <summary>
    /// Dramatic top-of-screen Boss HP & Armor bar showing the 50% Domain Expansion threshold marker.
    /// </summary>
    public sealed class BossHudBar : MonoBehaviour
    {
        DemoFighter boss;
        Canvas rootCanvas;
        Image hpFill, hpLagFill, armorFill, thresholdMarker;
        TMP_Text titleLabel, hpNumbersLabel, phaseBadge;
        float lagRatio = 1f;
        float triggerRatio = 0.50f;
        bool domainTriggered;

        public void Bind(DemoFighter bossFighter, string title, string subtitle, float thresholdRatio, TMP_FontAsset font = null)
        {
            boss = bossFighter;
            triggerRatio = Mathf.Clamp01(thresholdRatio);
            font = GundamLobby.AuthSession.FindVietnameseFont(font) ?? Resources.FindObjectsOfTypeAll<TMP_FontAsset>().FirstOrDefault();
            BuildUi(title, subtitle, font);
        }

        public void SetVisible(bool visible)
        {
            if (rootCanvas) rootCanvas.enabled = visible;
        }

        public void MarkDomainTriggered()
        {
            domainTriggered = true;
            if (phaseBadge)
            {
                phaseBadge.text = "GIAI ĐOẠN 2 · CUỒNG NỘ QUÁ TẢI";
                phaseBadge.color = new Color(1f, 0.30f, 0.36f);
            }
            if (thresholdMarker) thresholdMarker.color = new Color(0.35f, 0.45f, 0.52f, 0.4f);
        }

        void BuildUi(string title, string subtitle, TMP_FontAsset font)
        {
            var go = new GameObject("Final Boss Top HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            rootCanvas = go.GetComponent<Canvas>();
            rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            rootCanvas.sortingOrder = 145;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var panel = MakeRect("BossBarPanel", go.transform, 520f, 44f, 880f, 88f);
            var bg = panel.gameObject.AddComponent<Image>();
            bg.color = new Color(0.03f, 0.05f, 0.09f, 0.88f);
            bg.raycastTarget = false;

            var topBorder = MakeRect("TopAccent", panel, 0f, 0f, 880f, 3f).gameObject.AddComponent<Image>();
            topBorder.color = new Color(0.95f, 0.22f, 0.28f, 0.95f);

            titleLabel = MakeText("Title", $"[TRÙM CUỐI]  {title}", panel, font, 16f, 6f, 540f, 28f, 22f, new Color(1f, 0.92f, 0.86f), TextAlignmentOptions.MidlineLeft);
            phaseBadge = MakeText("Phase", subtitle, panel, font, 540f, 6f, 324f, 28f, 16f, new Color(0.26f, 0.88f, 1f), TextAlignmentOptions.MidlineRight);

            // HP track
            var hpTrack = MakeRect("HpTrack", panel, 16f, 38f, 848f, 22f);
            hpTrack.gameObject.AddComponent<Image>().color = new Color(0.11f, 0.06f, 0.08f, 0.95f);

            var lagRt = MakeStretch("HpLag", hpTrack);
            hpLagFill = lagRt.gameObject.AddComponent<Image>();
            hpLagFill.color = new Color(1f, 0.74f, 0.24f, 0.85f);
            hpLagFill.type = Image.Type.Filled;
            hpLagFill.fillMethod = Image.FillMethod.Horizontal;

            var fillRt = MakeStretch("HpFill", hpTrack);
            hpFill = fillRt.gameObject.AddComponent<Image>();
            hpFill.color = new Color(0.92f, 0.16f, 0.24f, 1f);
            hpFill.type = Image.Type.Filled;
            hpFill.fillMethod = Image.FillMethod.Horizontal;

            // 50% Domain Threshold vertical glow notch
            float markerX = 848f * triggerRatio;
            var notch = MakeRect("Domain50Notch", hpTrack, markerX - 2f, -4f, 4f, 30f);
            thresholdMarker = notch.gameObject.AddComponent<Image>();
            thresholdMarker.color = new Color(0.24f, 0.94f, 1f, 0.95f);
            MakeText("NotchTag", "50% LÃNH ĐỊA", hpTrack, font, markerX - 65f, -18f, 130f, 16f, 11f, new Color(0.32f, 0.94f, 1f), TextAlignmentOptions.Center);

            hpNumbersLabel = MakeText("HpNums", "", hpTrack, font, 10f, 0f, 828f, 22f, 15f, Color.white, TextAlignmentOptions.MidlineRight);

            // Armor track
            var armTrack = MakeRect("ArmorTrack", panel, 16f, 66f, 848f, 10f);
            armTrack.gameObject.AddComponent<Image>().color = new Color(0.07f, 0.12f, 0.18f, 0.95f);
            var armRt = MakeStretch("ArmorFill", armTrack);
            armorFill = armRt.gameObject.AddComponent<Image>();
            armorFill.color = new Color(0.22f, 0.82f, 1f, 0.95f);
            armorFill.type = Image.Type.Filled;
            armorFill.fillMethod = Image.FillMethod.Horizontal;
        }

        void Update()
        {
            if (!boss || !hpFill) return;
            float hpRatio = Mathf.Clamp01(boss.Health / (float)Mathf.Max(1, boss.maxHealth));
            lagRatio = Mathf.MoveTowards(lagRatio, hpRatio, Time.unscaledDeltaTime * 0.45f);
            hpFill.fillAmount = hpRatio;
            hpLagFill.fillAmount = lagRatio;
            if (armorFill)
                armorFill.fillAmount = boss.maxArmor > 0 ? Mathf.Clamp01(boss.Armor / boss.maxArmor) : 0f;
            if (hpNumbersLabel)
                hpNumbersLabel.text = $"{boss.Health:N0} / {boss.maxHealth:N0}  ({hpRatio * 100f:F0}%)";

            if (!domainTriggered && hpRatio <= triggerRatio && boss.IsAlive && phaseBadge)
            {
                float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 8f);
                phaseBadge.text = "[!] LÃNH ĐỊA SẴN SÀNG KHI ĐẾN LƯỢT BOSS!";
                phaseBadge.color = new Color(1f, 0.25f * pulse, 0.28f * pulse);
            }
        }

        static RectTransform MakeRect(string name, Transform parent, float x, float y, float w, float h)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        static RectTransform MakeStretch(string name, Transform parent)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        static TMP_Text MakeText(string name, string text, Transform parent, TMP_FontAsset font, float x, float y, float w, float h, float size, Color color, TextAlignmentOptions align)
        {
            var rt = MakeRect(name, parent, x, y, w, h);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font) t.font = font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = FontStyles.Bold;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            return t;
        }
    }
}
