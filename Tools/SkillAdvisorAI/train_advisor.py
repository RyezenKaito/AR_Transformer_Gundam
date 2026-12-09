"""
PPO + GAE + Multi-Task (Dueling Q + Win Probability + Skill-Conditioned XAI) Trainer
for AR_Transformer_Gundam Deep Tactical Skill Advisor v2.0.
Runs on CUDA if available (falls back cleanly to CPU).
"""
from __future__ import annotations

import json
import os
import time
from typing import Dict, List

import numpy as np
import torch
import torch.nn as nn
import torch.nn.functional as F

from advisor_env import (
    GundamAdvisorBattleEnv,
    HISTORY_DIM,
    HISTORY_LEN,
    NUM_REASONS,
    NUM_SKILLS,
    STATE_DIM,
    choose_rule_based_action,
)
from advisor_model import PlayerSkillAdvisorNet

TOOL_DIR = os.path.dirname(os.path.abspath(__file__))
CKPT_DIR = os.path.join(TOOL_DIR, "checkpoints")
REPORT_DIR = os.path.join(TOOL_DIR, "Reports")
os.makedirs(CKPT_DIR, exist_ok=True)
os.makedirs(REPORT_DIR, exist_ok=True)


def compute_gae(rewards: List[float], values: List[float], gamma: float = 0.98, lam: float = 0.95) -> List[float]:
    adv = [0.0] * len(rewards)
    gae = 0.0
    for t in reversed(range(len(rewards))):
        next_v = values[t + 1] if t + 1 < len(values) else 0.0
        delta = rewards[t] + gamma * next_v - values[t]
        gae = delta + gamma * lam * gae
        adv[t] = gae
    return adv


def select_joint_action_for_rollout(
    model: PlayerSkillAdvisorNet,
    env: GundamAdvisorBattleEnv,
    device: torch.device,
    rng: np.random.Generator,
    explore_eps: float = 0.05,
):
    """Evaluates all living enemies k in parallel batch and samples (target_k, skill_s)."""
    living = env.living_slots()
    obs_list = [env.extract_observation(k) for k in living]

    s_batch = torch.from_numpy(np.stack([o[0] for o in obs_list], axis=0)).to(device)
    h_batch = torch.from_numpy(np.stack([o[1] for o in obs_list], axis=0)).to(device)
    m_batch = torch.from_numpy(np.stack([o[2] for o in obs_list], axis=0)).to(device)

    with torch.no_grad():
        logits, q_vals, win_p, _ = model(s_batch, h_batch, m_batch)
        # Pick best target by max expected Q + win_prob (with slight exploration across targets)
        scores = (0.65 * q_vals.max(dim=1).values + 0.35 * win_p.squeeze(1)).cpu().numpy()
        if len(living) > 1 and rng.random() < explore_eps:
            chosen_idx = int(rng.integers(0, len(living)))
        else:
            chosen_idx = int(np.argmax(scores))

        t_logits = logits[chosen_idx]
        probs = torch.softmax(t_logits, dim=0)
        dist = torch.distributions.Categorical(probs=probs)
        skill = int(dist.sample().item())
        logp = float(dist.log_prob(torch.tensor(skill, device=device)).item())
        val = float(win_p[chosen_idx, 0].item())

    return living[chosen_idx], skill, logp, val, obs_list[chosen_idx]


def train():
    t_start = time.perf_counter()
    device = torch.device("cuda" if torch.cuda.is_available() else "cpu")
    torch.manual_seed(2026)
    np.random.seed(2026)
    print(f"[TrainAdvisor] Device: {device}")

    model = PlayerSkillAdvisorNet().to(device)
    optimizer = torch.optim.AdamW(model.parameters(), lr=3.5e-4, weight_decay=1e-4)

    env = GundamAdvisorBattleEnv(seed=101)
    rng = np.random.default_rng(2026)

    # ── Stage 0: Brief Behavioral Warm-Start (400 episodes) for fast stable Q/XAI bootstrap ──
    print("[TrainAdvisor] Stage 0: Behavioral warm-start (500 episodes)...")
    ws_s, ws_h, ws_m, ws_a, ws_win, ws_r = [], [], [], [], [], []
    for ep in range(500):
        env.reset(gundam_kind=ep % 3, tier=ep % 4)
        ep_buf = []
        while not env.done:
            k, s = choose_rule_based_action(env)
            st, bh, mk = env.extract_observation(k)
            _, _, info = env.step(k, s)
            ep_buf.append((st, bh, mk, s, info["reason_label"]))
        won_f = 1.0 if env.player_won else 0.0
        for st, bh, mk, s, rl in ep_buf:
            ws_s.append(st)
            ws_h.append(bh)
            ws_m.append(mk)
            ws_a.append(s)
            ws_win.append(won_f)
            ws_r.append(rl)

    ws_s_t = torch.from_numpy(np.array(ws_s, dtype=np.float32)).to(device)
    ws_h_t = torch.from_numpy(np.array(ws_h, dtype=np.float32)).to(device)
    ws_m_t = torch.from_numpy(np.array(ws_m, dtype=np.float32)).to(device)
    ws_a_t = torch.tensor(ws_a, dtype=torch.long, device=device)
    ws_w_t = torch.tensor(ws_win, dtype=torch.float32, device=device).unsqueeze(1)
    ws_r_t = torch.tensor(ws_r, dtype=torch.long, device=device)

    model.train()
    n_ws = ws_s_t.shape[0]
    for _ in range(10):
        perm = torch.randperm(n_ws, device=device)
        for start in range(0, n_ws, 256):
            idx = perm[start : start + 256]
            logits, qv, wp, _ = model(ws_s_t[idx], ws_h_t[idx], ws_m_t[idx])
            a_oh = F.one_hot(ws_a_t[idx], num_classes=NUM_SKILLS).float()
            r_logits = model.forward_reason_for_action(ws_s_t[idx], ws_h_t[idx], a_oh)
            q_taken = qv.gather(1, ws_a_t[idx].unsqueeze(1))
            loss = (
                F.cross_entropy(logits, ws_a_t[idx])
                + 0.8 * F.binary_cross_entropy(wp.clamp(1e-5, 1 - 1e-5), ws_w_t[idx])
                + 0.8 * F.binary_cross_entropy(q_taken.clamp(1e-5, 1 - 1e-5), ws_w_t[idx])
                + 0.7 * F.cross_entropy(r_logits, ws_r_t[idx])
            )
            optimizer.zero_grad()
            loss.backward()
            nn.utils.clip_grad_norm_(model.parameters(), 1.0)
            optimizer.step()

    # ── Stage 1: Full PPO + GAE + Dueling Q + Skill-Conditioned XAI Self-Improvement ──
    total_updates = 110
    episodes_per_update = 84
    ppo_epochs = 4
    batch_size = 256
    clip_eps = 0.20

    history_log: List[Dict] = []
    best_win_rate = -1.0
    best_ckpt = os.path.join(CKPT_DIR, "skill_advisor_ppo_gru.pt")

    for upd in range(1, total_updates + 1):
        model.eval()
        buf_s, buf_h, buf_m = [], [], []
        buf_a, buf_logp, buf_adv, buf_ret, buf_win, buf_reason = [], [], [], [], [], []
        ep_wins = []
        ep_rewards = []
        ep_turns = []

        explore_eps = max(0.02, 0.14 * (1.0 - upd / total_updates))
        ent_coef = max(0.008, 0.032 * (1.0 - upd / total_updates))

        for ep in range(episodes_per_update):
            env.reset(gundam_kind=(ep + upd) % 3, tier=ep % 4)
            e_s, e_h, e_m, e_a, e_lp, e_v, e_rew, e_rl = [], [], [], [], [], [], [], []

            while not env.done:
                tk, sk, lp, val, (st, bh, mk) = select_joint_action_for_rollout(model, env, device, rng, explore_eps)
                rew, _, info = env.step(tk, sk)
                e_s.append(st)
                e_h.append(bh)
                e_m.append(mk)
                e_a.append(sk)
                e_lp.append(lp)
                e_v.append(val)
                e_rew.append(rew)
                e_rl.append(info["reason_label"])

            won_f = 1.0 if env.player_won else 0.0
            ep_wins.append(won_f)
            ep_rewards.append(sum(e_rew))
            ep_turns.append(env.turn)

            advs = compute_gae(e_rew, e_v, gamma=0.98, lam=0.95)
            for i in range(len(e_s)):
                buf_s.append(e_s[i])
                buf_h.append(e_h[i])
                buf_m.append(e_m[i])
                buf_a.append(e_a[i])
                buf_logp.append(e_lp[i])
                buf_adv.append(advs[i])
                # Blend actual win outcome with normalized discounted return for calibrated Q-head
                mc_win = won_f * (0.98 ** (len(e_s) - 1 - i))
                buf_ret.append(mc_win)
                buf_win.append(won_f)
                buf_reason.append(e_rl[i])

        s_t = torch.from_numpy(np.array(buf_s, dtype=np.float32)).to(device)
        h_t = torch.from_numpy(np.array(buf_h, dtype=np.float32)).to(device)
        m_t = torch.from_numpy(np.array(buf_m, dtype=np.float32)).to(device)
        a_t = torch.tensor(buf_a, dtype=torch.long, device=device)
        old_lp_t = torch.tensor(buf_logp, dtype=torch.float32, device=device)
        adv_t = torch.tensor(buf_adv, dtype=torch.float32, device=device)
        adv_t = (adv_t - adv_t.mean()) / (adv_t.std() + 1e-6)
        win_t = torch.tensor(buf_win, dtype=torch.float32, device=device).unsqueeze(1)
        ret_t = torch.tensor(buf_ret, dtype=torch.float32, device=device).unsqueeze(1)
        reason_t = torch.tensor(buf_reason, dtype=torch.long, device=device)

        model.train()
        n_steps = s_t.shape[0]
        last_xai_acc = 0.0
        for _ in range(ppo_epochs):
            perm = torch.randperm(n_steps, device=device)
            for start in range(0, n_steps, batch_size):
                idx = perm[start : start + batch_size]
                logits, qv, wp, r_pred_soft = model(s_t[idx], h_t[idx], m_t[idx])
                probs = torch.softmax(logits, dim=1)
                dist = torch.distributions.Categorical(probs=probs)
                new_lp = dist.log_prob(a_t[idx])
                entropy = dist.entropy().mean()

                ratio = torch.exp(new_lp - old_lp_t[idx])
                surr1 = ratio * adv_t[idx]
                surr2 = torch.clamp(ratio, 1.0 - clip_eps, 1.0 + clip_eps) * adv_t[idx]
                policy_loss = -torch.min(surr1, surr2).mean()

                # Calibrated Win Probability V(s) + Dueling Q-values
                v_loss = F.binary_cross_entropy(wp.clamp(1e-5, 1.0 - 1e-5), win_t[idx])
                q_taken = qv.gather(1, a_t[idx].unsqueeze(1))
                q_loss = F.binary_cross_entropy(q_taken.clamp(1e-5, 1.0 - 1e-5), win_t[idx]) * 0.7 + F.mse_loss(q_taken, ret_t[idx]) * 0.3

                # Skill-Conditioned XAI Loss (both teacher-forced action one-hot AND soft policy-conditioned)
                a_oh = F.one_hot(a_t[idx], num_classes=NUM_SKILLS).float()
                r_exact = model.forward_reason_for_action(s_t[idx], h_t[idx], a_oh)
                xai_loss = 0.70 * F.cross_entropy(r_exact, reason_t[idx]) + 0.30 * F.cross_entropy(r_pred_soft, reason_t[idx])

                loss = policy_loss + 0.75 * v_loss + 0.75 * q_loss + 0.55 * xai_loss - ent_coef * entropy
                optimizer.zero_grad()
                loss.backward()
                nn.utils.clip_grad_norm_(model.parameters(), 0.8)
                optimizer.step()

                with torch.no_grad():
                    last_xai_acc = float((r_exact.argmax(dim=1) == reason_t[idx]).float().mean().item())

        win_rate = float(np.mean(ep_wins))
        avg_rew = float(np.mean(ep_rewards))
        avg_turns = float(np.mean(ep_turns))

        history_log.append(
            {
                "update": upd,
                "win_rate": round(win_rate, 4),
                "avg_reward": round(avg_rew, 4),
                "avg_turns": round(avg_turns, 2),
                "xai_accuracy": round(last_xai_acc, 4),
            }
        )

        if win_rate >= best_win_rate:
            best_win_rate = win_rate
            torch.save(
                {
                    "model_state_dict": model.state_dict(),
                    "update": upd,
                    "win_rate": best_win_rate,
                    "state_dim": STATE_DIM,
                    "history_len": HISTORY_LEN,
                    "history_dim": HISTORY_DIM,
                    "num_skills": NUM_SKILLS,
                    "num_reasons": NUM_REASONS,
                },
                best_ckpt,
            )

        if upd == 1 or upd % 10 == 0 or upd == total_updates:
            print(
                f"  Update {upd:3d}/{total_updates} | WinRate={win_rate*100:5.1f}% | "
                f"AvgRew={avg_rew:+6.3f} | Turns={avg_turns:4.1f} | XAI_Acc={last_xai_acc*100:5.1f}% | Best={best_win_rate*100:5.1f}%"
            )

    log_path = os.path.join(REPORT_DIR, "advisor_training_log.json")
    with open(log_path, "w", encoding="utf-8") as f:
        json.dump(history_log, f, indent=2, ensure_ascii=False)

    elapsed = time.perf_counter() - t_start
    print(f"[TrainAdvisor] Completed in {elapsed:.1f}s | Best WinRate={best_win_rate*100:.1f}% | Saved: {best_ckpt}")


if __name__ == "__main__":
    train()
