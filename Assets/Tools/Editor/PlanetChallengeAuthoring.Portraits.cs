using System.IO;using System.Linq;using UnityEngine;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using UnityEditor;using GundamGame.CombatDemo;
public static partial class PlanetChallengeAuthoring
{
 public static void CapturePortrait(int p)
 {
  var actor=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Prefabs/"+BossIds[p]+" Challenge Boss.prefab"));actor.transform.position=Vector3.up*2000;foreach(var t in actor.GetComponentsInChildren<Transform>(true))t.gameObject.layer=31;
  var go=new GameObject("Challenge portrait camera");var cam=go.AddComponent<Camera>();cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.02f,.035f,.06f);cam.cullingMask=1<<31;cam.fieldOfView=32;cam.nearClipPlane=.1f;cam.farClipPlane=15;cam.transform.position=new Vector3(1.3f,2002.1f,3.8f);cam.transform.LookAt(new Vector3(0,2002f,0));
  var lightGo=new GameObject("Portrait key");var light=lightGo.AddComponent<Light>();light.type=LightType.Directional;light.intensity=2;light.color=new Color(.82f,.92f,1);light.cullingMask=1<<31;light.transform.rotation=Quaternion.Euler(30,150,0);var rt=new RenderTexture(512,512,24);rt.Create();var previous=RenderTexture.active;
  try{RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});RenderTexture.active=rt;var tex=new Texture2D(512,512,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,512,512),0,0);tex.Apply();string path=Root+"/Data/"+BossIds[p]+" Portrait.png";File.WriteAllBytes(path,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.SaveAndReimport();var profile=AssetDatabase.LoadAssetAtPath<EnemyProfile>(Root+"/Data/"+BossIds[p]+" Enemy.asset");profile.portrait=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First();EditorUtility.SetDirty(profile);AssetDatabase.SaveAssets();}
  finally{RenderTexture.active=previous;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(actor);UnityEngine.Object.DestroyImmediate(go);UnityEngine.Object.DestroyImmediate(lightGo);}
 }
}
