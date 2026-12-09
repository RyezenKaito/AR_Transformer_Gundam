using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace GundamLobby
{
 public static partial class PlayerProgress
 {
  [Serializable] public sealed class ItemStack {public string id;public int count;public ItemStack(string id,int count){this.id=id;this.count=count;}}
  [Serializable] public sealed class UnitUpgrade {public string id,module,booster;public int rank,hpPoints,atkPoints,defPoints,spdPoints;public List<PartEquipment> parts;}
  public const int PointsPerLevel=3,HpPerPoint=25,AtkPerPoint=5,DefPerPoint=5,SpdPerPoint=1;
  static void InitializeItems(SaveData s)
  {
   s.items??=new List<ItemStack>();s.units??=new List<UnitUpgrade>();s.claims??=new List<string>();s.history??=new List<string>();
   if(s.schema<2){s.items.Add(new ItemStack("xp_chip",3));s.items.Add(new ItemStack("credit_cache",1));s.items.Add(new ItemStack("assault_module",1));s.schema=2;}
   if(s.schema<3)
   {
    long refund=s.items.Where(t=>t.id=="energy_cell").Sum(t=>(long)Mathf.Max(0,t.count)*250);
    s.items.RemoveAll(t=>t.id=="energy_cell");s.credits=(int)Math.Min(int.MaxValue,(long)s.credits+refund);s.schema=3;
    if(refund>0)s.history.Insert(0,"REACTOR CELL RETIRED  /  +"+refund+" CREDITS REFUNDED");
   }
  }
  static void Log(string text){Data.history.Insert(0,DateTime.Now.ToString("MM-dd HH:mm")+"  "+text);if(Data.history.Count>50)Data.history.RemoveAt(50);}
  public static string[] History=>Data.history.ToArray();
  public static string CommanderName=>string.IsNullOrWhiteSpace(Data.commanderName)?"AntAkA":Data.commanderName;
  public static void Rename(string name){name=(name??"").Trim();if(name.Length==0)return;Data.commanderName=name.Substring(0,Math.Min(20,name.Length));Save();}
  public static int Count(string id)=>id=="fcore"?FCores:Data.items.Where(s=>s.id==id).Sum(s=>s.count);
  public static int UsedSlots=>1+Data.items.Count(t=>t.count>0);
  public static bool CanReceive(params ItemStack[] stacks)=>CanReceiveAfterConsuming(null,stacks);
  static bool CanReceiveAfterConsuming(string consumed,ItemStack[] stacks)
  {
   var amounts=new Dictionary<string,long>();foreach(var stack in Data.items){if(stack.count>0)amounts[stack.id]=amounts.TryGetValue(stack.id,out var current)?current+stack.count:stack.count;}
   amounts["fcore"]=FCores;if(!string.IsNullOrEmpty(consumed)&&amounts.ContainsKey(consumed))amounts[consumed]--;
   foreach(var stack in stacks){if(stack.count<0||GameItems.Find(stack.id)==null)return false;long next=(amounts.TryGetValue(stack.id,out var current)?current:0)+stack.count;if(next>9999)return false;amounts[stack.id]=next;}
   return 1+amounts.Count(t=>t.Key!="fcore"&&t.Value>0)<=InventorySlots;
  }
  static void Add(string id,int amount)
  {
   if(id=="fcore"){Data.fCores+=amount;return;}
   var s=Data.items.Find(t=>t.id==id);if(s==null){s=new ItemStack(id,0);Data.items.Add(s);}s.count+=amount;
  }
  static UnitUpgrade Unit(string id){var u=Data.units.Find(t=>t.id==id);if(u==null){u=new UnitUpgrade{id=id,module=""};Data.units.Add(u);}return u;}
  public static int Rank(string id)=>Unit(id).rank;
  public static int UnitLevel(string id)=>1+Rank(id);
  public static int StatPoints(string id,string stat){var u=Unit(id);return stat switch{"hp"=>Mathf.Max(0,u.hpPoints),"attack"=>Mathf.Max(0,u.atkPoints),"defense"=>Mathf.Max(0,u.defPoints),"speed"=>Mathf.Max(0,u.spdPoints),_=>0};}
  public static int StatPointsSpent(string id){var u=Unit(id);return Mathf.Max(0,u.hpPoints)+Mathf.Max(0,u.atkPoints)+Mathf.Max(0,u.defPoints)+Mathf.Max(0,u.spdPoints);}
  public static int AvailableStatPoints(string id)=>Mathf.Max(0,Rank(id)*PointsPerLevel-StatPointsSpent(id));
  public static int StatBonusFromPoints(string id,string stat)=>stat switch{"hp"=>StatPoints(id,"hp")*HpPerPoint,"attack"=>StatPoints(id,"attack")*AtkPerPoint,"defense"=>StatPoints(id,"defense")*DefPerPoint,"speed"=>StatPoints(id,"speed")*SpdPerPoint,_=>0};
  public static string Module(string id)=>Parts(id).FirstOrDefault()?.itemId??"";
  public static int UpgradeCredits(string id)=>400+Rank(id)*150;
  public static int UpgradeCores(string id)=>2+Rank(id)/3;
  public static bool AllocateStatPoint(string id,string stat,out string message)
  {
   if(!OwnsGundam(id)){message=GundamGame.Loc.Get("text.66150262b389");return false;}
   if(AvailableStatPoints(id)<1){message=GundamGame.Loc.Get("text.158af3b10f0f");return false;}
   var u=Unit(id);string label;int gain;
   switch(stat)
   {
    case "hp":u.hpPoints++;label="HP";gain=HpPerPoint;break;
    case "attack":u.atkPoints++;label="ATK";gain=AtkPerPoint;break;
    case "defense":u.defPoints++;label="DEF";gain=DefPerPoint;break;
    case "speed":u.spdPoints++;label="SPD";gain=SpdPerPoint;break;
    default:message=GundamGame.Loc.Get("text.9cb00891f3e3");return false;
   }
   Log(id+GundamGame.Loc.Get("text.62e3145debf9")+label+" (+"+gain+" "+label+")");Save();
   message=GundamGame.Loc.Get("text.d325c9ffc3e7")+gain+" "+label+GundamGame.Loc.Get("text.37615be0c8e9")+AvailableStatPoints(id)+GundamGame.Loc.Get("text.49c68dbe1dd8");return true;
  }
  public static bool AllocateStatPoints(string id,int hp,int atk,int def,int spd,out string message)
  {
   if(!OwnsGundam(id)){message=GundamGame.Loc.Get("text.66150262b389");return false;}
   hp=Mathf.Max(0,hp);atk=Mathf.Max(0,atk);def=Mathf.Max(0,def);spd=Mathf.Max(0,spd);
   int total=hp+atk+def+spd;
   if(total<=0){message=GundamGame.Loc.Get("text.ad652ab4c7e2");return false;}
   if(total>AvailableStatPoints(id)){message=GundamGame.Loc.Get("text.b28c980622cf");return false;}
   var u=Unit(id);
   u.hpPoints+=hp;u.atkPoints+=atk;u.defPoints+=def;u.spdPoints+=spd;
   var parts=new List<string>();
   if(hp>0)parts.Add("+"+(hp*HpPerPoint)+" HP");
   if(atk>0)parts.Add("+"+(atk*AtkPerPoint)+" ATK");
   if(def>0)parts.Add("+"+(def*DefPerPoint)+" DEF");
   if(spd>0)parts.Add("+"+(spd*SpdPerPoint)+" SPD");
   Log(id+GundamGame.Loc.Get("text.8e04475a933e")+total+GundamGame.Loc.Get("text.d65a1667ea87")+string.Join(", ",parts)+")");Save();
   message=GundamGame.Loc.Get("text.04f4d2a8cf41")+string.Join(" · ",parts);return true;
  }
  public static bool ResetStatPoints(string id,out string message)
  {
   if(!OwnsGundam(id)){message=GundamGame.Loc.Get("text.66150262b389");return false;}
   int spent=StatPointsSpent(id);
   if(spent<=0){message=GundamGame.Loc.Get("text.84f24ff0af16");return false;}
   var u=Unit(id);u.hpPoints=u.atkPoints=u.defPoints=u.spdPoints=0;
   Log(GundamGame.Loc.Get("text.0adb396aa482")+spent+GundamGame.Loc.Get("text.2e7c31762f7a")+id);Save();
   message=GundamGame.Loc.Get("text.dad9397e2e9d")+spent+GundamGame.Loc.Get("text.820ec710c841");return true;
  }
  public static bool BuyItem(string id,int quantity,out string message)
  {
   var item=GameItems.Find(id);if(item==null||GameItems.IsRewardOnly(item)||quantity<1||quantity>99){message=GundamGame.Loc.Get("text.3a7e0126e95a");return false;}
   long cost=GundamGame.Administration.AdminAuthorizationService.FreePurchase?0:(long)item.price*quantity;if(Credits<cost){message=GundamGame.Loc.Get("text.02a58a41b592");return false;}
   if(!CanReceive(new ItemStack(id,quantity))){message=GundamGame.Loc.Get("text.29420b96b277");return false;}
   Data.credits-=(int)cost;Add(id,quantity);Data.purchases++;Log(GundamGame.Loc.Get("text.ffbac9fe7ae2")+quantity+" x "+item.name+" (-"+cost+")");Save();message=GundamGame.Loc.Get("text.148521347a73")+quantity+" x "+item.name+GundamGame.Loc.Get("text.631cb9918383");return true;
  }
  public static bool UpgradeUnit(string id,out string message)
  {
   if(!OwnsGundam(id)){message=GundamGame.Loc.Get("text.66150262b389");return false;}
   if(Rank(id)>=20){message=GundamGame.Loc.Get("text.0f1a002b9d62");return false;}
   int price=UpgradeCredits(id),cores=UpgradeCores(id);
   if(Credits<price||FCores<cores||Count("xp_chip")<1){message=GundamGame.Loc.Get("text.023225d13236")+price+" Credits, "+cores+GundamGame.Loc.Get("text.0de2542cdd27");return false;}
   Data.credits-=price;Data.fCores-=cores;Add("xp_chip",-1);Unit(id).rank++;Data.upgrades++;Log(GundamGame.Loc.Get("text.108f63e701a9")+id+GundamGame.Loc.Get("text.3c3e0f6e42e9")+UnitLevel(id)+" (+"+PointsPerLevel+GundamGame.Loc.Get("text.f6a8b967d599"));Save();message=GundamGame.Loc.Get("text.a248d1b4b54b")+UnitLevel(id)+"! +"+PointsPerLevel+GundamGame.Loc.Get("text.820ec710c841");return true;
  }
  public static bool UseItem(string id,string unitId,out string message)
  {
   var item=GameItems.Find(id);if(item==null||Count(id)<1){message=GundamGame.Loc.Get("text.f9d62c42e5c6");return false;}
   if(item.effect==ItemEffect.Upgrade)return UpgradeUnit(unitId,out message);
   if(GameItems.IsEquipment(item))return EquipPart(unitId,GundamEquipment.Preferred(id),id,out message);
   if(GameItems.IsPreparation(item))return TogglePreparation(unitId,id,out message);
   var contents=GameItems.Contents(id);
   if(item.effect==ItemEffect.Supply&&(contents.Length==0||!CanReceiveAfterConsuming(id,contents))){message=GundamGame.Loc.Get("text.286e286cc679");return false;}
   Add(id,-1);if(item.effect==ItemEffect.Credits)Data.credits+=item.amount;else foreach(var stack in contents)Add(stack.id,stack.count);
   Data.uses++;Log(GundamGame.Loc.Get("text.14489f3b6323")+item.name);Save();message=item.effect==ItemEffect.Credits?GundamGame.Loc.Get("text.7dcf4d5a8a4a")+item.amount.ToString("N0")+" Credits.":GundamGame.Loc.Get("text.e7337b264f2a")+string.Join(", ",contents.Select(t=>t.count+" "+GameItems.Find(t.id).name))+".";return true;
  }
  public static string PreparedItem(string unitId)=>Unit(unitId).booster??"";
  public static bool IsArmed(string itemId)=>Data.units.Any(u=>u.booster==itemId);
  public static bool TogglePreparation(string unitId,string id,out string message)
  {
   if(!OwnsGundam(unitId)||!GameItems.IsPreparation(GameItems.Find(id))){message=GundamGame.Loc.Get("text.4d5fff10863a");return false;}
   if(PreparedItem(unitId)==id){Unit(unitId).booster="";message=GundamGame.Loc.Get("text.ccc3ded8067f");}
   else{int reserved=Data.units.Count(u=>u.id!=unitId&&u.booster==id);if(Count(id)<=reserved){message=GundamGame.Loc.Get("text.3b76f3ab3c11");return false;}Unit(unitId).booster=id;message=GundamGame.Loc.Get("text.559f2208a460")+unitId+GundamGame.Loc.Get("text.95397ac1714b");}
   Log(message);Save();return true;
  }
  public static void PrepareSortie(string unitId)
  {
   ClearBattlePreparation();string id=PreparedItem(unitId);if(!GameItems.IsPreparation(GameItems.Find(id))||Count(id)<1)return;
   SortieSession.BoosterId=id;SortieSession.BoosterUnitId=unitId;Version++;
  }
  public static bool CommitSortie(string unitId)
  {
   string id=SortieSession.BoosterId;
   if(SortieSession.Practice||SortieSession.BoosterUnitId!=unitId||string.IsNullOrEmpty(id)||PreparedItem(unitId)!=id||Count(id)<1)return false;
   Add(id,-1);Unit(unitId).booster="";Data.uses++;Log(GundamGame.Loc.Get("text.34977c6aed62")+GameItems.Find(id).name);Save();return true;
  }
  public static void ClearBattlePreparation(){SortieSession.BoosterId=SortieSession.BoosterUnitId="";Version++;}
  public static bool EquipModule(string unitId,string id,out string message)
  {
   if(!string.IsNullOrEmpty(id))return EquipPart(unitId,GundamEquipment.Preferred(id),id,out message);
   if(!OwnsGundam(unitId)){message=GundamGame.Loc.Get("text.66150262b389");return false;}Parts(unitId).Clear();Log(GundamGame.Loc.Get("text.ec957582678b")+unitId);Save();message=GundamGame.Loc.Get("text.b6fb8ad28ed8");return true;
  }
  public static bool IsEquipped(string id)=>Data.units.Any(u=>u.module==id||u.parts!=null&&u.parts.Any(p=>p.itemId==id));
  public static bool CanSell(string id)=>GameItems.Find(id)!=null&&GameItems.Find(id).sell>0&&Count(id)>0&&!IsEquipped(id)&&!IsArmed(id);
  public static bool SellItems(string[] ids,bool discard,out string message)
  {
   var distinct=(ids??Array.Empty<string>()).Distinct().ToArray();
   if(distinct.Length==0||distinct.Any(id=>!CanSell(id))){message=GundamGame.Loc.Get("text.a6abebd53b31");return false;}
   int total=distinct.Sum(id=>GameItems.Find(id).sell*Count(id));
   foreach(var id in distinct)Add(id,-Count(id));if(!discard)Data.credits+=total;Log((discard?GundamGame.Loc.Get("text.987ff23aacea"):GundamGame.Loc.Get("text.08aca0068069"))+distinct.Length+GundamGame.Loc.Get("text.b05eed5e474c")+(!discard?" (+"+total+" Credits)":""));Save();message=discard?GundamGame.Loc.Get("text.48f0ca58321e"):GundamGame.Loc.Get("text.c2679bdfcc85")+total.ToString("N0")+" Credits.";return true;
  }
  public static bool Claimed(string id)=>Data.claims.Contains(id);
  public static int MissionProgress(int mission)=>mission==0?Data.victories:mission==1?Data.purchases:mission==2?Data.uses:Data.upgrades;
  public static bool Claim(string id,out string message)
  {
   if(Claimed(id)){message=GundamGame.Loc.Get("text.e5a507eeeb41");return false;}
   int credits;ItemStack[] items;
   if(id=="parts-delivery"){credits=0;items=new[]{new ItemStack("precision_module",1),new ItemStack("defense_module",1),new ItemStack("bulwark_module",1),new ItemStack("thruster_module",2),new ItemStack("balanced_module",1),new ItemStack("breaker_module",1)};}
   else if(id=="armory-delivery"){credits=0;items=new[]{new ItemStack("core_case",1),new ItemStack("data_archive",1),new ItemStack("repair_gel",2),new ItemStack("overdrive_amp",2)};}
   else if(id=="welcome"){credits=500;items=new[]{new ItemStack("supply_crate",1)};}
   else if(id.StartsWith("mission-")&&int.TryParse(id.Substring(8),out int m)&&m>=0&&m<4&&MissionProgress(m)>0){credits=600+m*150;items=new[]{new ItemStack(m==3?"supply_crate":"xp_chip",1)};}
   else{message=GundamGame.Loc.Get("text.3ee21c9eb376");return false;}
   if(!CanReceive(items)){message=GundamGame.Loc.Get("text.003f5bb0c7e5");return false;}
   Data.credits+=credits;foreach(var item in items)Add(item.id,item.count);Data.claims.Add(id);Log(GundamGame.Loc.Get("text.0f3e0d1babbf")+id+" (+"+credits+" Credits)");Save();message=GundamGame.Loc.Get("text.36fd740f0c55")+credits+GundamGame.Loc.Get("text.fbcecb9f5fea")+items.Length+GundamGame.Loc.Get("text.981eda0025e6");return true;
  }
  public static int Scaled(string id,int value,string stat)=>LoadoutStat(id,value,stat);

 }
 public static class SortieSession
 {
  public static int Mode,LocationIndex,OnlineSquadCount=1;
  public static bool Advanced,IsTutorialTrial;
  public static string BoosterId="",BoosterUnitId="",LocationName="",OnlineRoomCode="";
  public static bool IsCampaign=>Mode==0&&!IsTutorialTrial;
  public static bool IsPvP=>Mode==1&&!IsTutorialTrial;
  public static bool IsSkirmish=>Mode==1&&!IsTutorialTrial;
  public static bool IsChallenge=>Mode==2&&!IsTutorialTrial;
  public static bool IsTraining=>Mode==3&&!IsTutorialTrial;
  public static bool IsSandbox=>false;
  public static bool Practice=>Mode==3&&!IsTutorialTrial;
  public static string ModeTitle=>IsTutorialTrial?GundamGame.Loc.Get("text.d0e8af0a9dd9"):Mode switch{0=>GundamGame.Loc.Get("text.1b99de8cffe5"),1=>GundamGame.Loc.Get("text.1633694af6f7"),2=>GundamGame.Loc.Get("legacy.label135"),3=>GundamGame.Loc.Get("legacy.label134"),_=>GundamGame.Loc.Get("text.1b99de8cffe5")};
  public static float EnemyHpScale=>IsTutorialTrial?.55f:(Mode==2?1.25f:Mode==1?1.10f:1f)*(Advanced?1.15f:1f);
  public static float EnemyAtkScale=>IsTutorialTrial?.45f:(Mode==2?1.25f:Mode==3?.65f:Mode==1?1.10f:1f)*(Advanced?1.15f:1f);
  public static float EnemyArmorScale=>IsTutorialTrial?.60f:(Mode==2?1.20f:1f)*(Advanced?1.10f:1f);
  public static float EnemyScale=>EnemyAtkScale;
  public static int Reward(int baseReward)=>Practice?0:Mathf.RoundToInt(baseReward*(Mode==2?1.5f:1f)*(OnlineSquadCount>1?1.15f:1f));
 }
}