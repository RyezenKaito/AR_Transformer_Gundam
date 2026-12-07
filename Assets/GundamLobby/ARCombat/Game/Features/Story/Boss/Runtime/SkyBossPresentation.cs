using System.Collections.Generic;
using GundamGame.CombatDemo;
using UnityEngine;
using UnityEngine.Rendering;

namespace GundamGame.Story.Boss
{
    public sealed class SkyBossPresentation : MonoBehaviour
    {
        public SkyDefenderBoss boss;
        public Transform[] muzzles=System.Array.Empty<Transform>();
        readonly List<Effect> effects=new();
        readonly List<SkyBossFunnel> funnels=new();
        readonly List<Transform> detachedWings=new();
        Material cyan,purple,gold,red;
        static readonly Color Cyan=new(.15f,.85f,1),Purple=new(.7f,.24f,1),Gold=new(1,.7f,.15f),Red=new(1,.2f,.3f);
        sealed class Effect {public GameObject root;public float remaining,total;public bool expand;public float size;}
        void Ensure()
        {
            if(cyan)return;
            Material Make(Color c){var m=new Material(Shader.Find("Universal Render Pipeline/Unlit"));m.color=c;m.SetColor("_BaseColor",c*2);m.SetFloat("_Surface",1);m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);m.SetFloat("_DstBlend",(float)BlendMode.One);m.SetFloat("_ZWrite",0);m.renderQueue=3000;return m;}
            cyan=Make(Cyan);purple=Make(Purple);gold=Make(Gold);red=Make(Red);
        }
        public void Cue(EnemyProfile.Cue cue,float time,int hit)
        {
            Ensure();if(!boss.Target)return;
            var target=boss.Target.AimPoint;var source=Origin(hit);
            if(cue==EnemyProfile.Cue.Warn)
            {
                Ring(boss.Target.transform.position+Vector3.up*.025f,1.2f,red,boss.FirstHitTime);
                Line(source,target,red,.014f,boss.FirstHitTime);
                Ring(boss.fighter.AimPoint,.35f,boss.SkillIndex==3?gold:purple,boss.FirstHitTime,true);
                if(boss.SkillIndex==2)for(int i=0;i<(boss.Overdrive?6:4);i++)
                {
                    float a=(i-2.5f)*.38f;
                    Vector3 point=boss.fighter.AimPoint+boss.transform.right*(Mathf.Sin(a)*2.3f)+Vector3.up*(1.5f+Mathf.Cos(a)*.4f);
                    Ring(point,.16f,purple,2.9f,true);Line(point,target,red,.012f,boss.FirstHitTime+i*.32f);
                    CreateFunnel(i,point);
                }
            }
            if(cue==EnemyProfile.Cue.Guard)
            {Ring(boss.fighter.AimPoint,.95f,gold,2.5f,true);Ring(boss.fighter.AimPoint,1.1f,cyan,2.5f,true);}
            if(cue==EnemyProfile.Cue.Fire)
            {
                if(boss.SkillIndex==2)
                {
                    source=hit<funnels.Count&&funnels[hit]?funnels[hit].transform.position:source;
                }
                if(boss.SkillIndex==1)
                {
                    Line(source,target,purple,.16f,.22f);Line(source+Vector3.up*.4f,target-Vector3.up*.4f,cyan,.06f,.22f);
                }
                else if(boss.SkillIndex==3)Ring(boss.fighter.AimPoint,2, gold,.55f);
                else
                {
                    Line(source,target,boss.SkillIndex==4?purple:cyan,boss.SkillIndex==4?.30f:.085f,.22f);
                    Line(source,target,cyan,.025f,.24f);Ring(source,.18f,gold,.14f,true);
                    if(boss.SkillIndex==4)for(int i=-1;i<=1;i++)Line(source+boss.transform.right*i*.5f,target+boss.transform.right*i*.6f,purple,.10f,.3f);
                }
            }
            if(cue==EnemyProfile.Cue.Hit)
            {
                Ring(target,boss.SkillIndex==4?1.1f:.45f,gold,.28f,true);
                Ring(boss.Target.transform.position+Vector3.up*.04f,boss.SkillIndex==4?2:.8f,purple,.45f);
            }
        }
        Vector3 Origin(int index)=>muzzles.Length>0&&muzzles[index%muzzles.Length]?muzzles[index%muzzles.Length].position:boss.fighter.AimPoint+boss.transform.right*(index%2==0?.4f:-.4f);
        public void ShieldBreak(){Ensure();Ring(boss.fighter.AimPoint,2,cyan,.7f,true);Ring(boss.transform.position,.5f,purple,.6f);}
        public void PhaseBurst(){Ensure();Ring(boss.fighter.AimPoint,2.7f,purple,1,true);Ring(boss.transform.position,3,red,1);}
        public void ClashSpark(Vector3 point){Ensure();Ring(point,.38f,gold,.12f,true);for(int i=0;i<5;i++)Line(point,point+Random.onUnitSphere*.65f,purple,.025f,.12f);}
        public void ClearTransient()
        {
            foreach(var e in effects)if(e.root)Destroy(e.root);effects.Clear();FinishFunnels();
        }
        void CreateFunnel(int index,Vector3 goal)
        {
            if(boss.wings.Length==0)return;
            var wing=boss.wings[index%boss.wings.Length];if(!wing)return;
            var copy=Instantiate(wing.gameObject,wing.position,wing.rotation);
            copy.name="Sky Funnel "+(index+1)+" / 200 HP";copy.transform.localScale=wing.lossyScale;copy.SetActive(true);
            var f=copy.AddComponent<SkyBossFunnel>();f.Initialize(this,wing.position,goal,boss.Target);
            var col=copy.AddComponent<SphereCollider>();col.radius=.4f/Mathf.Max(.001f,copy.transform.lossyScale.x);
            funnels.Add(f);detachedWings.Add(wing);wing.gameObject.SetActive(false);
        }
        public bool FunnelAlive(int index)=>index>=0&&index<funnels.Count&&funnels[index]&&funnels[index].Alive;
        public SkyBossFunnel GetFunnel(int index)=>index>=0&&index<funnels.Count?funnels[index]:null;
        public void FinishFunnels()
        {
            foreach(var f in funnels)if(f)Destroy(f.gameObject);funnels.Clear();
            foreach(var wing in detachedWings)if(wing)wing.gameObject.SetActive(true);detachedWings.Clear();
        }
        public void InterceptFunnel(Vector2 screenPoint,Camera view)
        {
            if(!view)return;
            foreach(var hit in Physics.RaycastAll(view.ScreenPointToRay(screenPoint),100))
                if(hit.collider.TryGetComponent<SkyBossFunnel>(out var funnel)&&funnels.Contains(funnel)){funnel.TakeHit(100);break;}
        }
        public void ImpactFunnel(Vector3 point){Ensure();Ring(point,.5f,gold,.25f,true);}
        public void Line(Vector3 from,Vector3 to,Material material,float width,float lifetime)
        {
            var go=new GameObject("Sky Defender beam");var l=go.AddComponent<LineRenderer>();
            l.sharedMaterial=material;l.positionCount=2;l.SetPositions(new[]{from,to});l.startWidth=width;l.endWidth=width*.6f;l.numCapVertices=4;
            l.shadowCastingMode=ShadowCastingMode.Off;l.receiveShadows=false;effects.Add(new Effect{root=go,total=lifetime,remaining=lifetime});
        }
        void Ring(Vector3 point,float radius,Material material,float life,bool vertical=false)
        {
            var go=new GameObject("Sky Defender energy ring");go.transform.position=point;
            var l=go.AddComponent<LineRenderer>();l.sharedMaterial=material;l.useWorldSpace=false;l.loop=true;l.positionCount=64;l.startWidth=l.endWidth=.025f;
            for(int i=0;i<64;i++){float a=i*Mathf.PI*2/64;l.SetPosition(i,vertical?new Vector3(Mathf.Cos(a),Mathf.Sin(a),0):new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)));}
            l.shadowCastingMode=ShadowCastingMode.Off;l.receiveShadows=false;
            effects.Add(new Effect{root=go,total=life,remaining=life,size=radius,expand=life<1});go.transform.localScale=Vector3.one*radius;
        }
        void Update()
        {
            float dt=boss&&boss.ClashActive?Time.unscaledDeltaTime:Time.deltaTime;
            for(int i=effects.Count-1;i>=0;i--)
            {
                var e=effects[i];e.remaining-=dt;
                if(e.remaining<=0||!e.root){if(e.root)Destroy(e.root);effects.RemoveAt(i);continue;}
                if(e.expand)e.root.transform.localScale=Vector3.one*e.size*Mathf.Lerp(.2f,1.7f,1-e.remaining/e.total);
            }
        }
        void OnDestroy(){ClearTransient();foreach(var m in new[]{cyan,purple,gold,red})if(m)Destroy(m);}
    }
}
