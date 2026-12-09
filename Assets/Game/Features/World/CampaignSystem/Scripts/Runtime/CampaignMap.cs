using UnityEngine;
using UnityEngine.InputSystem;

namespace GundamCampaign
{
    public sealed class CampaignMap : MonoBehaviour
    {
        public CampaignDefinition definition;
        public Camera mapCamera;
        public Transform ground,orbital;
        CampaignFlow flow;
        bool orbit;
        int selectedRegion,focused;
        Vector3 target,homeTarget,zoomStart,zoomTarget,zoomLookStart,zoomLook;
        float distance=118,yaw,pitch=51,layerBlend;
        Vector3 layerFromPosition,layerFromTarget;
        bool changingLayer;
        Texture2D disc,ring;
        Material originalSky;
        public bool Orbit=>orbit;
        public int SelectedRegion=>selectedRegion;
        public void BuildVisuals()
        {
            if(!definition)definition=Resources.Load<CampaignDefinition>("CampaignDefinition");
            if(!transform.Find("Ground Diorama"))CampaignMapWorld.Build(transform,definition);
            ground=transform.Find("Ground Diorama");orbital=transform.Find("Orbital Diorama");
            if(!mapCamera)
            {
                var cameraObject=new GameObject("Campaign Camera",typeof(Camera),typeof(AudioListener));cameraObject.transform.SetParent(transform,false);mapCamera=cameraObject.GetComponent<Camera>();cameraObject.tag="MainCamera";
                mapCamera.fieldOfView=44;mapCamera.nearClipPlane=.1f;mapCamera.farClipPlane=500;mapCamera.rect=new Rect(0,0,.81f,1);mapCamera.clearFlags=CameraClearFlags.SolidColor;
            }
            if(!transform.Find("Cartographic Sun"))
            {
                var sun=new GameObject("Cartographic Sun",typeof(Light));sun.transform.SetParent(transform,false);sun.transform.rotation=Quaternion.Euler(42,-35,0);var l=sun.GetComponent<Light>();l.type=LightType.Directional;l.intensity=1.4f;l.color=new Color(1,.94f,.78f);l.shadows=LightShadows.Soft;
            }
            target=new Vector3(0,0,1);homeTarget=target;PositionCamera();
        }
        void Awake()
        {
            BuildVisuals();flow=CampaignFlow.Ensure();originalSky=RenderSettings.skybox;
            disc=Circle(false);ring=Circle(true);
            var saved=definition.Find(flow.Progress.Data.lastSelectedMissionId);
            if(saved!=null){selectedRegion=saved.region;focused=System.Array.IndexOf(definition.missions,saved);}
            SetLayer(flow.Progress.Data.orbit,false);
        }
        static Texture2D Circle(bool hollow)
        {
            var t=new Texture2D(64,64,TextureFormat.RGBA32,false){name="Campaign node icon",filterMode=FilterMode.Bilinear};var colors=new Color[4096];
            for(int y=0;y<64;y++)for(int x=0;x<64;x++){float d=Vector2.Distance(new Vector2(x,y),new Vector2(31.5f,31.5f));float a=1-Mathf.SmoothStep(29,31,d);if(hollow)a*=Mathf.SmoothStep(24,26,d);colors[y*64+x]=new Color(1,1,1,a);}t.SetPixels(colors);t.Apply();return t;
        }
        public void SetLayer(bool value,bool animate=true)
        {
            if(CampaignFlow.Transitioning)return;
            layerFromPosition=mapCamera.transform.position;layerFromTarget=target;
            orbit=value;ground.gameObject.SetActive(true);orbital.gameObject.SetActive(true);
            homeTarget=value?new Vector3(250,1,2):new Vector3(0,0,1);
            distance=value?100:118;yaw=0;pitch=value?40:51;target=homeTarget;
            RenderSettings.skybox=value?definition.skyMaterial:originalSky;
            mapCamera.clearFlags=value && definition.skyMaterial?CameraClearFlags.Skybox:CameraClearFlags.SolidColor;
            mapCamera.backgroundColor=value?new Color(.003f,.008f,.02f):new Color(.045f,.20f,.25f);
            layerBlend=animate?0:1;changingLayer=animate;
            if(!animate){ground.gameObject.SetActive(!value);orbital.gameObject.SetActive(value);PositionCamera();}
            if(flow!=null){flow.Progress.Data.orbit=value;flow.Progress.Save();}
        }
        public void FocusRegion(int region)
        {
            selectedRegion=region;bool value=definition.regions[region].orbit;
            if(value!=orbit)SetLayer(value);
            else {target=definition.regions[region].center+(value?new Vector3(250,0,0):Vector3.zero);distance=value?90:82;}
            focused=region*5;
        }
        void PositionCamera()
        {
            mapCamera.transform.position=target+Quaternion.Euler(pitch,yaw,0)*new Vector3(0,0,-distance);mapCamera.transform.LookAt(target);
        }
        void Update()
        {
            if(!Application.isPlaying||flow==null||flow.Busy)return;
            if(changingLayer)
            {
                layerBlend=Mathf.Clamp01(layerBlend+Time.unscaledDeltaTime/.95f);float t=Mathf.SmoothStep(0,1,layerBlend);
                Vector3 end=homeTarget+Quaternion.Euler(pitch,yaw,0)*new Vector3(0,0,-distance);
                mapCamera.transform.position=Vector3.Lerp(layerFromPosition,end,t)+Vector3.up*Mathf.Sin(t*Mathf.PI)*20;
                mapCamera.transform.LookAt(Vector3.Lerp(layerFromTarget,homeTarget,t));
                if(layerBlend>=1){changingLayer=false;ground.gameObject.SetActive(!orbit);orbital.gameObject.SetActive(orbit);}return;
            }
            var mouse=Mouse.current;var key=Keyboard.current;
            if(mouse!=null && mouse.position.ReadValue().x<Screen.width*.80f && mouse.position.ReadValue().y>Screen.height*.09f && mouse.position.ReadValue().y<Screen.height*.89f)
            {
                float scroll=mouse.scroll.ReadValue().y;if(Mathf.Abs(scroll)>0)distance=Mathf.Clamp(distance-scroll*.035f,46,155);
                var delta=mouse.delta.ReadValue();
                if(mouse.rightButton.isPressed){yaw+=delta.x*.14f;pitch=Mathf.Clamp(pitch-delta.y*.12f,35,75);}
                if(mouse.middleButton.isPressed){target+=mapCamera.transform.right*(-delta.x*.045f)+new Vector3(mapCamera.transform.forward.x,0,mapCamera.transform.forward.z)*(-delta.y*.045f);target=homeTarget+Vector3.ClampMagnitude(target-homeTarget,35);}
            }
            if(key!=null)
            {
                if(key.homeKey.wasPressedThisFrame){target=homeTarget;distance=orbit?100:118;yaw=0;pitch=orbit?40:51;}
                if(key.rightArrowKey.wasPressedThisFrame)focused=(focused+1)%30;
                if(key.leftArrowKey.wasPressedThisFrame)focused=(focused+29)%30;
                if(key.rightArrowKey.wasPressedThisFrame||key.leftArrowKey.wasPressedThisFrame){var m=definition.missions[focused];selectedRegion=m.region;if(definition.regions[m.region].orbit!=orbit)SetLayer(!orbit);}
                if(key.enterKey.wasPressedThisFrame)flow.Enter(definition.missions[focused]);
            }
            PositionCamera();
        }
        public void BeginZoom(CampaignMission mission)
        {
            zoomStart=mapCamera.transform.position;zoomLookStart=target;
            zoomLook=WorldAnchor(mission);zoomTarget=zoomLook+(zoomStart-zoomLook).normalized*Mathf.Max(14,Vector3.Distance(zoomStart,zoomLook)*.4f);
        }
        public void Zoom(float t){if(!mapCamera)return;mapCamera.transform.position=Vector3.Lerp(zoomStart,zoomTarget,t);mapCamera.transform.LookAt(Vector3.Lerp(zoomLookStart,zoomLook,t));}
        public Vector3 WorldAnchor(CampaignMission m)=>m.anchor+(definition.regions[m.region].orbit?new Vector3(250,0,0):Vector3.zero);
        Vector2 ScreenPoint(Vector3 world)
        {
            var p=mapCamera.WorldToScreenPoint(world);return new Vector2(p.x/Screen.width*1280,(Screen.height-p.y)/Screen.height*720);
        }
        static void Line(Vector2 a,Vector2 b,Color color,float width=2)
        {
            var matrix=GUI.matrix;var delta=b-a;GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg,a);CampaignUI.Rect(new Rect(a.x,a.y-width/2,delta.magnitude,width),color);GUI.matrix=matrix;
        }
        void Icon(Vector2 point,float size,Color color,Texture2D texture)
        {
            var old=GUI.color;GUI.color=color;GUI.DrawTexture(new Rect(point.x-size/2,point.y-size/2,size,size),texture);GUI.color=old;
        }
        void OnGUI()
        {
            if(flow==null||!definition||!mapCamera)return;
            var matrix=CampaignUI.Begin();GUI.depth=10;
            CampaignUI.Rect(new Rect(0,0,1280,78),CampaignUI.Ink);
            CampaignUI.Text(new Rect(28,16,570,34),"GUNDAM / CHIẾN DỊCH",27);
            CampaignUI.Text(new Rect(30,51,700,22),orbit?"LỚP QUỸ ĐẠO  /  ORBITAL FRONTIER":"MẶT ĐẤT  /  CHỌN ĐIỂM TRIỂN KHAI",12,CampaignUI.Cyan);
            bool ready=!flow.Busy&&!changingLayer;GUI.enabled=ready;
            if(CampaignUI.Button(new Rect(655,22,170,35),orbit?"VỀ MẶT ĐẤT":"LÊN QUỸ ĐẠO"))SetLayer(!orbit);
            if(CampaignUI.Button(new Rect(839,22,160,35),"TOÀN CẢNH")){target=homeTarget;distance=orbit?100:118;yaw=0;pitch=orbit?40:51;}
            CampaignUI.Rect(new Rect(1035,0,245,720),CampaignUI.Ink);
            CampaignUI.Text(new Rect(1054,23,215,28),"KHU VỰC",19,CampaignUI.Cyan);
            for(int i=0;i<definition.regions.Length;i++)
            {
                var region=definition.regions[i];float y=83+i*57;
                CampaignUI.Rect(new Rect(1048,y,3,44),i==selectedRegion?region.color:new Color(.16f,.25f,.28f));
                if(CampaignUI.Button(new Rect(1058,y,205,44),region.title+"   "+flow.Progress.Count(definition,i)+"/5"))FocusRegion(i);
            }
            CampaignUI.Text(new Rect(1055,449,205,44),definition.regions[selectedRegion].subtitle,16,CampaignUI.Muted);
            var hovered=definition.missions[focused];
            foreach(var m in definition.missions)
            {
                if(definition.regions[m.region].orbit!=orbit)continue;
                var p=ScreenPoint(WorldAnchor(m));if(p.x<20||p.x>1015||p.y<95||p.y>624)continue;
                bool done=flow.Progress.Completed(m.id),open=flow.Progress.Unlocked(m);
                if(m.level>1)
                {
                    var previous=definition.Find(m.prerequisite);if(previous!=null){var a=ScreenPoint(WorldAnchor(previous));Line(a,p,done?CampaignUI.Cyan:new Color(.65f,.74f,.64f,.36f),done?2.2f:1.4f);}
                }
                var color=done?new Color(.37f,1,.72f):open?CampaignUI.Cyan:new Color(.45f,.53f,.55f);
                float size=m.level==5?29:22;
                if(open&&!done)Icon(p,size+12+Mathf.Sin(Time.unscaledTime*2.2f)*4,new Color(color.r,color.g,color.b,.55f),ring);
                Icon(p,size+5,new Color(.015f,.07f,.09f,.9f),disc);Icon(p,size,color,ring);Icon(p,done?10:6,color,disc);
                var hit=new Rect(p.x-22,p.y-22,44,44);
                if(hit.Contains(Event.current.mousePosition))hovered=m;
                if(GUI.Button(hit,GUIContent.none,GUIStyle.none))
                {
                    focused=System.Array.IndexOf(definition.missions,m);selectedRegion=m.region;
                    if(open)flow.Enter(m);
                }
                CampaignUI.Text(new Rect(p.x-23,p.y+17,46,22),m.level.ToString("00")+(done?" ✓":open?"":" ·"),12,color,TextAnchor.MiddleCenter);
            }
            for(int i=0;i<definition.regions.Length;i++)
            {
                var r=definition.regions[i];if(r.orbit!=orbit)continue;
                var p=ScreenPoint(r.center+(orbit?new Vector3(250,0,0):Vector3.zero));
                if(p.x>50&&p.x<960&&p.y>140&&p.y<575)
                {
                    CampaignUI.Rect(new Rect(p.x-91,p.y-68,182,25),new Color(.025f,.08f,.09f,.84f));
                    CampaignUI.Text(new Rect(p.x-89,p.y-66,178,21),r.title,12,r.color,TextAnchor.MiddleCenter);
                }
            }
            if(!orbit)
            {
                var p=ScreenPoint(new Vector3(8,3,-10));
                if(CampaignUI.Button(new Rect(p.x-57,p.y-18,114,32),"↑ QUỸ ĐẠO"))SetLayer(true);
            }
            CampaignUI.Rect(new Rect(1052,508,213,1),new Color(.2f,.37f,.39f));
            CampaignUI.Text(new Rect(1055,525,207,52),hovered.title,20);
            bool available=flow.Progress.Unlocked(hovered);
            string detail=available?(flow.Progress.Completed(hovered.id)?"ĐÃ HOÀN THÀNH":"SẴN SÀNG TRIỂN KHAI"):"CHƯA MỞ · Hoàn thành màn trước";
            CampaignUI.Text(new Rect(1055,584,207,50),detail+"\n"+hovered.EnemyCount+" đối thủ · "+(hovered.level==5?"Chỉ huy":"Cấp "+hovered.level),14,available?CampaignUI.Cyan:CampaignUI.Muted);
            if(CampaignUI.Button(new Rect(1054,653,210,39),"MÔI TRƯỜNG TỰ DO"))flow.OpenFreeplay();
            GUI.enabled=true;
            CampaignUI.Rect(new Rect(0,650,1035,70),CampaignUI.Ink);
            CampaignUI.Text(new Rect(28,663,420,25),flow.Progress.Count(definition)+" / 30 NHIỆM VỤ HOÀN THÀNH",17,CampaignUI.Cyan);
            CampaignUI.Text(new Rect(28,693,970,22),"BẤM CHẤM: VÀO TRẬN    ·    CHUỘT PHẢI: XOAY    ·    CHUỘT GIỮA: KÉO    ·    CUỘN: ZOOM    ·    HOME: TOÀN CẢNH",11,CampaignUI.Muted);
            if(!string.IsNullOrEmpty(flow.Progress.Error))CampaignUI.Text(new Rect(440,662,570,35),flow.Progress.Error,12,CampaignUI.Gold);
            GUI.matrix=matrix;
        }
        void OnDestroy(){if(disc)Destroy(disc);if(ring)Destroy(ring);}
    }
}
