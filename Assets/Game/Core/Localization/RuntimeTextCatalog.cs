using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace GundamGame
{
    // Compatibility for composite labels emitted by the imported UI. Replace only
    // complete phrases, in one pass: rendered translations never feed each other.
    internal static class RuntimeTextCatalog
    {
        static readonly Dictionary<string,string>[] replacements={new(StringComparer.OrdinalIgnoreCase),new(StringComparer.OrdinalIgnoreCase)};
        static readonly Regex[] patterns=new Regex[2];
        static readonly List<Template>[] templates={new(),new()};
        static readonly Regex slots=new(@"\{[^{}]+\}");
        sealed class Template
        {
            public string prefix,target;public Regex pattern;public string[] names;
        }
        internal static void Initialize(Dictionary<string,string> english,Dictionary<string,string> vietnamese)
        {
            foreach(var pair in english)
            {
                if(!vietnamese.TryGetValue(pair.Key,out var vi)||pair.Value==vi)continue;
                Add(0,vi,pair.Value);Add(1,pair.Value,vi);
            }
            // Currency names stay in English in both languages (player request 2026-12-09).
            // Older baked labels may still say "TÍN DỤNG" / "PHA LÊ"; map them back.
            for(int i=0;i<2;i++)
            {
                foreach(var alias in CurrencyAliases)replacements[i][alias.Key]=alias.Value;
                foreach(var keep in CurrencyKeep)replacements[i].TryAdd(keep,keep);
            }
            for(int i=0;i<2;i++)
            {
                var keys=replacements[i].Keys.OrderByDescending(s=>s.Length).Select(Regex.Escape);
                patterns[i]=new Regex(@"(?<![\p{L}])(?:"+string.Join("|",keys)+@")(?![\p{L}])",RegexOptions.CultureInvariant|RegexOptions.IgnoreCase);
            }
        }
        static readonly Dictionary<string,string> CurrencyAliases=new(StringComparer.OrdinalIgnoreCase){{"TÍN DỤNG","Credits"},{"PHA LÊ","Crystals"}};
        static readonly string[] CurrencyKeep={"ĐỒNG BỘ PHA LÊ QUÁ TẢI"};
        static string MatchCase(string matched,string target)=>matched==matched.ToUpperInvariant()?target.ToUpperInvariant():target;
        static void Add(int language,string source,string target)
        {
            if(string.IsNullOrWhiteSpace(source)||(source.Trim().Length<3&&source.Trim()!="Ô"))return;
            if(source.Contains("{"))
            {
                var matches=slots.Matches(source);if(matches.Count==0)return;
                int constantLength=slots.Replace(source,"").Length;if(constantLength<8)return;
                string pattern="^";int end=0;var names=new List<string>();
                foreach(Match match in matches){pattern+=Regex.Escape(source.Substring(end,match.Index-end))+"(.*?)";end=match.Index+match.Length;names.Add(match.Value);}
                pattern+=Regex.Escape(source.Substring(end))+"$";
                templates[language].Add(new Template{prefix=source.Substring(0,matches[0].Index),target=target,names=names.ToArray(),pattern=new Regex(pattern,RegexOptions.Singleline|RegexOptions.CultureInvariant)});
                return;
            }
            if(source.Contains("<"))return;
            replacements[language].TryAdd(source.Trim(),target.Trim());
        }
        internal static string Translate(string source)
        {
            int language=(int)LocalizationManager.Language;
            foreach(var template in templates[language])
            {
                if(!source.StartsWith(template.prefix,StringComparison.Ordinal))continue;
                var match=template.pattern.Match(source);if(!match.Success)continue;
                var args=new Dictionary<string,string>();for(int i=0;i<template.names.Length;i++)args.TryAdd(template.names[i],match.Groups[i+1].Value);
                source=slots.Replace(template.target,m=>args.TryGetValue(m.Value,out var value)?value:m.Value);break;
            }
            var translated=patterns[language]?.Replace(source,m=>CurrencyAliases.ContainsKey(m.Value)?MatchCase(m.Value,CurrencyAliases[m.Value]):replacements[language][m.Value])??source;
            return LocalizeNumbers(translated,language);
        }
        // Vietnamese groups thousands with "." (354.300), English with "," (354,300).
        // Only whole 3-digit groups are touched, so versions (1.0.0) and decimals stay as they are.
        static readonly Regex englishGroups=new(@"(?<![\d.,])\d{1,3}(?:,\d{3})+(?![\d]|[.,]\d)",RegexOptions.CultureInvariant);
        static readonly Regex vietnameseGroups=new(@"(?<![\d.,])\d{1,3}(?:\.\d{3})+(?![\d]|[.,]\d)",RegexOptions.CultureInvariant);
        internal static string LocalizeNumbers(string text,int language)
        {
            if(string.IsNullOrEmpty(text))return text;
            return language==(int)GameLanguage.Vietnamese
                ?englishGroups.Replace(text,m=>m.Value.Replace(',','.'))
                :vietnameseGroups.Replace(text,m=>m.Value.Replace('.',','));
        }
    }
}
