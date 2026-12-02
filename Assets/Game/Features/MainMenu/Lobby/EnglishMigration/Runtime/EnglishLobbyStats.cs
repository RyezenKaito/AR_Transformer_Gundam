using TMPro;
using UnityEngine;
using GundamGame.CombatDemo;

namespace GundamLobby
{
    [DefaultExecutionOrder(300)]
    public sealed class EnglishLobbyStats : MonoBehaviour
    {
        public HomeLobbyDashboard dashboard;
        public TMP_Text unitName, role, grade;
        public TMP_Text[] values, radarLabels;
        public LobbyShape radar;
        StrikerDefinition shown;int version=-1;
        void OnEnable(){Refresh();}
        void LateUpdate(){if(shown!=dashboard.ActiveUnit||version!=PlayerProgress.Version)Refresh();}
        public static string[] StatNames={"MAX HP","ATTACK","DEFENSE","SPEED","BREAK DMG","ARMOR"};
        public static int[] BaseNumbers(StrikerDefinition u)
        {
            var profile=PlayerSelectionData.Supports(u.id)?PlayerSelectionData.Load(u.id):null;
            return profile?new[]{profile.maxHealth,profile.attack,profile.defense,profile.speed,profile.breakDamage,profile.maxArmor}:new[]{u.hp,u.attack,u.defense,u.speed,u.breakDamage,u.armor};
        }
        public static int[] Numbers(StrikerDefinition u)
        {
            var raw=BaseNumbers(u);string[] keys={"hp","attack","defense","speed","break","armor"};
            for(int i=0;i<raw.Length;i++)raw[i]=PlayerProgress.Scaled(u.id,raw[i],keys[i]);
            return raw;
        }
        public static float[] Scores(StrikerDefinition u){var n=Numbers(u);return new[]{Mathf.InverseLerp(300,1000,n[0]),Mathf.InverseLerp(50,200,n[1]),Mathf.InverseLerp(50,180,n[2]),Mathf.InverseLerp(120,180,n[3]),Mathf.InverseLerp(20,130,n[4]),Mathf.InverseLerp(60,500,n[5])};}
        public static string Grade(float score)=>score>=.90f?"S":score>=.75f?"A":score>=.60f?"B":score>=.40f?"C":"D";
        public void Refresh()
        {
            if(!dashboard)return;
            version=PlayerProgress.Version;shown=dashboard.ActiveUnit;if(shown==null)return;
            unitName.text=shown.displayName;role.text=shown.role+" / LV. "+PlayerProgress.UnitLevel(shown.id);
            grade.text=shown.gradeBadge;
            var numbers=Numbers(shown);var scores=Scores(shown);
            for(int i=0;i<6;i++)
            {
                values[i].text=numbers[i].ToString("N0");
                radarLabels[i].text=StatNames[i]+" <color=#82DDF8><b>"+Grade(scores[i])+"</b></color>";
            }
            radar.radarValues=scores;radar.SetVerticesDirty();
        }
        public static string[] Specification(StrikerDefinition u)
        {
            var v=new System.Collections.Generic.List<string>();
            foreach(var n in Numbers(u))v.Add(n.ToString("N0"));
            var profile=PlayerSelectionData.Supports(u.id)?PlayerSelectionData.Load(u.id):null;
            for(int i=0;i<4;i++)v.Add(profile&&i<profile.skills.Length?profile.skills[i].displayName+"  /  "+profile.skills[i].burstCost+" BURST":u.skillNames[i]+"  /  "+u.burstCosts[i]+" BURST");
            v.Add("5  /  START 2");v.Add("0 / 1 / 2 BURST");v.Add("+1 BURST / TURN");v.Add("5 BURST / FULL BURST");
            return v.ToArray();
        }
    }
}
