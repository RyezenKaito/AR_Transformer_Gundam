using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GundamLobby
{
    [RequireComponent(typeof(Button))]
    public class BattleMapPin : MonoBehaviour
    {
        public BattleController owner;
        public int index;
        public TMP_Text label;
        public LobbyHover hover;
        public Transform floatingBeacon;
        public Transform orbitalRing;

        bool floatingBaseCaptured;
        Vector3 floatingBasePos;

        void Awake(){GetComponent<Button>().onClick.AddListener(()=>owner.SelectLocation(index));}
        public void SetSelected(bool selected)
        {
            bool isOrbital = owner && owner.catalog && owner.catalog.locationPoints != null && index >= 0 && index < owner.catalog.locationPoints.Length && owner.catalog.locationPoints[index].y > 2.2f;
            if (isOrbital)
                hover.normal = selected ? new Color(.06f,.42f,.62f,.97f) : new Color(.03f,.16f,.28f,.92f);
            else
                hover.normal = selected ? new Color(.02f,.35f,.46f,.94f) : new Color(.02f,.11f,.16f,.9f);
            hover.surface.color=hover.normal;
            label.color=selected?Color.white:(isOrbital?new Color(.68f,.92f,1f):new Color(.56f,.79f,.88f));
        }
        void LateUpdate()
        {
            if(!owner||!owner.IsOpen||!owner.catalog||owner.catalog.locationPoints==null||index<0||index>=owner.catalog.locationPoints.Length)return;
            Vector3 localPt = owner.catalog.locationPoints[index];
            bool isOrbital = localPt.y > 2.2f;
            float bob = isOrbital ? Mathf.Sin(Time.unscaledTime * 2.1f) * 0.16f : 0f;

            if (floatingBeacon)
            {
                if (!floatingBaseCaptured) { floatingBasePos = floatingBeacon.localPosition; floatingBaseCaptured = true; }
                floatingBeacon.localPosition = floatingBasePos + Vector3.up * bob;
            }
            if (orbitalRing)
                orbitalRing.Rotate(0f, 28f * Time.unscaledDeltaTime, 0f, Space.Self);

            Vector3 world=owner.mapPivot.TransformPoint(localPt + Vector3.up * ((isOrbital ? 0.92f : 0.75f) + bob));
            var screen=owner.previewCamera.WorldToScreenPoint(world);
            var rt=(RectTransform)transform;
            if(screen.z>0&&RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform.parent,screen,null,out var local))rt.localPosition=new Vector3(local.x,local.y,0);
        }
    }
}
