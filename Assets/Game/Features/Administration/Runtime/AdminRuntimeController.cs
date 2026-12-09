using GundamLobby;
using GundamGame.CombatDemo;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
namespace GundamGame.Administration
{
    public sealed class AdminRuntimeController:MonoBehaviour
    {
        Button entry;TMP_Text watermark;HomeLobbyDashboard dashboard;CharacterBattlePackage package;BattleDebugSession session;float next;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Boot(){if(!FindAnyObjectByType<AdminRuntimeController>()){var go=new GameObject("Admin Runtime");DontDestroyOnLoad(go);go.AddComponent<AdminRuntimeController>();}}
        void Awake(){AuthSession.LoggedOut+=Revoked;AuthSession.Authenticated+=Revoked;}
        public static void RunCommand(System.Collections.IEnumerator command)
        {
            var host=FindAnyObjectByType<AdminRuntimeController>();if(host)host.StartCoroutine(command);
        }
        void Revoked(){AdminAuthorizationService.Clear();AdminPanelUI.Close();if(session)session.ResetFlags();}
        void Update()
        {
            if(Time.unscaledTime>=next)
            {
                next=Time.unscaledTime+.35f;dashboard=FindAnyObjectByType<HomeLobbyDashboard>();package=FindAnyObjectByType<CharacterBattlePackage>();
                if(package){session=package.GetComponent<BattleDebugSession>();if(!session){session=package.gameObject.AddComponent<BattleDebugSession>();session.Bind(package);}}
            }
            bool visible=AdminAuthorizationService.IsAdmin&&!AuthOverlayUi.IsBlocking&&(dashboard||session&&session.Allowed);
            if(visible&&!entry)BuildEntry();if(entry)entry.gameObject.SetActive(visible&&!AdminPanelUI.IsOpen);
            if(entry)entry.GetComponentInChildren<TMP_Text>().text=Loc.Get(package?"admin.dev":"admin.title");
            if(visible&&!SettingsPanelUI.IsOpen&&Keyboard.current!=null&&Keyboard.current.f8Key.wasPressedThisFrame){if(AdminPanelUI.IsOpen)AdminPanelUI.Close();else AdminPanelUI.Open(package?session:null);}
            if(watermark){watermark.gameObject.SetActive(session&&session.Used);watermark.text=Loc.Get("admin.testResult")+(session&&session.Diagnostics?"\n"+Diagnostic():"");}
        }
        string Diagnostic(){if(!session||!package)return "";var enemy=session.Enemy;var brain=enemy?enemy.GetComponent<EnemyBrain>():null;return "ACTOR: "+(session.Acting?session.Acting.displayName:"-")+" // BURST "+session.Burst+"\n"+(brain?brain.CurrentState+" / "+brain.Move.label:"")+" // HP "+(enemy?enemy.Health:0);}
        void BuildEntry()
        {
            var go=new GameObject("Admin Entry Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));go.transform.SetParent(transform);go.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;go.GetComponent<Canvas>().sortingOrder=1800;UiCanvasScalerHelper.Fit16x9(go.GetComponent<CanvasScaler>());
            entry=ProgressionUi.Button("Admin Entry",Loc.Get("admin.title"),go.transform,LocFontResolver.Resolve(),1620,108,260,48,()=>AdminPanelUI.Open(package?session:null));
            watermark=ProgressionUi.Text("DEV watermark","",go.transform,LocFontResolver.Resolve(),460,108,1130,90,18,new Color(1,.75f,.2f));watermark.textWrappingMode=TextWrappingModes.Normal;
        }
        void OnDestroy(){AuthSession.LoggedOut-=Revoked;AuthSession.Authenticated-=Revoked;}
    }
}
