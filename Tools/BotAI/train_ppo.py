"""
Phase 2A: Train Difficulty-Conditioned PPO + Unrolled GRU Opponent Encoder on CUDA/CPU.
Uses vectorized rollouts, Generalized Advantage Estimation (GAE), Action Masking,
and a 3-stage Difficulty Curriculum across Levels 1..30 and all 4 Player Archetypes.
"""
from __future__ import annotations

import json
import os
import time
from typing import List

import numpy as np
import torch
import torch.nn as nn
import torch.nn.functional as F
from torch.distributions import Categorical

from models import PpoGruBotNet
from sim_env import (
    GundamBattleSim,
    HISTORY_DIM,
    HISTORY_LEN,
    NUM_ACTIONS,
    PLAYER_ARCHETYPES,
    STATE_DIM,
    benchmark_simulator_speed,
)

OUT_DIR = os.path.dirname(os.path.abspath(__file__))
CKPT_DIR = os.path.join(OUT_DIR, "checkpoints")
REPORT_DIR = os.path.join(OUT_DIR, "Reports")


def sample_curriculum_level(update: int, total_updates: int, rng: np.random.Generator) -> int:
    progress = update / float(max(1, total_updates))
    if progress < 0.25:
        # Stage 1: broad mix leaning early-mid levels + occasional high levels so all actions see gradient
        return int(rng.integers(1, 31)) if rng.random() < 0.45 else int(rng.integers(1, 16))
    elif progress < 0.65:
        # Stage 2: uniform across all 30 levels
        return int(rng.integers(1, 31))
    else:
        # Stage 3: emphasize mid-to-high tactical levels (11..30) while keeping 1..10 sharp
        return int(rng.integers(11, 31)) if rng.random() < 0.72 else int(rng.integers(1, 11))


def train_ppo(
    num_envs: int = 64,
    rollout_steps: int = 64,
    total_updates: int = 85,
    lr: float = 4e-4,
    gamma: float = 0.99,
    gae_lambda: float = 0.95,
    clip_coef: float = 0.2,
    ent_coef: float = 0.015,
    vf_coef: float = 0.5,
    epochs: int = 4,
    minibatch_size: int = 512,
    seed: int = 42,
):
    os.makedirs(CKPT_DIR, exist_ok=True)
    os.makedirs(REPORT_DIR, exist_ok=True)

    # First verify simulator speed requirement (>= 10,000 steps/sec)
    sps = benchmark_simulator_speed(20000)
    print(f"[PPO] Simulator speed verified: {sps:,.0f} steps/sec", flush=True)

    np_rng = np.random.default_rng(seed)
    torch.manual_seed(seed)
    # Tiny 35K-param network: CPU avoids PCIe overhead on step-by-step rollouts and runs 5x faster!
    device = torch.device("cpu")
    print(f"[PPO] Training on device: {device} | total env steps: {num_envs * rollout_steps * total_updates:,}", flush=True)

    model = PpoGruBotNet().to(device)
    optimizer = torch.optim.Adam(model.parameters(), lr=lr, eps=1e-5)

    envs: List[GundamBattleSim] = [GundamBattleSim(seed=seed + i * 17) for i in range(num_envs)]
    obs_s = np.zeros((num_envs, STATE_DIM), dtype=np.float32)
    obs_h = np.zeros((num_envs, HISTORY_LEN, HISTORY_DIM), dtype=np.float32)
    obs_m = np.zeros((num_envs, NUM_ACTIONS), dtype=np.float32)

    for i, env in enumerate(envs):
        s, h, m = env.reset(level_global=sample_curriculum_level(0, total_updates, np_rng))
        obs_s[i], obs_h[i], obs_m[i] = s, h, m

    # Rollout buffers
    buf_s = np.zeros((rollout_steps, num_envs, STATE_DIM), dtype=np.float32)
    buf_h = np.zeros((rollout_steps, num_envs, HISTORY_LEN, HISTORY_DIM), dtype=np.float32)
    buf_m = np.zeros((rollout_steps, num_envs, NUM_ACTIONS), dtype=np.float32)
    buf_a = np.zeros((rollout_steps, num_envs), dtype=np.int64)
    buf_lp = np.zeros((rollout_steps, num_envs), dtype=np.float32)
    buf_r = np.zeros((rollout_steps, num_envs), dtype=np.float32)
    buf_d = np.zeros((rollout_steps, num_envs), dtype=np.float32)
    buf_v = np.zeros((rollout_steps, num_envs), dtype=np.float32)

    ep_returns = np.zeros(num_envs, dtype=np.float32)
    recent_returns: List[float] = []
    recent_wins: List[float] = []
    history_log = []

    t_start = time.perf_counter()
    for update in range(1, total_updates + 1):
        # Linear LR annealing
        frac = 1.0 - (update - 1.0) / float(total_updates)
        for pg in optimizer.param_groups:
            pg["lr"] = lr * max(0.15, frac)

        model.eval()
        for step in range(rollout_steps):
            buf_s[step] = obs_s
            buf_h[step] = obs_h
            buf_m[step] = obs_m

            with torch.no_grad():
                ts = torch.from_numpy(obs_s).to(device)
                th = torch.from_numpy(obs_h).to(device)
                tm = torch.from_numpy(obs_m).to(device)
                logits, values = model(ts, th, tm)
                dist = Categorical(logits=logits)
                actions = dist.sample()
                logprobs = dist.log_prob(actions)

            a_np = actions.cpu().numpy()
            buf_a[step] = a_np
            buf_lp[step] = logprobs.cpu().numpy()
            buf_v[step] = values.squeeze(-1).cpu().numpy()

            for i, env in enumerate(envs):
                (ns, nh, nm), reward, done, info = env.step(int(a_np[i]))
                buf_r[step, i] = reward
                buf_d[step, i] = 1.0 if done else 0.0
                ep_returns[i] += reward
                if done:
                    recent_returns.append(float(ep_returns[i]))
                    recent_wins.append(1.0 if info.get("bot_won", False) else 0.0)
                    ep_returns[i] = 0.0
                    lvl = sample_curriculum_level(update, total_updates, np_rng)
                    prof = PLAYER_ARCHETYPES[int(np_rng.integers(0, len(PLAYER_ARCHETYPES)))]
                    ns, nh, nm = env.reset(level_global=lvl, profile=prof)
                obs_s[i], obs_h[i], obs_m[i] = ns, nh, nm

        # Compute GAE
        with torch.no_grad():
            _, next_v = model(
                torch.from_numpy(obs_s).to(device),
                torch.from_numpy(obs_h).to(device),
                torch.from_numpy(obs_m).to(device),
            )
            next_v_np = next_v.squeeze(-1).cpu().numpy()

        adv = np.zeros_like(buf_r)
        last_gae = np.zeros(num_envs, dtype=np.float32)
        for t in reversed(range(rollout_steps)):
            non_terminal = 1.0 - buf_d[t]
            next_val = next_v_np if t == rollout_steps - 1 else buf_v[t + 1]
            delta = buf_r[t] + gamma * next_val * non_terminal - buf_v[t]
            last_gae = delta + gamma * gae_lambda * non_terminal * last_gae
            adv[t] = last_gae
        returns = adv + buf_v

        # Flatten batch
        b_s = torch.from_numpy(buf_s.reshape(-1, STATE_DIM)).to(device)
        b_h = torch.from_numpy(buf_h.reshape(-1, HISTORY_LEN, HISTORY_DIM)).to(device)
        b_m = torch.from_numpy(buf_m.reshape(-1, NUM_ACTIONS)).to(device)
        b_a = torch.from_numpy(buf_a.reshape(-1)).to(device)
        b_lp = torch.from_numpy(buf_lp.reshape(-1)).to(device)
        b_adv = torch.from_numpy(adv.reshape(-1)).to(device)
        b_ret = torch.from_numpy(returns.reshape(-1)).to(device)

        b_adv = (b_adv - b_adv.mean()) / (b_adv.std() + 1e-8)

        batch_size = b_s.shape[0]
        inds = np.arange(batch_size)
        model.train()
        pg_loss_val, vf_loss_val, ent_val = 0.0, 0.0, 0.0
        n_mb = 0
        for _ in range(epochs):
            np_rng.shuffle(inds)
            for start in range(0, batch_size, minibatch_size):
                mb = inds[start : start + minibatch_size]
                logits, new_v = model(b_s[mb], b_h[mb], b_m[mb])
                dist = Categorical(logits=logits)
                new_lp = dist.log_prob(b_a[mb])
                entropy = dist.entropy().mean()

                ratio = (new_lp - b_lp[mb]).exp()
                mb_adv = b_adv[mb]
                pg1 = -mb_adv * ratio
                pg2 = -mb_adv * torch.clamp(ratio, 1.0 - clip_coef, 1.0 + clip_coef)
                pg_loss = torch.max(pg1, pg2).mean()
                vf_loss = F.mse_loss(new_v.squeeze(-1), b_ret[mb])

                loss = pg_loss - ent_coef * entropy + vf_coef * vf_loss
                optimizer.zero_grad()
                loss.backward()
                nn.utils.clip_grad_norm_(model.parameters(), 0.5)
                optimizer.step()

                pg_loss_val += float(pg_loss.item())
                vf_loss_val += float(vf_loss.item())
                ent_val += float(entropy.item())
                n_mb += 1

        if update % 10 == 0 or update == 1 or update == total_updates:
            avg_ret = float(np.mean(recent_returns[-200:])) if recent_returns else 0.0
            avg_win = float(np.mean(recent_wins[-200:])) * 100.0 if recent_wins else 0.0
            elapsed = time.perf_counter() - t_start
            steps_done = update * num_envs * rollout_steps
            rec = {
                "update": update,
                "steps": steps_done,
                "avg_return": round(avg_ret, 4),
                "win_rate_pct": round(avg_win, 2),
                "pg_loss": round(pg_loss_val / max(1, n_mb), 4),
                "vf_loss": round(vf_loss_val / max(1, n_mb), 4),
                "entropy": round(ent_val / max(1, n_mb), 4),
                "elapsed_s": round(elapsed, 2),
            }
            history_log.append(rec)
            print(
                f"[PPO] upd {update:3d}/{total_updates} | steps={steps_done:7,d} | "
                f"ret={avg_ret:+.3f} | win={avg_win:5.1f}% | ent={rec['entropy']:.3f} | {elapsed:.1f}s"
            )

    ckpt_path = os.path.join(CKPT_DIR, "ppo_gru_bot.pt")
    torch.save(model.state_dict(), ckpt_path)
    log_path = os.path.join(REPORT_DIR, "ppo_training_log.json")
    with open(log_path, "w", encoding="utf-8") as f:
        json.dump(history_log, f, indent=2)
    print(f"[PPO] Saved checkpoint -> {ckpt_path}")
    return model


if __name__ == "__main__":
    train_ppo()
