using System;
using System.Collections.Generic;
using GundamGame.CombatDemo;
using GundamGame.Unicorn;
using UnityEngine;

namespace GundamGame.Story
{
    internal sealed class StoryBattleHudState
    {
        static readonly float[] UnicornComboShares={.12f,.12f,.22f,.54f};
        readonly CharacterBattlePackage package;
        readonly CharacterCombatProfile profile;
        readonly List<int> targetOrder=new(3);
        UnicornCombatDemo Unicorn => package.unicorn;
        RougeBattleDemo Rouge => package.rouge;
        ExtremeBattle Extreme => package.extreme;

        public StoryBattleHudState(CharacterBattlePackage package,CharacterCombatProfile profile)
        { this.package=package; this.profile=profile; }

        public bool Visible => !Paused && !package.Cinematic && !package.Victory && !package.Defeat;
        public bool Paused => Extreme ? Extreme.Paused : Unicorn ? Unicorn.IsPaused : !Rouge.gameplayEnabled;
        public bool PlayerTurn => Visible && (Extreme ? Extreme.Ready : Unicorn ? Unicorn.HasStarted && Unicorn.CanChooseAction :
            Rouge.Phase==RougeBattleDemo.BattlePhase.PlayerTurn);
        public bool Incoming => Visible && (GundamLobby.OnlineBattleSync.PvpReactionActive || (Extreme ? Extreme.Incoming : Unicorn ? Unicorn.IsIncomingAttack :
            Rouge.Phase==RougeBattleDemo.BattlePhase.EnemyWindup && Rouge.IncomingCanDefend));
        public bool CanDefend => Incoming && (GundamLobby.OnlineBattleSync.PvpReactionActive ? GundamLobby.OnlineBattleSync.PvpCanDefend : (Extreme ? Extreme.CanDefend : Unicorn ? Unicorn.CanDefend : !Rouge.DefenseConsumed));
        public DemoFighter Player => package.player;
        public string CallSign => Extreme?"EXTREME GUNDAM":Unicorn?"UNICORN":"STRIKE ROUGE";
        public DemoFighter Actor => GundamLobby.OnlineBattleSync.PvpReactionActive && GundamLobby.OnlineBattleSync.PvpIncomingAttacker
            ? GundamLobby.OnlineBattleSync.PvpIncomingAttacker
            : (Extreme ? Extreme.Acting : Unicorn ? Unicorn.Acting : Rouge.CurrentActor);
        public DemoFighter Target => Extreme ? Extreme.Target : Unicorn ? Unicorn.Target : Rouge.Target;
        public DemoFighter[] Opponents => package.Opponents;
        public Camera Camera => package.battleCamera;
        public RougeHudArt Art => Extreme ? Extreme.hudArt : Unicorn ? Unicorn.hudArt : Rouge.hudPrefab ? Rouge.hudPrefab.art : null;
        public int Burst => Extreme ? Extreme.Burst : Unicorn ? Unicorn.Burst : Rouge.Burst;
        public float Duration => GundamLobby.OnlineBattleSync.PvpReactionActive ? GundamLobby.OnlineBattleSync.PvpReactionDuration : (Extreme ? 1.1f : Unicorn ? Unicorn.WindupDuration : Rouge.IncomingDuration);
        public float Remaining => GundamLobby.OnlineBattleSync.PvpReactionActive ? GundamLobby.OnlineBattleSync.PvpReactionRemaining : (Extreme ? Extreme.IncomingRemaining : Unicorn ? Unicorn.DefenseRemaining : (float)Rouge.IncomingSecondsRemaining);
        public float DodgeWindow => GundamLobby.OnlineBattleSync.PvpReactionActive ? GundamLobby.OnlineBattleSync.PvpDodgeWindow : (Extreme ? .34f : Unicorn ? UnicornCombatDemo.DodgeWindow : Rouge.dodgeWindow);
        public float ParryWindow => GundamLobby.OnlineBattleSync.PvpReactionActive ? GundamLobby.OnlineBattleSync.PvpParryWindow : (Extreme ? .34f : Unicorn ? UnicornCombatDemo.ParryWindow : Rouge.parryWindow);
        public string AttackName => GundamLobby.OnlineBattleSync.PvpReactionActive ? GundamLobby.OnlineBattleSync.PvpIncomingMove : (Extreme ? (Extreme.Acting ? Extreme.Acting.displayName+" ATTACK" : "INCOMING") : Unicorn ? Unicorn.IncomingMove : Rouge.IncomingMove);
        int Attack => Extreme ? Player.attack : Unicorn ? Unicorn.EffectiveAttack : Player.attack;
        int Defense => Extreme ? Player.defense : Unicorn ? Unicorn.EffectiveDefense : Player.defense;
        public bool GuaranteedEvade => Actor && Player.speed>Actor.speed;
        public bool FullBlock => Actor && RougeBattleDemo.ParryMultiplier(Defense,Actor.CombatAttack)==0;

        public void Subscribe(Action<BattleReactionResult> callback)
        {
            GundamLobby.OnlineBattleSync.PvpReactionResolved+=callback;
            if(Extreme)Extreme.ReactionResolved+=callback; else if(Unicorn)Unicorn.ReactionResolved+=callback; else Rouge.ReactionResolved+=callback;
        }

        public void Unsubscribe(Action<BattleReactionResult> callback)
        {
            GundamLobby.OnlineBattleSync.PvpReactionResolved-=callback;
            if(Extreme)Extreme.ReactionResolved-=callback; else if(Unicorn)Unicorn.ReactionResolved-=callback; else if(Rouge)Rouge.ReactionResolved-=callback;
        }

        public void PreviewTurns(List<DemoFighter> turns)
        { if(Extreme)Extreme.PreviewTurns(turns,5); else if(Unicorn)Unicorn.PreviewTurns(turns,5); else Rouge.PreviewTurns(turns,5); }

        public string SkillName(int slot) => profile.skills[slot].displayName;
        public int Cost(int slot) => profile.skills[slot].burstCost;
        public int BurstAfterTurn(int slot) => Mathf.Min(CharacterCombatProfile.MaximumBurst,
            Burst-Cost(slot)+(slot==0?1:0)+CharacterCombatProfile.TurnEndBurst);
        public bool IsBuff(int slot) => (Unicorn || Extreme) && slot==1;
        public bool IsArea(int slot) => Extreme ? slot==3 : !Unicorn && slot==2;
        public bool IsSplashUltimate(int slot)=>slot==3&&!Unicorn&&!Extreme;

        public string SkillScope(int slot) => IsBuff(slot)?"SELF BUFF":IsArea(slot)?"ALL ENEMIES":
            (Extreme && slot==2)?"TARGET + SPLASH":!Unicorn && !Extreme && slot==3?"TARGET + SPLASH":"SINGLE TARGET";

        public bool Cast(int slot)
        {
            if(!PlayerTurn || Burst<Cost(slot))return false;
            return Extreme ? Extreme.Cast(slot) : Unicorn ? Unicorn.SelectSkill(slot)&&Unicorn.ExecuteSkill() : Rouge.TryUseSkill(slot);
        }

        public void Defend(bool parry)
        {
            if(!CanDefend)return;
            if(GundamLobby.OnlineBattleSync.PvpReactionActive){GundamLobby.OnlineBattleSync.TriggerPvpDefend(parry);return;}
            if(Extreme)Extreme.Defend(parry);
            else if(Unicorn)Unicorn.Defend(parry);
            else Rouge.TryDefense(parry);
        }

        public bool PickTarget(Vector2 screenPoint)
        {
            if(!PlayerTurn)return false;
            int index=BattleTargeting.Pick(Camera,screenPoint,Opponents);
            if(index<0)return false;
            SelectTarget(index);
            return true;
        }

        public void CycleTarget(int direction)
        {
            if(!PlayerTurn)return;
            targetOrder.Clear();
            for(int i=0;i<Opponents.Length;i++)
                if(Opponents[i] && Opponents[i].IsAlive)targetOrder.Add(i);
            if(targetOrder.Count==0)return;
            targetOrder.Sort(CompareOnScreen);
            int current=Array.IndexOf(Opponents,Target);
            int position=targetOrder.IndexOf(current);
            int next=position<0?0:(position+direction+targetOrder.Count)%targetOrder.Count;
            SelectTarget(targetOrder[next]);
        }

        int CompareOnScreen(int first,int second)
        {
            float left=Camera.WorldToViewportPoint(Opponents[first].AimPoint).x;
            float right=Camera.WorldToViewportPoint(Opponents[second].AimPoint).x;
            int order=left.CompareTo(right);
            return order!=0?order:first.CompareTo(second);
        }

        public void SelectTarget(int index)
        { if(Extreme)Extreme.SelectTarget(index); else if(Unicorn)Unicorn.SelectTarget(index); else Rouge.SelectTarget(index); }

        public int EstimateHealthDamage(int slot,DemoFighter target,bool splash=false)
        {
            if(!target || IsBuff(slot))return 0;
            if(Extreme)
            {
                float multiplier=slot==2&&target!=Target?.5f:profile.skills[slot].damageMultiplier;
                float armorMultiplier=slot==2&&target!=Target?.6f:profile.skills[slot].armorMultiplier;
                if(slot>=2&&target==Extreme.MarkedTarget)armorMultiplier*=1.25f;
                float extremeArmor=target.Armor;int extremeRemaining=target.Health;
                foreach(float share in slot==3?new[]{.3f,.7f}:new[]{1f})
                {extremeRemaining=Mathf.Max(0,extremeRemaining-Mathf.RoundToInt(Mathf.RoundToInt(Player.attack*multiplier*share)*(extremeArmor>0?.5f:1)));extremeArmor=Mathf.Max(0,extremeArmor-(Player.attack+Player.breakDamage)*.5f*armorMultiplier*share);}
                return target.Health-extremeRemaining;
            }
            var skill=profile.skills[slot];
            if(Extreme)
            {
                float mult=slot==2&&splash?.5f:skill.damageMultiplier;
                float protection=target.Armor>.001f?.5f:1f;
                return Mathf.Min(target.Health,Mathf.Max(1,Mathf.RoundToInt(Player.attack*mult*protection)));
            }
            float guard=1;
            if(target.TryGetComponent<EnemyBrain>(out var brain) && brain.Guarding &&
                Vector3.Dot(target.transform.forward,(Player.transform.position-target.transform.position).normalized)>.25f)
                guard=.42f;
            float raw=Attack*skill.damageMultiplier*100f/(100f+target.defense);
            float armorDamage=(Attack*.5f+Player.breakDamage*.5f)*skill.armorMultiplier*guard;
            float armor=target.Armor;
            int remaining=target.Health;
            int hits=Unicorn ? slot==3 ? UnicornComboShares.Length : 1 : splash ? 1 : slot==1 ? 2 : slot==3 ? 5 : 3;
            for(int hit=0;hit<hits && remaining>0;hit++)
            {
                int floor=Unicorn && slot==3 && hit<hits-1?1:0;
                if(remaining<=floor)continue;
                float share=Unicorn ? slot==3?UnicornComboShares[hit]:1 : RougeShare(slot,hit,hits,splash);
                if(share<=0)continue;
                if(target.StoryBoss)
                {
                    int damage=target.StoryBoss.PredictDamage(raw*share,armorDamage*share,armor,remaining,floor,out armor);
                    remaining-=damage;continue;
                }
                float multiplier=guard*(armor>.001f?.5f:1);
                int hp=Unicorn ? Mathf.Max(1,Mathf.RoundToInt(raw*share*multiplier)) :
                    Mathf.RoundToInt(Mathf.Max(1,Mathf.RoundToInt(raw*share))*multiplier);
                remaining=Mathf.Max(floor,remaining-hp);
                armor=Mathf.Max(0,armor-armorDamage*share);
            }
            return target.Health-remaining;
        }

        float RougeShare(int slot,int hit,int hits,bool splash)
        {
            int total=Rouge.GetSkillDamageTotal(slot);
            if(total<=0)return 0;
            if(splash)return Rouge.ultimateSplashDamage/(float)total;
            int available=total;
            if(slot==3)
            {
                int beam=total/3;
                if(hit==0)return beam/(float)total;
                available-=beam;
                hit--;hits--;
            }
            int piece=available/hits;
            return (hit==hits-1?available-piece*(hits-1):piece)/(float)total;
        }
    }
}
