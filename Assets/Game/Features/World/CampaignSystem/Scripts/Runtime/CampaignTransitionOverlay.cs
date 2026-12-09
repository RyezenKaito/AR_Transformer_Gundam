using UnityEngine;
using UnityEngine.UI;
namespace GundamCampaign
{
    public sealed class CampaignTransitionOverlay : MonoBehaviour
    {
        Canvas canvas;
        RawImage captured;
        Image fade;
        Text title,hint;
        RectTransform Full(string name,Transform parent)
        {var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;return r;}
        public void Build()
        {
            var root=Full("Screen-space transition",transform);canvas=root.gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=32700;
            var scaler=root.gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.matchWidthOrHeight=.5f;root.gameObject.AddComponent<GraphicRaycaster>();
            captured=Full("Blurred frame",root).gameObject.AddComponent<RawImage>();captured.raycastTarget=false;
            fade=Full("Fade and input shield",root).gameObject.AddComponent<Image>();fade.raycastTarget=true;
            title=Label(root,"Destination",.46f,.55f,30);hint=Label(root,"Loading",.40f,.45f,16);hint.text="ĐANG DI CHUYỂN ĐẾN CHIẾN TRƯỜNG…";canvas.enabled=false;
        }
        Text Label(Transform root,string name,float min,float max,int size)
        {
            var r=Full(name,root);r.anchorMin=new Vector2(.15f,min);r.anchorMax=new Vector2(.85f,max);var t=r.gameObject.AddComponent<Text>();t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");t.fontSize=size;t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;return t;
        }
        public void Present(bool busy,Texture texture,float alpha,string destination)
        {
            if(!canvas)return;canvas.enabled=busy&&(texture||alpha>.001f);captured.texture=texture;captured.enabled=texture;fade.color=new Color(.008f,.02f,.035f,alpha);title.text=destination;title.color=new Color(1,1,1,alpha);hint.color=new Color(.4f,.9f,.78f,alpha);
        }
    }
}
