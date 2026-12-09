using System;
using System.Collections;
using System.Text;
using GundamLobby;
using UnityEngine;
using UnityEngine.Networking;
namespace GundamGame.Administration
{
    public static class AdminDataService
    {
        [Serializable]sealed class Request{public string operation,target;public int amount,expectedVersion;}
        [Serializable]sealed class Reply{public PlayerProgress.SaveData saveData;public int version;public string errorCode;}
        public static IEnumerator Execute(string operation,string target,int amount,Action<bool,string> done)
        {
            if(!AdminAuthorizationService.IsAdmin){done(false,Loc.Get("admin.denied"));yield break;}
            if(AuthSession.IsOfflineAccount)
            {try{PlayerProgress.AdminCommand(operation,target,amount);done(true,Loc.Get("admin.saved"));}catch(Exception e){done(false,e.Message);}yield break;}
            string pid=AuthSession.PlayerId;
            var body=new Request{operation=operation,target=target,amount=amount,expectedVersion=CloudSyncClient.ServerVersion};
            using(var req=new UnityWebRequest(CloudSyncClient.BaseUrl+"/api/admin/command","POST"))
            {
                req.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(body)));req.downloadHandler=new DownloadHandlerBuffer();req.SetRequestHeader("Content-Type","application/json");req.SetRequestHeader("Authorization","Bearer "+AuthSession.AuthToken);req.timeout=45;
                yield return req.SendWebRequest();
                if(pid!=AuthSession.PlayerId||!AdminAuthorizationService.IsAdmin){done(false,Loc.Get("admin.denied"));yield break;}
                Reply reply=null;
                try{reply=JsonUtility.FromJson<Reply>(req.downloadHandler.text);}catch(ArgumentException){}
                if(req.result!=UnityWebRequest.Result.Success){done(false,Loc.Error(reply?.errorCode,Loc.Get("admin.networkError")));yield break;}
                if(reply?.saveData==null){done(false,Loc.Get("admin.networkError"));yield break;}
                CloudSyncClient.AcceptAdminSnapshot(JsonUtility.ToJson(reply.saveData),reply.version);done(true,Loc.Get("admin.saved"));
            }
        }
    }
}
