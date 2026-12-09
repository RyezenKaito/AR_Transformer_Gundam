using System;
using System.Text;
using GundamLobby;
namespace GundamGame.Administration
{
    public static class AdminAuthorizationService
    {
        static bool free;static string owner;
        public static bool IsAdmin
        {
            get
            {
                if(!AuthSession.IsAuthenticated||AuthSession.IsGuest||AuthSession.Role!="admin")return false;
                if(AuthSession.IsOfflineAccount)return true;
                try{var raw=AuthSession.AuthToken.Split('.')[0].Replace('-','+').Replace('_','/');raw=raw.PadRight((raw.Length+3)/4*4,'=');var token=UnityEngine.JsonUtility.FromJson<Token>(Encoding.UTF8.GetString(Convert.FromBase64String(raw)));return token.exp>DateTimeOffset.UtcNow.ToUnixTimeSeconds();}catch{return false;}
            }
        }
        [Serializable]sealed class Token{public long exp;}
        public static bool FreePurchase
        {
            get{if(owner!=AuthSession.PlayerId||!IsAdmin){free=false;owner=AuthSession.PlayerId;}return free&&IsAdmin;}
            set{owner=AuthSession.PlayerId;free=value&&IsAdmin;}
        }
        public static void Demand(){if(!IsAdmin)throw new UnauthorizedAccessException(Loc.Get("admin.denied"));}
        public static void Clear(){free=false;owner=null;}
    }
}
