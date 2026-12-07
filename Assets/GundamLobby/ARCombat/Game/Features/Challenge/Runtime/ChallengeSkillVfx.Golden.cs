using UnityEngine;
using UnityEngine.Rendering;
using GundamGame.CombatDemo;
namespace GundamGame.Challenge
{
    public sealed partial class ChallengeSkillVfx
    {
        void GoldenCue(EnemyProfile.Cue cue,int hit)
        {
            Vector3 target=boss.Target.AimPoint,ground=boss.Target.transform.position+Vector3.up*.05f;
            Vector3 palm=boss.rightHand?boss.rightHand.TransformPoint(new Vector3(0,-.09f,-.09f)):boss.fighter.AimPoint;
            Vector3 center=boss.fighter.AimPoint;float warning=boss.FirstHitTime;
            if(cue==EnemyProfile.Cue.Warn)
            {
                Ring(ground,boss.SkillIndex>=2?1.25f:.65f,blue,warning);
                if(boss.SkillIndex==0){Line(palm,target,blue,.012f,warning);Sigil(palm,.22f,6,warning,true,20);}
                if(boss.SkillIndex==1){Sigil(boss.transform.position+Vector3.up*.07f,1.15f,8,1.2f,false,22);Sigil(center,.95f,8,1.15f,true,-30);}
                if(boss.SkillIndex==2){for(int i=0;i<3;i++)Sigil(ground+Vector3.up*(i*.035f),1.35f-i*.18f,6,warning,false,15+i*10);}
                if(boss.SkillIndex==3)
                {
                    Sigil(center+boss.transform.forward*.12f,1.7f,12,warning+.4f,true,25);
                    Sigil(center+boss.transform.forward*.16f,1.1f,8,warning+.4f,true,-45);
                    for(int i=0;i<8;i++){float a=i*Mathf.PI/4;Vector3 p=center+new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*1.8f;Line(p,center,cyan,.018f,warning);}
                }
            }
            if(cue==EnemyProfile.Cue.Fire)
            {
                if(boss.SkillIndex==0)
                {
                    Line(palm,target,cyan,.16f,.22f);Line(palm,target,pale,.04f,.23f);
                    Vector3 dir=(target-palm).normalized;for(int i=0;i<4;i++)Sigil(palm+dir*i*.55f,.25f+i*.08f,6,.25f,true,70,dir);
                }
                else if(boss.SkillIndex==1)
                {
                    Sigil(center,1.3f,8,.65f,true,45);Sigil(boss.transform.position+Vector3.up*.06f,1.7f,8,.6f,false,40);
                    Line(center,target,cyan,.09f,.2f);
                }
                else if(boss.SkillIndex==2)
                {
                    Sigil(ground+Vector3.up*2.8f,1.1f,6,.45f,false,-35);
                    for(int i=0;i<6;i++){float a=i*Mathf.PI/3;Vector3 p=ground+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*.9f;Line(p+Vector3.up*3.2f,p,cyan,.045f,.28f);}
                }
                else
                {
                    Vector3 overhead=ground+Vector3.up*3.3f;Sigil(overhead,1.8f,12,.6f,false,65);Sigil(overhead+Vector3.up*.08f,1.1f,8,.6f,false,-60);
                    for(int i=0;i<7;i++)
                    {
                        float a=i*Mathf.PI*2/7+hit*.45f;Vector3 p=ground+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(i==0?0:.65f);
                        Vector3 top=overhead+new Vector3(Mathf.Sin(a)*.9f,1,Mathf.Cos(a)*.9f);
                        Line(top,Vector3.Lerp(top,p,.4f)+Vector3.right*.22f,cyan,.045f,.24f);Line(Vector3.Lerp(top,p,.4f)+Vector3.right*.22f,p,pale,.06f,.24f);
                    }
                }
            }
            if(cue==EnemyProfile.Cue.Hit)
            {
                Sigil(ground,boss.SkillIndex==3?1.5f:.7f,boss.SkillIndex==3?12:6,.42f,false,50);
                Ring(target,.4f,pale,.2f,true);
                for(int i=0;i<10;i++)Line(target,target+Random.onUnitSphere*(boss.SkillIndex==3?1.1f:.5f),i%2==0?pale:cyan,.022f,.2f);
            }
        }
        void Sigil(Vector3 position,float radius,int petals,float life,bool vertical,float spin,Vector3 normal=default)
        {
            var go=new GameObject("Golden Lotus / energy mandala");go.transform.position=position;
            if(normal.sqrMagnitude>.01f)go.transform.rotation=Quaternion.LookRotation(normal);
            else if(!vertical)go.transform.rotation=Quaternion.Euler(90,0,0);
            else go.transform.rotation=Quaternion.LookRotation(boss.transform.forward);
            void Curve(string name,float r,bool flower,Material material)
            {
                var obj=new GameObject(name);obj.transform.SetParent(go.transform,false);var l=obj.AddComponent<LineRenderer>();l.useWorldSpace=false;l.loop=true;l.positionCount=192;l.sharedMaterial=material;l.startWidth=l.endWidth=flower?.026f:.014f;l.shadowCastingMode=ShadowCastingMode.Off;
                for(int i=0;i<192;i++){float a=i*Mathf.PI*2/192;float d=r*(flower?.78f+.22f*Mathf.Cos(petals*a):1);l.SetPosition(i,new Vector3(Mathf.Cos(a)*d,Mathf.Sin(a)*d,0));}
            }
            Curve("Outer orbit",radius,false,cyan);Curve("Petal engraving",radius,true,pale);Curve("Inner orbit",radius*.58f,false,blue);
            go.AddComponent<ChallengeEnergyMotion>().Configure(life,spin);effects.Add((go,Time.time+life));
        }
    }
}
