using System;
using System.IO;
using GundamGame.Administration;
using UnityEngine;
namespace GundamLobby
{
    public static partial class PlayerProgress
    {
        public static void AdminCommand(string operation,string target,int amount)
        {
            AdminAuthorizationService.Demand();amount=Mathf.Clamp(amount,0,1000000);
            switch(operation)
            {
                case "currency":
                    if(target=="credits")Data.credits=(int)Math.Min(2000000000L,(long)Data.credits+amount);
                    else if(target=="crystals")Data.crystals=(int)Math.Min(2000000000L,(long)Data.crystals+amount);
                    else if(target=="fCores")Data.fCores=(int)Math.Min(2000000000L,(long)Data.fCores+amount);
                    else throw new ArgumentException("Invalid currency");break;
                case "unlock":foreach(var id in new[]{"Extreme","Unicorn","StrikeRouge"})if(!Data.gundams.Contains(id))Data.gundams.Add(id);break;
                case "item":
                    if(GameItems.Find(target)==null||amount<1)throw new ArgumentException("Invalid item");
                    int accepted=Mathf.Min(amount,9999-Count(target));
                    if(accepted>0){if(!CanReceive(new ItemStack(target,accepted)))throw new InvalidOperationException(GundamGame.Loc.Get("text.29420b96b277"));Add(target,accepted);}break;
                case "level":
                    if(!OwnsGundam(target)||!GundamGame.CombatDemo.PlayerSelectionData.Supports(target))throw new ArgumentException("Unit not owned");
                    var u=Unit(target);u.rank=Mathf.Clamp(amount-1,0,20);u.hpPoints=u.atkPoints=u.defPoints=u.spdPoints=0;break;
                case "stages":
                    foreach(var stage in GundamGame.Story.StoryCampaignCatalog.Stages)if(!Data.clearedStages.Contains(stage.stageId))Data.clearedStages.Add(stage.stageId);
                    for(int i=0;i<5;i++)if(!Data.clearedStages.Contains("challenge:"+i))Data.clearedStages.Add("challenge:"+i);
                    foreach(var id in new[]{"1-1","1-2","1-3"})if(!Data.clearedStages.Contains(id))Data.clearedStages.Add(id);break;
                default:throw new ArgumentException("Invalid admin operation");
            }
            string audit="ADMIN / "+operation+" / "+target+" / "+amount;Log(audit);Save();
            File.AppendAllText(Path.Combine(Application.persistentDataPath,"admin_audit.jsonl"),JsonUtility.ToJson(new AdminAudit{utc=DateTime.UtcNow.ToString("O"),playerId=AuthSession.PlayerId,operation=operation,target=target,amount=amount})+"\n");
        }
        [Serializable]sealed class AdminAudit{public string utc,playerId,operation,target;public int amount;}
    }
}

