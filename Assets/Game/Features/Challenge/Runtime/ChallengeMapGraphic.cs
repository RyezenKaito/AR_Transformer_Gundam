using UnityEngine;
using UnityEngine.UI;

namespace GundamGame.Challenge
{
    // Batched star field and orbital route; no per-star GameObjects or real-time blur.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ChallengeMapGraphic : MaskableGraphic
    {
        public enum Kind { Space, Route, SelectionRing }
        public Kind kind;
        public static readonly Vector2[] Nodes =
        { new(.095f,.31f), new(.28f,.57f), new(.49f,.69f), new(.70f,.57f), new(.905f,.31f) };
        public void Refresh() => SetVerticesDirty();
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); Rect r = rectTransform.rect;
            if (r.width <= 0 || r.height <= 0) return;
            if (kind == Kind.Space)
            {
                Glow(vh,r,new(.28f,.55f),.55f,new(.025f,.13f,.20f,.7f));
                Glow(vh,r,new(.63f,.76f),.27f,new(.08f,.10f,.23f,.35f));
                var random = new System.Random(1206);
                for (int i=0;i<240;i++)
                {
                    Vector2 p=At(r,new((float)random.NextDouble(),(float)random.NextDouble()));
                    float size=i%13==0?1.9f:.65f;
                    Quad(vh,p,new(size,size),new(.63f,.82f,1,(float)random.NextDouble()*.55f+.10f));
                }
                for(int i=1;i<22;i++) Line(vh,At(r,new(i/22f,0)),At(r,new(i/22f,1)),new(.20f,.5f,.65f,.045f),.8f);
                for(int i=1;i<13;i++) Line(vh,At(r,new(0,i/13f)),At(r,new(1,i/13f)),new(.20f,.5f,.65f,.045f),.8f);
                Arc(vh,r,new(.29f,.43f),.70f,.67f,0,360,new(.2f,.65f,.8f,.08f),1);
                Arc(vh,r,new(.29f,.43f),.52f,.46f,0,360,new(.2f,.65f,.8f,.10f),1);
            }
            else if(kind==Kind.Route)
            {
                Arc(vh,r,new(.5f,-.52f),.60f,1.30f,25,155,new(.30f,.65f,.8f,.09f),1);
                for(int n=0;n<4;n++)
                {
                    Vector2 a=Nodes[n],b=Nodes[n+1],previous=At(r,a);
                    for(int i=1;i<=40;i++)
                    {
                        float t=i/40f;Vector2 uv=Vector2.Lerp(a,b,t);uv.y+=Mathf.Sin(t*Mathf.PI)*.028f;
                        Vector2 next=At(r,uv);
                        bool cleared=ChallengeProgress.Cleared(n);
                        Color c=cleared?new(.29f,.79f,.90f,.6f):new(.29f,.65f,.78f,.40f);
                        if(cleared||i%4<2)
                        {Line(vh,previous,next,new(c.r,c.g,c.b,c.a*.13f),8);Line(vh,previous,next,c,1.8f);}
                        previous=next;
                    }
                }
            }
            else
            {
                for(int i=0;i<4;i++)Arc(vh,r,new(.5f,.5f),.465f,.465f,i*90+7,i*90+73,color,2);
                Arc(vh,r,new(.5f,.5f),.42f,.42f,0,360,new(color.r,color.g,color.b,.16f),1);
            }
        }
        static Vector2 At(Rect r,Vector2 uv)=>r.position+Vector2.Scale(r.size,uv);
        static void Quad(VertexHelper v,Vector2 p,Vector2 half,Color c)
        {
            int s=v.currentVertCount;v.AddVert(p-half,c,Vector2.zero);v.AddVert(p+new Vector2(-half.x,half.y),c,Vector2.zero);
            v.AddVert(p+half,c,Vector2.zero);v.AddVert(p+new Vector2(half.x,-half.y),c,Vector2.zero);
            v.AddTriangle(s,s+1,s+2);v.AddTriangle(s,s+2,s+3);
        }
        static void Line(VertexHelper v,Vector2 a,Vector2 b,Color c,float width)
        {
            Vector2 norm=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f;int s=v.currentVertCount;
            v.AddVert(a-norm,c,Vector2.zero);v.AddVert(a+norm,c,Vector2.zero);v.AddVert(b+norm,c,Vector2.zero);v.AddVert(b-norm,c,Vector2.zero);
            v.AddTriangle(s,s+1,s+2);v.AddTriangle(s,s+2,s+3);
        }
        static void Arc(VertexHelper v,Rect r,Vector2 center,float rx,float ry,float from,float to,Color c,float width)
        {
            Vector2 previous=At(r,center+new Vector2(Mathf.Cos(from*Mathf.Deg2Rad)*rx,Mathf.Sin(from*Mathf.Deg2Rad)*ry));
            for(int i=1;i<=160;i++)
            {
                float a=Mathf.Lerp(from,to,i/160f)*Mathf.Deg2Rad;
                Vector2 p=At(r,center+new Vector2(Mathf.Cos(a)*rx,Mathf.Sin(a)*ry));Line(v,previous,p,c,width);previous=p;
            }
        }
        static void Glow(VertexHelper v,Rect r,Vector2 center,float radius,Color c)
        {
            int s=v.currentVertCount;v.AddVert(At(r,center),c,Vector2.zero);
            for(int i=0;i<=80;i++)
            {float a=i*Mathf.PI*2/80;v.AddVert(At(r,center+new Vector2(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius*1.6f)),new Color(c.r,c.g,c.b,0),Vector2.zero);}
            for(int i=0;i<80;i++)v.AddTriangle(s,s+i+1,s+i+2);
        }
    }
}
