using System;
using System.Collections;
using System.Collections.Generic;
using GundamGame.CombatDemo;
using UnityEngine;
using UnityEngine.UI;

namespace GundamLobby
{
    /// <summary>
    /// Orchestrates the interactive New-Player Onboarding Tutorial:
    /// - Lobby tour with forced glowing spotlights
    /// - Explain-on-tap Notes for every Battle Map Pin (01-06) & Mode (01-04) including enemy/Boss intel
    /// - Quest 1: Playable Trial Map (StreetCity_Battle with BattleTutorialCoach)
    /// - Quest 2: Guided Shop item purchase (opens SHOP -> spotlight affordable card -> spotlight BUY)
    /// - Quest 3: Guided 3D Gundam equipment mounting (opens WEAPONRY -> spotlight RightArm -> option -> EQUIP PART)
    /// - Permanent Skip & Settings Replay support.
    /// </summary>
    public sealed class TutorialDirector : MonoBehaviour
    {
        public static TutorialDirector Instance { get; private set; }

        enum FlowPhase
        {
            Idle,
            IntroWelcome,
            ForceClickBattleNav,
            ForceClickMapPin01,
            PostMap01Choice,
            ForceClickShopNav,
            ShopForceCard,
            ShopForceBuy,
            ForceClickWeaponryNav,
            WeaponryForcePart,
            WeaponryForceOption,
            WeaponryForceEquip,
            CompletedCelebration
        }

        HomeLobbyDashboard dashboard;
        FlowPhase phase = FlowPhase.Idle;
        readonly HashSet<int> explainedMaps = new HashSet<int>();
        readonly HashSet<int> explainedModes = new HashSet<int>();
        bool subscribed;
        bool graduationShown;

        public static bool IsTutorialActive => AuthSession.IsAuthenticated && PlayerProgress.TutorialStatus == 1;
        public static bool IsExpectingMapPinClick => Instance != null && Instance.phase == FlowPhase.ForceClickMapPin01;

        static bool BattleDone => PlayerProgress.HasTutorialFlag("done_battle");
        static bool ShopDone => PlayerProgress.HasTutorialFlag("done_shop");
        static bool EquipDone => PlayerProgress.HasTutorialFlag("done_equip");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic()
        {
            Instance = null;
        }

        public static TutorialDirector EnsureInstance(HomeLobbyDashboard dash)
        {
            if (Instance == null)
            {
                var go = new GameObject("Tutorial Director");
                Instance = go.AddComponent<TutorialDirector>();
            }
            if (dash != null) Instance.dashboard = dash;
            Instance.EnsureSubscribed();
            return Instance;
        }

        public static void EnsureForCurrentAccount(HomeLobbyDashboard dash)
        {
            if (!dash) return;
            if (!IsTutorialActive)
            {
                ResetSessionUi();
                return;
            }
            var dir = EnsureInstance(dash);
            dir.ResumeActiveOnboarding();
        }

        public static void BeginOnboarding(HomeLobbyDashboard dash)
        {
            if (!dash) dash = FindAnyObjectByType<HomeLobbyDashboard>(FindObjectsInactive.Include);
            if (!dash) return;
            var dir = EnsureInstance(dash);
            dir.explainedMaps.Clear();
            dir.explainedModes.Clear();
            dir.graduationShown = false;
            dir.StartCoroutine(dir.BeginIntroRoutine());
        }

        public static void RestartFromSettings(HomeLobbyDashboard dash)
        {
            PlayerProgress.ResetTutorialForReplay();
            AuthSession.SyncTutorialStatusToServer(CloudSyncClient.Instance, 1);
            if (dash) dash.OpenLaboratory();
            BeginOnboarding(dash);
        }

        public static void ResetSessionUi()
        {
            TutorialSpotlightUi.HideImmediate();
            if (Instance != null)
            {
                Instance.StopAllCoroutines();
                Instance.phase = FlowPhase.Idle;
            }
        }

        void OnDestroy()
        {
            Unsubscribe();
            if (Instance == this) Instance = null;
        }

        void EnsureSubscribed()
        {
            if (subscribed) return;
            subscribed = true;
            BattleController.BattleOpened += OnBattleOpened;
            BattleController.BattleClosed += OnBattleClosed;
            BattleController.LocationUserSelected += OnBattleLocationSelected;
            BattleController.ModeUserSelected += OnBattleModeSelected;
            ShopController.ShopOpened += OnShopOpened;
            ShopController.ShopClosed += OnShopClosed;
            ShopController.ShopItemShown += OnShopItemShown;
            ShopController.ShopItemPurchased += OnShopItemPurchased;
            WeaponryLoadout.WeaponryOpened += OnWeaponryOpened;
            WeaponryLoadout.WeaponryClosed += OnWeaponryClosed;
            WeaponryLoadout.PartSelectedEvent += OnWeaponryPartSelected;
            WeaponryLoadout.OptionSelectedEvent += OnWeaponryOptionSelected;
            WeaponryLoadout.PartEquippedEvent += OnWeaponryPartEquipped;
        }

        void Unsubscribe()
        {
            if (!subscribed) return;
            subscribed = false;
            BattleController.BattleOpened -= OnBattleOpened;
            BattleController.BattleClosed -= OnBattleClosed;
            BattleController.LocationUserSelected -= OnBattleLocationSelected;
            BattleController.ModeUserSelected -= OnBattleModeSelected;
            ShopController.ShopOpened -= OnShopOpened;
            ShopController.ShopClosed -= OnShopClosed;
            ShopController.ShopItemShown -= OnShopItemShown;
            ShopController.ShopItemPurchased -= OnShopItemPurchased;
            WeaponryLoadout.WeaponryOpened -= OnWeaponryOpened;
            WeaponryLoadout.WeaponryClosed -= OnWeaponryClosed;
            WeaponryLoadout.PartSelectedEvent -= OnWeaponryPartSelected;
            WeaponryLoadout.OptionSelectedEvent -= OnWeaponryOptionSelected;
            WeaponryLoadout.PartEquippedEvent -= OnWeaponryPartEquipped;
        }

        TutorialSpotlightUi Ui
        {
            get
            {
                var u = TutorialSpotlightUi.EnsureInstance();
                u.SetCallbacks(SkipAll, OnQuestJumpClicked);
                return u;
            }
        }

        void RefreshTracker(bool show = true)
        {
            if (!IsTutorialActive)
            {
                Ui.HideTracker();
                return;
            }
            Ui.UpdateQuestTracker(show, BattleDone, ShopDone, EquipDone);
        }

        void ResumeActiveOnboarding()
        {
            if (!IsTutorialActive) return;

            if (BattleDone && ShopDone && EquipDone)
            {
                CompleteAllQuests();
                return;
            }

            // Just returned from Trial Battle! Celebrate and guide to Quest 2 (SHOP)
            if (BattleDone && !ShopDone && !PlayerProgress.HasTutorialFlag("post_battle_noted"))
            {
                PlayerProgress.MarkTutorialFlag("post_battle_noted");
                StartCoroutine(PostBattleToShopRoutine());
                return;
            }

            if (!BattleDone && !PlayerProgress.HasTutorialFlag("intro_seen"))
            {
                StartCoroutine(BeginIntroRoutine());
                return;
            }

            phase = FlowPhase.Idle;
            Ui.HideSpotlight();
            RefreshTracker(true);
        }

        // ─── Intro & Lobby Tour ───

        IEnumerator BeginIntroRoutine()
        {
            yield return null;
            if (!IsTutorialActive) yield break;

            RefreshTracker(false);
            phase = FlowPhase.IntroWelcome;
            PlayerProgress.MarkTutorialFlag("intro_seen");

            Ui.ShowInfoNote(
                "HƯỚNG DẪN TÂN THỦ  ·  KHỞI ĐỘNG",
                "CHÀO MỪNG TỚI CĂN CỨ GUNDAM!",
                "Trong hướng dẫn nhanh này, bạn sẽ làm quen toàn bộ hệ thống qua 3 trải nghiệm thực tế:\n" +
                "1) Khám phá Bản đồ 3D & Chơi thử 1 trận chiến tập huấn.\n" +
                "2) Vào SHOP mua thử trang bị đầu tiên bằng Credits.\n" +
                "3) Vào WEAPONRY gắn mô-đun lên bộ phận 3D của Gundam để tăng chỉ số.",
                "Mẹo: Các nút cần bấm sẽ PHÁT SÁNG NHẤP NHÁY và có bảng NOTE giải thích chi tiết (kể cả thông tin từng loại quái & Boss).",
                "Nhấn nút bên dưới để bắt đầu bước đầu tiên!",
                "BẮT ĐẦU HƯỚNG DẪN >",
                () => StartCoroutine(SpotlightBattleNavRoutine()),
                "TỰ KHÁM PHÁ (HIỆN TRACKER)",
                () =>
                {
                    phase = FlowPhase.Idle;
                    Ui.HideSpotlight();
                    RefreshTracker(true);
                });
        }

        IEnumerator SpotlightBattleNavRoutine()
        {
            yield return null;
            if (!IsTutorialActive || !dashboard) yield break;

            if (dashboard.battlePanel && dashboard.battlePanel.IsOpen)
            {
                OnBattleOpened(dashboard.battlePanel);
                yield break;
            }

            dashboard.OpenLaboratory();
            yield return null;

            var nav = FindActiveNavBar();
            if (nav == null || nav.battle == null)
            {
                RefreshTracker(true);
                yield break;
            }

            phase = FlowPhase.ForceClickBattleNav;
            Ui.ShowForcedSpotlight(
                (RectTransform)nav.battle.transform,
                "BƯỚC 1 / 3  ·  KHU VỰC XUẤT KÍCH",
                "NÚT CHIẾN ĐẤU — BẢN ĐỒ CHIẾN DỊCH 3D",
                "Đây là trung tâm điều phối chiến đấu gồm 6 Bản đồ Hologram 3D, Chiến dịch 30 màn, Chế độ Tập luyện, Thử thách Boss Cuối và Đấu trường Online 4P.",
                "Hãy nhấn vào nút CHIẾN ĐẤU đang phát sáng để mở Bản đồ Chiến trường!",
                enemyIntel: "Tại đây bạn sẽ xem được hồ sơ từng Map và các loại quái / Boss cần đối đầu.",
                padding: 6f,
                targetLostCallback: OnSpotlightTargetLost);
        }

        IEnumerator PostBattleToShopRoutine()
        {
            yield return new WaitForSecondsRealtime(0.25f);
            if (!IsTutorialActive || !dashboard) yield break;

            dashboard.OpenLaboratory();
            RefreshTracker(false);

            Ui.ShowInfoNote(
                "HOÀN THÀNH NHIỆM VỤ 1 / 3  ·  XUẤT SẮC!",
                "CHÚC MỪNG CHIẾN THẮNG TRẬN TẬP HUẤN!",
                "Bạn đã nắm vững cách tấn công [1], phản xạ Parry [Q] / Dodge [E], kỹ năng phá giáp [2]/[3] và tuyệt chiêu FULL BURST [4]!\nPhần thưởng +2,000 Credits & 1 Mô-đun Assault đã được gửi vào kho.",
                "Bước tiếp theo: Hãy vào SHOP để thử mua một trang bị mới cho Gundam của bạn!",
                "Nhấn TIẾP TỤC để chiếu sáng nút SHOP.",
                "ĐI MUA TRANG BỊ (SHOP) >",
                () => StartCoroutine(SpotlightShopNavRoutine()),
                "ĐỂ SAU",
                () =>
                {
                    phase = FlowPhase.Idle;
                    Ui.HideSpotlight();
                    RefreshTracker(true);
                });
        }

        IEnumerator SpotlightShopNavRoutine()
        {
            yield return null;
            if (!IsTutorialActive || !dashboard) yield break;

            if (dashboard.shopPanel && dashboard.shopPanel.IsOpen)
            {
                OnShopOpened(dashboard.shopPanel);
                yield break;
            }

            dashboard.OpenLaboratory();
            yield return null;

            var nav = FindActiveNavBar();
            if (nav == null || nav.shop == null)
            {
                dashboard.Shop();
                yield break;
            }

            phase = FlowPhase.ForceClickShopNav;
            Ui.ShowForcedSpotlight(
                (RectTransform)nav.shop.transform,
                "BƯỚC 2 / 3  ·  CỬA HÀNG TRANG BỊ",
                "NÚT CỬA HÀNG — MUA GUNDAM, MÔ-ĐUN & VẬT PHẨM",
                "Cửa hàng dùng Credits (kiếm từ chiến thắng & nhiệm vụ) để mua Gundam mới, Mô-đun lắp ráp, và Vật phẩm tăng cường; dùng Crystals để mở khóa Ngoại hình.",
                "Hãy nhấn vào nút CỬA HÀNG đang phát sáng để vào mua thử 1 trang bị!",
                padding: 6f,
                targetLostCallback: OnSpotlightTargetLost);
        }

        IEnumerator SpotlightWeaponryNavRoutine()
        {
            yield return null;
            if (!IsTutorialActive || !dashboard) yield break;

            if (dashboard.weaponry && dashboard.weaponry.IsOpen)
            {
                var loadout = dashboard.weaponry.GetComponent<WeaponryLoadout>();
                if (loadout) OnWeaponryOpened(loadout);
                yield break;
            }

            dashboard.OpenLaboratory();
            yield return null;

            // Find the WEAPONRY button inside LaboratoryDropdown
            var labDrop = FindAnyObjectByType<LaboratoryDropdown>(FindObjectsInactive.Exclude);
            if (labDrop && labDrop.weaponry && labDrop.weaponry.gameObject.activeInHierarchy)
            {
                phase = FlowPhase.ForceClickWeaponryNav;
                Ui.ShowForcedSpotlight(
                    (RectTransform)labDrop.weaponry.transform,
                    "BƯỚC 3 / 3  ·  XƯỞNG LẮP RÁP 3D",
                    "NÚT TRANG BỊ — GÁN MÔ-ĐUN LÊN GUNDAM",
                    "Tại mục Trang bị, bạn có thể xoay mô hình Gundam 3D và gắn Mô-đun vào 7 vị trí độc lập (Đầu, Thân, Tay Trái/Phải, Chân Trái/Phải, Ba-lô) để tăng HP, Tấn công, Phòng thủ, Tốc độ!",
                    "Hãy nhấn vào nút TRANG BỊ đang phát sáng để vào gắn trang bị!",
                    padding: 6f,
                    targetLostCallback: OnSpotlightTargetLost);
            }
            else
            {
                dashboard.OpenWeaponry();
            }
        }

        // ─── Battle Screen Hooks & Explain-on-Tap ───

        void OnBattleOpened(BattleController battle)
        {
            if (!IsTutorialActive || battle == null) return;
            if (!BattleDone && (phase == FlowPhase.ForceClickBattleNav || phase == FlowPhase.Idle))
            {
                StartCoroutine(SpotlightMapPin01Routine(battle));
            }
            else
            {
                RefreshTracker(true);
            }
        }

        void OnBattleClosed()
        {
            if (!IsTutorialActive) return;
            if (phase == FlowPhase.ForceClickMapPin01 || phase == FlowPhase.PostMap01Choice)
            {
                phase = FlowPhase.Idle;
                Ui.HideSpotlight();
            }
            RefreshTracker(true);
        }

        IEnumerator SpotlightMapPin01Routine(BattleController battle)
        {
            // Wait 2 frames for BattleMapPin.LateUpdate() to project 3D world coords into screen coordinates!
            yield return null;
            yield return null;
            if (!IsTutorialActive || battle == null || !battle.IsOpen) yield break;

            RefreshTracker(false);
            if (battle.pins != null && battle.pins.Length > 0 && battle.pins[0] != null)
            {
                phase = FlowPhase.ForceClickMapPin01;
                battle.RefreshHologramPinAccess();
                var map0 = TutorialCatalog.GetMapIntel(0);
                Ui.ShowForcedSpotlight(
                    (RectTransform)battle.pins[0].transform,
                    "BƯỚC 1 / 3  ·  BẢN ĐỒ HOLOGRAM 3D",
                    map0.Title,
                    map0.Description + "\n\nBạn có thể kéo chuột để xoay bản đồ 3D và nhấn vào bất kỳ điểm nào từ 01 đến 06 để xem thông tin chi tiết.",
                    "Hãy nhấn vào điểm 01 CITY STREET đang phát sáng để chọn bãi tập huấn!",
                    enemyIntel: map0.EnemyIntel,
                    padding: 10f,
                    targetLostCallback: OnSpotlightTargetLost);
            }
            else
            {
                ShowTrialBattleOffer();
            }
        }

        void OnBattleLocationSelected(BattleController battle, int mapIndex)
        {
            if (!IsTutorialActive || battle == null || !battle.IsOpen) return;

            if (phase == FlowPhase.ForceClickMapPin01 && mapIndex == 0)
            {
                explainedMaps.Add(0);
                ShowTrialBattleOffer();
                return;
            }

            // Free exploration inside BATTLE: Explain-on-tap for any Map Pin 01-06!
            if (phase == FlowPhase.Idle && !TutorialSpotlightUi.IsSpotlightActive && explainedMaps.Add(mapIndex))
            {
                var intel = TutorialCatalog.GetMapIntel(mapIndex);
                RectTransform pinRt = (battle.pins != null && mapIndex >= 0 && mapIndex < battle.pins.Length && battle.pins[mapIndex])
                    ? (RectTransform)battle.pins[mapIndex].transform
                    : null;

                Ui.ShowInfoNote(
                    intel.Badge,
                    intel.Title,
                    intel.Description,
                    intel.EnemyIntel,
                    intel.ActionHint,
                    "ĐÃ HIỂU",
                    () =>
                    {
                        Ui.HideSpotlight();
                        RefreshTracker(true);
                    },
                    !BattleDone ? "VÀO MAP CHƠI THỬ >" : null,
                    !BattleDone ? (Action)LaunchTrialBattle : null,
                    visualHighlightTarget: pinRt);
            }
        }

        void OnBattleModeSelected(BattleController battle, int modeIndex)
        {
            if (!IsTutorialActive || battle == null || !battle.IsOpen) return;

            if (phase == FlowPhase.Idle && !TutorialSpotlightUi.IsSpotlightActive && explainedModes.Add(modeIndex))
            {
                var intel = TutorialCatalog.GetModeIntel(modeIndex);
                RectTransform cardRt = (battle.cards != null && modeIndex >= 0 && modeIndex < battle.cards.Length && battle.cards[modeIndex])
                    ? (RectTransform)battle.cards[modeIndex].transform
                    : null;

                Ui.ShowInfoNote(
                    intel.Badge,
                    intel.Title,
                    intel.Description,
                    intel.EnemyIntel,
                    intel.ActionHint,
                    "ĐÃ HIỂU",
                    () =>
                    {
                        Ui.HideSpotlight();
                        RefreshTracker(true);
                    },
                    visualHighlightTarget: cardRt);
            }
        }

        void ShowTrialBattleOffer()
        {
            phase = FlowPhase.PostMap01Choice;
            Ui.ShowInfoNote(
                "NHIỆM VỤ 1 / 3  ·  CHƠI THỬ 1 MAP",
                "SẴN SÀNG XUẤT KÍCH TẬP HUẤN TẠI CITY STREET!",
                "Trận tập huấn giúp bạn trực tiếp thực hành:\n" +
                "• [1] Đòn đánh cơ bản tích điểm BURST\n" +
                "• [Q] Parry / [E] Dodge có làm chậm thời gian khi địch tấn công\n" +
                "• [2]/[3] Kỹ năng phá giáp & [4] Tuyệt chiêu FULL BURST!",
                "Đối thủ: 1× RX-78-2 Tập Huấn (HP giảm 45%, ATK giảm 55% — an toàn tuyệt đối, không thể thua!).",
                "Hoàn thành nhận ngay +2,000 Credits & 1 Mô-đun Assault!",
                "VÀO MAP CHƠI THỬ NGAY >",
                LaunchTrialBattle,
                "XEM THÊM CÁC MAP KHÁC",
                () =>
                {
                    phase = FlowPhase.Idle;
                    Ui.HideSpotlight();
                    RefreshTracker(true);
                });
        }

        public void LaunchTrialBattle()
        {
            if (!dashboard) dashboard = FindAnyObjectByType<HomeLobbyDashboard>(FindObjectsInactive.Include);
            if (!dashboard || !dashboard.battlePanel || !dashboard.battlePanel.campaignFlow) return;

            Ui.HideSpotlight();
            Ui.HideTracker();
            phase = FlowPhase.Idle;

            var unit = dashboard.ActiveUnit;
            if (unit != null && PlayerSelectionData.Supports(unit.id))
                PlayerSelectionData.Equip(unit.id);
            else
                PlayerSelectionData.Equip("Unicorn");

            SortieSession.Mode = 0;
            SortieSession.Advanced = false;
            SortieSession.IsTutorialTrial = true;
            SortieSession.LocationIndex = 0;
            SortieSession.LocationName = "CITY STREET · TẬP HUẤN";
            dashboard.battlePanel.campaignFlow.DeployQuickSortie(0);
        }

        // ─── Quest 2: Guided Shop Purchase ───

        void OnShopOpened(ShopController shop)
        {
            if (!IsTutorialActive || shop == null || ShopDone) return;
            StartCoroutine(BeginShopGuideRoutine(shop));
        }

        void OnShopClosed()
        {
            if (!IsTutorialActive) return;
            if (phase == FlowPhase.ShopForceCard || phase == FlowPhase.ShopForceBuy)
            {
                phase = FlowPhase.Idle;
                Ui.HideSpotlight();
            }
            RefreshTracker(true);
        }

        IEnumerator BeginShopGuideRoutine(ShopController shop)
        {
            yield return null;
            if (!IsTutorialActive || shop == null || !shop.IsOpen || ShopDone) yield break;

            // Ensure Credits tab / cheapest items are visible first
            shop.ClearFilters();
            shop.SetTradeTab(1); // CREDITS tab
            yield return null;

            ShopItemCard targetCard = FindBestTutorialShopCard(shop, out int price);
            if (targetCard == null)
            {
                RefreshTracker(true);
                yield break;
            }

            // Anti-soft-lock: ensure player has enough Credits to buy at least this item
            if (PlayerProgress.Credits < price)
            {
                int grant = Mathf.Max(500, price - PlayerProgress.Credits + 200);
                PlayerProgress.GrantTutorialBonus(grant, 0, null, 0, "Trợ cấp Credits tân thủ mua thử tại Shop");
                shop.RefreshResults();
                yield return null;
            }

            RefreshTracker(false);
            phase = FlowPhase.ShopForceCard;
            Ui.ShowForcedSpotlight(
                (RectTransform)targetCard.transform,
                "NHIỆM VỤ 2 / 3  ·  MUA THỬ TRANG BỊ (1/2)",
                "CHỌN MÓN TRANG BỊ ĐẦU TIÊN TRONG SHOP",
                "Đây là các Mô-đun và Vật phẩm có thể mua ngay bằng Credits. Mỗi thẻ hiển thị tên, giá tiền, độ hiếm và số lượng bạn đang sở hữu.",
                "Hãy nhấn vào thẻ trang bị đang phát sáng để mở bảng thông tin & mua hàng!",
                padding: 8f,
                targetLostCallback: OnSpotlightTargetLost);
        }

        void OnShopItemShown(ShopController shop, int index, ShopItemDefinition item)
        {
            if (!IsTutorialActive || shop == null || ShopDone) return;
            if (phase != FlowPhase.ShopForceCard && phase != FlowPhase.ShopForceBuy) return;
            StartCoroutine(SpotlightShopBuyButtonRoutine(shop, item));
        }

        IEnumerator SpotlightShopBuyButtonRoutine(ShopController shop, ShopItemDefinition item)
        {
            yield return null;
            if (!IsTutorialActive || shop == null || !shop.IsOpen || !shop.DetailOpen || ShopDone) yield break;

            var buyBtn = shop.BuyActionButton;
            if (buyBtn == null)
            {
                OnSpotlightTargetLost();
                yield break;
            }

            // If player opened an item that costs more than current Credits (e.g. a Gundam), ensure affordable if Credits item
            if (!buyBtn.interactable && !shop.IsSkin(item) && !shop.Owns(item))
            {
                int price = shop.Price(item);
                if (price > 0 && price <= 3000)
                {
                    PlayerProgress.GrantTutorialBonus(price - PlayerProgress.Credits + 100, 0, null, 0, "Trợ cấp Credits tân thủ");
                    yield return null;
                }
            }

            if (!buyBtn.interactable)
            {
                // Owned or insufficient Crystals -> tell player cleanly & let them pick an affordable item
                Ui.ShowInfoNote(
                    "LƯU Ý TẠI SHOP",
                    "MÓN NÀY ĐÃ SỞ HỮU HOẶC CHƯA ĐỦ TÀI NGUYÊN",
                    "Bạn có thể đóng bảng chi tiết này và chọn một vật phẩm / mô-đun bằng Credits để hoàn thành nhiệm vụ mua thử.",
                    "",
                    "Nhấn ĐÃ HIỂU để quay lại chọn món phù hợp.",
                    "ĐÃ HIỂU",
                    () =>
                    {
                        shop.CloseDetail();
                        StartCoroutine(BeginShopGuideRoutine(shop));
                    });
                yield break;
            }

            phase = FlowPhase.ShopForceBuy;
            Ui.ShowForcedSpotlight(
                (RectTransform)buyBtn.transform,
                "NHIỆM VỤ 2 / 3  ·  MUA THỬ TRANG BỊ (2/2)",
                $"XÁC NHẬN MUA: {item.title.ToUpperInvariant()}",
                "Bạn có thể chỉnh số lượng bằng nút [-] / [+] ở bên trái, kiểm tra công dụng ở giữa rồi nhấn nút PURCHASE để hoàn tất giao dịch.",
                "Hãy nhấn nút PURCHASE đang phát sáng để mua thử trang bị này!",
                padding: 8f,
                targetLostCallback: OnSpotlightTargetLost);
        }

        void OnShopItemPurchased(ShopController shop, ShopItemDefinition item)
        {
            if (!IsTutorialActive || ShopDone) return;

            PlayerProgress.MarkTutorialFlag("done_shop");
            AuthSession.SyncTutorialStatusToServer(CloudSyncClient.Instance, PlayerProgress.TutorialStatus);
            phase = FlowPhase.Idle;

            if (BattleDone && ShopDone && EquipDone)
            {
                CompleteAllQuests();
                return;
            }

            if (!EquipDone)
            {
                Ui.ShowInfoNote(
                    "HOÀN THÀNH NHIỆM VỤ 2 / 3  ·  MUA HÀNG THÀNH CÔNG!",
                    $"ĐÃ MUA {item.title.ToUpperInvariant()}!",
                    "Vật phẩm đã được lưu vào Kho đồ (INVENTORY) và tự động đồng bộ tài khoản của bạn.\n\nBước cuối cùng: Vào WEAPONRY để trực tiếp gán Mô-đun trang bị lên cơ thể 3D của Gundam!",
                    "Khi gán trang bị, các chỉ số HP, ATK, DEF, SPD sẽ tăng thực tế trong chiến đấu.",
                    "Nhấn nút bên dưới để mở thẳng Xưởng lắp ráp WEAPONRY!",
                    "ĐI GÁN TRANG BỊ (WEAPONRY) >",
                    () =>
                    {
                        Ui.HideSpotlight();
                        if (dashboard) dashboard.OpenWeaponry();
                    },
                    "Ở LẠI SHOP",
                    () =>
                    {
                        Ui.HideSpotlight();
                        RefreshTracker(true);
                    });
            }
            else
            {
                Ui.ShowInfoNote(
                    "HOÀN THÀNH NHIỆM VỤ 2 / 3!",
                    "ĐÃ HOÀN TẤT MUA THỬ TRANG BỊ!",
                    "Bạn chỉ còn nhiệm vụ Đấu thử 1 Map tập huấn để nhận thưởng tốt nghiệp +3,000 Credits & +50 Crystals!",
                    "",
                    "Nhấn nút bên dưới để vào Map chơi thử ngay.",
                    "ĐẤU THỬ 1 MAP NGAY >",
                    LaunchTrialBattle,
                    "ĐỂ SAU",
                    () =>
                    {
                        Ui.HideSpotlight();
                        RefreshTracker(true);
                    });
            }
        }

        ShopItemCard FindBestTutorialShopCard(ShopController shop, out int price)
        {
            price = 0;
            if (shop == null || shop.cards == null || shop.catalog == null || shop.catalog.items == null) return null;

            ShopItemCard fallback = null;
            int fallbackPrice = int.MaxValue;
            for (int i = 0; i < shop.cards.Length; i++)
            {
                var card = shop.cards[i];
                if (!card || !card.gameObject.activeInHierarchy) continue;
                int idx = card.dataIndex;
                if (idx < 0 || idx >= shop.catalog.items.Length) continue;
                var def = shop.catalog.items[idx];
                if (shop.IsSkin(def) || shop.Owns(def) || def.code.StartsWith("gundam:", StringComparison.Ordinal)) continue;
                int p = shop.Price(def);
                // Prefer equipment module so player can mount it right after!
                var gi = GameItems.Find(def.code);
                if (gi != null && GameItems.IsEquipment(gi))
                {
                    price = p;
                    return card;
                }
                if (p < fallbackPrice)
                {
                    fallbackPrice = p;
                    fallback = card;
                }
            }
            if (fallback != null) price = fallbackPrice;
            return fallback;
        }

        // ─── Quest 3: Guided 3D Gundam Equipment Mounting (WEAPONRY) ───

        void OnWeaponryOpened(WeaponryLoadout loadout)
        {
            if (!IsTutorialActive || loadout == null || EquipDone) return;
            StartCoroutine(BeginWeaponryGuideRoutine(loadout));
        }

        void OnWeaponryClosed()
        {
            if (!IsTutorialActive) return;
            if (phase == FlowPhase.WeaponryForcePart || phase == FlowPhase.WeaponryForceOption || phase == FlowPhase.WeaponryForceEquip)
            {
                phase = FlowPhase.Idle;
                Ui.HideSpotlight();
            }
            RefreshTracker(true);
        }

        IEnumerator BeginWeaponryGuideRoutine(WeaponryLoadout loadout)
        {
            yield return null;
            if (!IsTutorialActive || loadout == null || !loadout.gameObject.activeInHierarchy || EquipDone) yield break;

            // Anti-soft-lock: ensure player owns at least 1 spare module compatible with RightArm!
            string unitId = dashboard && dashboard.ActiveUnit != null ? dashboard.ActiveUnit.id : "Unicorn";
            EquipmentSlot targetSlot = EquipmentSlot.RightArm;
            if (!HasMountableModuleForSlot(unitId, targetSlot))
            {
                PlayerProgress.GrantTutorialBonus(0, 0, "assault_module", 1, "Tặng Mô-đun Assault để thực hành gán trang bị");
                loadout.Refresh();
                yield return null;
            }

            int partIdx = (int)targetSlot; // 3 = RightArm
            if (loadout.partButtons == null || partIdx >= loadout.partButtons.Length || loadout.partButtons[partIdx] == null)
            {
                RefreshTracker(true);
                yield break;
            }

            RefreshTracker(false);
            phase = FlowPhase.WeaponryForcePart;
            Ui.ShowForcedSpotlight(
                (RectTransform)loadout.partButtons[partIdx].transform,
                "NHIỆM VỤ 3 / 3  ·  GÁN TRANG BỊ TRÊN GUNDAM (1/3)",
                "CHỌN BỘ PHẬN CƠ THỂ GUNDAM (04 RIGHT ARM)",
                "Mỗi Gundam có 7 vị trí lắp trang bị độc lập: Đầu, Thân, Tay Trái, Tay Phải, Chân Trái, Chân Phải và Ba-lô. Camera 3D sẽ tự zoom cận cảnh vào bộ phận bạn chọn!",
                "Hãy nhấn vào ô 04 RIGHT ARM đang phát sáng bên trái!",
                padding: 6f,
                targetLostCallback: OnSpotlightTargetLost);
        }

        void OnWeaponryPartSelected(WeaponryLoadout loadout, EquipmentSlot slot)
        {
            if (!IsTutorialActive || loadout == null || EquipDone) return;
            if (phase != FlowPhase.WeaponryForcePart && phase != FlowPhase.WeaponryForceOption) return;
            StartCoroutine(SpotlightWeaponryOptionRoutine(loadout, slot));
        }

        IEnumerator SpotlightWeaponryOptionRoutine(WeaponryLoadout loadout, EquipmentSlot slot)
        {
            yield return null;
            if (!IsTutorialActive || loadout == null || !loadout.gameObject.activeInHierarchy || EquipDone) yield break;

            string unitId = dashboard && dashboard.ActiveUnit != null ? dashboard.ActiveUnit.id : "Unicorn";
            int optIdx = FindFirstMountableOptionIndex(loadout, unitId, slot);
            if (optIdx < 0)
            {
                // Player clicked another slot without spare modules -> politely guide back to RightArm
                StartCoroutine(BeginWeaponryGuideRoutine(loadout));
                yield break;
            }

            phase = FlowPhase.WeaponryForceOption;
            Ui.ShowForcedSpotlight(
                (RectTransform)loadout.optionButtons[optIdx].transform,
                "NHIỆM VỤ 3 / 3  ·  GÁN TRANG BỊ TRÊN GUNDAM (2/3)",
                "CHỌN MÔ-ĐUN TƯƠNG THÍCH TRONG KHO",
                "Danh sách bên phải hiển thị các Mô-đun lắp được vào bộ phận này. Khi bạn nhấn chọn, bảng COMBAT STATS (NOW > PREVIEW) phía dưới sẽ hiện ngay chỉ số tăng thêm màu xanh lá!",
                "Hãy nhấn vào Mô-đun đang phát sáng để xem trước chỉ số!",
                padding: 6f,
                targetLostCallback: OnSpotlightTargetLost);
        }

        void OnWeaponryOptionSelected(WeaponryLoadout loadout, string candidateId)
        {
            if (!IsTutorialActive || loadout == null || EquipDone) return;
            if (phase != FlowPhase.WeaponryForceOption && phase != FlowPhase.WeaponryForceEquip) return;
            StartCoroutine(SpotlightWeaponryEquipButtonRoutine(loadout));
        }

        IEnumerator SpotlightWeaponryEquipButtonRoutine(WeaponryLoadout loadout)
        {
            yield return null;
            if (!IsTutorialActive || loadout == null || !loadout.gameObject.activeInHierarchy || EquipDone) yield break;

            if (loadout.equip == null || !loadout.equip.interactable)
            {
                yield break;
            }

            phase = FlowPhase.WeaponryForceEquip;
            Ui.ShowForcedSpotlight(
                (RectTransform)loadout.equip.transform,
                "NHIỆM VỤ 3 / 3  ·  GÁN TRANG BỊ TRÊN GUNDAM (3/3)",
                "XÁC NHẬN GÁN TRANG BỊ (EQUIP PART)",
                "Nhìn bảng NOW > PREVIEW ngay phía trên: sát thương / giáp của Gundam đã tăng lên! Gán và tháo mô-đun hoàn toàn MIỄN PHÍ — bạn có thể đổi bất cứ lúc nào.",
                "Hãy nhấn nút EQUIP PART đang phát sáng để hoàn tất gắn trang bị!",
                padding: 8f,
                targetLostCallback: OnSpotlightTargetLost);
        }

        void OnWeaponryPartEquipped(WeaponryLoadout loadout, EquipmentSlot slot, string itemId)
        {
            if (!IsTutorialActive || EquipDone) return;

            PlayerProgress.MarkTutorialFlag("done_equip");
            AuthSession.SyncTutorialStatusToServer(CloudSyncClient.Instance, PlayerProgress.TutorialStatus);
            phase = FlowPhase.Idle;

            if (BattleDone && ShopDone && EquipDone)
            {
                CompleteAllQuests();
                return;
            }

            string itemName = GameItems.Find(itemId)?.name ?? itemId;
            string nextHint = !BattleDone
                ? "Bạn chỉ còn nhiệm vụ Đấu thử 1 Map tập huấn để nhận thưởng tốt nghiệp!"
                : "Bạn chỉ còn nhiệm vụ Vào SHOP mua thử 1 trang bị để nhận thưởng tốt nghiệp!";

            Ui.ShowInfoNote(
                "HOÀN THÀNH NHIỆM VỤ 3 / 3  ·  GÁN ĐỒ THÀNH CÔNG!",
                $"ĐÃ GÁN {itemName.ToUpperInvariant()} LÊN {GundamEquipment.Name(slot)}!",
                "Chỉ số chiến đấu của Gundam đã được cập nhật vĩnh viễn cho mọi chế độ đánh!\n\n" + nextHint,
                "",
                "Nhấn nút bên dưới để hoàn thành nốt nhiệm vụ còn lại.",
                !BattleDone ? "ĐẤU THỬ 1 MAP NGAY >" : "MỞ SHOP NGAY >",
                () =>
                {
                    Ui.HideSpotlight();
                    if (!BattleDone) LaunchTrialBattle();
                    else if (dashboard) dashboard.Shop();
                },
                "ĐỂ SAU",
                () =>
                {
                    Ui.HideSpotlight();
                    RefreshTracker(true);
                });
        }

        bool HasMountableModuleForSlot(string unitId, EquipmentSlot slot)
        {
            string installed = PlayerProgress.PartModule(unitId, slot);
            for (int i = 0; i < GameItems.All.Length; i++)
            {
                var item = GameItems.All[i];
                if (!GundamEquipment.Fits(item.id, slot)) continue;
                if (installed == item.id) continue;
                if (PlayerProgress.Count(item.id) > PlayerProgress.MountedCopies(unitId, item.id, slot))
                    return true;
            }
            return false;
        }

        int FindFirstMountableOptionIndex(WeaponryLoadout loadout, string unitId, EquipmentSlot slot)
        {
            string installed = PlayerProgress.PartModule(unitId, slot);
            int optIdx = 0;
            for (int i = 0; i < GameItems.All.Length; i++)
            {
                var item = GameItems.All[i];
                if (!GundamEquipment.Fits(item.id, slot)) continue;
                if (optIdx >= loadout.optionButtons.Length) break;
                bool free = PlayerProgress.Count(item.id) > PlayerProgress.MountedCopies(unitId, item.id, slot);
                if (free && installed != item.id && loadout.optionButtons[optIdx] && loadout.optionButtons[optIdx].gameObject.activeInHierarchy)
                {
                    return optIdx;
                }
                optIdx++;
            }
            return -1;
        }

        // ─── Completion, Quest Jump & Skip ───

        void CompleteAllQuests()
        {
            if (graduationShown) return;
            graduationShown = true;
            phase = FlowPhase.CompletedCelebration;

            if (!PlayerProgress.HasTutorialFlag("graduation_claimed"))
            {
                PlayerProgress.MarkTutorialFlag("graduation_claimed");
                PlayerProgress.GrantTutorialBonus(3000, 50, null, 0, "Hoàn thành Hướng dẫn Tân thủ: +3,000 Credits, +50 Crystals");
            }

            PlayerProgress.SetTutorialStatus(2); // Completed
            AuthSession.SyncTutorialStatusToServer(CloudSyncClient.Instance, 2);
            Ui.HideTracker();

            Ui.ShowInfoNote(
                "TỐT NGHIỆP TÂN THỦ  ·  HOÀN THÀNH 3 / 3 NHIỆM VỤ!",
                "CHÚC MỪNG CHỈ HUY ĐÃ SẴN SÀNG XUẤT KÍCH!",
                "Bạn đã hoàn thành toàn bộ khóa huấn luyện:\n" +
                "[OK] Chơi thử 1 Map tập huấn\n" +
                "[OK] Mua thử trang bị tại SHOP\n" +
                "[OK] Gán trang bị 3D trên Gundam tại WEAPONRY",
                "QUÀ TỐT NGHIỆP ĐÃ CỘNG VÀO TÀI KHOẢN:  +3,000 CREDITS  ·  +50 CRYSTALS!",
                "Từ giờ bạn hoàn toàn tự do chinh phục 6 Bản đồ, Boss Cuối Lãnh Địa Vũ Điệu và PvP Trực Tuyến!",
                "HOÀN TẤT & CHƠI TỰ DO >",
                () =>
                {
                    phase = FlowPhase.Idle;
                    Ui.HideSpotlight();
                    Ui.HideTracker();
                });
        }

        void OnQuestJumpClicked(int questIndex)
        {
            if (!IsTutorialActive) return;
            if (!dashboard) dashboard = FindAnyObjectByType<HomeLobbyDashboard>(FindObjectsInactive.Include);
            if (!dashboard) return;

            Ui.HideSpotlight();
            if (questIndex == 0 && !BattleDone)
            {
                if (dashboard.battlePanel && dashboard.battlePanel.IsOpen)
                    ShowTrialBattleOffer();
                else
                    StartCoroutine(SpotlightBattleNavRoutine());
            }
            else if (questIndex == 1 && !ShopDone)
            {
                if (dashboard.shopPanel && dashboard.shopPanel.IsOpen)
                    OnShopOpened(dashboard.shopPanel);
                else
                    dashboard.Shop();
            }
            else if (questIndex == 2 && !EquipDone)
            {
                if (dashboard.weaponry && dashboard.weaponry.IsOpen)
                {
                    var lo = dashboard.weaponry.GetComponent<WeaponryLoadout>();
                    if (lo) OnWeaponryOpened(lo);
                }
                else
                {
                    dashboard.OpenWeaponry();
                }
            }
        }

        void OnSpotlightTargetLost()
        {
            phase = FlowPhase.Idle;
            RefreshTracker(true);
        }

        public void SkipAll()
        {
            StopAllCoroutines();
            phase = FlowPhase.Idle;
            SortieSession.IsTutorialTrial = false;
            PlayerProgress.SetTutorialStatus(3); // Skipped permanently
            AuthSession.SyncTutorialStatusToServer(CloudSyncClient.Instance, 3);
            Ui.HideSpotlight();
            Ui.HideTracker();
        }

        LobbyNavigationBar FindActiveNavBar()
        {
            var bars = FindObjectsByType<LobbyNavigationBar>(FindObjectsInactive.Exclude);
            for (int i = 0; i < bars.Length; i++)
            {
                if (bars[i] && bars[i].gameObject.activeInHierarchy && bars[i].battle && bars[i].battle.gameObject.activeInHierarchy)
                    return bars[i];
            }
            return FindAnyObjectByType<LobbyNavigationBar>(FindObjectsInactive.Include);
        }
    }
}
