using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace GundamGame.CombatDemo
{
    public sealed class ExtremeBattleHud : MonoBehaviour
    {
        static readonly Color Cyan=new(.32f,.91f,1), Violet=new(.72f,.45f,1), Amber=new(1,.69f,.24f),
            Muted=new(.62f,.72f,.79f), Border=new(.23f,.34f,.42f), Rose=new(1,.29f,.42f);
        static readonly Color[] Accents={Cyan,Cyan,Violet,Amber};
        static readonly string[] Labels={"EXA PULSE","RESONANCE GUARD","PRISM CROSSFIRE","EXA FULL BURST"};
        static readonly string[] Hints={"SINGLE TARGET / EXA LOCK","SELF / ARMOR + DEF","MAIN + SPLASH / LOCK BREAK","ALL ENEMIES / EXA FINISHER"};
        readonly List<DemoFighter> order=new(5);
        readonly List<RaycastResult> hits=new();
        readonly Image[] artwork=new Image[4];
        readonly Text[] costs=new Text[4], names=new Text[4];
        ExtremeBattle battle;
        MechaBattleHUD view;
        float refreshAt;
        public MechaBattleHUD View => view;

        public static ExtremeBattleHud Create(ExtremeBattle battle,MechaBattleHUD prefab,RougeHudArt art)
        {
            var view=prefab?Instantiate(prefab,battle.transform):MechaBattleHUD.CreateFallback();
            view.transform.SetParent(battle.transform,false);
            view.name="Extreme Mecha HUD";
            view.enabled=false;
            view.art=art;
            var hud=view.gameObject.AddComponent<ExtremeBattleHud>();
            hud.battle=battle;
            hud.view=view;
            hud.Bind();
            return hud;
        }

        void Bind()
        {
            if(!EventSystem.current && !FindAnyObjectByType<EventSystem>())
            {
                var go=new GameObject("Combat EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
                go.transform.SetParent(transform,false);
                go.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            foreach(var label in view.GetComponentsInChildren<Text>(true))
            {
                if(label.text=="STRIKE ROUGE / OOTORI")label.text="EXTREME APPLICATION ON / EXA SYSTEM";
                else if(label.text=="STRIKE ROUGE")label.text="EXTREME GUNDAM";
                else if(label.text=="MBF-02")label.text="EXA / ON";
            }
            var details=ButtonNamed("Character Details");
            Outfit(details.GetComponentInChildren<Image>(true),view.art?view.art.playerPortrait:null);
            details.onClick.AddListener(()=>Toggle(view.statsPanel,view.menuPanel));
            ButtonNamed("System Menu").onClick.AddListener(()=>Toggle(view.menuPanel,view.statsPanel));
            string[] keys={"Reset Battle","Charge Burst","Virtual Arena","Reset Camera"};
            for(int i=0;i<keys.Length;i++)
            {
                var row=(RectTransform)ButtonNamed(keys[i]).transform;
                row.anchorMin=new Vector2(.07f,.69f-i*.18f);
                row.anchorMax=new Vector2(.93f,.82f-i*.18f);
            }
            ButtonNamed("AR Mode").gameObject.SetActive(false);
            ButtonNamed("Place Again").gameObject.SetActive(false);
            Menu("Reset Battle",battle.ResetBattle);
            Menu("Charge Burst",()=>{battle.ChargeForTest();battle.SelectSkill(3);});
            Menu("Virtual Arena",()=>battle.Paused=!battle.Paused);
            Menu("Reset Camera",battle.ResetCamera);
            for(int i=0;i<4;i++)
            {
                int slot=i;
                var button=view.skillButtons[i];
                names[i]=button.transform.Find("Skill Name").GetComponent<Text>();
                names[i].text=Labels[i];
                names[i].resizeTextMinSize=12;
                costs[i]=button.transform.Find("Cost").GetComponentInChildren<Text>(true);
                costs[i].text=battle.Profile.skills[i].burstCost.ToString();
                artwork[i]=button.transform.Find("Artwork").GetComponent<Image>();
                Outfit(artwork[i],view.art?view.art.weaponIcons[i]:null);
                button.onClick.AddListener(()=>battle.SelectSkill(slot));
            }
            for(int i=0;i<view.targetButtons.Length;i++)
            {
                int index=i;
                view.targetButtons[i].onClick.AddListener(()=>battle.SelectTarget(index));
            }
            view.executeButton.onClick.AddListener(()=>battle.ExecuteSelected());
            view.dodgeButton.onClick.AddListener(()=>battle.Defend(false));
            view.parryButton.onClick.AddListener(()=>battle.Defend(true));
            Refresh();
        }

        Button ButtonNamed(string name)=>System.Array.Find(view.GetComponentsInChildren<Button>(true),b=>b.name==name);
        void Menu(string name,System.Action action)=>ButtonNamed(name).onClick.AddListener(()=>
        {
            view.menuPanel.gameObject.SetActive(false);
            action();
        });
        static void Toggle(RectTransform shown,RectTransform hidden)
        {
            hidden.gameObject.SetActive(false);
            shown.gameObject.SetActive(!shown.gameObject.activeSelf);
        }

        public bool BlocksWorldPointer(Vector2 position)
        {
            if(view.WorldSelectionBlocked)return true;
            if(!EventSystem.current)return false;
            hits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=position},hits);
            return hits.Exists(h=>h.gameObject.transform.IsChildOf(transform));
        }

        void LateUpdate()
        {
            bool visible=!battle.Cinematic;
            view.safeRoot.gameObject.SetActive(visible);
            if(!visible)
            {
                view.menuPanel.gameObject.SetActive(false);
                view.statsPanel.gameObject.SetActive(false);
                return;
            }
            if(Time.unscaledTime>=refreshAt)Refresh();
            bool reticle=battle.Target && battle.Target.IsAlive && battle.SelectedSkill!=1 && !battle.Paused;
            if(reticle)
            {
                var point=battle.View.WorldToScreenPoint(battle.Target.AimPoint);
                reticle=point.z>0 && Screen.safeArea.Contains(point);
                if(reticle && RectTransformUtility.ScreenPointToLocalPointInRectangle(view.safeRoot,point,null,out var local))
                    view.targetReticle.anchoredPosition=local;
            }
            view.targetReticle.gameObject.SetActive(reticle);
        }

        void Refresh()
        {
            refreshAt=Time.unscaledTime+.05f;
            view.SetSafeAreaPreview(null);
            var p=battle.Player;
            bool hideTimeline=GundamLobby.SortieSession.IsPvP || GundamLobby.SortieSession.IsChallenge;
            bool pvpLocked=GundamLobby.OnlineBattleSync.IsPvpTurnLocked;
            bool own=battle.Ready && !battle.Paused && !pvpLocked;
            view.phaseText.gameObject.SetActive(!hideTimeline);
            view.phaseText.text=battle.Paused?"PAUSED":!p.IsAlive?"DEFEAT":!battle.Acting?"VICTORY":
                battle.IsCasting?"EXA SYSTEM / EXECUTING":own?"YOUR TURN":"ENEMY ACTION";
            view.phaseText.color=own?Cyan:Amber;
            view.trackingText.text=battle.EnemiesFrozen?"TEST MODE / ENEMIES FROZEN":"VIRTUAL ARENA / SIMULATION";
            view.trackingPanel.gameObject.SetActive(false);
            ButtonNamed("Virtual Arena").GetComponentInChildren<Text>(true).text=battle.Paused?"RESUME BATTLE":"PAUSE BATTLE";
            view.messageText.text=battle.GuardTurns>0?
                battle.Notice+"\nDEF +15% / "+battle.GuardTurns+" TURN(S)":battle.Notice;
            view.healthText.text=$"{p.Health} / {p.maxHealth}";
            view.armorText.text=$"{Mathf.CeilToInt(p.Armor)} / {p.maxArmor}";
            view.burstText.text=$"BURST  {battle.Burst} / 5";
            Fill(view.healthFill,p.Health,p.maxHealth);
            Fill(view.armorFill,p.Armor,p.maxArmor);
            for(int i=0;i<view.burstCells.Length;i++)
            {
                bool lit=i<battle.Burst;
                Tint(view.burstCells[i],lit?new Color(1,.84f,.42f):new Color(.10f,.15f,.19f),
                    lit?new Color(.76f,.31f,.04f):new Color(.035f,.065f,.09f),lit?Amber:Border);
            }
            var target=battle.Target;
            view.targetName.text=target.displayName+(battle.MarkedTarget==target?" / EXA LOCK":"");
            view.targetHealth.text=$"HP  {target.Health} / {target.maxHealth}";
            view.targetArmor.text=target.ArmorBroken?"ARMOR BROKEN":$"ARMOR  {Mathf.CeilToInt(target.Armor)} / {target.maxArmor}";
            Fill(view.targetHealthFill,target.Health,target.maxHealth);
            Fill(view.targetArmorFill,target.Armor,target.maxArmor);
            for(int i=0;i<view.targetButtons.Length;i++)
            {
                bool exists=i<battle.Enemies.Length;
                view.targetButtons[i].gameObject.SetActive(exists);
                if(!exists)continue;
                var enemy=battle.Enemies[i];
                view.targetButtons[i].GetComponentInChildren<Text>().text=enemy.displayName;
                view.targetButtons[i].interactable=own && enemy.IsAlive;
                view.targetButtons[i].GetComponent<MechaPlateGraphic>().TintEdge(enemy==target?Rose:Border);
            }
            RefreshSkills(own);
            if(hideTimeline)
            {
                if(view.turnFrames.Length>0 && view.turnFrames[0] && view.turnFrames[0].transform.parent)
                    view.turnFrames[0].transform.parent.gameObject.SetActive(false);
            }
            else
            {
                battle.PreviewTurns(order,view.turnNames.Length);
                for(int i=0;i<view.turnNames.Length;i++)
                {
                    view.turnFrames[i].gameObject.SetActive(i<order.Count);
                    if(i>=order.Count)continue;
                    var actor=order[i];
                    view.turnNames[i].text=$"{(i==0?"NOW":(i+1).ToString("00"))} / {actor.displayName.ToUpperInvariant()}";
                    view.turnFrames[i].TintEdge(i==0?Cyan:Border);
                    int enemy=System.Array.IndexOf(battle.Enemies,actor);
                    Sprite sprite=null;
                    if(actor.TryGetComponent<EnemyBrain>(out var brain)&&brain.profile.portrait)sprite=brain.profile.portrait;
                    else if(view.art)sprite=actor==p?view.art.playerPortrait:
                        enemy>=0&&enemy<view.art.enemyPortraits.Length?view.art.enemyPortraits[enemy]:null;
                    Outfit(view.turnPortraits[i],sprite);
                }
            }
            if(view.statsPanel.gameObject.activeSelf)
                view.statsText.text=$"HP       {p.Health} / {p.maxHealth}\nARMOR    {p.Armor:0} / {p.maxArmor}\nATTACK   {p.attack}\nDEF      {p.defense}\nSPEED    {p.speed}\nBREAK    {p.breakDamage}\nBURST    {battle.Burst} / 5";
        }

        void RefreshSkills(bool own)
        {
            bool incoming=battle.Incoming;
            bool showActions=!incoming && (!GundamLobby.SortieSession.IsPvP || own);
            view.actionPanel.gameObject.SetActive(showActions);
            view.previewText.enabled=showActions;
            view.defensePanel.gameObject.SetActive(incoming);
            int selected=battle.SelectedSkill, burst=battle.Burst;
            for(int i=0;i<4;i++)
            {
                bool enough=burst>=battle.Profile.skills[i].burstCost, active=i==selected;
                var accent=Accents[i];
                view.skillButtons[i].interactable=own;
                Tint(view.skillFrames[i],active?Color.Lerp(new Color(.105f,.155f,.20f),accent,.18f):new Color(.105f,.155f,.20f),
                    new Color(.024f,.036f,.054f,.99f),active||i==3&&enough?accent:Border);
                costs[i].color=enough?accent:Muted;
                names[i].color=enough?Color.white:Muted;
                artwork[i].color=enough?Color.white:new Color(.61f,.68f,.75f,.63f);
                int missing=battle.Profile.skills[i].burstCost-burst;
                view.skillState[i].text=missing>0?"NEED "+missing+" BURST":i==0?"FREE / RECOVER +1":i==1?"RESTORE ARMOR / DEF UP":i==2?"MAIN + SPLASH":"ALL ENEMIES / READY";
                view.skillState[i].color=enough?accent:Muted;
            }
            view.executeButton.interactable=battle.CanExecute;
            view.executeFrame.TintEdge(battle.CanExecute?Accents[selected]:Border);
            int cost=battle.Profile.skills[selected].burstCost;
            int after=Mathf.Min(5,burst-cost+1+(selected==0?1:0));
            view.previewText.text=burst<cost?$"INSUFFICIENT BURST / {cost-burst} REQUIRED":
                $"{(selected==1?"EXTREME":selected==3?"ALL ENEMIES":battle.Target.displayName)} / {Hints[selected]}   |   BURST {burst} → {after}";
            if(!incoming)return;
            Fill(view.timingFill,battle.IncomingProgress,1);
            bool react=battle.ReactionWindowOpen && !battle.Paused;
            view.timingFill.color=react?Cyan:Amber;
            view.defenseText.text=react?"REACT NOW / DODGE OR PARRY":"INCOMING / WAIT FOR THE CUE";
            view.dodgeText.text=pSpeed()?"DODGE\n100% evade if timed":"DODGE\n50% evade if timed";
            view.parryText.text=battle.Player.defense*1.25f>battle.Acting.attack?"PARRY\nBlock if timed":"PARRY\nTake 50% if timed";
            view.dodgeButton.interactable=view.parryButton.interactable=react;
        }

        bool pSpeed()=>battle.Player.speed>battle.Acting.speed;
        static void Outfit(Image image,Sprite sprite){image.sprite=sprite;image.enabled=sprite;}
        static void Fill(Image image,float value,float max)=>image.rectTransform.anchorMax=new Vector2(Mathf.Clamp01(value/Mathf.Max(1,max)),1);
        static void Tint(MechaPlateGraphic plate,Color top,Color bottom,Color edge)
        {
            if(plate.top==top&&plate.bottom==bottom&&plate.edge==edge)return;
            plate.top=top;plate.bottom=bottom;plate.edge=edge;plate.SetVerticesDirty();
        }
    }
}
