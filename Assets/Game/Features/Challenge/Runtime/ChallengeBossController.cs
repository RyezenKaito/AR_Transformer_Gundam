using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using GundamGame.CombatDemo;

namespace GundamGame.Challenge
{
    public sealed partial class ChallengeBossController:MonoBehaviour
    {
        public ChallengeBossDefinition definition;
        public DemoFighter fighter;
        public EnemyProfile profile;
        public Transform model,rightArm,leftArm,torso,rightLeg,leftLeg,rifleMuzzle,bladeBase,bladeTip;
        public GameObject saber;
        public Transform rightHand,leftHand,rightElbow,leftElbow,clashGrip;
        public bool HeavyActive=>heavyTarget&&heavyDelta>0;
        DemoFighter heavyTarget;
        int heavyDelta;
        public Transform[] AnimatedJoints=>new[]{rightArm,leftArm,torso,rightLeg,leftLeg,rightElbow,leftElbow,rightHand,leftHand,backpack,rightFoot,leftFoot}.Where(t=>t).Distinct().ToArray();
        public DeepBossAIController ai;
        public ChallengeSkillVfx presentation;
        public CharacterBattlePackage Package {get;private set;}
        public DemoFighter Target {get;private set;}
        public int Burst {get;private set;}=2;
        public int SkillIndex {get;private set;}
        public int LastAction {get;private set;}=-1;
        public int CompletedTurns {get;private set;}
        public int LastBurstDrain {get;private set;}
        public int ClashCount {get;private set;}
        public bool ClashActive {get;private set;}
        public bool PlayerUltimateActive {get;set;}
        public bool HasSpeedBuff=>speedBuff;
        public bool HasCombatBuff=>speedBuff||DefenseGuard;
        public int EffectiveAttack=>Mathf.RoundToInt(fighter.attack*(actionRunning&&Skill.attackScale>0?Skill.attackScale:1));
        public int PlayerBurst=>Package?(Package.unicorn?Package.unicorn.Burst:Package.rouge?Package.rouge.Burst:Package.extreme?Package.extreme.Burst:0):0;
        public EnemyProfile.Move ActiveMove=>move;
        public float FirstHitTime=>Skill.hitTimes[0];
        public float Duration=>Skill.duration;
        public ChallengeSkill Skill=>definition.skills[SkillIndex];
        public Quaternion ModelFacingRotation=>modelRest;
        public float DodgeRate=>Rate(BattleReactionResult.Dodge);
        public float ParryRate=>Rate(BattleReactionResult.FullBlock)+Rate(BattleReactionResult.HalfBlock);
        public string LastDecision=>Skill.name+" / BURST "+Burst+" / "+ai.Source;
        public bool NativeAuditionBound;
        /// <summary>Campaign rule: skip the "Ultimate below 50%" trigger; the lethal hit opens the clash instead.</summary>
        public bool ClashOnLethal;
        /// <summary>HP fraction the boss recovers when the player loses a lethal clash.</summary>
        public float LethalClashRecovery=.25f;
        public event Action ClashRequested;
        public static event Action<int, string> BossSkillStarted;
        readonly Queue<BattleReactionResult> reactions=new();
        Coroutine remoteReplayRoutine;
        EnemyProfile.Move move;
        AnimationEvent[] events;
        int cursor,hits;
        bool actionRunning,speedBuff,buffAdded,baking;
        Vector3 home,modelHome;
        Quaternion homeRotation,modelRest;
        Transform[] joints;
        Quaternion[] jointRest;
        public void Bind(CharacterBattlePackage package)
        {
            Package=package;
            if(package.unicorn)package.unicorn.ReactionResolved+=OnReaction;
            else if(package.rouge)package.rouge.ReactionResolved+=OnReaction;
            else if(package.extreme)package.extreme.ReactionResolved+=OnReaction;
        }
        void Awake()
        {
            CapturePose();ai=GetComponent<DeepBossAIController>();presentation=GetComponent<ChallengeSkillVfx>();
            ai.policy=definition.policy;presentation.boss=this;ResetBoss();
        }
        void CapturePose()
        {
            home=transform.localPosition;homeRotation=transform.localRotation;modelHome=model.localPosition;modelRest=model.localRotation;
            CaptureEquipment();joints=AnimatedJoints;jointRest=Array.ConvertAll(joints,j=>j?j.localRotation:Quaternion.identity);
        }
#if UNITY_EDITOR
        public void PreparePoseBake(DemoFighter target){CapturePose();Target=target;baking=true;}
#endif
        void OnReaction(BattleReactionResult value){reactions.Enqueue(value);while(reactions.Count>3)reactions.Dequeue();}
        float Rate(BattleReactionResult result)=>reactions.Count==0?0:reactions.Count(r=>r==result)/(float)reactions.Count;
        public void ResetBoss(){ClearDefenseGuard();ClearHeavy();Burst=2;SkillIndex=0;CompletedTurns=0;LastAction=-1;LastBurstDrain=0;ClashActive=PlayerUltimateActive=speedBuff=actionRunning=false;fighter.speed=definition.speed;FinishAction(false);}
        public void SetBurstForTest(int value){Burst=Mathf.Clamp(value,0,5);}
        public void Observe(float dt){}
        public Func<DemoFighter,int,int> DecisionOverride;
        public void Begin(DemoFighter target)
        {
            Target=target;ClearDefenseGuard();
            if(speedBuff){speedBuff=false;fighter.speed=definition.speed;}
            int selected=DecisionOverride!=null?DecisionOverride(target,Burst):-1;BeginSkill(selected>=0?selected:ai.Choose(this));
        }
        public void BeginSkill(int index,bool spend=true)
        {
            SkillIndex=DeepBossAIController.Affordable(index,Burst)||!spend?Mathf.Clamp(index,0,3):0;
            if(spend)Burst-=Skill.burstCost;
            cursor=hits=0;buffAdded=false;breakBurstGranted=false;LastBurstDrain=0;actionRunning=true;
            if(saber)saber.SetActive(Skill.melee);
            move=profile.moves[SkillIndex];
            move.hits=Skill.hitTimes.Length;move.damage=Mathf.RoundToInt(Skill.TotalMultiplier*EffectiveAttack);
            events=Skill.animation.events.OrderBy(e=>e.time).ThenBy(e=>e.intParameter).ToArray();
            if(spend)BossSkillStarted?.Invoke(SkillIndex,Skill.name);
        }

        /// <summary>
        /// Replays this Boss's 100% authentic skill animation and ChallengeSkillVfx
        /// targeting a teammate's 3D Ally Gundam in Online Challenge Co-op.
        /// </summary>
        public void PlayRemoteVisualSkill(int skillIndex, DemoFighter remoteTarget)
        {
            if(!remoteTarget || !fighter || !fighter.IsAlive || ClashActive) return;
            if(remoteReplayRoutine != null) { StopCoroutine(remoteReplayRoutine); remoteReplayRoutine = null; }
            remoteReplayRoutine = StartCoroutine(RemoteVisualSkillRoutine(skillIndex, remoteTarget));
        }

        System.Collections.IEnumerator RemoteVisualSkillRoutine(int skillIndex, DemoFighter remoteTarget)
        {
            Target = remoteTarget;
            BeginSkill(skillIndex, spend: false);
            buffAdded = true; // Server syncs Boss vitals authoritatively; visual replay only
            float elapsed = 0f;
            float dur = Mathf.Max(0.25f, Duration);
            while(elapsed < dur && fighter && fighter.IsAlive && !ClashActive)
            {
                Evaluate(elapsed, _ => { });
                elapsed += Time.deltaTime;
                yield return null;
            }
            FinishAction(false);
            remoteReplayRoutine = null;
        }
        public void Evaluate(float time,Action<EnemyProfile.Cue> dispatch)
        {
            if(ClashActive)return;
            while(cursor<events.Length&&events[cursor].time<=time+.00001f)
            {
                var e=events[cursor++];var cue=(EnemyProfile.Cue)e.intParameter;Pose(e.time);
                if(!buffAdded&&(cue==EnemyProfile.Cue.Hit||cue==EnemyProfile.Cue.Warn&&Skill.restoreArmorOnWarn))
                {
                    buffAdded=true;
                    if(Skill.restoreArmor>0)fighter.RestoreArmor(Skill.restoreArmor);
                    if(Skill.defenseBuff>0){DefenseGuard=true;fighter.defense=definition.defense+Skill.defenseBuff;}
                    if(Skill.speedBuff!=0){speedBuff=true;fighter.speed=definition.speed+Skill.speedBuff;}
                }
                presentation.Cue(cue,hits);
                dispatch(cue);if(cue==EnemyProfile.Cue.Hit)hits++;
            }
            Pose(time);
        }
        public int ResolveHit(DemoFighter target,int index,float contact,int effectiveDefense)
        {
            index=Mathf.Clamp(index,0,Skill.hitMultipliers.Length-1);
            float share=Skill.hitMultipliers[index]/Mathf.Max(.001f,Skill.TotalMultiplier);
            float oldArmor=target.Armor;
            float raw=EffectiveAttack*Skill.hitMultipliers[index]*100f/(100+effectiveDefense);
            float armor=(.5f*EffectiveAttack*Skill.armorAttackScale+.5f*fighter.breakDamage*Skill.armorBreakScale)*share;
            int dealt=target.ReceivePreciseCombatHit(raw,armor,contact,0);
            if(contact>0&&Skill.drainBurst>0&&index==0)
            {
                LastBurstDrain=Package.unicorn?Package.unicorn.DrainBurst(Skill.drainBurst):Package.rouge?Package.rouge.DrainBurst(Skill.drainBurst):Package.extreme?Package.extreme.DrainBurst(Skill.drainBurst):0;
            }
            if(contact>0&&Skill.speedDebuff>0&&index==0)ApplyHeavy(target,Skill.speedDebuff);
            if(contact>0&&oldArmor>0&&target.Armor<=0&&!breakBurstGranted&&Skill.burstOnArmorBreak>0){Burst=Mathf.Min(5,Burst+Skill.burstOnArmorBreak);breakBurstGranted=true;}
            return dealt;
        }
        public void ApplyHeavy(DemoFighter target,int amount)
        {
            ClearHeavy();heavyTarget=target;int before=target.speed;
            target.speed=Mathf.Max(1,before-amount);heavyDelta=before-target.speed;
            RefreshInitiative(target,before);
        }
        void RefreshInitiative(DemoFighter target,int before)
        {
            if(!Package)return;
            if(Package.extreme)Package.extreme.RefreshTurnSpeed(target,before);
            else if(Package.unicorn)Package.unicorn.RefreshTurnSpeed(target,before);
            else if(Package.rouge)Package.rouge.RefreshTurnSpeed(target,before);
        }
        public void CompletePlayerTurn(){ClearHeavy();}
        public void ClearHeavy()
        {
            if(heavyTarget&&heavyDelta>0){int before=heavyTarget.speed;heavyTarget.speed+=heavyDelta;RefreshInitiative(heavyTarget,before);}
            heavyTarget=null;heavyDelta=0;
        }
        public int Receive(float hp,float armor,float scale,int floor,bool minimum)
        {
            if(ClashActive||!fighter.IsAlive)return 0;
            scale=Mathf.Clamp01(scale);float oldArmor=fighter.Armor;
            float after=fighter.InfiniteArmorForTest?oldArmor:Mathf.Max(0,oldArmor-Mathf.Max(0,armor)*scale);
            float protection=oldArmor>0?.5f:1;
            int damage=Mathf.Max(0,Mathf.RoundToInt(hp*protection*scale));
            if(minimum&&hp>0&&scale>0)damage=Mathf.Max(1,damage);
            bool broken=oldArmor>0&&after<=0;
            // Challenge intentionally triggers on ANY connected Full Burst hit below half, not just a lethal hit.
            // Only freeze the boss for a clash when something actually runs it (otherwise the boss became invulnerable).
            bool clashReady=ClashRequested!=null&&!NativeAuditionBound&&!GundamGame.Administration.BattleDebugSession.BlockExecutionAuto&&scale>0;
            // Campaign rule: any skill deals damage; the hit that would kill the boss opens the finisher instead.
            if(ClashOnLethal&&clashReady&&!fighter.InfiniteHealthForTest&&damage>=fighter.Health-Mathf.Max(floor,fighter.MinimumHealthForTest)&&floor<=0&&fighter.MinimumHealthForTest<=0)
            {
                fighter.ApplyBossVitals(1,after,Mathf.Max(0,fighter.Health-1),broken);
                ClashActive=true;ClashCount++;ClashRequested?.Invoke();return 0;
            }
            if(!ClashOnLethal&&clashReady&&PlayerUltimateActive&&fighter.Health<fighter.maxHealth*.5f)
            {
                int held=Mathf.Max(1,fighter.Health-damage);fighter.ApplyBossVitals(held,after,Mathf.Min(damage,fighter.Health-1),broken);
                ClashActive=true;ClashCount++;ClashRequested?.Invoke();return 0;
            }
            int dealt=fighter.InfiniteHealthForTest?0:Mathf.Min(damage,Mathf.Max(0,fighter.Health-Mathf.Max(floor,fighter.MinimumHealthForTest)));
            fighter.ApplyBossVitals(fighter.Health-dealt,after,dealt,broken);return dealt;
        }
        public void ResolveClash(bool won)
        {
            if(!ClashActive)return;ClashActive=false;PlayerUltimateActive=false;
            float heal=ClashOnLethal?LethalClashRecovery:.1f;
            fighter.ApplyBossVitals(won?0:Mathf.Min(fighter.maxHealth,fighter.Health+Mathf.RoundToInt(fighter.maxHealth*heal)),won?0:fighter.maxArmor,0,false);
        }
        public void Pose(float time)
        {
            if(!model||!Target)return;
            float recovery=Mathf.SmoothStep(0,1,Mathf.InverseLerp(Duration-Skill.recovery,Duration,time));
            float charge=Mathf.SmoothStep(0,1,time/Mathf.Max(.1f,FirstHitTime));
            float swing=0;
            foreach(float t in Skill.hitTimes)swing+=Mathf.Sin(Mathf.PI*Mathf.Clamp01((time-t+.18f)/.38f));
            Vector3 worldHome=transform.parent?transform.parent.TransformPoint(home):home;
            Vector3 dir=Vector3.ProjectOnPlane(Target.transform.position-worldHome,Vector3.up).normalized;
            float dash=Skill.dash?Mathf.SmoothStep(0,1,Mathf.InverseLerp(Mathf.Max(.15f,Skill.dashStartTime),Skill.hitTimes[Mathf.Clamp(Skill.dashImpactIndex,0,Skill.hitTimes.Length-1)]-.08f,time))*(1-recovery):0;
            float distance=Mathf.Max(0,Vector3.Distance(worldHome,Target.transform.position)-1.45f);
            var offset=dir*distance*dash+Vector3.up*(SkillIndex==3?.25f:.03f)*Mathf.Sin(charge*Mathf.PI)*(1-recovery);
            transform.position=worldHome+offset;
            transform.rotation=Quaternion.Slerp(Quaternion.LookRotation(dir.sqrMagnitude>.01f?dir:transform.forward),transform.parent?transform.parent.rotation*homeRotation:homeRotation,recovery);
            model.SetLocalPositionAndRotation(modelHome,modelRest*Quaternion.Euler(Skill.dash?8*dash:0,0,0));
            for(int i=0;i<joints.Length;i++)if(joints[i])joints[i].localRotation=jointRest[i];
            float afterLast=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(Skill.hitTimes[^1]+.18f,Skill.hitTimes[^1]+.48f,time));
            if(leftArm)leftArm.localRotation*=Quaternion.Euler((Skill.melee?35*charge:85*charge)*(1-recovery),0,SkillIndex==2?-15*charge*(1-recovery):0);
            if(rightArm)rightArm.localRotation*=Quaternion.Euler((Skill.melee?(135*charge-95*swing)*afterLast:SkillIndex==2?80*charge:28*charge)*(1-recovery),0,0);
            if(torso)torso.localRotation*=Quaternion.Euler(0,(Skill.melee?32*swing:5*charge)*(1-recovery),0);
            if(rightLeg)rightLeg.localRotation*=Quaternion.Euler(-12*dash,0,0);
            if(leftLeg)leftLeg.localRotation*=Quaternion.Euler(12*dash,0,0);
            if(definition.visualStyle==ChallengeVisualStyle.GoldenLotus)PoseLotus(time,charge,recovery,swing);
            if((int)definition.visualStyle>=2)PosePlanet(time,charge,recovery,swing);
            if(!baking&&Skill.animation)Skill.animation.SampleAnimation(model.gameObject,time);
            PoseEquipment(time,recovery);
        }
        void PoseLotus(float time,float charge,float recovery,float swing)
        {
            float hold=1-recovery;
            void Rotate(Transform joint,Vector3 angles){if(!joint)return;int i=Array.IndexOf(joints,joint);joint.localRotation=jointRest[i]*Quaternion.Euler(angles*hold);}
            if(SkillIndex==0)
            {
                Rotate(rightArm,new Vector3(72*charge+18*swing,0,-8*charge));Rotate(leftArm,new Vector3(35*charge,0,8*charge));
                Rotate(rightElbow,new Vector3(65*charge*(1-swing),0,0));Rotate(leftElbow,new Vector3(55*charge,0,0));
                Rotate(torso,new Vector3(3*swing,-16*charge+24*swing,0));
            }
            else if(SkillIndex==1)
            {
                float spread=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.6f,1.1f,time));
                Rotate(rightArm,new Vector3(45*charge,0,(-18+48*spread)*charge));Rotate(leftArm,new Vector3(45*charge,0,(18-48*spread)*charge));
                Rotate(rightElbow,new Vector3(95*charge,0,0));Rotate(leftElbow,new Vector3(95*charge,0,0));
                Rotate(torso,new Vector3(0,0,0));
            }
            else if(SkillIndex==2)
            {
                Rotate(rightArm,new Vector3(150*charge-80*swing,0,-12*charge));Rotate(leftArm,new Vector3(150*charge-80*swing,0,12*charge));
                Rotate(rightElbow,new Vector3(20*charge,0,0));Rotate(leftElbow,new Vector3(20*charge,0,0));Rotate(torso,new Vector3(14*swing,0,0));
            }
            else
            {
                Rotate(rightArm,new Vector3(110*charge+38*swing,0,42*charge));Rotate(leftArm,new Vector3(110*charge+38*swing,0,-42*charge));
                Rotate(rightElbow,new Vector3(35*charge,0,0));Rotate(leftElbow,new Vector3(35*charge,0,0));Rotate(torso,new Vector3(-4*charge,0,0));
                model.localPosition=modelHome+Vector3.up*.65f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(time/Duration));
            }
            Rotate(rightHand,new Vector3(8*charge,0,15*charge));Rotate(leftHand,new Vector3(8*charge,0,-15*charge));
        }
        public void FinishAction(bool grant=true)
        {
            if(grant&&actionRunning){Burst=Mathf.Min(5,Burst+1+(SkillIndex==0?1:0));CompletedTurns++;LastAction=SkillIndex;}
            actionRunning=false;transform.SetLocalPositionAndRotation(home,homeRotation);
            if(saber)saber.SetActive(false);RestoreEquipment();
            if(model)model.SetLocalPositionAndRotation(modelHome,modelRest);
            if(joints!=null)for(int i=0;i<joints.Length;i++)if(joints[i])joints[i].localRotation=jointRest[i];
        }
        void Update()
        {
            if (actionRunning || ClashActive || baking || !model || !fighter || !fighter.IsAlive) return;
            float t = Time.time;
            float bob = Mathf.Sin(t * 2.0f) * 0.16f;
            float pitch = Mathf.Sin(t * 1.45f) * 2.4f;
            float yaw = Mathf.Sin(t * 0.95f) * 3.2f;
            float roll = Mathf.Cos(t * 1.35f) * 1.9f;
            model.SetLocalPositionAndRotation(modelHome + new Vector3(0f, bob, 0f), modelRest * Quaternion.Euler(pitch, yaw, roll));
            if (joints != null && jointRest != null)
            {
                float breath = Mathf.Sin(t * 2.0f);
                for (int i = 0; i < joints.Length; i++)
                {
                    if (!joints[i]) continue;
                    if (joints[i] == rightArm) joints[i].localRotation = jointRest[i] * Quaternion.Euler(breath * 4f, 0f, -breath * 3f);
                    else if (joints[i] == leftArm) joints[i].localRotation = jointRest[i] * Quaternion.Euler(breath * 4f, 0f, breath * 3f);
                    else if (joints[i] == torso) joints[i].localRotation = jointRest[i] * Quaternion.Euler(breath * 1.6f, 0f, 0f);
                }
            }
        }
        void OnDestroy(){ClearDefenseGuard();ClearHeavy();if(!Package)return;if(Package.unicorn)Package.unicorn.ReactionResolved-=OnReaction;else if(Package.rouge)Package.rouge.ReactionResolved-=OnReaction;else if(Package.extreme)Package.extreme.ReactionResolved-=OnReaction;}
    }
}
