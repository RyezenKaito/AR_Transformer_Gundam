using System;
using System.IO;
using UnityEngine;

namespace GundamGame
{
    // Branding changes Unity's persistent path and Windows PlayerPrefs registry key.
    // Preserve saves without automatically restoring old authentication credentials.
    public static class LegacyPlayerDataMigration
    {
        const string Marker="Gundam.Beta.BrandMigration.v1";
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void Migrate()
        {
            if(PlayerPrefs.GetInt(Marker,0)==1)return;
            try
            {
                var company=Directory.GetParent(Application.persistentDataPath);
                string legacy=Path.Combine(company.Parent.FullName,"DefaultCompany","Unicorn Gundam Demo");
                if(Directory.Exists(legacy)&&Path.GetFullPath(legacy)!=Path.GetFullPath(Application.persistentDataPath))
                {
                    Directory.CreateDirectory(Application.persistentDataPath);
                    foreach(var file in Directory.GetFiles(legacy,"*.json"))
                    {
                        string name=Path.GetFileName(file);
                        if(name!="gundam_accounts.json"&&!name.StartsWith("campaign")&&name!="settings.json")continue;
                        string target=Path.Combine(Application.persistentDataPath,name);
                        if(!File.Exists(target))File.Copy(file,target,false);
                    }
                }
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
                string key=Application.isEditor?@"Software\Unity\UnityEditor\DefaultCompany\Unicorn Gundam Demo":@"Software\DefaultCompany\Unicorn Gundam Demo";
                var start=new System.Diagnostics.ProcessStartInfo("reg.exe","query \"HKCU\\"+key+"\"")
                {UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
                using(var process=System.Diagnostics.Process.Start(start))
                {
                    string output=process.StandardOutput.ReadToEnd();process.StandardError.ReadToEnd();process.WaitForExit(2000);
                    foreach(string line in output.Split('\n'))
                    {
                        var match=System.Text.RegularExpressions.Regex.Match(line,@"^\s*(.+?)\s+(REG_BINARY|REG_SZ|REG_DWORD)\s+(.*)$");
                        if(!match.Success)continue;string name=match.Groups[1].Value;
                        int hash=name.LastIndexOf("_h",StringComparison.Ordinal);string clean=hash>0?name.Substring(0,hash):name;
                        if(!clean.StartsWith("Gundam.Progression.")&&!clean.StartsWith("GundamLobby.ActiveStriker.")&&!clean.StartsWith("Gundam.Settings."))continue;
                        if(PlayerPrefs.HasKey(clean))continue;
                        string type=match.Groups[2].Value,value=match.Groups[3].Value.Trim();
                        if(type=="REG_BINARY")
                        {var bytes=new byte[value.Length/2];for(int i=0;i<bytes.Length;i++)bytes[i]=Convert.ToByte(value.Substring(i*2,2),16);PlayerPrefs.SetString(clean,System.Text.Encoding.UTF8.GetString(bytes).TrimEnd('\0'));}
                        else if(type=="REG_SZ")PlayerPrefs.SetString(clean,value);
                        else if(type=="REG_DWORD")PlayerPrefs.SetInt(clean,Convert.ToInt32(value.StartsWith("0x")?value.Substring(2):value,16));
                    }
                }
#endif
                PlayerPrefs.SetInt(Marker,1);PlayerPrefs.Save();
            }
            catch(Exception ex){Debug.LogWarning("Legacy save migration deferred: "+ex.Message);}
        }
    }
}
