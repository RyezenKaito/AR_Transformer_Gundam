using UnityEngine;using GundamGame.Story;
namespace GundamGame.Challenge
{
 public sealed class PlanetaryArenaSettings:MonoBehaviour
 {
  StoryBattleController controller;
  void Awake(){controller=FindAnyObjectByType<StoryBattleController>();}
  void LateUpdate(){if(controller&&controller.ActivePackage&&controller.ActivePackage.battleCamera)controller.ActivePackage.battleCamera.farClipPlane=1200;}
 }
}
