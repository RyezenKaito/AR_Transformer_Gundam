using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace GundamGame
{
    public static class UiCanvasScalerHelper
    {
        public static void Fit16x9(CanvasScaler scaler)
        {
            if(!scaler)return;
            if(scaler.TryGetComponent<Canvas>(out var canvas)&&canvas.renderMode==RenderMode.WorldSpace)return;
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);
            scaler.scaleFactor=1;
            scaler.matchWidthOrHeight=Screen.width/(float)Mathf.Max(1,Screen.height)>=16f/9f?1:0;
        }
    }

    // Runs after screen-specific layout code and also covers dynamically created overlays.
    [DefaultExecutionOrder(32000)]
    public sealed class UiCanvasScaleCoordinator : MonoBehaviour
    {
        CanvasScaler[] scalers=System.Array.Empty<CanvasScaler>();
        float nextScan;
        readonly System.Collections.Generic.HashSet<CanvasScaler> bound=new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if(FindAnyObjectByType<UiCanvasScaleCoordinator>())return;
            var go=new GameObject("UI Canvas Scale Coordinator");DontDestroyOnLoad(go);go.AddComponent<UiCanvasScaleCoordinator>();
        }
        void LateUpdate()
        {
            if(Time.unscaledTime>=nextScan){nextScan=Time.unscaledTime+1;scalers=FindObjectsByType<CanvasScaler>(FindObjectsInactive.Include);
                bound.RemoveWhere(item=>!item);foreach(var scaler in scalers)if(bound.Add(scaler))foreach(var text in scaler.GetComponentsInChildren<Text>(true))if(!text.GetComponent<LegacyLocalizedText>())text.gameObject.AddComponent<LegacyLocalizedText>();
                foreach(var scaler in scalers)foreach(var button in scaler.GetComponentsInChildren<Selectable>(true))if(!button.GetComponent<UiAudioFeedback>())button.gameObject.AddComponent<UiAudioFeedback>();}
            foreach(var scaler in scalers)UiCanvasScalerHelper.Fit16x9(scaler);
        }
    }
}
