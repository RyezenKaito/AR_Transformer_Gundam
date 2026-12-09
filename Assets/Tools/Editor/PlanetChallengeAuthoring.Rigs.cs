using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEngine.Rendering;using UnityEditor;using GundamGame.Challenge;using GundamGame.CombatDemo;
public static partial class PlanetChallengeAuthoring
{
 sealed class Part {public readonly List<Vector3> v=new();public readonly List<Vector3> n=new();public readonly List<Vector2> uv=new();public readonly List<int> triangles=new();}
 static void RigidRig(GameObject root,ChallengeBossController boss,int planet)
 {
  string path=planet==2?"Assets/Models/Kamiki Burning Gundam/Kamiki Burning Gundam.prefab":"Assets/Models/rx-0-full-armor-unicorn-gundam/source/RX-0 Full Armor Unicorn Gundam/untitled.fbx";
  var source=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
  try
  {
   foreach(var camera in source.GetComponentsInChildren<Camera>())UnityEngine.Object.DestroyImmediate(camera.gameObject);foreach(var light in source.GetComponentsInChildren<Light>())UnityEngine.Object.DestroyImmediate(light.gameObject);
   var rs=source.GetComponentsInChildren<MeshRenderer>();var body=planet==4?rs.First(r=>r.gameObject==source||r.name=="untitled"):rs.OrderByDescending(r=>r.bounds.size.y).First();Bounds bounds=body.bounds;
   float scale=2.85f/bounds.size.y;Vector3 offset=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
   var model=new GameObject(BossIds[planet]+" Articulated Visual").transform;model.SetParent(root.transform,false);boss.model=model;
   Transform Joint(string name,Transform parent,Vector3 pos){var t=new GameObject(name).transform;t.SetParent(parent,false);t.position=pos;return t;}
   var chest=Joint("Chest",model,new Vector3(0,1.85f,0));var ra=Joint("RightShoulder",chest,new Vector3(.55f,2.08f,0));var la=Joint("LeftShoulder",chest,new Vector3(-.55f,2.08f,0));var re=Joint("RightElbow",ra,new Vector3(.65f,1.68f,0));var le=Joint("LeftElbow",la,new Vector3(-.65f,1.68f,0));var rh=Joint("RightHand",re,new Vector3(.65f,1.28f,0));var lh=Joint("LeftHand",le,new Vector3(-.65f,1.28f,0));var rl=Joint("RightHip",model,new Vector3(.27f,1.13f,0));var ll=Joint("LeftHip",model,new Vector3(-.27f,1.13f,0));var rf=Joint("RightAnkle",rl,new Vector3(.27f,.25f,0));var lf=Joint("LeftAnkle",ll,new Vector3(-.27f,.25f,0));var pack=Joint("HeavyBackpack",chest,new Vector3(0,1.9f,.55f));
   boss.rightArm=ra;boss.leftArm=la;boss.torso=chest;boss.rightElbow=re;boss.leftElbow=le;boss.rightHand=rh;boss.leftHand=lh;boss.rightLeg=rl;boss.leftLeg=ll;boss.rightFoot=rf;boss.leftFoot=lf;if(planet==4)boss.backpack=pack;
   var joints=new[]{chest,ra,la,re,le,rh,lh,rl,ll,rf,lf,pack};var parts=new Dictionary<(int,Material),Part>();var mats=new Dictionary<Material,Material>();
   Material Converted(Material src){if(!mats.ContainsKey(src))mats[src]=CopyMaterial(src,BossIds[planet]+" source "+mats.Count);return mats[src];}
   int Region(Vector3 c,string name)
   {
    if(planet==4&&name.StartsWith("1.00"))return 11;
    bool right=c.x>0;if(name=="gun"||name.StartsWith("hand"))return right?5:6;
    if(c.y<.48f)return right?9:10;if(c.y<1.2f)return right?7:8;
    if(Mathf.Abs(c.x)>.45f&&c.y<2.48f){if(c.y<1.43f)return right?5:6;if(c.y<1.85f)return right?3:4;return right?1:2;}
    return 0;
   }
   foreach(var renderer in rs)
   {
    if(planet==4&&(renderer.name=="1"||renderer.name=="1\\"))continue;
    var mesh=renderer.GetComponent<MeshFilter>().sharedMesh;var vertices=mesh.vertices;var normals=mesh.normals;var uv=mesh.uv;var matrix=renderer.localToWorldMatrix;var normalMatrix=matrix.inverse.transpose;
    for(int sub=0;sub<mesh.subMeshCount;sub++)
    {
     var material=Converted(renderer.sharedMaterials[Mathf.Min(sub,renderer.sharedMaterials.Length-1)]);var tris=mesh.GetTriangles(sub);
     for(int k=0;k<tris.Length;k+=3)
     {
      int a=tris[k],b=tris[k+1],c=tris[k+2];if(matrix.determinant<0)(b,c)=(c,b);
      Vector3 va=(matrix.MultiplyPoint3x4(vertices[a])-offset)*scale,vb=(matrix.MultiplyPoint3x4(vertices[b])-offset)*scale,vc=(matrix.MultiplyPoint3x4(vertices[c])-offset)*scale;
      int region=Region((va+vb+vc)/3,renderer.name);var key=(region,material);if(!parts.ContainsKey(key))parts[key]=new();var part=parts[key];
      foreach(int index in new[]{a,b,c}){part.triangles.Add(part.v.Count);part.v.Add((matrix.MultiplyPoint3x4(vertices[index])-offset)*scale-joints[region].position);part.n.Add(normals.Length>index?normalMatrix.MultiplyVector(normals[index]).normalized:Vector3.up);part.uv.Add(uv.Length>index?uv[index]:Vector2.zero);}
     }
    }
   }
   int num=0;foreach(var pair in parts){var part=pair.Value;var mesh=new Mesh{name=BossIds[planet]+" rigid part "+num,indexFormat=IndexFormat.UInt32};mesh.SetVertices(part.v);mesh.SetNormals(part.n);mesh.SetUVs(0,part.uv);mesh.SetTriangles(part.triangles,0);mesh.RecalculateBounds();mesh=SaveMesh(mesh,Root+"/Geometry/"+mesh.name+".asset");var go=new GameObject("Rigid armor "+num++);go.transform.SetParent(joints[pair.Key.Item1],false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=pair.Key.Item2;}
   if(planet==4)
   {
    var gun=rs.First(r=>r.name=="gun");var muzzle=new GameObject("Beam Magnum muzzle").transform;muzzle.SetParent(lh,false);muzzle.position=(new Vector3(gun.bounds.center.x,gun.bounds.min.y,gun.bounds.center.z)-offset)*scale;boss.rifleMuzzle=muzzle;
    boss.heavyMuzzles=new Transform[2];int muzzleIndex=0;foreach(string name in new[]{"1.002","1.009"}){var cannon=rs.First(r=>r.name==name);var tip=new GameObject("Hyper Bazooka muzzle "+muzzleIndex).transform;tip.SetParent(pack,false);tip.position=(new Vector3(cannon.bounds.center.x,cannon.bounds.max.y,cannon.bounds.center.z)-offset)*scale;boss.heavyMuzzles[muzzleIndex++]=tip;}
    var shield=rs.First(r=>r.name=="1");var src=shield.GetComponent<MeshFilter>().sharedMesh;var vertices=src.vertices.Select(v=>(shield.transform.TransformPoint(v)-shield.bounds.center)*scale).ToArray();var copy=UnityEngine.Object.Instantiate(src);copy.name="FullArmor shield funnel";copy.vertices=vertices;copy.normals=src.normals.Select(n=>shield.transform.TransformDirection(n).normalized).ToArray();copy.RecalculateBounds();copy=SaveMesh(copy,Root+"/Geometry/FullArmor shield funnel.asset");
    boss.shieldNodes=new Transform[3];for(int i=0;i<3;i++){var node=new GameObject("Shield Funnel "+(i+1)).transform;node.SetParent(model,false);node.localPosition=i<2?new Vector3(i==0?1:-1,1.65f,0):new Vector3(0,1.9f,.8f);node.gameObject.AddComponent<MeshFilter>().sharedMesh=copy;node.gameObject.AddComponent<MeshRenderer>().sharedMaterials=shield.sharedMaterials.Select(Converted).ToArray();boss.shieldNodes[i]=node;}
   }
   model.localRotation=Quaternion.Euler(0,180,0);
  }finally{UnityEngine.Object.DestroyImmediate(source);}
 }
 static void JusticeRig(GameObject root,ChallengeBossController boss)
 {
  var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Features/MainMenu/Presentation/Prefabs/Justice_AnimatedPreview.prefab"),root.transform);PrefabUtility.UnpackPrefabInstance(model,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);model.name="Justice Challenge Rig";
  foreach(var script in model.GetComponentsInChildren<MonoBehaviour>(true))UnityEngine.Object.DestroyImmediate(script);foreach(var animator in model.GetComponentsInChildren<Animator>(true))UnityEngine.Object.DestroyImmediate(animator);
  var all=model.GetComponentsInChildren<Transform>(true);Transform Find(string n)=>all.First(t=>t.name==n);
  boss.model=model.transform;boss.rightArm=Find("upper_arm.R");boss.leftArm=Find("upper_arm.L");boss.torso=Find("chest");boss.rightElbow=Find("lower_arm.R");boss.leftElbow=Find("lower_arm.L");boss.rightHand=Find("hand.R");boss.leftHand=Find("hand.L");boss.rightLeg=Find("upper_leg.R");boss.leftLeg=Find("upper_leg.L");boss.rightFoot=Find("foot.R");boss.leftFoot=Find("foot.L");boss.backpack=Find("バックパック");boss.weaponBone=Find("ライフル");
  var sourcePath=AssetDatabase.FindAssets("t:GameObject",new[]{"Assets/Models/ZGMF-X09A-Justice-Gundam/source"}).Select(AssetDatabase.GUIDToAssetPath).First(p=>p.EndsWith(".glb"));var clips=AssetDatabase.LoadAllAssetsAtPath(sourcePath).OfType<AnimationClip>().ToArray();var rig=Find("ジャスティス(2026-04-02)").gameObject;
  var rifle=clips.First(c=>c.name=="02-RIFLE");rifle.SampleAnimation(rig,Mathf.Min(.8f,rifle.length));boss.weaponGripPosition=boss.rightHand.InverseTransformPoint(boss.weaponBone.position);boss.weaponGripRotation=Quaternion.Inverse(boss.rightHand.rotation)*boss.weaponBone.rotation;clips.First(c=>c.name=="00-IDLE").SampleAnimation(rig,1);
  foreach(var t in all){if(t.name=="サーベル.L"||t.name=="サーベル.R")t.localScale=Vector3.zero;t.name=t.name.Replace('/','_');}
  var skin=model.GetComponentInChildren<SkinnedMeshRenderer>();skin.updateWhenOffscreen=true;Bounds bounds=skin.bounds;float scale=2.85f/bounds.size.y;model.transform.localScale*=scale;model.transform.position-=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)*scale;model.transform.localRotation=Quaternion.Euler(0,180,0);
  boss.heldBlades=new LineRenderer[2];for(int i=0;i<2;i++){var go=new GameObject("Lacerta beam blade "+i);go.transform.SetParent(model.transform,false);var line=go.AddComponent<LineRenderer>();line.positionCount=2;line.startWidth=line.endWidth=.055f;line.sharedMaterial=Mat("Justice Lacerta beam",new Color(1,.12f,.45f),true);line.enabled=false;boss.heldBlades[i]=line;}
 }
 static Material CopyMaterial(Material source,string name)
 {
  Color color=source.HasProperty("_BaseColor")?source.GetColor("_BaseColor"):source.HasProperty("_Color")?source.GetColor("_Color"):Color.white;var material=Mat(name,color);var texture=source.HasProperty("_BaseMap")?source.GetTexture("_BaseMap"):source.mainTexture;if(texture)material.SetTexture("_BaseMap",texture);material.SetFloat("_Smoothness",.3f);material.SetFloat("_Metallic",.25f);EditorUtility.SetDirty(material);return material;
 }
 static Mesh SaveMesh(Mesh mesh,string path){var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old){EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);EditorUtility.SetDirty(old);return old;}AssetDatabase.CreateAsset(mesh,path);return mesh;}
 static Material Mat(string name,Color color,bool unlit=false){string path=Root+"/Materials/"+name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);if(!material){material=new Material(Shader.Find(unlit?"Universal Render Pipeline/Unlit":"Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,path);}material.color=color;EditorUtility.SetDirty(material);return material;}
 static void Bake(ChallengeBossController boss)
 {
  var target=new GameObject("Bake target");try{target.transform.position=Vector3.forward*5;boss.PreparePoseBake(target.AddComponent<DemoFighter>());var joints=boss.AnimatedJoints;for(int skill=0;skill<4;skill++){boss.BeginSkill(skill,false);var clip=boss.Skill.animation;foreach(var b in AnimationUtility.GetCurveBindings(clip))AnimationUtility.SetEditorCurve(clip,b,null);var curves=new AnimationCurve[joints.Length,4];for(int j=0;j<joints.Length;j++)for(int c=0;c<4;c++)curves[j,c]=new();for(int frame=0;frame<=Mathf.CeilToInt(boss.Duration*30);frame++){float time=Mathf.Min(boss.Duration,frame/30f);boss.Pose(time);for(int j=0;j<joints.Length;j++){var q=joints[j].localRotation;curves[j,0].AddKey(time,q.x);curves[j,1].AddKey(time,q.y);curves[j,2].AddKey(time,q.z);curves[j,3].AddKey(time,q.w);}}for(int j=0;j<joints.Length;j++)for(int c=0;c<4;c++)AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(AnimationUtility.CalculateTransformPath(joints[j],boss.model),typeof(Transform),"m_LocalRotation."+"xyzw"[c]),curves[j,c]);clip.EnsureQuaternionContinuity();EditorUtility.SetDirty(clip);boss.FinishAction(false);}}finally{UnityEngine.Object.DestroyImmediate(target);}
 }
}
