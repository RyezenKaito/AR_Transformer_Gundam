using System;
using UnityEngine;

namespace GundamGame
{
    [CreateAssetMenu(menuName="Gundam/Audio Catalog")]
    public sealed class AudioCatalog : ScriptableObject
    {
        [Serializable] public sealed class Entry {public string id,group;public AudioClip clip;public bool loop;}
        public Entry[] clips=Array.Empty<Entry>();
    }
}
