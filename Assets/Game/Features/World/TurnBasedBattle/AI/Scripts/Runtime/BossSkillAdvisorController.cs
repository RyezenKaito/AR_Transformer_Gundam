using System;
using GundamGame.BossDomain;
using GundamGame.CombatDemo;
using GundamGame.Unicorn;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TurnBasedBattle.AI
{
    /// <summary>
    /// Live runtime orchestrator for the Deep Tactical Skill Advisor (GundamSkillAdvisor.onnx):
    /// - Automatically activates on High-Threat encounters (Boss, Final Domain Boss, Challenge, Elite HP, Lv >= 15)
    /// - Can be toggled anytime with [H] (or HUD toggle button)
    /// - Tracks 6-turn Boss/Enemy behavior history for GRU inference
    /// - Runs Multi-Target Joint (Skill*, Target*) ONNX inference once per PlayerTurn / burst / target change (< 1.5 ms)
    /// - Exposes [F4] Live ONNX Telemetry Panel with ONNX vs. Heuristic switch for capstone defense demos!
    /// </summary>
    public sealed class BossSkillAdvisorController : MonoBehaviour
    {
        public static BossSkillAdvisorController Active { get; private set; }
        public static event Action<SkillAdviceResult, bool> AdviceChanged;

        CharacterBattlePackage package;
        CharacterCombatProfile profile;
        DemoFighter[] opponents;
        BossDomainController domainController;

        SentisSkillAdvisorPolicy policy;
        readonly SkillAdvisorObservation obsBuffer = new SkillAdvisorObservation();
        readonly float[] bossHistory = new float[SkillAdvisorObservation.HistoryLen * SkillAdvisorObservation.HistoryDim];
        readonly bool[] lockedSkills = new bool[SkillAdvisorObservation.NumSkills];

        public SkillAdviceResult LatestAdvice { get; private set; }
        public bool IsHighThreatEncounter { get; private set; }
        public bool AdvisorVisible { get; private set; }
        public bool ShowTelemetryPanel { get; set; }

        int levelGlobal = 15;
        bool isFinalDomainBossBattle;
        int turnCounter = 1;
        float recentEnemyDmgRatio;
        int lastPlayerHp;
        float lastPlayerArmor;
        int lastEnemyTotalHp;
        int lastBurst = -1;
        bool wasPlayerTurn;
        bool subscribed;

        GUIStyle boxStyle, titleStyle, labelStyle, smallStyle, buttonStyle, activeButtonStyle;

        public void Bind(
            CharacterBattlePackage pkg,
            CharacterCombatProfile combatProfile,
            DemoFighter[] enemies,
            int globalLevel,
            bool isBossStage,
            bool isChallengeMode,
            bool isFinalDomainBoss,
            BossDomainController bossDomain = null)
        {
            package = pkg;
            profile = combatProfile;
            opponents = enemies;
            levelGlobal = Mathf.Clamp(globalLevel, 1, 30);
            isFinalDomainBossBattle = isFinalDomainBoss;
            domainController = bossDomain;

            bool highHpEnemy = false;
            int playerMaxHp = (package != null && package.player != null) ? Mathf.Max(1, package.player.maxHealth) : 500;
            if (opponents != null)
            {
                for (int i = 0; i < opponents.Length; i++)
                {
                    var e = opponents[i];
                    if (e == null) continue;
                    if (e.StoryBoss != null || e.ChallengeBoss != null || e.maxHealth >= playerMaxHp * 1.20f)
                        highHpEnemy = true;
                }
            }

            IsHighThreatEncounter = isBossStage || isChallengeMode || isFinalDomainBoss || highHpEnemy || levelGlobal >= 15;
            AdvisorVisible = IsHighThreatEncounter;

            Array.Clear(bossHistory, 0, bossHistory.Length);
            Array.Clear(lockedSkills, 0, lockedSkills.Length);
            turnCounter = 1;
            recentEnemyDmgRatio = 0f;
            lastPlayerHp = (package != null && package.player != null) ? package.player.Health : playerMaxHp;
            lastPlayerArmor = (package != null && package.player != null) ? package.player.Armor : 0f;
            lastEnemyTotalHp = ComputeTotalEnemyHp();

            policy?.Dispose();
            policy = new SentisSkillAdvisorPolicy();

            SubscribeEvents(true);
            Active = this;
        }

        public void SetSkillLocked(int skillIndex, bool locked)
        {
            if (skillIndex < 0 || skillIndex >= lockedSkills.Length) return;
            if (lockedSkills[skillIndex] == locked) return;
            lockedSkills[skillIndex] = locked;
            if (IsPlayerTurnNow()) RefreshAdviceNow();
        }

        public void ToggleAdvisorVisible()
        {
            AdvisorVisible = !AdvisorVisible;
            if (AdvisorVisible && IsPlayerTurnNow())
                RefreshAdviceNow();
            else
                AdviceChanged?.Invoke(LatestAdvice, ShouldDisplayToHud());
        }

        public bool ShouldDisplayToHud()
        {
            if (!AdvisorVisible || package == null || package.Cinematic || package.Victory || package.Defeat)
                return false;
            if (domainController != null && domainController.IsDomainRunning)
                return false;
            return IsPlayerTurnNow() && LatestAdvice != null;
        }

        void SubscribeEvents(bool add)
        {
            if (package == null) return;
            if (add && subscribed) return;
            if (!add && !subscribed) return;
            subscribed = add;

            if (add)
            {
                if (package.extreme) package.extreme.ReactionResolved += OnReaction;
                else if (package.unicorn) package.unicorn.ReactionResolved += OnReaction;
                else if (package.rouge) package.rouge.ReactionResolved += OnReaction;
            }
            else
            {
                if (package.extreme) package.extreme.ReactionResolved -= OnReaction;
                else if (package.unicorn) package.unicorn.ReactionResolved -= OnReaction;
                else if (package.rouge) package.rouge.ReactionResolved -= OnReaction;
            }
        }

        bool lastReactionMitigated;

        void OnReaction(BattleReactionResult reaction)
        {
            lastReactionMitigated = reaction == BattleReactionResult.Dodge ||
                                    reaction == BattleReactionResult.FullBlock ||
                                    reaction == BattleReactionResult.HalfBlock;
        }

        void Update()
        {
            if (package == null || policy == null) return;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.hKey.wasPressedThisFrame) ToggleAdvisorVisible();
                if (kb.f4Key.wasPressedThisFrame) ShowTelemetryPanel = !ShowTelemetryPanel;
            }

            if (package.Victory || package.Defeat || package.Cinematic || (domainController != null && domainController.IsDomainRunning))
            {
                if (wasPlayerTurn)
                {
                    wasPlayerTurn = false;
                    AdviceChanged?.Invoke(LatestAdvice, false);
                }
                return;
            }

            bool playerTurn = IsPlayerTurnNow();
            int curBurst = SkillAdvisorStateExtractor.GetBurst(package);

            // Detect return to PlayerTurn after Enemy/Boss acted -> push Boss History entry & run ONNX once!
            if (playerTurn && !wasPlayerTurn)
            {
                if (turnCounter > 1 || lastPlayerHp != (package.player ? package.player.Health : lastPlayerHp))
                {
                    RecordEnemyTurnToHistory();
                }
                turnCounter++;
                lastBurst = curBurst;
                RefreshAdviceNow();
            }
            else if (playerTurn && curBurst != lastBurst)
            {
                lastBurst = curBurst;
                RefreshAdviceNow();
            }
            else if (!playerTurn && wasPlayerTurn)
            {
                // Snapshot vitals at end of player turn before enemy acts
                if (package.player != null)
                {
                    lastPlayerHp = package.player.Health;
                    lastPlayerArmor = package.player.Armor;
                }
                lastEnemyTotalHp = ComputeTotalEnemyHp();
                lastReactionMitigated = false;
                AdviceChanged?.Invoke(LatestAdvice, false);
            }

            wasPlayerTurn = playerTurn;
        }

        void RecordEnemyTurnToHistory()
        {
            if (package == null || package.player == null) return;
            int dmgTaken = Mathf.Max(0, lastPlayerHp - package.player.Health);
            recentEnemyDmgRatio = dmgTaken / (float)Mathf.Max(1, package.player.maxHealth);
            bool brokeArmor = lastPlayerArmor > 0.001f && package.player.ArmorBroken;

            bool anyGuarding = false;
            if (opponents != null)
            {
                for (int i = 0; i < opponents.Length; i++)
                    if (opponents[i] && opponents[i].IsAlive && opponents[i].TryGetComponent<EnemyBrain>(out var b) && b.Guarding)
                        anyGuarding = true;
            }

            int curEnemyHp = ComputeTotalEnemyHp();
            int totalMaxEnemyHp = Mathf.Max(1, ComputeTotalEnemyMaxHp());
            float bossHpLost = Mathf.Clamp01(Mathf.Max(0, lastEnemyTotalHp - curEnemyHp) / (float)totalMaxEnemyHp);
            float moveCat = anyGuarding ? 0.25f : (recentEnemyDmgRatio > 0.22f ? 1.0f : (recentEnemyDmgRatio > 0.10f ? 0.65f : 0.35f));

            // Shift 6x6 rolling window left by 1 turn (6 floats)
            int dim = SkillAdvisorObservation.HistoryDim;
            int total = bossHistory.Length;
            Array.Copy(bossHistory, dim, bossHistory, 0, total - dim);
            int tail = total - dim;
            bossHistory[tail + 0] = moveCat;
            bossHistory[tail + 1] = Mathf.Clamp01(recentEnemyDmgRatio * 2.5f);
            bossHistory[tail + 2] = brokeArmor ? 1f : 0f;
            bossHistory[tail + 3] = anyGuarding ? 1f : 0f;
            bossHistory[tail + 4] = lastReactionMitigated ? 1f : 0f;
            bossHistory[tail + 5] = Mathf.Clamp01(bossHpLost * 2.5f);
        }

        public void RefreshAdviceNow()
        {
            if (policy == null || package == null || profile == null) return;
            bool domainDone = false;
            LatestAdvice = policy.RecommendJoint(
                package, profile, opponents, bossHistory, lockedSkills,
                turnCounter, recentEnemyDmgRatio, levelGlobal,
                IsHighThreatEncounter, isFinalDomainBossBattle, domainDone, obsBuffer);
            AdviceChanged?.Invoke(LatestAdvice, ShouldDisplayToHud());
        }

        bool IsPlayerTurnNow()
        {
            if (package == null || package.Cinematic || package.Victory || package.Defeat) return false;
            if (package.extreme != null) return package.extreme.Ready && !package.extreme.Paused;
            if (package.unicorn != null) return package.unicorn.HasStarted && package.unicorn.CanChooseAction && !package.unicorn.IsPaused;
            if (package.rouge != null) return package.rouge.gameplayEnabled && package.rouge.Phase == RougeBattleDemo.BattlePhase.PlayerTurn;
            return false;
        }

        int ComputeTotalEnemyHp()
        {
            int sum = 0;
            if (opponents != null)
                for (int i = 0; i < opponents.Length; i++)
                    if (opponents[i] != null && opponents[i].IsAlive) sum += opponents[i].Health;
            return sum;
        }

        int ComputeTotalEnemyMaxHp()
        {
            int sum = 0;
            if (opponents != null)
                for (int i = 0; i < opponents.Length; i++)
                    if (opponents[i] != null) sum += opponents[i].maxHealth;
            return sum;
        }

        void OnDestroy()
        {
            SubscribeEvents(false);
            policy?.Dispose();
            policy = null;
            if (Active == this) Active = null;
        }

        // ─── [F4] Live Deep Advisor Telemetry Panel (For Capstone Jury Verification) ───

        void EnsureGuiStyles()
        {
            if (boxStyle != null) return;
            boxStyle = new GUIStyle(GUI.skin.box);
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold };
            titleStyle.normal.textColor = new Color(0.28f, 0.94f, 1f);
            labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold };
            labelStyle.normal.textColor = Color.white;
            smallStyle = new GUIStyle(GUI.skin.label) { fontSize = 11 };
            smallStyle.normal.textColor = new Color(0.82f, 0.90f, 0.96f);
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 11, fontStyle = FontStyle.Bold };
            activeButtonStyle = new GUIStyle(GUI.skin.button) { fontSize = 11, fontStyle = FontStyle.Bold };
            activeButtonStyle.normal.textColor = new Color(1f, 0.88f, 0.32f);
        }

        void OnGUI()
        {
            if (!ShowTelemetryPanel || package == null || policy == null) return;
            if (domainController != null && domainController.IsDomainRunning) return;

            EnsureGuiStyles();
            float w = 368f;
            float h = 316f;
            var rect = new Rect(Screen.width - w - 16f, 68f, w, h);

            var prev = GUI.color;
            GUI.color = new Color(0.02f, 0.05f, 0.10f, 0.93f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = prev;
            GUI.Box(rect, "", boxStyle);

            float x = rect.x + 12f;
            float y = rect.y + 8f;
            float iw = w - 24f;

            GUI.Label(new Rect(x, y, iw, 20f), "DEEP SKILL ADVISOR TELEMETRY  [F4]", titleStyle);
            y += 24f;

            // Live ONNX vs Heuristic comparison switch for Jury
            float bw = (iw - 6f) * 0.5f;
            if (GUI.Button(new Rect(x, y, bw, 24f), "ONNX PPO+GRU", !policy.ForceHeuristicMode ? activeButtonStyle : buttonStyle))
            {
                policy.ForceHeuristicMode = false;
                RefreshAdviceNow();
            }
            if (GUI.Button(new Rect(x + bw + 6f, y, bw, 24f), "Heuristic (So sánh)", policy.ForceHeuristicMode ? activeButtonStyle : buttonStyle))
            {
                policy.ForceHeuristicMode = true;
                RefreshAdviceNow();
            }
            y += 30f;

            string modelStat = policy.IsModelLoaded ? "ONNX SENTIS OK" : "FALLBACK";
            GUI.Label(new Rect(x, y, iw, 18f),
                $"Engine: [{modelStat}]  |  τ={policy.CalibratedTemperature:F2}  |  Threat={(IsHighThreatEncounter ? "BOSS/ELITE" : "THƯỜNG")}", smallStyle);
            y += 20f;

            if (LatestAdvice != null)
            {
                var a = LatestAdvice;
                string skName = (profile != null && profile.skills != null && a.recommendedSkillIndex < profile.skills.Length)
                    ? profile.skills[a.recommendedSkillIndex].displayName
                    : $"Skill {a.recommendedSkillIndex + 1}";
                GUI.Label(new Rect(x, y, iw, 20f),
                    $"Khuyên: [{a.recommendedSkillIndex + 1}] {skName}  |  Mục tiêu #{a.recommendedTargetIndex + 1}", labelStyle);
                y += 20f;
                GUI.Label(new Rect(x, y, iw, 18f),
                    $"P(Win)={a.winProbability * 100f:F1}%  |  Quét {a.evaluatedTargets} địch  |  {a.inferenceMs:F2} ms CPU", smallStyle);
                y += 22f;

                for (int s = 0; s < 4; s++)
                {
                    string sLabel = (profile != null && profile.skills != null && s < profile.skills.Length)
                        ? $"[{s + 1}] {profile.skills[s].displayName}"
                        : $"Skill {s + 1}";
                    if (sLabel.Length > 18) sLabel = sLabel.Substring(0, 18);
                    float p = Mathf.Clamp01(a.skillProbabilities[s]);
                    float q = Mathf.Clamp01(a.qValues[s]);

                    GUI.Label(new Rect(x, y, 134f, 18f), sLabel, smallStyle);
                    var barBg = new Rect(x + 136f, y + 3f, iw - 228f, 12f);
                    GUI.color = new Color(0.10f, 0.18f, 0.26f, 1f);
                    GUI.DrawTexture(barBg, Texture2D.whiteTexture);
                    GUI.color = s == a.recommendedSkillIndex ? new Color(1f, 0.84f, 0.28f, 1f) : new Color(0.24f, 0.80f, 0.96f, 0.82f);
                    GUI.DrawTexture(new Rect(barBg.x, barBg.y, barBg.width * p, barBg.height), Texture2D.whiteTexture);
                    GUI.color = prev;
                    GUI.Label(new Rect(x + iw - 88f, y, 88f, 18f), $"{p * 100f:F0}% Q={q:F2}", smallStyle);
                    y += 22f;
                }

                y += 4f;
                GUI.Label(new Rect(x, y, iw, 18f), $"XAI [{a.reasonIndex}]: {a.reasonHeadline}", labelStyle);
                y += 18f;
                GUI.Label(new Rect(x, y, iw, 36f), a.reasonDetail, smallStyle);
            }
            else
            {
                GUI.Label(new Rect(x, y, iw, 24f), "Đang chờ lượt người chơi để suy luận ONNX...", smallStyle);
            }
        }
    }
}
