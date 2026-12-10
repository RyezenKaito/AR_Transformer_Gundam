"""Campaign and Challenge route policy; no client/UI state is trusted here."""
import re

TUTORIAL_CREDIT = "story_chapter1_credit"


def normalize(stage_id):
    value = str(stage_id or "").strip().upper()
    if re.fullmatch(r"CH-\d+", value):
        return f"CH-{int(value[3:])}"
    return value


def tutorial_credit(save):
    flags = set(save.get("tutorialFlags") or [])
    return TUTORIAL_CREDIT in flags or (
        save.get("tutorialStatus") == 2
        and {"done_battle", "done_shop", "done_equip"}.issubset(flags)
    )


def can_enter(stage_id, save):
    stage = normalize(stage_id)
    cleared = {normalize(s) for s in save.get("clearedStages", []) if isinstance(s, str)}
    if re.fullmatch(r"CH-\d+", stage):
        tier = int(stage[3:])
        return 1 <= tier <= 6 and all(f"CH-{i}" in cleared for i in range(1, tier))
    match = re.fullmatch(r"([1-6])-([1-5])", stage)
    if not match:
        return False
    chapter, level = map(int, match.groups())
    credit = tutorial_credit(save)
    return all(
        c == 1 and credit or f"{c}-{s}" in cleared
        for c in range(1, chapter + 1)
        for s in range(1, level if c == chapter else 6)
    )
