using System;
using UnityEngine;
namespace GundamLobby
{
 public enum ItemEffect {Upgrade=0,Credits=2,Supply=3,Attack=4,Armor=5,Speed=6,Break=7,Defense=8,Precision=9,Balanced=10,PrepHP=11,PrepAttack=12}
 [Serializable] public sealed class GameItem
 {
  public string id,name,category,rarity,description;public int price,sell,amount,tier;public ItemEffect effect;public Color color;
  public GameItem(string id,string name,string category,int tier,int price,int sell,int amount,ItemEffect effect,string description,Color color)
  {this.id=id;this.name=name;this.category=category;this.tier=tier;this.price=price;this.sell=sell;this.amount=amount;this.effect=effect;this.description=description;this.color=color;rarity=new[]{"HIẾM","SỬ THI","HUYỀN THOẠI"}[tier];}
  public string Action=>GameItems.IsEquipment(this)?"GÁN LÊN GUNDAM":GameItems.IsPreparation(this)?"CHUẨN BỊ XUẤT KÍCH":effect==ItemEffect.Upgrade?"NÂNG CẤP GUNDAM":effect==ItemEffect.Supply?"MỞ HÒM TIẾP TẾ":"MỞ TÚI CREDITS";
 }
 public static class GameItems
 {
  public static readonly GameItem[] All={
   new("fcore","LÕI F-CORE","MODS",1,500,0,0,ItemEffect.Upgrade,"Lõi hiệu chuẩn cao cấp. Kết hợp với Chip Dữ Liệu và Credits tại Căn cứ để nâng cấp Gundam và nhận Điểm Chỉ Số.",new(.40f,.84f,1)),
   new("xp_chip","CHIP DỮ LIỆU CHIẾN ĐẤU","DEVICES",0,300,90,1,ItemEffect.Upgrade,"Dữ liệu huấn luyện chiến thuật. Mỗi lần tăng cấp tiêu hao 1 Chip, Lõi F-Core và Credits để nhận +3 Điểm Chỉ Số.",new(.30f,.77f,1)),
   new("credit_cache","TÚI CREDITS","SUPPLIES",1,750,225,750,ItemEffect.Credits,"Mở gói thưởng này để nhận ngay 750 Credits dùng mua Gundam, mô-đun, tiếp tế và mở rộng kho đồ.",new(1,.77f,.28f)),
   new("supply_crate","HÒM BẢO TRÌ","SUPPLIES",1,1200,300,1,ItemEffect.Supply,"Chắc chắn nhận: 3 Chip Dữ Liệu, 1 Túi Credits và 2 Lõi F-Core. Toàn bộ vật phẩm được lưu vào Kho đồ.",new(.77f,.48f,1)),
   new("assault_module","MẠCH XUNG KÍCH (ASSAULT)","WEAPON",1,2400,600,15,ItemEffect.Attack,"Mô-đun tái sử dụng: +15% Tấn công trong mọi trận đấu. Gắn vào Tay Phải hoặc Ba-lô, tháo lắp miễn phí không bị mất.",new(1,.43f,.34f)),
   new("bulwark_module","GIÁP AEGIS (BULWARK)","MODS",1,2200,550,15,ItemEffect.Armor,"Mô-đun tái sử dụng: +15% HP và +20% Giáp. Gắn vào Tay Trái hoặc hai Chân; mỗi bộ phận có 1 ô gắn độc lập.",new(.42f,.68f,1)),
   new("thruster_module","ĐỘNG CƠ ĐẨY VECTOR","DEVICES",1,2000,500,10,ItemEffect.Speed,"Mô-đun tái sử dụng: +10 Tốc độ, giúp giành lượt đánh sớm hơn. Lắp vào Chân hoặc Ba-lô.",new(.36f,1,.88f)),
   new("core_case","HỘP LÕI F-CORE","SUPPLIES",1,2250,675,5,ItemEffect.Supply,"Hộp lõi niêm phong. Mở để nhận ngay 5 Lõi F-Core nâng cấp vĩnh viễn Gundam với giá tiết kiệm hơn mua lẻ.",new(.33f,.83f,1)),
   new("data_archive","KHO DỮ LIỆU CHIẾN THUẬT","SUPPLIES",1,2600,780,10,ItemEffect.Supply,"Giá lưu trữ dữ liệu quân sự. Mở để nhận 10 Chip Dữ Liệu dùng nâng cấp Gundam tại Căn cứ.",new(.38f,.67f,1)),
   new("credit_vault","KÉT NGÂN KHỐ","SUPPLIES",2,2500,750,2500,ItemEffect.Credits,"Kho dự trữ hiếm chỉ nhận từ phần thưởng. Mở nhận ngay 2,500 Credits. Có trong Hòm Tiền Tuyến.",new(1,.80f,.36f)),
   new("frontline_crate","HÒM TIẾP TẾ TIỀN TUYẾN","SUPPLIES",2,4800,1200,1,ItemEffect.Supply,"Chắc chắn nhận: 4 Lõi F-Core, 4 Chip Dữ Liệu và 1 Két Ngân Khố (mở riêng nhận 2,500 Credits).",new(1,.64f,.25f)),
   new("breaker_module","KHỚP PHÁ GIÁP (BREACH)","MODS",1,2600,650,30,ItemEffect.Break,"Mô-đun tái sử dụng: +30% Sát thương Phá Giáp, giúp bào thanh giáp địch cực nhanh. Lắp vào Tay Phải.",new(1,.60f,.23f)),
   new("defense_module","MA TRẬN PHÒNG THỦ","MODS",1,2500,625,20,ItemEffect.Defense,"Mô-đun tái sử dụng: +20% Phòng thủ, giảm sát thương nhận vào và tăng hiệu quả đỡ đòn Parry. Lắp vào Thân hoặc Tay Trái.",new(.30f,.67f,.96f)),
   new("precision_module","MẢNG NGẮM CHUẨN XÁC","WEAPON",2,3000,750,20,ItemEffect.Precision,"Mô-đun tái sử dụng: +20% Tấn công đổi lấy -5 Tốc độ. Hợp lối đánh dồn sát thương mạnh. Lắp vào Đầu hoặc Tay Phải.",new(1,.79f,.30f)),
   new("balanced_module","BỘ ĐIỀU KHIỂN SERAPH","DEVICES",2,3200,800,8,ItemEffect.Balanced,"Mô-đun tái sử dụng: +8% HP, Tấn công, Phòng thủ và +4 Tốc độ. Cân bằng toàn diện cho mọi chiến trường.",new(.50f,.92f,1)),
   new("repair_gel","GEL HỒI PHỤC NANO","SUPPLIES",0,550,165,15,ItemEffect.PrepHP,"Chuẩn bị +15% HP tối đa cho trận chiến tới. Chỉ tiêu hao khi vào trận thật; Tập luyện được dùng thử miễn phí.",new(.30f,.91f,.57f)),
   new("overdrive_amp","ỐNG TĂNG LỰC OVERDRIVE","SUPPLIES",0,650,195,12,ItemEffect.PrepAttack,"Chuẩn bị +12% Tấn công cho trận chiến tới. Chỉ tiêu hao khi xuất kích thật; có thể hủy trước khi vào trận.",new(1,.38f,.25f))
  };
  public static GameItem Find(string id)=>Array.Find(All,t=>t.id==id);
  public static bool IsEquipment(GameItem i)=>i!=null&&(i.effect==ItemEffect.Attack||i.effect==ItemEffect.Armor||i.effect==ItemEffect.Speed||i.effect==ItemEffect.Break||i.effect==ItemEffect.Defense||i.effect==ItemEffect.Precision||i.effect==ItemEffect.Balanced);
  public static bool IsPreparation(GameItem i)=>i!=null&&(i.effect==ItemEffect.PrepHP||i.effect==ItemEffect.PrepAttack);
  public static bool IsSupply(GameItem i)=>i!=null&&(i.effect==ItemEffect.Supply||i.effect==ItemEffect.Credits||IsPreparation(i));
  public static bool IsRewardOnly(GameItem i)=>i!=null&&i.effect==ItemEffect.Credits;
  public static PlayerProgress.ItemStack[] Contents(string id)=>id=="supply_crate"?new PlayerProgress.ItemStack[]{new PlayerProgress.ItemStack("xp_chip",3),new("credit_cache",1),new("fcore",2)}:id=="core_case"?new PlayerProgress.ItemStack[]{new PlayerProgress.ItemStack("fcore",5)}:id=="data_archive"?new PlayerProgress.ItemStack[]{new PlayerProgress.ItemStack("xp_chip",10)}:id=="frontline_crate"?new PlayerProgress.ItemStack[]{new PlayerProgress.ItemStack("fcore",4),new("xp_chip",4),new("credit_vault",1)}:Array.Empty<PlayerProgress.ItemStack>();
  public static string Summary(GameItem i)
  {
   if(i==null)return "";return i.effect switch{ItemEffect.Upgrade=>"NÂNG CẤP GUNDAM",ItemEffect.Credits=>"MỞ: +"+i.amount.ToString("N0")+" CREDITS",ItemEffect.Attack=>"+15% TẤN CÔNG",ItemEffect.Armor=>"+15% HP / +20% GIÁP",ItemEffect.Speed=>"+10 TỐC ĐỘ",ItemEffect.Break=>"+30% PHÁ GIÁP",ItemEffect.Defense=>"+20% PHÒNG THỦ",ItemEffect.Precision=>"+20% ATK / -5 TỐC ĐỘ",ItemEffect.Balanced=>"+8% CHỈ SỐ / +4 TỐC ĐỘ",ItemEffect.PrepHP=>"TRẬN TỚI: +15% HP",ItemEffect.PrepAttack=>"TRẬN TỚI: +12% TẤN CÔNG",_=>i.id=="core_case"?"MỞ: 5 LÕI F-CORE":i.id=="data_archive"?"MỞ: 10 CHIP DỮ LIỆU":i.id=="frontline_crate"?"LÕI / CHIP / KÉT BẠC":"CHIP / LÕI / CREDITS"};
  }
 }
}