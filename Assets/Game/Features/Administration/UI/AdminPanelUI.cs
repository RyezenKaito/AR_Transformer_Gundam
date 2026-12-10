using System;
using GundamLobby;
using GundamGame.CombatDemo;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace GundamGame.Administration
{
    public sealed class AdminPanelUI : MonoBehaviour
    {
        const float CardW=1480f,CardH=900f,PadX=40f,ContentW=1400f,ColGap=24f,ColW=688f,ItemH=64f,RowStride=86f;
        static AdminPanelUI instance;
        public static bool IsOpen=>instance;
        RectTransform card,body;TMP_Text telemetry;TMP_FontAsset font;
        BattleDebugSession battle;string amount="10000",item="xp_chip",unit="Extreme";int tab,row;bool busy,wasPaused,resumed;float oldScale;string message="";
        public static void Open(BattleDebugSession session=null)
        {
            if(!AdminAuthorizationService.IsAdmin||instance||session&&!session.Allowed)return;
            var go=new GameObject("Admin Console",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));instance=go.AddComponent<AdminPanelUI>();instance.battle=session;
            instance.Build();
        }
        void Build()
        {
            font=LocFontResolver.Resolve();var canvas=GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=2400;UiCanvasScalerHelper.Fit16x9(GetComponent<CanvasScaler>());
            var shade=ProgressionUi.Rect("Scrim",transform,0,0,1920,1080).gameObject.AddComponent<Image>();shade.color=new Color(.004f,.012f,.022f,.96f);shade.raycastTarget=true;shade.rectTransform.anchorMin=Vector2.zero;shade.rectTransform.anchorMax=Vector2.one;shade.rectTransform.offsetMin=shade.rectTransform.offsetMax=Vector2.zero;
            card=ProgressionUi.Rect("Admin Card",transform,(1920f-CardW)*.5f,(1080f-CardH)*.5f,CardW,CardH);UiCanvasScalerHelper.CenterOn1080(card);
            body=ProgressionUi.Rect("Controls",card,PadX,209f,ContentW,494f);
            if(battle){wasPaused=battle.Package.IsPaused;oldScale=Time.timeScale;battle.Package.SetPaused(true);Time.timeScale=0;}
            Render();
        }
        void Clear(Transform parent){foreach(Transform child in parent){child.gameObject.SetActive(false);Destroy(child.gameObject);}}
        static void StyleButton(Button b,float minSize=15f,float maxSize=21f)
        {
            var lbl=b.GetComponentInChildren<TMP_Text>();
            if(!lbl)return;
            lbl.alignment=TextAlignmentOptions.Center;
            lbl.enableAutoSizing=true;lbl.fontSizeMin=minSize;lbl.fontSizeMax=maxSize;
            lbl.textWrappingMode=TextWrappingModes.NoWrap;
            lbl.margin=new Vector4(16f,0f,16f,0f);
        }
        void Render()
        {
            foreach(Transform child in card)if(child!=body){child.gameObject.SetActive(false);Destroy(child.gameObject);}Clear(body);row=0;font=LocFontResolver.Resolve(font);
            var bg=ProgressionUi.Shape("Card",card,0,0,CardW,CardH,new Color(.015f,.045f,.07f,.995f),ProgressionUi.Cyan);bg.raycastTarget=true;bg.transform.SetAsFirstSibling();
            var accent=ProgressionUi.Shape("Accent",card,0,0,6,82,ProgressionUi.Cyan,Color.clear);accent.cut=0;
            var heading=ProgressionUi.Text("Heading",Loc.Get(battle?"admin.devTitle":"admin.title"),card,font,PadX,30f,1120f,52f,34f,ProgressionUi.Cyan);heading.alignment=TextAlignmentOptions.MidlineLeft;
            var closeBtn=ProgressionUi.Button("Close",Loc.Get("nav.back"),card,font,CardW-PadX-240f,32f,240f,48f,Close);StyleButton(closeBtn,15f,20f);
            string[] tabs=battle?new[]{"admin.player","admin.enemies","admin.skills","admin.execution"}:new[]{"admin.wallet","admin.inventory","admin.units","admin.progress"};
            const float tabGap=16f;float tabW=(ContentW-tabGap*(tabs.Length-1))/tabs.Length;
            for(int i=0;i<tabs.Length;i++){int selected=i;var tb=ProgressionUi.Button("Tab "+i,Loc.Get(tabs[i]),card,font,PadX+i*(tabW+tabGap),102f,tabW,52f,()=>{tab=selected;Render();},tab==i);StyleButton(tb,15f,21f);}
            var divider=ProgressionUi.Shape("Divider",card,PadX,172f,ContentW,1.5f,new Color(.125f,.50f,.64f,.45f),Color.clear);divider.cut=0;
            if(battle)BattleControls();else LobbyControls();
            var footer=ProgressionUi.Shape("StatusBox",card,PadX,740f,ContentW,120f,new Color(.010f,.030f,.050f,.96f),new Color(.12f,.32f,.42f,.85f));
            telemetry=ProgressionUi.Text("Status",message,footer.transform,font,24f,12f,ContentW-48f,96f,19f,ProgressionUi.Muted);
            telemetry.alignment=TextAlignmentOptions.MidlineLeft;telemetry.enableAutoSizing=false;telemetry.textWrappingMode=TextWrappingModes.Normal;
        }
        Vector2 Position(){int n=row++;return new Vector2((n%2)*(ColW+ColGap),(n/2)*RowStride);}
        void Button(string key,Action action,string suffix="",bool primary=false)
        {
            var p=Position();
            var b=ProgressionUi.Button(key,Loc.Get(key)+suffix,body,font,p.x,p.y,ColW,ItemH,()=>Run(action),primary);
            StyleButton(b,15f,21f);
            b.interactable=!busy;
        }
        void FullButton(string key,Action action,string suffix="",bool primary=false)
        {
            if(row%2!=0)row++;
            float y=(row/2)*RowStride;row+=2;
            var b=ProgressionUi.Button(key,Loc.Get(key)+suffix,body,font,0f,y,ContentW,ItemH,()=>Run(action),primary);
            StyleButton(b,15f,22f);
            b.interactable=!busy;
        }
        void Toggle(string key,bool value,Action action)=>Button(key,action,"  ["+(value?"ON":"OFF")+"]",value);
        void Input(string key,string value,Action<string> changed)
        {
            var p=Position();
            const float labelW=210f;
            var box=ProgressionUi.Shape("Input",body,p.x,p.y,ColW,ItemH,new Color(.016f,.058f,.084f,.98f),ProgressionUi.Cyan);box.raycastTarget=true;
            var lbl=ProgressionUi.Text("Label",Loc.Get(key),box.transform,font,20f,0f,labelW-28f,ItemH,18f,ProgressionUi.Cyan);
            lbl.alignment=TextAlignmentOptions.MidlineLeft;lbl.enableAutoSizing=true;lbl.fontSizeMin=14f;lbl.fontSizeMax=18f;
            var div=ProgressionUi.Shape("Divider",box.transform,labelW,14f,1.5f,ItemH-28f,new Color(.125f,.785f,.965f,.35f),Color.clear);div.cut=0;
            float vpW=ColW-labelW-28f;
            var viewport=ProgressionUi.Rect("Viewport",box.transform,labelW+14f,4f,vpW,ItemH-8f);viewport.gameObject.AddComponent<RectMask2D>();
            var text=ProgressionUi.Text("Value",value,viewport,font,0f,0f,vpW,ItemH-8f,23f,Color.white);
            text.enableAutoSizing=false;text.alignment=TextAlignmentOptions.Center;text.overflowMode=TextOverflowModes.Overflow;
            var input=box.gameObject.AddComponent<TMP_InputField>();input.textViewport=viewport;input.textComponent=(TextMeshProUGUI)text;input.targetGraphic=box;input.characterLimit=64;input.caretColor=ProgressionUi.Cyan;input.selectionColor=new Color(.125f,.785f,.965f,.35f);input.SetTextWithoutNotify(value);input.onValueChanged.AddListener(v=>changed(v));
        }
        void Run(Action action){if(busy)return;try{AdminAuthorizationService.Demand();action();if(instance)Render();}catch(Exception e){message=e.Message;if(instance)Render();}}
        int Amount=>int.TryParse(amount,out var n)?Mathf.Clamp(n,0,1000000):0;
        void Command(string operation,string target,int count)
        {
            busy=true;AdminRuntimeController.RunCommand(AdminDataService.Execute(operation,target,count,(ok,reply)=>{busy=false;message=reply;if(this)Render();}));
        }
        void LobbyControls()
        {
            if(tab==0)
            {
                Input("admin.amount",amount,v=>amount=v);Toggle("admin.free",AdminAuthorizationService.FreePurchase,()=>AdminAuthorizationService.FreePurchase=!AdminAuthorizationService.FreePurchase);
                Button("admin.credits",()=>Command("currency","credits",Amount));Button("admin.crystals",()=>Command("currency","crystals",Amount));
                foreach(int n in new[]{1000,10000,100000}){int value=n;Button("admin.credits",()=>Command("currency","credits",value)," +"+value.ToString("N0"));Button("admin.crystals",()=>Command("currency","crystals",value)," +"+value.ToString("N0"));}
                Button("admin.cores",()=>Command("currency","fCores",Amount));Button("admin.cores",()=>Command("currency","fCores",50)," +50");
            }
            else if(tab==1)
            {Input("admin.item",item,v=>item=v);Input("admin.amount",amount,v=>amount=v);Button("admin.grantItem",()=>Command("item",item,Amount));foreach(var id in new[]{"xp_chip","fcore","assault_module","repair_gel","credit_cache"}){string target=id;Button("admin.grantItem",()=>Command("item",target,50)," // "+target);}}
            else if(tab==2)
            {
                Button("admin.unlock",()=>Command("unlock","",0));Button("admin.unit",()=>{string[] units={"Extreme","Unicorn","StrikeRouge"};unit=units[(Array.IndexOf(units,unit)+1)%units.Length];}," // "+unit);
                Button("admin.levelMax",()=>Command("level",unit,21));Button("admin.levelReset",()=>Command("level",unit,1));
                Input("admin.level",amount,v=>amount=v);Button("admin.setLevel",()=>Command("level",unit,Mathf.Clamp(Amount,1,21)));
                FullButton("admin.equip",()=>{if(!PlayerProgress.OwnsGundam(unit))throw new InvalidOperationException(Loc.Get("admin.unitLocked"));PlayerProgress.SetActiveGundam(unit);PlayerSelectionData.Equip(unit);var d=FindAnyObjectByType<HomeLobbyDashboard>();if(d){d.striker.SyncFromAccount();d.Refresh();}},"",true);
            }
            else
            {
                Button("admin.unlockStages",()=>Command("stages","",0));Button("admin.story",()=>{Close();var d=FindAnyObjectByType<HomeLobbyDashboard>();if(d)d.Battle();});
                var bosses=new System.Collections.Generic.List<int>();
                for(int i=0;i<GundamGame.Story.StoryCampaignCatalog.Stages.Length;i++)if(GundamGame.Story.StoryCampaignCatalog.Stages[i].stageId.StartsWith("CH-"))bosses.Add(i);
                for(int k=0;k<bosses.Count;k++)
                {
                    int index=bosses[k];var plan=GundamGame.Story.StoryCampaignCatalog.Stages[index];
                    Action launch=()=>{Close();SortieSession.Mode=2;SortieSession.IsTutorialTrial=false;SortieSession.OnlineRoomCode="";GundamGame.Story.StoryArenaSession.Launch(index);};
                    string label=" // "+plan.stageId+" "+plan.locationName;
                    if(k==bosses.Count-1&&bosses.Count%2!=0)FullButton("admin.loadBoss",launch,label);else Button("admin.loadBoss",launch,label);
                }
            }
        }
        void BattleControls()
        {
            if(tab==0)
            {
                Toggle("admin.infiniteHP",battle.InfiniteHP,()=>battle.SetFlag("hp",!battle.InfiniteHP));Toggle("admin.infiniteArmor",battle.InfiniteArmor,()=>battle.SetFlag("armor",!battle.InfiniteArmor));
                Toggle("admin.infiniteBurst",battle.InfiniteBurst,()=>battle.SetFlag("burst",!battle.InfiniteBurst));Toggle("admin.noDamage",battle.NoEnemyDamage,()=>battle.SetFlag("damage",!battle.NoEnemyDamage));
                Button("admin.heal",()=>{battle.Touch();battle.Package.HealPlayerFull();});Button("admin.fillBurst",()=>{battle.Touch();battle.Package.FillBurst();});
                Input("admin.hp",amount,v=>amount=v);Button("admin.setHP",()=>battle.PlayerVitals(Amount,Mathf.RoundToInt(battle.Package.player.Armor),battle.Burst));
                for(int i=0;i<3;i++){int value=i;Button("admin.preset"+i,()=>battle.Preset(value));}Button("admin.resetFlags",()=>{battle.Touch();battle.ResetFlags();});
            }
            else if(tab==1)
            {
                Button("admin.enemy",()=>battle.EnemyIndex=(battle.EnemyIndex+1)%battle.Package.Opponents.Length," // "+battle.Enemy.displayName);
                Button("admin.stepEnemy",()=>{Close();battle.StepEnemy();});
                Toggle("admin.freeze",battle.FreezeEnemies,()=>battle.SetFlag("freeze",!battle.FreezeEnemies));Toggle("admin.immortal",battle.EnemiesImmortal,()=>battle.SetFlag("immortal",!battle.EnemiesImmortal));
                foreach(float fraction in new[]{1f,.75f,.5f,.25f,.1f,.01f}){float value=fraction;Button("admin.enemyHP",()=>battle.EnemyHP(value)," // "+Mathf.RoundToInt(value*100)+"%");}
                Button("admin.breakArmor",()=>battle.EnemyArmor(false));Button("admin.restoreArmor",()=>battle.EnemyArmor(true));
            }
            else if(tab==2)
            {
                for(int i=0;i<4;i++){int slot=i;Button("admin.cast",()=>{Close();if(!battle.Cast(slot))Debug.Log(Loc.Get("admin.waitTurn"));}," "+(i+1));}
                for(int i=0;i<4;i++){int slot=i;Button("admin.nextBoss",()=>battle.NextBossSkill(slot)," "+(i+1));}
                foreach(float value in new[]{.25f,.5f,1f,2f}){float speed=value;Button("admin.speed",()=>battle.SetSpeed(speed)," // "+value+"x");}
            }
            else
            {
                Button("admin.executionStart",()=>{Close();battle.StartExecution();});Toggle("admin.diagnostics",battle.Diagnostics,()=>battle.SetFlag("diagnostics",!battle.Diagnostics));
                Button("admin.executionWin",()=>{Close();battle.FinishExecution(true);});Button("admin.executionLose",()=>{Close();battle.FinishExecution(false);});
                Button("admin.restart",()=>{Close();battle.ResetBattle();});Button("admin.resetFlags",()=>{battle.Touch();battle.ResetFlags();});
            }
        }
        void Update()
        {
            if(!AdminAuthorizationService.IsAdmin||battle&&!battle.Allowed){Close();return;}
            if(UnityEngine.InputSystem.Keyboard.current!=null&&UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame){Close();return;}
            if(telemetry)telemetry.text=battle?(Loc.Get("admin.testResult")+"\n"+battle.Package.player.displayName+" // HP "+battle.Package.player.Health+" / ARMOR "+battle.Package.player.Armor+" / BURST "+battle.Burst+"\n"+(battle.Acting?battle.Acting.displayName:"")+" // "+(battle.Enemy?battle.Enemy.displayName+" HP "+battle.Enemy.Health:"")+"\n"+message):(AuthSession.IsOfflineAccount?"LOCAL VAULT":"SERVER ADMIN")+" // "+AuthSession.Username+"\nCREDITS "+PlayerProgress.Credits.ToString("N0")+" / CRYSTALS "+PlayerProgress.Crystals.ToString("N0")+"\n"+message;
        }
        public static void Close(){if(instance){instance.ResumeBeforeClose();Destroy(instance.gameObject);}}
        void ResumeBeforeClose(){if(resumed)return;resumed=true;RestoreBattle();}
        void RestoreBattle()
        {
            if(battle&&battle.Package){battle.Package.SetPaused(wasPaused);Time.timeScale=oldScale;}
        }
        void OnDestroy(){ResumeBeforeClose();if(instance==this)instance=null;}
    }
}
