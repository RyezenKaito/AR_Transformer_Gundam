using GundamGame;
using UnityEditor;
namespace GundamLobby.Editor
{
    [InitializeOnLoad] static class BetaLocalizationBootstrap
    {
        static BetaLocalizationBootstrap(){EditorApplication.delayCall+=()=>{if(!EditorApplication.isCompiling)LocalizationManager.Preload();};}
    }
}
