"""Time-budgeted trainers for the three Gundam models.

Each trainer:
  * runs until an absolute deadline (so a crash + resume never extends the night),
  * saves last.pt every few minutes (model + optimizer + counters) for --resume,
  * evaluates on a fixed held-out seed set every N minutes and keeps best.pt,
  * writes train_log.jsonl and eval_log.jsonl for learning curves.

Usage (normally launched by autotrain.py):
  python trainers.py --model ppo|alphazero|advisor --run-dir DIR --deadline EPOCH [--resume] [--init scratch|current]
"""
from __future__ import annotations

import argparse
import math
import os
import time
from typing import Dict, List

import numpy as np
import torch
import torch.nn as nn
import torch.nn.functional as F
from torch.distributions import Categorical

from common import ADVISOR_DIR, BOTAI_DIR, Deadline, append_jsonl, log, write_json

# ───────────────────────────── shared helpers ─────────────────────────────


def save_ckpt(path: str, **payload) -> None:
    tmp = path + ".tmp"
    torch.save(payload, tmp)
    os.replace(tmp, path)


def load_ckpt(path: str):
    return torch.load(path, map_location="cpu", weights_only=False)


class Clock:
    """Tracks progress in [0,1] across restarts using the absolute deadline."""

    def __init__(self, start: float, deadline: Deadline):
        self.start = start
        self.deadline = deadline

    def progress(self) -> float:
        total = max(1.0, self.deadline.end - self.start)
        return min(1.0, max(0.0, (time.time() - self.start) / total))


# ───────────────────────────── PPO + GRU enemy bot ─────────────────────────────


class TorchPpoEvalPolicy:
    """Same sampling rule as Unity (temperature by level) but on the torch model."""

    name = "PPO_GRU"

    def __init__(self, model):
        self.model = model

    @torch.no_grad()
    def choose(self, sim) -> int:
        from sim_env import temperature_for_level

        s, h, m = sim.get_observation()
        logits, _ = self.model(torch.from_numpy(s)[None], torch.from_numpy(h)[None], torch.from_numpy(m)[None])
        logits = logits[0].numpy()
        valid = np.where(m > 0.5)[0]
        if len(valid) <= 1:
            return int(valid[0]) if len(valid) == 1 else 0
        tau = temperature_for_level(sim.level_global)
        z = logits[valid] / max(0.05, tau)
        z -= z.max()
        p = np.exp(z)
        p /= p.sum()
        return int(sim.rng.choices(valid.tolist(), weights=p.tolist(), k=1)[0])


def bot_eval_score(policy, levels: List[int], episodes: int, seed: int) -> Dict:
    from eval_and_export import evaluate_policy

    res = evaluate_policy(policy, levels, episodes_per_level=episodes, seed=seed)
    strong = [res[l]["win_rate_pct"] for l in levels if l >= 15]
    score = float(np.mean(strong)) if strong else float(np.mean([r["win_rate_pct"] for r in res.values()]))
    return {"score": round(score, 2), "by_level": {str(k): v["win_rate_pct"] for k, v in res.items()}}


def sample_level(progress: float, rng: np.random.Generator) -> int:
    # Same 3-stage curriculum as train_ppo.py, driven by wall-clock progress.
    if progress < 0.25:
        return int(rng.integers(1, 31)) if rng.random() < 0.45 else int(rng.integers(1, 16))
    if progress < 0.65:
        return int(rng.integers(1, 31))
    return int(rng.integers(11, 31)) if rng.random() < 0.72 else int(rng.integers(1, 11))


def train_ppo(run_dir: str, deadline: Deadline, cfg: Dict, resume: bool, init: str) -> None:
    from models import PpoGruBotNet
    from sim_env import HISTORY_DIM, HISTORY_LEN, NUM_ACTIONS, PLAYER_ARCHETYPES, STATE_DIM, GundamBattleSim

    out = os.path.join(run_dir, "ppo")
    os.makedirs(out, exist_ok=True)
    last_p, best_p = os.path.join(out, "last.pt"), os.path.join(out, "best.pt")
    num_envs, rollout = cfg["num_envs"], cfg["rollout_steps"]
    lr0, gamma, lam, clip = cfg["lr"], cfg["gamma"], cfg["gae_lambda"], cfg["clip_coef"]
    ent0, ent_min, vf_coef = cfg["ent_coef"], cfg["ent_coef_min"], cfg["vf_coef"]
    epochs, mb_size = cfg["epochs"], cfg["minibatch_size"]
    seed = cfg["seed"]

    model = PpoGruBotNet()
    opt = torch.optim.Adam(model.parameters(), lr=lr0, eps=1e-5)
    update, steps, start, best = 0, 0, time.time(), -1.0
    if resume and os.path.exists(last_p):
        ck = load_ckpt(last_p)
        model.load_state_dict(ck["model"]); opt.load_state_dict(ck["opt"])
        update, steps, start, best = ck["update"], ck["steps"], ck["start"], ck["best"]
        log("ppo", f"resumed at update {update}, {steps:,} steps")
    elif init == "current":
        p = os.path.join(BOTAI_DIR, "checkpoints", "ppo_gru_bot.pt")
        if os.path.exists(p):
            model.load_state_dict(torch.load(p, map_location="cpu", weights_only=True))
            log("ppo", "initialised from current checkpoint")
    clock = Clock(start, deadline)
    rng = np.random.default_rng(seed + update)
    envs = [GundamBattleSim(seed=seed + update * 7919 + i * 17) for i in range(num_envs)]
    os_ = np.zeros((num_envs, STATE_DIM), np.float32)
    oh = np.zeros((num_envs, HISTORY_LEN, HISTORY_DIM), np.float32)
    om = np.zeros((num_envs, NUM_ACTIONS), np.float32)
    for i, e in enumerate(envs):
        os_[i], oh[i], om[i] = e.reset(level_global=sample_level(clock.progress(), rng))
    bs = np.zeros((rollout, num_envs, STATE_DIM), np.float32)
    bh = np.zeros((rollout, num_envs, HISTORY_LEN, HISTORY_DIM), np.float32)
    bm = np.zeros((rollout, num_envs, NUM_ACTIONS), np.float32)
    ba = np.zeros((rollout, num_envs), np.int64)
    blp, br, bd, bv = (np.zeros((rollout, num_envs), np.float32) for _ in range(4))
    ep_ret = np.zeros(num_envs, np.float32)
    rets: List[float] = []
    wins: List[float] = []
    last_ckpt, last_eval = time.time(), time.time()
    eval_every = cfg["eval_every_min"] * 60

    while not deadline.expired():
        update += 1
        prog = clock.progress()
        for g in opt.param_groups:
            g["lr"] = lr0 * max(0.15, 1.0 - prog)
        ent_coef = ent_min + (ent0 - ent_min) * (1.0 - prog)
        model.eval()
        for t in range(rollout):
            bs[t], bh[t], bm[t] = os_, oh, om
            with torch.no_grad():
                lg, v = model(torch.from_numpy(os_), torch.from_numpy(oh), torch.from_numpy(om))
                d = Categorical(logits=lg)
                a = d.sample()
                blp[t] = d.log_prob(a).numpy()
            ba[t] = a.numpy()
            bv[t] = v.squeeze(-1).numpy()
            for i, e in enumerate(envs):
                (ns, nh, nm), r, done, info = e.step(int(ba[t, i]))
                br[t, i], bd[t, i] = r, float(done)
                ep_ret[i] += r
                if done:
                    rets.append(float(ep_ret[i])); wins.append(1.0 if info.get("bot_won") else 0.0)
                    ep_ret[i] = 0.0
                    prof = PLAYER_ARCHETYPES[int(rng.integers(0, len(PLAYER_ARCHETYPES)))]
                    ns, nh, nm = e.reset(level_global=sample_level(prog, rng), profile=prof)
                os_[i], oh[i], om[i] = ns, nh, nm
        steps += rollout * num_envs
        with torch.no_grad():
            _, nv = model(torch.from_numpy(os_), torch.from_numpy(oh), torch.from_numpy(om))
            nv = nv.squeeze(-1).numpy()
        adv = np.zeros_like(br)
        gae = np.zeros(num_envs, np.float32)
        for t in reversed(range(rollout)):
            nt = 1.0 - bd[t]
            nxt = nv if t == rollout - 1 else bv[t + 1]
            delta = br[t] + gamma * nxt * nt - bv[t]
            gae = delta + gamma * lam * nt * gae
            adv[t] = gae
        ret = adv + bv
        S = torch.from_numpy(bs.reshape(-1, STATE_DIM)); H = torch.from_numpy(bh.reshape(-1, HISTORY_LEN, HISTORY_DIM))
        M = torch.from_numpy(bm.reshape(-1, NUM_ACTIONS)); A = torch.from_numpy(ba.reshape(-1))
        LP = torch.from_numpy(blp.reshape(-1)); AD = torch.from_numpy(adv.reshape(-1)); RT = torch.from_numpy(ret.reshape(-1))
        AD = (AD - AD.mean()) / (AD.std() + 1e-8)
        n = S.shape[0]
        idx = np.arange(n)
        model.train()
        pl = vl = en = kl = 0.0
        nb = 0
        for _ in range(epochs):
            rng.shuffle(idx)
            for s0 in range(0, n, mb_size):
                mb = idx[s0 : s0 + mb_size]
                lg, v = model(S[mb], H[mb], M[mb])
                d = Categorical(logits=lg)
                nlp = d.log_prob(A[mb])
                ent = d.entropy().mean()
                ratio = (nlp - LP[mb]).exp()
                p_loss = torch.max(-AD[mb] * ratio, -AD[mb] * torch.clamp(ratio, 1 - clip, 1 + clip)).mean()
                v_loss = F.mse_loss(v.squeeze(-1), RT[mb])
                loss = p_loss - ent_coef * ent + vf_coef * v_loss
                opt.zero_grad(); loss.backward(); nn.utils.clip_grad_norm_(model.parameters(), 0.5); opt.step()
                with torch.no_grad():
                    kl += float((LP[mb] - nlp).mean())
                pl += float(p_loss); vl += float(v_loss); en += float(ent); nb += 1
        if update % cfg["log_every"] == 0 or update == 1:
            append_jsonl(os.path.join(out, "train_log.jsonl"), {
                "update": update, "steps": steps, "elapsed_s": round(time.time() - start, 1),
                "progress": round(prog, 4), "lr": round(opt.param_groups[0]["lr"], 7), "ent_coef": round(ent_coef, 5),
                "avg_return": round(float(np.mean(rets[-300:])) if rets else 0.0, 4),
                "win_rate_pct": round(100 * float(np.mean(wins[-300:])) if wins else 0.0, 2),
                "pg_loss": round(pl / nb, 5), "vf_loss": round(vl / nb, 5), "entropy": round(en / nb, 4),
                "approx_kl": round(kl / nb, 5)})
        now = time.time()
        if now - last_eval >= eval_every or deadline.expired():
            last_eval = now
            model.eval()
            ev = bot_eval_score(TorchPpoEvalPolicy(model), cfg["eval_levels"], cfg["eval_episodes"], 424242)
            ev.update({"update": update, "steps": steps, "elapsed_s": round(now - start, 1)})
            append_jsonl(os.path.join(out, "eval_log.jsonl"), ev)
            if ev["score"] > best:
                best = ev["score"]
                save_ckpt(best_p, model=model.state_dict(), update=update, steps=steps, score=best)
            log("ppo", f"upd {update} | {steps:,} steps | eval score {ev['score']:.1f} (best {best:.1f}) | {ev['by_level']}")
        if now - last_ckpt >= cfg["ckpt_every_min"] * 60 or deadline.expired():
            last_ckpt = now
            save_ckpt(last_p, model=model.state_dict(), opt=opt.state_dict(), update=update, steps=steps, start=start, best=best)
    if not os.path.exists(best_p):
        save_ckpt(best_p, model=model.state_dict(), update=update, steps=steps, score=best)
    log("ppo", f"done: {update} updates, {steps:,} steps, best eval {best:.1f}")


# ───────────────────────────── AlphaZero + MCTS enemy bot ─────────────────────────────


def train_alphazero(run_dir: str, deadline: Deadline, cfg: Dict, resume: bool, init: str) -> None:
    from eval_and_export import AlphaZeroEvalPolicy
    from models import AlphaZeroPolicyValueNet
    from sim_env import NUM_ACTIONS, PLAYER_ARCHETYPES, GundamBattleSim
    from train_alphazero import ExpectimaxAlphaZeroMcts

    out = os.path.join(run_dir, "alphazero")
    os.makedirs(out, exist_ok=True)
    last_p, best_p = os.path.join(out, "last.pt"), os.path.join(out, "best.pt")
    dev = torch.device("cpu")
    net = AlphaZeroPolicyValueNet()
    opt = torch.optim.AdamW(net.parameters(), lr=cfg["lr"], weight_decay=1e-4)
    it, games, start, best = 0, 0, time.time(), -1.0
    replay: Dict[str, list] = {"s": [], "h": [], "m": [], "pi": [], "z": []}
    if resume and os.path.exists(last_p):
        ck = load_ckpt(last_p)
        net.load_state_dict(ck["model"]); opt.load_state_dict(ck["opt"])
        it, games, start, best = ck["iter"], ck["games"], ck["start"], ck["best"]
        replay = ck.get("replay", replay)
        log("alphazero", f"resumed at iter {it}")
    elif init == "current":
        p = os.path.join(BOTAI_DIR, "checkpoints", "alphazero_bot.pt")
        if os.path.exists(p):
            net.load_state_dict(torch.load(p, map_location="cpu", weights_only=True))
            log("alphazero", "initialised from current checkpoint")
    clock = Clock(start, deadline)
    mcts = ExpectimaxAlphaZeroMcts(net, dev, c_puct=1.6)
    rng = np.random.default_rng(cfg["seed"] + it)
    np.random.seed(cfg["seed"] + it)
    last_ckpt, last_eval = time.time(), time.time()
    while not deadline.expired():
        it += 1
        prog = clock.progress()
        net.eval()
        w = 0
        temp = 1.0 if prog < 0.3 else 0.5
        for g in range(cfg["games_per_iter"]):
            if deadline.expired():
                break
            sim = GundamBattleSim(seed=cfg["seed"] * 100003 + it * 1000 + g)
            sim.reset(level_global=int(rng.integers(1, 31)), profile=PLAYER_ARCHETYPES[int(rng.integers(0, len(PLAYER_ARCHETYPES)))])
            ep, ep_r = [], 0.0
            while not sim.done:
                s, h, m = sim.get_observation()
                pi, _ = mcts.search(sim, num_sims=cfg["mcts_sims"], dirichlet_noise=True)
                p = np.power(np.maximum(pi, 1e-8), 1.0 / temp) * m
                p /= max(1e-8, float(p.sum()))
                a = int(rng.choice(NUM_ACTIONS, p=p))
                ep.append((s, h, m, pi))
                _, r, _, _ = sim.step(a)
                ep_r += r
            games += 1
            w += int(sim.bot_won)
            z = float(max(-1.0, min(1.0, (0.85 if sim.bot_won else -0.85) + 0.15 * math.tanh(ep_r * 0.35))))
            for s, h, m, pi in ep:
                replay["s"].append(s); replay["h"].append(h); replay["m"].append(m); replay["pi"].append(pi); replay["z"].append(z)
        cap = cfg["replay_size"]
        for k in replay:
            replay[k] = replay[k][-cap:]
        n = len(replay["s"])
        arr = {k: np.asarray(v, np.float32) for k, v in replay.items()}
        net.train()
        idx = np.arange(n)
        pls = vls = 0.0
        nb = 0
        for _ in range(cfg["train_epochs"]):
            rng.shuffle(idx)
            for s0 in range(0, n, cfg["batch_size"]):
                mb = idx[s0 : s0 + cfg["batch_size"]]
                lg, v = net(torch.from_numpy(arr["s"][mb]), torch.from_numpy(arr["h"][mb]), torch.from_numpy(arr["m"][mb]))
                pl = -(torch.from_numpy(arr["pi"][mb]) * F.log_softmax(lg, -1)).sum(-1).mean()
                vl = F.mse_loss(v, torch.from_numpy(arr["z"][mb]).unsqueeze(-1))
                opt.zero_grad(); (pl + vl).backward(); nn.utils.clip_grad_norm_(net.parameters(), 1.0); opt.step()
                pls += float(pl); vls += float(vl); nb += 1
        append_jsonl(os.path.join(out, "train_log.jsonl"), {
            "iter": it, "games": games, "replay_size": n, "elapsed_s": round(time.time() - start, 1),
            "selfplay_win_pct": round(100.0 * w / max(1, cfg["games_per_iter"]), 2),
            "policy_loss": round(pls / max(1, nb), 5), "value_loss": round(vls / max(1, nb), 5)})
        now = time.time()
        if now - last_eval >= cfg["eval_every_min"] * 60 or deadline.expired():
            last_eval = now
            net.eval()
            ev = bot_eval_score(AlphaZeroEvalPolicy(net, dev, cap_sims=cfg["eval_cap_sims"]), cfg["eval_levels"], cfg["eval_episodes"], 424242)
            ev.update({"iter": it, "games": games, "elapsed_s": round(now - start, 1)})
            append_jsonl(os.path.join(out, "eval_log.jsonl"), ev)
            if ev["score"] > best:
                best = ev["score"]
                save_ckpt(best_p, model=net.state_dict(), iter=it, games=games, score=best)
            log("alphazero", f"iter {it} | {games} games | eval score {ev['score']:.1f} (best {best:.1f}) | {ev['by_level']}")
        if now - last_ckpt >= cfg["ckpt_every_min"] * 60 or deadline.expired():
            last_ckpt = now
            save_ckpt(last_p, model=net.state_dict(), opt=opt.state_dict(), iter=it, games=games, start=start, best=best, replay=replay)
    if not os.path.exists(best_p):
        save_ckpt(best_p, model=net.state_dict(), iter=it, games=games, score=best)
    log("alphazero", f"done: {it} iterations, {games} self-play games, best eval {best:.1f}")


# ───────────────────────────── Skill Advisor ─────────────────────────────


@torch.no_grad()
def advisor_greedy_joint(model, env):
    """Deterministic (target, skill) choice used in Unity: max 0.65·Q + 0.35·win_prob."""
    from advisor_env import NUM_SKILLS

    best, best_score = (None, None), -1e9
    for k in env.living_slots():
        s, h, m = env.extract_observation(k)
        _, q, wp, _ = model(torch.from_numpy(s)[None], torch.from_numpy(h)[None], torch.from_numpy(m)[None])
        for a in range(NUM_SKILLS):
            if m[a] < 0.5:
                continue
            sc = 0.65 * float(q[0, a]) + 0.35 * float(wp[0, 0])
            if sc > best_score:
                best_score, best = sc, (k, a)
    return best


def advisor_eval(model, battles: int, seed: int) -> Dict:
    from advisor_env import GUNDAM_NAMES, GundamAdvisorBattleEnv

    env = GundamAdvisorBattleEnv(seed=seed)
    wins, by_g = 0, {g: [0, 0] for g in GUNDAM_NAMES}
    for ep in range(battles):
        gk = ep % 3
        env.reset(gundam_kind=gk, tier=(ep // 3) % 4, tutorial_lock_ult=False)
        while not env.done:
            k, a = advisor_greedy_joint(model, env)
            env.step(k, a)
        wins += int(env.player_won)
        by_g[GUNDAM_NAMES[gk]][0] += int(env.player_won)
        by_g[GUNDAM_NAMES[gk]][1] += 1
    return {"score": round(100.0 * wins / battles, 2), "by_gundam": {g: round(100.0 * v[0] / max(1, v[1]), 1) for g, v in by_g.items()}}


def train_advisor(run_dir: str, deadline: Deadline, cfg: Dict, resume: bool, init: str) -> None:
    from advisor_env import NUM_SKILLS, GundamAdvisorBattleEnv, choose_rule_based_action
    from advisor_model import PlayerSkillAdvisorNet
    from train_advisor import compute_gae, select_joint_action_for_rollout

    out = os.path.join(run_dir, "advisor")
    os.makedirs(out, exist_ok=True)
    last_p, best_p = os.path.join(out, "last.pt"), os.path.join(out, "best.pt")
    dev = torch.device("cpu")
    model = PlayerSkillAdvisorNet()
    opt = torch.optim.AdamW(model.parameters(), lr=cfg["lr"], weight_decay=1e-4)
    upd, eps_done, start, best = 0, 0, time.time(), -1.0
    torch.manual_seed(cfg["seed"])
    env = GundamAdvisorBattleEnv(seed=cfg["seed"] + 101)
    if resume and os.path.exists(last_p):
        ck = load_ckpt(last_p)
        model.load_state_dict(ck["model"]); opt.load_state_dict(ck["opt"])
        upd, eps_done, start, best = ck["update"], ck["episodes"], ck["start"], ck["best"]
        log("advisor", f"resumed at update {upd}")
    elif init == "current":
        p = os.path.join(ADVISOR_DIR, "checkpoints", "skill_advisor_ppo_gru.pt")
        if os.path.exists(p):
            model.load_state_dict(torch.load(p, map_location="cpu", weights_only=True)["model_state_dict"])
            log("advisor", "initialised from current checkpoint")
    else:
        # Stage 0: behavioural warm start from the rule-based policy (as in train_advisor.py)
        log("advisor", f"warm start on {cfg['warmstart_episodes']} rule-based episodes")
        buf = []
        for ep in range(cfg["warmstart_episodes"]):
            env.reset(gundam_kind=ep % 3, tier=ep % 4)
            e = []
            while not env.done:
                k, s = choose_rule_based_action(env)
                st, bh, mk = env.extract_observation(k)
                _, _, info = env.step(k, s)
                e.append((st, bh, mk, s, info["reason_label"]))
            w = float(env.player_won)
            buf += [(a, b, c, d, w, r) for a, b, c, d, r in e]
        S, H, M = (torch.from_numpy(np.array([x[i] for x in buf], np.float32)) for i in range(3))
        A = torch.tensor([x[3] for x in buf]); W = torch.tensor([x[4] for x in buf], dtype=torch.float32)[:, None]
        R = torch.tensor([x[5] for x in buf])
        model.train()
        for _ in range(10):
            perm = torch.randperm(len(buf))
            for s0 in range(0, len(buf), 256):
                i = perm[s0 : s0 + 256]
                lg, qv, wp, _ = model(S[i], H[i], M[i])
                r_lg = model.forward_reason_for_action(S[i], H[i], F.one_hot(A[i], NUM_SKILLS).float())
                loss = (F.cross_entropy(lg, A[i]) + 0.8 * F.binary_cross_entropy(wp.clamp(1e-5, 1 - 1e-5), W[i])
                        + 0.8 * F.binary_cross_entropy(qv.gather(1, A[i][:, None]).clamp(1e-5, 1 - 1e-5), W[i])
                        + 0.7 * F.cross_entropy(r_lg, R[i]))
                opt.zero_grad(); loss.backward(); nn.utils.clip_grad_norm_(model.parameters(), 1.0); opt.step()
    clock = Clock(start, deadline)
    rng = np.random.default_rng(cfg["seed"] + upd)
    last_ckpt, last_eval = time.time(), time.time()
    clip = cfg["clip_eps"]
    while not deadline.expired():
        upd += 1
        prog = clock.progress()
        explore = max(0.02, 0.14 * (1.0 - prog))
        ent_coef = max(0.008, 0.032 * (1.0 - prog))
        for g in opt.param_groups:
            g["lr"] = cfg["lr"] * max(0.2, 1.0 - prog)
        model.eval()
        B = {k: [] for k in ("s", "h", "m", "a", "lp", "adv", "ret", "win", "rs")}
        ep_w, ep_r = [], []
        for ep in range(cfg["episodes_per_update"]):
            env.reset(gundam_kind=(ep + upd) % 3, tier=ep % 4)
            es, eh, em, ea, elp, ev, er, erl = [], [], [], [], [], [], [], []
            while not env.done:
                tk, sk, lp, val, (st, bh, mk) = select_joint_action_for_rollout(model, env, dev, rng, explore)
                rew, _, info = env.step(tk, sk)
                es.append(st); eh.append(bh); em.append(mk); ea.append(sk); elp.append(lp); ev.append(val); er.append(rew)
                erl.append(info["reason_label"])
            won = float(env.player_won)
            ep_w.append(won); ep_r.append(sum(er))
            advs = compute_gae(er, ev, gamma=0.98, lam=0.95)
            L = len(es)
            for i in range(L):
                B["s"].append(es[i]); B["h"].append(eh[i]); B["m"].append(em[i]); B["a"].append(ea[i]); B["lp"].append(elp[i])
                B["adv"].append(advs[i]); B["ret"].append(won * (0.98 ** (L - 1 - i))); B["win"].append(won); B["rs"].append(erl[i])
        eps_done += cfg["episodes_per_update"]
        S = torch.from_numpy(np.array(B["s"], np.float32)); H = torch.from_numpy(np.array(B["h"], np.float32))
        M = torch.from_numpy(np.array(B["m"], np.float32)); A = torch.tensor(B["a"])
        OLP = torch.tensor(B["lp"], dtype=torch.float32); AD = torch.tensor(B["adv"], dtype=torch.float32)
        AD = (AD - AD.mean()) / (AD.std() + 1e-6)
        WN = torch.tensor(B["win"], dtype=torch.float32)[:, None]; RT = torch.tensor(B["ret"], dtype=torch.float32)[:, None]
        RS = torch.tensor(B["rs"])
        model.train()
        n = S.shape[0]
        tot = {"policy": 0.0, "value": 0.0, "q": 0.0, "xai": 0.0, "entropy": 0.0, "xai_acc": 0.0}
        nb = 0
        for _ in range(cfg["ppo_epochs"]):
            perm = torch.randperm(n)
            for s0 in range(0, n, cfg["batch_size"]):
                i = perm[s0 : s0 + cfg["batch_size"]]
                lg, qv, wp, r_soft = model(S[i], H[i], M[i])
                d = Categorical(probs=torch.softmax(lg, 1))
                nlp = d.log_prob(A[i]); ent = d.entropy().mean()
                ratio = torch.exp(nlp - OLP[i])
                p_loss = -torch.min(ratio * AD[i], torch.clamp(ratio, 1 - clip, 1 + clip) * AD[i]).mean()
                v_loss = F.binary_cross_entropy(wp.clamp(1e-5, 1 - 1e-5), WN[i])
                qt = qv.gather(1, A[i][:, None])
                q_loss = 0.7 * F.binary_cross_entropy(qt.clamp(1e-5, 1 - 1e-5), WN[i]) + 0.3 * F.mse_loss(qt, RT[i])
                r_exact = model.forward_reason_for_action(S[i], H[i], F.one_hot(A[i], NUM_SKILLS).float())
                x_loss = 0.7 * F.cross_entropy(r_exact, RS[i]) + 0.3 * F.cross_entropy(r_soft, RS[i])
                loss = p_loss + 0.75 * v_loss + 0.75 * q_loss + 0.55 * x_loss - ent_coef * ent
                opt.zero_grad(); loss.backward(); nn.utils.clip_grad_norm_(model.parameters(), 0.8); opt.step()
                tot["policy"] += float(p_loss); tot["value"] += float(v_loss); tot["q"] += float(q_loss)
                tot["xai"] += float(x_loss); tot["entropy"] += float(ent)
                tot["xai_acc"] += float((r_exact.argmax(1) == RS[i]).float().mean()); nb += 1
        rec = {"update": upd, "episodes": eps_done, "elapsed_s": round(time.time() - start, 1), "progress": round(prog, 4),
               "train_win_rate": round(float(np.mean(ep_w)), 4), "avg_reward": round(float(np.mean(ep_r)), 4)}
        rec.update({k: round(v / max(1, nb), 5) for k, v in tot.items()})
        append_jsonl(os.path.join(out, "train_log.jsonl"), rec)
        now = time.time()
        if now - last_eval >= cfg["eval_every_min"] * 60 or deadline.expired():
            last_eval = now
            model.eval()
            ev = advisor_eval(model, cfg["eval_battles"], 31337)
            ev.update({"update": upd, "episodes": eps_done, "elapsed_s": round(now - start, 1)})
            append_jsonl(os.path.join(out, "eval_log.jsonl"), ev)
            if ev["score"] > best:
                best = ev["score"]
                save_ckpt(best_p, model_state_dict=model.state_dict(), update=upd, win_rate=best / 100.0)
            log("advisor", f"upd {upd} | {eps_done} battles | eval win {ev['score']:.1f}% (best {best:.1f}) | {ev['by_gundam']}")
        if now - last_ckpt >= cfg["ckpt_every_min"] * 60 or deadline.expired():
            last_ckpt = now
            save_ckpt(last_p, model=model.state_dict(), opt=opt.state_dict(), update=upd, episodes=eps_done, start=start, best=best)
    if not os.path.exists(best_p):
        save_ckpt(best_p, model_state_dict=model.state_dict(), update=upd, win_rate=max(0.0, best) / 100.0)
    log("advisor", f"done: {upd} updates, {eps_done} battles, best eval {best:.1f}%")


TRAINERS = {"ppo": train_ppo, "alphazero": train_alphazero, "advisor": train_advisor}


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("--model", required=True, choices=list(TRAINERS))
    ap.add_argument("--run-dir", required=True)
    ap.add_argument("--deadline", required=True, type=float)
    ap.add_argument("--config", required=True)
    ap.add_argument("--resume", action="store_true")
    ap.add_argument("--init", default="scratch", choices=["scratch", "current"])
    ap.add_argument("--threads", type=int, default=1)
    a = ap.parse_args()
    import json

    torch.set_num_threads(max(1, a.threads))
    with open(a.config, "r", encoding="utf-8") as f:
        cfg = json.load(f)[a.model]
    write_json(os.path.join(a.run_dir, a.model, "config_used.json"), cfg)
    TRAINERS[a.model](a.run_dir, Deadline(a.deadline), cfg, a.resume, a.init)


if __name__ == "__main__":
    main()
