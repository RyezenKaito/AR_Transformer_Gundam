using System.Collections;
using System.Collections.Generic;
using GundamGame;
using GundamGame.CombatDemo;
using GundamGame.Story;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace GundamLobby
{
    [AddComponentMenu("Gundam Lobby/Main Menu Controller")]
    public sealed class LobbyStoryFlow : MonoBehaviour
    {
        public enum Page { Closed, Modes, Chapters, Stages, Loading, Challenge }

        [SerializeField] RectTransform campaignCanvas;
        [SerializeField] TMP_FontAsset bodyFont, displayFont;
        [SerializeField] Sprite battleBackdrop, storyBackdrop;
        [SerializeField] StoryStage stageOne, stageTwo;

        CampaignHud hud;
        StoryStage[] runtimeStages;
        readonly List<Sprite> runtimeSprites = new();
        GameObject previousSelection;
        int selectedChapter, selectedStage;
        bool transitioning, enteredAtChapters, enteredAtMapLevels;
        int closedAtFrame=-1;
        public Page CurrentPage { get; private set; }
        public bool IsOpen => CurrentPage!=Page.Closed || transitioning || closedAtFrame==Time.frameCount;
        int SelectedGlobalStageIndex => StoryCampaignCatalog.Chapters[selectedChapter].firstStageIndex + selectedStage;
        public StoryStage SelectedStage => runtimeStages[SelectedGlobalStageIndex];

        void Awake() => EnsureInitialized();

        void EnsureInitialized()
        {
            if (hud != null && runtimeStages != null && runtimeStages.Length > 0) return;
            var rangedEnemy = stageOne && stageOne.opponents != null && stageOne.opponents.Length > 0 ? stageOne.opponents[0] : null;
            var meleeEnemy = stageTwo && stageTwo.opponents != null && stageTwo.opponents.Length > 0 ? stageTwo.opponents[0] : rangedEnemy;
            StoryArenaSession.PrepareAssets(rangedEnemy, meleeEnemy, bodyFont, displayFont);
            runtimeStages = StoryCampaignCatalog.BuildRuntimeStages(
                rangedEnemy,
                meleeEnemy,
                stageOne ? stageOne.thumbnail : null,
                stageTwo ? stageTwo.thumbnail : null,
                runtimeSprites);

            var roster=FindAnyObjectByType<StrikerSelectionController>();
            hud=new CampaignHud(campaignCanvas,bodyFont,displayFont,battleBackdrop,storyBackdrop,roster?roster.selectionCanvas:null,
                StoryCampaignCatalog.Chapters,runtimeStages,Back,ShowChapters,ShowStages,SelectMission,Deploy);
            hud.Root.SetAsLastSibling();
        }

        void OnDestroy()
        {
            if(runtimeStages!=null)
                foreach(var stage in runtimeStages) if(stage) Destroy(stage);
            foreach(var sprite in runtimeSprites) if(sprite) Destroy(sprite);
            runtimeSprites.Clear();
        }

        public void Open()
        {
            if(CurrentPage!=Page.Closed || transitioning)return;
            if(EventSystem.current)previousSelection=EventSystem.current.currentSelectedGameObject;
            StartCoroutine(ChangePage(Page.Modes,1));
        }

        public void OpenChapters()
        {
            if(IsOpen)return;
            if(EventSystem.current)previousSelection=EventSystem.current.currentSelectedGameObject;
            enteredAtChapters=true;
            enteredAtMapLevels=false;
            selectedChapter=0;
            selectedStage=0;
            hud.FinishDrawerTransition(false);
            hud.SetAllChapterProgress(StoryCampaignCatalog.Chapters,runtimeStages);
            StartCoroutine(ChangePage(Page.Chapters,1));
        }

        // Challenge has its own gauntlet page instead of the Story chapter map + drawer.
        public void OpenChallengeMode()
        {
            EnsureInitialized();
            if(IsOpen)return;
            if(EventSystem.current)previousSelection=EventSystem.current.currentSelectedGameObject;
            enteredAtChapters=true;
            enteredAtMapLevels=false;
            selectedChapter=StoryCampaignCatalog.ChallengeChapterIndex;
            selectedStage=hud.BindChallenge(runtimeStages);
            hud.ShowChallenge(SelectedStage,selectedStage,GameSessionManager.EquippedGundam);
            StartCoroutine(ChangePage(Page.Challenge,1));
        }

        public void OpenMapLevels(int mapIndex)
        {
            EnsureInitialized();
            if(IsOpen)return;
            if(EventSystem.current)previousSelection=EventSystem.current.currentSelectedGameObject;
            enteredAtChapters=true;
            enteredAtMapLevels=true;
            selectedChapter=Mathf.Clamp(mapIndex,0,StoryCampaignCatalog.Chapters.Length-1);
            selectedStage=0;
            var chapter=StoryCampaignCatalog.Chapters[selectedChapter];
            hud.SetAllChapterProgress(StoryCampaignCatalog.Chapters,runtimeStages);
            hud.BindChapterDrawer(chapter,runtimeStages,directFromBattle:true);
            hud.ShowMission(SelectedStage,selectedStage,GameSessionManager.EquippedGundam);
            StartCoroutine(OpenDirectStages());
        }

        IEnumerator OpenDirectStages()
        {
            BeginTransition();
            hud.SetCurtain(0);
            hud.SetVisible(Page.Chapters);
            hud.FinishDrawerTransition(true);
            CurrentPage=Page.Stages;
            yield return Animate(Page.Chapters,true,40f,.20f,true);
            EndTransition(Page.Stages);
        }

        public void DeployQuickSortie(int mapIndex)
        {
            EnsureInitialized();
            if(IsOpen)return;
            if(!GameSessionManager.EquippedGundam)
            {
                hud.ShowDeployError("Equipped Gundam data is unavailable.");
                return;
            }
            if(runtimeStages==null||runtimeStages.Length==0)
            {
                hud.ShowDeployError("Battlefield stage asset is missing.");
                return;
            }
            int clampedMap = Mathf.Abs(mapIndex) % StoryCampaignCatalog.MapsCount;
            int globalIdx = Mathf.Clamp(clampedMap * StoryCampaignCatalog.LevelsPerMap, 0, runtimeStages.Length - 1);
            var stage = runtimeStages[globalIdx];
            if(!stage)
            {
                hud.ShowDeployError("Battlefield stage asset is missing.");
                return;
            }
            int scene = SceneUtility.GetBuildIndexByScenePath(stage.scenePath);
            if(scene < 0)
            {
                hud.ShowDeployError("Scene is not enabled in Build Settings.");
                return;
            }
            var squad=FindFirstObjectByType<OnlineSquadPanel>(FindObjectsInactive.Include);
            if(squad)squad.NotifyExternalDeploy();
            string banner = string.IsNullOrEmpty(SortieSession.LocationName)
                ? SortieSession.ModeTitle + "  /  " + stage.locationName
                : SortieSession.ModeTitle + "  /  " + SortieSession.LocationName;
            hud.ShowLoading(banner);
            StartCoroutine(LoadStage(globalIdx));
        }

        void Update()
        {
            if(hud==null||(CurrentPage==Page.Closed && !transitioning))return;
            hud.RefreshWallet();hud.SafeArea();
            hud.TickRadar();
            if(Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame && !OnlineSquadPanel.BlocksInput)Back();
        }

        // Used after login: whatever page was open before, the player lands in the main hall.
        public void CloseImmediate()
        {
            if(hud==null||(CurrentPage==Page.Closed&&!transitioning))return;
            if(CurrentPage==Page.Loading)return;
            StopAllCoroutines();
            hud.FinishDrawerTransition(false);
            hud.SetCurtain(0);
            hud.SetVisible(Page.Closed);
            CurrentPage=Page.Closed;
            enteredAtMapLevels=false;
            EndTransition(Page.Closed);
        }

        public void Back()
        {
            if(transitioning)return;
            switch(CurrentPage)
            {
                case Page.Modes: StartCoroutine(ChangePage(Page.Closed,-1)); break;
                case Page.Chapters: StartCoroutine(ChangePage(enteredAtChapters?Page.Closed:Page.Modes,-1)); break;
                case Page.Challenge: StartCoroutine(ChangePage(Page.Closed,-1)); break;
                case Page.Stages:
                    if(enteredAtMapLevels) StartCoroutine(CloseDirectStages());
                    else StartCoroutine(ChangeDrawer(false));
                    break;
            }
        }

        IEnumerator CloseDirectStages()
        {
            BeginTransition();
            yield return Animate(Page.Chapters,false,-40f,.14f,true);
            hud.FinishDrawerTransition(false);
            hud.SetVisible(Page.Closed);
            CurrentPage=Page.Closed;
            enteredAtMapLevels=false;
            EndTransition(Page.Closed);
        }

        void ShowChapters()
        {
            if(CurrentPage!=Page.Modes || transitioning)return;
            hud.SetAllChapterProgress(StoryCampaignCatalog.Chapters,runtimeStages);
            StartCoroutine(ChangePage(Page.Chapters,1));
        }

        void ShowStages(int chapterIndex)
        {
            if(CurrentPage!=Page.Chapters || transitioning)return;
            selectedChapter=Mathf.Clamp(chapterIndex,0,StoryCampaignCatalog.Chapters.Length-1);
            selectedStage=0;
            var chapter=StoryCampaignCatalog.Chapters[selectedChapter];
            hud.SetAllChapterProgress(StoryCampaignCatalog.Chapters,runtimeStages);
            hud.BindChapterDrawer(chapter,runtimeStages,directFromBattle:false);
            hud.ShowMission(SelectedStage,selectedStage,GameSessionManager.EquippedGundam);
            StartCoroutine(ChangeDrawer(true));
        }

        void SelectMission(int index)
        {
            if((CurrentPage!=Page.Stages && CurrentPage!=Page.Challenge) || transitioning)return;
            var chapter=StoryCampaignCatalog.Chapters[selectedChapter];
            selectedStage=Mathf.Clamp(index,0,Mathf.Max(0,chapter.stageCount-1));
            if(CurrentPage==Page.Challenge)hud.ShowChallenge(SelectedStage,selectedStage,GameSessionManager.EquippedGundam);
            else hud.ShowMission(SelectedStage,selectedStage,GameSessionManager.EquippedGundam);
        }

        void Deploy()
        {
            if((CurrentPage!=Page.Stages && CurrentPage!=Page.Challenge) || transitioning)return;
            if(!GameSessionManager.EquippedGundam)
            {
                hud.ShowDeployError("Equipped Gundam data is unavailable.");
                return;
            }
            var stage=SelectedStage;
            if(CurrentPage==Page.Challenge&&!CampaignHud.ChallengeTierUnlocked(runtimeStages,selectedStage))
            {
                hud.ShowDeployError(CampaignHud.ChallengeLockedMessage(selectedStage));
                return;
            }
            if(CurrentPage==Page.Stages&&!CampaignHud.StoryStageUnlocked(stage.stageId))
            {
                hud.ShowDeployError(CampaignHud.StoryLockedMessage(stage.stageId));
                return;
            }
            // In a co-op room the room's map is authoritative: only the host deploys,
            // and only on the map the room was opened with.
            string roomStage=OnlineSquadPanel.ActiveRoomStageId;
            if(!string.IsNullOrEmpty(roomStage))
            {
                string roomId=OnlineSquadPanel.NormalizeStageId(roomStage);
                if(!OnlineSquadPanel.ActiveRoomIsHost)
                {
                    hud.ShowDeployError(Loc.Format("challenge.roomGuest",OnlineSquadPanel.ActiveRoomCode,roomId));
                    return;
                }
                if(!OnlineSquadPanel.SameStage(roomStage,stage.stageId))
                {
                    hud.ShowDeployError(Loc.Format("challenge.roomStage",OnlineSquadPanel.ActiveRoomCode,roomId));
                    return;
                }
                if(OnlineSquadPanel.ActivePlayerCount<2)
                {
                    hud.ShowDeployError(VietnameseLocalizer.IsVietnamese
                        ? $"Phòng Online [{OnlineSquadPanel.ActiveRoomCode}] chưa có đồng đội (1 người) — cần tối thiểu 2 người hoặc rời phòng để đánh đơn!"
                        : $"Online room [{OnlineSquadPanel.ActiveRoomCode}] needs at least 2 players (or leave room for solo)!");
                    return;
                }
            }
            int scene=SceneUtility.GetBuildIndexByScenePath(stage.scenePath);
            if(scene<0)
            {
                hud.ShowDeployError("Scene is not enabled in Build Settings.");
                return;
            }
            var squad=FindFirstObjectByType<OnlineSquadPanel>(FindObjectsInactive.Include);
            if(squad)squad.NotifyExternalDeploy();
            hud.ShowLoading(stage.locationName);
            StartCoroutine(LoadStage(SelectedGlobalStageIndex));
        }

        IEnumerator LoadStage(int globalStageIndex)
        {
            if(runtimeStages!=null&&globalStageIndex>=0&&globalStageIndex<runtimeStages.Length&&runtimeStages[globalStageIndex])
                GameLoadingScreen.PendingPreview=runtimeStages[globalStageIndex].thumbnail;
            yield return ChangePage(Page.Loading,1);
            if(!StoryArenaSession.Launch(globalStageIndex))
                hud.ShowDeployError("Unable to launch arena scene.");
        }

        IEnumerator ChangeDrawer(bool open)
        {
            BeginTransition();
            hud.BeginDrawerTransition();
            CurrentPage=open?Page.Stages:Page.Chapters;
            float duration=open?.28f:.20f;
            for(float elapsed=0;elapsed<duration;elapsed+=Time.unscaledDeltaTime)
            {
                float progress=Mathf.SmoothStep(0,1,elapsed/duration);
                hud.SetDrawerProgress(open?progress:1-progress);
                yield return null;
            }
            hud.FinishDrawerTransition(open);
            EndTransition(CurrentPage);
        }

        IEnumerator ChangePage(Page page,int direction)
        {
            BeginTransition();
            var from=CurrentPage;
            if(from!=Page.Closed)
                yield return Animate(from,false,40f*direction,.11f,page==Page.Closed);

            if(from==Page.Closed)hud.SetCurtain(0);
            hud.SetVisible(page);
            CurrentPage=page;
            if(page!=Page.Closed)
                yield return Animate(page,true,54f*direction,.22f,from==Page.Closed);

            EndTransition(page);
        }

        void BeginTransition()
        {
            transitioning=true;
            hud.SetInput(false);
            if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
        }

        void EndTransition(Page page)
        {
            transitioning=false;
            if(page==Page.Closed)
            {
                closedAtFrame=Time.frameCount;
                enteredAtChapters=false;
                if(EventSystem.current)EventSystem.current.SetSelectedGameObject(previousSelection);
            }
            else if(page!=Page.Loading)
            {
                hud.SetInput(true);
                hud.Focus(page);
            }
        }

        IEnumerator Animate(Page page,bool entering,float distance,float duration,bool fadeCurtain)
        {
            for(float elapsed=0;elapsed<duration;elapsed+=Time.unscaledDeltaTime)
            {
                float progress=Mathf.SmoothStep(0,1,elapsed/duration);
                float alpha=entering?progress:1-progress;
                hud.SetTransition(page,alpha,entering?distance*(1-progress):-distance*progress);
                if(fadeCurtain)hud.SetCurtain(alpha);
                yield return null;
            }
            hud.SetTransition(page,entering?1:0,0);
            if(fadeCurtain)hud.SetCurtain(entering?1:0);
        }
    }
}
