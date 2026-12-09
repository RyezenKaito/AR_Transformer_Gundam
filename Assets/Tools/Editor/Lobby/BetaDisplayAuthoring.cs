using System;
using System.IO;
using System.Linq;
using System.Reflection;
using GundamGame;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace GundamLobby.Editor
{
    public static class BetaDisplayAuthoring
    {
        public const string Pc="Assets/Settings/URP-PC-High.asset", Mobile="Assets/Settings/URP-Mobile-Balanced.asset";
        static UniversalRenderPipelineAsset Pipeline(string path,int samples,int shadow)
        {
            var existing=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if(!existing)
            {
                var original=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                if(!original)throw new InvalidOperationException("An active URP pipeline is required.");
                existing=UnityEngine.Object.Instantiate(original);AssetDatabase.CreateAsset(existing,path);
            }
            existing.renderScale=1;existing.msaaSampleCount=samples;existing.mainLightShadowmapResolution=shadow;
            EditorUtility.SetDirty(existing);return existing;
        }
        [MenuItem("Gundam/Beta/M1 Configure Native Display")]
        public static void Apply()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play Mode first.");
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(scene.isDirty)throw new InvalidOperationException("Save open scene changes first.");
            var pc=Pipeline(Pc,4,2048);var mobile=Pipeline(Mobile,2,1024);
            var quality=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            var levels=quality.FindProperty("m_QualitySettings");
            for(int i=0;i<levels.arraySize;i++)
            {
                var level=levels.GetArrayElementAtIndex(i);
                level.FindPropertyRelative("customRenderPipeline").objectReferenceValue=i>=2?pc:mobile;
                level.FindPropertyRelative("antiAliasing").intValue=i>=2?4:2;
                if(i==1)level.FindPropertyRelative("name").stringValue="Mobile Balanced";
                if(i==2)level.FindPropertyRelative("name").stringValue="PC High";
            }
            quality.ApplyModifiedPropertiesWithoutUndo();
            GraphicsSettings.defaultRenderPipeline=pc;QualitySettings.SetQualityLevel(Application.isMobilePlatform?1:2,true);
            PlayerSettings.defaultScreenWidth=1920;PlayerSettings.defaultScreenHeight=1080;
            PlayerSettings.fullScreenMode=FullScreenMode.FullScreenWindow;PlayerSettings.runInBackground=true;
            foreach(var canvas in UnityEngine.Object.FindObjectsByType<CanvasScaler>(FindObjectsInactive.Include))
            {UiCanvasScalerHelper.Fit16x9(canvas);EditorUtility.SetDirty(canvas);}
            var rt=AssetDatabase.LoadAssetAtPath<RenderTexture>("Assets/Game/Features/MainMenu/Lobby/Inventory/InventoryPreview.renderTexture");
            if(rt){rt.Release();rt.antiAliasing=4;rt.bindTextureMS=false;EditorUtility.SetDirty(rt);}
            foreach(var camera in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))if(camera.targetTexture&&camera.targetTexture.antiAliasing>1){camera.allowMSAA=true;EditorUtility.SetDirty(camera);}
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            ResetGameView();
            Directory.CreateDirectory("Docs/Reports/Beta");
            File.WriteAllText("Docs/Reports/Beta/M1_Display.txt","PC: native 1.0 / 4x MSAA / 2048 shadows. Mobile: native 1.0 / 2x MSAA / 1024 shadows. 1920x1080 Borderless. Preview RT 4x MSAA, bindMS false.\n");
        }
        [MenuItem("Gundam/Display/Reset Editor GameView To 1.0x")]
        public static void ResetGameView()
        {
            var type=typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView");
            var view=EditorWindow.GetWindow(type);
            var sizesType=typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameViewSizes");
            var groupType=typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameViewSizeGroupType");
            if(sizesType!=null&&groupType!=null)
            {
                var singleton=typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
                var sizes=singleton.GetProperty("instance",BindingFlags.Public|BindingFlags.Static|BindingFlags.FlattenHierarchy).GetValue(null);
                var group=sizesType.GetMethod("GetGroup").Invoke(sizes,new[]{Enum.Parse(groupType,"Standalone")});
                var getSize=group.GetType().GetMethod("GetGameViewSize");int selected=-1;
                int count=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null);
                for(int i=0;i<count;i++)
                {
                    var size=getSize.Invoke(group,new object[]{i});var sizeType=size.GetType();
                    if((int)sizeType.GetProperty("width").GetValue(size)==1920&&(int)sizeType.GetProperty("height").GetValue(size)==1080){selected=i;break;}
                }
                if(selected<0)
                {
                    var sizeType=typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameViewSize");
                    var sizeKind=typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameViewSizeType");
                    var size=Activator.CreateInstance(sizeType,Enum.Parse(sizeKind,"FixedResolution"),1920,1080,"Beta Full HD");
                    group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});selected=count;
                }
                type.GetProperty("selectedSizeIndex",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance)?.SetValue(view,selected);
            }
            var serialized=new SerializedObject(view);
            var low=serialized.FindProperty("m_LowResolutionForAspectRatios");
            if(low!=null)
            {
                if(low.isArray)for(int i=0;i<low.arraySize;i++){var value=low.GetArrayElementAtIndex(i);if(value.propertyType==SerializedPropertyType.Boolean)value.boolValue=false;else if(value.propertyType==SerializedPropertyType.Integer)value.intValue=0;}
                else if(low.propertyType==SerializedPropertyType.Boolean)low.boolValue=false;
            }
            var scale=serialized.FindProperty("m_ZoomArea.m_Scale");if(scale!=null)scale.vector2Value=Vector2.one;
            serialized.ApplyModifiedPropertiesWithoutUndo();view.Repaint();
        }
    }
}
