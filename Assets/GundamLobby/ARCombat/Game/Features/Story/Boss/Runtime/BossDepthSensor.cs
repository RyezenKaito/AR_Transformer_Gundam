using UnityEngine;

namespace GundamGame.Story.Boss
{
    /// <summary>Raycast depth grid fallback when ARFoundation environment depth is unavailable.</summary>
    public sealed class BossDepthSensor : MonoBehaviour
    {
        public Camera view;
        public LayerMask simulationMask;
        public readonly float[] grid=new float[9];
        public string Source {get;private set;}="SIMULATED RAYCAST / NO DEPTH MODEL";
        float next;
        void Update()
        {
            if(Time.unscaledTime<next)return;next=Time.unscaledTime+.15f;
            if(!view)view=Camera.main;if(!view)return;
            Source="SIMULATED RAYCAST / NO DEPTH MODEL";
            for(int y=0;y<3;y++)for(int x=0;x<3;x++)
            {
                var ray=view.ViewportPointToRay(new Vector3((x+.5f)/3,(y+.5f)/3,0));
                grid[y*3+x]=Physics.Raycast(ray,out var hit,20,simulationMask,QueryTriggerInteraction.Ignore)?hit.distance:20;
            }
        }
    }
}
