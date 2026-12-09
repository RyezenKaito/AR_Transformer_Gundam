using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GundamGame.CombatDemo
{
    public sealed class ExtremeSkillEffects : MonoBehaviour
    {
        sealed class Stroke
        {
            public LineRenderer line;
            public Vector3[] points=new Vector3[97];
            public Vector3 center,right,up,normal;
            public Color tint;
            public float radius,width,age,life,phase;
            public bool ring,held;
        }
        readonly List<Stroke> strokes=new();
        readonly bool[] punched=new bool[3];
        Material material;
        float clock;
        public int PunchRingCount { get; private set; }
        public Vector3 LastPunchCenter { get; private set; }
        public Vector3 LastPunchNormal { get; private set; }
        static readonly Color Cyan=new(.12f,.95f,1), Violet=new(.69f,.30f,1), Gold=new(1,.69f,.24f);

        public void Initialize()
        {
            material=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")){name="EXA additive energy"};
            material.SetFloat("_Surface",1);material.SetFloat("_Blend",2);
            material.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend",(float)BlendMode.One);material.SetFloat("_ZWrite",0);
            material.SetOverrideTag("RenderType","Transparent");material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue=(int)RenderQueue.Transparent;
            for(int i=0;i<110;i++)
            {
                var go=new GameObject("EXA energy ribbon "+i);go.transform.SetParent(transform,false);
                var line=go.AddComponent<LineRenderer>();line.sharedMaterial=material;line.enabled=false;
                line.useWorldSpace=true;line.numCapVertices=3;line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;
                strokes.Add(new Stroke{line=line});
            }

        }

        Stroke Acquire(Color tint,float width,float life)
        {
            var item=strokes.Find(s=>!s.line.enabled);
            if(item==null)return null;
            item.tint=tint;item.width=width;item.age=0;item.life=life;item.held=false;item.ring=false;
            item.line.enabled=true;item.line.startColor=item.line.endColor=tint;
            item.line.startWidth=item.line.endWidth=width;
            return item;
        }

        void Ring(Vector3 center,Vector3 normal,float radius,Color tint,float width,float life,bool held=false,float phase=0)
        {
            var s=Acquire(tint,width,life);if(s==null)return;
            s.center=center;s.normal=normal.normalized;
            s.right=Vector3.Cross(s.normal,Mathf.Abs(Vector3.Dot(s.normal,Vector3.up))>.95f?Vector3.right:Vector3.up).normalized;
            s.up=Vector3.Cross(s.normal,s.right).normalized;
            s.radius=radius;s.phase=phase;s.ring=true;s.held=held;
            s.line.positionCount=s.points.Length;
            UpdateRing(s);
        }

        void UpdateRing(Stroke s)
        {
            float expansion=s.held?1:1+s.age/s.life*.65f;
            float breathing=1+.035f*Mathf.Sin(s.age*18+s.phase);
            for(int i=0;i<s.points.Length;i++)
            {
                float angle=i/(float)(s.points.Length-1)*Mathf.PI*2;
                float wobble=1+.035f*Mathf.Sin(angle*7-s.age*24+s.phase)+.018f*Mathf.Sin(angle*13+s.age*19);
                s.points[i]=s.center+(s.right*Mathf.Cos(angle)+s.up*Mathf.Sin(angle))*s.radius*wobble*breathing*expansion+
                    s.normal*Mathf.Sin(angle*5+s.age*21)*.018f;
            }
            s.line.SetPositions(s.points);
        }

        public void Beam(Vector3 from,Vector3 to,Color tint,float width=.085f,float life=.24f)
        {
            var halo=Acquire(tint*1.5f,width,life);
            if(halo!=null){halo.line.positionCount=2;halo.line.SetPosition(0,from);halo.line.SetPosition(1,to);}
            var core=Acquire(new Color(1,.95f,.88f),width*.27f,life*.8f);
            if(core!=null){core.line.positionCount=2;core.line.SetPosition(0,from);core.line.SetPosition(1,to);}
        }

        public void Punch(int index,Vector3 fist,Vector3 direction)
        {
            if(index<0 || index>=3 || punched[index])return;
            punched[index]=true;PunchRingCount++;
            Vector3 center=fist+direction.normalized*.16f;
            LastPunchCenter=center;LastPunchNormal=direction.normalized;
            Color tint=index==1?Violet:Cyan;
            Ring(center,direction,.29f,tint*1.8f,.035f,6,true,index*1.7f);
            Ring(center+direction*.035f,direction,.22f,Color.white,.012f,6,true,index*1.7f);
            Ring(center,direction,.12f,tint,.075f,.42f);
            Ring(center-direction*.04f,direction,.38f,tint,.018f,.55f);
            Vector3 side=Vector3.Cross(direction,Vector3.up).normalized;
            for(int i=0;i<8;i++)
            {
                float angle=i*Mathf.PI*.25f;
                Vector3 radial=side*Mathf.Cos(angle)+Vector3.up*Mathf.Sin(angle);
                Beam(center+radial*.32f,center+radial*.47f,tint,.015f,.21f);
            }
        }

        public void ChargeRing(Vector3 center,Vector3 normal)
        {
            Ring(center,normal,.28f,Cyan,.025f,.3f);
        }

        public void DischargeRings()
        {
            foreach(var s in strokes)
            {
                if(s.held){s.held=false;s.age=0;s.life=.4f;}
                else s.line.enabled=false;
            }
        }

        public void Crossfire(Vector3 left,Vector3 right,Vector3 aim)
        {
            Ring(left,aim-left,.28f,Cyan,.04f,.45f);
            Ring(right,aim-right,.28f,Violet,.04f,.45f);
            Beam(left,aim,Cyan,.13f,.38f);Beam(right,aim,Violet,.13f,.38f);
        }

        public void HandVolley(Vector3 left,Vector3 right,Vector3[] targets)
        {
            DischargeRings();
            Vector3 center=(left+right)*.5f;
            foreach(var target in targets)
            {
                Vector3 direction=(target-center).normalized;
                Beam(center+direction*.08f,target,Cyan,.19f,.62f);
            }
            if(targets.Length>0)
            {
                Vector3 normal=targets[targets.Length/2]-center;
                Ring(left,normal,.23f,Cyan,.035f,.45f);
                Ring(right,normal,.23f,Violet,.035f,.45f);
            }
        }

        public int CrossedLasers(Vector3[] origins,Vector3[] targets)
        {
            int count=0;
            var purple=new Color(.66f,.08f,1);
            int beams=Mathf.Min(origins.Length,targets.Length);
            for(int first=0;first<beams;first++)
            {
                for(int second=first+1;second<beams;second++)
                {
                    Vector3 nearFirst=Vector3.Lerp(origins[first],targets[first],.25f);
                    Vector3 farFirst=Vector3.Lerp(origins[first],targets[first],.91f);
                    Vector3 nearSecond=Vector3.Lerp(origins[second],targets[second],.25f);
                    Vector3 farSecond=Vector3.Lerp(origins[second],targets[second],.91f);
                    Beam(nearFirst,farSecond,purple,.075f,.62f);
                    Beam(nearSecond,farFirst,purple,.075f,.62f);
                    count+=2;
                }
            }
            return count;
        }

        public void Gather(Vector3 center,float power)
        {
            if(power<=0)return;
            Ring(center,Vector3.forward,.12f+.2f*power,Gold,.03f,.09f);
            for(int i=0;i<6;i++)
            {
                float a=clock*6+i*Mathf.PI/3;
                Vector3 from=center+new Vector3(Mathf.Cos(a),Mathf.Sin(a),Mathf.Sin(a*2)*.3f)*(.55f+.25f*power);
                Beam(from,Vector3.Lerp(from,center,.45f),i%2==0?Cyan:Gold,.015f,.08f);
            }
        }

        public void Guard(Vector3 center,Vector3 forward)
        {
            Ring(center,forward,.68f,Cyan,.05f,1.1f);
            Ring(center+forward*.04f,forward,.58f,Color.white,.015f,1);
            Ring(center,forward,.76f,Cyan,.025f,.75f);
            for(int i=0;i<6;i++)
            {
                float a=i*Mathf.PI/3,b=(i+1)*Mathf.PI/3;
                Vector3 right=Vector3.Cross(Vector3.up,forward).normalized;
                Beam(center+(right*Mathf.Cos(a)+Vector3.up*Mathf.Sin(a))*.66f,
                    center+(right*Mathf.Cos(b)+Vector3.up*Mathf.Sin(b))*.66f,Cyan,.022f,.8f);
            }
        }

        public void Tick(float dt)
        {
            clock+=dt;
            foreach(var s in strokes)
            {
                if(!s.line.enabled)continue;
                s.age+=dt;
                if(!s.held && s.age>=s.life){s.line.enabled=false;continue;}
                float alpha=s.held?.7f+.3f*Mathf.Sin(s.age*18+s.phase):1-s.age/s.life;
                var color=s.tint;color.a*=alpha;
                s.line.startColor=s.line.endColor=color;
                s.line.startWidth=s.line.endWidth=s.width*(s.held?1+.10f*Mathf.Sin(s.age*23):Mathf.Max(.08f,alpha));
                if(s.ring)UpdateRing(s);
            }
        }

        public void Clear()
        {
            foreach(var s in strokes)s.line.enabled=false;
            System.Array.Clear(punched,0,3);
            PunchRingCount=0;
        }
        void OnDestroy(){if(material)Destroy(material);}
    }
}
