using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GundamLobby.Editor
{
    [InitializeOnLoad]
    public static class TeamWindowsBuild
    {
        const string Pending="TeamIntegration.WindowsBuild",Report="Docs/Reports/TeamIntegration20261208/WindowsBuild.txt";
        public const string Output="Builds/Windows/AR_Transformer_Gundam/AR_Transformer_Gundam.exe";
        static bool building;
        static TeamWindowsBuild(){EditorApplication.update+=Tick;}

        [MenuItem("Gundam/Integration/Build Windows Online Client")]
        public static void Request()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play first.");
            if(EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Resolve compiler errors first.");
            Directory.CreateDirectory(Path.GetDirectoryName(Report));
            File.WriteAllText(Report,"QUEUED: Windows 64-bit client build.\n");
            SessionState.SetBool(Pending,true);
            if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.StandaloneWindows64)
                if(!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone,BuildTarget.StandaloneWindows64))
                {SessionState.SetBool(Pending,false);throw new InvalidOperationException("Windows target switch failed.");}
        }
        static void Tick()
        {
            if(building||!SessionState.GetBool(Pending,false)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.StandaloneWindows64)return;
            SessionState.SetBool(Pending,false);building=true;
            try
            {
                if(EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Windows compilation failed.");
                var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled&&s.path.StartsWith("Assets/Game/Scenes/")).Select(s=>s.path).ToArray();
                if(scenes.Length<9||scenes[0]!=UIIntegrationAuthoring.ScenePath||scenes.Any(s=>!File.Exists(s)))
                    throw new InvalidOperationException("Missing canonical Lobby/Story/Challenge build scenes.");
                Directory.CreateDirectory(Path.GetDirectoryName(Output));
                var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName=Output,target=BuildTarget.StandaloneWindows64,
                    options=BuildOptions.Development});
                var messages=result.steps.SelectMany(s=>s.messages).Where(m=>m.type==LogType.Error||m.type==LogType.Exception).Select(m=>m.content);
                File.WriteAllText(Report,$"RESULT: {result.summary.result}\nOutput: {Output}\nSize: {result.summary.totalSize}\nErrors: {result.summary.totalErrors}\nWarnings: {result.summary.totalWarnings}\nDuration: {result.summary.totalTime}\nScenes:\n"+string.Join("\n",scenes)+"\n"+string.Join("\n",messages));
                if(result.summary.result!=BuildResult.Succeeded)Debug.LogError("Windows client build failed. See "+Report);
            }
            catch(Exception e){File.WriteAllText(Report,"FAIL: "+e);Debug.LogException(e);}
            finally{building=false;}
        }
    }
}
