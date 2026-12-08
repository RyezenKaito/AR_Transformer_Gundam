using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace GundamGame.CombatDemo
{
    /// <summary>
    /// Drives authentic idle hovering/breathing motion on remote PvP/Co-op Gundams
    /// (reusing each Gundam's real imported Idle clip + smooth zero-gravity float).
    /// Automatically pauses during remote attack lunges or after KO.
    /// </summary>
    public sealed class MechaIdleMotion : MonoBehaviour
    {
        public DemoFighter fighter;
        public Transform visualTarget;
        public GameObject sampleTarget;
        public AnimationClip idleClip;
        public bool usePlayableAnimator;
        public float hoverAmplitude = 0.11f;
        public float hoverSpeed = 2.0f;
        public float swayDegrees = 2.0f;

        PlayableGraph graph;
        AnimationClipPlayable clipPlayable;
        bool graphReady;
        Vector3 baseLocalPos;
        Quaternion baseLocalRot;
        bool baseCaptured;
        float clock;
        float phaseOffset;

        void Awake()
        {
            phaseOffset = Random.Range(0f, Mathf.PI * 2f);
        }

        void Start()
        {
            if (!fighter) fighter = GetComponent<DemoFighter>();
            if (!visualTarget) visualTarget = fighter && fighter.visual ? fighter.visual : transform;
            if (!sampleTarget) sampleTarget = visualTarget ? visualTarget.gameObject : gameObject;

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
            if (!usePlayableAnimator || !idleClip || !sampleTarget) return;
            var rig = sampleTarget.GetComponentInChildren<Animator>(true);
            if (!rig) return;
            rig.enabled = true;
            rig.applyRootMotion = false;
            rig.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create("Online Gundam Idle Rig");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            clipPlayable = AnimationClipPlayable.Create(graph, idleClip);
            clipPlayable.SetSpeed(0);
            AnimationPlayableOutput.Create(graph, "Idle", rig).SetSourcePlayable(clipPlayable);
            graph.Play();
            graphReady = true;
        }

        void LateUpdate()
        {
            if (!fighter || !fighter.IsAlive || fighter.IsRemoteAttacking) return;
            if (!visualTarget) return;
            CaptureBase();

            clock += Time.deltaTime;
            float t = clock + phaseOffset;

            if (idleClip)
            {
                float clipTime = idleClip.length > 0.001f ? Mathf.Repeat(clock, idleClip.length) : 0f;
                if (graphReady && graph.IsValid())
                {
                    clipPlayable.SetTime(clipTime);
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
