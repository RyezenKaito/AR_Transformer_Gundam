using System;
using System.Collections.Generic;
using GundamGame.CombatDemo;
using UnityEngine;

namespace GundamGame.Story.Boss
{
    /// <summary>Turn-driven boss. Timeline events are dispatched at the exact authored pose, including skipped frames.</summary>
    public sealed class SkyDefenderBoss : MonoBehaviour
    {
        public SkyDefenderSettings settings;
        public DemoFighter fighter;
        public EnemyProfile profile;
        public Transform model,rightArm,leftArm,torso;
        public Transform[] wings=Array.Empty<Transform>();
        public SkyBossPresentation presentation;
        public bool PlayerUltimateActive {get;set;}
        public bool Overdrive {get;private set;}
        public bool ClashActive {get;private set;}
        public int ClashCount {get;private set;}
        public int SkillIndex {get;private set;}
        public float Poise {get;private set;}
        public float StunnedUntil {get;private set;}
        public float LockoutUntil {get;private set;}
        public string LastDecision {get;private set;}="ADAPTIVE UTILITY";
        public EnemyProfile.Move ActiveMove => move;
        public float Duration => bakingPose?poseBakeDuration:move.timeline?move.timeline.length:3;
        public float FirstHitTime {get;private set;}
        public DemoFighter Target {get;private set;}
        public bool Guarding => guarding;
        public Quaternion ModelFacingRotation=>modelRotation;
        public bool CastingUltimate => actionRunning && SkillIndex==4;
        public int LastHitDamage {get;set;}
        public event Action<bool> ClashResolved;
        public bool NativeAuditionBound;
        public event Action ClashRequested;
        public readonly float[] stateVector=new float[20];
        public readonly float[] learnedBias=new float[5];
        EnemyProfile.Move move;
        AnimationEvent[] events=Array.Empty<AnimationEvent>();
        readonly int[] cooldown=new int[5];
        int cursor,completed,hits,damageBefore;
        Vector3 home,modelHome;
        Quaternion homeRotation,modelRotation,rightRest,leftRest,torsoRest;
        Quaternion[] wingRest;
        float guardAbsorbed,guardUntil,lockoutClock,observedTime,defended,attacks,decisionTime;
        float[] chosenFeatures=new float[20];
        readonly float[,] weights=new float[5,20];
        bool guarding,actionRunning,interrupted,staggerNextAction;
        bool bakingPose;
        float poseBakeDuration;
        CharacterBattlePackage package;
        BossDepthSensor depth;
        void Awake()
        {
            CacheRestPose();
            if(!presentation)presentation=gameObject.AddComponent<SkyBossPresentation>();presentation.boss=this;
            depth=gameObject.AddComponent<BossDepthSensor>();depth.simulationMask=settings.fallbackDepthLayerMask;if(package)depth.view=package.battleCamera;
            ResetBoss();
        }
        void CacheRestPose()
        {
            home=transform.localPosition;homeRotation=transform.localRotation;
            modelHome=model.localPosition;modelRotation=model.localRotation;
            if(rightArm)rightRest=rightArm.localRotation;if(leftArm)leftRest=leftArm.localRotation;if(torso)torsoRest=torso.localRotation;
            wingRest=Array.ConvertAll(wings,w=>w?w.localRotation:Quaternion.identity);
        }
#if UNITY_EDITOR
        public void PreparePoseBake(DemoFighter target){CacheRestPose();Target=target;bakingPose=true;}
#endif
        public void Bind(CharacterBattlePackage battle)
        {
            package=battle;if(depth)depth.view=package.battleCamera;
            if(package.unicorn)package.unicorn.ReactionResolved+=OnReaction;
            if(package.extreme)package.extreme.ReactionResolved+=OnReaction;
            if(package.rouge)package.rouge.ReactionResolved+=OnReaction;
            if(package.extreme)package.extreme.ReactionResolved+=OnReaction;
        }
        void OnReaction(BattleReactionResult result){if(result!=BattleReactionResult.Hit)defended++;}
        void Update()
        {
            if (actionRunning || ClashActive || bakingPose || !model || !fighter || !fighter.IsAlive) return;
            float t = Time.time;
            float bob = Mathf.Sin(t * 1.9f) * 0.16f;
            model.SetLocalPositionAndRotation(modelHome + new Vector3(0f, bob, 0f),
                modelRotation * Quaternion.Euler(Mathf.Sin(t * 1.3f) * 2.2f, Mathf.Sin(t * 0.85f) * 3f, Mathf.Cos(t * 1.2f) * 1.8f));
            if (wings != null && wingRest != null)
            {
                float flutter = Mathf.Sin(t * 2.4f) * 4.5f;
                for (int i = 0; i < wings.Length && i < wingRest.Length; i++)
                    if (wings[i]) wings[i].localRotation = wingRest[i] * Quaternion.Euler(0f, (i % 2 == 0 ? 1f : -1f) * flutter, 0f);
            }
        }
        void OnDestroy()
        {
            if(!package)return;
            if(package.unicorn)package.unicorn.ReactionResolved-=OnReaction;
            if(package.extreme)package.extreme.ReactionResolved-=OnReaction;
            if(package.rouge)package.rouge.ReactionResolved-=OnReaction;
            if(package.extreme)package.extreme.ReactionResolved-=OnReaction;
        }
        public void ResetBoss()
        {
            Overdrive=ClashActive=guarding=actionRunning=staggerNextAction=false;PlayerUltimateActive=false;
            Poise=settings.poise;StunnedUntil=LockoutUntil=lockoutClock=guardAbsorbed=0;
            fighter.speed=settings.speed;
            Array.Clear(cooldown,0,5);FinishAction(false);
        }
        public void Observe(float dt)
        {
            if(ClashActive)return;
            observedTime+=dt;lockoutClock+=dt;
            if(guarding&&!actionRunning&&observedTime>=guardUntil)
            {guarding=false;if(guardAbsorbed<settings.guardThreshold)fighter.RestoreArmor(settings.maxShield*.1f);}
            if(fighter.Health<settings.maxHP*.5f&&!Overdrive)EnterOverdrive();
        }
        public Func<DemoFighter,int[],bool,int> DecisionOverride;
        public void Begin(DemoFighter target)
        {
            Target=target;guarding=false;guardAbsorbed=0;cursor=hits=0;interrupted=false;damageBefore=target.Health;
            for(int i=0;i<5;i++)cooldown[i]=Mathf.Max(0,cooldown[i]-1);
            for(int i=0;i<9;i++)stateVector[i]=Mathf.Clamp01(depth.grid[i]/20);
            stateVector[9]=Mathf.Clamp01(Vector3.Distance(target.transform.position,transform.position)/10);
            stateVector[10]=Mathf.Clamp(target.transform.position.y-transform.position.y,-2,2)/2;
            // Turn-based equivalents of the plan's continuous movement telemetry.
            stateVector[11]=0;stateVector[12]=stateVector[9];stateVector[13]=1;
            stateVector[14]=defended/Mathf.Max(1,completed);stateVector[15]=attacks/Mathf.Max(1,observedTime);
            stateVector[16]=package&&(package.unicorn?package.unicorn.Burst:package.rouge?package.rouge.Burst:package.extreme?package.extreme.Burst:0)>=5?1:0;
            stateVector[17]=fighter.Health/(float)settings.maxHP;stateVector[18]=fighter.Armor/settings.maxShield;stateVector[19]=Overdrive?1:0;
            SkillIndex=0;float best=float.NegativeInfinity;
            for(int i=0;i<5;i++)
            {
                if(cooldown[i]>0 || (i==4&&!Overdrive))continue;
                float score=(i==0?.45f:i==1?.55f:i==2?.62f:i==3?.30f:1.25f)+learnedBias[i];
                if(i==3)score+=(1-stateVector[18])*.65f+stateVector[16]*.3f;
                if(i==2 && depth.grid[4]<3)score+=.5f;
                for(int j=0;j<20;j++)score+=weights[i,j]*stateVector[j];
                if(score>best){best=score;SkillIndex=i;}
            }
            if(Time.unscaledTime<StunnedUntil)SkillIndex=0;
            if(DecisionOverride!=null){int chosen=DecisionOverride(target,cooldown,Overdrive);if(chosen>=0)SkillIndex=Mathf.Clamp(chosen,0,4);}
            BeginSkill(SkillIndex);
            if(staggerNextAction)
            {
                staggerNextAction=false;move.hits=0;move.label="SHIELD BREAK // STAGGERED";
                events=Array.FindAll(events,e=>e.intParameter!=(int)EnemyProfile.Cue.Hit&&e.intParameter!=(int)EnemyProfile.Cue.Fire&&e.intParameter!=(int)EnemyProfile.Cue.Guard);
                LastDecision=move.label;
            }
        }
        public void BeginSkill(int index)
        {
            SkillIndex=Mathf.Clamp(index,0,4);move=profile.moves[SkillIndex];
            poseBakeDuration=move.timeline?move.timeline.length:3;
            if(Overdrive && SkillIndex==0)move.hits=5;
            if(Overdrive && SkillIndex==2)move.hits=6;
            float perHit=SkillIndex==0?180:SkillIndex==2?140:move.damage/(float)Mathf.Max(1,move.hits);
            move.damage=Mathf.RoundToInt(perHit*move.hits*settings.incomingDamageScale);
            events=move.timeline.events;
            var list=new List<AnimationEvent>();
            foreach(var e in events)if(e.intParameter!=(int)EnemyProfile.Cue.Hit && e.intParameter!=(int)EnemyProfile.Cue.Fire)list.Add(e);
            FirstHitTime=move.telegraph;
            for(int i=0;i<move.hits;i++)
            {
                float t=FirstHitTime+i*(SkillIndex==2?.32f:SkillIndex==0?.16f:.24f);
                list.Add(new AnimationEvent{time=t-.025f,intParameter=(int)EnemyProfile.Cue.Fire});
                list.Add(new AnimationEvent{time=t,intParameter=(int)EnemyProfile.Cue.Hit});
            }
            list.Sort((a,b)=>a.time.CompareTo(b.time));events=list.ToArray();
            Array.Copy(stateVector,chosenFeatures,20);cursor=hits=0;
            cooldown[SkillIndex]=Mathf.RoundToInt(move.cooldownTurns*(Overdrive?.75f:1))+1;actionRunning=true;decisionTime=Time.unscaledTime;
            LastDecision=move.label+" / "+(Overdrive?"OVERDRIVE":"PHASE 1");
        }
        public void Evaluate(float time,Action<EnemyProfile.Cue> dispatch)
        {
            if(ClashActive)return;
            while(cursor<events.Length&&events[cursor].time<=time+.00001f)
            {
                var e=events[cursor++];var cue=(EnemyProfile.Cue)e.intParameter;Pose(e.time);
                if(cue==EnemyProfile.Cue.Guard){guarding=true;guardUntil=observedTime+Duration-e.time+2.5f;}
                if((cue==EnemyProfile.Cue.Hit||cue==EnemyProfile.Cue.Fire) && (interrupted||(SkillIndex==3&&guardAbsorbed<settings.guardThreshold)))continue;
                if(SkillIndex==2&&(cue==EnemyProfile.Cue.Hit||cue==EnemyProfile.Cue.Fire)&&!presentation.FunnelAlive(hits))
                {if(cue==EnemyProfile.Cue.Hit)hits++;continue;}
                presentation.Cue(cue,time,hits);
                if(cue==EnemyProfile.Cue.Hit)hits++;
                dispatch(cue);
            }
            Pose(time);
        }
        public void Pose(float t)
        {
            if(!model||!Target)return;
            float recover=Mathf.SmoothStep(0,1,Mathf.InverseLerp(Duration-move.recovery,Duration,t));
            float charge=Mathf.SmoothStep(0,1,t/Mathf.Max(.1f,FirstHitTime));
            float strike=Mathf.Sin(Mathf.PI*Mathf.Clamp01((t-FirstHitTime+.18f)/.44f));
            Vector3 dir=Vector3.ProjectOnPlane(Target.transform.position-transform.position,Vector3.up).normalized;
            var parent=transform.parent;
            Vector3 baseWorld=parent?parent.TransformPoint(home):home;
            Vector3 offset=Vector3.up*(.18f+Mathf.Sin(t*2.3f)*.05f);
            if(SkillIndex==1)offset+=dir*Mathf.Min(5,Vector3.Distance(baseWorld,Target.transform.position)-1.6f)*strike;
            if(SkillIndex==4)offset+=Vector3.up*1.5f*charge;
            transform.localPosition=home+(parent?parent.InverseTransformVector(offset):offset)*(1-recover);
            transform.rotation=Quaternion.Slerp(Quaternion.LookRotation(dir.sqrMagnitude>.01f?dir:transform.forward),parent?parent.rotation*homeRotation:homeRotation,recover);
            model.SetLocalPositionAndRotation(modelHome,modelRotation*Quaternion.Euler(SkillIndex==1?18*strike*(1-recover):0,0,0));
            // The source model faces -Z: positive shoulder X raises the palms toward its front.
            float arm=SkillIndex==3?48*charge:SkillIndex==4?85*charge:SkillIndex==1?95*strike:75*charge;
            if(rightArm)rightArm.localRotation=rightRest*Quaternion.Euler(arm*(1-recover),0,SkillIndex==4?-22*charge*(1-recover):0);
            if(leftArm)leftArm.localRotation=leftRest*Quaternion.Euler(arm*(1-recover),0,SkillIndex==4?22*charge*(1-recover):0);
            if(torso)torso.localRotation=torsoRest*Quaternion.Euler(0,SkillIndex==1?35*strike*(1-recover):0,0);
            for(int i=0;i<wings.Length;i++)if(wings[i])wings[i].localRotation=wingRest[i]*Quaternion.Euler(0,(i%2==0?1:-1)*(SkillIndex==3?32:SkillIndex==2?20:8)*charge*(1-recover),0);
            if(!bakingPose&&move.timeline)move.timeline.SampleAnimation(model.gameObject,t);
        }
        public int Receive(float hp,float armor,float scale,int floor,bool minimum)
        {
            if(ClashActive||!fighter.IsAlive)return 0;
            attacks++;
            float guard=guarding?1-settings.guardReduction:1;
            float raw=Mathf.Max(0,hp)*settings.playerDamageScale*Mathf.Clamp01(scale);
            float shieldDamage=Mathf.Max(0,armor)*settings.playerDamageScale*Mathf.Clamp01(scale);
            if(guarding){guardAbsorbed+=raw;raw*=guard;shieldDamage*=guard;}
            if(guarding&&guardAbsorbed>=settings.guardThreshold&&Target)
            {
                guarding=false;presentation.PhaseBurst();
                Target.ReceiveCombatHit(Mathf.RoundToInt(350*settings.incomingDamageScale),60);
            }
            float oldArmor=fighter.Armor;
            float effective=BossDamageRules.Project(raw,shieldDamage,oldArmor,Overdrive?settings.phaseTwoReduction:settings.phaseOneReduction,
                Time.unscaledTime<StunnedUntil?1+settings.brokenDamageBonus:1,out float shield);
            bool broke=oldArmor>0&&shield<=0;
            if(broke){StunnedUntil=Time.unscaledTime+settings.breakStunSeconds;staggerNextAction=true;presentation.ShieldBreak();}
            if(shield<=0)
            {
                Poise=Mathf.Max(0,Poise-shieldDamage);
                if(Poise<=0){StunnedUntil=Time.unscaledTime+settings.breakStunSeconds;staggerNextAction=true;interrupted=CastingUltimate;Poise=Overdrive?settings.overdrivePoise:settings.poise;}
            }
            int damage=Mathf.Max(0,Mathf.RoundToInt(effective));
            // Match Challenge: a connected Full Burst below half opens the execution.
            // The threshold is checked before this hit, so exactly 50% is not eligible.
            if(!NativeAuditionBound&&!GundamGame.Administration.BattleDebugSession.BlockExecutionAuto&&PlayerUltimateActive&&fighter.Health<settings.maxHP*.5f&&raw>0&&scale>0&&lockoutClock>=LockoutUntil)
            {
                int held=Mathf.Max(1,fighter.Health-damage);
                fighter.ApplyBossVitals(held,shield,Mathf.Min(damage,fighter.Health-1),broke);
                ClashActive=true;ClashCount++;ClashRequested?.Invoke();return 0;
            }
            int dealt=fighter.InfiniteHealthForTest?0:Mathf.Min(damage,Mathf.Max(0,fighter.Health-Mathf.Max(floor,fighter.MinimumHealthForTest)));
            fighter.ApplyBossVitals(fighter.Health-dealt,fighter.InfiniteArmorForTest?oldArmor:shield,dealt,broke);
            if(!Overdrive&&fighter.Health<settings.maxHP*.5f)EnterOverdrive();
            return dealt;
        }
        public void ResolveClash(bool won)
        {
            if(!ClashActive)return;
            ClashActive=false;PlayerUltimateActive=false;
            fighter.ApplyBossVitals(won?0:Mathf.Min(settings.maxHP,fighter.Health+Mathf.RoundToInt(settings.maxHP*.1f)),won?0:settings.maxShield,0,false);
            if(!won){Overdrive=true;LockoutUntil=lockoutClock+settings.clashLockout;presentation.PhaseBurst();}
            ClashResolved?.Invoke(won);
        }
        void EnterOverdrive(){Overdrive=true;fighter.speed=Mathf.Min(160,settings.speed+16);Poise=settings.overdrivePoise;presentation.PhaseBurst();}
        public void FinishAction(bool learn=true)
        {
            if(learn&&actionRunning&&Target)
            {
                float reward=Target.Health<damageBefore?1:-.5f;
                if(Time.unscaledTime<StunnedUntil)reward-=.8f;
                float error=reward-learnedBias[SkillIndex];learnedBias[SkillIndex]=Mathf.Clamp(learnedBias[SkillIndex]+settings.learningRate*error,-.5f,.5f);
                for(int j=0;j<20;j++)weights[SkillIndex,j]=Mathf.Clamp(weights[SkillIndex,j]+settings.learningRate*error*chosenFeatures[j]/20,-.2f,.2f);
                completed++;
            }
            actionRunning=false;
            if(presentation)presentation.FinishFunnels();
            transform.SetLocalPositionAndRotation(home,homeRotation);
            if(model)model.SetLocalPositionAndRotation(modelHome,modelRotation);
            if(rightArm)rightArm.localRotation=rightRest;if(leftArm)leftArm.localRotation=leftRest;if(torso)torso.localRotation=torsoRest;
            if(wingRest!=null)for(int i=0;i<wings.Length;i++)if(wings[i])wings[i].localRotation=wingRest[i];
        }
        public string DepthSource=>depth?depth.Source:"UNAVAILABLE";
        public int PredictDamage(float hp,float armor,float shield,int health,int floor,out float shieldAfter)
        {
            float guard=guarding?1-settings.guardReduction:1;
            float value=BossDamageRules.Project(hp*settings.playerDamageScale*guard,armor*settings.playerDamageScale*guard,shield,
                Overdrive?settings.phaseTwoReduction:settings.phaseOneReduction,Time.unscaledTime<StunnedUntil?1+settings.brokenDamageBonus:1,out shieldAfter);
            return Mathf.Min(Mathf.Max(0,health-floor),Mathf.Max(0,Mathf.RoundToInt(value)));
        }
    }
}
