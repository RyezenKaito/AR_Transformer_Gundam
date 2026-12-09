using System.Linq;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine;
using GundamLobby;
using GundamGame.Unicorn;

namespace GundamGame.CombatDemo
{
    public sealed class ExtremeBattle : MonoBehaviour
    {
        public GameObject modelPrefab;
        public Texture2D[] icons;
        public MechaBattleHUD hudPrefab;
        public RougeHudArt hudArt;
        public ExtremeBattleHud Hud { get; private set; }
        public DemoFighter Target => target;
        public DemoFighter Acting => actor;
        public int SelectedSkill { get; private set; }
        public int GuardTurns => guardTurns;
        public bool IsCasting => casting;
        public bool EnemiesFrozen { get; private set; }
        public string Notice { get; private set; } = "SELECT TARGET AND SKILL";
        public bool IsStoryBattle { get; set; }
        public event System.Action<BattleReactionResult> ReactionResolved;
        public System.Func<DemoFighter, bool> BeforeEnemyTurnIntercept;
        public bool Incoming => actor && actor!=Player && (activeEnemyBrain==null || activeEnemyBrain.Move.hits>0);
        public bool CanDefend => Incoming && !reacted && !casting && !enemyAttacking;
        public float WindupDuration => activeEnemyBrain ? Mathf.Max(.2f, activeEnemyBrain.FirstHitTime) : 1.1f;
        public float IncomingProgress => Mathf.Clamp01(elapsed/WindupDuration);
        public float IncomingRemaining => Mathf.Max(0,WindupDuration-elapsed);
        public string IncomingMove => activeEnemyBrain ? activeEnemyBrain.Move.label : (actor ? actor.displayName+" ATTACK" : "");
        public bool CanExecute => Ready && !Paused && Burst>=Profile.skills[SelectedSkill].burstCost;
        EnemyBrain activeEnemyBrain;
        int enemyHits;
        bool enemyAttacking, enemyReactionSent;
        float enemyReactionScale = 1f;
        bool enemyDodged;
        RougeArenaCamera orbit;
        CombatTestScene testScene;
        bool wasPaused;
        public CharacterCombatProfile Profile { get; private set; }
        public DemoFighter[] Enemies { get; private set; }
        public DemoFighter Player { get; private set; }
        public Camera View { get; private set; }
        public int Burst { get; private set; } = 2;
        public DemoFighter MarkedTarget => locked;
        public bool Cinematic => casting && skill == 3;
        public bool Ready => !casting && actor == Player && Player && Player.IsAlive && Enemies.Any(e => e.IsAlive);
        public bool Paused { get; set; }
        readonly RougeTurnOrder turns = new();
        LobbyPreviewAnimation motion;
        UnicornCombatEffects fx;
        DemoFighter actor, target, locked;
        int skill, nextCue, lockTurns, guardTurns, baselineDefense;
        AnimationEvent[] animationCues=System.Array.Empty<AnimationEvent>();
        readonly HashSet<int> resolvedCues=new();
        ExtremeSkillEffects energy;
        Transform leftHand,rightHand;
        Quaternion visualRestRotation;
        float cameraFov;
        public int SkillCompletions { get; private set; }
        public int LastUltimatePunches { get; private set; }
        public int LastOpeningBeamCount { get; private set; }
        public int LastSkyBeamCount { get; private set; }
        public int LastCrossLaserCount { get; private set; }
        public int LastSkyCrossLaserCount { get; private set; }
        public bool LastCrossfireHandsForward { get; private set; }
        public ExtremeSkillEffects Energy => energy;
        float elapsed, duration, reaction;
        bool casting, reacted;
        AnimationClip idle;
        Vector3 cameraHome;
        Quaternion cameraRotation;
        static readonly Color Cyan = new(.12f,.94f,1f), Violet = new(.7f,.38f,1f);


        public void Configure(CharacterCombatProfile profile, DemoFighter[] enemies)
        {
            Profile = profile;
            Enemies = enemies;
            var slot = new GameObject("EXA ON");
            slot.transform.SetParent(transform,false);
            slot.transform.localPosition = new Vector3(0,0,-2.4f);
            var model = Instantiate(modelPrefab,slot.transform);
            motion = model.GetComponent<LobbyPreviewAnimation>();
            idle = motion.clip;
            var renders = model.GetComponentsInChildren<Renderer>(true);
            var bounds = renders[0].bounds;
            foreach(var renderer in renders) bounds.Encapsulate(renderer.bounds);
            float scale = 2f / Mathf.Max(.01f,bounds.size.y);
            model.transform.localScale *= scale;
            model.transform.position += (slot.transform.position - new Vector3(bounds.center.x,bounds.min.y,bounds.center.z))*scale;
            model.transform.RotateAround(slot.transform.position,Vector3.up,180);
            visualRestRotation=model.transform.localRotation;
            var bones=model.GetComponentInChildren<SkinnedMeshRenderer>().bones;
            leftHand=bones[16];rightHand=bones[38];
            var receiver=motion.rig.gameObject.AddComponent<ExtremeAnimationEvents>();
            receiver.owner=this;
            Player = slot.AddComponent<DemoFighter>();
            Player.visual = model.transform;
            Player.height = 2;
            Player.lowerImportedArmsAtRest = false;
            Player.maxHealth = profile.maxHealth;
            Player.maxArmor = profile.maxArmor;
            Player.attack = profile.attack;
            Player.breakDamage = profile.breakDamage;
            Player.defense = baselineDefense = profile.defense;
            Player.speed = profile.speed;
            Player.displayName = profile.displayName;
            Player.ResetFighter();
            foreach(var enemy in enemies) enemy.ResetFighter();
            target = enemies[0];
            var cameraObject = new GameObject("EXA Battle Camera");
            cameraObject.transform.SetParent(transform,false);
            View = cameraObject.AddComponent<Camera>();
            View.clearFlags = CameraClearFlags.SolidColor;
            View.backgroundColor = new Color(.035f,.065f,.10f);
            View.fieldOfView = 47;
            cameraObject.AddComponent<AudioListener>();
            orbit=cameraObject.AddComponent<RougeArenaCamera>();
            orbit.arenaRoot=transform;
            orbit.pivot=new Vector3(0,.75f,.12f);
            orbit.minimumDistance=5;
            orbit.maximumDistance=22;
            View.transform.position = transform.TransformPoint(new Vector3(5,3.1f,-6.8f));
            View.transform.LookAt(transform.TransformPoint(Vector3.up));
            orbit.Initialize();
            cameraHome = View.transform.position;
            cameraRotation = View.transform.rotation;
            fx = gameObject.AddComponent<UnicornCombatEffects>();
            fx.Initialize(model);
            energy=gameObject.AddComponent<ExtremeSkillEffects>();
            energy.Initialize();
            turns.Reset(Player,enemies);
            Advance();
        }

        void Start()
        {
            testScene=GetComponentInParent<CombatTestScene>();
            if(!IsStoryBattle) Hud=ExtremeBattleHud.Create(this,hudPrefab,hudArt);
        }

        public void SetBurst(int value) => Burst = Mathf.Clamp(value, 0, CharacterCombatProfile.MaximumBurst);
        public int DrainBurst(int amount) { int spent = Mathf.Min(Burst, Mathf.Max(0, amount)); Burst -= spent; return spent; }
        public void RefreshTurnSpeed(DemoFighter fighter, int previousSpeed) => turns.SpeedChanged(fighter, previousSpeed);
        public void ResumeAfterExternalDomain() => Advance();

        public void ConfigureStoryCamera(Vector3 focus, Vector2 pitchYaw, float distance, bool freeOrbit, float farClip, float fov)
        {
            IsStoryBattle = true;
            if (!View) return;
            View.clearFlags = CameraClearFlags.Skybox;
            View.farClipPlane = Mathf.Max(160f, farClip);
            if (fov > 1f) { View.fieldOfView = fov; cameraFov = fov; }
            Vector3 position = focus + Quaternion.Euler(pitchYaw.x, pitchYaw.y, 0f) * Vector3.back * distance;
            SetCameraHome(position, Quaternion.LookRotation(focus - position));
            if (orbit)
            {
                orbit.arenaRoot = transform;
                orbit.pivot = transform.InverseTransformPoint(focus);
                orbit.minimumDistance = 3.5f;
                orbit.maximumDistance = 40f;
                orbit.minimumPitch = freeOrbit ? -80f : 2f;
                orbit.maximumPitch = freeOrbit ? 85f : 75f;
                orbit.SyncFromTransform();
            }
        }

        public void PreviewTurns(List<DemoFighter> output,int count)
        {
            if(!EnemiesFrozen){turns.Preview(output,count,actor);return;}
            output.Clear();
            if(Player.IsAlive)for(int i=0;i<count;i++)output.Add(Player);
        }

        public void SelectSkill(int index)
        {
            if(!Ready || Paused || index<0 || index>=4)return;
            SelectedSkill=index;
        }

        public void SelectTarget(int index)
        {
            if(!Ready || Paused || index<0 || index>=Enemies.Length || !Enemies[index].IsAlive)return;
            target=Enemies[index];
        }

        public bool ExecuteSelected() => Cast(SelectedSkill);

        public void ChargeForTest() => Burst=5;

        public void SetEnemiesFrozen(bool value)
        {
            if(EnemiesFrozen==value)return;
            EnemiesFrozen=value;
            if(value && actor && actor!=Player)
            {
                actor.RestorePose();
                fx.Clear();
                Advance();
            }
        }

        public void ResetBattle()
        {
            if(!Player)return;
            fx.Clear();energy.Clear();
            casting=false;
            locked=null;lockTurns=0;guardTurns=0;nextCue=0;
            resolvedCues.Clear();animationCues=System.Array.Empty<AnimationEvent>();
            SkillCompletions=0;LastUltimatePunches=0;
            Burst=2;SelectedSkill=0;
            Player.defense=baselineDefense;
            Player.ResetFighter();
            foreach(var enemy in Enemies)enemy.ResetFighter();
            target=Enemies[0];
            motion.PlayCombatClip(idle,false);
            Player.visual.localRotation=visualRestRotation;
            RestoreCamera();
            turns.Reset(Player,Enemies);
            Advance();
        }

        public void ResetCamera()
        {
            if(Cinematic)return;
            if(orbit)orbit.ResetView();
        }

        void RestoreCamera()
        {
            View.transform.SetPositionAndRotation(cameraHome,cameraRotation);
            View.fieldOfView=cameraFov>0?cameraFov:47;
            if(orbit)orbit.enabled=true;
        }

        void Advance()
        {
            casting = false;
            enemyAttacking = false;
            enemyReactionSent = false;
            enemyHits = 0;
            enemyReactionScale = 1f;
            enemyDodged = false;
            activeEnemyBrain = null;
            if(!Player.IsAlive || Enemies.All(e=>!e.IsAlive)) {actor=null;return;}
            if(!target.IsAlive) target=Enemies.First(e=>e.IsAlive);
            do { actor=turns.TakeNext(); } while(EnemiesFrozen && actor && actor!=Player);
            if(actor && actor!=Player && BeforeEnemyTurnIntercept!=null && BeforeEnemyTurnIntercept(actor))
                return;
            Notice=actor==Player?"SELECT TARGET AND SKILL":actor.displayName+" / PREPARING ATTACK";
            elapsed=0; reacted=false; reaction=1;
            if(actor && actor!=Player)
            {
                if(actor.TryGetComponent<EnemyBrain>(out var brain))
                {
                    activeEnemyBrain = brain;
                    activeEnemyBrain.Begin(Player);
                    Notice = activeEnemyBrain.Move.label;
                }
                else
                {
                    var attacker=actor;
                    fx.EnemyWarning(()=>attacker.MuzzlePoint,Player.AimPoint,0,1.1f);
                }
            }
        }

        public bool Cast(int index)
        {
            if(Paused || !Ready || index<0 || index>=4 || Burst<Profile.skills[index].burstCost) return false;
            SelectedSkill=index;
            skill=index;casting=true;nextCue=0;elapsed=0;
            resolvedCues.Clear();
            energy.Clear();
            var data=Profile.skills[index];
            duration=Mathf.Max(.1f,data.duration);
            Burst-=data.burstCost;
            Notice=data.displayName.ToUpperInvariant();
            if(index==3)
            {
                LastOpeningBeamCount=LastSkyBeamCount=LastCrossLaserCount=LastSkyCrossLaserCount=0;
                cameraHome=View.transform.position;
                cameraRotation=View.transform.rotation;
                cameraFov=View.fieldOfView;
                if(orbit)orbit.enabled=false;
                fx.Play(3);
            }
            var direction=Vector3.ProjectOnPlane(target.AimPoint-Player.AimPoint,Player.transform.up).normalized;
            if(direction.sqrMagnitude>.1f)
                Player.visual.localRotation=Quaternion.LookRotation(Player.transform.InverseTransformDirection(direction))*visualRestRotation;
            animationCues=data.animation.events.Where(e=>e.functionName=="OnExtremeCue").OrderBy(e=>e.time).ToArray();
            if(index==0)animationCues=new[]{new AnimationEvent{time=duration*.48f,intParameter=0}};
            if(index==3)animationCues=new[]
            {
                new AnimationEvent{time=duration*.18f,intParameter=30},
                new AnimationEvent{time=duration*.32f,intParameter=31},
                new AnimationEvent{time=duration*.44f,intParameter=32},
                new AnimationEvent{time=duration*.52f,intParameter=40},
                new AnimationEvent{time=duration*.78f,intParameter=50}
            };
            motion.PlayCombatClip(data.animation,true);
            return true;
        }

        void Update()
        {
            if(!Player)return;
            if(Paused!=wasPaused)
            {
                wasPaused=Paused;
                motion.enabled=!Paused;
                fx.SetPaused(Paused);
            }
            if(orbit && !Cinematic)orbit.enabled=!Paused;
            ReadInput();
            if(Paused)return;
            fx.Tick(Time.deltaTime);
            energy.Tick(Time.deltaTime);
            if(Enemies!=null)foreach(var e in Enemies)if(e&&e.TryGetComponent<EnemyBrain>(out var eb))eb.Observe(Time.deltaTime);
            if(!actor)return;
            elapsed+=Time.deltaTime;
            if(casting)
            {
                float t=Mathf.Clamp01(elapsed/duration);
                motion.SampleCombatClip(t);
                while(nextCue<animationCues.Length && elapsed>=animationCues[nextCue].time)
                {
                    var signal=animationCues[nextCue++];
                    motion.SampleCombatClip(signal.time/duration);
                    ResolveAnimationCue(signal.intParameter);
                }
                motion.SampleCombatClip(t);
                if(skill==3)
                {
                    float charge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.1f,.5f,t))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.5f,.55f,t)));
                    if(t<.52f)energy.Gather(HandsCenter,charge);
                    UpdateCinematic();
                }
                if(t>=1)
                {
                    if(skill==3)RestoreCamera();
                    LastUltimatePunches=skill==3?energy.PunchRingCount:LastUltimatePunches;
                    SkillCompletions++;
                    energy.Clear();
                    Player.visual.localRotation=visualRestRotation;
                    motion.PlayCombatClip(idle,false);
                    Burst=Mathf.Min(5,Burst+1+(skill==0?1:0));
                    if(skill!=1 && guardTurns>0 && --guardTurns==0)Player.defense=baselineDefense;
                    if(skill!=0 && lockTurns>0 && --lockTurns==0)locked=null;
                    foreach(var e in Enemies)
                    {
                        if(e&&e.TryGetComponent<EnemyBrain>(out var eb))eb.EndGuard();
                        if(e&&e.ChallengeBoss)e.ChallengeBoss.CompletePlayerTurn();
                    }
                    Advance();
                }
            }
            else if(actor!=Player)
            {
                if(activeEnemyBrain)
                {
                    if(elapsed>=activeEnemyBrain.Duration)
                    {
                        activeEnemyBrain.Evaluate(activeEnemyBrain.Duration, OnEnemyCue);
                        activeEnemyBrain.Finish();
                        fx.SetEnemyJavelin(false);
                        Advance();
                    }
                    else
                    {
                        activeEnemyBrain.Evaluate(elapsed, OnEnemyCue);
                        fx.SetEnemyJavelin(activeEnemyBrain.IsMelee && activeEnemyBrain.Slot==2 && activeEnemyBrain.BladeLit, activeEnemyBrain.BladeBase, activeEnemyBrain.BladeTip);
                    }
                }
                else if(elapsed>=1.1f)
                {
                    if(!reacted) ReactionResolved?.Invoke(BattleReactionResult.Hit);
                    fx.Beam(actor.MuzzlePoint,Player.AimPoint,true);
                    Player.ReceiveCombatHit(actor.attack,(actor.attack+actor.breakDamage)*.5f,reaction);
                    Advance();
                }
            }
        }

        void OnEnemyCue(EnemyProfile.Cue cue)
        {
            EnemyAttackPresentation.Play(cue, activeEnemyBrain, Player, fx, () => elapsed, enemyHits, enemyDodged);
            if(cue==EnemyProfile.Cue.Guard) enemyAttacking=true;
            if(cue!=EnemyProfile.Cue.Hit || !Player.IsAlive) return;
            if(enemyHits++==0)
            {
                enemyAttacking=true;
                if(!reacted && !enemyReactionSent)
                {
                    enemyReactionSent=true;
                    ReactionResolved?.Invoke(BattleReactionResult.Hit);
                }
                enemyReactionScale=reaction;
            }
            var move=activeEnemyBrain.Move;
            float contact=EnemyAttackPresentation.Contacts(activeEnemyBrain, Player) ? enemyReactionScale : 0f;
            float armor=(activeEnemyBrain.fighter.attack*.5f+activeEnemyBrain.fighter.breakDamage*.5f)*move.armorMultiplier/Mathf.Max(1,move.hits);
            int raw=Mathf.Max(1,Mathf.RoundToInt(move.damage*100f/((100f+Player.defense)*Mathf.Max(1,move.hits))));
            int damage=activeEnemyBrain.ChallengeBoss
                ? activeEnemyBrain.ChallengeBoss.ResolveHit(Player, enemyHits-1, contact, Player.defense)
                : Player.ReceiveCombatHit(raw, armor, contact);
            if(damage>0) fx.Impact(Player.AimPoint, .44f, new Color(1,.69f,.24f), false);
            Notice=enemyDodged?"DODGE / ATTACK AVOIDED":move.label+" / "+damage+" HP";
        }

        void ReadInput()
        {
            if(IsStoryBattle || Cinematic || Paused || GundamLobby.OnlineBattleSync.IsPvpTurnLocked)return;
            var key=Keyboard.current;
            if(key!=null)
            {
                if(key.digit1Key.wasPressedThisFrame)SelectSkill(0);
                if(key.digit2Key.wasPressedThisFrame)SelectSkill(1);
                if(key.digit3Key.wasPressedThisFrame)SelectSkill(2);
                if(key.digit4Key.wasPressedThisFrame)SelectSkill(3);
                if(key.enterKey.wasPressedThisFrame)ExecuteSelected();
                if(key.qKey.wasPressedThisFrame)Defend(true);
                if(key.eKey.wasPressedThisFrame)Defend(false);
            }
            var mouse=Mouse.current;
            if(!Ready || mouse==null || !mouse.leftButton.wasPressedThisFrame)return;
            var position=mouse.position.ReadValue();
            if((testScene && testScene.BlocksWorldPointer(position)) || (Hud && Hud.BlocksWorldPointer(position)))return;
            int picked=BattleTargeting.Pick(View,position,Enemies);
            if(picked>=0)SelectTarget(picked);
        }

        Vector3 HandsCenter => (leftHand.position+rightHand.position)*.5f;
        Vector3 EnemyCenter => Enemies.Aggregate(Vector3.zero,(sum,e)=>sum+e.AimPoint)/Enemies.Length;

        public void ResolveAnimationCue(int id)
        {
            if(!casting || Paused || resolvedCues.Contains(id))return;
            bool valid=skill==0?id==0:skill==1?id==10:skill==2?id==20:
                (id>=30&&id<=32)||id==40||id==50;
            if(!valid)return;
            resolvedCues.Add(id);
            Vector3 forward=(EnemyCenter-HandsCenter).normalized;
            if(id==10)
            {
                Player.RestoreArmor(Player.maxArmor*.15f);
                Player.defense=Mathf.RoundToInt(baselineDefense*1.15f);
                guardTurns=2;
                energy.Guard(HandsCenter+forward*.14f,forward);
                fx.Ring(Player.transform.position,.2f,1.15f,Cyan,.65f);
                fx.Play(5);
                return;
            }
            if(id>=30&&id<=32)
            {
                int punch=id-30;
                Transform hand=punch==1?leftHand:rightHand;
                energy.Punch(punch,hand.position,forward);
                fx.Play(1);
                return;
            }
            if(id==20)
            {
                Vector3 facing=Vector3.ProjectOnPlane(target.AimPoint-Player.AimPoint,transform.up).normalized;
                LastCrossfireHandsForward=Vector3.Dot(leftHand.position-Player.AimPoint,facing)>.15f &&
                    Vector3.Dot(rightHand.position-Player.AimPoint,facing)>.15f;
                energy.HandVolley(leftHand.position,rightHand.position,Enemies.Where(e=>e.IsAlive).Select(e=>e.AimPoint).ToArray());
            }
            if(id==40)
            {
                var aims=Enemies.Where(e=>e.IsAlive).Select(e=>e.AimPoint).ToArray();
                LastOpeningBeamCount=aims.Length;
                energy.HandVolley(leftHand.position,rightHand.position,aims);
                LastCrossLaserCount=energy.CrossedLasers(aims.Select(_=>HandsCenter).ToArray(),aims);
            }
            if(id==50)
            {
                LastSkyBeamCount=Enemies.Count(e=>e.IsAlive);
                energy.DischargeRings();
                var aims=Enemies.Where(e=>e.IsAlive).Select(e=>e.AimPoint).ToArray();
                LastSkyCrossLaserCount=energy.CrossedLasers(aims.Select(aim=>aim+Vector3.up*3.2f).ToArray(),aims);
                fx.Play(4);
            }
            else fx.Play(2);
            foreach(var enemy in Enemies)
            {
                if(!enemy.IsAlive || (skill==0 && enemy!=target))continue;
                float share=skill==3?(id==50?.7f:.3f):1;
                bool main=enemy==target;
                var data=Profile.skills[skill];
                float hp=skill==2&&!main?.5f:data.damageMultiplier;
                float armor=skill==2&&!main?.6f:data.armorMultiplier;
                if(skill>=2 && enemy==locked && (main||skill==3))armor*=1.25f;
                if(skill==3 && id==50)
                {
                    Vector3 origin=id==50?enemy.AimPoint+Vector3.up*3.2f:Player.MuzzlePoint;
                    if(id==50)energy.Beam(origin,enemy.AimPoint,Violet,.48f,.52f);
                    for(int side=-1;side<=1;side+=2)
                    {
                        var emitter=origin+Vector3.right*side*.74f+Vector3.up*.55f;
                        energy.ChargeRing(emitter,enemy.AimPoint-emitter);
                        energy.Beam(emitter,enemy.AimPoint,side<0?Violet:Cyan,.12f,.32f);
                    }
                }
                if(id==0)energy.Beam(rightHand.position,enemy.AimPoint,Cyan,.11f,.25f);
                float hpDamage=Player.attack*hp*share;
                float armorDamage=(Player.attack+Player.breakDamage)*.5f*armor*share;
                enemy.ReceiveCombatHit(Mathf.RoundToInt(hpDamage),armorDamage);
                fx.Impact(enemy.AimPoint,id==50?1.35f:.45f,id==50?new Color(1,.69f,.24f):Cyan,skill>=2);
            }
            if(id==0){locked=target;lockTurns=2;}
            if((id==20 && locked==target)||id==50){locked=null;lockTurns=0;}
        }

        void UpdateCinematic()
        {
            float t=Mathf.Clamp01(elapsed/duration);
            Vector3 focus=t<.47f?Player.AimPoint:Enemies[Enemies.Length/2].AimPoint;
            Vector3 shot=focus+(t<.47f?new Vector3(2.6f,1.45f,-3.4f):new Vector3(1.8f,3f,-7.3f));
            float blend=1-Mathf.Exp(-Time.deltaTime*8);
            View.transform.position=Vector3.Lerp(View.transform.position,shot,blend);
            View.transform.LookAt(focus);
        }

        public bool ReactionWindowOpen => CanDefend && IncomingRemaining<=.40f;

        public void Defend(bool parry)
        {
            if(Paused || reacted || actor==Player || !actor || enemyAttacking)return;
            reacted=true;
            enemyReactionSent=true;
            float rem=IncomingRemaining;
            float win=parry?.22f:.40f;
            if(rem>win || rem<0f)
            {
                Notice="TOO EARLY";
                reaction=1f;
                ReactionResolved?.Invoke(BattleReactionResult.Hit);
                return;
            }
            if(parry)
            {
                float mult=RougeBattleDemo.ParryMultiplier(Player.defense, actor.CombatAttack);
                reaction=mult;
                Notice=mult==0?"PERFECT PARRY":"PARRY";
                ReactionResolved?.Invoke(mult==0?BattleReactionResult.FullBlock:BattleReactionResult.HalfBlock);
            }
            else
            {
                bool evaded=RougeBattleDemo.DodgeEvades(Player.speed, actor.speed, UnityEngine.Random.value);
                enemyDodged=evaded;
                reaction=evaded?0f:1f;
                Notice=evaded?"DODGE":"DODGE MISSED";
                ReactionResolved?.Invoke(evaded?BattleReactionResult.Dodge:BattleReactionResult.Hit);
            }
        }

        public void SetCameraHome(Vector3 position,Quaternion rotation)
        {
            cameraHome=position;
            cameraRotation=rotation;
            View.transform.SetPositionAndRotation(position,rotation);
        }

    }
}
