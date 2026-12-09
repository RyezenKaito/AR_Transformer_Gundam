using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GundamGame;
using GundamGame.CombatDemo;
using GundamGame.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GundamLobby.Editor
{
    [InitializeOnLoad]
    public static class SwitchGundamRosterValidation
    {
        const string Flag = "SwitchGundam.RosterQA", Folder = "Docs/Reports/SwitchGundamFix";
        static readonly string[] Ids = { "Unicorn", "StrikeRouge", "Extreme" };
        static readonly string[] Keys = { PlayerSelectionData.PreferenceKey, PlayerProgress.SaveKey, CloudSyncClient.UrlPrefKey, CloudSyncClient.PlayerIdPrefKey };
        static readonly List<string> Lines = new();
        static readonly Stack<IEnumerator> Steps = new();
        static double deadline;
        static bool finished;
        static SwitchGundamRosterValidation()
        {
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += Mode;
        }

        [MenuItem("Gundam/Lobby/Validate Playable Switch Roster")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Stop Play Mode and save scene changes first.");
            Directory.CreateDirectory(Folder);
            foreach (var key in Keys)
            {
                SessionState.SetBool(Flag + key + ".had", PlayerPrefs.HasKey(key));
                SessionState.SetString(Flag + key, PlayerPrefs.GetString(key, ""));
            }
            SessionState.SetBool(Flag, true);
            PlayerPrefs.SetString(CloudSyncClient.UrlPrefKey, "http://127.0.0.1:18761");
            PlayerPrefs.SetString(CloudSyncClient.PlayerIdPrefKey, "local_switch_qa");
            var save = JsonUtility.FromJson<PlayerProgress.SaveData>(PlayerProgress.ExportJson());
            foreach (var id in Ids) if (!save.gundams.Contains(id)) save.gundams.Add(id);
            PlayerPrefs.SetString(PlayerProgress.SaveKey, JsonUtility.ToJson(save));
            PlayerProgress.Reload(); PlayerSelectionData.Equip("Unicorn");
            EditorSceneManager.OpenScene(UIIntegrationAuthoring.ScenePath);
            EditorApplication.isPlaying = true;
        }

        static void Mode(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Flag, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                Lines.Clear(); Steps.Clear(); finished = false; deadline = EditorApplication.timeSinceStartup + 150;
                Application.logMessageReceived += Log;
                Steps.Push(CheckFlow());
            }
            if (state != PlayModeStateChange.EnteredEditMode) return;
            Application.logMessageReceived -= Log;
            foreach (var key in Keys)
            {
                if (SessionState.GetBool(Flag + key + ".had", false)) PlayerPrefs.SetString(key, SessionState.GetString(Flag + key, ""));
                else PlayerPrefs.DeleteKey(key);
            }
            PlayerPrefs.Save(); PlayerProgress.Reload();
            SessionState.SetBool(Flag, false); Steps.Clear();
            if (!finished) Lines.Add("FAIL: validation interrupted");
            Lines.Add("RESTORED: original selection, ownership/progression, cloud endpoint and player ID.");
            File.WriteAllLines(Folder + "/Validation.txt", Lines);
            EditorSceneManager.OpenScene(UIIntegrationAuthoring.ScenePath);
        }

        static void Log(string message, string trace, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) Lines.Add("UNITY ERROR: " + message);
        }
        static void Check(bool value, string message)
        {
            if (!value) throw new InvalidOperationException(message);
            Lines.Add("PASS: " + message);
        }
        static void Tick()
        {
            if (!EditorApplication.isPlaying || !SessionState.GetBool(Flag, false) || Steps.Count == 0) return;
            try
            {
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Switch validation timeout");
                var step = Steps.Peek();
                if (!step.MoveNext()) Steps.Pop();
                else if (step.Current is IEnumerator nested) Steps.Push(nested);
                if (Steps.Count > 0) return;
                Check(!Lines.Any(l => l.StartsWith("UNITY ERROR:")), "No Unity errors during roster and deployment checks");
                Lines.Add("RESULT: PASS"); finished = true; EditorApplication.isPlaying = false;
            }
            catch (Exception error)
            {
                Lines.Add("FAIL: " + error); finished = true; Steps.Clear(); EditorApplication.isPlaying = false;
            }
            File.WriteAllLines(Folder + "/Validation.txt", Lines);
        }
        static IEnumerator Pause(double seconds)
        {
            double until = EditorApplication.timeSinceStartup + seconds;
            while (EditorApplication.timeSinceStartup < until) yield return null;
        }
        static Mesh[] Meshes(GameObject model) => model.GetComponentsInChildren<MeshFilter>(true).Select(f => f.sharedMesh)
            .Concat(model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(r => r.sharedMesh)).Where(m => m).ToArray();
        static IEnumerator CheckFlow()
        {
            yield return Pause(2);
            // Disable the isolated local client; no real profile data or test ownership is uploaded.
            if (CloudSyncClient.Instance) UnityEngine.Object.Destroy(CloudSyncClient.Instance.gameObject);
            var selection = UnityEngine.Object.FindAnyObjectByType<StrikerSelectionController>();
            Check(selection && selection.catalog.units.Select(u => u.id).SequenceEqual(Ids), "Playable catalog = Unicorn / StrikeRouge / Extreme; no SkyDefender");
            Check(selection.cards.Length == 3, "Exactly three bound roster cards");
            for (int i = 0; i < Ids.Length; i++)
            {
                var id = Ids[i]; var unit = selection.catalog.units[i]; var card = selection.cards[i];
                selection.Open(); yield return Pause(.25);
                Canvas.ForceUpdateCanvases();
                var rect = (RectTransform)card.transform;
                var point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
                Check(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<StrikerRosterCard>() == card, id + " card is visible and receives pointer raycasts");
                card.GetComponent<Button>().onClick.Invoke(); yield return Pause(.35);
                Check(card.index == i && selection.SelectedIndex == i && selection.PreviewModel, id + " card selects its own model");
                if (i > 0) Check(selection.cards[i-1].transform.GetSiblingIndex() < card.transform.GetSiblingIndex(), id + " card order matches roster order");
                Check(selection.nameLabel.text == unit.displayName && card.titleLabel.text == unit.displayName && card.portrait.sprite == unit.CardPortrait,
                    id + " title and portrait match selected unit");
                var expectedMeshes = Meshes(unit.prefab);
                var actualMeshes = Meshes(selection.PreviewModel);
                Check(expectedMeshes.SequenceEqual(actualMeshes) && expectedMeshes.Any(), id + " preview uses correct prefab meshes");
                var profile = PlayerSelectionData.Load(id);
                for (int s = 0; s < 4; s++) Check(selection.statValues[6 + s].text == profile.skills[s].displayName + "  /  " + profile.skills[s].burstCost + " BURST", id + " skill " + (s + 1) + " matches combat profile");
                if (id != "Unicorn")
                {
                    var animation = selection.PreviewModel.GetComponent<LobbyPreviewAnimation>();
                    Check(animation && animation.IsPlaying && animation.unitId == id, id + " native idle animation is playing");
                    float before = animation.PlaybackTime; yield return Pause(.3);
                    Check(!Mathf.Approximately(before, animation.PlaybackTime), id + " animation advances over time");
                }
                if (id != "Unicorn") ScreenCapture.CaptureScreenshot(Folder + "/" + id + "_Switch.png");
                yield return Pause(.35);
                selection.ConfirmSelection();
                Check(!selection.IsOpen && PlayerSelectionData.EquippedId == id && GameSessionManager.EquippedGundam == profile,
                    id + " equip updates selection and session profile without fallback");
                var request = GameSessionManager.LoadEquippedGundamAsync();
                while (!request.isDone) yield return null;
                Check(request.asset == profile, id + " dynamic loading resolves correct combat package");
            }
            Check(PlayerProgress.EquippedSkin("Extreme") == 0, "ONEX uses its own default skin, independent of Rouge");
            SortieSession.Mode = 3;
            var operation = SceneManager.LoadSceneAsync("Assets/Game/Scenes/Story/Stage_1_1.unity");
            while (!operation.isDone) yield return null;
            StoryBattleController story;
            do { yield return null; story = UnityEngine.Object.FindAnyObjectByType<StoryBattleController>(); } while (!story || !story.ActivePackage);
            yield return Pause(1);
            var package = story.ActivePackage;
            Check(package.extreme && package.player && package.battleCamera && package.extreme.Hud,
                "Equipped ONEX deploys to Stage 1-1 with player, camera and full native HUD");
            foreach (var fighter in package.Opponents.Append(package.player))
            {
                var point = package.battleCamera.WorldToViewportPoint(fighter.AimPoint);
                Check(point.z > 0 && point.x > 0 && point.x < 1 && point.y > 0 && point.y < 1,
                    "Story camera keeps " + fighter.displayName + " in battlefield view");
            }
            package.SetEnemiesFrozenForTest(true); package.FillBurst();
            Check(package.extreme.Burst == 5, "ONEX Burst refills through shared battle package");
            var battle = package.extreme;
            var target = battle.Target; int hp = target.Health; float armor = target.Armor;
            battle.SelectSkill(0); battle.ExecuteSelected();
            Check(battle.IsCasting, "Deployed ONEX can execute EXA Pulse");
            while (battle.IsCasting) yield return null;
            Check(target.Health < hp || target.Armor < armor, "ONEX EXA Pulse resolves against stage enemy");
            ScreenCapture.CaptureScreenshot(Folder + "/Extreme_Stage1_1.png"); yield return Pause(.3);
        }
    }
}
