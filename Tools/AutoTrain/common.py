"""Shared paths and helpers for the overnight AutoTrain pipeline.

The pipeline reuses the team's existing simulators and model definitions in
Tools/BotAI and Tools/SkillAdvisorAI without modifying them.
"""
from __future__ import annotations

import datetime as _dt
import importlib
import json
import os
import sys
import time

AUTOTRAIN_DIR = os.path.dirname(os.path.abspath(__file__))
TOOLS_DIR = os.path.dirname(AUTOTRAIN_DIR)
PROJECT_ROOT = os.path.dirname(TOOLS_DIR)
BOTAI_DIR = os.path.join(TOOLS_DIR, "BotAI")
ADVISOR_DIR = os.path.join(TOOLS_DIR, "SkillAdvisorAI")
RUNS_DIR = os.path.join(AUTOTRAIN_DIR, "runs")
BACKUP_DIR = os.path.join(AUTOTRAIN_DIR, "backups")
UNITY_RESOURCES = os.path.join(
    PROJECT_ROOT, "Assets", "Game", "Features", "World", "TurnBasedBattle", "AI", "Resources"
)

MODEL_FILES = {
    "ppo": "GundamBotPolicy.onnx",
    "alphazero": "GundamAlphaZeroNet.onnx",
    "advisor": "GundamSkillAdvisor.onnx",
}
ADVISOR_EXTRA_FILES = ["AdvisorCalibration.json", "AdvisorParityVectors.json"]

for _p in (BOTAI_DIR, ADVISOR_DIR):
    if _p not in sys.path:
        sys.path.insert(0, _p)


def now_str() -> str:
    return _dt.datetime.now().strftime("%Y-%m-%d %H:%M:%S")


def log(tag: str, msg: str) -> None:
    print(f"[{now_str()}] [{tag}] {msg}", flush=True)


def append_jsonl(path: str, record: dict) -> None:
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "a", encoding="utf-8") as f:
        f.write(json.dumps(record, ensure_ascii=False) + "\n")


def read_jsonl(path: str) -> list:
    if not os.path.exists(path):
        return []
    out = []
    with open(path, "r", encoding="utf-8") as f:
        for line in f:
            line = line.strip()
            if line:
                try:
                    out.append(json.loads(line))
                except json.JSONDecodeError:
                    pass
    return out


def write_json(path: str, data) -> None:
    os.makedirs(os.path.dirname(path), exist_ok=True)
    tmp = path + ".tmp"
    with open(tmp, "w", encoding="utf-8") as f:
        json.dump(data, f, indent=2, ensure_ascii=False)
    os.replace(tmp, path)


def import_advisor_eval(redirect_dir: str):
    """Import eval_and_export_advisor without letting it create or write the stale
    Assets/TurnBasedBattle/AI/Resources folder; every file it writes goes to redirect_dir."""
    real_makedirs = os.makedirs

    def guarded(path, *a, **k):
        if "TurnBasedBattle" in str(path) and "Game" not in str(path):
            return None
        return real_makedirs(path, *a, **k)

    os.makedirs = guarded
    try:
        mod = importlib.import_module("eval_and_export_advisor")
    finally:
        os.makedirs = real_makedirs
    os.makedirs(redirect_dir, exist_ok=True)
    mod.UNITY_RESOURCES_DIR = redirect_dir
    mod.REPORT_DIR = redirect_dir
    mod.EXPORT_DIR = redirect_dir
    return mod


class Deadline:
    def __init__(self, end_epoch: float):
        self.end = float(end_epoch)

    def remaining(self) -> float:
        return self.end - time.time()

    def expired(self) -> bool:
        return self.remaining() <= 0
