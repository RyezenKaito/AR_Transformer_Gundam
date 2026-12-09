using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GundamGame.BossDomain
{
    public struct AuditionResult
    {
        public bool playerWon;
        public int mistakes;
        public int phrasesCleared;
        public int perfectCount;
        public int maxCombo;
    }

    /// <summary>
    /// Runs the 15-second AAA Audition Online rhythm battle inside the Factory Domain:
    /// - 124 BPM synchronized measures (~1.935s each, Sweet Spot at 80% = Beat 4)
    /// - Escalating 4 -> 5 -> 6 directional arrows (Arrows or WASD), Red Chance Reverse arrows, FINISH MOVE climax!
    /// - Tactile directional key spring recoil + crystalline shell shatter on correct hits
    /// - Glass crack + jagged crimson shard shatter + multi-axis deck rattle + shield shatter + 3D camera shake on wrong/miss
    /// - Grand SPACE Beat-4 full-row shatter firework + 3D Floor Beat Rings surge + Boss stagger recoil
    /// - Mistakes > 3 (4th mistake) = immediate Boss win (-50% Player HP)
    /// - Survive 15.0s with <= 3 mistakes = Player win (-50% Boss HP)
    /// </summary>
    public sealed class AuditionMinigameController : MonoBehaviour
    {
        bool Paused=>GundamGame.BattlePauseOverlay.IsPaused||GundamGame.Administration.AdminPanelUI.IsOpen;
        IEnumerator WaitActive(float seconds){float elapsed=0;while(elapsed<seconds){if(!Paused)elapsed+=Time.unscaledDeltaTime;yield return null;}}
        bool? forcedResult;
        public bool Running {get;private set;}
        public void ForceResult(bool won){GundamGame.Administration.AdminAuthorizationService.Demand();if(Running)forcedResult=won;}
        AuditionMinigameHud hud;
        AudioSource musicSource;
        AudioSource sfxSource;

        AudioClip beatLoopClip;
        AudioClip arrowHitClip, arrowWrongClip, perfectClip, greatClip, missClip, bassDropClip;
        bool clipsOwned;

        public AudioSource SfxSource => sfxSource;
        /// <summary>Optional outcome titles forwarded to the HUD (null = Map 6 domain defaults).</summary>
        public string WinTitle, LoseTitle;
        public AudioClip BassDropClip => bassDropClip;

        public void Initialize(BossDomainConfig cfg, TMP_FontAsset font = null)
        {
            if (!hud)
            {
                hud = gameObject.AddComponent<AuditionMinigameHud>();
                hud.Initialize(font);
            }
            if (!musicSource)
            {
                musicSource = gameObject.AddComponent<AudioSource>();
                musicSource.loop = true;
                musicSource.playOnAwake = false;
                musicSource.volume = 0.62f;
                var mixer=Resources.Load<UnityEngine.Audio.AudioMixer>("GundamMasterMixer");if(mixer){var groups=mixer.FindMatchingGroups("BGM");if(groups.Length>0)musicSource.outputAudioMixerGroup=groups[0];}
            }
            if (!sfxSource)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
                sfxSource.volume = 0.88f;
                var mixer=Resources.Load<UnityEngine.Audio.AudioMixer>("GundamMasterMixer");if(mixer){var groups=mixer.FindMatchingGroups("SFX");if(groups.Length>0)sfxSource.outputAudioMixerGroup=groups[0];}
            }
            if (!clipsOwned)
            {
                beatLoopClip = cfg && cfg.customMusicLoop ? cfg.customMusicLoop : AuditionBeatSynth.CreateBeatLoop(cfg ? cfg.bpm : 100f, 4);
                arrowHitClip = AuditionBeatSynth.CreateCrystalShatterHit();
                arrowWrongClip = AuditionBeatSynth.CreateGlassCrackMiss();
                perfectClip = AuditionBeatSynth.CreatePerfectChord();
                greatClip = AuditionBeatSynth.CreateTone("SpaceGreat", 560f, 880f, 0.18f, 0.50f);
                missClip = AuditionBeatSynth.CreateGlassCrackMiss();
                bassDropClip = AuditionBeatSynth.CreateTone("DomainBassDrop", 145f, 34f, 0.72f, 0.78f, true);
                clipsOwned = true;
            }
        }

        public IEnumerator RunMinigame(
            BossDomainConfig cfg,
            Transform playerVisual,
            Transform bossVisual,
            Light[] stageSpotlights,
            Action<AuditionResult> onComplete,
            Camera domainCamera = null,
            Transform[] stageBeatRings = null)
        {
            Initialize(cfg);Running=true;forcedResult=null;
            hud.HideOutcome();
            hud.SetVisible(true);

            float bpm = cfg ? cfg.bpm : 100f;
            float duration = cfg ? cfg.durationSeconds : 30f;
            int maxMistakes = cfg ? cfg.maxAllowedMistakes : 3;
            bool allowChance = cfg && cfg.enableChanceArrows;
            int beatsPerPhrase = cfg ? Mathf.Clamp(cfg.beatsPerPhrase, 4, 10) : 8;
            float beatSec = 60f / Mathf.Clamp(bpm, 60f, 160f);
            float barSec = beatSec * beatsPerPhrase; // ~4.80s at 100 BPM (8 beats / 2 bars)
            const float sweetSpotProgress = 0.80f;

            // Cache spotlight base colors & 3D ring base scales & camera base pose
            var lightBaseColors = stageSpotlights != null ? new Color[stageSpotlights.Length] : Array.Empty<Color>();
            var lightBaseIntensities = stageSpotlights != null ? new float[stageSpotlights.Length] : Array.Empty<float>();
            for (int i = 0; i < lightBaseColors.Length; i++)
            {
                if (stageSpotlights[i])
                {
                    lightBaseColors[i] = stageSpotlights[i].color;
                    lightBaseIntensities[i] = stageSpotlights[i].intensity;
                }
            }
            var ringBaseScales = stageBeatRings != null ? new Vector3[stageBeatRings.Length] : Array.Empty<Vector3>();
            for (int i = 0; i < ringBaseScales.Length; i++)
                ringBaseScales[i] = stageBeatRings[i] ? stageBeatRings[i].localScale : Vector3.one;

            Vector3 camBasePos = domainCamera ? domainCamera.transform.localPosition : Vector3.zero;
            Quaternion camBaseRot = domainCamera ? domainCamera.transform.localRotation : Quaternion.identity;

            // Crisp 3 - 2 - 1 - SYNC! countdown
            hud.UpdateStats(duration, 0, maxMistakes, 0, 0);
            hud.SetSequence(Array.Empty<AuditionDir>(), Array.Empty<bool>(), 0, false);
            hud.SetPhraseMeta(1, false, false);
            string[] counts = { "3", "2", "1", "ĐỒNG BỘ!" };
            for (int c = 0; c < counts.Length; c++)
            {
                hud.SetCountdown(counts[c]);
                sfxSource.pitch = c == 3 ? 1f : (0.90f + c * 0.08f);
                sfxSource.PlayOneShot(c == 3 ? perfectClip : arrowHitClip, 0.78f);
                sfxSource.pitch = 1f;
                yield return WaitActive(c == 3 ? 0.35f : 0.44f);
            }
            hud.SetCountdown("");

            // Start 124 BPM music beat
            musicSource.clip = beatLoopClip;
            musicSource.Play();

            int mistakes = 0;
            int combo = 0;
            int maxCombo = 0;
            int phrasesCleared = 0;
            int perfectCount = 0;
            int barNumber = 0;

            float elapsedTotal = 0f;
            float barElapsed = 0f;
            bool barJudged = false;

            // 3D Stage reaction timers (Camera shake, Ring shock surge, Stage light tint, Boss stagger/lunge, Player hop)
            float camShakeTimer = 0f, camShakeAmp = 0f;
            float ringSurgeTimer = 0f;
            float lightTintTimer = 0f;
            Color lightTintCol = Color.white;
            float bossRecoilTimer = 0f, bossRecoilSign = 1f;
            float playerHopTimer = 0f;

            AuditionDir[] seq = null;
            bool[] chanceFlags = null;
            int cursor = 0;

            void Trigger3dPositive(int tier)
            {
                ringSurgeTimer = tier >= 3 ? 0.45f : 0.32f;
                lightTintTimer = tier >= 3 ? 0.42f : 0.28f;
                lightTintCol = tier >= 3 ? new Color(1f, 0.88f, 0.28f) : new Color(0.28f, 0.96f, 1f);
                bossRecoilTimer = tier >= 3 ? 0.36f : 0.24f;
                bossRecoilSign = 1f; // Boss knocked backward in stagger!
                playerHopTimer = tier >= 3 ? 0.36f : 0.24f;
                if (tier >= 3) { camShakeTimer = 0.16f; camShakeAmp = 0.06f; }
            }

            void Trigger3dNegative()
            {
                camShakeTimer = 0.32f;
                camShakeAmp = 0.15f;
                lightTintTimer = 0.38f;
                lightTintCol = new Color(1f, 0.12f, 0.20f);
                bossRecoilTimer = 0.28f;
                bossRecoilSign = -1f; // Boss surges forward menacingly!
            }

            void SpawnNextBar()
            {
                barNumber++;
                barElapsed = 0f;
                barJudged = false;
                cursor = 0;

                int arrowLen = barNumber <= 2 ? 4 : (barNumber <= 4 ? 5 : 6);
                bool isFinishMove = barNumber >= 6;
                seq = new AuditionDir[arrowLen];
                chanceFlags = new bool[arrowLen];
                int chanceBudget = (allowChance && barNumber >= 5) ? 1 : 0;

                for (int i = 0; i < arrowLen; i++)
                {
                    seq[i] = (AuditionDir)UnityEngine.Random.Range(0, 4);
                    chanceFlags[i] = false;
                }
                if (chanceBudget > 0)
                {
                    int cIdx = UnityEngine.Random.Range(1, arrowLen);
                    chanceFlags[cIdx] = true;
                }
                hud.PrepareFreshBarVisuals();
                hud.SetPhraseMeta(barNumber, isFinishMove, chanceBudget > 0);
                hud.SetSequence(seq, chanceFlags, 0, false);
            }

            SpawnNextBar();

            Vector3 playerBasePos = playerVisual ? playerVisual.position : Vector3.zero;
            Quaternion playerBaseRot = playerVisual ? playerVisual.rotation : Quaternion.identity;
            Vector3 bossBasePos = bossVisual ? bossVisual.position : Vector3.zero;
            Quaternion bossBaseRot = bossVisual ? bossVisual.rotation : Quaternion.identity;
            bool failedEarly = false;

            while (elapsedTotal < duration && !failedEarly && !forcedResult.HasValue)
            {
                if(Paused){musicSource.Pause();while(Paused)yield return null;musicSource.UnPause();yield return null;continue;}
                float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
                float tNow = Time.unscaledTime;
                elapsedTotal += dt;
                barElapsed += dt;

                float barProg = Mathf.Clamp01(barElapsed / barSec);
                float beatPhase = (barElapsed % beatSec) / beatSec;
                float beatPulse = Mathf.Exp(-beatPhase * 5.5f);

                // Decay 3D stage feedback timers
                if (camShakeTimer > 0f) camShakeTimer = Mathf.Max(0f, camShakeTimer - dt);
                if (ringSurgeTimer > 0f) ringSurgeTimer = Mathf.Max(0f, ringSurgeTimer - dt);
                if (lightTintTimer > 0f) lightTintTimer = Mathf.Max(0f, lightTintTimer - dt);
                if (bossRecoilTimer > 0f) bossRecoilTimer = Mathf.Max(0f, bossRecoilTimer - dt);
                if (playerHopTimer > 0f) playerHopTimer = Mathf.Max(0f, playerHopTimer - dt);

                // 3D Stage Spotlights pulse to 124 BPM + tint flash on PERFECT / WRONG!
                if (stageSpotlights != null)
                {
                    float tintBlend = Mathf.Clamp01(lightTintTimer / 0.36f);
                    for (int s = 0; s < stageSpotlights.Length; s++)
                    {
                        if (!stageSpotlights[s]) continue;
                        stageSpotlights[s].intensity = lightBaseIntensities[s] * (0.85f + beatPulse * 0.65f + tintBlend * 0.85f);
                        stageSpotlights[s].color = Color.Lerp(lightBaseColors[s], lightTintCol, tintBlend * 0.78f);
                    }
                }

                // 3D Floor Beat Rings breathe with BPM & surge outward on SPACE bursts!
                if (stageBeatRings != null)
                {
                    float surge = ringSurgeTimer > 0f ? Mathf.Sin((ringSurgeTimer / 0.45f) * Mathf.PI) * 0.24f : 0f;
                    for (int r = 0; r < stageBeatRings.Length; r++)
                    {
                        if (!stageBeatRings[r]) continue;
                        float scale = 1f + beatPulse * 0.065f + surge;
                        Vector3 bs = ringBaseScales[r];
                        stageBeatRings[r].localScale = new Vector3(bs.x * scale, bs.y, bs.z * scale);
                        stageBeatRings[r].Rotate(0f, (r % 2 == 0 ? 18f : -24f) * dt, 0f, Space.Self);
                    }
                }

                // 3D Domain Camera Micro-Shake on Wrong Key / PERFECT bass slam!
                if (domainCamera)
                {
                    if (camShakeTimer > 0f)
                    {
                        float amp = (camShakeTimer / 0.32f) * camShakeAmp;
                        domainCamera.transform.localPosition = camBasePos + new Vector3(
                            Mathf.Sin(tNow * 68f) * amp,
                            Mathf.Cos(tNow * 54f) * amp * 0.65f,
                            0f);
                        domainCamera.transform.localRotation = camBaseRot * Quaternion.Euler(0f, 0f, Mathf.Sin(tNow * 62f) * amp * 12f);
                    }
                    else
                    {
                        // Subtle breathing camera sway synced to rhythm
                        domainCamera.transform.localPosition = camBasePos + new Vector3(0f, beatPulse * 0.03f, 0f);
                        domainCamera.transform.localRotation = camBaseRot;
                    }
                }

                // Animate Player Gundam rhythm bobbing + celebratory hop on SPACE success
                if (playerVisual)
                {
                    float hop = playerHopTimer > 0f ? Mathf.Sin((playerHopTimer / 0.36f) * Mathf.PI) * 0.55f : 0f;
                    playerVisual.position = playerBasePos + Vector3.up * (beatPulse * 0.14f + hop);
                    playerVisual.rotation = playerBaseRot;
                }

                // Animate Boss rhythm bobbing + backward stagger on PERFECT / aggressive lunge on Player mistake
                if (bossVisual)
                {
                    float recoil = bossRecoilTimer > 0f ? Mathf.Sin((bossRecoilTimer / 0.36f) * Mathf.PI) : 0f;
                    Vector3 pushDir = bossBaseRot * Vector3.back * (recoil * 0.55f * bossRecoilSign);
                    bossVisual.position = bossBasePos + Vector3.up * (beatPulse * 0.18f) + pushDir;
                    bossVisual.rotation = bossBaseRot * Quaternion.Euler(-recoil * 9f * bossRecoilSign, 0f, 0f);
                }

                bool seqComplete = seq != null && cursor >= seq.Length;
                hud.UpdateStats(duration - elapsedTotal, mistakes, maxMistakes, combo, phrasesCleared);
                hud.UpdateBeatBar(barProg, beatPulse, seqComplete && !barJudged);

                var kb = Keyboard.current;
                if (kb != null && !barJudged && seq != null)
                {
                    // 1. Directional arrow / WASD input while sequence incomplete
                    if (!seqComplete && TryReadDirection(kb, out var pressedDir))
                    {
                        bool isChanceKey = chanceFlags[cursor];
                        AuditionDir expected = isChanceKey ? Opposite(seq[cursor]) : seq[cursor];
                        if (pressedDir == expected)
                        {
                            int hitIdx = cursor;
                            cursor++;
                            hud.SetSequence(seq, chanceFlags, cursor, cursor >= seq.Length);
                            hud.OnArrowCorrect(hitIdx, pressedDir, isChanceKey, combo);
                            sfxSource.pitch = 0.92f + cursor * 0.09f;
                            sfxSource.PlayOneShot(arrowHitClip, 0.78f);
                            sfxSource.pitch = 1f;
                        }
                        else
                        {
                            int wrongIdx = cursor;
                            mistakes++;
                            combo = 0;
                            cursor = 0;
                            sfxSource.pitch = UnityEngine.Random.Range(0.95f, 1.06f);
                            sfxSource.PlayOneShot(arrowWrongClip, 0.88f);
                            sfxSource.pitch = 1f;
                            hud.SetSequence(seq, chanceFlags, 0, false);
                            hud.OnArrowWrong(wrongIdx, mistakes, maxMistakes);
                            hud.ShowJudgement("SAI PHÍM!", new Color(1f, 0.20f, 0.28f), $"LỖI  {mistakes} / {maxMistakes}  ·  VỠ LÁ CHẮN!", isNegative: true);
                            Trigger3dNegative();
                            if (mistakes > maxMistakes) { failedEarly = true; break; }
                        }
                    }

                    // 2. SPACEBAR judgement input
                    if (kb.spaceKey.wasPressedThisFrame)
                    {
                        if (!seqComplete)
                        {
                            mistakes++;
                            combo = 0;
                            barJudged = true;
                            sfxSource.PlayOneShot(missClip, 0.92f);
                            hud.OnSpaceMiss("TRƯỢT!", $"CHƯA ĐỦ CHUỖI  ·  LỖI {mistakes}/{maxMistakes}", mistakes, maxMistakes);
                            Trigger3dNegative();
                            if (mistakes > maxMistakes) { failedEarly = true; break; }
                        }
                        else
                        {
                            barJudged = true;
                            float errSec = Mathf.Abs(barProg - sweetSpotProgress) * barSec;
                            float pWin = cfg ? cfg.perfectWindow : 0.14f;
                            float gWin = cfg ? cfg.greatWindow : 0.24f;
                            float cWin = cfg ? cfg.coolWindow : 0.36f;
                            float bWin = cfg ? cfg.badWindow : 0.48f;

                            if (errSec <= pWin)
                            {
                                combo++;
                                maxCombo = Mathf.Max(maxCombo, combo);
                                phrasesCleared++;
                                perfectCount++;
                                sfxSource.PlayOneShot(perfectClip, 0.95f);
                                string pLabel = barNumber >= 6
                                    ? (combo > 1 ? $"KẾT LIỄU HOÀN HẢO!!  x{combo}" : "KẾT LIỄU HOÀN HẢO!!")
                                    : (combo > 1 ? $"HOÀN HẢO!!  x{combo}" : "HOÀN HẢO!!");
                                hud.OnSpaceSuccess(3, pLabel, "ĐỒNG BỘ PHA LÊ QUÁ TẢI", new Color(1f, 0.88f, 0.24f));
                                Trigger3dPositive(3);
                            }
                            else if (errSec <= gWin)
                            {
                                combo++;
                                maxCombo = Mathf.Max(maxCombo, combo);
                                phrasesCleared++;
                                sfxSource.PlayOneShot(greatClip, 0.86f);
                                hud.OnSpaceSuccess(2, combo > 1 ? $"TUYỆT VỜI!  x{combo}" : "TUYỆT VỜI!", "BẮT NHỊP CHUẨN XÁC", new Color(0.28f, 0.96f, 1f));
                                Trigger3dPositive(2);
                            }
                            else if (errSec <= cWin)
                            {
                                phrasesCleared++;
                                sfxSource.PlayOneShot(greatClip, 0.68f);
                                hud.OnSpaceSuccess(1, "CHUẨN", "ĐÚNG NHỊP", new Color(0.38f, 0.96f, 0.66f));
                                Trigger3dPositive(1);
                            }
                            else if (errSec <= bWin)
                            {
                                combo = 0;
                                phrasesCleared++;
                                sfxSource.PlayOneShot(arrowHitClip, 0.60f);
                                hud.OnSpaceSuccess(1, "HƠI CHẬM", "GẦN LỆCH NHỊP", new Color(1f, 0.66f, 0.26f));
                            }
                            else
                            {
                                mistakes++;
                                combo = 0;
                                sfxSource.PlayOneShot(missClip, 0.92f);
                                hud.OnSpaceMiss("TRƯỢT!", $"LỆCH NHỊP  ·  LỖI {mistakes}/{maxMistakes}", mistakes, maxMistakes);
                                Trigger3dNegative();
                                if (mistakes > maxMistakes) { failedEarly = true; break; }
                            }
                        }
                    }
                }

                // End of current measure -> if unjudged past bar end, count MISS and spawn next bar!
                if (barElapsed >= barSec)
                {
                    if (!barJudged)
                    {
                        mistakes++;
                        combo = 0;
                        sfxSource.PlayOneShot(missClip, 0.92f);
                        hud.OnSpaceMiss("TRƯỢT!", $"QUÁ TRỄ  ·  LỖI {mistakes}/{maxMistakes}", mistakes, maxMistakes);
                        Trigger3dNegative();
                        if (mistakes > maxMistakes) { failedEarly = true; break; }
                    }
                    if (elapsedTotal < duration - 0.35f)
                        SpawnNextBar();
                    else
                        barJudged = true;
                }

                yield return null;
            }

            // Restore 3D stage lights, rings, camera & characters cleanly
            if (playerVisual) { playerVisual.position = playerBasePos; playerVisual.rotation = playerBaseRot; }
            if (bossVisual) { bossVisual.position = bossBasePos; bossVisual.rotation = bossBaseRot; }
            if (domainCamera) { domainCamera.transform.localPosition = camBasePos; domainCamera.transform.localRotation = camBaseRot; }
            if (stageSpotlights != null)
            {
                for (int s = 0; s < stageSpotlights.Length; s++)
                    if (stageSpotlights[s]) { stageSpotlights[s].color = lightBaseColors[s]; stageSpotlights[s].intensity = lightBaseIntensities[s]; }
            }
            if (stageBeatRings != null)
            {
                for (int r = 0; r < stageBeatRings.Length; r++)
                    if (stageBeatRings[r]) stageBeatRings[r].localScale = ringBaseScales[r];
            }
            musicSource.Stop();

            bool playerWon = forcedResult ?? (!failedEarly && mistakes <= maxMistakes);
            hud.UpdateStats(Mathf.Max(0f, duration - elapsedTotal), mistakes, maxMistakes, combo, phrasesCleared);
            hud.WinTitle = WinTitle; hud.LoseTitle = LoseTitle;
            hud.ShowOutcome(
                playerWon,
                playerWon
                    ? $"SỐNG SÓT {duration:0.0}s · LỖI {mistakes}/{maxMistakes} · ĐẠT {phrasesCleared} CHUỖI · COMBO TỐI ĐA {maxCombo}"
                    : $"VƯỢT QUÁ {maxMistakes} LỖI ({mistakes} LỖI) · BOSS KÍCH HOẠT ĐÒN QUÁ TẢI!");
            sfxSource.PlayOneShot(playerWon ? perfectClip : missClip, 1f);

            yield return WaitActive(1.65f);
            hud.SetVisible(false);

            Running=false;
            onComplete?.Invoke(new AuditionResult
            {
                playerWon = playerWon,
                mistakes = mistakes,
                phrasesCleared = phrasesCleared,
                perfectCount = perfectCount,
                maxCombo = maxCombo
            });
        }

        static bool TryReadDirection(Keyboard kb, out AuditionDir dir)
        {
            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) { dir = AuditionDir.Up; return true; }
            if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) { dir = AuditionDir.Down; return true; }
            if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) { dir = AuditionDir.Left; return true; }
            if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) { dir = AuditionDir.Right; return true; }
            dir = AuditionDir.Up;
            return false;
        }

        static AuditionDir Opposite(AuditionDir d) => d switch
        {
            AuditionDir.Up => AuditionDir.Down,
            AuditionDir.Down => AuditionDir.Up,
            AuditionDir.Left => AuditionDir.Right,
            _ => AuditionDir.Left
        };

        void OnDestroy()
        {
            if (beatLoopClip && (!musicSource || beatLoopClip.name == "AuditionBeatLoop_124BPM")) Destroy(beatLoopClip);
            if (arrowHitClip) Destroy(arrowHitClip);
            if (arrowWrongClip) Destroy(arrowWrongClip);
            if (perfectClip) Destroy(perfectClip);
            if (greatClip) Destroy(greatClip);
            if (missClip) Destroy(missClip);
            if (bassDropClip) Destroy(bassDropClip);
        }
    }
}
