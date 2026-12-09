using UnityEngine;
using UnityEngine.EventSystems;

namespace GundamGame
{
    [DisallowMultipleComponent]
    public sealed class UiAudioFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerClickHandler, ISubmitHandler
    {
        const float HoverDwell=.065f;
        bool inside,pending;
        float playAt;
        public void OnPointerEnter(PointerEventData data)
        {
            if(inside||!CanPlay())return;
            inside=true;pending=true;playAt=Time.unscaledTime+HoverDwell;
        }
        public void OnPointerExit(PointerEventData data){inside=false;pending=false;}
        public void OnPointerDown(PointerEventData data){pending=false;}
        void OnDisable(){inside=false;pending=false;}
        void Update()
        {
            if(!pending||Time.unscaledTime<playAt)return;
            pending=false;if(inside&&CanPlay())AudioManager.Play("ui/hover");
        }
        public void OnPointerClick(PointerEventData data){if(CanPlay())AudioManager.Play("ui/click");}
        public void OnSubmit(BaseEventData data){if(CanPlay())AudioManager.Play("ui/click");}
        bool CanPlay()=>isActiveAndEnabled&&TryGetComponent<UnityEngine.UI.Selectable>(out var control)&&control.IsActive()&&control.IsInteractable();
    }
}
