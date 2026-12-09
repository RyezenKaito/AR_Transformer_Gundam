using System;
using System.Linq;
using GundamGame.CombatDemo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GundamLobby.Editor
{
    public static class SwitchGundamRosterAuthoring
    {
        public const string RosterPath = "Assets/Game/Features/MainMenu/Lobby/EnglishMigration/PlayableRoster.asset";
        static readonly string[] Ids = { PlayerSelectionData.UnicornId, PlayerSelectionData.RougeId, PlayerSelectionData.ExtremeId };

        // The source catalog also contains bosses and unfinished units. Never bind it by index to playable cards.
        public static StrikerCatalog Apply(StrikerSelectionController selection)
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before updating the roster.");
            var source = AssetDatabase.LoadAssetAtPath<StrikerCatalog>("Assets/Game/Features/MainMenu/Lobby/Striker/StrikerCatalog.asset");
            var roster = AssetDatabase.LoadAssetAtPath<StrikerCatalog>(RosterPath);
            if (!source || !roster) throw new InvalidOperationException("Missing source or playable catalog.");
            var cards = Resources.FindObjectsOfTypeAll<StrikerRosterCard>()
                .Where(c => c.owner == selection && c.gameObject.scene == selection.gameObject.scene).ToArray();
            var chosen = Ids.Select(id => cards.Single(c => c.name == "Choose " + id)).ToArray();
            var units = Ids.Select(id =>
            {
                var previous = roster.units.FirstOrDefault(u => u.id == id) ?? source.units.First(u => u.id == id);
                var unit = JsonUtility.FromJson<StrikerDefinition>(JsonUtility.ToJson(previous));
                var profile = PlayerSelectionData.Load(id);
                if (!profile || profile.skills.Length != 4 || !profile.combatPrefab)
                    throw new InvalidOperationException("Missing playable skill package: " + id);
                unit.prefab = AssetDatabase.LoadAssetAtPath<GameObject>(UIIntegrationAuthoring.Folder + "/Prefabs/" + id + "_AnimatedPreview.prefab");
                if (!unit.prefab) throw new InvalidOperationException("Missing animated preview: " + id);
                unit.hp = profile.maxHealth; unit.armor = profile.maxArmor; unit.attack = profile.attack;
                unit.defense = profile.defense; unit.speed = profile.speed; unit.breakDamage = profile.breakDamage;
                unit.skillNames = profile.skills.Select(s => s.displayName).ToArray();
                unit.burstCosts = profile.skills.Select(s => s.burstCost).ToArray();
                if (id == PlayerSelectionData.ExtremeId)
                {
                    var art = AssetDatabase.LoadAssetAtPath<RougeHudArt>("Assets/Game/Features/Characters/Extreme/UI/Extreme HUD Art.asset");
                    if (!art || !art.playerPortrait) throw new InvalidOperationException("Missing Extreme portrait.");
                    unit.displayName = "EXTREME GUNDAM (ONEX)";
                    unit.code = "EXA / ON"; unit.role = "RESONANCE ATTACKER"; unit.gradeBadge = profile.gradeBadge;
                    unit.portrait = unit.cardPortrait = art.playerPortrait;
                }
                return unit;
            }).ToArray();
            Undo.RecordObject(roster, "Update playable Gundam roster");
            roster.units = units;
            Undo.RecordObject(selection, "Bind playable Gundam roster");
            selection.catalog = roster; selection.cards = chosen; selection.defaultIndex = 0;
            foreach (var card in cards)
            {
                Undo.RecordObject(card.gameObject, "Update roster visibility");
                card.gameObject.SetActive(chosen.Contains(card));
            }
            for (int i = 0; i < chosen.Length; i++)
            {
                var card = chosen[i];
                Undo.RecordObject(card, "Bind Gundam card");
                card.owner = selection; card.index = i;
                var rect = (RectTransform)card.transform;
                Undo.RecordObject(rect, "Position Gundam card");
                // The roster has a layout group, so sibling order must match the catalog too.
                rect.SetAsLastSibling();
                rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1);
                rect.anchoredPosition = new Vector2(0, -86 * i); rect.sizeDelta = new Vector2(442, 78);
                var titleSize = card.titleLabel.rectTransform.sizeDelta;
                card.titleLabel.rectTransform.sizeDelta = new Vector2(180, titleSize.y);
                card.titleLabel.enableAutoSizing = true; card.titleLabel.fontSizeMin = 12; card.titleLabel.fontSizeMax = 22;
                card.Bind(units[i], i == 0, i == 0);
                foreach (var component in card.GetComponentsInChildren<Component>(true))
                {
                    if (!component) continue;
                    EditorUtility.SetDirty(component);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(component);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(component.gameObject);
                }
                EditorUtility.SetDirty(card);
            }
            EditorUtility.SetDirty(roster); EditorUtility.SetDirty(selection);
            EditorSceneManager.MarkSceneDirty(selection.gameObject.scene);
            return roster;
        }

        [MenuItem("Gundam/Lobby/Repair Playable Switch Roster")]
        public static void Repair()
        {
            var selection = UnityEngine.Object.FindFirstObjectByType<StrikerSelectionController>(FindObjectsInactive.Include);
            if (!selection || selection.gameObject.scene.path != UIIntegrationAuthoring.ScenePath)
                throw new InvalidOperationException("Open HomeLobby before repairing the Switch Gundam roster.");
            Apply(selection);
            EditorSceneManager.SaveScene(selection.gameObject.scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Switch Gundam: Unicorn / Strike Rouge / Extreme (ONEX), with matching animated previews and combat profiles.");
        }
    }
}
