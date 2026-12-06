using UnityEngine;
using UnityEngine.UI;

namespace GundamGame.Combat.Rhythm
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RhythmArrowGraphic : MaskableGraphic
    {
        [Range(0,3)] public int lane;
        public bool hollow,trail;
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();Rect rect=rectTransform.rect;
            float r=Mathf.Min(rect.width,rect.height)*.44f;
            if(r<=0)return;
            Vector2[] outline={new(0,.82f),new(.80f,.02f),new(.30f,.02f),new(.30f,-.78f),new(-.30f,-.78f),new(-.30f,.02f),new(-.80f,.02f)};
            float angle=(lane==0?90:lane==1?180:lane==2?0:-90)*Mathf.Deg2Rad;
            Vector2 Point(Vector2 p)=>rect.center+new Vector2(p.x*Mathf.Cos(angle)-p.y*Mathf.Sin(angle),p.x*Mathf.Sin(angle)+p.y*Mathf.Cos(angle))*r;
            if(trail&&!hollow)
            {
                int s=mesh.currentVertCount;Color fade=new(color.r,color.g,color.b,0);
                mesh.AddVert(rect.center+new Vector2(-r*.4f,r*.3f),new Color(color.r,color.g,color.b,.28f),Vector2.zero);
                mesh.AddVert(rect.center+new Vector2(r*.4f,r*.3f),new Color(color.r,color.g,color.b,.28f),Vector2.zero);
                mesh.AddVert(rect.center+new Vector2(r*.15f,r*3.1f),fade,Vector2.zero);
                mesh.AddVert(rect.center+new Vector2(-r*.15f,r*3.1f),fade,Vector2.zero);
                mesh.AddTriangle(s,s+1,s+2);mesh.AddTriangle(s,s+2,s+3);
            }
            if(!hollow)
            {
                int s=mesh.currentVertCount;
                foreach(var p in new[]{new Vector2(-.80f,.02f),new Vector2(.80f,.02f),new Vector2(0,.82f)})mesh.AddVert(Point(p),color,Vector2.zero);
                mesh.AddTriangle(s,s+1,s+2);s=mesh.currentVertCount;
                foreach(var p in new[]{new Vector2(-.30f,-.78f),new Vector2(.30f,-.78f),new Vector2(.30f,.02f),new Vector2(-.30f,.02f)})mesh.AddVert(Point(p),color,Vector2.zero);
                mesh.AddTriangle(s,s+1,s+2);mesh.AddTriangle(s,s+2,s+3);
            }
            for(int i=0;i<outline.Length;i++)Line(mesh,Point(outline[i]),Point(outline[(i+1)%outline.Length]),hollow?color:Color.Lerp(color,Color.white,.58f),hollow?2.5f:1.6f);
        }
        static void Line(VertexHelper mesh,Vector2 a,Vector2 b,Color tint,float width)
        {
            var n=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f;int s=mesh.currentVertCount;
            mesh.AddVert(a-n,tint,Vector2.zero);mesh.AddVert(a+n,tint,Vector2.zero);
            mesh.AddVert(b+n,tint,Vector2.zero);mesh.AddVert(b-n,tint,Vector2.zero);
            mesh.AddTriangle(s,s+1,s+2);mesh.AddTriangle(s,s+2,s+3);
        }
    }
}
