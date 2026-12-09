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
            card=ProgressionUi.Rect("Admin Card",transform,200,65,1520,950);body=ProgressionUi.Rect("Controls",card,30,170,1460,650);
            if(battle){wasPaused=battle.Package.IsPaused;oldScale=Time.timeScale;battle.Package.SetPaused(true);Time.timeScale=0;if(battle.Package.ExecutionActive){var clash=FindAnyObjectByType<GundamGame.Challenge.ExecutionClashController>();if(clash&&clash.Rhythm)clash.Rhythm.Suspend();}}
            Render();
        }
        void Clear(Transform parent){foreach(Transform child in parent){child.gameObject.SetActive(false);Destroy(child.gameObject);}}
        void Render()
        {
            foreach(Transform child in card)if(child!=body){child.gameObject.SetActive(false);Destroy(child.gameObject);}Clear(body);row=0;font=LocFontResolver.Resolve(font);
            ProgressionUi.Shape("Card",card,0,0,1520,950,new Color(.015f,.045f,.07f),ProgressionUi.Cyan).transform.SetAsFirstSibling();
            ProgressionUi.Text("Heading",Loc.Get(battle?"admin.devTitle":"admin.title"),card,font,30,18,1100,60,34,ProgressionUi.Cyan);
            ProgressionUi.Button("Close",Loc.Get("nav.back"),card,font,1250,25,240,50,Close);
            string[] tabs=battle?new[]{"admin.player","admin.enemies","admin.skills","admin.execution"}:new[]{"admin.wallet","admin.inventory","admin.units","admin.progress"};
            for(int i=0;i<tabs.Length;i++){int selected=i;ProgressionUi.Button("Tab "+i,Loc.Get(tabs[i]),card,font,30+i*365,95,350,55,()=>{tab=selected;Render();},tab==i);}
            if(battle)BattleControls();else LobbyControls();
            telemetry=ProgressionUi.Text("Status",message,card,font,30,830,1460,100,21,ProgressionUi.Muted);telemetry.textWrappingMode=TextWrappingModes.Normal;
        }
        Vector2 Position(){int n=row++;return new Vector2((n%2)*740,(n/2)*85);}
        void Button(string key,Action action,string suffix=""){var p=Position();var b=ProgressionUi.Button(key,Loc.Get(key)+suffix,body,font,p.x,p.y,710,64,()=>Run(action));b.interactable=!busy;}
        void Toggle(string key,bool value,Action action)=>Button(key,action,"  ["+(value?"ON":"OFF")+"]");
        void Input(string key,string value,Action<string> changed)
        {
            var p=Position();ProgressionUi.Text("Label",Loc.Get(key),body,font,p.x,p.y,710,25,20,ProgressionUi.Muted);
            var box=ProgressionUi.Shape("Input",body,p.x,p.y+28,710,42,new Color(.02f,.08f,.1f),ProgressionUi.Cyan);box.raycastTarget=true;
            var text=ProgressionUi.Text("Value",value,box.transform,font,12,0,685,42,23,Color.white);var input=box.gameObject.AddComponent<TMP_InputField>();input.textViewport=box.rectTransform;input.textComponent=(TextMeshProUGUI)text;input.targetGraphic=box;input.characterLimit=64;input.SetTextWithoutNotify(value);input.onValueChanged.AddListener(value=>changed(value));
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
                Button("admin.cores",()=>Command("currency","fCores",Amount));
            }
            else if(tab==1)
            {Input("admin.item",item,v=>item=v);Input("admin.amount",amount,v=>amount=v);Button("admin.grantItem",()=>Command("item",item,Amount));foreach(var id in new[]{"xp_chip","fcore","assault_module","repair_gel","credit_cache"}){string target=id;Button("admin.grantItem",()=>Command("item",target,50)," // "+target);}}
            else if(tab==2)
            {
                Button("admin.unlock",()=>Command("unlock","",0));Button("admin.unit",()=>{string[] units={"Extreme","Unicorn","StrikeRouge"};unit=units[(Array.IndexOf(units,unit)+1)%units.Length];}," // "+unit);
                Button("admin.levelMax",()=>Command("level",unit,21));Button("admin.levelReset",()=>Command("level",unit,1));
                Input("admin.level",amount,v=>amount=v);Button("admin.setLevel",()=>Command("level",unit,Mathf.Clamp(Amount,1,21)));
                Button("admin.equip",()=>{if(!PlayerProgress.OwnsGundam(unit))throw new InvalidOperationException(Loc.Get("admin.unitLocked"));PlayerProgress.SetActiveGundam(unit);PlayerSelectionData.Equip(unit);var d=FindAnyObjectByType<HomeLobbyDashboard>();if(d){d.striker.SyncFromAccount();d.Refresh();}});
            }
            else
            {Button("admin.unlockStages",()=>Command("stages","",0));Button("admin.story",()=>{Close();var d=FindAnyObjectByType<HomeLobbyDashboard>();if(d)d.Battle();});foreach(var plan in GundamGame.Story.StoryCampaignCatalog.Stages){if(!plan.stageId.StartsWith("CH-"))continue;int index=Array.IndexOf(GundamGame.Story.StoryCampaignCatalog.Stages,plan);Button("admin.loadBoss",()=>{Close();SortieSession.Mode=2;SortieSession.IsTutorialTrial=false;SortieSession.OnlineRoomCode="";GundamGame.Story.StoryArenaSession.Launch(index);}," // "+plan.stageId+" "+plan.locationName);}}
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
                Toggle("admin.freeze",battle.FreezeEnemies,()=>battle.SetFlag("freeze",!battle.FreezeEnemies));Toggle("admin.immortal",battle.EnemiesImmortal,()=>battle.SetFlag("immortal",!battle.EnemiesImmortal));
                Button("admin.stepEnemy",()=>{Close();battle.StepEnemy();});
                foreach(float fraction in new[]{1f,.75f,.5f,.25f,.01f}){float value=fraction;Button("admin.enemyHP",()=>battle.EnemyHP(value)," // "+Mathf.RoundToInt(value*100)+"%");}
                Button("admin.breakArmor",()=>battle.EnemyArmor(false));Button("admin.restoreArmor",()=>battle.EnemyArmor(true));
            }
            else if(tab==2)
            {
                for(int i=0;i<4;i++){int slot=i;Button("admin.cast",()=>{Close();if(!battle.Cast(slot))Debug.Log(Loc.Get("admin.waitTurn"));}," "+(i+1));}
                for(int i=0;i<4;i++){int slot=i;Button("admin.nextBoss",()=>battle.NextBossSkill(slot)," "+(i+1));}
                foreach(float value in new[]{.25f,.5f,1f,2f}){float speed=value;Button("admin.speed",()=>battle.SetSpeed(speed)," // "+value+"x");}
            }
            else
            {Button("admin.executionStart",()=>{Close();battle.StartExecution();});Button("admin.executionWin",()=>{Close();battle.FinishExecution(true);});Button("admin.executionLose",()=>{Close();battle.FinishExecution(false);});Toggle("admin.diagnostics",battle.Diagnostics,()=>battle.SetFlag("diagnostics",!battle.Diagnostics));Button("admin.restart",()=>{Close();battle.ResetBattle();});Button("admin.resetFlags",()=>{battle.Touch();battle.ResetFlags();});}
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
            if(battle&&battle.Package){battle.Package.SetPaused(wasPaused);Time.timeScale=oldScale;var clash=FindAnyObjectByType<GundamGame.Challenge.ExecutionClashController>();if(clash&&clash.Running&&clash.Rhythm&&clash.Rhythm.Suspended)clash.Rhythm.Resume();}
        }
        void OnDestroy(){ResumeBeforeClose();if(instance==this)instance=null;}
    }
}
