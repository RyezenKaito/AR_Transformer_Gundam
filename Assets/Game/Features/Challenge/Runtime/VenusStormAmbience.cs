using System.Linq;
using UnityEngine;
namespace GundamGame.Challenge
{
    public sealed class VenusStormAmbience:MonoBehaviour
    {
        LineRenderer[] lightning;Transform[] radars;
        void Awake(){lightning=GetComponentsInChildren<LineRenderer>().Where(l=>l.name.StartsWith("Distant lightning")).ToArray();radars=GetComponentsInChildren<Transform>().Where(t=>t.name=="Rotating atmospheric radar").ToArray();}
        void Update(){foreach(var radar in radars)radar.Rotate(0,12*Time.deltaTime,0);for(int i=0;i<lightning.Length;i++){float t=Mathf.Repeat(Time.time+i*2.7f,8.3f);lightning[i].enabled=t<.075f||t>.15f&&t<.22f;}}
    }
}
