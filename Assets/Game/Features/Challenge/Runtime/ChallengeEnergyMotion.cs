using UnityEngine;
namespace GundamGame.Challenge
{
    // Geometry remains pooled by the owning presentation lifetime; this only animates its pulse.
    public sealed class ChallengeEnergyMotion:MonoBehaviour
    {
        float started,life,spin;LineRenderer[] lines;
        public void Configure(float seconds,float degrees){started=Time.time;life=seconds;spin=degrees;lines=GetComponentsInChildren<LineRenderer>();}
        void Update(){float t=Mathf.Clamp01((Time.time-started)/Mathf.Max(.01f,life));transform.localScale=Vector3.one*Mathf.Lerp(.82f,1.18f,t);transform.Rotate(0,0,spin*Time.deltaTime,Space.Self);if(lines!=null)foreach(var l in lines)l.widthMultiplier=Mathf.Clamp01((1-t)*6)*Mathf.Clamp01(t*12+.15f);}
    }
}
