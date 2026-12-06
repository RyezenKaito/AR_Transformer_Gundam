using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace GundamGame.Story.Boss
{
    /// <summary>Metric AR depth when available. Explicit raycast fallback; never claims ONNX inference.</summary>
    public sealed class BossDepthSensor : MonoBehaviour
    {
        public Camera view;
        public LayerMask simulationMask;
        public readonly float[] grid=new float[9];
        public string Source {get;private set;}="SIMULATED / NO AR DEPTH";
        AROcclusionManager occlusion;
        float next;
        void Update()
        {
            if(Time.unscaledTime<next)return;next=Time.unscaledTime+.15f;
            if(!view)view=Camera.main;if(!view)return;
            if(!occlusion)occlusion=FindAnyObjectByType<AROcclusionManager>();
            if(occlusion && occlusion.TryAcquireEnvironmentDepthCpuImage(out var image))
            {
                try
                {
                    // Only read metric float depth. Unsupported formats use the documented fallback.
                    if(image.format==XRCpuImage.Format.DepthFloat32)
                    {
                        var plane=image.GetPlane(0);
                        for(int y=0;y<3;y++)for(int x=0;x<3;x++)
                        {
                            float sum=0;int count=0;
                            for(int k=0;k<9;k++)
                            {
                                int px=Mathf.Clamp(Mathf.RoundToInt((x+(k%3+1)/4f)*image.width/3),0,image.width-1);
                                int py=Mathf.Clamp(Mathf.RoundToInt((y+(k/3+1)/4f)*image.height/3),0,image.height-1);
                                int offset=py*plane.rowStride+px*plane.pixelStride;
                                var bytes=new byte[4];for(int b=0;b<4;b++)bytes[b]=plane.data[offset+b];
                                float d=System.BitConverter.ToSingle(bytes,0);
                                if(d>.05f && d<50 && !float.IsNaN(d)){sum+=d;count++;}
                            }
                            grid[y*3+x]=count>0?sum/count:20;
                        }
                        Source="AR ENVIRONMENT DEPTH / METRES";return;
                    }
                }
                finally{image.Dispose();}
            }
            Source="SIMULATED RAYCAST / NO DEPTH MODEL";
            for(int y=0;y<3;y++)for(int x=0;x<3;x++)
            {
                var ray=view.ViewportPointToRay(new Vector3((x+.5f)/3,(y+.5f)/3,0));
                grid[y*3+x]=Physics.Raycast(ray,out var hit,20,simulationMask,QueryTriggerInteraction.Ignore)?hit.distance:20;
            }
        }
    }
}
