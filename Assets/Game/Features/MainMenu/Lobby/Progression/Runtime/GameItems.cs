using System;
using UnityEngine;
namespace GundamLobby
{
 public enum ItemEffect {Upgrade=0,Credits=2,Supply=3,Attack=4,Armor=5,Speed=6,Break=7,Defense=8,Precision=9,Balanced=10,PrepHP=11,PrepAttack=12}
 [Serializable] public sealed class GameItem
 {
  public string id,category;string nameKey,descriptionKey,rarityKey,nameValue,descriptionValue,rarityValue;
  public string name {get=>nameKey==null?nameValue:GundamGame.Loc.Get(nameKey);set{nameValue=value;nameKey=GundamGame.LocalizationManager.TryLiteralKey(value,out var key)?key:null;}}
  public string description {get=>descriptionKey==null?descriptionValue:GundamGame.Loc.Get(descriptionKey);set{descriptionValue=value;descriptionKey=GundamGame.LocalizationManager.TryLiteralKey(value,out var key)?key:null;}}
  public string rarity {get=>rarityKey==null?rarityValue:GundamGame.Loc.Get(rarityKey);set{rarityValue=value;rarityKey=GundamGame.LocalizationManager.TryLiteralKey(value,out var key)?key:null;}}
  public int price,sell,amount,tier;public ItemEffect effect;public Color color;
  public GameItem(string id,string name,string category,int tier,int price,int sell,int amount,ItemEffect effect,string description,Color color)
  {this.id=id;this.name=name;this.category=category;this.tier=tier;this.price=price;this.sell=sell;this.amount=amount;this.effect=effect;this.description=description;this.color=color;rarity=new[]{GundamGame.Loc.Get("legacy.label178"),GundamGame.Loc.Get("legacy.label179"),GundamGame.Loc.Get("legacy.label180")}[tier];}
  public string Action=>GameItems.IsEquipment(this)?GundamGame.Loc.Get("text.cc3f50fbacac"):GameItems.IsPreparation(this)?GundamGame.Loc.Get("text.4ff500320bbf"):effect==ItemEffect.Upgrade?GundamGame.Loc.Get("text.f1b031c3abfa"):effect==ItemEffect.Supply?GundamGame.Loc.Get("text.00235d66359e"):GundamGame.Loc.Get("text.120a8f4ec001");
 }
 public static class GameItems
 {
  public static readonly GameItem[] All={
   new("fcore",GundamGame.Loc.Get("text.effaffec22e6"),"MODS",1,500,0,0,ItemEffect.Upgrade,GundamGame.Loc.Get("text.07eebd759d0e"),new(.40f,.84f,1)),
   new("xp_chip",GundamGame.Loc.Get("text.6737949f996e"),"DEVICES",0,300,90,1,ItemEffect.Upgrade,GundamGame.Loc.Get("text.2aab2fd1c747"),new(.30f,.77f,1)),
   new("credit_cache",GundamGame.Loc.Get("text.d6bf4f5b64a1"),"SUPPLIES",1,750,225,750,ItemEffect.Credits,GundamGame.Loc.Get("text.76fa252575f6"),new(1,.77f,.28f)),
   new("supply_crate",GundamGame.Loc.Get("text.dfe83b489312"),"SUPPLIES",1,1200,300,1,ItemEffect.Supply,GundamGame.Loc.Get("text.a203720ed21e"),new(.77f,.48f,1)),
   new("assault_module",GundamGame.Loc.Get("text.72c77698052b"),"WEAPON",1,2400,600,15,ItemEffect.Attack,GundamGame.Loc.Get("text.c9a8d1a5d46d"),new(1,.43f,.34f)),
   new("bulwark_module",GundamGame.Loc.Get("text.ab60b7501df2"),"MODS",1,2200,550,15,ItemEffect.Armor,GundamGame.Loc.Get("text.05ccef38cf9a"),new(.42f,.68f,1)),
   new("thruster_module",GundamGame.Loc.Get("text.7de528809d22"),"DEVICES",1,2000,500,10,ItemEffect.Speed,GundamGame.Loc.Get("text.02986916caa0"),new(.36f,1,.88f)),
   new("core_case",GundamGame.Loc.Get("text.9af4cfcd105b"),"SUPPLIES",1,2250,675,5,ItemEffect.Supply,GundamGame.Loc.Get("text.b02b0e51b786"),new(.33f,.83f,1)),
   new("data_archive",GundamGame.Loc.Get("text.8fb73c18efd6"),"SUPPLIES",1,2600,780,10,ItemEffect.Supply,GundamGame.Loc.Get("text.b83bd7bba632"),new(.38f,.67f,1)),
   new("credit_vault",GundamGame.Loc.Get("text.4dab40a2b6af"),"SUPPLIES",2,2500,750,2500,ItemEffect.Credits,GundamGame.Loc.Get("text.e4b778bf7df4"),new(1,.80f,.36f)),
   new("frontline_crate",GundamGame.Loc.Get("text.445523b6a08e"),"SUPPLIES",2,4800,1200,1,ItemEffect.Supply,GundamGame.Loc.Get("text.7b233ce9a3c7"),new(1,.64f,.25f)),
   new("breaker_module",GundamGame.Loc.Get("text.cc8affe07bb5"),"MODS",1,2600,650,30,ItemEffect.Break,GundamGame.Loc.Get("text.da589557df3a"),new(1,.60f,.23f)),
   new("defense_module",GundamGame.Loc.Get("text.b898fb8fb65f"),"MODS",1,2500,625,20,ItemEffect.Defense,GundamGame.Loc.Get("text.b014ce70f2df"),new(.30f,.67f,.96f)),
   new("precision_module",GundamGame.Loc.Get("text.923307e878a6"),"WEAPON",2,3000,750,20,ItemEffect.Precision,GundamGame.Loc.Get("text.cef6a7444b06"),new(1,.79f,.30f)),
   new("balanced_module",GundamGame.Loc.Get("text.21ebb2cf248b"),"DEVICES",2,3200,800,8,ItemEffect.Balanced,GundamGame.Loc.Get("text.78a8b010f451"),new(.50f,.92f,1)),
   new("repair_gel",GundamGame.Loc.Get("text.3f26413babb6"),"SUPPLIES",0,550,165,15,ItemEffect.PrepHP,GundamGame.Loc.Get("text.a7ece0a7d5c9"),new(.30f,.91f,.57f)),
   new("overdrive_amp",GundamGame.Loc.Get("text.b63722c8e440"),"SUPPLIES",0,650,195,12,ItemEffect.PrepAttack,GundamGame.Loc.Get("text.2e8d7fecc469"),new(1,.38f,.25f))
  };
  public static GameItem Find(string id)=>Array.Find(All,t=>t.id==id);
  public static bool IsEquipment(GameItem i)=>i!=null&&(i.effect==ItemEffect.Attack||i.effect==ItemEffect.Armor||i.effect==ItemEffect.Speed||i.effect==ItemEffect.Break||i.effect==ItemEffect.Defense||i.effect==ItemEffect.Precision||i.effect==ItemEffect.Balanced);
  public static bool IsPreparation(GameItem i)=>i!=null&&(i.effect==ItemEffect.PrepHP||i.effect==ItemEffect.PrepAttack);
  public static bool IsSupply(GameItem i)=>i!=null&&(i.effect==ItemEffect.Supply||i.effect==ItemEffect.Credits||IsPreparation(i));
  public static bool IsRewardOnly(GameItem i)=>i!=null&&i.effect==ItemEffect.Credits;
  public static PlayerProgress.ItemStack[] Contents(string id)=>id=="supply_crate"?new PlayerProgress.ItemStack[]{new PlayerProgress.ItemStack("xp_chip",3),new("credit_cache",1),new("fcore",2)}:id=="core_case"?new PlayerProgress.ItemStack[]{new PlayerProgress.ItemStack("fcore",5)}:id=="data_archive"?new PlayerProgress.ItemStack[]{new PlayerProgress.ItemStack("xp_chip",10)}:id=="frontline_crate"?new PlayerProgress.ItemStack[]{new PlayerProgress.ItemStack("fcore",4),new("xp_chip",4),new("credit_vault",1)}:Array.Empty<PlayerProgress.ItemStack>();
  public static string Summary(GameItem i)
  {
   if(i==null)return "";return i.effect switch{ItemEffect.Upgrade=>GundamGame.Loc.Get("text.f1b031c3abfa"),ItemEffect.Credits=>GundamGame.Loc.Get("text.bc8176b04f36")+i.amount.ToString("N0")+" CREDITS",ItemEffect.Attack=>GundamGame.Loc.Get("text.e421e2a5de05"),ItemEffect.Armor=>GundamGame.Loc.Get("text.810f31fd6c68"),ItemEffect.Speed=>GundamGame.Loc.Get("text.ce2e9695b4c9"),ItemEffect.Break=>GundamGame.Loc.Get("text.443bd85d6d5c"),ItemEffect.Defense=>GundamGame.Loc.Get("text.d6da139c0a05"),ItemEffect.Precision=>GundamGame.Loc.Get("text.042d47a0bcd6"),ItemEffect.Balanced=>GundamGame.Loc.Get("text.4f6865240e46"),ItemEffect.PrepHP=>GundamGame.Loc.Get("text.d2c7973adee4"),ItemEffect.PrepAttack=>GundamGame.Loc.Get("text.e13c170b188d"),_=>i.id=="core_case"?GundamGame.Loc.Get("text.a41d993a768f"):i.id=="data_archive"?GundamGame.Loc.Get("text.00c3cc2db868"):i.id=="frontline_crate"?GundamGame.Loc.Get("text.5774b97a9d10"):GundamGame.Loc.Get("text.f322700344e6")};
  }
 }
}
