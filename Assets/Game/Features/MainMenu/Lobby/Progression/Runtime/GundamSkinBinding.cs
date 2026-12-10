using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
namespace GundamLobby
{
 public sealed class GundamSkinBinding : MonoBehaviour
 {
  public string unitId;public HomeLobbyDashboard dashboard;public int previewSkin=-1;
  int version=-1,lastSkin=-1;UnityEngine.Object lastModel;
  public static Color Tint(int skin)=>skin==1?new Color(.25f,.42f,.61f):skin==2?new Color(.74f,.22f,.29f):Color.white;
  void LateUpdate()
  {
   string id=dashboard&&dashboard.ActiveUnit!=null?dashboard.ActiveUnit.id:unitId;
   int skin=previewSkin>=0?previewSkin:PlayerProgress.EquippedSkin(id);
   UnityEngine.Object model=dashboard&&dashboard.lobby.PreviewModel?dashboard.lobby.PreviewModel:transform.childCount>0?transform.GetChild(0):this;
   if(version==PlayerProgress.Version&&lastSkin==skin&&lastModel==model)return;
   version=PlayerProgress.Version;lastSkin=skin;lastModel=model;Apply(gameObject,skin);
   if(Application.isPlaying&&!string.IsNullOrEmpty(id)){var rig=GetComponent<GundamPartRig>();if(!rig)rig=gameObject.AddComponent<GundamPartRig>();rig.Configure(id,GetComponent<WeaponryModelMarker>()!=null);}
  }
  public static void EnsureUrpMaterials(GameObject root)
  {
   if(!root)return;
   Shader urpGltf=Shader.Find("Shader Graphs/glTF-pbrMetallicRoughness");
   Shader urpLit=Shader.Find("Universal Render Pipeline/Lit");
   foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))
   {
    if(renderer is ParticleSystemRenderer||renderer is LineRenderer||renderer is TrailRenderer)continue;
    var mats=renderer.sharedMaterials;
    bool changed=false;
    for(int i=0;i<mats.Length;i++)
    {
     var m=mats[i];if(!m)continue;
     string sname=m.shader?m.shader.name:"";
     bool needsFix=!m.shader||!m.shader.isSupported||sname.StartsWith("glTF/")||sname=="Standard"||sname.Contains("Error");
     if(!needsFix)continue;
     var copy=new Material(m);
     if(sname.StartsWith("glTF/")&&urpGltf)
     {
      copy.shader=urpGltf;
     }
     else if(urpLit)
     {
      Texture baseTex=m.HasProperty("baseColorTexture")?m.GetTexture("baseColorTexture"):m.HasProperty("_MainTex")?m.GetTexture("_MainTex"):m.HasProperty("_BaseMap")?m.GetTexture("_BaseMap"):null;
      Color baseCol=m.HasProperty("baseColorFactor")?m.GetColor("baseColorFactor"):m.HasProperty("_BaseColor")?m.GetColor("_BaseColor"):m.HasProperty("_Color")?m.GetColor("_Color"):Color.white;
      Texture normTex=m.HasProperty("normalTexture")?m.GetTexture("normalTexture"):m.HasProperty("_BumpMap")?m.GetTexture("_BumpMap"):null;
      Texture emisTex=m.HasProperty("emissiveTexture")?m.GetTexture("emissiveTexture"):m.HasProperty("_EmissionMap")?m.GetTexture("_EmissionMap"):null;
      Color emisCol=m.HasProperty("emissiveFactor")?m.GetColor("emissiveFactor"):m.HasProperty("_EmissionColor")?m.GetColor("_EmissionColor"):Color.black;
      copy.shader=urpLit;
      if(baseTex)copy.SetTexture("_BaseMap",baseTex);
      copy.SetColor("_BaseColor",baseCol);
      if(normTex){copy.SetTexture("_BumpMap",normTex);copy.EnableKeyword("_NORMALMAP");}
      if(emisTex||emisCol.maxColorComponent>.01f){copy.EnableKeyword("_EMISSION");if(emisTex)copy.SetTexture("_EmissionMap",emisTex);copy.SetColor("_EmissionColor",emisCol);}
     }
     mats[i]=copy;changed=true;
    }
    if(changed)renderer.sharedMaterials=mats;
   }
  }
  public static void Apply(GameObject root,int skin)
  {
   if(!SkinAvailability.CanUse(skin))skin=0;
   EnsureUrpMaterials(root);
   var block=new MaterialPropertyBlock();
   foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))
   {
    if(renderer.GetComponentInParent<PartAddon>())continue;
    if(renderer is ParticleSystemRenderer||renderer is LineRenderer||renderer is TrailRenderer)continue;
    var materials=renderer.sharedMaterials;
    for(int i=0;i<materials.Length;i++)
    {
     var material=materials[i];if(!material)continue;string colorProperty=null;foreach(string candidate in new[]{"_BaseColor","baseColorFactor","_BaseColorFactor","_Color"})if(material.HasProperty(candidate)){colorProperty=candidate;break;}if(colorProperty==null)continue;
     string name=material.name.ToLowerInvariant();if(name.Contains("eye")||name.Contains("psycho")||name.Contains("saber")||name.Contains("glow"))continue;
     block.Clear();renderer.GetPropertyBlock(block,i);block.SetColor(colorProperty,material.GetColor(colorProperty)*Tint(skin));renderer.SetPropertyBlock(block,i);
    }
   }
  }
 }

 /// <summary>
 /// Renders and caches full-body (head-to-feet) 3D transparent portraits directly from
 /// each Gundam's StrikerDefinition prefab so Shop cards, Detail popups, and Skin previews
 /// display the complete mobile suit instead of a cropped bust banner.
 /// </summary>
 public static class GundamFullBodyPortrait
 {
  const int CaptureLayer=29;
  const int TexWidth=512;
  const int TexHeight=640;

  static readonly Dictionary<string,Sprite> Cache=new Dictionary<string,Sprite>();
  static readonly List<Object> OwnedAssets=new List<Object>();

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
  static void ResetCache(){Cache.Clear();OwnedAssets.Clear();}

  public static Sprite Get(StrikerDefinition unit)
  {
   if(unit==null)return null;
   if(string.IsNullOrEmpty(unit.id)||!unit.prefab)return unit.CardPortrait;
   if(Cache.TryGetValue(unit.id,out var existing)&&existing)return existing;
   var rendered=RenderFullBody(unit);
   if(rendered){Cache[unit.id]=rendered;return rendered;}
   return unit.CardPortrait;
  }

  static Sprite RenderFullBody(StrikerDefinition unit)
  {
   GameObject model=null,camGo=null,keyLightGo=null,fillLightGo=null;
   RenderTexture rt=null;
   var prevActive=RenderTexture.active;
   try
   {
    model=Object.Instantiate(unit.prefab);
    model.name="FullBodyPortraitTemp_"+unit.id;
    model.transform.position=new Vector3(4200f,-120f,0f);
    model.transform.rotation=Quaternion.Euler(0f,-14f,0f);
    foreach(var src in model.GetComponentsInChildren<AudioSource>(true))src.enabled=false;
    foreach(var t in model.GetComponentsInChildren<Transform>(true))t.gameObject.layer=CaptureLayer;
    GundamSkinBinding.EnsureUrpMaterials(model);

    var renderers=model.GetComponentsInChildren<Renderer>(true);
    bool hasBounds=false;
    Bounds bounds=default;
    for(int i=0;i<renderers.Length;i++)
    {
     var r=renderers[i];
     if(!r||!r.enabled)continue;
     if(r is ParticleSystemRenderer||r is LineRenderer||r is TrailRenderer)continue;
     if(r is SkinnedMeshRenderer smr)smr.updateWhenOffscreen=true;
     if(!hasBounds){bounds=r.bounds;hasBounds=true;}else bounds.Encapsulate(r.bounds);
    }
    if(!hasBounds||bounds.size.sqrMagnitude<.0001f)return null;

    keyLightGo=new GameObject("FullBodyKeyLight",typeof(Light));
    keyLightGo.layer=CaptureLayer;
    var keyLight=keyLightGo.GetComponent<Light>();
    keyLight.type=LightType.Directional;keyLight.color=new Color(1f,.98f,.95f,1f);keyLight.intensity=1.45f;
    keyLight.cullingMask=1<<CaptureLayer;keyLight.shadows=LightShadows.None;
    keyLightGo.transform.rotation=Quaternion.Euler(26f,-30f,0f);

    fillLightGo=new GameObject("FullBodyFillLight",typeof(Light));
    fillLightGo.layer=CaptureLayer;
    var fillLight=fillLightGo.GetComponent<Light>();
    fillLight.type=LightType.Directional;fillLight.color=new Color(.56f,.84f,1f,1f);fillLight.intensity=.65f;
    fillLight.cullingMask=1<<CaptureLayer;fillLight.shadows=LightShadows.None;
    fillLightGo.transform.rotation=Quaternion.Euler(-12f,145f,0f);

    camGo=new GameObject("FullBodyPortraitCam",typeof(Camera));
    var cam=camGo.GetComponent<Camera>();
    cam.cullingMask=1<<CaptureLayer;
    cam.orthographic=true;
    float aspect=(float)TexWidth/TexHeight;
    float halfH=bounds.extents.y*1.07f;
    float halfW=(bounds.extents.x*1.12f)/aspect;
    cam.orthographicSize=Mathf.Max(.5f,Mathf.Max(halfH,halfW));
    cam.aspect=aspect;
    cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.clear;
    cam.allowHDR=false;cam.allowMSAA=false;cam.useOcclusionCulling=false;cam.stereoTargetEye=StereoTargetEyeMask.None;
    cam.nearClipPlane=.5f;cam.farClipPlane=80f;
    Vector3 center=bounds.center;
    cam.transform.position=center+new Vector3(.45f,.15f,-24f);
    cam.transform.LookAt(center);

    var urp=cam.GetUniversalAdditionalCameraData();
    if(urp!=null){urp.allowXRRendering=false;urp.renderPostProcessing=false;urp.requiresColorOption=CameraOverrideOption.Off;urp.requiresDepthOption=CameraOverrideOption.Off;}

    rt=new RenderTexture(TexWidth,TexHeight,24,RenderTextureFormat.ARGB32){antiAliasing=1};
    rt.Create();
    cam.targetTexture=rt;cam.Render();
    RenderTexture.active=rt;
    var tex=new Texture2D(TexWidth,TexHeight,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
    tex.ReadPixels(new Rect(0,0,TexWidth,TexHeight),0,0);
    tex.Apply(false,true);
    var sprite=Sprite.Create(tex,new Rect(0,0,TexWidth,TexHeight),new Vector2(.5f,.5f),100f);
    OwnedAssets.Add(tex);OwnedAssets.Add(sprite);
    return sprite;
   }
   catch{return null;}
   finally
   {
    RenderTexture.active=prevActive;
    if(camGo){var c=camGo.GetComponent<Camera>();if(c)c.targetTexture=null;Object.Destroy(camGo);}
    if(rt){rt.Release();Object.Destroy(rt);}
    if(keyLightGo)Object.Destroy(keyLightGo);
    if(fillLightGo)Object.Destroy(fillLightGo);
    if(model){model.SetActive(false);Object.Destroy(model);}
   }
  }
 }
}
