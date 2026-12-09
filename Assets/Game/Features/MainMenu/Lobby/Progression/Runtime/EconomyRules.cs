using UnityEngine;
namespace GundamLobby
{
    [CreateAssetMenu(menuName="Gundam/Economy Rules")]
    public sealed class EconomyRules : ScriptableObject
    {
        public int startingCredits=1500,startingCrystals=100,startingFCores=2;
        public int initialInventorySlots=10,maximumInventorySlots=40;
        public int slotBasePrice=1000,slotPriceIncrement=250;
        public int strikeRougePrice=10000;
        public int unicornPrice=8000;
        public int midnightSkinPrice=300,crimsonSkinPrice=450;
        public int GundamPrice(string id)=>id=="Extreme"?0:id=="Unicorn"?unicornPrice:id=="StrikeRouge"?strikeRougePrice:int.MaxValue;
        public int SkinPrice(int index)=>index==0?0:index==1?midnightSkinPrice:crimsonSkinPrice;
    }
}
