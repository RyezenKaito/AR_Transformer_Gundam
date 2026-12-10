using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
namespace GundamLobby
{
 [DefaultExecutionOrder(500)] public sealed class LobbyServices:MonoBehaviour
 {
  public HomeLobbyDashboard dashboard;
  static LobbyServices instance; static int closedFrame=-1;
  public static bool BlocksInput=>GundamGame.SettingsPanelUI.IsOpen||GundamGame.Administration.AdminPanelUI.IsOpen||OnlineSquadPanel.BlocksInput||GundamStoryJournal.BlocksInput||AuthOverlayUi.IsBlocking||TutorialSpotlightUi.IsModalBlocking||instance&&instance.root&&instance.root.activeSelf||closedFrame==Time.frameCount;
  public static bool IsStoryOpen=>GundamStoryJournal.IsOpen;
  GameObject root;RectTransform box;TMP_FontAsset font;TMP_Text title,notice,cloudStatus;string page;int version=-1;TMP_InputField nameInput,urlInput,playerIdInput;
  public static LobbyServices For(HomeLobbyDashboard d){if(!instance){instance=d.gameObject.GetComponent<LobbyServices>();if(!instance)instance=d.gameObject.AddComponent<LobbyServices>();instance.dashboard=d;}return instance;}
  void Awake(){instance=this;}
  void Start()
  {
   if(!dashboard)dashboard=FindFirstObjectByType<HomeLobbyDashboard>();
   foreach(var b in dashboard.inventory.inventoryCanvas.GetComponentsInChildren<Button>(true))
   {
    if(b.name=="BULK SELL")Bind(b,dashboard.inventory.BeginBulkSell);
    else if(b.name=="BULK DISCARD")Bind(b,dashboard.inventory.BeginBulkDiscard);
    else if(b.name=="List on Marketplace"){Bind(b,dashboard.inventory.SellSelected);var lbl=b.GetComponentInChildren<TMP_Text>();if(lbl){var vf=AuthSession.FindVietnameseFont(lbl.font);if(vf)lbl.font=vf;lbl.text="BÁN ĐÃ CHỌN";}}
    else if(b.name=="Inventory Comms")Bind(b,()=>Open("ACTIVITY"));
   }
   var selection=dashboard.striker.selectionCanvas;
   foreach(var b in selection.GetComponentsInChildren<Button>(true))if(b.name.Contains("Comms"))Bind(b,()=>Open("ACTIVITY"));
   if(!AuthOverlayUi.IsBlocking)GundamBgmManager.SetState(BgmState.Lobby,1.0f);
  }
  static void Bind(Button b,UnityEngine.Events.UnityAction action){b.onClick=new Button.ButtonClickedEvent();b.onClick.AddListener(action);}
  public void Open(string section)
  {
   if(section=="SETTINGS"){Close();GundamGame.SettingsPanelUI.Open();return;}
   if(section=="STORY"||section=="UPDATE"){Close();GundamStoryJournal.For(dashboard).Open();return;}
   page=section;
   BuildRoot();root.SetActive(true);Render();
  }
  void BuildRoot()
  {
   if(root)return;font=AuthSession.FindVietnameseFont(dashboard.unitLabel.font);
   root=new GameObject("Lobby Feature Dialog",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));root.transform.SetParent(transform,false);
   var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=300;
   var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
   var shade=ProgressionUi.Shape("Modal Scrim",root.transform,0,0,1920,1080,new Color(.004f,.014f,.025f,.97f),Color.clear);shade.raycastTarget=true;var sr=shade.rectTransform;sr.anchorMin=Vector2.zero;sr.anchorMax=Vector2.one;sr.offsetMin=sr.offsetMax=Vector2.zero;
   box=ProgressionUi.Rect("Feature Panel",root.transform,460,172,1000,750);box.anchorMin=box.anchorMax=new Vector2(.5f,.5f);box.pivot=new Vector2(.5f,.5f);box.anchoredPosition=Vector2.zero;
  }
  void Clear(){foreach(Transform c in box){c.gameObject.SetActive(false);Destroy(c.gameObject);}}
  TMP_Text Text(string label,float x,float y,float w,float h,int size=25,Color? color=null){var t=ProgressionUi.Text("Text",label,box,font,x,y,w,h,size,color??Color.white);t.textWrappingMode=TextWrappingModes.Normal;return t;}
  Button Button(string label,float x,float y,float w,Action action,bool primary=false)
  {
   var b=ProgressionUi.Button(label,label,box,font,x,y,w,48,()=>action(),primary);
   var lbl=b.GetComponentInChildren<TMP_Text>();
   if(lbl){lbl.enableAutoSizing=true;lbl.fontSizeMin=14.5f;lbl.fontSizeMax=20f;lbl.textWrappingMode=TextWrappingModes.NoWrap;lbl.overflowMode=TextOverflowModes.Ellipsis;lbl.margin=new Vector4(14f,0f,14f,0f);}
   return b;
  }
  public void Close(){if(root)root.SetActive(false);closedFrame=Time.frameCount;}
  public void Confirm(string heading,string description,Action action)
  {
   page="CONFIRM";BuildRoot();root.SetActive(true);Base(heading);Text(description,40,146,920,290,26,ProgressionUi.Muted);
   Button("XÁC NHẬN",40,594,440,()=>{Close();action();},true);Button("HỦY BỎ",520,594,440,Close);
  }
  static string SectionTitle(string key)=>VietnameseLocalizer.IsVietnamese
   ? (key switch
   {
    "COMMANDER PROFILE"=>"HỒ SƠ CHỈ HUY",
    "SETTINGS"=>"CÀI ĐẶT HỆ THỐNG",
    "MAIL"=>"HỘP THƯ TIẾP TẾ",
    "MISSIONS"=>"NHIỆM VỤ CHIẾN DỊCH",
    "ITEM GUIDE"=>"CẨM NANG VẬT PHẨM",
    "CREDITS"=>"TÀI NGUYÊN CREDITS",
    "CRYSTALS"=>"TÀI NGUYÊN CRYSTALS",
    "TRANSACTIONS"=>"LỊCH SỬ GIAO DỊCH",
    "ACTIVITY"=>"NHẬT KÝ HOẠT ĐỘNG",
    _=>key
   })
   : key;
  void Base(string heading)
  {
   Clear();ProgressionUi.Shape("Panel",box,0,0,1000,750,new Color(.025f,.06f,.095f,.99f),new Color(.11f,.35f,.44f));
   ProgressionUi.Shape("Accent",box,0,0,6,70,ProgressionUi.Cyan,Color.clear);
   Text("HỆ THỐNG CHỈ HUY  /  LƯU TRỮ TÀI KHOẢN",40,22,830,27,18,ProgressionUi.Muted);title=Text(SectionTitle(heading),40,58,860,55,36);
   ProgressionUi.Shape("Rule",box,40,124,920,1,new Color(.12f,.30f,.38f),Color.clear);
   notice=Text("",40,682,780,40,21,ProgressionUi.Cyan);Button("ĐÓNG",830,687,130,Close);
   var closeX=ProgressionUi.Button("Close X","X",box,font,920,24,44,44,Close,false);
   var xShape=closeX.GetComponent<LobbyShape>();if(xShape){xShape.color=new Color(.24f,.06f,.09f,.96f);xShape.border=new Color(.95f,.42f,.44f,.95f);xShape.cut=8f;xShape.SetVerticesDirty();}
   var xHover=closeX.GetComponent<LobbyHover>();if(xHover){xHover.normal=new Color(.24f,.06f,.09f,.96f);xHover.hover=new Color(.42f,.11f,.15f,1f);}
   var xLbl=closeX.GetComponentInChildren<TMP_Text>();if(xLbl){xLbl.enableAutoSizing=false;xLbl.fontSize=21f;xLbl.fontStyle=FontStyles.Bold;}
  }
  void Render()
  {
   version=PlayerProgress.Version;Base(page);
   switch(page)
   {
    case "COMMANDER PROFILE":Profile();break;
    case "SETTINGS":Settings();break;
    case "MAIL":Mail();break;
    case "MISSIONS":Missions();break;
    case "ITEM GUIDE":Guide();break;
    case "CREDITS":case "CRYSTALS":Resources();break;
    default:Activity();break;
   }
  }
  void Perform(Func<string> action){string message=action();Render();notice.text=message;}
  void Profile()
  {
   var u=dashboard.ActiveUnit;Text("CHỈ HUY  /  "+PlayerProgress.CommanderName+"  (CẤP "+PlayerProgress.CommanderLevel+")",40,155,900,46,30);
   int ownedCount=(PlayerProgress.OwnsGundam("Unicorn")?1:0)+(PlayerProgress.OwnsGundam("StrikeRouge")?1:0)+(PlayerProgress.OwnsGundam("Extreme")?1:0);
   Text("Gundam đang dùng: "+u.displayName+"  /  Cấp "+PlayerProgress.UnitLevel(u.id)+"\nGundam sở hữu: "+ownedCount+" / 3\nChiến thắng: "+PlayerProgress.MissionProgress(0)+"   ·   Lần nâng cấp: "+PlayerProgress.MissionProgress(3)+"\nKho đồ: "+PlayerProgress.UsedSlots+" / "+PlayerProgress.InventorySlots+" ô",40,216,900,180,25,ProgressionUi.Muted);
   Text("TÊN HIỂN THỊ CHỈ HUY",40,425,850,34,20,ProgressionUi.Cyan);
   var field=ProgressionUi.Shape("Callsign",box,40,469,590,60,new Color(.015f,.035f,.055f),ProgressionUi.Cyan);
   var viewport=ProgressionUi.Rect("Text Area",field.transform,16,0,558,60);viewport.gameObject.AddComponent<RectMask2D>();
   var text=ProgressionUi.Text("Value",PlayerProgress.CommanderName,viewport,font,0,0,558,60,26,Color.white);
   text.raycastTarget=true;text.enableAutoSizing=false;text.alignment=TextAlignmentOptions.Center;
   nameInput=field.gameObject.AddComponent<TMP_InputField>();nameInput.textViewport=viewport;nameInput.textComponent=(TextMeshProUGUI)text;nameInput.targetGraphic=field;nameInput.characterLimit=20;nameInput.text=PlayerProgress.CommanderName;
   Button("LƯU TÊN CHỈ HUY",650,475,310,()=>Perform(()=>
   {
    string trimmed=(nameInput.text??"").Trim();
    if(trimmed.Length<2||trimmed.Length>20)return "Tên chỉ huy phải từ 2 đến 20 ký tự (không được để trống).";
    PlayerProgress.Rename(trimmed);
    return "Đã lưu tên chỉ huy mới.";
   }),true);
   ProgressionUi.Shape("Account Divider",box,40,548,920,1,new Color(.12f,.30f,.38f),Color.clear);
   string srv=string.IsNullOrEmpty(AuthSession.ActiveServerCode)?AuthSession.SelectedServerCode:AuthSession.ActiveServerCode;
   string accMode=AuthSession.IsGuest?"CHẾ ĐỘ KHÁCH (OFFLINE)":(AuthSession.IsOfflineAccount?"LƯU TRÊN MÁY (OFFLINE)":$"MÁY CHỦ {srv} (TRỰC TUYẾN)");
   var accTxt=Text("TÀI KHOẢN: "+(string.IsNullOrEmpty(AuthSession.Username)?CloudSyncClient.PlayerId:AuthSession.Username)+"  ·  "+accMode,40,564,500,48,19,ProgressionUi.Muted);
   accTxt.alignment=TextAlignmentOptions.MidlineLeft;
   accTxt.enableAutoSizing=true;accTxt.fontSizeMin=14.5f;accTxt.fontSizeMax=19f;accTxt.textWrappingMode=TextWrappingModes.NoWrap;accTxt.overflowMode=TextOverflowModes.Ellipsis;
   Button("ĐĂNG XUẤT / ĐỔI TÀI KHOẢN",560,564,400,()=>{Close();AuthSession.Logout(dashboard);},false);
  }
  void Settings()
  {
   bool vi=VietnameseLocalizer.IsVietnamese;

   // Row 1: Master Volume | BGM Volume | Language (VI / EN)
   Text((vi?"ÂM LƯỢNG TỔNG  ":"MASTER AUDIO  ")+Mathf.RoundToInt(AudioListener.volume*100)+"%",40,136,270,30,19);
   Button("-10%",40,170,118,()=>SetVolume(-.1f));
   Button("+10%",166,170,118,()=>SetVolume(.1f));

   string bgmLbl=GundamBgmManager.IsMuted?(vi?"TẮT":"MUTE"):Mathf.RoundToInt(GundamBgmManager.Volume*100)+"%";
   Text((vi?"NHẠC NỀN (BGM)  ":"MUSIC (BGM)  ")+bgmLbl,312,136,330,30,19,ProgressionUi.Cyan);
   Button("-10%",312,170,94,()=>{GundamBgmManager.AdjustVolume(-.1f);Render();});
   Button("+10%",414,170,94,()=>{GundamBgmManager.AdjustVolume(.1f);Render();});
   Button(GundamBgmManager.IsMuted?(vi?"BẬT":"ON"):(vi?"TẮT":"MUTE"),516,170,112,()=>{GundamBgmManager.ToggleMute();Render();},!GundamBgmManager.IsMuted);

   Text(vi?"NGÔN NGỮ  /  LANGUAGE":"LANGUAGE  /  NGÔN NGỮ",654,136,306,30,19,ProgressionUi.Cyan);
   Button("TIẾNG VIỆT",654,170,148,()=>{VietnameseLocalizer.SetLanguage(true);Render();},vi);
   Button("ENGLISH",810,170,150,()=>{VietnameseLocalizer.SetLanguage(false);Render();},!vi);

   // Row 2: Display Mode | Graphics Quality | FPS Cap
   Text((vi?"HIỂN THỊ: ":"DISPLAY: ")+(Screen.fullScreen?(vi?"TOÀN MÀN HÌNH":"FULLSCREEN"):(vi?"CỬA SỔ":"WINDOWED")),40,234,270,28,18);
   Button(vi?"ĐỔI MÀN HÌNH":"TOGGLE DISPLAY",40,266,244,()=>{Screen.fullScreen=!Screen.fullScreen;PlayerPrefs.SetInt("Gundam.Fullscreen",Screen.fullScreen?1:0);PlayerPrefs.Save();Render();});

   int qTier=PlayerPrefs.GetInt("Gundam.QualityLevel",2);
   Text(vi?"CHẤT LƯỢNG ĐỒ HỌA":"GRAPHICS QUALITY",312,234,320,28,18);
   Button(vi?"THẤP":"LOW",312,266,98,()=>{ApplyQualityPreset(0,true);Render();},qTier==0);
   Button(vi?"VỪA":"MED",418,266,98,()=>{ApplyQualityPreset(1,true);Render();},qTier==1);
   Button(vi?"CAO":"HIGH",524,266,104,()=>{ApplyQualityPreset(2,true);Render();},qTier>=2);

   int fps=PlayerPrefs.GetInt("Gundam.TargetFps",60);
   Text(vi?"GIỚI HẠN KHUNG HÌNH (FPS)":"FRAME RATE CAP (FPS)",654,234,306,28,18);
   Button("30",654,266,96,()=>{ApplyFpsCap(30,true);Render();},fps==30);
   Button("60",758,266,96,()=>{ApplyFpsCap(60,true);Render();},fps==60);
   Button("MAX",862,266,98,()=>{ApplyFpsCap(-1,true);Render();},fps<=0);

   // Row 3: Cloud Server Sync
   ProgressionUi.Shape("Cloud Divider",box,40,328,920,1,new Color(.12f,.30f,.38f),Color.clear);
   Text(vi?"ĐỒNG BỘ TÀI KHOẢN":"ACCOUNT SYNC",40,340,900,28,19,ProgressionUi.Cyan);
   cloudStatus=Text(FormatCloudStatus(),40,370,920,26,17,CloudSyncClient.IsOnline?new Color(.24f,.90f,.62f):ProgressionUi.Muted);

   Text(vi?"ĐỊA CHỈ MÁY CHỦ":"SERVER ADDRESS",40,404,590,24,16,ProgressionUi.Muted);
   urlInput=MakeInput("CloudUrl",CloudSyncClient.BaseUrl,40,430,590,44,140);
   Text(vi?"MÃ NGƯỜI CHƠI":"PLAYER ID",650,404,310,24,16,ProgressionUi.Muted);
   playerIdInput=MakeInput("PlayerId",CloudSyncClient.PlayerId,650,430,310,44,32);

   Button(vi?"LƯU & KẾT NỐI":"SAVE & CONNECT",40,486,300,()=>{CloudSyncClient.Configure(urlInput.text,playerIdInput.text);notice.text=(vi?"Đang kết nối ":"Connecting to ")+CloudSyncClient.BaseUrl+" ("+CloudSyncClient.PlayerId+")";},true);
   Button(vi?"TẢI BẢN LƯU":"DOWNLOAD SAVE",356,486,290,()=>{CloudSyncClient.PullFromCloud();notice.text=vi?"Đang tải dữ liệu trực tuyến...":"Downloading your save...";});
   Button(vi?"GỬI BẢN LƯU":"UPLOAD SAVE",662,486,298,()=>{CloudSyncClient.PushToCloud("Manual upload from Settings");notice.text=vi?"Đang lưu dữ liệu trực tuyến...":"Uploading your save...";});

   // Row 4: Tutorial & Account
   Button(vi?"XEM LẠI HƯỚNG DẪN TÂN THỦ":"REPLAY TUTORIAL",40,552,448,()=>{Close();TutorialDirector.RestartFromSettings(dashboard);},true);
   Button(vi?"ĐĂNG XUẤT / ĐỔI TÀI KHOẢN":"LOGOUT / SWITCH ACCOUNT",512,552,448,()=>{Close();AuthSession.Logout(dashboard);},false);

   Text(vi
    ? "Mọi thay đổi (Âm thanh, Ngôn ngữ, Đồ họa, Tiến độ) tự động lưu theo tài khoản trực tuyến."
    : "All preferences (Audio, Language, Graphics, Progress) auto-save to your account online.",
    40,612,920,56,17,ProgressionUi.Muted);
  }

  static void ApplyQualityPreset(int tier,bool save)
  {
   tier=Mathf.Clamp(tier,0,2);
   int count=Mathf.Max(1,QualitySettings.names.Length);
   int targetIndex=tier==0?0:(tier==1?count/2:count-1);
   QualitySettings.SetQualityLevel(Mathf.Clamp(targetIndex,0,count-1),true);
   if(save){PlayerPrefs.SetInt("Gundam.QualityLevel",tier);PlayerPrefs.Save();}
  }

  static void ApplyFpsCap(int fps,bool save)
  {
   Application.targetFrameRate=fps<=0?-1:fps;
   QualitySettings.vSyncCount=fps<=0?0:0;
   if(save){PlayerPrefs.SetInt("Gundam.TargetFps",fps);PlayerPrefs.Save();}
  }
  TMP_InputField MakeInput(string name,string value,float x,float y,float w,float h,int limit)
  {
   var field=ProgressionUi.Shape(name,box,x,y,w,h,new Color(.015f,.035f,.055f),ProgressionUi.Cyan);
   var text=ProgressionUi.Text("Value",value,field.transform,font,14,0,w-28,h,22,Color.white);text.raycastTarget=true;text.enableAutoSizing=false;text.alignment=TextAlignmentOptions.MidlineLeft;
   var input=field.gameObject.AddComponent<TMP_InputField>();input.textViewport=field.rectTransform;input.textComponent=(TextMeshProUGUI)text;input.targetGraphic=field;input.characterLimit=limit;input.text=value;
   return input;
  }
  static string FormatCloudStatus()=>"TRẠNG THÁI: "+CloudSyncClient.StatusText+(CloudSyncClient.IsWebSocketLive?"  ·  TRỰC TUYẾN":"")+"  ·  ĐỒNG BỘ CUỐI: "+CloudSyncClient.LastSyncLabel;
  void SetVolume(float delta){AudioListener.volume=Mathf.Clamp01(AudioListener.volume+delta);PlayerPrefs.SetFloat("Gundam.AudioVolume",AudioListener.volume);PlayerPrefs.Save();Render();}
  void Mail()
  {
   Text("CHÀO MỪNG TỚI KHU VỰC 07",40,151,630,38,26);Text("500 Credits + 1 Hòm Bảo Trì\nGói tiếp tế khởi đầu nhận một lần duy nhất.",40,198,620,73,22,ProgressionUi.Muted);
   var welcome=Button(PlayerProgress.Claimed("welcome")?"ĐÃ NHẬN":"NHẬN QUÀ",715,183,245,()=>Perform(()=>{PlayerProgress.Claim("welcome",out var msg);return msg;}),true);welcome.interactable=!PlayerProgress.Claimed("welcome");
   ProgressionUi.Shape("Mail Divider",box,40,299,920,1,new Color(.12f,.27f,.34f),Color.clear);
   Text("GÓI TIẾP TẾ THỬ NGHIỆM KHO VŨ KHÍ",40,326,890,40,26,ProgressionUi.Cyan);
   Text("1 Hộp Lõi F-Core + 1 Kho Dữ Liệu Chiến Thuật\n2 Gel Hồi Phục Nano + 2 Ống Tăng Lực Overdrive\n\nNhận 1 lần rồi mở hộp và chuẩn bị vật phẩm trong Kho đồ. Vật phẩm tăng cường chỉ tiêu hao khi vào trận thật.",40,383,900,171,22,ProgressionUi.Muted);
   var trial=Button(PlayerProgress.Claimed("armory-delivery")?"ĐÃ NHẬN GÓI TIẾP TẾ":"NHẬN GÓI TIẾP TẾ THỬ NGHIỆM",40,592,920,()=>Perform(()=>{PlayerProgress.Claim("armory-delivery",out var msg);return msg;}),true);trial.interactable=!PlayerProgress.Claimed("armory-delivery");
  }
  void Missions()
  {
   string[] names={"THẮNG 1 TRẬN CHIẾN","MUA 1 VẬT PHẨM TRONG CỬA HÀNG","DÙNG HOẶC GÁN 1 TRANG BỊ","NÂNG CẤP 1 GUNDAM"};
   for(int i=0;i<4;i++)
   {
    int m=i;float y=155+i*117;bool done=PlayerProgress.MissionProgress(i)>0,claimed=PlayerProgress.Claimed("mission-"+i);
    Text(names[i]+"   "+(done?"1 / 1":"0 / 1"),40,y,660,36,25);Text("THƯỞNG:  "+(500+i*100)+" CREDITS + 1 "+(i==3?"HÒM BẢO TRÌ":"CHIP DỮ LIỆU"),40,y+43,660,31,19,ProgressionUi.Muted);
    var b=Button(claimed?"ĐÃ NHẬN":"NHẬN THƯỞNG",732,y+12,228,()=>Perform(()=>{PlayerProgress.Claim("mission-"+m,out var msg);return msg;}),true);b.interactable=done&&!claimed;
   }
  }
  void Guide()
  {
   var area=ProgressionUi.Rect("Item Guide Scroll",box,30,142,940,510);var scroll=area.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.vertical=true;scroll.scrollSensitivity=32;scroll.movementType=ScrollRect.MovementType.Clamped;
   var view=ProgressionUi.Rect("Viewport",area,0,0,940,510);view.gameObject.AddComponent<RectMask2D>();var hit=view.gameObject.AddComponent<Image>();hit.color=Color.clear;
   var content=ProgressionUi.Rect("Items",view,0,0,920,GameItems.All.Length*70);scroll.viewport=view;scroll.content=content;
   for(int i=0;i<GameItems.All.Length;i++)
   {
    var item=GameItems.All[i];float y=i*70;var art=ProgressionUi.Rect("Item icon",content,0,y+2,82,62).gameObject.AddComponent<ItemArtwork>();art.Show(item.id);
    ProgressionUi.Text("Name",item.name,content,font,100,y+8,327,47,23,item.color).textWrappingMode=TextWrappingModes.Normal;
    ProgressionUi.Text("Purpose",GameItems.Summary(item),content,font,445,y+8,470,47,23,ProgressionUi.Muted).textWrappingMode=TextWrappingModes.Normal;
    ProgressionUi.Shape("Rule",content,100,y+68,810,1,new Color(.1f,.23f,.28f,.6f),Color.clear);
   }
  }
  void Resources()
  {
   string description=page=="CREDITS"?"SỐ DƯ:  "+PlayerProgress.Credits.ToString("N0")+" CREDITS\nNhận Credits từ chiến thắng, nhiệm vụ và Túi Credits.\nDùng để mua Gundam, mô-đun, vật phẩm tiếp tế, nâng cấp và mở rộng kho đồ.":"SỐ DƯ:  "+PlayerProgress.Crystals.ToString("N0")+" CRYSTALS\nTiền tệ ngoại hình dùng cho Ngoại hình Gundam (Strike Design).\nVệ Binh Bóng Đêm: 300 / Vệ Binh Sao Chổi: 450.\nNgoại hình chỉ đổi diện mạo, không nạp tiền thật.";
   Text(description,40,175,900,260,26,ProgressionUi.Muted);
   Button(page=="CRYSTALS"?"MỞ NGOẠI HÌNH GUNDAM":"MỞ KHO ĐỒ",40,515,600,()=>{Close();if(page=="CRYSTALS")dashboard.OpenDesign();else dashboard.OpenInventory();},true);
  }
  void Activity()
  {
   var log=PlayerProgress.History;Text(log.Length==0?"Chưa có giao dịch nào. Lịch sử mua đồ, dùng vật phẩm và phần thưởng sẽ hiện tại đây.":string.Join("\n\n",log.Take(7)),40,160,920,490,23,ProgressionUi.Muted);
  }
  void Update()
  {
   if(!root||!root.activeSelf)return;
   if(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame){Close();return;}
   if(page=="SETTINGS"&&cloudStatus){cloudStatus.text=FormatCloudStatus();cloudStatus.color=CloudSyncClient.IsOnline?new Color(.24f,.90f,.62f):ProgressionUi.Muted;}
   if(page!="CONFIRM"&&page!="COMMANDER PROFILE"&&page!="SETTINGS"&&version!=PlayerProgress.Version)Render();
  }
 }
}