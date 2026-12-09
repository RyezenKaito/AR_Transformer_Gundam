using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GundamLobby
{
    [RequireComponent(typeof(Button))]
    public class BattleModeCard : MonoBehaviour
    {
        public BattleController owner;
        public int index;
        public TMP_Text titleLabel,subtitleLabel,numberLabel;
        public BattleModeIcon icon;
        public GameObject selectionBorder;
        public LobbyHover hover;
        void Awake(){GetComponent<Button>().onClick.AddListener(()=>owner.SelectMode(index));}
        public void Bind(BattleModeDefinition mode,bool selected)
        {
            var vf=AuthSession.FindVietnameseFont(titleLabel?titleLabel.font:null);
            if(vf)
            {
                if(titleLabel&&titleLabel.font!=vf)titleLabel.font=vf;
                if(subtitleLabel&&subtitleLabel.font!=vf)subtitleLabel.font=vf;
            }
            titleLabel.text=VietnameseLocalizer.Translate(mode.title);subtitleLabel.text=VietnameseLocalizer.Translate(mode.subtitle);numberLabel.text=(index+1).ToString("00");icon.kind=mode.icon;
            icon.color=selected?new Color(.125f,.785f,.965f):new Color(.27f,.47f,.56f);icon.SetVerticesDirty();
            if(selectionBorder)selectionBorder.SetActive(false);
            hover.normal=selected?new Color(.03f,.24f,.33f,.98f):new Color(.025f,.075f,.105f,.94f);
            if(hover.surface)hover.surface.color=hover.normal;
            if(hover.surface is LobbyShape shape)
            {
                shape.border=selected?new Color(.18f,.84f,1f,1f):new Color(.13f,.30f,.38f,.85f);
                shape.thickness=selected?1.8f:1f;
                shape.SetVerticesDirty();
            }
        }
    }
}
