using UnityEngine;

namespace GundamGame.Combat.Rhythm
{
    [CreateAssetMenu(menuName="Gundam/Combat/Execution Rhythm Settings")]
    public sealed class ExecutionRhythmSettings : ScriptableObject
    {
        public ExecutionRhythmPanel panelPrefab;
        [Range(-150,150)] public int inputOffsetMilliseconds;
        [Range(0,1)] public float musicVolume=.20f,feedbackVolume=.28f;
        [Range(0,.05f)] public float perfectCameraShake=.018f;
    }
}
