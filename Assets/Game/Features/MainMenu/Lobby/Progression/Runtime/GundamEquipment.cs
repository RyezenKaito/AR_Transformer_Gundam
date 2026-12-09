using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace GundamLobby
{
 public enum EquipmentSlot {Head,Core,LeftArm,RightArm,LeftLeg,RightLeg,Backpack}
 public static class GundamEquipment
 {
  public static readonly EquipmentSlot[] Slots=(EquipmentSlot[])Enum.GetValues(typeof(EquipmentSlot));
  public static string Name(EquipmentSlot s)=>s switch{EquipmentSlot.Head=>"ĐẦU",EquipmentSlot.Core=>"THÂN / LÕI",EquipmentSlot.LeftArm=>"TAY TRÁI",EquipmentSlot.RightArm=>"TAY PHẢI",EquipmentSlot.LeftLeg=>"CHÂN TRÁI",EquipmentSlot.RightLeg=>"CHÂN PHẢI",_=>"BA-LÔ"};
  public static string Short(EquipmentSlot s)=>s switch{EquipmentSlot.Head=>"ĐẦU",EquipmentSlot.Core=>"THÂN",EquipmentSlot.LeftArm=>"TAY TRÁI",EquipmentSlot.RightArm=>"TAY PHẢI",EquipmentSlot.LeftLeg=>"CHÂN TRÁI",EquipmentSlot.RightLeg=>"CHÂN PHẢI",_=>"BA-LÔ"};
  public static bool Fits(string id,EquipmentSlot s)=>id switch{
   "precision_module"=>s==EquipmentSlot.Head||s==EquipmentSlot.RightArm,
   "balanced_module"=>s==EquipmentSlot.Head||s==EquipmentSlot.Core||s==EquipmentSlot.Backpack,
   "defense_module"=>s==EquipmentSlot.Core||s==EquipmentSlot.LeftArm,
   "bulwark_module"=>s==EquipmentSlot.LeftArm||s==EquipmentSlot.LeftLeg||s==EquipmentSlot.RightLeg,
   "assault_module"=>s==EquipmentSlot.RightArm||s==EquipmentSlot.Backpack,
   "breaker_module"=>s==EquipmentSlot.RightArm,
   "thruster_module"=>s==EquipmentSlot.LeftLeg||s==EquipmentSlot.RightLeg||s==EquipmentSlot.Backpack,_=>false};
  public static EquipmentSlot Preferred(string id)=>id switch{"precision_module"=>EquipmentSlot.Head,"bulwark_module"=>EquipmentSlot.LeftArm,"thruster_module"=>EquipmentSlot.Backpack,"defense_module" or "balanced_module"=>EquipmentSlot.Core,_=>EquipmentSlot.RightArm};
  public static string Compatible(string id)=>string.Join(" / ",Slots.Where(s=>Fits(id,s)).Select(Short));
  public static float Bonus(string id,string stat)=>id switch{
   "assault_module" when stat=="attack"=>.15f,
   "precision_module" when stat=="attack"=>.20f,
   "bulwark_module" when stat=="hp"=>.15f,
   "bulwark_module" when stat=="armor"=>.20f,
   "breaker_module" when stat=="break"=>.30f,
   "defense_module" when stat=="defense"=>.20f,
   "balanced_module" when stat=="hp"||stat=="attack"||stat=="defense"=>.08f,_=>0};
  public static int Speed(string id)=>id=="thruster_module"?10:id=="precision_module"?-5:id=="balanced_module"?4:0;
 }
 public static partial class PlayerProgress
 {
  [Serializable] public sealed class PartEquipment {public EquipmentSlot slot;public string itemId;public PartEquipment(EquipmentSlot s,string id){slot=s;itemId=id;}}
  static List<PartEquipment> Parts(string unitId)
  {
   var u=Unit(unitId);u.parts??=new List<PartEquipment>();
   if(!string.IsNullOrEmpty(u.module)){
    if(!u.parts.Any(p=>p.slot==GundamEquipment.Preferred(u.module))&&GameItems.IsEquipment(GameItems.Find(u.module)))u.parts.Add(new PartEquipment(GundamEquipment.Preferred(u.module),u.module));
    u.module="";
   }
   return u.parts;
  }
  public static string PartModule(string unitId,EquipmentSlot slot)=>Parts(unitId).Find(p=>p.slot==slot)?.itemId??"";
  public static int EquippedPartCount(string unitId)=>Parts(unitId).Count(p=>!string.IsNullOrEmpty(p.itemId));
  public static int MountedCopies(string unitId,string itemId,EquipmentSlot except)=>Parts(unitId).Count(p=>p.slot!=except&&p.itemId==itemId);
  public static bool CanEquipPart(string unitId,EquipmentSlot slot,string id,out string message)
  {
   if(!GundamEquipment.Slots.Contains(slot)||!OwnsGundam(unitId)){message="Hãy sở hữu Gundam này trước.";return false;}
   if(string.IsNullOrEmpty(id)){message="Trả về cấu hình mặc định.";return true;}
   if(!GundamEquipment.Fits(id,slot)){message="Mô-đun này không lắp được vào "+GundamEquipment.Name(slot)+".";return false;}
   if(Count(id)<=MountedCopies(unitId,id,slot)){message="Không còn bản dự phòng. Hãy tháo ở vị trí khác hoặc mua thêm.";return false;}
   message="Sẵn sàng lắp ráp (miễn phí).";return true;
  }
  public static bool EquipPart(string unitId,EquipmentSlot slot,string id,out string message)
  {
   id??="";if(!CanEquipPart(unitId,slot,id,out message))return false;
   if(PartModule(unitId,slot)==id){message="Trang bị này đã được gắn sẵn.";return true;}
   var parts=Parts(unitId);parts.RemoveAll(p=>p.slot==slot);if(id!="")parts.Add(new PartEquipment(slot,id));
   Data.uses++;Log(unitId+" / "+GundamEquipment.Name(slot)+": "+(id==""?"MẶC ĐỊNH":GameItems.Find(id).name));Save();
   message=GundamEquipment.Name(slot)+(id==""?" đã gỡ về mặc định. Mô-đun đã trả lại kho đồ.":" đã gán thành công! Chỉ số chiến đấu đã được cập nhật.");return true;
  }
  static int LoadoutStat(string id,int value,string stat,EquipmentSlot? replace=null,string candidate="",int extraPoints=0)
  {
   float bonus=0;int speed=0;
   foreach(var slot in GundamEquipment.Slots){string item=replace.HasValue&&replace.Value==slot?candidate:PartModule(id,slot);bonus+=GundamEquipment.Bonus(item,stat);speed+=GundamEquipment.Speed(item);}
   int extraBonus=extraPoints>0?stat switch{"hp"=>extraPoints*HpPerPoint,"attack"=>extraPoints*AtkPerPoint,"defense"=>extraPoints*DefPerPoint,"speed"=>extraPoints*SpdPerPoint,_=>0}:0;
   if(stat=="speed")return Mathf.Max(1,value+StatBonusFromPoints(id,"speed")+extraBonus+speed);
   int baseWithPoints=value+StatBonusFromPoints(id,stat)+extraBonus;
   float levelScale=(stat=="armor"||stat=="break")?(1+Rank(id)*.04f):1f;
   float multiplier=levelScale*(1+bonus);
   if(SortieSession.BoosterUnitId==id){if(stat=="hp"&&SortieSession.BoosterId=="repair_gel")multiplier*=1.15f;if(stat=="attack"&&SortieSession.BoosterId=="overdrive_amp")multiplier*=1.12f;}
   return Mathf.RoundToInt(baseWithPoints*multiplier);
  }
  public static int PreviewPartStat(string id,int value,string stat,EquipmentSlot slot,string candidate)=>LoadoutStat(id,value,stat,slot,candidate);
  public static int PreviewStatWithPendingPoints(string id,int value,string stat,int extraPoints)=>LoadoutStat(id,value,stat,null,"",extraPoints);
 }
}
