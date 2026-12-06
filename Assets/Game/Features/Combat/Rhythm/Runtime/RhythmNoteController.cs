using UnityEngine;

namespace GundamGame.Combat.Rhythm
{
    public sealed class RhythmNoteController : MonoBehaviour
    {
        public RhythmArrowGraphic arrow;
        public RectTransform Rect => (RectTransform)transform;
        public void Render(RhythmNote note,RhythmNoteState state,double resolvedAt,double elapsed,
            float judgeY,float pixelsPerSecond,float spawnY,float arrowSize,Color tint)
        {
            float y=judgeY+(float)(note.TargetTime-elapsed)*pixelsPerSecond;
            bool visible=state!=RhythmNoteState.Hit&&y<=spawnY+arrowSize*.6f&&
                (state!=RhythmNoteState.Missed||elapsed-resolvedAt<.24);
            gameObject.SetActive(visible);if(!visible)return;
            Rect.anchoredPosition=new Vector2(0,y);Rect.sizeDelta=Vector2.one*arrowSize;
            if(state==RhythmNoteState.Missed){tint=new Color(1,.22f,.22f,Mathf.Clamp01(1-(float)(elapsed-resolvedAt)/.24f));}
            arrow.color=tint;
        }
    }
}
