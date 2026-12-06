using GundamGame.CombatDemo;
using GundamGame.Combat.Rhythm;
using UnityEngine;

namespace GundamGame.Challenge
{
    public sealed class ExecutionClashController : MonoBehaviour
    {
        public ChallengeBossController Boss {get;private set;}
        public ExecutionFinisherSequence Sequence {get;private set;}
        public ExecutionRhythmSession Rhythm=>Sequence?Sequence.Rhythm:null;
        public ExecutionRhythmRound Round=>Rhythm?Rhythm.Round:null;
        public bool Running=>Sequence&&Sequence.Running;
        public bool DeveloperUnlimitedHP {get=>hud&&hud.UnlimitedHP;set{if(hud)hud.UnlimitedHP=value;}}
        public bool DeveloperFullBurst {get=>hud&&hud.FullBurst;set{if(hud)hud.FullBurst=value;}}
        public bool DeveloperFrozen {get=>hud&&hud.FreezeBoss;set{if(hud)hud.FreezeBoss=value;}}
        ExecutionEncounterHud hud;
        public void Bind(ChallengeBossController boss,CharacterBattlePackage package)
        {
            Boss=boss;hud=gameObject.AddComponent<ExecutionEncounterHud>();
            hud.Initialize(package,boss.fighter,boss.definition.displayName+" // "+boss.definition.planetName,
                ()=>boss.HeavyActive?"HEAVY / SPD -12":"BURST "+boss.Burst+" / 5",()=>boss.ai.Source+" / "+boss.LastDecision,
                ()=>boss.fighter.ApplyBossVitals(boss.fighter.maxHealth,boss.fighter.maxArmor,0,false),
                ()=>boss.fighter.ApplyBossVitals(Mathf.RoundToInt(boss.fighter.maxHealth*.45f),0,0,false));
            Sequence=gameObject.AddComponent<ExecutionFinisherSequence>();
            Sequence.Initialize(hud.CanvasRoot,package,boss.fighter,boss.model,boss.rightArm,boss.leftArm,boss.clashGrip,
                ()=>boss.ModelFacingRotation,()=>boss.presentation.ClearTransient(),
                ()=>boss.presentation.ClashSpark(Sequence.ContactPoint),()=>boss.presentation.PhaseBurst(),boss.ResolveClash);
            hud.Attach(Sequence);Boss.ClashRequested+=BeginClash;
        }
        public void BeginClash()=>Sequence.Begin(RhythmPatternGenerator.ForPlanet(Boss.definition.planetId),
            Boss.definition.planetId*811+Boss.ClashCount*37,Boss.definition.displayName);
        public void InputArrow(int lane){if(Rhythm)Rhythm.PressLane(lane);}
        public void Finish(bool won){if(Sequence)Sequence.Finish(won);}
        void OnDestroy(){if(Boss)Boss.ClashRequested-=BeginClash;}
    }
}
