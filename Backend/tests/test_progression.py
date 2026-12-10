"""Route policy tests; no live server or player profiles are touched."""
import sys
import unittest
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from app.progression import can_enter, tutorial_credit


class ProgressionTests(unittest.TestCase):
    def test_new_and_skipped_accounts_start_at_one_one(self):
        for status in (0, 1, 3):
            save = {"tutorialStatus": status, "clearedStages": []}
            opened = [f"{c}-{s}" for c in range(1, 7) for s in range(1, 6) if can_enter(f"{c}-{s}", save)]
            self.assertEqual(["1-1"], opened)

    def test_every_story_stage_requires_all_predecessors(self):
        route = [f"{c}-{s}" for c in range(1, 7) for s in range(1, 6)]
        for completed in range(31):
            save = {"clearedStages": route[:completed]}
            for index, stage in enumerate(route):
                self.assertEqual(index <= completed, can_enter(stage, save), (completed, stage))
        self.assertFalse(can_enter("2-1", {"clearedStages": ["1-5"]}))

    def test_graduation_opens_only_first_stage_of_chapter_two(self):
        save = {"tutorialStatus": 2, "tutorialFlags": ["done_battle", "done_shop", "done_equip"]}
        self.assertTrue(can_enter("2-1", save))
        self.assertFalse(can_enter("2-2", save))
        self.assertFalse(can_enter("3-1", save))
        self.assertNotIn("clearedStages", save)  # No fake victory or reward records.
        save["clearedStages"] = [f"2-{i}" for i in range(1, 6)]
        self.assertTrue(can_enter("3-1", save))

    def test_partial_or_skipped_tutorial_does_not_grant_credit(self):
        for save in ({"tutorialStatus": 2, "tutorialFlags": ["done_battle"]},
                     {"tutorialStatus": 3, "tutorialFlags": ["done_battle", "done_shop", "done_equip"]}):
            self.assertFalse(tutorial_credit(save))
            self.assertFalse(can_enter("2-1", save))

    def test_tutorial_replay_keeps_previously_earned_credit(self):
        save = {"tutorialStatus": 3, "tutorialFlags": ["story_chapter1_credit"]}
        self.assertTrue(can_enter("2-1", save))
        self.assertFalse(can_enter("2-2", save))

    def test_challenge_is_separate_sequential_and_normalized(self):
        for done in range(7):
            save = {"clearedStages": [f"CH-0{i}" for i in range(1, done + 1)],
                    "tutorialStatus": 2, "tutorialFlags": ["done_battle", "done_shop", "done_equip"]}
            for tier in range(1, 7):
                self.assertEqual(tier <= done + 1, can_enter(f" ch-0{tier} ", save))
        self.assertFalse(can_enter("CH-3", {"clearedStages": ["CH-2"]}))

    def test_invalid_stage_never_opens(self):
        for stage in ("CH-0", "CH-7", "0-1", "7-1", "1-0", "1-6", "", "foo"):
            self.assertFalse(can_enter(stage, {}), stage)


if __name__ == "__main__":
    unittest.main()
