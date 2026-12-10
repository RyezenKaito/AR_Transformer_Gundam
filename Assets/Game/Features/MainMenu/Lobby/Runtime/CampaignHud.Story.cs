using System;
using System.Linq;
using GundamGame.CombatDemo;
using GundamGame.Story;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GundamLobby
{
    internal sealed partial class CampaignHud
    {
        static readonly Color Midnight = new(.014f, .029f, .061f);
        static readonly Color DrawerGlass = new(.024f, .060f, .11f, .96f);
        static readonly Color MissionGlass = new(.023f, .054f, .10f, .98f);
        static readonly Color SelectedStageFill = new(.70f, .94f, .99f);
        static readonly Color SelectedStageInk = new(.027f, .098f, .146f);
        static readonly Color ClearedGreen = new(.45f, .96f, .74f);

        readonly StageItem[] stageItems = new StageItem[StoryCampaignCatalog.MaxDrawerStages];
        ChapterCard[] chapterCards = Array.Empty<ChapterCard>();
        RectTransform storySafeArea, drawer, briefing;
        CanvasGroup mapInput, drawerLayer;
        ScrollRect chapterScroll;
        Image drawerShade, missionImage, enemyPortrait;
        AspectRatioFitter enemyPortraitAspect;
        TMP_Text drawerBackLabel, drawerChapterHeading, lockedNotice, missionName, missionBrief, enemyIntel, selectedName, selectedStats;
        Button deploy;
        float lockedNoticeUntil = 0f;

        void BuildStoryCampaign(RectTransform root, Sprite backdrop, GameObject rosterCanvas,
            StoryChapterPlan[] chapters, StoryStage[] stages, Action back, Action<int> openChapter,
            Action<int> selectStage, Action deployStage)
        {
            ImageBox("Deep space base",root,0,0,1,1,Midnight);
            if(backdrop)
                Banner("Deep Space Tactical Map",root,backdrop,0,0,1,1);
            Gradient(Area("Space vignette",root,0,0,1,1),new Color(.007f,.018f,.052f,.29f),new Color(.008f,.021f,.046f,.12f));
            storySafeArea=Area("Story safe area",root,0,0,1,1);
            BuildChapterMap(storySafeArea,chapters,stages,openChapter);

            drawerLayer=Area("Chapter missions overlay",storySafeArea,0,0,1,1).gameObject.AddComponent<CanvasGroup>();
            drawerShade=ImageBox("Dimmed chapter map",drawerLayer.transform,0,0,1,1,new Color(.012f,.025f,.055f,.63f));
            drawerShade.raycastTarget=true;
            BuildStageDrawer(drawerLayer.transform,back,selectStage);
            BuildMissionCard(drawerLayer.transform,deployStage);
            FinishDrawerTransition(false);
            Header(storySafeArea,rosterCanvas,"STORY CAMPAIGN // OPERATION LOG",back);
        }

        void BuildChapterMap(RectTransform parent, StoryChapterPlan[] chapters, StoryStage[] stages, Action<int> openChapter)
        {
            var map=Area("Campaign node map",parent,0,0,1,.926f);
            mapInput=map.gameObject.AddComponent<CanvasGroup>();
            var heading=ChapterHeading("TUYẾN CHIẾN DỊCH",map,.044f,.848f,.64f,.974f,50,White);
            heading.font=font;
            ImageBox("Campaign heading accent",map,.045f,.835f,.094f,.839f,Cyan);

            chapterScroll=Area("Chapter route scroll",map,0,.212f,1,.825f).gameObject.AddComponent<ScrollRect>();
            chapterScroll.horizontal=true;
            chapterScroll.vertical=false;
            chapterScroll.movementType=ScrollRect.MovementType.Clamped;
            chapterScroll.viewport=Area("Chapter route viewport",chapterScroll.transform,0,0,1,1);
            chapterScroll.viewport.gameObject.AddComponent<RectMask2D>();
            ImageBox("Chapter drag surface",chapterScroll.viewport,0,0,1,1,Color.clear).raycastTarget=true;
            chapterScroll.content=Area("Connected chapter nodes",chapterScroll.viewport,0,0,1.02f,1);
            chapterScroll.content.pivot=new Vector2(0,.5f);

            var route=chapterScroll.content;
            ImageBox("Route glow outer",route,.012f,.474f,.988f,.524f,new Color(.11f,.75f,1,.07f));
            ImageBox("Route glow inner",route,.012f,.487f,.988f,.512f,new Color(.24f,.82f,1,.23f));
            ImageBox("Energy route",route,.012f,.498f,.988f,.503f,new Color(.38f,.91f,1,.91f));
            foreach(float gap in new[] { .330f, .655f })
            {
                var node=Panel(Area("Route junction",route,gap-.009f,.473f,gap+.009f,.528f),Midnight,Cyan,0);
                node.GetComponent<LobbyShape>().geometry=LobbyShape.Geometry.Diamond;
            }

            float[] lefts={.030f,.355f,.680f};
            float cardWidth=.275f;
            int count=Mathf.Min(chapters.Length,lefts.Length);
            chapterCards=new ChapterCard[count];
            for(int i=0;i<count;i++)
            {
                int chapterIndex=i;
                var chapter=chapters[i];
                var preview=chapter.firstStageIndex<stages.Length?stages[chapter.firstStageIndex].thumbnail:null;
                chapterCards[i]=BuildPlayableChapterCard(route,lefts[i],lefts[i]+cardWidth,chapter,preview,()=>openChapter(chapterIndex));
            }

            var track=Panel(Area("Chapter scroll track",map,.043f,.177f,.237f,.193f),Midnight,Line,3);
            track.GetComponent<LobbyShape>().raycastTarget=true;
            var sliding=Area("Sliding area",track,.016f,.17f,.984f,.83f);
            var handle=ImageBox("Chapter scroll handle",sliding,0,0,1,1,Cyan);
            handle.raycastTarget=true;
            var scrollbar=track.gameObject.AddComponent<Scrollbar>();
            scrollbar.targetGraphic=handle;
            scrollbar.handleRect=handle.rectTransform;
            chapterScroll.horizontalScrollbar=scrollbar;
            lockedNotice=Label("",map,.32f,.103f,.68f,.164f,26,Amber,TextAlignmentOptions.Center);
            lockedNotice.gameObject.SetActive(false);
        }

        ChapterCard BuildPlayableChapterCard(Transform parent,float left,float right,StoryChapterPlan chapter,Sprite preview,Action onClick)
        {
            var button=MakeButton("",parent,left,.112f,right,.956f,onClick,28,true);
            button.name=chapter.title;
            var card=button.transform;
            var surface=(LobbyShape)button.targetGraphic;
            surface.cut=23;
            surface.color=new Color(.028f,.112f,.193f,.99f);
            Panel(Area("Active chapter illuminated edge",card,-.010f,-.012f,1.010f,1.012f),Color.clear,
                new Color(.22f,.79f,1,.24f),26).GetComponent<LobbyShape>().thickness=7;
            Banner(chapter.title+" preview",card,preview,.037f,.317f,.963f,.948f);
            Gradient(Area("Chapter image fade",card,.037f,.317f,.963f,.651f),Color.clear,new Color(.021f,.048f,.084f,.98f));
            var badgePlate=Panel(Area("Chapter status badge",card,.061f,.799f,.48f,.909f),Midnight,Cyan,7);
            var badgeText=ChapterHeading("SẴN SÀNG",badgePlate,.061f,0,.939f,1,20,Cyan,TextAlignmentOptions.Center);
            ChapterHeading(chapter.title,card,.070f,.329f,.936f,.515f,54,White);
            var subtitle=Label(chapter.subtitle,card,.070f,.154f,.925f,.307f,23,White);
            subtitle.fontSizeMin=13;
            var progressText=Label("0/2 MÀN",card,.070f,.055f,.50f,.143f,22,Cyan);
            var progressTrack=ImageBox("Chapter progress track",card,.543f,.096f,.924f,.110f,Line);
            var progressFill=ImageBox("Completed stage proportion",progressTrack.transform,0,0,0,1,Cyan).rectTransform;
            return new ChapterCard(button,badgePlate.GetComponent<LobbyShape>(),badgeText,progressText,progressFill);
        }

        void BuildStageDrawer(Transform parent, Action back, Action<int> selectStage)
        {
            drawer=Panel(Area("Left Stage Drawer",parent,0,0,.40f,.926f),DrawerGlass,Line,25);
            ImageBox("Drawer edge",drawer,.996f,.02f,1,.979f,new Color(.36f,.88f,1,.54f));
            var backBtn=MakeButton("<- CHIẾN ĐẤU",drawer,.055f,.892f,.420f,.962f,back,24,false);
            drawerBackLabel=backBtn.GetComponentInChildren<TMP_Text>();
            drawerChapterHeading=ChapterHeading("ĐẠI LỘ THÀNH PHỐ",drawer,.055f,.778f,.940f,.882f,48,White);
            ImageBox("Drawer heading divider",drawer,.055f,.762f,.940f,.764f,Line);

            for(int i=0;i<stageItems.Length;i++)
            {
                int index=i;
                float top=.738f-i*.142f;
                var button=MakeButton("",drawer,.055f,top-.124f,.940f,top,()=>selectStage(index),22,false);
                button.name="Level_"+(i+1);
                var row=button.transform;
                var tile=Panel(Area("Combat icon field",row,.030f,.18f,.145f,.82f),new Color(.12f,.27f,.38f,.55f),Line,8);
                var icon=Panel(Area("Combat icon",tile,.10f,.10f,.90f,.90f),Cyan,Color.clear,0).GetComponent<LobbyShape>();
                icon.geometry=LobbyShape.Geometry.Crosshair;
                icon.thickness=2.6f;
                var marker=ChapterHeading("",row,.180f,.57f,.76f,.90f,19,Cyan);
                var name=ChapterHeading("",row,.180f,.14f,.960f,.58f,28,White);
                var status=ChapterHeading("",row,.760f,.57f,.960f,.90f,19,Cyan,TextAlignmentOptions.MidlineRight);
                stageItems[i]=new StageItem(button,tile.GetComponent<LobbyShape>(),icon,marker,name,status);
            }
        }

        TMP_Text rewardText, inviteText;
        Button inviteButton;
        string currentStageId = "1-1";
        Action deployCallback;
        void BuildMissionCard(Transform parent,Action deployStage)
        {
            deployCallback=deployStage;
            briefing=Panel(Area("Right Mission Briefing",parent,.550f,.035f,.971f,.899f),MissionGlass,Line,27);
            ImageBox("Briefing top accent",briefing,.035f,.991f,.241f,.995f,Cyan);
            missionImage=Banner("Map preview",briefing,null,.032f,.635f,.968f,.964f);
            Gradient(Area("Mission photo shade",briefing,.032f,.635f,.968f,.830f),Color.clear,new Color(.007f,.018f,.038f,.98f));
            missionName=ChapterHeading("",briefing,.063f,.648f,.939f,.758f,42,White);
            missionBrief=Label("",briefing,.064f,.553f,.940f,.626f,23,White);
            ChapterHeading("THÔNG TIN ĐỊCH",briefing,.064f,.504f,.938f,.551f,21,Amber);
            var portraitFrame=Panel(Area("Enemy portrait plate",briefing,.064f,.400f,.170f,.503f),Midnight,Line,8);
            enemyPortrait=Banner("Enemy portrait",portraitFrame,null,.055f,.055f,.945f,.945f);
            enemyPortraitAspect=enemyPortrait.GetComponent<AspectRatioFitter>();
            enemyIntel=Label("",briefing,.190f,.400f,.936f,.502f,24,White);
            ImageBox("Briefing intel divider",briefing,.064f,.381f,.936f,.383f,Line);
            ChapterHeading("GUNDAM ĐÃ CHỌN",briefing,.064f,.333f,.938f,.373f,20,Cyan);
            selectedName=ChapterHeading("",briefing,.064f,.276f,.938f,.334f,29,White);
            selectedStats=Label("",briefing,.064f,.226f,.938f,.273f,22,Soft);
            var reward=Panel(Area("Rewards placeholder",briefing,.064f,.139f,.937f,.215f),Midnight,Line,7);
            rewardText=ChapterHeading("PHẦN THƯỞNG CHIẾN THẮNG",reward,.036f,.10f,.963f,.90f,19,Cyan);
            inviteButton=MakeButton("+ MỜI BẠN BÈ",briefing,.064f,.033f,.485f,.118f,OpenOnlineInvite,22,false);
            inviteText=inviteButton.GetComponentInChildren<TMP_Text>();
            var inviteShape=(LobbyShape)inviteButton.targetGraphic;
            inviteShape.color=new Color(.03f,.15f,.22f,.98f);
            inviteShape.border=Cyan;
            inviteShape.SetVerticesDirty();
            deploy=MakeButton("XUẤT KÍCH",briefing,.508f,.033f,.937f,.118f,deployStage,30,true);
            OnlineSquadPanel.SquadChanged+=RefreshInviteLabel;
            RefreshInviteLabel();
        }
        void OpenOnlineInvite()
        {
            var dash=UnityEngine.Object.FindFirstObjectByType<HomeLobbyDashboard>(FindObjectsInactive.Include);
            string protoMode=SortieSession.IsChallenge?"CHALLENGE":(SortieSession.IsPvP?"PVP ARENA":"CAMPAIGN");
            int maxP=protoMode=="PVP ARENA"?2:4;
            OnlineSquadPanel.For(dash).Open(protoMode,currentStageId,deployCallback,maxP);
        }
        public void RefreshInviteLabel()
        {
            if(!inviteText)return;
            string code=OnlineSquadPanel.ActiveRoomCode;
            int count=OnlineSquadPanel.ActivePlayerCount;
            inviteText.text=string.IsNullOrEmpty(code)
                ? "+ MỜI BẠN BÈ"
                : $"ĐỘI  {count}/4  [{code}]";
        }

        internal static bool StoryStageUnlocked(string stageId)
        {
            if (GundamGame.Administration.AdminAuthorizationService.IsAdmin) return true;
            if (string.IsNullOrWhiteSpace(stageId)) return false;
            string clean = stageId.Trim().ToUpperInvariant();
            if (clean.StartsWith("CH-")) return true;
            var parts = clean.Split('-');
            if (parts.Length != 2 || !int.TryParse(parts[0], out int chapter) || !int.TryParse(parts[1], out int level))
                return false;
            if (chapter < 1 || chapter > StoryCampaignCatalog.MapsCount || level < 1 || level > StoryCampaignCatalog.LevelsPerMap)
                return false;
            bool ch1Credit = PlayerProgress.HasTutorialFlag("story_chapter1_credit") ||
                (PlayerProgress.TutorialStatus == 2 &&
                 PlayerProgress.HasTutorialFlag("done_battle") &&
                 PlayerProgress.HasTutorialFlag("done_shop") &&
                 PlayerProgress.HasTutorialFlag("done_equip"));
            for (int c = 1; c <= chapter; c++)
            {
                int limit = c == chapter ? level - 1 : StoryCampaignCatalog.LevelsPerMap;
                for (int s = 1; s <= limit; s++)
                {
                    if (c == 1 && ch1Credit) continue;
                    if (!PlayerProgress.IsStageCleared(c + "-" + s)) return false;
                }
            }
            return true;
        }

        internal static string StoryLockedMessage(string stageId)
        {
            bool vi = VietnameseLocalizer.IsVietnamese;
            var parts = (stageId ?? "").Trim().Split('-');
            if (parts.Length == 2 && int.TryParse(parts[0], out int c) && int.TryParse(parts[1], out int s))
            {
                string prev = s > 1 ? $"{c}-{s - 1}" : $"{Mathf.Max(1, c - 1)}-{StoryCampaignCatalog.LevelsPerMap}";
                return vi
                    ? $"Màn {stageId} đang bị khóa — hãy vượt qua màn {prev} trước khi xuất kích!"
                    : $"Stage {stageId} is locked — clear stage {prev} first!";
            }
            return vi
                ? "Màn Chiến dịch này đang bị khóa — hãy hoàn thành các màn trước trước!"
                : "This Campaign stage is locked — clear previous stages first!";
        }

        public void SetAllChapterProgress(StoryChapterPlan[] chapters, StoryStage[] stages)
        {
            for(int c=0;c<chapterCards.Length && c<chapters.Length;c++)
            {
                var chapter=chapters[c];
                int cleared=0;
                int total=Mathf.Max(1,chapter.stageCount);
                for(int s=0;s<chapter.stageCount;s++)
                {
                    int idx=chapter.firstStageIndex+s;
                    if(idx<stages.Length && stages[idx] && stages[idx].Cleared)cleared++;
                }
                string firstId = chapter.firstStageIndex < stages.Length && stages[chapter.firstStageIndex] ? stages[chapter.firstStageIndex].stageId : (c + 1) + "-1";
                bool chapterLocked = cleared == 0 && !StoryStageUnlocked(firstId);
                chapterCards[c].SetProgress(cleared,total,chapterLocked);
            }
        }

        public void BindChapterDrawer(StoryChapterPlan chapter, StoryStage[] allStages, bool directFromBattle = false)
        {
            drawerChapterHeading.text=chapter.title;
            if(drawerBackLabel)drawerBackLabel.text=directFromBattle?"<- CHIẾN ĐẤU":"<- CÁC CHƯƠNG";
            int count = Mathf.Clamp(chapter.stageCount, 1, stageItems.Length);
            bool sixRows = count >= 6;
            float topStart = sixRows ? .742f : .738f;
            float stride = sixRows ? .119f : .142f;
            float height = sixRows ? .106f : .124f;

            for(int i=0;i<stageItems.Length;i++)
            {
                int idx=chapter.firstStageIndex+i;
                bool valid=i<count && idx<allStages.Length && allStages[idx];
                stageItems[i].Button.gameObject.SetActive(valid);
                if(valid)
                {
                    var rt = (RectTransform)stageItems[i].Button.transform;
                    float top = topStart - i * stride;
                    rt.anchorMin = new Vector2(.055f, top - height);
                    rt.anchorMax = new Vector2(.940f, top);
                    rt.offsetMin = rt.offsetMax = Vector2.zero;

                    var plan=idx<StoryCampaignCatalog.Stages.Length?StoryCampaignCatalog.Stages[idx]:null;
                    stageItems[i].Bind(i,allStages[idx],plan);
                }
            }
        }

        public void BeginDrawerTransition()
        {
            chapterScroll.StopMovement();
            lockedNotice.gameObject.SetActive(false);
            mapInput.interactable=mapInput.blocksRaycasts=false;
            drawerLayer.gameObject.SetActive(true);
        }

        public void SetDrawerProgress(float progress)
        {
            drawerLayer.alpha=progress;
            float distance=storySafeArea.rect.width*.26f*(1-progress);
            drawer.anchoredPosition=new Vector2(-distance,0);
            briefing.anchoredPosition=new Vector2(distance,0);
        }

        public void FinishDrawerTransition(bool open)
        {
            SetDrawerProgress(open?1:0);
            drawerLayer.gameObject.SetActive(open);
            mapInput.interactable=mapInput.blocksRaycasts=!open;
        }

        public void ShowDeployError(string message){missionBrief.text=message;ShowChallengeError(message);}

        public void ShowMission(StoryStage stage,int index,CharacterCombatProfile profile)
        {
            currentStageId=stage.stageId;
            RefreshInviteLabel();
            missionName.text=$"{stage.stageId} / {stage.locationName.ToUpperInvariant()}";
            missionBrief.text=stage.briefing;
            var prep=GameItems.Find(PlayerProgress.PreparedItem(GundamGame.CombatDemo.PlayerSelectionData.EquippedId));
            if(prep!=null)missionBrief.text+="\nĐÃ CHUẨN BỊ: "+GameItems.Summary(prep);
            rewardText.text=SortieSession.Practice?"TẬP TỰ DO / KHÔNG THƯỞNG":"CHIẾN THẮNG  +"+SortieSession.Reward(stage.creditReward).ToString("N0")+" CREDITS  /  +"+SortieSession.Reward(stage.fCoreReward)+" F-CORE";
            missionImage.sprite=stage.thumbnail;
            var enemy=stage.opponents[0];
            enemyPortrait.sprite=enemy?enemy.portrait:null;
            if(enemy && enemy.portrait)
                enemyPortraitAspect.aspectRatio=enemy.portrait.rect.width/enemy.portrait.rect.height;
            enemyIntel.text=string.Join(" + ",stage.opponents.GroupBy(p=>p).Select(g=>
            {
                var fighter=g.Key&&g.Key.prefab?g.Key.prefab.GetComponent<DemoFighter>():null;
                return g.Count()+"× "+(fighter?fighter.displayName:g.Key?g.Key.name:"");
            }));
            var encounter=GundamGame.Challenge.ChallengeEncounterCatalog.Find(stage.stageId);
            if(encounter!=null)enemyIntel.text+=$"\nLV. {encounter.level} · HP {encounter.hp:N0} · ARMOR {encounter.armor} · ATK {encounter.attack}";
            selectedName.text=profile?profile.displayName.ToUpperInvariant():"CHƯA CHỌN GUNDAM";
            var id=GundamGame.CombatDemo.PlayerSelectionData.EquippedId;
            selectedStats.text=profile?$"HP {PlayerProgress.Scaled(id,profile.maxHealth,"hp")}  /  GIÁP {PlayerProgress.Scaled(id,profile.maxArmor,"armor")}  /  ATK {PlayerProgress.Scaled(id,profile.attack,"attack")}  /  TỐC {PlayerProgress.Scaled(id,profile.speed,"speed")}":"";
            bool locked=!StoryStageUnlocked(stage.stageId);
            if(locked)missionBrief.text=StoryLockedMessage(stage.stageId)+"\n"+missionBrief.text;
            deploy.interactable=profile!=null&&!locked;
            if(inviteButton)inviteButton.interactable=!locked;
            for(int i=0;i<stageItems.Length;i++)
                stageItems[i].SetSelected(i==index);
        }

        sealed class ChapterCard
        {
            public Button Button { get; }
            readonly LobbyShape badgePlate;
            readonly TMP_Text badgeText, progressText;
            readonly RectTransform progressFill;

            public ChapterCard(Button button, LobbyShape badgePlate, TMP_Text badgeText, TMP_Text progressText, RectTransform progressFill)
            {
                Button=button;
                this.badgePlate=badgePlate;
                this.badgeText=badgeText;
                this.progressText=progressText;
                this.progressFill=progressFill;
            }

            public void SetProgress(int cleared, int total, bool locked = false)
            {
                progressText.text=cleared+"/"+total+" MÀN";
                progressFill.anchorMax=new Vector2(cleared/(float)Mathf.Max(1,total),1);
                if(cleared>=total)
                {
                    badgeText.text="HOÀN THÀNH";
                    badgeText.color=ClearedGreen;
                    badgePlate.border=ClearedGreen;
                }
                else if(cleared>0)
                {
                    badgeText.text="ĐANG ĐÁNH";
                    badgeText.color=Cyan;
                    badgePlate.border=Cyan;
                }
                else if(locked)
                {
                    badgeText.text="ĐÃ KHÓA";
                    badgeText.color=new Color(.60f,.66f,.72f);
                    badgePlate.border=new Color(.35f,.42f,.48f);
                }
                else
                {
                    badgeText.text="SẴN SÀNG";
                    badgeText.color=Cyan;
                    badgePlate.border=Cyan;
                }
                badgePlate.SetVerticesDirty();
            }
        }

        sealed class StageItem
        {
            public Button Button { get; }
            public TMP_Text Status { get; }
            readonly LobbyShape tile, icon;
            readonly TMP_Text marker, name;

            public StageItem(Button button,LobbyShape tile,LobbyShape icon,TMP_Text marker,TMP_Text name,TMP_Text status)
            {
                Button=button;
                this.tile=tile;
                this.icon=icon;
                this.marker=marker;
                this.name=name;
                Status=status;
            }

            public void Bind(int localIndex, StoryStage stage, StoryStagePlan plan)
            {
                if(!stage)return;
                Button.name=stage.stageId;
                bool locked = !stage.Cleared && !StoryStageUnlocked(stage.stageId);
                if(plan!=null)
                {
                    if(plan.isFinalDomainBoss)
                    {
                        marker.text=$"{plan.stageId}  ·  1× TRÙM CUỐI  ·  AI CẤP 30";
                        name.text="VÀNH ĐAI QUỸ ĐẠO · TRÙM CUỐI";
                        Status.text=stage.Cleared?"ĐÃ QUA":locked?"ĐÃ KHÓA":"BOSS";
                    }
                    else if(plan.stageId.StartsWith("CH-"))
                    {
                        marker.text=$"{plan.stageId}  ·  AI CẤP {plan.globalLevel:00}  ·  {plan.enemyCount}× BOT";
                        name.text=plan.levelTitle;
                        Status.text=stage.Cleared?"ĐÃ QUA":locked?"ĐÃ KHÓA":"SẴN SÀNG";
                    }
                    else
                    {
                        marker.text=plan.isBoss
                            ? $"MÀN {plan.levelInMap:00}  ·  AI CẤP {plan.globalLevel:00}  [BOSS]"
                            : $"MÀN {plan.levelInMap:00}  ·  AI CẤP {plan.globalLevel:00}  ·  {plan.enemyCount}× ĐỊCH";
                        name.text=plan.levelTitle;
                        Status.text=stage.Cleared?"ĐÃ QUA":locked?"ĐÃ KHÓA":(plan.isBoss?"BOSS":"SẴN SÀNG");
                    }
                }
                else
                {
                    marker.text=$"MÀN {localIndex+1:00}  /  {stage.stageId}";
                    name.text=stage.locationName.ToUpperInvariant();
                    Status.text=stage.Cleared?"ĐÃ QUA":locked?"ĐÃ KHÓA":"SẴN SÀNG";
                }
            }

            public void SetSelected(bool selected)
            {
                var surface=(LobbyShape)Button.targetGraphic;
                surface.color=selected?SelectedStageFill:Midnight;
                surface.border=selected?White:Line;
                surface.SetVerticesDirty();
                tile.color=selected?new Color(.43f,.78f,.88f):new Color(.12f,.27f,.38f,.55f);
                icon.color=selected?SelectedStageInk:Cyan;
                marker.color=Status.color=selected?SelectedStageInk:Cyan;
                name.color=selected?SelectedStageInk:White;
            }
        }
    }
}
