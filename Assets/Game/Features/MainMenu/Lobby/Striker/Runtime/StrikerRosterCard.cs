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
            titleLabel.text = unit.displayName;
            roleLabel.text = VietnameseLocalizer.Translate(unit.role);
            activeLabel.text = "ĐANG DÙNG";
            portrait.sprite = unit.CardPortrait;portrait.preserveAspect=true;
            portrait.enabled = unit.CardPortrait;
            selectedBorder.SetActive(selected);
            selectedCheck.SetActive(selected);
            activeLabel.gameObject.SetActive(equipped);
        }
    }
}
