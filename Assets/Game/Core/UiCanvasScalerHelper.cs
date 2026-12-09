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
        // Builders lay screens out on a 1920x1080 sheet anchored to the canvas top-left.
        // On wider-than-16:9 windows that sheet hugs the left edge while the lobby, shop,
        // inventory and battle screens are centered. Re-anchor to the canvas center so
        // every screen shares the same frame.
        public static void CenterOn1080(RectTransform rect)
        {
            if(!rect||rect.anchorMin!=new Vector2(0,1)||rect.anchorMax!=new Vector2(0,1))return;
            var position=rect.anchoredPosition+new Vector2(-960,540);
            rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
            rect.anchoredPosition=position;
        }
        public static void Stretch(RectTransform rect)
        {
            if(!rect)return;
            rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.pivot=new Vector2(.5f,.5f);
            rect.offsetMin=rect.offsetMax=Vector2.zero;
        }
    }

    // Runs after screen-specific layout code and also covers dynamically created overlays.
    [DefaultExecutionOrder(32000)]
    public sealed class UiCanvasScaleCoordinator : MonoBehaviour
    {
        CanvasScaler[] scalers=System.Array.Empty<CanvasScaler>();
        float nextScan;
        readonly System.Collections.Generic.HashSet<CanvasScaler> bound=new();
        // Lobby screens built on the 1920x1080 sheet; spread to the full width on wide windows.
        static readonly System.Collections.Generic.HashSet<string> DockedScreens=new(){"Home Dashboard - Wireframe Layout","Battle Screen","Inventory Screen","Shop Screen","Weaponry Screen","Design Layout","Switch Break Striker Screen"};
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
                foreach(var scaler in scalers)foreach(var button in scaler.GetComponentsInChildren<Selectable>(true))if(!button.GetComponent<UiAudioFeedback>())button.gameObject.AddComponent<UiAudioFeedback>();
                foreach(var scaler in scalers)if(scaler)foreach(Transform child in scaler.transform)if(DockedScreens.Contains(child.name))UiWideScreenDock.Attach(child as RectTransform);}
            foreach(var scaler in scalers)UiCanvasScalerHelper.Fit16x9(scaler);
        }
    }
}
