using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace GundamGame.CombatDemo
{
    /// <summary>
    /// Drives authentic idle hovering/breathing motion AND real imported skill animations
    /// on remote PvP/Co-op Gundams (Unicorn, Strike Rouge, Extreme Gundam).
    /// </summary>
    public sealed class MechaIdleMotion : MonoBehaviour
    {
        public string unitId = "Unicorn";
        public DemoFighter fighter;
        public Transform visualTarget;
        public GameObject sampleTarget;
        public AnimationClip idleClip;
        public AnimationClip[] skillClips = new AnimationClip[4];
        public GundamLobby.LobbyPreviewAnimation previewAnimation;
        public bool usePlayableAnimator;
        public float hoverAmplitude = 0.11f;
        public float hoverSpeed = 2.0f;
        public float swayDegrees = 2.0f;

        public bool IsPlayingSkill => skillActive;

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
        AnimationClip activeSkillClip;
        AnimationClip savedPreviewIdle;
        Transform skillFaceTarget;
        bool skillMeleeDash;
        float skillElapsed;
        float skillDuration;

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
        /// Plays the remote Gundam's real imported animation clip for skill slot 0..3.
        /// Returns the playback duration in seconds so VFX can synchronize cleanly.
        /// </summary>
        public float PlaySkillAnimation(int slot, Transform faceTarget = null, bool meleeDash = false)
        {
            if (!fighter || !fighter.IsAlive) return 0.9f;
            CaptureBase();
            TryInitPlayable();

            AnimationClip clip = (skillClips != null && slot >= 0 && slot < skillClips.Length) ? skillClips[slot] : null;
            if (!clip && skillClips != null)
            {
                for (int i = 0; i < skillClips.Length; i++)
                    if (skillClips[i]) { clip = skillClips[i]; break; }
            }

            activeSkillClip = clip;
            skillFaceTarget = faceTarget;
            skillMeleeDash = meleeDash;
            skillElapsed = 0f;
            skillDuration = clip && clip.length > 0.1f ? Mathf.Clamp(clip.length, 0.75f, 2.15f) : 1.0f;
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

            return skillDuration;
        }

        void EndSkillAnimation()
        {
            skillActive = false;
            activeSkillClip = null;
            skillFaceTarget = null;
            skillMeleeDash = false;

            if (previewAnimation && savedPreviewIdle)
                previewAnimation.PlayCombatClip(savedPreviewIdle, false);

            if (fighter)
                fighter.IsRemoteAttacking = false;
        }

        void LateUpdate()
        {
            if (!fighter || !fighter.IsAlive)
            {
                if (skillActive) EndSkillAnimation();
                return;
            }
            if (!visualTarget) return;
            CaptureBase();

            clock += Time.deltaTime;

            if (skillActive)
            {
                skillElapsed += Time.deltaTime;
                float norm = Mathf.Clamp01(skillElapsed / Mathf.Max(0.1f, skillDuration));

                if (activeSkillClip)
                {
                    float clipTime = Mathf.Clamp(norm * Mathf.Max(0.01f, activeSkillClip.length - 0.002f), 0f, Mathf.Max(0f, activeSkillClip.length - 0.001f));
                    if (previewAnimation)
                    {
                        previewAnimation.SampleCombatClip(norm);
                    }
                    else if (graphReady && graph.IsValid())
                    {
                        actionBlend = Mathf.MoveTowards(actionBlend, 1f, Time.deltaTime * 12f);
                        if (idleClip && idleClip.length > 0.001f)
                            clipPlayable.SetTime(Mathf.Repeat(clock, idleClip.length));
                        if (actionPlayable.IsValid())
                            actionPlayable.SetTime(clipTime);
                        mixer.SetInputWeight(0, 1f - actionBlend);
                        mixer.SetInputWeight(1, actionBlend);
                        graph.Evaluate(0);
                    }
                    else if (sampleTarget)
                    {
                        activeSkillClip.SampleAnimation(sampleTarget, clipTime);
                    }
                }

                // Dynamic combat stance / melee dash toward target
                float arc = Mathf.Sin(norm * Mathf.PI);
                Vector3 offset = new Vector3(0f, Mathf.Sin((clock + phaseOffset) * hoverSpeed) * (hoverAmplitude * 0.5f), 0f);
                if (skillMeleeDash && skillFaceTarget)
                {
                    Vector3 toTarget = skillFaceTarget.position - transform.position;
                    toTarget.y = 0f;
                    float dist = toTarget.magnitude;
                    if (dist > 0.2f)
                    {
                        Vector3 localDir = transform.InverseTransformDirection(toTarget / dist);
                        offset += localDir * Mathf.Min(1.85f, dist * 0.42f) * arc;
                    }
                }
                visualTarget.localPosition = baseLocalPos + offset;
                visualTarget.localRotation = baseLocalRot * Quaternion.Euler(skillMeleeDash ? arc * 9f : arc * 3.5f, 0f, 0f);

                if (skillElapsed >= skillDuration)
                    EndSkillAnimation();
                return;
            }

            if (fighter.IsRemoteAttacking) return;

            float t = clock + phaseOffset;

            if (idleClip)
            {
                float clipTime = idleClip.length > 0.001f ? Mathf.Repeat(clock, idleClip.length) : 0f;
                if (graphReady && graph.IsValid())
                {
                    actionBlend = Mathf.MoveTowards(actionBlend, 0f, Time.deltaTime * 9f);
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

        void OnDestroy()
        {
            graphReady = false;
            if (graph.IsValid()) graph.Destroy();
        }
    }
}
