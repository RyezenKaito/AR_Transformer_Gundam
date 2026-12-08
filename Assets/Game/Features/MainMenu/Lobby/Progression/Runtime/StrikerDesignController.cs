using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
namespace GundamLobby
{
 public sealed class StrikerDesignController : MonoBehaviour
 {
  public HomeLobbyDashboard dashboard;public GameObject designCanvas;public RectTransform body;public TMP_FontAsset font;public GundamSkinBinding skinBinding;
  readonly string[] names={"FACTORY ORIGINAL","MIDNIGHT SENTINEL","CRIMSON COMET"};
  readonly Button[] cards=new Button[3];readonly TMP_Text[] states=new TMP_Text[3];readonly Image[] portraits=new Image[3];readonly GameObject[] lockBadges=new GameObject[3];
  TMP_Text title,wallet,detail,notice;Button action;int selected,version=-1;string shown;
  public bool IsOpen=>designCanvas&&designCanvas.activeSelf;
  void Awake(){CenterLayout();Build();designCanvas.SetActive(false);}
  void CenterLayout()
  {
   if(body){body.anchorMin=body.anchorMax=body.pivot=new Vector2(.5f,.5f);body.anchoredPosition=Vector2.zero;body.sizeDelta=new Vector2(1920f,1080f);}
   if(designCanvas&&designCanvas.TryGetComponent<CanvasScaler>(out var cs))
    cs.matchWidthOrHeight=Screen.width/(float)Mathf.Max(1,Screen.height)>=16f/9f?1f:0f;
  }
  void Build()
  {
   ProgressionUi.Text("Section","CUSTOM DESIGN",body,font,42,178,430,32,23,ProgressionUi.Muted);
   title=ProgressionUi.Text("Active Gundam","",body,font,42,209,440,42,31,Color.white);
   for(int i=0;i<3;i++)
   {
    int index=i;float y=272+i*153;
    cards[i]=ProgressionUi.Button("Design "+i,"",body,font,40,y,455,137,()=>Select(index));
    var image=ProgressionUi.Rect("Gundam thumbnail",cards[i].transform,280,8,167,121).gameObject.AddComponent<Image>();image.preserveAspect=true;image.raycastTarget=false;portraits[i]=image;
    ProgressionUi.Text("Skin name",names[i],cards[i].transform,font,18,18,246,40,25,Color.white);
    states[i]=ProgressionUi.Text("Skin status","",cards[i].transform,font,18,77,250,35,20,ProgressionUi.Cyan);
    lockBadges[i]=ProgressionUi.Rect("Locked indicator",cards[i].transform,426,106,43,47).gameObject;ProgressionUi.Lock(lockBadges[i].transform,font,0,0);lockBadges[i].transform.localScale=Vector3.one*.42f;
   }
   wallet=ProgressionUi.Text("Premium balance","",body,font,42,755,440,36,24,ProgressionUi.Cyan);
   detail=ProgressionUi.Text("Selected skin","",body,font,42,801,455,52,24,Color.white);detail.textWrappingMode=TextWrappingModes.Normal;
   action=ProgressionUi.Button("Skin action","",body,font,40,866,455,64,PurchaseOrEquip,true);
   notice=ProgressionUi.Text("Design notice","",body,font,42,942,570,38,21,ProgressionUi.Muted);
   ProgressionUi.Text("Controls","DRAG TO ROTATE  /  SKIN PREVIEW",body,font,760,1036,650,36,20,ProgressionUi.Muted).alignment=TextAlignmentOptions.Center;
   var ret=ProgressionUi.Button("Return to Lobby","Esc   BACK",body,font,1680,1038,212,33,Close);
   var retShape=ret.GetComponent<LobbyShape>();
   retShape.geometry=LobbyShape.Geometry.Panel;retShape.cut=14;retShape.thickness=1;
   retShape.color=new Color(7f/255f,17f/255f,23f/255f,1f);retShape.border=new Color(33f/255f,70f/255f,84f/255f,1f);retShape.SetVerticesDirty();
   var retHover=ret.GetComponent<LobbyHover>();if(retHover)retHover.normal=retShape.color;
   var retLabel=ret.GetComponentInChildren<TMP_Text>();
   if(retLabel){retLabel.enableAutoSizing=false;retLabel.fontSize=21;retLabel.alignment=TextAlignmentOptions.Center;retLabel.rectTransform.anchoredPosition=new Vector2(12,0);retLabel.rectTransform.sizeDelta=new Vector2(188,33);}
  }
  public void Open()
  {
   if(IsOpen)return;CenterLayout();dashboard.OpenLaboratory();dashboard.striker.lobbyCanvas.SetActive(false);designCanvas.SetActive(true);
   selected=0;shown=null;notice.text="";Refresh();
  }
  public void Close(){if(!IsOpen)return;designCanvas.SetActive(false);skinBinding.previewSkin=-1;dashboard.striker.lobbyCanvas.SetActive(true);}
  public void Select(int index){if(index!=0)return;selected=0;notice.text="";Refresh();}
  public void PurchaseOrEquip()
  {
   string id=dashboard.ActiveUnit.id;
   if(selected>0)return;
   PlayerProgress.EquipSkin(id,0);notice.text="DESIGN EQUIPPED";Refresh();
  }
  void Refresh()
  {
   var unit=dashboard.ActiveUnit;if(unit==null)return;shown=unit.id;version=PlayerProgress.Version;selected=0;
   title.text=unit.displayName+"  /  SKIN COLLECTION";wallet.text="CUSTOM SKINS  /  MORE DESIGNS COMING SOON";
   for(int i=0;i<3;i++)
   {
    bool comingSoon=i>0;
    bool equipped=!comingSoon&&PlayerProgress.EquippedSkin(unit.id)==0;
    portraits[i].sprite=unit.CardPortrait;portraits[i].color=GundamSkinBinding.Tint(i);
    states[i].text=comingSoon?"COMING SOON":(equipped?"SELECTED  /  EQUIPPED":"DEFAULT  /  AVAILABLE");
    lockBadges[i].SetActive(false);
    cards[i].interactable=!comingSoon;
    states[i].color=comingSoon?new Color(1f,.78f,.38f,.95f):ProgressionUi.Cyan;
    var hover=cards[i].GetComponent<LobbyHover>();hover.normal=i==selected?new Color(.035f,.18f,.24f,.97f):new Color(.025f,.07f,.10f,.96f);hover.hover=i==selected?new Color(.045f,.23f,.30f,.98f):hover.normal;hover.pressed=i==selected?new Color(.055f,.25f,.32f,.99f):hover.normal;
    var s=cards[i].GetComponent<LobbyShape>();s.color=hover.normal;s.border=i==selected?ProgressionUi.Cyan:new Color(.13f,.28f,.34f);s.thickness=i==selected?2:1;s.SetVerticesDirty();
   }
   bool isEquipped=PlayerProgress.EquippedSkin(unit.id)==0;
   detail.text=names[0]+"\nSTANDARD FACTORY FINISH";
   action.GetComponentInChildren<TMP_Text>().text=isEquipped?"EQUIPPED":"EQUIP DESIGN";
   action.interactable=!isEquipped;
   skinBinding.previewSkin=0;
  }
  void Update(){if(!IsOpen||LobbyServices.BlocksInput)return;if(version!=PlayerProgress.Version||shown!=dashboard.ActiveUnit.id)Refresh();if(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)Close();}
 }
}
