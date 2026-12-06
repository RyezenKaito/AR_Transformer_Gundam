using System;
using System.Collections;
using GundamGame.CombatDemo;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static GundamGame.Story.StoryHudUi;

namespace GundamGame.Challenge
{
    public sealed class ExecutionClashController : MonoBehaviour
    {
        public ChallengeBossController Boss {get;private set;}
        public ExecutionBeatRound Round {get;private set;}
        public bool Running {get;private set;}
        public bool DeveloperUnlimitedHP,DeveloperFullBurst,DeveloperFrozen;
        CharacterBattlePackage package;
        GameObject canvasRoot,clashRoot,tools;
        Image hp,shield,ball;
        TMP_Text healthLabel,phase,debug,sequence,status;
        readonly TMP_Text[] arrows=new TMP_Text[8];
        readonly MechaPlateGraphic[] arrowPlates=new MechaPlateGraphic[8];
        Image sweet,perfectSpot;
        AudioSource rhythmAudio;
        AudioClip tickSound;
        int lastBeat=-1;
        bool ending,finishWin;
        float finishStarted;
        Vector3 clashMid,clashDirection;
        float clashStarted;
        LineRenderer playerBlade,bossBlade;
        Material bladeMaterial;
        Transform playerGrip,bossGrip;
        Transform[] clashArms;
        Quaternion[] armRest;
        TMP_FontAsset font;
        float start,previousScale=1,lastSpark;
        int shownWave=-1;
        Vector3 playerVisual,bossVisual,cameraPosition;
        Quaternion playerRotation,bossRotation,cameraRotation;
        public void Bind(ChallengeBossController boss,CharacterBattlePackage battle)
        {
            Boss=boss;package=battle;boss.ClashRequested+=BeginClash;
            font=Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            canvasRoot=new GameObject("Challenge Boss HUD",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvasRoot.transform.SetParent(transform,false);
            canvasRoot.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            canvasRoot.GetComponent<Canvas>().sortingOrder=220;
            var scaler=canvasRoot.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);
            var title=Plate(canvasRoot.transform,"CHALLENGE BOSS",.24f,.84f,.73f,.975f,Amber);
            Text(title.transform,"Name",boss.definition.displayName+" // "+boss.definition.planetName,font,.035f,.60f,.75f,.95f,24,White,bold:true);
            phase=Text(title.transform,"Phase","PHASE 1",font,.72f,.60f,.96f,.95f,22,Amber,TextAlignmentOptions.MidlineRight,true);
            hp=Meter(title.transform,"Boss HP",.035f,.39f,.965f,.53f,Red);
            shield=Meter(title.transform,"Boss Shield",.035f,.15f,.965f,.25f,Cyan);
            healthLabel=Text(title.transform,"Health numbers","",font,.035f,.015f,.96f,.14f,16,White);
            BuildClash();BuildTools();
        }
        void BuildClash()
        {
            clashRoot=Area(canvasRoot.transform,"Audition Finisher",0,0,1,1).gameObject;
            var bottom=Plate(clashRoot.transform,"Rhythm cockpit",.12f,.025f,.88f,.36f,Cyan,24);
            bottom.raycastTarget=true;
            status=Text(bottom.transform,"Clash Status","SYNCHRONIZE // INPUT SEQUENCE THEN BEAT",font,.035f,.77f,.965f,.96f,26,Amber,bold:true);
            sequence=Text(bottom.transform,"Arrow Sequence","",font,.04f,.46f,.96f,.78f,48,White,TextAlignmentOptions.Center,true);
            for(int i=0;i<8;i++)
            {
                var plate=Plate(bottom.transform,"Note "+(i+1),0,.46f,.09f,.75f,Cyan,9);arrowPlates[i]=plate;
                arrows[i]=Text(plate.transform,"Arrow","",font,.03f,.02f,.97f,.98f,56,White,TextAlignmentOptions.Center,true);
            }
            sweet=Image(bottom.transform,"Great timing zone",.82f,.355f,.88f,.43f,Amber);
            perfectSpot=Image(bottom.transform,"Perfect timing zone",.84f,.355f,.86f,.43f,White);
            Image(bottom.transform,"Timing track",.04f,.38f,.96f,.39f,Line);
            ball=Image(bottom.transform,"Beat cursor",.04f,.355f,.045f,.43f,Cyan);
            string[] names={"LEFT","UP","DOWN","RIGHT"};
            for(int i=0;i<4;i++){int d=i;var b=Plate(bottom.transform,names[i],.04f+i*.17f,.10f,.19f+i*.17f,.30f,Cyan,8);Button(b,()=>InputArrow(d));Text(b.transform,"Text",names[i],font,.03f,0,.97f,1,22,White,TextAlignmentOptions.Center,true);}
            var beat=Plate(bottom.transform,"BEAT SPACE",.74f,.10f,.96f,.30f,Amber,8);Button(beat,Beat);
            Text(beat.transform,"Text","BEAT / SPACE",font,0,0,1,1,24,Amber,TextAlignmentOptions.Center,true);
            Text(clashRoot.transform,"Finisher title","ULTIMATE LINK // FINISHER CLASH",font,.18f,.72f,.82f,.80f,38,White,TextAlignmentOptions.Center,true);
            clashRoot.SetActive(false);
            rhythmAudio=gameObject.AddComponent<AudioSource>();rhythmAudio.ignoreListenerPause=true;rhythmAudio.volume=.075f;
            tickSound=AudioClip.Create("Audition 120 BPM tick",2646,1,44100,false);var samples=new float[2646];
            for(int i=0;i<samples.Length;i++)samples[i]=Mathf.Sin(i*2*Mathf.PI*960/44100f)*Mathf.Exp(-i/440f);tickSound.SetData(samples,0);
        }
        void BuildTools()
        {
            tools=Area(canvasRoot.transform,"Developer Tools",.745f,.38f,.99f,.81f).gameObject;
            var panel=Plate(tools.transform,"Tools",0,0,1,1,Cyan);panel.raycastTarget=true;
            Text(panel.transform,"Title","DEVELOPER // F8",font,.04f,.87f,.96f,.99f,22,Cyan,bold:true);
            string[] labels={"UNLIMITED HP","FULL BURST","FREEZE BOSS","RESTORE BOSS","CLASH WIN","CLASH LOSE","SET BOSS 45% HP / 0 ARMOR"};
            Action[] actions={ ()=>DeveloperUnlimitedHP=!DeveloperUnlimitedHP,()=>DeveloperFullBurst=!DeveloperFullBurst,()=>DeveloperFrozen=!DeveloperFrozen,
                ()=>{if(!Running)Boss.fighter.ApplyBossVitals(Boss.definition.maxHP,Boss.definition.maxArmor,0,false);},
                ()=>{if(Running)Finish(true);},()=>{if(Running)Finish(false);},()=>{if(!Running)Boss.fighter.ApplyBossVitals(Mathf.RoundToInt(Boss.fighter.maxHealth*.45f),0,0,false);} };
            for(int i=0;i<labels.Length;i++)
            {float y=.80f-i*.086f;var b=Plate(panel.transform,labels[i],.04f,y-.065f,.96f,y,Cyan,7);Button(b,actions[i]);Text(b.transform,"Label",labels[i],font,.03f,0,.97f,1,19,White,TextAlignmentOptions.Center);}
            debug=Text(panel.transform,"Telemetry","",font,.04f,.015f,.96f,.20f,14,Muted);debug.textWrappingMode=TextWrappingModes.Normal;
            tools.SetActive(false);
        }
        void Update()
        {
            if(!Boss||!package)return;
            var key=Keyboard.current;
            if((Application.isEditor||Debug.isDebugBuild)&&key!=null&&key.f8Key.wasPressedThisFrame)tools.SetActive(!tools.activeSelf);
            if(Application.isEditor||Debug.isDebugBuild)
            {
                package.player.InfiniteHealthForTest=DeveloperUnlimitedHP;
                if(DeveloperFullBurst)package.ChargeBurstForTest();
                package.SetEnemiesFrozenForTest(DeveloperFrozen);
            }
            Fill(hp,Boss.fighter.Health/(float)Boss.definition.maxHP);Fill(shield,Boss.fighter.Armor/Boss.definition.maxArmor);
            healthLabel.text=$"HP {Boss.fighter.Health:N0} / {Boss.definition.maxHP:N0}    ARMOR {Boss.fighter.Armor:N0} / {Boss.definition.maxArmor:N0}";
            phase.text=Boss.HeavyActive?"HEAVY · SPD -12":"BURST "+Boss.Burst+" / 5";
            debug.text=$"{Boss.ai.Source}\n{Boss.LastDecision}\nHP {DeveloperUnlimitedHP} / BURST {DeveloperFullBurst} / FREEZE {DeveloperFrozen}";
            if(!Running)return;
            float waveSeconds=Boss.definition.waveDuration;
            float elapsed=Time.unscaledTime-start;
            int beatIndex=Mathf.FloorToInt(elapsed/(60f/Boss.definition.bpm));
            if(beatIndex!=lastBeat){lastBeat=beatIndex;rhythmAudio.PlayOneShot(tickSound);}
            float x=Mathf.Lerp(.04f,.96f,Mathf.Clamp01(elapsed/waveSeconds));ball.rectTransform.anchorMin=new Vector2(x-.0025f,.355f);ball.rectTransform.anchorMax=new Vector2(x+.0025f,.43f);
            if(key!=null)
            {
                if((key.leftArrowKey.wasPressedThisFrame||key.aKey.wasPressedThisFrame))InputArrow(0);
                else if((key.upArrowKey.wasPressedThisFrame||key.wKey.wasPressedThisFrame))InputArrow(1);
                else if((key.downArrowKey.wasPressedThisFrame||key.sKey.wasPressedThisFrame))InputArrow(2);
                else if((key.rightArrowKey.wasPressedThisFrame||key.dKey.wasPressedThisFrame))InputArrow(3);
                if(key.spaceKey.wasPressedThisFrame)Beat();
            }
            if(Running&&Time.unscaledTime-start>waveSeconds){Round.Timeout();AfterInput("MISS");}
            if(Running&&Time.unscaledTime-lastSpark>.16f){lastSpark=Time.unscaledTime;Boss.presentation.ClashSpark(clashMid+Vector3.up*1.45f);}
        }
        public void BeginClash()
        {
            if(Running)return;Running=true;previousScale=Time.timeScale;
            ending=false;Boss.presentation.ClearTransient();
            if(package.unicorn)package.unicorn.effects.Clear();
            package.SetPaused(true);Time.timeScale=.15f;
            playerVisual=package.player.visual.localPosition;playerRotation=package.player.visual.localRotation;
            bossVisual=Boss.model.localPosition;bossRotation=Boss.model.localRotation;
            cameraPosition=package.battleCamera.transform.position;cameraRotation=package.battleCamera.transform.rotation;
            if(package.unicorn)package.unicorn.PoseForFinisherClash();
            if(package.rouge&&package.rouge.presentation)package.rouge.presentation.SetFinisherClash(true);
            Vector3 mid=Vector3.Lerp(package.player.transform.position,Boss.transform.position,.5f);
            Vector3 direction=(Boss.transform.position-package.player.transform.position).normalized;
            clashMid=mid;clashDirection=direction;clashStarted=Time.unscaledTime;
            package.player.visual.position=mid-direction*.8f;Boss.model.position=mid+direction*.8f;
            package.player.visual.rotation=Quaternion.LookRotation(direction);Boss.model.rotation=Quaternion.LookRotation(-direction);
            Vector3 focus=mid+Vector3.up*1.15f;
            package.battleCamera.transform.position=focus+Vector3.Cross(Vector3.up,direction)*4.7f-direction*.7f+Vector3.up*.6f;
            package.battleCamera.transform.LookAt(focus);
            playerGrip=package.unicorn?package.unicorn.handRight:package.rouge.presentation?package.rouge.presentation.swordBase:package.player.rightArm;
            bossGrip=Boss.rightArm?Array.Find(Boss.rightArm.GetComponentsInChildren<Transform>(true),t=>t.name=="Hand / articulated knuckles"):null;
            if(Boss.clashGrip)bossGrip=Boss.clashGrip;
            if(!bossGrip)bossGrip=Boss.rightArm;
            clashArms=new[]{package.player.rightArm,package.player.leftArm,Boss.rightArm,Boss.leftArm};
            armRest=Array.ConvertAll(clashArms,a=>a?a.localRotation:Quaternion.identity);
            BuildBlades();
            Round=new ExecutionBeatRound();shownWave=-1;clashRoot.SetActive(true);AfterInput("LINK START");
        }
        public void InputArrow(int direction)
        {if(!Running)return;bool ok=Round.Arrow(direction);AfterInput(ok?"LINK":"MISS");}
        public void Beat()
        {
            if(!Running)return;
            float duration=Boss.definition.waveDuration;
            float error=Time.unscaledTime-start-Boss.definition.beatTargetTime;
            bool perfect=Mathf.Abs(error)<=Boss.definition.perfectWindow;
            int passed=Round.Passed;Round.Beat(error,Boss.definition.greatWindow);AfterInput(Round.Passed>passed?perfect?"PERFECT":"GREAT":"MISS");
        }
        void AfterInput(string grade)
        {
            if(Round.Finished){if(!ending){ending=true;StartCoroutine(End(Round.Won));}return;}
            if(shownWave!=Round.Wave){shownWave=Round.Wave;start=Time.unscaledTime;lastBeat=-1;}
            sequence.text="";
            string[] glyphs={"←","↑","↓","→"};
            float width=.085f,gap=.013f,total=Round.Sequence.Length*(width+gap)-gap,left=(1-total)/2;
            for(int i=0;i<8;i++)
            {
                bool active=i<Round.Sequence.Length;arrowPlates[i].gameObject.SetActive(active);if(!active)continue;
                bool red=Round.RedFinal&&i==Round.Sequence.Length-1;
                Color color=i<Round.Entered?Green:red?Red:Cyan;
                arrowPlates[i].rectTransform.anchorMin=new Vector2(left+i*(width+gap),.46f);
                arrowPlates[i].rectTransform.anchorMax=new Vector2(left+i*(width+gap)+width,.75f);
                arrowPlates[i].TintEdge(color);arrows[i].text=glyphs[Round.Sequence[i]];arrows[i].color=color;
            }
            float duration=Boss.definition.waveDuration,center=.04f+.92f*Boss.definition.beatTargetTime/duration;
            sweet.rectTransform.anchorMin=new Vector2(center-.92f*Boss.definition.greatWindow/duration,.355f);
            sweet.rectTransform.anchorMax=new Vector2(center+.92f*Boss.definition.greatWindow/duration,.43f);
            perfectSpot.rectTransform.anchorMin=new Vector2(center-.92f*Boss.definition.perfectWindow/duration,.355f);
            perfectSpot.rectTransform.anchorMax=new Vector2(center+.92f*Boss.definition.perfectWindow/duration,.43f);
            status.text=$"WAVE {Round.Wave+1}/3    {grade}    PASS {Round.Passed}    MISS {Round.Misses}/2"+(Round.RedFinal?"    RED = REVERSE":"    120 BPM");
        }
        IEnumerator End(bool won)
        {
            Running=false;status.text=won?"LINK COMPLETE // FINAL STRIKE":"LINK BROKEN // BOSS RECOVERY";
            foreach(var plate in arrowPlates)plate.gameObject.SetActive(false);
            sequence.text=won?"EXECUTION AUTHORIZED":"BOSS RECOVERING // ARMOR RESTORED";
            finishStarted=Time.unscaledTime;finishWin=won;
            float until=Time.unscaledTime+.85f;
            while(Time.unscaledTime<until){Boss.presentation.ClashSpark(clashMid+Vector3.up*1.45f);yield return new WaitForSecondsRealtime(.12f);}
            Finish(won);
        }
        public void Finish(bool won)
        {
            if(!Boss.ClashActive)return;
            StopAllCoroutines();Running=false;
            ending=false;ClearBlades();Boss.presentation.ClearTransient();
            RestoreArms();
            package.player.visual.SetLocalPositionAndRotation(playerVisual,playerRotation);
            Boss.model.SetLocalPositionAndRotation(bossVisual,bossRotation);
            package.battleCamera.transform.SetPositionAndRotation(cameraPosition,cameraRotation);
            Time.timeScale=previousScale;clashRoot.SetActive(false);Boss.ResolveClash(won);package.SetPaused(false);
            if(package.unicorn)package.unicorn.CompleteChallengeExecution();
            if(package.rouge&&package.rouge.presentation)package.rouge.presentation.SetFinisherClash(false);
            if(won){Boss.presentation.PhaseBurst();Boss.model.gameObject.SetActive(false);}
        }
        void OnDisable()
        {
            RestoreArms();
            if(Boss&&Boss.ClashActive){Time.timeScale=previousScale;Boss.ResolveClash(false);if(package)package.SetPaused(false);}
        }
        void BuildBlades()
        {
            ClearBlades();bladeMaterial=new Material(Shader.Find("Universal Render Pipeline/Unlit"));bladeMaterial.color=Color.white;
            LineRenderer Make(string name,Color tint)
            {var go=new GameObject(name);go.transform.SetParent(transform,false);var l=go.AddComponent<LineRenderer>();l.sharedMaterial=new Material(bladeMaterial){color=tint*1.5f};l.positionCount=2;l.startWidth=.042f;l.endWidth=.018f;l.numCapVertices=5;return l;}
            playerBlade=Make("Player clash saber",Cyan);bossBlade=Make("Boss clash blade",new Color(.1f,.4f,1));
        }
        void LateUpdate()
        {
            if(!Boss||!Boss.ClashActive)return;
            float t=Time.unscaledTime-clashStarted;Vector3 right=Vector3.Cross(Vector3.up,clashDirection);
            float struggle=Mathf.Sin(t*8)*.018f;
            package.player.visual.position=clashMid-clashDirection*(.88f+struggle);
            Boss.model.position=clashMid+clashDirection*(.90f-struggle);
            package.player.visual.rotation=Quaternion.LookRotation(clashDirection)*Quaternion.Euler(0,0,Mathf.Sin(t*5)*1.4f);
            Boss.model.rotation=Quaternion.LookRotation(-clashDirection)*Boss.ModelFacingRotation*Quaternion.Euler(0,0,Mathf.Sin(t*5+2)*1.4f);
            if(ending)
            {
                float finish=Mathf.SmoothStep(0,1,(Time.unscaledTime-finishStarted)/.85f);
                package.player.visual.position+=clashDirection*(finishWin?finish*2.8f:-finish*1.6f);
                if(!finishWin)package.player.visual.position+=Vector3.up*Mathf.Sin(finish*Mathf.PI)*.25f;
            }
            Vector3 contact=clashMid+Vector3.up*1.45f;
            RestoreArms();
            AimArm(package.player.rightArm,playerGrip,contact-clashDirection*.27f+right*.12f);
            AimArm(Boss.rightArm,bossGrip,contact+clashDirection*.27f-right*.12f);
            if(package.player.leftArm)package.player.leftArm.localRotation*=Quaternion.Euler(35,0,-12);
            if(Boss.leftArm)Boss.leftArm.localRotation*=Quaternion.Euler(40,0,12);
            if(playerBlade){Vector3 grip=playerGrip?playerGrip.position:package.player.AimPoint;playerBlade.SetPosition(0,grip);playerBlade.SetPosition(1,contact+right*.38f+Vector3.up*.30f);}
            if(bossBlade){Vector3 grip=bossGrip?bossGrip.position:Boss.fighter.AimPoint;bossBlade.SetPosition(0,grip);bossBlade.SetPosition(1,contact-right*.38f+Vector3.up*.30f);}
            Vector3 focus=clashMid+Vector3.up*1.2f;
            package.battleCamera.transform.position=focus+right*5.1f-clashDirection*.85f+Vector3.up*.42f;
            package.battleCamera.transform.LookAt(focus);
        }
        static void AimArm(Transform arm,Transform grip,Vector3 goal)
        {if(arm&&grip&&(grip.position-arm.position).sqrMagnitude>.001f)arm.rotation=Quaternion.FromToRotation(grip.position-arm.position,goal-arm.position)*arm.rotation;}
        void RestoreArms(){if(clashArms!=null)for(int i=0;i<clashArms.Length;i++)if(clashArms[i])clashArms[i].localRotation=armRest[i];}
        void ClearBlades(){if(playerBlade){Destroy(playerBlade.sharedMaterial);Destroy(playerBlade.gameObject);}if(bossBlade){Destroy(bossBlade.sharedMaterial);Destroy(bossBlade.gameObject);}if(bladeMaterial)Destroy(bladeMaterial);}
        void OnDestroy(){if(Boss)Boss.ClashRequested-=BeginClash;ClearBlades();if(tickSound)Destroy(tickSound);}
    }
}
