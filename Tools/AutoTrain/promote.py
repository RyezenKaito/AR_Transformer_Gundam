"""Copy gate-passing candidate models from an AutoTrain run into Unity Resources.

Close Unity first. Existing files are backed up to Tools/AutoTrain/backups/<timestamp>/.
File names stay the same, so the .meta GUIDs and every reference in Unity keep working.

  python promote.py --run latest             # promote models that passed the gate
  python promote.py --run latest --dry-run   # only show what would change
  python promote.py --run runs/X --models advisor --force
  python promote.py --rollback backups/<timestamp>
"""
from __future__ import annotations

import argparse
import json
import os
import shutil
import time

from common import ADVISOR_EXTRA_FILES, BACKUP_DIR, MODEL_FILES, RUNS_DIR, UNITY_RESOURCES, log


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("--run", default="latest")
    ap.add_argument("--models", default="advisor,ppo,alphazero")
    ap.add_argument("--force", action="store_true", help="promote even if the gate failed")
    ap.add_argument("--dry-run", action="store_true")
    ap.add_argument("--rollback", default=None, help="restore a backup folder")
    a = ap.parse_args()

    if a.rollback:
        src = os.path.abspath(a.rollback)
        allowed = set(MODEL_FILES.values()) | set(ADVISOR_EXTRA_FILES)
        for f in os.listdir(src):
            if f not in allowed:
                continue
            if not a.dry_run:
                shutil.copy2(os.path.join(src, f), os.path.join(UNITY_RESOURCES, f))
            log("promote", f"restored {f}")
        return

    run_dir = a.run
    if run_dir == "latest":
        run_dir = json.load(open(os.path.join(RUNS_DIR, "latest.json"), encoding="utf-8"))["run_dir"]
    run_dir = os.path.abspath(run_dir)
    summary = json.load(open(os.path.join(run_dir, "summary.json"), encoding="utf-8"))
    cand = os.path.join(run_dir, "candidates")
    if not os.path.isdir(UNITY_RESOURCES):
        raise SystemExit(f"Unity Resources folder not found: {UNITY_RESOURCES}")

    plan = []
    for m in a.models.split(","):
        r = summary.get(m)
        if not r:
            log("promote", f"{m}: no result in this run, skipped"); continue
        if not r["gate"]["pass"] and not a.force:
            log("promote", f"{m}: gate FAILED ({r['gate']['candidate_score']} vs {r['gate']['production_score']}), skipped"); continue
        files = [MODEL_FILES[m]] + (ADVISOR_EXTRA_FILES if m == "advisor" else [])
        plan += [f for f in files if os.path.exists(os.path.join(cand, f))]

    if not plan:
        log("promote", "nothing to promote"); return
    backup = os.path.join(BACKUP_DIR, time.strftime("%Y%m%d_%H%M%S"))
    for f in plan:
        dst = os.path.join(UNITY_RESOURCES, f)
        log("promote", f"{'[dry-run] ' if a.dry_run else ''}{f}  ->  {dst}")
        if a.dry_run:
            continue
        os.makedirs(backup, exist_ok=True)
        if os.path.exists(dst):
            shutil.copy2(dst, os.path.join(backup, f))
        shutil.copy2(os.path.join(cand, f), dst)
    if not a.dry_run:
        with open(os.path.join(backup, "PROMOTED_FROM.txt"), "w", encoding="utf-8") as fh:
            fh.write(run_dir + "\n")
        log("promote", f"done. Backup of previous files: {backup}")
        log("promote", f"undo with: python promote.py --rollback \"{backup}\"")


if __name__ == "__main__":
    main()
