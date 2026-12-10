using System;
using System.Collections;
using System.Linq;
using GundamLobby;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GundamGame
{
    public sealed class SettingsPanelUI : MonoBehaviour
    {
        static SettingsPanelUI instance;
        RectTransform panel,body;TMP_FontAsset font;
        int tab,row;bool right,advanced,confirmQuit;Action closed;
        public static bool IsOpen=>instance&&instance.gameObject.activeSelf;
        public static void Open(Action onClose=null)
        {
            if(!instance){var go=new GameObject("Settings",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));instance=go.AddComponent<SettingsPanelUI>();DontDestroyOnLoad(go);instance.Build();}
            instance.closed=onClose;instance.gameObject.SetActive(true);instance.Render();AudioManager.Play("ui/open");
        }
        void Build()
        {
            var canvas=GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=2000;
            UiCanvasScalerHelper.Fit16x9(GetComponent<CanvasScaler>());
            font=AuthSession.FindVietnameseFont(TMP_Settings.defaultFontAsset);
            var shade=ProgressionUi.Rect("Settings Scrim",transform,0,0,1920,1080).gameObject.AddComponent<Image>();
            shade.color=new Color(.004f,.012f,.022f,.97f);shade.raycastTarget=true;
            shade.rectTransform.anchorMin=Vector2.zero;shade.rectTransform.anchorMax=Vector2.one;shade.rectTransform.offsetMin=shade.rectTransform.offsetMax=Vector2.zero;
            var card=ProgressionUi.Shape("Settings Modal Card",transform,180,68,1560,944,new Color(.016f,.044f,.070f,.995f),new Color(.14f,.40f,.52f,.95f));
            card.raycastTarget=true;UiCanvasScalerHelper.CenterOn1080(card.rectTransform);
            ProgressionUi.Shape("Settings Top Accent",card.transform,0,0,8,84,ProgressionUi.Cyan,Color.clear);
            panel=ProgressionUi.Rect("Settings Content",transform,220,100,1480,880);
            body=ProgressionUi.Rect("Settings Body",panel,0,152,1480,645);UiCanvasScalerHelper.CenterOn1080(panel);
        }
        void Render()
        {
            foreach(Transform child in panel)if(child!=body){child.gameObject.SetActive(false);Destroy(child.gameObject);}
            foreach(Transform child in body){child.gameObject.SetActive(false);Destroy(child.gameObject);}
            font=LocFontResolver.Resolve(font);
            ProgressionUi.Text("Settings Title",Loc.Get("settings.title"),panel,font,0,0,1000,64,38,ProgressionUi.Cyan);
            ProgressionUi.Button("Close",Loc.Get("nav.back"),panel,font,1200,4,270,50,Close);
            string[] tabs={"audio","graphics","language","controls","account"};
            for(int i=0;i<tabs.Length;i++){int n=i;ProgressionUi.Button("Tab "+i,Loc.Get("settings."+tabs[i]),panel,font,i*295,80,280,50,()=>{tab=n;Render();},i==tab);}
            row=0;right=false;var s=GameSettingsManager.Current;
            if(confirmQuit)
            {
                Label(Loc.Get("nav.quitConfirm"));Action("settings.confirm",()=>StartCoroutine(Quit()));Action("nav.back",()=>{confirmQuit=false;Render();});return;
            }
            switch(tab)
            {
                case 0:
                    Volume("settings.master",()=>s.master,v=>s.master=v,()=>s.muteMaster,v=>s.muteMaster=v);
                    Volume("settings.bgm",()=>s.bgm,v=>s.bgm=v,()=>s.muteBgm,v=>s.muteBgm=v);
                    Volume("settings.sfx",()=>s.sfx,v=>s.sfx=v,()=>s.muteSfx,v=>s.muteSfx=v);
                    Volume("settings.ui",()=>s.ui,v=>s.ui=v,()=>s.muteUi,v=>s.muteUi=v);
                    Action("settings.testAudio",()=>{AudioManager.Play("ui/confirm");AudioManager.Play("combat/shared/parry");});break;
                case 1:
                    Cycle("settings.display",new[]{Loc.Get("settings.borderless"),Loc.Get("settings.exclusive"),Loc.Get("settings.windowed")},s.displayMode,v=>s.displayMode=v);
                    string[] sizes={"1280 × 720","1600 × 900","1920 × 1080","2560 × 1440"};int[] widths={1280,1600,1920,2560},heights={720,900,1080,1440};
                    Cycle("settings.resolution",sizes,Mathf.Max(0,Array.IndexOf(widths,s.width)),v=>{s.width=widths[v];s.height=heights[v];});
                    Cycle("settings.quality",QualitySettings.names.Select((name,index)=>Loc.Get("settings.quality"+index)).ToArray(),s.quality,v=>s.quality=v);
                    Cycle("settings.msaa",new[]{"OFF","2×","4×"},s.msaa==4?2:s.msaa==2?1:0,v=>s.msaa=v==0?1:v==1?2:4);
                    Range("settings.renderScale",s.renderScale,.75f,1.25f,v=>s.renderScale=Mathf.Round(v*20)/20,v=>v.ToString("0.00")+"×");
                    int[] rates={30,60,120,-1};Cycle("settings.fps",new[]{"30","60","120",Loc.Get("settings.unlimited")},Mathf.Max(0,Array.IndexOf(rates,s.fps)),v=>s.fps=rates[v]);
                    Toggle("settings.vsync",s.vsync,v=>s.vsync=v);Toggle("settings.postFx",s.postFx,v=>s.postFx=v);break;
                case 2:
                    Cycle("settings.language",new[]{"English",GundamGame.Loc.Get("text.690829f87a10")},s.language,v=>s.language=v);break;
                case 3:
                    Range("settings.sensitivity",s.cameraSensitivity,.25f,3,v=>s.cameraSensitivity=v,v=>v.ToString("0.00"));
                    Toggle("settings.invertY",s.invertY,v=>s.invertY=v);Toggle("settings.shake",s.cameraShake,v=>s.cameraShake=v);
                    Toggle("settings.damageNumbers",s.damageNumbers,v=>s.damageNumbers=v);
                    Cycle("settings.battleSpeed",new[]{"1×","1.5×","2×"},s.battleSpeed>=2?2:s.battleSpeed>=1.5?1:0,v=>s.battleSpeed=v==2?2:v==1?1.5f:1);break;
                case 4:
                    AccountHeader();
                    row=1;right=false;
                    Action("settings.pull",()=>CloudSyncClient.PullFromCloud());Action("settings.push",()=>CloudSyncClient.PushToCloud());
                    if(CloudSyncClient.HasConflict){Action("cloud.keepLocal",()=>CloudSyncClient.ResolveConflict(true));Action("cloud.useRemote",()=>CloudSyncClient.ResolveConflict(false));}
                    Action("settings.feedback",()=>BetaFeedbackOverlay.Open());
                    var dashboard=FindFirstObjectByType<HomeLobbyDashboard>();
                    if(dashboard)Action("settings.replay",()=>{Close();TutorialDirector.RestartFromSettings(dashboard);});
                    Action("settings.logout",()=>
                    {
                        bool battle=!dashboard;Close();var pause=FindFirstObjectByType<BattlePauseOverlay>();if(pause)pause.Resume();
                        AuthSession.Logout(dashboard);if(battle)SceneLoadingOverlay.Load("HomeLobby");
                    });
                    if(!Application.isMobilePlatform)Action("nav.quit",()=>{confirmQuit=true;Render();});
                    // Server address is a developer setting; players never need to see a URL.
                    bool canEditServer=GundamGame.Administration.AdminAuthorizationService.IsAdmin;
                    if(canEditServer)Action("settings.advanced",()=>{advanced=!advanced;Render();});
                    if(advanced&&canEditServer)Input("settings.server",CloudSyncClient.BaseUrl,value=>
                    {
                        if(Uri.TryCreate(value,UriKind.Absolute,out var uri)&&(uri.Scheme=="https"||uri.Scheme=="http"))CloudSyncClient.Configure(value,CloudSyncClient.PlayerId);
                    });break;
            }
            ProgressionUi.Button("Defaults",Loc.Get("settings.defaults"),panel,font,0,815,400,50,()=>{GameSettingsManager.Defaults();Render();});
            ProgressionUi.Text("Saved",Loc.Get("settings.autoSave"),panel,font,700,823,760,32,20,ProgressionUi.Muted);
        }
        Vector2 Next(){var pos=new Vector2(right?760:0,row*(tab==4?96:112));if(right)row++;right=!right;return pos;}
        void Input(string key,string value,Action<string> setter)
        {
            var p=Next();ProgressionUi.Text(key,Loc.Get(key),body,font,p.x,p.y,700,28,20,ProgressionUi.Muted);
            var box=ProgressionUi.Shape(key+" Field",body,p.x,p.y+32,700,48,new Color(.035f,.09f,.12f),ProgressionUi.Cyan);box.raycastTarget=true;
            var text=ProgressionUi.Text("Value",value,box.transform,font,14,0,672,48,23,Color.white);text.enableAutoSizing=false;text.alignment=TextAlignmentOptions.MidlineLeft;
            var field=box.gameObject.AddComponent<TMP_InputField>();field.textViewport=box.rectTransform;field.textComponent=(TextMeshProUGUI)text;field.targetGraphic=box;field.text=value;field.characterLimit=180;field.onEndEdit.AddListener(v=>setter(v.Trim()));
        }
        IEnumerator Quit()
        {
            GameSettingsManager.Save();CloudSyncClient.PushToCloud("Final session save");yield return new WaitForSecondsRealtime(1.5f);
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
            #else
            Application.Quit();
            #endif
        }
        void AccountHeader()
        {
            bool vi = VietnameseLocalizer.IsVietnamese;
            var banner = ProgressionUi.Shape("Account Identity Card", body, 0, 0, 1460, 74, new Color(.024f, .068f, .102f, .96f), new Color(.14f, .40f, .52f, .88f));
            banner.cut = 10f;
            ProgressionUi.Shape("Account Accent", banner.transform, 0, 0, 5, 74, ProgressionUi.Cyan, Color.clear);
            string user = string.IsNullOrEmpty(AuthSession.Username) ? CloudSyncClient.PlayerId : AuthSession.Username;
            string cmd = string.IsNullOrEmpty(PlayerProgress.CommanderName) ? user : PlayerProgress.CommanderName;
            string srv = string.IsNullOrEmpty(AuthSession.ActiveServerCode) ? AuthSession.SelectedServerCode : AuthSession.ActiveServerCode;
            string identity = vi
                ? $"TÀI KHOẢN:  {user}   ·   CHỈ HUY:  {cmd} (CẤP {PlayerProgress.CommanderLevel})   ·   MÁY CHỦ:  {srv}"
                : $"ACCOUNT:  {user}   ·   COMMANDER:  {cmd} (LV. {PlayerProgress.CommanderLevel})   ·   SERVER:  {srv}";
            var idTxt = ProgressionUi.Text("Account Identity", identity, banner.transform, font, 24, 0, 1080, 74, 23, Color.white);
            idTxt.enableAutoSizing = true; idTxt.fontSizeMin = 17f; idTxt.fontSizeMax = 23f; idTxt.textWrappingMode = TextWrappingModes.NoWrap; idTxt.overflowMode = TextOverflowModes.Ellipsis;

            bool live = CloudSyncClient.IsOnline;
            string status = live
                ? (vi ? "●  TRỰC TUYẾN" : "●  ONLINE")
                : (vi ? "●  NGOẠI TUYẾN" : "●  OFFLINE");
            var stTxt = ProgressionUi.Text("Account Status", status, banner.transform, font, 1120, 0, 316, 74, 20, live ? new Color(.35f, .95f, .66f, 1f) : new Color(1f, .78f, .38f, 1f));
            stTxt.alignment = TextAlignmentOptions.MidlineRight;
            stTxt.enableAutoSizing = true; stTxt.fontSizeMin = 15f; stTxt.fontSizeMax = 20f; stTxt.textWrappingMode = TextWrappingModes.NoWrap;
        }
        void Label(string text){var p=Next();ProgressionUi.Text("Account",text,body,font,p.x,p.y,700,80,24,Color.white);}
        void Action(string key,Action action)
        {
            var p=Next();
            var btn=ProgressionUi.Button(key,Loc.Get(key),body,font,p.x,p.y,700,58,()=>action());
            var lbl=btn.GetComponentInChildren<TMP_Text>();
            if(lbl){lbl.enableAutoSizing=true;lbl.fontSizeMin=16f;lbl.fontSizeMax=22f;lbl.textWrappingMode=TextWrappingModes.NoWrap;lbl.margin=new Vector4(16f,0f,16f,0f);}
        }
        void Cycle(string key,string[] labels,int index,Action<int> setter)
        {
            var p=Next();ProgressionUi.Text(key,Loc.Get(key),body,font,p.x,p.y,700,28,21,ProgressionUi.Muted);
            ProgressionUi.Button(key+" Value",labels[Mathf.Clamp(index,0,labels.Length-1)]+"   ›",body,font,p.x,p.y+35,700,54,()=>{setter((index+1)%labels.Length);GameSettingsManager.Apply();Render();});
        }
        void Toggle(string key,bool value,Action<bool> setter)=>Cycle(key,new[]{Loc.Get("settings.off"),Loc.Get("settings.on")},value?1:0,v=>setter(v==1));
        void Volume(string key,Func<float> get,Action<float> set,Func<bool> mute,Action<bool> muteSet)
        {
            Range(key,get(),0,1,set,v=>Mathf.RoundToInt(v*100)+"%");
            var p=Next();
            bool isMuted=mute();
            ProgressionUi.Text(key+" State",Loc.Get("settings.channel_state"),body,font,p.x,p.y,700,28,21,ProgressionUi.Muted);
            string stateLabel=(isMuted?Loc.Get("settings.audio_muted"):Loc.Get("settings.audio_active"))+"   ›";
            ProgressionUi.Button(key+" MuteToggle",stateLabel,body,font,p.x,p.y+35,700,54,()=>{muteSet(!isMuted);GameSettingsManager.Apply();Render();},!isMuted);
        }
        void Range(string key,float value,float min,float max,Action<float> setter,Func<float,string> formatter=null)
        {
            Func<float,string> fmt=formatter??(v=>v.ToString("0.00"));
            var p=Next();var label=ProgressionUi.Text(key,Loc.Get(key)+"   "+fmt(value),body,font,p.x,p.y,700,28,21,Color.white);
            var track=ProgressionUi.Rect(key+" Slider",body,p.x,p.y+46,700,28);var background=track.gameObject.AddComponent<Image>();background.color=new Color(.08f,.19f,.25f);
            var handle=ProgressionUi.Rect("Handle",track,0,0,20,34);var graphic=handle.gameObject.AddComponent<Image>();graphic.color=ProgressionUi.Cyan;
            var slider=track.gameObject.AddComponent<Slider>();slider.handleRect=handle;slider.targetGraphic=graphic;slider.minValue=min;slider.maxValue=max;slider.value=value;
            slider.onValueChanged.AddListener(v=>{setter(v);label.text=Loc.Get(key)+"   "+fmt(v);GameSettingsManager.Apply();});
        }
        public static void Close(){if(!instance)return;GameSettingsManager.Save();instance.confirmQuit=false;instance.gameObject.SetActive(false);instance.closed?.Invoke();AudioManager.Play("ui/back");}
    }
}
