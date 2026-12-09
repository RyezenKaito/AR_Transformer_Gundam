"""
Phase 2B: Expectimax-AlphaZero-lite Trainer (Dual-Head Policy-Value ResNet + Expectimax MCTS).
Implements PUCT MCTS with Chance-weighted tactical rollouts across Levels 1..30,
training the Policy-Value network on MCTS visit distributions pi_MCTS and actual battle outcomes z.
"""
from __future__ import annotations

import json
import math
import os
import time
from typing import Dict, List, Tuple

import numpy as np
import torch
import torch.nn as nn
import torch.nn.functional as F

from models import AlphaZeroPolicyValueNet
from sim_env import (
    GundamBattleSim,
    HISTORY_DIM,
    HISTORY_LEN,
    NUM_ACTIONS,
    PLAYER_ARCHETYPES,
    STATE_DIM,
    temperature_for_level,
)

OUT_DIR = os.path.dirname(os.path.abspath(__file__))
CKPT_DIR = os.path.join(OUT_DIR, "checkpoints")
REPORT_DIR = os.path.join(OUT_DIR, "Reports")


class MctsNode:
    __slots__ = ("prior", "visits", "value_sum", "children")

    def __init__(self, prior: float):
        self.prior = prior
        self.visits = 0
        self.value_sum = 0.0
        self.children: Dict[int, "MctsNode"] = {}

    @property
    def q_value(self) -> float:
        return self.value_sum / self.visits if self.visits > 0 else 0.0


class ExpectimaxAlphaZeroMcts:
    """
    Expectimax-AlphaZero MCTS using PUCT selection + stochastic Chance evaluation
    (using the simulator's opponent dodge probability estimate).
    """

    def __init__(self, net: AlphaZeroPolicyValueNet, device: torch.device, c_puct: float = 1.6):
        self.net = net
        self.device = device
        self.c_puct = c_puct

    @torch.no_grad()
    def evaluate(self, sim: GundamBattleSim) -> Tuple[np.ndarray, float]:
        s, h, m = sim.get_observation()
        ts = torch.from_numpy(s).unsqueeze(0).to(self.device)
        th = torch.from_numpy(h).unsqueeze(0).to(self.device)
        tm = torch.from_numpy(m).unsqueeze(0).to(self.device)
        logits, val = self.net(ts, th, tm)
        probs = F.softmax(logits, dim=-1).squeeze(0).cpu().numpy()
        # Enforce mask strictly
        probs = probs * m
        ssum = float(probs.sum())
        if ssum <= 1e-8:
            probs = m / max(1.0, float(m.sum()))
        else:
            probs = probs / ssum
        return probs, float(val.item())

    def search(self, root_sim: GundamBattleSim, num_sims: int, dirichlet_noise: bool = False) -> Tuple[np.ndarray, float]:
        _, _, root_mask = root_sim.get_observation()
        valid = [a for a in range(NUM_ACTIONS) if root_mask[a] > 0.5]
        if len(valid) <= 1 or num_sims <= 0:
            probs, val = self.evaluate(root_sim)
            return probs, val

        root = MctsNode(prior=1.0)
        priors, root_val = self.evaluate(root_sim)
        if dirichlet_noise:
            noise = np.random.dirichlet([0.35] * len(valid))
            for idx, a in enumerate(valid):
                priors[a] = 0.78 * priors[a] + 0.22 * noise[idx]
        for a in valid:
            root.children[a] = MctsNode(prior=float(priors[a]))

        for _ in range(num_sims):
            sim = root_sim.clone()
            node = root
            path = [node]
            acc_reward = 0.0
            depth = 0
            done = False

            # Selection
            while node.children and not done and depth < 6:
                sqrt_n = math.sqrt(max(1, node.visits))
                best_a, best_score = -1, -1e9
                for a, child in node.children.items():
                    score = child.q_value + self.c_puct * child.prior * sqrt_n / (1.0 + child.visits)
                    if score > best_score:
                        best_score = score
                        best_a = a
                _, r, done, _ = sim.step(best_a)
                acc_reward += (0.95 ** depth) * r
                node = node.children[best_a]
                path.append(node)
                depth += 1

            # Expansion + Evaluation
            if done:
                leaf_val = 1.0 if sim.bot_won else -1.0
            else:
                child_priors, net_val = self.evaluate(sim)
                _, _, cmask = sim.get_observation()
                for a in range(NUM_ACTIONS):
                    if cmask[a] > 0.5:
                        node.children[a] = MctsNode(prior=float(child_priors[a]))
                # Blend shaped tactical reward with terminal win probability estimate
                leaf_val = max(-1.0, min(1.0, 0.55 * net_val + 0.45 * math.tanh(acc_reward)))

            # Backup
            for n in path:
                n.visits += 1
                n.value_sum += leaf_val

        pi = np.zeros(NUM_ACTIONS, dtype=np.float32)
        for a, child in root.children.items():
            pi[a] = float(child.visits)
        total = float(pi.sum())
        if total > 0:
            pi /= total
        else:
            pi = priors
        return pi, root.q_value


def train_alphazero(
    iterations: int = 14,
    games_per_iter: int = 28,
    mcts_sims: int = 20,
    batch_size: int = 128,
    train_epochs: int = 6,
    lr: float = 8e-4,
    seed: int = 101,
):
    os.makedirs(CKPT_DIR, exist_ok=True)
    os.makedirs(REPORT_DIR, exist_ok=True)

    np_rng = np.random.default_rng(seed)
    torch.manual_seed(seed)
    # Batch=1 MCTS evaluations run ~10x faster on CPU (zero CUDA kernel launch latency)
    device = torch.device("cpu")
    print(f"[AlphaZero] Training on {device} | iters={iterations}, games/iter={games_per_iter}, sims={mcts_sims}", flush=True)

    net = AlphaZeroPolicyValueNet().to(device)
    optimizer = torch.optim.AdamW(net.parameters(), lr=lr, weight_decay=1e-4)
    mcts = ExpectimaxAlphaZeroMcts(net, device, c_puct=1.6)

    # Replay buffer (capped at 12,000 samples)
    replay_s: List[np.ndarray] = []
    replay_h: List[np.ndarray] = []
    replay_m: List[np.ndarray] = []
    replay_pi: List[np.ndarray] = []
    replay_z: List[float] = []
    max_replay = 12000

    history_log = []
    t0 = time.perf_counter()

    for it in range(1, iterations + 1):
        net.eval()
        wins = 0
        for g in range(games_per_iter):
            sim = GundamBattleSim(seed=seed * 1000 + it * 100 + g)
            lvl = int(np_rng.integers(1, 31))
            prof = PLAYER_ARCHETYPES[int(np_rng.integers(0, len(PLAYER_ARCHETYPES)))]
            sim.reset(level_global=lvl, profile=prof)

            ep_data = []
            ep_reward = 0.0
            while not sim.done:
                s, h, m = sim.get_observation()
                pi, _ = mcts.search(sim, num_sims=mcts_sims, dirichlet_noise=True)
                # Sample proportional to pi during early iterations for exploration
                temp = 1.0 if it <= 4 else 0.5
                p_adj = np.power(np.maximum(pi, 1e-8), 1.0 / temp) * m
                p_adj /= max(1e-8, float(p_adj.sum()))
                action = int(np_rng.choice(NUM_ACTIONS, p=p_adj))
                ep_data.append((s, h, m, pi))
                _, r, _, _ = sim.step(action)
                ep_reward += r

            if sim.bot_won:
                wins += 1
            # Outcome target combines win/loss (+1/-1) with shaped tactical efficiency
            z = float(max(-1.0, min(1.0, (0.85 if sim.bot_won else -0.85) + 0.15 * math.tanh(ep_reward * 0.35))))
            for s, h, m, pi in ep_data:
                replay_s.append(s)
                replay_h.append(h)
                replay_m.append(m)
                replay_pi.append(pi)
                replay_z.append(z)

        if len(replay_s) > max_replay:
            cut = len(replay_s) - max_replay
            replay_s = replay_s[cut:]
            replay_h = replay_h[cut:]
            replay_m = replay_m[cut:]
            replay_pi = replay_pi[cut:]
            replay_z = replay_z[cut:]

        # Train Policy-Value Net on replay buffer
        net.train()
        arr_s = np.asarray(replay_s, dtype=np.float32)
        arr_h = np.asarray(replay_h, dtype=np.float32)
        arr_m = np.asarray(replay_m, dtype=np.float32)
        arr_pi = np.asarray(replay_pi, dtype=np.float32)
        arr_z = np.asarray(replay_z, dtype=np.float32)

        n = len(arr_s)
        inds = np.arange(n)
        pol_loss_sum, val_loss_sum, batches = 0.0, 0.0, 0
        for _ in range(train_epochs):
            np_rng.shuffle(inds)
            for start in range(0, n, batch_size):
                mb = inds[start : start + batch_size]
                ts = torch.from_numpy(arr_s[mb]).to(device)
                th = torch.from_numpy(arr_h[mb]).to(device)
                tm = torch.from_numpy(arr_m[mb]).to(device)
                tpi = torch.from_numpy(arr_pi[mb]).to(device)
                tz = torch.from_numpy(arr_z[mb]).unsqueeze(-1).to(device)

                logits, pred_v = net(ts, th, tm)
                log_probs = F.log_softmax(logits, dim=-1)
                pol_loss = -(tpi * log_probs).sum(dim=-1).mean()
                val_loss = F.mse_loss(pred_v, tz)
                loss = pol_loss + val_loss

                optimizer.zero_grad()
                loss.backward()
                nn.utils.clip_grad_norm_(net.parameters(), 1.0)
                optimizer.step()

                pol_loss_sum += float(pol_loss.item())
                val_loss_sum += float(val_loss.item())
                batches += 1

        elapsed = time.perf_counter() - t0
        rec = {
            "iter": it,
            "replay_size": n,
            "selfplay_win_pct": round(100.0 * wins / float(games_per_iter), 2),
            "policy_loss": round(pol_loss_sum / max(1, batches), 4),
            "value_loss": round(val_loss_sum / max(1, batches), 4),
            "elapsed_s": round(elapsed, 2),
        }
        history_log.append(rec)
        print(
            f"[AlphaZero] iter {it:2d}/{iterations} | replay={n:5d} | win={rec['selfplay_win_pct']:5.1f}% | "
            f"pol_loss={rec['policy_loss']:.3f} | val_loss={rec['value_loss']:.3f} | {elapsed:.1f}s"
        )

    ckpt_path = os.path.join(CKPT_DIR, "alphazero_bot.pt")
    torch.save(net.state_dict(), ckpt_path)
    log_path = os.path.join(REPORT_DIR, "alphazero_training_log.json")
    with open(log_path, "w", encoding="utf-8") as f:
        json.dump(history_log, f, indent=2)
    print(f"[AlphaZero] Saved checkpoint -> {ckpt_path}")
    return net


if __name__ == "__main__":
    train_alphazero()
