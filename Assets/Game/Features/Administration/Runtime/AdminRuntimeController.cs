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
        Button entry;TMP_Text watermark;HomeLobbyDashboard dashboard;CharacterBattlePackage package;BattleDebugSession session;float next;RectTransform anchorTarget;LobbyStoryFlow storyFlow;bool battleScreenOpen;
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
                anchorTarget=FindAnchor();battleScreenOpen=!package&&GameObject.Find("Battle Screen");storyFlow=dashboard?FindAnyObjectByType<LobbyStoryFlow>():null;
            }
            bool visible=AdminAuthorizationService.IsAdmin&&!AuthOverlayUi.IsBlocking&&(dashboard||session&&session.Allowed);
            // Full-screen stage pickers (Campaign / Challenge) own the top-left corner: keep the entry out of their way (F8 still works).
            // The floating admin bubble can be dragged out of the way, so it stays available on every screen.
            bool entryVisible=visible&&!GameLoadingScreen.Busy;
            if(visible&&!entry)BuildEntry();if(entry)entry.gameObject.SetActive(entryVisible&&!AdminPanelUI.IsOpen);
            if(visible&&!SettingsPanelUI.IsOpen&&Keyboard.current!=null&&Keyboard.current.f8Key.wasPressedThisFrame){if(AdminPanelUI.IsOpen)AdminPanelUI.Close();else AdminPanelUI.Open(package?session:null);}
            if(watermark){watermark.gameObject.SetActive(session&&session.Used);watermark.text=Loc.Get("admin.testResult")+(session&&session.Diagnostics?"\n"+Diagnostic():"");}
        }
        string Diagnostic(){if(!session||!package)return "";var enemy=session.Enemy;var brain=enemy?enemy.GetComponent<EnemyBrain>():null;return "ACTOR: "+(session.Acting?session.Acting.displayName:"-")+" // BURST "+session.Burst+"\n"+(brain?brain.CurrentState+" / "+brain.Move.label:"")+" // HP "+(enemy?enemy.Health:0);}
        // Lobby: directly under the commander avatar card. Battle: in the free space above the Gundam status panel.
        const float EntryW=260,EntryH=44,EntryGap=10;
        RectTransform FindAnchor()
        {
            GameObject target=package?GameObject.Find("Cockpit Telemetry"):GameObject.Find("Commander Profile");
            if(!target&&!package)target=GameObject.Find("Character Profile");
            return target?(RectTransform)target.transform:null;
        }
        void PlaceEntry()
        {
            var rect=(RectTransform)entry.transform;var area=(RectTransform)rect.parent;
            Vector2 topLeft=package?new Vector2(44,1080*(1-.265f)-EntryH-EntryGap-6):new Vector2(24,84+EntryGap);
            // The Battle tab puts its TACTICAL COMMAND heading right under the commander card:
            // use the free bottom-left corner there instead of covering it.
            if(battleScreenOpen)topLeft=new Vector2(24,1080-EntryH-18);
            else if(anchorTarget&&anchorTarget.gameObject.activeInHierarchy)
            {
                var corners=new Vector3[4];anchorTarget.GetWorldCorners(corners);
                var canvas=anchorTarget.GetComponentInParent<Canvas>();var cam=canvas&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
                Vector2 Local(Vector3 world){var screen=RectTransformUtility.WorldToScreenPoint(cam,world);RectTransformUtility.ScreenPointToLocalPointInRectangle(area,screen,null,out var local);var r=area.rect;return new Vector2(local.x-r.xMin,r.yMax-local.y);}
                var bottomLeft=Local(corners[0]);var upperLeft=Local(corners[1]);
                topLeft=package?new Vector2(Mathf.Min(bottomLeft.x,upperLeft.x)+12,Mathf.Min(upperLeft.y,Local(corners[2]).y)-EntryH-EntryGap):new Vector2(bottomLeft.x,bottomLeft.y+EntryGap);
            }
            rect.anchoredPosition=new Vector2(Mathf.Round(topLeft.x),-Mathf.Round(Mathf.Max(0,topLeft.y)));
        }
        void BuildEntry()
        {
            var go=new GameObject("Admin Entry Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));go.transform.SetParent(transform);go.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;go.GetComponent<Canvas>().sortingOrder=1800;UiCanvasScalerHelper.Fit16x9(go.GetComponent<CanvasScaler>());
            entry=AdminBubble.Create(go.transform,()=>AdminPanelUI.Open(package?session:null));
            // Place DEV watermark cleanly centered BELOW the Boss HP bar (y=170) so it never overlaps Boss HP/Armor bars
            watermark=ProgressionUi.Text("DEV watermark","",go.transform,LocFontResolver.Resolve(),530,170,860,64,15,new Color(1,.78f,.25f));
            UiCanvasScalerHelper.CenterOn1080(watermark.rectTransform);
            watermark.alignment=TextAlignmentOptions.Top;watermark.enableAutoSizing=false;watermark.textWrappingMode=TextWrappingModes.Normal;
            watermark.outlineColor=new Color32(6,10,18,220);watermark.outlineWidth=0.22f;
        }
        void OnDestroy(){AuthSession.LoggedOut-=Revoked;AuthSession.Authenticated-=Revoked;}
    }
}
