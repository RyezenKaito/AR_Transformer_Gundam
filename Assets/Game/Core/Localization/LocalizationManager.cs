using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace GundamGame
{
    public enum GameLanguage { English=0, Vietnamese=1 }
    public static class LocalizationManager
    {
        [Serializable] public sealed class Entry { public string key,value; }
        [Serializable] public sealed class Table { public Entry[] entries; }
        static readonly Dictionary<string,string>[] tables={new(),new()};
        static readonly Dictionary<string,string> literalKeys=new(StringComparer.Ordinal);
        static readonly Dictionary<string,string> foldedKeys=new(StringComparer.OrdinalIgnoreCase);
        internal sealed class FormatBinding {public string key;public object[] args;}
        static readonly Dictionary<string,FormatBinding> formats=new(StringComparer.Ordinal);
        static readonly Queue<string> formatOrder=new();
        static readonly HashSet<TMP_Text> pendingText=new();
        static bool loaded;
        public static GameLanguage Language {get;private set;}=GameLanguage.Vietnamese;
        public static event Action<GameLanguage> LanguageChanged;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        public static void Preload()
        {
            if(loaded)return;
            for(int n=0;n<2;n++)
            {
                var asset=Resources.Load<TextAsset>("Localization/"+(n==0?"en":"vi"));
                if(!asset)continue;
                foreach(var entry in JsonUtility.FromJson<Table>(asset.text).entries)
                {tables[n][entry.key]=entry.value;if(!literalKeys.ContainsKey(entry.value))literalKeys[entry.value]=entry.key;if(!foldedKeys.ContainsKey(entry.value))foldedKeys[entry.value]=entry.key;}
            }
            RuntimeTextCatalog.Initialize(tables[0],tables[1]);loaded=true;
        }
        public static bool TryLiteralKey(string text,out string key)
        {
            if(!string.IsNullOrEmpty(text)&&text[0]=='@'&&text.IndexOfAny(new[]{' ','\n','\r'})<0){key=text.Substring(1);return !loaded||tables[0].ContainsKey(key);}
            return literalKeys.TryGetValue(text??"",out key)||foldedKeys.TryGetValue(text??"",out key);
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void BindLegacyTextEvents()
        {
            pendingText.Clear();
            TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);
            TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);
            LocalizationTextUpdatePump.EnsureExists();
        }
        static void OnTextChanged(UnityEngine.Object value)
        {
            if(value is not TMP_Text text)return;
            var input=text.GetComponentInParent<TMP_InputField>();
            if(input&&input.textComponent==text)return; // Translate placeholders, never player input.
            // TMP emits this event from GenerateTextMesh, after assigning its UVs.
            // Changing font/material here leaves those UVs sampling the other atlas
            // and TMP can discard the rebuild request while its Canvas is rebuilding.
            // Queue only; bind and change fonts outside the Canvas rebuild instead.
            pendingText.Add(text);
        }
        internal static void FlushPendingText()
        {
            if(pendingText.Count==0)return;
            var labels=new TMP_Text[pendingText.Count];pendingText.CopyTo(labels);pendingText.Clear();
            foreach(var text in labels)if(text)BindText(text);
        }
        static readonly List<LocalizedText> rebinding=new();
        internal static void RebindChangedLabels()
        {
            var active=LocalizedText.Active;if(active.Count==0)return;
            rebinding.Clear();
            for(int i=0;i<active.Count;i++)
            {
                var binding=active[i];if(!binding)continue;
                var label=binding.Label;
                if(label&&!string.IsNullOrEmpty(label.text)&&label.text!=binding.LastRendered)rebinding.Add(binding);
            }
            foreach(var binding in rebinding)if(binding)BindText(binding.Label);
            rebinding.Clear();
        }
        internal static void BindText(TMP_Text text)
        {
            if(!text||string.IsNullOrEmpty(text.text))return;
            if(text.GetComponent<CodeLocalizedText>())return; // Owner writes the current language itself.
            var existing=text.GetComponent<LocalizedText>();if(existing&&existing.LastRendered==text.text)return;
            if(text.text.Contains("@"))
            {
                string expanded=Loc.Text(text.text);
                if(expanded!=text.text)
                {
                    var deferred=existing?existing:text.gameObject.AddComponent<LocalizedText>();
                    deferred.deferredTemplate=text.text;deferred.key=null;deferred.arguments=null;deferred.Refresh();return;
                }
            }
            string key;object[] args=null;
            if(formats.TryGetValue(text.text,out var format)){key=format.key;args=format.args;}
            else if(!TryLiteralKey(text.text,out key))
            {
                // Preserve the source string for dynamic legacy labels as well.
                // A later language change must not reverse-engineer rendered text.
                var bindingText=existing?existing:text.gameObject.AddComponent<LocalizedText>();
                bindingText.key=null;bindingText.arguments=null;bindingText.deferredTemplate=text.text;bindingText.Refresh();return;
            }
            var binding=text.GetComponent<LocalizedText>();if(!binding)binding=text.gameObject.AddComponent<LocalizedText>();
            // Controllers may rewrite the same Vietnamese source every refresh.
            // A matching key is not evidence that the current label is translated.
            binding.deferredTemplate=null;binding.key=key;binding.arguments=args;binding.Refresh();
        }
        public static string Format(string key,object[] args)
        {
            string result=RuntimeTextCatalog.LocalizeNumbers(string.Format(Get(key),args),(int)Language);
            if(!formats.ContainsKey(result))formatOrder.Enqueue(result);
            formats[result]=new FormatBinding{key=key,args=(object[])args.Clone()};
            while(formatOrder.Count>1024)formats.Remove(formatOrder.Dequeue());
            return result;
        }
        public static void SetLanguage(GameLanguage value)
        {
            Preload();Language=value;
            PlayerPrefs.SetInt("Gundam.Settings.Language",(int)value);
            PlayerPrefs.SetString("Gundam.Language",value==GameLanguage.Vietnamese?"vi":"en");
            LanguageChanged?.Invoke(value);
        }
        public static string Get(string key)
        {
            // Constructors may execute on Unity's serialization thread. Loading assets
            // and querying Debug/Application there is forbidden; defer unresolved keys.
            if(!loaded)return "@"+key;
            if(tables[(int)Language].TryGetValue(key,out var value))return value;
            #if UNITY_EDITOR || DEVELOPMENT_BUILD
            return "[MISSING:"+key+"]";
            #else
            return tables[0].TryGetValue(key,out value)?value:key;
            #endif
        }
        public static bool HasKey(string key)=>loaded&&tables[0].ContainsKey(key);
    }
    public static class Loc
    {
        static readonly System.Text.RegularExpressions.Regex DeferredKeys=new(@"@[a-zA-Z_][a-zA-Z0-9_.]*",System.Text.RegularExpressions.RegexOptions.Compiled);
        public static string Get(string key)=>LocalizationManager.Get(key);
        public static string Format(string key,params object[] args)=>LocalizationManager.Format(key,args);
        public static string Error(string code,string detail="")
        {
            string cleanCode=(code??"").Trim();
            string cleanDetail=(detail??"").Trim();
            if(!string.IsNullOrEmpty(cleanCode)&&LocalizationManager.HasKey("err."+cleanCode))return Get("err."+cleanCode);
            if(!string.IsNullOrEmpty(cleanDetail)&&LocalizationManager.HasKey("err."+cleanDetail))return Get("err."+cleanDetail);
            if(string.Equals(cleanDetail,"Room has already deployed",StringComparison.OrdinalIgnoreCase)&&LocalizationManager.HasKey("err.ROOM_ALREADY_STARTED"))
                return Get("err.ROOM_ALREADY_STARTED");
            if(string.Equals(cleanDetail,"Room not found",StringComparison.OrdinalIgnoreCase)&&LocalizationManager.HasKey("err.ROOM_NOT_FOUND"))
                return Get("err.ROOM_NOT_FOUND");
            if(!string.IsNullOrEmpty(cleanDetail))return Text(cleanDetail);
            return LocalizationManager.HasKey("err.REQUEST_FAILED")?Get("err.REQUEST_FAILED"):"";
        }
        public static string Text(string source)
        {
            if(source==null)return "";
            if(source.Contains("@"))return DeferredKeys.Replace(source,match=>LocalizationManager.TryLiteralKey(match.Value,out var marker)?Get(marker):match.Value);
            return LocalizationManager.TryLiteralKey(source,out var key)?Get(key):RuntimeTextCatalog.Translate(source);
        }
    }
    public static class LocFontResolver
    {
        static LocalizationFonts fonts;
        public static TMP_FontAsset Resolve(TMP_FontAsset original=null)
        {
            if(!fonts)fonts=Resources.Load<LocalizationFonts>("LocalizationFonts");
            if(fonts)
            {
                if(LocalizationManager.Language==GameLanguage.Vietnamese)return fonts.vietnamese;
                // One English face for every lobby screen: the Laboratory page was built with a
                // condensed font and looked smaller than Battle/Shop/Inventory next to it.
                return original&&original!=fonts.vietnamese&&!IsCondensed(original)?original:fonts.english;
            }
            if(LocalizationManager.Language==GameLanguage.Vietnamese)
                return GundamLobby.AuthSession.FindVietnameseFont(original);
            return original?original:TMP_Settings.defaultFontAsset;
        }
        public static void Apply(TMP_Text label,TMP_FontAsset original=null)
        {
            if(!label)return;
            var source=original?original:label.font;
            var font=Resolve(source);
            if(!font)return;
            // The unified font is wider than the condensed one: let such labels shrink to fit
            // instead of spilling out of their boxes.
            if(IsCondensed(source)&&!IsCondensed(font)&&!label.enableAutoSizing&&label.fontSize>0)
            {label.fontSizeMax=label.fontSize;label.fontSizeMin=Mathf.Max(10,label.fontSize*.72f);label.enableAutoSizing=true;}
            if(label.font!=font||label.fontSharedMaterial==null||(font.material!=null&&label.fontSharedMaterial.mainTexture!=font.material.mainTexture))
            {
                label.font=font;
                if(font.material!=null)label.fontSharedMaterial=font.material;
                label.UpdateMeshPadding();
                label.SetAllDirty();
            }
            KeepFirstLineVisible(label);
        }
        static bool IsCondensed(TMP_FontAsset font)=>font&&font.name.IndexOf("Condensed",System.StringComparison.OrdinalIgnoreCase)>=0;
        // TMP renders NOTHING when an Ellipsis/Truncate label is shorter than one line.
        // The Vietnamese fallback font has taller diacritic metrics than the original
        // Latin font, so tight labels (e.g. the 29px currency amounts in every lobby
        // header) went blank. Grow such rects just enough to hold one line, keeping
        // their visual center.
        static void KeepFirstLineVisible(TMP_Text label)
        {
            if(label.enableAutoSizing)return;
            if(label.overflowMode!=TextOverflowModes.Ellipsis&&label.overflowMode!=TextOverflowModes.Truncate)return;
            var font=label.font;if(!font||font.faceInfo.pointSize<=0)return;
            var rect=label.rectTransform;float height=rect.rect.height;if(height<=0)return;
            float needed=font.faceInfo.lineHeight*label.fontSize/font.faceInfo.pointSize+label.margin.y+label.margin.w+1f;
            if(height>=needed)return;
            float grow=needed-height;
            rect.sizeDelta+=new Vector2(0,grow);
            rect.anchoredPosition+=new Vector2(0,(rect.pivot.y-.5f)*grow);
        }
    }
}
