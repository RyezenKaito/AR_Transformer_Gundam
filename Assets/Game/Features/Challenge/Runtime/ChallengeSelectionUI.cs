using System.Collections;
using GundamGame.Story;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace GundamGame.Challenge
{
    // Keep scene references and public entry points for existing UnityEvents.
    public sealed class ChallengeSelectionUI : MonoBehaviour
    {
        public StoryStage mercuryStage, venusStage, marsStage, jupiterStage, saturnStage;
        public ChallengeScreenView screenPrefab;
        public ChallengeSelectionTheme theme;
        public int SelectedPlanet { get; private set; }
        public StoryStage SelectedStage => StageAt(SelectedPlanet);
        public ChallengeScreenView View => view;
        public bool IsOpen => (view && view.gameObject.activeSelf) || closedAtFrame == Time.frameCount;
        public bool IsLoading => loading;
        ChallengeScreenView view;
        GameObject previousSelection;
        Coroutine transition;
        int closedAtFrame = -1;
        bool loading, hasSelection;

        public StoryStage StageAt(int id) => id switch
        {
            0 => mercuryStage, 1 => venusStage, 2 => marsStage,
            3 => jupiterStage, 4 => saturnStage, _ => null
        };
        // All authored Challenge stages are directly playable. Clear records
        // track victories; they do not gate access to the other bosses.
        public bool CanStartPlanet(int id)
        {
            var stage=StageAt(id);
            return stage&&stage.challengeBoss&&!string.IsNullOrEmpty(stage.scenePath)&&Application.CanStreamedLevelBeLoaded(stage.scenePath);
        }
        public void Open()
        {
            if (loading || (view && view.gameObject.activeSelf)) return;
            if (EventSystem.current) previousSelection = EventSystem.current.currentSelectedGameObject;
            if (!view)
            {
                view = screenPrefab ? Instantiate(screenPrefab, transform, false) : ChallengeScreenView.Create(transform, theme);
                view.Bind(this, theme);
            }
            if (transition != null) StopCoroutine(transition);
            view.gameObject.SetActive(true);
            loading = false;
            if (!hasSelection) SelectedPlanet = ChallengeProgress.HighestUnlocked;
            SelectPlanet(SelectedPlanet);
            view.ApplySafeArea();
            transition = StartCoroutine(Fade(true));
        }
        public void Close()
        {
            if (loading || !view || !view.gameObject.activeSelf) return;
            if (view.DismissSkill()) return;
            if (transition != null) StopCoroutine(transition);
            transition = StartCoroutine(Fade(false));
        }
        IEnumerator Fade(bool opening)
        {
            view.SetInput(false);
            float from = view.ContentAlpha;
            // Opaque background is independent of the content fade.
            for (float elapsed = 0; elapsed < .22f; elapsed += Time.unscaledDeltaTime)
            {
                view.SetTransition(Mathf.Lerp(from, opening ? 1 : 0, Mathf.SmoothStep(0, 1, elapsed / .22f)));
                yield return null;
            }
            view.SetTransition(opening ? 1 : 0);
            if (opening)
            {
                view.SetInput(true);
                if (EventSystem.current) EventSystem.current.SetSelectedGameObject(view.planetButtons[SelectedPlanet].gameObject);
            }
            else
            {
                view.gameObject.SetActive(false);
                closedAtFrame = Time.frameCount;
                if (EventSystem.current && previousSelection && previousSelection.activeInHierarchy)
                    EventSystem.current.SetSelectedGameObject(previousSelection);
            }
            transition = null;
        }
        public void SelectPlanet(int id)
        {
            if (loading || id < 0 || id >= 5) return;
            SelectedPlanet = id;
            hasSelection = true;
            if (view) view.Refresh(this, theme);
        }
        public void OpenCoopInvite()
        {
            var stage = SelectedStage;
            if (loading || !CanStartPlanet(SelectedPlanet) || !stage) return;
            GundamLobby.SortieSession.Mode = 2;
            GundamLobby.SortieSession.LocationIndex = SelectedPlanet;
            GundamLobby.SortieSession.LocationName = stage.challengeBoss ? stage.challengeBoss.planetName : stage.locationName;
            var dash = FindFirstObjectByType<GundamLobby.HomeLobbyDashboard>(FindObjectsInactive.Include);
            GundamLobby.OnlineSquadPanel.For(dash).Open("CHALLENGE", stage.stageId, DeployFromOnlineRoom, 4);
        }
        public void DeployFromOnlineRoom()
        {
            var room = GundamLobby.OnlineSquadPanel.LastLaunchedRoom;
            if (room != null && !string.IsNullOrEmpty(room.stageId))
            {
                for (int i = 0; i < 5; i++)
                {
                    var st = StageAt(i);
                    if (st && string.Equals(st.stageId, room.stageId, System.StringComparison.OrdinalIgnoreCase))
                    {
                        SelectedPlanet = i;
                        hasSelection = true;
                        break;
                    }
                }
            }
            DeploySelectedInternal(false);
        }
        public void DeployMercury() { SelectPlanet(0); DeploySelected(); }
        public void DeploySelected() => DeploySelectedInternal(true);
        void DeploySelectedInternal(bool notifyRoomHost)
        {
            var stage = SelectedStage;
            bool fromOnlineRoom = !notifyRoomHost && !string.IsNullOrEmpty(GundamLobby.SortieSession.OnlineRoomCode);
            if (loading || !stage || (!fromOnlineRoom && !CanStartPlanet(SelectedPlanet))) return;
            if (!GameSessionManager.EquippedGundam)
            { if (view) view.ShowMessage("Select a playable Gundam in the Lobby first."); return; }
            if (!Application.CanStreamedLevelBeLoaded(stage.scenePath))
            { if (view) view.ShowMessage("Scene is not enabled in Build Settings."); return; }
            GundamLobby.SortieSession.Mode = 2;
            GundamLobby.SortieSession.LocationIndex = SelectedPlanet;
            GundamLobby.SortieSession.LocationName = stage.challengeBoss ? stage.challengeBoss.planetName : stage.locationName;
            if (notifyRoomHost)
            {
                if (!string.IsNullOrEmpty(GundamLobby.OnlineSquadPanel.ActiveRoomCode) && GundamLobby.OnlineSquadPanel.ActivePlayerCount < 2)
                {
                    if (view) view.ShowMessage(GundamLobby.VietnameseLocalizer.IsVietnamese
                        ? $"Phòng Online [{GundamLobby.OnlineSquadPanel.ActiveRoomCode}] cần tối thiểu 2 người để bắt đầu (hoặc rời phòng để đánh đơn)!"
                        : $"Online room [{GundamLobby.OnlineSquadPanel.ActiveRoomCode}] requires at least 2 players (or leave room for solo)!");
                    return;
                }
                var squad = FindFirstObjectByType<GundamLobby.OnlineSquadPanel>(FindObjectsInactive.Include);
                if (squad) squad.NotifyExternalDeploy();
            }
            loading = true;
            if (transition != null) { StopCoroutine(transition); transition = null; }
            if (view && view.gameObject.activeInHierarchy && stage.challengeBoss)
                view.ShowLoading(stage.challengeBoss.planetName);
            StartCoroutine(LoadStage(stage.scenePath));
        }
        IEnumerator LoadStage(string path)
        {
            yield return null;
            AsyncOperation operation = null;
            try { operation = SceneManager.LoadSceneAsync(path); }
            catch (System.Exception exception) { Debug.LogException(exception, this); }
            if (operation == null)
            {
                loading = false;
                if (view) { view.Refresh(this, theme); view.ShowMessage("Unable to start. Please try again."); view.SetInput(true); }
                yield break;
            }
            while (!operation.isDone) { if (view) view.SetLoadingProgress(operation.progress); yield return null; }
        }
        void Update()
        {
            if (!view || !view.gameObject.activeSelf) return;
            view.ApplySafeArea();
            view.RefreshWallet();
            if (!loading && !GundamLobby.OnlineSquadPanel.BlocksInput && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
        }
    }
}
