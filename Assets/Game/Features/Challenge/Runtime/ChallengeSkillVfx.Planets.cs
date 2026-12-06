using UnityEngine;
using GundamGame.CombatDemo;
namespace GundamGame.Challenge
{
 public sealed partial class ChallengeSkillVfx
 {
  Material[] rainbow;
  void DisposePlanet(){if(rainbow!=null)foreach(var m in rainbow)if(m)Destroy(m);}
  void PlanetCue(EnemyProfile.Cue cue,int hit)
  {
   Vector3 target=boss.Target.AimPoint,ground=boss.Target.transform.position+Vector3.up*.04f;
   Vector3 palm=boss.rightHand?boss.rightHand.position:boss.fighter.AimPoint,center=boss.fighter.AimPoint;
   var style=boss.definition.visualStyle;
   if((style==ChallengeVisualStyle.FullArmorSalvo||style==ChallengeVisualStyle.JusticeAssault&&(boss.SkillIndex==0||boss.SkillIndex==3))&&boss.rifleMuzzle)palm=boss.rifleMuzzle.position;
   if(cue==EnemyProfile.Cue.Warn)
   {
    Ring(ground,boss.SkillIndex==3?1.5f:.8f,blue,boss.FirstHitTime);
    if(style==ChallengeVisualStyle.BurningMartial){Ring(center,.6f,cyan,boss.FirstHitTime,true);if(boss.SkillIndex>=2)for(int i=0;i<8;i++)Line(boss.transform.position+boss.transform.right*(i-4)*.15f,center+Vector3.up*1.1f+boss.transform.right*(i-4)*.12f,blue,.025f,boss.FirstHitTime);}
    else {Line(palm,target,blue,.012f,boss.FirstHitTime);Ring(palm,.23f,cyan,boss.FirstHitTime,true);}
    if(style==ChallengeVisualStyle.FullArmorSalvo&&boss.SkillIndex==2)foreach(var shield in boss.shieldNodes)Sigil(shield.position,.7f,6,boss.Duration,true,35);
   }
   if(cue==EnemyProfile.Cue.Fire)
   {
    if(style==ChallengeVisualStyle.BurningMartial)
    {
     Vector3 source=boss.SkillIndex==1?(hit==0?boss.rightFoot.position:boss.leftFoot.position):palm;
     Ring(source,.30f,pale,.22f,true);Line(source,target,cyan,.085f,.18f);
     if(boss.SkillIndex==3)
     {
      Vector3 dir=(target-center).normalized,right=Vector3.Cross(Vector3.up,dir).normalized;
      for(int i=0;i<9;i++){float span=(i-4)*.23f;Vector3 wing=center+right*span+Vector3.up*(.65f-Mathf.Abs(span)*.25f);Line(wing,target+right*span*.25f,cyan,.08f,.4f);Line(wing,wing-right*Mathf.Sign(span)*.4f-dir*.6f,pale,.035f,.4f);}
      Sigil(center,.9f,8,.4f,true,80,dir);
     }
    }
    else if(style==ChallengeVisualStyle.JusticeAssault)
    {
     if(boss.SkillIndex==1&&hit==0){Vector3 source=boss.backpack?boss.backpack.position:center;for(int i=-1;i<=1;i++)Line(source+boss.transform.right*i*.22f,target+Vector3.up*i*.12f,cyan,.07f,.23f);}
     else if(boss.Skill.melee&&boss.SkillIndex!=3){for(int i=0;i<2;i++){Vector3 hand=i==0?boss.rightHand.position:boss.leftHand.position;Line(hand,target,pale,.05f,.18f);Line(target-boss.transform.right*.7f+Vector3.up*(i==0?.6f:-.6f),target+boss.transform.right*.7f-Vector3.up*(i==0?.6f:-.6f),cyan,.075f,.2f);}}
     else {int count=boss.SkillIndex==3?9:1;for(int i=0;i<count;i++){Vector3 source=palm+boss.transform.right*(i-count/2)*.10f;Line(source,target+Vector3.up*((i%3)-1)*.18f,cyan,.07f,.25f);}}
    }
    else
    {
     if(boss.SkillIndex==1)
     {
      for(int i=0;i<4;i++)Rocket((boss.heavyMuzzles.Length>0?boss.heavyMuzzles[i%boss.heavyMuzzles.Length].position:center+Vector3.up*.4f)+boss.transform.right*(i-1.5f)*.08f,target+boss.transform.right*(i-1.5f)*.25f,.30f);
     }
     else if(boss.SkillIndex==2){foreach(var shield in boss.shieldNodes){Line(shield.position,target,cyan,.08f,.22f);Ring(shield.position,.6f,pale,.3f,true);}}
     else
     {
      int count=boss.SkillIndex==3?15:3;if(rainbow==null){rainbow=new Material[5];for(int i=0;i<5;i++){rainbow[i]=new Material(Shader.Find("Universal Render Pipeline/Unlit"));rainbow[i].color=Color.HSVToRGB(i/5f,.6f,1);}}
      for(int i=0;i<count;i++){Vector3 source=boss.SkillIndex==3?(i%3==0&&boss.heavyMuzzles.Length>0?boss.heavyMuzzles[i%boss.heavyMuzzles.Length].position:i%3==1&&boss.shieldNodes.Length>0?boss.shieldNodes[i%boss.shieldNodes.Length].position:palm):palm+boss.transform.right*((i%3)-1)*.08f;Line(source,target+boss.transform.right*((i%3)-1)*.20f,boss.SkillIndex==3?rainbow[i%5]:cyan,.07f,.26f);}
      if(boss.SkillIndex==3){Sigil(center,1.8f,12,.55f,true,70);Ring(ground,1.8f,pale,.45f);}
     }
    }
   }
   if(cue==EnemyProfile.Cue.Hit)
   {
    Ring(target,boss.SkillIndex==3?1:.4f,pale,.25f,true);Sigil(ground,boss.SkillIndex==3?1.6f:.7f,6,.4f,false,60);
    for(int i=0;i<(boss.SkillIndex==3?18:8);i++)Line(target,target+Random.onUnitSphere*(boss.SkillIndex==3?1.2f:.55f),i%2==0?pale:cyan,.025f,.2f);
   }
  }
  void Rocket(Vector3 start,Vector3 target,float life)
  {
   var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);go.name="Hyper Bazooka projectile";Destroy(go.GetComponent<Collider>());go.transform.position=start;go.transform.localScale=Vector3.one*.14f;go.GetComponent<Renderer>().sharedMaterial=pale;
   var trail=go.AddComponent<TrailRenderer>();trail.sharedMaterial=cyan;trail.time=.15f;trail.startWidth=.08f;trail.endWidth=0;go.AddComponent<ChallengeProjectileMotion>().Configure(start,target,life);effects.Add((go,Time.time+life+.05f));
  }
 }
}
