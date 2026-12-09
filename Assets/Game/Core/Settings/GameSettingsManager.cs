using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace GundamGame
{
    [Serializable] public sealed class GameSettings
    {
        public int schema=1,language=1,displayMode=0,width=1920,height=1080,quality=2,msaa=4,fps=60;
        public float master=.85f,bgm=.7f,sfx=.9f,ui=.8f,renderScale=1,cameraSensitivity=1,battleSpeed=1;
        public bool muteMaster,muteBgm,muteSfx,muteUi,vsync=true,postFx=true,cameraShake=true,invertY,damageNumbers=true;
    }
    [DefaultExecutionOrder(-1000)]
    public sealed class GameSettingsManager : MonoBehaviour
    {
        public static GameSettingsManager Instance {get;private set;}
        public static GameSettings Current {get;private set;}=new();
        public static event Action Changed;
        static UniversalRenderPipelineAsset runtimePipeline,sourcePipeline;
        public static string PathName=>Path.Combine(Application.persistentDataPath,"settings.json");
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap(){if(!Instance)new GameObject("Game Settings").AddComponent<GameSettingsManager>();}
        void Awake()
        {
            if(Instance&&Instance!=this){Destroy(gameObject);return;}Instance=this;DontDestroyOnLoad(gameObject);
            try{if(File.Exists(PathName))Current=JsonUtility.FromJson<GameSettings>(File.ReadAllText(PathName))??new();}
            catch(Exception ex){Debug.LogWarning("Settings recovery: "+ex.Message);Current=new();}
            if(Application.isMobilePlatform&&!File.Exists(PathName)){Current.quality=1;Current.msaa=2;}
            Apply(false);
        }
        public static void Defaults(){Current=new();Apply();}
        public static void Apply(bool persist=true)
        {
            var s=Current;
            s.language=Mathf.Clamp(s.language,0,1);s.master=Mathf.Clamp01(s.master);s.bgm=Mathf.Clamp01(s.bgm);s.ui=Mathf.Clamp01(s.ui);s.sfx=Mathf.Clamp01(s.sfx);
            s.renderScale=Mathf.Clamp(s.renderScale,.75f,1.25f);s.cameraSensitivity=Mathf.Clamp(s.cameraSensitivity,.25f,3);
            s.msaa=s.msaa>=4?4:s.msaa>=2?2:1;
            s.quality=Mathf.Clamp(s.quality,0,QualitySettings.names.Length-1);
            if(QualitySettings.GetQualityLevel()!=s.quality)QualitySettings.SetQualityLevel(s.quality,true);
            if(QualitySettings.renderPipeline is UniversalRenderPipelineAsset urp)
            {
                if(urp!=runtimePipeline)
                {if(runtimePipeline)UnityEngine.Object.Destroy(runtimePipeline);sourcePipeline=urp;runtimePipeline=UnityEngine.Object.Instantiate(urp);runtimePipeline.name=urp.name+" (Runtime Settings)";QualitySettings.renderPipeline=runtimePipeline;}
                runtimePipeline.renderScale=s.renderScale;runtimePipeline.msaaSampleCount=s.msaa;
            }
            QualitySettings.vSyncCount=s.vsync?1:0;Application.targetFrameRate=s.fps;
            AudioListener.volume=s.muteMaster?0:s.master;
            if(!Application.isEditor&&!Application.isMobilePlatform)
                Screen.SetResolution(Mathf.Clamp(s.width,960,7680),Mathf.Clamp(s.height,540,4320),s.displayMode==0?FullScreenMode.FullScreenWindow:s.displayMode==1?FullScreenMode.ExclusiveFullScreen:FullScreenMode.Windowed);
            foreach(var cam in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
                if(cam.TryGetComponent<UniversalAdditionalCameraData>(out var data))data.renderPostProcessing=s.postFx;
            LocalizationManager.SetLanguage((GameLanguage)s.language);
            Changed?.Invoke();
            if(persist){Save();if(GundamLobby.AuthSession.IsAuthenticated)GundamLobby.PlayerProgress.SetPreferredLanguage(s.language==0?"en":"vi");}
        }
        public static void Save()
        {
            string json=JsonUtility.ToJson(Current,true);
            try{File.WriteAllText(PathName+".tmp",json);if(File.Exists(PathName))File.Replace(PathName+".tmp",PathName,PathName+".bak");else File.Move(PathName+".tmp",PathName);}
            catch(Exception ex){Debug.LogWarning("Settings save: "+ex.Message);}
            PlayerPrefs.SetString("Gundam.Settings.Json",json);PlayerPrefs.Save();
        }
        void OnApplicationQuit()=>Save();
        void OnDestroy(){if(Instance!=this)return;if(QualitySettings.renderPipeline==runtimePipeline)QualitySettings.renderPipeline=sourcePipeline;if(runtimePipeline)Destroy(runtimePipeline);runtimePipeline=null;Instance=null;}
    }
}
