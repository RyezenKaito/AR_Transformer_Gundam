using System;
using System.Collections;
using System.Linq;
using GundamGame.CombatDemo;
using GundamGame.Unicorn;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GundamGame.Story
{
    public sealed class StoryBattleController : MonoBehaviour
    {
        [SerializeField] StoryStage stage;
        [SerializeField] GameObject battlefield;
        [SerializeField] Transform[] playerSlots = new Transform[StoryStage.FormationSize];
        [SerializeField] Transform[] opponentSlots = new Transform[StoryStage.FormationSize];
        [SerializeField] Vector3 cameraFocus = new(0, .85f, 0);
        [SerializeField] Vector2 cameraPitchYaw = new(24, 76);
        [SerializeField] float cameraDistance = 13.5f;

        [SerializeField] GameObject resultPanel;
        [SerializeField] StoryBattleHud battleHudPrefab;
        [SerializeField] TMP_Text stageLabel, resultTitle, resultDetail, primaryLabel;
        [SerializeField] Button primaryButton, lobbyButton, retryButton, resumeButton;

        bool resultShown, changingScene;
        readonly System.Collections.Generic.List<EnemyProfile> runtimeEnemyProfiles=new();
        readonly string rewardRunId=Guid.NewGuid().ToString("N");
        string primaryDestination;
        public CharacterBattlePackage ActivePackage { get; private set; }
        bool paused;

        IEnumerator Start()
        {
            primaryButton.onClick.AddListener(() => Open(primaryDestination));
            lobbyButton.onClick.AddListener(() => Open(StoryStage.LobbyScenePath));
            if (retryButton) retryButton.onClick.AddListener(() => Open(stage.scenePath));
            if (resumeButton) resumeButton.onClick.AddListener(TogglePause);

            if (!stage || !stage.battlefieldPrefab || !ValidFormation())
            {
                ShowResult("Không thể bắt đầu trận chiến", "Thiếu dữ liệu chiến trường hoặc đội hình.");
                yield break;
            }

            string modePrefix = GundamLobby.SortieSession.ModeTitle + (GundamLobby.SortieSession.Advanced ? " [NÂNG CAO]" : "");
            string locName = !string.IsNullOrEmpty(GundamLobby.SortieSession.LocationName) && !GundamLobby.SortieSession.IsCampaign && !GundamLobby.SortieSession.IsChallenge
                ? GundamLobby.SortieSession.LocationName
                : stage.stageId + "  /  " + stage.locationName;
            stageLabel.text = modePrefix + "  ·  " + locName;
            stageLabel.transform.parent.gameObject.SetActive(false);
            ShowResult("ĐANG TẢI", stageLabel.text, showLobby: false);
            if (!battlefield) battlefield = Instantiate(stage.battlefieldPrefab, transform);

            var request = GameSessionManager.LoadEquippedGundamAsync();
            yield return request;
            if (request.asset is not CharacterCombatProfile profile || !profile.combatPrefab)
            {
                ShowResult("Không thể bắt đầu trận chiến", "Không tìm thấy gói chiến đấu của Gundam.");
                yield break;
            }

            var root = new GameObject("Battle Roster");
            root.SetActive(false);
            root.transform.SetParent(transform, false);
            try
            {
                var packageObject = Instantiate(profile.combatPrefab, root.transform);
                var package = packageObject.GetComponent<CharacterBattlePackage>();
                if (!package)
                    throw new InvalidOperationException("Missing Gundam battle package.");

                var opponents = new DemoFighter[stage.opponents.Length];
                int rotationOffset = GundamLobby.SortieSession.IsSkirmish ? Mathf.Abs(GundamLobby.SortieSession.LocationIndex) % opponents.Length : 0;
                // Planet bosses use their authored stats; online/practice scales
                // apply to regular stages without replacing a boss with 3 copies.
                float hpScale = stage.challengeBoss ? 1 : GundamLobby.SortieSession.EnemyHpScale;
                float atkScale = stage.challengeBoss ? 1 : GundamLobby.SortieSession.EnemyAtkScale;
                float armorScale = stage.challengeBoss ? 1 : GundamLobby.SortieSession.EnemyArmorScale;
                for (int i = 0; i < opponents.Length; i++)
                {
                    var slot = opponentSlots[i];
                    var enemyDef = stage.opponents[(i + rotationOffset) % opponents.Length];
                    var enemy = Instantiate(enemyDef.prefab, slot.position, slot.rotation, root.transform);
                    opponents[i] = enemy.GetComponent<DemoFighter>();
                    if (!opponents[i]) throw new InvalidOperationException("Enemy prefab has no DemoFighter.");
                    if(!Mathf.Approximately(atkScale,1)&&enemy.TryGetComponent<EnemyBrain>(out var brain))
                    {
                     var adjusted=Instantiate(brain.profile);adjusted.moves=(EnemyProfile.Move[])brain.profile.moves.Clone();
                     for(int m=0;m<adjusted.moves.Length;m++)adjusted.moves[m].damage=Mathf.RoundToInt(adjusted.moves[m].damage*atkScale);
                     runtimeEnemyProfiles.Add(adjusted);brain.profile=adjusted;
                    }
                    opponents[i].maxHealth=Mathf.Max(1,Mathf.RoundToInt(opponents[i].maxHealth*hpScale));
                    opponents[i].attack=Mathf.Max(1,Mathf.RoundToInt(opponents[i].attack*atkScale));
                    opponents[i].maxArmor=Mathf.Max(0,Mathf.RoundToInt(opponents[i].maxArmor*armorScale));
                    string prefix = !stage.challengeBoss && GundamLobby.SortieSession.IsChallenge ? "[ELITE] " : "";
                    opponents[i].displayName = $"{prefix}{opponents[i].displayName} {i + 1:00}";
                }

                var playerSlot = playerSlots[1];
                GundamLobby.PlayerProgress.PrepareSortie(PlayerSelectionData.EquippedId);
                package.Configure(profile, opponents);
                package.player.transform.SetPositionAndRotation(playerSlot.position, playerSlot.rotation);
                package.ConfigureStory(cameraFocus, cameraPitchYaw, cameraDistance);
                // Extreme creates its own Mecha HUD after its runtime player/camera are configured.
                if (!package.extreme) Instantiate(battleHudPrefab, root.transform).Bind(package,profile,stage,TogglePause);
                var skin=package.player.gameObject.AddComponent<GundamLobby.GundamSkinBinding>();skin.unitId=GundamGame.CombatDemo.PlayerSelectionData.EquippedId;
                ActivePackage = package;
                if(GundamLobby.SortieSession.IsTutorialTrial)
                {
                    var coach=root.AddComponent<GundamLobby.BattleTutorialCoach>();
                    coach.Bind(package,opponents[0],stageLabel?stageLabel.font:null);
                }
                foreach(var opponent in opponents)
                    if(opponent.TryGetComponent<Boss.SkyDefenderBoss>(out var boss))
                    {
                        boss.Bind(package);
                        var encounter=root.AddComponent<Boss.SkyBossEncounter>();encounter.Bind(boss,package);
                    }
                root.SetActive(true);
                foreach(var opponent in opponents)
                    if(opponent.TryGetComponent<GundamGame.Challenge.ChallengeBossController>(out var challenge))
                    {
                        challenge.Bind(package);
                        var execution=root.AddComponent<GundamGame.Challenge.ExecutionClashController>();execution.Bind(challenge,package);
                    }
                GundamLobby.PlayerProgress.CommitSortie(PlayerSelectionData.EquippedId);
                resultPanel.SetActive(false);
                if (!string.IsNullOrEmpty(GundamLobby.SortieSession.OnlineRoomCode))
                {
                    var sync = root.AddComponent<GundamLobby.OnlineBattleSync>();
                    sync.Bind(GundamLobby.SortieSession.OnlineRoomCode, package, stageLabel ? stageLabel.font : null);
                }
                if (GundamLobby.SortieSession.Practice)
                {
                    BuildPracticeToolbar(root.transform);
                    StartCoroutine(ApplyPracticeOpening(package));
                }
            }
            catch (Exception exception)
            {
                GundamLobby.PlayerProgress.ClearBattlePreparation();
                Destroy(root);
                Debug.LogException(exception, this);
                ShowResult("Không thể bắt đầu trận chiến", "Không thể tải đội hình chiến đấu.");
            }
        }

        void OnDestroy(){GundamLobby.PlayerProgress.ClearBattlePreparation();GundamLobby.SortieSession.OnlineRoomCode="";GundamLobby.SortieSession.OnlineSquadCount=1;GundamLobby.SortieSession.IsTutorialTrial=false;foreach(var profile in runtimeEnemyProfiles)if(profile)Destroy(profile);}

        bool ValidFormation()
        {
            int size = StoryStage.FormationSize;
            return playerSlots.Length == size && playerSlots.All(slot => slot)
                && opponentSlots.Length == size && opponentSlots.All(slot => slot)
                && stage.opponents.Length>0 && stage.opponents.Length<=size && stage.opponents.All(enemy => enemy && enemy.prefab);
        }

        void LateUpdate()
        {
            if (paused || resultShown || !ActivePackage) return;
            if (ActivePackage.Victory)
            {
                if(stage.challengeBoss)GundamGame.Challenge.ChallengeProgress.Complete(stage.challengeBoss.planetId);
                else if(GundamLobby.SortieSession.IsCampaign&&!GundamLobby.SortieSession.IsTutorialTrial)stage.MarkCleared();
                int credits=GundamLobby.SortieSession.Reward(stage.creditReward),cores=GundamLobby.SortieSession.Reward(stage.fCoreReward);
                bool rewarded=!GundamLobby.SortieSession.Practice&&!GundamLobby.SortieSession.IsTutorialTrial&&GundamLobby.PlayerProgress.AwardVictory(credits,cores,rewardRunId);
                if(rewarded)GundamLobby.CloudSyncClient.ReportVictory(stage.stageId,credits,cores,rewardRunId);
                resultShown = true;
                string title = GundamLobby.SortieSession.IsTraining ? "HOÀN THÀNH TẬP LUYỆN"
                    : GundamLobby.SortieSession.IsSandbox ? "HOÀN THÀNH TỰ DO"
                    : "CHIẾN THẮNG";
                string rewardLine = rewarded
                    ? "\nPHẦN THƯỞNG  +"+credits.ToString("N0")+" CREDITS  /  +"+cores+" LÕI F-CORE"
                    : GundamLobby.SortieSession.Practice ? "\nChế độ tập luyện  ·  Không tính thưởng  ·  Giữ nguyên tiếp tế" : "";
                bool showNext = !GundamLobby.SortieSession.Practice && !GundamLobby.SortieSession.IsSkirmish && stage.nextStage;
                ShowResult(title, stageLabel.text + "\nTargets defeated   "+stage.opponents.Length+" / "+stage.opponents.Length + rewardLine,
                    showNext ? "Next stage" : null, showNext ? stage.nextStage.scenePath : null, showRetry: true);
            }
            else if (ActivePackage.Defeat)
            {
                resultShown = true;
                int defeated = ActivePackage.Opponents.Count(enemy => !enemy.IsAlive);
                ShowResult("Defeat", stageLabel.text + "\nTargets defeated   " + defeated + " / "+stage.opponents.Length, showRetry: true);
            }
        }

        public void TogglePause()
        {
            if (changingScene || resultShown || !ActivePackage || ActivePackage.Cinematic || ActivePackage.ExecutionActive ||
                ActivePackage.Victory || ActivePackage.Defeat) return;
            paused = !paused;
            ActivePackage.SetPaused(paused);
            if (paused) ShowResult("TẠM DỪNG", stageLabel.text, showRetry: true, showResume: true);
            else resultPanel.SetActive(false);
        }

        void ShowResult(string title, string detail, string primary = null, string destination = null,
            bool showLobby = true, bool showRetry = false, bool showResume = false)
        {
            primaryDestination = destination;
            resultTitle.text = title;
            resultDetail.text = detail;
            primaryButton.gameObject.SetActive(primary != null);
            primaryLabel.text = primary ?? string.Empty;
            lobbyButton.gameObject.SetActive(showLobby);
            if (retryButton) retryButton.gameObject.SetActive(showRetry);
            if (resumeButton) resumeButton.gameObject.SetActive(showResume);
            resultPanel.SetActive(true);
            var visible = new[]{resumeButton,retryButton,primaryButton,lobbyButton}
                .Where(button=>button && button.gameObject.activeSelf).ToArray();
            float step=.84f/Mathf.Max(1,visible.Length);
            for(int i=0;i<visible.Length;i++)
            {
                var rect=(RectTransform)visible[i].transform;
                rect.anchorMin=new Vector2(.08f+step*i+.009f,.15f);
                rect.anchorMax=new Vector2(.08f+step*(i+1)-.009f,.32f);
                rect.offsetMin=rect.offsetMax=Vector2.zero;
            }
            if (visible.Length>0 && EventSystem.current) EventSystem.current.SetSelectedGameObject(visible[0].gameObject);
        }

        void Open(string scenePath)
        {
            if (changingScene) return;
            if (!Application.CanStreamedLevelBeLoaded(scenePath))
            {
                resultDetail.text = "Cảnh này chưa được bật trong Build Settings.";
                return;
            }
            changingScene = true;
            resultTitle.text = "ĐANG TẢI";
            primaryButton.interactable = lobbyButton.interactable = false;
            if (retryButton) retryButton.interactable = false;
            if (resumeButton) resumeButton.interactable = false;
            SceneManager.LoadSceneAsync(scenePath);
        }

        IEnumerator ApplyPracticeOpening(CharacterBattlePackage package)
        {
            yield return null;
            if (package) package.FillBurst();
        }

        void BuildPracticeToolbar(Transform parent)
        {
            bool sandbox = GundamLobby.SortieSession.IsSandbox;
            var font = GundamLobby.AuthSession.FindVietnameseFont(stageLabel ? stageLabel.font : null) ?? Resources.FindObjectsOfTypeAll<TMP_FontAsset>().FirstOrDefault();
            if (!font) return;

            var canvasGo = new GameObject("Practice Toolbar Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(parent, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 160;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;

            float totalW = sandbox ? 720f : 420f;
            float startX = (1920f - totalW) * .5f;
            var bar = GundamLobby.ProgressionUi.Shape("Practice Bar", canvasGo.transform, startX, 14f, totalW, 42f,
                new Color(.02f, .06f, .10f, .90f), new Color(.125f, .785f, .965f, .65f));
            bar.cut = 8f;

            var tag = GundamLobby.ProgressionUi.Text("Mode Tag", sandbox ? "TỰ DO" : "TẬP LUYỆN", bar.transform, font, 14f, 0f, 118f, 42f, 17f, GundamLobby.ProgressionUi.Cyan);
            tag.alignment = TextAlignmentOptions.MidlineLeft;
            tag.enableAutoSizing = false;

            float x = 136f;
            AddToolbarButton(bar.transform, font, "+5 BURST", x, 130f, () => { if (ActivePackage) ActivePackage.FillBurst(); });
            x += 138f;
            AddToolbarButton(bar.transform, font, "HỒI ĐẦY HP", x, 134f, () => { if (ActivePackage) ActivePackage.HealPlayerFull(); });
            if (sandbox)
            {
                x += 142f;
                AddToolbarButton(bar.transform, font, "ĐẶT LẠI ĐỊCH", x, 150f, () => { if (ActivePackage) ActivePackage.ResetOpponents(); });
                x += 158f;
                AddToolbarButton(bar.transform, font, "ĐỔI BẢN ĐỒ", x, 134f, SwitchSandboxMap);
            }
        }

        static void AddToolbarButton(Transform parent, TMP_FontAsset font, string label, float x, float w, Action onClick)
        {
            var btn = GundamLobby.ProgressionUi.Button("Tool " + label, label, parent, font, x, 5f, w, 32f, () => onClick(), false);
            var txt = btn.GetComponentInChildren<TMP_Text>();
            if (txt) { txt.enableAutoSizing = false; txt.fontSize = 15f; }
        }

        void SwitchSandboxMap()
        {
            const string stage1 = "Assets/Game/Scenes/Story/Stage_1_1.unity";
            const string stage2 = "Assets/Game/Scenes/Story/Stage_1_2.unity";
            string target = stage && stage.scenePath == stage1 ? stage2 : stage1;
            Open(target);
        }
    }
}
