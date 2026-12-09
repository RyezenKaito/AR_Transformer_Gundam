using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace GundamGame.BossDomain
{
    /// <summary>
    /// Orchestrates the AAA-style URP Blur + Chromatic Aberration + Lens Distortion + Radial Warp
    /// transition into and out of the Factory Audition Domain.
    /// </summary>
    public sealed class BossDomainTransitionFX : MonoBehaviour
    {
        Volume volume;
        VolumeProfile runtimeProfile;
        DepthOfField dof;
        ChromaticAberration chroma;
        LensDistortion lens;
        Bloom bloom;
        ColorAdjustments colorAdj;

        Canvas overlayCanvas;
        Image warpImage;
        Material warpMat;
        CanvasGroup bannerGroup;
        TMP_Text bannerMain, bannerSub;
        float rippleClock;

        static readonly int PropWarp = Shader.PropertyToID("_WarpIntensity");
        static readonly int PropFlash = Shader.PropertyToID("_FlashIntensity");
        static readonly int PropPhase = Shader.PropertyToID("_RipplePhase");

        public void Initialize(TMP_FontAsset font = null)
        {
            if (overlayCanvas) return;
            font = GundamLobby.AuthSession.FindVietnameseFont(font) ?? Resources.FindObjectsOfTypeAll<TMP_FontAsset>().FirstOrDefault();

            // 1. Dynamic High-Priority URP Post-Processing Volume for genuine Gaussian Blur & Distortion
            var volGo = new GameObject("BossDomainTransitionVolume");
            volGo.transform.SetParent(transform, false);
            volume = volGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 120f;
            volume.weight = 0f;

            runtimeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            runtimeProfile.hideFlags = HideFlags.HideAndDontSave;

            dof = runtimeProfile.Add<DepthOfField>(true);
            dof.mode.Override(DepthOfFieldMode.Gaussian);
            dof.gaussianStart.Override(0f);
            dof.gaussianEnd.Override(1.2f);
            dof.gaussianMaxRadius.Override(1.5f);

            chroma = runtimeProfile.Add<ChromaticAberration>(true);
            chroma.intensity.Override(0f);

            lens = runtimeProfile.Add<LensDistortion>(true);
            lens.intensity.Override(0f);
            lens.scale.Override(1f);

            bloom = runtimeProfile.Add<Bloom>(true);
            bloom.threshold.Override(0.75f);
            bloom.intensity.Override(0f);

            colorAdj = runtimeProfile.Add<ColorAdjustments>(true);
            colorAdj.postExposure.Override(0f);
            colorAdj.saturation.Override(0f);

            volume.sharedProfile = runtimeProfile;

            // 2. Fullscreen Shader Overlay + Cinematic Warning Banner
            var cGo = new GameObject("BossDomainTransitionCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            cGo.transform.SetParent(transform, false);
            overlayCanvas = cGo.GetComponent<Canvas>();
            overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            overlayCanvas.sortingOrder = 260;
            var scaler = cGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var warpRt = new GameObject("WarpOverlay", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            warpRt.SetParent(cGo.transform, false);
            warpRt.anchorMin = Vector2.zero;
            warpRt.anchorMax = Vector2.one;
            warpRt.offsetMin = warpRt.offsetMax = Vector2.zero;
            warpImage = warpRt.GetComponent<Image>();
            warpImage.raycastTarget = false;

            var shader = Shader.Find("GundamBoss/DomainWarpOverlay");
            if (shader)
            {
                warpMat = new Material(shader);
                warpMat.SetFloat(PropWarp, 0f);
                warpMat.SetFloat(PropFlash, 0f);
                warpImage.material = warpMat;
                warpImage.color = Color.white;
            }
            else
            {
                warpImage.color = new Color(0.05f, 0.12f, 0.2f, 0f);
            }

            // Warning Banner strip across center
            var bRt = new GameObject("DomainBanner", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            bRt.SetParent(cGo.transform, false);
            bRt.anchorMin = new Vector2(0f, 0.42f);
            bRt.anchorMax = new Vector2(1f, 0.58f);
            bRt.offsetMin = bRt.offsetMax = Vector2.zero;
            bannerGroup = bRt.GetComponent<CanvasGroup>();
            bannerGroup.alpha = 0f;
            bannerGroup.blocksRaycasts = false;

            var stripBg = new GameObject("Strip", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            stripBg.SetParent(bRt, false);
            stripBg.anchorMin = Vector2.zero;
            stripBg.anchorMax = Vector2.one;
            stripBg.offsetMin = stripBg.offsetMax = Vector2.zero;
            stripBg.GetComponent<Image>().color = new Color(0.04f, 0.02f, 0.06f, 0.88f);

            AddStripe(bRt, 0.94f, 1f, new Color(1f, 0.18f, 0.28f, 0.95f));
            AddStripe(bRt, 0f, 0.06f, new Color(0.18f, 0.88f, 1f, 0.95f));

            bannerMain = AddBannerText(bRt, "Main", font, 0.42f, 0.92f, 44f, new Color(1f, 0.94f, 0.90f));
            bannerSub = AddBannerText(bRt, "Sub", font, 0.08f, 0.44f, 23f, new Color(0.28f, 0.92f, 1f));

            overlayCanvas.enabled = false;
        }

        public IEnumerator PlayEnterTransition(Action onMidpointSwap, AudioSource sfxSource = null, AudioClip bassDrop = null)
        {
            Initialize();
            overlayCanvas.enabled = true;
            if (sfxSource && bassDrop) sfxSource.PlayOneShot(bassDrop, 0.95f);

            bannerMain.text = "[!]  MỞ RỘNG LÃNH ĐỊA  //  KHO HÀNG KHU 09";
            bannerSub.text = "KÍCH HOẠT NGHI THỨC VŨ ĐIỆU  ·  SỐNG SÓT 30s (TỐI ĐA 3 LỖI)";

            // Phase 1 (0.55s): Dramatic warning banner + gentle blur ramp
            for (float t = 0f; t < 0.55f; t += Time.unscaledDeltaTime)
            {
                float u = Mathf.Clamp01(t / 0.55f);
                rippleClock += Time.unscaledDeltaTime;
                bannerGroup.alpha = Mathf.SmoothStep(0f, 1f, u * 1.8f);
                ApplyEffects(blurWeight: u * 0.35f, warp: u * 0.28f, flash: 0f, chromaAmt: u * 0.30f, lensAmt: -0.14f * u, bloomAmt: 1.0f * u, exposure: 0f);
                yield return null;
            }

            // Phase 2 (0.60s): Intense Gaussian Blur + Lens Warp + White/Cyan Flash Peak
            for (float t = 0f; t < 0.60f; t += Time.unscaledDeltaTime)
            {
                float u = Mathf.Clamp01(t / 0.60f);
                float ease = u * u * (3f - 2f * u);
                rippleClock += Time.unscaledDeltaTime * 2.2f;
                bannerGroup.alpha = 1f - Mathf.SmoothStep(0f, 1f, (u - 0.35f) / 0.65f);
                float flash = Mathf.Pow(Mathf.Clamp01((u - 0.55f) / 0.45f), 1.6f);
                ApplyEffects(
                    blurWeight: Mathf.Lerp(0.35f, 1f, ease),
                    warp: Mathf.Lerp(0.28f, 1f, ease),
                    flash: flash,
                    chromaAmt: Mathf.Lerp(0.30f, 0.90f, ease),
                    lensAmt: Mathf.Lerp(-0.14f, -0.58f, ease),
                    bloomAmt: Mathf.Lerp(1.0f, 4.2f, ease),
                    exposure: flash * 1.6f);
                yield return null;
            }

            // Exact peak flash/blur midpoint: swap to Factory Domain seamlessly (0 visual pop!)
            onMidpointSwap?.Invoke();
            yield return null;

            // Phase 3 (0.65s): Focus pull from heavy Gaussian Blur into crisp illuminated Factory Stage!
            for (float t = 0f; t < 0.65f; t += Time.unscaledDeltaTime)
            {
                float u = Mathf.Clamp01(t / 0.65f);
                float inv = 1f - (u * u * (3f - 2f * u));
                rippleClock += Time.unscaledDeltaTime * 1.4f;
                float flash = Mathf.Pow(Mathf.Clamp01(1f - u * 2.4f), 2f);
                ApplyEffects(
                    blurWeight: inv,
                    warp: inv * 0.78f,
                    flash: flash,
                    chromaAmt: inv * 0.55f,
                    lensAmt: Mathf.Lerp(0.28f, 0f, u * u),
                    bloomAmt: inv * 2.2f,
                    exposure: flash * 1.1f);
                yield return null;
            }

            ClearEffects();
        }

        /// <summary>Optional exit banners (null = Map 6 domain defaults).</summary>
        public string WinBanner, LoseBanner, ReturnBanner;

        public IEnumerator PlayExitTransition(bool playerWon, Action onMidpointRestore, AudioSource sfxSource = null, AudioClip bassDrop = null)
        {
            Initialize();
            overlayCanvas.enabled = true;
            if (sfxSource && bassDrop) sfxSource.PlayOneShot(bassDrop, 0.8f);

            bannerMain.text = playerWon ? (WinBanner ?? "PHÁ VỠ LÃNH ĐỊA  //  BOSS -50% HP!") : (LoseBanner ?? "LÃNH ĐỊA SỤP ĐỔ  //  NGƯỜI CHƠI -50% HP!");
            bannerSub.text = ReturnBanner ?? "ĐANG QUAY LẠI CHIẾN TRƯỜNG QUỸ ĐẠO...";

            // Phase 1 (0.55s): Blur & Flash out of Factory
            for (float t = 0f; t < 0.55f; t += Time.unscaledDeltaTime)
            {
                float u = Mathf.Clamp01(t / 0.55f);
                float ease = u * u * (3f - 2f * u);
                rippleClock += Time.unscaledDeltaTime * 2.0f;
                bannerGroup.alpha = Mathf.Sin(u * Mathf.PI);
                float flash = Mathf.Pow(Mathf.Clamp01((u - 0.45f) / 0.55f), 1.5f);
                ApplyEffects(
                    blurWeight: ease,
                    warp: ease * 0.92f,
                    flash: flash,
                    chromaAmt: ease * 0.78f,
                    lensAmt: -0.45f * ease,
                    bloomAmt: ease * 3.6f,
                    exposure: flash * 1.4f);
                yield return null;
            }

            onMidpointRestore?.Invoke();
            yield return null;

            // Phase 2 (0.60s): Focus pull back into Orbital Frontier Space Battle
            for (float t = 0f; t < 0.60f; t += Time.unscaledDeltaTime)
            {
                float u = Mathf.Clamp01(t / 0.60f);
                float inv = 1f - (u * u * (3f - 2f * u));
                rippleClock += Time.unscaledDeltaTime;
                bannerGroup.alpha = 0f;
                ApplyEffects(
                    blurWeight: inv,
                    warp: inv * 0.65f,
                    flash: Mathf.Pow(Mathf.Clamp01(1f - u * 2.5f), 2f),
                    chromaAmt: inv * 0.40f,
                    lensAmt: 0.18f * inv,
                    bloomAmt: inv * 1.6f,
                    exposure: 0f);
                yield return null;
            }

            ClearEffects();
        }

        void ApplyEffects(float blurWeight, float warp, float flash, float chromaAmt, float lensAmt, float bloomAmt, float exposure)
        {
            if (volume) volume.weight = Mathf.Clamp01(blurWeight);
            if (chroma) chroma.intensity.Override(Mathf.Clamp01(chromaAmt));
            if (lens) lens.intensity.Override(Mathf.Clamp(lensAmt, -0.75f, 0.5f));
            if (bloom) bloom.intensity.Override(Mathf.Max(0f, bloomAmt));
            if (colorAdj) colorAdj.postExposure.Override(exposure);

            if (warpMat)
            {
                warpMat.SetFloat(PropWarp, Mathf.Clamp01(warp));
                warpMat.SetFloat(PropFlash, Mathf.Clamp01(flash));
                warpMat.SetFloat(PropPhase, rippleClock);
            }
            else if (warpImage)
            {
                warpImage.color = new Color(0.06f, 0.16f, 0.24f, Mathf.Clamp01(warp * 0.8f + flash));
            }
        }

        public void ClearEffects()
        {
            ApplyEffects(0f, 0f, 0f, 0f, 0f, 0f, 0f);
            if (bannerGroup) bannerGroup.alpha = 0f;
            if (overlayCanvas) overlayCanvas.enabled = false;
        }

        static void AddStripe(Transform parent, float y0, float y1, Color color)
        {
            var rt = new GameObject("Stripe", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0f, y0);
            rt.anchorMax = new Vector2(1f, y1);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            rt.GetComponent<Image>().color = color;
        }

        static TMP_Text AddBannerText(Transform parent, string name, TMP_FontAsset font, float y0, float y1, float size, Color color)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.04f, y0);
            rt.anchorMax = new Vector2(0.96f, y1);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font) t.font = font;
            t.fontSize = size;
            t.fontStyle = FontStyles.Bold;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            return t;
        }

        void OnDestroy()
        {
            ClearEffects();
            if (warpMat) Destroy(warpMat);
            if (runtimeProfile) Destroy(runtimeProfile);
        }
    }
}
