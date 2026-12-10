using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GundamGame.CombatDemo;
using ProjectEnvironments;
using TMPro;
using TurnBasedBattle;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static GundamGame.Story.StoryHudUi;

namespace GundamGame.Story
{
    public sealed class StoryChapterPlan
    {
        public readonly int chapterNumber;
        public readonly string title;
        public readonly string subtitle;
        public readonly int firstStageIndex;
        public readonly int stageCount;

        public StoryChapterPlan(int chapterNumber, string title, string subtitle, int firstStageIndex, int stageCount)
        {
            this.chapterNumber = chapterNumber;
            this.title = title;
            this.subtitle = subtitle;
            this.firstStageIndex = firstStageIndex;
            this.stageCount = stageCount;
        }
    }

    public sealed class StoryStagePlan
    {
        public readonly string stageId;
        public readonly int mapIndex;
        public readonly int levelInMap;
        public readonly int globalLevel;
        public readonly string levelTitle;
        public readonly string environmentId;
        public readonly string locationName;
        public readonly string scenePath;
        public readonly string briefing;
        public readonly bool useMeleeEnemies;
        public readonly bool mixedSquad;
        public readonly int enemyCount;
        public readonly bool isBoss;
        public readonly bool isFinalDomainBoss;
        public readonly float hpMult;
        public readonly float atkMult;
        public readonly int creditReward;
        public readonly int fCoreReward;
        public readonly Vector3 playerOrigin;
        public readonly float cameraPitch;
        public readonly float cameraYaw;
        public readonly float cameraDistance;
        public readonly float shoulderOffset;
        public readonly bool freeOrbit;
        public readonly float farClip;
        public readonly int urpRendererIndex;

        public StoryStagePlan(
            string stageId,
            int mapIndex,
            int levelInMap,
            int globalLevel,
            string levelTitle,
            string environmentId,
            string locationName,
            string scenePath,
            string briefing,
            bool useMeleeEnemies,
            bool mixedSquad,
            int enemyCount,
            bool isBoss,
            float hpMult,
            float atkMult,
            int creditReward,
            int fCoreReward,
            Vector3 playerOrigin,
            float cameraPitch,
            float cameraYaw,
            float cameraDistance,
            float shoulderOffset,
            bool freeOrbit,
            float farClip,
            int urpRendererIndex,
            bool isFinalDomainBoss = false)
        {
            this.stageId = stageId;
            this.mapIndex = mapIndex;
            this.levelInMap = levelInMap;
            this.globalLevel = globalLevel;
            this.levelTitle = levelTitle;
            this.environmentId = environmentId;
            this.locationName = locationName;
            this.scenePath = scenePath;
            this.briefing = briefing;
            this.useMeleeEnemies = useMeleeEnemies;
            this.mixedSquad = mixedSquad;
            this.enemyCount = enemyCount;
            this.isBoss = isBoss;
            this.isFinalDomainBoss = isFinalDomainBoss;
            this.hpMult = hpMult;
            this.atkMult = atkMult;
            this.creditReward = creditReward;
            this.fCoreReward = fCoreReward;
            this.playerOrigin = playerOrigin;
            this.cameraPitch = cameraPitch;
            this.cameraYaw = cameraYaw;
            this.cameraDistance = cameraDistance;
            this.shoulderOffset = shoulderOffset;
            this.freeOrbit = freeOrbit;
            this.farClip = farClip;
            this.urpRendererIndex = urpRendererIndex;
        }
    }

    public static class StoryCampaignCatalog
    {
        public const int MapsCount = 6;
        public const int LevelsPerMap = 5;
        public const int ChallengeChapterIndex = 6;
        public const int MaxDrawerStages = 6;

        public static readonly StoryChapterPlan[] Chapters =
        {
            new StoryChapterPlan(1, "ĐẠI LỘ THÀNH PHỐ", "Đại lộ Gundam 18m · Cấp 1–5 (5 Màn)", 0, LevelsPerMap),
            new StoryChapterPlan(2, "NHÀ KHO KHU 09", "Nhà kho Sci-Fi 18m · Cấp 6–10 (5 Màn)", 5, LevelsPerMap),
            new StoryChapterPlan(3, "TIỀN ĐỒN SA MẠC", "Tiền đồn Hẻm Núi Đỏ · Cấp 11–15 (5 Màn)", 10, LevelsPerMap),
            new StoryChapterPlan(4, "CẢNG CHÌM ĐÁY BIỂN", "Cảng chìm đáy biển 42m · Cấp 16–20 (5 Màn)", 15, LevelsPerMap),
            new StoryChapterPlan(5, "MIỆNG NÚI LỬA", "Đảo đá & hồ dung nham · Cấp 21–25 (5 Màn)", 20, LevelsPerMap),
            new StoryChapterPlan(6, "VÀNH ĐAI QUỸ ĐẠO", "Không trọng lực ngoài vũ trụ · Cấp 26–30 (5 Màn)", 25, LevelsPerMap),
            new StoryChapterPlan(7, "CHẾ ĐỘ THỬ THÁCH", "6 Bản đồ Dễ→Khó + Trùm Cuối Map 6 (Lãnh Địa Vũ Điệu)", 30, MapsCount),
        };

        sealed class MapTemplate
        {
            public string envId, name, scenePath, desc;
            public bool meleeBase;
            public int baseCredits, baseCores;
            public Vector3 origin;
            public float pitch, yaw, dist, shoulder, farClip;
            public bool freeOrbit;
            public int rendererIndex;
        }

        static readonly MapTemplate[] MapTemplates =
        {
            new MapTemplate {
                envId = "street-city", name = "Đại Lộ Thành Phố",
                scenePath = "Assets/Game/Features/World/Environments/StreetCity/Scenes/StreetCity_Battle.unity",
                desc = "Đại lộ đô thị 18m giữa các tòa nhà chọc trời.",
                meleeBase = false, baseCredits = 900, baseCores = 2,
                origin = Vector3.zero, pitch = 14f, yaw = 74f, dist = 8.2f, shoulder = 0.75f,
                freeOrbit = false, farClip = 600f, rendererIndex = -1
            },
            new MapTemplate {
                envId = "warehouse-sector09", name = "Nhà Kho · Khu 09",
                scenePath = "Assets/Game/Features/World/Environments/Warehouse/Scenes/Warehouse_Battle.unity",
                desc = "Nhà kho công nghiệp Sci-Fi 18m dưới giàn cầu thép.",
                meleeBase = true, baseCredits = 1200, baseCores = 2,
                origin = new Vector3(-4.5f, 0f, 0f), pitch = 15f, yaw = 72f, dist = 8.0f, shoulder = 0.75f,
                freeOrbit = false, farClip = 250f, rendererIndex = -1
            },
            new MapTemplate {
                envId = "desert-outpost", name = "Tiền Đồn Sa Mạc",
                scenePath = "Assets/Game/Features/World/Environments/Desert/Scenes/Desert_Battle.unity",
                desc = "Tiền đồn giữa gió cát Hẻm Núi Đỏ và vách đá sa thạch.",
                meleeBase = false, baseCredits = 1500, baseCores = 3,
                origin = Vector3.zero, pitch = 11f, yaw = 74f, dist = 8.6f, shoulder = 0.75f,
                freeOrbit = false, farClip = 650f, rendererIndex = -1
            },
            new MapTemplate {
                envId = "sunken-harbor", name = "Cảng Chìm Đáy Biển",
                scenePath = "Assets/Game/Features/World/Environments/SunkenHarbor/Scenes/SunkenHarbor_Battle.unity",
                desc = "Bến cảng chìm sâu 42m dưới đại dương cùng cần cẩu khổng lồ.",
                meleeBase = true, baseCredits = 1900, baseCores = 4,
                origin = Vector3.zero, pitch = 11f, yaw = 74f, dist = 8.6f, shoulder = 0.75f,
                freeOrbit = false, farClip = 1500f, rendererIndex = 1
            },
            new MapTemplate {
                envId = "volcanic-caldera", name = "Miệng Núi Lửa",
                scenePath = "Assets/Game/Features/World/Environments/Volcano/Scenes/Volcano_Battle.unity",
                desc = "Đảo đá bazan bao quanh bởi hồ dung nham nóng chảy.",
                meleeBase = false, baseCredits = 2300, baseCores = 5,
                origin = Vector3.zero, pitch = 9f, yaw = 74f, dist = 8.6f, shoulder = 0.75f,
                freeOrbit = false, farClip = 800f, rendererIndex = -1
            },
            new MapTemplate {
                envId = "orbital-frontier", name = "Vành Đai Quỹ Đạo",
                scenePath = "Assets/Game/Features/World/Environments/OrbitalFrontier/Scenes/OrbitalFrontier_Battle.unity",
                desc = "Vùng không trọng lực ngoài quỹ đạo phía trên Trái Đất.",
                meleeBase = true, baseCredits = 2800, baseCores = 6,
                origin = Vector3.zero, pitch = 16f, yaw = 68f, dist = 9.4f, shoulder = 0.75f,
                freeOrbit = true, farClip = 10000f, rendererIndex = 0
            },
        };

        static readonly string[] LevelTitles =
        {
            "TRINH SÁT KHỞI ĐẦU",
            "TUẦN TRA TIÊN PHONG",
            "ĐỘT KÍCH CHIẾN THUẬT",
            "ĐÁNH CHẶN TINH NHUỆ",
            "BOSS KHU VỰC"
        };

        static readonly float[] LevelHpMults = { 0.85f, 0.96f, 1.08f, 1.20f, 1.38f };
        static readonly float[] LevelAtkMults = { 0.85f, 0.95f, 1.05f, 1.15f, 1.30f };

        public static readonly StoryStagePlan[] Stages = BuildAllPlans();

        static StoryStagePlan[] BuildAllPlans()
        {
            // 30 regular stages (6 Maps x 5 Levels) + 6 Challenge Gauntlet stages (CH-1..CH-6 Final Boss)
            var list = new StoryStagePlan[MapsCount * LevelsPerMap + MapsCount];
            int idx = 0;
            for (int m = 0; m < MapsCount; m++)
            {
                var tpl = MapTemplates[m];
                float mapTierScale = 1f + m * 0.06f;
                for (int lv = 0; lv < LevelsPerMap; lv++)
                {
                    int globalLv = m * LevelsPerMap + lv + 1;
                    bool isBoss = lv == LevelsPerMap - 1;
                    bool isMap6FinalBoss = m == MapsCount - 1 && isBoss;
                    int enemies = isMap6FinalBoss ? 1 : ComputeEnemyCount(m, lv);
                    bool mixed = lv >= 2 && !isMap6FinalBoss;
                    bool melee = lv % 2 == 1 ? !tpl.meleeBase : tpl.meleeBase;
                    float hpM = LevelHpMults[lv] * mapTierScale;
                    float atkM = LevelAtkMults[lv] * (1f + m * 0.04f);
                    int credits = Mathf.RoundToInt(tpl.baseCredits * (1f + lv * 0.22f) + (isBoss ? 500 : 0));
                    int cores = tpl.baseCores + (lv >= 2 ? 1 : 0) + (isBoss ? 2 : 0);
                    string roleNote = isMap6FinalBoss
                        ? $"1× TRÙM CUỐI FULL ARMOR UNICORN · AI Cấp {globalLv}."
                        : isBoss
                            ? (string.IsNullOrEmpty(StoryCampaignRoster.BossLabel(m))
                                ? $"1× Chỉ huy Boss · AI Cấp {globalLv}."
                                : $"1× Boss {StoryCampaignRoster.BossLabel(m)} · AI Cấp {globalLv}.")
                            : StoryCampaignRoster.EscortLabel(m, null) is string escortLabel
                                ? $"{enemies}× {escortLabel} · AI Cấp {globalLv}."
                                : $"{enemies}× RX-78-2 {(mixed ? "Hỗn hợp" : (melee ? "Cận chiến" : "Tầm xa"))} · AI Cấp {globalLv}.";
                    list[idx++] = new StoryStagePlan(
                        $"{m + 1}-{lv + 1}",
                        m,
                        lv + 1,
                        globalLv,
                        isBoss ? (m == MapsCount - 1 ? "TRÙM CUỐI" : LevelTitles[lv]) : LevelTitles[lv],
                        tpl.envId,
                        tpl.name,
                        tpl.scenePath,
                        $"{tpl.desc} {roleNote}",
                        melee,
                        mixed,
                        enemies,
                        isBoss,
                        hpM,
                        atkM,
                        credits,
                        cores,
                        tpl.origin,
                        tpl.pitch,
                        tpl.yaw,
                        tpl.dist,
                        tpl.shoulder,
                        tpl.freeOrbit,
                        tpl.farClip,
                        tpl.rendererIndex);
                }
            }

            // CHALLENGE MODE (6 Maps Easy -> Extreme + Map 6 SINGLE GIANT FINAL BOSS with Factory Audition Domain!)
            string[] chTiers = { "DỄ · THÀNH PHỐ", "THƯỜNG · NHÀ KHO", "KHÓ · SA MẠC", "RẤT KHÓ · CẢNG BIỂN", "CỰC KHÓ · NÚI LỬA", "TRÙM CUỐI · QUỸ ĐẠO" };
            int[] chEnemies = { 2, 1, 1, 1, 1, 1 };
            float[] chHp = { 0.95f, 1.12f, 1.28f, 1.44f, 1.62f, 4.60f };
            float[] chAtk = { 0.90f, 1.05f, 1.18f, 1.32f, 1.46f, 1.62f };
            int[] chAiLv = { 5, 10, 15, 20, 25, 30 };

            for (int m = 0; m < MapsCount; m++)
            {
                var tpl = MapTemplates[m];
                bool isFinalBoss = m == MapsCount - 1;
                string[] lineup={"2× RX-78-2 MINI BOSS","BLUE FLAME","HAO LING","JUSTICE GUNDAM","KAMIKI BURNING","FULL ARMOR UNICORN"};
                string brief = isFinalBoss
                    ? "1× TRÙM CUỐI KHỔNG LỒ (FULL ARMOR UNICORN // OVERLORD · AI Cấp 30). Khi còn 50% HP ở lượt Boss, Boss kéo bạn vào Lãnh Địa Vũ Điệu 30 giây (>3 lỗi: -50% HP bạn; Thắng: -50% HP Boss)!"
                    : $"{tpl.desc} {lineup[m]} · AI CẤP {chAiLv[m]} · THỬ THÁCH {m+1}/6.";

                list[idx++] = new StoryStagePlan(
                    $"CH-{m + 1}",
                    m,
                    m + 1,
                    chAiLv[m],
                    chTiers[m],
                    tpl.envId,
                    tpl.name,
                    tpl.scenePath,
                    brief,
                    m % 2 == 1,
                    m >= 2 && !isFinalBoss,
                    chEnemies[m],
                    isFinalBoss,
                    chHp[m],
                    chAtk[m],
                    Mathf.RoundToInt(tpl.baseCredits * (isFinalBoss ? 2.5f : 1.5f)),
                    tpl.baseCores + (isFinalBoss ? 6 : 2),
                    tpl.origin,
                    tpl.pitch,
                    tpl.yaw,
                    isFinalBoss ? tpl.dist + 1.0f : tpl.dist,
                    tpl.shoulder,
                    tpl.freeOrbit,
                    tpl.farClip,
                    tpl.rendererIndex,
                    isFinalDomainBoss: isFinalBoss);
            }

            return list;
        }

        static int ComputeEnemyCount(int mapIndex, int levelInMapZeroBased)
        {
            if (levelInMapZeroBased == 4) return 1; // Boss stages: the boss fights alone.
            if (mapIndex == 0) return levelInMapZeroBased < 2 ? 1 : 2;
            if (mapIndex == 1) return levelInMapZeroBased == 0 ? 1 : (levelInMapZeroBased < 3 ? 2 : 3);
            if (mapIndex <= 3) return levelInMapZeroBased < 2 ? 2 : 3;
            return levelInMapZeroBased == 0 ? 2 : 3;
        }

        public static StoryStage[] BuildRuntimeStages(
            EnemyProfile rangedEnemy,
            EnemyProfile meleeEnemy,
            Sprite fallbackOne,
            Sprite fallbackTwo,
            List<Sprite> createdSprites)
        {
            var catalog = Resources.Load<EnvironmentCatalog>("EnvironmentCatalog");
            var bossConfig = Resources.Load<GundamGame.BossDomain.BossDomainConfig>("BossDomainConfig");
            var customBossProfile = bossConfig && bossConfig.bossEnemyProfile && bossConfig.bossEnemyProfile.prefab
                ? bossConfig.bossEnemyProfile
                : null;
            var mapThumbCache = new Dictionary<string, Sprite>();
            var stages = new StoryStage[Stages.Length];
            for (int i = 0; i < Stages.Length; i++)
            {
                var plan = Stages[i];
                var stage = ScriptableObject.CreateInstance<StoryStage>();
                stage.hideFlags = HideFlags.HideAndDontSave;
                stage.name = "RuntimeStoryStage_" + plan.stageId;
                stage.stageId = plan.stageId;
                stage.locationName = $"{plan.locationName} · {plan.levelTitle}";
                stage.scenePath = plan.scenePath;
                stage.briefing = plan.briefing;
                stage.creditReward = plan.creditReward;
                stage.fCoreReward = plan.fCoreReward;

                var challengeEncounter=GundamGame.Challenge.ChallengeEncounterCatalog.Find(plan.stageId);
                bool useCustomBoss = customBossProfile && (plan.isFinalDomainBoss || (plan.mapIndex == MapsCount - 1 && plan.isBoss));
                if(challengeEncounter!=null)stage.opponents=challengeEncounter.opponents;
                else if (useCustomBoss)
                {
                    stage.opponents = new[] { customBossProfile };
                }
                else
                {
                    var primaryEnemy = plan.useMeleeEnemies ? (meleeEnemy ? meleeEnemy : rangedEnemy) : (rangedEnemy ? rangedEnemy : meleeEnemy);
                    var altEnemy = plan.useMeleeEnemies ? (rangedEnemy ? rangedEnemy : meleeEnemy) : (meleeEnemy ? meleeEnemy : rangedEnemy);
                    stage.opponents = new EnemyProfile[Mathf.Clamp(plan.enemyCount, 1, StoryStage.FormationSize)];
                    for (int e = 0; e < stage.opponents.Length; e++)
                        stage.opponents[e] = (plan.mixedSquad && e % 2 == 1) ? altEnemy : primaryEnemy;
                    StoryCampaignRoster.TryAssign(plan, stage.opponents);
                }

                if (!mapThumbCache.TryGetValue(plan.environmentId, out var thumb))
                {
                    var envDef = catalog ? catalog.Find(plan.environmentId) : null;
                    if (envDef && envDef.thumbnail)
                    {
                        var tex = envDef.thumbnail;
                        thumb = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                        createdSprites?.Add(thumb);
                    }
                    mapThumbCache[plan.environmentId] = thumb;
                }
                stage.thumbnail = thumb ? thumb : (plan.mapIndex % 2 == 0 ? fallbackOne : fallbackTwo);
                stages[i] = stage;
            }

            for (int i = 0; i < stages.Length - 1; i++)
                stages[i].nextStage = stages[i + 1];

            return stages;
        }
    }

    public sealed class StoryArenaAssetKeeper : MonoBehaviour
    {
        public EnemyProfile rangedEnemy;
        public EnemyProfile meleeEnemy;
        public TMP_FontAsset bodyFont;
        public TMP_FontAsset displayFont;
    }

    public static class StoryArenaSession
    {
        static StoryArenaAssetKeeper keeper;

        public static StoryStagePlan CurrentPlan { get; private set; }
        public static int CurrentStageIndex { get; private set; } = -1;
        public static bool Active => CurrentPlan != null;
        public static int ActiveRendererIndex => CurrentPlan != null ? CurrentPlan.urpRendererIndex : -1;
        public static StoryArenaAssetKeeper Assets => keeper;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            CurrentPlan = null;
            CurrentStageIndex = -1;
            keeper = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        public static void PrepareAssets(EnemyProfile ranged, EnemyProfile melee, TMP_FontAsset body, TMP_FontAsset display)
        {
            if (!keeper)
            {
                var holder = new GameObject("Story Arena Asset Keeper");
                UnityEngine.Object.DontDestroyOnLoad(holder);
                keeper = holder.AddComponent<StoryArenaAssetKeeper>();
            }
            if (ranged) keeper.rangedEnemy = ranged;
            if (melee) keeper.meleeEnemy = melee;
            if (body) keeper.bodyFont = body;
            if (display) keeper.displayFont = display;
        }

        public static bool Launch(int stageIndex)
        {
            if (stageIndex < 0 || stageIndex >= StoryCampaignCatalog.Stages.Length) return false;
            var plan = StoryCampaignCatalog.Stages[stageIndex];
            if (!Application.CanStreamedLevelBeLoaded(plan.scenePath)) return false;

            GundamCampaign.CampaignSession.Set(null);
            CurrentStageIndex = stageIndex;
            CurrentPlan = plan;
            Time.timeScale = 1f;
            if (!GundamGame.GameLoadingScreen.Load(plan.scenePath, plan.locationName, plan.stageId + "  ·  " + plan.levelTitle))
                SceneManager.LoadScene(plan.scenePath, LoadSceneMode.Single);
            return true;
        }

        public static void Clear()
        {
            CurrentPlan = null;
            CurrentStageIndex = -1;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!Active) return;
            if (scene.path != CurrentPlan.scenePath)
            {
                Clear();
                return;
            }
            var hostGo = new GameObject("Story Arena Host");
            var host = hostGo.AddComponent<StoryArenaHost>();
            host.TakeoverSceneImmediate(CurrentPlan, CurrentStageIndex);
        }
    }

    public sealed class StoryArenaHost : MonoBehaviour
    {
        static readonly string[] DisabledBattleContentChildren =
        {
            "BattleArena",
            "MegaKitHangar",
            "SphereCityArena",
            "BattlePresentationEffects",
            "EarthPrison_VFX",
            "EnemyFormationAnchor"
        };

        StoryStagePlan plan;
        int stageIndex;
        StoryStage runtimeStage;
        CharacterBattlePackage activePackage;
        GundamGame.BossDomain.BossDomainController bossDomain;
        readonly List<EnemyProfile> runtimeEnemyProfiles = new();
        readonly List<ScriptableObject> runtimeBossConfigs = new();
        readonly string rewardRunId = Guid.NewGuid().ToString("N");

        bool copiedPostProcessing = true;
        CameraOverrideOption copiedColorOption = CameraOverrideOption.UsePipelineSettings;
        CameraOverrideOption copiedDepthOption = CameraOverrideOption.UsePipelineSettings;
        float copiedFarClip = 600f;

        GameObject overlayRoot, spectatorPillRoot;
        TMP_Text resultTitle, resultDetail, primaryLabel;
        Button primaryButton, lobbyButton, retryButton, resumeButton, overlayCloseXButton;
        int primaryNextIndex = -1;
        bool resultShown, defeatShown, victoryShown, spectatingCoop, changingScene, paused;

        public void TakeoverSceneImmediate(StoryStagePlan stagePlan, int index)
        {
            plan = stagePlan;
            stageIndex = index;

            // 1. Copy camera URP settings & disable old TurnBasedBattle camera/listener before Start().
            foreach (var orbit in FindObjectsByType<BattleOrbitCamera>(FindObjectsInactive.Include))
            {
                var cam = orbit.GetComponent<Camera>();
                if (cam)
                {
                    copiedFarClip = Mathf.Max(copiedFarClip, cam.farClipPlane);
                    if (cam.TryGetComponent<UniversalAdditionalCameraData>(out var urp))
                    {
                        copiedPostProcessing = urp.renderPostProcessing;
                        copiedColorOption = urp.requiresColorOption;
                        copiedDepthOption = urp.requiresDepthOption;
                    }
                }
                orbit.gameObject.SetActive(false);
            }

            // 2. Disable old TurnBasedBattle manager, HUD, and actors without touching environment geometry.
            foreach (var manager in FindObjectsByType<TurnBattleManager>(FindObjectsInactive.Include))
                manager.gameObject.SetActive(false);

            foreach (var oldHud in FindObjectsByType<BattleHUD>(FindObjectsInactive.Include))
                oldHud.gameObject.SetActive(false);

            foreach (var actor in FindObjectsByType<BattleActor>(FindObjectsInactive.Include))
                actor.gameObject.SetActive(false);

            // 3. Disable only non-environment BattleContent children (preserves Warehouse_Sector09!).
            var battleContent = GameObject.Find("BattleContent");
            if (battleContent)
            {
                var t = battleContent.transform;
                for (int i = 0; i < DisabledBattleContentChildren.Length; i++)
                {
                    var child = t.Find(DisabledBattleContentChildren[i]);
                    if (child) child.gameObject.SetActive(false);
                }
            }

            var oldCanvas = GameObject.Find("Turn Battle HUD");
            if (oldCanvas) oldCanvas.SetActive(false);

            BuildOverlayUi();
            StartCoroutine(InitializeBattle());
        }

        IEnumerator InitializeBattle()
        {
            var assets = StoryArenaSession.Assets;
            var enemyAsset = plan.useMeleeEnemies
                ? (assets && assets.meleeEnemy ? assets.meleeEnemy : assets ? assets.rangedEnemy : null)
                : (assets && assets.rangedEnemy ? assets.rangedEnemy : assets ? assets.meleeEnemy : null);

            if (!enemyAsset || !enemyAsset.prefab)
            {
                ShowResult("Không thể bắt đầu trận chiến", "Thiếu dữ liệu kẻ địch. Vui lòng xuất kích từ Căn Cứ.");
                yield break;
            }

            bool isTutorial = GundamLobby.SortieSession.IsTutorialTrial;
            bool isTraining = GundamLobby.SortieSession.Practice && !isTutorial;
            bool isPvp = GundamLobby.SortieSession.IsPvP && !isTutorial;
            bool isBossArena = plan.isFinalDomainBoss && !isTraining && !isPvp && !isTutorial;
            bool isMap6FinalBoss = !isTraining && !isPvp && !isTutorial && (plan.isFinalDomainBoss || (plan.mapIndex == StoryCampaignCatalog.MapsCount - 1 && plan.isBoss));
            var bossConfig = isMap6FinalBoss ? Resources.Load<GundamGame.BossDomain.BossDomainConfig>("BossDomainConfig") : null;
            var customBossProfile = bossConfig && bossConfig.bossEnemyProfile && bossConfig.bossEnemyProfile.prefab
                ? bossConfig.bossEnemyProfile
                : null;

            var challengeEncounter=!isTutorial&&!isTraining&&!isPvp?GundamGame.Challenge.ChallengeEncounterCatalog.Find(plan.stageId):null;
            int enemyCount = challengeEncounter!=null?challengeEncounter.opponents.Length:isTutorial ? 1 : (isPvp ? StoryStage.FormationSize : (isTraining ? 2 : (customBossProfile ? 1 : Mathf.Clamp(plan.enemyCount, 1, StoryStage.FormationSize))));
            var altEnemyAsset = plan.useMeleeEnemies
                ? (assets.rangedEnemy ? assets.rangedEnemy : enemyAsset)
                : (assets.meleeEnemy ? assets.meleeEnemy : enemyAsset);

            runtimeStage = ScriptableObject.CreateInstance<StoryStage>();
            runtimeStage.hideFlags = HideFlags.HideAndDontSave;
            runtimeStage.stageId = isTutorial ? "TUT" : (isPvp ? "PVP" : (isTraining ? "TRN" : plan.stageId));
            runtimeStage.locationName = isTutorial
                ? $"TẬP HUẤN · {plan.locationName}"
                : (isPvp
                    ? $"ĐẤU TRƯỜNG PVP · {plan.locationName}"
                    : (isTraining
                        ? $"TẬP LUYỆN · {plan.locationName}"
                        : $"{plan.locationName} · CẤP {plan.globalLevel}"));
            runtimeStage.scenePath = plan.scenePath;
            runtimeStage.briefing = plan.briefing;
            runtimeStage.creditReward = plan.creditReward;
            runtimeStage.fCoreReward = plan.fCoreReward;
            runtimeStage.opponents = new EnemyProfile[enemyCount];
            if(challengeEncounter!=null)runtimeStage.opponents=challengeEncounter.opponents;
            else if (customBossProfile)
            {
                runtimeStage.opponents[0] = customBossProfile;
            }
            else
            {
                for (int e = 0; e < enemyCount; e++)
                    runtimeStage.opponents[e] = (plan.mixedSquad && e % 2 == 1) ? altEnemyAsset : enemyAsset;
            }
            // Campaign maps 1-3 swap in their own escorts/boss (Resources/StoryCampaignRoster).
            StoryMapRoster rosterMap = null;
            bool useRoster = challengeEncounter == null && !customBossProfile && !isTutorial && !isTraining && !isPvp &&
                StoryCampaignRoster.TryAssign(plan, runtimeStage.opponents) &&
                StoryCampaignRoster.TryGetMap(plan.mapIndex, out rosterMap);

            ShowResult("ĐANG TẢI", runtimeStage.locationName, showLobby: false);

            var request = GameSessionManager.LoadEquippedGundamAsync();
            yield return request;
            if (request.asset is not CharacterCombatProfile profile || !profile.combatPrefab)
            {
                ShowResult("Không thể bắt đầu trận chiến", "Không tìm thấy gói chiến đấu của Gundam đang dùng.");
                yield break;
            }

            var root = new GameObject("Story Battle Roster");
            root.SetActive(false);
            root.transform.SetParent(transform, false);

            try
            {
                var packageObject = Instantiate(profile.combatPrefab, root.transform);
                var package = packageObject.GetComponent<CharacterBattlePackage>();
                if (!package)
                    throw new InvalidOperationException("Missing Gundam battle package.");

                Vector3 origin = plan.playerOrigin;
                Vector3[] enemyOffsets = enemyCount switch
                {
                    1 => new[] { new Vector3(plan.isFinalDomainBoss ? 6.8f : 6.0f, 0f, 0f) },
                    2 => new[] { new Vector3(6.3f, 0f, 1.55f), new Vector3(6.3f, 0f, -1.55f) },
                    _ => new[] { new Vector3(6.6f, 0f, 2.05f), new Vector3(5.8f, 0f, 0f), new Vector3(6.6f, 0f, -2.05f) }
                };

                var opponents = new DemoFighter[enemyCount];
                for (int i = 0; i < opponents.Length; i++)
                {
                    Vector3 enemyPos = origin + enemyOffsets[i];
                    Vector3 toPlayer = origin - enemyPos;
                    toPlayer.y = 0f;
                    Quaternion enemyRot = toPlayer.sqrMagnitude > 0.001f
                        ? Quaternion.LookRotation(toPlayer.normalized, Vector3.up)
                        : Quaternion.Euler(0f, -90f, 0f);

                    var def = runtimeStage.opponents[i];
                    var enemyObj = Instantiate(def.prefab, enemyPos, enemyRot, root.transform);
                    opponents[i] = enemyObj.GetComponent<DemoFighter>();
                    if (!opponents[i])
                        throw new InvalidOperationException("Enemy prefab has no DemoFighter.");

                    bool isBossUnit = !isTraining && !isPvp && plan.isBoss && i == 0;
                    bool hasSkyBoss = enemyObj.TryGetComponent<GundamGame.Story.Boss.SkyDefenderBoss>(out var skyBoss);
                    bool hasChallengeBoss = enemyObj.TryGetComponent<GundamGame.Challenge.ChallengeBossController>(out var challengeBoss);

                    if(challengeEncounter!=null)
                    {
                        GundamGame.Challenge.ChallengeEncounterCatalog.Configure(opponents[i],challengeEncounter,i,runtimeBossConfigs);
                    }
                    else if (useRoster && hasChallengeBoss && challengeBoss.definition)
                    {
                        StoryCampaignRoster.Configure(opponents[i], plan, rosterMap, isBossUnit, i, runtimeBossConfigs);
                    }
                    else if (hasSkyBoss && skyBoss.settings)
                    {
                        var runtimeSettings = Instantiate(skyBoss.settings);
                        runtimeSettings.hideFlags = HideFlags.HideAndDontSave;
                        float modeHp = GundamLobby.SortieSession.EnemyHpScale;
                        float modeAtk = GundamLobby.SortieSession.EnemyAtkScale;
                        float modeArmor = GundamLobby.SortieSession.EnemyArmorScale;
                        runtimeSettings.maxHP = Mathf.Max(1, Mathf.RoundToInt(runtimeSettings.maxHP * modeHp));
                        runtimeSettings.maxShield = Mathf.Max(0, Mathf.RoundToInt(runtimeSettings.maxShield * modeArmor));
                        runtimeSettings.incomingDamageScale *= modeAtk;
                        skyBoss.settings = runtimeSettings;
                        runtimeBossConfigs.Add(runtimeSettings);

                        opponents[i].maxHealth = runtimeSettings.maxHP;
                        opponents[i].maxArmor = runtimeSettings.maxShield;
                        opponents[i].attack = runtimeSettings.attack;
                        opponents[i].defense = runtimeSettings.defense;
                        opponents[i].speed = runtimeSettings.speed;
                        opponents[i].displayName = isBossArena && bossConfig && !string.IsNullOrEmpty(bossConfig.bossDisplayName)
                            ? bossConfig.bossDisplayName
                            : "SKY DEFENDER";
                    }
                    else if (hasChallengeBoss && challengeBoss.definition)
                    {
                        var runtimeDef = Instantiate(challengeBoss.definition);
                        runtimeDef.hideFlags = HideFlags.HideAndDontSave;
                        runtimeDef.maxHP = Mathf.Max(1, Mathf.RoundToInt(runtimeDef.maxHP * GundamLobby.SortieSession.EnemyHpScale));
                        runtimeDef.maxArmor = Mathf.Max(0, Mathf.RoundToInt(runtimeDef.maxArmor * GundamLobby.SortieSession.EnemyArmorScale));
                        runtimeDef.attack = Mathf.Max(1, Mathf.RoundToInt(runtimeDef.attack * GundamLobby.SortieSession.EnemyAtkScale));
                        challengeBoss.definition = runtimeDef;
                        runtimeBossConfigs.Add(runtimeDef);

                        opponents[i].maxHealth = runtimeDef.maxHP;
                        opponents[i].maxArmor = runtimeDef.maxArmor;
                        opponents[i].attack = runtimeDef.attack;
                        opponents[i].defense = runtimeDef.defense;
                        opponents[i].speed = runtimeDef.speed;
                        opponents[i].breakDamage = runtimeDef.breakDamage;
                        opponents[i].displayName = isBossArena && bossConfig && !string.IsNullOrEmpty(bossConfig.bossDisplayName)
                            ? bossConfig.bossDisplayName
                            : runtimeDef.displayName;
                    }
                    else
                    {
                        float hpScale = GundamLobby.SortieSession.EnemyHpScale * ((isTraining || isPvp) ? 1.0f : plan.hpMult) * (isBossUnit && !isBossArena ? 1.25f : 1f);
                        float atkScale = GundamLobby.SortieSession.EnemyAtkScale * (isTraining ? 0.65f : (isPvp ? 1.0f : plan.atkMult)) * (isBossUnit && !isBossArena ? 1.15f : 1f);
                        float armorScale = GundamLobby.SortieSession.EnemyArmorScale * (isBossUnit ? 1.25f : 1f);
                        if (!Mathf.Approximately(atkScale, 1f) &&
                            enemyObj.TryGetComponent<EnemyBrain>(out var brain))
                        {
                            var adjusted = Instantiate(brain.profile);
                            adjusted.moves = (EnemyProfile.Move[])brain.profile.moves.Clone();
                            for (int m = 0; m < adjusted.moves.Length; m++)
                                adjusted.moves[m].damage = Mathf.Max(1, Mathf.RoundToInt(adjusted.moves[m].damage * atkScale));
                            runtimeEnemyProfiles.Add(adjusted);
                            brain.profile = adjusted;
                        }

                        opponents[i].maxHealth = Mathf.Max(1, Mathf.RoundToInt(opponents[i].maxHealth * hpScale));
                        opponents[i].attack = Mathf.Max(1, Mathf.RoundToInt(opponents[i].attack * atkScale));
                        opponents[i].maxArmor = isBossArena ? Mathf.Max(420, Mathf.RoundToInt(opponents[i].maxArmor * armorScale)) : Mathf.Max(0, Mathf.RoundToInt(opponents[i].maxArmor * armorScale));
                        if (isBossArena)
                        {
                            opponents[i].speed = Mathf.Max(opponents[i].speed, 165);
                            opponents[i].displayName = "RX-78-X OVERLORD";
                        }
                        else
                        {
                            string prefix = isBossUnit ? "[BOSS] " : (GundamLobby.SortieSession.IsChallenge ? "[ELITE] " : "");
                            opponents[i].displayName = $"{prefix}{opponents[i].displayName} {i + 1:00}";
                        }
                    }
                }

                if (package.player)
                    package.player.transform.SetPositionAndRotation(origin, Quaternion.Euler(0f, 90f, 0f));
                var onlineAllies=new Dictionary<string,DemoFighter>();
                bool onlineDuel=false;
                var onlineRoom=GundamLobby.OnlineSquadPanel.LastLaunchedRoom;
                if(!string.IsNullOrEmpty(GundamLobby.SortieSession.OnlineRoomCode)&&onlineRoom?.members!=null)
                {
                    string ownId=GundamLobby.CloudSyncClient.PlayerId;
                    var others=onlineRoom.members.Where(m=>m!=null&&m.playerId!=ownId).ToArray();
                    DemoFighter SpawnOnline(GundamLobby.OnlineSquadPanel.RoomMemberDto member,Vector3 position,Quaternion rotation)
                    {
                        var slot=new GameObject("Online formation slot").transform;slot.SetParent(root.transform,false);slot.SetPositionAndRotation(position,rotation);
                        var fighter=SpawnPlayerGundamActor(member.unitId,member.commanderName,slot,root.transform);Destroy(slot.gameObject);return fighter;
                    }
                    if(GundamLobby.SortieSession.IsPvP&&others.Length>0)
                    {
                        foreach(var npc in opponents)if(npc)Destroy(npc.gameObject);
                        var rival=SpawnOnline(others[0],origin+Vector3.right*5.5f,Quaternion.Euler(0,-90,0));opponents=new[]{rival};onlineDuel=true;
                    }
                    else for(int i=0;i<others.Length;i++)onlineAllies[others[i].playerId]=SpawnOnline(others[i],origin+new Vector3(-1.8f,0,(i-1)*2.3f),Quaternion.Euler(0,90,0));
                }
                GundamLobby.PlayerProgress.PrepareSortie(PlayerSelectionData.EquippedId);
                package.Configure(profile, opponents);
                if (package.extreme && package.player)
                    package.player.transform.SetPositionAndRotation(origin, Quaternion.Euler(0f, 90f, 0f));

                for (int i = 0; i < opponents.Length; i++)
                {
                    if (!opponents[i]) continue;
                    if (opponents[i].TryGetComponent<GundamGame.Story.Boss.SkyDefenderBoss>(out var sb))
                        sb.Bind(package);
                    if (opponents[i].TryGetComponent<GundamGame.Challenge.ChallengeBossController>(out var cb))
                        cb.Bind(package);
                }

                Quaternion camOrient = Quaternion.Euler(plan.cameraPitch, plan.cameraYaw, 0f);
                Vector3 focus = origin + new Vector3(1.4f, plan.isFinalDomainBoss ? 1.55f : 1.15f, 0f) + camOrient * Vector3.right * plan.shoulderOffset;
                float farClip = Mathf.Max(plan.farClip, copiedFarClip);
                package.ConfigureStory(focus, new Vector2(plan.cameraPitch, plan.cameraYaw), plan.cameraDistance, plan.freeOrbit, farClip, 48f);

                ConfigureCameraRendering(package.battleCamera);

                var hudGo = new GameObject("Story Tactical Battle HUD");
                hudGo.transform.SetParent(root.transform, false);
                var hud = hudGo.AddComponent<StoryBattleHud>();
                if (assets) hud.SetFonts(assets.bodyFont, assets.displayFont);
                hud.Bind(package, profile, runtimeStage, TogglePause);
                if (!isTutorial && !isTraining && !isPvp && !isBossArena && !onlineDuel)
                {
                    int bossSlot = plan.isBoss ? 0 : -1;
                    if (bossSlot < 0 && challengeEncounter != null)
                        for (int b = 0; b < opponents.Length && bossSlot < 0; b++)
                            if (opponents[b] && opponents[b].GetComponent<GundamGame.Challenge.ChallengeBossController>()) bossSlot = b;
                    if (bossSlot >= 0 && bossSlot < opponents.Length && opponents[bossSlot])
                    {
                        var bossDef = bossSlot < runtimeStage.opponents.Length ? runtimeStage.opponents[bossSlot] : null;
                        string tagVi = challengeEncounter != null ? $"THỬ THÁCH · AI CẤP {plan.globalLevel}" : $"BOSS KHU VỰC · CẤP {plan.globalLevel}";
                        string tagEn = challengeEncounter != null ? $"CHALLENGE · AI LV {plan.globalLevel}" : $"AREA BOSS · LV {plan.globalLevel}";
                        hud.ShowBossBar(opponents[bossSlot], bossDef ? bossDef.portrait : null, tagVi, tagEn);
                    }
                }
                // Campaign boss stages and Challenge bosses (except the Map 6 arena, which has its own synced Co-op domain):
                // the lethal hit opens the Audition domain (solo only — in Online Co-op the Server already ends the match at 0 HP).
                if (!onlineDuel && string.IsNullOrEmpty(GundamLobby.SortieSession.OnlineRoomCode) && !isBossArena && !isTutorial && !isTraining && !isPvp &&
                    ((useRoster && plan.isBoss) || challengeEncounter != null))
                {
                    GundamGame.Challenge.ChallengeBossController finisherBoss = null;
                    for (int b = 0; b < opponents.Length && !finisherBoss; b++)
                        if (opponents[b]) finisherBoss = opponents[b].GetComponent<GundamGame.Challenge.ChallengeBossController>();
                    if (finisherBoss)
                        StoryCampaignRoster.AttachFinisher(finisherBoss, package, hudGo.GetComponent<Canvas>(), assets ? assets.displayFont : null);
                }

                var skin = package.player.gameObject.AddComponent<GundamLobby.GundamSkinBinding>();
                skin.unitId = PlayerSelectionData.EquippedId;

                var aiBridge = gameObject.AddComponent<TurnBasedBattle.AI.StoryBotAiBridge>();
                aiBridge.Bind(package, opponents, plan.mapIndex, isTutorial ? 1 : (isTraining ? 15 : plan.globalLevel), runtimeStage.stageId);

                activePackage = package;
                root.SetActive(true);
                GundamLobby.PlayerProgress.CommitSortie(PlayerSelectionData.EquippedId);
                overlayRoot.SetActive(false);

                bool isBossTheme = !isTutorial && (plan.isBoss || isMap6FinalBoss || isBossArena ||
                    GundamLobby.SortieSession.IsChallenge || plan.globalLevel >= 15);
                GundamLobby.GundamBgmManager.ClearBattleModifiers();
                GundamLobby.GundamBgmManager.SetState(isBossTheme ? GundamLobby.BgmState.Boss : GundamLobby.BgmState.Battle, 0.85f);

                if (!string.IsNullOrEmpty(GundamLobby.SortieSession.OnlineRoomCode))
                {
                    var sync = root.AddComponent<GundamLobby.OnlineBattleSync>();
                    sync.stageId = plan.stageId;
                    if(onlineDuel)package.SetEnemiesFrozenForTest(true);
                    sync.Bind(GundamLobby.SortieSession.OnlineRoomCode, package, assets ? assets.bodyFont : null,onlineAllies);
                }

                if (isBossArena && opponents.Length > 0)
                {
                    bossDomain = gameObject.AddComponent<GundamGame.BossDomain.BossDomainController>();
                    var battleHudCanvas = hudGo.GetComponentInChildren<Canvas>(true);
                    bossDomain.Bind(package, opponents[0], battleHudCanvas, assets ? assets.displayFont : null);
                }
                else if (isMap6FinalBoss && customBossProfile && opponents.Length > 0)
                {
                    float scale = bossConfig ? bossConfig.customBossScale : 1.22f;
                    GundamGame.BossDomain.BossVisualDecorator.Apply(opponents[0].gameObject, scale, recolorMaterials: false);
                }

                var skillAdvisor = gameObject.AddComponent<TurnBasedBattle.AI.BossSkillAdvisorController>();
                skillAdvisor.Bind(
                    package,
                    profile,
                    opponents,
                    isTutorial ? 1 : (isTraining ? 15 : plan.globalLevel),
                    !isTutorial && (plan.isBoss || isMap6FinalBoss),
                    GundamLobby.SortieSession.IsChallenge,
                    isBossArena,
                    bossDomain);

                if (isTutorial && opponents.Length > 0)
                {
                    var coach = root.AddComponent<GundamLobby.BattleTutorialCoach>();
                    coach.Bind(package, opponents[0], assets ? assets.bodyFont : null);
                }

                if (isTraining)
                {
                    BuildTrainingToolbar(root.transform);
                    StartCoroutine(ApplyTrainingOpening(package));
                }
            }
            catch (Exception exception)
            {
                GundamLobby.PlayerProgress.ClearBattlePreparation();
                Destroy(root);
                Debug.LogException(exception, this);
                ShowResult("Không thể bắt đầu trận chiến", "Không thể tải đội hình chiến đấu.");
            }
        }

        void ConfigureCameraRendering(Camera cam)
        {
            if (!cam) return;
            cam.tag = "MainCamera";
            cam.useOcclusionCulling = false;
            var urp = cam.GetComponent<UniversalAdditionalCameraData>();
            if (!urp) urp = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            urp.renderPostProcessing = copiedPostProcessing || plan.isFinalDomainBoss;
            urp.requiresColorOption = copiedColorOption;
            urp.requiresDepthOption = copiedDepthOption;
            if (plan.urpRendererIndex >= 0)
                urp.SetRenderer(plan.urpRendererIndex);
        }

        void Update()
        {
            bool domainActive = bossDomain && bossDomain.IsDomainRunning;
            GundamLobby.GundamBgmManager.SetDomainDuck(domainActive);
            GundamLobby.GundamBgmManager.SetPauseDuck(paused || (activePackage && activePackage.IsPaused));
            if (activePackage && !resultShown && !domainActive && activePackage.Opponents != null && activePackage.Opponents.Length > 0)
            {
                var lead = activePackage.Opponents[0];
                bool bossLow = lead && lead.IsAlive && (lead.Health / (float)Mathf.Max(1, lead.maxHealth)) <= 0.50f;
                int burst = TurnBasedBattle.AI.SkillAdvisorStateExtractor.GetBurst(activePackage);
                GundamLobby.GundamBgmManager.SetBossClimax(bossLow || burst >= CharacterCombatProfile.MaximumBurst);
            }
            if (domainActive) return;
            var kb = Keyboard.current;
            if (kb != null && false /* Global BattlePauseOverlay handles Escape */ && !changingScene && !resultShown && activePackage && !activePackage.Cinematic)
                TogglePause();
        }

        void LateUpdate()
        {
            if (paused || !activePackage || (bossDomain && bossDomain.IsDomainRunning) || GundamLobby.OnlineBattleSync.PvpResultHandled) return;
            bool isOnlineCoop = GundamLobby.OnlineBattleSync.IsCoopOnline;
            bool isOnlinePvp = GundamLobby.OnlineBattleSync.IsPvpMatch || (GundamLobby.SortieSession.IsPvP && !string.IsNullOrEmpty(GundamLobby.SortieSession.OnlineRoomCode));
            bool isOnlineMulti = isOnlineCoop || isOnlinePvp;
            if (isOnlineMulti && !activePackage.Cinematic)
            {
                if (activePackage.Opponents != null && activePackage.Opponents.Length > 0 && activePackage.Opponents.All(e => !e || !e.IsAlive))
                    activePackage.ForceOnlineVictory = true;
                else if (activePackage.player && !activePackage.player.IsAlive)
                    activePackage.ForceOnlineDefeat = true;
            }
            bool canClaimCoopVictoryAfterKnockout = isOnlineCoop && !victoryShown && activePackage.Victory;
            if (resultShown && !canClaimCoopVictoryAfterKnockout) return;
            if (activePackage.Victory)
            {
                victoryShown = true;
                spectatingCoop = false;
                if (spectatorPillRoot) spectatorPillRoot.SetActive(false);
                if (overlayRoot) overlayRoot.SetActive(false);
                bool isTutorialTrial = GundamLobby.SortieSession.IsTutorialTrial;
                if (!GundamGame.Administration.BattleDebugSession.SuppressRewards && !isTutorialTrial && (GundamLobby.SortieSession.IsCampaign || GundamLobby.SortieSession.IsChallenge) && runtimeStage) runtimeStage.MarkCleared();
                int credits = GundamLobby.SortieSession.Reward(plan.creditReward);
                int cores = GundamLobby.SortieSession.Reward(plan.fCoreReward);
                bool rewarded = !isTutorialTrial && !GundamLobby.SortieSession.Practice &&
                    GundamLobby.PlayerProgress.AwardVictory(credits, cores, rewardRunId);
                if (rewarded)
                    GundamLobby.CloudSyncClient.ReportVictory(plan.stageId, credits, cores, rewardRunId);
                resultShown = true;
                GundamLobby.GundamBgmManager.PlayStinger(GundamLobby.BgmState.Victory);
                int total = activePackage.Opponents.Length;
                int normalLimit = StoryCampaignCatalog.MapsCount * StoryCampaignCatalog.LevelsPerMap;
                bool inChallenge = stageIndex >= normalLimit;
                int nextIdx = !isOnlineMulti && !isTutorialTrial && !GundamLobby.SortieSession.Practice && (inChallenge ? stageIndex + 1 < StoryCampaignCatalog.Stages.Length : stageIndex + 1 < normalLimit)
                    ? stageIndex + 1 : -1;
                string stageHeader = runtimeStage ? $"{runtimeStage.stageId}  /  {runtimeStage.locationName}" : $"{plan.stageId}  /  {plan.locationName}";
                if (StoryVictoryScreen.Show(transform, new StoryVictoryScreen.Data
                    {
                        stageHeader = stageHeader,
                        defeated = total,
                        total = total,
                        credits = credits,
                        cores = cores,
                        rewarded = rewarded,
                        tutorial = isTutorialTrial,
                        challenge = inChallenge,
                        hasNext = nextIdx >= 0,
                        autoExitSeconds = isOnlineMulti ? 4.5f : 0f,
                        autoLobbyPrimary = isOnlineMulti,
                        player = activePackage.player,
                    },
                    isOnlineMulti || nextIdx < 0 ? null : (Action)(() => OpenStage(nextIdx)),
                    isOnlineMulti || isTutorialTrial ? null : (Action)(() => OpenStage(stageIndex)),
                    ReturnToLobby))
                    return;
                ShowResult(
                    "CHIẾN THẮNG",
                    stageHeader + $"\nMục tiêu đã hạ   {total} / {total}" +
                    (isTutorialTrial
                        ? "\nHOÀN THÀNH ĐẤU THỬ TÂN THỦ (+2,000 CREDITS + 1 MÔ-ĐUN ASSAULT)\nNhấn VỀ SẢNH để tiếp tục mua đồ tại CỬA HÀNG & gán trang bị!"
                        : (rewarded ? "\nPHẦN THƯỞNG  +" + credits.ToString("N0") + " CREDITS  /  +" + cores + " F-CORE" : "\nTẬP LUYỆN TỰ DO · KHÔNG THƯỞNG")) +
                    (isOnlineMulti ? "\nĐội hình đã chiến thắng! Đang tự động thoát ra Sảnh..." : ""),
                    nextIdx >= 0 ? (inChallenge ? "THỬ THÁCH TIẾP" : "MÀN TIẾP THEO") : null,
                    nextIdx,
                    showRetry: !isTutorialTrial && !isOnlineMulti);
                if (isOnlineMulti) StartCoroutine(AutoReturnToLobbyFallbackRoutine(4.5f));
            }
            else if (activePackage.Defeat && !defeatShown)
            {
                defeatShown = true;
                resultShown = true;
                GundamLobby.GundamBgmManager.PlayStinger(GundamLobby.BgmState.Defeat);
                int defeated = activePackage.Opponents.Count(enemy => !enemy.IsAlive);
                int total = activePackage.Opponents.Length;
                string stageHeader = runtimeStage ? $"{runtimeStage.stageId}  /  {runtimeStage.locationName}" : $"{plan.stageId}  /  {plan.locationName}";
                bool hasAliveCoopAlly = isOnlineCoop && GundamLobby.OnlineBattleSync.AliveCoopParticipantCount > 0;
                string coopNote = isOnlineCoop
                    ? (hasAliveCoopAlly
                        ? "\nBấm CHƠI LẠI để hỏi đồng đội cùng chơi lại, hoặc bấm [X] để xem đồng đội đánh tiếp."
                        : "\nToàn đội đã gục ngã — Tự động về Sảnh sau 4s (hoặc bấm CHƠI LẠI / VỀ SẢNH).")
                    : "";
                ShowResult("THẤT BẠI", stageHeader + $"\nMục tiêu đã hạ   {defeated} / {total}" + coopNote,
                    showRetry: !isOnlinePvp, allowClose: hasAliveCoopAlly);
                if (isOnlinePvp || (isOnlineCoop && !hasAliveCoopAlly))
                    StartCoroutine(AutoReturnToLobbyFallbackRoutine(4.0f));
            }
        }

        IEnumerator ApplyTrainingOpening(CharacterBattlePackage package)
        {
            yield return null;
            if (package) package.FillBurst();
        }

        void BuildTrainingToolbar(Transform parent)
        {
            var assets = StoryArenaSession.Assets;
            var font = GundamLobby.AuthSession.FindVietnameseFont(assets && assets.bodyFont ? assets.bodyFont : null);
            if (!font) return;

            var canvasGo = new GameObject("Training Toolbar Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(parent, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 160;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;

            const float totalW = 730f;
            float startX = (1920f - totalW) * .5f;
            var bar = GundamLobby.ProgressionUi.Shape("Training Bar", canvasGo.transform, startX, 12f, totalW, 42f,
                new Color(.02f, .06f, .10f, .92f), new Color(.125f, .785f, .965f, .75f));
            bar.cut = 8f;

            var tag = GundamLobby.ProgressionUi.Text("Mode Tag", "TẬP LUYỆN", bar.transform, font, 14f, 0f, 118f, 42f, 17f, GundamLobby.ProgressionUi.Cyan);
            tag.alignment = TextAlignmentOptions.MidlineLeft;
            tag.enableAutoSizing = false;

            float x = 136f;
            AddToolbarButton(bar.transform, font, "+5 BURST", x, 130f, () => { if (activePackage) activePackage.FillBurst(); });
            x += 138f;
            AddToolbarButton(bar.transform, font, "HỒI ĐẦY HP", x, 134f, () => { if (activePackage) activePackage.HealPlayerFull(); });
            x += 142f;
            AddToolbarButton(bar.transform, font, "HỒI LẠI ĐỊCH", x, 152f, () => { if (activePackage) activePackage.ResetOpponents(); });
            x += 160f;
            AddToolbarButton(bar.transform, font, "ĐỔI BẢN ĐỒ", x, 136f, () =>
            {
                int nextMap = (plan.mapIndex + 1) % StoryCampaignCatalog.MapsCount;
                OpenStage(nextMap * StoryCampaignCatalog.LevelsPerMap);
            });
        }

        static void AddToolbarButton(Transform parent, TMP_FontAsset font, string label, float x, float w, Action onClick)
        {
            var btn = GundamLobby.ProgressionUi.Button("Tool " + label, label, parent, font, x, 5f, w, 32f, () => onClick(), false);
            var txt = btn.GetComponentInChildren<TMP_Text>();
            if (txt) { txt.enableAutoSizing = false; txt.fontSize = 15f; }
        }

        DemoFighter SpawnPlayerGundamActor(string unitId, string displayLabel, Transform slot, Transform parent)
        {
            string cleanId = PlayerSelectionData.Supports(unitId) ? unitId : PlayerSelectionData.DefaultId;
            var prof = PlayerSelectionData.Load(cleanId);
            var pkg = prof && prof.combatPrefab ? prof.combatPrefab.GetComponent<CharacterBattlePackage>() : null;
            DemoFighter fighter;

            if (pkg && pkg.extreme && pkg.extreme.modelPrefab)
            {
                var holder = new GameObject("Online Gundam / " + cleanId);
                holder.transform.SetParent(parent, false);
                holder.transform.SetPositionAndRotation(slot.position, slot.rotation);
                var model = Instantiate(pkg.extreme.modelPrefab, holder.transform);
                var renders = model.GetComponentsInChildren<Renderer>(true);
                if (renders.Length > 0)
                {
                    var b = renders[0].bounds;
                    foreach (var r in renders) b.Encapsulate(r.bounds);
                    float sc = 2f / Mathf.Max(.01f, b.size.y);
                    model.transform.localScale *= sc;
                    model.transform.position += (holder.transform.position - new Vector3(b.center.x, b.min.y, b.center.z)) * sc;
                }
                model.transform.RotateAround(holder.transform.position, Vector3.up, 180f);
                fighter = holder.AddComponent<DemoFighter>();
                fighter.visual = model.transform;
                fighter.height = 2f;
            }
            else if (pkg && pkg.player)
            {
                var clone = Instantiate(pkg.player.gameObject, slot.position, slot.rotation, parent);
                clone.name = "Online Gundam / " + cleanId;
                fighter = clone.GetComponent<DemoFighter>();
            }
            else
            {
                var fallback = Instantiate(runtimeStage.opponents[0].prefab, slot.position, slot.rotation, parent);
                if (fallback.TryGetComponent<EnemyBrain>(out var eb)) Destroy(eb);
                fighter = fallback.GetComponent<DemoFighter>();
            }

            if (prof) prof.ApplyStats(fighter);
            fighter.displayName = displayLabel;
            fighter.ResetFighter();
            GundamLobby.GundamSkinBinding.EnsureUrpMaterials(fighter.gameObject);

            // Attach authentic idle hover + 100% authentic local VFX & 4-slot skill animations on remote Gundams!
            var idleMotion = fighter.gameObject.AddComponent<MechaIdleMotion>();
            idleMotion.unitId = cleanId;
            idleMotion.fighter = fighter;
            idleMotion.visualTarget = fighter.visual ? fighter.visual : fighter.transform;
            var ufx = fighter.gameObject.AddComponent<GundamGame.Unicorn.UnicornCombatEffects>();
            ufx.Initialize(idleMotion.visualTarget.gameObject);
            idleMotion.unicornFx = ufx;

            if (pkg && pkg.unicorn && pkg.unicorn.clips != null)
            {
                var clips = pkg.unicorn.clips;
                idleMotion.idleClip = System.Array.Find(clips, c => c && (c.name == "Idle" || c.name == "Unicorn_Idle"));
                idleMotion.skillClips[0] = (prof && prof.skills != null && prof.skills.Length > 0 && prof.skills[0].animation)
                    ? prof.skills[0].animation
                    : System.Array.Find(clips, c => c && (c.name == "TwinVulcan" || c.name == "Unicorn_TwinVulcan"));
                idleMotion.skillClips[1] = (prof && prof.skills != null && prof.skills.Length > 1 && prof.skills[1].animation)
                    ? prof.skills[1].animation
                    : System.Array.Find(clips, c => c && (c.name == "PsychoFrameAwakening" || c.name == "Unicorn_PsychoFrameAwakening"));
                idleMotion.skillClips[2] = (prof && prof.skills != null && prof.skills.Length > 2 && prof.skills[2].animation)
                    ? prof.skills[2].animation
                    : System.Array.Find(clips, c => c && (c.name == "BeamMagnum" || c.name == "Unicorn_BeamMagnum"));
                idleMotion.skillClips[3] = (prof && prof.skills != null && prof.skills.Length > 3 && prof.skills[3].animation)
                    ? prof.skills[3].animation
                    : System.Array.Find(clips, c => c && (c.name == "FullBurst" || c.name == "Unicorn_FullBurst"));

                // IMPORTANT: Unicorn clips animate relative to UnicornCombatDemo.model (child of Visual), NOT Visual itself!
                GameObject sampleGo = idleMotion.visualTarget.gameObject;
                if (pkg.unicorn.model)
                {
                    string targetName = pkg.unicorn.model.name;
                    foreach (var tr in fighter.GetComponentsInChildren<Transform>(true))
                    {
                        if (tr != fighter.transform && tr.name == targetName)
                        {
                            sampleGo = tr.gameObject;
                            break;
                        }
                    }
                }
                else if (idleMotion.visualTarget.childCount > 0)
                {
                    sampleGo = idleMotion.visualTarget.GetChild(0).gameObject;
                }
                idleMotion.sampleTarget = sampleGo;
                idleMotion.hoverAmplitude = 0.11f;
                idleMotion.swayDegrees = 1.5f;
            }
            else if (pkg && pkg.rouge && pkg.rouge.presentation && pkg.rouge.presentation.animationRig && pkg.rouge.presentation.animationRig.idle)
            {
                var rig = pkg.rouge.presentation.animationRig;
                idleMotion.idleClip = rig.idle;
                idleMotion.skillClips[0] = rig.antenna ? rig.antenna : rig.rifle;
                idleMotion.skillClips[1] = rig.blade ? rig.blade : rig.rifle;
                idleMotion.skillClips[2] = rig.barrage ? rig.barrage : rig.rifle;
                idleMotion.skillClips[3] = rig.launcher ? rig.launcher : rig.barrage;
                idleMotion.sampleTarget = fighter.gameObject;
                idleMotion.usePlayableAnimator = true;
                idleMotion.hoverAmplitude = 0.08f;
                idleMotion.swayDegrees = 1.4f;
            }
            else
            {
                // Extreme: attach real ExtremeSkillEffects + real hand bones + all 4 skill clips & durations!
                var efx = fighter.gameObject.AddComponent<ExtremeSkillEffects>();
                efx.Initialize();
                idleMotion.extremeFx = efx;
                var smr = idleMotion.visualTarget.GetComponentInChildren<SkinnedMeshRenderer>(true);
                if (smr && smr.bones != null && smr.bones.Length > 38)
                {
                    idleMotion.leftHand = smr.bones[16];
                    idleMotion.rightHand = smr.bones[38];
                }
                var previewAnim = fighter.GetComponentInChildren<GundamLobby.LobbyPreviewAnimation>(true);
                if (previewAnim)
                {
                    previewAnim.enabled = true;
                    idleMotion.previewAnimation = previewAnim;
                    idleMotion.idleClip = previewAnim.clip;
                }
                if (prof && prof.skills != null)
                {
                    for (int s = 0; s < 4 && s < prof.skills.Length; s++)
                    {
                        idleMotion.skillClips[s] = prof.skills[s].animation;
                        idleMotion.skillDurations[s] = prof.skills[s].duration;
                    }
                }
                idleMotion.hoverAmplitude = 0.11f;
                idleMotion.swayDegrees = 1.8f;
            }

            return fighter;
        }

        public void TogglePause()
        {
            GundamGame.BattlePauseOverlay.Show();
        }

        void BuildOverlayUi()
        {
            var assets = StoryArenaSession.Assets;
            var viFont = GundamLobby.AuthSession.FindVietnameseFont(assets ? assets.bodyFont : null);
            var bodyFont = viFont ? viFont : (assets ? assets.bodyFont : null);
            var displayFont = viFont ? viFont : (assets ? assets.displayFont : null);

            var canvasGo = new GameObject("Story Arena Overlay", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 180;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.55f;

            overlayRoot = Area(canvasGo.transform, "Result Panel", 0, 0, 1, 1).gameObject;
            var shade = Image(overlayRoot.transform, "Backdrop", 0, 0, 1, 1, new Color(.008f, .018f, .035f, .78f));
            shade.raycastTarget = true;

            var card = Plate(overlayRoot.transform, "Dialog Plate", .24f, .25f, .76f, .75f, Cyan, 24);
            card.raycastTarget = true;
            Image(card.transform, "Top Accent", .04f, .982f, .32f, .992f, Cyan);

            resultTitle = Text(card.transform, "Title", "", displayFont, .11f, .68f, .89f, .90f, 56, White, TextAlignmentOptions.Center, true);
            resultDetail = Text(card.transform, "Detail", "", bodyFont, .08f, .38f, .92f, .66f, 26, Muted, TextAlignmentOptions.Center);
            resultDetail.textWrappingMode = TextWrappingModes.Normal;

            var xPlate = Plate(card.transform, "Close X Button", .91f, .86f, .98f, .97f, new Color(.95f, .42f, .44f, .95f), 8);
            xPlate.color = new Color(.24f, .06f, .09f, .96f);
            overlayCloseXButton = StoryHudUi.Button(xPlate, DismissOverlayToSpectate);
            Text(xPlate.transform, "X Label", "X", displayFont, 0f, 0f, 1f, 1f, 24, White, TextAlignmentOptions.Center, true);
            overlayCloseXButton.gameObject.SetActive(false);

            resumeButton = CreateDialogButton(card.transform, "TIẾP TỤC", displayFont, Cyan, TogglePause, out _);
            retryButton = CreateDialogButton(card.transform, "CHƠI LẠI", displayFont, Line, OnRetryButtonClicked, out _);
            primaryButton = CreateDialogButton(card.transform, "MÀN TIẾP THEO", displayFont, Cyan, () => OpenStage(primaryNextIndex), out primaryLabel);
            lobbyButton = CreateDialogButton(card.transform, "VỀ SẢNH", displayFont, Line, ReturnToLobby, out _);
            GundamLobby.OnlineBattleSync.CoopRetryStatusChanged += HandleCoopRetryStatusChanged;

            var pillPlate = Plate(canvasGo.transform, "Spectator Pill", .015f, .765f, .33f, .818f, Cyan, 10);
            pillPlate.color = new Color(.018f, .052f, .086f, .95f);
            StoryHudUi.Button(pillPlate, ReopenDefeatOverlayFromSpectate);
            Text(pillPlate.transform, "Pill Label", "ĐANG XEM ĐỒNG ĐỘI · BẤM MỞ LẠI CHƠI LẠI / VỀ SẢNH", bodyFont, .04f, .06f, .96f, .94f, 16, Cyan, TextAlignmentOptions.Center, true);
            spectatorPillRoot = pillPlate.gameObject;
            spectatorPillRoot.SetActive(false);

            overlayRoot.SetActive(false);
        }

        void DismissOverlayToSpectate()
        {
            if (changingScene) return;
            spectatingCoop = true;
            if (overlayRoot) overlayRoot.SetActive(false);
            if (spectatorPillRoot) spectatorPillRoot.SetActive(true);
        }

        void ReopenDefeatOverlayFromSpectate()
        {
            if (changingScene || victoryShown) return;
            spectatingCoop = false;
            if (spectatorPillRoot) spectatorPillRoot.SetActive(false);
            if (overlayRoot) overlayRoot.SetActive(true);
        }

        static Button CreateDialogButton(Transform parent, string label, TMP_FontAsset font, Color edge, Action onClick, out TMP_Text text)
        {
            var plate = Plate(parent, label + " Button", .08f, .15f, .30f, .31f, edge, 12);
            var btn = StoryHudUi.Button(plate, onClick);
            text = Text(plate.transform, "Label", label, font, .06f, .10f, .94f, .90f, 24, White, TextAlignmentOptions.Center, true);
            return btn;
        }

        void ShowResult(string title, string detail, string primary = null, int nextStageIdx = -1,
            bool showLobby = true, bool showRetry = false, bool showResume = false, bool allowClose = false)
        {
            primaryNextIndex = nextStageIdx;
            resultTitle.text = title;
            resultDetail.text = detail;
            primaryButton.gameObject.SetActive(primary != null && nextStageIdx >= 0);
            primaryLabel.text = primary ?? string.Empty;
            lobbyButton.gameObject.SetActive(showLobby);
            retryButton.gameObject.SetActive(showRetry);
            resumeButton.gameObject.SetActive(showResume);
            if (overlayCloseXButton) overlayCloseXButton.gameObject.SetActive(allowClose);
            if (spectatorPillRoot) spectatorPillRoot.SetActive(false);
            overlayRoot.SetActive(true);

            var visible = new[] { resumeButton, retryButton, primaryButton, lobbyButton }
                .Where(b => b && b.gameObject.activeSelf).ToArray();
            float step = 0.84f / Mathf.Max(1, visible.Length);
            for (int i = 0; i < visible.Length; i++)
            {
                var rect = (RectTransform)visible[i].transform;
                rect.anchorMin = new Vector2(0.08f + step * i + 0.012f, 0.14f);
                rect.anchorMax = new Vector2(0.08f + step * (i + 1) - 0.012f, 0.30f);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
            }
            if (visible.Length > 0 && EventSystem.current)
                EventSystem.current.SetSelectedGameObject(visible[0].gameObject);
        }

        void OnRetryButtonClicked()
        {
            if (changingScene) return;
            if (!GundamLobby.OnlineBattleSync.IsCoopOnline)
            {
                OpenStage(stageIndex);
                return;
            }
            if (retryButton) retryButton.interactable = false;
            if (resultDetail)
                resultDetail.text = "ĐÃ GỬI YÊU CẦU CHƠI LẠI!\nĐang chờ đồng đội xác nhận... (Bạn vẫn có thể bấm VỀ SẢNH)";
            GundamLobby.OnlineBattleSync.RequestCoopRetry();
        }

        void HandleCoopRetryStatusChanged(string message, bool allowRetryAgain)
        {
            if (!resultShown || changingScene) return;
            if (spectatingCoop && overlayRoot && !overlayRoot.activeSelf)
                ReopenDefeatOverlayFromSpectate();
            if (!overlayRoot || !overlayRoot.activeSelf) return;
            if (resultDetail && !string.IsNullOrEmpty(message))
                resultDetail.text = message;
            if (retryButton)
                retryButton.interactable = allowRetryAgain;
        }

        IEnumerator AutoReturnToLobbyFallbackRoutine(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            if (!changingScene && !GundamLobby.OnlineBattleSync.IsCoopRetryBusy) ReturnToLobby();
        }

        void OpenStage(int targetIndex)
        {
            if (changingScene || targetIndex < 0 || targetIndex >= StoryCampaignCatalog.Stages.Length) return;
            changingScene = true;
            SetButtonsInteractable(false);
            resultTitle.text = "ĐANG TẢI";
            resultDetail.text = StoryCampaignCatalog.Stages[targetIndex].locationName;
            StoryArenaSession.Launch(targetIndex);
        }

        void ReturnToLobby()
        {
            if (changingScene) return;
            changingScene = true;
            SetButtonsInteractable(false);
            if (GundamLobby.OnlineBattleSync.IsPvpMatch && !resultShown && !GundamLobby.OnlineBattleSync.PvpResultHandled)
            {
                Time.timeScale = 1f;
                overlayRoot.SetActive(false);
                GundamLobby.OnlineBattleSync.TriggerLocalPvpForfeitExit();
                return;
            }
            resultTitle.text = "ĐANG TẢI";
            resultDetail.text = "SẢNH CHÍNH";
            GundamLobby.OnlineBattleSync.NotifyLocalLeaveBattle();
            GundamLobby.SortieSession.OnlineRoomCode = "";
            GundamLobby.SortieSession.OnlineSquadCount = 1;
            StoryArenaSession.Clear();
            GundamLobby.GundamBgmManager.ClearBattleModifiers();
            GundamLobby.GundamBgmManager.SetState(GundamLobby.BgmState.Lobby, 1.1f);
            Time.timeScale = 1f;
            overlayRoot.SetActive(false);
            if (!GundamGame.GameLoadingScreen.Load(StoryStage.LobbyScenePath, GundamGame.Loc.Get("loadscreen.lobby"),
                    GundamGame.Loc.Get("loadscreen.lobbySub"), GundamGame.Loc.Get("loadscreen.tag.return")))
                SceneManager.LoadSceneAsync(StoryStage.LobbyScenePath);
        }

        void SetButtonsInteractable(bool interactable)
        {
            if (primaryButton) primaryButton.interactable = interactable;
            if (lobbyButton) lobbyButton.interactable = interactable;
            if (retryButton) retryButton.interactable = interactable;
            if (resumeButton) resumeButton.interactable = interactable;
        }

        void OnDestroy()
        {
            GundamLobby.OnlineBattleSync.CoopRetryStatusChanged -= HandleCoopRetryStatusChanged;
            Time.timeScale = 1f;
            GundamLobby.GundamBgmManager.ClearBattleModifiers();
            GundamLobby.PlayerProgress.ClearBattlePreparation();
            GundamLobby.SortieSession.IsTutorialTrial = false;
            foreach (var p in runtimeEnemyProfiles) if (p) Destroy(p);
            foreach (var cfg in runtimeBossConfigs) if (cfg) Destroy(cfg);
            if (runtimeStage) Destroy(runtimeStage);
        }
    }
}
