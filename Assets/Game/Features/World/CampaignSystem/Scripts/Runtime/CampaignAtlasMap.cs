using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.EventSystems;

namespace GundamCampaign
{
    public sealed class CampaignAtlasMap : MonoBehaviour
    {
        public CampaignDefinition definition;
        CampaignFlow flow;
        Canvas canvas;
        CanvasGroup controls;
        RectTransform viewport,content,markers;
        RawImage painting,ambience;
        Image curtain;
        Text title,subtitle,infoTitle,info,progress,tag;
        Button back,action;
        GameObject briefing;
        Font font;
        Texture2D icons;
        Sprite disc,ring;
        int region=-1,inspected;
        bool inspectingRegion,animating,dragging,cinematic;
        float zoom=1,worldZoom=1,clickAfter,fromZoom,toZoom;
        Vector2 pan,worldPan,lastSize,fromPan,toPan;
        Vector2[] savedPan=new Vector2[6];
        float[] savedZoom={1,1,1,1,1,1};
        public int SelectedRegion=>region;
        public bool IsRegionView=>region>=0;
        public bool IsAnimating=>animating;
        public float ZoomScale=>zoom;
        public Texture2D CurrentArtwork=>painting?painting.texture as Texture2D:null;
        public RectTransform ContentRect=>content;
        public RectTransform ViewportRect=>viewport;
        public int VisibleMarkerCount=>markers?markers.GetComponentsInChildren<CampaignAtlasMarker>().Length:0;
        bool CanClick=>!animating&&!flow.Busy&&!dragging&&Time.unscaledTime>clickAfter;
        void Awake()
        {
            if(!definition)definition=Resources.Load<CampaignDefinition>("CampaignDefinition");flow=CampaignFlow.Ensure();savedPan=flow.AtlasRegionPan;savedZoom=flow.AtlasRegionZoom;worldPan=flow.AtlasWorldPan;worldZoom=flow.AtlasWorldZoom;Build();
            int initial=-1;
            if(flow.Progress.Data.regionView)
            {
                initial=Array.FindIndex(definition.regions,r=>r.id==flow.Progress.Data.lastRegionId);
                if(initial<0){var m=definition.Find(flow.Progress.Data.lastSelectedMissionId);if(m!=null)initial=m.region;}
            }
            ApplyView(initial);
        }
        RectTransform R(string name,Transform parent,Vector2 min,Vector2 max)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;return r;
        }
        Image Panel(string name,Transform parent,Color color,Vector2 min,Vector2 max)
        {var im=R(name,parent,min,max).gameObject.AddComponent<Image>();im.color=color;im.raycastTarget=false;return im;}
        Text T(string name,Transform parent,string text,int size,Color color,Vector2 min,Vector2 max,TextAnchor align=TextAnchor.UpperLeft)
        {
            var t=R(name,parent,min,max).gameObject.AddComponent<Text>();t.font=font;t.text=text;t.fontSize=size;t.color=color;t.alignment=align;t.raycastTarget=false;t.supportRichText=false;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;return t;
        }
        Button B(string name,Transform parent,string text,Vector2 min,Vector2 max,Action callback)
        {
            var r=R(name,parent,min,max);var im=r.gameObject.AddComponent<Image>();im.color=new Color(.06f,.13f,.15f,.95f);var b=r.gameObject.AddComponent<Button>();
            var c=b.colors;c.highlightedColor=new Color(.65f,.97f,.87f);c.pressedColor=new Color(.45f,.75f,.65f);b.colors=c;
            T("Label",r,text,16,new Color(.78f,.91f,.85f),Vector2.zero,Vector2.one,TextAnchor.MiddleCenter);b.onClick.AddListener(()=>callback());return b;
        }
        void Build()
        {
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root=R("Illustrated Atlas Canvas",transform,Vector2.zero,Vector2.one);canvas=root.gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=20;
            var scaler=root.gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.matchWidthOrHeight=.5f;
            root.gameObject.AddComponent<GraphicRaycaster>();controls=root.gameObject.AddComponent<CanvasGroup>();
            Panel("Ink backdrop",root,new Color(.018f,.041f,.055f),Vector2.zero,Vector2.one);
            ambience=R("Painted atmosphere",root,Vector2.zero,Vector2.one).gameObject.AddComponent<RawImage>();ambience.color=new Color(.23f,.31f,.36f,.32f);ambience.raycastTarget=false;
            viewport=R("Map viewport",root,Vector2.zero,Vector2.one);var hit=viewport.gameObject.AddComponent<Image>();hit.color=new Color(.02f,.04f,.055f,.65f);viewport.gameObject.AddComponent<RectMask2D>();viewport.gameObject.AddComponent<CampaignAtlasInput>().map=this;
            content=R("Image coordinate space",viewport,Vector2.one*.5f,Vector2.one*.5f);content.pivot=Vector2.one*.5f;
            painting=R("Artwork · aspect fit",content,Vector2.zero,Vector2.one).gameObject.AddComponent<RawImage>();painting.raycastTarget=true;
            markers=R("UI markers and route",content,Vector2.zero,Vector2.one);
            Panel("Header",root,new Color(.012f,.034f,.045f,.91f),new Vector2(0,.907f),Vector2.one);
            T("Eyebrow",root,"GUNDAM / CAMPAIGN ATLAS",12,new Color(.55f,.78f,.69f),new Vector2(.019f,.973f),new Vector2(.37f,.994f));
            title=T("Title",root,"BẢN ĐỒ THẾ GIỚI",26,Color.white,new Vector2(.018f,.931f),new Vector2(.39f,.974f));
            subtitle=T("Breadcrumb",root,"THẾ GIỚI / TỔNG QUAN",11,new Color(.75f,.83f,.78f),new Vector2(.019f,.909f),new Vector2(.39f,.932f));
            for(int i=0;i<6;i++){int index=i;float x=.405f+i*.096f;B("Region shortcut · "+definition.regions[i].id,root,definition.regions[i].title,new Vector2(x,.949f),new Vector2(x+.090f,.989f),()=>OpenRegion(index));}
            T("Help",root,"CUỘN: ZOOM    ·    KÉO: DI CHUYỂN    ·    HOME: TOÀN CẢNH",12,new Color(.67f,.80f,.77f),new Vector2(.405f,.913f),new Vector2(.975f,.940f),TextAnchor.MiddleRight);
            var card=R("Compact briefing",root,new Vector2(.015f,.57f),new Vector2(.265f,.889f));briefing=card.gameObject;var cardImage=briefing.AddComponent<Image>();cardImage.color=new Color(.012f,.034f,.045f,.94f);
            tag=T("Info eyebrow",card,"KHÁM PHÁ THẾ GIỚI",12,new Color(.52f,.81f,.69f),new Vector2(.055f,.865f),new Vector2(.86f,.955f));
            infoTitle=T("Info title",card,"Sáu chiến tuyến",22,Color.white,new Vector2(.055f,.67f),new Vector2(.945f,.865f));
            info=T("Info",card,"",14,new Color(.73f,.83f,.80f),new Vector2(.055f,.235f),new Vector2(.945f,.66f));
            action=B("Selected action",card,"XEM KHU VỰC",new Vector2(.055f,.045f),new Vector2(.945f,.195f),()=>{if(CanClick){if(inspectingRegion)OpenRegion(inspected);else flow.Enter(definition.missions[inspected]);}});
            B("Hide details",card,"×",new Vector2(.88f,.87f),new Vector2(.97f,.97f),()=>briefing.SetActive(false));
            Panel("Footer",root,new Color(.012f,.03f,.04f,.92f),Vector2.zero,new Vector2(1,.072f));
            progress=T("Progress",root,"",14,new Color(.52f,.9f,.73f),new Vector2(.016f,.019f),new Vector2(.415f,.055f));
            B("Return to lobby",root,"← SẢNH CHỜ",new Vector2(.425f,.014f),new Vector2(.545f,.058f),()=>flow.OpenLobby());
            back=B("Back to world",root,"← THẾ GIỚI",new Vector2(.555f,.014f),new Vector2(.675f,.058f),ShowWorld);
            B("Fit",root,"XEM TOÀN ẢNH",new Vector2(.685f,.014f),new Vector2(.815f,.058f),Fit);
            B("Free environments",root,"10 BẢN ĐỒ TỰ DO",new Vector2(.825f,.014f),new Vector2(.985f,.058f),()=>flow.OpenFreeplay());
            curtain=Panel("Local image transition",root,Color.clear,Vector2.zero,Vector2.one);
            if(!EventSystem.current){var e=new GameObject("Atlas EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));e.transform.SetParent(transform,false);e.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();}
            var cameraObject=new GameObject("Atlas background · no world rendering",typeof(Camera),typeof(AudioListener));cameraObject.transform.SetParent(transform,false);var camera=cameraObject.GetComponent<Camera>();camera.cullingMask=0;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.01f,.03f,.04f);camera.orthographic=true;
            MakeIcons();
        }
        void MakeIcons()
        {
            icons=new Texture2D(128,64,TextureFormat.RGBA32,false){filterMode=FilterMode.Bilinear};var px=new Color[8192];
            for(int y=0;y<64;y++)for(int x=0;x<128;x++){float d=Vector2.Distance(new Vector2(x%64,y),Vector2.one*31.5f);float a=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(29,31,d));if(x>=64)a*=Mathf.SmoothStep(0,1,Mathf.InverseLerp(24,26,d));px[y*128+x]=new Color(1,1,1,a);}icons.SetPixels(px);icons.Apply();disc=Sprite.Create(icons,new Rect(0,0,64,64),Vector2.one*.5f);ring=Sprite.Create(icons,new Rect(64,0,64,64),Vector2.one*.5f);
        }
        public void OpenRegion(int index)
        {
            if(animating||flow.Busy||index<0||index>=6||index==region)return;
            if(!definition.regions[index].artwork){info.text="Ảnh khu vực chưa sẵn sàng.";return;}StartCoroutine(ChangeView(index));
        }
        public void ShowWorld(){if(!animating&&!flow.Busy&&IsRegionView)StartCoroutine(ChangeView(-1));}
        IEnumerator ChangeView(int next)
        {
            animating=true;Remember();cinematic=true;var initialPan=pan;float initialZoom=zoom,targetZoom=Mathf.Min(zoom*1.85f,4);var targetPan=PanFor(next>=0?definition.regions[next].worldUV:Vector2.one*.5f,targetZoom);float t=0;
            while(t<.43f){t+=Time.unscaledDeltaTime;float s=Mathf.SmoothStep(0,1,t/.43f);zoom=Mathf.Lerp(initialZoom,targetZoom,s);pan=Vector2.Lerp(initialPan,targetPan,s);ApplyTransform();yield return null;}
            t=0;while(t<.18f){t+=Time.unscaledDeltaTime;curtain.color=new Color(.01f,.025f,.04f,Mathf.Clamp01(t/.18f));yield return null;}
            cinematic=false;ApplyView(next);yield return null;t=0;
            while(t<.24f){t+=Time.unscaledDeltaTime;curtain.color=new Color(.01f,.025f,.04f,1-Mathf.Clamp01(t/.24f));yield return null;}curtain.color=Color.clear;animating=false;
        }
        void Remember(){if(IsRegionView){savedPan[region]=pan;savedZoom[region]=zoom;}else{worldPan=pan;worldZoom=zoom;flow.AtlasWorldPan=pan;flow.AtlasWorldZoom=zoom;}}
        void ApplyView(int index)
        {
            region=index;painting.texture=index<0?definition.worldArtwork:definition.regions[index].artwork;ambience.texture=painting.texture;zoom=index<0?worldZoom:savedZoom[index];pan=index<0?worldPan:savedPan[index];
            title.text=index<0?"BẢN ĐỒ THẾ GIỚI":definition.regions[index].title;subtitle.text=index<0?"THẾ GIỚI / TỔNG QUAN":"THẾ GIỚI / "+definition.regions[index].title;back.gameObject.SetActive(index>=0);
            foreach(Transform child in markers){child.gameObject.SetActive(false);Destroy(child.gameObject);}
            if(index<0)
            {
                for(int i=0;i<6;i++)CreateMarker(i,true,definition.regions[i].worldUV);
                tag.text="KHÁM PHÁ THẾ GIỚI";infoTitle.text="Sáu chiến tuyến";info.text="Chọn chấm xanh trên tranh để mở khu vực. Mỗi khu vực có 5 màn.";action.gameObject.SetActive(false);briefing.SetActive(false);
            }
            else
            {
                var rr=R("Dotted route · editable UV",markers,Vector2.zero,Vector2.one);rr.gameObject.AddComponent<CanvasRenderer>();var route=rr.gameObject.AddComponent<CampaignRouteGraphic>();route.raycastTarget=false;route.uv=definition.regions[index].routeUV;
                for(int i=0;i<definition.missions.Length;i++)if(definition.missions[i].region==index)CreateMarker(i,false,definition.missions[i].mapUV);
                var last=definition.Find(flow.Progress.Data.lastSelectedMissionId);int selected=last!=null&&last.region==index?Array.IndexOf(definition.missions,last):Array.FindIndex(definition.missions,m=>m.region==index);Inspect(selected,false);
            }
            flow.Progress.Data.regionView=index>=0;flow.Progress.Data.lastRegionId=index<0?"":definition.regions[index].id;flow.Progress.Save();FitSize();
            progress.text=flow.Progress.Count(definition)+" / 30 NHIỆM VỤ HOÀN THÀNH"+(index>=0?"   ·   "+flow.Progress.Count(definition,index)+" / 5 TRONG KHU VỰC":"   ·   CHỌN CHẤM XANH ĐỂ KHÁM PHÁ");
        }
        Image Icon(string name,Transform parent,Sprite sprite,float size,Color color)
        {
            var r=R(name,parent,Vector2.one*.5f,Vector2.one*.5f);r.sizeDelta=Vector2.one*size;var im=r.gameObject.AddComponent<Image>();im.sprite=sprite;im.color=color;im.raycastTarget=false;return im;
        }
        void CreateMarker(int index,bool isRegion,Vector2 uv)
        {
            var r=R((isRegion?"Region pin · ":"Mission node · ")+(isRegion?definition.regions[index].id:definition.missions[index].id),markers,new Vector2(uv.x,1-uv.y),new Vector2(uv.x,1-uv.y));r.sizeDelta=Vector2.one*58;
            var hit=r.gameObject.AddComponent<Image>();hit.color=Color.clear;var button=r.gameObject.AddComponent<Button>();button.transition=Selectable.Transition.None;
            var node=r.gameObject.AddComponent<CampaignAtlasMarker>();node.map=this;node.index=index;node.region=isRegion;
            bool open=isRegion||flow.Progress.Unlocked(definition.missions[index]),done=!isRegion&&flow.Progress.Completed(definition.missions[index].id);
            float size=isRegion?17:30+definition.missions[index].level*2;
            Color c=isRegion?new Color(.33f,.94f,.62f):definition.missions[index].Preview?new Color(.45f,.85f,.92f):definition.missions[index].level<3?new Color(1,.78f,.26f):definition.missions[index].level==3?new Color(1,.52f,.2f):new Color(.97f,.25f,.19f);if(!open)c=Color.Lerp(c,new Color(.17f,.20f,.23f),.65f);
            Icon("Ink backing",r,disc,size+6,new Color(.01f,.04f,.05f,.97f));Icon("Marker",r,disc,size,c);
            var pulse=Icon("Status ring",r,ring,size+9,done?new Color(.33f,1,.65f):new Color(c.r,c.g,c.b,open?.65f:.28f));if(open&&!done){node.pulse=pulse.rectTransform;node.baseSize=size;}
            if(!isRegion)
            {
                var m=definition.missions[index];T("Number",r,m.level.ToString("00"),15,new Color(.08f,.10f,.10f),new Vector2(.1f,.25f),new Vector2(.9f,.75f),TextAnchor.MiddleCenter);
                var label=T("Status",r,done?"✓":!open?"KHÓA":!m.Preview&&m.level==5?"CHỈ HUY":"",11,Color.white,new Vector2(-.4f,-.28f),new Vector2(1.4f,.12f),TextAnchor.MiddleCenter);var stroke=label.gameObject.AddComponent<Outline>();stroke.effectColor=Color.black;stroke.effectDistance=Vector2.one;
            }
            else if(index==5)T("Orbit sign",r,"↗",12,new Color(.015f,.12f,.07f),new Vector2(.2f,.25f),new Vector2(.8f,.75f),TextAnchor.MiddleCenter);
            button.onClick.AddListener(()=>{if(!CanClick)return;if(isRegion)OpenRegion(index);else{Inspect(index,false);if(open)flow.Enter(definition.missions[index]);}});
        }
        public void Inspect(int index,bool isRegion)
        {
            briefing.SetActive(true);
            inspected=index;inspectingRegion=isRegion;action.gameObject.SetActive(true);
            if(isRegion)
            {
                var r=definition.regions[index];tag.text="KHU VỰC / "+(index+1).ToString("00");infoTitle.text=r.title;info.text=r.subtitle+"\n"+flow.Progress.Count(definition,index)+" / 5 nhiệm vụ hoàn thành";action.GetComponentInChildren<Text>().text="XEM KHU VỰC";action.interactable=true;
            }
            else
            {
                var m=definition.missions[index];bool open=flow.Progress.Unlocked(m);tag.text=(m.Preview?"ĐIỂM CHIẾN ĐẤU / ":"NHIỆM VỤ / ")+m.level.ToString("00");infoTitle.text=m.title;
                string state=open?(flow.Progress.Completed(m.id)?"ĐÃ HOÀN THÀNH":"SẴN SÀNG TRIỂN KHAI"):"CHƯA MỞ\nHoàn thành: "+(definition.Find(m.prerequisite)?.title??"màn trước");
                info.text=state+"\n"+m.EnemyCount+" đối thủ · "+(m.Preview?"Trận thử nghiệm 1 đấu 1":m.level==5?"Chỉ huy và hộ vệ":"Độ khó cấp "+m.level);
                action.GetComponentInChildren<Text>().text="VÀO CHIẾN TRƯỜNG";action.interactable=open;
            }
        }
        void LateUpdate()
        {
            controls.interactable=!animating&&!flow.Busy;controls.blocksRaycasts=!flow.Busy;if(viewport.rect.size!=lastSize)FitSize();
            if(Keyboard.current!=null&&!animating&&!flow.Busy){if(Keyboard.current.homeKey.wasPressedThisFrame)Fit();if(Keyboard.current.escapeKey.wasPressedThisFrame&&IsRegionView)ShowWorld();}
        }
        void FitSize()
        {
            if(!painting.texture)return;Canvas.ForceUpdateCanvases();lastSize=viewport.rect.size;float ratio=(float)painting.texture.width/painting.texture.height;float h=lastSize.y,w=h*ratio;if(w>lastSize.x){w=lastSize.x;h=w/ratio;}content.sizeDelta=new Vector2(w,h);ApplyTransform();
        }
        Vector2 Clamp(Vector2 p,float scale){var bounds=Vector2.Max(Vector2.zero,(content.sizeDelta*scale-viewport.rect.size)*.5f);return new Vector2(Mathf.Clamp(p.x,-bounds.x,bounds.x),Mathf.Clamp(p.y,-bounds.y,bounds.y));}
        Vector2 PanFor(Vector2 uv,float scale)
        {var p=-new Vector2((uv.x-.5f)*content.sizeDelta.x,(.5f-uv.y)*content.sizeDelta.y)*scale;return cinematic?p:Clamp(p,scale);}
        void ApplyTransform(){content.localScale=Vector3.one*zoom;if(!cinematic)pan=Clamp(pan,zoom);content.anchoredPosition=pan;}
        public void Fit(){if(animating||flow.Busy)return;zoom=1;pan=Vector2.zero;ApplyTransform();Remember();}
        public void StartDrag(){if(!animating&&!flow.Busy)dragging=true;}
        public void Drag(Vector2 delta){if(dragging&&!animating&&!flow.Busy){pan+=delta/canvas.scaleFactor;ApplyTransform();}}
        public void EndDrag(){if(dragging){dragging=false;clickAfter=Time.unscaledTime+.12f;Remember();}}
        public void ScrollAt(Vector2 screenPosition,float delta)
        {
            if(animating||flow.Busy)return;RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport,screenPosition,null,out var p);float old=zoom;zoom=Mathf.Clamp(zoom*Mathf.Pow(1.14f,delta),1,4);pan=p-(p-pan)*(zoom/old);ApplyTransform();Remember();
        }
        public void BeginZoom(CampaignMission mission){if(region!=mission.region)ApplyView(mission.region);Remember();cinematic=true;fromZoom=zoom;toZoom=Mathf.Min(zoom*2.1f,4.5f);fromPan=pan;toPan=PanFor(mission.mapUV,toZoom);}
        public void Zoom(float t){zoom=Mathf.Lerp(fromZoom,toZoom,t);pan=Vector2.Lerp(fromPan,toPan,t);ApplyTransform();}
        public Vector2 ScreenPointForUV(Vector2 uv)=>RectTransformUtility.WorldToScreenPoint(null,content.TransformPoint(new Vector3((uv.x-.5f)*content.rect.width,(.5f-uv.y)*content.rect.height,0)));
        public void ShowRegionImmediate(int index){ApplyView(index);}
        public void ShowWorldImmediate(){ApplyView(-1);}
        void OnDestroy(){if(disc)Destroy(disc);if(ring)Destroy(ring);if(icons)Destroy(icons);}
    }
}
