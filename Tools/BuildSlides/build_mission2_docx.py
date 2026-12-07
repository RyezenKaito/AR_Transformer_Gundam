"""
Generates a thesis-grade, print-ready Microsoft Word (.docx) report detailing Mission 2:
Deep Learning Progressive Bot AI (PPO + Unrolled GRU & Expectimax-AlphaZero ONNX + Unity Sentis 2.6.1)
for AR_Transformer_Gundam.
"""
from __future__ import annotations

import json
import os
from typing import List, Tuple

import matplotlib
matplotlib.use("Agg")
import matplotlib.patches as patches
import matplotlib.pyplot as plt
import numpy as np
from docx import Document
from docx.enum.table import WD_ALIGN_VERTICAL, WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement, parse_xml
from docx.oxml.ns import nsdecls, qn
from docx.shared import Cm, Inches, Pt, RGBColor

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
BOT_REPORTS = os.path.join(PROJECT_ROOT, "Tools", "BotAI", "Reports")
FIG_DIR = os.path.join(SCRIPT_DIR, "_docx_figures")
OUT_DOCX = os.path.join(PROJECT_ROOT, "Presentation", "BAO_CAO_CHI_TIET_NHIEM_VU_2_DEEP_BOT_AI.docx")

# Print-friendly Academic Colors
NAVY = RGBColor(0x0F, 0x2C, 0x59)
BLUE = RGBColor(0x1D, 0x4E, 0xD8)
TEAL = RGBColor(0x0F, 0x76, 0x6E)
DARK_TEXT = RGBColor(0x1E, 0x29, 0x3B)
MUTED_TEXT = RGBColor(0x47, 0x55, 0x69)
HEX_NAVY = "0F2C59"
HEX_BLUE_BG = "EFF6FF"
HEX_ZEBRA = "F8FAFC"
HEX_HIGHLIGHT = "DCFCE7"
HEX_BORDER = "CBD5E1"


def generate_figures() -> dict:
    """Generates 4 crisp, print-friendly academic figures on clean white backgrounds."""
    os.makedirs(FIG_DIR, exist_ok=True)
    plt.rcParams["font.family"] = "DejaVu Sans"
    figs = {}

    # ------------------------------------------------------------------
    # FIGURE 1: End-to-End Pipeline Architecture (Offline Python -> Unity Sentis)
    # ------------------------------------------------------------------
    fig, ax = plt.subplots(figsize=(10.5, 4.4), dpi=200)
    ax.set_xlim(0, 10.5)
    ax.set_ylim(0, 4.4)
    ax.axis("off")
    fig.patch.set_facecolor("white")

    # Two outer phase boxes
    ax.add_patch(patches.FancyBboxPatch((0.15, 0.25), 4.75, 3.9, boxstyle="round,pad=0.12",
                                        facecolor="#EFF6FF", edgecolor="#1D4ED8", linewidth=1.6))
    ax.text(2.52, 3.92, "1. HUẤN LUYỆN OFFLINE (PYTHON · PYTORCH)",
            ha="center", va="center", fontsize=10, fontweight="bold", color="#0F2C59")

    ax.add_patch(patches.FancyBboxPatch((5.50, 0.25), 4.85, 3.9, boxstyle="round,pad=0.12",
                                        facecolor="#ECFDF5", edgecolor="#0F766E", linewidth=1.6))
    ax.text(7.92, 3.92, "2. SUY LUẬN THỜI GIAN THỰC (UNITY 6 · SENTIS 2.6.1)",
            ha="center", va="center", fontsize=10, fontweight="bold", color="#065F46")

    def box(x, y, w, h, title, sub, fc, ec, tc="#0F172A"):
        ax.add_patch(patches.FancyBboxPatch((x, y), w, h, boxstyle="round,pad=0.08",
                                            facecolor=fc, edgecolor=ec, linewidth=1.3))
        ax.text(x + w / 2, y + h * 0.65, title, ha="center", va="center", fontsize=8.8, fontweight="bold", color=tc)
        ax.text(x + w / 2, y + h * 0.28, sub, ha="center", va="center", fontsize=7.6, color="#334155")

    def arrow(x1, y1, x2, y2, color="#1D4ED8"):
        ax.annotate("", xy=(x2, y2), xytext=(x1, y1),
                    arrowprops=dict(arrowstyle="-|>", color=color, lw=1.6, mutation_scale=13))

    box(0.40, 2.75, 4.25, 0.85, "Headless Battle Simulator (sim_env.py)",
        "25.760 bước/giây · Luật TurnBattleManager + 4 Player Bot", "#FFFFFF", "#3B82F6")
    box(0.40, 1.55, 4.25, 0.85, "Huấn luyện 2 Mô hình Deep RL",
        "PPO + Unrolled GRU (348K steps)  |  Expectimax-AlphaZero", "#FFFFFF", "#3B82F6")
    box(0.40, 0.42, 4.25, 0.80, "Xuất chuẩn ONNX (Opset 15) & Kiểm định ORT",
        "GundamBotPolicy.onnx (247 KB) · GundamAlphaZeroNet.onnx (310 KB)", "#DBEAFE", "#1D4ED8")

    arrow(2.52, 2.72, 2.52, 2.45, "#1D4ED8")
    arrow(2.52, 1.52, 2.52, 1.27, "#1D4ED8")

    # Cross-boundary arrow
    arrow(4.72, 0.82, 5.72, 2.95, "#0F766E")
    ax.text(5.20, 2.10, "ONNX\nResources/", ha="center", va="center", fontsize=7.8,
            fontweight="bold", color="#0F766E", bbox=dict(boxstyle="round,pad=0.2", fc="white", ec="#0F766E"))

    box(5.75, 2.75, 4.35, 0.85, "BattleStateExtractor & BotAiTelemetry",
        "Trích state[32], opp_history[6×6], action_mask[6] từ trận thật", "#FFFFFF", "#0F766E")
    box(5.75, 1.55, 4.35, 0.85, "Unity Inference Engine (Worker · CPU)",
        "SentisPpoGruBotPolicy / SentisAlphaZeroMcts (Coroutine 4 sims/frame)", "#D1FAE5", "#047857")
    box(5.75, 0.42, 4.35, 0.80, "Temperature τ(L) + Mask + DDA ➔ Chiến đấu",
        "TurnBattleManager (30 màn) · StoryBotAiBridge (6 map) · AI HUD [B/F3]", "#FFFFFF", "#0F766E")

    arrow(7.92, 2.72, 7.92, 2.45, "#0F766E")
    arrow(7.92, 1.52, 7.92, 1.27, "#0F766E")

    p1 = os.path.join(FIG_DIR, "fig1_architecture.png")
    plt.tight_layout(pad=0.3)
    plt.savefig(p1, facecolor="white")
    plt.close(fig)
    figs["arch"] = p1

    # ------------------------------------------------------------------
    # FIGURE 2: PpoGruBotNet Internal Neural Architecture
    # ------------------------------------------------------------------
    fig, ax = plt.subplots(figsize=(10.5, 4.0), dpi=200)
    ax.set_xlim(0, 10.5)
    ax.set_ylim(0, 4.0)
    ax.axis("off")
    fig.patch.set_facecolor("white")

    ax.text(5.25, 3.78, "KIẾN TRÚC MẠNG PpoGruBotNet (DIFFICULTY-CONDITIONED PPO + UNROLLED GRU)",
            ha="center", va="center", fontsize=10.2, fontweight="bold", color="#0F2C59")

    box(0.25, 2.35, 1.80, 0.90, "Input 1: state", "[1, 32]\nHP, Ult, Level/30, Map", "#EFF6FF", "#1D4ED8")
    box(0.25, 0.70, 1.80, 0.90, "Input 2: opp_history", "[1, 6, 6]\n6 lượt hành vi Player", "#FEF3C7", "#D97706")

    box(2.55, 2.35, 2.05, 0.90, "State Encoder (MLP)", "32 → 128 → 128\nLayerNorm + ReLU", "#FFFFFF", "#2563EB")
    box(2.55, 0.70, 2.05, 0.90, "Unrolled GRUCell (T=6)", "6 bước → h_opp [48]\n(MatMul/Sigmoid/Tanh)", "#FFFBEB", "#D97706")

    box(5.05, 0.70, 1.50, 0.90, "Gating α(L)", "h_opp × clamp(\n(L−10)/15, 0, 1)", "#FEF9C3", "#CA8A04")

    box(5.05, 2.25, 1.95, 1.05, "Concat + Fusion", "[128 + 48] = 176\n→ 128 (LN + ReLU)", "#ECFDF5", "#059669")

    box(7.55, 2.55, 2.65, 0.85, "Policy Head + Action Mask", "Linear(128→6) · Mask(-1e4)\n➔ logits[1, 6] → τ(L) Softmax", "#DBEAFE", "#1D4ED8")
    box(7.55, 1.25, 2.65, 0.85, "Value Head (Critic)", "Linear(128 → 1)\n➔ State Value V(s) ∈ ℝ", "#F3E8FF", "#7C3AED")
    box(7.55, 0.25, 2.65, 0.65, "Input 3: action_mask [1, 6]", "1 = hợp lệ · 0 = CD / khóa cấp", "#F1F5F9", "#64748B")

    arrow(2.10, 2.80, 2.50, 2.80, "#2563EB")
    arrow(2.10, 1.15, 2.50, 1.15, "#D97706")
    arrow(4.65, 1.15, 5.00, 1.15, "#D97706")
    arrow(4.65, 2.80, 5.00, 2.80, "#2563EB")
    arrow(5.80, 1.65, 5.80, 2.20, "#059669")
    arrow(7.05, 2.85, 7.50, 2.95, "#1D4ED8")
    arrow(7.05, 2.55, 7.50, 1.75, "#7C3AED")
    arrow(8.88, 0.95, 8.88, 2.50, "#64748B")

    p2 = os.path.join(FIG_DIR, "fig2_ppo_gru_net.png")
    plt.tight_layout(pad=0.3)
    plt.savefig(p2, facecolor="white")
    plt.close(fig)
    figs["net"] = p2

    # ------------------------------------------------------------------
    # FIGURE 3: Light-Theme PPO Training Curve (from real ppo_training_log.json)
    # ------------------------------------------------------------------
    with open(os.path.join(BOT_REPORTS, "ppo_training_log.json"), encoding="utf-8") as f:
        ppo_logs = json.load(f)

    fig, (ax1, ax2) = plt.subplots(1, 2, figsize=(10.2, 3.8), dpi=200)
    fig.patch.set_facecolor("white")
    steps = [r["steps"] / 1000.0 for r in ppo_logs]
    rets = [r["avg_return"] for r in ppo_logs]
    wins = [r["win_rate_pct"] for r in ppo_logs]

    ax1.plot(steps, rets, color="#1D4ED8", lw=2.3, marker="o", ms=5)
    ax1.set_title("Đường cong Phần thưởng trung bình (PPO + GRU)", fontsize=10.5, fontweight="bold", color="#0F2C59")
    ax1.set_xlabel("Số bước môi trường (×1.000 bước)", fontsize=9.5)
    ax1.set_ylabel("Mean Episode Return", fontsize=9.5)
    ax1.grid(True, linestyle="--", alpha=0.4)

    ax2.plot(steps, wins, color="#059669", lw=2.3, marker="s", ms=5)
    ax2.set_title("Tỷ lệ thắng của Bot trong giai đoạn Curriculum", fontsize=10.5, fontweight="bold", color="#0F2C59")
    ax2.set_xlabel("Số bước môi trường (×1.000 bước)", fontsize=9.5)
    ax2.set_ylabel("Bot Win Rate (%)", fontsize=9.5)
    ax2.set_ylim(0, max(15, max(wins) + 3))
    ax2.grid(True, linestyle="--", alpha=0.4)

    p3 = os.path.join(FIG_DIR, "fig3_ppo_training_light.png")
    plt.tight_layout(pad=1.2)
    plt.savefig(p3, facecolor="white")
    plt.close(fig)
    figs["ppo_curve"] = p3

    # ------------------------------------------------------------------
    # FIGURE 4: Light-Theme 4-Policy Evaluation Benchmark (from evaluation_summary.json)
    # ------------------------------------------------------------------
    with open(os.path.join(BOT_REPORTS, "evaluation_summary.json"), encoding="utf-8") as f:
        eval_data = json.load(f)["eval"]

    levels = [1, 10, 15, 20, 30]
    fig, (ax1, ax2) = plt.subplots(1, 2, figsize=(10.6, 4.2), dpi=200)
    fig.patch.set_facecolor("white")

    styles = {
        "RuleBasedModulo": ("#64748B", "s", "Rule-Based Modulo (Cũ)"),
        "HeuristicGreedy": ("#D97706", "^", "Heuristic Greedy (1 bước)"),
        "PPO_GRU": ("#1D4ED8", "o", "PPO + GRU (ONNX · Chính)"),
        "Expectimax_AlphaZero": ("#7C3AED", "D", "Expectimax-AlphaZero (MCTS)"),
    }
    for k, (c, m, lbl) in styles.items():
        ys = [eval_data[k][str(lvl)]["win_rate_pct"] for lvl in levels]
        ax1.plot(levels, ys, color=c, marker=m, lw=2.4, ms=6, label=lbl)
    ax1.set_title("Tỷ lệ thắng của 4 chính sách Bot (Level 1 → 30)", fontsize=10.2, fontweight="bold", color="#0F2C59")
    ax1.set_xlabel("Cấp độ chiến dịch (Global Level)", fontsize=9.5)
    ax1.set_ylabel("Tỷ lệ thắng của Bot (%)", fontsize=9.5)
    ax1.set_xticks(levels)
    ax1.set_ylim(0, 68)
    ax1.grid(True, linestyle="--", alpha=0.35)
    ax1.legend(loc="upper left", fontsize=8.2, frameon=True)

    keys = ["RuleBasedModulo", "HeuristicGreedy", "PPO_GRU", "Expectimax_AlphaZero"]
    x = np.arange(len(keys))
    w = 0.26
    wr = [eval_data[k]["30"]["win_rate_pct"] for k in keys]
    gb = [eval_data[k]["30"]["guard_break_rate_pct"] for k in keys]
    tg = [eval_data[k]["30"]["tactical_guard_vs_ult_pct"] for k in keys]
    ax2.bar(x - w, wr, w, color="#1D4ED8", label="Win Rate Lv.30 (%)")
    ax2.bar(x, gb, w, color="#EA580C", label="Phá Guard (%)")
    ax2.bar(x + w, tg, w, color="#059669", label="Thủ trước EarthPrison (%)")
    ax2.set_title("Phân tích hành vi chiến thuật tại Boss Level 30", fontsize=10.2, fontweight="bold", color="#0F2C59")
    ax2.set_xticks(x)
    ax2.set_xticklabels(["Modulo\n(Cũ)", "Greedy\n(1 bước)", "PPO+GRU\n(ONNX)", "AlphaZero\n(MCTS)"], fontsize=8.6)
    ax2.set_ylabel("Tỷ lệ (%)", fontsize=9.5)
    ax2.set_ylim(0, 72)
    ax2.grid(True, axis="y", linestyle="--", alpha=0.35)
    ax2.legend(loc="upper left", fontsize=8.0, frameon=True)

    p4 = os.path.join(FIG_DIR, "fig4_benchmark_light.png")
    plt.tight_layout(pad=1.2)
    plt.savefig(p4, facecolor="white")
    plt.close(fig)
    figs["bench"] = p4

    return figs


# ==============================================================================
# DOCX HELPER UTILITIES
# ==============================================================================
def set_cell_shading(cell, fill_hex: str):
    tcPr = cell._tc.get_or_add_tcPr()
    shd = parse_xml(f'<w:shd {nsdecls("w")} w:fill="{fill_hex}"/>')
    tcPr.append(shd)


def set_cell_margins(cell, top=80, bottom=80, left=110, right=110):
    tcPr = cell._tc.get_or_add_tcPr()
    tcMar = OxmlElement("w:tcMar")
    for m, val in [("top", top), ("bottom", bottom), ("left", left), ("right", right)]:
        node = OxmlElement(f"w:{m}")
        node.set(qn("w:w"), str(val))
        node.set(qn("w:type"), "dxa")
        tcMar.append(node)
    tcPr.append(tcMar)


def set_table_borders(table, border_hex: str = HEX_BORDER):
    tblPr = table._tbl.tblPr
    borders = parse_xml(
        f'<w:tblBorders {nsdecls("w")}>'
        f'<w:top w:val="single" w:sz="6" w:space="0" w:color="{border_hex}"/>'
        f'<w:bottom w:val="single" w:sz="8" w:space="0" w:color="{HEX_NAVY}"/>'
        f'<w:left w:val="single" w:sz="4" w:space="0" w:color="{border_hex}"/>'
        f'<w:right w:val="single" w:sz="4" w:space="0" w:color="{border_hex}"/>'
        f'<w:insideH w:val="single" w:sz="4" w:space="0" w:color="{border_hex}"/>'
        f'<w:insideV w:val="single" w:sz="4" w:space="0" w:color="{border_hex}"/>'
        f'</w:tblBorders>'
    )
    tblPr.append(borders)


def add_page_number(paragraph):
    run = paragraph.add_run("Trang ")
    run.font.name = "Times New Roman"
    run.font.size = Pt(10)
    run.font.color.rgb = MUTED_TEXT

    fld1 = OxmlElement("w:fldChar")
    fld1.set(qn("w:fldCharType"), "begin")
    instr = OxmlElement("w:instrText")
    instr.set(qn("xml:space"), "preserve")
    instr.text = "PAGE"
    fld2 = OxmlElement("w:fldChar")
    fld2.set(qn("w:fldCharType"), "end")
    r = paragraph.add_run()
    r.font.name = "Times New Roman"
    r.font.size = Pt(10)
    r.font.color.rgb = MUTED_TEXT
    r._r.append(fld1)
    r._r.append(instr)
    r._r.append(fld2)


def add_heading_1(doc: Document, text: str):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(14)
    p.paragraph_format.space_after = Pt(6)
    p.paragraph_format.keep_with_next = True
    # Bottom navy underline on H1
    pPr = p._p.get_or_add_pPr()
    pBdr = parse_xml(f'<w:pBdr {nsdecls("w")}><w:bottom w:val="single" w:sz="10" w:space="3" w:color="{HEX_NAVY}"/></w:pBdr>')
    pPr.append(pBdr)
    r = p.add_run(text)
    r.font.name = "Times New Roman"
    r.font.size = Pt(15)
    r.font.bold = True
    r.font.color.rgb = NAVY
    return p


def add_heading_2(doc: Document, text: str):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(10)
    p.paragraph_format.space_after = Pt(4)
    p.paragraph_format.keep_with_next = True
    r = p.add_run(text)
    r.font.name = "Times New Roman"
    r.font.size = Pt(13.5)
    r.font.bold = True
    r.font.color.rgb = BLUE
    return p


def add_body(doc: Document, text: str, bold_prefix: str = "", space_after: float = 5.0):
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
    p.paragraph_format.line_spacing = 1.28
    p.paragraph_format.space_after = Pt(space_after)
    if bold_prefix:
        rb = p.add_run(bold_prefix)
        rb.font.name = "Times New Roman"
        rb.font.size = Pt(12.5)
        rb.font.bold = True
        rb.font.color.rgb = DARK_TEXT
    r = p.add_run(text)
    r.font.name = "Times New Roman"
    r.font.size = Pt(12.5)
    r.font.color.rgb = DARK_TEXT
    return p


def add_bullet(doc: Document, bold_prefix: str, text: str):
    p = doc.add_paragraph(style="List Bullet")
    p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
    p.paragraph_format.line_spacing = 1.25
    p.paragraph_format.space_after = Pt(3.5)
    if bold_prefix:
        rb = p.add_run(bold_prefix)
        rb.font.name = "Times New Roman"
        rb.font.size = Pt(12)
        rb.font.bold = True
        rb.font.color.rgb = DARK_TEXT
    r = p.add_run(text)
    r.font.name = "Times New Roman"
    r.font.size = Pt(12)
    r.font.color.rgb = DARK_TEXT
    return p


def add_callout(doc: Document, title: str, body: str):
    tbl = doc.add_table(rows=1, cols=1)
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    cell = tbl.cell(0, 0)
    set_cell_shading(cell, HEX_BLUE_BG)
    set_cell_margins(cell, top=110, bottom=110, left=180, right=150)
    tcPr = cell._tc.get_or_add_tcPr()
    borders = parse_xml(
        f'<w:tcBorders {nsdecls("w")}>'
        f'<w:top w:val="single" w:sz="4" w:space="0" w:color="BFDBFE"/>'
        f'<w:bottom w:val="single" w:sz="4" w:space="0" w:color="BFDBFE"/>'
        f'<w:right w:val="single" w:sz="4" w:space="0" w:color="BFDBFE"/>'
        f'<w:left w:val="single" w:sz="24" w:space="0" w:color="1D4ED8"/>'
        f'</w:tcBorders>'
    )
    tcPr.append(borders)
    p = cell.paragraphs[0]
    p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
    p.paragraph_format.line_spacing = 1.22
    r1 = p.add_run(title + "\n")
    r1.font.name = "Times New Roman"
    r1.font.size = Pt(12)
    r1.font.bold = True
    r1.font.color.rgb = NAVY
    r2 = p.add_run(body)
    r2.font.name = "Times New Roman"
    r2.font.size = Pt(11.5)
    r2.font.color.rgb = DARK_TEXT
    sp = doc.add_paragraph()
    sp.paragraph_format.space_after = Pt(4)


def add_formula_box(doc: Document, formula: str, note: str = ""):
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.space_before = Pt(4)
    p.paragraph_format.space_after = Pt(2 if note else 6)
    r = p.add_run(formula)
    r.font.name = "Cambria Math"
    r.font.size = Pt(12)
    r.font.bold = True
    r.font.color.rgb = NAVY
    if note:
        pn = doc.add_paragraph()
        pn.alignment = WD_ALIGN_PARAGRAPH.CENTER
        pn.paragraph_format.space_after = Pt(6)
        rn = pn.add_run(note)
        rn.font.name = "Times New Roman"
        rn.font.size = Pt(10.5)
        rn.font.italic = True
        rn.font.color.rgb = MUTED_TEXT


def add_styled_table(doc: Document, headers: List[str], rows: List[List[str]],
                     col_widths_cm: List[float], highlight_row: int = -1, left_cols: Tuple[int, ...] = (0,)):
    tbl = doc.add_table(rows=len(rows) + 1, cols=len(headers))
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    set_table_borders(tbl)

    # Header row
    hdr_row = tbl.rows[0]
    trPr = hdr_row._tr.get_or_add_trPr()
    trPr.append(OxmlElement("w:tblHeader"))
    for c, htxt in enumerate(headers):
        cell = hdr_row.cells[c]
        cell.width = Cm(col_widths_cm[c])
        cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
        set_cell_shading(cell, HEX_NAVY)
        set_cell_margins(cell, top=90, bottom=90, left=80, right=80)
        p = cell.paragraphs[0]
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        r = p.add_run(htxt)
        r.font.name = "Times New Roman"
        r.font.size = Pt(10.8)
        r.font.bold = True
        r.font.color.rgb = RGBColor(0xFF, 0xFF, 0xFF)

    for r_idx, rdata in enumerate(rows):
        row = tbl.rows[r_idx + 1]
        is_hl = (r_idx == highlight_row)
        bg = HEX_HIGHLIGHT if is_hl else (HEX_ZEBRA if r_idx % 2 == 1 else "FFFFFF")
        for c, val in enumerate(rdata):
            cell = row.cells[c]
            cell.width = Cm(col_widths_cm[c])
            cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
            set_cell_shading(cell, bg)
            set_cell_margins(cell, top=70, bottom=70, left=80, right=80)
            p = cell.paragraphs[0]
            p.alignment = WD_ALIGN_PARAGRAPH.LEFT if c in left_cols else WD_ALIGN_PARAGRAPH.CENTER
            p.paragraph_format.line_spacing = 1.12
            r = p.add_run(val)
            r.font.name = "Times New Roman"
            r.font.size = Pt(10.5)
            r.font.bold = is_hl or (c == 0)
            r.font.color.rgb = NAVY if is_hl else DARK_TEXT

    sp = doc.add_paragraph()
    sp.paragraph_format.space_after = Pt(4)
    return tbl


def add_figure(doc: Document, image_path: str, caption: str, width_cm: float = 15.6):
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.space_before = Pt(6)
    p.paragraph_format.space_after = Pt(3)
    p.paragraph_format.keep_with_next = True
    p.add_run().add_picture(image_path, width=Cm(width_cm))

    pc = doc.add_paragraph()
    pc.alignment = WD_ALIGN_PARAGRAPH.CENTER
    pc.paragraph_format.space_after = Pt(8)
    rc = pc.add_run(caption)
    rc.font.name = "Times New Roman"
    rc.font.size = Pt(11)
    rc.font.italic = True
    rc.font.color.rgb = MUTED_TEXT


def build_docx():
    figs = generate_figures()
    with open(os.path.join(BOT_REPORTS, "evaluation_summary.json"), encoding="utf-8") as f:
        summary = json.load(f)
    eval_data = summary["eval"]
    onnx_ppo = summary["onnx"]["ppo"]
    onnx_az = summary["onnx"]["alphazero"]

    doc = Document()

    # Configure A4 page & academic margins
    sec = doc.sections[0]
    sec.page_width = Cm(21.0)
    sec.page_height = Cm(29.7)
    sec.top_margin = Cm(2.2)
    sec.bottom_margin = Cm(2.2)
    sec.left_margin = Cm(3.0)
    sec.right_margin = Cm(2.0)
    sec.different_first_page_header_footer = True

    # Running Header & Footer (Pages 2+)
    hdr = sec.header.paragraphs[0]
    hdr.alignment = WD_ALIGN_PARAGRAPH.RIGHT
    rh = hdr.add_run("Báo cáo Chi tiết Nhiệm vụ 2 — Deep Learning Progressive Bot AI (AR_Transformer_Gundam)")
    rh.font.name = "Times New Roman"
    rh.font.size = Pt(9.5)
    rh.font.italic = True
    rh.font.color.rgb = MUTED_TEXT

    ftr = sec.footer.paragraphs[0]
    ftr.alignment = WD_ALIGN_PARAGRAPH.CENTER
    add_page_number(ftr)

    # =========================================================================
    # COVER PAGE (TRANG BIA CHUAN DO AN)
    # =========================================================================
    # Page border on first page via boxed table wrapper
    p_top = doc.add_paragraph()
    p_top.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_top.paragraph_format.space_before = Pt(16)
    r_uni = p_top.add_run("BÁO CÁO KỸ THUẬT CHUYÊN SÂU ĐỒ ÁN\n")
    r_uni.font.name = "Times New Roman"
    r_uni.font.size = Pt(14)
    r_uni.font.bold = True
    r_uni.font.color.rgb = NAVY

    r_sub_uni = p_top.add_run("PHÂN HỆ TRÍ TUỆ NHÂN TẠO & HỌC TĂNG CƯỜNG SÂU (DEEP REINFORCEMENT LEARNING)\n")
    r_sub_uni.font.name = "Times New Roman"
    r_sub_uni.font.size = Pt(11.5)
    r_sub_uni.font.color.rgb = BLUE

    # Divider bar
    p_line = doc.add_paragraph()
    p_line.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_line.paragraph_format.space_before = Pt(28)
    r_badge = p_line.add_run("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━")
    r_badge.font.color.rgb = BLUE

    p_title = doc.add_paragraph()
    p_title.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_title.paragraph_format.space_before = Pt(26)
    p_title.paragraph_format.space_after = Pt(10)
    r_t1 = p_title.add_run("MÔ TẢ CHI TIẾT NHIỆM VỤ 2\n")
    r_t1.font.name = "Times New Roman"
    r_t1.font.size = Pt(16)
    r_t1.font.bold = True
    r_t1.font.color.rgb = BLUE
    r_t2 = p_title.add_run("HỆ THỐNG DEEP LEARNING PROGRESSIVE BOT AI\nTĂNG SỨC MẠNH QUA 30 CẤP ĐỘ BẢN ĐỒ\nTRONG GAME AR_TRANSFORMER_GUNDAM")
    r_t2.font.name = "Times New Roman"
    r_t2.font.size = Pt(21)
    r_t2.font.bold = True
    r_t2.font.color.rgb = NAVY

    p_desc = doc.add_paragraph()
    p_desc.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_desc.paragraph_format.space_before = Pt(8)
    p_desc.paragraph_format.space_after = Pt(28)
    r_d = p_desc.add_run(
        "Kiến trúc Difficulty-Conditioned PPO + Unrolled GRU Opponent Encoder,\n"
        "Expectimax-AlphaZero-lite MCTS, xuất chuẩn ONNX (Opset 15)\n"
        "và triển khai suy luận thời gian thực trên Unity Inference Engine 2.6.1"
    )
    r_d.font.name = "Times New Roman"
    r_d.font.size = Pt(13)
    r_d.font.italic = True
    r_d.font.color.rgb = MUTED_TEXT

    # Cover Summary Highlight Box
    add_styled_table(
        doc,
        ["Thông số cốt lõi", "Chi tiết triển khai thực tế trong dự án"],
        [
            ["Dự án áp dụng", "AR_Transformer_Gundam (Unity 6000.5.8f1 · URP 17.5.0)"],
            ["Engine suy luận AI", "Unity Inference Engine (com.unity.ai.inference 2.6.1 — Offline CPU)"],
            ["Mô hình chính (ONNX)", f"PPO + Unrolled GRU — GundamBotPolicy.onnx ({onnx_ppo['file_kb']:.1f} KB · Sai số {onnx_ppo['max_logit_err']:.2e})"],
            ["Mô hình mở rộng (ONNX)", f"Expectimax-AlphaZero — GundamAlphaZeroNet.onnx ({onnx_az['file_kb']:.1f} KB · Sai số {onnx_az['max_logit_err']:.2e})"],
            ["Phạm vi tích hợp", "Chiến dịch 30 màn (World Map 2D), AI Skirmish, Story Campaign (6 map) & All Arenas"],
            ["Kết quả Boss Lv.30", f"PPO+GRU thắng {eval_data['PPO_GRU']['30']['win_rate_pct']}% (Bot cũ {eval_data['RuleBasedModulo']['30']['win_rate_pct']}%) · Thủ EarthPrison {eval_data['PPO_GRU']['30']['tactical_guard_vs_ult_pct']}% (Greedy 0,0%)"],
        ],
        [4.6, 11.4],
        left_cols=(0, 1),
    )

    p_meta = doc.add_paragraph()
    p_meta.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_meta.paragraph_format.space_before = Pt(42)
    r_m = p_meta.add_run(
        "Sinh viên thực hiện: [Điền Họ tên — MSSV]\n"
        "Giảng viên hướng dẫn: [Điền Học vị + Họ tên GVHD]\n\n"
        "Tháng 12 / 2026"
    )
    r_m.font.name = "Times New Roman"
    r_m.font.size = Pt(12.5)
    r_m.font.bold = True
    r_m.font.color.rgb = DARK_TEXT

    doc.add_page_break()

    # =========================================================================
    # MUC LUC TOM TAT
    # =========================================================================
    add_heading_1(doc, "MỤC LỤC TÓM TẮT NỘI DUNG")
    toc_items = [
        ("Chương 1. ", "Đặt vấn đề & Chẩn đoán hiện trạng Bot AI trong dự án"),
        ("Chương 2. ", "Mô hình hóa bài toán dưới dạng Markov Decision Process (MDP)"),
        ("Chương 3. ", "Phân tích lý thuyết Greedy, AlphaZero & So sánh 6 phương pháp AI"),
        ("Chương 4. ", "Kiến trúc Mạng nơ-ron & Cơ chế tiến hóa trí thông minh qua 30 Level"),
        ("Chương 5. ", "Môi trường mô phỏng huấn luyện (Python) & Quy trình xuất ONNX"),
        ("Chương 6. ", "Kiến trúc tích hợp thời gian thực trong Unity 6 (Sentis 2.6.1)"),
        ("Chương 7. ", "Kết quả thực nghiệm, Đối chứng 4 mô hình & Kiểm thử live Unity 6000.5"),
        ("Chương 8. ", "Kết luận, Hạn chế, Hướng phát triển & Câu hỏi phản biện Hội đồng"),
    ]
    for pre, title in toc_items:
        add_bullet(doc, pre, title)

    # =========================================================================
    # CHUONG 1
    # =========================================================================
    add_heading_1(doc, "CHƯƠNG 1. ĐẶT VẤN ĐỀ & CHẨN ĐOÁN HIỆN TRẠNG BOT AI")

    add_heading_2(doc, "1.1. Hạn chế của Bot AI ban đầu trong mã nguồn")
    add_body(
        doc,
        "Trước khi triển khai Nhiệm vụ 2, cơ chế ra quyết định của kẻ địch trong AR_Transformer_Gundam tồn tại ở hai phân hệ riêng biệt và đều dừng lại ở các quy tắc cố định (rule-based / if-else):",
    )
    add_bullet(
        doc,
        "Hệ chiến đấu chính TurnBasedBattle (TurnBattleManager.cs): ",
        "Bot quyết định dùng đòn đơn hay liên xạ hoàn toàn dựa vào phép chia lấy dư theo lượt (PlayerTurn + enemy.actorId) % 2 == 0. Bot không nhận biết máu bản thân hay đồng đội, không biết người chơi đang bật khiên Guard (giảm 50% sát thương), không nhận biết thanh Ultimate của người chơi đã đạt 100% (chuẩn bị tung Earth Prison gây 360 sát thương toàn đội), và hoàn toàn bỏ qua lịch sử né đòn (BattleHitRecord).",
    )
    add_bullet(
        doc,
        "Hệ Story Campaign (EnemyBrain.cs): ",
        "Sử dụng 3 nhánh điều kiện cứng dựa trên cooldown và một ngưỡng sát thương tĩnh (recentDamage >= 22 hoặc distance > 2.8f), không thích nghi với phong cách chơi hay sự gia tăng cấp độ giữa các Chapter.",
    )
    add_bullet(
        doc,
        "Tăng độ khó tuyến tính ở 30 màn Chiến dịch (CampaignDefinition.cs): ",
        "Chế độ Progressive ban đầu chỉ tăng số lượng địch (1 → 2 → 3) và nhân hệ số máu/sát thương theo vùng (1.00 → 1.20). Hệ quả là người chơi ở các bản đồ cuối (Núi lửa, Vũ trụ) chỉ thấy Bot 'trâu hơn và đánh đau hơn' mà không cảm nhận được trí thông minh chiến thuật hay khả năng đọc vị người chơi.",
    )

    add_heading_2(doc, "1.2. Mục tiêu và lợi thế triển khai trên Unity 6")
    add_body(
        doc,
        "Nhiệm vụ 2 đặt mục tiêu xây dựng hệ thống Deep Learning Progressive Bot AI hoàn chỉnh giúp Bot thực sự tiến hóa trí tuệ, phối hợp đội hình 1v3 và đọc vị thói quen người chơi qua toàn bộ 30 cấp độ bản đồ (6 chiến tuyến × 5 màn) và 6 bản đồ Story Campaign. Dự án sở hữu 2 lợi thế kỹ thuật đặc biệt:",
    )
    add_bullet(
        doc,
        "Suy luận hoàn toàn offline bằng Unity Inference Engine 2.6.1 (com.unity.ai.inference): ",
        "Gói Sentis 2.6.1 đã tích hợp sẵn trong dự án cho phép nạp trực tiếp tệp mô hình chuẩn .onnx và chạy ngay trên thiết bị người dùng (PC và Android) mà không cần máy chủ Python bên ngoài.",
    )
    add_bullet(
        doc,
        "Chi phí tính toán gần như bằng 0 nhờ đặc thù Turn-Based: ",
        "Khác với game hành động 60 FPS phải suy luận liên tục, trong game đánh theo lượt Bot chỉ cần chạy suy luận 1 lần duy nhất mỗi lượt địch (cách nhau vài giây), đảm bảo không làm tụt khung hình.",
    )

    add_figure(doc, figs["arch"], "Hình 1.1: Kiến trúc tổng thể hệ thống Deep Learning Progressive Bot AI từ huấn luyện Python đến suy luận ONNX trong Unity 6.")

    # =========================================================================
    # CHUONG 2
    # =========================================================================
    add_heading_1(doc, "CHƯƠNG 2. MÔ HÌNH HÓA BÀI TOÁN DƯỚI DẠNG MARKOV DECISION PROCESS (MDP)")

    add_body(
        doc,
        "Để mô hình học tăng cường sâu (Deep Reinforcement Learning) có thể học được chiến thuật dài hạn, bài toán điều khiển Bot được chuẩn hóa thành tiến trình quyết định Markov (S, A, P, R, γ) khớp tuyệt đối với thông số thực tế của BattleTuning.asset (Player 1.000 HP, Enemy 600 HP, Attack 100 DMG, Skill 180 DMG / CD 2 lượt, Guard giảm 50%, EarthPrison 360 DMG AOE, Dodge +15 Ult, Damaged +10 Ult).",
    )

    add_heading_2(doc, "2.1. Không gian Trạng thái (State Space) — Vector 32 chiều & Ma trận lịch sử 6×6")
    add_body(
        doc,
        "Tại mỗi lượt ra quyết định của một đơn vị Bot, hệ thống trích xuất đồng thời 3 tensor đầu vào được chuẩn hóa về đoạn [0, 1] và đồng bộ chính xác từng chỉ số giữa bộ giả lập Python (sim_env.py) với mã nguồn C# (BattleStateExtractor.cs) nhằm triệt tiêu sai lệch huấn luyện – triển khai (train–serve skew):",
    )

    add_styled_table(
        doc,
        ["Nhóm đặc trưng", "Chỉ số", "Số chiều", "Các biến thực tế đọc từ trận đấu"],
        [
            ["1. Thông số Người chơi", "[0..5]", "6", "playerHP/maxHP, Ultimate/100, isGuarding (0/1), skillReady (0/1), skillWait/3, easyDodge (0/1)"],
            ["2. Bot & Đội hình 1v3", "[6..14]", "9", "selfHP/maxHP, slotId/2, comboCD/3, guardCD/3, ally1HP, ally2HP, livingEnemies/3, isBoss, min(turn/20, 1)"],
            ["3. Thói quen Người chơi", "[15..20]", "6", "dodgeRateLast5, earlyPressRate (QUÁ SỚM), latePressRate (QUÁ MUỘN), guardFreq, skillRate, earthPrisonRisk"],
            ["4. Ngữ cảnh Map & Cấp độ", "[21..31]", "11", "difficultyNorm = levelGlobal/30, (regionDiff-1)/0.25, progressiveFlag, biomeOneHot[6], zeroGravity, squadSynergy"],
            ["Lịch sử chuỗi opp_history", "[6 × 6]", "36", "6 lượt gần nhất của Player (cũ → mới): [Attack, Skill, Guard, EarthPrison, dodgeRate, earlyRate]"],
            ["Mặt nạ action_mask", "[0..5]", "6", "Giá trị 1 = hành động hợp lệ; 0 = đang hồi chiêu hoặc chưa mở khóa ở cấp độ hiện tại"],
        ],
        [3.6, 1.8, 1.8, 8.8],
        left_cols=(0, 3),
    )

    add_heading_2(doc, "2.2. Không gian Hành động Chiến thuật mở rộng (6 Hành động + Action Masking)")
    add_body(
        doc,
        "Nếu giữ nguyên 2 đòn cũ (EnemyStrike và EnemyCombo), mạng nơ-ron sâu nhất cũng không có đủ không gian để bộc lộ tư duy chiến thuật. Do đó Nhiệm vụ 2 mở rộng enum BattleActionKind lên 6 hành động chiến thuật (tái sử dụng toàn bộ animation và hệ thống VFX sẵn có của game):",
    )

    add_styled_table(
        doc,
        ["ID", "Hành động Bot", "Cơ chế & Tác dụng chiến thuật", "CD", "Cấp mở khóa"],
        [
            ["0", "QuickStrike", "Đòn cận chiến chuẩn 1 hit (80 DMG), áp lực cơ bản ổn định.", "0", "Level 1+"],
            ["1", "HeavyCombo", "Liên xạ 2 hit (2 × 55 = 110 DMG) ép người chơi né 2 nhịp liên tiếp.", "2", "Level 2+"],
            ["2", "DelayedFeint", "Đòn nhử trễ nhịp: kéo lùi cửa sổ né thêm +0,36s (88 DMG) — khắc chế người chơi bấm Space quá sớm.", "2", "Level 11+"],
            ["3", "GuardBreakShot", "Bắn xuyên giáp: gây 120 DMG bỏ qua giảm 50% nếu Player đang Guard; chỉ gây 52 DMG nếu Player không Guard.", "2", "Level 6+"],
            ["4", "TacticalGuard", "Dựng khiên giảm 50% sát thương nhận vào trong lượt kế tiếp — cực mạnh để sống sót qua EarthPrison (360 DMG).", "3", "Level 11+"],
            ["5", "SquadOverdrive", "Hiệp đồng 1v3 / Boss: buff +25% sát thương cho đồng đội đánh sau trong cùng lượt kèm 1 phát áp lực (45 DMG).", "3", "Level 21+ / Boss"],
        ],
        [0.9, 3.0, 8.2, 1.1, 2.8],
        left_cols=(1, 2),
    )

    add_heading_2(doc, "2.3. Thiết kế Hàm Phần thưởng (Reward Function)")
    add_body(
        doc,
        "Hàm phần thưởng tổng hợp ở mỗi bước hành động của Bot được định nghĩa nhằm khuyến khích tối ưu trao đổi máu dài hạn, phản đòn đúng tình huống và đa dạng hóa lối chơi:",
    )
    add_formula_box(
        doc,
        "R_t = R_dmg + R_tactic + R_anti_spam + R_terminal",
        "Công thức 2.1: Cấu trúc hàm phần thưởng đa mục tiêu cho Deep RL Bot",
    )
    add_bullet(doc, "Trao đổi sát thương (R_dmg): ", "+1,15 × (damageDealt / 1000) khi gây sát thương lên Player và −0,65 × (damageTaken / teamMaxHP) khi đội Bot chịu sát thương trong lượt phản công của Player.")
    add_bullet(doc, "Thưởng/phạt chiến thuật (R_tactic): ", "+0,28 khi GuardBreakShot đánh trúng lúc Player đang Guard (−0,06 nếu bắn lãng phí); +0,30 khi bật TacticalGuard đúng lúc Ultimate của Player ≥ 85% (−0,06 nếu thủ vô ích); +0,22 khi DelayedFeint đánh trúng; +0,14 mỗi đồng đội được buff SquadOverdrive; và −0,15 nếu bị Player né chuẩn (nhằm hạn chế tặng +15 Ultimate cho Player).")
    add_bullet(doc, "Chống lặp chiêu & Kết trận: ", "Phạt R_anti_spam = −0,10 nếu Bot lặp cùng 1 hành động 3 lượt liên tiếp; thưởng/phạt kết trận R_terminal = +2,0 khi Bot thắng và −2,0 khi Bot thua.")

    # =========================================================================
    # CHUONG 3
    # =========================================================================
    add_heading_1(doc, "CHƯƠNG 3. PHÂN TÍCH LÝ THUYẾT GREEDY, ALPHAZERO & SO SÁNH 6 PHƯƠNG PHÁP AI")

    add_heading_2(doc, "3.1. Phân tích nhược điểm thiển cận của Greedy (Thuật toán Tham lam)")
    add_body(
        doc,
        "Thuật toán Heuristic Greedy đánh giá điểm sát thương kỳ vọng tức thời trong đúng 1 bước rồi chọn hành động lớn nhất: a* = argmax Score_immediate(s_t, a). Mặc dù độ phức tạp chỉ O(|A|) và dễ lập trình, Greedy tồn tại 2 nhược điểm chí mạng đối với bài toán chiến dịch 30 màn: (1) Thiển cận (Myopic) — vì TacticalGuard gây 0 sát thương tức thời nên Greedy không bao giờ chọn phòng thủ kể cả khi Player đã đầy 100% Ultimate chuẩn bị tung EarthPrison 360 DMG; (2) Không tự học cách đọc chuỗi thói quen né đòn và không có cơ chế tăng tiến chiều sâu tư duy mượt qua 30 cấp độ. Do đó trong đồ án, Heuristic Greedy được cài đặt làm Baseline đối chứng khoa học.",
    )

    add_heading_2(doc, "3.2. Phân tích Expectimax-AlphaZero (MCTS có Chance Node)")
    add_body(
        doc,
        "Kiến trúc AlphaZero sử dụng mạng nơ-ron 2 đầu f_θ(s) = (p, v) kết hợp cây tìm kiếm Monte Carlo (MCTS) chọn nhánh theo công thức PUCT:",
    )
    add_formula_box(
        doc,
        "a* = argmax [ Q(s, a) + c_puct · P(s, a) · sqrt(Σ N(s, b)) / (1 + N(s, a)) ]",
        "Công thức 3.1: Tiêu chuẩn chọn nhánh PUCT trong Expectimax-AlphaZero MCTS (c_puct = 1,6)",
    )
    add_body(
        doc,
        "Vì AR_Transformer_Gundam có yếu tố ngẫu nhiên từ thao tác bấm Space né đòn của người chơi, đồ án cải tiến MCTS gốc thành Expectimax-AlphaZero bằng cách đưa xác suất né ước lượng p̂_dodge và tỷ lệ bấm sớm của người chơi vào các nút chuyển trạng thái kỳ vọng (Chance Nodes). Lợi thế độc nhất của phương pháp này là chỉ cần 1 tệp ONNX duy nhất nhưng tăng trực tiếp số vòng suy nghĩ N_sim(L) từ 0 (Level 1–5) lên 160 (Boss Level 26–30).",
    )

    add_heading_2(doc, "3.3. Bảng so sánh 6 phương pháp AI / Deep Learning cho Bot")
    add_styled_table(
        doc,
        ["Tiêu chí", "1. Heuristic Greedy", "2. Dueling DQN", "3. PPO MLP", "4. PPO + GRU (Chính)", "5. Expectimax-AlphaZero", "6. Decision Transformer"],
        [
            ["Bản chất", "Tối đa sát thương 1 bước", "Học Q(s,a) + ε-Greedy", "Actor-Critic có Mask", "PPO + GRU đọc 6 lượt", "Policy-Value + MCTS Chance", "Học offline từ log"],
            ["Tư duy 1v3 & Counter", "Thấp (5/10)", "Cao (8,5/10)", "Rất cao (9,2/10)", "Xuất sắc (9,7/10)", "Xuất sắc (9,6/10)", "Trung bình (6,5/10)"],
            ["Đọc vị nhịp né Space", "Không", "Qua thống kê tĩnh", "Qua thống kê tĩnh", "Tốt nhất (nhớ chuỗi)", "Tốt (Chance Node)", "Phụ thuộc dữ liệu thật"],
            ["Scale qua 30 Level", "Kém", "Tốt (giảm ε)", "Rất mượt (d, τ)", "Rất mượt (d, τ, α)", "Tự nhiên nhất (N_sim)", "Khó kiểm soát mịn"],
            ["Dung lượng & Độ trễ", "0 KB (~0 ms)", "~150 KB (<1 ms)", "~150 KB (<1 ms)", "247,6 KB (1 pass)", "310,3 KB (Coroutine)", "5–30 MB (chậm)"],
            ["Vai trò trong đồ án", "Baseline đối chứng", "Tham khảo", "Tiền đề", "Mô hình chính Live", "Mô hình mở rộng Live", "Không chọn (thiếu log)"],
        ],
        [2.5, 2.2, 2.2, 2.2, 2.4, 2.4, 2.1],
        left_cols=(0,),
    )

    add_callout(
        doc,
        "Lựa chọn kiến trúc thực nghiệm toàn diện (Phương án C):",
        "Đồ án triển khai trọn vẹn cả 4 chính sách trên cùng một bộ giả lập và cùng giao diện Unity để đối chứng minh bạch trước Hội đồng: (1) Rule-Based Modulo cũ, (2) Heuristic Greedy 1 bước, (3) PPO + Unrolled GRU (mô hình chính chạy mặc định), và (4) Expectimax-AlphaZero MCTS (mô hình mở rộng chuyển nóng qua phím B / F3).",
    )

    # =========================================================================
    # CHUONG 4
    # =========================================================================
    add_heading_1(doc, "CHƯƠNG 4. KIẾN TRÚC MẠNG NƠ-RON & CƠ CHẾ TIẾN HÓA SỨC MẠNH QUA 30 LEVEL")

    add_heading_2(doc, "4.1. Kiến trúc mạng PpoGruBotNet và kỹ thuật Unrolled GRU cho Unity Sentis")
    add_body(
        doc,
        "Trong thực tế triển khai ONNX sang Unity Inference Engine (Sentis), toán tử hồi quy tuần hoàn (nn.GRU) chuẩn của PyTorch thường phát sinh sự không tương thích giữa các phiên bản opset. Vì chuỗi lịch sử của người chơi có độ dài cố định T = 6 lượt, đồ án xây dựng lớp UnrolledGRUCell triển khai tường minh 6 bước cập nhật cổng r_t, z_t, n_t, h_t bằng thuần các phép toán tuyến tính chuẩn (MatMul, Add, Sigmoid, Tanh, Mul). Cách làm này đảm bảo tương đương toán học 100% với GRU chuẩn nhưng đạt độ tương thích tuyệt đối với Unity Sentis 2.6.1 trên cả CPU lẫn GPU di động.",
    )
    add_figure(doc, figs["net"], "Hình 4.1: Kiến trúc chi tiết mạng PpoGruBotNet với nhánh State Encoder, Unrolled GRU 6 bước và cổng điều tiết α(L).")

    add_heading_2(doc, "4.2. Kiến trúc mạng AlphaZeroPolicyValueNet")
    add_body(
        doc,
        "Nhánh mở rộng Expectimax-AlphaZero sử dụng mạng Dual-Head Residual MLP: ghép vector state[32] với lịch sử trải phẳng opp_history[36] thành vector 68 chiều → tầng chiếu 128 chiều (LayerNorm + ReLU) → 2 khối Residual Block (128 → 128 có kết nối tắt skip connection) → tách thành Policy Head (logits[6] nhân action_mask) và Value Head (hàm kích hoạt tanh đưa giá trị thắng về đoạn [-1, 1]).",
    )

    add_heading_2(doc, "4.3. Cơ chế 'Bot mạnh dần sau mỗi Level Map' 3 tầng đồng bộ")
    add_body(
        doc,
        "Chỉ bằng duy nhất 1 tệp GundamBotPolicy.onnx (247,6 KB), hệ thống tạo ra đường cong tiến hóa độ thông minh mượt mà từ Màn 01 (City Street) đến Màn 30 (Orbital Frontier Boss) thông qua 3 tầng kết hợp:",
    )
    add_bullet(
        doc,
        "Tầng 1 — Boltzmann Temperature Annealing & Action Masking: ",
        "Xác suất chọn hành động hợp lệ được tính qua phân phối Boltzmann với nhiệt độ giảm theo hàm mũ theo cấp độ L ∈ [1..30]:",
    )
    add_formula_box(
        doc,
        "P(a | s_t, L) = exp(z_a / τ(L)) / Σ exp(z_k / τ(L))    với    τ(L) = 0,15 + 1,85 · e^(−0,10 · (L − 1))",
        "Công thức 4.1: Giảm nhiệt độ Boltzmann từ τ(1) = 2,00 (đánh phóng khoáng) về τ(30) ≈ 0,15 (sát tối ưu argmax)",
    )
    add_bullet(
        doc,
        "Tầng 2 — Cổng điều tiết đọc vị Người chơi α(L) (Opponent-Awareness Gating): ",
        "Đầu ra nhánh GRU được nhân trực tiếp bên trong đồ thị ONNX với hệ số α(L) = clamp((L − 10) / 15, 0, 1). Ở Level 1–10, α(L) = 0 nên Bot chưa bắt bài người chơi; từ Level 11–30, α(L) mở dần lên 1,0 giúp Bot phản ứng nhạy bén với chuỗi hành vi né sớm và Guard.",
    )
    add_bullet(
        doc,
        "Tầng 3 — Tự cân bằng độ khó chống nản (DDA — Dynamic Difficulty Adjustment): ",
        "Hệ thống lưu lịch sử thắng/thua trong PlayerPrefs: nếu người chơi thua 2 trận liên tiếp tại cùng một màn, nhiệt độ τ tự động cộng Δτ = +0,25 (nới lỏng nhẹ tay giữ trạng thái cuốn hút); ngược lại nếu người chơi thắng áp đảo 3 trận liên tiếp còn trên 70% HP, nhiệt độ tự giảm Δτ = −0,10 để tăng thử thách.",
    )

    add_styled_table(
        doc,
        ["Vùng (Level)", "Chiến trường 3D", "Đội hình", "Kỹ năng mở khóa", "τ(L)", "α(L)", "MCTS N_sim"],
        [
            ["Vùng 1 (1–5)", "City Street · Gundam", "1v1", "QuickStrike, HeavyCombo", "2,00 → 1,35", "0,00", "0"],
            ["Vùng 2 (6–10)", "Warehouse · Sector 09", "1v1 → 1v2", "+ GuardBreakShot", "1,27 → 0,90", "0,00", "10"],
            ["Vùng 3 (11–15)", "Desert Outpost", "1v2", "+ DelayedFeint, TacticalGuard", "0,83 → 0,61", "0,07 → 0,33", "25"],
            ["Vùng 4 (16–20)", "Sunken Harbor 42 m", "1v2 → 1v3", "5 kỹ năng chiến thuật", "0,56 → 0,43", "0,40 → 0,67", "50"],
            ["Vùng 5 (21–25)", "Volcanic Caldera (Lava)", "1v3", "+ SquadOverdrive (Đủ 6)", "0,40 → 0,32", "0,73 → 1,00", "90"],
            ["Vùng 6 (26–30)", "Orbital Frontier (Vũ trụ)", "1v3 + Boss", "Đủ 6 chiêu + Boss Commander", "0,30 → 0,15", "1,00", "160"],
        ],
        [2.3, 3.3, 1.8, 3.8, 1.8, 1.5, 1.5],
        left_cols=(0, 1, 3),
    )

    # =========================================================================
    # CHUONG 5
    # =========================================================================
    add_heading_1(doc, "CHƯƠNG 5. MÔI TRƯỜNG MÔ PHỎNG HUẤN LUYỆN (PYTHON) & QUY TRÌNH XUẤT ONNX")

    add_heading_2(doc, "5.1. Bộ giả lập chiến đấu tốc độ cao (Tools/BotAI/sim_env.py)")
    add_body(
        doc,
        "Để huấn luyện hàng trăm nghìn lượt mà không bị giới hạn tốc độ đồ họa 3D của Unity, toàn bộ quy luật chiến đấu của TurnBattleManager.cs và CampaignDefinition.cs được tái hiện chính xác bằng Python thuần (GundamBattleSim). Kiểm chuẩn hiệu năng thực tế đạt 25.760 bước/giây (gấp 2,5 lần mục tiêu ≥ 10.000 bước/giây). Để tránh Bot học lệch vào một kịch bản duy nhất (overfitting), môi trường tích hợp 4 nhóm tác nhân Người chơi giả lập đa phong cách:",
    )
    add_bullet(doc, "CasualPlayer: ", "Thiên về đánh thường, tỷ lệ né thấp (25%), ít dùng Guard (12%), thỉnh thoảng bấm né muộn.")
    add_bullet(doc, "AggressivePlayer: ", "Ưu tiên tối đa sát thương (dùng Skill 98%, EarthPrison 100%), hầu như không Guard (4%), phản xạ nhanh nên dễ bấm sớm (48%).")
    add_bullet(doc, "GuardHeavyPlayer: ", "Lạm dụng phòng thủ Guard (45% thường xuyên, 68% khi máu thấp < 45%) — bài kiểm tra trực tiếp khả năng dùng GuardBreakShot của Bot.")
    add_bullet(doc, "DodgeMasterPlayer: ", "Né đòn chuẩn rất cao (70%), nhưng có thói quen phản xạ sớm (earlyPress = 58%) — bài kiểm tra khả năng đọc vị tung DelayedFeint của nhánh GRU.")

    add_heading_2(doc, "5.2. Quy trình huấn luyện PPO + GRU và Expectimax-AlphaZero")
    add_bullet(
        doc,
        "Huấn luyện PPO + GRU (Tools/BotAI/train_ppo.py): ",
        "Chạy 64 môi trường song song × 64 bước rollout × 85 vòng cập nhật = 348.160 bước môi trường (~290 giây). Áp dụng GAE (γ = 0,99; λ = 0,95), PPO clip = 0,2, hệ số entropy = 0,015, suy giảm tốc độ học tuyến tính (lr: 4e-4 → 6e-5) và Curriculum 3 giai đoạn (Giai đoạn 1 ưu tiên level đầu–giữa, Giai đoạn 2 rải đều 1..30, Giai đoạn 3 tập trung 72% vào cấp chiến thuật 11..30). Kết quả Return trung bình tăng liên tục từ −2,532 lên −0,883.",
    )
    add_bullet(
        doc,
        "Huấn luyện Expectimax-AlphaZero (Tools/BotAI/train_alphazero.py): ",
        "Chạy 14 vòng lặp tự sinh dữ liệu MCTS (28 trận/vòng, 20 mô phỏng PUCT + nhiễu Dirichlet tại nút gốc) lưu vào Replay Buffer (3.733 mẫu chất lượng cao), tối ưu đồng thời Cross-Entropy cho phân phối π_MCTS và MSE cho giá trị kết trận z (value loss hội tụ về 0,038 trong ~109 giây).",
    )
    add_bullet(
        doc,
        "Xuất ONNX & Kiểm định sai số số học (Tools/BotAI/eval_and_export.py): ",
        "Cả 2 mô hình được xuất sang ONNX opset 15 (không tách tệp external data), xác thực cấu trúc bằng onnx.checker và so khớp trên 64 vector ngẫu nhiên giữa PyTorch và ONNXRuntime: sai số tối đa đạt 1,91×10⁻⁶ (PPO+GRU) và 1,13×10⁻⁶ (AlphaZero), thấp hơn rất nhiều so với ngưỡng chuẩn 10⁻⁵.",
    )

    add_figure(doc, figs["ppo_curve"], "Hình 5.1: Đường cong tiến hóa phần thưởng (Return) và tỷ lệ thắng của PPO + GRU qua 348.160 bước huấn luyện Curriculum.")

    # =========================================================================
    # CHUONG 6
    # =========================================================================
    add_heading_1(doc, "CHƯƠNG 6. KIẾN TRÚC TÍCH HỢP THỜI GIAN THỰC TRONG UNITY 6 (SENTIS 2.6.1)")

    add_heading_2(doc, "6.1. Cấu trúc mã nguồn mô-đun và nguyên tắc không phá vỡ hệ thống cũ")
    add_body(
        doc,
        "Toàn bộ phân hệ Bot AI mới được đóng gói gọn trong thư mục độc lập Assets/TurnBasedBattle/AI/ kết hợp các điểm móc tối thiểu vào vòng lặp chiến đấu, giữ nguyên 100% 15 Build Scenes và các bộ kiểm thử tự động hiện hữu:",
    )

    add_styled_table(
        doc,
        ["Tệp mã nguồn / Tài nguyên", "Vai trò trong hệ thống Unity 6"],
        [
            ["Assets/TurnBasedBattle/AI/Resources/GundamBotPolicy.onnx", "Mô hình PPO + Unrolled GRU (247,6 KB), tự động nạp qua Resources.Load<ModelAsset>."],
            ["Assets/TurnBasedBattle/AI/Resources/GundamAlphaZeroNet.onnx", "Mô hình Expectimax-AlphaZero Dual-Head ResNet (310,3 KB)."],
            ["AI/Scripts/Runtime/IBotDecisionPolicy.cs", "Định nghĩa BotTacticalAction (6 chiêu), BotPolicyKind (4 chính sách), BotDecisionResult & interface chung."],
            ["AI/Scripts/Runtime/BotAiTelemetry.cs", "Ghi nhận chuỗi 6 lượt hành vi, nhịp né sớm/đúng/muộn, cooldown/buff 1v3 và tính toán DDA."],
            ["AI/Scripts/Runtime/BattleStateExtractor.cs", "Trích xuất vector 32 chiều, ma trận 6×6, mask 6 chiều & công thức τ(L), α(L), N_sim(L)."],
            ["AI/Scripts/Runtime/RuleBasedAndGreedyPolicies.cs", "Cài đặt 2 Baseline đối chứng (Modulo cũ & Heuristic Greedy) và cơ chế Fallback an toàn."],
            ["AI/Scripts/Runtime/SentisPpoGruBotPolicy.cs", "Chạy Worker CPU Sentis 2.6.1 với bộ đệm Tensor tái sử dụng (0 cấp phát rác mỗi lượt)."],
            ["AI/Scripts/Runtime/SentisAlphaZeroMctsPolicy.cs", "Cây tìm kiếm Expectimax MCTS có Chance Node, hỗ trợ Coroutine chia 4 mô phỏng/frame mượt 60 FPS."],
            ["AI/Scripts/Runtime/BotAiController.cs", "Bộ điều phối gắn vào TurnBattleManager + giao diện Debug Telemetry AI HUD [B / F3]."],
            ["AI/Scripts/Runtime/StoryBotAiBridge.cs", "Cầu nối đưa cùng 2 model ONNX & AI HUD [B / F3] vào Story Campaign (6 map · EnemyBrain.cs)."],
            ["AI/Scripts/Editor/BotAiVerification.cs", "Công cụ kiểm thử tự động trong Unity Editor: xác minh nạp ONNX, độ trễ và 20 chu kỳ không rò rỉ Tensor."],
        ],
        [6.8, 9.2],
        left_cols=(0, 1),
    )

    add_heading_2(doc, "6.2. Quản lý bộ nhớ Tensor, Cơ chế Fallback & Giao diện trình diễn AI HUD [B/F3]")
    add_bullet(
        doc,
        "Triệt tiêu rò rỉ bộ nhớ GPU/Native Tensor: ",
        "Cả SentisPpoGruBotPolicy và SentisAlphaZeroMctsPolicy đều cấp phát 3 bộ đệm Tensor<float> cố định một lần khi khởi tạo, chỉ gọi tensor.Upload(array) ở mỗi lượt, và triển khai IDisposable để hủy sạch Worker lẫn toàn bộ Tensor trong OnDestroy() khi rời scene.",
    )
    add_bullet(
        doc,
        "Cơ chế Fallback tuyệt đối an toàn: ",
        "Nếu thiếu tệp .onnx, hoặc khi hệ thống chạy chế độ xem trước PresentationPreview / kiểm thử tất định manualSimulation, BotAiController tự động lùi mượt về RuleBasedBotPolicy mà không phát sinh ngoại lệ.",
    )
    add_bullet(
        doc,
        "Tích hợp toàn diện cả 5 chế độ chơi & Bảng AI HUD [B/F3]: ",
        "Từ CampaignBattleBridge (30 màn World Map), AI Skirmish, All Arenas cho tới Story Campaign (3 Chapter / 6 bản đồ thật qua StoryBotAiBridge & EnemyBrain.DecisionOverride), người dùng đều có nút bấm chuột 'AI HUD [B/F3]' ngay mép trên giữa màn hình (hoặc phím B / F3) để đổi nóng 4 thuật toán (Modulo | Greedy | PPO+GRU | AlphaZero), kéo thanh Level 1 → 30 và quan sát trực tiếp thanh xác suất 6 hành động, τ(L), α(L), giá trị V(s) và thời gian suy luận ngay trong trận đấu.",
    )

    # =========================================================================
    # CHUONG 7
    # =========================================================================
    add_heading_1(doc, "CHƯƠNG 7. KẾT QUẢ THỰC NGHIỆM, ĐỐI CHỨNG 4 MÔ HÌNH & KIỂM THỬ TRÊN UNITY 6000.5")

    add_heading_2(doc, "7.1. Thông số định lượng 2 tệp ONNX đã xuất và tích hợp")
    add_styled_table(
        doc,
        ["Mô hình Deep Learning", "Tệp ONNX trong Unity", "Dung lượng", "Sai số tối đa Logits", "Sai số tối đa Value", "Độ trễ ORT CPU"],
        [
            ["PPO + Unrolled GRU (Chính)", "GundamBotPolicy.onnx", f"{onnx_ppo['file_kb']:.1f} KB", f"{onnx_ppo['max_logit_err']:.2e}", f"{onnx_ppo['max_val_err']:.2e}", f"{onnx_ppo['ort_cpu_ms']:.3f} ms"],
            ["Expectimax-AlphaZero (MCTS)", "GundamAlphaZeroNet.onnx", f"{onnx_az['file_kb']:.1f} KB", f"{onnx_az['max_logit_err']:.2e}", f"{onnx_az['max_val_err']:.2e}", f"{onnx_az['ort_cpu_ms']:.3f} ms"],
        ],
        [4.2, 3.5, 2.0, 2.1, 2.1, 2.1],
        highlight_row=0,
        left_cols=(0, 1),
    )

    add_heading_2(doc, "7.2. Đối chứng thực nghiệm 4 chính sách Bot qua Level 1 → 30")
    add_body(
        doc,
        "Mỗi điểm cấp độ (Level 1, 10, 15, 20, 30) được đánh giá công bằng trên cả 4 kiểu người chơi giả lập (Casual, Aggressive, GuardHeavy, DodgeMaster). Bảng 7.2 và Hình 7.1 tổng hợp đầy đủ các chỉ số chiến thuật thu được:",
    )

    pretty_names = {
        "RuleBasedModulo": "Rule-Based Modulo (Cũ)",
        "HeuristicGreedy": "Heuristic Greedy (1 bước)",
        "PPO_GRU": "PPO + GRU (ONNX · Chính)",
        "Expectimax_AlphaZero": "Expectimax-AlphaZero",
    }
    bench_rows = []
    for k in ["RuleBasedModulo", "HeuristicGreedy", "PPO_GRU", "Expectimax_AlphaZero"]:
        d = eval_data[k]
        bench_rows.append([
            pretty_names[k],
            f"{d['1']['win_rate_pct']:.1f}%",
            f"{d['10']['win_rate_pct']:.1f}%",
            f"{d['15']['win_rate_pct']:.1f}%",
            f"{d['20']['win_rate_pct']:.1f}%",
            f"{d['30']['win_rate_pct']:.1f}%",
            f"{d['30']['guard_break_rate_pct']:.1f}%",
            f"{d['30']['tactical_guard_vs_ult_pct']:.1f}%",
            f"{d['30']['avg_dmg_dealt']:.0f}",
        ])
    add_styled_table(
        doc,
        ["Chính sách Bot", "Win L1", "Win L10", "Win L15", "Win L20", "Win L30", "Phá Guard (L30)", "Thủ Ult (L30)", "Avg DMG (L30)"],
        bench_rows,
        [3.6, 1.3, 1.4, 1.4, 1.4, 1.5, 1.8, 1.8, 1.8],
        highlight_row=2,
        left_cols=(0,),
    )

    add_figure(doc, figs["bench"], "Hình 7.1: So sánh đường cong tăng tiến tỷ lệ thắng (Level 1 → 30) và phân tích hành vi phản đòn tại Boss Level 30.")

    add_heading_2(doc, "7.3. Phân tích sâu kết quả thực nghiệm & Kiểm thử trực tiếp trên Unity 6000.5")
    add_bullet(
        doc,
        "Vượt trội rõ rệt so với Bot cũ (+41,3 điểm phần trăm tại Boss Lv.30): ",
        "Bot Modulo cũ gần như không tạo thử thách ở nửa đầu chiến dịch (0% tại Lv.1–15) và chỉ thắng 12,5% tại Lv.30. Trong khi đó PPO + GRU tiến hóa mượt từ 0,0% (Lv.1) → 5,0% (Lv.10) → 20,0% (Lv.15) → 47,5% (Lv.20) → 53,8% (Lv.30), đồng thời dẫn đầu sát thương trung bình (872,4 DMG) và tỷ lệ đánh trúng bằng DelayedFeint (75,1%).",
    )
    add_bullet(
        doc,
        "Chứng minh thực nghiệm điểm yếu thiển cận của Greedy: ",
        "Heuristic Greedy đạt tỷ lệ Phá Guard khá cao (43,3%), nhưng tỷ lệ bật TacticalGuard trước EarthPrison là 0,0% tuyệt đối. Ngược lại, PPO + GRU đạt 57,1% và Expectimax-AlphaZero đạt 43,1% chủ động dựng khiên sống sót qua đòn hủy diệt toàn đội — thể hiện rõ năng lực hoạch định đa lượt của Deep RL.",
    )
    add_bullet(
        doc,
        "Kiểm thử suy luận trực tiếp trong Unity 6000.5 Editor (com.unity.ai.inference 2.6.1): ",
        "Chạy kiểm thử trực tiếp trên Unity Editor (0 Error, 0 Warning) xác nhận cả 2 ModelAsset nạp sạch và pass 20/20 chu kỳ tạo/hủy Worker & Tensor không rò rỉ bộ nhớ. Khi bơm trạng thái thực tế vào Unity Sentis CPU: (1) Với Player đạt 100% Ultimate → cả PPO+GRU lẫn AlphaZero đều tự động xuất hành động TacticalGuard (V(s) = −0,494 / −0,510); (2) Với Player bật Guard → PPO+GRU chọn GuardBreakShot với xác suất 100,0%; (3) Độ trễ đo thực tế trong Unity Editor đạt 4,85 ms/lượt cho PPO+GRU và 1,44 ms/mô phỏng cho AlphaZero (chạy Coroutine 4 mô phỏng/frame ~5,7 ms/frame đảm bảo mượt 60 FPS).",
    )

    # =========================================================================
    # CHUONG 8
    # =========================================================================
    add_heading_1(doc, "CHƯƠNG 8. KẾT LUẬN, HẠN CHẾ, HƯỚNG PHÁT TRIỂN & HỎI ĐÁP HỘI ĐỒNG")

    add_heading_2(doc, "8.1. Kết luận & Hạn chế")
    add_body(
        doc,
        "Nhiệm vụ 2 đã hoàn thành trọn vẹn chu trình nghiên cứu – mô phỏng – huấn luyện – xuất ONNX – tích hợp thực chiến trong Unity 6, chuyển hóa kẻ địch của AR_Transformer_Gundam từ quy tắc chẵn/lẻ máy móc thành hệ thống Deep Learning Progressive Bot AI có năng lực tiến hóa rõ rệt qua 30 cấp độ, đọc vị thói quen người chơi và cho phép trực quan hóa trực tiếp trên bảng AI HUD [B/F3].",
    )
    add_body(
        doc,
        "Hạn chế hiện tại: (1) Mô hình hiện được huấn luyện dựa trên 4 nhóm người chơi giả lập nên chưa có tập log hành vi từ hàng trăm người chơi thật; (2) Chưa thực hiện đo đạc nhiệt độ/pin và tối ưu lượng tử hóa trọng số (INT8) trên điện thoại Android cấu hình thấp khi chạy song song Camera ARCore.",
    )
    add_body(
        doc,
        "Hướng phát triển tiếp theo: Thu thập dữ liệu ẩn danh từ người chơi thật để tinh chỉnh (fine-tune) mạng GRU; áp dụng lượng tử hóa FP16/INT8 cho tệp ONNX khi đóng gói bản Android ARCore; và mở rộng học đa tác tử phối hợp chặt (MAPPO / QMIX) cho các màn Boss 1v3.",
    )

    add_heading_2(doc, "8.2. Tổng hợp 6 câu hỏi phản biện chuyên sâu thường gặp & Gợi ý trả lời")
    qa_pairs = [
        ("Câu 1: Tại sao không viết luật if-else hay Greedy cho đơn giản mà phải dùng Deep RL (PPO + GRU)?",
         "Thực nghiệm đối chứng ngay trong báo cáo chứng minh Heuristic Greedy bị thiển cận 1 bước (tỷ lệ bật TacticalGuard chống EarthPrison = 0,0%) nên dễ bị quét sạch ở màn cao. PPO + GRU tối ưu kỳ vọng thắng dài hạn nhiều lượt nên tự học cân bằng giữa phá Guard (36,8%), nhử nhịp DelayedFeint (75,1% trúng) và dựng khiên chống EarthPrison (57,1%)."),
        ("Câu 2: Chỉ có 1 tệp GundamBotPolicy.onnx duy nhất thì làm sao Bot mạnh dần qua đủ 30 Level?",
         "Nhờ 3 cơ chế phối hợp trên cùng 1 mạng 247,6 KB: (1) Đưa trực tiếp biến chuẩn hóa Level/30 vào state[32] lúc train Curriculum; (2) Mở khóa dần từ 2 lên 6 hành động bằng Action Masking và giảm nhiệt độ Boltzmann τ(L) từ 2,00 xuống 0,15; (3) Mở dần cổng đọc vị GRU α(L) = clamp((L-10)/15, 0, 1) cùng cơ chế DDA."),
        ("Câu 3: Vì sao phải cài đặt UnrolledGRUCell thay vì dùng nn.GRU mặc định của PyTorch?",
         "Vì chiều dài lịch sử cố định T = 6 lượt, việc trải phẳng 6 bước GRU bằng thuần MatMul/Add/Sigmoid/Tanh cho kết quả tương đương toán học 100% với nn.GRU (sai số PyTorch vs ORT chỉ 1,91e-06) nhưng tránh hoàn toàn lỗi toán tử hồi quy khi nhập vào Unity Inference Engine 2.6.1 trên các nền tảng khác nhau."),
        ("Câu 4: Chạy mạng ONNX và cây MCTS trong Unity có gây giật lag hay rò rỉ bộ nhớ không?",
         "Không. Vì game đánh theo lượt nên PPO+GRU chỉ suy luận 1 lần mỗi vài giây (~4,85 ms trong Editor, ~1 ms ở bản build). Nhánh AlphaZero MCTS chạy Coroutine chia 4 mô phỏng/frame để giữ mượt 60 FPS. Toàn bộ Tensor được tái sử dụng bằng Upload() và giải phóng sạch trong OnDestroy(), đã kiểm chứng 20/20 chu kỳ không rò rỉ."),
        ("Câu 5: Tại sao trong bảng đối chứng, PPO+GRU thắng cao hơn Expectimax-AlphaZero ở Lv.30 (53,8% vs 45,8%)?",
         "Vì PPO+GRU được huấn luyện 348.160 bước trực tiếp có nhánh GRU nhớ chuỗi thói quen người chơi, trong khi Expectimax-AlphaZero-lite chỉ huấn luyện 14 vòng (~3.733 mẫu) với độ sâu tìm kiếm giới hạn để giữ gọn nhẹ. Điểm mạnh riêng của AlphaZero là mở rộng trực tiếp bằng tăng số vòng N_sim(L) mà không cần chỉnh nhiệt độ τ."),
        ("Câu 6: Nếu người chơi không quen và thua liên tục ở màn cao thì AI có làm họ nản không?",
         "Hệ thống tích hợp cơ chế Dynamic Difficulty Adjustment (DDA): nếu thua 2 trận liên tiếp tại cùng một màn, nhiệt độ τ tự động cộng +0,25 để Bot nới lỏng nhẹ tay; ngược lại thắng áp đảo 3 trận liên tiếp (>70% HP) thì siết τ đi −0,10, giúp duy trì trải nghiệm kịch tính vừa sức (Flow State)."),
    ]
    for q, a in qa_pairs:
        add_callout(doc, q, a)

    os.makedirs(os.path.dirname(OUT_DOCX), exist_ok=True)
    doc.save(OUT_DOCX)
    print(f"[DOCX] Saved Mission 2 detailed Word report -> {OUT_DOCX} ({os.path.getsize(OUT_DOCX) / 1024:.1f} KB)")


if __name__ == "__main__":
    build_docx()

