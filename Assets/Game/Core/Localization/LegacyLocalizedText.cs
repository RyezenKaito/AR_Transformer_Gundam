using UnityEngine;
using UnityEngine.UI;
namespace GundamGame
{
    // Compatibility binding for the existing uGUI HUDs. No scene-wide text scans.
    // Late execution order: re-translate after HUD scripts rewrite the label, before render.
    [DefaultExecutionOrder(31000)]
    [RequireComponent(typeof(Text))]
    public sealed class LegacyLocalizedText : MonoBehaviour
    {
        Text label;string key,last;
        void Awake(){label=GetComponent<Text>();}
        void OnEnable(){LocalizationManager.LanguageChanged+=Changed;Read();}
        void OnDisable(){LocalizationManager.LanguageChanged-=Changed;}
        void Changed(GameLanguage _){if(!string.IsNullOrEmpty(key)){last=Loc.Get(key);label.text=last;}}
        void Read(){if(!label)label=GetComponent<Text>();last=Loc.Text(label.text);label.text=last;key=LocalizationManager.TryLiteralKey(last,out var value)?value:null;if(key!=null){last=Loc.Get(key);label.text=last;}}
        void LateUpdate(){if(label.text!=last)Read();}
    }
}
