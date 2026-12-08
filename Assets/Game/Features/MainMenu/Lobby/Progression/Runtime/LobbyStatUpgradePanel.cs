using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GundamLobby
{
    [DefaultExecutionOrder(310)]
    public sealed class LobbyStatUpgradePanel : MonoBehaviour
    {
        static readonly string[] StatKeys = { "hp", "attack", "defense", "speed" };
        static readonly string[] BaseStatNames = { "HP", "TẤN CÔNG", "PHÒNG THỦ", "TỐC ĐỘ" };

        public HomeLobbyDashboard dashboard;
        public TMP_Text pointsLabel;
        public Button applyButton;
        public Button resetButton;
        public TMP_Text[] statNameLabels = new TMP_Text[4];
        public Button[] plusButtons = new Button[4];
        public TMP_Text costLabel;
        public TMP_Text ownedLabel;
        public Button levelUpButton;
        public TMP_Text levelUpLabel;
        public Button materialsButton;
        public TMP_Text feedbackLabel;

        readonly int[] pending = new int[4];
        StrikerDefinition shown;
        int version = -1;
        float feedbackUntil;

        int PendingTotal => pending[0] + pending[1] + pending[2] + pending[3];

        void Awake()
        {
            if (!dashboard) dashboard = FindFirstObjectByType<HomeLobbyDashboard>();
            BindLegacySceneReferences();
            for (int i = 0; i < plusButtons.Length && i < StatKeys.Length; i++)
            {
                if (!plusButtons[i]) continue;
                int index = i;
                plusButtons[i].onClick.AddListener(() => StagePoint(index));
            }
            if (applyButton) applyButton.onClick.AddListener(ApplyPoints);
            if (resetButton) resetButton.onClick.AddListener(ResetPoints);
            if (levelUpButton) levelUpButton.onClick.AddListener(LevelUp);
            if (materialsButton) materialsButton.onClick.AddListener(OpenMaterialsShop);
        }

        void OnEnable()
        {
            AuthSession.Authenticated += AccountChanged;
            Refresh();
        }

        void OnDisable()
        {
            AuthSession.Authenticated -= AccountChanged;
            ClearPending();
        }

        void AccountChanged(){ClearPending();Refresh();}
        T Child<T>(string name) where T:Component
        {
            var child=transform.Find(name);return child?child.GetComponent<T>():null;
        }
        void BindLegacySceneReferences()
        {
            // Older merged scenes contain the upgrade UI but no serialized component bindings.
            if(!pointsLabel)pointsLabel=Child<TMP_Text>("Stat Points");
            if(!applyButton)applyButton=Child<Button>("Apply Points");
            if(!resetButton)resetButton=Child<Button>("Reset Points");
            if(!costLabel)costLabel=Child<TMP_Text>("Upgrade Cost");
            if(!ownedLabel)ownedLabel=Child<TMP_Text>("Owned Materials");
            if(!levelUpButton)levelUpButton=Child<Button>("Level Up Button");
            if(!levelUpLabel&&levelUpButton)levelUpLabel=levelUpButton.GetComponentInChildren<TMP_Text>(true);
            if(!materialsButton)materialsButton=Child<Button>("Get Materials Button");
            if(!feedbackLabel)feedbackLabel=Child<TMP_Text>("Upgrade Feedback");
            string[] labels={"HP","ATK","DEF","SPD"};
            for(int i=0;i<4;i++)
            {
                if(!statNameLabels[i])statNameLabels[i]=Child<TMP_Text>("Stat "+labels[i]);
                if(!plusButtons[i])plusButtons[i]=Child<Button>("Add "+labels[i]);
            }
        }

        void LateUpdate()
        {
            if (dashboard && (shown != dashboard.ActiveUnit || version != PlayerProgress.Version))
            {
                if (shown != dashboard.ActiveUnit) ClearPending();
                Refresh();
            }
            if (feedbackLabel && feedbackUntil > 0 && Time.unscaledTime > feedbackUntil)
            {
                feedbackLabel.text = "";
                feedbackUntil = 0;
            }
        }

        void ClearPending()
        {
            pending[0] = pending[1] = pending[2] = pending[3] = 0;
        }

        public void Refresh()
        {
            if (!dashboard) dashboard = FindFirstObjectByType<HomeLobbyDashboard>();
            if (!dashboard) return;
            version = PlayerProgress.Version;
            shown = dashboard.ActiveUnit;
            if (shown == null) return;

            string id = shown.id;
            int rank = PlayerProgress.Rank(id);
            int level = PlayerProgress.UnitLevel(id);
            int available = PlayerProgress.AvailableStatPoints(id);
            if (PendingTotal > available) ClearPending();
            int remaining = Mathf.Max(0, available - PendingTotal);
            bool owns = PlayerProgress.OwnsGundam(id);
            bool hasPending = PendingTotal > 0;

            if (pointsLabel)
            {
                pointsLabel.text = remaining > 0
                    ? $"ĐIỂM CHỈ SỐ  <color=#20C8F6>+{remaining}</color>"
                    : hasPending
                        ? "ĐIỂM CHỈ SỐ  <color=#F5C84B>0 (NHÁP)</color>"
                        : "ĐIỂM CHỈ SỐ  0";
                pointsLabel.color = remaining > 0 || hasPending ? Color.white : new Color(.51f, .65f, .72f);
            }

            if (applyButton)
            {
                applyButton.gameObject.SetActive(true);
                applyButton.interactable = owns && hasPending;
                StyleButton(applyButton, owns && hasPending,
                    new Color(.03f, .46f, .62f, .98f), ProgressionUi.Cyan,
                    new Color(.025f, .07f, .10f, .92f), new Color(.14f, .28f, .35f, .80f));
            }

            if (resetButton)
            {
                bool canReset = owns && hasPending;
                resetButton.gameObject.SetActive(true);
                resetButton.interactable = canReset;
                StyleButton(resetButton, canReset,
                    new Color(.10f, .17f, .22f, .96f), new Color(.35f, .62f, .74f, .92f),
                    new Color(.025f, .07f, .10f, .92f), new Color(.14f, .28f, .35f, .80f));
            }

            var allStats=EnglishLobbyStats.BaseNumbers(shown);
            int[] rawStats = { allStats[0], allStats[1], allStats[2], allStats[3] };
            for (int i = 0; i < StatKeys.Length; i++)
            {
                int savedPts = PlayerProgress.StatPoints(id, StatKeys[i]);
                int draftPts = pending[i];
                int shownPts = savedPts + draftPts;
                if (i < statNameLabels.Length && statNameLabels[i])
                {
                    if (draftPts > 0)
                        statNameLabels[i].text = $"{BaseStatNames[i]} <color=#F5C84B>+{shownPts}</color>";
                    else if (savedPts > 0)
                        statNameLabels[i].text = $"{BaseStatNames[i]} <color=#20C8F6>+{savedPts}</color>";
                    else
                        statNameLabels[i].text = BaseStatNames[i];
                }

                if (dashboard.statLabels != null && i < dashboard.statLabels.Length && dashboard.statLabels[i])
                {
                    int previewVal = PlayerProgress.PreviewStatWithPendingPoints(id, rawStats[i], StatKeys[i], draftPts);
                    dashboard.statLabels[i].text = previewVal.ToString("N0");
                    dashboard.statLabels[i].color = draftPts > 0 ? new Color(.96f, .82f, .36f) : Color.white;
                }

                if (i < plusButtons.Length && plusButtons[i])
                {
                    bool canAdd = owns && remaining > 0;
                    plusButtons[i].interactable = canAdd;
                    StyleButton(plusButtons[i], canAdd,
                        new Color(.03f, .44f, .60f, .98f), ProgressionUi.Cyan,
                        new Color(.025f, .07f, .10f, .90f), new Color(.14f, .28f, .35f, .80f));
                }
            }

            bool maxLevel = rank >= 20;
            int credits = PlayerProgress.UpgradeCredits(id);
            int cores = PlayerProgress.UpgradeCores(id);
            int chips = PlayerProgress.Count("xp_chip");
            bool affordable = owns && !maxLevel && PlayerProgress.Credits >= credits && PlayerProgress.FCores >= cores && chips >= 1;

            if (costLabel)
            {
                costLabel.text = maxLevel
                    ? "ĐÃ ĐẠT CẤP TỐI ĐA"
                    : $"CHI PHÍ  {credits:N0} CR  ·  {cores} F-CORE  ·  1 CHIP";
            }

            if (ownedLabel)
            {
                ownedLabel.text = $"ĐANG CÓ  {PlayerProgress.Credits:N0} CR  ·  {PlayerProgress.FCores} LÕI  ·  {chips} CHIP";
            }

            if (levelUpButton)
            {
                levelUpButton.interactable = owns && !maxLevel;
                StyleButton(levelUpButton, affordable,
                    new Color(.03f, .42f, .59f, .98f), ProgressionUi.Cyan,
                    new Color(.03f, .11f, .16f, .95f), new Color(.14f, .32f, .40f, .85f));
            }

            if (levelUpLabel)
            {
                levelUpLabel.text = maxLevel
                    ? "CẤP TỐI ĐA"
                    : $"TĂNG CẤP  CẤP {level + 1}  (+{PlayerProgress.PointsPerLevel} ĐIỂM)";
            }
        }

        void StagePoint(int statIndex)
        {
            if (shown == null || statIndex < 0 || statIndex >= StatKeys.Length) return;
            int remaining = PlayerProgress.AvailableStatPoints(shown.id) - PendingTotal;
            if (remaining <= 0)
            {
                ShowFeedback("HẾT ĐIỂM CHỈ SỐ");
                return;
            }
            pending[statIndex]++;
            ShowFeedback($"ĐANG CHỜ +{PendingTotal} ĐIỂM — NHẤN ÁP DỤNG");
            Refresh();
        }

        void ApplyPoints()
        {
            if (shown == null || PendingTotal <= 0) return;
            bool ok = PlayerProgress.AllocateStatPoints(shown.id, pending[0], pending[1], pending[2], pending[3], out string message);
            if (ok) ClearPending();
            ShowFeedback(message);
            if (dashboard) dashboard.Refresh();
            Refresh();
        }

        void ResetPoints()
        {
            if (shown == null || PendingTotal <= 0) return;
            int cleared = PendingTotal;
            ClearPending();
            ShowFeedback($"ĐÃ HỦY {cleared} ĐIỂM NHÁP");
            Refresh();
        }

        void LevelUp()
        {
            if (shown == null) return;
            bool ok = PlayerProgress.UpgradeUnit(shown.id, out string message);
            if (!ok)
            {
                int credits = PlayerProgress.UpgradeCredits(shown.id);
                int cores = PlayerProgress.UpgradeCores(shown.id);
                if (PlayerProgress.FCores < cores)
                    message = $"THIẾU {cores - PlayerProgress.FCores} LÕI F-CORE (CỬA HÀNG / HỘP THƯ)";
                else if (PlayerProgress.Count("xp_chip") < 1)
                    message = "THIẾU 1 CHIP DỮ LIỆU (CỬA HÀNG / HỘP THƯ)";
                else if (PlayerProgress.Credits < credits)
                    message = $"THIẾU {credits - PlayerProgress.Credits:N0} CREDITS";
            }
            ShowFeedback(message);
            Refresh();
        }

        void OpenMaterialsShop()
        {
            if (!dashboard) return;
            dashboard.Shop();
            if (dashboard.shopPanel) dashboard.shopPanel.SetCategory(1);
        }

        void ShowFeedback(string message)
        {
            if (!feedbackLabel) return;
            feedbackLabel.text = message ?? "";
            feedbackUntil = Time.unscaledTime + 3.5f;
        }

        static void StyleButton(Button button, bool highlighted, Color activeFill, Color activeBorder, Color idleFill, Color idleBorder)
        {
            var shape = button.GetComponent<LobbyShape>();
            var hover = button.GetComponent<LobbyHover>();
            Color fill = highlighted ? activeFill : idleFill;
            Color border = highlighted ? activeBorder : idleBorder;
            if (hover) hover.normal = fill;
            if (shape)
            {
                shape.color = fill;
                shape.border = border;
                shape.SetVerticesDirty();
            }
        }
    }
}
