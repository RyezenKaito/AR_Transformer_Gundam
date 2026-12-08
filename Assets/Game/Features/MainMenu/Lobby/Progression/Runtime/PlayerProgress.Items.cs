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
   if(!OwnsGundam(id)){message="Hãy sở hữu Gundam này trước.";return false;}
   if(AvailableStatPoints(id)<1){message="Không còn điểm chỉ số. Hãy nâng cấp để nhận thêm.";return false;}
   var u=Unit(id);string label;int gain;
   switch(stat)
   {
    case "hp":u.hpPoints++;label="HP";gain=HpPerPoint;break;
    case "attack":u.atkPoints++;label="ATK";gain=AtkPerPoint;break;
    case "defense":u.defPoints++;label="DEF";gain=DefPerPoint;break;
    case "speed":u.spdPoints++;label="SPD";gain=SpdPerPoint;break;
    default:message="Chỉ số không hợp lệ.";return false;
   }
   Log(id+" +1 điểm "+label+" (+"+gain+" "+label+")");Save();
   message="ĐÃ CỘNG +"+gain+" "+label+"  (CÒN "+AvailableStatPoints(id)+" ĐIỂM)";return true;
  }
  public static bool AllocateStatPoints(string id,int hp,int atk,int def,int spd,out string message)
  {
   if(!OwnsGundam(id)){message="Hãy sở hữu Gundam này trước.";return false;}
   hp=Mathf.Max(0,hp);atk=Mathf.Max(0,atk);def=Mathf.Max(0,def);spd=Mathf.Max(0,spd);
   int total=hp+atk+def+spd;
   if(total<=0){message="Hãy bấm dấu + để cộng điểm trước khi áp dụng.";return false;}
   if(total>AvailableStatPoints(id)){message="Không đủ điểm chỉ số khả dụng.";return false;}
   var u=Unit(id);
   u.hpPoints+=hp;u.atkPoints+=atk;u.defPoints+=def;u.spdPoints+=spd;
   var parts=new List<string>();
   if(hp>0)parts.Add("+"+(hp*HpPerPoint)+" HP");
   if(atk>0)parts.Add("+"+(atk*AtkPerPoint)+" ATK");
   if(def>0)parts.Add("+"+(def*DefPerPoint)+" DEF");
   if(spd>0)parts.Add("+"+(spd*SpdPerPoint)+" SPD");
   Log(id+" đã cộng "+total+" điểm chỉ số ("+string.Join(", ",parts)+")");Save();
   message="ĐÃ ÁP DỤNG: "+string.Join(" · ",parts);return true;
  }
  public static bool ResetStatPoints(string id,out string message)
  {
   if(!OwnsGundam(id)){message="Hãy sở hữu Gundam này trước.";return false;}
   int spent=StatPointsSpent(id);
   if(spent<=0){message="Chưa có điểm chỉ số nào để đặt lại.";return false;}
   var u=Unit(id);u.hpPoints=u.atkPoints=u.defPoints=u.spdPoints=0;
   Log("Đặt lại "+spent+" điểm chỉ số cho "+id);Save();
   message="ĐÃ ĐẶT LẠI "+spent+" ĐIỂM CHỈ SỐ";return true;
  }
  public static bool BuyItem(string id,int quantity,out string message)
  {
   var item=GameItems.Find(id);if(item==null||GameItems.IsRewardOnly(item)||quantity<1||quantity>99){message="Vật phẩm hoặc số lượng không hợp lệ.";return false;}
   long cost=(long)item.price*quantity;if(Credits<cost){message="Không đủ Credits.";return false;}
   if(!CanReceive(new ItemStack(id,quantity))){message="Kho đồ đã đầy. Hãy mở thêm ô hoặc dùng bớt vật phẩm.";return false;}
   Data.credits-=(int)cost;Add(id,quantity);Data.purchases++;Log("Đã mua "+quantity+" x "+item.name+" (-"+cost+")");Save();message="Đã thêm "+quantity+" x "+item.name+" vào Kho đồ.";return true;
  }
  public static bool UpgradeUnit(string id,out string message)
  {
   if(!OwnsGundam(id)){message="Hãy sở hữu Gundam này trước.";return false;}
   if(Rank(id)>=20){message="Đã đạt cấp tối đa.";return false;}
   int price=UpgradeCredits(id),cores=UpgradeCores(id);
   if(Credits<price||FCores<cores||Count("xp_chip")<1){message="Cần "+price+" Credits, "+cores+" Lõi F-Core và 1 Chip Dữ Liệu.";return false;}
   Data.credits-=price;Data.fCores-=cores;Add("xp_chip",-1);Unit(id).rank++;Data.upgrades++;Log("Nâng cấp "+id+" lên Cấp "+UnitLevel(id)+" (+"+PointsPerLevel+" Điểm chỉ số)");Save();message="LÊN CẤP "+UnitLevel(id)+"! +"+PointsPerLevel+" ĐIỂM CHỈ SỐ";return true;
  }
  public static bool UseItem(string id,string unitId,out string message)
  {
   var item=GameItems.Find(id);if(item==null||Count(id)<1){message="Vật phẩm không khả dụng.";return false;}
   if(item.effect==ItemEffect.Upgrade)return UpgradeUnit(unitId,out message);
   if(GameItems.IsEquipment(item))return EquipPart(unitId,GundamEquipment.Preferred(id),id,out message);
   if(GameItems.IsPreparation(item))return TogglePreparation(unitId,id,out message);
   var contents=GameItems.Contents(id);
   if(item.effect==ItemEffect.Supply&&(contents.Length==0||!CanReceiveAfterConsuming(id,contents))){message="Cần đủ ô trống trong kho để mở toàn bộ hòm tiếp tế.";return false;}
   Add(id,-1);if(item.effect==ItemEffect.Credits)Data.credits+=item.amount;else foreach(var stack in contents)Add(stack.id,stack.count);
   Data.uses++;Log("Đã dùng "+item.name);Save();message=item.effect==ItemEffect.Credits?"Đã nhận +"+item.amount.ToString("N0")+" Credits.":"Đã nhận: "+string.Join(", ",contents.Select(t=>t.count+" "+GameItems.Find(t.id).name))+".";return true;
  }
  public static string PreparedItem(string unitId)=>Unit(unitId).booster??"";
  public static bool IsArmed(string itemId)=>Data.units.Any(u=>u.booster==itemId);
  public static bool TogglePreparation(string unitId,string id,out string message)
  {
   if(!OwnsGundam(unitId)||!GameItems.IsPreparation(GameItems.Find(id))){message="Vật phẩm chuẩn bị không khả dụng.";return false;}
   if(PreparedItem(unitId)==id){Unit(unitId).booster="";message="Đã hủy chuẩn bị xuất kích (không mất vật phẩm).";}
   else{int reserved=Data.units.Count(u=>u.id!=unitId&&u.booster==id);if(Count(id)<=reserved){message="Không còn bản dự phòng chưa dùng cho Gundam này.";return false;}Unit(unitId).booster=id;message="Đã chuẩn bị cho "+unitId+". Chỉ tiêu hao 1 món khi vào trận thật.";}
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
   Add(id,-1);Unit(unitId).booster="";Data.uses++;Log("Đã dùng tiếp tế xuất kích: "+GameItems.Find(id).name);Save();return true;
  }
  public static void ClearBattlePreparation(){SortieSession.BoosterId=SortieSession.BoosterUnitId="";Version++;}
  public static bool EquipModule(string unitId,string id,out string message)
  {
   if(!string.IsNullOrEmpty(id))return EquipPart(unitId,GundamEquipment.Preferred(id),id,out message);
   if(!OwnsGundam(unitId)){message="Hãy sở hữu Gundam này trước.";return false;}Parts(unitId).Clear();Log("Đã gỡ toàn bộ trang bị: "+unitId);Save();message="Đã tháo toàn bộ mô-đun về Kho đồ.";return true;
  }
  public static bool IsEquipped(string id)=>Data.units.Any(u=>u.module==id||u.parts!=null&&u.parts.Any(p=>p.itemId==id));
  public static bool CanSell(string id)=>GameItems.Find(id)!=null&&GameItems.Find(id).sell>0&&Count(id)>0&&!IsEquipped(id)&&!IsArmed(id);
  public static bool SellItems(string[] ids,bool discard,out string message)
  {
   var distinct=(ids??Array.Empty<string>()).Distinct().ToArray();
   if(distinct.Length==0||distinct.Any(id=>!CanSell(id))){message="Hãy chọn vật phẩm có thể giao dịch. Mô-đun đang gắn, tiếp tế đã chuẩn bị và Lõi F-Core được bảo vệ.";return false;}
   int total=distinct.Sum(id=>GameItems.Find(id).sell*Count(id));
   foreach(var id in distinct)Add(id,-Count(id));if(!discard)Data.credits+=total;Log((discard?"Đã hủy ":"Đã bán ")+distinct.Length+" gói vật phẩm"+(!discard?" (+"+total+" Credits)":""));Save();message=discard?"Đã hủy các vật phẩm đã chọn.":"Đã bán nhận +"+total.ToString("N0")+" Credits.";return true;
  }
  public static bool Claimed(string id)=>Data.claims.Contains(id);
  public static int MissionProgress(int mission)=>mission==0?Data.victories:mission==1?Data.purchases:mission==2?Data.uses:Data.upgrades;
  public static bool Claim(string id,out string message)
  {
   if(Claimed(id)){message="Phần thưởng này đã được nhận.";return false;}
   int credits;ItemStack[] items;
   if(id=="parts-delivery"){credits=0;items=new[]{new ItemStack("precision_module",1),new ItemStack("defense_module",1),new ItemStack("bulwark_module",1),new ItemStack("thruster_module",2),new ItemStack("balanced_module",1),new ItemStack("breaker_module",1)};}
   else if(id=="armory-delivery"){credits=0;items=new[]{new ItemStack("core_case",1),new ItemStack("data_archive",1),new ItemStack("repair_gel",2),new ItemStack("overdrive_amp",2)};}
   else if(id=="welcome"){credits=500;items=new[]{new ItemStack("supply_crate",1)};}
   else if(id.StartsWith("mission-")&&int.TryParse(id.Substring(8),out int m)&&m>=0&&m<4&&MissionProgress(m)>0){credits=500+m*100;items=new[]{new ItemStack(m==3?"supply_crate":"xp_chip",1)};}
   else{message="Hãy hoàn thành nhiệm vụ này trước.";return false;}
   if(!CanReceive(items)){message="Kho đồ đầy. Hãy mở thêm ô trống trước khi nhận quà.";return false;}
   Data.credits+=credits;foreach(var item in items)Add(item.id,item.count);Data.claims.Add(id);Log("Đã nhận thưởng "+id+" (+"+credits+" Credits)");Save();message="Đã nhận: +"+credits+" Credits và "+items.Length+" gói vật phẩm.";return true;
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
  public static string ModeTitle=>IsTutorialTrial?"TẬP HUẤN TÂN THỦ":Mode switch{0=>"CHIẾN DỊCH",1=>"ĐẤU TRƯỜNG PVP",2=>"THỬ THÁCH",3=>"TẬP LUYỆN",_=>"CHIẾN DỊCH"};
  public static float EnemyHpScale=>IsTutorialTrial?.55f:(Mode==2?1.25f:Mode==1?1.10f:1f)*(Advanced?1.15f:1f);
  public static float EnemyAtkScale=>IsTutorialTrial?.45f:(Mode==2?1.25f:Mode==3?.65f:Mode==1?1.10f:1f)*(Advanced?1.15f:1f);
  public static float EnemyArmorScale=>IsTutorialTrial?.60f:(Mode==2?1.20f:1f)*(Advanced?1.10f:1f);
  public static float EnemyScale=>EnemyAtkScale;
  public static int Reward(int baseReward)=>Practice?0:Mathf.RoundToInt(baseReward*(Mode==2?1.5f:1f)*(OnlineSquadCount>1?1.15f:1f));
 }
}