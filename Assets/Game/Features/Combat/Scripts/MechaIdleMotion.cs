using System.Collections;
using System.Collections.Generic;
using GundamGame.Unicorn;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace GundamGame.CombatDemo
{
    /// <summary>
    /// Drives authentic idle hovering/breathing motion AND 100% identical local-quality
    /// skill animations + VFX (UnicornCombatEffects, ExtremeSkillEffects, Strike Rouge choreographies)
    /// on remote PvP / Challenge Co-op Gundams.
    /// </summary>
    public sealed class MechaIdleMotion : MonoBehaviour
    {
        public string unitId = "Unicorn";
        public DemoFighter fighter;
        public Transform visualTarget;
        public GameObject sampleTarget;
        public AnimationClip idleClip;
        public AnimationClip[] skillClips = new AnimationClip[4];
        public float[] skillDurations = new float[4];
        public GundamLobby.LobbyPreviewAnimation previewAnimation;
        public UnicornCombatEffects unicornFx;
        public ExtremeSkillEffects extremeFx;
        public Transform leftHand;
        public Transform rightHand;
        public bool usePlayableAnimator;
        public float hoverAmplitude = 0.11f;
        public float hoverSpeed = 2.0f;
        public float swayDegrees = 2.0f;

        public bool IsPlayingSkill => skillActive;

        static readonly Color UnicornPink = new Color(1f, .17f, .36f, 1f);
        static readonly Color UnicornGold = new Color(1f, .62f, .15f, 1f);
        static readonly Color RougeGreen = new Color(.20f, 1f, .45f, 1f);
        static readonly Color RougePink = new Color(1f, .12f, .47f, 1f);
        static readonly Color RougeGold = new Color(1f, .62f, .12f, 1f);
        static readonly Color ExtremeCyan = new Color(.12f, .95f, 1f, 1f);
        static readonly Color ExtremeViolet = new Color(.69f, .30f, 1f, 1f);
        static readonly Color ExtremeGold = new Color(1f, .69f, .24f, 1f);

        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        AnimationClipPlayable clipPlayable;
        AnimationClipPlayable actionPlayable;
        bool graphReady;
        float actionBlend;

        Vector3 baseLocalPos;
        Quaternion baseLocalRot;
        bool baseCaptured;
        float clock;
        float phaseOffset;

        bool skillActive;
        int activeSlot;
        AnimationClip activeSkillClip;
        AnimationClip savedPreviewIdle;
        DemoFighter activeTarget;
        DemoFighter[] activeAllTargets;
        float skillElapsed;
        float skillDuration;
        float clipRate = 1f;
        int cueMask;
        Coroutine activeFxRoutine;

        void Awake()
        {
            phaseOffset = Random.Range(0f, Mathf.PI * 2f);
        }

        void Start()
        {
            if (!fighter) fighter = GetComponent<DemoFighter>();
            if (!visualTarget) visualTarget = fighter && fighter.visual ? fighter.visual : transform;
            if (!sampleTarget) sampleTarget = visualTarget ? visualTarget.gameObject : gameObject;
            if (previewAnimation && !savedPreviewIdle) savedPreviewIdle = previewAnimation.clip;

            CaptureBase();
            TryInitPlayable();
        }

        void CaptureBase()
        {
            if (baseCaptured || !visualTarget) return;
            baseLocalPos = visualTarget.localPosition;
            baseLocalRot = visualTarget.localRotation;
            baseCaptured = true;
        }

        void TryInitPlayable()
        {
            if (!usePlayableAnimator || !idleClip || !sampleTarget || graphReady) return;
            var rig = sampleTarget.GetComponentInChildren<Animator>(true);
            if (!rig) return;
            rig.enabled = true;
            rig.applyRootMotion = false;
            rig.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create("Online Gundam Rig / " + unitId);
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer = AnimationMixerPlayable.Create(graph, 2);
            clipPlayable = AnimationClipPlayable.Create(graph, idleClip);
            clipPlayable.SetSpeed(0);
            graph.Connect(clipPlayable, 0, mixer, 0);
            mixer.SetInputWeight(0, 1f);
            mixer.SetInputWeight(1, 0f);
            AnimationPlayableOutput.Create(graph, "OnlineRig", rig).SetSourcePlayable(mixer);
            graph.Play();
            graphReady = true;
        }

        /// <summary>
        /// Plays the remote Gundam's 100% authentic local skill animation + authentic VFX
        /// for Unicorn, Strike Rouge Ootori, or Extreme Gundam (slots 0..3).
        /// </summary>
        public float PlayAuthenticSkill(int slot, DemoFighter primaryTarget, DemoFighter[] allTargets = null)
        {
            if (!fighter || !fighter.IsAlive) return 0.9f;
            CaptureBase();
            TryInitPlayable();

            if (activeFxRoutine != null)
            {
                StopCoroutine(activeFxRoutine);
                activeFxRoutine = null;
            }
            if (unicornFx) unicornFx.SetResonance(0f);
            if (extremeFx) extremeFx.Clear();

            slot = Mathf.Clamp(slot, 0, 3);
            AnimationClip clip = (skillClips != null && slot < skillClips.Length) ? skillClips[slot] : null;
            if (!clip && skillClips != null)
            {
                for (int i = 0; i < skillClips.Length; i++)
                    if (skillClips[i]) { clip = skillClips[i]; break; }
            }

            bool isUnicorn = string.Equals(unitId, "Unicorn", System.StringComparison.OrdinalIgnoreCase);
            bool isRouge = string.Equals(unitId, "StrikeRouge", System.StringComparison.OrdinalIgnoreCase);
            bool isExtreme = string.Equals(unitId, "Extreme", System.StringComparison.OrdinalIgnoreCase);

            float dur;
            clipRate = 1f;
            if (isUnicorn)
            {
                // Exact Unicorn frame lengths at 30fps (30, 81, 84, 181 frames)
                dur = slot == 0 ? 1.0f : slot == 1 ? 2.7f : slot == 2 ? 2.8f : 6.03f;
                if (clip && clip.length > 0.2f) dur = Mathf.Max(dur, clip.length);
            }
            else if (isRouge)
            {
                dur = slot == 0 ? 1.35f : slot == 1 ? 1.70f : slot == 2 ? 1.75f : 3.25f;
                if (slot == 3) clipRate = 2f;
            }
            else if (isExtreme)
            {
                float profileDur = (skillDurations != null && slot < skillDurations.Length && skillDurations[slot] > 0.1f)
                    ? skillDurations[slot]
                    : (clip && clip.length > 0.1f ? clip.length : 1.4f);
                dur = profileDur;
            }
            else
            {
                dur = clip && clip.length > 0.1f ? Mathf.Clamp(clip.length, 0.8f, 2.2f) : 1.0f;
            }

            activeSlot = slot;
            activeSkillClip = clip;
            activeTarget = primaryTarget;
            activeAllTargets = allTargets;
            skillElapsed = 0f;
            skillDuration = dur;
            cueMask = 0;
            skillActive = true;
            fighter.IsRemoteAttacking = true;

            if (previewAnimation && clip)
            {
                if (!savedPreviewIdle) savedPreviewIdle = previewAnimation.clip;
                previewAnimation.PlayCombatClip(clip, true);
                previewAnimation.SampleCombatClip(0f);
            }
            else if (graphReady && graph.IsValid() && clip)
            {
                if (actionPlayable.IsValid())
                {
                    graph.Disconnect(mixer, 1);
                    graph.DestroyPlayable(actionPlayable);
                }
                actionPlayable = AnimationClipPlayable.Create(graph, clip);
                actionPlayable.SetSpeed(0);
                graph.Connect(actionPlayable, 0, mixer, 1);
            }
            else if (clip && sampleTarget)
            {
                clip.SampleAnimation(sampleTarget, 0f);
            }

            if (isRouge)
                activeFxRoutine = StartCoroutine(PlayRougeAuthenticFxRoutine(slot, primaryTarget, allTargets));
            else if (isExtreme && slot == 3 && unicornFx)
                unicornFx.Play(3);

            return skillDuration;
        }

        void EndSkillAnimation()
        {
            skillActive = false;
            activeSkillClip = null;
            activeTarget = null;
            activeAllTargets = null;
            if (activeFxRoutine != null)
            {
                StopCoroutine(activeFxRoutine);
                activeFxRoutine = null;
            }
            if (unicornFx) unicornFx.SetResonance(0f);
            if (extremeFx) extremeFx.Clear();

            if (previewAnimation && savedPreviewIdle)
                previewAnimation.PlayCombatClip(savedPreviewIdle, false);

            if (visualTarget)
            {
                visualTarget.localPosition = baseLocalPos;
                visualTarget.localRotation = baseLocalRot;
            }
            if (fighter)
                fighter.IsRemoteAttacking = false;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (unicornFx) unicornFx.Tick(dt);
            if (extremeFx) extremeFx.Tick(dt);

            if (!fighter || !fighter.IsAlive)
            {
                if (skillActive) EndSkillAnimation();
                return;
            }
            if (!visualTarget) return;
            CaptureBase();

            clock += dt;

            if (skillActive)
            {
                skillElapsed += dt;
                float norm = Mathf.Clamp01(skillElapsed / Mathf.Max(0.1f, skillDuration));
                bool isUnicorn = string.Equals(unitId, "Unicorn", System.StringComparison.OrdinalIgnoreCase);
                bool isRouge = string.Equals(unitId, "StrikeRouge", System.StringComparison.OrdinalIgnoreCase);
                bool isExtreme = string.Equals(unitId, "Extreme", System.StringComparison.OrdinalIgnoreCase);

                // 1. Sample exact imported clip
                if (activeSkillClip)
                {
                    if (previewAnimation)
                    {
                        previewAnimation.SampleCombatClip(norm);
                    }
                    else if (graphReady && graph.IsValid())
                    {
                        actionBlend = Mathf.MoveTowards(actionBlend, 1f, dt * 12f);
                        if (idleClip && idleClip.length > 0.001f)
                            clipPlayable.SetTime(Mathf.Repeat(clock, idleClip.length));
                        if (actionPlayable.IsValid())
                        {
                            float tClip = Mathf.Clamp(skillElapsed * clipRate, 0f, Mathf.Max(0f, activeSkillClip.length - 0.001f));
                            actionPlayable.SetTime(tClip);
                        }
                        mixer.SetInputWeight(0, 1f - actionBlend);
                        mixer.SetInputWeight(1, actionBlend);
                        graph.Evaluate(0);
                    }
                    else if (sampleTarget)
                    {
                        float tClip = Mathf.Clamp(skillElapsed * clipRate, 0f, Mathf.Max(0f, activeSkillClip.length - 0.001f));
                        activeSkillClip.SampleAnimation(sampleTarget, tClip);
                    }
                }

                // 2. Authentic body choreography + authentic VFX cues per Gundam
                if (isUnicorn)
                    StepUnicornAuthenticSkill();
                else if (isRouge)
                    StepRougeAuthenticMotion();
                else if (isExtreme)
                    StepExtremeAuthenticSkill(norm);

                if (skillElapsed >= skillDuration)
                    EndSkillAnimation();
                return;
            }

            if (fighter.IsRemoteAttacking) return;

            float t = clock + phaseOffset;

            if (idleClip && !previewAnimation)
            {
                float clipTime = idleClip.length > 0.001f ? Mathf.Repeat(clock, idleClip.length) : 0f;
                if (graphReady && graph.IsValid())
                {
                    actionBlend = Mathf.MoveTowards(actionBlend, 0f, dt * 9f);
                    clipPlayable.SetTime(clipTime);
                    mixer.SetInputWeight(0, 1f - actionBlend);
                    mixer.SetInputWeight(1, actionBlend);
                    graph.Evaluate(0);
                }
                else if (sampleTarget)
                {
                    idleClip.SampleAnimation(sampleTarget, clipTime);
                }
            }

            // Smooth zero-gravity mecha hover + subtle breathing bank
            float bob = Mathf.Sin(t * hoverSpeed) * hoverAmplitude;
            float pitch = Mathf.Sin(t * (hoverSpeed * 0.72f)) * swayDegrees;
            float roll = Mathf.Cos(t * (hoverSpeed * 0.61f)) * (swayDegrees * 0.85f);
            visualTarget.localPosition = baseLocalPos + new Vector3(0f, bob, 0f);
            visualTarget.localRotation = baseLocalRot * Quaternion.Euler(pitch, 0f, roll);
        }

        // =========================================================================
        // 1. UNICORN GUNDAM — 100% EXACT MATCH TO UnicornCombatDemo.cs
        // =========================================================================
        void StepUnicornAuthenticSkill()
        {
            float frame = skillElapsed * 30f;
            visualTarget.localPosition = baseLocalPos;
            visualTarget.localRotation = baseLocalRot;

            Vector3 delta = activeTarget ? (activeTarget.transform.position - transform.position) : transform.forward * 4f;
            delta.y = 0f;
            Vector3 forward = delta.sqrMagnitude > 0.001f ? delta.normalized : transform.forward;
            if (activeTarget && activeSlot != 1)
                visualTarget.rotation = Quaternion.LookRotation(forward) * baseLocalRot;

            Vector3 muzzle = fighter.MuzzlePoint;
            Vector3 aim = activeTarget ? activeTarget.AimPoint : (transform.position + forward * 4f + Vector3.up * 1.1f);
            Vector3 headL = transform.position + Vector3.up * 1.75f + forward * 0.22f - visualTarget.right * 0.14f;
            Vector3 headR = transform.position + Vector3.up * 1.75f + forward * 0.22f + visualTarget.right * 0.14f;

            switch (activeSlot)
            {
                case 0: // Twin Vulcan (exact 4 golden tracers + white flashes at frames 7, 9, 12, 14)
                    if (unicornFx)
                    {
                        FireCue(0, frame >= 7f, () => unicornFx.Tracer(headL, aim));
                        FireCue(1, frame >= 9f, () => unicornFx.Tracer(headR, aim));
                        FireCue(2, frame >= 12f, () => { unicornFx.Tracer(headL, aim); unicornFx.Impact(aim, .45f, UnicornGold, false); });
                        FireCue(3, frame >= 14f, () => unicornFx.Tracer(headR, aim));
                    }
                    break;

                case 1: // Psycho-Frame Awakening (exact NT-D glowing red armor cracks + rising streaks/wisps + BuffPulse rings)
                    if (unicornFx)
                    {
                        float energy = SmoothStep(Mathf.InverseLerp(5f, 42f, frame)) * (1f - SmoothStep(Mathf.InverseLerp(54f, 81f, frame)));
                        unicornFx.SetResonance(energy);
                        unicornFx.Aura(transform.position, energy);
                        FireCue(0, frame >= 12f, () => unicornFx.Play(4));
                        FireCue(1, frame >= 42f, () => unicornFx.BuffPulse(transform.position));
                    }
                    break;

                case 2: // Beam Magnum (exact charge flash + pink/white Beam Magnum + golden shell eject!)
                    if (unicornFx)
                    {
                        FireCue(0, frame >= 14f, () => unicornFx.Play(0));
                        FireCue(1, frame >= 40f, () => unicornFx.Impact(muzzle, .19f, UnicornGold, false));
                        FireCue(2, frame >= 46f, () => { unicornFx.Beam(muzzle, aim, false); unicornFx.Impact(aim, 1.05f, UnicornPink, true); });
                        FireCue(3, frame >= 54f, () => unicornFx.Eject(muzzle, visualTarget.right));
                        FireCue(4, frame >= 78f, () => unicornFx.Play(0));
                    }
                    break;

                case 3: // Full Burst (exact melee dash, 3 martial strikes, 2.15m sky leap, particle convergence, 4-helix UltraBeam!)
                    float approach = SmoothStep(Mathf.InverseLerp(9f, 26f, frame));
                    float air = SmoothStep(Mathf.InverseLerp(67f, 91f, frame)) - SmoothStep(Mathf.InverseLerp(153f, 181f, frame));
                    float retreat = SmoothStep(Mathf.InverseLerp(151f, 181f, frame));
                    float strike = Pulse(frame, 25f, 30f, 36f) * .19f + Pulse(frame, 39f, 44f, 50f) * .19f + Pulse(frame, 53f, 61f, 67f) * .30f;
                    float range = Mathf.Max(0f, delta.magnitude - 1.30f);
                    visualTarget.position += forward * (range * (approach - retreat) - 1.02f * air + strike) + Vector3.up * (2.15f * air);
                    if (frame >= 70f)
                    {
                        Vector3 bodyPos = visualTarget.position + Vector3.up * 1.05f;
                        Vector3 toAim = aim - bodyPos;
                        float tilt = -Vector3.SignedAngle(toAim, forward, visualTarget.right);
                        visualTarget.rotation *= Quaternion.Euler(Mathf.Clamp(tilt, 0f, 37f) * Pulse(frame, 115f, 139f, 165f), 0f, 0f);
                    }
                    if (unicornFx)
                    {
                        float power = SmoothStep(Mathf.InverseLerp(75f, 137f, frame)) * (1f - SmoothStep(Mathf.InverseLerp(139f, 163f, frame)));
                        unicornFx.SetResonance(power);
                        Vector3 torso = visualTarget.position + Vector3.up * 1.15f;
                        Vector3 hands = torso + forward * 0.45f;
                        if (frame >= 91f && frame < 139f)
                            unicornFx.Converge(torso, hands, power);
                        FireCue(0, frame >= 20f, () => unicornFx.Play(0));
                        FireCue(1, frame >= 30f, () => unicornFx.MartialImpact(Vector3.Lerp(hands, aim, .65f), forward, false));
                        FireCue(2, frame >= 44f, () => unicornFx.MartialImpact(Vector3.Lerp(hands, aim, .65f), forward, false));
                        FireCue(3, frame >= 61f, () => unicornFx.MartialImpact(Vector3.Lerp(hands, aim, .65f), forward, true));
                        FireCue(4, frame >= 74f, () => unicornFx.Ring(transform.position + Vector3.up * .05f, .2f, 1.6f, UnicornPink, .42f));
                        FireCue(5, frame >= 93f, () => unicornFx.Play(4));
                        FireCue(6, frame >= 139f, () => unicornFx.UltraBeam(hands, aim));
                    }
                    break;
            }
        }

        // =========================================================================
        // 2. STRIKE ROUGE OOTORI — 100% EXACT MATCH TO RougeSkillPresentation.cs
        // =========================================================================
        void StepRougeAuthenticMotion()
        {
            visualTarget.localPosition = baseLocalPos;
            visualTarget.localRotation = baseLocalRot;

            Vector3 delta = activeTarget ? (activeTarget.transform.position - transform.position) : transform.forward * 4f;
            delta.y = 0f;
            Vector3 forward = delta.sqrMagnitude > 0.001f ? delta.normalized : transform.forward;
            Quaternion faceRot = activeTarget ? Quaternion.LookRotation(forward, Vector3.up) : transform.rotation * baseLocalRot;

            if (activeSlot == 1 && activeTarget)
            {
                // Anti-Ship Blade Assault: exact dash to 0.95m in front of target (0..0.45s), double slash, dash home (1.30..1.64s)
                visualTarget.rotation = faceRot;
                float dist = Mathf.Max(0f, delta.magnitude - 0.95f);
                float dash = 0f;
                if (skillElapsed < 0.45f)
                    dash = Mathf.SmoothStep(0f, 1f, skillElapsed / 0.45f);
                else if (skillElapsed < 1.30f)
                    dash = 1f;
                else
                    dash = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((skillElapsed - 1.30f) / 0.34f));
                visualTarget.position += forward * (dist * dash) + Vector3.up * (0.16f * dash);
            }
            else if (activeSlot == 2)
            {
                // Ootori Missile Barrage: EXACT 360-degree mid-air backflip from RougeSkillPresentation.cs!
                float t = Mathf.Clamp01((skillElapsed - 0.16f) / 1.35f);
                Quaternion flip = Quaternion.Euler(-360f * Mathf.SmoothStep(0f, 1f, t), 0f, 0f);
                Vector3 pivot = Vector3.up * (fighter.height * 0.5f);
                visualTarget.localRotation = baseLocalRot * flip;
                visualTarget.localPosition = baseLocalPos + pivot - flip * pivot + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.75f);
            }
            else if (activeTarget)
            {
                visualTarget.rotation = faceRot;
            }
        }

        IEnumerator PlayRougeAuthenticFxRoutine(int slot, DemoFighter target, DemoFighter[] allTargets)
        {
            if (!unicornFx || !fighter) yield break;
            Vector3 aim = target ? target.AimPoint : (transform.position + transform.forward * 4f + Vector3.up * 1.1f);

            if (slot == 0)
            {
                // Slot 0: V-Fin Pulse — GREEN head charge (0.31s) + 3 rapid GREEN beams + GREEN impact bursts!
                Vector3 head = transform.position + Vector3.up * 1.82f + visualTarget.forward * 0.15f;
                unicornFx.Ring(head, .04f, .32f, RougeGreen, .31f);
                yield return new WaitForSeconds(0.31f);
                for (int i = 0; i < 3; i++)
                {
                    if (!fighter) yield break;
                    Vector3 curHead = transform.position + Vector3.up * 1.82f + visualTarget.forward * 0.18f;
                    Vector3 curAim = target ? target.AimPoint : aim;
                    unicornFx.PrismStrike(curHead, curAim, RougeGreen, .11f);
                    unicornFx.Impact(curAim, .42f, RougeGreen, false);
                    unicornFx.Play(1);
                    if (i < 2) yield return new WaitForSeconds(0.24f);
                }
            }
            else if (slot == 1)
            {
                // Slot 1: Anti-Ship Blade Assault — 2 sweeping PINK saber arcs at target!
                yield return new WaitForSeconds(0.57f);
                if (!fighter) yield break;
                Vector3 curAim = target ? target.AimPoint : aim;
                Vector3 right = visualTarget.right;
                unicornFx.EnemySlash(curAim - right * 0.9f, curAim + right * 0.95f + Vector3.up * 0.45f, -right);
                unicornFx.Impact(curAim, .55f, RougePink, false);
                yield return new WaitForSeconds(0.45f);
                if (!fighter) yield break;
                curAim = target ? target.AimPoint : aim;
                unicornFx.EnemySlash(curAim + right * 0.9f, curAim - right * 0.95f - Vector3.up * 0.25f, right);
                unicornFx.Impact(curAim, .68f, RougePink, true);
            }
            else if (slot == 2)
            {
                // Slot 2: Ootori Missile Barrage — 3 volleys of curving GOLD missiles!
                yield return new WaitForSeconds(0.48f);
                var targets = CollectLiveTargets(target, allTargets);
                for (int volley = 0; volley < 3; volley++)
                {
                    if (!fighter) yield break;
                    unicornFx.Play(1);
                    for (int i = 0; i < targets.Count; i++)
                    {
                        var victim = targets[i];
                        if (!victim) continue;
                        Vector3 pod = visualTarget.position + Vector3.up * 1.45f + visualTarget.right * ((volley - 1) * 0.45f);
                        StartCoroutine(FireRougeMissileShell(pod, victim.AimPoint, 0.42f));
                    }
                    yield return new WaitForSeconds(0.19f);
                }
            }
            else
            {
                // Slot 3: Full Armament Burst — 4 PINK/GOLD core rings + GOLD railgun + 4 PINK beams + GOLD missiles!
                unicornFx.Play(4);
                for (int i = 0; i < 4; i++)
                {
                    if (!fighter) yield break;
                    Vector3 core = visualTarget.position + Vector3.up * 1.15f;
                    unicornFx.Ring(core, .18f, .45f + i * .18f, RougePink, .45f);
                    unicornFx.Impact(core, .24f + i * .06f, RougeGold, false);
                    yield return new WaitForSeconds(0.26f);
                }
                yield return new WaitForSeconds(0.18f);
                if (!fighter) yield break;
                Vector3 curAim = target ? target.AimPoint : aim;
                unicornFx.PrismStrike(fighter.MuzzlePoint, curAim, RougeGold, .18f);
                unicornFx.Impact(curAim, .65f, RougeGold, false);
                unicornFx.Play(2);
                yield return new WaitForSeconds(0.18f);
                for (int tick = 0; tick < 4; tick++)
                {
                    if (!fighter) yield break;
                    curAim = target ? target.AimPoint : aim;
                    unicornFx.PrismStrike(fighter.MuzzlePoint, curAim, RougePink, .28f);
                    unicornFx.Impact(curAim, tick == 3 ? 1.15f : .55f, RougePink, tick == 3);
                    unicornFx.Play(tick == 3 ? 3 : 2);
                    if (tick == 3)
                    {
                        foreach (var v in CollectLiveTargets(target, allTargets))
                            if (v) StartCoroutine(FireRougeMissileShell(visualTarget.position + Vector3.up * 1.4f, v.AimPoint, 0.36f));
                    }
                    yield return new WaitForSeconds(0.24f);
                }
            }
        }

        IEnumerator FireRougeMissileShell(Vector3 start, Vector3 end, float flight)
        {
            if (!unicornFx) yield break;
            float elapsed = 0f;
            unicornFx.EnemyShell(start, end, flight, () => elapsed);
            while (elapsed < flight)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
            if (unicornFx) unicornFx.Impact(end, .52f, RougeGold, false);
        }

        // =========================================================================
        // 3. EXTREME GUNDAM (ONEX) — 100% EXACT MATCH TO ExtremeBattle.cs
        // =========================================================================
        void StepExtremeAuthenticSkill(float norm)
        {
            visualTarget.localPosition = baseLocalPos;
            visualTarget.localRotation = baseLocalRot;

            Vector3 delta = activeTarget ? (activeTarget.transform.position - transform.position) : transform.forward * 4f;
            delta.y = 0f;
            Vector3 forward = delta.sqrMagnitude > 0.001f ? delta.normalized : transform.forward;
            if (activeTarget)
                visualTarget.rotation = Quaternion.LookRotation(forward, Vector3.up) * baseLocalRot;

            Vector3 lHand = leftHand ? leftHand.position : (transform.position + Vector3.up * 1.25f - visualTarget.right * 0.35f + forward * 0.35f);
            Vector3 rHand = rightHand ? rightHand.position : (transform.position + Vector3.up * 1.25f + visualTarget.right * 0.35f + forward * 0.35f);
            Vector3 handsCenter = (lHand + rHand) * 0.5f;
            Vector3 primaryAim = activeTarget ? activeTarget.AimPoint : (transform.position + forward * 4f + Vector3.up * 1.1f);
            Vector3[] liveAims = CollectLiveAims(activeTarget, activeAllTargets, primaryAim);

            if (!extremeFx) return;

            switch (activeSlot)
            {
                case 0: // EXA Pulse — exact right-hand Cyan beam at 48%
                    FireCue(0, norm >= 0.48f, () =>
                    {
                        extremeFx.Beam(rHand, primaryAim, ExtremeCyan, .11f, .25f);
                        if (unicornFx) { unicornFx.Impact(primaryAim, .45f, ExtremeCyan, false); unicornFx.Play(2); }
                    });
                    break;

                case 1: // Resonance Guard — exact Cyan hexagon Aegis shield + ground ring + sound!
                    FireCue(0, norm >= 0.40f, () =>
                    {
                        extremeFx.Guard(handsCenter + forward * .14f, forward);
                        if (unicornFx) { unicornFx.Ring(transform.position, .2f, 1.15f, ExtremeCyan, .65f); unicornFx.Play(5); }
                    });
                    break;

                case 2: // Prism Crossfire — exact HandVolley (Cyan+Violet hand rings + heavy Cyan volley beams!)
                    FireCue(0, norm >= 0.48f, () =>
                    {
                        extremeFx.HandVolley(lHand, rHand, liveAims);
                        if (unicornFx)
                        {
                            foreach (var a in liveAims) unicornFx.Impact(a, .55f, ExtremeCyan, true);
                            unicornFx.Play(2);
                        }
                    });
                    break;

                case 3: // EXA Full Burst — exact Gather + 3 Fist Punch Rings + HandVolley + CrossedLasers + Sky Violet Beams!
                    float charge = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.10f, .50f, norm))
                                 * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.50f, .55f, norm)));
                    if (norm < 0.52f) extremeFx.Gather(handsCenter, charge);

                    FireCue(0, norm >= 0.18f, () => { extremeFx.Punch(0, rHand, forward); if (unicornFx) unicornFx.Play(1); });
                    FireCue(1, norm >= 0.32f, () => { extremeFx.Punch(1, lHand, forward); if (unicornFx) unicornFx.Play(1); });
                    FireCue(2, norm >= 0.44f, () => { extremeFx.Punch(2, rHand, forward); if (unicornFx) unicornFx.Play(1); });
                    FireCue(3, norm >= 0.52f, () =>
                    {
                        extremeFx.HandVolley(lHand, rHand, liveAims);
                        var origins = new Vector3[liveAims.Length];
                        for (int i = 0; i < origins.Length; i++) origins[i] = handsCenter;
                        extremeFx.CrossedLasers(origins, liveAims);
                        if (unicornFx)
                        {
                            foreach (var a in liveAims) unicornFx.Impact(a, .55f, ExtremeCyan, true);
                            unicornFx.Play(2);
                        }
                    });
                    FireCue(4, norm >= 0.78f, () =>
                    {
                        extremeFx.DischargeRings();
                        var skyOrigins = new Vector3[liveAims.Length];
                        for (int i = 0; i < liveAims.Length; i++)
                        {
                            Vector3 aim = liveAims[i];
                            Vector3 skyOrigin = aim + Vector3.up * 3.2f;
                            skyOrigins[i] = skyOrigin;
                            extremeFx.Beam(skyOrigin, aim, ExtremeViolet, .48f, .52f);
                            for (int side = -1; side <= 1; side += 2)
                            {
                                Vector3 emitter = skyOrigin + Vector3.right * side * .74f + Vector3.up * .55f;
                                extremeFx.ChargeRing(emitter, aim - emitter);
                                extremeFx.Beam(emitter, aim, side < 0 ? ExtremeViolet : ExtremeCyan, .12f, .32f);
                            }
                            if (unicornFx) unicornFx.Impact(aim, 1.35f, ExtremeGold, true);
                        }
                        extremeFx.CrossedLasers(skyOrigins, liveAims);
                        if (unicornFx) unicornFx.Play(4);
                    });
                    break;
            }
        }

        void FireCue(int bit, bool ready, System.Action action)
        {
            int flag = 1 << bit;
            if (!ready || (cueMask & flag) != 0) return;
            cueMask |= flag;
            action?.Invoke();
        }

        static List<DemoFighter> CollectLiveTargets(DemoFighter primary, DemoFighter[] all)
        {
            var list = new List<DemoFighter>();
            if (all != null)
            {
                foreach (var f in all)
                    if (f && f.IsAlive && !list.Contains(f)) list.Add(f);
            }
            if (list.Count == 0 && primary) list.Add(primary);
            return list;
        }

        static Vector3[] CollectLiveAims(DemoFighter primary, DemoFighter[] all, Vector3 fallback)
        {
            var targets = CollectLiveTargets(primary, all);
            if (targets.Count == 0) return new[] { fallback };
            var aims = new Vector3[targets.Count];
            for (int i = 0; i < targets.Count; i++) aims[i] = targets[i].AimPoint;
            return aims;
        }

        static float SmoothStep(float x) => x * x * (3f - 2f * x);

        static float Pulse(float frame, float start, float peak, float end)
        {
            return SmoothStep(Mathf.InverseLerp(start, peak, frame)) * (1f - SmoothStep(Mathf.InverseLerp(peak, end, frame)));
        }

        void OnDestroy()
        {
            graphReady = false;
            if (graph.IsValid()) graph.Destroy();
        }
    }
}
