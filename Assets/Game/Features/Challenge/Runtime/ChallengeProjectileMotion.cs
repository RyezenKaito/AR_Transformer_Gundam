using UnityEngine;
namespace GundamGame.Challenge
{
 public sealed class ChallengeProjectileMotion:MonoBehaviour
 {
  Vector3 from,to;float start,duration;
  public void Configure(Vector3 a,Vector3 b,float seconds){from=a;to=b;start=Time.time;duration=seconds;}
  void Update(){float t=Mathf.Clamp01((Time.time-start)/Mathf.Max(.01f,duration));transform.position=Vector3.Lerp(from,to,t)+Vector3.up*Mathf.Sin(t*Mathf.PI)*.65f;}
 }
}
