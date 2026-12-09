using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GundamGame.BossDomain
{
    public enum AuditionDir { Up = 0, Down = 1, Left = 2, Right = 3 }

    /// <summary>
    /// AAA Cyber-Gundam Audition HUD surpassing classic Audition Online reference visuals:
    /// - Floating translucent glass Arrow Capsule with Beat Metronome Pill positioned right above (iconic layout)
    /// - 3D Glossy Crystal Arrow Orbs (Sapphire -> Pure White Flash -> Amber-Gold, Ruby for Chance Reverse)
    /// - Tactile Directional Spring Recoil + Elastic Punch + Rotational Wobble on every keypress
    /// - Real Crystalline Glass Shatter FX on BOTH Correct hits (prism shell burst + star sparkles)
    ///   AND Wrong hits / Misses (glass crack overlay + jagged crimson shatter + capsule multi-axis rattle + shield shatter)
    /// - Grand SPACE Beat-4 simultaneous full-row shatter explosion + 7-ghost Beat Orb Comet Trail
    ///   + 16-band 124 BPM Neon Equalizer + LEVEL / FINISH MOVE!! & C NGƯỢC badges!
    /// </summary>
    public sealed class AuditionMinigameHud : MonoBehaviour
    {
        const int MaxArrows = 7;
        const int TrailCount = 7;
        const int EqBars = 16;
        const float BeatTrackWidth = 460f;
        const float SweetSpotCenter = 0.80f;

        static readonly Color SapphireOrb = new Color(0.14f, 0.64f, 1.00f, 1f);
        static readonly Color SapphireActive = new Color(0.24f, 0.84f, 1.00f, 1f);
        static readonly Color AmberCompleted = new Color(1.00f, 0.68f, 0.14f, 1f);
        static readonly Color RubyChance = new Color(0.98f, 0.16f, 0.28f, 1f);
        static readonly Color RubyActive = new Color(1.00f, 0.30f, 0.42f, 1f);
        static readonly Color EmeraldShield = new Color(0.24f, 0.96f, 0.74f, 1f);
        static readonly Color CrimsonDanger = new Color(1.00f, 0.18f, 0.26f, 1f);
        static readonly Color GoldPerfect = new Color(1.00f, 0.88f, 0.24f, 1f);

        Canvas canvas;
        AuditionProceduralSprites sprites;
        AuditionVfxEngine vfx;

        TMP_Text timerText, mistakeText, comboText, hintText, judgementText, judgementSubText, countdownText, outcomeTitle, outcomeSub;
        TMP_Text levelBadgeText, chanceBadgeText;
        RectTransform deckGroupRt, capsuleRt, capsuleRimRt, arrowRowRoot, beatBarGroupRt, beatBallRt, sweetSpotRt, outcomePanel, activeHaloRt, judgementRoot, chanceBadgeRt;
        Image capsuleBgImg, capsuleRimImg, sweetSpotImg, beatBallImg, screenFlashImg, edgeVignetteImg, activeHaloImg, chanceBadgeBg, judgementGlowImg;

        readonly Image[] mistakeShields = new Image[3];
        readonly Image[] mistakeShieldCracks = new Image[3];
        readonly RectTransform[] mistakeShieldRts = new RectTransform[3];
        readonly float[] shieldShakeTimers = new float[3];

        readonly RectTransform[] trailRts = new RectTransform[TrailCount];
        readonly Image[] trailImgs = new Image[TrailCount];
        readonly float[] trailProgress = new float[TrailCount];

        readonly RectTransform[] eqRts = new RectTransform[EqBars];
        readonly Image[] eqImgs = new Image[EqBars];
        readonly float[] eqHeights = new float[EqBars];

        sealed class ArrowSlot
        {
            public RectTransform root;
            public RectTransform orbVisual;
            public Image halo, orbImg, ringImg, arrowImg, flashImg, crackImg;
            public Vector2 basePos;
            public Vector2 recoilPos, recoilVel;
            public float scaleVel, scaleOffset;
            public float rotWobbleTimer, rotWobbleAmp;
            public float whiteFlashTimer;
            public float crackTimer;
            public float shatterFadeTimer; // > 0 hides orb briefly after SPACE grand shatter!
            public bool isDone, isCurrent, isChance;
            public AuditionDir dir;
        }

        readonly ArrowSlot[] slots = new ArrowSlot[MaxArrows];
        int activeCount;
        bool readyForSpaceState;
        bool isFinishMoveState;
        int currentComboState;

        float deckShakeTimer, deckShakeIntensity;
        float judgementTimer, judgementDuration;
        bool judgementIsNegative;
        float flashTimer, flashDuration;
        Color flashColor;
        float vignetteTimer, vignetteDuration;
        Color vignetteColor;
        float capsuleChargePulse;
        float lastBeatPulse;
        float countdownPopTimer;
        Vector2 deckBasePos;
        Vector2 judgementBasePos;

        public void Initialize(TMP_FontAsset font = null)
        {
            if (canvas) return;
            font = GundamLobby.AuthSession.FindVietnameseFont(font) ?? Resources.FindObjectsOfTypeAll<TMP_FontAsset>().FirstOrDefault();

            sprites = new AuditionProceduralSprites();

            var go = new GameObject("Audition Minigame HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 210;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            // 1. Edge Vignette (damage crimson / fever gold - never blocks center!)
            var vigRt = Stretch("EdgeVignette", go.transform);
            edgeVignetteImg = vigRt.gameObject.AddComponent<Image>();
            edgeVignetteImg.sprite = sprites.EdgeVignette;
            edgeVignetteImg.color = Color.clear;
            edgeVignetteImg.raycastTarget = false;

            // 2. Subtle full-screen impact flash
            var flRt = Stretch("ScreenFlash", go.transform);
            screenFlashImg = flRt.gameObject.AddComponent<Image>();
            screenFlashImg.color = Color.clear;
            screenFlashImg.raycastTarget = false;

            // 3. TOP HEADER BAR (Sleek translucent frosted capsule: Mistakes + Hex Shields | 15.0s Timer | Combo)
            var topBar = SpriteBox("TopAuditionBar", go.transform, 400f, 18f, 1120f, 92f, sprites.Capsule, new Color(0.02f, 0.05f, 0.11f, 0.84f), true);
            Box("TopBarGlowLine", topBar, 46f, 2f, 1028f, 3f, new Color(0.24f, 0.92f, 1f, 0.90f));

            Text("DomainTag", "LÃNH ĐỊA VŨ ĐIỆU NHÀ KHO  ·  100 BPM", topBar, font, 34f, 10f, 380f, 22f, 15f, new Color(0.38f, 0.92f, 1f), TextAlignmentOptions.MidlineLeft);
            mistakeText = Text("MistakeLabel", "LÁ CHẮN: 3 / 3", topBar, font, 34f, 38f, 180f, 36f, 22f, Color.white, TextAlignmentOptions.MidlineLeft);

            for (int i = 0; i < 3; i++)
            {
                var shRt = SpriteBox("Shield_" + i, topBar, 224f + i * 44f, 38f, 36f, 36f, sprites.ShieldHex, EmeraldShield, false);
                mistakeShieldRts[i] = shRt;
                mistakeShields[i] = shRt.GetComponent<Image>();

                var crRt = Stretch("Crack", shRt);
                var crImg = crRt.gameObject.AddComponent<Image>();
                crImg.sprite = sprites.CrackOverlay;
                crImg.color = Color.clear;
                crImg.raycastTarget = false;
                mistakeShieldCracks[i] = crImg;
            }

            timerText = Text("Timer", "30.0s", topBar, font, 440f, 8f, 240f, 76f, 56f, new Color(1f, 0.95f, 0.72f), TextAlignmentOptions.Center);
            comboText = Text("Combo", "COMBO  0\nĐẠT  0", topBar, font, 740f, 12f, 346f, 68f, 22f, new Color(0.45f, 0.96f, 1f), TextAlignmentOptions.MidlineRight);

            // 4. CENTER COUNTDOWN & JUDGEMENT POPUP (with radiant halo behind!)
            countdownText = Text("Countdown", "", go.transform, font, 620f, 310f, 680f, 150f, 112f, new Color(0.32f, 0.96f, 1f), TextAlignmentOptions.Center);

            judgementRoot = new GameObject("JudgementGroup", typeof(RectTransform)).GetComponent<RectTransform>();
            judgementRoot.SetParent(go.transform, false);
            judgementRoot.anchorMin = judgementRoot.anchorMax = judgementRoot.pivot = new Vector2(0.5f, 0.5f);
            judgementBasePos = new Vector2(0f, 20f);
            judgementRoot.anchoredPosition = judgementBasePos;
            judgementRoot.sizeDelta = new Vector2(900f, 140f);

            var jGlowRt = new GameObject("JudgeGlow", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            jGlowRt.SetParent(judgementRoot, false);
            jGlowRt.anchorMin = jGlowRt.anchorMax = jGlowRt.pivot = new Vector2(0.5f, 0.5f);
            jGlowRt.sizeDelta = new Vector2(640f, 140f);
            judgementGlowImg = jGlowRt.GetComponent<Image>();
            judgementGlowImg.sprite = sprites.StreakFlare;
            judgementGlowImg.color = Color.clear;
            judgementGlowImg.raycastTarget = false;

            judgementText = TextAnchored("JudgementText", "", judgementRoot, font, new Vector2(0f, 12f), new Vector2(880f, 92f), 74f, Color.white);
            judgementSubText = TextAnchored("JudgementSub", "", judgementRoot, font, new Vector2(0f, -44f), new Vector2(680f, 34f), 22f, new Color(0.92f, 0.96f, 1f));

            // 5. BOTTOM FLOATING AUDITION PLAY DECK (Authentic Audition silhouette elevated to Cyber-Gundam HD!)
            deckGroupRt = new GameObject("AuditionDeckGroup", typeof(RectTransform)).GetComponent<RectTransform>();
            deckGroupRt.SetParent(go.transform, false);
            deckGroupRt.anchorMin = deckGroupRt.anchorMax = deckGroupRt.pivot = new Vector2(0.5f, 0f);
            deckBasePos = new Vector2(0f, 165f);
            deckGroupRt.anchoredPosition = deckBasePos;
            deckGroupRt.sizeDelta = new Vector2(1040f, 240f);

            // 5A. Subtle 16-band Neon Equalizer rising cleanly behind the capsule top edge
            float eqSpan = 820f;
            float eqStart = -eqSpan * 0.5f;
            for (int i = 0; i < EqBars; i++)
            {
                var rt = new GameObject("Eq_" + i, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
                rt.SetParent(deckGroupRt, false);
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(eqStart + (i + 0.5f) * (eqSpan / EqBars), 22f);
                rt.sizeDelta = new Vector2(22f, 12f);
                var img = rt.GetComponent<Image>();
                img.color = new Color(0.20f, 0.86f, 1f, 0.24f);
                img.raycastTarget = false;
                eqRts[i] = rt;
                eqImgs[i] = img;
            }

            // 5B. LEVEL / FINISH MOVE!! BADGE (Top-Left right above the Arrow Capsule — exact iconic Audition placement!)
            levelBadgeText = TextAnchored("LevelBadge", "CẤP ĐỘ 1", deckGroupRt, font, new Vector2(-320f, 82f), new Vector2(360f, 44f), 30f, new Color(1f, 0.84f, 0.28f), TextAlignmentOptions.MidlineLeft);

            // 5C. BEAT METRONOME BAR (Sleek translucent capsule right ABOVE the right half of Arrow Capsule!)
            beatBarGroupRt = new GameObject("BeatBarCapsule", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            beatBarGroupRt.SetParent(deckGroupRt, false);
            beatBarGroupRt.anchorMin = beatBarGroupRt.anchorMax = beatBarGroupRt.pivot = new Vector2(0.5f, 0.5f);
            beatBarGroupRt.anchoredPosition = new Vector2(210f, 82f);
            beatBarGroupRt.sizeDelta = new Vector2(BeatTrackWidth + 24f, 36f);
            var beatShellImg = beatBarGroupRt.GetComponent<Image>();
            beatShellImg.sprite = sprites.Capsule;
            beatShellImg.type = Image.Type.Sliced;
            beatShellImg.color = new Color(0.03f, 0.07f, 0.14f, 0.88f);
            beatShellImg.raycastTarget = false;

            var beatTrackRt = new GameObject("BeatTrackInner", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            beatTrackRt.SetParent(beatBarGroupRt, false);
            beatTrackRt.anchorMin = beatTrackRt.anchorMax = beatTrackRt.pivot = new Vector2(0.5f, 0.5f);
            beatTrackRt.sizeDelta = new Vector2(BeatTrackWidth, 24f);
            var btImg = beatTrackRt.GetComponent<Image>();
            btImg.sprite = sprites.Capsule;
            btImg.type = Image.Type.Sliced;
            btImg.color = new Color(0.07f, 0.14f, 0.24f, 0.94f);
            btImg.raycastTarget = false;

            // Beat 1, 2, 3 subtle tick dividers
            for (int b = 1; b <= 3; b++)
            {
                var tick = new GameObject("Tick_" + b, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
                tick.SetParent(beatTrackRt, false);
                tick.anchorMin = tick.anchorMax = new Vector2(0f, 0.5f);
                tick.pivot = new Vector2(0.5f, 0.5f);
                tick.anchoredPosition = new Vector2(BeatTrackWidth * (b * 0.25f), 0f);
                tick.sizeDelta = new Vector2(2f, 16f);
                var ti = tick.GetComponent<Image>();
                ti.color = new Color(0.45f, 0.78f, 0.96f, 0.42f);
                ti.raycastTarget = false;
            }

            // Glowing Beat-4 Sweet Spot Pill centered at 80%
            sweetSpotRt = new GameObject("SweetSpotZone", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            sweetSpotRt.SetParent(beatTrackRt, false);
            sweetSpotRt.anchorMin = sweetSpotRt.anchorMax = new Vector2(0f, 0.5f);
            sweetSpotRt.pivot = new Vector2(0.5f, 0.5f);
            sweetSpotRt.anchoredPosition = new Vector2(BeatTrackWidth * SweetSpotCenter, 0f);
            sweetSpotRt.sizeDelta = new Vector2(BeatTrackWidth * 0.16f, 28f);
            sweetSpotImg = sweetSpotRt.GetComponent<Image>();
            sweetSpotImg.sprite = sprites.Capsule;
            sweetSpotImg.type = Image.Type.Sliced;
            sweetSpotImg.color = new Color(0.28f, 0.96f, 1f, 0.72f);
            sweetSpotImg.raycastTarget = false;

            // Sweet Spot crisp center marker line
            var sLine = new GameObject("SweetCenter", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            sLine.SetParent(sweetSpotRt, false);
            sLine.anchorMin = sLine.anchorMax = sLine.pivot = new Vector2(0.5f, 0.5f);
            sLine.sizeDelta = new Vector2(4f, 30f);
            var sli = sLine.GetComponent<Image>();
            sli.color = new Color(1f, 0.96f, 0.64f, 0.98f);
            sli.raycastTarget = false;

            // 7-ghost Glowing Comet Trail behind the Beat Orb
            for (int t = 0; t < TrailCount; t++)
            {
                var trRt = new GameObject("OrbTrail_" + t, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
                trRt.SetParent(beatTrackRt, false);
                trRt.anchorMin = trRt.anchorMax = new Vector2(0f, 0.5f);
                trRt.pivot = new Vector2(0.5f, 0.5f);
                float sz = Mathf.Lerp(32f, 12f, t / (float)(TrailCount - 1));
                trRt.sizeDelta = new Vector2(sz, sz);
                var trImg = trRt.GetComponent<Image>();
                trImg.sprite = sprites.SoftGlow;
                trImg.color = new Color(1f, 0.42f, 0.55f, 0f);
                trImg.raycastTarget = false;
                trailRts[t] = trRt;
                trailImgs[t] = trImg;
            }

            // Iconic Audition Glowing Red-Core / White-Rim Beat Orb
            beatBallRt = new GameObject("BeatOrb", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            beatBallRt.SetParent(beatTrackRt, false);
            beatBallRt.anchorMin = beatBallRt.anchorMax = new Vector2(0f, 0.5f);
            beatBallRt.pivot = new Vector2(0.5f, 0.5f);
            beatBallRt.sizeDelta = new Vector2(42f, 42f);
            beatBallImg = beatBallRt.GetComponent<Image>();
            beatBallImg.sprite = sprites.BeatOrb;
            beatBallImg.raycastTarget = false;

            // "SPACE" badge sitting cleanly right above the Sweet Spot
            TextAnchored("SpaceHint", "SPACE", beatTrackRt, font, new Vector2(BeatTrackWidth * (SweetSpotCenter - 0.5f), 28f), new Vector2(110f, 24f), 16f, GoldPerfect);

            // 5D. MAIN FLOATING TRANSLUCENT ARROW CAPSULE (sleek metallic glass rim!)
            capsuleRimRt = new GameObject("ArrowCapsuleRim", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            capsuleRimRt.SetParent(deckGroupRt, false);
            capsuleRimRt.anchorMin = capsuleRimRt.anchorMax = capsuleRimRt.pivot = new Vector2(0.5f, 0.5f);
            capsuleRimRt.anchoredPosition = new Vector2(0f, -2f);
            capsuleRimRt.sizeDelta = new Vector2(960f, 122f);
            capsuleRimImg = capsuleRimRt.GetComponent<Image>();
            capsuleRimImg.sprite = sprites.Capsule;
            capsuleRimImg.type = Image.Type.Sliced;
            capsuleRimImg.color = new Color(0.28f, 0.86f, 1f, 0.72f);
            capsuleRimImg.raycastTarget = false;

            capsuleRt = new GameObject("ArrowCapsuleBody", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            capsuleRt.SetParent(capsuleRimRt, false);
            capsuleRt.anchorMin = Vector2.zero;
            capsuleRt.anchorMax = Vector2.one;
            capsuleRt.offsetMin = new Vector2(4f, 4f);
            capsuleRt.offsetMax = new Vector2(-4f, -4f);
            capsuleBgImg = capsuleRt.GetComponent<Image>();
            capsuleBgImg.sprite = sprites.Capsule;
            capsuleBgImg.type = Image.Type.Sliced;
            capsuleBgImg.color = new Color(0.03f, 0.06f, 0.11f, 0.80f);
            capsuleBgImg.raycastTarget = false;

            // Active Cursor Pulsing Target Ring (moves dynamically to current arrow!)
            activeHaloRt = new GameObject("ActiveTargetHalo", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            activeHaloRt.SetParent(capsuleRt, false);
            activeHaloRt.anchorMin = activeHaloRt.anchorMax = activeHaloRt.pivot = new Vector2(0.5f, 0.5f);
            activeHaloRt.sizeDelta = new Vector2(126f, 126f);
            activeHaloImg = activeHaloRt.GetComponent<Image>();
            activeHaloImg.sprite = sprites.OrbOutlineRing;
            activeHaloImg.color = new Color(1f, 0.90f, 0.34f, 0.92f);
            activeHaloImg.raycastTarget = false;
            activeHaloRt.gameObject.SetActive(false);

            // Arrow Sequence Row inside Capsule
            arrowRowRoot = new GameObject("ArrowRow", typeof(RectTransform)).GetComponent<RectTransform>();
            arrowRowRoot.SetParent(capsuleRt, false);
            arrowRowRoot.anchorMin = arrowRowRoot.anchorMax = arrowRowRoot.pivot = new Vector2(0.5f, 0.5f);
            arrowRowRoot.sizeDelta = new Vector2(920f, 114f);

            for (int i = 0; i < MaxArrows; i++)
            {
                var rootRt = new GameObject("ArrowSlot_" + i, typeof(RectTransform)).GetComponent<RectTransform>();
                rootRt.SetParent(arrowRowRoot, false);
                rootRt.anchorMin = rootRt.anchorMax = rootRt.pivot = new Vector2(0.5f, 0.5f);
                rootRt.sizeDelta = new Vector2(94f, 94f);

                // Inner visual container so spring recoil & rotational wobble animate cleanly around basePos
                var visRt = new GameObject("OrbVisual", typeof(RectTransform)).GetComponent<RectTransform>();
                visRt.SetParent(rootRt, false);
                visRt.anchorMin = visRt.anchorMax = visRt.pivot = new Vector2(0.5f, 0.5f);
                visRt.sizeDelta = new Vector2(94f, 94f);

                // Soft under-orb bloom halo
                var haloImg = AddChildSprite("GlowHalo", visRt, sprites.SoftGlow, 134f, new Color(0.20f, 0.82f, 1f, 0.32f));
                // 3D Glossy Crystal Orb body
                var orbImg = AddChildSprite("OrbBody", visRt, sprites.GlossyOrb, 92f, SapphireOrb);
                // Crisp specular rim ring
                var ringImg = AddChildSprite("OrbRim", visRt, sprites.OrbOutlineRing, 96f, new Color(0.82f, 0.96f, 1f, 0.70f));
                // Thick vector Arrow Glyph (rotated 0/180/90/-90 deg per direction!)
                var arrowImg = AddChildSprite("ArrowGlyph", visRt, sprites.ArrowGlyph, 64f, Color.white);
                // Pure white hit-flash disc (authentic Audition 10.65s white flash!)
                var flashImg = AddChildSprite("WhiteFlash", visRt, sprites.GlossyOrb, 96f, Color.clear);
                // Jagged Glass Crack overlay (shown when mistyped!)
                var crackImg = AddChildSprite("CrackOverlay", visRt, sprites.CrackOverlay, 94f, Color.clear);

                slots[i] = new ArrowSlot
                {
                    root = rootRt,
                    orbVisual = visRt,
                    halo = haloImg,
                    orbImg = orbImg,
                    ringImg = ringImg,
                    arrowImg = arrowImg,
                    flashImg = flashImg,
                    crackImg = crackImg,
                };
                rootRt.gameObject.SetActive(false);
            }

            // 5E. Bottom Control Hint + Iconic "C NGƯỢC" (Chance Reverse) Pill Badge
            hintText = TextAnchored("ControlHint", "NHẬP PHÍM MŨI TÊN  [MŨI TÊN hoặc W A S D]   RỒI NHẤN  [SPACE]  ĐÚNG NHỊP SÁNG!", deckGroupRt, font, new Vector2(-55f, -86f), new Vector2(820f, 28f), 17f, new Color(0.80f, 0.92f, 1f));

            chanceBadgeRt = new GameObject("ChanceBadge", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            chanceBadgeRt.SetParent(deckGroupRt, false);
            chanceBadgeRt.anchorMin = chanceBadgeRt.anchorMax = chanceBadgeRt.pivot = new Vector2(0.5f, 0.5f);
            chanceBadgeRt.anchoredPosition = new Vector2(416f, -86f);
            chanceBadgeRt.sizeDelta = new Vector2(146f, 34f);
            chanceBadgeBg = chanceBadgeRt.GetComponent<Image>();
            chanceBadgeBg.sprite = sprites.Capsule;
            chanceBadgeBg.type = Image.Type.Sliced;
            chanceBadgeBg.color = new Color(0.14f, 0.78f, 0.36f, 0.94f);
            chanceBadgeBg.raycastTarget = false;
            chanceBadgeText = TextAnchored("ChanceText", "C  NGƯỢC", chanceBadgeRt, font, Vector2.zero, new Vector2(138f, 30f), 16f, Color.white);
            chanceBadgeRt.gameObject.SetActive(false);

            // 6. FULL-SCREEN POOLED SHATTER & STARBURST VFX LAYER (renders ABOVE everything except Outcome!)
            var vfxRt = Stretch("AuditionVfxLayer", go.transform);
            vfx = vfxRt.gameObject.AddComponent<AuditionVfxEngine>();
            vfx.Initialize(vfxRt, sprites);

            // 7. OUTCOME OVERLAY BANNER (Win / Lose dramatic slam)
            outcomePanel = SpriteBox("OutcomeBanner", go.transform, 290f, 340f, 1340f, 250f, sprites.Capsule, new Color(0.02f, 0.04f, 0.09f, 0.94f), true);
            Box("OutcomeTop", outcomePanel, 60f, 4f, 1220f, 4f, new Color(0.28f, 0.96f, 1f, 0.98f));
            outcomeTitle = Text("OutcomeTitle", "", outcomePanel, font, 30f, 32f, 1280f, 96f, 56f, Color.white, TextAlignmentOptions.Center);
            outcomeSub = Text("OutcomeSub", "", outcomePanel, font, 30f, 140f, 1280f, 80f, 26f, new Color(0.86f, 0.95f, 1f), TextAlignmentOptions.Center);
            outcomePanel.gameObject.SetActive(false);

            canvas.enabled = false;
        }

        public void SetVisible(bool visible)
        {
            if (canvas) canvas.enabled = visible;
            if (!visible && vfx) vfx.ClearAll();
        }

        public void SetCountdown(string text)
        {
            if (!countdownText) return;
            countdownText.text = text;
            countdownPopTimer = string.IsNullOrEmpty(text) ? 0f : 0.32f;
            if ((text == "SYNC!" || text == "ĐỒNG BỘ!") && vfx)
            {
                vfx.BurstCorrectKey(new Vector2(0f, 100f), false, 0);
                TriggerFlash(new Color(0.30f, 0.96f, 1f, 0.24f), 0.22f);
            }
        }

        public void SetPhraseMeta(int barNumber, bool isFinishMove, bool hasChance)
        {
            isFinishMoveState = isFinishMove;
            if (levelBadgeText)
            {
                levelBadgeText.text = isFinishMove ? "ĐÒN KẾT LIỄU !!" : $"CẤP ĐỘ  {Mathf.Max(1, barNumber)}";
                levelBadgeText.color = isFinishMove ? new Color(1f, 0.36f, 0.16f) : new Color(1f, 0.88f, 0.36f);
            }
            if (chanceBadgeRt)
            {
                chanceBadgeRt.gameObject.SetActive(hasChance);
                if (chanceBadgeBg)
                    chanceBadgeBg.color = hasChance ? new Color(0.92f, 0.16f, 0.30f, 0.95f) : new Color(0.14f, 0.78f, 0.36f, 0.92f);
            }
        }

        public void UpdateStats(float remainingSec, int mistakes, int maxAllowed, int combo, int cleared)
        {
            currentComboState = combo;
            if (timerText)
            {
                timerText.text = $"{Mathf.Max(0f, remainingSec):0.0}s";
                timerText.color = remainingSec <= 4f
                    ? Color.Lerp(CrimsonDanger, Color.white, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 18f))
                    : new Color(1f, 0.95f, 0.74f);
            }
            int shieldsLeft = Mathf.Max(0, maxAllowed - mistakes);
            if (mistakeText)
            {
                mistakeText.text = $"LÁ CHẮN: {shieldsLeft} / {maxAllowed}";
                mistakeText.color = mistakes >= maxAllowed ? CrimsonDanger : Color.white;
            }
            for (int i = 0; i < mistakeShields.Length; i++)
            {
                if (!mistakeShields[i]) continue;
                bool broken = i >= shieldsLeft;
                mistakeShields[i].color = broken ? new Color(0.92f, 0.18f, 0.26f, 0.24f) : EmeraldShield;
                if (mistakeShieldCracks[i])
                    mistakeShieldCracks[i].color = broken ? new Color(1f, 0.42f, 0.46f, 0.85f) : Color.clear;
            }
            if (comboText)
            {
                string fever = combo >= 3 ? "  * RỰC CHÁY" : "";
                comboText.text = $"COMBO  {combo}{fever}\nĐẠT  {cleared}";
                comboText.color = combo >= 3 ? GoldPerfect : new Color(0.45f, 0.96f, 1f);
            }
        }

        public void SetSequence(AuditionDir[] dirs, bool[] isChance, int completedCount, bool readyForSpace)
        {
            int count = dirs != null ? Mathf.Min(dirs.Length, MaxArrows) : 0;
            activeCount = count;
            readyForSpaceState = readyForSpace;

            // Dynamically resize the floating capsule cleanly to fit 4, 5, or 6 orbs!
            float spacing = 114f;
            float capsuleW = Mathf.Clamp(count * spacing + 110f, 580f, 960f);
            if (capsuleRimRt) capsuleRimRt.sizeDelta = new Vector2(capsuleW, 122f);

            float startX = -((count - 1) * spacing) * 0.5f;
            bool anyChance = false;

            for (int i = 0; i < MaxArrows; i++)
            {
                bool active = i < count;
                slots[i].root.gameObject.SetActive(active);
                if (!active) continue;

                var slot = slots[i];
                slot.basePos = new Vector2(startX + i * spacing, 0f);
                slot.root.anchoredPosition = slot.basePos;
                slot.dir = dirs[i];
                slot.isDone = i < completedCount;
                slot.isCurrent = i == completedCount && !readyForSpace;
                slot.isChance = isChance != null && i < isChance.Length && isChance[i];
                if (slot.isChance) anyChance = true;

                // Rotate razor-sharp geometric arrow sprite cleanly
                slot.arrowImg.rectTransform.localRotation = Quaternion.Euler(0f, 0f, AngleFor(dirs[i]));
                ApplySlotVisualColors(slot);
            }

            if (activeHaloRt)
            {
                bool showCursor = count > 0 && completedCount < count;
                activeHaloRt.gameObject.SetActive(showCursor);
                if (showCursor)
                    activeHaloRt.anchoredPosition = slots[completedCount].basePos;
            }

            if (hintText)
            {
                hintText.text = readyForSpace
                    ? "CHUỖI SẴN SÀNG!  NHẤN  [SPACE]  NGAY TRONG VÙNG NHỊP SÁNG!"
                    : (anyChance
                        ? "BI ĐỎ = ĐẢO NGƯỢC HƯỚNG!  (LÊN<->XUỐNG, TRÁI<->PHẢI)  RỒI NHẤN [SPACE]!"
                        : "NHẬP PHÍM MŨI TÊN  [MŨI TÊN hoặc W A S D]   RỒI NHẤN  [SPACE]  ĐÚNG NHỊP SÁNG!");
                hintText.color = readyForSpace ? GoldPerfect : (anyChance ? new Color(1f, 0.52f, 0.56f) : new Color(0.80f, 0.92f, 1f));
            }
        }

        /// <summary>Resets all slot shatter/crack states cleanly when spawning a fresh bar!</summary>
        public void PrepareFreshBarVisuals()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                var s = slots[i];
                if (s == null) continue;
                s.recoilPos = Vector2.zero;
                s.recoilVel = Vector2.zero;
                s.scaleOffset = -0.28f; // Smooth snappy pop-in entrance!
                s.scaleVel = 5.4f;
                s.rotWobbleTimer = 0f;
                s.whiteFlashTimer = 0f;
                s.crackTimer = 0f;
                s.shatterFadeTimer = 0f;
                if (s.orbVisual)
                {
                    s.orbVisual.gameObject.SetActive(true);
                    s.orbVisual.anchoredPosition = Vector2.zero;
                    s.orbVisual.localRotation = Quaternion.identity;
                }
                if (s.crackImg) s.crackImg.color = Color.clear;
                if (s.flashImg) s.flashImg.color = Color.clear;
            }
        }

        /// <summary>Tactile correct-arrow impact: directional spring kick + pure white Audition flash + crystal shell shatter!</summary>
        public void OnArrowCorrect(int idx, AuditionDir pressedDir, bool isChance, int combo)
        {
            if (idx < 0 || idx >= slots.Length || slots[idx] == null) return;
            var s = slots[idx];

            // 1. Directional key recoil nudge in exact pressed direction + elastic punch scale!
            Vector2 dirVec = DirVector(pressedDir);
            s.recoilPos = dirVec * 15f;
            s.recoilVel = dirVec * 135f;
            s.scaleOffset = 0.42f;
            s.scaleVel = 2.4f;
            s.rotWobbleTimer = 0.16f;
            s.rotWobbleAmp = (pressedDir == AuditionDir.Left ? 10f : (pressedDir == AuditionDir.Right ? -10f : 6f));
            s.whiteFlashTimer = 0.12f; // Iconic bright white flash at exact moment of press!
            s.crackTimer = 0f;

            // 2. Crystalline shell SHATTER burst right at this orb's exact screen coordinates!
            if (vfx)
            {
                Vector2 vfxPos = vfx.ToLayerPos(s.root);
                vfx.BurstCorrectKey(vfxPos, isChance, idx);
            }

            // Subtle positive capsule upward micro-kick
            capsuleChargePulse = 1f;
        }

        /// <summary>Violent wrong-key feedback: glass crack + crimson shard shatter + full-row ripple rattle + shield shatter!</summary>
        public void OnArrowWrong(int idx, int newMistakeCount, int maxAllowed)
        {
            // 1. Violent shake & crack & crimson glass shatter on the mistyped orb + shockwave ripple across neighboring keys!
            for (int i = 0; i < activeCount && i < slots.Length; i++)
            {
                var s = slots[i];
                if (s == null) continue;
                bool isTarget = (i == idx);
                if (isTarget)
                {
                    s.crackTimer = 0.44f;
                    s.rotWobbleTimer = 0.36f;
                    s.rotWobbleAmp = 24f;
                    s.scaleOffset = -0.24f;
                    s.scaleVel = 7.2f;
                    s.recoilPos = new Vector2(UnityEngine.Random.Range(-18f, 18f), -13f);
                    s.recoilVel = new Vector2(UnityEngine.Random.Range(-170f, 170f), -130f);
                    if (vfx) vfx.BurstWrongKey(vfx.ToLayerPos(s.root));
                }
                else
                {
                    float dist = Mathf.Max(1f, Mathf.Abs(i - idx));
                    float falloff = 1f / (0.65f + dist * 0.55f);
                    s.rotWobbleTimer = 0.28f * falloff;
                    s.rotWobbleAmp = 14f * falloff;
                    s.recoilVel += new Vector2(Mathf.Sign(i - idx) * 140f * falloff, -55f * falloff);
                    s.scaleOffset = -0.10f * falloff;
                }
            }

            // 2. Multi-axis shake on the entire Audition Deck + Crimson Edge Vignette!
            ShakeDeck(0.34f, 24f);
            TriggerFlash(new Color(1f, 0.14f, 0.22f, 0.22f), 0.22f);
            TriggerVignette(new Color(1f, 0.10f, 0.18f, 0.72f), 0.48f);

            // 3. Visually SHATTER the lost Mistake Shield on the top bar!
            ShatterShieldForMistake(newMistakeCount, maxAllowed);
        }

        /// <summary>Grand SPACE Beat-4 explosion: ALL orbs simultaneously shatter into shards & star fireworks!</summary>
        public void OnSpaceSuccess(int tier, string label, string subLabel, Color color)
        {
            if (vfx && activeCount > 0)
            {
                var pts = new Vector2[activeCount];
                for (int i = 0; i < activeCount; i++)
                {
                    pts[i] = vfx.ToLayerPos(slots[i].root);
                    // Orbs flash white then dissolve as they shatter into crystals!
                    slots[i].whiteFlashTimer = 0.14f;
                    slots[i].shatterFadeTimer = 0.10f;
                    slots[i].scaleOffset = 0.50f;
                }
                Color accent = tier >= 3 ? new Color(0.28f, 0.96f, 1f) : new Color(1f, 0.88f, 0.30f);
                vfx.BurstSpaceFinish(pts, color, accent, tier);
            }

            if (activeHaloRt) activeHaloRt.gameObject.SetActive(false);

            // Dramatic positive flash + golden edge aura for PERFECT!
            if (tier >= 3)
            {
                TriggerFlash(new Color(1f, 0.92f, 0.38f, 0.26f), 0.28f);
                TriggerVignette(new Color(1f, 0.84f, 0.22f, 0.55f), 0.48f);
                ShakeDeck(0.18f, 9f); // punchy bass impact thump!
            }
            else if (tier == 2)
            {
                TriggerFlash(new Color(0.26f, 0.95f, 1f, 0.16f), 0.22f);
                TriggerVignette(new Color(0.22f, 0.92f, 1f, 0.36f), 0.36f);
            }

            ShowJudgement(label, color, subLabel, isNegative: false);
        }

        /// <summary>SPACE timing miss / late miss: shatters remaining orbs in crimson shards + cracks shield!</summary>
        public void OnSpaceMiss(string label, string subLabel, int newMistakeCount, int maxAllowed)
        {
            if (vfx && activeCount > 0)
            {
                int burstCount = Mathf.Min(activeCount, 3);
                for (int i = 0; i < burstCount; i++)
                {
                    int idx = activeCount - 1 - i;
                    if (idx >= 0 && slots[idx] != null)
                    {
                        slots[idx].crackTimer = 0.45f;
                        slots[idx].rotWobbleTimer = 0.32f;
                        slots[idx].rotWobbleAmp = 20f;
                        vfx.BurstWrongKey(vfx.ToLayerPos(slots[idx].root));
                    }
                }
            }

            ShakeDeck(0.36f, 26f);
            TriggerFlash(new Color(1f, 0.12f, 0.20f, 0.28f), 0.26f);
            TriggerVignette(new Color(1f, 0.08f, 0.16f, 0.82f), 0.55f);
            ShatterShieldForMistake(newMistakeCount, maxAllowed);
            ShowJudgement(label, CrimsonDanger, subLabel, isNegative: true);
        }

        // Legacy compatibility shims
        public void PopArrow(int idx) => OnArrowCorrect(idx, idx >= 0 && idx < slots.Length ? slots[idx].dir : AuditionDir.Up, false, currentComboState);
        public void ShakeRow() => ShakeDeck(0.28f, 20f);

        void ShatterShieldForMistake(int newMistakeCount, int maxAllowed)
        {
            int lostIdx = maxAllowed - newMistakeCount;
            if (lostIdx >= 0 && lostIdx < mistakeShieldRts.Length && mistakeShieldRts[lostIdx])
            {
                shieldShakeTimers[lostIdx] = 0.35f;
                if (vfx) vfx.BurstShieldBreak(vfx.ToLayerPos(mistakeShieldRts[lostIdx]));
            }
        }

        void ShakeDeck(float duration, float intensity)
        {
            deckShakeTimer = Mathf.Max(deckShakeTimer, duration);
            deckShakeIntensity = Mathf.Max(deckShakeIntensity, intensity);
        }

        public void UpdateBeatBar(float barProgress01, float beatPulse01, bool readyForSpace)
        {
            lastBeatPulse = beatPulse01;
            float p = Mathf.Clamp01(barProgress01);

            if (beatBallRt)
                beatBallRt.anchoredPosition = new Vector2(p * BeatTrackWidth, 0f);

            // Smooth 7-ghost comet trail following Beat Orb cleanly (resets cleanly on bar wrap!)
            for (int i = TrailCount - 1; i >= 1; i--)
                trailProgress[i] = (p < trailProgress[i] - 0.35f) ? p : Mathf.Lerp(trailProgress[i], trailProgress[i - 1], Mathf.Clamp01(Time.unscaledDeltaTime * 34f));
            trailProgress[0] = p;

            bool inZone = Mathf.Abs(p - SweetSpotCenter) <= 0.08f;
            Color trailCol = inZone ? GoldPerfect : (readyForSpace ? new Color(0.32f, 0.96f, 1f) : new Color(1f, 0.38f, 0.52f));
            for (int i = 0; i < TrailCount; i++)
            {
                if (!trailRts[i]) continue;
                trailRts[i].anchoredPosition = new Vector2(trailProgress[i] * BeatTrackWidth, 0f);
                float a = (1f - i / (float)TrailCount) * (inZone ? 0.55f : 0.36f);
                trailImgs[i].color = new Color(trailCol.r, trailCol.g, trailCol.b, a);
            }

            if (sweetSpotImg)
            {
                float glow = 0.45f + beatPulse01 * 0.42f + (readyForSpace ? 0.18f : 0f);
                sweetSpotImg.color = readyForSpace
                    ? new Color(1f, 0.88f, 0.24f, Mathf.Clamp01(glow))
                    : new Color(0.24f, 0.94f, 1f, Mathf.Clamp01(glow));
                float sy = 1f + beatPulse01 * (readyForSpace ? 0.22f : 0.10f);
                sweetSpotRt.localScale = new Vector3(1f, sy, 1f);
            }

            if (beatBallImg)
            {
                float s = (inZone ? 1.32f : 1.0f) + beatPulse01 * 0.12f;
                beatBallRt.localScale = new Vector3(s, s, 1f);
            }

            // Animate Capsule neon rim color + 16-bar Equalizer synced to 124 BPM!
            if (capsuleRimImg)
            {
                Color rimCol;
                if (deckShakeTimer > 0f && deckShakeIntensity > 14f)
                    rimCol = Color.Lerp(CrimsonDanger, Color.white, 0.35f);
                else if (isFinishMoveState)
                    rimCol = Color.Lerp(new Color(1f, 0.35f, 0.16f), GoldPerfect, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 14f));
                else if (readyForSpace)
                    rimCol = Color.Lerp(GoldPerfect, Color.white, beatPulse01 * 0.65f);
                else if (currentComboState >= 3)
                    rimCol = Color.Lerp(new Color(0.24f, 0.94f, 1f), GoldPerfect, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f));
                else
                    rimCol = new Color(0.24f, 0.86f, 1f, 0.68f + beatPulse01 * 0.28f + capsuleChargePulse * 0.25f);
                rimCol.a = Mathf.Clamp01(0.75f + beatPulse01 * 0.25f);
                capsuleRimImg.color = rimCol;
            }

            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < EqBars; i++)
            {
                if (!eqRts[i]) continue;
                float centerWeight = 1f - Mathf.Abs((i - (EqBars - 1) * 0.5f) / (EqBars * 0.5f));
                float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (7f + i * 0.7f) + i * 0.9f);
                float targetH = 10f + (beatPulse01 * 42f + capsuleChargePulse * 24f) * (0.45f + 0.55f * centerWeight) * (0.55f + 0.45f * wave);
                eqHeights[i] = Mathf.Lerp(eqHeights[i], targetH, Mathf.Clamp01(dt * 18f));
                eqRts[i].sizeDelta = new Vector2(22f, eqHeights[i]);
                Color eqCol = readyForSpace ? GoldPerfect : (isFinishMoveState ? new Color(1f, 0.42f, 0.20f) : new Color(0.22f, 0.88f, 1f));
                eqCol.a = 0.18f + beatPulse01 * 0.22f;
                eqImgs[i].color = eqCol;
            }
        }

        public void ShowJudgement(string text, Color color, string subText = "", bool isNegative = false)
        {
            if (!judgementText) return;
            judgementText.text = text;
            judgementText.color = color;
            if (judgementSubText)
            {
                judgementSubText.text = subText;
                judgementSubText.color = Color.Lerp(color, Color.white, 0.55f);
            }
            if (judgementGlowImg)
                judgementGlowImg.color = new Color(color.r, color.g, color.b, 0.65f);
            judgementDuration = 0.72f;
            judgementTimer = judgementDuration;
            judgementIsNegative = isNegative;
        }

        /// <summary>Optional outcome titles (campaign finisher uses different rewards than the Map 6 domain).</summary>
        public string WinTitle, LoseTitle;

        public void ShowOutcome(bool playerWon, string detail)
        {
            if (!outcomePanel) return;
            outcomePanel.gameObject.SetActive(true);
            outcomeTitle.text = playerWon ? (WinTitle ?? "THẮNG VŨ ĐIỆU!  //  BOSS -50% HP") : (LoseTitle ?? "THẤT BẠI VŨ ĐIỆU!  //  NGƯỜI CHƠI -50% HP");
            outcomeTitle.color = playerWon ? EmeraldShield : CrimsonDanger;
            outcomeSub.text = detail;
            TriggerFlash(playerWon ? new Color(0.24f, 1f, 0.80f, 0.38f) : new Color(1f, 0.14f, 0.20f, 0.42f), 0.35f);
            TriggerVignette(playerWon ? new Color(0.22f, 1f, 0.78f, 0.68f) : new Color(1f, 0.10f, 0.18f, 0.85f), 0.90f);
            if (vfx) vfx.BurstOutcome(new Vector2(0f, 40f), playerWon);
        }

        public void HideOutcome()
        {
            if (outcomePanel) outcomePanel.gameObject.SetActive(false);
        }

        void TriggerFlash(Color c, float dur = 0.24f)
        {
            flashColor = c;
            flashDuration = Mathf.Max(0.05f, dur);
            flashTimer = flashDuration;
        }

        void TriggerVignette(Color c, float dur = 0.45f)
        {
            vignetteColor = c;
            vignetteDuration = Mathf.Max(0.08f, dur);
            vignetteTimer = vignetteDuration;
        }

        void ApplySlotVisualColors(ArrowSlot slot)
        {
            if (slot.isDone)
            {
                // Completed orb turns radiant AMBER-GOLD just like Audition Online!
                slot.orbImg.color = AmberCompleted;
                slot.ringImg.color = new Color(1f, 0.94f, 0.56f, 0.95f);
                slot.arrowImg.color = Color.white;
                slot.halo.color = new Color(1f, 0.78f, 0.20f, 0.42f);
            }
            else if (slot.isChance)
            {
                // Chance Reverse orb = blazing CRIMSON RUBY!
                slot.orbImg.color = slot.isCurrent ? RubyActive : RubyChance;
                slot.ringImg.color = slot.isCurrent ? new Color(1f, 0.76f, 0.78f, 1f) : new Color(1f, 0.38f, 0.46f, 0.85f);
                slot.arrowImg.color = Color.white;
                slot.halo.color = new Color(1f, 0.18f, 0.30f, slot.isCurrent ? 0.68f : 0.34f);
            }
            else
            {
                // Unpressed normal orb = electric SAPPHIRE CYAN!
                slot.orbImg.color = slot.isCurrent ? SapphireActive : SapphireOrb;
                slot.ringImg.color = slot.isCurrent ? GoldPerfect : new Color(0.68f, 0.94f, 1f, 0.78f);
                slot.arrowImg.color = Color.white;
                slot.halo.color = slot.isCurrent ? new Color(0.32f, 0.94f, 1f, 0.62f) : new Color(0.14f, 0.64f, 1f, 0.24f);
            }
        }

        void Update()
        {
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            float t = Time.unscaledTime;

            capsuleChargePulse = Mathf.MoveTowards(capsuleChargePulse, 0f, dt * 4.5f);

            // 1. Entire Audition Deck damped multi-axis shake (violent rattle on wrong key / punchy thump on PERFECT)
            if (deckGroupRt)
            {
                if (deckShakeTimer > 0f)
                {
                    deckShakeTimer = Mathf.Max(0f, deckShakeTimer - dt);
                    float decay = deckShakeTimer / 0.34f;
                    float amp = Mathf.Clamp01(decay) * deckShakeIntensity;
                    float ox = Mathf.Sin(t * 78f) * amp;
                    float oy = Mathf.Cos(t * 62f) * amp * 0.48f;
                    deckGroupRt.anchoredPosition = deckBasePos + new Vector2(ox, oy);
                    deckGroupRt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 68f) * amp * 0.10f);
                }
                else
                {
                    deckGroupRt.anchoredPosition = deckBasePos + new Vector2(0f, capsuleChargePulse * 4f);
                    deckGroupRt.localRotation = Quaternion.identity;
                    deckShakeIntensity = 0f;
                }
            }

            // 2. Active Target Halo spinning & breathing on the next orb to press
            if (activeHaloRt && activeHaloRt.gameObject.activeSelf)
            {
                float pulse = 1.04f + lastBeatPulse * 0.16f + 0.04f * Mathf.Sin(t * 12f);
                activeHaloRt.localScale = new Vector3(pulse, pulse, 1f);
                activeHaloRt.Rotate(0f, 0f, -75f * dt);
            }

            // 3. Per-Key Spring Physics (Directional Recoil + Elastic Scale Punch + Rotational Wobble + White Flash + Crack + Shatter Vanish!)
            for (int i = 0; i < slots.Length; i++)
            {
                var s = slots[i];
                if (s == null || !s.root.gameObject.activeSelf) continue;

                // Critically/underdamped spring returning directional recoil back to (0, 0)
                const float kPos = 320f;
                const float dPos = 22f;
                s.recoilVel += (-kPos * s.recoilPos - dPos * s.recoilVel) * dt;
                s.recoilPos += s.recoilVel * dt;
                if (s.recoilPos.sqrMagnitude < 0.01f && s.recoilVel.sqrMagnitude < 0.1f)
                {
                    s.recoilPos = Vector2.zero;
                    s.recoilVel = Vector2.zero;
                }

                // Elastic scale punch spring (1.42x -> 0.92x -> 1.04x -> 1.0x!)
                const float kScale = 360f;
                const float dScale = 19f;
                s.scaleVel += (-kScale * s.scaleOffset - dScale * s.scaleVel) * dt;
                s.scaleOffset += s.scaleVel * dt;

                // Subtle idle rhythm breathing on current orb or ready-for-space glow
                float idlePulse = s.isCurrent ? (0.06f + lastBeatPulse * 0.08f) : (readyForSpaceState ? lastBeatPulse * 0.07f : 0f);
                float finalScale = Mathf.Clamp(1f + s.scaleOffset + idlePulse, 0.35f, 1.75f);

                // Rotational rattle wobble (gentle tilt on hit, violent ±22° shudder on wrong key!)
                float zRot = 0f;
                if (s.rotWobbleTimer > 0f)
                {
                    s.rotWobbleTimer = Mathf.Max(0f, s.rotWobbleTimer - dt);
                    float u = s.rotWobbleTimer / 0.34f;
                    zRot = Mathf.Sin(t * 72f + i * 1.7f) * s.rotWobbleAmp * Mathf.Clamp01(u * 1.6f);
                }

                // Shatter hide after SPACE burst (orb explodes cleanly into shards!)
                if (s.shatterFadeTimer > 0f)
                {
                    s.shatterFadeTimer -= dt;
                    if (s.shatterFadeTimer <= 0f)
                        s.orbVisual.gameObject.SetActive(false);
                }

                s.orbVisual.anchoredPosition = s.recoilPos;
                s.orbVisual.localScale = new Vector3(finalScale, finalScale, 1f);
                s.orbVisual.localRotation = Quaternion.Euler(0f, 0f, zRot);

                // Pure white hit-flash fade
                if (s.whiteFlashTimer > 0f)
                {
                    s.whiteFlashTimer = Mathf.Max(0f, s.whiteFlashTimer - dt);
                    float a = Mathf.Clamp01(s.whiteFlashTimer / 0.12f);
                    s.flashImg.color = new Color(1f, 1f, 1f, a * 0.96f);
                }
                else if (s.flashImg.color.a > 0f)
                {
                    s.flashImg.color = Color.clear;
                }

                // Glass fracture crack overlay fade on wrong key
                if (s.crackTimer > 0f)
                {
                    s.crackTimer = Mathf.Max(0f, s.crackTimer - dt);
                    float u = Mathf.Clamp01(s.crackTimer / 0.44f);
                    s.crackImg.color = new Color(1f, 0.90f, 0.92f, u * 0.96f);
                    Color restOrb = s.isDone ? AmberCompleted : (s.isChance ? (s.isCurrent ? RubyActive : RubyChance) : (s.isCurrent ? SapphireActive : SapphireOrb));
                    s.orbImg.color = Color.Lerp(restOrb, CrimsonDanger, u);
                    if (s.crackTimer <= 0f) ApplySlotVisualColors(s);
                }
            }

            // 4. Lost Mistake Shield shudder
            for (int i = 0; i < mistakeShieldRts.Length; i++)
            {
                if (shieldShakeTimers[i] <= 0f || !mistakeShieldRts[i]) continue;
                shieldShakeTimers[i] = Mathf.Max(0f, shieldShakeTimers[i] - dt);
                float amp = (shieldShakeTimers[i] / 0.35f) * 14f;
                mistakeShieldRts[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 70f) * amp);
                if (shieldShakeTimers[i] <= 0f) mistakeShieldRts[i].localRotation = Quaternion.identity;
            }

            // 5. Countdown Pop-in
            if (countdownPopTimer > 0f && countdownText)
            {
                countdownPopTimer = Mathf.Max(0f, countdownPopTimer - dt);
                float u = countdownPopTimer / 0.32f;
                float s = 1f + u * u * 0.55f;
                countdownText.transform.localScale = new Vector3(s, s, 1f);
            }

            // 6. Judgement Banner Pop & Shake / Rise Animation
            if (judgementTimer > 0f && judgementRoot)
            {
                judgementTimer = Mathf.Max(0f, judgementTimer - dt);
                float u = 1f - (judgementTimer / Mathf.Max(0.01f, judgementDuration));
                // Punch pop scale from 1.75x -> 0.96x -> 1.05x
                float scale = u < 0.14f
                    ? Mathf.Lerp(1.78f, 0.96f, u / 0.14f)
                    : Mathf.Lerp(0.96f, 1.08f, (u - 0.14f) / 0.86f);
                judgementRoot.localScale = new Vector3(scale, scale, 1f);

                if (judgementIsNegative && u < 0.42f)
                {
                    float amp = (1f - u / 0.42f) * 18f;
                    judgementRoot.anchoredPosition = judgementBasePos + new Vector2(Mathf.Sin(t * 75f) * amp, Mathf.Cos(t * 58f) * amp * 0.4f);
                }
                else
                {
                    judgementRoot.anchoredPosition = judgementBasePos + new Vector2(0f, u * 38f);
                }

                float alpha = Mathf.Clamp01((1f - u) * 2.4f);
                var tc = judgementText.color; tc.a = alpha; judgementText.color = tc;
                if (judgementSubText) { var sc = judgementSubText.color; sc.a = alpha; judgementSubText.color = sc; }
                if (judgementGlowImg) { var gc = judgementGlowImg.color; gc.a = alpha * 0.58f; judgementGlowImg.color = gc; }
            }

            // 7. Full-Screen Flash & Edge Vignette Decay
            if (flashTimer > 0f && screenFlashImg)
            {
                flashTimer = Mathf.Max(0f, flashTimer - dt);
                var c = flashColor;
                c.a = flashColor.a * (flashTimer / Mathf.Max(0.01f, flashDuration));
                screenFlashImg.color = c;
            }
            if (vignetteTimer > 0f && edgeVignetteImg)
            {
                vignetteTimer = Mathf.Max(0f, vignetteTimer - dt);
                var c = vignetteColor;
                c.a = vignetteColor.a * (vignetteTimer / Mathf.Max(0.01f, vignetteDuration));
                edgeVignetteImg.color = c;
            }
        }

        void OnDestroy()
        {
            sprites?.Dispose();
            sprites = null;
        }

        static float AngleFor(AuditionDir d) => d switch
        {
            AuditionDir.Up => 0f,
            AuditionDir.Down => 180f,
            AuditionDir.Left => 90f,
            _ => -90f
        };

        static Vector2 DirVector(AuditionDir d) => d switch
        {
            AuditionDir.Up => Vector2.up,
            AuditionDir.Down => Vector2.down,
            AuditionDir.Left => Vector2.left,
            _ => Vector2.right
        };

        static Image AddChildSprite(string name, Transform parent, Sprite sp, float size, Color color)
        {
            var rt = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            var img = rt.GetComponent<Image>();
            img.sprite = sp;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static RectTransform Stretch(string name, Transform parent)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        static RectTransform Box(string name, Transform parent, float x, float y, float w, float h, Color color)
        {
            var rt = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            var img = rt.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        static RectTransform SpriteBox(string name, Transform parent, float x, float y, float w, float h, Sprite sp, Color color, bool sliced)
        {
            var rt = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            var img = rt.GetComponent<Image>();
            img.sprite = sp;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        static TMP_Text Text(string name, string val, Transform parent, TMP_FontAsset font, float x, float y, float w, float h, float size, Color color, TextAlignmentOptions align)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font) t.font = font;
            t.text = val;
            t.fontSize = size;
            t.fontStyle = FontStyles.Bold;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            return t;
        }

        static TMP_Text TextAnchored(string name, string val, Transform parent, TMP_FontAsset font, Vector2 pos, Vector2 sizeDelta, float fontSize, Color color, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font) t.font = font;
            t.text = val;
            t.fontSize = fontSize;
            t.fontStyle = FontStyles.Bold;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            return t;
        }
    }
}
