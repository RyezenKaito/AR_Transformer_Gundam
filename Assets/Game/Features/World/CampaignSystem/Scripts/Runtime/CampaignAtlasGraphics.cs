using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace GundamCampaign
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CampaignRouteGraphic : MaskableGraphic
    {
        public Vector2[] uv;
        public Color routeColor=new Color(.1f,.12f,.15f,.85f);
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(uv==null||uv.Length<2)return;
            Rect rect=rectTransform.rect;float remaining=0;
            for(int i=1;i<uv.Length;i++)
            {
                var a=new Vector2((uv[i-1].x-.5f)*rect.width,(.5f-uv[i-1].y)*rect.height);
                var b=new Vector2((uv[i].x-.5f)*rect.width,(.5f-uv[i].y)*rect.height);
                float length=Vector2.Distance(a,b);if(length<.001f)continue;
                float d=remaining;
                while(d<length)
                {
                    var p=Vector2.Lerp(a,b,d/length);int index=vh.currentVertCount;const float r=1.65f;
                    vh.AddVert(p+new Vector2(-r,-r),routeColor,Vector2.zero);vh.AddVert(p+new Vector2(-r,r),routeColor,Vector2.zero);vh.AddVert(p+new Vector2(r,r),routeColor,Vector2.zero);vh.AddVert(p+new Vector2(r,-r),routeColor,Vector2.zero);
                    vh.AddTriangle(index,index+1,index+2);vh.AddTriangle(index,index+2,index+3);d+=9;
                }
                remaining=d-length;
            }
        }
    }
    public sealed class CampaignAtlasInput : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
    {
        public CampaignAtlasMap map;
        public void OnBeginDrag(PointerEventData e){if(map)map.StartDrag();}
        public void OnDrag(PointerEventData e){if(map)map.Drag(e.delta);}
        public void OnEndDrag(PointerEventData e){if(map)map.EndDrag();}
        public void OnScroll(PointerEventData e){if(map)map.ScrollAt(e.position,e.scrollDelta.y);}
    }
    public sealed class CampaignAtlasMarker : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler
    {
        public CampaignAtlasMap map;
        public int index;
        public bool region;
        public RectTransform pulse;
        public float baseSize;
        public void OnPointerEnter(PointerEventData e){if(map)map.Inspect(index,region);}
        public void OnPointerExit(PointerEventData e){}
        public void OnSelect(BaseEventData e){if(map)map.Inspect(index,region);}
        void Update()
        {
            if(map)transform.localScale=Vector3.one/Mathf.Max(1,map.ZoomScale);
            if(pulse){float size=baseSize+7+Mathf.Sin(Time.unscaledTime*2.2f+index)*2;pulse.sizeDelta=new Vector2(size,size);}
        }
    }
}
