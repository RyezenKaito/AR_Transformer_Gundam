using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GundamLobby
{
    [RequireComponent(typeof(Button))]
    public class StrikerRosterCard : MonoBehaviour
    {
        public StrikerSelectionController owner;
        public int index;
        public TMP_Text titleLabel, roleLabel, activeLabel;
        public Image portrait;
        public GameObject selectedBorder, selectedCheck;
        void Awake() => GetComponent<Button>().onClick.AddListener(() => owner.Select(index));
        public void Bind(StrikerDefinition unit, bool selected, bool equipped)
        {
            var vf = AuthSession.FindVietnameseFont(roleLabel ? roleLabel.font : null);
            if (vf)
            {
                if (titleLabel && titleLabel.font != vf) titleLabel.font = vf;
                if (roleLabel && roleLabel.font != vf) roleLabel.font = vf;
                if (activeLabel && activeLabel.font != vf) activeLabel.font = vf;
            }
            bool owned = PlayerProgress.OwnsGundam(unit.id);
            bool vi = VietnameseLocalizer.IsVietnamese;
            titleLabel.text = unit.displayName;
            roleLabel.text = VietnameseLocalizer.Translate(unit.role);
            activeLabel.text = equipped
                ? (vi ? "ĐANG DÙNG" : "ACTIVE")
                : (owned ? (vi ? "ĐÃ MUA" : "OWNED") : (vi ? "CHƯA MUA" : "LOCKED"));
            activeLabel.color = equipped
                ? new Color(.125f, .785f, .965f, 1f)
                : (owned ? new Color(.35f, .95f, .66f, 1f) : new Color(.95f, .74f, .35f, .92f));
            activeLabel.enableAutoSizing = true;
            activeLabel.fontSizeMin = 11f;
            activeLabel.fontSizeMax = 15f;
            activeLabel.textWrappingMode = TextWrappingModes.NoWrap;
            var fullSprite = GundamFullBodyPortrait.Get(unit) ?? unit.CardPortrait;
            portrait.sprite = fullSprite; portrait.preserveAspect = true;
            portrait.enabled = fullSprite != null;
            selectedBorder.SetActive(selected);
            selectedCheck.SetActive(selected);
            activeLabel.gameObject.SetActive(true);
        }
    }
}
