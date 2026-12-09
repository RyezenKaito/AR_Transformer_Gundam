using GundamGame.CombatDemo;
using GundamGame.Unicorn;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GundamLobby
{
    /// <summary>
    /// Live 4-step combat coach during the New-Player Trial Battle (StreetCity_Battle.unity):
    /// Step 1: Basic Attack [1] + Target -> build BURST
    /// Step 2: Enemy Incoming Attack -> gentle 0.55x slow-mo cue for Parry [Q] / Dodge [E]
    /// Step 3: Armor Break Skill [2] / [3] -> break enemy armor
    /// Step 4: Fill 5/5 BURST & release enemy HP floor -> Full Burst [4] Finisher!
    /// Guarantees Time.timeScale = 1f in OnDestroy().
    /// </summary>
    public sealed class BattleTutorialCoach : MonoBehaviour
    {
        static readonly Color Cyan = new Color(0.16f, 0.90f, 1.0f, 1f);
        static readonly Color Gold = new Color(1.0f, 0.84f, 0.29f, 1f);
        static readonly Color Green = new Color(0.28f, 0.94f, 0.65f, 1f);
        static readonly Color AlertRed = new Color(1.0f, 0.44f, 0.28f, 1f);

        CharacterBattlePackage package;
        DemoFighter enemy;
        TMP_FontAsset font;

        GameObject canvasGo;
        LobbyShape bannerFrame;
        TMP_Text stepTag, titleText, bodyText;
        GameObject reactionAlertGo;
        LobbyShape reactionAlertFrame;
        TMP_Text reactionAlertText;

        int step = 1; // 1..4, 5 = finished
        bool slowMoActive;
        bool reactionObserved;
        bool wasIncoming;
        bool wasPlayerTurn;
        bool rewardGranted;
        bool skipped;
        float stepEnteredAt;
        float reactionBannerUntil;
        string lastReactionMsg = "";

        public void Bind(CharacterBattlePackage pkg, DemoFighter targetEnemy, TMP_FontAsset fallbackFont = null)
        {
            package = pkg;
            enemy = targetEnemy;
            font = AuthSession.FindVietnameseFont(fallbackFont);

            if (package && package.player) package.player.MinimumHealthForTest = 1;
            if (enemy)
            {
                enemy.MinimumHealthForTest = 1;
                enemy.ImpactReceived += OnEnemyImpact;
            }

            SubscribeReaction(true);
            BuildUi();
            EnterStep(1);
        }

        void SubscribeReaction(bool add)
        {
            if (!package) return;
            if (add)
            {
                if (package.extreme) package.extreme.ReactionResolved += OnReactionResolved;
                else if (package.unicorn) package.unicorn.ReactionResolved += OnReactionResolved;
                else if (package.rouge) package.rouge.ReactionResolved += OnReactionResolved;
            }
            else
            {
                if (package.extreme) package.extreme.ReactionResolved -= OnReactionResolved;
                else if (package.unicorn) package.unicorn.ReactionResolved -= OnReactionResolved;
                else if (package.rouge) package.rouge.ReactionResolved -= OnReactionResolved;
            }
        }

        void BuildUi()
        {
            canvasGo = new GameObject("Battle Tutorial Coach Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 165;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            // Top-center Coach Banner (non-blocking raycasts except its Skip button)
            bannerFrame = ProgressionUi.Shape("Coach Banner", canvasGo.transform, 420f, 18f, 1080f, 118f,
                new Color(0.014f, 0.045f, 0.078f, 0.94f), Cyan);
            bannerFrame.cut = 14f;
            bannerFrame.thickness = 2.2f;
            bannerFrame.raycastTarget = false;

            var accent = ProgressionUi.Shape("Accent", bannerFrame.transform, 0, 0, 7, 118, Gold, Color.clear);
            accent.geometry = LobbyShape.Geometry.Box;
            accent.raycastTarget = false;

            stepTag = MakeText("StepTag", bannerFrame.transform, 22, 8, 820, 24, 15f, Gold, FontStyles.Bold);
            titleText = MakeText("Title", bannerFrame.transform, 22, 32, 850, 30, 21f, Color.white, FontStyles.Bold);
            bodyText = MakeText("Body", bannerFrame.transform, 22, 64, 860, 48, 16.5f, new Color(0.80f, 0.92f, 0.98f, 1f), FontStyles.Normal, wrap: true);

            var skipBtn = ProgressionUi.Button("SkipTrialCoach", "BỎ QUA CHỈ DẪN", bannerFrame.transform, font, 892, 34, 170, 44, OnSkipCoach, primary: false);
            var skipTxt = skipBtn.GetComponentInChildren<TMP_Text>();
            if (skipTxt) { skipTxt.enableAutoSizing = false; skipTxt.fontSize = 14f; skipTxt.color = new Color(1f, 0.82f, 0.72f, 1f); }

            // Center-upper Flashing Slow-Mo Reaction Alert (for Parry [Q] / Dodge [E])
            reactionAlertFrame = ProgressionUi.Shape("Reaction Alert", canvasGo.transform, 520f, 152f, 880f, 82f,
                new Color(0.14f, 0.04f, 0.03f, 0.95f), Gold);
            reactionAlertFrame.cut = 12f;
            reactionAlertFrame.thickness = 3.0f;
            reactionAlertFrame.raycastTarget = false;
            reactionAlertGo = reactionAlertFrame.gameObject;

            reactionAlertText = MakeText("ReactionAlertText", reactionAlertFrame.transform, 20, 12, 840, 58, 22f, Gold, FontStyles.Bold, wrap: true);
            reactionAlertText.alignment = TextAlignmentOptions.Center;
            reactionAlertGo.SetActive(false);
        }

        void EnterStep(int nextStep)
        {
            step = nextStep;
            stepEnteredAt = Time.unscaledTime;
            RestoreNormalTime();

            if (step == 1)
            {
                stepTag.text = "HƯỚNG DẪN CHIẾN ĐẤU  ·  BƯỚC 1 / 4";
                titleText.text = "TẤN CÔNG CƠ BẢN [1] & TÍCH THANH BURST";
                bodyText.text = "Bấm phím [1] rồi nhấn [SPACE] (hoặc click đúp vào Chiêu 1 góc dưới phải) để tung đòn đánh cơ bản và tích điểm BURST (0–5)!";
            }
            else if (step == 2)
            {
                stepTag.text = "HƯỚNG DẪN CHIẾN ĐẤU  ·  BƯỚC 2 / 4";
                titleText.text = "CHỜ ĐỊCH PHẢN CÔNG → PHẢN XẠ PARRY [Q] / DODGE [E]";
                bodyText.text = "Khi địch lao tới tấn công, thời gian sẽ CHẬM LẠI (0.55×) — hãy nhấn [Q] (Parry đỡ đòn) hoặc [E] (Dodge né tránh) đúng lúc!";
            }
            else if (step == 3)
            {
                if (package && GetBurst() < 2) package.FillBurst();
                stepTag.text = "HƯỚNG DẪN CHIẾN ĐẤU  ·  BƯỚC 3 / 4";
                titleText.text = "DÙNG KỸ NĂNG PHÁ GIÁP [2] HOẶC [3]";
                bodyText.text = "Khi còn giáp (ARMOR), sát thương địch nhận bị giảm 50%. Bấm [2] hoặc [3] + [SPACE] để bào giáp nhanh (Armor Break)!";
            }
            else if (step == 4)
            {
                if (package) package.FillBurst();
                if (enemy) enemy.MinimumHealthForTest = 0; // Allow finisher KO!
                stepTag.text = "HƯỚNG DẪN CHIẾN ĐẤU  ·  BƯỚC 4 / 4  ·  KẾT LIỄU!";
                titleText.text = "TUYỆT CHIÊU FULL BURST [4] ĐÃ ĐẦY 5/5!";
                bodyText.text = "Thanh BURST đã nạp đầy 5/5! Bấm phím [4] + [SPACE] (hoặc click đúp Chiêu 4 đang phát sáng) để tung tuyệt chiêu kết liễu mục tiêu!";
            }
            else if (step >= 5)
            {
                stepTag.text = "HOÀN THÀNH ĐẤU THỬ  ·  NHIỆM VỤ 1 / 3 [OK]";
                titleText.text = "XUẤT SẮC! +2,000 CREDITS & +1 MÔ-ĐUN ASSAULT";
                bodyText.text = "Nhấn nút LOBBY trên màn hình chiến thắng để quay về Căn cứ, tiếp tục vào SHOP mua thử trang bị và WEAPONRY gán đồ 3D!";
            }
        }

        void OnEnemyImpact(DemoFighter victim, int damage, bool armorBroken)
        {
            if (skipped || victim != enemy) return;
            if (step == 1 && Time.unscaledTime - stepEnteredAt > 0.2f)
            {
                EnterStep(2);
            }
            else if (step == 3 && Time.unscaledTime - stepEnteredAt > 0.25f)
            {
                EnterStep(4);
            }
        }

        void OnReactionResolved(BattleReactionResult outcome)
        {
            if (skipped) return;
            RestoreNormalTime();
            reactionObserved = true;
            lastReactionMsg = outcome switch
            {
                BattleReactionResult.Dodge => "NÉ ĐÒN HOÀN HẢO (DODGE)! — Bạn đã tránh hoàn toàn đòn đánh!",
                BattleReactionResult.FullBlock => "ĐỠ ĐÒN HOÀN HẢO (PARRY BLOCK)! — Chặn 100% sát thương!",
                BattleReactionResult.HalfBlock => "PHẢN XẠ TỐT (PARRY)! — Đã giảm 50% sát thương địch!",
                _ => "Đòn đánh vừa trượt nhịp Parry/Dodge — không sao, bạn đã nắm cách bấm [Q]/[E]!"
            };
            reactionBannerUntil = Time.unscaledTime + 2.6f;
        }

        void Update()
        {
            if (!package) return;

            // Victory check -> always grant trial reward once
            if (package.Victory && !rewardGranted)
            {
                rewardGranted = true;
                RestoreNormalTime();
                if (!PlayerProgress.HasTutorialFlag("done_battle"))
                {
                    PlayerProgress.MarkTutorialFlag("done_battle");
                    PlayerProgress.GrantTutorialBonus(2000, 0, "assault_module", 1, "Thưởng Đấu Thử Tân Thủ: +2,000 Credits + 1 Assault Module");
                    AuthSession.SyncTutorialStatusToServer(CloudSyncClient.Instance, PlayerProgress.TutorialStatus);
                }
                if (reactionAlertGo) reactionAlertGo.SetActive(false);
                EnterStep(5);
                if (canvasGo) canvasGo.SetActive(false);
                return;
            }

            if (skipped || step >= 5)
            {
                if (canvasGo && canvasGo.activeSelf) canvasGo.SetActive(false);
                return;
            }

            bool hideForCinematic = package.Cinematic || package.Victory || package.Defeat;
            if (canvasGo && canvasGo.activeSelf == hideForCinematic)
                canvasGo.SetActive(!hideForCinematic);
            if (hideForCinematic) return;

            bool incoming = IsIncomingAttack();
            bool playerTurn = IsPlayerTurn();

            // Step 2: Slow-mo reaction coaching when enemy attacks
            if (step == 2)
            {
                if (incoming && !slowMoActive && !reactionObserved)
                {
                    slowMoActive = true;
                    Time.timeScale = 0.55f;
                    if (reactionAlertGo)
                    {
                        reactionAlertGo.SetActive(true);
                        reactionAlertText.text = "[!] ĐỊCH ĐANG TẤN CÔNG!  BẤM NGAY [Q] (PARRY) HOẶC [E] (DODGE)!";
                        reactionAlertText.color = Gold;
                    }
                }
                else if (!incoming && slowMoActive)
                {
                    RestoreNormalTime();
                }

                // Once enemy attack finishes and control returns to player -> advance cleanly to Step 3
                if ((wasIncoming && !incoming) || (reactionObserved && playerTurn))
                {
                    RestoreNormalTime();
                    EnterStep(3);
                }
                else if (playerTurn && !wasPlayerTurn && Time.unscaledTime - stepEnteredAt > 1.8f)
                {
                    // Fallback in case enemy was stunned or skipped turn
                    EnterStep(3);
                }
            }
            else if (step == 3)
            {
                // If player cast a self-buff skill [2] (Unicorn/Extreme) which doesn't hit enemy, advance when turn passes
                if (wasPlayerTurn && !playerTurn && Time.unscaledTime - stepEnteredAt > 0.35f)
                {
                    EnterStep(4);
                }
            }
            else if (step == 4)
            {
                // Keep Burst full on player's turn so [4] is always castable
                if (playerTurn && GetBurst() < CharacterCombatProfile.MaximumBurst)
                {
                    package.FillBurst();
                }
            }

            wasIncoming = incoming;
            wasPlayerTurn = playerTurn;

            AnimateBannerPulse();
        }

        void AnimateBannerPulse()
        {
            float t = Time.unscaledTime;
            float s = 0.5f + 0.5f * Mathf.Sin(t * 4.5f);

            if (bannerFrame)
            {
                Color edge = step == 4 ? Color.Lerp(Gold, AlertRed, s) : (step >= 5 ? Green : Color.Lerp(Cyan, Gold, s));
                bannerFrame.border = edge;
                bannerFrame.thickness = Mathf.Lerp(2.0f, 3.6f, s);
                bannerFrame.SetVerticesDirty();
            }

            if (reactionAlertGo && reactionAlertGo.activeSelf)
            {
                if (!slowMoActive && reactionBannerUntil > 0f && t > reactionBannerUntil)
                {
                    reactionAlertGo.SetActive(false);
                }
                else if (!slowMoActive && !string.IsNullOrEmpty(lastReactionMsg))
                {
                    reactionAlertText.text = lastReactionMsg;
                    reactionAlertText.color = Green;
                    reactionAlertFrame.border = Green;
                    reactionAlertFrame.SetVerticesDirty();
                }
                else if (slowMoActive)
                {
                    float flash = 0.5f + 0.5f * Mathf.Sin(t * 14f);
                    reactionAlertFrame.border = Color.Lerp(Gold, AlertRed, flash);
                    reactionAlertFrame.thickness = Mathf.Lerp(2.5f, 4.5f, flash);
                    reactionAlertFrame.SetVerticesDirty();
                }
            }
        }

        void OnSkipCoach()
        {
            skipped = true;
            RestoreNormalTime();
            if (enemy) enemy.MinimumHealthForTest = 0;
            if (package && package.player) package.player.MinimumHealthForTest = 0;
            if (canvasGo) canvasGo.SetActive(false);
        }

        void RestoreNormalTime()
        {
            slowMoActive = false;
            if (!Mathf.Approximately(Time.timeScale, 1f)) Time.timeScale = 1f;
        }

        bool IsIncomingAttack()
        {
            if (!package || package.Cinematic || package.Victory || package.Defeat) return false;
            if (package.extreme) return package.extreme.Incoming && package.extreme.CanDefend;
            if (package.unicorn) return package.unicorn.IsIncomingAttack && package.unicorn.CanDefend;
            if (package.rouge) return package.rouge.Phase == RougeBattleDemo.BattlePhase.EnemyWindup && package.rouge.IncomingCanDefend && !package.rouge.DefenseConsumed;
            return false;
        }

        bool IsPlayerTurn()
        {
            if (!package || package.Cinematic || package.Victory || package.Defeat) return false;
            if (package.extreme) return package.extreme.Ready;
            if (package.unicorn) return package.unicorn.HasStarted && package.unicorn.CanChooseAction;
            if (package.rouge) return package.rouge.Phase == RougeBattleDemo.BattlePhase.PlayerTurn;
            return false;
        }

        int GetBurst()
        {
            if (!package) return 0;
            if (package.extreme) return package.extreme.Burst;
            if (package.unicorn) return package.unicorn.Burst;
            if (package.rouge) return package.rouge.Burst;
            return 0;
        }

        TMP_Text MakeText(string name, Transform parent, float x, float y, float w, float h, float size, Color color, FontStyles style, bool wrap = false)
        {
            var t = ProgressionUi.Text(name, "", parent, font, x, y, w, h, size, color);
            t.enableAutoSizing = false;
            t.fontSize = size;
            t.fontStyle = style;
            t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            return t;
        }

        void OnDestroy()
        {
            RestoreNormalTime();
            SubscribeReaction(false);
            if (enemy)
            {
                enemy.ImpactReceived -= OnEnemyImpact;
                enemy.MinimumHealthForTest = 0;
            }
            if (package && package.player)
            {
                package.player.MinimumHealthForTest = 0;
            }
        }
    }
}
