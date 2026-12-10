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
        bool waitingCoopTeammates;
        string coopWaitStatus = "";
        GUIStyle demoPillStyle, coopWaitBoxStyle, coopWaitTitleStyle, coopWaitSubStyle;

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
            GundamLobby.OnlineBattleSync.DomainStartReceived -= OnRemoteCoopDomainStart;
            GundamLobby.OnlineBattleSync.CoopDomainRunning = false;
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
            bossHud.Bind(boss, hudName, config.bossSubtitle, config.domainTriggerHpRatio, font, battleHudCanvas);

            transitionFx = gameObject.AddComponent<BossDomainTransitionFX>();
            transitionFx.Initialize(font);

            audition = gameObject.AddComponent<AuditionMinigameController>();
            audition.Initialize(config, font);

            package.SetEnemyTurnInterceptor(TryInterceptBossTurn);
            GundamLobby.OnlineBattleSync.DomainStartReceived += OnRemoteCoopDomainStart;
            var existingDomain = GundamLobby.OnlineBattleSync.LatestDomainState;
            if (existingDomain != null && existingDomain.active && !domainTriggered)
                OnRemoteCoopDomainStart(existingDomain);
        }

        void OnRemoteCoopDomainStart(GundamLobby.OnlineBattleSync.DomainStateDto domain)
        {
            if (finisherMode || domainTriggered || domainRunning || !bossFighter || !bossFighter.IsAlive || !package || package.Victory || package.Defeat)
                return;
            // Dead or non-participating pilots NEVER enter Audition and NEVER block alive teammates!
            if (package.player && !package.player.IsAlive) return;
            if (!GundamLobby.OnlineBattleSync.IsLocalPilotInDomain(domain)) return;
            domainTriggered = true;
            StartCoroutine(ExecuteFactoryAuditionSequence(resumeTurnFlowOnExit: false));
        }

        void Update()
        {
            if (!bossFighter || domainTriggered || domainRunning || !package || package.Victory || package.Defeat) return;
            if (package.player && !package.player.IsAlive) return;

            // Safety fallback: if server already activated Co-op Audition (e.g., while client was still loading/paused), join immediately.
            if (!finisherMode && GundamLobby.OnlineBattleSync.IsCoopOnline)
            {
                var remoteDomain = GundamLobby.OnlineBattleSync.LatestDomainState;
                if (remoteDomain != null && remoteDomain.active && !remoteDomain.resolved)
                {
                    OnRemoteCoopDomainStart(remoteDomain);
                    return;
                }
            }

            var kb = Keyboard.current;
            bool adminDemoAllowed = GundamGame.Administration.AdminAuthorizationService.IsAdmin
                && (!GundamLobby.OnlineSquadPanel.LastLaunchedRoomIsActive() || GundamLobby.OnlineSquadPanel.IsAllAdminCoopDemoRoom());
            if (!finisherMode && kb != null && kb.f9Key.wasPressedThisFrame && adminDemoAllowed)
                TriggerDemoDomainNow();
        }

        public void StartAdminTest(){GundamGame.Administration.AdminAuthorizationService.Demand();if(domainRunning)return;
            if(finisherMode){if(bossFighter&&bossFighter.IsAlive)bossFighter.ReceivePreciseCombatHit(bossFighter.maxHealth*10f,0,1,0);return;}
            domainTriggered=false;TriggerDemoDomainNow();}
        public void ForceAdminResult(bool won){if(audition)audition.ForceResult(won);}
        public void TriggerDemoDomainNow()
        {
            if (domainTriggered || domainRunning || !bossFighter || !bossFighter.IsAlive) return;
            if (package && package.player && !package.player.IsAlive) return;
            if(GundamGame.Administration.BattleDebugSession.Current)GundamGame.Administration.BattleDebugSession.Current.Touch();
            if (GundamLobby.OnlineBattleSync.IsCoopOnline)
            {
                GundamLobby.OnlineBattleSync.NotifyCoopDomainStart(force: true, triggerRatio: config.domainTriggerHpRatio);
            }
            else
            {
                // Bring Boss smoothly right to 49% HP if still above 50% so threshold rule is authentically honored!
                int targetHp = Mathf.Max(1, Mathf.FloorToInt(bossFighter.maxHealth * (config.domainTriggerHpRatio - 0.01f)));
                if (bossFighter.Health > targetHp)
                    bossFighter.TakeDamage(bossFighter.Health - targetHp);
            }
            domainTriggered = true;
            StartCoroutine(ExecuteFactoryAuditionSequence(resumeTurnFlowOnExit: false));
        }

        bool TryInterceptBossTurn(DemoFighter actingEnemy)
        {
            if (domainTriggered || domainRunning || !bossFighter || actingEnemy != bossFighter || !bossFighter.IsAlive)
                return false;
            if (package && package.player && !package.player.IsAlive)
                return false;

            float hpRatio = bossFighter.Health / (float)Mathf.Max(1, bossFighter.maxHealth);
            if (hpRatio > config.domainTriggerHpRatio)
                return false;

            if (GundamLobby.OnlineBattleSync.IsCoopOnline)
                GundamLobby.OnlineBattleSync.NotifyCoopDomainStart(force: false, triggerRatio: config.domainTriggerHpRatio);

            domainTriggered = true;
            StartCoroutine(ExecuteFactoryAuditionSequence(resumeTurnFlowOnExit: true));
            return true;
        }

        IEnumerator ExecuteFactoryAuditionSequence(bool resumeTurnFlowOnExit)
        {
            domainRunning = true;
            GundamLobby.OnlineBattleSync.CoopDomainRunning = true;
            package.SetPaused(true);
            if (bossHud) bossHud.MarkDomainTriggered();
            if (bossVisual) bossVisual.SetEnraged(true);

            // Pre-load FactoryAuditionDomain Additive asynchronously while Enter Blur runs!
            string scenePath = config.factoryDomainScenePath;
            string sceneName = System.IO.Path.GetFileNameWithoutExtension(scenePath);
            bool canLoadByPath = !string.IsNullOrEmpty(scenePath) && Application.CanStreamedLevelBeLoaded(scenePath);
            bool canLoadByName = !string.IsNullOrEmpty(sceneName) && Application.CanStreamedLevelBeLoaded(sceneName);
            AsyncOperation loadOp = null;
            if (canLoadByPath)
            {
                loadOp = SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
                if (loadOp != null) loadOp.allowSceneActivation = true;
            }
            else if (canLoadByName)
            {
                loadOp = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
                if (loadOp != null) loadOp.allowSceneActivation = true;
            }
            else
            {
                Debug.LogWarning($"[BossDomainController] Scene '{scenePath}' / '{sceneName}' is not in Build Settings — running Audition in-place so Boss stays visible.");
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
                if (!loadedFactoryScene.IsValid() && !string.IsNullOrEmpty(sceneName))
                    loadedFactoryScene = SceneManager.GetSceneByName(sceneName);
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
                    GundamLobby.OnlineBattleSync.SetCoopHudVisible(false);

                    Vector3 playerStagePos = new Vector3(0f, 0f, -3.4f) + config.additiveSceneOffset;
                    Vector3 bossStagePos = new Vector3(0f, 0f, 3.4f) + config.additiveSceneOffset;
                    Quaternion playerStageRot = Quaternion.Euler(0f, 0f, 0f);
                    Quaternion bossStageRot = Quaternion.Euler(0f, 180f, 0f);

                    // Only hide Orbital backdrop & move fighters to y=-200 if FactoryAuditionDomain actually loaded with a valid camera.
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

                    if (loadedFactoryScene.IsValid() && domainCam)
                    {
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

                        package.player.transform.SetPositionAndRotation(playerStagePos, playerStageRot);
                        bossFighter.transform.SetPositionAndRotation(bossStagePos, bossStageRot);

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

            // 3. APPLY OUTCOME:
            //    - Online Co-op: submit result to authoritative Server, wait for teammates to finish,
            //      then let Server apply the single aggregated Boss outcome (2/2=-50%+Break, 1/2=-25%, 0/2=+25% Armor)
            //      so Boss HP is NEVER double-subtracted!
            //    - Solo / Offline: apply classic local -50% HP to Boss (Win) or Player (Lose).
            bool exitWinBanner = result.playerWon;
            if (finisherMode)
            {
                // Campaign finisher: win destroys the boss, lose lets it recover.
                if (finisherBoss) finisherBoss.ResolveClash(result.playerWon);
                // Drop any remaining Ultimate hits so they do not land after the domain.
                if (package.unicorn) package.unicorn.CompleteChallengeExecution();
                if (package.extreme) package.extreme.CompleteChallengeExecution();
                if (package.rouge && package.rouge.presentation) package.rouge.presentation.CompleteExecutionClash();
            }
            else if (GundamLobby.OnlineBattleSync.IsCoopOnline)
            {
                int auditionScore = result.perfectCount * 100 + result.phrasesCleared * 50 + result.maxCombo * 10;
                GundamLobby.OnlineBattleSync.SubmitCoopDomainResult(result.playerWon, auditionScore, result.mistakes);

                // Wait for the HTTP submit first (fast when solo survivor 1/1; no waiting popup shown if alone!)
                float waitStart = Time.unscaledTime;
                const float maxWaitSeconds = 40f;
                GundamLobby.OnlineBattleSync.DomainStateDto resolvedState = null;

                while (Time.unscaledTime - waitStart < maxWaitSeconds)
                {
                    var dom = GundamLobby.OnlineBattleSync.LatestDomainState;
                    if (dom != null && dom.resolved)
                    {
                        resolvedState = dom;
                        break;
                    }
                    // If server rejected/404 (e.g. legacy backend or offline drop), exit immediately instead of stalling 40s!
                    if (GundamLobby.OnlineBattleSync.CoopDomainResultSent && GundamLobby.OnlineBattleSync.CoopDomainResultFailed && dom == null)
                        break;

                    int aliveTotal = (dom != null && dom.totalCount > 0)
                        ? dom.totalCount
                        : Mathf.Max(1, GundamLobby.OnlineBattleSync.AliveCoopParticipantCount);

                    // If only 1 alive pilot remains in Co-op, never wait for dead/departed teammates!
                    if (aliveTotal <= 1 && GundamLobby.OnlineBattleSync.CoopDomainResultSent)
                        break;

                    if (aliveTotal > 1 && (Time.unscaledTime - waitStart > 0.25f || GundamLobby.OnlineBattleSync.CoopDomainResultSent))
                    {
                        waitingCoopTeammates = true;
                        int rep = dom != null ? Mathf.Max(1, dom.reportedCount) : 1;
                        int rem = Mathf.Max(0, Mathf.CeilToInt(maxWaitSeconds - (Time.unscaledTime - waitStart)));
                        coopWaitStatus = $"ĐANG CHỜ ĐỒNG ĐỘI HOÀN THÀNH LÃNH ĐỊA...  ({rep}/{aliveTotal})  ·  {rem}s";
                    }
                    else
                    {
                        waitingCoopTeammates = false;
                    }
                    yield return null;
                }
                waitingCoopTeammates = false;

                if (resolvedState != null)
                {
                    exitWinBanner = resolvedState.winnersCount > 0;
                    if (!string.IsNullOrEmpty(resolvedState.summary))
                    {
                        transitionFx.WinBanner = resolvedState.summary;
                        transitionFx.LoseBanner = resolvedState.summary;
                    }
                    // Perfect Co-op break (all alive participants won): bonus Burst refill for local pilot!
                    if (result.playerWon && resolvedState.winnersCount >= resolvedState.totalCount && resolvedState.totalCount > 0)
                        package.FillBurst();
                }
                else
                {
                    // Solo-survivor / legacy-server fallback: apply normal local -50% HP to Boss (Win) or Player (Lose)
                    if (result.playerWon)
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
                }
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
                exitWinBanner,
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
                    GundamLobby.OnlineBattleSync.SetCoopHudVisible(true);
                },
                sfxSource: audition.SfxSource,
                bassDrop: audition.BassDropClip);

            // Cleanly unload additive Factory scene
            if (loadedFactoryScene.IsValid())
                yield return SceneManager.UnloadSceneAsync(loadedFactoryScene);

            domainRunning = false;
            GundamLobby.OnlineBattleSync.CoopDomainRunning = false;
            package.SetPaused(false);
            if (resumeTurnFlowOnExit || !bossFighter.IsAlive || !package.player.IsAlive)
                package.ResumeAfterExternalDomain();
        }

        void OnGUI()
        {
            if (waitingCoopTeammates)
            {
                if (coopWaitBoxStyle == null)
                {
                    coopWaitBoxStyle = new GUIStyle(GUI.skin.box);
                    coopWaitTitleStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                    coopWaitTitleStyle.normal.textColor = new Color(0.28f, 0.94f, 1f);
                    coopWaitSubStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                    coopWaitSubStyle.normal.textColor = new Color(1f, 0.88f, 0.45f);
                }
                float bw = Mathf.Min(Screen.width - 40f, 680f), bh = 104f;
                var rect = new Rect((Screen.width - bw) * 0.5f, (Screen.height - bh) * 0.5f, bw, bh);
                Color prev = GUI.color;
                GUI.color = new Color(0.02f, 0.05f, 0.10f, 0.92f);
                GUI.DrawTexture(rect, Texture2D.whiteTexture);
                GUI.color = prev;
                GUI.Box(rect, "", coopWaitBoxStyle);
                GUI.Label(new Rect(rect.x + 16f, rect.y + 14f, rect.width - 32f, 36f), "ĐỒNG BỘ LÃNH ĐỊA TỔ ĐỘI", coopWaitTitleStyle);
                GUI.Label(new Rect(rect.x + 16f, rect.y + 54f, rect.width - 32f, 34f), coopWaitStatus, coopWaitSubStyle);
                return;
            }
            bool adminDemoAllowed = GundamGame.Administration.AdminAuthorizationService.IsAdmin
                && (!GundamLobby.OnlineSquadPanel.LastLaunchedRoomIsActive() || GundamLobby.OnlineSquadPanel.IsAllAdminCoopDemoRoom());
            if(finisherMode || !adminDemoAllowed || (package && package.player && !package.player.IsAlive))return;
            if (domainTriggered || domainRunning || !bossFighter || !bossFighter.IsAlive || !package || package.Cinematic || package.Victory || package.Defeat)
                return;

            if (demoPillStyle == null)
            {
                demoPillStyle = new GUIStyle(GUI.skin.button) { fontSize = 12, fontStyle = FontStyle.Bold };
                demoPillStyle.normal.textColor = new Color(1f, 0.85f, 0.34f);
            }
            // Compact responsive button right beside AI HUD [B/F3] cleanly above BossBarPanel on every resolution
            float uiScale = Mathf.Clamp(Screen.height / 1080f, 0.62f, 1.15f);
            float h = Mathf.Round(Mathf.Clamp(28f * uiScale, 20f, 30f));
            float w = Mathf.Round(176f * uiScale);
            float y = Mathf.Round(Mathf.Max(4f, 10f * uiScale));
            demoPillStyle.fontSize = Mathf.RoundToInt(Mathf.Clamp(12f * uiScale, 10f, 13f));
            if (GUI.Button(new Rect((Screen.width * 0.5f) + Mathf.Round(74f * uiScale), y, w, h), GundamGame.Loc.Text("THỬ VŨ ĐIỆU [F9]"), demoPillStyle))
                TriggerDemoDomainNow();
        }
    }
}
