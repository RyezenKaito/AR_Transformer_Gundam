using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GundamLobby
{
    /// <summary>
    /// Compatibility API for imported Lobby callers. Game Settings is the only language authority.
    /// Translations and safe font updates are handled by GundamGame.LocalizationManager.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class VietnameseLocalizer : MonoBehaviour
    {
        public static VietnameseLocalizer Instance { get; private set; }
        public const string PrefLanguage = "Gundam.Language";
        public static bool IsVietnamese => GundamGame.LocalizationManager.Language == GundamGame.GameLanguage.Vietnamese;
        public static event Action LanguageChanged;
        public static string Pick(string vi,string en)=>IsVietnamese?vi:en;
        public static void SetLanguage(bool vietnamese)
        {
            GundamGame.GameSettingsManager.Current.language=vietnamese?1:0;
            GundamGame.GameSettingsManager.Apply();
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if(!Instance){var go=new GameObject("Localization Compatibility Bridge");Instance=go.AddComponent<VietnameseLocalizer>();DontDestroyOnLoad(go);}
        }
        void Awake(){GundamGame.LocalizationManager.LanguageChanged+=Changed;SceneManager.sceneLoaded+=SceneReady;}
        void OnDestroy(){GundamGame.LocalizationManager.LanguageChanged-=Changed;SceneManager.sceneLoaded-=SceneReady;if(Instance==this)Instance=null;}
        void Changed(GundamGame.GameLanguage _){LanguageChanged?.Invoke();SweepNow(true);}
        void SceneReady(Scene scene,LoadSceneMode mode)=>SweepNow(true);
        void Start()=>SweepNow(true);
        public void SweepNow(bool includeInactive=false)
        {
            foreach(var text in FindObjectsByType<TMP_Text>(includeInactive?FindObjectsInactive.Include:FindObjectsInactive.Exclude))
            {
                var input=text.GetComponentInParent<TMP_InputField>();if(input&&input.textComponent==text)continue;
                GundamGame.LocalizationManager.BindText(text);
            }
        }
        public static string Translate(string raw)=>GundamGame.Loc.Text(raw);
    }
}
