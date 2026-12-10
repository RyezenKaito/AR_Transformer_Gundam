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
                ShowResult("Unable to start battle", "Battlefield or formation data is missing.");
                yield break;
            }

            if (!string.IsNullOrEmpty(GundamLobby.SortieSession.OnlineRoomCode) && GundamLobby.OnlineSquadPanel.LastLaunchedRoom != null)
            {
                string rMode = GundamLobby.OnlineSquadPanel.LastLaunchedRoom.mode ?? "";
                if (string.Equals(rMode, "PVP ARENA", StringComparison.OrdinalIgnoreCase))
                {
                    GundamLobby.SortieSession.Mode = 1;
                    GundamLobby.SortieSession.LocationName = "PVP ARENA";
                }
                else if (string.Equals(rMode, "CHALLENGE", StringComparison.OrdinalIgnoreCase))
                {
                    GundamLobby.SortieSession.Mode = 2;
                }
            }

            string modePrefix = GundamLobby.SortieSession.ModeTitle + (GundamLobby.SortieSession.Advanced ? " [ADV]" : "");
            string locName = !string.IsNullOrEmpty(GundamLobby.SortieSession.LocationName) && !GundamLobby.SortieSession.IsCampaign && !GundamLobby.SortieSession.IsChallenge
                ? GundamLobby.SortieSession.LocationName
                : stage.stageId + "  /  " + stage.locationName;
            stageLabel.text = modePrefix + "  ·  " + locName;
            stageLabel.transform.parent.gameObject.SetActive(false);
            ShowResult("Loading", stageLabel.text, showLobby: false);
            if (!battlefield) battlefield = Instantiate(stage.battlefieldPrefab, transform);

            if (!string.IsNullOrEmpty(GundamLobby.SortieSession.OnlineRoomCode) && GundamLobby.OnlineSquadPanel.LastLaunchedRoom?.members != null)
            {
                string myPid = GundamLobby.CloudSyncClient.PlayerId;
                var me = GundamLobby.OnlineSquadPanel.LastLaunchedRoom.members.FirstOrDefault(m => m != null && m.playerId == myPid);
                if (me != null && PlayerSelectionData.Supports(me.unitId))
                    PlayerSelectionData.Equip(me.unitId);
            }

            var request = GameSessionManager.LoadEquippedGundamAsync();
            yield return request;
            if (request.asset is not CharacterCombatProfile profile || !profile.combatPrefab)
            {
                ShowResult("Unable to start battle", "Gundam combat package was not found.");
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

                DemoFighter[] opponents;
                var allyActors = new System.Collections.Generic.Dictionary<string, DemoFighter>();
                bool hasRealPvpRival = false;

                if (GundamLobby.SortieSession.IsPvP)
                {
                    // Real-Time 1v1 PvP Arena: spawn the rival player's ACTUAL 3D Gundam facing yours!
                    var launchedRoom = GundamLobby.OnlineSquadPanel.LastLaunchedRoom;
                    string myId = GundamLobby.CloudSyncClient.PlayerId;
                    GundamLobby.OnlineSquadPanel.RoomMemberDto rival = null;
                    if (launchedRoom != null && launchedRoom.members != null)
                        rival = launchedRoom.members.FirstOrDefault(m => m != null && m.playerId != myId);

                    hasRealPvpRival = rival != null;
                    string rivalUnitId = rival != null && PlayerSelectionData.Supports(rival.unitId)
                        ? rival.unitId
                        : (PlayerSelectionData.EquippedId == PlayerSelectionData.DefaultId ? PlayerSelectionData.RougeId : PlayerSelectionData.DefaultId);
                    string rivalName = rival != null ? $"[PVP] {rival.commanderName}" : "[PVP] RIVAL GUNDAM";

                    var rivalFighter = SpawnPlayerGundamActor(rivalUnitId, rivalName, opponentSlots[1], root.transform);
                    opponents = new[] { rivalFighter };
                }
                else
                {
                    opponents = new DemoFighter[stage.opponents.Length];
                    int rotationOffset = 0;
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

                    // Co-op Challenge Boss Raid: spawn teammates' actual 3D Gundams in flank player slots!
                    if (!string.IsNullOrEmpty(GundamLobby.SortieSession.OnlineRoomCode) && GundamLobby.OnlineSquadPanel.LastLaunchedRoom?.members != null)
                    {
                        string myId = GundamLobby.CloudSyncClient.PlayerId;
                        Transform[] flankSlots = { playerSlots[0], playerSlots[2] };
                        int idx = 0;
                        foreach (var m in GundamLobby.OnlineSquadPanel.LastLaunchedRoom.members)
                        {
                            if (m == null || m.playerId == myId) continue;
                            Transform useSlot = idx < flankSlots.Length ? flankSlots[idx] : playerSlots[0];
                            var ally = SpawnPlayerGundamActor(m.unitId, m.commanderName, useSlot, root.transform);
                            if (idx >= flankSlots.Length)
                                ally.transform.position += useSlot.right * -2.2f + useSlot.forward * -1.4f;
                            allyActors[m.playerId] = ally;
                            idx++;
                        }
                    }
                }

                var playerSlot = playerSlots[1];
                GundamLobby.PlayerProgress.PrepareSortie(PlayerSelectionData.EquippedId);
                package.Configure(profile, opponents);
                package.player.transform.SetPositionAndRotation(playerSlot.position, playerSlot.rotation);
                package.ConfigureStory(cameraFocus, cameraPitchYaw, cameraDistance);
                // Unified StoryBattleHud across Unicorn, Strike Rouge, and Extreme Gundam
                Instantiate(battleHudPrefab, root.transform).Bind(package,profile,stage,TogglePause);
                var skin=package.player.gameObject.AddComponent<GundamLobby.GundamSkinBinding>();skin.unitId=GundamGame.CombatDemo.PlayerSelectionData.EquippedId;
                gameObject.AddComponent<TurnBasedBattle.AI.StoryBotAiBridge>().Bind(package,opponents,stage.stageId=="1-2"?1:0,stage.stageId);
                var skillAdvisor = gameObject.AddComponent<TurnBasedBattle.AI.BossSkillAdvisorController>();
                skillAdvisor.Bind(
                    package,
                    profile,
                    opponents,
                    GundamLobby.SortieSession.IsTraining ? 15 : (stage.stageId == "1-2" ? 10 : 5),
                    false,
                    GundamLobby.SortieSession.IsChallenge,
                    false,
                    null);
                ActivePackage = package;
                foreach(var opponent in opponents)
                    if(opponent.TryGetComponent<Boss.SkyDefenderBoss>(out var boss))
                    {
                        boss.Bind(package);
                        var native=root.AddComponent<GundamGame.BossDomain.BossDomainController>();native.Bind(package,boss.fighter,root.GetComponentInChildren<StoryBattleHud>(true).GetComponent<Canvas>(),stageLabel?stageLabel.font:null);
                    }
                root.SetActive(true);
                foreach(var opponent in opponents)
                    if(opponent.TryGetComponent<GundamGame.Challenge.ChallengeBossController>(out var challenge))
                    {
                        challenge.Bind(package);
                        var native=root.AddComponent<GundamGame.BossDomain.BossDomainController>();native.Bind(package,challenge.fighter,root.GetComponentInChildren<StoryBattleHud>(true).GetComponent<Canvas>(),stageLabel?stageLabel.font:null);
                    }
                GundamLobby.PlayerProgress.CommitSortie(PlayerSelectionData.EquippedId);
                resultPanel.SetActive(false);
                GundamLobby.GundamBgmManager.ClearBattleModifiers();
                GundamLobby.GundamBgmManager.SetState(GundamLobby.SortieSession.IsChallenge ? GundamLobby.BgmState.Boss : GundamLobby.BgmState.Battle, 0.85f);
                if (!string.IsNullOrEmpty(GundamLobby.SortieSession.OnlineRoomCode))
                {
                    var sync = root.AddComponent<GundamLobby.OnlineBattleSync>();
                    sync.Bind(GundamLobby.SortieSession.OnlineRoomCode, package, stageLabel ? stageLabel.font : null, allyActors);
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
                ShowResult("Unable to start battle", "Unable to load the battle formation.");
            }
        }

        void OnDestroy(){GundamLobby.GundamBgmManager.ClearBattleModifiers();GundamLobby.PlayerProgress.ClearBattlePreparation();foreach(var profile in runtimeEnemyProfiles)if(profile)Destroy(profile);}

        bool ValidFormation()
        {
            int size = StoryStage.FormationSize;
            return playerSlots.Length == size && playerSlots.All(slot => slot)
                && opponentSlots.Length == size && opponentSlots.All(slot => slot)
                && stage.opponents.Length>0 && stage.opponents.Length<=size && stage.opponents.All(enemy => enemy && enemy.prefab);
        }

        void LateUpdate()
        {
            if (paused || resultShown || !ActivePackage || GundamLobby.OnlineBattleSync.PvpResultHandled) return;
            bool won = ActivePackage.Victory || (GundamLobby.SortieSession.IsPvP && ActivePackage.Opponents != null && ActivePackage.Opponents.Length > 0 && ActivePackage.Opponents.All(e => !e || !e.IsAlive));
            bool lost = ActivePackage.Defeat || (GundamLobby.SortieSession.IsPvP && ActivePackage.player && !ActivePackage.player.IsAlive);
            int totalTargets = ActivePackage.Opponents != null && ActivePackage.Opponents.Length > 0 ? ActivePackage.Opponents.Length : stage.opponents.Length;
            if (won)
            {
                if(stage.challengeBoss)GundamGame.Challenge.ChallengeProgress.Complete(stage.challengeBoss.planetId);
                else if(GundamLobby.SortieSession.IsCampaign)stage.MarkCleared();
                int credits=GundamLobby.SortieSession.Reward(stage.creditReward),cores=GundamLobby.SortieSession.Reward(stage.fCoreReward);
                bool rewarded=!GundamLobby.SortieSession.Practice&&GundamLobby.PlayerProgress.AwardVictory(credits,cores,rewardRunId);
                if(rewarded)GundamLobby.CloudSyncClient.ReportVictory(stage.stageId,credits,cores,rewardRunId);
                resultShown = true;
                GundamLobby.GundamBgmManager.PlayStinger(GundamLobby.BgmState.Victory);
                string title = GundamLobby.SortieSession.IsTraining ? "HOÀN THÀNH TẬP LUYỆN"
                    : GundamLobby.SortieSession.IsSandbox ? "HOÀN THÀNH TỰ DO"
                    : "CHIẾN THẮNG";
                string rewardLine = rewarded
                    ? "\nREWARDS  +"+credits.ToString("N0")+" CREDITS  /  +"+cores+" F-CORE"
                    : GundamLobby.SortieSession.Practice ? "\nPractice mode  ·  No rewards  ·  Prep preserved" : "";
                bool showNext = !GundamLobby.SortieSession.Practice && !GundamLobby.SortieSession.IsPvP && stage.nextStage;
                ShowResult(title, stageLabel.text + "\nTargets defeated   "+totalTargets+" / "+totalTargets + rewardLine,
                    showNext ? "Next stage" : null, showNext ? stage.nextStage.scenePath : null, showRetry: true);
            }
            else if (lost)
            {
                GundamGame.AudioManager.Music("defeat");
                resultShown = true;
                GundamLobby.GundamBgmManager.PlayStinger(GundamLobby.BgmState.Defeat);
                int defeated = ActivePackage.Opponents.Count(enemy => !enemy.IsAlive);
                ShowResult("THẤT BẠI", stageLabel.text + "\nMục tiêu bị hạ   " + defeated + " / 3", showRetry: true);
            }
        }

        DemoFighter SpawnPlayerGundamActor(string unitId, string displayLabel, Transform slot, Transform parent)
        {
            string cleanId = PlayerSelectionData.Supports(unitId) ? unitId : PlayerSelectionData.DefaultId;
            var prof = PlayerSelectionData.Load(cleanId);
            var pkg = prof && prof.combatPrefab ? prof.combatPrefab.GetComponent<CharacterBattlePackage>() : null;
            DemoFighter fighter;

            if (pkg && pkg.extreme && pkg.extreme.modelPrefab)
            {
                var holder = new GameObject("Online Gundam / " + cleanId);
                holder.transform.SetParent(parent, false);
                holder.transform.SetPositionAndRotation(slot.position, slot.rotation);
                var model = Instantiate(pkg.extreme.modelPrefab, holder.transform);
                var renders = model.GetComponentsInChildren<Renderer>(true);
                if (renders.Length > 0)
                {
                    var b = renders[0].bounds;
                    foreach (var r in renders) b.Encapsulate(r.bounds);
                    float sc = 2f / Mathf.Max(.01f, b.size.y);
                    model.transform.localScale *= sc;
                    model.transform.position += (holder.transform.position - new Vector3(b.center.x, b.min.y, b.center.z)) * sc;
                }
                model.transform.RotateAround(holder.transform.position, Vector3.up, 180f);
                fighter = holder.AddComponent<DemoFighter>();
                fighter.visual = model.transform;
                fighter.height = 2f;
            }
            else if (pkg && pkg.player)
            {
                var clone = Instantiate(pkg.player.gameObject, slot.position, slot.rotation, parent);
                clone.name = "Online Gundam / " + cleanId;
                fighter = clone.GetComponent<DemoFighter>();
            }
            else
            {
                var fallback = Instantiate(stage.opponents[0].prefab, slot.position, slot.rotation, parent);
                if (fallback.TryGetComponent<EnemyBrain>(out var eb)) Destroy(eb);
                fighter = fallback.GetComponent<DemoFighter>();
            }

            if (prof) prof.ApplyStats(fighter);
            fighter.displayName = displayLabel;
            fighter.ResetFighter();
            GundamLobby.GundamSkinBinding.EnsureUrpMaterials(fighter.gameObject);

            // Attach authentic idle hover + 100% authentic local VFX & 4-slot skill animations on remote Gundams!
            var idleMotion = fighter.gameObject.AddComponent<MechaIdleMotion>();
            idleMotion.unitId = cleanId;
            idleMotion.fighter = fighter;
            idleMotion.visualTarget = fighter.visual ? fighter.visual : fighter.transform;
            var ufx = fighter.gameObject.AddComponent<GundamGame.Unicorn.UnicornCombatEffects>();
            ufx.Initialize(idleMotion.visualTarget.gameObject);
            idleMotion.unicornFx = ufx;

            if (pkg && pkg.unicorn && pkg.unicorn.clips != null)
            {
                var clips = pkg.unicorn.clips;
                idleMotion.idleClip = System.Array.Find(clips, c => c && (c.name == "Idle" || c.name == "Unicorn_Idle"));
                idleMotion.skillClips[0] = (prof && prof.skills != null && prof.skills.Length > 0 && prof.skills[0].animation)
                    ? prof.skills[0].animation
                    : System.Array.Find(clips, c => c && (c.name == "TwinVulcan" || c.name == "Unicorn_TwinVulcan"));
                idleMotion.skillClips[1] = (prof && prof.skills != null && prof.skills.Length > 1 && prof.skills[1].animation)
                    ? prof.skills[1].animation
                    : System.Array.Find(clips, c => c && (c.name == "PsychoFrameAwakening" || c.name == "Unicorn_PsychoFrameAwakening"));
                idleMotion.skillClips[2] = (prof && prof.skills != null && prof.skills.Length > 2 && prof.skills[2].animation)
                    ? prof.skills[2].animation
                    : System.Array.Find(clips, c => c && (c.name == "BeamMagnum" || c.name == "Unicorn_BeamMagnum"));
                idleMotion.skillClips[3] = (prof && prof.skills != null && prof.skills.Length > 3 && prof.skills[3].animation)
                    ? prof.skills[3].animation
                    : System.Array.Find(clips, c => c && (c.name == "FullBurst" || c.name == "Unicorn_FullBurst"));

                // IMPORTANT: Unicorn clips animate relative to UnicornCombatDemo.model (child of Visual), NOT Visual itself!
                GameObject sampleGo = idleMotion.visualTarget.gameObject;
                if (pkg.unicorn.model)
                {
                    string targetName = pkg.unicorn.model.name;
                    foreach (var tr in fighter.GetComponentsInChildren<Transform>(true))
                    {
                        if (tr != fighter.transform && tr.name == targetName)
                        {
                            sampleGo = tr.gameObject;
                            break;
                        }
                    }
                }
                else if (idleMotion.visualTarget.childCount > 0)
                {
                    sampleGo = idleMotion.visualTarget.GetChild(0).gameObject;
                }
                idleMotion.sampleTarget = sampleGo;
                idleMotion.hoverAmplitude = 0.11f;
                idleMotion.swayDegrees = 1.5f;
            }
            else if (pkg && pkg.rouge && pkg.rouge.presentation && pkg.rouge.presentation.animationRig && pkg.rouge.presentation.animationRig.idle)
            {
                var rig = pkg.rouge.presentation.animationRig;
                idleMotion.idleClip = rig.idle;
                idleMotion.skillClips[0] = rig.antenna ? rig.antenna : rig.rifle;
                idleMotion.skillClips[1] = rig.blade ? rig.blade : rig.rifle;
                idleMotion.skillClips[2] = rig.barrage ? rig.barrage : rig.rifle;
                idleMotion.skillClips[3] = rig.launcher ? rig.launcher : rig.barrage;
                idleMotion.sampleTarget = fighter.gameObject;
                idleMotion.usePlayableAnimator = true;
                idleMotion.hoverAmplitude = 0.08f;
                idleMotion.swayDegrees = 1.4f;
            }
            else
            {
                // Extreme: attach real ExtremeSkillEffects + real hand bones + all 4 skill clips & durations!
                var efx = fighter.gameObject.AddComponent<ExtremeSkillEffects>();
                efx.Initialize();
                idleMotion.extremeFx = efx;
                var smr = idleMotion.visualTarget.GetComponentInChildren<SkinnedMeshRenderer>(true);
                if (smr && smr.bones != null && smr.bones.Length > 38)
                {
                    idleMotion.leftHand = smr.bones[16];
                    idleMotion.rightHand = smr.bones[38];
                }
                var previewAnim = fighter.GetComponentInChildren<GundamLobby.LobbyPreviewAnimation>(true);
                if (previewAnim)
                {
                    previewAnim.enabled = true;
                    idleMotion.previewAnimation = previewAnim;
                    idleMotion.idleClip = previewAnim.clip;
                }
                if (prof && prof.skills != null)
                {
                    for (int s = 0; s < 4 && s < prof.skills.Length; s++)
                    {
                        idleMotion.skillClips[s] = prof.skills[s].animation;
                        idleMotion.skillDurations[s] = prof.skills[s].duration;
                    }
                }
                idleMotion.hoverAmplitude = 0.11f;
                idleMotion.swayDegrees = 1.8f;
            }

            return fighter;
        }

        public void TogglePause()
        {
            GundamGame.BattlePauseOverlay.Show();
        }

        void ShowResult(string title, string detail, string primary = null, string destination = null,
            bool showLobby = true, bool showRetry = false, bool showResume = false)
        {
            bool isOnlineMulti = GundamLobby.SortieSession.IsPvP || !string.IsNullOrEmpty(GundamLobby.SortieSession.OnlineRoomCode);
            primaryDestination = destination;
            resultTitle.text = title;
            resultDetail.text = detail;
            primaryButton.gameObject.SetActive(primary != null && !isOnlineMulti);
            primaryLabel.text = primary ?? string.Empty;
            lobbyButton.gameObject.SetActive(showLobby);
            if (retryButton) retryButton.gameObject.SetActive(showRetry && !isOnlineMulti);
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
                resultDetail.text = "Scene is not enabled in Build Settings.";
                return;
            }
            changingScene = true;
            if (GundamLobby.OnlineBattleSync.IsPvpMatch && !resultShown && !GundamLobby.OnlineBattleSync.PvpResultHandled && scenePath == StoryStage.LobbyScenePath)
            {
                GundamLobby.OnlineBattleSync.TriggerLocalPvpForfeitExit();
                return;
            }
            GundamLobby.OnlineBattleSync.NotifyLocalLeaveBattle();
            GundamLobby.SortieSession.OnlineRoomCode="";GundamLobby.SortieSession.OnlineSquadCount=1;
            resultTitle.text = "Loading";
            primaryButton.interactable = lobbyButton.interactable = false;
            if (retryButton) retryButton.interactable = false;
            if (resumeButton) resumeButton.interactable = false;
            GundamGame.SceneLoadingOverlay.Load(scenePath);
        }

        IEnumerator ApplyPracticeOpening(CharacterBattlePackage package)
        {
            yield return null;
            if (package) package.FillBurst();
        }

        void BuildPracticeToolbar(Transform parent)
        {
            bool sandbox = GundamLobby.SortieSession.IsSandbox;
            var font = stageLabel ? stageLabel.font : Resources.FindObjectsOfTypeAll<TMP_FontAsset>().FirstOrDefault();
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

            var tag = GundamLobby.ProgressionUi.Text("Mode Tag", sandbox ? "SANDBOX" : "TRAINING", bar.transform, font, 14f, 0f, 118f, 42f, 17f, GundamLobby.ProgressionUi.Cyan);
            tag.alignment = TextAlignmentOptions.MidlineLeft;
            tag.enableAutoSizing = false;

            float x = 136f;
            AddToolbarButton(bar.transform, font, "+5 BURST", x, 130f, () => { if (ActivePackage) ActivePackage.FillBurst(); });
            x += 138f;
            AddToolbarButton(bar.transform, font, "HEAL FULL", x, 134f, () => { if (ActivePackage) ActivePackage.HealPlayerFull(); });
            if (sandbox)
            {
                x += 142f;
                AddToolbarButton(bar.transform, font, "RESET ENEMIES", x, 150f, () => { if (ActivePackage) ActivePackage.ResetOpponents(); });
                x += 158f;
                AddToolbarButton(bar.transform, font, "SWITCH MAP", x, 134f, SwitchSandboxMap);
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
