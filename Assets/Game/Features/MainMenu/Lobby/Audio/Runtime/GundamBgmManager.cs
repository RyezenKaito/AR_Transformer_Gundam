using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace GundamLobby
{
    public enum BgmState
    {
        None = 0,
        Login = 1,
        Lobby = 2,
        Battle = 3,
        Boss = 4,
        Victory = 5,
        Defeat = 6
    }

    /// <summary>
    /// Persistent Dynamic Epic Mecha BGM Engine for AR_Transformer_Gundam:
    /// - Auto-spawns DontDestroyOnLoad (zero manual scene setup required)
    /// - Dual looping AudioSources (A/B) with smooth Equal-Power Crossfade (unscaledDeltaTime)
    /// - Dedicated one-shot Stinger channel for Victory / Defeat fanfares
    /// - Auto-loads Resources/BGM/BGM_* clips (supports Studio OGG/WAV/MP3 overrides seamlessly)
    /// - Independent BGM volume (PlayerPrefs "Gundam.BgmVolume") + Mute toggle ([M] hotkey)
    /// - Dynamic mixing: Audition Boss Domain auto-ducks BGM to 0% (zero beat clash with AuditionBeatSynth),
    ///   Pause ducks to 35%, Boss Climax (HP <= 50% or Full Burst) gently boosts energy & pitch!
    /// </summary>
    public sealed class GundamBgmManager : MonoBehaviour
    {
        const string PrefBgmVolume = "Gundam.BgmVolume";
        const string PrefBgmMuted = "Gundam.BgmMuted";

        public static GundamBgmManager Instance { get; private set; }
        public static event Action StateChanged;

        static readonly Dictionary<BgmState, string> ResourcePaths = new Dictionary<BgmState, string>
        {
            { BgmState.Login,   "BGM/BGM_Login_Title" },
            { BgmState.Lobby,   "BGM/BGM_Lobby_Hangar" },
            { BgmState.Battle,  "BGM/BGM_Battle_Combat" },
            { BgmState.Boss,    "BGM/BGM_Battle_Boss" },
            { BgmState.Victory, "BGM/BGM_Victory_Fanfare" },
            { BgmState.Defeat,  "BGM/BGM_Defeat_Tension" },
        };

        readonly Dictionary<BgmState, AudioClip> clipCache = new Dictionary<BgmState, AudioClip>();

        AudioSource chanA;
        AudioSource chanB;
        AudioSource stingerSource;
        bool activeIsA = true;

        BgmState currentState = BgmState.None;
        float bgmVolume = 0.58f;
        bool muted;

        // Crossfade state
        float fadeProgress = 1f;
        float fadeDuration = 1.0f;

        // Dynamic modifiers
        bool domainDuck;
        bool pauseDuck;
        bool bossClimax;
        float domainGain = 1f;
        float pauseGain = 1f;
        float climaxGain = 1f;
        float climaxPitch = 1f;

        public static BgmState CurrentState => Instance ? Instance.currentState : BgmState.None;
        public static float Volume => GundamGame.GameSettingsManager.Current.bgm;
        public static bool IsMuted => GundamGame.GameSettingsManager.Current.muteBgm;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic()
        {
            Instance = null;
            StateChanged = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void AutoBootstrap()
        {
            EnsureInstance();
        }

        public static GundamBgmManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("Gundam Dynamic BGM Manager");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<GundamBgmManager>();
            return Instance;
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            bgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefBgmVolume, 0.58f));
            muted = GundamGame.GameSettingsManager.Current.muteBgm;
            GundamGame.GameSettingsManager.Changed+=SyncPreservedSettings;

            chanA = CreateSource("BGM Channel A", loop: true);
            chanB = CreateSource("BGM Channel B", loop: true);
            stingerSource = CreateSource("BGM Stinger", loop: false);
        }

        AudioSource CreateSource(string label, bool loop)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            var src = child.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f;
            src.priority = 64;
            var mixer=Resources.Load<UnityEngine.Audio.AudioMixer>("GundamMasterMixer");
            if(mixer){var groups=mixer.FindMatchingGroups("BGM");if(groups.Length>0)src.outputAudioMixerGroup=groups[0];}
            src.volume = 0f;
            return src;
        }

        AudioClip GetClip(BgmState state)
        {
            if (clipCache.TryGetValue(state, out var cached)) return cached;
            if (!ResourcePaths.TryGetValue(state, out var path)) return null;
            var clip = Resources.Load<AudioClip>(path);
            clipCache[state] = clip;
            return clip;
        }

        public static void SetState(BgmState nextState, float crossfadeSeconds = 1.0f)
        {
            EnsureInstance().ApplyState(nextState, crossfadeSeconds);
        }

        public static void PlayStinger(BgmState stingerState)
        {
            EnsureInstance().ApplyStinger(stingerState);
        }

        public static void SetDomainDuck(bool active)
        {
            if (!Instance) return;
            Instance.domainDuck = active;
        }

        public static void SetPauseDuck(bool paused)
        {
            if (!Instance) return;
            Instance.pauseDuck = paused;
        }

        public static void SetBossClimax(bool climax)
        {
            if (!Instance) return;
            Instance.bossClimax = climax;
        }

        public static void ClearBattleModifiers()
        {
            if (!Instance) return;
            Instance.domainDuck = false;
            Instance.pauseDuck = false;
            Instance.bossClimax = false;
        }

        public static void SetVolume(float newVolume)
        {
            EnsureInstance();GundamGame.GameSettingsManager.Current.bgm=Mathf.Clamp01(newVolume);GundamGame.GameSettingsManager.Apply();
        }

        public static void AdjustVolume(float delta)
        {
            SetVolume(Volume + delta);
        }

        public static void ToggleMute()
        {
            EnsureInstance();GundamGame.GameSettingsManager.Current.muteBgm=!GundamGame.GameSettingsManager.Current.muteBgm;GundamGame.GameSettingsManager.Apply();
        }

        void ApplyState(BgmState nextState, float crossfadeSeconds)
        {
            if (nextState == BgmState.Victory || nextState == BgmState.Defeat)
            {
                ApplyStinger(nextState);
                return;
            }

            if (nextState == BgmState.None)
            {
                currentState = BgmState.None;
                chanA.Stop();
                chanB.Stop();
                stingerSource.Stop();
                StateChanged?.Invoke();
                return;
            }

            if (currentState == nextState)
            {
                var cur = activeIsA ? chanA : chanB;
                if (cur && cur.clip && !cur.isPlaying)
                    cur.Play();
                return;
            }

            var nextClip = GetClip(nextState);
            currentState = nextState;
            if (stingerSource && stingerSource.isPlaying)
                stingerSource.Stop();

            if (!nextClip)
            {
                StateChanged?.Invoke();
                return;
            }

            var outgoing = activeIsA ? chanA : chanB;
            var incoming = activeIsA ? chanB : chanA;
            activeIsA = !activeIsA;

            incoming.clip = nextClip;
            incoming.time = 0f;
            incoming.volume = 0f;
            incoming.pitch = 1f;
            incoming.Play();

            bool hadOutgoing = outgoing && outgoing.isPlaying && outgoing.clip != null;
            fadeDuration = Mathf.Max(0.08f, hadOutgoing ? crossfadeSeconds : Mathf.Min(crossfadeSeconds, 0.75f));
            fadeProgress = 0f;
            StateChanged?.Invoke();
        }

        void ApplyStinger(BgmState stingerState)
        {
            currentState = stingerState;
            bossClimax = false;
            pauseDuck = false;
            domainDuck = false;

            // Fade out active loop smoothly
            var outgoing = activeIsA ? chanA : chanB;
            var incoming = activeIsA ? chanB : chanA;
            activeIsA = !activeIsA;
            incoming.Stop();
            incoming.clip = null;
            fadeDuration = 0.35f;
            fadeProgress = 0f;

            var stinger = GetClip(stingerState);
            if (stinger && stingerSource)
            {
                stingerSource.Stop();
                stingerSource.clip = stinger;
                stingerSource.volume = muted ? 0f : Mathf.Clamp01(bgmVolume * 1.08f);
                stingerSource.Play();
            }
            StateChanged?.Invoke();
        }

        void SyncPreservedSettings(){muted=GundamGame.GameSettingsManager.Current.muteBgm;StateChanged?.Invoke();}
        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.mKey.wasPressedThisFrame && !IsTypingInInputField())
            {
                ToggleMute();
            }

            float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime);

            // Smooth dynamic gains
            float targetDomain = domainDuck ? 0f : 1f;
            float domainSpeed = domainDuck ? (1f / 0.22f) : (1f / 0.65f);
            domainGain = Mathf.MoveTowards(domainGain, targetDomain, dt * domainSpeed);

            float targetPause = pauseDuck ? 0.35f : 1f;
            pauseGain = Mathf.MoveTowards(pauseGain, targetPause, dt * 4.0f);

            bool applyClimax = bossClimax && currentState == BgmState.Boss && !domainDuck && !pauseDuck;
            climaxGain = Mathf.MoveTowards(climaxGain, applyClimax ? 1.12f : 1f, dt * 1.4f);
            climaxPitch = Mathf.MoveTowards(climaxPitch, applyClimax ? 1.032f : 1f, dt * 0.25f);

            // Advance equal-power crossfade
            if (fadeProgress < 1f)
            {
                fadeProgress = Mathf.Min(1f, fadeProgress + dt / Mathf.Max(0.05f, fadeDuration));
                if (fadeProgress >= 1f)
                {
                    var oldSrc = activeIsA ? chanB : chanA;
                    if (oldSrc && oldSrc.isPlaying) oldSrc.Stop();
                }
            }

            float master = muted ? 0f : Mathf.Clamp01(bgmVolume * domainGain * pauseGain * climaxGain);
            float inW = Mathf.Sin(fadeProgress * Mathf.PI * 0.5f);
            float outW = Mathf.Cos(fadeProgress * Mathf.PI * 0.5f);

            var activeSrc = activeIsA ? chanA : chanB;
            var inactiveSrc = activeIsA ? chanB : chanA;

            if (activeSrc)
            {
                activeSrc.volume = activeSrc.clip ? master * inW : 0f;
                activeSrc.pitch = currentState == BgmState.Boss ? climaxPitch : 1f;
            }
            if (inactiveSrc)
            {
                inactiveSrc.volume = inactiveSrc.isPlaying ? master * outW : 0f;
            }
            if (stingerSource && stingerSource.isPlaying)
            {
                stingerSource.volume = muted ? 0f : Mathf.Clamp01(bgmVolume * 1.08f * domainGain);
            }
        }

        static bool IsTypingInInputField()
        {
            var es = EventSystem.current;
            if (!es || !es.currentSelectedGameObject) return false;
            var tmpInput = es.currentSelectedGameObject.GetComponent<TMP_InputField>();
            if (tmpInput && tmpInput.isFocused) return true;
            var legacyInput = es.currentSelectedGameObject.GetComponent<UnityEngine.UI.InputField>();
            return legacyInput && legacyInput.isFocused;
        }
    }
}
