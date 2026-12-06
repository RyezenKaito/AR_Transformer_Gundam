using System;
using GundamGame.CombatDemo;
using GundamGame.Combat.Rhythm;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GundamGame.Story.Boss
{
    public sealed class SkyBossEncounter : MonoBehaviour
    {
        public SkyDefenderBoss Boss {get;private set;}
        public ExecutionFinisherSequence Sequence {get;private set;}
        public ExecutionRhythmSession Rhythm=>Sequence?Sequence.Rhythm:null;
        public ExecutionRhythmRound Round=>Rhythm?Rhythm.Round:null;
        public bool Running=>Sequence&&Sequence.Running;
        public bool DeveloperUnlimitedHP {get=>hud&&hud.UnlimitedHP;set{if(hud)hud.UnlimitedHP=value;}}
        public bool DeveloperFullBurst {get=>hud&&hud.FullBurst;set{if(hud)hud.FullBurst=value;}}
        public bool DeveloperFrozen {get=>hud&&hud.FreezeBoss;set{if(hud)hud.FreezeBoss=value;}}
        ExecutionEncounterHud hud;
        CharacterBattlePackage package;
        public void Bind(SkyDefenderBoss boss,CharacterBattlePackage battle)
        {
            Boss=boss;package=battle;hud=gameObject.AddComponent<ExecutionEncounterHud>();
            hud.Initialize(package,boss.fighter,"SKY DEFENDER // CHAPTER 1 BOSS",()=>boss.Overdrive?"OVERDRIVE":"PHASE 1",
                ()=>boss.DepthSource+" / "+boss.LastDecision,
                ()=>boss.fighter.ApplyBossVitals(boss.fighter.maxHealth,boss.fighter.maxArmor,0,false),
                ()=>boss.fighter.ApplyBossVitals(Mathf.RoundToInt(boss.fighter.maxHealth*.45f),0,0,false));
            var grip=Array.Find(boss.model.GetComponentsInChildren<Transform>(true),t=>t.name=="R wrist and segmented fingers");
            Sequence=gameObject.AddComponent<ExecutionFinisherSequence>();
            Sequence.Initialize(hud.CanvasRoot,package,boss.fighter,boss.model,boss.rightArm,boss.leftArm,grip,
                ()=>boss.ModelFacingRotation,()=>boss.presentation.ClearTransient(),
                ()=>boss.presentation.ClashSpark(Sequence.ContactPoint),()=>boss.presentation.PhaseBurst(),boss.ResolveClash);
            hud.Attach(Sequence);Boss.ClashRequested+=BeginClash;
        }
        public void BeginClash()=>Sequence.Begin(RhythmDifficulty.Standard,0x51D+Boss.ClashCount*37,"SKY DEFENDER");
        public void InputArrow(int lane){if(Rhythm)Rhythm.PressLane(lane);}
        public void Finish(bool won){if(Sequence)Sequence.Finish(won);}
        void Update()
        {
            if(!Boss||!package||Boss.ClashActive||Boss.SkillIndex!=2||Boss.ActiveMove.hits<=0)return;
            Vector2? point=null;
            if(Mouse.current!=null&&Mouse.current.leftButton.wasPressedThisFrame)point=Mouse.current.position.ReadValue();
            if(Touchscreen.current!=null&&Touchscreen.current.primaryTouch.press.wasPressedThisFrame)point=Touchscreen.current.primaryTouch.position.ReadValue();
            if(point.HasValue)Boss.presentation.InterceptFunnel(point.Value,package.battleCamera);
        }
        void OnDestroy(){if(Boss)Boss.ClashRequested-=BeginClash;}
    }
}
