using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace GundamCampaign
{
    [Serializable] public sealed class CampaignSave
    {
        public int schemaVersion=1;
        public List<string> completedMissionIds=new List<string>();
        public string lastSelectedMissionId="city-01";
        public bool orbit;
        public bool regionView;
        public string lastRegionId;
    }
    public sealed class CampaignProgress
    {
        public CampaignSave Data {get;private set;}=new CampaignSave();
        public string Error {get;private set;}="";
        readonly string path;
        public CampaignProgress(string savePath){path=savePath;}
        public void Load()
        {
            if(!File.Exists(path))return;
            try{Read(path);}
            catch(Exception ex)
            {
                Error="Không đọc được tiến trình. Đang dùng bản dự phòng. "+ex.Message;
                try{Read(path+".bak");}catch{Data=new CampaignSave();}
            }
        }
        void Read(string file)
        {
            var value=JsonUtility.FromJson<CampaignSave>(File.ReadAllText(file));
            if(value==null||value.schemaVersion!=1||value.completedMissionIds==null)throw new InvalidDataException("Unsupported save");
            Data=value;
        }
        public bool Completed(string id)=>Data.completedMissionIds.Contains(id);
        public bool Unlocked(CampaignMission m)=>m!=null && (string.IsNullOrEmpty(m.prerequisite)||Completed(m.prerequisite));
        public int Count(CampaignDefinition definition,int region=-1)
        {
            int n=0;foreach(var m in definition.missions)if((region<0||m.region==region)&&Completed(m.id))n++;return n;
        }
        public void Complete(CampaignMission m){if(!Unlocked(m))return;if(!Completed(m.id))Data.completedMissionIds.Add(m.id);Save();}
        public void Save()
        {
            try
            {
                var dir=Path.GetDirectoryName(path);if(!string.IsNullOrEmpty(dir))Directory.CreateDirectory(dir);
                File.WriteAllText(path+".tmp",JsonUtility.ToJson(Data,true));
                if(File.Exists(path))File.Replace(path+".tmp",path,path+".bak");else File.Move(path+".tmp",path);
                Error="";
            }
            catch(Exception ex){Error="Chưa lưu được tiến trình: "+ex.Message;Debug.LogWarning(Error);}
        }
    }
}
