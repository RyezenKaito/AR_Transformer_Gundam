using TMPro;
using UnityEngine;
namespace GundamGame
{
    /// <summary>
    /// Marks a label whose owner already writes text in the current language
    /// (via Loc.Get / Loc.Format). The automatic translator leaves it alone, so the
    /// owner and the translator can never fight over it. Only the font follows the language.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class CodeLocalizedText : MonoBehaviour
    {
        TMP_Text label;TMP_FontAsset original;
        public static void Mark(TMP_Text text)
        {
            if(!text)return;
            var existing=text.GetComponent<LocalizedText>();if(existing)Destroy(existing);
            if(!text.GetComponent<CodeLocalizedText>())text.gameObject.AddComponent<CodeLocalizedText>();
        }
        void Awake(){label=GetComponent<TMP_Text>();original=label.font;}
        void OnEnable(){LocalizationManager.LanguageChanged+=Changed;ApplyFont();}
        void OnDisable(){LocalizationManager.LanguageChanged-=Changed;}
        void Changed(GameLanguage _)=>ApplyFont();
        void ApplyFont(){if(label)LocFontResolver.Apply(label,original);}
    }
}
