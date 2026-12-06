using System;using System.Linq;using UnityEngine;using UnityEditor;using GundamGame.Challenge;
public static partial class PlanetChallengeAuthoring
{
 public static void FinalizeWeaponSockets()
 {
  for(int p=2;p<5;p++)
  {
   string path=Root+"/Prefabs/"+BossIds[p]+" Challenge Boss.prefab";var root=PrefabUtility.LoadPrefabContents(path);var target=new GameObject("Socket calibration target");
   try
   {
    var boss=root.GetComponent<ChallengeBossController>();if(p==3)
    {
     target.transform.position=Vector3.forward*5;boss.PreparePoseBake(target.AddComponent<GundamGame.CombatDemo.DemoFighter>());boss.BeginSkill(0,false);boss.Pose(boss.FirstHitTime);
     var skin=boss.model.GetComponentInChildren<SkinnedMeshRenderer>();var mesh=new Mesh();skin.BakeMesh(mesh);var vertices=mesh.vertices;var weights=skin.sharedMesh.boneWeights;int bone=Array.IndexOf(skin.bones,boss.weaponBone);
     var points=vertices.Where((v,i)=>weights[i].boneIndex0==bone&&weights[i].weight0>.5f||weights[i].boneIndex1==bone&&weights[i].weight1>.5f).Select(v=>skin.transform.TransformPoint(v)).ToArray();if(points.Length==0)throw new InvalidOperationException("No rifle vertices assigned to weapon bone");float far=points.Max(v=>(v-boss.rightHand.position).sqrMagnitude);var tips=points.Where(v=>(v-boss.rightHand.position).sqrMagnitude>=far*.98f).ToArray();Vector3 end=Vector3.zero;foreach(var t in tips)end+=t;end/=tips.Length;
     var existing=boss.weaponBone.Find("Lupus muzzle");var muzzle=existing?existing:new GameObject("Lupus muzzle").transform;muzzle.SetParent(boss.weaponBone,false);muzzle.position=end;boss.rifleMuzzle=muzzle;boss.FinishAction(false);UnityEngine.Object.DestroyImmediate(mesh);
    }
    boss.fighter.muzzle=boss.rifleMuzzle;PrefabUtility.SaveAsPrefabAsset(root,path);
   }finally{UnityEngine.Object.DestroyImmediate(target);PrefabUtility.UnloadPrefabContents(root);}
  }
  AssetDatabase.SaveAssets();
 }
}
