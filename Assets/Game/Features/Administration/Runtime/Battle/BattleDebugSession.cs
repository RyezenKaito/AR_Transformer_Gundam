using System;
using System.Linq;
using System.Collections.Generic;
using GundamLobby;
using GundamGame.CombatDemo;
using GundamGame.Challenge;
using GundamGame.Combat.Rhythm;
using UnityEngine;
namespace GundamGame.Administration
{
    [DefaultExecutionOrder(20000)]
    public sealed class BattleDebugSession : MonoBehaviour
    {
        public static BattleDebugSession Current {get;private set;}
        public static bool SuppressRewards=>Current&&Current.Used;
        public static bool BlockExecutionAuto=>Current&&Current.Allowed&&Current.EnemiesImmortal;
        public CharacterBattlePackage Package {get;private set;}
        public bool Used{get;private set;}
        public bool InfiniteHP,InfiniteArmor,InfiniteBurst,NoEnemyDamage,FreezeEnemies,EnemiesImmortal,Diagnostics;
        public int EnemyIndex;
        bool stepping,seenEnemy;int budget;
        string owner;float originalSpeed;bool speedChanged;
        readonly Dictionary<ChallengeBossController,Func<DemoFighter,int,int>> bossOverrides=new();
        readonly Dictionary<GundamGame.Story.Boss.SkyDefenderBoss,Func<DemoFighter,int[],bool,int>> skyOverrides=new();
        readonly Dictionary<EnemyBrain,Func<EnemyBrain,DemoFighter,int[],int>> brainOverrides=new();
        public DemoFighter Enemy=>Package&&Package.Opponents.Length>0?Package.Opponents[Mathf.Clamp(EnemyIndex,0,Package.Opponents.Length-1)]:null;
        public DemoFighter Acting=>Package.extreme?Package.extreme.Acting:Package.unicorn?Package.unicorn.Acting:Package.rouge.CurrentActor;
        public int Burst=>Package.extreme?Package.extreme.Burst:Package.unicorn?Package.unicorn.Burst:Package.rouge.Burst;
        public bool CanChoose=>Package.extreme?Package.extreme.Ready:Package.unicorn?Package.unicorn.CanChooseAction:Package.rouge.Phase==RougeBattleDemo.BattlePhase.PlayerTurn;
        public bool Allowed=>AdminAuthorizationService.IsAdmin&&owner==AuthSession.PlayerId&&(!OnlineSquadPanel.LastLaunchedRoomIsActive());
        public void Bind(CharacterBattlePackage package){Package=package;owner=AuthSession.PlayerId;Current=this;}
        public void Touch(){if(!Allowed)throw new UnauthorizedAccessException(Loc.Get("admin.denied"));Used=true;}
        public static bool SkipEnemy(DemoFighter actor)
        {
            if(!Current||!Current.Allowed||!Current.FreezeEnemies||!actor||actor==Current.Package.player)return false;
            if(Current.stepping&&Current.budget>0){Current.budget--;return false;}return true;
        }
        public void SetFlag(string flag,bool value)
        {
            Touch();switch(flag){case "hp":InfiniteHP=value;break;case "armor":InfiniteArmor=value;break;case "burst":InfiniteBurst=value;break;case "damage":NoEnemyDamage=value;break;case "freeze":FreezeEnemies=value;stepping=false;break;case "immortal":EnemiesImmortal=value;break;case "diagnostics":Diagnostics=value;break;}Apply();
        }
        public void Preset(int preset)
        {
            Touch();ResetFlags();InfiniteHP=true;InfiniteBurst=true;FreezeEnemies=preset!=1;EnemiesImmortal=preset==0;Diagnostics=preset==1;
            if(preset==2&&Enemy)Enemy.ApplyBossVitals(Mathf.RoundToInt(Enemy.maxHealth*.45f),0,0,false);Package.HealPlayerFull();Apply();
        }
        public void PlayerVitals(int hp,int armor,int burst)
        {
            Touch();Package.player.ApplyBossVitals(Mathf.Clamp(hp,1,Package.player.maxHealth),armor,0,false);
            if(Package.extreme)Package.extreme.SetBurstForAdmin(burst);else if(Package.unicorn)Package.unicorn.SetBurst(burst);else Package.rouge.SetBurst(burst);
        }
        public void EnemyHP(float fraction){Touch();if(Enemy)Enemy.ApplyBossVitals(Mathf.Max(1,Mathf.RoundToInt(Enemy.maxHealth*fraction)),Enemy.Armor,0,false);}
        public void EnemyArmor(bool full){Touch();if(Enemy)Enemy.ApplyBossVitals(Enemy.Health,full?Enemy.maxArmor:0,0,false);}
        public void NextBossSkill(int slot)
        {
            Touch();if(!Enemy)throw new InvalidOperationException(Loc.Get("admin.noBoss"));
            var boss=Enemy.GetComponent<ChallengeBossController>();
            if(boss){if(!bossOverrides.ContainsKey(boss))bossOverrides[boss]=boss.DecisionOverride;boss.SetBurstForTest(5);boss.DecisionOverride=(target,burst)=>{var original=bossOverrides[boss];bossOverrides.Remove(boss);boss.DecisionOverride=original;boss.SetBurstForTest(5);return slot;};return;}
            var sky=Enemy.GetComponent<GundamGame.Story.Boss.SkyDefenderBoss>();
            if(sky){if(!skyOverrides.ContainsKey(sky))skyOverrides[sky]=sky.DecisionOverride;sky.DecisionOverride=(target,cd,overdrive)=>{var original=skyOverrides[sky];skyOverrides.Remove(sky);sky.DecisionOverride=original;if(slot<cd.Length)cd[slot]=0;return slot;};return;}
            var brain=Enemy.GetComponent<EnemyBrain>();
            if(!brain||slot<0||slot>=brain.profile.moves.Length)throw new InvalidOperationException("Enemy has no skill "+(slot+1));
            if(!brainOverrides.ContainsKey(brain))brainOverrides[brain]=brain.DecisionOverride;
            brain.DecisionOverride=(self,target,cd)=>{var original=brainOverrides[brain];brainOverrides.Remove(brain);brain.DecisionOverride=original;cd[slot]=0;return slot;};
        }
        public void StepEnemy()
        {
            Touch();if(!CanChoose)throw new InvalidOperationException(Loc.Get("admin.waitTurn"));
            FreezeEnemies=true;stepping=true;seenEnemy=false;budget=1;Package.SetEnemiesFrozenForTest(false);Package.ResumeAfterExternalDomain();
        }
        public bool Cast(int slot)
        {
            Touch();if(!CanChoose)return false;Package.FillBurst();return Package.extreme?Package.extreme.Cast(slot):Package.unicorn?Package.unicorn.SelectSkill(slot)&&Package.unicorn.ExecuteSkill():Package.rouge.TryUseSkill(slot);
        }
        public void StartExecution()
        {
            Touch();var domain=FindAnyObjectByType<GundamGame.BossDomain.BossDomainController>();
            if(domain){if(!CanChoose||Package.Cinematic)throw new InvalidOperationException(Loc.Get("admin.waitTurn"));domain.StartAdminTest();return;}
            var clash=FindAnyObjectByType<ExecutionClashController>();if(!clash||clash.Running)throw new InvalidOperationException(Loc.Get("admin.noBoss"));
            if(Package.Cinematic||!CanChoose)throw new InvalidOperationException(Loc.Get("admin.waitTurn"));
            EnemiesImmortal=false;EnemyHP(.45f);EnemyArmor(false);Package.FillBurst();clash.Boss.PlayerUltimateActive=true;
            // Use the normal receive -> ClashRequested pipeline, including its state flags.
            clash.Boss.Receive(1,0,1,0,false);
        }
        public void FinishExecution(bool won){Touch();var domain=FindAnyObjectByType<GundamGame.BossDomain.BossDomainController>();if(domain&&domain.IsDomainRunning){domain.ForceAdminResult(won);return;}var clash=FindAnyObjectByType<ExecutionClashController>();if(clash&&clash.Running)clash.Finish(won);}
        public void SetSpeed(float value){Touch();if(!speedChanged)originalSpeed=GameSettingsManager.Current.battleSpeed;speedChanged=true;GameSettingsManager.Current.battleSpeed=value;GameSettingsManager.Apply(false);}
        public void ResetFlags()
        {
            InfiniteHP=InfiniteArmor=InfiniteBurst=NoEnemyDamage=FreezeEnemies=EnemiesImmortal=Diagnostics=false;stepping=false;budget=0;
            RestoreSpeed();
            foreach(var entry in bossOverrides)if(entry.Key)entry.Key.DecisionOverride=entry.Value;bossOverrides.Clear();
            foreach(var entry in skyOverrides)if(entry.Key)entry.Key.DecisionOverride=entry.Value;skyOverrides.Clear();
            foreach(var entry in brainOverrides)if(entry.Key)entry.Key.DecisionOverride=entry.Value;brainOverrides.Clear();
            if(Package&&Package.player){Package.player.InfiniteHealthForTest=Package.player.InfiniteArmorForTest=false;Package.SetEnemiesFrozenForTest(false);foreach(var enemy in Package.Opponents){if(!enemy)continue;enemy.MinimumHealthForTest=0;}}
        }
        public void ResetBattle()
        {
            Touch();var clash=FindAnyObjectByType<ExecutionClashController>();if(clash&&clash.Running)throw new InvalidOperationException(Loc.Get("admin.waitTurn"));
            // Reloading the canonical scene resets sockets, coroutines, VFX and cameras together.
            SceneLoadingOverlay.Load(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path);
        }
        void LateUpdate()
        {
            if(!Package)return;
            if(!Allowed){if(Used||stepping||speedChanged||bossOverrides.Count+skyOverrides.Count+brainOverrides.Count>0)ResetFlags();if(owner!=AuthSession.PlayerId)owner=AuthSession.PlayerId;return;}
            if(stepping){if(Acting&&Acting!=Package.player)seenEnemy=true;else if(seenEnemy&&Acting==Package.player)stepping=false;}
            if(Used)Apply();
        }
        void Apply()
        {
            if(!Package||!Package.player)return;Package.player.InfiniteHealthForTest=InfiniteHP||NoEnemyDamage;Package.player.InfiniteArmorForTest=InfiniteArmor||NoEnemyDamage;
            if(InfiniteBurst&&!Package.ExecutionActive)Package.FillBurst();Package.SetEnemiesFrozenForTest(FreezeEnemies&&!stepping);
            foreach(var enemy in Package.Opponents)if(enemy)enemy.MinimumHealthForTest=EnemiesImmortal?1:0;
        }
        void RestoreSpeed(){if(!speedChanged)return;speedChanged=false;GameSettingsManager.Current.battleSpeed=originalSpeed;GameSettingsManager.Apply(false);}
        void OnDestroy(){RestoreSpeed();if(Current==this)Current=null;}
    }
}
