namespace GundamLobby
{
    // One release gate shared by the shop, equipment and presentation layers.
    public static class SkinAvailability
    {
        public static bool CanUse(int index)=>index==0;
    }
}
