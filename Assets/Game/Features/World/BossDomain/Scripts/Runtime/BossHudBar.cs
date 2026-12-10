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
        TMP_Text titleLabel, hpNumbersLabel, armorNumbersLabel, phaseBadge, notchTag;
        float lagRatio = 1f;
        float triggerRatio = 0.50f;
        bool domainTriggered;

        public void Bind(DemoFighter bossFighter, string title, string subtitle, float thresholdRatio, TMP_FontAsset font = null, Canvas battleHudCanvas = null)
        {
            boss = bossFighter;
            triggerRatio = Mathf.Clamp01(thresholdRatio);
            lagRatio = boss ? Mathf.Clamp01(boss.Health / (float)Mathf.Max(1, boss.maxHealth)) : 1f;
            font = GundamLobby.AuthSession.FindVietnameseFont(font) ?? Resources.FindObjectsOfTypeAll<TMP_FontAsset>().FirstOrDefault();
            TuckStageIdentity(battleHudCanvas);
            BuildUi(title, subtitle, font);
            ApplyBarRatios(instant: true);
        }

        static void TuckStageIdentity(Canvas battleHudCanvas)
        {
            if (!battleHudCanvas) return;
            foreach (var rt in battleHudCanvas.GetComponentsInChildren<RectTransform>(true))
            {
                if (rt.name != "Stage Identity") continue;
                // Match StoryBattleHud.BossBar: tuck CH-6 stage badge cleanly under BGM / PAUSE top-right
                rt.anchorMin = new Vector2(0.791f, 0.858f);
                rt.anchorMax = new Vector2(0.978f, 0.910f);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                break;
            }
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
                phaseBadge.color = new Color(1f, 0.34f, 0.38f);
            }
            if (thresholdMarker) thresholdMarker.color = new Color(0.42f, 0.52f, 0.60f, 0.42f);
            if (notchTag) notchTag.color = new Color(0.45f, 0.58f, 0.68f, 0.72f);
        }

        void BuildUi(string title, string subtitle, TMP_FontAsset font)
        {
            var go = new GameObject("Final Boss Top HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            rootCanvas = go.GetComponent<Canvas>();
            rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            rootCanvas.sortingOrder = 145;
            UiCanvasScalerHelper.Fit16x9(go.GetComponent<CanvasScaler>());

            // Centered cleanly below top AI HUD [B/F3] pill (y=58..162) and well left of top-right BGM/PAUSE/Stage (x>=1519)
            const float panelW = 860f, panelH = 104f, barW = 828f;
            var panel = MakeRect("BossBarPanel", go.transform, (1920f - panelW) * 0.5f, 58f, panelW, panelH);
            UiCanvasScalerHelper.CenterOn1080(panel);
            var bg = panel.gameObject.AddComponent<Image>();
            bg.color = new Color(0.025f, 0.045f, 0.085f, 0.90f);
            bg.raycastTarget = false;

            var topBorder = MakeRect("TopAccent", panel, 0f, 0f, panelW, 3f).gameObject.AddComponent<Image>();
            topBorder.color = new Color(0.95f, 0.22f, 0.28f, 0.95f);
            topBorder.raycastTarget = false;

            var bottomBorder = MakeRect("BottomAccent", panel, 0f, panelH - 1.5f, panelW, 1.5f).gameObject.AddComponent<Image>();
            bottomBorder.color = new Color(0.20f, 0.52f, 0.68f, 0.45f);
            bottomBorder.raycastTarget = false;

            // Row 1: Boss Title (left) & Phase Badge (right) — strictly separated, auto-sized NoWrap
            titleLabel = MakeText("Title", $"[TRÙM CUỐI]  {title}", panel, font, 16f, 7f, 470f, 28f, 21f, new Color(1f, 0.93f, 0.88f), TextAlignmentOptions.MidlineLeft);
            titleLabel.enableAutoSizing = true; titleLabel.fontSizeMin = 14f; titleLabel.fontSizeMax = 21f; titleLabel.textWrappingMode = TextWrappingModes.NoWrap;

            phaseBadge = MakeText("Phase", subtitle, panel, font, 496f, 7f, 348f, 28f, 15f, new Color(0.28f, 0.90f, 1f), TextAlignmentOptions.MidlineRight);
            phaseBadge.enableAutoSizing = true; phaseBadge.fontSizeMin = 11f; phaseBadge.fontSizeMax = 15f; phaseBadge.textWrappingMode = TextWrappingModes.NoWrap;

            // Row 2: HP track + Anchor-driven Lag & Red Fill (works reliably with sprite==null!)
            var hpTrack = MakeRect("HpTrack", panel, 16f, 40f, barW, 24f);
            var hpTrackImg = hpTrack.gameObject.AddComponent<Image>();
            hpTrackImg.color = new Color(0.11f, 0.05f, 0.07f, 0.96f);
            hpTrackImg.raycastTarget = false;

            var lagRt = MakeStretch("HpLag", hpTrack);
            hpLagFill = lagRt.gameObject.AddComponent<Image>();
            hpLagFill.color = new Color(1f, 0.76f, 0.24f, 0.88f);
            hpLagFill.raycastTarget = false;

            var fillRt = MakeStretch("HpFill", hpTrack);
            hpFill = fillRt.gameObject.AddComponent<Image>();
            hpFill.color = new Color(0.93f, 0.16f, 0.25f, 1f);
            hpFill.raycastTarget = false;

            // Subtle segment ticks (every 10%) so HP loss reads crisply at a glance
            for (int i = 1; i < 10; i++)
            {
                if (Mathf.Abs(i * 0.1f - triggerRatio) < 0.02f) continue;
                var tick = MakeRect("HpTick_" + i, hpTrack, barW * (i * 0.1f) - 0.75f, 0f, 1.5f, 24f).gameObject.AddComponent<Image>();
                tick.color = new Color(0.03f, 0.03f, 0.05f, 0.45f);
                tick.raycastTarget = false;
            }

            // 50% Domain Threshold vertical glow notch on HP bar
            float markerX = barW * triggerRatio;
            var notch = MakeRect("Domain50Notch", hpTrack, markerX - 2f, -2f, 4f, 28f);
            thresholdMarker = notch.gameObject.AddComponent<Image>();
            thresholdMarker.color = new Color(0.24f, 0.94f, 1f, 0.96f);
            thresholdMarker.raycastTarget = false;

            hpNumbersLabel = MakeText("HpNums", "", hpTrack, font, 12f, 0f, barW - 24f, 24f, 15f, Color.white, TextAlignmentOptions.MidlineRight);
            hpNumbersLabel.outlineColor = new Color32(10, 6, 12, 230);
            hpNumbersLabel.outlineWidth = 0.20f;

            // Row 3: Armor track + Anchor-driven Cyan Fill
            var armTrack = MakeRect("ArmorTrack", panel, 16f, 70f, barW, 10f);
            var armTrackImg = armTrack.gameObject.AddComponent<Image>();
            armTrackImg.color = new Color(0.06f, 0.11f, 0.17f, 0.96f);
            armTrackImg.raycastTarget = false;

            var armRt = MakeStretch("ArmorFill", armTrack);
            armorFill = armRt.gameObject.AddComponent<Image>();
            armorFill.color = new Color(0.22f, 0.84f, 1f, 0.96f);
            armorFill.raycastTarget = false;

            // Row 4: Clean footer strip BELOW Armor bar — 50% Domain tag centered under notch (never touches Title!), Armor text on right
            notchTag = MakeText("NotchTag", "▲ 50% LÃNH ĐỊA", panel, font, 16f + markerX - 95f, 83f, 190f, 17f, 11.5f, new Color(0.32f, 0.94f, 1f), TextAlignmentOptions.Center);
            armorNumbersLabel = MakeText("ArmorNums", "", panel, font, 620f, 83f, 224f, 17f, 11.5f, new Color(0.50f, 0.88f, 1f), TextAlignmentOptions.MidlineRight);
        }

        void ApplyBarRatios(bool instant)
        {
            if (!boss || !hpFill) return;
            float hpRatio = Mathf.Clamp01(boss.Health / (float)Mathf.Max(1, boss.maxHealth));
            lagRatio = instant ? hpRatio : Mathf.MoveTowards(lagRatio, hpRatio, Time.unscaledDeltaTime * 0.45f);
            if (lagRatio < hpRatio) lagRatio = hpRatio;

            hpFill.rectTransform.anchorMin = Vector2.zero;
            hpFill.rectTransform.anchorMax = new Vector2(hpRatio, 1f);
            hpFill.rectTransform.offsetMin = hpFill.rectTransform.offsetMax = Vector2.zero;

            if (hpLagFill)
            {
                hpLagFill.rectTransform.anchorMin = Vector2.zero;
                hpLagFill.rectTransform.anchorMax = new Vector2(lagRatio, 1f);
                hpLagFill.rectTransform.offsetMin = hpLagFill.rectTransform.offsetMax = Vector2.zero;
            }

            float armRatio = boss.maxArmor > 0 ? Mathf.Clamp01(boss.Armor / boss.maxArmor) : 0f;
            if (armorFill)
            {
                armorFill.rectTransform.anchorMin = Vector2.zero;
                armorFill.rectTransform.anchorMax = new Vector2(armRatio, 1f);
                armorFill.rectTransform.offsetMin = armorFill.rectTransform.offsetMax = Vector2.zero;
            }

            if (hpNumbersLabel)
                hpNumbersLabel.text = $"{boss.Health:N0} / {boss.maxHealth:N0}  ({hpRatio * 100f:F0}%)";
            if (armorNumbersLabel)
                armorNumbersLabel.text = boss.maxArmor > 0
                    ? (boss.Armor <= 0.5f ? "GIÁP: VỠ GIÁP" : $"GIÁP: {Mathf.CeilToInt(boss.Armor):N0} / {Mathf.CeilToInt(boss.maxArmor):N0}")
                    : "";

            if (!domainTriggered && hpRatio <= triggerRatio && boss.IsAlive && phaseBadge)
            {
                float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 8f);
                phaseBadge.text = "[!] LÃNH ĐỊA SẴN SÀNG KHI ĐẾN LƯỢT BOSS!";
                phaseBadge.color = new Color(1f, 0.25f * pulse, 0.28f * pulse);
            }
        }

        void Update()
        {
            ApplyBarRatios(instant: false);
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
