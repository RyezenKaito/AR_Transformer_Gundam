using UnityEngine;
namespace GundamCampaign
{
    public sealed class CampaignSceneryMotion : MonoBehaviour
    {
        public float degreesPerSecond,phase;
        public bool meteor;
        void Update()
        {
            if(meteor){float t=Mathf.Repeat(Time.unscaledTime*.12f+phase,1);transform.localPosition=new Vector3(-40+t*90,12-t*8,28-t*37);}
            else transform.Rotate(Vector3.up,degreesPerSecond*Time.unscaledDeltaTime,Space.Self);
        }
    }
}
