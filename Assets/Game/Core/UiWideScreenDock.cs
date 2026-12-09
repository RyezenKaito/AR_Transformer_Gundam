using System.Collections.Generic;
using UnityEngine;

namespace GundamGame
{
    // Lobby screens are built on a 1920x1080 sheet that sits in the middle of the canvas.
    // On windows wider than 16:9 that left an empty strip on both sides (the 3D hangar
    // showed through on the right of the Battle panel). This component spreads the sheet
    // across the full canvas width: left-side elements dock to the left edge, right-side
    // elements to the right edge, centered ones stay centered, and full-width bars stretch.
    //
    // Only ANCHORS are changed, never anchoredPosition/sizeDelta, so controllers that
    // later move or resize their elements keep working with the same numbers.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(32010)]
    public sealed class UiWideScreenDock : MonoBehaviour
    {
        // Containers whose children are positioned from 3D projections or by layout code
        // that assumes the 1920 sheet. They move as one block and stay centered.
        static readonly HashSet<string> KeepAsBlock=new(){"Projected Location Labels","Center Layer","Feedback Toast"};

        enum Dock{Left,Center,Right,Stretch}
        struct Entry{public RectTransform rect;public Dock dock;public float width0;public Vector2 aMin0,aMax0;}

        readonly List<Entry> entries=new();
        readonly HashSet<RectTransform> tracked=new();
        readonly List<(RectTransform rect,float width0,int depth,int count)> containers=new();
        RectTransform root;bool built;

        public static void Attach(RectTransform screen)
        {
            if(screen&&!screen.GetComponent<UiWideScreenDock>())screen.gameObject.AddComponent<UiWideScreenDock>();
        }

        void Build()
        {
            root=(RectTransform)transform;
            if(root.anchorMin!=root.anchorMax)return; // already responsive
            float sheet=root.rect.width;if(sheet<1000)return;
            Collect(root,sheet,0);
            // Stretch the screen itself across the canvas width; its children are re-anchored below.
            var pos=root.anchoredPosition;var size=root.sizeDelta;
            root.anchorMin=new Vector2(0,root.anchorMin.y);root.anchorMax=new Vector2(1,root.anchorMax.y);
            root.sizeDelta=new Vector2(0,size.y);root.anchoredPosition=new Vector2(0,pos.y);
            built=true;
        }

        void Collect(RectTransform parent,float width0,int depth)
        {
            int index=containers.FindIndex(c=>c.rect==parent);
            if(index<0)containers.Add((parent,width0,depth,parent.childCount));else containers[index]=(parent,width0,depth,parent.childCount);
            // Rows of numbered siblings ("Navigate 0..3", "Battle Mode 0..2") move as one group,
            // otherwise a tab bar would be pulled apart into left / center / right pieces.
            var groups=new Dictionary<string,Vector2>();
            foreach(Transform child in parent)
            {
                if(child is not RectTransform r||tracked.Contains(r))continue;
                var key=GroupKey(r);if(key==null)continue;
                Span(r,width0,out float a,out float b);
                groups[key]=groups.TryGetValue(key,out var g)?new Vector2(Mathf.Min(g.x,a),Mathf.Max(g.y,b)):new Vector2(a,b);
            }
            foreach(Transform child in parent)
            {
                if(child is not RectTransform rect||!tracked.Add(rect))continue;
                var e=new Entry{rect=rect,width0=width0,aMin0=rect.anchorMin,aMax0=rect.anchorMax};
                Span(rect,width0,out float xMin,out float xMax);
                float w=xMax-xMin;
                var key=GroupKey(rect);
                if(key!=null&&groups.TryGetValue(key,out var span)){xMin=span.x;xMax=span.y;}
                float cx=(xMin+xMax)*.5f;
                bool block=KeepAsBlock.Contains(rect.name);
                if(!block&&w>=width0*.72f)
                {
                    e.dock=Dock.Stretch;entries.Add(e);
                    if(depth<2&&rect.childCount>0)Collect(rect,w,depth+1);
                    continue;
                }
                e.dock=block?Dock.Center:cx<width0*.4f?Dock.Left:cx>width0*.6f?Dock.Right:Dock.Center;
                entries.Add(e);
            }
        }

        // Rect of a child in its parent's original frame (0..width0).
        static void Span(RectTransform rect,float width0,out float xMin,out float xMax)
        {
            xMin=rect.anchorMin.x*width0+rect.offsetMin.x;xMax=rect.anchorMax.x*width0+rect.offsetMax.x;
        }
        static string GroupKey(RectTransform rect)
        {
            var name=rect.name.TrimEnd();int end=name.Length;
            while(end>0&&char.IsDigit(name[end-1]))end--;
            if(end==name.Length||end==0)return null;
            return name.Substring(0,end).TrimEnd()+"|"+Mathf.RoundToInt(rect.rect.height)+"|"+Mathf.RoundToInt(rect.anchorMax.y*1000+rect.offsetMax.y);
        }

        void LateUpdate()
        {
            if(!built){Build();if(!built){enabled=false;return;}}
            // Controllers may add elements after the first pass (lists, toasts): pick them up.
            for(int i=0;i<containers.Count;i++)
            {
                var c=containers[i];
                if(c.rect&&c.rect.childCount!=c.count)Collect(c.rect,c.width0,c.depth);
            }
            float extra=Mathf.Max(0,root.rect.width-1920f);
            foreach(var e in entries)
            {
                if(!e.rect)continue;
                // Every parent is now `extra` wider than when it was measured,
                // with its left edge on the canvas edge.
                float w0=e.width0,w1=w0+extra;
                float shiftMin=e.dock==Dock.Left||e.dock==Dock.Stretch?0:e.dock==Dock.Center?extra*.5f:extra;
                float shiftMax=e.dock==Dock.Stretch?extra:shiftMin;
                var aMin=new Vector2((e.aMin0.x*w0+shiftMin)/w1,e.rect.anchorMin.y);
                var aMax=new Vector2((e.aMax0.x*w0+shiftMax)/w1,e.rect.anchorMax.y);
                if((e.rect.anchorMin-aMin).sqrMagnitude>1e-10f)e.rect.anchorMin=aMin;
                if((e.rect.anchorMax-aMax).sqrMagnitude>1e-10f)e.rect.anchorMax=aMax;
            }
        }
    }
}
