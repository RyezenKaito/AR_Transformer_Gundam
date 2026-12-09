using UnityEngine;

namespace GundamGame.CombatDemo
{
    public sealed class ExtremeAnimationEvents : MonoBehaviour
    {
        public ExtremeBattle owner;
        public void OnExtremeCue(int id){if(owner)owner.ResolveAnimationCue(id);}
    }
}
