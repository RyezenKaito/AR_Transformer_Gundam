using System.Collections;
using UnityEngine;
namespace GundamGame.Story.Boss
{
    public sealed class OrbitalStageSetup : MonoBehaviour
    {
        public float farClip=8000;
        IEnumerator Start()
        {
            var stage=GetComponent<StoryBattleController>();
            while(stage&&!stage.ActivePackage)yield return null;
            if(stage&&stage.ActivePackage)stage.ActivePackage.battleCamera.farClipPlane=farClip;
        }
    }
}
