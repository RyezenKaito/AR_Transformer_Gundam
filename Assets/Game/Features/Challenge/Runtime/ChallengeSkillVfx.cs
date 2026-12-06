using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using GundamGame.CombatDemo;

namespace GundamGame.Challenge
{
    public sealed partial class ChallengeSkillVfx:MonoBehaviour
    {
        public ChallengeBossController boss;
        readonly List<(GameObject root,float end)> effects=new();
        Material cyan,pale,blue;
        void Ensure()
        {
            if(cyan)return;
            Material Make(Color c){var m=new Material(Shader.Find("Universal Render Pipeline/Unlit"));m.color=c;return m;}
            bool gold=boss&&boss.definition.visualStyle==ChallengeVisualStyle.GoldenLotus;
            cyan=Make(gold?new Color(1,.68f,.12f):new Color(.08f,.65f,1));pale=Make(gold?new Color(1,.94f,.72f):new Color(.75f,.96f,1));blue=Make(gold?new Color(1,.27f,.035f):new Color(.15f,.25f,1));
            if((int)boss.definition.visualStyle>=2){cyan.color=boss.definition.skills[0].color;pale.color=Color.Lerp(cyan.color,Color.white,.7f);blue.color=Color.Lerp(cyan.color,Color.black,.45f);}
        }
        public void Cue(EnemyProfile.Cue cue,int hit)
        {
            Ensure();if(!boss.Target)return;
            if(boss.definition.visualStyle==ChallengeVisualStyle.GoldenLotus){GoldenCue(cue,hit);return;}
            if((int)boss.definition.visualStyle>=2){PlanetCue(cue,hit);return;}
            Vector3 target=boss.Target.AimPoint;
            Vector3 source=boss.rifleMuzzle?boss.rifleMuzzle.position:boss.fighter.AimPoint;
            if(cue==EnemyProfile.Cue.Warn)
            {
                Ring(boss.Target.transform.position+Vector3.up*.03f,.9f,blue,boss.FirstHitTime);
                Line(source,target,cyan,.012f,boss.FirstHitTime);
                Ring(boss.fighter.AimPoint,.35f,cyan,boss.FirstHitTime,true);
                if(boss.SkillIndex==3)for(int i=0;i<3;i++)Ring(boss.fighter.AimPoint+Vector3.up*i*.18f,.6f+i*.2f,blue,.8f,true);
            }
            if(cue==EnemyProfile.Cue.Fire)
            {
                if(boss.Skill.melee)
                {
                    Vector3 from=boss.bladeBase?boss.bladeBase.position:boss.fighter.AimPoint;
                    Vector3 tip=boss.bladeTip?boss.bladeTip.position:from+Vector3.up;
                    Line(from,tip,pale,.065f,.15f);
                    Vector3 right=boss.transform.right;
                    Line(target-right*.7f+Vector3.up*.4f,target+right*.7f-Vector3.up*.4f,cyan,.08f,.16f);
                    Afterimage();
                }
                else if(boss.SkillIndex==2)
                {
                    source=Vector3.Lerp(boss.rightArm.position,boss.leftArm.position,.5f)+boss.transform.forward*.8f;
                    for(int i=-2;i<=2;i++)Line(source+boss.transform.right*i*.12f,target+boss.transform.right*i*.15f,cyan,.055f,.25f);
                    Ring(source,.55f,pale,.2f,true);
                }
                else{Line(source,target,cyan,.11f,.15f);Line(source,target,pale,.024f,.17f);Ring(source,.18f,pale,.12f,true);}
            }
            if(cue==EnemyProfile.Cue.Hit)
            {
                Ring(target,boss.SkillIndex==3?.8f:.35f,pale,.25f,true);Ring(boss.Target.transform.position+Vector3.up*.04f,boss.SkillIndex==3?1.2f:.55f,cyan,.3f);
                for(int i=0;i<6;i++)Line(target,target+Random.onUnitSphere*(boss.SkillIndex==3?.8f:.4f),cyan,.024f,.18f);
            }
        }
        void Afterimage()
        {
            Ensure();var go=new GameObject("Azure phantom silhouette");go.transform.SetPositionAndRotation(boss.model.position-boss.transform.forward*.25f,boss.model.rotation);
            go.transform.localScale=boss.model.lossyScale;
            foreach(var r in boss.model.GetComponentsInChildren<MeshRenderer>())
            {
                if(!r.enabled||!r.TryGetComponent<MeshFilter>(out var f)||!f.sharedMesh)continue;
                var part=new GameObject("Phantom armor");part.transform.SetParent(go.transform,false);
                part.transform.SetPositionAndRotation(r.transform.position-boss.transform.forward*.25f,r.transform.rotation);part.transform.localScale=r.transform.lossyScale/go.transform.lossyScale.x;
                part.AddComponent<MeshFilter>().sharedMesh=f.sharedMesh;var mr=part.AddComponent<MeshRenderer>();mr.sharedMaterial=blue;mr.shadowCastingMode=ShadowCastingMode.Off;
            }
            effects.Add((go,Time.time+.16f));
        }
        public void ClearTransient(){foreach(var e in effects)if(e.root)Destroy(e.root);effects.Clear();}
        public void PhaseBurst(){Ensure();Ring(boss.fighter.AimPoint,2,cyan,.65f,true);Ring(boss.transform.position,2.5f,blue,.5f);}
        public void ClashSpark(Vector3 point){Ensure();for(int i=0;i<7;i++)Line(point,point+Random.onUnitSphere*.4f,i%2==0?pale:cyan,.02f,.1f);}
        public void Line(Vector3 from,Vector3 to,Material mat,float width,float life)
        {
            var go=new GameObject("Challenge energy beam");var l=go.AddComponent<LineRenderer>();l.positionCount=2;l.SetPositions(new[]{from,to});l.sharedMaterial=mat;l.startWidth=width;l.endWidth=width*.6f;l.numCapVertices=4;l.shadowCastingMode=ShadowCastingMode.Off;
            effects.Add((go,Time.time+life));
        }
        void Ring(Vector3 point,float radius,Material mat,float life,bool vertical=false)
        {
            var go=new GameObject("Challenge energy ring");go.transform.position=point;var l=go.AddComponent<LineRenderer>();l.useWorldSpace=false;l.sharedMaterial=mat;l.loop=true;l.positionCount=64;l.startWidth=l.endWidth=.025f;l.shadowCastingMode=ShadowCastingMode.Off;
            for(int i=0;i<64;i++){float a=i*Mathf.PI*2/64;l.SetPosition(i,vertical?new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*radius:new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*radius);}
            effects.Add((go,Time.time+life));
        }
        void Update(){for(int i=effects.Count-1;i>=0;i--)if(!effects[i].root||Time.time>=effects[i].end){if(effects[i].root)Destroy(effects[i].root);effects.RemoveAt(i);}}
        void OnDestroy(){DisposePlanet();ClearTransient();foreach(var m in new[]{cyan,pale,blue})if(m)Destroy(m);}
    }
}
