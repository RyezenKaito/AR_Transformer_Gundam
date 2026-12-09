using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace GundamGame
{
    [DefaultExecutionOrder(-800)] public sealed class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance {get;private set;}
        readonly Dictionary<string,AudioCatalog.Entry> clips=new();
        readonly Dictionary<string,float> recent=new();
        AudioSource[] bgm,ui,combat;AudioSource ambience;
        AudioLowPassFilter[] filters;
        AudioMixer mixer;
        Coroutine transition;
        int activeBgm,nextUi,nextCombat;
        float duckUntil;
        bool paused;
        bool externalMusic;
        string currentTrack;
        float nextRoutingCheck;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap(){if(!Instance)new GameObject("Gundam Audio").AddComponent<AudioManager>();}
        void Awake()
        {
            if(Instance&&Instance!=this){Destroy(gameObject);return;}Instance=this;DontDestroyOnLoad(gameObject);
            var catalog=Resources.Load<AudioCatalog>("AudioCatalog");if(catalog)foreach(var c in catalog.clips)if(c.clip)clips[c.id]=c;
            mixer=Resources.Load<AudioMixer>("GundamMasterMixer");
            bgm=Pool(2,"BGM");ui=Pool(8,"UI");combat=Pool(20,"SFX");ambience=Pool(1,"Ambience")[0];
            filters=new AudioLowPassFilter[2];for(int i=0;i<2;i++)filters[i]=bgm[i].gameObject.AddComponent<AudioLowPassFilter>();
            GameSettingsManager.Changed+=ApplyVolumes;SceneManager.sceneLoaded+=SceneLoaded;
            ApplyVolumes();SceneLoaded(SceneManager.GetActiveScene(),LoadSceneMode.Single);
        }
        AudioSource[] Pool(int count,string group)
        {
            var result=new AudioSource[count];
            var outputs=mixer?mixer.FindMatchingGroups(group):Array.Empty<AudioMixerGroup>();
            for(int i=0;i<count;i++){var go=new GameObject(group+" "+i);go.transform.SetParent(transform);var source=go.AddComponent<AudioSource>();source.playOnAwake=false;source.spatialBlend=0;if(outputs.Length>0)source.outputAudioMixerGroup=outputs[0];result[i]=source;}
            return result;
        }
        void OnDestroy(){GameSettingsManager.Changed-=ApplyVolumes;SceneManager.sceneLoaded-=SceneLoaded;if(Instance==this)Instance=null;}
        void Start()=>ApplyVolumes();
        void SceneLoaded(Scene scene,LoadSceneMode _)
        {
            if(_==LoadSceneMode.Additive)return; // Audition owns its temporary music and restores the arena theme.
            string name=scene.name.ToLowerInvariant();
            string track=name.Contains("lobby")?"lobby":name.Contains("challenger")?"boss":name.Contains("stage")||name.Contains("battle")||name.Contains("test")?"battle":"briefing";
            PlayMusic(track);
            PlayAmbience(name.Contains("desert")?"desert":name.Contains("city")?"city":name.Contains("lobby")?"hangar":"space");
        }
        public static void Music(string key){if(Instance)Instance.PlayMusic(key);}
        public void PlayMusic(string key)
        {
            GundamLobby.GundamBgmManager.SetState(key switch{"login"=>GundamLobby.BgmState.Login,"boss"=>GundamLobby.BgmState.Boss,"battle"=>GundamLobby.BgmState.Battle,"victory"=>GundamLobby.BgmState.Victory,"defeat"=>GundamLobby.BgmState.Defeat,_=>GundamLobby.BgmState.Lobby});
            return;
#pragma warning disable CS0162
            if(currentTrack==key||!clips.TryGetValue("bgm/"+key,out var item))return;
            currentTrack=key;if(transition!=null)StopCoroutine(transition);
            transition=StartCoroutine(Crossfade(item.clip,item.loop));
#pragma warning restore CS0162
        }
        IEnumerator Crossfade(AudioClip clip,bool loop)
        {
            int old=activeBgm;activeBgm=1-old;var source=bgm[activeBgm];source.clip=clip;source.loop=loop;source.volume=0;source.Play();
            float oldVolume=bgm[old].volume;
            for(float t=0;t<1.2f;t+=Time.unscaledDeltaTime){float a=Mathf.Clamp01(t/1.2f);source.volume=a*MusicVolume;bgm[old].volume=oldVolume*(1-a);yield return null;}
            bgm[old].Stop();source.volume=MusicVolume;transition=null;
        }
        float MusicVolume=>externalMusic?0:(mixer?1:GameSettingsManager.Current.muteBgm?0:GameSettingsManager.Current.bgm)*(Time.unscaledTime<duckUntil?.501f:1);
        public static void ExternalMusic(bool value){GundamLobby.GundamBgmManager.SetDomainDuck(value);if(Instance)Instance.externalMusic=value;}
        public static void DuckUltimate(){if(Instance)Instance.duckUntil=Time.unscaledTime+.8f;}
        void Update()
        {
            if(mixer&&Time.unscaledTime>=nextRoutingCheck)
            {
                nextRoutingCheck=Time.unscaledTime+1;var routes=mixer.FindMatchingGroups("Combat");
                if(routes.Length>0)foreach(var source in UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include))if(!source.outputAudioMixerGroup&&source.GetComponentInParent<AudioManager>()==null)source.outputAudioMixerGroup=routes[0];
            }
            if(transition==null)bgm[activeBgm].volume=MusicVolume;
            foreach(var filter in filters)filter.cutoffFrequency=Mathf.Lerp(filter.cutoffFrequency,paused?900:22000,Time.unscaledDeltaTime*10);
        }
        void ApplyVolumes()
        {
            var s=GameSettingsManager.Current;
            if(mixer)
            {
                AudioListener.volume=1;
                Gain("MasterVolume",s.muteMaster?0:s.master);Gain("BGMVolume",s.muteBgm?0:s.bgm);
                Gain("SFXVolume",s.muteSfx?0:s.sfx);Gain("UIVolume",s.muteUi?0:s.ui);
                foreach(var source in ui)source.volume=1;foreach(var source in combat)source.volume=1;ambience.volume=.3f;return;
            }
            foreach(var source in ui)source.volume=s.muteUi?0:s.ui;
            foreach(var source in combat)source.volume=s.muteSfx?0:s.sfx;
            ambience.volume=s.muteSfx?0:s.sfx*.3f;
        }
        void Gain(string key,float gain)=>mixer.SetFloat(key,gain<=.0001f?-80:20*Mathf.Log10(gain));
        public static void PauseFilter(bool value){if(Instance)Instance.paused=value;}
        public static void Play(string key)
        {
            if(!Instance||!Instance.clips.TryGetValue(key,out var entry))return;
            float cooldown=key=="ui/hover"?.16f:.04f;
            if(Instance.recent.TryGetValue(key,out var last)&&Time.unscaledTime-last<cooldown)return;
            Instance.recent[key]=Time.unscaledTime;
            var source=entry.group=="UI"?Instance.ui[Instance.nextUi++%Instance.ui.Length]:Instance.combat[Instance.nextCombat++%Instance.combat.Length];
            source.pitch=UnityEngine.Random.Range(.95f,1.05f);source.clip=entry.clip;source.loop=false;source.Play();
        }
        void PlayAmbience(string id){if(!clips.TryGetValue("ambience/"+id,out var entry))return;ambience.clip=entry.clip;ambience.loop=true;ambience.Play();}
        public static void Skill(string unit,int slot,string phase){Play("combat/"+unit+"/skill"+(slot+1)+"_"+phase);if(slot==3&&phase=="charge")DuckUltimate();}
    }
}
