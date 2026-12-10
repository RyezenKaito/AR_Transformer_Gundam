using System;
using System.Collections.Generic;
using UnityEngine;
namespace GundamLobby
{
 public static partial class PlayerProgress
 {
  public const string SaveKey="Gundam.Progression.v1";
  [Serializable] public sealed class SaveData
  {
   public int credits,crystals,fCores,inventorySlots,unicornSkin,rougeSkin,extremeSkin;
   public int schema,purchases,uses,upgrades,victories;
   public int commanderLevel=1,commanderXp;
   public string commanderName,activeGundam="Extreme",preferredLanguage="vi";
   public int tutorialStatus;
   public List<string> tutorialFlags=new List<string>();
   public List<string> clearedStages=new List<string>();
   public List<ItemStack> items=new List<ItemStack>(); public List<UnitUpgrade> units=new List<UnitUpgrade>();
   public List<string> claims=new List<string>(),history=new List<string>();
   public List<string> gundams=new List<string>(),skins=new List<string>(),rewardClaims=new List<string>();
  }
  static SaveData data;static EconomyRules rules;
  public static int Version {get;private set;}
  public static event Action<string,string> Saved;
  public static EconomyRules Rules {get {if(!rules)rules=Resources.Load<EconomyRules>("GundamEconomyRules");if(!rules)rules=ScriptableObject.CreateInstance<EconomyRules>();return rules;}}
  static void Normalize(SaveData s)
  {
   s.gundams??=new List<string>();s.skins??=new List<string>();s.rewardClaims??=new List<string>();s.tutorialFlags??=new List<string>();s.clearedStages??=new List<string>();
   s.credits=Mathf.Max(0,s.credits);s.crystals=Mathf.Max(0,s.crystals);s.fCores=Mathf.Max(0,s.fCores);
   s.commanderLevel=Mathf.Max(1,s.commanderLevel);s.commanderXp=Mathf.Max(0,s.commanderXp);
   s.inventorySlots=Mathf.Clamp(s.inventorySlots,Rules.initialInventorySlots,Rules.maximumInventorySlots);
   if(!s.gundams.Contains("Extreme"))s.gundams.Add("Extreme");
   if(string.IsNullOrWhiteSpace(s.activeGundam)||!s.gundams.Contains(s.activeGundam))s.activeGundam="Extreme";
   InitializeItems(s);
   int maxUnitLvl=1;
   if(s.units!=null)for(int i=0;i<s.units.Count;i++)if(s.units[i]!=null)maxUnitLvl=Mathf.Max(maxUnitLvl,1+Mathf.Max(0,s.units[i].rank));
   s.commanderLevel=Mathf.Max(1,s.commanderLevel,maxUnitLvl);
   s.schema=Mathf.Max(4,s.schema);
  }
  static string ActiveSaveKey
  {
   get
   {
    string sid=CloudSyncClient.CurrentSessionId;
    return string.IsNullOrEmpty(sid)?SaveKey:(SaveKey+"."+sid);
   }
  }
   static SaveData Data
  {
   get
   {
    if(data!=null)return data;
    bool secondary=CloudSyncClient.IsSecondaryInstance;
    if(!secondary)
    {
     string key=ActiveSaveKey;
     string json=PlayerPrefs.GetString(key,"");
     if(string.IsNullOrEmpty(json)&&key!=SaveKey&&!CloudSyncClient.HasExplicitAccount)json=PlayerPrefs.GetString(SaveKey,"");
     try{if(json.Length>0)data=JsonUtility.FromJson<SaveData>(json);}catch(ArgumentException){data=null;}
    }
    if(data==null)
    {
     string cname=secondary?("Pilot_"+CloudSyncClient.PlayerId.Replace("pilot_","")):"";
     data=new SaveData{credits=Rules.startingCredits,crystals=Rules.startingCrystals,fCores=Rules.startingFCores,inventorySlots=Rules.initialInventorySlots,commanderName=cname};
     data.gundams.Add("Extreme");
    }
    Normalize(data);return data;
   }
  }
  public static int CommanderLevel=>Mathf.Max(1,Data.commanderLevel,UnitLevel(ActiveGundam));
  public static int CommanderXp=>Mathf.Max(0,Data.commanderXp);
  public static int CommanderXpForNextLevel=>100*CommanderLevel;
  public static float CommanderProgress=>Mathf.Clamp01(CommanderXp/(float)Mathf.Max(1,CommanderXpForNextLevel));
  public static string ActiveGundam=>string.IsNullOrWhiteSpace(Data.activeGundam)?"Extreme":Data.activeGundam;
  public static void SetActiveGundam(string id)
  {
   if(string.IsNullOrWhiteSpace(id)||!OwnsGundam(id))return;
   Data.activeGundam=id;
   if(GundamGame.CombatDemo.PlayerSelectionData.Supports(id))GundamGame.CombatDemo.PlayerSelectionData.Equip(id);
   Save();
  }
  public static bool IsStageCleared(string stageId)=>!string.IsNullOrEmpty(stageId)&&Data.clearedStages!=null&&Data.clearedStages.Contains(stageId);
  public static void MarkStageCleared(string stageId)
  {
   if(string.IsNullOrEmpty(stageId))return;
   Data.clearedStages??=new List<string>();
   if(!Data.clearedStages.Contains(stageId)){Data.clearedStages.Add(stageId);Save();}
  }
  static void AddCommanderXpInternal(int amount)
  {
   if(amount<=0)return;
   Data.commanderLevel=Mathf.Max(1,Data.commanderLevel);
   Data.commanderXp=Mathf.Max(0,Data.commanderXp)+amount;
   while(Data.commanderXp>=100*Data.commanderLevel)
   {
    Data.commanderXp-=100*Data.commanderLevel;
    Data.commanderLevel++;
   }
  }
  public static int TutorialStatus=>Data.tutorialStatus;
  public static bool HasTutorialFlag(string flag)=>!string.IsNullOrEmpty(flag)&&Data.tutorialFlags!=null&&Data.tutorialFlags.Contains(flag);
  public static string[] TutorialFlags=>Data.tutorialFlags!=null?Data.tutorialFlags.ToArray():Array.Empty<string>();
  public static void SetTutorialStatus(int status)
  {
   Data.tutorialStatus=Mathf.Clamp(status,0,3);
   Save();
  }
  public static void MarkTutorialFlag(string flag)
  {
   if(string.IsNullOrEmpty(flag))return;
   if(Data.tutorialFlags==null)Data.tutorialFlags=new List<string>();
   if(!Data.tutorialFlags.Contains(flag)){Data.tutorialFlags.Add(flag);Save();}
  }
  public static void ResetTutorialForReplay()
  {
   Data.tutorialStatus=1;
   Data.tutorialFlags=new List<string>();
   Save();
  }
  public static void GrantTutorialBonus(int credits,int crystals,string itemId,int itemCount,string summary)
  {
   if(credits>0)Data.credits+=credits;
   if(crystals>0)Data.crystals+=crystals;
   if(!string.IsNullOrEmpty(itemId)&&itemCount>0)Add(itemId,itemCount);
   if(credits>=1000)AddCommanderXpInternal(50);
   Log(string.IsNullOrEmpty(summary)?"Tutorial bonus received":summary);
   Save();
  }
  public static void SwitchAccount(string playerId,string commanderName,string cloudSaveJson,bool isNewAccount)
  {
   data=null;
   if(!isNewAccount&&PlayerPrefs.GetInt("Gundam.Cloud.Pending."+playerId,0)>0)
   {
    string pending=PlayerPrefs.GetString(SaveKey+"."+playerId,"");
    try{if(!string.IsNullOrEmpty(pending))data=JsonUtility.FromJson<SaveData>(pending);}catch(ArgumentException){data=null;}
    if(data!=null&&!string.IsNullOrEmpty(cloudSaveJson))System.IO.File.WriteAllText(System.IO.Path.Combine(Application.persistentDataPath,"login-cloud-backup-"+playerId+".json"),cloudSaveJson);
   }
   if(data==null&&!string.IsNullOrWhiteSpace(cloudSaveJson)&&!isNewAccount)
   {
    try{data=JsonUtility.FromJson<SaveData>(cloudSaveJson);}catch(ArgumentException){data=null;}
   }
   if(data==null&&!isNewAccount&&!CloudSyncClient.IsSecondaryInstance)
   {
    string local=PlayerPrefs.GetString(SaveKey+"."+playerId,"");
    try{if(local.Length>0)data=JsonUtility.FromJson<SaveData>(local);}catch(ArgumentException){data=null;}
   }
   if(data==null)
   {
    data=new SaveData
    {
     credits=isNewAccount?1500:Rules.startingCredits,
     crystals=isNewAccount?100:Rules.startingCrystals,
     fCores=Rules.startingFCores,
     inventorySlots=Rules.initialInventorySlots,
     commanderLevel=1,
     commanderXp=0,
     commanderName=commanderName??"",
     activeGundam="Extreme",
     tutorialStatus=isNewAccount?0:3
    };
    data.gundams.Add("Extreme");
   }
   if(!string.IsNullOrWhiteSpace(commanderName)&&(isNewAccount||string.IsNullOrWhiteSpace(data.commanderName)))data.commanderName=commanderName.Trim();
   Normalize(data);
   if(!CloudSyncClient.IsSecondaryInstance)
   {
    PlayerPrefs.SetString(SaveKey+"."+playerId,JsonUtility.ToJson(data));
    PlayerPrefs.Save();
   }
   if(GundamGame.CombatDemo.PlayerSelectionData.Supports(data.activeGundam))
    GundamGame.CombatDemo.PlayerSelectionData.Equip(data.activeGundam);
   Version++;
  }
  public static int Credits=>Data.credits;
  public static string PreferredLanguage=>Data.preferredLanguage=="en"?"en":"vi";
  public static void SetPreferredLanguage(string value){value=value=="en"?"en":"vi";if(Data.preferredLanguage==value)return;Data.preferredLanguage=value;Save();}
  public static int Crystals=>Data.crystals;
  public static int FCores=>Data.fCores;
  public static int InventorySlots=>Data.inventorySlots;
  public static int NextSlotPrice=>Rules.slotBasePrice+(InventorySlots-Rules.initialInventorySlots)*Rules.slotPriceIncrement;
  public static bool OwnsGundam(string id)=>Data.gundams.Contains(id);
  public static bool OwnsSkin(string id,int skin)=>skin==0||Data.skins.Contains(id+":"+skin);
  public static int EquippedSkin(string id)=>id=="Unicorn"?Data.unicornSkin:id=="StrikeRouge"?Data.rougeSkin:id=="Extreme"?Data.extremeSkin:0;
  public static void ClearSession(){data=null;Version++;}
  public static void Reload(){data=null;Version++;}
  public static string ExportJson()=>JsonUtility.ToJson(Data);
  public static bool ImportFromCloud(string saveDataJson)
  {
   if(string.IsNullOrWhiteSpace(saveDataJson))return false;
   SaveData parsed;
   try{parsed=JsonUtility.FromJson<SaveData>(saveDataJson);}catch(ArgumentException){return false;}
   if(parsed==null)return false;
   Normalize(parsed);
   data=parsed;
   if(!CloudSyncClient.IsSecondaryInstance)
   {
    PlayerPrefs.SetString(ActiveSaveKey,JsonUtility.ToJson(data));
    PlayerPrefs.Save();
   }
   Version++;
   return true;
  }
  static void Save()
  {
   string json=JsonUtility.ToJson(Data);
   if(!CloudSyncClient.IsSecondaryInstance)
   {
    PlayerPrefs.SetString(ActiveSaveKey,json);
    PlayerPrefs.Save();
   }
   Version++;
   string summary=Data.history!=null&&Data.history.Count>0?Data.history[0]:"Synced profile from Unity";
   Saved?.Invoke(json,summary);
  }
  public static bool BuyGundam(string id,out string message)
  {
   if(!GundamGame.CombatDemo.PlayerSelectionData.Supports(id)){message=GundamGame.Loc.Get("text.82722e465afe");return false;}
   if(OwnsGundam(id)){message=GundamGame.Loc.Get("text.eff119b5db46");return false;}
   int price=GundamGame.Administration.AdminAuthorizationService.FreePurchase?0:Rules.GundamPrice(id);if(Credits<price){message=GundamGame.Loc.Get("text.02a58a41b592");return false;}
   Data.credits-=price;Data.gundams.Add(id);Data.purchases++;Log(GundamGame.Loc.Get("text.ffbac9fe7ae2")+id);Save();message=GundamGame.Loc.Get("text.8a7ed114d27a");return true;
  }
  public static bool BuySkin(string id,int skin,out string message)
  {
   if(!SkinAvailability.CanUse(skin)){message=GundamGame.Loc.Get("cosmetic.comingSoon");return false;}
   if(skin<0||skin>2||!OwnsGundam(id)){message=GundamGame.Loc.Get("text.6b25faa09a1f");return false;}
   if(OwnsSkin(id,skin)){message=GundamGame.Loc.Get("text.be4224b37cb9");return false;}
   int price=GundamGame.Administration.AdminAuthorizationService.FreePurchase?0:Rules.SkinPrice(skin);if(Crystals<price){message=GundamGame.Loc.Get("text.6ace342cb2e4");return false;}
   Data.crystals-=price;Data.skins.Add(id+":"+skin);Data.purchases++;Log(GundamGame.Loc.Get("text.67060b0d6c3d")+id);Save();message=GundamGame.Loc.Get("text.53a7719c1f4d");return true;
  }
  public static bool EquipSkin(string id,int skin)
  {
   if(!SkinAvailability.CanUse(skin))return false;
   if(!OwnsGundam(id)||!OwnsSkin(id,skin)||skin<0||skin>2)return false;
   if(id=="Unicorn")Data.unicornSkin=skin;else if(id=="StrikeRouge")Data.rougeSkin=skin;else if(id=="Extreme")Data.extremeSkin=skin;else return false;
   Save();return true;
  }
  public static bool ExpandInventory(out string message)
  {
   if(InventorySlots>=Rules.maximumInventorySlots){message=GundamGame.Loc.Get("text.f101d5439426");return false;}
   int price=GundamGame.Administration.AdminAuthorizationService.FreePurchase?0:NextSlotPrice;if(Credits<price){message=GundamGame.Loc.Get("text.5f7394995252");return false;}
   Data.credits-=price;Data.inventorySlots++;Save();message=GundamGame.Loc.Get("text.c13e81c00357")+InventorySlots+".";return true;
  }
  public static bool AwardVictory(int credits,int cores,string claim)
  {
   if(GundamGame.Administration.BattleDebugSession.SuppressRewards||string.IsNullOrEmpty(claim)||Data.rewardClaims.Contains(claim))return false;
   Data.credits+=Mathf.Clamp(credits,0,1000000);Data.fCores+=Mathf.Clamp(cores,0,10000);Data.rewardClaims.Add(claim);Data.victories++;AddCommanderXpInternal(100);Log(GundamGame.Loc.Get("text.d968bd97a088")+credits+" Credits, +"+cores+" F-Core");
   if(Data.rewardClaims.Count>100)Data.rewardClaims.RemoveAt(0);Save();return true;
  }
 }
}
