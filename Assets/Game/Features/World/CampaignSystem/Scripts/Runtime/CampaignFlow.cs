using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using ProjectEnvironments;
using TurnBasedBattle;

namespace GundamCampaign
{
    public sealed class CampaignFlow : MonoBehaviour
    {
        public static CampaignFlow Instance {get;private set;}
        public static bool Transitioning=>Instance && Instance.Busy;
        public CampaignDefinition Definition {get;private set;}
        public CampaignProgress Progress {get;private set;}
        public bool Busy {get;private set;}
        public string Error {get;private set;}="";
        float fade,blur;
        Texture2D capture;
        RenderTexture work,blurred;
        Material blurMaterial;
        string loadingTitle;
        TurnBattleManager battle;
        bool hasCapture;
        CampaignTransitionOverlay overlay;
        CampaignBattleMenu battleMenu;
        public Vector2 AtlasWorldPan;
        public float AtlasWorldZoom=1;
        public Vector2[] AtlasRegionPan=new Vector2[6];
        public float[] AtlasRegionZoom={1,1,1,1,1,1};
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics(){Instance=null;}
        public static CampaignFlow Ensure()
        {
            if(!Instance)new GameObject("Campaign Flow").AddComponent<CampaignFlow>();return Instance;
        }
        void Awake()
        {
            if(Instance && Instance!=this){Destroy(gameObject);return;}
            Instance=this;DontDestroyOnLoad(gameObject);
            EnvironmentNavigator.Ensure();
            Definition=Resources.Load<CampaignDefinition>("CampaignDefinition");
            Progress=new CampaignProgress(Path.Combine(Application.persistentDataPath,"campaign-progress-v1.json"));Progress.Load();
            if(Definition && Definition.blurShader)blurMaterial=new Material(Definition.blurShader);
            overlay=gameObject.AddComponent<CampaignTransitionOverlay>();overlay.Build();
            battleMenu=gameObject.AddComponent<CampaignBattleMenu>();battleMenu.Build(this);
            SceneManager.sceneLoaded+=SceneLoaded;
        }
        void SceneLoaded(Scene scene,LoadSceneMode mode){battle=null;}
        public bool Enter(CampaignMission mission)
        {
            if(Busy||mission==null||!Progress.Unlocked(mission))return false;
            var atlas=FindAnyObjectByType<CampaignAtlasMap>();if(atlas && atlas.IsAnimating)return false;
            var catalog=Resources.Load<EnvironmentCatalog>("EnvironmentCatalog");
            var environment=catalog?catalog.Find(Definition.regions[mission.region].environmentId):null;
            if(!environment||!environment.available||!Application.CanStreamedLevelBeLoaded(environment.ScenePath))
            {Error="Chiến trường chưa có trong Build Profile.";return false;}
            var nav = EnvironmentNavigator.Ensure();
            if(!nav){Error="Không tìm thấy bộ điều hướng môi trường.";return false;}
            Progress.Data.lastSelectedMissionId=mission.id;Progress.Data.orbit=Definition.regions[mission.region].orbit;Progress.Save();
            StartCoroutine(Travel(mission,false));return true;
        }
        public void ReturnToMap()
        {
            if(Busy)return;
            if(CampaignSession.Mission!=null){Progress.Data.regionView=true;Progress.Data.lastRegionId=Definition.regions[CampaignSession.Mission.region].id;Progress.Save();}
            StartCoroutine(Travel(null,true));
        }
#if UNITY_EDITOR
        public CampaignProgress UseVerificationProgress(CampaignProgress progress){var old=Progress;Progress=progress;return old;}
#endif
        public void OpenFreeplay(){if(Busy)return;Error="";CampaignSession.Set(null);EnvironmentNavigator.Ensure().OpenHub();}
        public void OpenLobby(){if(Busy)return;Error="";CampaignSession.Set(null);EnvironmentNavigator.Ensure().OpenLobby();}
        IEnumerator Travel(CampaignMission mission,bool toMap)
        {
            Busy=true;Error="";fade=0;blur=0;hasCapture=false;
            loadingTitle=toMap?"BẢN ĐỒ CHIẾN DỊCH":mission.title;
            var map=FindAnyObjectByType<CampaignAtlasMap>();
            if(map && mission!=null)map.BeginZoom(mission);
            float t=0;
            while(t<.7f){t+=Time.unscaledDeltaTime;if(map && mission!=null)map.Zoom(Mathf.SmoothStep(0,1,t/.7f));yield return null;}
            yield return new WaitForEndOfFrame();
            ReleaseCapture();capture=ScreenCapture.CaptureScreenshotAsTexture();hasCapture=capture;
            if(capture)
            {
                work=RenderTexture.GetTemporary(Mathf.Max(16,Screen.width/2),Mathf.Max(16,Screen.height/2),0);
                blurred=RenderTexture.GetTemporary(work.width,work.height,0);
            }
            t=0;
            while(t<.5f){t+=Time.unscaledDeltaTime;blur=Mathf.Clamp01(t/.5f);fade=Mathf.SmoothStep(0,1,blur);RenderBlur();yield return null;}
            fade=1;yield return null;
            CampaignSession.Set(mission);
            bool accepted=toMap?EnvironmentNavigator.Instance.OpenCampaign():EnvironmentNavigator.Instance.LoadCampaignEnvironment(Definition.regions[mission.region].environmentId);
            if(accepted)while(EnvironmentNavigator.Instance.Busy)yield return null;
            if(!accepted || !string.IsNullOrEmpty(EnvironmentNavigator.Instance.Error))
            {
                Error="Không tải được chiến trường. "+EnvironmentNavigator.Instance.Error;
                CampaignSession.Set(null);
                if(SceneManager.GetActiveScene().path!=CampaignDefinition.MapPath)
                {
                    if(EnvironmentNavigator.Instance.OpenCampaign())while(EnvironmentNavigator.Instance.Busy)yield return null;
                }
            }
            yield return null;
            if(!toMap && CampaignSession.Active)
            {
                battle=FindAnyObjectByType<TurnBattleManager>();
                var presentation=battle?battle.GetComponent<CampaignBattlePresentation>():null;
                if(!battle || !battle.GetComponent<CampaignBattleBridge>() || !presentation || !presentation.Ready)
                {
                    Error="Trận đấu chưa khởi tạo được nhiệm vụ. Vui lòng về bản đồ.";
                    CampaignSession.Set(null);
                }
            }
            hasCapture=false;ReleaseCapture();t=0;
            while(t<.45f){t+=Time.unscaledDeltaTime;fade=1-Mathf.SmoothStep(0,1,t/.45f);yield return null;}
            fade=0;Busy=false;
        }
        void RenderBlur()
        {
            if(!capture||!work||!blurred)return;
            if(blurMaterial)
            {
                blurMaterial.SetVector("_Direction",new Vector4(1f/work.width,0,0,0));blurMaterial.SetFloat("_Radius",1+blur*7);
                Graphics.Blit(capture,work,blurMaterial);
                blurMaterial.SetVector("_Direction",new Vector4(0,1f/work.height,0,0));Graphics.Blit(work,blurred,blurMaterial);
            }
            else Graphics.Blit(capture,blurred);
        }
        void ReleaseCapture()
        {
            if(capture)Destroy(capture);capture=null;
            if(work)RenderTexture.ReleaseTemporary(work);if(blurred)RenderTexture.ReleaseTemporary(blurred);work=blurred=null;
        }
        void OnGUI()
        {
            GUI.depth=-10000;var matrix=CampaignUI.Begin();
            if(CampaignSession.Active && !Busy && !battleMenu)
            {
                if(!battle)battle=FindAnyObjectByType<TurnBattleManager>();
                var m=CampaignSession.Mission;
                if(CampaignUI.Button(new Rect(1008,12,255,42),"VỀ BẢN ĐỒ · "+m.level.ToString("00")))ReturnToMap();
                if(battle && (battle.Phase==BattlePhase.Victory || battle.Phase==BattlePhase.Defeat))
                {
                    bool won=battle.Phase==BattlePhase.Victory;
                    CampaignUI.Rect(new Rect(0,100,1280,510),new Color(0,.025f,.04f,.80f));
                    CampaignUI.Rect(new Rect(380,215,520,280),CampaignUI.Ink);
                    CampaignUI.Text(new Rect(400,235,480,46),won?"NHIỆM VỤ HOÀN THÀNH":"NHIỆM VỤ THẤT BẠI",27,won?CampaignUI.Cyan:CampaignUI.Gold,TextAnchor.MiddleCenter);
                    CampaignUI.Text(new Rect(405,292,470,55),m.title+"\n"+Progress.Count(Definition)+" / 30 nhiệm vụ hoàn thành",18,null,TextAnchor.MiddleCenter);
                    var next=Definition.Next(m.id);
                    if(won && next!=null){if(CampaignUI.Button(new Rect(425,362,430,42),"MÀN TIẾP THEO · "+next.title))Enter(next);}
                    else if(!won){if(CampaignUI.Button(new Rect(425,362,430,42),"THỬ LẠI"))battle.Restart(m.EnemyCount);}
                    else CampaignUI.Text(new Rect(415,355,450,45),"BẠN ĐÃ HOÀN THÀNH CHIẾN DỊCH",19,CampaignUI.Gold,TextAnchor.MiddleCenter);
                    if(CampaignUI.Button(new Rect(425,420,430,42),"VỀ BẢN ĐỒ"))ReturnToMap();
                }
            }
            if(Busy && !overlay)
            {
                if(hasCapture && blurred)GUI.DrawTexture(new Rect(0,0,1280,720),blurred,ScaleMode.StretchToFill);
                CampaignUI.Rect(new Rect(0,0,1280,720),new Color(.012f,.028f,.045f,fade));
                CampaignUI.Text(new Rect(260,306,760,55),loadingTitle,30,Color.white,TextAnchor.MiddleCenter);
                CampaignUI.Text(new Rect(340,369,600,35),"ĐANG DI CHUYỂN ĐẾN KHU VỰC…",15,CampaignUI.Cyan,TextAnchor.MiddleCenter);
            }
            if(!string.IsNullOrEmpty(Error))CampaignUI.Text(new Rect(310,610,660,55),Error,17,CampaignUI.Gold,TextAnchor.MiddleCenter);
            GUI.matrix=matrix;
        }
        void LateUpdate(){if(overlay)overlay.Present(Busy,hasCapture?blurred:null,fade,loadingTitle);}
        void OnDestroy(){SceneManager.sceneLoaded-=SceneLoaded;ReleaseCapture();if(blurMaterial)Destroy(blurMaterial);if(Instance==this)Instance=null;}
    }
}
