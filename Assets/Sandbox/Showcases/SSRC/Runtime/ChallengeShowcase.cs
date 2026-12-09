using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using GundamGame.CombatDemo;
using GundamLobby;

namespace GundamGame.SSRC
{
    public sealed class ChallengeShowcase : MonoBehaviour
    {
        public enum Phase { Battle, DuelIntro, RhythmDuel, Resolution }
        public GameObject unicornPrefab, bossPrefab;
        public Camera captureCamera;
        public bool autoPlay=true, externalClock;
        public Phase State { get; private set; }
        public float BossFraction { get; private set; }=.6f;
        public bool DuelTriggered { get; private set; }
        public int TransitionCount { get; private set; }
        public int Combo { get; private set; }
        public int BestCombo { get; private set; }
        public int Score { get; private set; }
        public int ClashCount { get; private set; }
        public float Clock { get; private set; }
        public bool IsInitialized => player!=null;
        public string Judgment { get; private set; }="";
        const float RhythmStart=8.5f,Beat=.5f;
        const int NoteCount=28;
        readonly int[] result=new int[NoteCount];
        Actor player,boss;
        Material litMaterial,energyMaterial;
        AudioSource audioSource;
        AudioClip beatSound,clashSound;
        Canvas canvas;
        RectTransform dock,transitionPanel;
        Text phaseLabel,hpLabel,feedback,comboLabel,scoreLabel,modeLabel,instruction;
        Image hpFill;
        readonly RectTransform[] notes=new RectTransform[NoteCount];
        readonly LineRenderer[] arcs=new LineRenderer[12];
        LineRenderer shockRing;
        float lastClash=-10,lastFeedback=-10;
        Vector3 clashPoint=new(0,1.7f,0);
        bool ready;
        Font font;

        sealed class Actor
        {
            public Transform root,model,upper,elbow,hand;
            public Transform[] joints;
            public Vector3[] positions,scales;
            public Quaternion[] rotations;
            public Vector3 home;
            public LineRenderer blade,core;
            public Transform hilt;
            public Vector3 Forward => root.forward;
            public void Restore()
            {
                root.position=home;
                for(int i=0;i<joints.Length;i++)
                {joints[i].localPosition=positions[i];joints[i].localRotation=rotations[i];joints[i].localScale=scales[i];}
            }
        }

        void Start(){Initialize();}
        public void Initialize()
        {
            if(ready)return;
            ready=true;
            litMaterial=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            litMaterial.SetColor("_BaseColor",new Color(.025f,.06f,.09f));litMaterial.SetFloat("_Metallic",.55f);
            energyMaterial=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            energyMaterial.SetFloat("_Surface",1);energyMaterial.SetFloat("_Blend",2);
            energyMaterial.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            energyMaterial.SetFloat("_DstBlend",(float)BlendMode.One);energyMaterial.SetFloat("_ZWrite",0);
            energyMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");energyMaterial.renderQueue=3000;
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if(!captureCamera)
            {
                var go=new GameObject("SSRC Showcase Camera",typeof(Camera),typeof(AudioListener));
                go.transform.SetParent(transform,false);captureCamera=go.GetComponent<Camera>();
            }
            captureCamera.clearFlags=CameraClearFlags.SolidColor;
            captureCamera.backgroundColor=new Color(.012f,.022f,.045f);
            captureCamera.fieldOfView=43;
            captureCamera.transform.position=new Vector3(4.8f,3.0f,-8.8f);
            captureCamera.transform.LookAt(new Vector3(0,1.2f,0));
            captureCamera.GetUniversalAdditionalCameraData().renderPostProcessing=true;
            BuildStage();
            player=CreateActor(unicornPrefab,"UNICORN",new Vector3(-1.43f,0,0),Vector3.right,new Color(1,.12f,.3f));
            boss=CreateActor(bossPrefab,"STRIKE ROUGE",new Vector3(1.43f,0,0),Vector3.left,new Color(.15f,.85f,1));
            audioSource=gameObject.AddComponent<AudioSource>();audioSource.playOnAwake=false;audioSource.volume=.22f;
            beatSound=Tone(640,.055f);clashSound=Tone(180,.19f);
            BuildUi();
            for(int i=0;i<arcs.Length;i++)arcs[i]=Line("Clash lightning "+i,new Color(.4f,.75f,1),.025f);
            shockRing=Line("Clash shockwave",Color.white,.025f);
            ResetShowcase();
        }

        void BuildStage()
        {
            var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Challenge containment deck";
            floor.transform.SetParent(transform,false);floor.transform.position=new Vector3(0,-.12f,0);
            floor.transform.localScale=new Vector3(9,.2f,5.7f);floor.GetComponent<Renderer>().sharedMaterial=litMaterial;
            for(int i=-4;i<=4;i++)
            {
                var line=Line("Deck grid",new Color(.06f,.36f,.46f,.3f),.012f);
                line.positionCount=2;line.SetPosition(0,new Vector3(i,.001f,-2.8f));line.SetPosition(1,new Vector3(i,.001f,2.8f));
            }
            for(int i=-2;i<=2;i++)
            {
                var line=Line("Deck grid",new Color(.06f,.36f,.46f,.3f),.012f);
                line.positionCount=2;line.SetPosition(0,new Vector3(-4.5f,.001f,i));line.SetPosition(1,new Vector3(4.5f,.001f,i));
            }
            for(int i=0;i<4;i++)
            {
                var pillar=GameObject.CreatePrimitive(PrimitiveType.Cube);pillar.name="Containment pylon";
                pillar.transform.SetParent(transform,false);pillar.transform.position=new Vector3((i%2==0?-1:1)*4,1.2f,i<2?2.6f:-2.6f);
                pillar.transform.localScale=new Vector3(.18f,2.4f,.18f);pillar.GetComponent<Renderer>().sharedMaterial=litMaterial;
                var strip=Line("Pylon light",new Color(.1f,.7f,1),.045f);strip.positionCount=2;
                strip.SetPosition(0,pillar.transform.position-Vector3.up);strip.SetPosition(1,pillar.transform.position+Vector3.up);
            }
            var key=new GameObject("SSRC Key",typeof(Light));key.transform.SetParent(transform,false);
            key.transform.rotation=Quaternion.Euler(42,-32,0);var light=key.GetComponent<Light>();light.type=LightType.Directional;light.intensity=1.7f;
            RenderSettings.ambientLight=new Color(.28f,.35f,.48f);
            var volume=new GameObject("SSRC Bloom",typeof(Volume));volume.transform.SetParent(transform,false);
            var v=volume.GetComponent<Volume>();v.isGlobal=true;v.priority=20;
            v.profile=ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom=v.profile.Add<Bloom>();bloom.intensity.Override(.65f);bloom.threshold.Override(1);
        }

        Actor CreateActor(GameObject prefab,string label,Vector3 home,Vector3 facing,Color color)
        {
            var root=new GameObject(label);root.transform.SetParent(transform,false);
            var model=Instantiate(prefab,root.transform);
            foreach(var preview in model.GetComponentsInChildren<LobbyPreviewAnimation>())preview.enabled=false;
            foreach(var animator in model.GetComponentsInChildren<Animator>())animator.enabled=false;
            foreach(Transform tr in model.GetComponentsInChildren<Transform>(true))
                if(tr.name.Contains("Donor_Shield")||tr.name.Contains("Donor_Rifle"))tr.gameObject.SetActive(false);
            var rs=model.GetComponentsInChildren<Renderer>();var bounds=rs[0].bounds;
            foreach(var r in rs)bounds.Encapsulate(r.bounds);
            float scale=2.6f/Mathf.Max(.001f,bounds.size.y);
            model.transform.localScale*=scale;
            model.transform.localPosition=new Vector3(-bounds.center.x,-bounds.min.y,-bounds.center.z)*scale;
            root.transform.SetPositionAndRotation(home,Quaternion.LookRotation(facing));
            var joints=model.GetComponentsInChildren<Transform>();
            Transform Find(params string[] names)=>joints.FirstOrDefault(t=>names.Any(n=>t.name.StartsWith(n,StringComparison.OrdinalIgnoreCase)));
            var a=new Actor{root=root.transform,model=model.transform,home=home,joints=joints,
                positions=joints.Select(t=>t.localPosition).ToArray(),rotations=joints.Select(t=>t.localRotation).ToArray(),scales=joints.Select(t=>t.localScale).ToArray(),
                upper=Find("UpperArm.R","upper_arm.R"),elbow=Find("Forearm.R","lower_arm.R"),hand=Find("Hand.R","hand.R")};
            if(!a.upper||!a.elbow||!a.hand)throw new InvalidOperationException(label+" right arm rig was not found.");
            a.blade=Line(label+" saber plasma",color*2,.105f);a.core=Line(label+" saber core",new Color(1,.96f,.93f),.027f);
            a.blade.positionCount=a.core.positionCount=2;
            var hilt=GameObject.CreatePrimitive(PrimitiveType.Cylinder);hilt.name=label+" saber grip";
            hilt.transform.SetParent(transform,false);hilt.transform.localScale=new Vector3(.065f,.12f,.065f);
            hilt.GetComponent<Renderer>().sharedMaterial=litMaterial;a.hilt=hilt.transform;
            return a;
        }

        static void SolveArm(Actor a,Vector3 goal)
        {
            Vector3 shoulder=a.upper.position;float upper=Vector3.Distance(shoulder,a.elbow.position),lower=Vector3.Distance(a.elbow.position,a.hand.position);
            Vector3 direction=(goal-shoulder).normalized;float distance=Mathf.Clamp(Vector3.Distance(shoulder,goal),Mathf.Abs(upper-lower)+.002f,upper+lower-.002f);
            goal=shoulder+direction*distance;
            Vector3 pole=Vector3.ProjectOnPlane(-a.root.right-Vector3.up*.45f,direction).normalized;
            float along=(upper*upper-lower*lower+distance*distance)/(2*distance);
            Vector3 bend=shoulder+direction*along+pole*Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
            a.upper.rotation=Quaternion.FromToRotation(a.elbow.position-shoulder,bend-shoulder)*a.upper.rotation;
            a.elbow.rotation=Quaternion.FromToRotation(a.hand.position-a.elbow.position,goal-a.elbow.position)*a.elbow.rotation;
        }

        void Pose(Actor a,float time)
        {
            a.Restore();
            bool duel=State==Phase.RhythmDuel;
            float phase=Mathf.Repeat(time-RhythmStart,Beat);
            float gap=Mathf.Min(phase,Beat-phase);
            float strike=duel?Mathf.Exp(-gap*gap/.009f):0;
            a.root.position=a.home+a.Forward*(duel?.15f+.18f*strike:0);
            Vector3 grip=a.root.position+a.Forward*(.36f+.27f*strike)+Vector3.up*(1.64f+.22f*(1-strike));
            SolveArm(a,grip);
            Vector3 start=a.hand.position;
            Vector3 idleTip=start+a.Forward*.55f+Vector3.up*.92f;
            Vector3 through=clashPoint+(clashPoint-start).normalized*.35f;
            Vector3 tip=Vector3.Lerp(idleTip,through,strike);
            a.blade.SetPosition(0,start);a.blade.SetPosition(1,tip);
            a.core.SetPosition(0,start);a.core.SetPosition(1,tip);
            a.hilt.SetPositionAndRotation(start,Quaternion.FromToRotation(Vector3.up,tip-start));
        }

        public void ResetShowcase()
        {
            Clock=0;BossFraction=.6f;DuelTriggered=false;TransitionCount=0;
            Combo=0;BestCombo=0;Score=0;ClashCount=0;Judgment="";lastClash=lastFeedback=-10;
            Array.Clear(result,0,result.Length);State=Phase.Battle;
        }
        public bool SetBossHealth(float fraction)
        {
            BossFraction=Mathf.Clamp01(fraction);
            if(DuelTriggered || BossFraction>=.5f)return false;
            DuelTriggered=true;TransitionCount++;State=Phase.DuelIntro;return true;
        }

        void Update()
        {
            if(!ready || externalClock)return;
            var key=Keyboard.current;
            if(key!=null)
            {
                if(key.rKey.wasPressedThisFrame)ResetShowcase();
                if(key.upArrowKey.wasPressedThisFrame || key.wKey.wasPressedThisFrame)Press(true);
                if(key.downArrowKey.wasPressedThisFrame || key.sKey.wasPressedThisFrame)Press(false);
            }
            EvaluateAt(Clock+Time.deltaTime);
        }

        public void EvaluateAt(float time)
        {
            Initialize();
            if(time<Clock)ResetShowcase();
            Clock=Mathf.Max(0,time);
            if(!DuelTriggered)
            {
                BossFraction=Clock<5.8f?.6f:Clock<6.5f?
                    Mathf.Lerp(.6f,.5f,Mathf.Clamp01((Clock-5.8f)/.7f)):.49f;
                SetBossHealth(BossFraction);
            }
            if(DuelTriggered)State=Clock<RhythmStart?Phase.DuelIntro:Clock<23?Phase.RhythmDuel:Phase.Resolution;
            for(int i=0;i<NoteCount;i++)
            {
                float target=RhythmStart+i*Beat;
                if(result[i]!=0)continue;
                if(autoPlay && Clock>=target)
                    Judge(i,i%11==8?-1:i%5==3?2:1,target);
                else if(Clock>target+.16f)Judge(i,-1,target);
            }
            int current=Mathf.Clamp(Mathf.RoundToInt((Clock-RhythmStart)/Beat),0,NoteCount-1);
            clashPoint=new Vector3(0,1.76f+(IsUp(current)?.16f:-.12f),.02f);
            Pose(player,Clock);Pose(boss,Clock);
            DrawClash();RefreshUi();
        }

        static bool IsUp(int note)=>(note%5==0||note%5==2||note%5==3);
        public void Press(bool up)
        {
            if(State!=Phase.RhythmDuel || autoPlay)return;
            int closest=-1;float best=.17f;
            for(int i=0;i<NoteCount;i++)
            {
                if(result[i]!=0)continue;
                float error=Mathf.Abs(Clock-(RhythmStart+i*Beat));
                if(error<best){best=error;closest=i;}
            }
            if(closest<0){Judgment="WAIT FOR THE BEAT";lastFeedback=Clock;return;}
            float timing=Mathf.Abs(Clock-(RhythmStart+closest*Beat));
            Judge(closest,IsUp(closest)!=up?-1:timing<=.075f?1:2,Clock);
        }

        void Judge(int index,int verdict,float at)
        {
            result[index]=verdict;
            if(verdict<0){Combo=0;Judgment="MISS";}
            else{Combo++;BestCombo=Mathf.Max(BestCombo,Combo);Score+=verdict==1?1000:650;Judgment=verdict==1?"PERFECT":"GOOD";BossFraction=Mathf.Max(.3f,BossFraction-.003f);}
            lastFeedback=Clock;lastClash=at;ClashCount++;
            if(!externalClock)
            {
                audioSource.PlayOneShot(beatSound);
                audioSource.PlayOneShot(clashSound,verdict>0?.55f:.22f);
            }
        }

        void DrawClash()
        {
            float age=Clock-lastClash;
            bool active=age>=0 && age<.28f;
            for(int ray=0;ray<arcs.Length;ray++)
            {
                var line=arcs[ray];line.enabled=active;
                if(!active)continue;
                float angle=ray*Mathf.PI*2/arcs.Length+ClashCount*.7f;
                Vector3 direction=new(Mathf.Cos(angle),Mathf.Sin(angle),Mathf.Sin(angle*2)*.5f);
                line.positionCount=10;
                for(int p=0;p<10;p++)
                {
                    float progress=p/9f;
                    var wiggle=new Vector3(Mathf.Sin(p*7.1f+ClashCount),Mathf.Cos(p*4.4f+ClashCount),Mathf.Sin(p*3.4f))*.055f*progress;
                    line.SetPosition(p,clashPoint+direction*progress*(.45f+age*3)+wiggle);
                }
                var color=ray%3==0?new Color(1,.85f,.4f):new Color(.2f,.75f,1);
                color.a=1-age/.28f;line.startColor=line.endColor=color;
            }
            shockRing.enabled=active;
            if(active)
            {
                shockRing.positionCount=65;float radius=.12f+age*2.3f;
                for(int i=0;i<65;i++){float a=i*Mathf.PI*2/64;shockRing.SetPosition(i,clashPoint+new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*radius);}
                var c=new Color(.45f,.85f,1,1-age/.28f);shockRing.startColor=shockRing.endColor=c;
            }
        }

        void BuildUi()
        {
            if(!EventSystem.current){var es=new GameObject("SSRC EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));es.transform.SetParent(transform,false);es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();}
            var go=new GameObject("SSRC Challenge HUD",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            go.transform.SetParent(transform,false);canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=captureCamera;canvas.planeDistance=.5f;
            var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            var root=(RectTransform)go.transform;
            Label(root,"CHALLENGE // RHYTHM CLASH",.04f,.91f,.62f,.97f,32,Color.white);
            Label(root,"SCRIPTED PROTOTYPE / AI PLANNED",.58f,.935f,.96f,.975f,20,new Color(1,.72f,.3f),TextAnchor.MiddleRight);
            Label(root,"UNICORN GUNDAM",.04f,.845f,.35f,.90f,24,new Color(.3f,.9f,1));
            var bossPanel=Plate("Boss HP",root,.57f,.82f,.96f,.925f,new Color(1,.3f,.5f));
            hpLabel=Label(bossPanel,"",.04f,.4f,.96f,.94f,23,Color.white);
            var track=Rect("HP track",bossPanel,.04f,.12f,.96f,.3f);track.gameObject.AddComponent<Image>().color=new Color(.12f,.17f,.23f);
            var fill=Rect("HP fill",track,0,0,1,1);hpFill=fill.gameObject.AddComponent<Image>();hpFill.color=new Color(1,.2f,.4f);
            phaseLabel=Label(root,"",.04f,.76f,.55f,.83f,26,new Color(.3f,.9f,1));
            var reset=Button(root,"RESTART / R",.04f,.025f,.19f,.07f);reset.onClick.AddListener(ResetShowcase);
            var auto=Button(root,"",.76f,.025f,.96f,.07f);modeLabel=auto.GetComponentInChildren<Text>();auto.onClick.AddListener(()=>{autoPlay=!autoPlay;ResetShowcase();});
            dock=Plate("Rhythm duel dock",root,.2f,.06f,.8f,.335f,new Color(.3f,.9f,1));
            Label(dock,"RHYTHM LINK // UP · DOWN",.035f,.83f,.7f,.98f,24,Color.white);
            feedback=Label(dock,"",.02f,.47f,.30f,.79f,38,new Color(1,.84f,.4f));
            comboLabel=Label(dock,"",.73f,.49f,.98f,.78f,31,new Color(.3f,.9f,1),TextAnchor.MiddleRight);
            scoreLabel=Label(dock,"",.73f,.29f,.98f,.48f,19,Color.white,TextAnchor.MiddleRight);
            instruction=Label(root,"",.2f,.015f,.75f,.055f,16,new Color(.7f,.8f,.9f));
            for(int lane=0;lane<2;lane++)
            {
                float x=.35f+lane*.16f;
                var area=Rect("Note lane "+lane,dock,x,.29f,x+.13f,.83f);area.gameObject.AddComponent<Image>().color=new Color(.08f,.16f,.23f,.8f);
                var target=Rect("Hit zone",area,.03f,.02f,.97f,.22f);target.gameObject.AddComponent<Image>().color=new Color(.2f,.8f,1,.28f);
                bool up=lane==0;
                var button=Button(dock,up?"↑":"↓",x,.045f,x+.13f,.27f);button.onClick.AddListener(()=>Press(up));
            }
            for(int i=0;i<NoteCount;i++)
            {
                notes[i]=Rect("Note "+i,dock,.35f,.7f,.48f,.85f);
                var label=notes[i].gameObject.AddComponent<Text>();label.font=font;label.fontSize=32;label.resizeTextForBestFit=true;label.resizeTextMinSize=14;label.resizeTextMaxSize=32;label.alignment=TextAnchor.MiddleCenter;label.color=IsUp(i)?new Color(.3f,.95f,1):new Color(.85f,.45f,1);label.text=IsUp(i)?"↑":"↓";label.raycastTarget=false;
            }
            transitionPanel=Plate("Duel phase announcement",root,.29f,.46f,.71f,.63f,new Color(1,.4f,.6f));
            Label(transitionPanel,"BOSS HP < 50%",.04f,.53f,.96f,.94f,35,new Color(1,.55f,.65f),TextAnchor.MiddleCenter);
            Label(transitionPanel,"RHYTHM DUEL ENGAGED",.04f,.08f,.96f,.53f,29,Color.white,TextAnchor.MiddleCenter);
        }

        void RefreshUi()
        {
            hpLabel.text=$"STRIKE ROUGE / BOSS     {BossFraction*100:0}% HP";
            hpFill.rectTransform.anchorMax=new Vector2(BossFraction,1);
            phaseLabel.text=State switch{Phase.Battle=>"BREAK THE BOSS DEFENSE",Phase.DuelIntro=>"DANGER / PHASE TRANSITION",Phase.RhythmDuel=>"SABER CLASH / FOLLOW THE BEAT",_=>"DUEL COMPLETE / PROTOTYPE DEMO"};
            dock.gameObject.SetActive(State==Phase.RhythmDuel || State==Phase.Resolution);
            transitionPanel.gameObject.SetActive(State==Phase.DuelIntro);
            modeLabel.text=autoPlay?"AUTO DEMO / SCRIPTED":"MANUAL / ↑ ↓";
            feedback.text=State==Phase.Resolution?"COMPLETE":Clock-lastFeedback<.4f?Judgment:"READY";
            comboLabel.text=State==Phase.Resolution?"BEST "+BestCombo:Combo+" COMBO";
            scoreLabel.text="SCORE  "+Score.ToString("N0");
            instruction.text=autoPlay?"AUTOPLAY PREVIEW · FIXED NOTE CHART · DEEP LEARNING CONTROLLER PLANNED":"PRESS ↑ / ↓ OR W / S AS NOTES REACH THE HIT ZONE";
            for(int i=0;i<NoteCount;i++)
            {
                float remaining=RhythmStart+i*Beat-Clock;bool visible=result[i]==0 && remaining>=-.15f && remaining<1.8f && State==Phase.RhythmDuel;
                notes[i].gameObject.SetActive(visible);
                if(!visible)continue;
                float x=IsUp(i)?.35f:.51f,y=.29f+Mathf.Clamp01(remaining/1.8f)*.48f;
                notes[i].anchorMin=new Vector2(x,y);notes[i].anchorMax=new Vector2(x+.13f,y+.16f);
            }
        }

        LineRenderer Line(string name,Color color,float width)
        {
            var go=new GameObject(name,typeof(LineRenderer));go.transform.SetParent(transform,false);var l=go.GetComponent<LineRenderer>();
            l.sharedMaterial=energyMaterial;l.startColor=l.endColor=color;l.startWidth=l.endWidth=width;l.useWorldSpace=true;l.numCapVertices=3;l.shadowCastingMode=ShadowCastingMode.Off;return l;
        }
        static RectTransform Rect(string name,Transform parent,float x0,float y0,float x1,float y1)
        {var go=new GameObject(name,typeof(RectTransform));var r=go.GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=new Vector2(x0,y0);r.anchorMax=new Vector2(x1,y1);r.offsetMin=r.offsetMax=Vector2.zero;return r;}
        static RectTransform Plate(string name,Transform parent,float x0,float y0,float x1,float y1,Color edge)
        {var r=Rect(name,parent,x0,y0,x1,y1);var p=r.gameObject.AddComponent<MechaPlateGraphic>();p.top=new Color(.045f,.095f,.15f,.97f);p.bottom=new Color(.012f,.025f,.05f,.97f);p.edge=edge;p.raycastTarget=false;return r;}
        Text Label(Transform parent,string value,float x0,float y0,float x1,float y1,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft)
        {var r=Rect(value,parent,x0,y0,x1,y1);var t=r.gameObject.AddComponent<Text>();t.font=font;t.text=value;t.fontSize=size;t.fontStyle=FontStyle.Bold;t.color=color;t.alignment=align;t.resizeTextForBestFit=true;t.resizeTextMinSize=12;t.resizeTextMaxSize=size;t.raycastTarget=false;return t;}
        Button Button(Transform parent,string caption,float x0,float y0,float x1,float y1)
        {var r=Plate(caption,parent,x0,y0,x1,y1,new Color(.3f,.8f,1));var b=r.gameObject.AddComponent<Button>();b.targetGraphic=r.GetComponent<MechaPlateGraphic>();b.targetGraphic.raycastTarget=true;Label(r,caption,.04f,.03f,.96f,.97f,25,Color.white,TextAnchor.MiddleCenter);return b;}
        static AudioClip Tone(float frequency,float seconds)
        {int count=Mathf.CeilToInt(48000*seconds);var samples=new float[count];for(int i=0;i<count;i++){float t=i/48000f;samples[i]=Mathf.Sin(t*frequency*Mathf.PI*2)*Mathf.Exp(-t/seconds*5)*.35f;}var clip=AudioClip.Create("SSRC synthetic cue",count,1,48000,false);clip.SetData(samples,0);return clip;}
        void OnDestroy(){if(litMaterial)Destroy(litMaterial);if(energyMaterial)Destroy(energyMaterial);if(beatSound)Destroy(beatSound);if(clashSound)Destroy(clashSound);}
    }
}
