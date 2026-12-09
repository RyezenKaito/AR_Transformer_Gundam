using UnityEngine;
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
}
