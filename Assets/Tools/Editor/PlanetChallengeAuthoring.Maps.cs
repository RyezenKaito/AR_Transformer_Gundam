using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using UnityEditor;using GundamGame.Challenge;
public static partial class PlanetChallengeAuthoring
{
 static GameObject BuildMap(int p)
 {
  var root=new GameObject(Planets[p]+" Challenge Battlefield");try
  {
   if(p==2)Mars(root.transform);else OrbitalDock(root.transform,p);
   BatchMap(root,p);return PrefabUtility.SaveAsPrefabAsset(root,Root+"/Maps/"+Planets[p]+"/"+Planets[p]+" Arena.prefab");
  }finally{UnityEngine.Object.DestroyImmediate(root);}
 }
 static GameObject Primitive(Transform parent,string name,PrimitiveType type,Vector3 position,Vector3 scale,Material mat)
 {var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=mat;UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());return go;}
 static Texture2D ImageTexture(string name,int width,int height,Func<float,float,Color> sample)
 {var tex=new Texture2D(width,height,TextureFormat.RGBA32,false);var pixels=new Color[width*height];for(int y=0;y<height;y++)for(int x=0;x<width;x++)pixels[y*width+x]=sample(x/(float)width,y/(float)height);tex.SetPixels(pixels);tex.Apply();string path=Root+"/Textures/"+name+".png";File.WriteAllBytes(path,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Default;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);}
 static void Mars(Transform root)
 {
  var ground=Mat("Mars iron oxide",new Color(.65f,.30f,.16f));var texture=ImageTexture("Mars rust regolith",256,256,(u,v)=>{float n=.6f*Mathf.PerlinNoise(u*9,v*9)+.4f*Mathf.PerlinNoise(u*55,v*55);return Color.Lerp(new Color(.32f,.15f,.09f),new Color(.83f,.49f,.26f),n);});ground.SetTexture("_BaseMap",texture);ground.SetFloat("_Smoothness",.05f);EditorUtility.SetDirty(ground);
  float Height(float wx,float wz){float outside=Mathf.SmoothStep(0,1,Mathf.InverseLerp(19,29,Mathf.Abs(wx)));float h=outside*(5+Mathf.PerlinNoise(wx*.05f+5,wz*.07f)*12)+Mathf.PerlinNoise(wx*.22f,wz*.22f)*1.5f;return h*Mathf.SmoothStep(0,1,Mathf.InverseLerp(6,11,new Vector2(wx,wz).magnitude));}
  const int res=129;var verts=new Vector3[res*res];var uv=new Vector2[verts.Length];var tris=new List<int>();
  for(int z=0;z<res;z++)for(int x=0;x<res;x++){float wx=x/(float)(res-1)*130-65,wz=z/(float)(res-1)*130-65;verts[z*res+x]=new Vector3(wx,Height(wx,wz),wz);uv[z*res+x]=new Vector2(wx/7,wz/7);if(x<res-1&&z<res-1){int i=z*res+x;tris.AddRange(new[]{i,i+res,i+1,i+1,i+res,i+res+1});}}
  var mesh=new Mesh{name="Mars Crimson Rift terrain",indexFormat=IndexFormat.UInt32};mesh.vertices=verts;mesh.uv=uv;mesh.SetTriangles(tris,0);mesh.RecalculateNormals();mesh.RecalculateBounds();mesh=SaveMesh(mesh,Root+"/Maps/Mars/Mars Crimson Rift terrain.asset");var terrain=new GameObject("Red canyon terrain");terrain.transform.SetParent(root,false);terrain.AddComponent<MeshFilter>().sharedMesh=mesh;terrain.AddComponent<MeshRenderer>().sharedMaterial=ground;
  var basalt=Mat("Mars canyon strata",new Color(.38f,.13f,.075f));basalt.SetFloat("_Smoothness",.02f);EditorUtility.SetDirty(basalt);var rock=AssetDatabase.LoadAssetAtPath<Mesh>(Root+"/Maps/Mercury/Basalt ejecta.asset");var rng=new System.Random(7731);
  for(int i=0;i<65;i++){float a=(float)rng.NextDouble()*Mathf.PI*2,r=9+(float)rng.NextDouble()*33;var go=new GameObject("Eroded ironstone "+i);go.transform.SetParent(root,false);go.transform.localPosition=new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);float size=.5f+(float)rng.NextDouble()*3;go.transform.localPosition+=Vector3.up*(Height(go.transform.localPosition.x,go.transform.localPosition.z)+size*.45f);go.transform.localScale=new Vector3(size,size*.65f,size);go.transform.localRotation=Quaternion.Euler(0,i*47,0);go.AddComponent<MeshFilter>().sharedMesh=rock;go.AddComponent<MeshRenderer>().sharedMaterial=basalt;}
  var dark=Mat("Mars expedition alloy",new Color(.08f,.10f,.13f));var amber=Mat("Mars hazard beacon",new Color(1,.35f,.08f),true);
  for(int i=0;i<8;i++){float a=i*Mathf.PI/4;Vector3 at=new Vector3(Mathf.Cos(a)*7.5f,.15f,Mathf.Sin(a)*7.5f);Primitive(root,"Expedition boundary marker",PrimitiveType.Cylinder,at,new Vector3(.18f,.3f,.18f),dark);Primitive(root,"Boundary flare",PrimitiveType.Sphere,at+Vector3.up*.35f,Vector3.one*.15f,amber);}
  var dust=new GameObject("Mars drifting dust and embers");dust.transform.SetParent(root,false);dust.transform.localPosition=new Vector3(0,.3f,0);var ps=dust.AddComponent<ParticleSystem>();var main=ps.main;main.startLifetime=6;main.startSpeed=.45f;main.startSize=.09f;main.startColor=new Color(.85f,.4f,.16f,.35f);main.maxParticles=120;main.simulationSpace=ParticleSystemSimulationSpace.World;var emission=ps.emission;emission.rateOverTime=14;var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(18,.8f,18);var velocity=ps.velocityOverLifetime;velocity.enabled=true;velocity.x=.3f;velocity.y=.12f;dust.GetComponent<ParticleSystemRenderer>().sharedMaterial=Mat("Mars dust motes",new Color(.6f,.23f,.10f),true);
 }
 static void OrbitalDock(Transform root,int p)
 {
  Color accent=p==3?new Color(.28f,1,.7f):new Color(.25f,.75f,1);string prefix=Planets[p];var metal=Mat(prefix+" dock graphite",new Color(.10f,.14f,.20f));var deck=Mat(prefix+" titanium panels",new Color(.31f,.37f,.44f));var ceramic=Mat(prefix+" ivory hull",new Color(.64f,.69f,.72f));var glow=Mat(prefix+" guidance lights",accent,true);
  var tex=ImageTexture(prefix+" deck surface",256,256,(u,v)=>{float edge=Mathf.Min(Mathf.Min(u,1-u),Mathf.Min(v,1-v));float value=edge<.025f?.35f:.8f+Mathf.PerlinNoise(u*70,v*70)*.12f;return new Color(value,value,value);});deck.SetTexture("_BaseMap",tex);deck.SetFloat("_Metallic",.6f);deck.SetFloat("_Smoothness",.35f);EditorUtility.SetDirty(deck);
  Primitive(root,"Orbital platform hull",p==3?PrimitiveType.Cube:PrimitiveType.Cylinder,new Vector3(0,-.65f,0),p==3?new Vector3(27,1.2f,29):new Vector3(27,.6f,27),metal);
  for(int x=-6;x<=6;x++)for(int z=-6;z<=6;z++){if(p==4&&x*x+z*z>37)continue;Primitive(root,"Pressure deck tile",PrimitiveType.Cube,new Vector3(x*2f,-.025f,z*2f),new Vector3(1.96f,.05f,1.96f),deck);}
  for(int side=-1;side<=1;side+=2)
  {
   Primitive(root,"Runway edge light",PrimitiveType.Cube,new Vector3(side*12.4f,.05f,0),new Vector3(.08f,.08f,25),glow);
   for(int i=0;i<10;i++){Vector3 pos=new Vector3(side*12.7f,.6f,-12+i*2.7f);Primitive(root,"Dock guardrail",PrimitiveType.Cube,pos,new Vector3(.08f,1.2f,.08f),metal);Primitive(root,"Rail light cap",PrimitiveType.Cube,pos+Vector3.up*.6f,new Vector3(.15f,.1f,.2f),glow);}
   if(p==3){Vector3 basePos=new Vector3(side*15,0,13);Primitive(root,"Cargo crane foot",PrimitiveType.Cube,basePos+Vector3.up*.4f,new Vector3(4,.8f,5),metal);Primitive(root,"Crane tower",PrimitiveType.Cube,basePos+Vector3.up*7,new Vector3(1.2f,14,1.4f),ceramic);Primitive(root,"Crane crossbeam",PrimitiveType.Cube,basePos+new Vector3(-side*3,14,0),new Vector3(8,1,1.3f),metal);Primitive(root,"Crane lift cable",PrimitiveType.Cylinder,basePos+new Vector3(-side*6,10,0),new Vector3(.07f,3.5f,.07f),glow);}else{Primitive(root,"Aegis sensor mast",PrimitiveType.Cylinder,new Vector3(side*15,5,14),new Vector3(.65f,5,.65f),ceramic);Primitive(root,"Ice field scanner",PrimitiveType.Sphere,new Vector3(side*15,10.2f,14),new Vector3(2,1.3f,2),glow);}
   for(int j=0;j<5;j++){Primitive(root,"Station habitat module",PrimitiveType.Cube,new Vector3(side*20,2.8f,6+j*8),new Vector3(6,4.5f,6),ceramic);Primitive(root,"Habitat telemetry strip",PrimitiveType.Cube,new Vector3(side*16.95f,3.2f,6+j*8),new Vector3(.04f,.35f,4),glow);}
   Primitive(root,"Orbital gantry spine",PrimitiveType.Cube,new Vector3(side*20,-.6f,25),new Vector3(9,1.2f,55),metal);
  }
  if(p==3)for(int i=0;i<3;i++)Primitive(root,"Dock atmospheric gate",PrimitiveType.Cube,new Vector3(0,10,25+i*18),new Vector3(40,.8f,1),metal);
  Vector3 center=new Vector3(145,18,68);float diameter=p==3?150:105;
  var planetTex=ImageTexture(prefix+" gas giant bands",1024,512,(u,v)=>
  {
   float wave=Mathf.Sin(v*48+Mathf.Sin(u*Mathf.PI*6)*.5f+Mathf.PerlinNoise(u*10,v*30)*1.2f);float n=Mathf.PerlinNoise(u*22,v*70);
   if(p==3){Color color=Color.Lerp(new Color(.34f,.19f,.12f),new Color(.88f,.74f,.54f),(wave+1)*.5f);float spot=Mathf.Pow((u-.63f)/.085f,2)+Mathf.Pow((v-.4f)/.035f,2);if(spot<1)color=Color.Lerp(color,new Color(.67f,.23f,.11f),(1-spot)*.9f);return color*(.85f+n*.2f);}
   return Color.Lerp(new Color(.49f,.40f,.23f),new Color(.93f,.86f,.62f),(wave+1)*.5f)*(.9f+n*.1f);
  });
  var planet=Mat(prefix+" gas giant",Color.white,true);planet.SetTexture("_BaseMap",planetTex);EditorUtility.SetDirty(planet);Primitive(root,prefix+" gas giant",PrimitiveType.Sphere,center,Vector3.one*diameter,planet);
  if(p==4)
  {
   var ringRoot=new GameObject("Saturn ice rings").transform;ringRoot.SetParent(root,false);ringRoot.localPosition=center;ringRoot.localRotation=Quaternion.Euler(24,0,-18);
   for(int i=0;i<8;i++){float inner=61+i*4,outer=inner+3.5f;var mesh=Annulus(inner,outer,i);var go=new GameObject("Ice ring band "+i);go.transform.SetParent(ringRoot,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;var material=Mat("Saturn ice band "+i,Color.Lerp(new Color(.29f,.30f,.34f),new Color(.85f,.81f,.65f),i%3/2f),true);material.SetFloat("_Cull",0);EditorUtility.SetDirty(material);go.AddComponent<MeshRenderer>().sharedMaterial=material;}
   var ice=Mat("Saturn floating ice",new Color(.56f,.76f,.87f));var rock=AssetDatabase.LoadAssetAtPath<Mesh>(Root+"/Maps/Mercury/Basalt ejecta.asset");var rng=new System.Random(1881);for(int i=0;i<55;i++){float a=(float)rng.NextDouble()*Mathf.PI*2,r=24+(float)rng.NextDouble()*45;var go=new GameObject("Ring ice fragment");go.transform.SetParent(root,false);go.transform.localPosition=new Vector3(Mathf.Cos(a)*r,-7+(float)rng.NextDouble()*12,Mathf.Max(40,Mathf.Sin(a)*r+55));if(Mathf.Abs(go.transform.localPosition.x)<18&&Mathf.Abs(go.transform.localPosition.z)<20){UnityEngine.Object.DestroyImmediate(go);continue;}go.transform.localScale=Vector3.one*(.4f+(float)rng.NextDouble()*2);go.AddComponent<MeshFilter>().sharedMesh=rock;go.AddComponent<MeshRenderer>().sharedMaterial=ice;}
  }
 }
 static Mesh Annulus(float inner,float outer,int band)
 {
  var v=new List<Vector3>();var tris=new List<int>();for(int i=0;i<=128;i++){float a=i*Mathf.PI*2/128;v.Add(new Vector3(Mathf.Cos(a)*inner,0,Mathf.Sin(a)*inner));v.Add(new Vector3(Mathf.Cos(a)*outer,0,Mathf.Sin(a)*outer));if(i<128){int n=i*2;tris.AddRange(new[]{n,n+2,n+1,n+1,n+2,n+3});}}
  var mesh=new Mesh{name="Saturn ring band "+band};mesh.SetVertices(v);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return SaveMesh(mesh,Root+"/Maps/Saturn/"+mesh.name+".asset");
 }
 static Material MarsSky(){var texture=ImageTexture("Mars dust sky",512,256,(u,v)=>Color.Lerp(new Color(.09f,.06f,.07f),new Color(.64f,.36f,.20f),Mathf.Clamp01(1-Mathf.Abs(v-.5f)*1.6f))*(.85f+.15f*Mathf.PerlinNoise(u*12,v*8)));string path=Root+"/Materials/Mars dust sky.mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(!mat){mat=new Material(Shader.Find("Skybox/Panoramic"));AssetDatabase.CreateAsset(mat,path);}mat.SetTexture("_MainTex",texture);EditorUtility.SetDirty(mat);return mat;}
 public static void RebuildEnvironment(int p)
 {
  if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first");var map=BuildMap(p);var scene=UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath(p));var controller=UnityEngine.Object.FindAnyObjectByType<GundamGame.Story.StoryBattleController>();var so=new SerializedObject(controller);var old=(GameObject)so.FindProperty("battlefield").objectReferenceValue;if(old)UnityEngine.Object.DestroyImmediate(old);so.FindProperty("battlefield").objectReferenceValue=(GameObject)PrefabUtility.InstantiatePrefab(map,scene);so.ApplyModifiedPropertiesWithoutUndo();var image=CapturePreview(p);var stage=AssetDatabase.LoadAssetAtPath<GundamGame.Story.StoryStage>(StagePath(p));stage.battlefieldPrefab=map;stage.thumbnail=image;EditorUtility.SetDirty(stage);UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
 }
 static void BatchMap(GameObject root,int p)
 {
  var groups=new Dictionary<Material,List<CombineInstance>>();foreach(var r in root.GetComponentsInChildren<MeshRenderer>()){if(!r.enabled||!r.TryGetComponent<MeshFilter>(out var f)||!f.sharedMesh)continue;var m=r.sharedMaterial;if(!groups.ContainsKey(m))groups[m]=new();groups[m].Add(new CombineInstance{mesh=f.sharedMesh,transform=root.transform.worldToLocalMatrix*r.localToWorldMatrix});r.enabled=false;}
  int index=0;foreach(var group in groups){var mesh=new Mesh{name=Planets[p]+" Map Batch "+index,indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(group.Value.ToArray());mesh=SaveMesh(mesh,Root+"/Maps/"+Planets[p]+"/"+mesh.name+".asset");var go=new GameObject(mesh.name);go.transform.SetParent(root.transform,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=group.Key;index++;}
 }
 static Sprite CapturePreview(int p)
 {
  var go=new GameObject("Planet preview");var cam=go.AddComponent<Camera>();cam.clearFlags=CameraClearFlags.Skybox;cam.farClipPlane=1000;cam.fieldOfView=55;cam.transform.position=new Vector3(-16,8,-7.5f);cam.transform.LookAt(new Vector3(0,1,1));var rt=new RenderTexture(1024,576,24);rt.Create();var previous=RenderTexture.active;
  try{RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});RenderTexture.active=rt;var tex=new Texture2D(1024,576,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1024,576),0,0);tex.Apply();string path=Root+"/Data/"+Planets[p]+" Preview.png";File.WriteAllBytes(path,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.SaveAndReimport();return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First();}finally{RenderTexture.active=previous;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(go);}
 }
}
