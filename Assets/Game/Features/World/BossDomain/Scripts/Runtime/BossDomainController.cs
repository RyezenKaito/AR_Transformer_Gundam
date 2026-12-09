using System;
using System.Collections;
using System.Collections.Generic;
using GundamGame.CombatDemo;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace GundamGame.BossDomain
{
    /// <summary>
    /// Master orchestrator for Map 6 Final Boss (CH-6 CHALLENGE):
    /// - Decorates the single Giant Boss (1.58x) + mounts Top Boss HP Bar with 50% threshold
    /// - Intercepts Boss turn when Boss HP <= 50% (once per battle)
    /// - Plays URP Gaussian Blur + Warp transition -> loads FactoryAuditionDomain Additive
    /// - Runs 15s Audition minigame -> applies -50% HP to Boss (Win) or Player (Fail >3 mistakes)
    /// - Plays Exit Blur transition -> restores Orbital Frontier with 100% battle state & Deep Bot AI intact!
    /// - Includes [F9] / clickable Demo button for instant presentation testing!
    /// </summary>
    public sealed class BossDomainController : MonoBehaviour
    {
        BossDomainConfig config;
        CharacterBattlePackage package;
        DemoFighter bossFighter;
        BossVisualDecorator bossVisual;
        BossHudBar bossHud;
        BossDomainTransitionFX transitionFx;
        AuditionMinigameController audition;
        Canvas storyBattleHudCanvas;

        bool domainTriggered;
        bool domainRunning;
        GUIStyle demoPillStyle;

        public bool IsDomainRunning => domainRunning;

        // Campaign finisher mode: the lethal hit on a Challenge-style boss opens the Audition domain.
        GundamGame.Challenge.ChallengeBossController finisherBoss;
        bool finisherMode;
        public bool IsFinisherMode => finisherMode;

        /// <summary>
        /// Campaign boss finisher: no 50% trigger and no extra boss bar. When the boss takes a lethal hit
        /// (ChallengeBossController.ClashOnLethal) the Audition domain runs; win = boss destroyed,
        /// lose = boss recovers (ChallengeBossController.LethalClashRecovery) and the fight continues.
        /// </summary>
        public void BindFinisher(CharacterBattlePackage pkg, GundamGame.Challenge.ChallengeBossController boss, Canvas battleHudCanvas, TMP_FontAsset font = null)
        {
            package = pkg;
            finisherBoss = boss;
            bossFighter = boss.fighter ? boss.fighter : boss.GetComponent<DemoFighter>();
            storyBattleHudCanvas = battleHudCanvas;
            finisherMode = true;
            config = Resources.Load<BossDomainConfig>("BossDomainConfig");
            if (!config) config = BossDomainConfig.CreateRuntimeDefault();
            transitionFx = gameObject.AddComponent<BossDomainTransitionFX>();
            transitionFx.Initialize(font);
            transitionFx.WinBanner = "KẾT LIỄU THÀNH CÔNG  //  BOSS BỊ HẠ!";
            transitionFx.LoseBanner = "KẾT LIỄU THẤT BẠI  //  BOSS HỒI PHỤC!";
            transitionFx.ReturnBanner = "ĐANG QUAY LẠI CHIẾN TRƯỜNG...";
            audition = gameObject.AddComponent<AuditionMinigameController>();
            audition.Initialize(config, font);
            audition.WinTitle = "THẮNG VŨ ĐIỆU!  //  BOSS BỊ HẠ";
            audition.LoseTitle = "THẤT BẠI VŨ ĐIỆU!  //  BOSS HỒI 25% HP";
            boss.ClashOnLethal = true;
            boss.ClashRequested += OnFinisherRequested;
        }

        void OnFinisherRequested()
        {
            if (domainRunning || !finisherBoss) return;
            StartCoroutine(ExecuteFactoryAuditionSequence(resumeTurnFlowOnExit: false));
        }

        void OnDestroy()
        {
            if (finisherBoss) finisherBoss.ClashRequested -= OnFinisherRequested;
        }

        public void Bind(CharacterBattlePackage pkg, DemoFighter boss, Canvas battleHudCanvas, TMP_FontAsset font = null)
        {
            package = pkg;
            bossFighter = boss;
            storyBattleHudCanvas = battleHudCanvas;

            config = Resources.Load<BossDomainConfig>("BossDomainConfig");
            if (!config) config = BossDomainConfig.CreateRuntimeDefault();

            // Bind can happen before an inactive roster receives Awake.
            var authoredStoryBoss=boss.GetComponent<GundamGame.Story.Boss.SkyDefenderBoss>();
            var authoredChallengeBoss=boss.GetComponent<GundamGame.Challenge.ChallengeBossController>();
            bool isAuthoredBoss = authoredStoryBoss || authoredChallengeBoss;
            if(authoredStoryBoss)authoredStoryBoss.NativeAuditionBound=true;
            if(authoredChallengeBoss)authoredChallengeBoss.NativeAuditionBound=true;
            float appliedScale = isAuthoredBoss ? config.customBossScale : config.bossScale;
            bossVisual = BossVisualDecorator.Apply(boss.gameObject, appliedScale, recolorMaterials: !isAuthoredBoss);

            bossHud = gameObject.AddComponent<BossHudBar>();
            string hudName = isAuthoredBoss ? boss.displayName : (!string.IsNullOrEmpty(config.bossDisplayName) ? config.bossDisplayName : boss.displayName);
            bossHud.Bind(boss, hudName, config.bossSubtitle, config.domainTriggerHpRatio, font);

            transitionFx = gameObject.AddComponent<BossDomainTransitionFX>();
            transitionFx.Initialize(font);

            audition = gameObject.AddComponent<AuditionMinigameController>();
            audition.Initialize(config, font);

            package.SetEnemyTurnInterceptor(TryInterceptBossTurn);
        }

        void Update()
        {
            if (!bossFighter || domainTriggered || domainRunning || !package || package.Victory || package.Defeat) return;

            var kb = Keyboard.current;
            if (!finisherMode && kb != null && kb.f9Key.wasPressedThisFrame && GundamGame.Administration.AdminAuthorizationService.IsAdmin)
                TriggerDemoDomainNow();
        }

        public void StartAdminTest(){GundamGame.Administration.AdminAuthorizationService.Demand();if(domainRunning)return;
            if(finisherMode){if(bossFighter&&bossFighter.IsAlive)bossFighter.ReceivePreciseCombatHit(bossFighter.maxHealth*10f,0,1,0);return;}
            domainTriggered=false;TriggerDemoDomainNow();}
        public void ForceAdminResult(bool won){if(audition)audition.ForceResult(won);}
        public void TriggerDemoDomainNow()
        {
            if (domainTriggered || domainRunning || !bossFighter || !bossFighter.IsAlive) return;
            if(GundamGame.Administration.BattleDebugSession.Current)GundamGame.Administration.BattleDebugSession.Current.Touch();
            // Bring Boss smoothly right to 49% HP if still above 50% so threshold rule is authentically honored!
            int targetHp = Mathf.Max(1, Mathf.FloorToInt(bossFighter.maxHealth * (config.domainTriggerHpRatio - 0.01f)));
            if (bossFighter.Health > targetHp)
                bossFighter.TakeDamage(bossFighter.Health - targetHp);
            domainTriggered = true;
            StartCoroutine(ExecuteFactoryAuditionSequence(resumeTurnFlowOnExit: false));
        }

        bool TryInterceptBossTurn(DemoFighter actingEnemy)
        {
            if (domainTriggered || domainRunning || !bossFighter || actingEnemy != bossFighter || !bossFighter.IsAlive)
                return false;

            float hpRatio = bossFighter.Health / (float)Mathf.Max(1, bossFighter.maxHealth);
            if (hpRatio > config.domainTriggerHpRatio)
                return false;

            domainTriggered = true;
            StartCoroutine(ExecuteFactoryAuditionSequence(resumeTurnFlowOnExit: true));
            return true;
        }

        IEnumerator ExecuteFactoryAuditionSequence(bool resumeTurnFlowOnExit)
        {
            domainRunning = true;
            package.SetPaused(true);
            if (bossHud) bossHud.MarkDomainTriggered();
            if (bossVisual) bossVisual.SetEnraged(true);

            // Pre-load FactoryAuditionDomain Additive asynchronously while Enter Blur runs!
            string scenePath = config.factoryDomainScenePath;
            bool canLoadFactory = Application.CanStreamedLevelBeLoaded(scenePath);
            AsyncOperation loadOp = null;
            if (canLoadFactory)
            {
                loadOp = SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
                if (loadOp != null) loadOp.allowSceneActivation = true;
            }

            // Saved combat transforms & hidden orbital backdrop objects
            Vector3 savedPlayerPos = package.player.transform.position;
            Quaternion savedPlayerRot = package.player.transform.rotation;
            Vector3 savedBossPos = bossFighter.transform.position;
            Quaternion savedBossRot = bossFighter.transform.rotation;
            bool savedBattleCamEnabled = package.battleCamera && package.battleCamera.enabled;

            Camera domainCam = null;
            Light[] domainSpotlights = Array.Empty<Light>();
            Transform[] domainBeatRings = Array.Empty<Transform>();
            Transform factoryRoot = null;
            Scene loadedFactoryScene = default;
            var hiddenOrbitalObjects = new List<GameObject>();

            // Wait briefly for additive scene before midpoint swap if still loading
            if (loadOp != null)
            {
                while (!loadOp.isDone) yield return null;
                loadedFactoryScene = SceneManager.GetSceneByPath(scenePath);
                if (loadedFactoryScene.IsValid())
                {
                    foreach (var r in loadedFactoryScene.GetRootGameObjects())
                    {
                        if (r.name == "FactoryDomainRoot") factoryRoot = r.transform;
                        r.SetActive(false); // keep hidden until exact Blur/Flash peak!
                    }
                }
            }

            // 1. ENTER BLUR & DOMAIN WARP TRANSITION (swaps at exact peak flash!)
            yield return transitionFx.PlayEnterTransition(
                onMidpointSwap: () =>
                {
                    if (storyBattleHudCanvas) storyBattleHudCanvas.enabled = false;
                    if (bossHud) bossHud.SetVisible(false);

                    // Hide Orbital Frontier environment roots cleanly (preserve StoryArenaHost & Battle Roster!)
                    var mainScene = gameObject.scene;
                    foreach (var root in mainScene.GetRootGameObjects())
                    {
                        if (root == gameObject || root.name == "Story Battle Roster" ||
                            root.GetComponent<BossDomainController>() || root.GetComponentInChildren<CharacterBattlePackage>())
                            continue;
                        if (root.activeSelf)
                        {
                            root.SetActive(false);
                            hiddenOrbitalObjects.Add(root);
                        }
                    }

                    Vector3 playerStagePos = new Vector3(0f, 0f, -3.4f) + config.additiveSceneOffset;
                    Vector3 bossStagePos = new Vector3(0f, 0f, 3.4f) + config.additiveSceneOffset;
                    Quaternion playerStageRot = Quaternion.Euler(0f, 0f, 0f);
                    Quaternion bossStageRot = Quaternion.Euler(0f, 180f, 0f);

                    if (loadedFactoryScene.IsValid())
                    {
                        foreach (var r in loadedFactoryScene.GetRootGameObjects())
                        {
                            r.SetActive(true);
                            if (r.name == "FactoryDomainRoot")
                            {
                                factoryRoot = r.transform;
                                factoryRoot.position = config.additiveSceneOffset;
                            }
                        }

                        if (factoryRoot)
                        {
                            var pAnchor = factoryRoot.Find("AuditionStageAnchor/PlayerSpot");
                            var bAnchor = factoryRoot.Find("AuditionStageAnchor/BossSpot");
                            if (pAnchor) { playerStagePos = pAnchor.position; playerStageRot = pAnchor.rotation; }
                            if (bAnchor) { bossStagePos = bAnchor.position; bossStageRot = bAnchor.rotation; }

                            var camTr = factoryRoot.Find("AuditionStageAnchor/DomainCamera");
                            if (camTr) domainCam = camTr.GetComponent<Camera>();
                            var allLights = factoryRoot.GetComponentsInChildren<Light>(true);
                            var pulseLights = new List<Light>(allLights.Length);
                            for (int li = 0; li < allLights.Length; li++)
                                if (allLights[li] && allLights[li].type != LightType.Directional)
                                    pulseLights.Add(allLights[li]);
                            domainSpotlights = pulseLights.ToArray();
                            var ringList = new List<Transform>(4);
                            foreach (var rn in new[] { "AuditionStageAnchor/OuterBeatRing", "AuditionStageAnchor/InnerBossRing", "AuditionStageAnchor/PlayerSpot/PlayerRing", "AuditionStageAnchor/BossSpot/BossRing" })
                            {
                                var rt = factoryRoot.Find(rn);
                                if (rt) ringList.Add(rt);
                            }
                            domainBeatRings = ringList.ToArray();
                        }
                    }

                    package.player.transform.SetPositionAndRotation(playerStagePos, playerStageRot);
                    bossFighter.transform.SetPositionAndRotation(bossStagePos, bossStageRot);

                    if (domainCam)
                    {
                        if (package.battleCamera) package.battleCamera.enabled = false;
                        domainCam.enabled = true;
                    }
                },
                sfxSource: audition.SfxSource,
                bassDrop: audition.BassDropClip);

            // 2. RUN 15-SECOND AUDITION ONLINE RHYTHM BATTLE (with 3D Camera Shake + Floor Beat Rings!)
            AuditionResult result = default;
            yield return audition.RunMinigame(
                config,
                package.player.transform,
                bossFighter.transform,
                domainSpotlights,
                r => result = r,
                domainCamera: domainCam,
                stageBeatRings: domainBeatRings);

            // 3. APPLY EXACT -50% HP PENALTY TO BOSS (WIN) OR PLAYER (LOSE)
            if (finisherMode)
            {
                // Campaign finisher: win destroys the boss, lose lets it recover.
                if (finisherBoss) finisherBoss.ResolveClash(result.playerWon);
                // Drop any remaining Ultimate hits so they do not land after the domain.
                if (package.unicorn) package.unicorn.CompleteChallengeExecution();
                if (package.extreme) package.extreme.CompleteChallengeExecution();
                if (package.rouge && package.rouge.presentation) package.rouge.presentation.CompleteExecutionClash();
            }
            else if (result.playerWon)
            {
                int dmg = config.bossPenaltyMode == DomainHpPenaltyMode.PercentOfMaxHp
                    ? Mathf.CeilToInt(bossFighter.maxHealth * config.hpPenaltyFraction)
                    : Mathf.CeilToInt(bossFighter.Health * config.hpPenaltyFraction);
                bossFighter.TakeDamage(Mathf.Max(1, dmg));
            }
            else
            {
                int dmg = config.playerPenaltyMode == DomainHpPenaltyMode.PercentOfMaxHp
                    ? Mathf.CeilToInt(package.player.maxHealth * config.hpPenaltyFraction)
                    : Mathf.CeilToInt(package.player.Health * config.hpPenaltyFraction);
                package.player.ReceivePreciseCombatHit(Mathf.Max(1, dmg), 0f, 1f, config.playerHealthFloor);
            }

            // 4. EXIT BLUR & SHATTER TRANSITION BACK TO ORBITAL FRONTIER!
            yield return transitionFx.PlayExitTransition(
                result.playerWon,
                onMidpointRestore: () =>
                {
                    if (domainCam) domainCam.enabled = false;
                    if (package.battleCamera) package.battleCamera.enabled = savedBattleCamEnabled;

                    package.player.transform.SetPositionAndRotation(savedPlayerPos, savedPlayerRot);
                    bossFighter.transform.SetPositionAndRotation(savedBossPos, savedBossRot);

                    for (int i = 0; i < hiddenOrbitalObjects.Count; i++)
                        if (hiddenOrbitalObjects[i]) hiddenOrbitalObjects[i].SetActive(true);
                    hiddenOrbitalObjects.Clear();

                    if (storyBattleHudCanvas) storyBattleHudCanvas.enabled = true;
                    if (bossHud) bossHud.SetVisible(true);
                },
                sfxSource: audition.SfxSource,
                bassDrop: audition.BassDropClip);

            // Cleanly unload additive Factory scene
            if (loadedFactoryScene.IsValid())
                yield return SceneManager.UnloadSceneAsync(loadedFactoryScene);

            domainRunning = false;
            package.SetPaused(false);
            if (resumeTurnFlowOnExit || !bossFighter.IsAlive || !package.player.IsAlive)
                package.ResumeAfterExternalDomain();
        }

        void OnGUI()
        {
            if(finisherMode || !GundamGame.Administration.AdminAuthorizationService.IsAdmin)return;
            if (domainTriggered || domainRunning || !bossFighter || !bossFighter.IsAlive || !package || package.Cinematic || package.Victory || package.Defeat)
                return;

            if (demoPillStyle == null)
            {
                demoPillStyle = new GUIStyle(GUI.skin.button) { fontSize = 12, fontStyle = FontStyle.Bold };
                demoPillStyle.normal.textColor = new Color(1f, 0.85f, 0.34f);
            }
            // Clickable Demo button right beside AI HUD [B/F3] so presenter can test Factory Audition anytime!
            float w = 176f, h = 28f;
            if (GUI.Button(new Rect((Screen.width * 0.5f) + 76f, 12f, w, h), GundamGame.Loc.Text("THỬ VŨ ĐIỆU [F9]"), demoPillStyle))
                TriggerDemoDomainNow();
        }
    }
}
