using System;
using UnityEngine;
namespace GundamGame.Challenge
{
 public sealed partial class ChallengeBossController
 {
  public Transform backpack,weaponBone,rightFoot,leftFoot;
  public LineRenderer[] heldBlades=Array.Empty<LineRenderer>();
  public Transform[] heavyMuzzles=Array.Empty<Transform>();
  public Transform[] shieldNodes=Array.Empty<Transform>();
  public Vector3 weaponGripPosition;public Quaternion weaponGripRotation=Quaternion.identity;
  public bool DefenseGuard{get;private set;}
  bool breakBurstGranted;Vector3 packHome,weaponHome;Quaternion packRotation,weaponRotation;
  Vector3[] shieldHomes;Quaternion[] shieldRotations;
  void CaptureEquipment(){shieldNodes??=Array.Empty<Transform>();heldBlades??=Array.Empty<LineRenderer>();if(backpack){packHome=backpack.localPosition;packRotation=backpack.localRotation;}if(weaponBone){weaponHome=weaponBone.localPosition;weaponRotation=weaponBone.localRotation;}shieldHomes=Array.ConvertAll(shieldNodes,s=>s.localPosition);shieldRotations=Array.ConvertAll(shieldNodes,s=>s.localRotation);}
  void ClearDefenseGuard(){if(DefenseGuard&&fighter&&definition)fighter.defense=definition.defense;DefenseGuard=false;}
  void RestoreEquipment(){if(backpack)backpack.SetLocalPositionAndRotation(packHome,packRotation);if(weaponBone)weaponBone.SetLocalPositionAndRotation(weaponHome,weaponRotation);if(shieldHomes!=null)for(int i=0;i<shieldNodes.Length;i++)if(shieldNodes[i])shieldNodes[i].SetLocalPositionAndRotation(shieldHomes[i],shieldRotations[i]);}
  void PoseEquipment(float time,float recovery)
  {
   if(definition.visualStyle==ChallengeVisualStyle.JusticeAssault)
   {
    if(backpack){backpack.SetLocalPositionAndRotation(packHome,packRotation);if(SkillIndex==1){float t=Mathf.Clamp01(time/Mathf.Max(.1f,Duration-Skill.recovery));float arc=Mathf.Sin(t*Mathf.PI)*(1-recovery);backpack.position+=transform.forward*(arc*2.4f)+Vector3.up*(arc*1.1f);backpack.rotation*=Quaternion.Euler(0,25*arc,0);}}
    if(weaponBone&&rightHand){if(SkillIndex==0||SkillIndex==3){weaponBone.SetPositionAndRotation(rightHand.TransformPoint(weaponGripPosition),rightHand.rotation*weaponGripRotation);if(Target&&rifleMuzzle&&rifleMuzzle!=rightHand){var aim=Quaternion.FromToRotation(rifleMuzzle.position-rightHand.position,Target.AimPoint-rightHand.position);weaponBone.position=rightHand.position+aim*(weaponBone.position-rightHand.position);weaponBone.rotation=aim*weaponBone.rotation;}}else weaponBone.SetLocalPositionAndRotation(weaponHome,weaponRotation);}
   }
   if(definition.visualStyle==ChallengeVisualStyle.FullArmorSalvo&&(SkillIndex==2||SkillIndex==3))OrbitShields(time);
  }
  void OrbitShields(float time){for(int i=0;i<shieldNodes.Length;i++)if(shieldNodes[i]){float a=time*1.8f+i*Mathf.PI*2/Mathf.Max(1,shieldNodes.Length);shieldNodes[i].position=fighter.AimPoint+transform.right*Mathf.Cos(a)*1.25f+transform.forward*Mathf.Sin(a)*1.25f+Vector3.up*Mathf.Sin(a*2)*.25f;shieldNodes[i].rotation=Quaternion.LookRotation((shieldNodes[i].position-fighter.AimPoint).normalized);}}
  void LateUpdate(){if(DefenseGuard&&!actionRunning&&!ClashActive)OrbitShields(Time.time);for(int i=0;i<heldBlades.Length;i++){var l=heldBlades[i];if(!l)continue;l.enabled=actionRunning&&Skill.melee&&!ClashActive;if(l.enabled){var hand=i==0?rightHand:leftHand;Vector3 dir=(transform.forward+Vector3.up*.55f+transform.right*Mathf.Sin(Time.time*8+i)*.35f).normalized;l.SetPosition(0,hand.position);l.SetPosition(1,hand.position+dir*1.4f);}}}
  void PosePlanet(float time,float charge,float recovery,float swing)
  {
   float h=1-recovery;
   void R(Transform joint,float x,float y=0,float z=0){if(!joint)return;int i=Array.IndexOf(joints,joint);joint.localRotation=jointRest[i]*Quaternion.Euler(new Vector3(x,y,z)*h);}
   if(definition.visualStyle==ChallengeVisualStyle.BurningMartial)
   {
    R(leftArm,50*charge,0,-12*charge);R(leftElbow,60*charge);
    if(SkillIndex==0){R(rightArm,65*charge+30*swing);R(rightElbow,70*charge*(1-swing));R(torso,8*swing,-20*charge+40*swing);}
    if(SkillIndex==1){R(rightArm,55*charge);R(rightElbow,65*charge);float s1=Mathf.Sin(Mathf.PI*Mathf.Clamp01((time-Skill.hitTimes[0]+.18f)/.38f)),s2=Mathf.Sin(Mathf.PI*Mathf.Clamp01((time-Skill.hitTimes[1]+.18f)/.38f));R(rightLeg,90*s1,15*s1,15*s1);R(leftLeg,85*s2,-20*s2,-15*s2);R(torso,-10*(s1+s2),35*s1-35*s2);}
    if(SkillIndex==2){R(rightArm,100*charge-15*swing);R(rightElbow,80*charge*(1-swing));R(torso,12*swing,-25*charge+50*swing);}
    if(SkillIndex==3){R(rightArm,95*charge);R(leftArm,85*charge);R(rightElbow,25*charge);R(leftElbow,25*charge);R(torso,15*charge);R(rightLeg,-25*charge);R(leftLeg,20*charge);model.localPosition=modelHome+Vector3.up*.25f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(time/Duration));}
   }
   else if(definition.visualStyle==ChallengeVisualStyle.JusticeAssault)
   {
    if(SkillIndex==0){R(rightArm,-45*charge);R(rightElbow,-25*charge);R(leftArm,-30*charge);R(torso,0,-8*swing);}
    else {R(rightArm,-110*charge+75*swing,0,25*charge);R(leftArm,-85*charge+55*swing,0,-25*charge);R(rightElbow,-45*charge);R(leftElbow,-40*charge);R(torso,SkillIndex==3?8*charge:0,(SkillIndex==2?150:40)*swing);}
   }
   else
   {
    R(rightArm,75*charge+(SkillIndex==3?20*swing:0));R(leftArm,SkillIndex==2?60*charge:65*charge,0,SkillIndex==2?-20*charge:0);R(rightElbow,20*charge);R(leftElbow,25*charge);R(torso,SkillIndex==1?-6*swing:0,6*swing);
    if(SkillIndex==3)model.localPosition=modelHome+Vector3.up*.35f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(time/Duration));
   }
  }
 }
}
