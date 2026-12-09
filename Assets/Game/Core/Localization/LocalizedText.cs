using TMPro;
using UnityEngine;
namespace GundamGame
{
    [RequireComponent(typeof(TMP_Text))]
    public sealed class LocalizedText : MonoBehaviour
    {
        public string key;
        [System.NonSerialized] public object[] arguments;
        [System.NonSerialized] public string deferredTemplate;
        public string LastRendered {get;private set;}
        TMP_Text label;TMP_FontAsset original;
        void Awake(){label=GetComponent<TMP_Text>();original=label.font;}
        void OnEnable(){LocalizationManager.LanguageChanged+=Changed;Refresh();}
        void OnDisable(){LocalizationManager.LanguageChanged-=Changed;}
        void Changed(GameLanguage _)=>Refresh();
        public void Refresh()
        {
            if(!label)label=GetComponent<TMP_Text>();
            if(!original)original=label.font;
            if(string.IsNullOrEmpty(key)&&string.IsNullOrEmpty(deferredTemplate))return;
            LastRendered=deferredTemplate!=null?Loc.Text(deferredTemplate):arguments==null?Loc.Get(key):Loc.Format(key,arguments);
            label.text=LastRendered;
            LocFontResolver.Apply(label,original);
        }
    }
}
