using System.Collections.Generic;
using TMPro;
using UnityEngine;
namespace GundamGame
{
    [RequireComponent(typeof(TMP_Text))]
    public sealed class LocalizedText : MonoBehaviour
    {
        // Enabled bindings. Controllers that rewrite their source text every refresh
        // (battle HUDs) are re-translated by LocalizationTextUpdatePump in the SAME frame,
        // before the Canvas renders. Without this the source language was rendered for
        // one frame on every rewrite, making labels flicker between English and Vietnamese.
        internal static readonly List<LocalizedText> Active=new();
        public string key;
        [System.NonSerialized] public object[] arguments;
        [System.NonSerialized] public string deferredTemplate;
        public string LastRendered {get;private set;}
        internal TMP_Text Label=>label;
        TMP_Text label;TMP_FontAsset original;
        void Awake(){label=GetComponent<TMP_Text>();original=label.font;}
        void OnEnable()
        {
            LocalizationManager.LanguageChanged+=Changed;Active.Add(this);
            if(!label)label=GetComponent<TMP_Text>();
            // A controller may rewrite this label while its panel is hidden (e.g. the
            // commander level in an inactive Battle/Shop header). Re-rendering the old
            // template here would restore the scene's baked sample data ("LV. 20",
            // "AntAkA") over the current player's profile. Bind the new source instead.
            if(label&&LastRendered!=null&&!string.IsNullOrEmpty(label.text)&&label.text!=LastRendered)
            {LocalizationManager.BindText(label);return;}
            Refresh();
        }
        void OnDisable(){LocalizationManager.LanguageChanged-=Changed;Active.Remove(this);}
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
