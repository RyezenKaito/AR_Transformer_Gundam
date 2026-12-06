using System;
using GundamGame.CombatDemo;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static GundamGame.Story.StoryHudUi;

namespace GundamGame.Combat.Rhythm
{
    public sealed class ExecutionEncounterHud : MonoBehaviour
    {
        public bool UnlimitedHP,FullBurst,FreezeBoss,Autoplay;
        public Transform CanvasRoot {get;private set;}
        public ExecutionFinisherSequence Sequence {get;private set;}
        CharacterBattlePackage package;
        DemoFighter boss;
        Func<string> status,decision;
        Action restore,prepare;
        TMP_Text phase,vitals,debug,qa;
        Image hp,armor;
        GameObject header,tools;
        TMP_FontAsset font;
        public void Initialize(CharacterBattlePackage battle,DemoFighter enemy,string name,
            Func<string> phaseName,Func<string> telemetry,Action restoreBoss,Action prepareBoss)
        {
            package=battle;boss=enemy;status=phaseName;decision=telemetry;restore=restoreBoss;prepare=prepareBoss;
            font=Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            var root=new GameObject("Execution encounter HUD",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            root.transform.SetParent(transform,false);CanvasRoot=root.transform;
            var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=220;
            var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            var title=Plate(root.transform,"Boss status",.24f,.84f,.73f,.975f,Amber);header=title.gameObject;
            Text(title.transform,"Name",name,font,.035f,.60f,.73f,.95f,24,White,bold:true);
            phase=Text(title.transform,"Phase","",font,.72f,.60f,.96f,.95f,20,Amber,TextAlignmentOptions.MidlineRight,true);
            hp=Meter(title.transform,"HP",.035f,.39f,.965f,.53f,Red);
            armor=Meter(title.transform,"Armor",.035f,.15f,.965f,.25f,Cyan);
            vitals=Text(title.transform,"Values","",font,.035f,.015f,.96f,.14f,16,White);
        }
        public void Attach(ExecutionFinisherSequence sequence)
        {
            Sequence=sequence;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            tools=Area(CanvasRoot,"Developer Tools",.745f,.30f,.99f,.83f).gameObject;
            var panel=Plate(tools.transform,"Tools",0,0,1,1,Cyan);panel.raycastTarget=true;
            Text(panel.transform,"Title","RHYTHM LAB // F8",font,.04f,.92f,.96f,.99f,22,Cyan,bold:true);
            string[] labels={"UNLIMITED HP","FULL BURST","FREEZE BOSS","SET BOSS 45% HP / 0 ARMOR","RESTORE BOSS","AUTOPLAY [QA ONLY]","FORCE WIN [QA]","FORCE FAIL [QA]"};
            Action[] actions={()=>UnlimitedHP=!UnlimitedHP,()=>FullBurst=!FullBurst,()=>FreezeBoss=!FreezeBoss,
                ()=>{if(!Sequence.Active)prepare();},()=>{if(!Sequence.Active)restore();},()=>Autoplay=!Autoplay,
                ()=>{if(Sequence.Active)Sequence.Finish(true);},()=>{if(Sequence.Active)Sequence.Finish(false);}};
            for(int i=0;i<labels.Length;i++)
            {float y=.9f-i*.078f;var plate=Plate(panel.transform,labels[i],.04f,y-.062f,.96f,y,Line,7);Button(plate,actions[i]);Text(plate.transform,"Label",labels[i],font,.03f,0,.97f,1,17,White,TextAlignmentOptions.Center);}
            debug=Text(panel.transform,"Telemetry","",font,.04f,.01f,.96f,.26f,14,Muted);debug.textWrappingMode=TextWrappingModes.Normal;
            qa=Text(CanvasRoot,"Autoplay watermark","QA AUTOPLAY // NOT A PLAYER RESULT",font,.70f,.87f,.99f,.93f,18,Amber,TextAlignmentOptions.MidlineRight,true);
            qa.gameObject.SetActive(false);tools.SetActive(false);
#endif
        }
        void Update()
        {
            if(!boss||!package)return;
            Fill(hp,boss.Health/(float)Mathf.Max(1,boss.maxHealth));Fill(armor,boss.Armor/Mathf.Max(1,boss.maxArmor));
            vitals.text=$"HP {boss.Health:N0} / {boss.maxHealth:N0}    ARMOR {boss.Armor:N0} / {boss.maxArmor:N0}";
            phase.text=status();header.SetActive(!Sequence||!Sequence.Active);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var key=Keyboard.current;if(key!=null&&key.f8Key.wasPressedThisFrame)tools.SetActive(!tools.activeSelf);
            package.player.InfiniteHealthForTest=UnlimitedHP;
            if(FullBurst&&(!Sequence||!Sequence.Active))package.ChargeBurstForTest();
            package.SetEnemiesFrozenForTest(FreezeBoss);
            qa.gameObject.SetActive(Autoplay&&Sequence&&Sequence.Active);
            if(Autoplay&&Sequence&&Sequence.Running&&!Sequence.Rhythm.Suspended)
            {
                var round=Sequence.Round;double now=Sequence.Rhythm.Elapsed;
                for(int i=0;i<round.Chart.Notes.Length;i++)
                    if(round.States[i]==RhythmNoteState.Pending&&now>=round.Chart.Notes[i].TargetTime-.012)
                        Sequence.Rhythm.PressLane(round.Chart.Notes[i].Lane);
            }
            if(debug)debug.text=$"{decision()}\nHP {UnlimitedHP} / BURST {FullBurst} / FREEZE {FreezeBoss}"+
                (Sequence&&Sequence.Active?$"\nSCORE {Sequence.Round.Score} / {Sequence.Round.MaximumScore}\nT {Sequence.Rhythm.Elapsed:0.000}s / SEED {Sequence.Round.Chart.Seed}":"");
#endif
        }
    }
}
