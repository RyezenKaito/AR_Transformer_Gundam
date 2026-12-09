using UnityEngine;
namespace GundamGame.Story.Boss
{
    public sealed class SkyBossFunnel:MonoBehaviour
    {
        public int Health{get;private set;}=200;
        public bool Alive=>Health>0;
        SkyBossPresentation owner;
        Vector3 from,goal;
        GundamGame.CombatDemo.DemoFighter target;
        float time;
        public void Initialize(SkyBossPresentation owner,Vector3 start,Vector3 destination,GundamGame.CombatDemo.DemoFighter aim)
        {this.owner=owner;from=start;goal=destination;target=aim;}
        void Update()
        {
            time+=Time.deltaTime;transform.position=Vector3.Lerp(from,goal,Mathf.SmoothStep(0,1,time/.65f))+Vector3.up*Mathf.Sin(time*3)*.04f;
            if(target)transform.rotation=Quaternion.LookRotation(target.AimPoint-transform.position)*Quaternion.Euler(0,0,Mathf.Sin(time*4)*7);
        }
        public void TakeHit(int amount)
        {
            if(!Alive)return;Health=Mathf.Max(0,Health-amount);owner.ImpactFunnel(transform.position);
            if(!Alive){foreach(var r in GetComponentsInChildren<Renderer>())r.enabled=false;var c=GetComponent<Collider>();if(c)c.enabled=false;}
        }
    }
}
