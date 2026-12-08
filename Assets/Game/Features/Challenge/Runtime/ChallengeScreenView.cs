using System;
using GundamGame.CombatDemo;
using GundamGame.Story;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GundamGame.Story.StoryHudUi;

namespace GundamGame.Challenge
{
    public sealed class ChallengeScreenView : MonoBehaviour
    {
        public RectTransform safeArea, frame, content;
        public CanvasGroup contentGroup;
        public Button backButton, deployButton, inviteButton;
        public TMP_Text inviteLabel;
        public Button[] planetButtons = new Button[5], skillButtons = new Button[4];
        public Image[] planetImages = new Image[5];
        public ChallengeMapGraphic[] rings = new ChallengeMapGraphic[5];
        public TMP_Text[] planetLabels = new TMP_Text[5], planetStates = new TMP_Text[5];
        public TMP_Text[] stats = new TMP_Text[6], skillCosts = new TMP_Text[4];
        public TMP_Text selectedName, coordinates, bossName, bossRole, progress, unitName, unitStats;
        public TMP_Text coins, crystals, deployLabel, message, missionState;
        public Image bossArt, mapArt;
        public MechaPlateGraphic bossPlate, deployPlate;
        public ChallengeMapGraphic route;
        public GameObject skillPopup;
        public TMP_Text skillTitle, skillDetail;
        public Button skillClose;
        ChallengeSelectionUI owner;
        ChallengeSelectionTheme theme;
        int walletVersion = -1, screenW, screenH;
        Rect lastSafe;
        int selected;
        public float ContentAlpha => contentGroup ? contentGroup.alpha : 0;

        public void Bind(ChallengeSelectionUI controller, ChallengeSelectionTheme presentation)
        {
            owner = controller; theme = presentation;
            backButton.onClick.RemoveAllListeners();backButton.onClick.AddListener(owner.Close);
            deployButton.onClick.RemoveAllListeners();deployButton.onClick.AddListener(owner.DeploySelected);
            EnsureInviteButton();
            GundamLobby.OnlineSquadPanel.SquadChanged -= RefreshInviteBadge;
            GundamLobby.OnlineSquadPanel.SquadChanged += RefreshInviteBadge;
            RefreshInviteBadge();
            for(int i=0;i<5;i++)
            {
                int id=i;planetButtons[i].onClick.RemoveAllListeners();planetButtons[i].onClick.AddListener(()=>owner.SelectPlanet(id));
                var art=theme?theme.At(i):null;
                planetImages[i].sprite=art?.planetArt;
                planetImages[i].enabled=planetImages[i].sprite;
            }
            for(int i=0;i<4;i++)
            {int id=i;skillButtons[i].onClick.RemoveAllListeners();skillButtons[i].onClick.AddListener(()=>ShowSkill(id));}
            skillClose.onClick.RemoveAllListeners();skillClose.onClick.AddListener(()=>DismissSkill());
            skillPopup.SetActive(false);SetTransition(0);RefreshWallet();
        }

        public void Refresh(ChallengeSelectionUI controller, ChallengeSelectionTheme presentation)
        {
            selected=controller.SelectedPlanet;
            var stage=controller.SelectedStage;var boss=stage?stage.challengeBoss:null;
            var art=presentation?presentation.At(selected):null;
            Color accent=art?.accent??Cyan;
            int clears=0;
            for(int i=0;i<5;i++)
            {
                bool clear=PlayerPrefs.GetInt("Gundam.Challenge.Cleared."+i,0)>0;
                if(clear)clears++;
                bool available=controller.CanStartPlanet(i);
                planetStates[i].text=(i==selected?"[ SELECTED ]  ":"")+(clear?"CLEAR":available?"READY":"UNAVAILABLE");
                planetStates[i].color=i==selected?accent:clear?Green:Muted;
                planetLabels[i].color=i==selected?White:Muted;
                planetImages[i].color=available?Color.white:new Color(.44f,.51f,.60f);
                rings[i].color=i==selected?accent:new Color(.25f,.48f,.58f,.26f);
                // Keep every authored planet visible and directly selectable.
                rings[i].gameObject.SetActive(true);
                planetButtons[i].transform.localScale=Vector3.one*(i==selected?1.1f:.94f);
            }
            route.Refresh();progress.text=$"CONQUEST RECORD   {clears:00} / 05 CLEARED";
            selectedName.text=boss?boss.planetName:"UNKNOWN SECTOR";
            selectedName.color=accent;
            coordinates.text=$"SECTOR 0{selected+1}  /  "+(stage?stage.locationName.ToUpperInvariant():"NO SIGNAL");
            bossName.text=boss?boss.displayName:"DOSSIER UNAVAILABLE";
            bossRole.text=art?.tacticalRole??"PLANETARY GUARDIAN";
            bossPlate.TintEdge(new Color(accent.r,accent.g,accent.b,.6f));
            bossArt.sprite=art?.bossArt;
            if(!bossArt.sprite&&stage&&stage.opponents.Length>0&&stage.opponents[0])bossArt.sprite=stage.opponents[0].portrait;
            bossArt.enabled=bossArt.sprite;
            mapArt.sprite=stage?stage.thumbnail:null;mapArt.enabled=mapArt.sprite;
            int[] values=boss?new[]{boss.maxHP,boss.attack,boss.defense,boss.speed,boss.breakDamage,boss.maxArmor}:new int[6];
            string[] names={"MAX HP","ATTACK","DEFENSE","SPEED","BREAK DMG","ARMOR"};
            for(int i=0;i<6;i++)stats[i].text=$"<size=55%><color=#91B2C3>{names[i]}</color></size>\n{values[i]:N0}";
            for(int i=0;i<4;i++)
            {
                bool valid=boss&&boss.skills!=null&&i<boss.skills.Length&&boss.skills[i]!=null;
                skillButtons[i].interactable=valid;
                skillCosts[i].text=valid?$"{boss.skills[i].burstCost} BURST":"--";
            }
            bool ready=controller.CanStartPlanet(selected);
            deployButton.interactable=ready;
            deployLabel.text=ready?"START":"UNAVAILABLE";
            deployPlate.TintEdge(ready?Amber:Line);
            deployPlate.top=ready?new Color(.30f,.19f,.07f):new Color(.08f,.11f,.14f);
            deployPlate.SetVerticesDirty();
            missionState.text=ready?"BOSS ENCOUNTER  /  "+(PlayerPrefs.GetInt("Gundam.Challenge.Cleared."+selected,0)>0?"CLEARED":"READY TO START"):"BATTLEFIELD UNAVAILABLE";
            missionState.color=ready?accent:Muted;
            message.text=ready?"Inspect boss skills before starting.":"Battlefield data or Build Settings entry is unavailable.";
            var unit=GameSessionManager.EquippedGundam;
            unitName.text=unit?unit.displayName:"NO UNIT EQUIPPED";
            string id=PlayerSelectionData.EquippedId;
            unitStats.text=unit?$"ATK {GundamLobby.PlayerProgress.Scaled(id,unit.attack,"attack")}   DEF {GundamLobby.PlayerProgress.Scaled(id,unit.defense,"defense")}   SPD {GundamLobby.PlayerProgress.Scaled(id,unit.speed,"speed")}  /  BURST 2/5":"Return to the Lobby to select a playable unit.";
            DismissSkill();RefreshWallet();RefreshInviteBadge();
        }

        void OnDestroy()
        {
            GundamLobby.OnlineSquadPanel.SquadChanged -= RefreshInviteBadge;
        }

        void EnsureInviteButton()
        {
            if (inviteButton || !deployPlate) return;
            var deployRt = deployPlate.rectTransform;
            deployRt.anchorMin = new Vector2(.505f, .022f);
            deployRt.anchorMax = new Vector2(.945f, .095f);
            deployRt.offsetMin = deployRt.offsetMax = Vector2.zero;

            var card = deployPlate.transform.parent;
            var invPlate = Plate(card, "Invite Co-op", .055f, .022f, .485f, .095f, Cyan, 12);
            invPlate.top = new Color(.04f, .19f, .27f);
            invPlate.SetVerticesDirty();
            inviteButton = Button(invPlate, () => { if (owner) owner.OpenCoopInvite(); });
            var f = deployLabel ? deployLabel.font : Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            inviteLabel = Text(invPlate.transform, "Invite label", "+ INVITE CO-OP", f, .04f, 0, .96f, 1, 18, White, TextAlignmentOptions.Center, true);
        }

        public void RefreshInviteBadge()
        {
            if (!inviteLabel) return;
            string code = GundamLobby.OnlineSquadPanel.ActiveRoomCode;
            int count = GundamLobby.OnlineSquadPanel.ActivePlayerCount;
            inviteLabel.text = string.IsNullOrEmpty(code)
                ? "+ INVITE CO-OP"
                : $"SQUAD {count}/4 [{code}]";
        }

        public void RefreshWallet()
        {
            if(walletVersion==GundamLobby.PlayerProgress.Version)return;
            walletVersion=GundamLobby.PlayerProgress.Version;
            coins.text=GundamLobby.PlayerProgress.Credits.ToString("N0");
            crystals.text=GundamLobby.PlayerProgress.Crystals.ToString("N0");
        }
        public void ApplySafeArea()
        {
            Rect safe=Screen.safeArea;
            if(screenW==Screen.width&&screenH==Screen.height&&lastSafe==safe)return;
            screenW=Screen.width;screenH=Screen.height;lastSafe=safe;
            if(screenW<1||screenH<1)return;
            safeArea.anchorMin=new(safe.xMin/screenW,safe.yMin/screenH);
            safeArea.anchorMax=new(safe.xMax/screenW,safe.yMax/screenH);
            safeArea.offsetMin=safeArea.offsetMax=Vector2.zero;
        }
        public void SetInput(bool enabled) { contentGroup.interactable=enabled; }
        public void SetTransition(float alpha)
        {contentGroup.alpha=alpha;content.anchoredPosition=new Vector2(0,(1-alpha)*14);}
        public void ShowMessage(string text) => message.text=text;
        public void ShowLoading(string planet)
        {DismissSkill();SetInput(false);SetTransition(1);deployButton.interactable=false;deployLabel.text="STARTING  //  "+planet;message.text="Preparing battlefield and combat package...";}
        public void SetLoadingProgress(float value)=>message.text=$"LOADING BATTLEFIELD  //  {Mathf.Clamp01(value/.9f):P0}";
        public bool DismissSkill()
        {if(!skillPopup||!skillPopup.activeSelf)return false;skillPopup.SetActive(false);return true;}
        public void ShowSkill(int index)
        {
            var boss=owner.SelectedStage?owner.SelectedStage.challengeBoss:null;
            if(!boss||boss.skills==null||index>=boss.skills.Length||boss.skills[index]==null)return;
            var skill=boss.skills[index];skillPopup.SetActive(true);skillPopup.transform.SetAsLastSibling();
            skillTitle.text=skill.name.ToUpperInvariant();
            skillDetail.text=$"SKILL {index+1}  //  {skill.burstCost} BURST\n\n"+
                $"{(skill.melee?"CLOSE COMBAT":"RANGED / ENERGY")}  /  {skill.hitTimes.Length} IMPACT(S)\n"+
                $"Total attack multiplier  {skill.TotalMultiplier:0.##}x\nArmor ATK scale  {skill.armorAttackScale:0.##}x  /  Break scale  {skill.armorBreakScale:0.##}x\n"+
                $"First impact  {(skill.hitTimes.Length>0?skill.hitTimes[0]:0):0.##}s  /  Recovery  {skill.recovery:0.##}s"+
                (skill.restoreArmor>0?$"\nRestores {skill.restoreArmor} Armor":"")+(skill.drainBurst>0?$"\nDrains {skill.drainBurst} Burst":"");
        }

        public static ChallengeScreenView Create(Transform parent,ChallengeSelectionTheme theme)
        {
            var go=new GameObject("Challenge Planet Selection",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster),typeof(CanvasGroup));
            go.transform.SetParent(parent,false);
            var rootRect=(RectTransform)go.transform;rootRect.anchorMin=Vector2.zero;rootRect.anchorMax=Vector2.one;rootRect.offsetMin=rootRect.offsetMax=Vector2.zero;
            var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.overrideSorting=true;canvas.sortingOrder=180;
            go.GetComponent<CanvasGroup>().ignoreParentGroups=true;
            var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new(1920,1080);scaler.matchWidthOrHeight=.5f;
            var v=go.AddComponent<ChallengeScreenView>();
            Image(go.transform,"Opaque space backdrop",0,0,1,1,new Color(.008f,.018f,.034f,1)).raycastTarget=true;
            var space=Area(go.transform,"Deep space grid",0,0,1,1).gameObject.AddComponent<ChallengeMapGraphic>();space.kind=ChallengeMapGraphic.Kind.Space;space.raycastTarget=false;
            v.safeArea=Area(go.transform,"Safe area",0,0,1,1);
            v.frame=Area(v.safeArea,"16-9 tactical composition",0,0,1,1);
            var fit=v.frame.gameObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=16f/9;
            v.content=Area(v.frame,"Content",0,0,1,1);v.contentGroup=v.content.gameObject.AddComponent<CanvasGroup>();
            var f=Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            TMP_Text Label(Transform p,string n,string t,float x,float y,float xx,float yy,int size,Color c,bool bold=false,TextAlignmentOptions align=TextAlignmentOptions.MidlineLeft)
                =>Text(p,n,t,f,x,y,xx,yy,size,c,align,bold);
            var back=Plate(v.content,"Back",.03f,.90f,.15f,.963f,Line,12);v.backButton=Button(back,()=>{});
            Label(back.transform,"Label","ESC // BACK",0,0,1,1,22,White,true,TextAlignmentOptions.Center);
            Label(v.content,"Kicker","TACTICAL COMMAND  /  CHALLENGE",.18f,.949f,.65f,.98f,15,Muted);
            Label(v.content,"Title","SOLAR CONQUEST",.18f,.89f,.68f,.95f,43,White,true);
            v.coins=Label(v.content,"Coin value","",.75f,.9f,.84f,.945f,25,White,true);
            v.crystals=Label(v.content,"Crystal value","",.875f,.9f,.97f,.945f,25,Cyan,true);
            Label(v.content,"Coin label","COIN",.75f,.947f,.84f,.975f,13,Muted);
            Label(v.content,"Crystal label","MANACRYSTAL",.875f,.947f,.97f,.975f,13,Muted);
            Image(v.content,"Header divider",.03f,.875f,.97f,.876f,new Color(.27f,.61f,.72f,.32f));
            v.selectedName=Label(v.content,"Selected planet","MERCURY",.04f,.765f,.65f,.84f,58,Cyan,true);
            v.coordinates=Label(v.content,"Sector location","",.043f,.727f,.65f,.766f,16,Muted);
            v.progress=Label(v.content,"Conquest progress","",.043f,.665f,.65f,.705f,17,White);
            var map=Area(v.content,"Orbital route",.035f,.22f,.65f,.69f);
            v.route=map.gameObject.AddComponent<ChallengeMapGraphic>();v.route.kind=ChallengeMapGraphic.Kind.Route;v.route.raycastTarget=false;
            string[] names={"MERCURY","VENUS","MARS","JUPITER","SATURN"};
            for(int i=0;i<5;i++)
            {
                Vector2 p=ChallengeMapGraphic.Nodes[i];
                var node=Area(map,names[i]+" node",p.x-.085f,p.y-.17f,p.x+.085f,p.y+.17f);
                var square=Area(node,"Planet orbit",.02f,.19f,.98f,1);
                var aspect=square.gameObject.AddComponent<AspectRatioFitter>();aspect.aspectMode=AspectRatioFitter.AspectMode.FitInParent;aspect.aspectRatio=1;
                v.rings[i]=square.gameObject.AddComponent<ChallengeMapGraphic>();v.rings[i].kind=ChallengeMapGraphic.Kind.SelectionRing;
                v.rings[i].raycastTarget=true;v.planetButtons[i]=Button(v.rings[i],()=>{});
                v.planetImages[i]=Image(square,"Planet surface",.10f,.10f,.90f,.90f,Color.white);v.planetImages[i].preserveAspect=true;
                v.planetImages[i].sprite=theme?theme.At(i)?.planetArt:null;v.planetImages[i].enabled=v.planetImages[i].sprite;
                v.planetLabels[i]=Label(node,"Planet name",names[i],-.18f,-.15f,1.18f,.04f,22,White,true,TextAlignmentOptions.Center);
                v.planetStates[i]=Label(node,"Planet state","READY",-.28f,-.34f,1.28f,-.15f,12,Muted,false,TextAlignmentOptions.Center);
            }
            Label(v.content,"Map footer","ORBITAL ROUTE  /  05 PLANETARY GUARDIANS",.04f,.212f,.65f,.244f,13,Muted);
            Label(v.content,"Map hint","SELECT A PLANET TO REVIEW ITS BOSS DOSSIER",.04f,.176f,.65f,.207f,14,Muted);
            var unit=Plate(v.content,"Equipped unit",.04f,.065f,.65f,.155f,Line,14);
            Image(unit.transform,"Unit accent",.015f,.19f,.018f,.81f,Cyan);
            Label(unit.transform,"Label","SELECTED UNIT",.04f,.62f,.8f,.94f,12,Muted);
            v.unitName=Label(unit.transform,"Unit name","",.04f,.27f,.95f,.67f,25,White,true);
            v.unitStats=Label(unit.transform,"Unit combat summary","",.04f,.02f,.95f,.3f,15,Muted);
            v.bossPlate=Plate(v.content,"Boss dossier",.68f,.065f,.97f,.85f,Cyan,20);
            Transform card=v.bossPlate.transform;
            Label(card,"Dossier label","CLASSIFIED  //  BOSS DOSSIER",.055f,.945f,.945f,.983f,13,Muted);
            v.bossName=Label(card,"Boss name","",.055f,.882f,.945f,.945f,31,White,true);
            v.bossRole=Label(card,"Tactical role","",.055f,.845f,.945f,.883f,14,Cyan);
            v.mapArt=Image(card,"Battlefield context",.035f,.535f,.965f,.827f,new Color(.26f,.39f,.48f,.62f));
            var mask=v.mapArt.gameObject.AddComponent<RectMask2D>();
            v.bossArt=Image(card,"Boss hero render",.1f,.525f,.9f,.84f,Color.white);v.bossArt.preserveAspect=true;
            Label(card,"Stat label","CORE COMBAT SIGNATURE",.055f,.495f,.945f,.53f,12,Muted);
            for(int i=0;i<6;i++)
            {
                float x=.055f+(i%3)*.303f,top=.49f-(i/3)*.087f;
                Image(card,"Stat background "+i,x,top-.075f,x+.285f,top,new Color(.055f,.10f,.145f));
                v.stats[i]=Label(card,"Stat "+i,"",x+.012f,top-.075f,x+.277f,top,27,White,true);
            }
            v.missionState=Label(card,"Encounter state","",.055f,.275f,.945f,.31f,12,Cyan);
            Label(card,"Skills label","BOSS SKILLS  /  TAP TO INSPECT",.055f,.235f,.945f,.267f,12,Muted);
            for(int i=0;i<4;i++)
            {
                float x=.055f+i*.225f;var skill=Plate(card,"Inspect skill "+(i+1),x,.145f,x+.207f,.231f,i==3?Amber:Line,7);
                v.skillButtons[i]=Button(skill,()=>{});
                var glyph=Image(skill.transform,"Skill glyph",.24f,.34f,.76f,.93f,i==3?Amber:Cyan);glyph.preserveAspect=true;
                glyph.sprite=theme&&theme.skillGlyphs!=null&&i<theme.skillGlyphs.Length?theme.skillGlyphs[i]:null;glyph.enabled=glyph.sprite;
                v.skillCosts[i]=Label(skill.transform,"Burst cost","",.04f,.01f,.96f,.33f,11,White,false,TextAlignmentOptions.Center);
            }
            v.message=Label(card,"Status and lock condition","",.055f,.103f,.945f,.14f,12,Muted);
            var deploy=Plate(card,"Deploy",.055f,.022f,.945f,.095f,Amber,12);v.deployPlate=deploy;v.deployButton=Button(deploy,()=>{});
            v.deployLabel=Label(deploy.transform,"Deploy label","",.03f,0,.97f,1,24,White,true,TextAlignmentOptions.Center);
            var modal=Area(v.content,"Skill details modal",0,0,1,1);v.skillPopup=modal.gameObject;
            Image(modal,"Modal shade",0,0,1,1,new Color(.005f,.012f,.026f,.9f)).raycastTarget=true;
            var popup=Plate(modal,"Skill briefing",.22f,.24f,.78f,.76f,Cyan,18);
            v.skillTitle=Label(popup.transform,"Skill title","",.055f,.77f,.945f,.94f,31,White,true);
            v.skillDetail=Label(popup.transform,"Skill data","",.055f,.22f,.945f,.76f,24,Muted);v.skillDetail.textWrappingMode=TextWrappingModes.Normal;
            var close=Plate(popup.transform,"Close skill",.68f,.055f,.945f,.17f,Line,10);v.skillClose=Button(close,()=>{});
            Label(close.transform,"Label","BACK",0,0,1,1,21,White,true,TextAlignmentOptions.Center);
            v.skillPopup.SetActive(false);
            return v;
        }
    }
}
