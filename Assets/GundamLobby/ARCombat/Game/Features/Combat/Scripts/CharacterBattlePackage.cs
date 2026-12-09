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

        public bool Cinematic => extreme ? extreme.Cinematic : unicorn ? unicorn.Cinematic : rouge.presentation && rouge.presentation.CinematicActive;
        public bool Victory => extreme ? Array.TrueForAll(extreme.Enemies, e => !e || !e.IsAlive) : unicorn ? unicorn.State==UnicornCombatDemo.Phase.Victory : rouge.Phase==RougeBattleDemo.BattlePhase.Victory;
        public bool Defeat => extreme ? !player.IsAlive : unicorn ? unicorn.State==UnicornCombatDemo.Phase.Defeat : rouge.Phase==RougeBattleDemo.BattlePhase.Defeat;
        public bool PlayerReady => extreme ? extreme.Ready : unicorn ? (unicorn.HasStarted && unicorn.CanChooseAction) : rouge && rouge.Phase == RougeBattleDemo.BattlePhase.PlayerTurn;
        public DemoFighter[] Opponents => extreme ? extreme.Enemies : unicorn ? unicorn.enemies : rouge.enemies;

        public void SetEnemiesFrozenForTest(bool value)
        {
            if (extreme) extreme.SetEnemiesFrozen(value);
            else if (unicorn) unicorn.EnemiesFrozenForTest = value;
            else if (rouge) rouge.SetEnemiesFrozenForTest(value);
        }

        public void SetPaused(bool paused)
        {
            if (extreme) extreme.Paused = paused;
            else if (unicorn) unicorn.SetPaused(paused);
            else rouge.SetGameplayEnabled(!paused);
        }

        public void SetEnemyTurnInterceptor(Func<DemoFighter, bool> interceptor)
        {
            if (extreme) extreme.BeforeEnemyTurnIntercept = interceptor;
            if (unicorn) unicorn.BeforeEnemyTurnIntercept = interceptor;
            if (rouge) rouge.BeforeEnemyTurnIntercept = interceptor;
        }

        public void ResumeAfterExternalDomain()
        {
            if (extreme) extreme.ResumeAfterExternalDomain();
            else if (unicorn) unicorn.ResumeAfterExternalDomain();
            else if (rouge) rouge.ResumeAfterExternalDomain();
        }

        public void FillBurst()
        {
            if (extreme) extreme.SetBurst(CharacterCombatProfile.MaximumBurst);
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

        public void ConfigureStory(Vector3 focus, Vector2 pitchYaw, float distance)
            => ConfigureStory(focus, pitchYaw, distance, false, 10000f, 48f);

        public void ConfigureStory(Vector3 focus, Vector2 pitchYaw, float distance, bool freeOrbit, float farClip, float fov)
        {
            if (extreme)
            {
                extreme.IsStoryBattle = true;
                extreme.ConfigureStoryCamera(focus, pitchYaw, distance, freeOrbit, farClip, fov);
                battleCamera = extreme.View;
                return;
            }
            battleCamera.clearFlags = CameraClearFlags.Skybox;
            battleCamera.farClipPlane = Mathf.Max(160f, farClip);
            if (fov > 1f) battleCamera.fieldOfView = fov;
            if (unicorn)
            {
                unicorn.IsStoryBattle = true;
                unicorn.ConfigureArenaCamera(focus, pitchYaw, distance, freeOrbit);
            }
            else
            {
                rouge.IsStoryBattle = true;
                var orbit = rouge.presentation.arenaCamera;
                orbit.arenaRoot = transform;
                orbit.pivot = transform.InverseTransformPoint(focus);
                orbit.minimumDistance = 3.5f;
                orbit.maximumDistance = 40f;
                orbit.minimumPitch = freeOrbit ? -80f : 2f;
                orbit.maximumPitch = freeOrbit ? 85f : 75f;
                Vector3 position = focus + Quaternion.Euler(pitchYaw.x,pitchYaw.y,0) * Vector3.back * distance;
                battleCamera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(focus-position));
                orbit.SyncFromTransform();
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
