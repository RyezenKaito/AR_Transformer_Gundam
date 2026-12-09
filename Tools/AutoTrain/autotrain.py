"""Overnight AutoTrain orchestrator.

Trains the three Gundam models in parallel (one process each) until a wall-clock deadline,
restarts a crashed trainer from its last checkpoint, then runs finalize.py
(ONNX export + parity + candidate-vs-production evaluation + report).

  python autotrain.py --hours 8                # the real overnight run
  python autotrain.py --smoke                  # ~6 minute end-to-end test
  python autotrain.py --hours 3 --models advisor,ppo
  python autotrain.py --resume runs/20261209_2200   # continue an interrupted night
"""
from __future__ import annotations

import argparse
import json
import os
import subprocess
import sys
import time

from common import AUTOTRAIN_DIR, RUNS_DIR, log, write_json

HERE = AUTOTRAIN_DIR
CHILD_ENV = dict(os.environ, PYTHONUTF8="1", PYTHONIOENCODING="utf-8")


def smoke_config(cfg: dict) -> dict:
    cfg = json.loads(json.dumps(cfg))
    cfg["ppo"].update(num_envs=16, rollout_steps=32, eval_every_min=1, eval_episodes=4, eval_levels=[15, 30], ckpt_every_min=1, log_every=1)
    cfg["alphazero"].update(games_per_iter=4, mcts_sims=6, eval_every_min=1, eval_episodes=2, eval_levels=[15, 30], eval_cap_sims=4, ckpt_every_min=1)
    cfg["advisor"].update(warmstart_episodes=40, episodes_per_update=12, eval_every_min=1, eval_battles=12, ckpt_every_min=1)
    return cfg


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("--hours", type=float, default=8.0)
    ap.add_argument("--models", default=None, help="comma list: advisor,ppo,alphazero")
    ap.add_argument("--init", default=None, choices=["scratch", "current"])
    ap.add_argument("--smoke", action="store_true")
    ap.add_argument("--resume", default=None, help="existing run dir to continue")
    ap.add_argument("--config", default=os.path.join(HERE, "config.json"))
    a = ap.parse_args()

    cfg = json.load(open(a.config, encoding="utf-8"))
    if a.smoke:
        cfg = smoke_config(cfg)
    pipe = cfg["pipeline"]
    models = a.models.split(",") if a.models else pipe["models"]
    init = a.init or pipe["init"]

    if a.resume:
        run_dir = os.path.abspath(a.resume)
        meta = json.load(open(os.path.join(run_dir, "run_meta.json"), encoding="utf-8"))
        deadline, models, init = meta["train_deadline"], meta["models"], meta["init"]
    else:
        name = time.strftime("%Y%m%d_%H%M") + ("_smoke" if a.smoke else "")
        run_dir = os.path.join(RUNS_DIR, name)
        os.makedirs(run_dir, exist_ok=True)
        hours = 0.1 if a.smoke else a.hours
        reserve = 1.0 if a.smoke else pipe["finalize_reserve_min"]
        deadline = time.time() + max(60.0, hours * 3600 - reserve * 60)
        write_json(os.path.join(run_dir, "run_meta.json"), {
            "started": time.strftime("%Y-%m-%d %H:%M:%S"), "hours": hours, "models": models, "init": init,
            "train_deadline": deadline, "train_deadline_local": time.strftime("%Y-%m-%d %H:%M:%S", time.localtime(deadline)),
            "smoke": a.smoke, "python": sys.version, "cpu_count": os.cpu_count()})
    cfg_path = os.path.join(run_dir, "config_effective.json")
    write_json(cfg_path, cfg)

    cpus = os.cpu_count() or 2
    threads = max(1, (cpus - 1) // max(1, len(models)))
    log("autotrain", f"run dir: {run_dir}")
    log("autotrain", f"models: {models} | init: {init} | {cpus} CPU -> {threads} thread(s)/model | train until "
                     f"{time.strftime('%H:%M:%S', time.localtime(deadline))}")

    procs, restarts, outs = {}, {m: 0 for m in models}, {}

    def launch(m: str, resume: bool) -> None:
        os.makedirs(os.path.join(run_dir, m), exist_ok=True)
        outs[m] = open(os.path.join(run_dir, m, "stdout.log"), "a", encoding="utf-8")
        cmd = [sys.executable, "-u", os.path.join(HERE, "trainers.py"), "--model", m, "--run-dir", run_dir,
               "--deadline", str(deadline), "--config", cfg_path, "--init", init, "--threads", str(threads)]
        if resume:
            cmd.append("--resume")
        procs[m] = subprocess.Popen(cmd, cwd=HERE, stdout=outs[m], stderr=subprocess.STDOUT, env=CHILD_ENV)
        log("autotrain", f"started {m} (pid {procs[m].pid}{', resume' if resume else ''})")

    for m in models:
        launch(m, resume=bool(a.resume))

    last_status = 0.0
    while procs:
        time.sleep(5)
        for m in list(procs):
            rc = procs[m].poll()
            if rc is None:
                continue
            outs[m].close()
            del procs[m]
            if rc == 0:
                log("autotrain", f"{m} finished")
            elif time.time() < deadline - 60 and restarts[m] < pipe["max_restarts"]:
                restarts[m] += 1
                log("autotrain", f"{m} crashed (code {rc}); restart {restarts[m]}/{pipe['max_restarts']} from last checkpoint")
                launch(m, resume=True)
            else:
                log("autotrain", f"{m} stopped with code {rc}; using its best checkpoint if any")
        if time.time() - last_status > 600 and procs:
            last_status = time.time()
            left = max(0, deadline - time.time()) / 60
            log("autotrain", f"still training {list(procs)} | {left:.0f} min left")

    log("autotrain", "training phase done -> finalize")
    cmd = [sys.executable, "-u", os.path.join(HERE, "finalize.py"), "--run-dir", run_dir, "--config", cfg_path,
           "--models", ",".join(models)]
    if a.smoke:
        cmd.append("--quick")
    rc = subprocess.call(cmd, cwd=HERE, env=CHILD_ENV)
    write_json(os.path.join(RUNS_DIR, "latest.json"), {"run_dir": run_dir, "finished": time.strftime("%Y-%m-%d %H:%M:%S"), "finalize_rc": rc})
    log("autotrain", f"ALL DONE (finalize code {rc}). Report: {os.path.join(run_dir, 'REPORT.md')}")
    sys.exit(rc)


if __name__ == "__main__":
    main()
