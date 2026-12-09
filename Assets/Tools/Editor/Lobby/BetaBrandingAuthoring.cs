using System;
using System.IO;
using GundamGame.CombatDemo;
using UnityEditor;
using UnityEngine;

namespace GundamLobby.Editor
{
    public static class BetaBrandingAuthoring
    {
        [MenuItem("Gundam/Beta/M8 Apply Product Branding")]
        public static void Apply()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play Mode first.");
            PlayerSettings.companyName="AR Transformer Team";PlayerSettings.productName="AR Transformer Gundam";
            PlayerSettings.bundleVersion="0.9.0-beta.1";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android,"com.kaito.artransformergundam");
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone,"com.kaito.artransformergundam");
            var roster=AssetDatabase.LoadAssetAtPath<StrikerCatalog>("Assets/Game/Features/MainMenu/Lobby/EnglishMigration/PlayableRoster.asset");
            if(roster&&roster.units.Length>0&&roster.units[0].CardPortrait)
            {
                string path="Assets/Game/Shared/UI/Branding/AppIcon.png";Directory.CreateDirectory(Path.GetDirectoryName(path));
                var sprite=roster.units[0].CardPortrait;var source=sprite.texture;
                var temp=RenderTexture.GetTemporary(512,512,0);var active=RenderTexture.active;
                try
                {
                    Graphics.Blit(source,temp);RenderTexture.active=temp;
                    var texture=new Texture2D(512,512,TextureFormat.RGBA32,false);texture.ReadPixels(new Rect(0,0,512,512),0,0);texture.Apply();
                    File.WriteAllBytes(path,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);
                }
                finally{RenderTexture.active=active;RenderTexture.ReleaseTemporary(temp);}
                AssetDatabase.ImportAsset(path);var icon=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown,new[]{icon});
            }
            AssetDatabase.SaveAssets();
        }
    }
}
