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

        public bool Cinematic => unicorn ? unicorn.Cinematic : rouge.presentation && rouge.presentation.CinematicActive;
        public bool Victory => unicorn ? unicorn.State==UnicornCombatDemo.Phase.Victory : rouge.Phase==RougeBattleDemo.BattlePhase.Victory;
        public bool Defeat => unicorn ? unicorn.State==UnicornCombatDemo.Phase.Defeat : rouge.Phase==RougeBattleDemo.BattlePhase.Defeat;
        public DemoFighter[] Opponents => unicorn ? unicorn.enemies : rouge.enemies;

        public void SetPaused(bool paused)
        {
            if (unicorn) unicorn.SetPaused(paused);
            else rouge.SetGameplayEnabled(!paused);
        }

        public void SetEnemyTurnInterceptor(Func<DemoFighter, bool> interceptor)
        {
            if (unicorn) unicorn.BeforeEnemyTurnIntercept = interceptor;
            if (rouge) rouge.BeforeEnemyTurnIntercept = interceptor;
        }

        public void ResumeAfterExternalDomain()
        {
            if (unicorn) unicorn.ResumeAfterExternalDomain();
            else if (rouge) rouge.ResumeAfterExternalDomain();
        }

        public void FillBurst()
        {
            if (unicorn) unicorn.SetBurst(CharacterCombatProfile.MaximumBurst);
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
