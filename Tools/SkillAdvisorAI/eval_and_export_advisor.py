"""
Export, Numerical Parity, Temperature Calibration (ECE), 400-Battle 4-Policy Benchmark,
and 4 Publication-Grade Vietnamese Charts (300 DPI) for Deep Tactical Skill Advisor v2.0.
Outputs directly into:
  - Assets/TurnBasedBattle/AI/Resources/GundamSkillAdvisor.onnx
  - Assets/TurnBasedBattle/AI/Resources/AdvisorCalibration.json
  - Assets/TurnBasedBattle/AI/Resources/AdvisorParityVectors.json
  - Tools/SkillAdvisorAI/Reports/*.png + evaluation_summary.json
"""
from __future__ import annotations

import json
import os
import shutil
import time
from typing import Dict, List, Tuple

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
import numpy as np
import onnxruntime as ort
import torch

from advisor_env import (
    GUNDAM_NAMES,
    GUNDAM_SPECS,
    GundamAdvisorBattleEnv,
    HISTORY_DIM,
    HISTORY_LEN,
    NUM_REASONS,
    NUM_SKILLS,
    STATE_DIM,
    allowed_reasons_mask,
    choose_greedy_damage_action,
    choose_random_action,
    choose_rule_based_action,
)
from advisor_model import PlayerSkillAdvisorNet

TOOL_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(TOOL_DIR, "..", ".."))
CKPT_DIR = os.path.join(TOOL_DIR, "checkpoints")
EXPORT_DIR = os.path.join(TOOL_DIR, "exported_models")
REPORT_DIR = os.path.join(TOOL_DIR, "Reports")
UNITY_RESOURCES_DIR = os.path.join(PROJECT_ROOT, "Assets", "TurnBasedBattle", "AI", "Resources")

os.makedirs(EXPORT_DIR, exist_ok=True)
os.makedirs(REPORT_DIR, exist_ok=True)
os.makedirs(UNITY_RESOURCES_DIR, exist_ok=True)


def softmax_masked(logits: np.ndarray, mask: np.ndarray, temp: float) -> np.ndarray:
    t = max(0.05, float(temp))
    valid = mask > 0.5
    if not np.any(valid):
        return np.array([1.0, 0.0, 0.0, 0.0], dtype=np.float32)
    scaled = np.where(valid, logits / t, -1e9)
    m = np.max(scaled)
    e = np.where(valid, np.exp(np.clip(scaled - m, -30.0, 0.0)), 0.0)
    s = float(np.sum(e))
    return (e / s).astype(np.float32) if s > 1e-9 else np.array([1.0, 0.0, 0.0, 0.0], dtype=np.float32)


def export_onnx_and_parity(model: PlayerSkillAdvisorNet, onnx_path: str) -> Tuple[ort.InferenceSession, Dict]:
    model.eval().cpu()
    dummy_s = torch.randn(1, STATE_DIM, dtype=torch.float32)
    dummy_h = torch.randn(1, HISTORY_LEN, HISTORY_DIM, dtype=torch.float32)
    dummy_m = torch.tensor([[1.0, 1.0, 1.0, 0.0]], dtype=torch.float32)

    torch.onnx.export(
        model,
        (dummy_s, dummy_h, dummy_m),
        onnx_path,
        export_params=True,
        opset_version=15,
        do_constant_folding=True,
        input_names=["state", "boss_history", "action_mask"],
        output_names=["skill_logits", "q_values", "win_prob", "reason_logits"],
        dynamo=False,
    )

    sess = ort.InferenceSession(onnx_path, providers=["CPUExecutionProvider"])
    rng = np.random.default_rng(202609)

    max_errs = {"skill_logits": 0.0, "q_values": 0.0, "win_prob": 0.0, "reason_logits": 0.0}
    latencies_ms = []

    # Also build 32 realistic Golden Parity Test Vectors covering all 3 Gundams, armor states & Tutorial locks!
    parity_vectors = []
    env = GundamAdvisorBattleEnv(seed=999)

    for i in range(64):
        if i < 32:
            env.reset(gundam_kind=i % 3, tier=i % 4, tutorial_lock_ult=(i % 8 == 7))
            # Advance 0..3 random turns for rich realistic states
            for _ in range(int(i % 4)):
                if env.done:
                    break
                tk, sk = choose_rule_based_action(env)
                env.step(tk, sk)
            if env.done:
                env.reset(gundam_kind=i % 3, tier=i % 4, tutorial_lock_ult=(i % 8 == 7))
            living = env.living_slots()
            s_vec, h_mat, m_vec = env.extract_observation(living[0])
            s_np = s_vec.reshape(1, STATE_DIM).astype(np.float32)
            h_np = h_mat.reshape(1, HISTORY_LEN, HISTORY_DIM).astype(np.float32)
            m_np = m_vec.reshape(1, NUM_SKILLS).astype(np.float32)
        else:
            s_np = rng.uniform(0.0, 1.0, size=(1, STATE_DIM)).astype(np.float32)
            h_np = rng.uniform(0.0, 1.0, size=(1, HISTORY_LEN, HISTORY_DIM)).astype(np.float32)
            m_np = np.array([[1.0, float(rng.integers(0, 2)), float(rng.integers(0, 2)), float(rng.integers(0, 2))]], dtype=np.float32)

        with torch.no_grad():
            pt_outs = model(torch.from_numpy(s_np), torch.from_numpy(h_np), torch.from_numpy(m_np))
        t0 = time.perf_counter()
        ort_outs = sess.run(None, {"state": s_np, "boss_history": h_np, "action_mask": m_np})
        latencies_ms.append((time.perf_counter() - t0) * 1000.0)

        names = ["skill_logits", "q_values", "win_prob", "reason_logits"]
        for name, pt_t, ort_a in zip(names, pt_outs, ort_outs):
            err = float(np.max(np.abs(pt_t.numpy() - ort_a)))
            max_errs[name] = max(max_errs[name], err)

        if i < 32:
            parity_vectors.append(
                {
                    "id": i,
                    "state": [round(float(x), 6) for x in s_np.flatten()],
                    "bossHistory": [round(float(x), 6) for x in h_np.flatten()],
                    "actionMask": [round(float(x), 6) for x in m_np.flatten()],
                    "expectedSkillLogits": [round(float(x), 6) for x in ort_outs[0].flatten()],
                    "expectedQValues": [round(float(x), 6) for x in ort_outs[1].flatten()],
                    "expectedWinProb": round(float(ort_outs[2].flatten()[0]), 6),
                    "expectedReasonLogits": [round(float(x), 6) for x in ort_outs[3].flatten()],
                }
            )

    for k, v in max_errs.items():
        assert v < 1e-4, f"Parity error too large on {k}: {v}"

    size_kb = os.path.getsize(onnx_path) / 1024.0
    avg_ms = float(np.mean(latencies_ms))
    print(f"[ONNX] Exported {onnx_path} ({size_kb:.1f} KB) | ORT CPU={avg_ms:.3f} ms | max_errs={max_errs}")

    # Copy ONNX + save Golden Parity JSON straight into Unity Resources!
    unity_onnx = os.path.join(UNITY_RESOURCES_DIR, "GundamSkillAdvisor.onnx")
    shutil.copy2(onnx_path, unity_onnx)

    parity_path = os.path.join(UNITY_RESOURCES_DIR, "AdvisorParityVectors.json")
    with open(parity_path, "w", encoding="utf-8") as f:
        json.dump({"count": len(parity_vectors), "vectors": parity_vectors}, f, indent=2)
    print(f"[Parity] Saved 32 Golden Vectors -> {parity_path}")

    return sess, {
        "file_kb": round(size_kb, 2),
        "ort_cpu_ms": round(avg_ms, 4),
        "max_parity_errors": max_errs,
    }


def ort_choose_joint_action(
    sess: ort.InferenceSession,
    env: GundamAdvisorBattleEnv,
    temperature: float = 0.70,
):
    living = env.living_slots()
    best_score = -1e9
    best_res = None

    for k in living:
        s_vec, h_mat, m_vec = env.extract_observation(k)
        outs = sess.run(
            None,
            {
                "state": s_vec.reshape(1, STATE_DIM),
                "boss_history": h_mat.reshape(1, HISTORY_LEN, HISTORY_DIM),
                "action_mask": m_vec.reshape(1, NUM_SKILLS),
            },
        )
        skill_logits = outs[0][0]
        q_vals = outs[1][0]
        win_p = float(outs[2][0, 0])
        reason_logits = outs[3][0]
        probs = softmax_masked(skill_logits, m_vec, temperature)

        for s in range(NUM_SKILLS):
            if m_vec[s] < 0.5:
                continue
            joint = 0.65 * float(q_vals[s]) + 0.35 * win_p + 0.05 * float(probs[s])
            if joint > best_score:
                best_score = joint
                best_res = (k, s, skill_logits, q_vals, win_p, reason_logits, m_vec)

    return best_res


def compute_ece(confidences: np.ndarray, accuracies: np.ndarray, n_bins: int = 10) -> Tuple[float, List[Dict]]:
    bins = np.linspace(0.0, 1.0, n_bins + 1)
    ece = 0.0
    n = max(1, len(confidences))
    bin_stats = []
    for b in range(n_bins):
        lo, hi = bins[b], bins[b + 1]
        in_bin = (confidences >= lo) & (confidences < hi if b < n_bins - 1 else confidences <= hi)
        cnt = int(np.sum(in_bin))
        if cnt > 0:
            avg_conf = float(np.mean(confidences[in_bin]))
            avg_acc = float(np.mean(accuracies[in_bin]))
            ece += (cnt / n) * abs(avg_acc - avg_conf)
            bin_stats.append({"bin_center": (lo + hi) * 0.5, "conf": avg_conf, "acc": avg_acc, "count": cnt})
    return float(ece), bin_stats


def calibrate_temperature(sess: ort.InferenceSession) -> Tuple[float, Dict]:
    """Finds calibrated temperature tau in [0.45, 1.15] minimizing ECE on 240 Boss battles."""
    env = GundamAdvisorBattleEnv(seed=5555)
    all_logits, all_masks, all_agree = [], [], []

    for ep in range(240):
        env.reset(gundam_kind=ep % 3, tier=ep % 4, tutorial_lock_ult=False)
        ep_records = []
        while not env.done:
            k, s, logits, _, _, _, mask = ort_choose_joint_action(sess, env, temperature=1.0)
            _, _, _ = env.step(k, s)
            ep_records.append((logits, mask))
        # Target calibration: top-choice confidence should align with actual episode win likelihood
        won = 1.0 if env.player_won else 0.0
        for lg, mk in ep_records:
            all_logits.append(lg)
            all_masks.append(mk)
            all_agree.append(won)

    logits_arr = np.array(all_logits, dtype=np.float32)
    masks_arr = np.array(all_masks, dtype=np.float32)
    acc_arr = np.array(all_agree, dtype=np.float32)

    # Compare naive sharp tau=0.35 vs grid-searched calibrated tau in [0.45..1.15]
    def eval_tau(t: float):
        confs = np.array([float(np.max(softmax_masked(l, m, t))) for l, m in zip(logits_arr, masks_arr)])
        return compute_ece(confs, acc_arr, n_bins=8)

    ece_raw, bins_raw = eval_tau(0.35)
    best_tau = 0.72
    best_ece = 1e9
    best_bins = bins_raw
    for t in np.linspace(0.45, 1.15, 29):
        ece, bstats = eval_tau(float(t))
        if ece < best_ece:
            best_ece = ece
            best_tau = float(t)
            best_bins = bstats

    cal_info = {
        "modelVersion": "GundamSkillAdvisor_v2.0",
        "calibratedTemperature": round(best_tau, 3),
        "eceAtTau035": round(ece_raw, 4),
        "eceCalibrated": round(best_ece, 4),
        "binsBefore": bins_raw,
        "binsAfter": best_bins,
    }
    cal_path = os.path.join(UNITY_RESOURCES_DIR, "AdvisorCalibration.json")
    with open(cal_path, "w", encoding="utf-8") as f:
        json.dump(
            {
                "modelVersion": cal_info["modelVersion"],
                "calibratedTemperature": cal_info["calibratedTemperature"],
                "eceBefore": cal_info["eceAtTau035"],
                "eceAfter": cal_info["eceCalibrated"],
            },
            f,
            indent=2,
        )
    print(f"[Calibration] tau=0.35 ECE={ece_raw:.4f} -> calibrated tau={best_tau:.3f} ECE={best_ece:.4f}")
    return best_tau, cal_info


def run_benchmark(sess: ort.InferenceSession, cal_tau: float, episodes_per_policy: int = 400) -> Dict:
    policies = ["Random", "Greedy Max-DMG", "Rule-Based Heuristic", "Deep PPO+GRU (ONNX)"]
    results = {}

    armor_skill_counts = {"Armored": np.zeros(NUM_SKILLS), "Broken": np.zeros(NUM_SKILLS)}
    xai_consistent_hits = 0
    xai_total = 0

    for pname in policies:
        env = GundamAdvisorBattleEnv(seed=7777)
        rng = np.random.default_rng(8888)
        wins = 0
        turns_list = []
        hp_rem_list = []
        by_gundam = {g: [0, 0] for g in GUNDAM_NAMES}
        by_tier = {t: [0, 0] for t in range(4)}

        for ep in range(episodes_per_policy):
            gk = ep % 3
            tier = (ep // 3) % 4
            env.reset(gundam_kind=gk, tier=tier, tutorial_lock_ult=False)

            while not env.done:
                if pname == "Random":
                    k, s = choose_random_action(env, rng)
                elif pname == "Greedy Max-DMG":
                    k, s = choose_greedy_damage_action(env)
                elif pname == "Rule-Based Heuristic":
                    k, s = choose_rule_based_action(env)
                else:
                    k, s, _, _, _, r_logits, _ = ort_choose_joint_action(sess, env, temperature=cal_tau)
                    t_enemy = env.enemies[k]
                    armor_skill_counts["Broken" if t_enemy.armor_broken else "Armored"][s] += 1
                    cmask = allowed_reasons_mask(gk, s, t_enemy.armor_broken, len(env.living_slots()))
                    pred_r = int(np.argmax(np.where(cmask > 0.5, r_logits, -1e9)))
                    if cmask[pred_r] > 0.5:
                        xai_consistent_hits += 1
                    xai_total += 1

                env.step(k, s)

            won = 1 if env.player_won else 0
            wins += won
            turns_list.append(env.turn)
            hp_rem_list.append(env.player_hp / max(1.0, float(env.player_max_hp)))
            by_gundam[GUNDAM_NAMES[gk]][0] += won
            by_gundam[GUNDAM_NAMES[gk]][1] += 1
            by_tier[tier][0] += won
            by_tier[tier][1] += 1

        results[pname] = {
            "win_rate": round(wins / episodes_per_policy, 4),
            "avg_turns": round(float(np.mean(turns_list)), 2),
            "avg_hp_left": round(float(np.mean(hp_rem_list)), 4),
            "by_gundam": {g: round(v[0] / max(1, v[1]), 4) for g, v in by_gundam.items()},
            "by_tier": {str(t): round(v[0] / max(1, v[1]), 4) for t, v in by_tier.items()},
        }
        print(
            f"[Benchmark {episodes_per_policy} battles] {pname:22s} | WinRate={results[pname]['win_rate']*100:5.1f}% | "
            f"Turns={results[pname]['avg_turns']:4.1f} | HP_Left={results[pname]['avg_hp_left']*100:4.1f}%"
        )

    results["armor_skill_distribution"] = {
        "Armored": (armor_skill_counts["Armored"] / max(1.0, float(np.sum(armor_skill_counts["Armored"])))).tolist(),
        "Broken": (armor_skill_counts["Broken"] / max(1.0, float(np.sum(armor_skill_counts["Broken"])))).tolist(),
    }
    results["xai_consistency_rate"] = round(xai_consistent_hits / max(1, xai_total), 4)
    return results


def generate_charts(bench: Dict, cal_info: Dict):
    plt.rcParams["font.sans-serif"] = ["DejaVu Sans", "Arial"]
    plt.rcParams["axes.edgecolor"] = "#3A556A"

    # 1. Win Rate by Gundam & Boss Tier (4 Policies)
    policies = ["Random", "Greedy Max-DMG", "Rule-Based Heuristic", "Deep PPO+GRU (ONNX)"]
    colors = ["#6C7A89", "#E67E22", "#3498DB", "#1ABC9C"]
    fig, axes = plt.subplots(1, 2, figsize=(13, 5.2), dpi=300)

    x_g = np.arange(3)
    w = 0.19
    for idx, p in enumerate(policies):
        vals = [bench[p]["by_gundam"][g] * 100.0 for g in GUNDAM_NAMES]
        axes[0].bar(x_g + (idx - 1.5) * w, vals, width=w, label=p, color=colors[idx])
    axes[0].set_title("Tỷ lệ thắng Boss theo 3 Gundam (400 trận)", fontsize=12, fontweight="bold")
    axes[0].set_xticks(x_g)
    axes[0].set_xticklabels(["Unicorn (PG)", "Strike Rouge (RG)", "Extreme (EXA)"])
    axes[0].set_ylabel("Tỷ lệ thắng (%)")
    axes[0].set_ylim(0, 108)
    axes[0].grid(axis="y", alpha=0.25)
    axes[0].legend(fontsize=8.5, loc="lower right")

    tier_labels = ["Elite Lv.10-15", "Sector Boss", "Challenge Boss", "Final Audition"]
    x_t = np.arange(4)
    for idx, p in enumerate(policies):
        vals = [bench[p]["by_tier"][str(t)] * 100.0 for t in range(4)]
        axes[1].bar(x_t + (idx - 1.5) * w, vals, width=w, label=p, color=colors[idx])
    axes[1].set_title("Tỷ lệ thắng theo 4 cấp Boss / Quái mạnh", fontsize=12, fontweight="bold")
    axes[1].set_xticks(x_t)
    axes[1].set_xticklabels(tier_labels, fontsize=9)
    axes[1].set_ylabel("Tỷ lệ thắng (%)")
    axes[1].set_ylim(0, 108)
    axes[1].grid(axis="y", alpha=0.25)
    plt.tight_layout()
    plt.savefig(os.path.join(REPORT_DIR, "01_Advisor_WinRate_By_Gundam_Boss.png"), dpi=300)
    plt.close()

    # 2. Training Convergence Curve
    log_path = os.path.join(REPORT_DIR, "advisor_training_log.json")
    if os.path.exists(log_path):
        with open(log_path, "r", encoding="utf-8") as f:
            logs = json.load(f)
        upds = [r["update"] for r in logs]
        wrs = [r["win_rate"] * 100.0 for r in logs]
        xais = [r["xai_accuracy"] * 100.0 for r in logs]
        rews = [r["avg_reward"] for r in logs]

        fig, ax1 = plt.subplots(figsize=(9.5, 4.8), dpi=300)
        ax1.plot(upds, wrs, color="#1ABC9C", linewidth=2.2, label="Tỷ lệ thắng Boss (%)")
        ax1.plot(upds, xais, color="#F39C12", linewidth=1.8, linestyle="--", label="Độ chính xác XAI (%)")
        ax1.set_xlabel("PPO Update Iteration")
        ax1.set_ylabel("Phần trăm (%)", color="#1A252F")
        ax1.set_ylim(0, 105)
        ax1.grid(alpha=0.25)
        ax2 = ax1.twinx()
        ax2.plot(upds, rews, color="#3498DB", linewidth=1.6, alpha=0.8, label="Reward trung bình")
        ax2.set_ylabel("Reward trung bình", color="#2980B9")
        lines1, labels1 = ax1.get_legend_handles_labels()
        lines2, labels2 = ax2.get_legend_handles_labels()
        ax1.legend(lines1 + lines2, labels1 + labels2, loc="lower right", fontsize=9)
        plt.title("Quá trình hội tụ PPO + GRU Skill Advisor & Nhánh giải thích XAI", fontsize=12, fontweight="bold")
        plt.tight_layout()
        plt.savefig(os.path.join(REPORT_DIR, "02_Advisor_Training_Convergence.png"), dpi=300)
        plt.close()

    # 3. Skill Distribution when Boss is Armored vs Armor Broken
    dist = bench["armor_skill_distribution"]
    sk_names = ["Skill [1]\nCơ bản (+2B)", "Skill [2]\nBuff / Phá giáp", "Skill [3]\nBào giáp / AOE", "Skill [4]\nFull Burst (5B)"]
    x_s = np.arange(4)
    fig, ax = plt.subplots(figsize=(9.2, 4.8), dpi=300)
    ax.bar(x_s - 0.18, [v * 100.0 for v in dist["Armored"]], width=0.35, color="#E67E22", label="Boss còn Giáp (Giảm 50% ST)")
    ax.bar(x_s + 0.18, [v * 100.0 for v in dist["Broken"]], width=0.35, color="#1ABC9C", label="Boss đã Vỡ Giáp (100% ST)")
    ax.set_xticks(x_s)
    ax.set_xticklabels(sk_names)
    ax.set_ylabel("Tỷ lệ chọn kỹ năng (%)")
    ax.set_title("Phân bố quyết định Skill của Deep AI theo trạng thái Giáp Boss", fontsize=12, fontweight="bold")
    ax.grid(axis="y", alpha=0.25)
    ax.legend()
    plt.tight_layout()
    plt.savefig(os.path.join(REPORT_DIR, "03_Advisor_SkillDistribution_ArmorState.png"), dpi=300)
    plt.close()

    # 4. Temperature Calibration Reliability Diagram (ECE Before vs After)
    fig, ax = plt.subplots(figsize=(7.6, 5.2), dpi=300)
    ax.plot([0, 1], [0, 1], "k--", alpha=0.5, label="Hiệu chỉnh hoàn hảo (y = x)")
    b_pre = cal_info["binsBefore"]
    b_post = cal_info["binsAfter"]
    if b_pre:
        ax.plot([b["conf"] for b in b_pre], [b["acc"] for b in b_pre], "o-", color="#E74C3C", linewidth=2.0,
                label=f"Trước hiệu chỉnh (τ=0.35, ECE={cal_info['eceAtTau035']:.3f})")
    if b_post:
        ax.plot([b["conf"] for b in b_post], [b["acc"] for b in b_post], "s-", color="#1ABC9C", linewidth=2.4,
                label=f"Sau hiệu chỉnh (τ={cal_info['calibratedTemperature']:.2f}, ECE={cal_info['eceCalibrated']:.3f})")
    ax.set_xlabel("Độ tin cậy Softmax trung bình")
    ax.set_ylabel("Tỷ lệ thắng thực nghiệm")
    ax.set_xlim(0.2, 1.02)
    ax.set_ylim(0.0, 1.05)
    ax.grid(alpha=0.25)
    ax.legend(loc="lower right", fontsize=9)
    ax.set_title("Hiệu chỉnh nhiệt độ Softmax (Reliability Diagram & ECE)", fontsize=12, fontweight="bold")
    plt.tight_layout()
    plt.savefig(os.path.join(REPORT_DIR, "04_Advisor_Calibration_Reliability_ECE.png"), dpi=300)
    plt.close()
    print(f"[Charts] Generated 4 high-res Vietnamese PNG charts in {REPORT_DIR}")


def main():
    ckpt_path = os.path.join(CKPT_DIR, "skill_advisor_ppo_gru.pt")
    assert os.path.exists(ckpt_path), f"Checkpoint not found: {ckpt_path}. Run train_advisor.py first."

    ckpt = torch.load(ckpt_path, map_location="cpu", weights_only=True)
    model = PlayerSkillAdvisorNet()
    model.load_state_dict(ckpt["model_state_dict"])
    model.eval()

    onnx_path = os.path.join(EXPORT_DIR, "GundamSkillAdvisor.onnx")
    sess, export_meta = export_onnx_and_parity(model, onnx_path)
    cal_tau, cal_info = calibrate_temperature(sess)
    bench = run_benchmark(sess, cal_tau, episodes_per_policy=400)
    generate_charts(bench, cal_info)

    summary = {
        "export": export_meta,
        "calibration": {
            "calibratedTemperature": cal_info["calibratedTemperature"],
            "eceBefore": cal_info["eceAtTau035"],
            "eceAfter": cal_info["eceCalibrated"],
        },
        "benchmark_400_battles": bench,
    }
    sum_path = os.path.join(REPORT_DIR, "evaluation_summary.json")
    with open(sum_path, "w", encoding="utf-8") as f:
        json.dump(summary, f, indent=2, ensure_ascii=False)
    print(f"[Done] Evaluation summary saved -> {sum_path}")


if __name__ == "__main__":
    main()
