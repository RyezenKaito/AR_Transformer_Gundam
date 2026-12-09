using System.Collections;
using GundamLobby;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GundamGame
{
    public sealed class SceneLoadingOverlay : MonoBehaviour
    {
        static SceneLoadingOverlay instance;
        public static bool Busy=>instance||GameLoadingScreen.Busy;
        public static void Load(string scene)
        {
            if(instance||GameLoadingScreen.Busy)return;
            // Redesigned full-screen loader (see GameLoadingScreen).
            bool toLobby=scene.EndsWith("HomeLobby")||scene.EndsWith("HomeLobby.unity");
            if(GameLoadingScreen.Load(ResolvePath(scene),toLobby?Loc.Get("loadscreen.lobby"):null,toLobby?Loc.Get("loadscreen.lobbySub"):null,toLobby?Loc.Get("loadscreen.tag.return"):null))return;
            if(!Application.CanStreamedLevelBeLoaded(scene)){Debug.LogError("Scene not in build: "+scene);return;}
            var go=new GameObject("Scene Loading",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            instance=go.AddComponent<SceneLoadingOverlay>();DontDestroyOnLoad(go);instance.StartCoroutine(instance.Travel(scene));
        }
        static string ResolvePath(string scene)
        {
            if(scene.EndsWith(".unity"))return scene;
            for(int i=0;i<SceneManager.sceneCountInBuildSettings;i++){var path=SceneUtility.GetScenePathByBuildIndex(i);if(System.IO.Path.GetFileNameWithoutExtension(path)==scene)return path;}
            return scene;
        }
        IEnumerator Travel(string scene)
        {
            Time.timeScale=1;var canvas=GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=3000;
            UiCanvasScalerHelper.Fit16x9(GetComponent<CanvasScaler>());
            var backdrop=ProgressionUi.Shape("Loading Backdrop",transform,0,0,1920,1080,new Color(.005f,.02f,.035f,1),Color.clear);backdrop.raycastTarget=true;
            var font=AuthSession.FindVietnameseFont(TMP_Settings.defaultFontAsset);
            ProgressionUi.Text("Loading",Loc.Get("loading.title"),transform,font,180,650,1560,80,48,ProgressionUi.Cyan);
            var progress=ProgressionUi.Text("Progress","0%",transform,font,180,735,1560,55,28,Color.white);
            ProgressionUi.Text("Tip",Loc.Get("loading.tip"+Random.Range(1,13)),transform,font,180,840,1560,115,27,ProgressionUi.Muted);
            var bar=ProgressionUi.Shape("Progress Bar",transform,180,800,1560,7,ProgressionUi.Cyan,Color.clear);
            var request=SceneManager.LoadSceneAsync(scene);request.allowSceneActivation=false;
            float shown=0;
            while(shown<.999f){shown=Mathf.MoveTowards(shown,Mathf.Clamp01(request.progress/.9f),Time.unscaledDeltaTime*1.5f);progress.text=$"{shown:P0}";bar.rectTransform.sizeDelta=new Vector2(1560*shown,7);yield return null;}
            request.allowSceneActivation=true;while(!request.isDone)yield return null;
            yield return null;instance=null;Destroy(gameObject);
        }
    }
}
