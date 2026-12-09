using UnityEngine;

namespace GundamGame.Story.Boss
{
    [CreateAssetMenu(menuName="Gundam/Story/Sky Defender Settings")]
    public sealed class SkyDefenderSettings : ScriptableObject
    {
        public int maxHP=15000, maxShield=4000, attack=180, defense=80, speed=132;
        public float phaseOneReduction=.20f,phaseTwoReduction=.30f;
        public int poise=1200,overdrivePoise=1600;
        public float breakStunSeconds=2.5f,brokenDamageBonus=.25f;
        [Header("Turn-based demo balance; character assets remain unchanged")]
        public float playerDamageScale=35f, incomingDamageScale=.24f;
        public float guardReduction=.80f,guardThreshold=600f;
        public int fallbackDepthLayerMask=0;
        public float clashLockout=5f;
        [Header("Audition timing")]
        public float bpm=120,perfectWindow=.060f,greatWindow=.120f,waveDuration=4;
        public float learningRate=.05f;
    }
}
