using System;
using GundamGame.CombatDemo;
using GundamGame.Story;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GundamGame.Story.StoryHudUi;

namespace GundamGame.Combat.Rhythm
{
    public sealed class ExecutionRhythmPanel : MonoBehaviour
    {
        public static readonly Color[] LaneColors={new(0,.94f,1),new(.37f,.55f,1),new(0,1,.53f),new(1,.33f,.20f)};
        public RectTransform safeArea,frame,cockpit,noteField;
        public RectTransform[] lanes=new RectTransform[4];
        public RhythmArrowGraphic[] receptors=new RhythmArrowGraphic[4];
        public RhythmHitGraphic[] hitEffects=new RhythmHitGraphic[4];
        public Image[] laneFlashes=new Image[4];
        public TMP_Text title,bossName,score,combo,judgment,readiness,footer,resultDetail;
        public Image gauge,progress,screenFlash;
        public Button resumeButton;
        public GameObject resumeRoot;
        public RhythmNoteController[] notes=Array.Empty<RhythmNoteController>();
        readonly float[] pulse=new float[4],badPulse=new float[4];
        float feedbackUntil,flashUntil;
        double lastElapsed;
        RhythmChart chart;
        ExecutionRhythmSession session;
        int width,height;Rect lastSafe;
        Vector2 previousParentSize;

        public void Bind(ExecutionRhythmSession input,RhythmChart pattern,string name)
        {
            session=input;chart=pattern;bossName.text=name.ToUpperInvariant();
            for(int i=0;i<4;i++)lanes[i].GetComponent<RhythmLaneInput>().session=input;
            if(notes==null||notes.Length<22)
            {
                notes=new RhythmNoteController[22];
                for(int i=0;i<notes.Length;i++)
                {
                    var rect=Area(noteField,"Pooled falling note "+i,0,0,0,0);
                    var arrow=rect.gameObject.AddComponent<RhythmArrowGraphic>();arrow.trail=true;arrow.raycastTarget=false;
                    notes[i]=rect.gameObject.AddComponent<RhythmNoteController>();notes[i].arrow=arrow;
                }
            }
            for(int i=0;i<notes.Length;i++)
            {
                bool active=i<chart.Notes.Length;notes[i].gameObject.SetActive(active);if(!active)continue;
                notes[i].Rect.anchorMin=notes[i].Rect.anchorMax=new Vector2((chart.Notes[i].Lane+.5f)/4,.5f);
                notes[i].arrow.lane=chart.Notes[i].Lane;notes[i].arrow.SetVerticesDirty();
            }
            resumeButton.onClick.RemoveAllListeners();resumeButton.onClick.AddListener(input.Resume);
            resumeRoot.SetActive(false);resultDetail.text="";judgment.text="";
            Array.Clear(pulse,0,pulse.Length);Array.Clear(badPulse,0,badPulse.Length);
            gameObject.SetActive(true);ApplySafeArea();Canvas.ForceUpdateCanvases();
        }
        public void Tick(ExecutionRhythmRound round,double elapsed,bool paused)
        {
            lastElapsed=elapsed;ApplySafeArea();
            score.text=$"SCORE {round.Score:N0} / {round.MaximumScore:N0}";
            combo.text=round.Combo>0?$"<size=50%>COMBO</size>  {round.Combo:00}":"<size=50%>SYNC YOUR STRIKES</size>";
            Fill(gauge,(float)round.Accuracy);Fill(progress,(float)(elapsed/chart.Duration));
            float gaugeRatio=(float)round.Accuracy;gauge.color=gaugeRatio>=.75f?Amber:Cyan;
            footer.text=$"{Mathf.Max(0,(float)(chart.Duration-elapsed)):0.0}s   /   {(int)chart.Difficulty+1:00}   /   {gaugeRatio:P0} SYNC";
            if(!paused&&!round.Finished)
            {
                if(elapsed<chart.ReadyDuration)
                {readiness.text="READY\n<size=45%>"+(Mathf.CeilToInt((float)((chart.ReadyDuration-elapsed)/.4)))+"</size>";}
                else if(elapsed<chart.ReadyDuration+.45)readiness.text="EXECUTE!";
                else readiness.text="";
            }
            float scale=cockpit.rect.height/864f;
            // Both positions are in the note field's local coordinate space.
            float judgeY=noteField.InverseTransformPoint(receptors[0].rectTransform.position).y;
            float spawnY=noteField.rect.yMax;
            float size=noteField.rect.width/4*.58f;
            for(int i=0;i<chart.Notes.Length;i++)notes[i].Render(chart.Notes[i],round.States[i],round.ResolvedAt[i],elapsed,
                judgeY,chart.NoteSpeed*scale,spawnY,size,LaneColors[chart.Notes[i].Lane]);
            for(int i=0;i<4;i++)
            {
                pulse[i]=Mathf.MoveTowards(pulse[i],0,Time.unscaledDeltaTime*7);
                badPulse[i]=Mathf.MoveTowards(badPulse[i],0,Time.unscaledDeltaTime*5);
                receptors[i].transform.localScale=Vector3.one*(1+pulse[i]*.15f);
                receptors[i].color=Color.Lerp(LaneColors[i],Color.white,pulse[i]*.6f);
                Color c=badPulse[i]>0?Red:LaneColors[i];c.a=Mathf.Max(pulse[i]*.14f,badPulse[i]*.20f);laneFlashes[i].color=c;
                if(hitEffects[i])hitEffects[i].Tick();
            }
            if(Time.unscaledTime>feedbackUntil)judgment.color=new Color(judgment.color.r,judgment.color.g,judgment.color.b,Mathf.MoveTowards(judgment.color.a,0,Time.unscaledDeltaTime*5));
            judgment.transform.localScale=Vector3.Lerp(judgment.transform.localScale,Vector3.one,Time.unscaledDeltaTime*12);
            var flash=screenFlash.color;flash.a=Time.unscaledTime<flashUntil?.035f:0;screenFlash.color=flash;
        }
        public void Pulse(int lane) {if(lane>=0&&lane<4)pulse[lane]=1;}
        public void Feedback(RhythmResult result)
        {
            bool miss=result.Judgment==RhythmJudgment.Miss||result.Judgment==RhythmJudgment.Empty;
            if(result.Lane>=0&&result.Lane<4){if(miss)badPulse[result.Lane]=1;else pulse[result.Lane]=1;}
            if(!miss&&result.Judgment!=RhythmJudgment.None&&result.Lane>=0&&result.Lane<4&&hitEffects[result.Lane])hitEffects[result.Lane].Play(result.Judgment);
            if(result.Judgment==RhythmJudgment.None)return;
            judgment.text=result.Judgment==RhythmJudgment.Empty?"EMPTY  <size=50%>-10</size>":result.Judgment.ToString().ToUpperInvariant()+
                (result.Judgment==RhythmJudgment.Miss?"":"!")+"\n<size=35%>"+(Math.Abs(result.Error)<.001?"ON TIME / ":result.Error>0?"LATE ":"EARLY ")+Mathf.Abs((float)result.Error*1000).ToString("0")+" ms</size>";
            judgment.color=miss?Red:result.Judgment==RhythmJudgment.Perfect?Amber:result.Judgment==RhythmJudgment.Great?Cyan:White;
            judgment.transform.localScale=Vector3.one*1.04f;feedbackUntil=Time.unscaledTime+.35f;
            if(result.Judgment==RhythmJudgment.Perfect){flashUntil=Time.unscaledTime+.06f;screenFlash.color=Amber;}
        }
        public void ShowResult(ExecutionRhythmRound round,bool won)
        {
            foreach(var note in notes)note.gameObject.SetActive(false);
            readiness.text="";judgment.text=won?"EXECUTION\nSUCCESS!":"EXECUTION FAILED\n<size=50%>BOSS COUNTER!</size>";
            judgment.color=won?Amber:Red;feedbackUntil=float.PositiveInfinity;
            resultDetail.text=$"PERFECT {round.Perfects}   GREAT {round.Greats}   GOOD {round.Goods}\nMISS {round.Misses}   MAX COMBO {round.MaxCombo}\n{round.Accuracy:P0} / 75% REQUIRED";
        }
        public void SetPaused(bool paused,bool resuming=false)
        {resumeRoot.SetActive(paused);readiness.text=paused?(resuming?"GET READY":"PAUSED"):"";}
        public void ApplySafeArea()
        {
            var s=Screen.safeArea;
            var parentRect=(RectTransform)safeArea.parent;
            Vector2 parentSize=parentRect.rect.size;
            if(width==Screen.width&&height==Screen.height&&s==lastSafe&&parentSize==previousParentSize)return;
            width=Screen.width;height=Screen.height;lastSafe=s;if(width<=0||height<=0)return;
            previousParentSize=parentSize;
            safeArea.anchorMin=new(s.xMin/width,s.yMin/height);safeArea.anchorMax=new(s.xMax/width,s.yMax/height);
            safeArea.offsetMin=safeArea.offsetMax=Vector2.zero;
            Vector2 available=Vector2.Scale(parentSize,safeArea.anchorMax-safeArea.anchorMin);
            float fittedWidth=Mathf.Min(available.x,available.y*16f/9);
            frame.anchorMin=frame.anchorMax=new Vector2(.5f,.5f);frame.pivot=new Vector2(.5f,.5f);
            frame.anchoredPosition=Vector2.zero;frame.sizeDelta=new Vector2(fittedWidth,fittedWidth*9f/16);
        }

        public static ExecutionRhythmPanel Create(Transform parent)
        {
            var root=Area(parent,"ExecutionRhythmPanel",0,0,1,1);var view=root.gameObject.AddComponent<ExecutionRhythmPanel>();
            // Transparent outside the cockpit, while blocking combat inputs behind the minigame.
            Image(root,"Combat input shield",0,0,1,1,new Color(0,.015f,.025f,.035f)).raycastTarget=true;
            view.screenFlash=Image(root,"Perfect accent",0,0,1,1,new Color(1,.7f,.2f,0));
            view.safeArea=Area(root,"Safe area",0,0,1,1);view.frame=Area(view.safeArea,"16-9 composition",0,0,1,1);
            var plate=Plate(view.frame,"Transparent cockpit",.325f,.10f,.675f,.90f,Cyan,20);
            plate.top=new Color(.018f,.055f,.085f,.67f);plate.bottom=new Color(.007f,.020f,.038f,.80f);
            view.cockpit=plate.rectTransform;plate.raycastTarget=true;
            var font=Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            TMP_Text Label(string n,string text,float x,float y,float xx,float yy,int size,Color color,bool bold=false)
                =>Text(plate.transform,n,text,font,x,y,xx,yy,size,color,TextAlignmentOptions.Center,bold);
            view.title=Label("Title","EXECUTION // NEURAL LINK",.05f,.947f,.95f,.986f,25,White,true);
            view.bossName=Label("Boss name","",.05f,.914f,.95f,.948f,19,Muted);
            var meter=Image(plate.transform,"Execution gauge track",.055f,.882f,.945f,.903f,new Color(.11f,.18f,.24f));
            view.gauge=Image(meter.transform,"Execution gauge",0,0,0,1,Cyan);
            Image(meter.transform,"75 percent threshold",.748f,-.35f,.752f,1.35f,Amber);
            view.score=Label("Score","",.05f,.842f,.66f,.88f,22,White,true);
            Label("Win threshold","75% TO EXECUTE",.66f,.842f,.95f,.88f,15,Amber,true);
            view.combo=Label("Combo","",.05f,.775f,.95f,.842f,38,White,true);
            view.noteField=Area(plate.transform,"Falling note mask",.035f,.115f,.965f,.775f);view.noteField.gameObject.AddComponent<RectMask2D>();
            for(int i=0;i<4;i++)
            {
                int lane=i;float x=.035f+i*.2325f;
                var hit=Image(plate.transform,"Lane "+i,x,.105f,x+.2325f,.775f,new Color(LaneColors[i].r,LaneColors[i].g,LaneColors[i].b,.014f));
                hit.raycastTarget=true;var input=hit.gameObject.AddComponent<RhythmLaneInput>();input.lane=i;view.lanes[i]=hit.rectTransform;
                Image(plate.transform,"Lane divider "+i,x,.105f,x+.0015f,.775f,new Color(.25f,.64f,.76f,.18f));
                view.laneFlashes[i]=Image(hit.transform,"Key pulse",0,0,1,1,Color.clear);
                var receptor=Area(plate.transform,"Receptor "+i,x+.032f,.105f,x+.2005f,.195f);
                var arrow=receptor.gameObject.AddComponent<RhythmArrowGraphic>();arrow.lane=lane;arrow.hollow=true;arrow.color=LaneColors[i];arrow.raycastTarget=false;view.receptors[i]=arrow;
                var burst=Area(plate.transform,"Hit burst "+i,x+.032f,.105f,x+.2005f,.195f).gameObject.AddComponent<RhythmHitGraphic>();
                burst.raycastTarget=false;view.hitEffects[i]=burst;
                Label("Key "+i,new[]{"A / LEFT","S / DOWN","W / UP","D / RIGHT"}[i],x,.058f,x+.2325f,.096f,15,LaneColors[i],true);
            }
            // Notes render over the lane washes; the judgment line remains visible through them.
            view.noteField.SetAsLastSibling();
            Image(plate.transform,"Judgment line",.035f,.1485f,.965f,.1515f,new Color(.64f,.9f,1,.65f));
            view.judgment=Label("Judgment","",.03f,.43f,.97f,.56f,43,Amber,true);
            view.readiness=Label("Countdown and pause","",.02f,.55f,.98f,.70f,48,White,true);
            view.resultDetail=Label("Round summary","",.04f,.27f,.96f,.43f,20,Muted);
            var timeline=Image(plate.transform,"Round duration track",.055f,.03f,.945f,.035f,Line);
            view.progress=Image(timeline.transform,"Round progress",0,0,0,1,Cyan);
            view.footer=Label("Time and tier","",.05f,.005f,.95f,.029f,15,Muted);
            view.resumeRoot=Area(plate.transform,"Pause controls",.09f,.22f,.91f,.30f).gameObject;
            var resume=Plate(view.resumeRoot.transform,"Resume",0,0,1,1,Cyan,10);view.resumeButton=Button(resume,()=>{});
            Text(resume.transform,"Label","RESUME LINK",font,0,0,1,1,22,White,TextAlignmentOptions.Center,true);
            view.resumeRoot.SetActive(false);return view;
        }
    }
}
