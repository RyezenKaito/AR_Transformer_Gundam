using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using GundamGame;
using GundamGame.CombatDemo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GundamLobby.Editor
{
    public static class BetaReadinessValidator
    {
        const string Report="Docs/Reports/BetaReadinessReport.md";
        static readonly List<string> lines=new();static int failures;
        static void Check(string name,bool pass,string evidence="")
        {lines.Add("- "+(pass?"PASS":"FAIL")+" — "+name+(evidence.Length>0?": "+evidence:""));if(!pass)failures++;}
        [MenuItem("Gundam/Beta/Run Full Beta Readiness Check")]
        public static void Run()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play Mode first.");
            if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Save open scene edits before validation.");
            lines.Clear();failures=0;lines.Add("# Beta readiness — AR Transformer Gundam\n\nGenerated: "+DateTime.Now.ToString("yyyy-MM-dd HH:mm")+"\n");
            var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(BetaDisplayAuthoring.Pc);
            Check("PC native render scale and 4× MSAA",pipeline&&Mathf.Approximately(pipeline.renderScale,1)&&pipeline.msaaSampleCount>=4);
            Check("1920×1080 default",PlayerSettings.defaultScreenWidth==1920&&PlayerSettings.defaultScreenHeight==1080);
            Check("Product branding",PlayerSettings.productName=="AR Transformer Gundam"&&PlayerSettings.bundleVersion=="0.9.0-beta.1");
            Check("C# compilation",!EditorUtility.scriptCompilationFailed);
            TestAccounts();
            CheckLocalization();
            var bank=Resources.Load<AudioCatalog>("AudioCatalog");
            Check("Audio catalog populated",bank&&bank.clips.Length>=93&&bank.clips.All(c=>c.clip));
            Check("Nine BGM tracks",bank&&bank.clips.Count(c=>c.group=="BGM")==9);
            Check("Eighteen UI sounds",bank&&bank.clips.Count(c=>c.group=="UI")==18);
            Check("Mixer routes",Resources.Load<UnityEngine.Audio.AudioMixer>("GundamMasterMixer"));
            CheckScenes();
            lines.Add("\n## Manual acceptance still required\n\n- English/Vietnamese full-flow visual review, including dynamic strings.\n- Listen to layered skills and adjust the mix against actual impact frames.\n- Two-client online session, disconnect/reconnect and production backend deployment.\n- Android device AR support, safe areas and performance.\n- Measure the 30–45 minute economy target in a real play session.\n- Release executable smoke test.\n");
            lines.Add("\nAutomated failures: "+failures+". A partial implementation is not release approval.\n");
            Directory.CreateDirectory("Docs/Reports");File.WriteAllText(Report,string.Join("\n",lines));Debug.Log("Beta validation finished: "+failures+" failures. "+Report);
        }
        static void TestAccounts()
        {
            const string a="beta_qa_isolation_a",b="beta_qa_isolation_b";
            string cloudId=PlayerPrefs.GetString(CloudSyncClient.PlayerIdPrefKey,"");bool hadId=PlayerPrefs.HasKey(CloudSyncClient.PlayerIdPrefKey);
            var snapshot=new Dictionary<string,string>();
            foreach(string id in new[]{a,b})foreach(string key in new[]{PlayerProgress.SaveKey+"."+id,PlayerSelectionData.LegacyPreferenceKey+"."+id})snapshot[key]=PlayerPrefs.HasKey(key)?PlayerPrefs.GetString(key):null;
            try
            {
                CloudSyncClient.SetAuthenticatedIdentity(a,"",false);PlayerProgress.SwitchAccount(a,"Beta QA A",null,true);
                var fresh=JsonUtility.FromJson<PlayerProgress.SaveData>(PlayerProgress.ExportJson());
                Check("Fresh account owns ONEX only",fresh.gundams.SequenceEqual(new[]{"Extreme"})&&fresh.activeGundam=="Extreme"&&fresh.schema>=4);
                Check("Starter economy",fresh.credits==1500&&fresh.crystals==100&&fresh.fCores==2&&fresh.inventorySlots==10);
                Check("Unit prices",PlayerProgress.Rules.GundamPrice("Unicorn")==8000&&PlayerProgress.Rules.GundamPrice("StrikeRouge")==10000);
                Check("Purchase blocked without credits",!PlayerProgress.BuyGundam("Unicorn",out _));
                PlayerProgress.GrantTutorialBonus(8000,0,null,0,"QA only");Check("Purchase and equip",PlayerProgress.BuyGundam("Unicorn",out _));PlayerProgress.SetActiveGundam("Unicorn");PlayerProgress.MarkStageCleared("qa-stage");
                CloudSyncClient.SetAuthenticatedIdentity(b,"",false);PlayerProgress.SwitchAccount(b,"Beta QA B",null,true);
                Check("Second account isolated",!PlayerProgress.OwnsGundam("Unicorn")&&PlayerProgress.Credits==1500&&!PlayerProgress.IsStageCleared("qa-stage")&&PlayerSelectionData.EquippedId=="Extreme");
                CloudSyncClient.SetAuthenticatedIdentity(a,"",false);PlayerProgress.SwitchAccount(a,"Beta QA A",null,false);
                Check("Returning account retains purchase and progress",PlayerProgress.OwnsGundam("Unicorn")&&PlayerProgress.IsStageCleared("qa-stage")&&PlayerSelectionData.EquippedId=="Unicorn");
            }
            catch(Exception ex){Check("Account isolation tests",false,ex.ToString());}
            finally
            {
                CloudSyncClient.DisconnectForLogout();
                foreach(var pair in snapshot){if(pair.Value==null)PlayerPrefs.DeleteKey(pair.Key);else PlayerPrefs.SetString(pair.Key,pair.Value);}
                foreach(string id in new[]{a,b}){PlayerPrefs.DeleteKey("Gundam.Cloud.Pending."+id);PlayerPrefs.DeleteKey("Gundam.Cloud.Version."+id);}
                if(hadId)PlayerPrefs.SetString(CloudSyncClient.PlayerIdPrefKey,cloudId);else PlayerPrefs.DeleteKey(CloudSyncClient.PlayerIdPrefKey);
                PlayerPrefs.Save();PlayerProgress.Reload();
            }
        }
        [MenuItem("Gundam/Localization/Audit Parity & Hardcoded Strings")]
        public static void Audit(){lines.Clear();failures=0;CheckLocalization();Directory.CreateDirectory("Docs/Reports/Beta");File.WriteAllText("Docs/Reports/Beta/LocalizationAudit.txt",string.Join("\n",lines));}
        static void CheckLocalization()
        {
            var en=JsonUtility.FromJson<LocalizationManager.Table>(Resources.Load<TextAsset>("Localization/en").text).entries;
            var vi=JsonUtility.FromJson<LocalizationManager.Table>(Resources.Load<TextAsset>("Localization/vi").text).entries;
            Check("EN/VI key parity and nonempty values",en.Select(e=>e.key).OrderBy(k=>k).SequenceEqual(vi.Select(e=>e.key).OrderBy(k=>k))&&en.All(e=>!string.IsNullOrWhiteSpace(e.value))&&vi.All(e=>!string.IsNullOrWhiteSpace(e.value)),en.Length+" keys");
            var issues=new List<string>();
            var literals=new Regex("\"[^\"\\r\\n]*[àáạảãăằắặẳẵâầấậẩẫđèéẹẻẽêềếệểễìíịỉĩòóọỏõôồốộổỗơờớợởỡùúụủũưừứựửữỳýỵỷỹÀÁẠẢÃĂÂĐÈÉÊÌÍÒÓÔƠÙÚƯỲÝ][^\"\\r\\n]*\"");
            foreach(string path in Directory.GetFiles("Assets/Game","*.cs",SearchOption.AllDirectories))
            {
                if(path.Replace('\\','/').Contains("/Editor/"))continue;
                int n=0;foreach(string line in File.ReadLines(path)){n++;if(line.TrimStart().StartsWith("//"))continue;if(literals.IsMatch(line))issues.Add(path+":"+n);}
            }
            Check("Zero hardcoded Vietnamese strings",issues.Count==0,issues.Count+" lines still require migration");
            Directory.CreateDirectory("Docs/Reports/Beta");File.WriteAllLines("Docs/Reports/Beta/LocalizationRemaining.txt",issues);
        }
        static void CheckScenes()
        {
            var setup=EditorSceneManager.GetSceneManagerSetup();
            try
            {
                foreach(var scene in EditorBuildSettings.scenes.Where(s=>s.enabled&&s.path.StartsWith("Assets/Game/Scenes/")))
                {
                    if(!File.Exists(scene.path)){Check(scene.path,false,"Missing scene file");continue;}
                    var open=EditorSceneManager.OpenScene(scene.path,OpenSceneMode.Single);int missing=0,refs=0;
                    foreach(var root in open.GetRootGameObjects())foreach(var transform in root.GetComponentsInChildren<Transform>(true))
                    {
                        missing+=GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject);
                        foreach(var component in transform.GetComponents<Component>())
                        {
                            if(!component)continue;var iterator=new SerializedObject(component).GetIterator();
                            while(iterator.Next(true))if(iterator.propertyType==SerializedPropertyType.ObjectReference&&iterator.objectReferenceValue==null&&iterator.objectReferenceEntityIdValue!=default)refs++;
                        }
                    }
                    Check(scene.path,missing==0&&refs==0,$"Missing scripts {missing}; missing references {refs}");
                }
            }
            finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        }
    }
}
