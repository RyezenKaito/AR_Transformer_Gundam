using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GundamGame;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace GundamLobby.Editor
{
    [InitializeOnLoad]
    public static class FontSwitchValidation
    {
        const string Flag="Gundam.FontSwitchQA",Folder="Docs/Reports/FontSwitchFix";
        static IEnumerator flow;static double until,deadline;static readonly List<string> report=new();static GameLanguage originalLanguage;
        static FontSwitchValidation(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Mode;}
        [MenuItem("Gundam/Validation/Check Tab Font Switching")]
        public static void Run()
        {
            if(EditorApplication.isCompiling||EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Finish compilation first.");
            if(flow!=null)return;
            SessionState.SetBool(Flag,true);
            if(EditorApplication.isPlaying)Start();else EditorApplication.isPlaying=true;
        }
        static void Mode(PlayModeStateChange state){if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Flag,false))Start();}
        static void Start()
        {
            originalLanguage=LocalizationManager.Language;Directory.CreateDirectory(Folder);report.Clear();deadline=EditorApplication.timeSinceStartup+120;flow=Validate();Application.logMessageReceived+=Log;
        }
        static void Log(string text,string trace,LogType type){if(type==LogType.Exception||type==LogType.Error||type==LogType.Assert)report.Add("UNITY ERROR: "+text);}
        static void Tick()
        {
            if(flow==null||!EditorApplication.isPlaying||EditorApplication.timeSinceStartup<until)return;
            try
            {
                if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Font switching validation timed out.");
                if(!flow.MoveNext()){Finish();return;}
                until=EditorApplication.timeSinceStartup+(flow.Current is double seconds?seconds:.25);
            }
            catch(Exception e){report.Add("FAIL: "+e);Finish();}
        }
        static void Finish()
        {
            flow=null;SessionState.SetBool(Flag,false);Application.logMessageReceived-=Log;LocalizationManager.SetLanguage(originalLanguage);
            File.WriteAllLines(Folder+"/Validation.txt",report);Debug.Log("Font switch validation finished: "+Folder+"/Validation.txt");
        }
        static void CheckMeshes(string step)
        {
            var labels=UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude).Where(t=>t.GetComponent<LocalizedText>()&&t.textInfo.characterCount>0).ToArray();
            int checkedLabels=0;
            foreach(var label in labels)
            {
                var prior=new List<Vector2[]>();var counts=new List<int>();
                foreach(var mesh in label.textInfo.meshInfo){counts.Add(mesh.vertexCount);prior.Add(mesh.uvs0==null?Array.Empty<Vector2>():mesh.uvs0.Take(mesh.vertexCount).Select(v=>new Vector2(v.x,v.y)).ToArray());}
                var oldFont=label.font;label.ForceMeshUpdate(false,true);
                bool stable=oldFont==label.font&&prior.Count==label.textInfo.meshInfo.Length;
                for(int m=0;stable&&m<prior.Count;m++)
                {
                    var mesh=label.textInfo.meshInfo[m];stable=counts[m]==mesh.vertexCount;
                    for(int v=0;stable&&v<prior[m].Length;v++)stable=Vector2.SqrMagnitude(prior[m][v]-new Vector2(mesh.uvs0[v].x,mesh.uvs0[v].y))<.00000001f;
                }
                if(!stable)throw new InvalidOperationException(step+": stale glyph UVs on "+label.name+" / "+label.text);
                if(label.text.Contains("[MISSING:")||label.text.Contains("@legacy.")||label.text.Contains("@text."))throw new InvalidOperationException(step+": unresolved text on "+label.name);
                checkedLabels++;
            }
            if(checkedLabels==0)throw new InvalidOperationException(step+": no localized labels found.");
            report.Add("PASS: "+step+" / "+checkedLabels+" labels retain identical glyph UVs after a forced reparse.");
        }
        static IEnumerator Validate()
        {
            yield return 1.0;
            if(AuthOverlayUi.Instance)typeof(AuthOverlayUi).GetMethod("CloseOverlay",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)?.Invoke(AuthOverlayUi.Instance,null);
            var dash=UnityEngine.Object.FindAnyObjectByType<HomeLobbyDashboard>();if(!dash)throw new InvalidOperationException("Open HomeLobby first.");
            var services=LobbyServices.For(dash);
            for(int round=0;round<2;round++)for(int lang=0;lang<2;lang++)
            {
                LocalizationManager.SetLanguage((GameLanguage)lang);yield return .35;
                foreach(string section in new[]{"COMMANDER PROFILE","MAIL","MISSIONS","ITEM GUIDE"})
                {
                    services.Open(section);yield return .35;CheckMeshes(round+" / "+lang+" / "+section);
                    if(round==0&&section=="COMMANDER PROFILE"){ScreenCapture.CaptureScreenshot(Folder+"/Profile_"+(lang==0?"EN":"VI")+".png");yield return .25;}
                    services.Close();yield return .1;
                }
                dash.inventory.Open();yield return .4;CheckMeshes(round+" / "+lang+" / Inventory");dash.inventory.Close();
                dash.shopPanel.Open();yield return .4;CheckMeshes(round+" / "+lang+" / Shop");
                var category=dash.shopPanel.categoryButtons[1].GetComponentInChildren<TMP_Text>();
                if(category.text!=(lang==0?"UPGRADE MATERIALS":"VẬT LIỆU NÂNG CẤP"))throw new InvalidOperationException("Upgrade category is not translated: "+category.text);
                if(dash.shopPanel.categoryButtons[4].GetComponentInChildren<TMP_Text>().text!=(lang==0?"STRIKE DESIGNS":"NGOẠI TRANG"))throw new InvalidOperationException("Design category is not translated.");
                if(((TMP_Text)dash.shopPanel.searchField.placeholder).text!=(lang==0?"Enter item name...":"Nhập tên vật phẩm..."))throw new InvalidOperationException("Shop placeholder is not translated.");
                if(round==0){ScreenCapture.CaptureScreenshot(Folder+"/Shop_"+(lang==0?"EN":"VI")+".png");yield return .3;}
                report.Add("PASS: Shop upgrade/design categories and input placeholder resolve in "+lang);
                dash.shopPanel.searchField.SetTextWithoutNotify("QA-player-input");LocalizationManager.SetLanguage((GameLanguage)(1-lang));yield return .3;
                if(dash.shopPanel.searchField.text!="QA-player-input")throw new InvalidOperationException("Language switch changed user search text.");
                LocalizationManager.SetLanguage((GameLanguage)lang);dash.shopPanel.searchField.SetTextWithoutNotify("");dash.shopPanel.RefreshResults();yield return .3;
                for(int item=0;item<dash.shopPanel.catalog.items.Length;item++){dash.shopPanel.ShowItem(item);yield return .08;}
                dash.shopPanel.CloseDetail();yield return .3;CheckMeshes(round+" / "+lang+" / Shop details");dash.shopPanel.Close();
                dash.weaponry.Open();yield return .4;CheckMeshes(round+" / "+lang+" / Weaponry");dash.weaponry.Close();
                dash.striker.Open();yield return .4;CheckMeshes(round+" / "+lang+" / Switch Gundam");dash.striker.Close();
                SettingsPanelUI.Open();yield return .3;
                for(int tab=0;tab<5;tab++)
                {
                    var panel=UnityEngine.Object.FindAnyObjectByType<SettingsPanelUI>();var button=panel.GetComponentsInChildren<Button>().First(b=>b.name=="Tab "+tab);button.onClick.Invoke();yield return .3;CheckMeshes(round+" / "+lang+" / Settings tab "+tab);
                }
                SettingsPanelUI.Close();yield return .2;
            }
            // Verify imported music is actually playable through the BGM mixer route.
            foreach(string track in new[]{"login","lobby","shop","briefing","battle","boss","domain","victory","defeat"})
            {
                AudioManager.Music(track);yield return 1.4;
                var source=UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude).FirstOrDefault(a=>a.isPlaying&&a.clip&&a.clip.name==track&&a.GetComponentInParent<AudioManager>());
                if(!source||!source.outputAudioMixerGroup||source.clip.frequency!=44100)throw new InvalidOperationException("New score is not playing/routed: "+track);
                if(source.loop!=(track!="victory"&&track!="defeat"))throw new InvalidOperationException("Incorrect score loop flag: "+track);
                report.Add("PASS: BGM "+track+" playing through "+source.outputAudioMixerGroup.name+" / "+source.clip.length+"s / 44.1 kHz");
            }
            AudioManager.Music("lobby");
            // Change language while a translated modal remains open (not only between views).
            services.Open("COMMANDER PROFILE");yield return .3;
            for(int i=0;i<6;i++){LocalizationManager.SetLanguage((GameLanguage)(i%2));yield return .3;CheckMeshes("Live language toggle "+i);}
            LocalizationManager.SetLanguage(originalLanguage);yield return .3;CheckMeshes("Restored profile");ScreenCapture.CaptureScreenshot(Folder+"/FinalProfile.png");yield return .3;
            report.Add("PASS: repeated tab opening, all five settings tabs, live EN/VI switching; no account purchases, reset, or cloud uploads performed.");
        }
    }
}
