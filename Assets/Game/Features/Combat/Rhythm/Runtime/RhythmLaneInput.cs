using UnityEngine;
using UnityEngine.EventSystems;

namespace GundamGame.Combat.Rhythm
{
    public sealed class RhythmLaneInput : MonoBehaviour,IPointerDownHandler
    {
        public int lane;
        public ExecutionRhythmSession session;
        public void OnPointerDown(PointerEventData data)
        {if(session)session.QueueLane(lane);}
    }
}
