using System;
using System.Linq;
using GundamGame;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace GundamLobby.Editor
{
    public static class BetaContentAuthoring
    {
        [MenuItem("Gundam/Beta/Configure Beta Catalog and Fonts")]
        public static void Apply()
        {
            var fonts=AssetDatabase.LoadAssetAtPath<LocalizationFonts>("Assets/Game/Resources/LocalizationFonts.asset");
            if(!fonts){fonts=ScriptableObject.CreateInstance<LocalizationFonts>();AssetDatabase.CreateAsset(fonts,"Assets/Game/Resources/LocalizationFonts.asset");}
            fonts.english=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Features/MainMenu/Lobby/Fonts/Lobby HUD SDF.asset");
            fonts.vietnamese=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Features/MainMenu/Lobby/Fonts/Lobby Vietnamese SDF.asset");EditorUtility.SetDirty(fonts);
            var catalog=AssetDatabase.LoadAssetAtPath<ShopCatalog>("Assets/Game/Features/MainMenu/Lobby/Shop/Data/ShopCatalog.asset");
            var roster=AssetDatabase.LoadAssetAtPath<StrikerCatalog>("Assets/Game/Features/MainMenu/Lobby/EnglishMigration/PlayableRoster.asset");
            var extreme=roster.units.First(u=>u.id=="Extreme");
            if(!catalog.items.Any(item=>item.code=="gundam:Extreme"))catalog.items=catalog.items.Append(new ShopItemDefinition
            {code="gundam:Extreme",title="EXTREME / ONEX",description="Starter Gundam with EXA energy skills. Included with every new account.",category=0,price=0,unitPrice=0,quantity=1,auction=false,icon=extreme.CardPortrait}).ToArray();
            foreach(var item in catalog.items.Where(item=>item.code.StartsWith("gundam:")))item.price=item.unitPrice=PlayerProgress.Rules.GundamPrice(item.code.Substring(7));
            EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
        }
    }
}
