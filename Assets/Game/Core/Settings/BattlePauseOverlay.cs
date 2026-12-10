using System;
using GundamGame.CombatDemo;
using GundamLobby;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GundamGame
{
    public sealed class BattlePauseOverlay : MonoBehaviour
    {
        static BattlePauseOverlay instance;
        GameObject view;TMP_FontAsset font;CharacterBattlePackage package;
        TurnBasedBattle.TurnBattleManager turnBattle;
        bool wasPackagePaused;
        float savedScale=1;bool active,confirmLobby;
        public static bool IsPaused=>instance&&instance.active;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap(){if(!instance)new GameObject("Pause Controller").AddComponent<BattlePauseOverlay>();}
        void Awake(){instance=this;DontDestroyOnLoad(gameObject);SceneManager.sceneLoaded+=SceneLoaded;}
        void OnDestroy(){SceneManager.sceneLoaded-=SceneLoaded;if(instance==this)instance=null;}
        void SceneLoaded(Scene _,LoadSceneMode mode){if(active)Resume();}
        void Update()
        {
            if(GundamGame.Administration.AdminPanelUI.IsOpen)return;
            if(Keyboard.current==null||(!Keyboard.current.escapeKey.wasPressedThisFrame&&!Keyboard.current.pKey.wasPressedThisFrame))return;
            if(SettingsPanelUI.IsOpen){SettingsPanelUI.Close();return;}
            if(active){Resume();return;}
            package=FindFirstObjectByType<CharacterBattlePackage>();
            turnBattle=FindFirstObjectByType<TurnBasedBattle.TurnBattleManager>();
            if(package&&(!package.Cinematic||package.ExecutionActive)&&!package.Victory&&!package.Defeat || !package&&turnBattle)Open();
        }
        public static void Show(){if(instance)instance.Open();}
        void Open()
        {
            if(active)return;
            package=FindFirstObjectByType<CharacterBattlePackage>();
            turnBattle=FindFirstObjectByType<TurnBasedBattle.TurnBattleManager>();
            savedScale=Time.timeScale;Time.timeScale=0;active=true;
            wasPackagePaused=package&&package.IsPaused;
            if(package)package.SetPaused(true);if(turnBattle&&!turnBattle.Paused)turnBattle.TogglePause();AudioManager.PauseFilter(true);Build();
        }
        void Build()
        {
            if(view){view.SetActive(false);Destroy(view);}
            view=new GameObject("Pause Overlay",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));view.transform.SetParent(transform,false);
            var canvas=view.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=1800;
            UiCanvasScalerHelper.Fit16x9(view.GetComponent<CanvasScaler>());font=AuthSession.FindVietnameseFont(TMP_Settings.defaultFontAsset);
            var shade=ProgressionUi.Shape("Shade",view.transform,0,0,1920,1080,new Color(.005f,.015f,.025f,.98f),Color.clear);shade.raycastTarget=true;UiCanvasScalerHelper.Stretch(shade.rectTransform);
            var panel=ProgressionUi.Rect("Pause Panel",view.transform,610,155,700,800);UiCanvasScalerHelper.CenterOn1080(panel);
            bool isOnlinePvp = OnlineBattleSync.IsPvpMatch || (SortieSession.IsPvP && !string.IsNullOrEmpty(SortieSession.OnlineRoomCode));
            bool isOnline = isOnlinePvp || OnlineBattleSync.IsCoopOnline || !string.IsNullOrEmpty(SortieSession.OnlineRoomCode);
            var heading = ProgressionUi.Text("Pause Title",
                confirmLobby
                    ? (isOnlinePvp ? "THOÁT TRẬN PVP SẼ BỊ XỬ THUA!\nĐỐI THỦ ĐƯỢC XỬ THẮNG VÀ CẢ 2 VỀ SẢNH?" : Loc.Get("pause.confirmLobby"))
                    : Loc.Get("pause.title"),
                panel,font,0,0,700,115,isOnlinePvp&&confirmLobby?24:36,ProgressionUi.Cyan);
            heading.textWrappingMode=TextWrappingModes.Normal;
            if(confirmLobby)
            {
                Button(panel,"settings.confirm",155,ConfirmExitToLobby);Button(panel,"nav.back",250,()=>{confirmLobby=false;Build();});return;
            }
            Button(panel,"pause.resume",135,Resume);Button(panel,"settings.title",230,()=>SettingsPanelUI.Open());
            if(!isOnline)Button(panel,"pause.restart",325,()=>Load(SceneManager.GetActiveScene().name));
            Button(panel,"pause.lobby",isOnline?325:420,()=>{confirmLobby=true;Build();});Button(panel,"settings.feedback",isOnline?420:515,()=>BetaFeedbackOverlay.Open());
        }
        void ConfirmExitToLobby()
        {
            if(OnlineBattleSync.IsPvpMatch)
            {
                Resume();
                OnlineBattleSync.TriggerLocalPvpForfeitExit();
                return;
            }
            if(!string.IsNullOrEmpty(SortieSession.OnlineRoomCode))
            {
                OnlineBattleSync.NotifyLocalLeaveBattle(true);
                SortieSession.OnlineRoomCode="";
                SortieSession.OnlineSquadCount=1;
                Story.StoryArenaSession.Clear();
            }
            Load("HomeLobby");
        }
        void Button(Transform panel,string key,float y,Action action)=>ProgressionUi.Button(key,Loc.Get(key),panel,font,0,y,700,70,()=>action());
        public void Resume(){if(!active)return;if(view)view.SetActive(false);Time.timeScale=savedScale;active=false;confirmLobby=false;if(package)package.SetPaused(wasPackagePaused);if(turnBattle&&turnBattle.Paused)turnBattle.TogglePause();AudioManager.PauseFilter(false);}
        void Load(string scene){Resume();SceneLoadingOverlay.Load(scene);}
    }
}
