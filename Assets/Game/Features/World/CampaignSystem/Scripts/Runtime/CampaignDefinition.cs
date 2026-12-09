using System;
using System.Collections.Generic;
using UnityEngine;

namespace GundamCampaign
{
    public enum CampaignCombatMode { PresentationPreview, Progressive }
    [Serializable] public sealed class BattleViewDefinition
    {
        public string id, landmark, decorationSourcePath;
        public float yaw, pitch, distance;
        public bool rotateFormation;
        public float formationYaw;
        public int decorationCount;
        public Vector3 decorationOffset;
    }
    [Serializable] public sealed class CampaignRegion
    {
        public string id, title, subtitle, environmentId;
        public Color color;
        public Vector3 center;
        public bool orbit;
        public float difficulty = 1;
        public Texture2D artwork;
        public Vector2 worldUV;
        public Vector2[] routeUV;
    }
    [Serializable] public sealed class CampaignMission
    {
        public string id, title, prerequisite;
        public int region, level;
        public Vector3 anchor;
        public Vector2 mapUV;
        public CampaignCombatMode combatMode=CampaignCombatMode.PresentationPreview;
        public BattleViewDefinition battleView;
        public bool Preview=>combatMode==CampaignCombatMode.PresentationPreview;
        public int EnemyCount => Preview?1:level < 3 ? 1 : level == 3 ? 2 : 3;
        public float Health(int actor) => Preview?1:level == 5 ? (actor == 0 ? 1.4f : .55f) : new[]{.85f,1.10f,.75f,.75f}[Mathf.Clamp(level-1,0,3)];
        public float Damage(int actor) => Preview?1:level == 5 ? (actor == 0 ? 1f : .6f) : new[]{.75f,.90f,.70f,.75f}[Mathf.Clamp(level-1,0,3)];
    }
    [CreateAssetMenu(menuName="Campaign/Campaign Definition")]
    public sealed class CampaignDefinition : ScriptableObject
    {
        public const string MapPath="Assets/Game/Features/World/CampaignSystem/Scenes/CampaignWorldMap.unity";
        public CampaignRegion[] regions;
        public CampaignMission[] missions;
        public Material earthMaterial, skyMaterial;
        public GameObject shipPrefab, asteroidPrefab;
        public Shader blurShader;
        public Texture2D worldArtwork;
        public CampaignMission Find(string id) => Array.Find(missions,m=>m.id==id);
        public CampaignMission Next(string id)
        {
            int i=Array.FindIndex(missions,m=>m.id==id);
            return i>=0 && i+1<missions.Length ? missions[i+1] : null;
        }
        public List<string> Validate()
        {
            var errors=new List<string>();var ids=new HashSet<string>();
            if(regions==null || regions.Length!=6)errors.Add("Expected six regions");
            if(missions==null || missions.Length!=30){errors.Add("Expected thirty missions");return errors;}
            foreach(var m in missions)
            {
                if(string.IsNullOrEmpty(m.id)||!ids.Add(m.id))errors.Add("Duplicate/missing ID: "+m.id);
                if(m.region<0||m.region>=regions.Length)errors.Add("Invalid region: "+m.id);
                if(m.Preview && (m.battleView==null || string.IsNullOrEmpty(m.battleView.id) || m.battleView.distance<=0))errors.Add("Missing camera view: "+m.id);
                var seen=new HashSet<string>();var cursor=m;
                while(cursor!=null && !string.IsNullOrEmpty(cursor.prerequisite))
                {
                    if(!seen.Add(cursor.id)){errors.Add("Cycle: "+m.id);break;}
                    cursor=Find(cursor.prerequisite);if(cursor==null)errors.Add("Missing prerequisite: "+m.id);
                }
            }
            return errors;
        }
    }
}
