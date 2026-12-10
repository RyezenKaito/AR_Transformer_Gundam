using System;
using GundamGame.Unicorn;
using UnityEngine;

namespace GundamGame.CombatDemo
{
    public sealed class CharacterBattlePackage : MonoBehaviour
    {
        public DemoFighter player;
        public Camera battleCamera;
        public UnicornCombatDemo unicorn;
        public RougeBattleDemo rouge;
        public ExtremeBattle extreme;
        [NonSerialized] public bool ForceOnlineVictory;
        [NonSerialized] public bool ForceOnlineDefeat;
        public bool IsPaused => extreme ? extreme.Paused : unicorn ? unicorn.IsPaused : rouge && !rouge.gameplayEnabled;

        public bool Cinematic => extreme ? extreme.Cinematic : unicorn ? unicorn.Cinematic : rouge.presentation && rouge.presentation.CinematicActive;
        public bool Victory => ForceOnlineVictory || (extreme ? Array.TrueForAll(extreme.Enemies,e=>!e.IsAlive) : unicorn ? unicorn.State==UnicornCombatDemo.Phase.Victory : rouge.Phase==RougeBattleDemo.BattlePhase.Victory);
        public bool Defeat => ForceOnlineDefeat || (extreme ? !player.IsAlive : unicorn ? unicorn.State==UnicornCombatDemo.Phase.Defeat : rouge.Phase==RougeBattleDemo.BattlePhase.Defeat);
        public bool PlayerReady => extreme ? extreme.Ready : unicorn ? (unicorn.HasStarted && unicorn.CanChooseAction) : rouge && rouge.Phase == RougeBattleDemo.BattlePhase.PlayerTurn;
        public DemoFighter[] Opponents => extreme ? extreme.Enemies : unicorn ? unicorn.enemies : rouge.enemies;
        public bool ExecutionActive=>Array.Exists(Opponents,enemy=>enemy&&enemy.ExecutionActive);

        public void SetEnemiesFrozenForTest(bool value)
        {
            if(extreme)extreme.SetEnemiesFrozen(value);
            else if(unicorn)unicorn.EnemiesFrozenForTest=value;
            else if(rouge)rouge.SetEnemiesFrozenForTest(value);
        }

        public void ChargeBurstForTest()
        {
            if(extreme)extreme.ChargeForTest();
            else if(unicorn)unicorn.ChargeForTest();
            else if(rouge)rouge.ChargeUltimateForTest();
        }

        public void SetPaused(bool paused)
        {
            if (extreme) extreme.Paused=paused;
            else if (unicorn) unicorn.SetPaused(paused);
            else rouge.SetGameplayEnabled(!paused);
        }

        public void FillBurst()
        {
            if (extreme) extreme.ChargeForTest();
            else if (unicorn) unicorn.SetBurst(CharacterCombatProfile.MaximumBurst);
            else if (rouge) rouge.SetBurst(CharacterCombatProfile.MaximumBurst);
        }

        public void HealPlayerFull()
        {
            if (player) player.ResetFighter();
        }

        public void ResetOpponents()
        {
            foreach (var enemy in Opponents)
            {
                if (!enemy) continue;
                enemy.ResetFighter();
                if (enemy.TryGetComponent<EnemyBrain>(out var brain)) brain.ResetBrain();
            }
        }

        public void SetEnemyTurnInterceptor(Func<DemoFighter,bool> interceptor){if(extreme)extreme.BeforeEnemyTurnIntercept=interceptor;else if(unicorn)unicorn.BeforeEnemyTurnIntercept=interceptor;else rouge.BeforeEnemyTurnIntercept=interceptor;}
        public void ResumeAfterExternalDomain(){if(extreme)extreme.ResumeAfterExternalDomain();else if(unicorn)unicorn.ResumeAfterExternalDomain();else rouge.ResumeAfterExternalDomain();}
        public void ConfigureStory(Vector3 focus,Vector2 angles,float distance,bool freeOrbit,float farClip,float fov){ConfigureStory(focus,angles,distance);battleCamera.farClipPlane=Mathf.Max(160,farClip);battleCamera.fieldOfView=fov;foreach(var orbit in GetComponentsInChildren<RougeArenaCamera>(true)){orbit.minimumPitch=freeOrbit?-80:2;orbit.maximumPitch=freeOrbit?85:75;orbit.minimumDistance=3.5f;orbit.maximumDistance=Mathf.Max(40,distance*2);}}

        public void ConfigureStory(Vector3 focus, Vector2 pitchYaw, float distance)
        {
            battleCamera.clearFlags = CameraClearFlags.Skybox;
            battleCamera.farClipPlane = 160;
            if(extreme)
            {
                extreme.IsStoryBattle = true;
                Vector3 position=focus+Quaternion.Euler(pitchYaw.x,pitchYaw.y,0)*Vector3.back*distance;
                extreme.SetCameraHome(position,Quaternion.LookRotation(focus-position),focus);
            }
            else if (unicorn)
            {
                unicorn.IsStoryBattle = true;
                unicorn.ConfigureArenaCamera(focus, pitchYaw, distance);
            }
            else
            {
                rouge.IsStoryBattle = true;
                var orbit = rouge.presentation.arenaCamera;
                orbit.arenaRoot = transform;
                orbit.pivot = transform.InverseTransformPoint(focus);
                orbit.minimumDistance = 7;
                orbit.maximumDistance = 17;
                Vector3 position = focus + Quaternion.Euler(pitchYaw.x,pitchYaw.y,0) * Vector3.back * distance;
                battleCamera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(focus-position));
            }
        }

        public void Configure(CharacterCombatProfile profile,DemoFighter[] opponents)
        {
            if(extreme)
            {
                extreme.Configure(profile,opponents);
                player=extreme.Player;
                battleCamera=extreme.View;
                return;
            }
            if(!player || !battleCamera || (unicorn!=null)==(rouge!=null))
                throw new InvalidOperationException("The test package needs one combat controller, a player and a camera.");
            profile.ApplyStats(player);
            if(unicorn)
            {
                unicorn.profile=profile;
                unicorn.enemies=opponents;
            }
            else
            {
                rouge.profile=profile;
                rouge.enemies=opponents;
                rouge.arenaRoot=transform;
            }
        }
    }
}
