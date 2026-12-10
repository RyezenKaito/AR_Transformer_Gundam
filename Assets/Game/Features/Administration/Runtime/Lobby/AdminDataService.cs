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
        [Serializable]sealed class Reply{public PlayerProgress.SaveData saveData;public int version;public string errorCode,detail;}
        [Serializable]sealed class ProfilePeek{public bool exists;public int version;public PlayerProgress.SaveData saveData;}
        static IEnumerator SyncLiveVersion(string pid,Action<bool> done)
        {
            using(var get=UnityWebRequest.Get(CloudSyncClient.BaseUrl+"/api/player/"+UnityWebRequest.EscapeURL(pid)))
            {
                if(!string.IsNullOrEmpty(AuthSession.AuthToken))get.SetRequestHeader("Authorization","Bearer "+AuthSession.AuthToken);
                get.timeout=15;
                yield return get.SendWebRequest();
                if(get.result!=UnityWebRequest.Result.Success||pid!=AuthSession.PlayerId||!AdminAuthorizationService.IsAdmin){done(false);yield break;}
                ProfilePeek peek=null;
                try{peek=JsonUtility.FromJson<ProfilePeek>(get.downloadHandler.text);}catch(ArgumentException){}
                if(peek!=null&&peek.exists&&peek.saveData!=null&&peek.version>0)
                {
                    CloudSyncClient.AcceptAdminSnapshot(JsonUtility.ToJson(peek.saveData),peek.version);
                    done(true);yield break;
                }
            }
            done(false);
        }
        public static IEnumerator Execute(string operation,string target,int amount,Action<bool,string> done)
        {
            if(!AdminAuthorizationService.IsAdmin){done(false,Loc.Get("admin.denied"));yield break;}
            if(AuthSession.IsOfflineAccount)
            {try{PlayerProgress.AdminCommand(operation,target,amount);RefreshLobby();done(true,Loc.Get("admin.saved"));}catch(Exception e){done(false,e.Message);}yield break;}
            string pid=AuthSession.PlayerId;
            if(CloudSyncClient.ServerVersion<=0)
            {
                bool synced=false;
                yield return SyncLiveVersion(pid,ok=>synced=ok);
                if(pid!=AuthSession.PlayerId||!AdminAuthorizationService.IsAdmin){done(false,Loc.Get("admin.denied"));yield break;}
            }
            for(int attempt=0;attempt<2;attempt++)
            {
                var body=new Request{operation=operation,target=target,amount=amount,expectedVersion=CloudSyncClient.ServerVersion};
                using(var req=new UnityWebRequest(CloudSyncClient.BaseUrl+"/api/admin/command","POST"))
                {
                    req.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(body)));req.downloadHandler=new DownloadHandlerBuffer();req.SetRequestHeader("Content-Type","application/json");req.SetRequestHeader("Authorization","Bearer "+AuthSession.AuthToken);req.timeout=45;
                    yield return req.SendWebRequest();
                    if(pid!=AuthSession.PlayerId||!AdminAuthorizationService.IsAdmin){done(false,Loc.Get("admin.denied"));yield break;}
                    Reply reply=null;
                    try{reply=JsonUtility.FromJson<Reply>(req.downloadHandler.text);}catch(ArgumentException){}
                    if(req.responseCode==409&&attempt==0)
                    {
                        bool resynced=false;
                        yield return SyncLiveVersion(pid,ok=>resynced=ok);
                        if(resynced)continue;
                    }
                    if(req.result!=UnityWebRequest.Result.Success){done(false,Loc.Error(reply?.errorCode,string.IsNullOrEmpty(reply?.detail)?Loc.Get("admin.networkError"):reply.detail));yield break;}
                    if(reply?.saveData==null){done(false,Loc.Get("admin.networkError"));yield break;}
                    CloudSyncClient.AcceptAdminSnapshot(JsonUtility.ToJson(reply.saveData),reply.version);
                    RefreshLobby();
                    done(true,Loc.Get("admin.saved"));
                    yield break;
                }
            }
        }
        static void RefreshLobby()
        {
            var dash=UnityEngine.Object.FindAnyObjectByType<HomeLobbyDashboard>();
            if(dash)dash.Refresh();
        }
    }
}
