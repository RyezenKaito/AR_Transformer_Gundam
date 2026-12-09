"""Final stage of the overnight run: export ONNX, verify parity, evaluate candidate vs
production on identical seeds, apply the promotion gate, draw curves, write report.

Nothing here touches Assets/. Candidates land in runs/<run>/candidates/; promote.py copies them.

  python finalize.py --run-dir runs/<run> [--quick]
"""
from __future__ import annotations

import argparse
import json
import os
import shutil
import time

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt
import numpy as np
import torch

from common import ADVISOR_DIR, BOTAI_DIR, MODEL_FILES, UNITY_RESOURCES, import_advisor_eval, log, read_jsonl, write_json

plt.rcParams.update({"font.family": "DejaVu Sans", "font.size": 10, "axes.spines.top": False,
                     "axes.spines.right": False, "axes.grid": True, "grid.alpha": 0.25})
COL = ["#2563eb", "#dc2626", "#16a34a", "#d97706", "#7c3aed", "#0891b2"]


def strong_score(by_level: dict) -> float:
    v = [x for l, x in by_level.items() if int(l) >= 15]
    return float(np.mean(v)) if v else 0.0


def eval_bot(policy, levels, episodes):
    from eval_and_export import evaluate_policy

    res = evaluate_policy(policy, levels, episodes_per_level=episodes, seed=777000)
    return {str(k): v for k, v in res.items()}


def bot_gate(cand: dict, prod: dict, margin: float) -> dict:
    cs = strong_score({l: r["win_rate_pct"] for l, r in cand.items()})
    ps = strong_score({l: r["win_rate_pct"] for l, r in prod.items()}) if prod else None
    c1 = cand.get("1", {}).get("win_rate_pct", 0.0)
    p1 = prod.get("1", {}).get("win_rate_pct", 0.0) if prod else 0.0
    curve_ok = c1 <= max(10.0, p1 + 10.0)
    stronger = ps is None or cs >= ps + margin
    return {"candidate_score": round(cs, 2), "production_score": None if ps is None else round(ps, 2),
            "level1_candidate": c1, "level1_production": p1, "difficulty_curve_ok": curve_ok,
            "stronger": stronger, "pass": bool(stronger and curve_ok)}


def finalize_ppo(run_dir, fe, margin, quick):
    from eval_and_export import OnnxPpoGruPolicy, export_and_verify_onnx
    from models import PpoGruBotNet
    from sim_env import HeuristicGreedyPolicy, RuleBasedModuloPolicy

    best = os.path.join(run_dir, "ppo", "best.pt")
    if not os.path.exists(best):
        return None
    ck = torch.load(best, map_location="cpu", weights_only=False)
    net = PpoGruBotNet(); net.load_state_dict(ck["model"]); net.eval()
    cand_dir = os.path.join(run_dir, "candidates"); os.makedirs(cand_dir, exist_ok=True)
    onnx_path = os.path.join(cand_dir, MODEL_FILES["ppo"])
    parity = export_and_verify_onnx(net, onnx_path, "PPO+GRU candidate")
    levels, eps = fe["bot_levels"], (10 if quick else fe["bot_episodes"])
    res = {"candidate": eval_bot(OnnxPpoGruPolicy(onnx_path), levels, eps)}
    prod_path = os.path.join(UNITY_RESOURCES, MODEL_FILES["ppo"])
    res["production"] = eval_bot(OnnxPpoGruPolicy(prod_path), levels, eps) if os.path.exists(prod_path) else {}
    res["HeuristicGreedy"] = eval_bot(HeuristicGreedyPolicy(), levels, eps)
    res["RuleBased"] = eval_bot(RuleBasedModuloPolicy(), levels, eps)
    gate = bot_gate(res["candidate"], res["production"], margin)
    return {"parity": parity, "eval": res, "gate": gate, "best_ckpt": {k: ck.get(k) for k in ("update", "steps", "score")}}


def finalize_alphazero(run_dir, fe, margin, quick):
    from eval_and_export import AlphaZeroEvalPolicy, export_and_verify_onnx
    from models import AlphaZeroPolicyValueNet

    best = os.path.join(run_dir, "alphazero", "best.pt")
    if not os.path.exists(best):
        return None
    ck = torch.load(best, map_location="cpu", weights_only=False)
    net = AlphaZeroPolicyValueNet(); net.load_state_dict(ck["model"]); net.eval()
    cand_dir = os.path.join(run_dir, "candidates"); os.makedirs(cand_dir, exist_ok=True)
    onnx_path = os.path.join(cand_dir, MODEL_FILES["alphazero"])
    parity = export_and_verify_onnx(net, onnx_path, "AlphaZero candidate")
    levels = [1, 10, 15, 20, 30]
    eps = 4 if quick else fe["alphazero_episodes"]
    cap = 10 if quick else fe["alphazero_cap_sims"]
    dev = torch.device("cpu")
    res = {"candidate": eval_bot(AlphaZeroEvalPolicy(net, dev, cap_sims=cap), levels, eps), "production": {}}
    prod_ck = os.path.join(BOTAI_DIR, "checkpoints", "alphazero_bot.pt")
    if os.path.exists(prod_ck):
        pn = AlphaZeroPolicyValueNet(); pn.load_state_dict(torch.load(prod_ck, map_location="cpu", weights_only=True)); pn.eval()
        res["production"] = eval_bot(AlphaZeroEvalPolicy(pn, dev, cap_sims=cap), levels, eps)
    gate = bot_gate(res["candidate"], res["production"], margin)
    return {"parity": parity, "eval": res, "gate": gate, "best_ckpt": {k: ck.get(k) for k in ("iter", "games", "score")}}


def finalize_advisor(run_dir, fe, margin, quick):
    from advisor_model import PlayerSkillAdvisorNet

    best = os.path.join(run_dir, "advisor", "best.pt")
    if not os.path.exists(best):
        return None
    cand_dir = os.path.join(run_dir, "candidates"); os.makedirs(cand_dir, exist_ok=True)
    chart_dir = os.path.join(run_dir, "advisor", "charts")
    eea = import_advisor_eval(cand_dir)          # parity vectors + calibration land in candidates/
    eea.REPORT_DIR = chart_dir; os.makedirs(chart_dir, exist_ok=True)
    ck = torch.load(best, map_location="cpu", weights_only=False)
    net = PlayerSkillAdvisorNet(); net.load_state_dict(ck["model_state_dict"]); net.eval()
    exp_dir = os.path.join(run_dir, "advisor", "export"); os.makedirs(exp_dir, exist_ok=True)
    sess, parity = eea.export_onnx_and_parity(net, os.path.join(exp_dir, MODEL_FILES["advisor"]))
    tau, cal = eea.calibrate_temperature(sess)
    battles = 24 if quick else fe["advisor_battles"]
    bench = eea.run_benchmark(sess, tau, episodes_per_policy=battles)
    try:
        eea.generate_charts(bench, cal)
    except Exception as e:  # charts are optional
        log("finalize", f"advisor charts skipped: {e}")
    prod = {}
    prod_path = os.path.join(UNITY_RESOURCES, MODEL_FILES["advisor"])
    if os.path.exists(prod_path):
        import onnxruntime as ort

        ptau = 1.15
        pc = os.path.join(UNITY_RESOURCES, "AdvisorCalibration.json")
        if os.path.exists(pc):
            ptau = json.load(open(pc, encoding="utf-8")).get("calibratedTemperature", ptau)
        psess = ort.InferenceSession(prod_path, providers=["CPUExecutionProvider"])
        prod = eea.run_benchmark(psess, ptau, episodes_per_policy=battles)
    key = "Deep PPO+GRU (ONNX)"
    cs = bench[key]["win_rate"] * 100
    ps = prod[key]["win_rate"] * 100 if prod else None
    gate = {"candidate_score": round(cs, 2), "production_score": None if ps is None else round(ps, 2),
            "xai_consistency": bench.get("xai_consistency_rate"),
            "pass": bool((ps is None or cs >= ps + margin) and bench.get("xai_consistency_rate", 1.0) >= 0.99)}
    return {"parity": parity, "calibration": {k: cal[k] for k in ("calibratedTemperature", "eceAtTau035", "eceCalibrated")},
            "eval": {"candidate": bench, "production": prod}, "gate": gate,
            "best_ckpt": {"update": ck.get("update"), "win_rate": ck.get("win_rate")}}


# ───────────────────────────── charts ─────────────────────────────


def ma(a, k):
    a = np.asarray(a, float)
    if len(a) < k or k < 2:
        return np.arange(len(a)), a
    return np.arange(k - 1, len(a)), np.convolve(a, np.ones(k) / k, mode="valid")


def plot_curves(run_dir: str) -> list:
    out = []
    fig_dir = os.path.join(run_dir, "figures"); os.makedirs(fig_dir, exist_ok=True)
    # PPO
    tl, el = read_jsonl(os.path.join(run_dir, "ppo", "train_log.jsonl")), read_jsonl(os.path.join(run_dir, "ppo", "eval_log.jsonl"))
    if tl:
        f, ax = plt.subplots(2, 3, figsize=(15, 7.5)); f.suptitle("PPO + GRU — learning curves (đêm train)", fontsize=13)
        x = np.array([r["steps"] for r in tl]) / 1e6
        for a, k, t, c in [(ax[0, 0], "avg_return", "Average return (300 ep gần nhất)", 0), (ax[0, 1], "win_rate_pct", "Win-rate khi train (%)", 2),
                           (ax[0, 2], "entropy", "Entropy policy", 3), (ax[1, 0], "vf_loss", "Value loss", 1),
                           (ax[1, 1], "approx_kl", "Approx KL", 4)]:
            y = [r[k] for r in tl]; a.plot(x, y, c=COL[c], alpha=.35); i, m = ma(y, 10); a.plot(x[i], m, c=COL[c], lw=2); a.set_title(t); a.set_xlabel("triệu bước")
        if el:
            ex = np.array([r["steps"] for r in el]) / 1e6
            for j, lv in enumerate(el[0]["by_level"]):
                ax[1, 2].plot(ex, [r["by_level"][lv] for r in el], "o-", ms=3, c=COL[j % 6], label=f"L{lv}")
            ax[1, 2].set_title("Eval held-out: win-rate theo level (%)"); ax[1, 2].legend(fontsize=8); ax[1, 2].set_xlabel("triệu bước")
        f.tight_layout(); p = os.path.join(fig_dir, "ppo_learning_curves.png"); f.savefig(p, dpi=140); plt.close(f); out.append(p)
    # AlphaZero
    tl, el = read_jsonl(os.path.join(run_dir, "alphazero", "train_log.jsonl")), read_jsonl(os.path.join(run_dir, "alphazero", "eval_log.jsonl"))
    if tl:
        f, ax = plt.subplots(1, 4, figsize=(17, 3.8)); f.suptitle("AlphaZero + MCTS — learning curves", fontsize=13)
        x = [r["games"] for r in tl]
        for a, k, t, c in [(ax[0], "selfplay_win_pct", "Win-rate self-play (%)", 2), (ax[1], "policy_loss", "Policy loss", 4), (ax[2], "value_loss", "Value loss", 1)]:
            y = [r[k] for r in tl]; a.plot(x, y, c=COL[c], alpha=.35); i, m = ma(y, 10); a.plot(np.array(x)[i], m, c=COL[c], lw=2); a.set_title(t); a.set_xlabel("số trận self-play")
        if el:
            for j, lv in enumerate(el[0]["by_level"]):
                ax[3].plot([r["games"] for r in el], [r["by_level"][lv] for r in el], "o-", ms=3, c=COL[j % 6], label=f"L{lv}")
            ax[3].legend(fontsize=8); ax[3].set_title("Eval held-out (%)"); ax[3].set_xlabel("số trận self-play")
        f.tight_layout(); p = os.path.join(fig_dir, "alphazero_learning_curves.png"); f.savefig(p, dpi=140); plt.close(f); out.append(p)
    # Advisor
    tl, el = read_jsonl(os.path.join(run_dir, "advisor", "train_log.jsonl")), read_jsonl(os.path.join(run_dir, "advisor", "eval_log.jsonl"))
    if tl:
        f, ax = plt.subplots(2, 3, figsize=(15, 7.5)); f.suptitle("Skill Advisor — learning curves", fontsize=13)
        x = [r["episodes"] for r in tl]
        for a, k, t, c, s in [(ax[0, 0], "train_win_rate", "Win-rate khi train (%)", 2, 100), (ax[0, 1], "avg_reward", "Reward / trận", 0, 1),
                              (ax[0, 2], "entropy", "Entropy policy", 3, 1), (ax[1, 0], "value", "Win-prob loss (BCE)", 1, 1),
                              (ax[1, 1], "xai_acc", "Độ chính xác XAI (%)", 4, 100)]:
            y = [r[k] * s for r in tl]; a.plot(x, y, c=COL[c], alpha=.35); i, m = ma(y, 10); a.plot(np.array(x)[i], m, c=COL[c], lw=2); a.set_title(t); a.set_xlabel("số trận")
        if el:
            ax[1, 2].plot([r["episodes"] for r in el], [r["score"] for r in el], "o-", c="#111827", label="tổng")
            for j, g in enumerate(el[0]["by_gundam"]):
                ax[1, 2].plot([r["episodes"] for r in el], [r["by_gundam"][g] for r in el], "--", c=COL[j], label=g)
            ax[1, 2].legend(fontsize=8); ax[1, 2].set_title("Eval held-out, chọn chiêu tất định (%)"); ax[1, 2].set_xlabel("số trận")
        f.tight_layout(); p = os.path.join(fig_dir, "advisor_learning_curves.png"); f.savefig(p, dpi=140); plt.close(f); out.append(p)
    return out


def plot_compare(run_dir: str, summary: dict) -> list:
    out = []
    fig_dir = os.path.join(run_dir, "figures")
    for m in ("ppo", "alphazero"):
        r = summary.get(m)
        if not r:
            continue
        f, ax = plt.subplots(figsize=(8, 4.2))
        for j, (name, res) in enumerate(r["eval"].items()):
            if not res:
                continue
            lv = sorted(res, key=int)
            ax.plot([int(l) for l in lv], [res[l]["win_rate_pct"] for l in lv], "o-", lw=2.4 if name == "candidate" else 1.4, c=COL[j], label=name)
        ax.set_title(f"{m}: candidate vs production (cùng seed)"); ax.set_xlabel("level"); ax.set_ylabel("% bot thắng"); ax.legend()
        f.tight_layout(); p = os.path.join(fig_dir, f"{m}_candidate_vs_production.png"); f.savefig(p, dpi=140); plt.close(f); out.append(p)
    r = summary.get("advisor")
    if r:
        f, ax = plt.subplots(figsize=(9, 4.2))
        cand, prod = r["eval"]["candidate"], r["eval"]["production"]
        names = [k for k in cand if isinstance(cand[k], dict) and "win_rate" in cand[k]]
        xx = np.arange(len(names))
        ax.bar(xx - 0.2, [cand[k]["win_rate"] * 100 for k in names], 0.4, label="lần chạy này", color=COL[0])
        if prod:
            ax.bar(xx + 0.2, [prod[k]["win_rate"] * 100 for k in names], 0.4, label="production", color="#9ca3af")
        ax.set_xticks(xx); ax.set_xticklabels(names, fontsize=8); ax.set_ylabel("% người chơi thắng"); ax.legend(); ax.set_title("Skill Advisor: benchmark")
        f.tight_layout(); p = os.path.join(fig_dir, "advisor_candidate_vs_production.png"); f.savefig(p, dpi=140); plt.close(f); out.append(p)
    return out


def write_report(run_dir: str, summary: dict, figs: list) -> str:
    L = [f"# Báo cáo AutoTrain — {os.path.basename(run_dir)}", "",
         f"Tạo lúc {time.strftime('%Y-%m-%d %H:%M')}. Thư mục: `{run_dir}`.", "",
         "## Kết quả cổng duyệt (promotion gate)", "",
         "| Model | Điểm lần này | Điểm production | Đạt cổng? | Ghi chú |", "|---|---:|---:|:---:|---|"]
    names = {"ppo": "PPO + GRU (GundamBotPolicy)", "alphazero": "AlphaZero (GundamAlphaZeroNet)", "advisor": "Skill Advisor (GundamSkillAdvisor)"}
    for m in ("advisor", "ppo", "alphazero"):
        r = summary.get(m)
        if not r:
            L.append(f"| {names[m]} | — | — | — | không train |"); continue
        g = r["gate"]
        note = []
        if "difficulty_curve_ok" in g:
            note.append(f"L1 thắng {g['level1_candidate']}% ({'giữ được độ dễ' if g['difficulty_curve_ok'] else 'level thấp quá khó'})")
        if "xai_consistency" in g:
            note.append(f"XAI nhất quán {g['xai_consistency']}")
        L.append(f"| {names[m]} | {g['candidate_score']} | {g['production_score']} | {'✅' if g['pass'] else '❌'} | {'; '.join(note)} |")
    L += ["", "Điểm bot = trung bình % bot thắng ở level ≥ 15 (cùng seed cho cả hai model). Điểm Advisor = % người chơi thắng khi làm theo gợi ý.",
          "Cổng chỉ đạt khi model mới hơn production ít nhất `gate_margin_pct` và không làm hỏng đường cong độ khó.", "",
          "## Kiểm tra ONNX", ""]
    for m, r in summary.items():
        if isinstance(r, dict) and "parity" in r:
            L.append(f"- **{m}**: `{json.dumps(r['parity'], ensure_ascii=False)}`")
    L += ["", "## Hình", ""] + [f"![{os.path.basename(p)}](figures/{os.path.basename(p)})" for p in figs if "figures" in p]
    L += ["", "## Bước tiếp theo", "",
          "1. Xem bảng trên và các hình learning curve.",
          "2. Nếu muốn đưa model đạt cổng vào game: đóng Unity rồi chạy",
          "   `Tools\\AutoTrain\\.venv-ai\\Scripts\\python Tools\\AutoTrain\\promote.py --run latest`",
          "   (model không đạt cổng sẽ bị bỏ qua, trừ khi thêm `--force`). File cũ được sao lưu vào `Tools/AutoTrain/backups/`.",
          "3. Mở Unity, vào Story Stage 1-1 / 1-2 và Training, bấm F3 (bot) và F4 (advisor) để xem telemetry.", ""]
    p = os.path.join(run_dir, "REPORT.md")
    with open(p, "w", encoding="utf-8") as f:
        f.write("\n".join(L))
    return p


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("--run-dir", required=True)
    ap.add_argument("--config", default=os.path.join(os.path.dirname(os.path.abspath(__file__)), "config.json"))
    ap.add_argument("--quick", action="store_true", help="tiny evaluation (smoke test)")
    ap.add_argument("--models", default=None)
    a = ap.parse_args()
    torch.set_num_threads(max(1, (os.cpu_count() or 2) // 2))
    cfg = json.load(open(a.config, encoding="utf-8"))["pipeline"]
    models = a.models.split(",") if a.models else cfg["models"]
    fe, margin = cfg["final_eval"], cfg["gate_margin_pct"]
    summary = {}
    for m, fn in (("advisor", finalize_advisor), ("ppo", finalize_ppo), ("alphazero", finalize_alphazero)):
        if m not in models:
            continue
        t = time.time()
        try:
            r = fn(a.run_dir, fe, margin, a.quick)
            if r:
                summary[m] = r
                log("finalize", f"{m}: gate {'PASS' if r['gate']['pass'] else 'FAIL'} ({time.time() - t:.0f}s) {r['gate']}")
        except Exception as e:
            import traceback

            traceback.print_exc()
            summary[m + "_error"] = repr(e)
            log("finalize", f"{m}: ERROR {e}")
        write_json(os.path.join(a.run_dir, "summary.json"), summary)
    figs = plot_curves(a.run_dir) + plot_compare(a.run_dir, summary)
    rep = write_report(a.run_dir, summary, figs)
    log("finalize", f"report -> {rep}")


if __name__ == "__main__":
    main()
