using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using TurnBasedBattle;

namespace GundamCampaign
{
    public sealed class CampaignBattlePresentation : MonoBehaviour
    {
        TurnBattleManager battle;
        CampaignMission mission;
        BattleOrbitCamera orbit;
        Transform originalArenaRoot,formationFrame;
        Vector3 originalHome;
        GameObject props;
        public bool Ready {get;private set;}
        public int ApplyCount {get;private set;}
        public int DecorationCount=>props?props.transform.childCount:0;
        public string ViewId=>mission?.battleView?.id;
        public void Bind(TurnBattleManager owner,CampaignMission stage)
        {
            battle=owner;mission=stage;orbit=battle.battleCamera?battle.battleCamera.GetComponent<BattleOrbitCamera>():null;
            if(orbit){originalHome=new Vector3(orbit.homeYaw,orbit.homePitch,orbit.homeDistance);originalArenaRoot=orbit.arenaRoot;}
            // Reparent before the first BattleActor.Initialize so cached action anchors
            // belong to this frame. Environment geometry stays on its original root.
            if(orbit && !orbit.ExternallyDriven && stage.battleView!=null && stage.battleView.rotateFormation)CreateFormationFrame(stage.battleView);
            battle.BattleRestarted+=Apply;
        }
        void CreateFormationFrame(BattleViewDefinition view)
        {
            formationFrame=new GameObject("Campaign combat orientation · "+view.id).transform;
            SceneManager.MoveGameObjectToScene(formationFrame.gameObject,battle.gameObject.scene);
            formationFrame.SetParent(originalArenaRoot,false);
            formationFrame.position=(battle.player.transform.position+battle.enemies[0].transform.position)*.5f;
            // All actors retain a common local space for approach, dodge and return motion.
            battle.player.transform.SetParent(formationFrame,true);
            foreach(var enemy in battle.enemies)enemy.transform.SetParent(formationFrame,true);
            if(battle.enemyFormation)battle.enemyFormation.SetParent(formationFrame,true);
            formationFrame.localRotation=Quaternion.Euler(0,view.formationYaw,0);
            orbit.arenaRoot=formationFrame;
        }
        public void Apply()
        {
            Ready=false;
            var view=mission?.battleView;
            if(view==null || !orbit){Debug.LogError("Missing battle camera preset for "+mission?.id);return;}
            if(!props && view.decorationCount>0)CreateDecorations(view);
            // A tracked/external camera always retains ownership of its pose and lens.
            if(!orbit.ExternallyDriven)
            {
                orbit.homeYaw=view.yaw;orbit.homePitch=Mathf.Clamp(view.pitch,orbit.minPitch,orbit.maxPitch);orbit.homeDistance=Mathf.Clamp(view.distance,orbit.minDistance,orbit.maxDistance);orbit.ResetView(true);
            }
            ApplyCount++;Ready=true;
        }
        void CreateDecorations(BattleViewDefinition view)
        {
            if(string.IsNullOrEmpty(view.decorationSourcePath))return;
            var source=FindPath(battle.gameObject.scene,view.decorationSourcePath);
            if(!source)return;
            var filter=source.GetComponent<MeshFilter>();var renderer=source.GetComponent<MeshRenderer>();
            if(!filter||!filter.sharedMesh||!renderer)return;
            props=new GameObject("Campaign variant props · "+view.id);SceneManager.MoveGameObjectToScene(props,battle.gameObject.scene);
            for(int i=0;i<Mathf.Clamp(view.decorationCount,0,3);i++)
            {
                Vector3 p=source.position+view.decorationOffset+new Vector3(i*1.7f,0,i*1.2f);
                bool safe=Vector3.Distance(p,battle.player.transform.position)>6;
                foreach(var enemy in battle.enemies)if(Vector3.Distance(p,enemy.transform.position)<6)safe=false;
                if(!safe)continue;
                var go=new GameObject("Scenery · "+source.name+" · "+i,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(props.transform,false);
                go.transform.SetPositionAndRotation(p,source.rotation*Quaternion.Euler(0,i*17,0));go.transform.localScale=source.lossyScale;
                go.GetComponent<MeshFilter>().sharedMesh=filter.sharedMesh;var copy=go.GetComponent<MeshRenderer>();copy.sharedMaterials=renderer.sharedMaterials;copy.shadowCastingMode=renderer.shadowCastingMode;copy.receiveShadows=renderer.receiveShadows;
                // Visual-only copies: no colliders, scripts, lights, particles or gameplay components.
            }
        }
        static Transform FindPath(Scene scene,string path)
        {
            int slash=path.IndexOf('/');string rootName=slash<0?path:path.Substring(0,slash);
            foreach(var root in scene.GetRootGameObjects())if(root.name==rootName)return slash<0?root.transform:root.transform.Find(path.Substring(slash+1));return null;
        }
        void OnDestroy()
        {
            if(battle)battle.BattleRestarted-=Apply;
            if(props)Destroy(props);
            if(orbit){orbit.homeYaw=originalHome.x;orbit.homePitch=originalHome.y;orbit.homeDistance=originalHome.z;orbit.arenaRoot=originalArenaRoot;}
        }
    }
}
