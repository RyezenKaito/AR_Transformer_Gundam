using System;
using System.Collections;
using GundamGame.CombatDemo;
using UnityEngine;

namespace GundamGame.Combat.Rhythm
{
    /// <summary>Shared camera/pose lifecycle for Story and Challenge execution clashes.</summary>
    public sealed class ExecutionFinisherSequence : MonoBehaviour
    {
        public ExecutionRhythmSession Rhythm {get;private set;}
        public bool Active {get;private set;}
        public bool Running=>Active&&!ending;
        public ExecutionRhythmRound Round=>Rhythm?Rhythm.Round:null;
        public Vector3 ContactPoint=>mid+Vector3.up*1.48f;
        public event Action<bool> Finished;
        CharacterBattlePackage package;
        DemoFighter enemy;
        Transform model,rightArm,leftArm,enemyGrip,playerGrip;
        Func<Quaternion> enemyFacing;
        Action clearEffects,clashSpark,phaseBurst;
        Action<bool> resolve;
        Vector3 playerLocal,enemyLocal,cameraPosition,mid,direction;
        Quaternion playerRotation,enemyRotation,cameraRotation;
        Transform[] arms;
        Quaternion[] armRest;
        LineRenderer playerBlade,enemyBlade;
        readonly LineRenderer[] arcs=new LineRenderer[4];
        Material bladeMaterial;
        float previousScale,cameraFov,started,shakeUntil,lastSpark,finishStarted;
        bool wasPaused,ending,finishWin;

        public void Initialize(Transform canvas,CharacterBattlePackage battle,DemoFighter boss,Transform bossModel,
            Transform bossRightArm,Transform bossLeftArm,Transform grip,Func<Quaternion> facing,
            Action clear,Action spark,Action burst,Action<bool> finish)
        {
            package=battle;enemy=boss;model=bossModel;rightArm=bossRightArm;leftArm=bossLeftArm;enemyGrip=grip;
            enemyFacing=facing;clearEffects=clear;clashSpark=spark;phaseBurst=burst;resolve=finish;
            Rhythm=gameObject.AddComponent<ExecutionRhythmSession>();Rhythm.Initialize(canvas);
            Rhythm.Completed+=OnCompleted;Rhythm.Judged+=OnJudged;
        }
        public void Begin(RhythmDifficulty difficulty,int seed,string name)
        {
            if(Active||!package||!model)return;
            Active=true;ending=false;previousScale=Time.timeScale;wasPaused=package.IsPaused;
            clearEffects?.Invoke();if(package.unicorn)package.unicorn.effects.Clear();
            playerLocal=package.player.visual.localPosition;playerRotation=package.player.visual.localRotation;
            enemyLocal=model.localPosition;enemyRotation=model.localRotation;
            cameraPosition=package.battleCamera.transform.position;cameraRotation=package.battleCamera.transform.rotation;
            cameraFov=package.battleCamera.fieldOfView;
            package.SetPaused(true);Time.timeScale=.15f;
            if(package.unicorn)package.unicorn.PoseForFinisherClash();
            if(package.rouge&&package.rouge.presentation)package.rouge.presentation.SetFinisherClash(true);
            mid=Vector3.Lerp(package.player.transform.position,enemy.transform.position,.5f);
            direction=Vector3.ProjectOnPlane(enemy.transform.position-package.player.transform.position,Vector3.up).normalized;
            if(direction.sqrMagnitude<.01f)direction=Vector3.forward;
            playerGrip=package.unicorn?package.unicorn.handRight:package.rouge&&package.rouge.presentation?
                package.rouge.presentation.swordBase:package.extreme?package.extreme.RightHand:package.player.rightArm;
            if(!enemyGrip)enemyGrip=rightArm;
            arms=new[]{package.player.rightArm,package.player.leftArm,rightArm,leftArm};
            armRest=Array.ConvertAll(arms,a=>a?a.localRotation:Quaternion.identity);
            BuildEnergy();started=Time.unscaledTime;lastSpark=started;
            Rhythm.Begin(difficulty,seed,name);
        }
        void OnJudged(RhythmResult result)
        {
            if(!Active)return;
            if(result.Judgment==RhythmJudgment.Perfect)
            {shakeUntil=Time.unscaledTime+.12f;clashSpark?.Invoke();}
        }
        void OnCompleted(bool won)
        {if(Active&&!ending)StartCoroutine(Ending(won));}
        IEnumerator Ending(bool won)
        {
            ending=true;finishWin=won;finishStarted=Time.unscaledTime;
            while(Time.unscaledTime-finishStarted<.95f)
            {
                if(Time.unscaledTime-lastSpark>.13f){lastSpark=Time.unscaledTime;clashSpark?.Invoke();}
                yield return null;
            }
            Finish(won);
        }
        public void Finish(bool won)
        {
            if(!Active)return;
            StopAllCoroutines();Rhythm.Stop();Active=false;ending=false;
            RestoreArms();ClearEnergy();clearEffects?.Invoke();
            if(package&&package.player&&package.player.visual)package.player.visual.SetLocalPositionAndRotation(playerLocal,playerRotation);
            if(model)model.SetLocalPositionAndRotation(enemyLocal,enemyRotation);
            if(package&&package.battleCamera)
            {package.battleCamera.transform.SetPositionAndRotation(cameraPosition,cameraRotation);package.battleCamera.fieldOfView=cameraFov;}
            Time.timeScale=previousScale;resolve?.Invoke(won);
            if(package)
            {
                // Drop every remaining multi-hit Ultimate cue before the normal turn resumes.
                if(package.unicorn)package.unicorn.CompleteChallengeExecution();
                if(package.extreme)package.extreme.CompleteChallengeExecution();
                if(package.rouge&&package.rouge.presentation)package.rouge.presentation.CompleteExecutionClash();
                package.SetPaused(wasPaused);
            }
            if(won){phaseBurst?.Invoke();if(model)model.gameObject.SetActive(false);}
            Finished?.Invoke(won);
        }
        void LateUpdate()
        {
            if(!Active||!package||!model)return;
            float t=(float)Rhythm.Elapsed;Vector3 side=Vector3.Cross(Vector3.up,direction);
            float intensity=Round==null?0:(float)Round.Accuracy;
            float sway=Mathf.Sin(t*7)*(.012f+intensity*.012f);
            package.player.visual.position=mid-direction*(1.65f+sway);
            model.position=mid+direction*(1.67f-sway);
            package.player.visual.rotation=Quaternion.LookRotation(direction)*Quaternion.Euler(0,Mathf.Sin(t*4)*1.8f,0);
            model.rotation=Quaternion.LookRotation(-direction)*enemyFacing()*Quaternion.Euler(0,-Mathf.Sin(t*4)*1.8f,0);
            float impact=ending?Mathf.SmoothStep(0,1,(Time.unscaledTime-finishStarted)/.95f):0;
            if(ending)
            {
                package.player.visual.position+=direction*(finishWin?impact*4.5f:-impact*2.1f);
                if(!finishWin)package.player.visual.position+=Vector3.up*Mathf.Sin(impact*Mathf.PI)*.35f;
                else model.position+=direction*impact*.35f;
            }
            Vector3 contact=mid+Vector3.up*1.48f;
            RestoreArms();
            Aim(package.player.rightArm,playerGrip,contact-direction*.3f+side*.1f+Vector3.up*Mathf.Sin(t*3)*.035f);
            Aim(rightArm,enemyGrip,contact+direction*.3f-side*.1f);
            if(package.player.leftArm)package.player.leftArm.localRotation*=Quaternion.Euler(28,0,-12);
            if(leftArm)leftArm.localRotation*=Quaternion.Euler(30,0,12);
            if(playerBlade)
            {
                Vector3 grip=playerGrip?playerGrip.position:package.player.AimPoint;playerBlade.SetPosition(0,grip);
                playerBlade.SetPosition(1,ending&&finishWin?grip+direction*1.1f+Vector3.up*.22f:contact+side*.36f+Vector3.up*.28f);
            }
            if(enemyBlade){enemyBlade.SetPosition(0,enemyGrip?enemyGrip.position:enemy.AimPoint);enemyBlade.SetPosition(1,contact-side*.36f+Vector3.up*.28f);}
            for(int a=0;a<arcs.Length;a++)if(arcs[a])
                for(int i=0;i<9;i++)
                {
                    float f=i/8f,angle=a*Mathf.PI*.5f+t*3;
                    Vector3 radial=(side*Mathf.Cos(angle)+Vector3.up*Mathf.Sin(angle))*(.12f+Mathf.Sin(f*Mathf.PI)*.25f);
                    Vector3 p=contact+direction*(f-.5f)*.85f+radial+Vector3.up*Mathf.Sin(i*1.9f+t*22+a)*.055f;
                    arcs[a].SetPosition(i,p);
                }
            if(!Rhythm.Suspended&&Time.unscaledTime-lastSpark>.20f)
            {lastSpark=Time.unscaledTime;clashSpark?.Invoke();}
            Vector3 focus=mid+Vector3.up*1.35f;
            Vector3 shake=Vector3.zero;
            if(GameSettingsManager.Current.cameraShake&&Time.unscaledTime<shakeUntil)
            {float amount=Rhythm.Settings?Rhythm.Settings.perfectCameraShake:.018f;shake=side*Mathf.Sin(Time.unscaledTime*71)*amount;}
            package.battleCamera.fieldOfView=43;
            package.battleCamera.transform.position=focus+side*5.6f-direction*.75f+Vector3.up*.48f+shake;
            package.battleCamera.transform.LookAt(focus);
        }
        void BuildEnergy()
        {
            ClearEnergy();bladeMaterial=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            LineRenderer Make(string name,Color color,float width,int points)
            {
                var go=new GameObject(name);go.transform.SetParent(transform,false);
                var line=go.AddComponent<LineRenderer>();line.sharedMaterial=new Material(bladeMaterial){color=color*1.35f};
                line.positionCount=points;line.startWidth=width;line.endWidth=width*.45f;line.numCapVertices=4;line.useWorldSpace=true;
                line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;return line;
            }
            playerBlade=Make("Player execution saber",new(.2f,.95f,1),.055f,2);
            enemyBlade=Make("Boss execution saber",new(1,.3f,.55f),.055f,2);
            for(int i=0;i<arcs.Length;i++)arcs[i]=Make("Link lightning "+i,i%2==0?new(.55f,.7f,1):new(.65f,.3f,1),.013f,9);
        }
        static void Aim(Transform arm,Transform grip,Vector3 point)
        {if(arm&&grip&&(grip.position-arm.position).sqrMagnitude>.001f)arm.rotation=Quaternion.FromToRotation(grip.position-arm.position,point-arm.position)*arm.rotation;}
        void RestoreArms(){if(arms!=null)for(int i=0;i<arms.Length;i++)if(arms[i])arms[i].localRotation=armRest[i];}
        void ClearEnergy()
        {
            void Clear(LineRenderer line){if(line){Destroy(line.sharedMaterial);Destroy(line.gameObject);}}
            Clear(playerBlade);Clear(enemyBlade);for(int i=0;i<arcs.Length;i++){Clear(arcs[i]);arcs[i]=null;}
            if(bladeMaterial)Destroy(bladeMaterial);
        }
        void OnDisable()
        {
            if(!Active)return;
            // Scene teardown is an abort, not a lost round: resolving here
            // would heal a departing boss and spawn counter FX during unload.
            StopAllCoroutines();if(Rhythm)Rhythm.Stop();Active=false;ending=false;
            RestoreArms();ClearEnergy();Time.timeScale=previousScale;
            if(package&&package.player&&package.player.visual)package.player.visual.SetLocalPositionAndRotation(playerLocal,playerRotation);
            if(model)model.SetLocalPositionAndRotation(enemyLocal,enemyRotation);
            if(package&&package.battleCamera)
            {package.battleCamera.transform.SetPositionAndRotation(cameraPosition,cameraRotation);package.battleCamera.fieldOfView=cameraFov;}
            if(package)package.SetPaused(wasPaused);
        }
        void OnDestroy(){if(Rhythm){Rhythm.Completed-=OnCompleted;Rhythm.Judged-=OnJudged;}ClearEnergy();}
    }
}
