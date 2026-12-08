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
  public static bool BlocksInput=>OnlineSquadPanel.BlocksInput||GundamStoryJournal.BlocksInput||AuthOverlayUi.IsBlocking||TutorialSpotlightUi.IsModalBlocking||instance&&instance.root&&instance.root.activeSelf||closedFrame==Time.frameCount;
  public static bool IsStoryOpen=>GundamStoryJournal.IsOpen;
  GameObject root;RectTransform box;TMP_FontAsset font;TMP_Text title,notice,cloudStatus;string page;int version=-1;TMP_InputField nameInput,urlInput,playerIdInput;
  public static LobbyServices For(HomeLobbyDashboard d){if(!instance){instance=d.gameObject.GetComponent<LobbyServices>();if(!instance)instance=d.gameObject.AddComponent<LobbyServices>();instance.dashboard=d;}return instance;}
  void Awake(){instance=this;AudioListener.volume=PlayerPrefs.GetFloat("Gundam.AudioVolume",.8f);if(!Application.isEditor&&PlayerPrefs.HasKey("Gundam.Fullscreen"))Screen.fullScreen=PlayerPrefs.GetInt("Gundam.Fullscreen")==1;}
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
  }
  static void Bind(Button b,UnityEngine.Events.UnityAction action){b.onClick=new Button.ButtonClickedEvent();b.onClick.AddListener(action);}
  public void Open(string section)
  {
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
   var shade=ProgressionUi.Shape("Modal Scrim",root.transform,0,0,1920,1080,new Color(.004f,.014f,.025f,.92f),Color.clear);shade.raycastTarget=true;var sr=shade.rectTransform;sr.anchorMin=Vector2.zero;sr.anchorMax=Vector2.one;sr.offsetMin=sr.offsetMax=Vector2.zero;
   box=ProgressionUi.Rect("Feature Panel",root.transform,460,172,1000,750);box.anchorMin=box.anchorMax=new Vector2(.5f,.5f);box.pivot=new Vector2(.5f,.5f);box.anchoredPosition=Vector2.zero;
  }
  void Clear(){foreach(Transform c in box){c.gameObject.SetActive(false);Destroy(c.gameObject);}}
  TMP_Text Text(string label,float x,float y,float w,float h,int size=25,Color? color=null){var t=ProgressionUi.Text("Text",label,box,font,x,y,w,h,size,color??Color.white);t.textWrappingMode=TextWrappingModes.Normal;return t;}
  Button Button(string label,float x,float y,float w,Action action,bool primary=false)=>ProgressionUi.Button(label,label,box,font,x,y,w,48,()=>action(),primary);
  public void Close(){if(root)root.SetActive(false);closedFrame=Time.frameCount;}
  public void Confirm(string heading,string description,Action action)
  {
   page="CONFIRM";BuildRoot();root.SetActive(true);Base(heading);Text(description,40,146,920,290,26,ProgressionUi.Muted);
   Button("XÁC NHẬN",40,594,440,()=>{Close();action();},true);Button("HỦY BỎ",520,594,440,Close);
  }
  static string SectionTitle(string key)=>key switch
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
  };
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
   var field=ProgressionUi.Shape("Callsign",box,40,469,600,60,new Color(.015f,.035f,.055f),ProgressionUi.Cyan);var text=ProgressionUi.Text("Value",PlayerProgress.CommanderName,field.transform,font,15,0,565,60,28,Color.white);text.raycastTarget=true;
   nameInput=field.gameObject.AddComponent<TMP_InputField>();nameInput.textViewport=field.rectTransform;nameInput.textComponent=(TextMeshProUGUI)text;nameInput.targetGraphic=field;nameInput.characterLimit=20;nameInput.text=PlayerProgress.CommanderName;
   Button("LƯU TÊN CHỈ HUY",665,475,295,()=>Perform(()=>{PlayerProgress.Rename(nameInput.text);return "Đã lưu tên chỉ huy mới.";}),true);
   ProgressionUi.Shape("Account Divider",box,40,548,920,1,new Color(.12f,.30f,.38f),Color.clear);
   string accMode=AuthSession.IsGuest?"CHẾ ĐỘ KHÁCH (OFFLINE)":(AuthSession.IsOfflineAccount?"LOCAL VAULT (OFFLINE)":"TÀI KHOẢN CLOUD");
   Text("TÀI KHOẢN: "+(string.IsNullOrEmpty(AuthSession.Username)?CloudSyncClient.PlayerId:AuthSession.Username)+"  ·  "+accMode,40,564,540,42,19,ProgressionUi.Muted);
   Button("ĐĂNG XUẤT / ĐỔI TÀI KHOẢN",600,564,360,()=>{Close();AuthSession.Logout(dashboard);},false);
  }
  void Settings()
  {
   Text("ÂM LƯỢNG   "+Mathf.RoundToInt(AudioListener.volume*100)+"%",40,148,360,34,25);
   Button("- 10%",40,194,140,()=>SetVolume(-.1f));Button("+ 10%",194,194,140,()=>SetVolume(.1f));
   Text("HIỂN THỊ   "+(Screen.fullScreen?"TOÀN MÀN HÌNH":"CỬA SỔ"),420,148,460,34,25);
   Button("ĐỔI CHẾ ĐỘ MÀN HÌNH",420,194,320,()=>{Screen.fullScreen=!Screen.fullScreen;PlayerPrefs.SetInt("Gundam.Fullscreen",Screen.fullScreen?1:0);PlayerPrefs.Save();Render();});

   ProgressionUi.Shape("Cloud Divider",box,40,264,920,1,new Color(.12f,.30f,.38f),Color.clear);
   Text("ĐỒNG BỘ MÁY CHỦ CLOUD  /  BACKEND",40,282,900,32,21,ProgressionUi.Cyan);
   cloudStatus=Text(FormatCloudStatus(),40,318,920,30,19,CloudSyncClient.IsOnline?new Color(.24f,.90f,.62f):ProgressionUi.Muted);

   Text("ĐỊA CHỈ MÁY CHỦ (LOCAL HOẶC CLOUD HTTPS)",40,362,590,26,17,ProgressionUi.Muted);
   urlInput=MakeInput("CloudUrl",CloudSyncClient.BaseUrl,40,392,590,48,140);
   Text("MÃ NGƯỜI CHƠI",650,362,310,26,17,ProgressionUi.Muted);
   playerIdInput=MakeInput("PlayerId",CloudSyncClient.PlayerId,650,392,310,48,32);

   Button("LƯU & KẾT NỐI",40,464,300,()=>{CloudSyncClient.Configure(urlInput.text,playerIdInput.text);notice.text="Đang kết nối "+CloudSyncClient.BaseUrl+" ("+CloudSyncClient.PlayerId+")";},true);
   Button("TẢI TỪ CLOUD",356,464,290,()=>{CloudSyncClient.PullFromCloud();notice.text="Đang tải dữ liệu từ Cloud...";});
   Button("ĐẨY LÊN CLOUD",662,464,298,()=>{CloudSyncClient.PushToCloud("Tải lên thủ công từ Cài đặt");notice.text="Đang lưu dữ liệu lên Cloud...";});

   Button("XEM LẠI HƯỚNG DẪN TÂN THỦ",40,534,448,()=>{Close();TutorialDirector.RestartFromSettings(dashboard);},true);
   Button("ĐĂNG XUẤT / ĐỔI TÀI KHOẢN",512,534,448,()=>{Close();AuthSession.Logout(dashboard);},false);

   Text("Local Docker: http://localhost:8000   ·   Cloud: https://gundam-cloud-api.onrender.com\nMọi thay đổi đều tự động lưu theo từng tài khoản và đồng bộ Cloud.",40,598,920,76,18,ProgressionUi.Muted);
  }
  TMP_InputField MakeInput(string name,string value,float x,float y,float w,float h,int limit)
  {
   var field=ProgressionUi.Shape(name,box,x,y,w,h,new Color(.015f,.035f,.055f),ProgressionUi.Cyan);
   var text=ProgressionUi.Text("Value",value,field.transform,font,14,0,w-28,h,22,Color.white);text.raycastTarget=true;
   var input=field.gameObject.AddComponent<TMP_InputField>();input.textViewport=field.rectTransform;input.textComponent=(TextMeshProUGUI)text;input.targetGraphic=field;input.characterLimit=limit;input.text=value;
   return input;
  }
  static string FormatCloudStatus()=>"TRẠNG THÁI: "+CloudSyncClient.StatusText+(CloudSyncClient.IsWebSocketLive?"  ·  WS TRỰC TUYẾN":"")+"  ·  ĐỒNG BỘ CUỐI: "+CloudSyncClient.LastSyncLabel;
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
   string description=page=="CREDITS"?"SỐ DƯ:  "+PlayerProgress.Credits.ToString("N0")+" CREDITS\nNhận Credits từ chiến thắng, nhiệm vụ và Túi Credits.\nDùng để mua Gundam, mô-đun, vật phẩm tiếp tế, nâng cấp và mở rộng kho đồ.":"SỐ DƯ:  "+PlayerProgress.Crystals.ToString("N0")+" CRYSTALS\nTiền tệ ngoại hình dùng cho Ngoại hình Gundam (Strike Design).\nVệ Binh Nửa Đêm: 300 / Sao Chổi Đỏ Thẫm: 450.\nNgoại hình chỉ đổi diện mạo, không nạp tiền thật.";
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