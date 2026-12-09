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
            for(int i=0;i<2;i++)
            {
                var keys=replacements[i].Keys.OrderByDescending(s=>s.Length).Select(Regex.Escape);
                patterns[i]=new Regex(@"(?<![\p{L}])(?:"+string.Join("|",keys)+@")(?![\p{L}])",RegexOptions.CultureInvariant|RegexOptions.IgnoreCase);
            }
        }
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
            return patterns[language]?.Replace(source,m=>replacements[language][m.Value])??source;
        }
    }
}
