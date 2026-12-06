using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace GundamGame.CombatDemo
{
    [DefaultExecutionOrder(-100)]
    public sealed class CombatTestTools : MonoBehaviour
    {
        public bool FreezeEnemies { get; set; }
        public bool InfiniteHP { get; set; }
        public bool InfiniteArmor { get; set; }
        public bool UnlimitedBurst { get; set; }
        public bool KeepEnemiesAlive { get; set; }
        public bool IsOpen => panel && panel.gameObject.activeSelf;
        public RectTransform Panel => panel;

        CombatTestScene scene;
        RectTransform root,panel;
        Button launcher;
        Text state;
        readonly Text[] labels=new Text[5];
        readonly Button[] actions=new Button[5];
        float initialTimeScale;
        float speed=1;
        Font font;
        static readonly Color Cyan=new(.32f,.91f,1), Muted=new(.62f,.72f,.79f);

        public void Initialize(CombatTestScene owner)
        {
            scene=owner;
            initialTimeScale=Time.timeScale;
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var go=new GameObject("Combat Test Developer Tools",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            go.transform.SetParent(transform,false);
            var canvas=go.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=80;
            var scaler=go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);
            scaler.matchWidthOrHeight=1;
            root=Rect("Safe Area",go.transform,0,0,1,1);
            launcher=Button("Developer Tools",root,.60f,.95f,.735f,.987f,"DEV TOOLS  /  F3");
            launcher.onClick.AddListener(()=>SetOpen(!IsOpen));
            panel=Rect("Developer Controls",root,.34f,.365f,.68f,.925f);
            var plate=panel.gameObject.AddComponent<MechaPlateGraphic>();
            plate.edge=Cyan;plate.raycastTarget=true;
            plate.top=new Color(.035f,.09f,.14f,.99f);
            plate.bottom=new Color(.012f,.025f,.045f,.99f);
            Label(panel,"COMBAT LAB / DEVELOPER TOOLS",.05f,.90f,.91f,.98f,24,Cyan);
            var close=Button("Close",panel,.91f,.91f,.98f,.98f,"×");
            close.onClick.AddListener(()=>SetOpen(false));
            string[] captions={"FREEZE ENEMY TURNS","INFINITE PLAYER HP","INFINITE PLAYER ARMOR","UNLIMITED BURST / 5 CELLS","KEEP ENEMIES ALIVE / MIN 1 HP"};
            for(int i=0;i<5;i++)
            {
                int index=i;
                var button=Button("Test Option "+i,panel,.05f,.79f-i*.09f,.95f,.865f-i*.09f,captions[i]);
                labels[i]=button.GetComponentInChildren<Text>();
                button.onClick.AddListener(()=>Toggle(index));
            }
            actions[0]=Button("Fill Burst",panel,.05f,.29f,.485f,.36f,"FILL BURST NOW");
            actions[0].onClick.AddListener(()=>scene.ActivePackage.ChargeBurstForTest());
            actions[1]=Button("Heal Player",panel,.515f,.29f,.95f,.36f,"HEAL PLAYER / ARMOR");
            actions[1].onClick.AddListener(()=>
            {
                if(scene.ActivePackage.Defeat)scene.ReloadCharacter();
                else scene.ActivePackage.player.RestoreVitalsForTest();
            });
            actions[2]=Button("Restore Enemies",panel,.05f,.20f,.485f,.27f,"RESTORE ALL ENEMIES");
            actions[2].onClick.AddListener(()=>
            {
                if(scene.ActivePackage.Victory){scene.ReloadCharacter();return;}
                foreach(var enemy in scene.ActivePackage.Opponents)
                {
                    enemy.ResetFighter();
                    if(enemy.TryGetComponent<EnemyBrain>(out var brain))brain.ResetBrain();
                }
            });
            actions[3]=Button("Reset",panel,.515f,.20f,.95f,.27f,"RESET BATTLE");
            actions[3].onClick.AddListener(()=>scene.ReloadCharacter());
            actions[4]=Button("Speed",panel,.05f,.11f,.95f,.18f,"PLAYBACK / 1×");
            actions[4].onClick.AddListener(()=>
            {
                speed=speed==1?.5f:speed==.5f?.25f:speed==.25f?2:1;
                Time.timeScale=initialTimeScale*speed;
                actions[4].GetComponentInChildren<Text>().text="PLAYBACK / "+speed.ToString("0.##")+"×";
            });
            state=Label(panel,"",.05f,.015f,.95f,.095f,17,Muted);
            panel.gameObject.SetActive(false);
            RefreshLabels();
        }

        public void SetOpen(bool value){if(panel)panel.gameObject.SetActive(value);}

        void Toggle(int index)
        {
            switch(index)
            {
                case 0: FreezeEnemies=!FreezeEnemies;break;
                case 1: InfiniteHP=!InfiniteHP;break;
                case 2: InfiniteArmor=!InfiniteArmor;break;
                case 3: UnlimitedBurst=!UnlimitedBurst;break;
                case 4: KeepEnemiesAlive=!KeepEnemiesAlive;break;
            }
            Apply();
            RefreshLabels();
        }

        void RefreshLabels()
        {
            if(!labels[0])return;
            string[] captions={"FREEZE ENEMY TURNS","INFINITE PLAYER HP","INFINITE PLAYER ARMOR","UNLIMITED BURST / 5 CELLS","KEEP ENEMIES ALIVE / MIN 1 HP"};
            bool[] values={FreezeEnemies,InfiniteHP,InfiniteArmor,UnlimitedBurst,KeepEnemiesAlive};
            for(int i=0;i<5;i++)
            {
                labels[i].text=(values[i]?"[ ON ]   ":"[ OFF ]  ")+captions[i];
                labels[i].color=values[i]?Cyan:Muted;
            }
        }

        void Update()
        {
            if(!scene || !root)return;
            var safe=Screen.safeArea;
            root.anchorMin=new Vector2(safe.xMin/Screen.width,safe.yMin/Screen.height);
            root.anchorMax=new Vector2(safe.xMax/Screen.width,safe.yMax/Screen.height);
            bool cinematic=scene.ActivePackage && scene.ActivePackage.Cinematic;
            root.gameObject.SetActive(!cinematic);
            if(!cinematic && Keyboard.current!=null && Keyboard.current.f3Key.wasPressedThisFrame)SetOpen(!IsOpen);
            Apply();
            if(!IsOpen)return;
            RefreshLabels();
            bool available=scene.ActivePackage && !scene.Loading && !cinematic;
            foreach(var action in actions)action.interactable=available;
            if(available)
            {
                bool idle=scene.ActivePackage.extreme?
                    !scene.ActivePackage.extreme.IsCasting:
                    scene.ActivePackage.unicorn?
                        scene.ActivePackage.unicorn.State==Unicorn.UnicornCombatDemo.Phase.Select:
                        scene.ActivePackage.rouge.Phase==RougeBattleDemo.BattlePhase.PlayerTurn;
                actions[1].interactable=idle;
                actions[2].interactable=idle;
                state.text="SESSION ONLY / OPTIONS PERSIST WHEN SWITCHING UNITS\n1–4 SELECT SKILL · ENTER EXECUTE · RIGHT DRAG ORBIT · WHEEL ZOOM";
            }
        }

        public void Apply()
        {
            if(!scene || !scene.ActivePackage || scene.Loading)return;
            var package=scene.ActivePackage;
            package.SetEnemiesFrozenForTest(FreezeEnemies);
            var player=package.player;
            if(!player)return;
            player.InfiniteHealthForTest=InfiniteHP;
            player.InfiniteArmorForTest=InfiniteArmor;
            foreach(var enemy in package.Opponents)enemy.MinimumHealthForTest=KeepEnemiesAlive?1:0;
            if(UnlimitedBurst)package.ChargeBurstForTest();
        }

        void OnDestroy()
        {
            Time.timeScale=initialTimeScale;
            if(root)Destroy(root.parent.gameObject);
        }

        static RectTransform Rect(string name,Transform parent,float x0,float y0,float x1,float y1)
        {
            var go=new GameObject(name,typeof(RectTransform));
            var rect=go.GetComponent<RectTransform>();rect.SetParent(parent,false);
            rect.anchorMin=new Vector2(x0,y0);rect.anchorMax=new Vector2(x1,y1);
            rect.offsetMin=rect.offsetMax=Vector2.zero;
            return rect;
        }
        Text Label(Transform parent,string text,float x0,float y0,float x1,float y1,int size,Color tint)
        {
            var rect=Rect(text,parent,x0,y0,x1,y1);
            var label=rect.gameObject.AddComponent<Text>();
            label.font=font;label.text=text;label.fontSize=size;label.color=tint;
            label.alignment=TextAnchor.MiddleLeft;label.raycastTarget=false;
            label.resizeTextForBestFit=true;label.resizeTextMinSize=12;label.resizeTextMaxSize=size;
            return label;
        }
        Button Button(string name,Transform parent,float x0,float y0,float x1,float y1,string caption)
        {
            var rect=Rect(name,parent,x0,y0,x1,y1);
            var plate=rect.gameObject.AddComponent<MechaPlateGraphic>();
            plate.edge=new Color(.2f,.38f,.47f);plate.raycastTarget=true;
            var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=plate;
            Label(rect,caption,.04f,.03f,.96f,.97f,20,Muted);
            return button;
        }
    }
}
