using UnityEngine;
using UnityEngine.UI;

namespace GundamGame.Combat.Rhythm
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RhythmHitGraphic : MaskableGraphic
    {
        float started=-100;
        RhythmJudgment judgment;
        bool animating;
        public void Play(RhythmJudgment value)
        {
            judgment=value;started=Time.unscaledTime;animating=true;
            color=value==RhythmJudgment.Perfect?new Color(1,.74f,.28f):value==RhythmJudgment.Great?new Color(.2f,.95f,1):Color.white;
            SetVerticesDirty();
        }
        public void Tick()
        {if(!animating)return;SetVerticesDirty();if(Time.unscaledTime-started>.32f)animating=false;}
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();float t=(Time.unscaledTime-started)/.32f;if(t<0||t>1)return;
            Rect r=rectTransform.rect;float radius=Mathf.Min(r.width,r.height)*(.22f+.66f*t);
            Color c=color;c.a=1-t;
            void Line(Vector2 a,Vector2 b,float width,Color tint)
            {
                Vector2 n=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f;int start=mesh.currentVertCount;
                mesh.AddVert(a-n,tint,Vector2.zero);mesh.AddVert(a+n,tint,Vector2.zero);mesh.AddVert(b+n,tint,Vector2.zero);mesh.AddVert(b-n,tint,Vector2.zero);
                mesh.AddTriangle(start,start+1,start+2);mesh.AddTriangle(start,start+2,start+3);
            }
            int rings=judgment==RhythmJudgment.Perfect?2:1;
            for(int ring=0;ring<rings;ring++)for(int i=0;i<40;i++)
            {
                float a=i*Mathf.PI/20,b=(i+1)*Mathf.PI/20,rad=radius*(ring==0?1:.68f);
                Line(r.center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*rad,r.center+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*rad,2.5f,c);
            }
            if(judgment==RhythmJudgment.Perfect)for(int i=0;i<10;i++)
            {
                float a=i*Mathf.PI/5+.2f;Vector2 direction=new(Mathf.Cos(a),Mathf.Sin(a));
                Line(r.center+direction*radius*.8f,r.center+direction*radius*(1.4f-t*.3f),2,c);
            }
        }
    }
}
