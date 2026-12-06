using UnityEngine;

namespace GundamGame.Challenge
{
    [CreateAssetMenu(menuName = "Gundam/Challenge/Selection Theme")]
    public sealed class ChallengeSelectionTheme : ScriptableObject
    {
        [System.Serializable]
        public sealed class Planet
        {
            public Color accent = Color.cyan;
            public Sprite planetArt, bossArt;
            public string tacticalRole;
        }
        public Planet[] planets = new Planet[5];
        public Sprite[] skillGlyphs = new Sprite[4];
        public Planet At(int id) => planets != null && id >= 0 && id < planets.Length ? planets[id] : null;
    }
}
