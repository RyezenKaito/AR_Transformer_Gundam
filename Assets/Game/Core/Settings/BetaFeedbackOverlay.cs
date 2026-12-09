using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using GundamLobby;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GundamGame
{
    public sealed class BetaFeedbackOverlay : MonoBehaviour
    {
        static readonly Queue<string> logs=new();
        static BetaFeedbackOverlay instance;
        TMP_InputField input;TMP_Text status;
        [Serializable] sealed class Payload {public string playerId,description,diagnostics;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Track(){Application.logMessageReceived-=Log;Application.logMessageReceived+=Log;logs.Clear();}
        static void Log(string condition,string trace,LogType type){if(condition.Contains("token",StringComparison.OrdinalIgnoreCase)||condition.Contains("password",StringComparison.OrdinalIgnoreCase))return;logs.Enqueue(type+": "+condition);while(logs.Count>25)logs.Dequeue();}
        public static void Open()
        {
            if(instance)return;
            var go=new GameObject("Beta Feedback",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));instance=go.AddComponent<BetaFeedbackOverlay>();DontDestroyOnLoad(go);instance.Build();
        }
        void Build()
        {
            var canvas=GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=2500;UiCanvasScalerHelper.Fit16x9(GetComponent<CanvasScaler>());
            var font=AuthSession.FindVietnameseFont(TMP_Settings.defaultFontAsset);
            var shade=ProgressionUi.Shape("Shade",transform,0,0,1920,1080,new Color(.005f,.015f,.025f,.98f),Color.clear);shade.raycastTarget=true;UiCanvasScalerHelper.Stretch(shade.rectTransform);
            var panel=ProgressionUi.Rect("Feedback",transform,330,180,1260,720);UiCanvasScalerHelper.CenterOn1080(panel);
            ProgressionUi.Text("Title",Loc.Get("settings.feedback"),panel,font,0,0,1260,65,38,ProgressionUi.Cyan);
            var field=ProgressionUi.Shape("Description",panel,0,110,1260,360,new Color(.03f,.08f,.11f),ProgressionUi.Cyan);
            var text=ProgressionUi.Text("Input","",field.transform,font,24,18,1200,320,26,Color.white);text.alignment=TextAlignmentOptions.TopLeft;text.textWrappingMode=TextWrappingModes.Normal;
            input=field.gameObject.AddComponent<TMP_InputField>();input.textViewport=field.rectTransform;input.textComponent=(TextMeshProUGUI)text;input.lineType=TMP_InputField.LineType.MultiLineNewline;input.characterLimit=4000;
            status=ProgressionUi.Text("Status",Loc.Get("feedback.instructions"),panel,font,0,490,1260,90,24,ProgressionUi.Muted);
            ProgressionUi.Button("Send",Loc.Get("feedback.send"),panel,font,0,615,610,65,()=>StartCoroutine(Send()));
            ProgressionUi.Button("Close",Loc.Get("nav.back"),panel,font,650,615,610,65,()=>Destroy(gameObject));
        }
        IEnumerator Send()
        {
            if(input.text.Trim().Length<5){status.text=Loc.Get("feedback.tooShort");yield break;}
            var payload=new Payload{playerId=CloudSyncClient.CurrentSessionId,description=input.text.Trim(),diagnostics=$"Version {Application.version}\nScene {SceneManager.GetActiveScene().name}\nUnit {GundamLobby.PlayerProgress.ActiveGundam}\nLanguage {LocalizationManager.Language}\nResolution {Screen.width}x{Screen.height}\nRenderScale {GameSettingsManager.Current.renderScale}\n"+string.Join("\n",logs)};
            string report=JsonUtility.ToJson(payload,true);string path=Path.Combine(Application.persistentDataPath,"beta_bug_report_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".txt");File.WriteAllText(path,report);
            using(var request=new UnityWebRequest(CloudSyncClient.BaseUrl+"/api/feedback","POST"))
            {
                request.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(report));request.downloadHandler=new DownloadHandlerBuffer();request.SetRequestHeader("Content-Type","application/json");
                if(!string.IsNullOrEmpty(CloudSyncClient.AuthToken))request.SetRequestHeader("Authorization","Bearer "+CloudSyncClient.AuthToken);
                request.timeout=12;yield return request.SendWebRequest();
                status.text=Loc.Get(request.result==UnityWebRequest.Result.Success?"feedback.sent":"feedback.saved")+"\n"+path;
            }
        }
        void OnDestroy(){if(instance==this)instance=null;}
    }
}
