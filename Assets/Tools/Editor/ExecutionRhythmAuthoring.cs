using System;
using System.IO;
using GundamGame.Combat.Rhythm;
using UnityEditor;
using UnityEngine;

public static class ExecutionRhythmAuthoring
{
    public const string Root="Assets/Game/Features/Combat/Rhythm";
    public const string SettingsPath=Root+"/Resources/ExecutionRhythm/Settings.asset";
    public const string PrefabPath=Root+"/UI/ExecutionRhythmPanel.prefab";
    [MenuItem("Gundam/Combat/Execution Rhythm/Rebuild UI Prefab")]
    public static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play Mode first.");
        Directory.CreateDirectory(Root+"/UI");Directory.CreateDirectory(Root+"/Resources/ExecutionRhythm");AssetDatabase.Refresh();
        var settings=AssetDatabase.LoadAssetAtPath<ExecutionRhythmSettings>(SettingsPath);
        if(!settings){settings=ScriptableObject.CreateInstance<ExecutionRhythmSettings>();AssetDatabase.CreateAsset(settings,SettingsPath);}
        var view=ExecutionRhythmPanel.Create(null);
        try{settings.panelPrefab=PrefabUtility.SaveAsPrefabAsset(view.gameObject,PrefabPath).GetComponent<ExecutionRhythmPanel>();}
        finally{UnityEngine.Object.DestroyImmediate(view.gameObject);}
        EditorUtility.SetDirty(settings);AssetDatabase.SaveAssets();
        Debug.Log("EXECUTION_RHYTHM_UI_AUTHORED: shared editable 4-lane cockpit and central settings.");
    }
}
