"""
Generates a thesis-grade, print-ready Microsoft Word (.docx) report detailing:
Deep Learning Progressive Bot AI (6 Maps / 30 Levels) & Map 6 Final Boss (08 CHALLENGE + URP Factory Audition Domain)
for AR_Transformer_Gundam (Unity 6000.5.8f1, URP 17.5.0, Unity Sentis 2.6.1).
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
from docx.shared import Cm, Pt, RGBColor

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
BOT_REPORTS = os.path.join(PROJECT_ROOT, "Tools", "BotAI", "Reports")
FIG_DIR = os.path.join(SCRIPT_DIR, "_boss_docx_figures")
OUT_DOCX = os.path.join(PROJECT_ROOT, "Presentation", "BAO_CAO_DEEP_LEARNING_BOT_VA_FINAL_BOSS_6_MAP.docx")

# Print-friendly Academic Palette
NAVY = RGBColor(0x0F, 0x2C, 0x59)
BLUE = RGBColor(0x1D, 0x4E, 0xD8)
CRIMSON = RGBColor(0xB9, 0x1C, 0x1C)
DARK_TEXT = RGBColor(0x1E, 0x29, 0x3B)
MUTED_TEXT = RGBColor(0x47, 0x55, 0x69)

HEX_NAVY = "0F2C59"
HEX_BLUE_BG = "EFF6FF"
HEX_ZEBRA = "F8FAFC"
HEX_HIGHLIGHT = "DCFCE7"
HEX_BOSS_HL = "FEF2F2"
HEX_BORDER = "CBD5E1"


def generate_figures() -> dict:
    """Generates 4 crisp, white-background thesis figures with zero overlapping labels/arrows."""
    os.makedirs(FIG_DIR, exist_ok=True)
    plt.rcParams["font.family"] = "DejaVu Sans"
    figs = {}

    def box(ax, x, y, w, h, title, sub, fc, ec, tc="#0F172A", tfs=8.8, sfs=7.6):
        ax.add_patch(patches.FancyBboxPatch((x, y), w, h, boxstyle="round,pad=0.08",
                                            facecolor=fc, edgecolor=ec, linewidth=1.35))
        ax.text(x + w / 2, y + h * 0.66, title, ha="center", va="center", fontsize=tfs, fontweight="bold", color=tc)
        ax.text(x + w / 2, y + h * 0.28, sub, ha="center", va="center", fontsize=sfs, color="#334155")

    def arrow(ax, x1, y1, x2, y2, color="#1D4ED8"):
        ax.annotate("", xy=(x2, y2), xytext=(x1, y1),
                    arrowprops=dict(arrowstyle="-|>", color=color, lw=1.65, mutation_scale=13))

    # ------------------------------------------------------------------
    # FIGURE 1: 4-Tier Progressive Difficulty Model (Bot & Final Boss)
    # ------------------------------------------------------------------
    fig, ax = plt.subplots(figsize=(10.5, 4.1), dpi=200)
    ax.set_xlim(0, 10.5)
    ax.set_ylim(0, 4.1)
    ax.axis("off")
    fig.patch.set_facecolor("white")

    ax.text(5.25, 3.86, "MÔ HÌNH TIẾN HÓA SỨC MẠNH 4 TẦNG CHO BOT & FINAL BOSS QUA 6 MAP",
            ha="center", va="center", fontsize=10.3, fontweight="bold", color="#0F2C59")

    box(ax, 0.20, 2.35, 2.25, 1.15, "TẦNG 1: THÔNG SỐ", "Đội hình 1→2→3 Bot\nHP 0,95×→1,62× (Boss 4,6×)\nATK 0,90×→1,62× · Scale 1,58×", "#EFF6FF", "#2563EB", "#1E3A8A", 8.6, 7.2)
    box(ax, 2.80, 2.35, 2.25, 1.15, "TẦNG 2: CHIẾN THUẬT", "Action Masking 2→6 chiêu\nBoltzmann τ(L): 2,00 → 0,15\nL=30 sát tối ưu argmax", "#ECFDF5", "#059669", "#065F46", 8.6, 7.2)
    box(ax, 5.40, 2.35, 2.25, 1.15, "TẦNG 3: ĐỌC VỊ & DDA", "Cổng GRU α(L): 0,0 → 1,0\nĐọc chuỗi 6 lượt né/Guard\nDDA tự cân bằng (+0,25/−0,10)", "#FEF3C7", "#D97706", "#92400E", 8.6, 7.2)
    box(ax, 8.00, 2.35, 2.30, 1.15, "TẦNG 4: BOSS PHASE 2", "CH-6 Orbital Final Boss\nHP ≤ 50% → Blur Warp\nNhà máy Audition 15s (−50%)", "#FEF2F2", "#DC2626", "#991B1B", 8.6, 7.2)

    arrow(ax, 2.50, 2.92, 2.75, 2.92, "#1D4ED8")
    arrow(ax, 5.10, 2.92, 5.35, 2.92, "#059669")
    arrow(ax, 7.70, 2.92, 7.95, 2.92, "#D97706")

    # Bottom 6-map escalation bar
    maps_info = [
        ("MAP 1", "City Street\nLv 1–5 · Dễ", "#DBEAFE", "#2563EB"),
        ("MAP 2", "Warehouse\nLv 6–10 · TB", "#E0F2FE", "#0284C7"),
        ("MAP 3", "Desert\nLv 11–15 · Khá", "#DCFCE7", "#059669"),
        ("MAP 4", "Sunken 42m\nLv 16–20 · Khó", "#FEF9C3", "#CA8A04"),
        ("MAP 5", "Volcano\nLv 21–25 · Rất khó", "#FFEDD5", "#EA580C"),
        ("MAP 6", "Orbital · BOSS\nLv 26–30 · Đỉnh", "#FEE2E2", "#DC2626"),
    ]
    w_m = 1.48
    gap_m = 0.22
    sx = 0.26
    for i, (m_title, m_sub, fc, ec) in enumerate(maps_info):
        x = sx + i * (w_m + gap_m)
        box(ax, x, 0.35, w_m, 1.15, m_title, m_sub, fc, ec, "#0F172A", 8.5, 7.0)
        if i < 5:
            arrow(ax, x + w_m + 0.03, 0.92, x + w_m + gap_m - 0.03, 0.92, "#475569")

    # Vertical dashed connectors from tiers to progression strip
    for x_c, lbl in [(1.32, "1 tệp ONNX duy nhất"), (5.25, "Tiến hóa liên tục qua 6 chiến trường (30 Level & 08 CHALLENGE)"), (9.15, "Độc quyền CH-6")]:
        ax.text(x_c, 1.88, lbl, ha="center", va="center", fontsize=7.8, fontweight="bold", color="#0F2C59",
                bbox=dict(boxstyle="round,pad=0.22", fc="#F8FAFC", ec="#CBD5E1"))

    p1 = os.path.join(FIG_DIR, "fig1_four_tier_model.png")
    plt.tight_layout(pad=0.25)
    plt.savefig(p1, facecolor="white")
    plt.close(fig)
    figs["tiers"] = p1

    # ------------------------------------------------------------------
    # FIGURE 2: PpoGruBotNet Internal Architecture (Zero crossing arrows!)
    # ------------------------------------------------------------------
    fig, ax = plt.subplots(figsize=(10.5, 4.0), dpi=200)
    ax.set_xlim(0, 10.5)
    ax.set_ylim(0, 4.0)
    ax.axis("off")
    fig.patch.set_facecolor("white")

    ax.text(5.25, 3.78, "KIẾN TRÚC MẠNG PpoGruBotNet (GundamBotPolicy.onnx · 247,6 KB · UNITY SENTIS 2.6.1)",
            ha="center", va="center", fontsize=9.8, fontweight="bold", color="#0F2C59")

    box(ax, 0.25, 2.35, 1.80, 0.90, "Input 1: state", "[1, 32]\nHP, Ult, Level/30, Map", "#EFF6FF", "#1D4ED8")
    box(ax, 0.25, 0.70, 1.80, 0.90, "Input 2: opp_history", "[1, 6, 6]\n6 lượt hành vi Player", "#FEF3C7", "#D97706")

    box(ax, 2.55, 2.35, 2.05, 0.90, "State Encoder (MLP)", "32 → 128 → 128\nLayerNorm + ReLU", "#FFFFFF", "#2563EB")
    box(ax, 2.55, 0.70, 2.05, 0.90, "Unrolled GRUCell (T=6)", "6 bước → h_opp [48]\n(MatMul/Sigmoid/Tanh)", "#FFFBEB", "#D97706")

    box(ax, 5.05, 0.70, 1.50, 0.90, "Gating α(L)", "h_opp × clamp(\n(L−10)/15, 0, 1)", "#FEF9C3", "#CA8A04")
    box(ax, 5.05, 2.25, 1.95, 1.05, "Concat + Fusion", "[128 + 48] = 176\n→ 128 (LN + ReLU)", "#ECFDF5", "#059669")

    box(ax, 7.55, 2.68, 2.65, 0.78, "Value Head (Critic)", "Linear(128 → 1)\n➔ State Value V(s) ∈ ℝ", "#F3E8FF", "#7C3AED")
    box(ax, 7.55, 1.40, 2.65, 0.88, "Policy Head + Action Mask", "Linear(128→6) · Mask(-1e4)\n➔ logits[1, 6] → τ(L) Softmax", "#DBEAFE", "#1D4ED8")
    box(ax, 7.55, 0.25, 2.65, 0.68, "Input 3: action_mask [1, 6]", "1 = hợp lệ · 0 = CD / khóa cấp", "#F1F5F9", "#64748B")

    arrow(ax, 2.10, 2.80, 2.50, 2.80, "#2563EB")
    arrow(ax, 2.10, 1.15, 2.50, 1.15, "#D97706")
    arrow(ax, 4.65, 1.15, 5.00, 1.15, "#D97706")
    arrow(ax, 4.65, 2.80, 5.00, 2.80, "#2563EB")
    arrow(ax, 5.80, 1.65, 5.80, 2.20, "#059669")
    arrow(ax, 7.05, 2.95, 7.50, 3.05, "#7C3AED")
    arrow(ax, 7.05, 2.55, 7.50, 1.95, "#1D4ED8")
    arrow(ax, 8.88, 0.98, 8.88, 1.35, "#64748B")

    p2 = os.path.join(FIG_DIR, "fig2_ppo_gru_arch.png")
    plt.tight_layout(pad=0.25)
    plt.savefig(p2, facecolor="white")
    plt.close(fig)
    figs["net"] = p2

    # ------------------------------------------------------------------
    # FIGURE 3: Real 4-Policy Benchmark Chart (with crisp data labels)
    # ------------------------------------------------------------------
    with open(os.path.join(BOT_REPORTS, "evaluation_summary.json"), encoding="utf-8") as f:
        eval_data = json.load(f)["eval"]

    levels = [1, 10, 15, 20, 30]
    fig, (ax1, ax2) = plt.subplots(1, 2, figsize=(10.6, 4.15), dpi=200)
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
    ax1.set_title("Đường cong tăng tiến tỷ lệ thắng (Level 1 → 30)", fontsize=10.0, fontweight="bold", color="#0F2C59")
    ax1.set_xlabel("Cấp độ AI (Global Level)", fontsize=9.3)
    ax1.set_ylabel("Tỷ lệ thắng của Bot (%)", fontsize=9.3)
    ax1.set_xticks(levels)
    ax1.set_ylim(0, 68)
    ax1.grid(True, linestyle="--", alpha=0.35)
    ax1.legend(loc="upper left", fontsize=8.0, frameon=True)

    keys = ["RuleBasedModulo", "HeuristicGreedy", "PPO_GRU", "Expectimax_AlphaZero"]
    x = np.arange(len(keys))
    w = 0.26
    wr = [eval_data[k]["30"]["win_rate_pct"] for k in keys]
    gb = [eval_data[k]["30"]["guard_break_rate_pct"] for k in keys]
    tg = [eval_data[k]["30"]["tactical_guard_vs_ult_pct"] for k in keys]
    b1 = ax2.bar(x - w, wr, w, color="#1D4ED8", label="Win Rate Lv.30 (%)")
    b2 = ax2.bar(x, gb, w, color="#EA580C", label="Phá Guard (%)")
    b3 = ax2.bar(x + w, tg, w, color="#059669", label="Thủ trước Ultimate (%)")
    for bars in (b1, b2, b3):
        for bar in bars:
            h = bar.get_height()
            lbl = f"{h:.1f}" if h > 0 else "0"
            ax2.text(bar.get_x() + bar.get_width() / 2.0, h + 1.0, lbl,
                     ha="center", va="bottom", fontsize=7.0, fontweight="bold", color="#1E293B")
    ax2.set_title("Đối chứng hành vi chiến thuật tại Boss Level 30", fontsize=10.0, fontweight="bold", color="#0F2C59")
    ax2.set_xticks(x)
    ax2.set_xticklabels(["Modulo\n(Cũ)", "Greedy\n(1 bước)", "PPO+GRU\n(ONNX)", "AlphaZero\n(MCTS)"], fontsize=8.5)
    ax2.set_ylabel("Tỷ lệ (%)", fontsize=9.3)
    ax2.set_ylim(0, 76)
    ax2.grid(True, axis="y", linestyle="--", alpha=0.35)
    ax2.legend(loc="upper left", fontsize=7.8, frameon=True)

    p3 = os.path.join(FIG_DIR, "fig3_benchmark_4policies.png")
    plt.tight_layout(pad=1.1)
    plt.savefig(p3, facecolor="white")
    plt.close(fig)
    figs["bench"] = p3

    # ------------------------------------------------------------------
    # FIGURE 4: Final Boss CH-6 State Flow & Factory Audition Domain Loop
    # ------------------------------------------------------------------
    fig, ax = plt.subplots(figsize=(10.5, 4.2), dpi=200)
    ax.set_xlim(0, 10.5)
    ax.set_ylim(0, 4.2)
    ax.axis("off")
    fig.patch.set_facecolor("white")

    ax.text(5.25, 3.96, "LUỒNG HOẠT ĐỘNG FINAL BOSS MAP 6 (CH-6) & LÃNH ĐỊA NHÀ MÁY AUDITION 15 GIÂY",
            ha="center", va="center", fontsize=9.8, fontweight="bold", color="#0F2C59")

    # Top row: Phase 1 -> Trigger -> Enter Blur -> Factory Audition
    box(ax, 0.20, 2.55, 2.15, 1.00, "1. Orbital Phase 1", "1× Giant Boss (1,58×)\nHP 4,6× · PPO+GRU Lv.30\nVạch mốc 50% DOMAIN", "#EFF6FF", "#1D4ED8", "#0F2C59", 8.5, 7.2)
    box(ax, 2.75, 2.55, 2.15, 1.00, "2. Kích hoạt ≤50% HP", "Tới lượt Boss (hoặc F8)\nBeforeEnemyTurnIntercept\nTạm dừng lượt đánh", "#FEF3C7", "#D97706", "#92400E", 8.5, 7.2)
    box(ax, 5.30, 2.55, 2.25, 1.00, "3. Chuyển cảnh Blur", "URP Gaussian DoF + Lens\nChromatic + Radial Warp\nNạp Additive (1,75s)", "#F3E8FF", "#7C3AED", "#5B21B6", 8.5, 7.2)
    box(ax, 7.95, 2.55, 2.35, 1.00, "4. Nhà máy Audition", "FactoryAuditionDomain URP\n15,0s · 124 BPM · 4→6 phím\nMũi tên/WASD + SPACE", "#FEF2F2", "#DC2626", "#991B1B", 8.5, 7.2)

    arrow(ax, 2.40, 3.05, 2.70, 3.05, "#1D4ED8")
    arrow(ax, 4.95, 3.05, 5.25, 3.05, "#D97706")
    arrow(ax, 7.60, 3.05, 7.90, 3.05, "#7C3AED")

    # Bottom row: Branch Win / Lose -> Exit Blur -> Orbital Phase 2 (lifted slightly to leave clean routing corridor below!)
    box(ax, 5.85, 0.52, 2.05, 1.06, "THẮNG (Hết 15s, ≤3 lỗi)", "Audition Victory!\nBoss bị giảm −50% HP\nPhản công Overdrive", "#DCFCE7", "#059669", "#065F46", 8.3, 7.2)
    box(ax, 8.20, 0.52, 2.10, 1.06, "THUA (Sai >3 lần)", "Lỗi thứ 4: Boss Overload\nPlayer bị giảm −50% HP\nKẹp an toàn không crash", "#FEE2E2", "#DC2626", "#991B1B", 8.3, 7.2)
    box(ax, 3.00, 0.52, 2.35, 1.06, "5. Chuyển cảnh Thoát", "Exit Blur + Shatter (1,20s)\nUnload Additive Nhà máy\nTrả vị trí Player & Boss", "#F3E8FF", "#7C3AED", "#5B21B6", 8.4, 7.2)
    box(ax, 0.20, 0.52, 2.35, 1.06, "6. Orbital Phase 2", "Bảo toàn 100% HP/Burst\n& ONNX Worker Lv.30\nBoss Enraged đến hết trận", "#DBEAFE", "#1D4ED8", "#0F2C59", 8.4, 7.2)

    # Arrows from step 4 down to Win and Lose
    arrow(ax, 8.65, 2.50, 7.10, 1.64, "#059669")
    arrow(ax, 9.45, 2.50, 9.45, 1.64, "#DC2626")
    # Arrow from Win to step 5 -> step 6
    arrow(ax, 5.80, 1.05, 5.40, 1.05, "#059669")
    # Clean orthogonal corridor UNDERNEATH both boxes from Lose -> step 5 (zero crossing!)
    ax.plot([9.25, 9.25, 4.18], [0.46, 0.14, 0.14], color="#DC2626", lw=1.65)
    arrow(ax, 4.18, 0.14, 4.18, 0.48, "#DC2626")
    arrow(ax, 2.95, 1.05, 2.60, 1.05, "#1D4ED8")

    p4 = os.path.join(FIG_DIR, "fig4_boss_audition_flow.png")
    plt.tight_layout(pad=0.25)
    plt.savefig(p4, facecolor="white")
    plt.close(fig)
    figs["boss_flow"] = p4

    return figs


# ==============================================================================
# DOCX HELPER UTILITIES (ALL PAGINATION / NO-SPLIT / NO-STRETCH HARDENED)
# ==============================================================================
def set_cell_shading(cell, fill_hex: str):
    tcPr = cell._tc.get_or_add_tcPr()
    shd = parse_xml(f'<w:shd {nsdecls("w")} w:fill="{fill_hex}"/>')
    tcPr.append(shd)


def set_cell_margins(cell, top=55, bottom=55, left=80, right=80):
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
    p.paragraph_format.space_before = Pt(12)
    p.paragraph_format.space_after = Pt(5)
    p.paragraph_format.keep_with_next = True
    pPr = p._p.get_or_add_pPr()
    pBdr = parse_xml(f'<w:pBdr {nsdecls("w")}><w:bottom w:val="single" w:sz="10" w:space="3" w:color="{HEX_NAVY}"/></w:pBdr>')
    pPr.append(pBdr)
    r = p.add_run(text)
    r.font.name = "Times New Roman"
    r.font.size = Pt(14.5)
    r.font.bold = True
    r.font.color.rgb = NAVY
    return p


def add_heading_2(doc: Document, text: str):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(9)
    p.paragraph_format.space_after = Pt(4)
    p.paragraph_format.keep_with_next = True
    r = p.add_run(text)
    r.font.name = "Times New Roman"
    r.font.size = Pt(13)
    r.font.bold = True
    r.font.color.rgb = BLUE
    return p


def add_body(doc: Document, text: str, bold_prefix: str = "", space_after: float = 4.5):
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
    p.paragraph_format.line_spacing = 1.24
    p.paragraph_format.space_after = Pt(space_after)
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


def add_bullet(doc: Document, bold_prefix: str, text: str):
    p = doc.add_paragraph(style="List Bullet")
    p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
    p.paragraph_format.line_spacing = 1.22
    p.paragraph_format.space_after = Pt(3.0)
    if bold_prefix:
        rb = p.add_run(bold_prefix)
        rb.font.name = "Times New Roman"
        rb.font.size = Pt(11.8)
        rb.font.bold = True
        rb.font.color.rgb = DARK_TEXT
    r = p.add_run(text)
    r.font.name = "Times New Roman"
    r.font.size = Pt(11.8)
    r.font.color.rgb = DARK_TEXT
    return p


def add_callout(doc: Document, title: str, body: str, accent_hex: str = "1D4ED8", bg_hex: str = HEX_BLUE_BG):
    tbl = doc.add_table(rows=1, cols=1)
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    trPr = tbl.rows[0]._tr.get_or_add_trPr()
    trPr.append(OxmlElement("w:cantSplit"))
    cell = tbl.cell(0, 0)
    cell.width = Cm(16.0)
    set_cell_shading(cell, bg_hex)
    set_cell_margins(cell, top=80, bottom=80, left=155, right=135)
    tcPr = cell._tc.get_or_add_tcPr()
    b_col = "FECACA" if accent_hex == "B91C1C" else "BFDBFE"
    borders = parse_xml(
        f'<w:tcBorders {nsdecls("w")}>'
        f'<w:top w:val="single" w:sz="4" w:space="0" w:color="{b_col}"/>'
        f'<w:bottom w:val="single" w:sz="4" w:space="0" w:color="{b_col}"/>'
        f'<w:right w:val="single" w:sz="4" w:space="0" w:color="{b_col}"/>'
        f'<w:left w:val="single" w:sz="24" w:space="0" w:color="{accent_hex}"/>'
        f'</w:tcBorders>'
    )
    tcPr.append(borders)

    p1 = cell.paragraphs[0]
    p1.alignment = WD_ALIGN_PARAGRAPH.LEFT
    p1.paragraph_format.line_spacing = 1.15
    p1.paragraph_format.space_after = Pt(2.5)
    p1.paragraph_format.keep_with_next = True
    r1 = p1.add_run(title)
    r1.font.name = "Times New Roman"
    r1.font.size = Pt(11.5)
    r1.font.bold = True
    r1.font.color.rgb = CRIMSON if accent_hex == "B91C1C" else NAVY

    p2 = cell.add_paragraph()
    p2.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
    p2.paragraph_format.line_spacing = 1.18
    p2.paragraph_format.space_after = Pt(0)
    r2 = p2.add_run(body)
    r2.font.name = "Times New Roman"
    r2.font.size = Pt(11.2)
    r2.font.color.rgb = DARK_TEXT

    sp = doc.add_paragraph()
    sp.paragraph_format.space_before = Pt(0)
    sp.paragraph_format.space_after = Pt(4)
    sp.paragraph_format.line_spacing = Pt(4)


def add_formula_box(doc: Document, formula: str, note: str = ""):
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.space_before = Pt(4)
    p.paragraph_format.space_after = Pt(2 if note else 5)
    if note:
        p.paragraph_format.keep_with_next = True
    r = p.add_run(formula)
    r.font.name = "Cambria Math"
    r.font.size = Pt(11.8)
    r.font.bold = True
    r.font.color.rgb = NAVY
    if note:
        pn = doc.add_paragraph()
        pn.alignment = WD_ALIGN_PARAGRAPH.CENTER
        pn.paragraph_format.space_after = Pt(5)
        rn = pn.add_run(note)
        rn.font.name = "Times New Roman"
        rn.font.size = Pt(10.3)
        rn.font.italic = True
        rn.font.color.rgb = MUTED_TEXT


def add_styled_table(
    doc: Document,
    headers: List[str],
    rows: List[List[str]],
    col_widths_cm: List[float],
    highlight_row: int = -1,
    highlight_hex: str = HEX_HIGHLIGHT,
    left_cols: Tuple[int, ...] = (0,),
    keep_together: bool = False,
):
    tbl = doc.add_table(rows=len(rows) + 1, cols=len(headers))
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    set_table_borders(tbl)

    hdr_row = tbl.rows[0]
    trPr = hdr_row._tr.get_or_add_trPr()
    trPr.append(OxmlElement("w:tblHeader"))
    trPr.append(OxmlElement("w:cantSplit"))
    for c, htxt in enumerate(headers):
        cell = hdr_row.cells[c]
        cell.width = Cm(col_widths_cm[c])
        cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
        set_cell_shading(cell, HEX_NAVY)
        set_cell_margins(cell, top=60, bottom=60, left=70, right=70)
        p = cell.paragraphs[0]
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p.paragraph_format.space_after = Pt(0)
        if keep_together:
            p.paragraph_format.keep_with_next = True
        r = p.add_run(htxt)
        r.font.name = "Times New Roman"
        r.font.size = Pt(10.2)
        r.font.bold = True
        r.font.color.rgb = RGBColor(0xFF, 0xFF, 0xFF)

    for r_idx, rdata in enumerate(rows):
        row = tbl.rows[r_idx + 1]
        r_trPr = row._tr.get_or_add_trPr()
        r_trPr.append(OxmlElement("w:cantSplit"))
        is_hl = r_idx == highlight_row
        bg = highlight_hex if is_hl else (HEX_ZEBRA if r_idx % 2 == 1 else "FFFFFF")
        is_last = r_idx == len(rows) - 1
        for c, val in enumerate(rdata):
            cell = row.cells[c]
            cell.width = Cm(col_widths_cm[c])
            cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
            set_cell_shading(cell, bg)
            set_cell_margins(cell, top=52, bottom=52, left=70, right=70)
            p = cell.paragraphs[0]
            p.alignment = WD_ALIGN_PARAGRAPH.LEFT if c in left_cols else WD_ALIGN_PARAGRAPH.CENTER
            p.paragraph_format.line_spacing = 1.12
            p.paragraph_format.space_after = Pt(0)
            if keep_together and not is_last:
                p.paragraph_format.keep_with_next = True
            r = p.add_run(val)
            r.font.name = "Times New Roman"
            r.font.size = Pt(10.0)
            r.font.bold = is_hl or (c == 0)
            r.font.color.rgb = (CRIMSON if (is_hl and highlight_hex == HEX_BOSS_HL) else (NAVY if is_hl else DARK_TEXT))

    sp = doc.add_paragraph()
    sp.paragraph_format.space_before = Pt(0)
    sp.paragraph_format.space_after = Pt(4)
    sp.paragraph_format.line_spacing = Pt(4)
    return tbl


def add_figure(doc: Document, image_path: str, caption: str, width_cm: float = 15.6):
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.space_before = Pt(5)
    p.paragraph_format.space_after = Pt(2)
    p.paragraph_format.keep_with_next = True
    p.add_run().add_picture(image_path, width=Cm(width_cm))

    pc = doc.add_paragraph()
    pc.alignment = WD_ALIGN_PARAGRAPH.CENTER
    pc.paragraph_format.space_after = Pt(6)
    rc = pc.add_run(caption)
    rc.font.name = "Times New Roman"
    rc.font.size = Pt(10.5)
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

    # Configure A4 page & academic thesis margins
    sec = doc.sections[0]
    sec.page_width = Cm(21.0)
    sec.page_height = Cm(29.7)
    sec.top_margin = Cm(2.1)
    sec.bottom_margin = Cm(2.1)
    sec.left_margin = Cm(3.0)
    sec.right_margin = Cm(2.0)
    sec.different_first_page_header_footer = True

    hdr = sec.header.paragraphs[0]
    hdr.alignment = WD_ALIGN_PARAGRAPH.RIGHT
    rh = hdr.add_run("Báo cáo Chuyên đề Deep Learning Bot AI & Final Boss 6 Map — AR_Transformer_Gundam")
    rh.font.name = "Times New Roman"
    rh.font.size = Pt(9.5)
    rh.font.italic = True
    rh.font.color.rgb = MUTED_TEXT

    ftr = sec.footer.paragraphs[0]
    ftr.alignment = WD_ALIGN_PARAGRAPH.CENTER
    add_page_number(ftr)

    # =========================================================================
    # PAGE 1: COVER PAGE (100% ON PAGE 1)
    # =========================================================================
    p_top = doc.add_paragraph()
    p_top.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_top.paragraph_format.space_before = Pt(4)
    p_top.paragraph_format.space_after = Pt(4)
    r1 = p_top.add_run("BÁO CÁO CHUYÊN ĐỀ ĐỒ ÁN TỐT NGHIỆP\n")
    r1.font.name = "Times New Roman"
    r1.font.size = Pt(14)
    r1.font.bold = True
    r1.font.color.rgb = NAVY
    r2 = p_top.add_run("HỆ THỐNG TRÍ TUỆ NHÂN TẠO HỌC TĂNG CƯỜNG SÂU & THIẾT KẾ BOSS ĐA PHA")
    r2.font.name = "Times New Roman"
    r2.font.size = Pt(11)
    r2.font.color.rgb = BLUE

    p_line = doc.add_paragraph()
    p_line.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_line.paragraph_format.space_before = Pt(8)
    p_line.paragraph_format.space_after = Pt(8)
    r_bar = p_line.add_run("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━")
    r_bar.font.color.rgb = BLUE

    p_title = doc.add_paragraph()
    p_title.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_title.paragraph_format.space_before = Pt(10)
    p_title.paragraph_format.space_after = Pt(6)
    rt1 = p_title.add_run("PHÂN TÍCH & TRIỂN KHAI\n")
    rt1.font.name = "Times New Roman"
    rt1.font.size = Pt(14.5)
    rt1.font.bold = True
    rt1.font.color.rgb = BLUE
    rt2 = p_title.add_run("MÔ HÌNH DEEP LEARNING TIẾN HÓA BOT AI\nVÀ FINAL BOSS KHÔNG GIAN NHÀ MÁY AUDITION\nTRONG GAME AR_TRANSFORMER_GUNDAM")
    rt2.font.name = "Times New Roman"
    rt2.font.size = Pt(19)
    rt2.font.bold = True
    rt2.font.color.rgb = NAVY

    p_sub = doc.add_paragraph()
    p_sub.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_sub.paragraph_format.space_before = Pt(4)
    p_sub.paragraph_format.space_after = Pt(14)
    rs = p_sub.add_run(
        "Cơ chế tăng sức mạnh 4 tầng qua 6 bản đồ (30 Level & Chế độ 08 CHALLENGE),\n"
        "Mạng PPO + Unrolled GRU / Expectimax-AlphaZero chạy offline trên Unity Sentis 2.6.1,\n"
        "Chuyển cảnh Blur URP và Minigame Nhịp điệu Audition 15 giây tại Final Boss Map 6"
    )
    rs.font.name = "Times New Roman"
    rs.font.size = Pt(11.8)
    rs.font.italic = True
    rs.font.color.rgb = MUTED_TEXT

    add_styled_table(
        doc,
        ["Hạng mục kỹ thuật", "Thông số triển khai & kiểm chứng thực tế"],
        [
            ["Nền tảng & Engine AI", "Unity 6000.5.8f1 · URP 17.5.0 · Unity Inference Engine (Sentis 2.6.1 Offline CPU)"],
            ["Mô hình Deep RL chính", f"PPO + Unrolled 6-step GRU — GundamBotPolicy.onnx ({onnx_ppo['file_kb']:.1f} KB · Sai số {onnx_ppo['max_logit_err']:.2e})"],
            ["Mô hình đối chứng", f"Expectimax-AlphaZero MCTS — GundamAlphaZeroNet.onnx ({onnx_az['file_kb']:.1f} KB · Sai số {onnx_az['max_logit_err']:.2e})"],
            ["Cơ chế mạnh dần", "4 tầng đồng bộ: Stat/Formation → Boltzmann τ(L) + Mask → GRU α(L) + DDA → Boss Phase 2"],
            ["Chế độ 08 CHALLENGE", "6 Map tăng dần (City → Warehouse → Desert → Harbor → Volcano → Orbital Final Boss)"],
            ["Final Boss Map 6 (CH-6)", "1 Boss khổng lồ RX-78-X OVERLORD (1,58× · HP 4,6× · AI Lv.30) + Nhà máy Audition 15s (≤3 lỗi)"],
            ["Hiệu năng & Đối chứng", f"PPO+GRU thắng {eval_data['PPO_GRU']['30']['win_rate_pct']}% ở Boss Lv.30 (Bot cũ 12,5%) · Thủ Ultimate 57,1% (Greedy 0,0%) · 0 Error"],
        ],
        [4.5, 11.5],
        left_cols=(0, 1),
        keep_together=True,
    )

    p_meta = doc.add_paragraph()
    p_meta.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_meta.paragraph_format.space_before = Pt(16)
    p_meta.paragraph_format.space_after = Pt(0)
    rm = p_meta.add_run(
        "Sinh viên thực hiện: [Điền Họ tên — MSSV]\n"
        "Giảng viên hướng dẫn: [Điền Học vị + Họ tên GVHD]\n\n"
        "Tháng 12 / 2026"
    )
    rm.font.name = "Times New Roman"
    rm.font.size = Pt(12)
    rm.font.bold = True
    rm.font.color.rgb = DARK_TEXT

    doc.add_page_break()

    # =========================================================================
    # MUC LUC TOM TAT & CHUONG 1
    # =========================================================================
    add_heading_1(doc, "MỤC LỤC TÓM TẮT BÁO CÁO")
    toc = [
        ("Chương 1. ", "Đặt vấn đề & Tại sao tăng máu/đam đơn thuần chưa đủ cho Bot và Boss"),
        ("Chương 2. ", "Kiến trúc Deep Reinforcement Learning (PPO + Unrolled GRU & Expectimax-AlphaZero)"),
        ("Chương 3. ", "Cơ chế 4 Tầng làm Bot và Boss mạnh dần qua 6 Bản đồ (30 Level & 08 CHALLENGE)"),
        ("Chương 4. ", "Thiết kế Final Boss Map 6, Chuyển cảnh Blur URP & Không gian Nhà máy Audition 15s"),
        ("Chương 5. ", "Kiến trúc Mã nguồn & Tích hợp Thực chiến trong Unity 6000.5.8f1"),
        ("Chương 6. ", "Kết quả Thực nghiệm, Đối chứng 4 Mô hình & Kiểm định Chất lượng Live"),
        ("Chương 7. ", "Kịch bản Trình bày 3 Phút & Bộ 6 Câu hỏi Phản biện Hội đồng"),
    ]
    for pref, txt in toc:
        add_bullet(doc, pref, txt)

    add_heading_1(doc, "CHƯƠNG 1. ĐẶT VẤN ĐỀ & TỔNG QUAN GIẢI PHÁP")
    add_heading_2(doc, "1.1. Hạn chế của Bot quy tắc cố định (Rule-Based) trong game đánh theo lượt")
    add_body(
        doc,
        "Trong nhiều trò chơi đánh theo lượt truyền thống (và ở phiên bản khởi đầu của AR_Transformer_Gundam), kẻ địch hoạt động dựa trên các phép toán cố định như chia lấy dư theo lượt ((PlayerTurn + actorId) % 2 == 0) hoặc 3 nhánh điều kiện if-else tĩnh. Khi tăng độ khó qua nhiều bản đồ, nhà phát triển thường chỉ tăng số lượng quái và nhân tuyến tính chỉ số máu (HP) cùng sát thương (ATK). Cách làm này bộc lộ 3 hạn chế lớn:",
    )
    add_bullet(doc, "Không có tư duy chiến thuật dài hạn: ", "Bot không biết người chơi đang bật khiên phòng thủ Guard (giảm 50% sát thương) để dùng chiêu phá giáp, cũng không biết thanh năng lượng Ultimate/Burst của người chơi đã đầy 100% để chủ động dựng khiên sống sót.")
    add_bullet(doc, "Không thích nghi với phong cách người chơi: ", "Bot bỏ qua lịch sử thao tác né đòn (Timing Dodge) nên dễ bị người chơi bắt bài sau vài lượt chơi.")
    add_bullet(doc, "Thiếu cao trào ở Boss cuối: ", "Màn Boss cuối nếu chỉ là phiên bản tăng máu của bot thường thì không tạo được dấu ấn đặc trưng về mặt cơ chế chiến đấu lẫn trải nghiệm thị giác.")

    add_heading_2(doc, "1.2. Giải pháp tổng thể của đồ án AR_Transformer_Gundam")
    add_body(
        doc,
        "Đồ án giải quyết triệt để bài toán trên bằng một hệ thống kết hợp 4 tầng tiến hóa xoay quanh duy nhất 1 tệp mô hình Học tăng cường sâu gọn nhẹ (GundamBotPolicy.onnx — 247,6 KB, chạy hoàn toàn offline trên CPU qua Unity Inference Engine / Sentis 2.6.1 không cần server Python) cùng cơ chế Pha 2 độc quyền cho Final Boss Map 6 (Chế độ 08 CHALLENGE): khi Boss xuống dưới 50% HP vào đúng lượt đánh của mình, Boss kích hoạt chuyển cảnh mờ không-thời gian URP, kéo người chơi vào Không gian Nhà máy đêm URP (FactoryAuditionDomain.unity) để thi đấu nhịp điệu Audition 15 giây với phần thưởng/hình phạt trực tiếp ±50% máu.",
    )
    add_figure(doc, figs["tiers"], "Hình 1.1: Mô hình tiến hóa sức mạnh 4 tầng đồng bộ cho Bot thường và Final Boss qua 6 bản đồ.")

    # =========================================================================
    # CHUONG 2: DEEP REINFORCEMENT LEARNING ARCHITECTURE
    # =========================================================================
    add_heading_1(doc, "CHƯƠNG 2. KIẾN TRÚC DEEP LEARNING CHO BOT & BOSS")
    add_heading_2(doc, "2.1. Chuẩn hóa bài toán chiến đấu dưới dạng Markov Decision Process (MDP)")
    add_body(
        doc,
        "Để mạng nơ-ron sâu tự học được chiến thuật phối hợp và khắc chế, toàn bộ luật chiến đấu thực tế của dự án được mô hình hóa thành tiến trình Markov (S, A, P, R, γ) đồng bộ tuyệt đối từng chỉ số giữa bộ giả lập huấn luyện tốc độ cao Python (Tools/BotAI/sim_env.py — 25.760 bước/giây) và bộ trích xuất thời gian thực trong Unity C# (BattleStateExtractor.cs):",
    )

    add_styled_table(
        doc,
        ["Tensor đầu vào", "Kích thước", "Nội dung & Vai trò chiến thuật"],
        [
            ["state", "[1, 32]", "HP/Ultimate/Guard/Cooldown của Player (6); HP bản thân & đồng đội 1v3, slot, Boss flag, lượt (9); thống kê tỷ lệ né chuẩn/sớm/muộn & tần suất Guard (6); độ khó chuẩn hóa levelGlobal/30, mã One-Hot 6 bản đồ & cờ không trọng lực (11)."],
            ["opp_history", "[1, 6, 6]", "Chuỗi 6 lượt hành vi gần nhất của Player (cũ → mới): [Attack, Skill, Guard, Ultimate, dodgeRate, earlyPressRate] giúp mạng phát hiện thói quen người chơi."],
            ["action_mask", "[1, 6]", "Mặt nạ hợp lệ (1 = được phép đánh; 0 = đang hồi chiêu hoặc chưa mở khóa ở cấp độ hiện tại), triệt tiêu 100% hành động sai luật."],
        ],
        [3.1, 2.2, 10.7],
        left_cols=(0, 2),
        keep_together=True,
    )

    add_body(
        doc,
        "Không gian hành động (Action Space) được mở rộng từ 2 chiêu cũ lên 6 hành động chiến thuật có tính khắc chế lẫn nhau: (0) QuickStrike — áp lực chuẩn; (1) HeavyCombo — liên xạ 2 nhịp; (2) DelayedFeint — nhử trễ nhịp +0,36s trị người chơi hay bấm Space né sớm; (3) GuardBreakShot — bắn xuyên giáp gây 120 DMG khi Player đang Guard; (4) TacticalGuard — dựng khiên giảm 50% sát thương để sống sót qua Ultimate 360 DMG; và (5) SquadOverdrive — buff +25% sát thương phối hợp đội hình 1v3 / Boss.",
    )
    add_formula_box(
        doc,
        "R_t  =  R_dmg  +  R_tactic  +  R_anti_spam  +  R_terminal",
        "Công thức 2.1: Hàm phần thưởng đa mục tiêu (+1,15 sát thương gây ra; −0,65 sát thương chịu vào; +0,28 phá Guard; +0,30 thủ trước Ultimate; +0,22 nhử trễ nhịp; −0,10 chống lặp chiêu; ±2,0 thắng/thua).",
    )

    add_heading_2(doc, "2.2. Mạng chính PPO + Unrolled 6-step GRU & Nhánh đối chứng Expectimax-AlphaZero")
    add_bullet(
        doc,
        "Mô hình chính — Difficulty-Conditioned PPO + Unrolled GRU (GundamBotPolicy.onnx · 247,6 KB): ",
        "Nhánh State Encoder (MLP 32→128→128 + LayerNorm + ReLU) kết hợp nhánh UnrolledGRUCell 6 bước nén lịch sử opp_history[6×6] thành vector đặc trưng hành vi h_opp[48]. Việc trải phẳng tường minh 6 bước GRU bằng thuần các toán tử tuyến tính chuẩn (MatMul, Add, Sigmoid, Tanh, Mul) đảm bảo tương đương toán học 100% với nn.GRU nhưng đạt độ tương thích tuyệt đối với Unity Sentis 2.6.1 trên cả CPU lẫn di động (sai số tối đa PyTorch vs ONNXRuntime chỉ 1,91×10⁻⁶). Mô hình được huấn luyện Curriculum 3 giai đoạn qua 348.160 bước môi trường với 4 phong cách người chơi giả lập (Casual, Aggressive, GuardHeavy, DodgeMaster).",
    )
    add_bullet(
        doc,
        "Mô hình mở rộng đối chứng — Expectimax-AlphaZero MCTS (GundamAlphaZeroNet.onnx · 310,3 KB): ",
        "Sử dụng mạng 2 đầu Dual-Head Residual MLP kết hợp cây tìm kiếm Monte Carlo có nút xác suất né đòn (Chance Node) theo tiêu chuẩn PUCT. Cho phép tăng trực tiếp độ sâu suy nghĩ N_sim(L) từ 0 lên 160 mô phỏng và chạy bằng Coroutine 4 mô phỏng/frame (~5,7 ms/frame) để giữ mượt 60 FPS.",
    )
    add_figure(doc, figs["net"], "Hình 2.1: Kiến trúc bên trong mạng PpoGruBotNet với nhánh Unrolled GRU 6 bước và cổng điều tiết α(L).")

    # =========================================================================
    # CHUONG 3: 4-TIER PROGRESSION ACROSS 6 MAPS
    # =========================================================================
    add_heading_1(doc, "CHƯƠNG 3. CƠ CHẾ 4 TẦNG LÀM BOT & BOSS MẠNH DẦN QUA 6 MAP")
    add_body(
        doc,
        "Điểm sáng về mặt kỹ thuật của đồ án là không cần lưu 30 mạng nơ-ron cồng kềnh. Chỉ bằng duy nhất 1 tệp GundamBotPolicy.onnx (247,6 KB) kết hợp điều khiển thông số thời gian thực, hệ thống tạo ra đường cong sức mạnh tăng tiến mượt mà và rõ cảm nhận qua cả 6 chiến trường 3D (30 màn thường trong 6 Map và 6 ải tăng tốc trong chế độ 08 CHALLENGE):",
    )

    add_heading_2(doc, "3.1. Công thức điều tiết độ thông minh theo cấp độ L ∈ [1..30]")
    add_formula_box(
        doc,
        "P(a | s_t, L) = exp(z_a / τ(L)) / Σ exp(z_k / τ(L))     với     τ(L) = 0,15 + 1,85 · e^(−0,10 · (L − 1))",
        "Công thức 3.1: Giảm nhiệt độ Boltzmann từ τ(1) = 2,00 (đánh phóng khoáng, mở đường cho tân thủ) về τ(30) ≈ 0,15 (chọn chiêu gần tối ưu tuyệt đối tại Final Boss).",
    )
    add_formula_box(
        doc,
        "h_gated(L)  =  α(L) · h_opp      với      α(L) = clamp((L − 10) / 15,  0,  1)",
        "Công thức 3.2: Cổng điều tiết đọc vị người chơi α(L) chạy trực tiếp trong đồ thị ONNX — khóa đọc vị ở Map 1–2 (α=0) và mở dần đến 1,0 ở Map 5–6 để Bot bắt bài nhịp né và Guard.",
    )
    add_bullet(
        doc,
        "Tầng 1 — Tăng tiến Thông số & Đội hình (Stat + Formation Scaling): ",
        "Qua từng map, số lượng kẻ địch tăng từ 1 → 2 → 3 đơn vị, kết hợp cả đội hình tầm xa (Beam Rifle / Hyper Bazooka) và cận chiến (Beam Saber / Javelin), đồng thời tăng dần HP (0,95× → 1,62×) và ATK (0,90× → 1,46×). Riêng tại ải cuối CH-6 Orbital Frontier, hệ thống đổi sang đúng 1 con Boss khổng lồ duy nhất có HP gấp 4,6× và ATK gấp 1,62× bot chuẩn.",
    )
    add_bullet(
        doc,
        "Tầng 2 — Mở khóa kỹ năng bằng Action Masking & Hạ nhiệt độ Boltzmann τ(L): ",
        "Map đầu chỉ mở 2 đòn cơ bản với τ cao; từ Map 2 mở GuardBreakShot; Map 3 mở DelayedFeint & TacticalGuard; Map 5–6 mở đủ cả 6 kỹ năng chiến thuật với τ siết xuống 0,15.",
    )
    add_bullet(
        doc,
        "Tầng 3 — Mở cổng đọc vị GRU α(L) & Tự cân bằng độ khó chống nản (DDA): ",
        "Lưu lịch sử thắng/thua trong PlayerPrefs: nếu người chơi thua 2 trận liên tiếp tại cùng một màn, hệ thống tự động nới lỏng Δτ = +0,25 giúp giữ nhịp chơi cuốn hút; ngược lại nếu thắng áp đảo 3 trận liên tiếp còn trên 70% HP, hệ thống siết Δτ = −0,10 để nâng thử thách.",
    )
    add_bullet(
        doc,
        "Tầng 4 — Cơ chế Pha 2 Độc quyền của Final Boss Map 6 (Enrage + Factory Audition Domain): ",
        "Khi người chơi hạ máu Boss xuống ngưỡng ≤ 50% HP, ở lượt đánh của Boss không chỉ có AI đạt đỉnh Level 30 mà còn kích hoạt cơ chế đặc biệt kéo người chơi sang Không gian Nhà máy đấu nhịp Audition 15 giây (trình bày chi tiết tại Chương 4).",
    )

    add_heading_2(doc, "3.2. Bảng lộ trình tiến hóa 6 Bản đồ (Chế độ 08 CHALLENGE & 30 Level)")
    add_styled_table(
        doc,
        ["Bản đồ / Ải CHALLENGE", "Cấp AI (L)", "Đội hình & Hệ số", "τ(L)", "α(L)", "Năng lực chiến thuật mở khóa"],
        [
            ["1. City Street (CH-1 · Easy)", "1 – 5", "1 Bot · HP 0,95× / ATK 0,90×", "2,00→1,35", "0,00", "QuickStrike, HeavyCombo — đánh cơ bản"],
            ["2. Warehouse 09 (CH-2 · Normal)", "6 – 10", "2 Bot · HP 1,12× / ATK 1,05×", "1,27→0,90", "0,00", "+ GuardBreakShot (xuyên khiên Guard)"],
            ["3. Desert Outpost (CH-3 · Hard)", "11 – 15", "2 Bot Mix · HP 1,28× / ATK 1,18×", "0,83→0,61", "0,07→0,33", "+ DelayedFeint & TacticalGuard (bắt đầu đọc vị)"],
            ["4. Sunken Harbor (CH-4 · V.Hard)", "16 – 20", "3 Bot · HP 1,44× / ATK 1,32×", "0,56→0,43", "0,40→0,67", "5 kỹ năng chiến thuật, phối hợp 1v3"],
            ["5. Volcanic Caldera (CH-5 · Ext)", "21 – 25", "3 Elite · HP 1,62× / ATK 1,46×", "0,40→0,32", "0,73→1,00", "+ SquadOverdrive (Đủ 6 chiêu · đọc vị mạnh)"],
            ["6. Orbital Frontier (CH-6 · BOSS)", "26 – 30", "1 GIANT BOSS (1,58× · HP 4,6× · ARM 420+)", "0,30→0,15", "1,00", "Đỉnh PPO+GRU Lv.30 + Phase 2 Factory Audition 15s"],
        ],
        [4.0, 1.5, 3.6, 1.8, 1.5, 3.6],
        highlight_row=5,
        highlight_hex=HEX_BOSS_HL,
        left_cols=(0, 2, 5),
        keep_together=True,
    )

    # =========================================================================
    # CHUONG 4: FINAL BOSS MAP 6 & FACTORY AUDITION DOMAIN
    # =========================================================================
    add_heading_1(doc, "CHƯƠNG 4. FINAL BOSS MAP 6, CHUYỂN CẢNH BLUR & NHÀ MÁY AUDITION 15S")
    add_heading_2(doc, "4.1. Thiết kế Final Boss Đơn độc RX-78-X OVERLORD (CH-6 Orbital Frontier)")
    add_body(
        doc,
        "Trong chế độ 08 CHALLENGE, màn cuối cùng CH-6 tại không gian không trọng lực Orbital Frontier không sinh nhóm 3 lính nhỏ mà chỉ xuất hiện đúng 1 con Boss khổng lồ duy nhất (enemyCount = 1) nhằm tạo cảm giác đối đầu 1v1 kịch tính:",
    )
    add_bullet(doc, "Nâng cấp hình thái & Nhận diện thị giác (BossVisualDecorator.cs): ", "Tái sử dụng rig chiến đấu chuẩn của RX-78-2 (bảo đảm 100% animation cận chiến/tầm xa không vỡ xương), nâng tỷ lệ kích thước lên 1,58×, chuyển hóa toàn bộ giáp sang vật liệu URP Obsidian – Đỏ Crimson – Vàng Gold có phát sáng Emissive ở mắt/lò phản ứng, gắn vòng năng lượng đôi Overdrive Halo tự xoay sau lưng và đèn hào quang Enraged bùng sáng dưới 50% HP.")
    add_bullet(doc, "Thanh Máu Boss Điện ảnh (BossHudBar.cs): ", "Hiển thị cố định ở cạnh trên màn hình với tên [FINAL BOSS] RX-78-X OVERLORD, thanh HP có hiệu ứng trượt trễ màu vàng (lag bar), thanh giáp Armor và vạch đánh dấu phát sáng ngay vị trí 50% DOMAIN để người chơi nhìn thấy rõ ngưỡng kích hoạt không gian riêng.")

    add_heading_2(doc, "4.2. Không gian Nhà máy URP & Kỹ thuật Chuyển cảnh Làm mờ không mất trạng thái")
    add_bullet(doc, "Chuyển đổi URP không phá vỡ tài sản gốc (FactoryDomainBuilder.cs): ", "Kiểm toán thực tế phát hiện bộ nhà máy đêm Assets/TirgamesAssets/Factory/Scenes/FactoryNight.unity dùng 100% vật liệu Built-in Standard (sẽ bị hồng trên URP 17.5.0). Đồ án xây dựng công cụ Editor tự động sao chép cấu trúc nhà xưởng sang scene chuyên dụng Assets/BossDomain/Scenes/FactoryAuditionDomain.unity, chuyển đổi 37 material sang Universal Render Pipeline/Lit lưu riêng trong Assets/BossDomain/Materials/ (đạt 0 Pink Shader, 0 Missing Script), dựng sàn đấu Hologram Neon, 4 đèn spotlight sân khấu và DomainCamera góc thấp.")
    add_bullet(doc, "Nạp Scene Additive bảo toàn 100% trạng thái trận đấu: ", "Thay vì dùng LoadSceneMode.Single làm mất HP/Burst/TurnOrder và hủy ONNX Worker, BossDomainController nạp FactoryAuditionDomain.unity bằng LoadSceneMode.Additive ở tọa độ tách biệt (y = −200), tạm ẩn nền Orbital Frontier và đưa Player cùng Giant Boss lên sàn đấu Nhà máy. Khi kết thúc minigame, hệ thống trả nguyên vị trí, dỡ scene Additive và phục hồi trận đấu ngoài vũ trụ nguyên vẹn 100%.")
    add_bullet(doc, "Hiệu ứng Chuyển cảnh Blur & Domain Warp 2 chiều (BossDomainTransitionFX.cs): ", "Kết hợp URP Global Volume ưu tiên cao (Gaussian DepthOfField làm mờ nhòe mượt toàn màn hình + ChromaticAberration 0→0,90 + LensDistortion −0,58→+0,28 + Bloom) đồng bộ cùng shader toàn màn hình BossDomainWarpOverlay.shader (vòng sóng năng lượng đồng tâm + cyber scanline + đỉnh lóe sáng flash). Đúng tại đỉnh mờ/lóe sáng (t = 1,05s), khung cảnh hoán đổi giữa Vũ trụ và Nhà máy không một nhịp khựng.")

    add_figure(doc, figs["boss_flow"], "Hình 4.1: Chu trình trạng thái Final Boss CH-6 từ lúc xuống ≤50% HP đến kết thúc Minigame Audition 15 giây.")

    add_heading_2(doc, "4.3. Cơ chế Minigame Nhịp điệu chuẩn Audition Online (15 Giây · Tối đa 3 Lỗi)")
    add_body(
        doc,
        "Lấy cảm hứng trung thực từ cơ chế 2 bước đặc trưng của game nhịp điệu Audition Online, hệ thống được hiện thực hóa bởi AuditionMinigameController.cs, AuditionMinigameHud.cs và bộ tổng hợp nhạc nền PCM tự động AuditionBeatSynth.cs (tạo nhạc điện tử 124 BPM đánh rõ phách 4 + đầy đủ SFX mà không cần tệp MP3 ngoài):",
    )
    add_bullet(doc, "Bước 1 — Nhập chuỗi mũi tên tuần tự (Arrow Sequence Row): ", "Mỗi ô nhịp (4 phách tại 124 BPM ≈ 1,935 giây) hiện ra chuỗi 4 → 5 → 6 mũi tên 4 hướng (hỗ trợ cả phím mũi tên ↑ ↓ ← → lẫn W A S D). Ở các nhịp cuối xuất hiện mũi tên đỏ Chance Reverse chuẩn Audition (bấm hướng ngược lại!). Bấm sai phím làm rung hàng mũi tên đỏ và cộng +1 lỗi.")
    add_bullet(doc, "Bước 2 — Chốt nhịp phím SPACE trên Thanh Beat Bar: ", "Ngay dưới hàng mũi tên là thanh nhịp điệu có chấm sáng Beat Ball trượt mượt vào Vùng mục tiêu phát sáng (Sweet Spot tại 80% — đúng phách 4). Khi đã gõ xong mũi tên, bấm SPACE đúng vùng sáng để nhận đánh giá PERFECT! / GREAT / COOL / BAD; trượt nhịp hoặc chưa gõ kịp sẽ bị MISS! (+1 lỗi).")
    add_bullet(doc, "Luật Thắng / Thua & Trừ 50% Máu: ", "Đồng hồ đếm ngược 15,0 giây đi kèm 3 khiên bảo vệ lỗi (MISTAKES: 0/3). Nếu người chơi sai quá 3 lần (chạm lỗi thứ 4 trong 15 giây) → thua ngay lập tức, Boss tung đòn Overload làm giảm 50% HP người chơi. Ngược lại nếu sống sót trọn 15,0 giây với ≤ 3 lỗi → người chơi thắng, Gundam phản công Synchronized Overdrive làm giảm 50% HP của Boss (có thể chọn tỷ lệ trừ theo % CurrentHP hoặc % MaxHP trong BossDomainConfig.asset).")

    # =========================================================================
    # CHUONG 5: CODEBASE ARCHITECTURE
    # =========================================================================
    add_heading_1(doc, "CHƯƠNG 5. KIẾN TRÚC MÃ NGUỒN & TÍCH HỢP TRONG UNITY 6")
    add_body(
        doc,
        "Toàn bộ phân hệ Deep Bot AI và Final Boss Audition Domain được đóng gói thành 2 mô-đun độc lập, chỉ dùng các điểm móc tối thiểu (EnemyBrain.DecisionOverride và BeforeEnemyTurnIntercept trên cả StrikeRouge lẫn Unicorn) để không phá vỡ bất kỳ tính năng nào đã có:",
    )

    add_styled_table(
        doc,
        ["Tệp mã nguồn / Tài nguyên", "Phân hệ", "Chức năng chính trong Unity 6000.5.8f1"],
        [
            ["TurnBasedBattle/AI/Resources/GundamBotPolicy.onnx", "Deep AI", "Mạng PPO + Unrolled GRU (247,6 KB), chạy offline qua Sentis CPU Worker."],
            ["TurnBasedBattle/AI/Resources/GundamAlphaZeroNet.onnx", "Deep AI", "Mạng đối chứng Expectimax-AlphaZero Dual-Head ResNet (310,3 KB)."],
            ["TurnBasedBattle/AI/Scripts/Runtime/StoryBotAiBridge.cs", "Deep AI", "Cầu nối điều khiển AI theo cấp độ 1..30 cho cả 6 Map, Training & Challenge + bảng AI HUD [B/F3]."],
            ["BossDomain/Scripts/Runtime/BossVisualDecorator.cs", "Boss CH-6", "Biến hóa Boss 1,58× giáp Obsidian/Crimson/Gold + Overdrive Halo + Enrage light."],
            ["BossDomain/Scripts/Runtime/BossHudBar.cs", "Boss CH-6", "Thanh máu Boss trên đỉnh màn hình với vạch ngưỡng 50% DOMAIN."],
            ["BossDomain/Scripts/Runtime/BossDomainTransitionFX.cs", "Chuyển cảnh", "URP Gaussian DepthOfField Blur + Chromatic + LensDistortion + BossDomainWarpOverlay.shader."],
            ["BossDomain/Scripts/Runtime/AuditionBeatSynth.cs", "Audition", "Tự sinh nhạc điện tử 124 BPM & toàn bộ SFX bằng PCM 44,1 kHz (0 phụ thuộc MP3 ngoài)."],
            ["BossDomain/Scripts/Runtime/AuditionMinigameController.cs", "Audition", "Logic Audition 15s (↑↓←→/WASD + SPACE, Chance Reverse, >3 lỗi thua, ≤3 lỗi thắng)."],
            ["BossDomain/Scripts/Runtime/BossDomainController.cs", "Điều phối", "Chặn lượt Boss khi HP ≤ 50%, nạp Additive Nhà máy, trừ 50% HP, nút DEMO AUDITION [F8]."],
            ["BossDomain/Editor/FactoryDomainBuilder.cs", "Editor Tool", "Tự động dựng FactoryAuditionDomain.unity chuẩn URP (chuyển 37 material, 0 pink shader)."],
            ["GundamLobby/ARCombat/.../StoryArenaHost.cs", "Chiến dịch", "Quản lý 30 Level (6 Map × 5 Level) + 6 ải 08 CHALLENGE (CH-1 → CH-6 Final Boss)."],
        ],
        [6.1, 2.1, 7.8],
        left_cols=(0, 2),
    )

    # =========================================================================
    # CHUONG 6: EXPERIMENTAL BENCHMARK & VERIFICATION
    # =========================================================================
    add_heading_1(doc, "CHƯƠNG 6. KẾT QUẢ THỰC NGHIỆM, ĐỐI CHỨNG & KIỂM ĐỊNH LIVE")
    add_heading_2(doc, "6.1. Đối chứng định lượng 4 chính sách Bot AI (Level 1 → Boss Level 30)")
    add_body(
        doc,
        "Để chứng minh giá trị khoa học của Deep RL so với luật cũ và thuật toán tham lam, cả 4 chính sách được đánh giá công bằng trên cùng 4 nhóm người chơi giả lập ở 5 mốc cấp độ đại diện (Level 1, 10, 15, 20, 30):",
    )

    pretty_names = {
        "RuleBasedModulo": "Rule-Based Modulo (Bot cũ)",
        "HeuristicGreedy": "Heuristic Greedy (Tham lam 1 bước)",
        "PPO_GRU": "PPO + Unrolled GRU (ONNX · Chính)",
        "Expectimax_AlphaZero": "Expectimax-AlphaZero (MCTS)",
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
        ["Chính sách Bot", "Lv.1", "Lv.10", "Lv.15", "Lv.20", "Boss Lv.30", "Phá Guard", "Thủ Ult", "Avg DMG"],
        bench_rows,
        [4.2, 1.2, 1.3, 1.3, 1.3, 1.6, 1.7, 1.7, 1.7],
        highlight_row=2,
        left_cols=(0,),
        keep_together=True,
    )
    add_figure(doc, figs["bench"], "Hình 6.1: So sánh đường cong tăng tiến sức mạnh (Level 1 → 30) và năng lực phản đòn chiến thuật tại Boss Level 30.")

    add_heading_2(doc, "6.2. Các chỉ số kiểm định trực tiếp trên Unity 6000.5.8f1")
    add_bullet(doc, "Vượt trội Bot cũ +41,3 điểm phần trăm & Khắc phục hoàn toàn điểm yếu Greedy: ", "PPO + GRU tiến hóa mượt hình chữ S từ 0,0% (Lv.1) → 5,0% (Lv.10) → 20,0% (Lv.15) → 47,5% (Lv.20) → 53,8% (Boss Lv.30). Đặc biệt khi đối mặt Ultimate 360 DMG, Greedy bị thiển cận 1 bước nên bật khiên 0,0%, trong khi PPO+GRU chủ động thủ 57,1% và AlphaZero thủ 43,1%.")
    add_bullet(doc, "Hiệu năng suy luận Unity Sentis 2.6.1 sạch bộ nhớ: ", "Độ trễ đo thực tế trong Unity Editor đạt 4,85 ms/lượt cho PPO+GRU (~1,05 ms trên ORT CPU) và 1,44 ms/mô phỏng cho AlphaZero; vượt qua 20/20 chu kỳ khởi tạo và giải phóng Worker/Tensor (Upload() + IDisposable) không rò rỉ bộ nhớ.")
    add_bullet(doc, "Kiểm định Chế độ 08 CHALLENGE & Nhà máy URP: ", "Biên dịch sạch 0 Error; FactoryAuditionDomain.unity đạt 0 Missing Script, 0 Pink Shader (37 material chuyển đổi URP thành công), 9 đèn chiếu sáng; shader GundamBoss/DomainWarpOverlay biên dịch hỗ trợ 100%; bộ tổng hợp AuditionBeatSynth sinh chuẩn vòng lặp 124 BPM (7,741 giây · 341.420 mẫu).")

    # =========================================================================
    # CHUONG 7: DEFENSE PRESENTATION SCRIPT & Q&A
    # =========================================================================
    add_heading_1(doc, "CHƯƠNG 7. KỊCH BẢN TRÌNH BÀY 3 PHÚT & CÂU HỎI PHẢN BIỆN")
    add_heading_2(doc, "7.1. Luồng thuyết trình & Demo trực tiếp trước Hội đồng (3 phút)")
    add_styled_table(
        doc,
        ["Mốc thời gian", "Nội dung trình bày / Thao tác Demo trực tiếp trên Unity"],
        [
            ["0:00 – 0:35", "Nêu hạn chế Bot chia dư cũ → Giới thiệu kiến trúc 1 tệp ONNX (247,6 KB) + Mô hình tiến hóa 4 tầng (Stat → τ(L) & Mask → α(L) GRU & DDA → Boss Phase 2)."],
            ["0:35 – 1:15", "Chiếu Bảng đối chứng 4 mô hình (Hình 6.1): nhấn mạnh PPO+GRU thắng 53,8% (Bot cũ 12,5%) và chủ động thủ trước Ultimate 57,1% so với Greedy 0,0%."],
            ["1:15 – 2:00", "Live Demo 1: Mở Battle → chọn 08 CHALLENGE → CH-6 ORBITAL FRONTIER · FINAL BOSS. Bật AI HUD [B/F3] cho Hội đồng xem xác suất 6 hành động, τ=0,15, α=1,00 và đổi nóng PPO+GRU ↔ AlphaZero."],
            ["2:00 – 3:00", "Live Demo 2: Bấm nút DEMO AUDITION [F8] trình diễn trực tiếp hiệu ứng chuyển cảnh Blur URP → Nhà máy đêm URP → Chơi 15s Audition (↑↓←→ + SPACE) → Trừ 50% HP → Quay về Vũ trụ nguyên vẹn."],
        ],
        [2.8, 13.2],
        left_cols=(0, 1),
        keep_together=True,
    )

    add_heading_2(doc, "7.2. 6 Câu hỏi Phản biện trọng tâm & Gợi ý trả lời ngắn gọn")
    qas = [
        ("Câu 1: Làm sao chứng minh Bot thực sự thông minh hơn chứ không chỉ tăng máu và sát thương?",
         "Đồ án tách bạch 4 tầng tiến hóa và chứng minh bằng thực nghiệm đối chứng: ở cùng chỉ số Boss Lv.30, Bot cũ chỉ thắng 12,5%, Greedy thắng 51,2% nhưng phòng thủ trước Ultimate bằng 0,0%, còn PPO+GRU thắng 53,8% nhờ tự biết dựng khiên 57,1%, phá Guard 36,8% và nhử trễ nhịp 75,1% trúng — đồng thời có thể xem trực tiếp xác suất ra quyết định trên AI HUD [B/F3]."),
        ("Câu 2: Chỉ dùng 1 tệp GundamBotPolicy.onnx thì cơ chế nào tạo ra 30 cấp độ sức mạnh khác nhau?",
         "Nhờ 3 kỹ thuật đồng bộ: (1) Đưa trực tiếp biến độ khó chuẩn hóa Level/30 vào state[32] lúc huấn luyện Curriculum; (2) Mở khóa dần từ 2 lên 6 hành động bằng Action Masking kết hợp giảm nhiệt độ Boltzmann τ(L) từ 2,00 xuống 0,15; và (3) Mở dần cổng đọc vị GRU α(L) từ 0,0 lên 1,0 kèm cơ chế DDA."),
        ("Câu 3: Vì sao phải cài đặt UnrolledGRUCell thay vì dùng lớp nn.GRU có sẵn của PyTorch?",
         "Vì lịch sử người chơi có độ dài cố định T = 6 lượt, việc trải phẳng 6 bước GRU bằng thuần MatMul/Add/Sigmoid/Tanh cho kết quả tương đương toán học 100% với nn.GRU (sai số chỉ 1,91e-06) nhưng loại bỏ hoàn toàn lỗi không tương thích toán tử hồi quy khi nhập ONNX vào Unity Sentis 2.6.1."),
        ("Câu 4: Khi Boss kéo người chơi sang Nhà máy chơi Audition thì trạng thái trận đấu ngoài Vũ trụ có bị mất không?",
         "Không. Hệ thống nạp FactoryAuditionDomain.unity ở chế độ LoadSceneMode.Additive tại tọa độ cô lập (y = −200) và chỉ tạm ẩn khung nền Orbital Frontier đúng tại đỉnh hiệu ứng Blur/Flash. Toàn bộ HP, Armor, Burst, thứ tự lượt và ONNX Worker được bảo toàn 100% trong RAM khi quay về."),
        ("Câu 5: Chuyển cảnh Blur và nhạc nền Audition 124 BPM có gây giật lag hoặc lỗi bản quyền âm thanh không?",
         "Không. Hiệu ứng chuyển cảnh sử dụng chính URP Gaussian DepthOfField, ChromaticAberration và LensDistortion chạy mượt 60 FPS; nhạc nền 124 BPM cùng toàn bộ âm hiệu được tự tổng hợp bằng sóng PCM ngay trong C# (AuditionBeatSynth.cs), hoạt động 100% offline và hoàn toàn không phụ thuộc tệp MP3 có bản quyền."),
        ("Câu 6: Nếu người chơi không quen nhịp Audition và thua ở Nhà máy thì có bị xử ép chết ngay không?",
         "Hệ thống cho phép sai tối đa 3 lần trong 15 giây (chỉ thua khi chạm lỗi thứ 4). Khi thua, Boss chỉ trừ 50% lượng máu hiện tại (và kẹp sàn tối thiểu 1 HP trong BossDomainConfig) để người chơi vẫn còn cơ hội lật kèo kịch tính khi quay lại Vũ trụ; ngược lại thắng 15 giây sẽ chặt ngay 50% máu Boss."),
    ]
    for q, a in qas:
        add_callout(doc, q, a)

    os.makedirs(os.path.dirname(OUT_DOCX), exist_ok=True)
    doc.save(OUT_DOCX)
    print(f"[DOCX] Saved comprehensive Bot & Boss Word report -> {OUT_DOCX} ({os.path.getsize(OUT_DOCX) / 1024:.1f} KB)")


if __name__ == "__main__":
    build_docx()
