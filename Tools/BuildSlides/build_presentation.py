"""
Builds the executive 15-slide PowerPoint presentation (.pptx) for AR_Transformer_Gundam
following the Mecha Sci-Fi design system and verified assets in Presentation/SlideImages/.
"""
from __future__ import annotations

import os
import tempfile
from typing import List, Optional, Tuple

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
import numpy as np
from PIL import Image, ImageDraw
from pptx import Presentation
from pptx.dml.color import RGBColor
from pptx.enum.shapes import MSO_SHAPE
from pptx.enum.text import MSO_ANCHOR, PP_ALIGN
from pptx.util import Inches, Pt

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
IMG_DIR = os.path.join(PROJECT_ROOT, "Presentation", "SlideImages")
OUT_PPTX = os.path.join(PROJECT_ROOT, "Presentation", "AR_Transformer_Gundam_Presentation.pptx")
TMP_DIR = os.path.join(SCRIPT_DIR, "_rendered_assets")

# Color Palette (Mecha Sci-Fi — matched to in-game UI)
BG_NAVY = RGBColor(0x0A, 0x11, 0x1F)
BG_DARK = RGBColor(0x07, 0x0C, 0x17)
CARD_BG = RGBColor(0x11, 0x22, 0x38)
CARD_ALT = RGBColor(0x0E, 0x1B, 0x2E)
BORDER_DIM = RGBColor(0x28, 0x52, 0x70)
CYAN = RGBColor(0x38, 0xBD, 0xF8)
TEAL = RGBColor(0x06, 0xB6, 0xD4)
AMBER = RGBColor(0xF5, 0x9E, 0x0B)
ORANGE = RGBColor(0xF9, 0x73, 0x16)
GREEN = RGBColor(0x22, 0xC5, 0x5E)
PURPLE = RGBColor(0xA8, 0x55, 0xF7)
WHITE = RGBColor(0xF1, 0xF5, 0xF9)
MUTED = RGBColor(0x94, 0xA3, 0xB8)
TEXT_SOFT = RGBColor(0xCB, 0xD5, 0xE1)

FONT_TITLE = "Segoe UI"
FONT_BODY = "Segoe UI"

SLIDE_W = 13.333
SLIDE_H = 7.5


def img_path(name: str) -> str:
    return os.path.join(IMG_DIR, name)


def generate_dark_hand_gesture_chart() -> str:
    """Renders real confusion matrices from Gundam_HandGesture_Model_Standard.ipynb in pure dark Mecha theme."""
    from matplotlib.colors import LinearSegmentedColormap
    out = os.path.join(IMG_DIR, "Slide11_HandGesture_Dark.png")
    plt.style.use("dark_background")
    fig, (ax1, ax2) = plt.subplots(1, 2, figsize=(10.2, 4.35), dpi=180)
    fig.patch.set_facecolor("#0E1B2E")

    cmap_cyan = LinearSegmentedColormap.from_list("mecha_cyan", ["#0D1829", "#123C59", "#0EA5E9", "#38BDF8"])
    cmap_green = LinearSegmentedColormap.from_list("mecha_green", ["#0D1829", "#0F4035", "#16A34A", "#22C55E"])

    cm1 = np.array([[228, 1, 0, 0], [1, 235, 0, 0], [0, 2, 202, 0], [0, 0, 0, 50]])
    labels1 = ["Open", "Close", "Pointer", "OK"]
    cm2 = np.array([[222, 0, 0, 0], [0, 183, 0, 2], [0, 0, 189, 3], [2, 1, 0, 193]])
    labels2 = ["Stop", "CW", "CCW", "Move"]

    for ax, cm, labels, title, cmap in [
        (ax1, cm1, labels1, "Model 1: MLP Static — Acc 99.44% (8.9 KB)", cmap_cyan),
        (ax2, cm2, labels2, "Model 2: LSTM Dynamic — Acc 98.99% (54.5 KB)", cmap_green),
    ]:
        ax.set_facecolor("#0A111F")
        ax.imshow(cm, cmap=cmap, vmin=0, vmax=cm.max())
        ax.set_title(title, fontsize=11.5, fontweight="bold", color="#38BDF8" if ax is ax1 else "#22C55E", pad=10)
        ax.set_xticks(range(len(labels)))
        ax.set_yticks(range(len(labels)))
        ax.set_xticklabels(labels, fontsize=9.8, color="#F1F5F9")
        ax.set_yticklabels(labels, fontsize=9.8, color="#F1F5F9")
        ax.set_xlabel("Predicted", fontsize=9.8, color="#94A3B8", labelpad=5)
        ax.set_ylabel("Actual", fontsize=9.8, color="#94A3B8")
        thresh = cm.max() * 0.50
        for i in range(cm.shape[0]):
            for j in range(cm.shape[1]):
                val = cm[i, j]
                ax.text(
                    j, i, str(val),
                    ha="center", va="center",
                    fontsize=11,
                    fontweight="bold" if (i == j or val > 0) else "normal",
                    color="#07101C" if val > thresh else ("#F59E0B" if val > 0 else "#475569"),
                )
        for spine in ax.spines.values():
            spine.set_edgecolor("#285270")

    plt.tight_layout(pad=1.6)
    plt.savefig(out, facecolor=fig.get_facecolor())
    plt.close(fig)
    return out


def prepare_cropped_image(src_path: str, target_w_in: float, target_h_in: float, tag: str, trim_letterbox: bool = False, contain: bool = False) -> str:
    """Prepares a crisp, distortion-free image sized to exact target aspect ratio."""
    os.makedirs(TMP_DIR, exist_ok=True)
    im = Image.open(src_path).convert("RGB")

    if trim_letterbox:
        # Trim dark empty top/bottom letterbox bars (e.g. Slide04_KhoDo_Inventory.png)
        arr = np.asarray(im)
        row_max = arr.max(axis=(1, 2))
        non_empty = np.where(row_max > 25)[0]
        if len(non_empty) > 50:
            y0, y1 = int(non_empty[0]), int(non_empty[-1]) + 1
            im = im.crop((0, y0, im.width, y1))

    w, h = im.size
    target_ratio = target_w_in / max(0.01, target_h_in)
    src_ratio = w / max(1, h)

    if contain:
        # Letterbox gently on dark navy background so chart labels are NEVER clipped
        out_w = max(1200, int(target_w_in * 180))
        out_h = max(400, int(target_h_in * 180))
        canvas = Image.new("RGB", (out_w, out_h), (14, 27, 46))
        scale = min(out_w / w, out_h / h)
        nw, nh = max(1, int(w * scale)), max(1, int(h * scale))
        resized = im.resize((nw, nh), Image.Resampling.LANCZOS)
        canvas.paste(resized, ((out_w - nw) // 2, (out_h - nh) // 2))
        out_path = os.path.join(TMP_DIR, f"{tag}.png")
        canvas.save(out_path, "PNG")
        return out_path

    # Center-crop to exact target aspect ratio (zero stretching!)
    if src_ratio > target_ratio * 1.01:
        new_w = int(h * target_ratio)
        x0 = (w - new_w) // 2
        im = im.crop((x0, 0, x0 + new_w, h))
    elif src_ratio < target_ratio * 0.99:
        new_h = int(w / target_ratio)
        y0 = (h - new_h) // 2
        im = im.crop((0, y0, w, y0 + new_h))

    out_path = os.path.join(TMP_DIR, f"{tag}.png")
    im.save(out_path, "PNG")
    return out_path


def make_cover_hero_image(src_path: str, tag: str, dark_left: bool = True, overlay_alpha: int = 195) -> str:
    """Creates a full-bleed 16:9 hero backdrop with smooth dark gradient for crisp text contrast."""
    os.makedirs(TMP_DIR, exist_ok=True)
    im = Image.open(src_path).convert("RGBA")
    # Crop/resize to 1920x1080
    w, h = im.size
    tr = 16.0 / 9.0
    if w / h > tr:
        nw = int(h * tr)
        im = im.crop(((w - nw) // 2, 0, (w + nw) // 2, h))
    else:
        nh = int(w / tr)
        im = im.crop((0, (h - nh) // 2, w, (h + nh) // 2))
    im = im.resize((1920, 1080), Image.Resampling.LANCZOS)

    overlay = Image.new("RGBA", (1920, 1080), (0, 0, 0, 0))
    if dark_left:
        # Smooth left-to-right gradient: dense dark navy on left 52%, fading gently on right
        grad = np.zeros((1080, 1920, 4), dtype=np.uint8)
        xs = np.linspace(0.0, 1.0, 1920)
        alpha = np.where(xs < 0.42, 245.0, np.where(xs < 0.72, 245.0 - (xs - 0.42) / 0.30 * 175.0, 70.0))
        grad[:, :, 0] = 10
        grad[:, :, 1] = 17
        grad[:, :, 2] = 31
        grad[:, :, 3] = alpha.astype(np.uint8)[None, :]
        overlay = Image.fromarray(grad, mode="RGBA")
    else:
        overlay = Image.new("RGBA", (1920, 1080), (7, 13, 24, overlay_alpha))

    combined = Image.alpha_composite(im, overlay).convert("RGB")
    out_path = os.path.join(TMP_DIR, f"{tag}.png")
    combined.save(out_path, "PNG")
    return out_path


def set_bg(slide, color: RGBColor = BG_NAVY):
    fill = slide.background.fill
    fill.solid()
    fill.fore_color.rgb = color


def add_rect(slide, x: float, y: float, w: float, h: float, fill_color: Optional[RGBColor],
             border_color: Optional[RGBColor] = None, border_pt: float = 1.0, rounded: bool = False):
    shape_type = MSO_SHAPE.ROUNDED_RECTANGLE if rounded else MSO_SHAPE.RECTANGLE
    sh = slide.shapes.add_shape(shape_type, Inches(x), Inches(y), Inches(w), Inches(h))
    if rounded and hasattr(sh, "adjustments") and len(sh.adjustments) > 0:
        sh.adjustments[0] = 0.06
    if fill_color is not None:
        sh.fill.solid()
        sh.fill.fore_color.rgb = fill_color
    else:
        sh.fill.background()
    if border_color is not None:
        sh.line.color.rgb = border_color
        sh.line.width = Pt(border_pt)
    else:
        sh.line.fill.background()
    return sh


def add_text(slide, x: float, y: float, w: float, h: float, text: str,
             size: float = 15, color: RGBColor = WHITE, bold: bool = False,
             italic: bool = False, align=PP_ALIGN.LEFT, valign=MSO_ANCHOR.TOP,
             font_name: str = FONT_BODY, line_spacing: float = 1.15):
    tb = slide.shapes.add_textbox(Inches(x), Inches(y), Inches(w), Inches(h))
    tf = tb.text_frame
    tf.word_wrap = True
    tf.vertical_anchor = valign
    tf.margin_left = Inches(0.04)
    tf.margin_right = Inches(0.04)
    tf.margin_top = Inches(0.02)
    tf.margin_bottom = Inches(0.02)
    p = tf.paragraphs[0]
    p.alignment = align
    p.line_spacing = line_spacing
    run = p.add_run()
    run.text = text
    run.font.name = font_name
    run.font.size = Pt(size)
    run.font.bold = bold
    run.font.italic = italic
    run.font.color.rgb = color
    return tb


def add_bullets(slide, x: float, y: float, w: float, h: float,
                items: List[Tuple[str, str]], font_size: float = 13.5,
                accent_color: RGBColor = CYAN, text_color: RGBColor = TEXT_SOFT,
                space_after: float = 5.5, line_spacing: float = 1.14):
    """Adds clean styled bullet items with bold highlighted prefixes."""
    tb = slide.shapes.add_textbox(Inches(x), Inches(y), Inches(w), Inches(h))
    tf = tb.text_frame
    tf.word_wrap = True
    tf.margin_left = Inches(0.04)
    tf.margin_right = Inches(0.04)
    tf.margin_top = Inches(0.02)
    tf.margin_bottom = Inches(0.02)

    for idx, (head, body) in enumerate(items):
        p = tf.paragraphs[0] if idx == 0 else tf.add_paragraph()
        p.space_after = Pt(space_after)
        p.line_spacing = line_spacing

        r_dot = p.add_run()
        r_dot.text = "▸ "
        r_dot.font.name = FONT_BODY
        r_dot.font.size = Pt(font_size)
        r_dot.font.bold = True
        r_dot.font.color.rgb = accent_color

        if head:
            r_head = p.add_run()
            r_head.text = head
            r_head.font.name = FONT_BODY
            r_head.font.size = Pt(font_size)
            r_head.font.bold = True
            r_head.font.color.rgb = WHITE

        if body:
            r_body = p.add_run()
            r_body.text = body
            r_body.font.name = FONT_BODY
            r_body.font.size = Pt(font_size)
            r_body.font.color.rgb = text_color
    return tb


def add_card(slide, x: float, y: float, w: float, h: float,
             accent: RGBColor = CYAN, fill: RGBColor = CARD_BG,
             border: RGBColor = BORDER_DIM, top_stripe: bool = True, left_stripe: bool = False):
    card = add_rect(slide, x, y, w, h, fill, border, 1.2, rounded=True)
    if top_stripe:
        add_rect(slide, x + 0.08, y, min(w - 0.16, 1.8), 0.045, accent)
    if left_stripe:
        add_rect(slide, x, y + 0.08, 0.055, h - 0.16, accent)
    return card


def add_photo_frame(slide, x: float, y: float, w: float, h: float, image_file: str, tag: str,
                    caption: str = "", accent: RGBColor = BORDER_DIM, trim_letterbox: bool = False, contain: bool = False):
    """Places a framed, distortion-free screenshot/chart. For charts (contain=True), caption sits cleanly BELOW image so axes are never covered."""
    add_rect(slide, x - 0.02, y - 0.02, w + 0.04, h + 0.04, BG_DARK, accent, 1.25)
    cap_h = 0.28 if caption else 0.0
    img_h = (h - cap_h) if (contain and caption) else h
    cropped = prepare_cropped_image(image_file, w, img_h, tag, trim_letterbox=trim_letterbox, contain=contain)
    slide.shapes.add_picture(cropped, Inches(x), Inches(y), Inches(w), Inches(img_h))
    if caption:
        add_rect(slide, x, y + h - cap_h, w, cap_h, BG_DARK)
        add_rect(slide, x, y + h - cap_h, 0.05, cap_h, accent if accent != BORDER_DIM else CYAN)
        add_text(slide, x + 0.09, y + h - cap_h + 0.01, w - 0.14, cap_h - 0.02,
                 caption, size=10.2, color=WHITE, bold=False, valign=MSO_ANCHOR.MIDDLE)


def add_header(slide, slide_num: int, title: str, subtitle: str, section_tag: str = "AR_TRANSFORMER_GUNDAM"):
    """Consistent sleek Mecha HUD header & footer across all content slides."""
    set_bg(slide, BG_NAVY)
    add_rect(slide, 0, 0, SLIDE_W, 0.055, CYAN)
    add_rect(slide, 0.45, 0.24, 0.07, 0.72, CYAN)
    title_pt = 20.5 if len(title) > 50 else (22.0 if len(title) > 44 else 24.0)
    add_text(slide, 0.62, 0.20, 10.35, 0.42, title, size=title_pt, color=WHITE, bold=True, font_name=FONT_TITLE, valign=MSO_ANCHOR.MIDDLE)
    add_text(slide, 0.62, 0.63, 10.35, 0.30, subtitle, size=12.2, color=CYAN, italic=False)
    # Section pill top right
    pill_w = 2.05
    add_rect(slide, SLIDE_W - pill_w - 0.45, 0.24, pill_w, 0.34, CARD_BG, BORDER_DIM, 1.0, rounded=True)
    add_text(slide, SLIDE_W - pill_w - 0.45, 0.25, pill_w, 0.32, section_tag,
             size=9.5, color=CYAN, bold=True, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)
    # Divider line
    add_rect(slide, 0.45, 1.04, SLIDE_W - 0.90, 0.015, BORDER_DIM)

    # Subtle footer
    add_rect(slide, 0.45, SLIDE_H - 0.38, SLIDE_W - 0.90, 0.01, BORDER_DIM)
    add_text(slide, 0.45, SLIDE_H - 0.33, 6.5, 0.26,
             "AR_Transformer_Gundam  ·  Unity 6 · AR-Ready · Deep Learning ONNX",
             size=9.5, color=MUTED)
    add_text(slide, SLIDE_W - 1.55, SLIDE_H - 0.33, 1.10, 0.26,
             f"{slide_num:02d} / 15", size=10, color=CYAN, bold=True, align=PP_ALIGN.RIGHT)


def set_notes(slide, notes_text: str):
    notes_slide = slide.notes_slide
    tf = notes_slide.notes_text_frame
    tf.text = notes_text.strip()


def style_table_cell(cell, text: str, size: float = 11.5, color: RGBColor = WHITE,
                     bg: Optional[RGBColor] = None, bold: bool = False, align=PP_ALIGN.CENTER):
    if bg is not None:
        cell.fill.solid()
        cell.fill.fore_color.rgb = bg
    cell.vertical_anchor = MSO_ANCHOR.MIDDLE
    cell.margin_left = Inches(0.06)
    cell.margin_right = Inches(0.06)
    cell.margin_top = Inches(0.03)
    cell.margin_bottom = Inches(0.03)
    tf = cell.text_frame
    tf.word_wrap = True
    p = tf.paragraphs[0]
    p.alignment = align
    r = p.add_run()
    r.text = text
    r.font.name = FONT_BODY
    r.font.size = Pt(size)
    r.font.bold = bold
    r.font.color.rgb = color


def build_deck():
    os.makedirs(os.path.dirname(OUT_PPTX), exist_ok=True)
    dark_hand_chart = generate_dark_hand_gesture_chart()

    prs = Presentation()
    prs.slide_width = Inches(SLIDE_W)
    prs.slide_height = Inches(SLIDE_H)
    blank = prs.slide_layouts[6]

    # =========================================================================
    # SLIDE 1: TRANG BIA (HERO COVER)
    # =========================================================================
    s1 = prs.slides.add_slide(blank)
    set_bg(s1, BG_NAVY)
    cover_bg = make_cover_hero_image(img_path("Slide03_TrangChu_GocThap.png"), "s01_cover_bg", dark_left=True)
    s1.shapes.add_picture(cover_bg, Inches(0), Inches(0), Inches(SLIDE_W), Inches(SLIDE_H))

    add_rect(s1, 0, 0, SLIDE_W, 0.07, CYAN)
    add_rect(s1, 0.65, 0.80, 3.65, 0.36, CARD_BG, CYAN, 1.2, rounded=True)
    add_text(s1, 0.65, 0.81, 3.65, 0.34, "BÁO CÁO ĐỒ ÁN  ·  NĂM 2026",
             size=11, color=CYAN, bold=True, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)

    add_text(s1, 0.65, 1.38, 8.2, 0.74, "AR_TRANSFORMER_GUNDAM",
             size=33, color=WHITE, bold=True, font_name=FONT_TITLE)
    add_rect(s1, 0.65, 2.16, 2.3, 0.06, AMBER)
    add_text(s1, 0.65, 2.38, 6.9, 1.15,
             "Xây dựng Game Chiến đấu Gundam 3D đánh theo lượt đa chiến trường — Nền tảng AR-Ready & Tích hợp Deep Learning",
             size=18, color=TEXT_SOFT, line_spacing=1.28)

    # 4 Tech Pills (2x2 clean grid)
    pills = [
        ("Unity 6 · URP 17.5", CYAN),
        ("AR Foundation 6.5.1 (AR-Ready)", TEAL),
        ("Unity Inference Engine 2.6.1 (ONNX)", GREEN),
        ("PyTorch & MediaPipe Deep Learning", AMBER),
    ]
    for i, (lbl, col) in enumerate(pills):
        px = 0.65 + (i % 2) * 3.45
        py = 3.82 + (i // 2) * 0.56
        add_rect(s1, px, py, 3.25, 0.42, CARD_BG, col, 1.3, rounded=True)
        add_text(s1, px, py + 0.01, 3.25, 0.40, lbl, size=11.5, color=WHITE, bold=True,
                 align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)

    # Student / Advisor Card
    add_card(s1, 0.65, 5.25, 6.70, 1.55, accent=CYAN, fill=CARD_ALT, top_stripe=False, left_stripe=True)
    add_bullets(s1, 0.88, 5.38, 6.35, 1.32, [
        ("Sinh viên thực hiện: ", "[Điền Họ tên & MSSV]"),
        ("Giảng viên hướng dẫn: ", "[Điền Học vị + Họ tên GVHD]"),
        ("Khoa / Trường: ", "[Điền Tên Khoa · Trường Đại học]  ·  2026"),
    ], font_size=13.5, accent_color=CYAN, space_after=6.5)

    set_notes(s1, """[Thời lượng: 30 giây]
Kính chào quý Thầy Cô trong Hội đồng chấm đồ án. Hôm nay em xin phép trình bày đồ án AR_Transformer_Gundam — sản phẩm game chiến đấu Gundam 3D đánh theo lượt đa chiến trường, được xây dựng trên Unity 6 theo kiến trúc AR-Ready, đồng thời huấn luyện và tích hợp thực tế hai hệ thống Deep Learning: nhận diện cử chỉ bàn tay và Bot AI tiến hóa trí tuệ qua 30 cấp độ bản đồ. Phần trình bày gồm 15 slide trong khoảng 11 phút, tiếp theo là 4–5 phút demo trực tiếp.""")

    # =========================================================================
    # SLIDE 2: TONG QUAN TRO CHOI & PHAM VI DO AN
    # =========================================================================
    s2 = prs.slides.add_slide(blank)
    add_header(s2, 2, "TỔNG QUAN TRÒ CHƠI & PHẠM VI THỰC HIỆN",
               "Vòng lặp chơi hoàn chỉnh kết nối 10 chiến trường, 30 màn chơi & 2 hệ thống Deep Learning chạy thật",
               "01 · OVERVIEW")

    # 4-step flowchart across top
    steps = [
        ("01", "Sảnh chờ & Trang bị", "Xoay Gundam 360°, đổi skin, mua & lắp giáp/vũ khí", CYAN),
        ("02", "Chọn Chế độ / Map", "3 Chapter Story (6 map) · World Map 30 màn · 10 Arenas", TEAL),
        ("03", "Chiến đấu 3D + Né đòn", "Đánh theo lượt 1v1/1v3 + canh nhịp Space né đòn", AMBER),
        ("04", "Nhận thưởng & AI", "Cộng Credits/F-Core · Bot AI ONNX mạnh dần theo Level", GREEN),
    ]
    for i, (num, stitle, sdesc, col) in enumerate(steps):
        sx = 0.45 + i * 3.16
        add_card(s2, sx, 1.24, 2.94, 1.62, accent=col, top_stripe=True)
        add_rect(s2, sx + 0.16, 1.42, 0.50, 0.36, col, rounded=True)
        add_text(s2, sx + 0.16, 1.43, 0.50, 0.34, num, size=12, color=BG_DARK, bold=True,
                 align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)
        add_text(s2, sx + 0.74, 1.41, 2.10, 0.38, stitle, size=13.5, color=WHITE, bold=True, valign=MSO_ANCHOR.MIDDLE)
        add_text(s2, sx + 0.16, 1.90, 2.62, 0.85, sdesc, size=11.5, color=TEXT_SOFT, line_spacing=1.22)
        if i < 3:
            add_text(s2, sx + 2.94, 1.84, 0.22, 0.40, "➔", size=15, color=CYAN, bold=True, align=PP_ALIGN.CENTER)

    # Bottom 2 columns (50 / 50)
    add_card(s2, 0.45, 3.12, 6.08, 3.82, accent=CYAN, left_stripe=True, top_stripe=False)
    add_text(s2, 0.68, 3.26, 5.65, 0.38, "TRẢI NGHIỆM GAMEPLAY CỐT LÕI", size=15, color=CYAN, bold=True)
    add_bullets(s2, 0.68, 3.72, 5.65, 3.05, [
        ("Thể loại: ", "Game chiến thuật đánh theo lượt 3D (1v1 & 1v3), góc nhìn sau lưng Gundam kết hợp phản xạ né đòn thời gian thực."),
        ("Nhân vật & Tùy biến: ", "Điều khiển Unicorn Gundam & Strike Rouge Ootori, đầy đủ Kho đồ, Cửa hàng, Lắp trang bị tăng HP / ARM / ATK / SPD."),
        ("Quy mô nội dung lớn: ", "10 bản đồ 3D đa dạng, 3 Chapter Story (6 bản đồ thật) và Bản đồ Chiến dịch 2D gồm 30 màn chơi nối tiếp."),
    ], font_size=13.5, accent_color=CYAN, space_after=10)

    add_card(s2, 6.80, 3.12, 6.08, 3.82, accent=AMBER, left_stripe=True, top_stripe=False)
    add_text(s2, 7.03, 3.26, 5.65, 0.38, "CHỐT RÕ PHẠM VI ĐỒ ÁN (MINH BẠCH)", size=15, color=AMBER, bold=True)
    add_bullets(s2, 7.03, 3.72, 5.65, 3.05, [
        ("Ý nghĩa tên đề tài: ", "Chữ 'Transformer' chỉ phong cách Mecha chuyển đổi trạng thái vũ khí linh hoạt, không phải kiến trúc Transformer NLP."),
        ("Phạm vi AR (AR-Ready): ", "Cài sẵn AR Foundation 6.5.1 (ARCore/ARKit), XR Simulation, tách camera ngoài & cử chỉ tay Webcam (hiện demo trên PC, chưa build APK thực địa)."),
        ("Deep Learning chạy thật: ", "Cả nhận diện cử chỉ tay (99,44%) và Bot AI ONNX (PPO+GRU / AlphaZero) đều đã huấn luyện & chạy trực tiếp trong Unity 6."),
    ], font_size=13.5, accent_color=AMBER, space_after=10)

    set_notes(s2, """[Thời lượng: 50 giây]
Đồ án xây dựng vòng lặp game hoàn chỉnh gồm 4 bước: tùy biến Gundam trong Hangar 3D, chọn chế độ/chiến dịch, chiến đấu 3D đánh theo lượt kết hợp phản xạ né đòn, và nhận thưởng nâng cấp để đối đầu Bot AI ngày càng thông minh hơn.
Em chốt rõ 2 ý về phạm vi: chữ Transformer chỉ phong cách robot cơ khí biến hóa trạng thái chiến đấu chứ không phải Transformer NLP; phần AR ở mức AR-Ready (tích hợp sẵn AR Foundation, tách camera ngoài và nhận diện cử chỉ tay qua webcam, hiện trình diễn trên PC và chưa build APK kiểm thử thực địa). Điểm mạnh là cả hai hệ thống Deep Learning đều đã huấn luyện và chạy thực tế ngay trong game.""")

    # =========================================================================
    # SLIDE 3: MAN HINH TRANG CHU & SANH CHO HANGAR 3D
    # =========================================================================
    s3 = prs.slides.add_slide(blank)
    add_header(s3, 3, "MÀN HÌNH TRANG CHỦ & SẢNH CHỜ HANGAR 3D",
               "Trung tâm tương tác xoay mô hình Gundam 360° — Kết nối liền mạch 5 chế độ chơi",
               "02 · HOME LOBBY")

    add_photo_frame(s3, 0.45, 1.24, 7.35, 4.18, img_path("Slide03_TrangChu_SanhCho.png"), "s03_main",
                    caption="HomeLobby — Hangar 3D xoay 360° & bảng chỉ số Gundam")
    add_card(s3, 0.45, 5.58, 7.35, 1.36, accent=CYAN, left_stripe=True, top_stripe=False)
    add_text(s3, 0.68, 5.68, 6.95, 0.30, "TƯƠNG TÁC TRỰC QUAN TẠI SẢNH CHỜ HANGAR 3D", size=12.8, color=CYAN, bold=True)
    add_bullets(s3, 0.68, 6.00, 6.95, 0.88, [
        ("Xoay ngắm 360°: ", "Kéo chuột / chạm ngắm chi tiết cơ khí Gundam trong nhà chứa ánh sáng thực."),
        ("Điều hướng tức thì: ", "Chuyển nhanh Sảnh chờ · Chiến đấu · Kho đồ · Cửa hàng & ví Credits/Crystals."),
    ], font_size=11.5, space_after=4)

    add_photo_frame(s3, 8.05, 1.24, 4.83, 2.66, img_path("Slide03_TrangChu_GocThap.png"), "s03_low",
                    caption="Góc nhìn cận cảnh từ thấp — Hiệu ứng ánh sáng Hangar")

    add_card(s3, 8.05, 4.06, 4.83, 2.88, accent=AMBER)
    add_text(s3, 8.23, 4.16, 4.48, 0.30, "5 CHẾ ĐỘ TRONG MÀN CHIẾN ĐẤU (BATTLE)", size=12.5, color=AMBER, bold=True)
    modes = [
        ("01 CAMPAIGN", "3 Chapter · 6 bản đồ 3D thật (góc sau lưng)", CYAN),
        ("02 AI SKIRMISH", "Đấu nhanh 1v1 / 1v3 từ ghim hologram", ORANGE),
        ("03 WORLD MAP", "Bản đồ Chiến dịch 2D (6 vùng · 30 màn)", GREEN),
        ("04 TRAINING", "Sàn luyện tập Hangar / đổi phông nền", TEAL),
        ("05 ALL ARENAS", "Mở nhanh toàn bộ 10 môi trường 3D", PURPLE),
    ]
    for idx, (mname, mdesc, mcol) in enumerate(modes):
        my = 4.52 + idx * 0.46
        add_rect(s3, 8.23, my, 1.32, 0.35, BG_DARK, mcol, 1.1, rounded=True)
        add_text(s3, 8.23, my + 0.01, 1.32, 0.33, mname, size=9.2, color=mcol, bold=True,
                 align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)
        add_text(s3, 9.63, my + 0.01, 3.16, 0.35, mdesc, size=10.3, color=TEXT_SOFT, valign=MSO_ANCHOR.MIDDLE)

    set_notes(s3, """[Thời lượng: 45 giây]
Đây là giao diện Trang chủ HomeLobby khi vừa khởi động game. Gundam đứng ngay giữa nhà chứa Hangar 3D cho phép người chơi kéo xoay tự do 360 độ. Từ thanh điều hướng trên cùng có thể mở Kho đồ, Cửa hàng, Chọn Striker, hoặc vào màn Chiến đấu với bản đồ hologram 3D kết nối 2 chiều tới đủ 5 chế độ: Story Campaign 3 Chapter, Đấu nhanh AI Skirmish, Bản đồ Thế giới 30 màn, Sàn tập và trung tâm 10 bản đồ.""")

    # =========================================================================
    # SLIDE 4: CHON GUNDAM, KHO DO, TRANG BI & CUA HANG
    # =========================================================================
    s4 = prs.slides.add_slide(blank)
    add_header(s4, 4, "TÙY BIẾN GUNDAM, KHO ĐỒ, TRANG BỊ & CỬA HÀNG",
               "Nâng cấp ngoại hình, chỉ số chiến đấu và vật phẩm đồng bộ trực tiếp vào trận",
               "03 · PROGRESSION")

    add_photo_frame(s4, 0.45, 1.24, 6.08, 3.55, img_path("Slide04_ChonGundam_Striker.png"), "s04_striker",
                    caption="Chọn Đơn vị Gundam (Striker Roster) & xem bảng chỉ số chi tiết")
    add_photo_frame(s4, 6.80, 1.24, 6.08, 3.55, img_path("Slide04_KhoDo_Inventory.png"), "s04_inv",
                    caption="Kho đồ (Inventory), màu sơn skin & vật phẩm chuẩn bị xuất kích", trim_letterbox=True)

    cards_s4 = [
        ("CHỌN GUNDAM & SKIN", CYAN,
         "Chuyển đổi linh hoạt giữa Unicorn Gundam và Strike Rouge Ootori; đổi màu sơn skin trực tiếp đồng bộ ngay trên mô hình 3D khi vào trận."),
        ("KHO ĐỒ & LẮP TRANG BỊ", AMBER,
         "Quản lý vật phẩm hỗ trợ và lắp bộ phận giáp/vũ khí lên Gundam để tăng trực tiếp 4 chỉ số cốt lõi: HP, ARM (Giáp), ATK (Công), SPD (Tốc độ)."),
        ("CỬA HÀNG & KINH TẾ GAME", GREEN,
         "Chiến thắng ở các chế độ nhận thưởng Credits & F-Cores, tự động lưu tiến trình để mua trang bị mới và nâng cấp cấp độ đơn vị."),
    ]
    for i, (ctitle, ccol, cbody) in enumerate(cards_s4):
        cx = 0.45 + i * 4.21
        add_card(s4, cx, 5.02, 4.01, 1.92, accent=ccol)
        add_text(s4, cx + 0.18, 5.16, 3.65, 0.34, ctitle, size=13.5, color=ccol, bold=True)
        add_text(s4, cx + 0.18, 5.56, 3.65, 1.28, cbody, size=12, color=TEXT_SOFT, line_spacing=1.24)

    set_notes(s4, """[Thời lượng: 45 giây]
Hệ thống tùy biến nhân vật giúp trò chơi có chiều sâu gắn bó. Ảnh trái là màn hình Chọn Gundam và xem chi tiết chỉ số; ảnh phải là Kho đồ và quản lý skin, vật phẩm hỗ trợ. Tiền thưởng Credits và F-Core kiếm được sau mỗi chiến thắng dùng để mua sắm tại Cửa hàng, lắp trang bị tăng HP, Giáp, Công, Tốc độ và toàn bộ màu skin đều đồng bộ thẳng khi triển khai ra chiến trường 3D.""")

    # =========================================================================
    # SLIDE 5: LOI CHOI CHIEN DAU 3D & GOC NHIN SAU LUNG GUNDAM
    # =========================================================================
    s5 = prs.slides.add_slide(blank)
    add_header(s5, 5, "LỐI CHƠI CHIẾN ĐẤU 3D (1v1 & 1v3) + NÉ ĐÒN ĐÚNG NHỊP",
               "Góc nhìn sau lưng Gundam trực quan kết hợp 4 kỹ năng chiến thuật & phản xạ thời gian thực",
               "04 · COMBAT")

    photos_s5 = [
        ("Slide05_ChienDau_KiemAnhSang.png", "s05_1", "[1] Kiếm ánh sáng — Áp sát chém mục tiêu"),
        ("Slide05_ChienDau_BanSung.png", "s05_2", "[2] Súng năng lượng — Bắn pháo tầm xa"),
        ("Slide05_ChienDau_NeDon.png", "s05_3", "[Space] Né đòn đúng nhịp — Tránh 100% DMG"),
    ]
    for i, (fname, tag, cap) in enumerate(photos_s5):
        px = 0.45 + i * 4.21
        add_photo_frame(s5, px, 1.24, 4.01, 2.55, img_path(fname), tag, caption=cap)

    # Bottom Left: 4 Player Skills
    add_card(s5, 0.45, 4.02, 7.15, 2.92, accent=CYAN)
    add_text(s5, 0.65, 4.16, 6.75, 0.34, "LƯỢT NGƯỜI CHƠI — 4 HÀNH ĐỘNG CHIẾN THUẬT", size=14, color=CYAN, bold=True)
    skills = [
        ("[1] KIẾM ÁNH SÁNG", "100 DMG · +25% Ult · Không hồi chiêu", CYAN),
        ("[2] SÚNG NĂNG LƯỢNG", "180 DMG · +20% Ult · Hồi 2 lượt", TEAL),
        ("[3] PHÒNG THỦ (GUARD)", "Giảm 50% sát thương nhận vào cả pha địch", GREEN),
        ("[R] EARTH PRISON", "Tốn 100% Ult · 360 DMG toàn đội hình địch", AMBER),
    ]
    for i, (sk, sd, scol) in enumerate(skills):
        sx = 0.65 + (i % 2) * 3.45
        sy = 4.62 + (i // 2) * 1.08
        add_rect(s5, sx, sy, 3.25, 0.90, BG_DARK, scol, 1.15, rounded=True)
        add_text(s5, sx + 0.14, sy + 0.08, 3.00, 0.32, sk, size=12, color=scol, bold=True)
        add_text(s5, sx + 0.14, sy + 0.42, 3.00, 0.42, sd, size=11, color=TEXT_SOFT)

    # Bottom Right: Camera & Timed Dodge
    add_card(s5, 7.82, 4.02, 5.06, 2.92, accent=AMBER, left_stripe=True, top_stripe=False)
    add_text(s5, 8.05, 4.16, 4.65, 0.34, "GÓC NHÌN SAU LƯNG & PHẢN XẠ NÉ ĐÒN", size=13.8, color=AMBER, bold=True)
    add_bullets(s5, 8.05, 4.60, 4.65, 2.22, [
        ("Camera sau lưng Gundam: ", "Lệch nhẹ vai phải nhìn thẳng đội hình chữ V 3 địch; giữ chuột phải xoay 360°, cuộn zoom, bấm [F] về góc chuẩn."),
        ("Né đòn đúng nhịp [Space]: ", "Thanh cảnh báo vàng báo thời điểm né — bấm chuẩn tránh 100% sát thương & thưởng +15% Ultimate."),
        ("Dữ liệu nhịp né cho AI: ", "Hệ thống ghi nhận bấm sớm / đúng / muộn để Bot Deep Learning đọc vị ở màn cao."),
    ], font_size=12, accent_color=AMBER, space_after=7)

    set_notes(s5, """[Thời lượng: 55 giây]
Trong chiến đấu, toàn bộ 6 bản đồ lớn và các Chapter Story đều dùng góc nhìn sau lưng Gundam giúp quan sát rõ nhân vật lẫn đội hình địch phía trước, đồng thời cho phép xoay camera 360 độ tự do. Ở lượt của mình, người chơi có 4 lựa chọn gồm kiếm ánh sáng, súng năng lượng, khiên phòng thủ giảm một nửa sát thương và chiêu cuối. Đến lượt địch, người chơi canh thanh cảnh báo bấm Space đúng nhịp để né sạch sát thương và nạp nhanh Ultimate — dữ liệu nhịp né này cũng được chuyển trực tiếp cho Bot AI Deep Learning.""")

    # =========================================================================
    # SLIDE 6: CHIEU CUOI EARTH PRISON
    # =========================================================================
    s6 = prs.slides.add_slide(blank)
    add_header(s6, 6, "ĐIỂM NHẤN THỊ GIÁC: CHIÊU CUỐI EARTH PRISON",
               "Gundam kích hoạt phản lực bay lên không trung triển khai lồng năng lượng toàn đội hình",
               "05 · ULTIMATE")

    add_photo_frame(s6, 0.45, 1.24, 6.08, 3.72, img_path("Slide06_ChieuCuoi_BayCao.png"), "s06_fly",
                    caption="Giai đoạn 1: Phản lực đẩy Gundam bay cao khỏi mặt đất")
    add_photo_frame(s6, 6.80, 1.24, 6.08, 3.72, img_path("Slide06_ChieuCuoi_EarthPrison.png"), "s06_prison",
                    caption="Giai đoạn 2: Lồng năng lượng & sấm sét trùm toàn bộ đội hình địch")

    kpis_s6 = [
        ("100% ULTIMATE", "Tích lũy từ đòn đánh & né chuẩn [Space]", CYAN),
        ("5 NHỊP · 360 DMG AOE", "Gây sát thương liên hoàn lên toàn bộ địch trong 8 giây", AMBER),
        ("TƯƠNG TÁC VỚI BOT AI", "Ở màn cao, Bot ONNX chủ động bật TacticalGuard giảm 50%", GREEN),
    ]
    for i, (kval, kdesc, kcol) in enumerate(kpis_s6):
        kx = 0.45 + i * 4.21
        add_card(s6, kx, 5.20, 4.01, 1.74, accent=kcol)
        add_text(s6, kx + 0.18, 5.38, 3.65, 0.46, kval, size=18, color=kcol, bold=True)
        add_text(s6, kx + 0.18, 5.92, 3.65, 0.88, kdesc, size=12.5, color=TEXT_SOFT, line_spacing=1.22)

    set_notes(s6, """[Thời lượng: 40 giây]
Điểm nhấn thị giác nổi bật nhất trong trận là chiêu cuối Earth Prison. Khi đạt 100% Ultimate, Gundam kích hoạt động cơ phản lực bay vọt lên không trung như ảnh trái, sau đó tạo vòm năng lượng kèm tia sét đánh 5 nhịp liên hoàn gây tổng 360 sát thương lên toàn bộ đội hình địch. Đặc biệt, khi thanh năng lượng của người chơi đạt ngưỡng này ở các màn cao, Bot Deep Learning đã tự học cách dựng khiên phòng thủ chiến thuật để sống sót.""")

    # =========================================================================
    # SLIDE 7: BAN DO CHIEN DICH 2D (30 MAN) & 3 CHAPTER STORY
    # =========================================================================
    s7 = prs.slides.add_slide(blank)
    add_header(s7, 7, "HỆ THỐNG CHIẾN DỊCH: 3 CHAPTER STORY & 30 MÀN WORLD MAP",
               "Hành trình chinh phục liền mạch từ mặt đất, đáy biển đến núi lửa và ngoài quỹ đạo",
               "06 · CAMPAIGN")

    add_photo_frame(s7, 0.45, 1.24, 7.10, 4.25, img_path("Slide07_BanDoTheGioi_2D.png"), "s07_world",
                    caption="Bản đồ Thế giới 2D (World Map) — 6 chiến tuyến · 30 màn chơi · Zoom/Pan tự do")

    add_card(s7, 0.45, 5.64, 7.10, 1.30, accent=CYAN, left_stripe=True, top_stripe=False)
    add_bullets(s7, 0.68, 5.75, 6.70, 1.12, [
        ("Tiến trình 30 màn (World Map 2D): ", "6 khu vực × 5 màn, đội hình tăng dần 1v1 → 1v2 → 1v3 & Boss màn 05."),
        ("Lưu tiến độ tự động: ", "Hoàn thành mở khóa màn kế tiếp, hỗ trợ chơi lại (Retry) và đồng bộ Level sang Bot AI."),
    ], font_size=12, accent_color=CYAN, space_after=5)

    # Top-right: 2 regional maps
    add_photo_frame(s7, 7.78, 1.24, 2.45, 1.85, img_path("Slide07_BanDoVung_NuiLua.png"), "s07_reg1",
                    caption="Vùng Núi lửa (5 màn)")
    add_photo_frame(s7, 10.43, 1.24, 2.45, 1.85, img_path("Slide07_BanDoVung_VuTru.png"), "s07_reg2",
                    caption="Vùng Vũ trụ (5 màn)")

    # Bottom-right: 3-Chapter Story Table (6 real maps)
    add_card(s7, 7.78, 3.28, 5.10, 3.66, accent=AMBER)
    add_text(s7, 7.98, 3.42, 4.72, 0.34, "STORY CAMPAIGN — 3 CHAPTER / 6 BẢN ĐỒ THẬT", size=12.8, color=AMBER, bold=True)
    tbl_shape = s7.shapes.add_table(4, 3, Inches(7.96), Inches(3.86), Inches(4.74), Inches(2.85))
    tbl = tbl_shape.table
    tbl.columns[0].width = Inches(1.14)
    tbl.columns[1].width = Inches(1.80)
    tbl.columns[2].width = Inches(1.80)
    headers7 = ["Chapter", "Màn 01 (Ranged)", "Màn 02 (Melee)"]
    rows7 = [
        ["Chapter 1", "1-1 City Street", "1-2 Warehouse 09"],
        ["Chapter 2", "2-1 Desert Outpost", "2-2 Sunken Harbor"],
        ["Chapter 3", "3-1 Volcanic Caldera", "3-2 Orbital Frontier"],
    ]
    for c, htxt in enumerate(headers7):
        style_table_cell(tbl.cell(0, c), htxt, size=10.5, color=BG_DARK, bg=CYAN, bold=True)
    for r, rdata in enumerate(rows7, start=1):
        row_bg = BG_DARK if r % 2 == 1 else CARD_ALT
        for c, val in enumerate(rdata):
            style_table_cell(tbl.cell(r, c), val, size=10.5, color=AMBER if c == 0 else WHITE,
                             bg=row_bg, bold=(c == 0))

    set_notes(s7, """[Thời lượng: 50 giây]
Để tạo lộ trình chơi dài hơi, đồ án kết hợp song song hai hệ thống chiến dịch. Bên trái là Bản đồ Thế giới 2D gồm 6 khu vực × 5 màn tạo thành 30 cấp độ tăng dần cả số lượng địch lẫn trí tuệ Bot AI. Bên phải là hệ thống Story Campaign chia 3 Chapter với đủ 6 bản đồ 3D chính sử dụng góc nhìn sau lưng Gundam và tự động lưu tiến trình hoàn thành.""")

    # =========================================================================
    # SLIDE 8: CHIEN TRUONG 3D (1) — NUI LUA & NGOAI VU TRU
    # =========================================================================
    s8 = prs.slides.add_slide(blank)
    add_header(s8, 8, "CHIẾN TRƯỜNG NỔI BẬT (1): NÚI LỬA LAVA & NGOÀI VŨ TRỤ",
               "Hai bối cảnh khắc nghiệt với shader dòng chảy dung nham động và chiến đấu không trọng lực",
               "07 · ARENAS I")

    # Left: Volcano
    add_card(s8, 0.45, 1.24, 6.08, 5.70, accent=ORANGE)
    add_text(s8, 0.65, 1.36, 5.68, 0.36, "1. VOLCANIC CALDERA · EMBERFALL (NÚI LỬA LAVA)", size=14, color=ORANGE, bold=True)
    add_photo_frame(s8, 0.65, 1.78, 5.68, 2.15, img_path("Slide08_Map_NuiLua_Lava.png"), "s08_v1",
                    caption="Đảo đá basalt giữa hồ dung nham nóng chảy", accent=ORANGE)
    add_photo_frame(s8, 0.65, 4.04, 5.68, 1.48, img_path("Slide08_Map_NuiLua_ToanCanh.png"), "s08_v2",
                    caption="Toàn cảnh miệng núi lửa & bầu trời mây tro 360°", accent=BORDER_DIM)
    add_bullets(s8, 0.65, 5.62, 5.68, 1.22, [
        ("Shader dung nham advection: ", "Tạo dòng chảy nóng rực liên tục không lặp cứng."),
        ("Khí quyển 360°: ", "Khói bốc quanh mặt hồ lava, cột khói đỉnh núi và bầu trời tro."),
    ], font_size=11.5, accent_color=ORANGE, space_after=4)

    # Right: Orbital
    add_card(s8, 6.80, 1.24, 6.08, 5.70, accent=CYAN)
    add_text(s8, 7.00, 1.36, 5.68, 0.36, "2. ORBITAL FRONTIER · EARTHWARD (NGOÀI VŨ TRỤ)", size=14, color=CYAN, bold=True)
    add_photo_frame(s8, 7.00, 1.78, 5.68, 2.15, img_path("Slide08_Map_VuTru_Orbital.png"), "s08_o1",
                    caption="Chiến đấu không trọng lực hướng về Trái Đất tự xoay", accent=CYAN)
    add_photo_frame(s8, 7.00, 4.04, 5.68, 1.48, img_path("Slide08_Map_VuTru_ToanCanh.png"), "s08_o2",
                    caption="Hạm đội tàu chiến, tiểu hành tinh & thiên thạch bay lướt", accent=BORDER_DIM)
    add_bullets(s8, 7.00, 5.62, 5.68, 1.22, [
        ("Không trọng lực + freeOrbit 360°: ", "Bỏ mặt đất, cho phép xoay camera cả dưới đội hình."),
        ("Vũ trụ sống động: ", "Trái Đất ảnh NASA tự xoay, hành tinh, tàu chiến & thiên thạch phát sáng."),
    ], font_size=11.5, accent_color=CYAN, space_after=4)

    set_notes(s8, """[Thời lượng: 50 giây]
Hai chiến trường ấn tượng nhất trong game là Núi lửa Volcanic Caldera và Ngoài vũ trụ Orbital Frontier. Ở Núi lửa, bề mặt dung nham chuyển động bằng shader advection trên nền đảo đá basalt cùng khói và mây tro 360 độ. Ở Ngoài vũ trụ, mặt đất được gỡ bỏ hoàn toàn để Gundam bay không trọng lực, camera mở chế độ freeOrbit xoay tự do cả trên lẫn dưới trước Trái Đất tự xoay, hạm đội tàu chiến và thiên thạch phát sáng.""")

    # =========================================================================
    # SLIDE 9: CHIEN TRUONG 3D (2) — DAY BIEN & SA MAC
    # =========================================================================
    s9 = prs.slides.add_slide(blank)
    add_header(s9, 9, "CHIẾN TRƯỜNG NỔI BẬT (2): ĐÁY BIỂN & TIỀN ĐỒN SA MẠC",
               "Tương phản mạnh giữa quang học đại dương sâu 42 m và hẻm núi đá sa thạch khô cằn",
               "08 · ARENAS II")

    # Left: Sunken Harbor
    add_card(s9, 0.45, 1.24, 6.08, 5.70, accent=TEAL)
    add_text(s9, 0.65, 1.36, 5.68, 0.36, "3. SUNKEN HARBOR · THALASSA (ĐÁY BIỂN SÂU 42 m)", size=14, color=TEAL, bold=True)
    add_photo_frame(s9, 0.65, 1.78, 5.68, 2.15, img_path("Slide09_Map_DayBien_Harbor.png"), "s09_h1",
                    caption="Cảng công nghiệp bị nhấn chìm cùng cần cẩu & rong biển", accent=TEAL)
    add_photo_frame(s9, 0.65, 4.04, 5.68, 1.48, img_path("Slide09_Map_DayBien_MatNuoc.png"), "s09_h2",
                    caption="Góc nhìn ngước lên mặt sóng xuyên sáng phía trên đầu", accent=BORDER_DIM)
    add_bullets(s9, 0.65, 5.62, 5.68, 1.22, [
        ("URP Renderer riêng (Index 1): ", "Mô phỏng hấp thụ quang học RGB dưới nước & mặt sóng."),
        ("Sinh thái & Vật lý: ", "Đàn cá bơi, rong đung đưa và cát bụi bùng lên khi Gundam tiếp đất."),
    ], font_size=11.5, accent_color=TEAL, space_after=4)

    # Right: Desert Outpost
    add_card(s9, 6.80, 1.24, 6.08, 5.70, accent=AMBER)
    add_text(s9, 7.00, 1.36, 5.68, 0.36, "4. DESERT OUTPOST · RED CANYON (SA MẠC)", size=14, color=AMBER, bold=True)
    add_photo_frame(s9, 7.00, 1.78, 5.68, 2.15, img_path("Slide09_Map_SaMac_Desert.png"), "s09_d1",
                    caption="Tiền đồn hoang mạc với công trình gỗ–tôn & bụi gió", accent=AMBER)
    add_photo_frame(s9, 7.00, 4.04, 5.68, 1.48, img_path("Slide09_Map_SaMac_VachNui.png"), "s09_d2",
                    caption="Hẻm núi đá sa thạch & ánh nắng gắt khô cằn", accent=BORDER_DIM)
    add_bullets(s9, 7.00, 5.62, 5.68, 1.22, [
        ("Kiến trúc tiền đồn: ", "Khu dân cư sa mạc, xương rồng, bụi cỏ khô và vách núi sa thạch."),
        ("Hiệu ứng gió cát: ", "Lớp bụi cát thổi sát mặt đường tạo sắc thái đối lập rõ rệt."),
    ], font_size=11.5, accent_color=AMBER, space_after=4)

    set_notes(s9, """[Thời lượng: 45 giây]
Hai chiến trường tiếp theo mang hai tông thị giác trái ngược nhau. Sunken Harbor đặt trận đấu ở độ sâu 42 mét dưới đáy biển, áp dụng một URP Renderer riêng để mô phỏng quang học nước và nhìn xuyên lên mặt sóng, kết hợp đàn cá, rong đung đưa và cát bùng khi tiếp đất. Ngược lại, Desert Outpost tái hiện tiền đồn giữa hẻm núi đá sa thạch nắng gắt và bụi gió thổi sát mặt đất.""")

    # =========================================================================
    # SLIDE 10: CAC CHIEN TRUONG DO THI & SCI-FI (TONG 10 BAN DO)
    # =========================================================================
    s10 = prs.slides.add_slide(blank)
    add_header(s10, 10, "CÁC CHIẾN TRƯỜNG ĐÔ THỊ & SCI-FI (TỔNG 10 MÔI TRƯỜNG)",
               "Đa dạng bối cảnh từ đại lộ thành phố, nhà kho công nghiệp đến sàn luyện tập & đảo nghiên cứu",
               "09 · 10 ARENAS")

    grid10 = [
        ("Slide10_Map_ThanhPho_City.png", "s10_1", "5. CITY STREET · GUNDAM",
         "Đại lộ rộng 18 m kẹp giữa hai dãy cao ốc đô thị hiện đại.", CYAN),
        ("Slide10_Map_NhaKho_Warehouse.png", "s10_2", "6. WAREHOUSE · SECTOR 09",
         "Kho công nghiệp Sci-Fi cao 18 m có cầu đi bộ & container.", AMBER),
        ("Slide10_Map_SanhHangar_MegaKit.png", "s10_3", "7–9. SCI-FI HANGAR · SPHERE CITY · SÀN TẬP",
         "3 đấu trường luyện tập cho phép đổi phông nền trực tiếp trong trận.", TEAL),
        ("Slide10_Map_DaoNghienCuu_Biogear.png", "s10_4", "10. BIOGEAR LAB (ĐẢO NGHIÊN CỨU)",
         "Bản đồ tham quan tự do giữa biển với tháp reactor & nhà vòm.", GREEN),
    ]
    for i, (fname, tag, title10, desc10, col) in enumerate(grid10):
        gx = 0.45 + (i % 2) * 6.35
        gy = 1.24 + (i // 2) * 2.94
        add_card(s10, gx, gy, 6.08, 2.74, accent=col, top_stripe=False)
        add_photo_frame(s10, gx + 0.12, gy + 0.12, 5.84, 1.92, img_path(fname), tag, accent=col)
        add_text(s10, gx + 0.16, gy + 2.10, 5.76, 0.28, title10, size=12.5, color=col, bold=True)
        add_text(s10, gx + 0.16, gy + 2.38, 5.76, 0.30, desc10, size=11, color=TEXT_SOFT)

    set_notes(s10, """[Thời lượng: 40 giây]
Hoàn thiện đủ 10 môi trường 3D là 6 bối cảnh đô thị và khoa học viễn tưởng: Đại lộ Thành phố, Nhà kho Sector 09 có cầu đi bộ trên cao, bộ 3 sàn luyện tập Sci-Fi Hangar, Sphere City và Sàn tập có thể đổi phông nền trực tiếp, cùng Đảo nghiên cứu Biogear Lab.""")

    # =========================================================================
    # SLIDE 11: DEEP LEARNING (1) — NHAN DIEN CU CHI BAN TAY
    # =========================================================================
    s11 = prs.slides.add_slide(blank)
    add_header(s11, 11, "DEEP LEARNING (1): NHẬN DIỆN CỬ CHỈ BÀN TAY",
               "Điều khiển kỹ năng & góc nhìn Gundam không chạm phục vụ Webcam & chế độ AR",
               "10 · AI GESTURE")

    # Top: Real Dark-Theme Dual Confusion Matrix Chart (full width clean banner)
    add_photo_frame(s11, 0.45, 1.22, 8.15, 3.35, dark_hand_chart, "s11_chart",
                    caption="Ma trận nhầm lẫn thực nghiệm tập Test — Model 1 MLP (99,44%) & Model 2 LSTM (98,99%)",
                    accent=CYAN, contain=True)

    # Top-Right: Pipeline + Model Spec Table
    add_card(s11, 8.82, 1.22, 4.06, 3.35, accent=GREEN)
    add_text(s11, 9.00, 1.34, 3.72, 0.34, "QUY TRÌNH & HIỆU NĂNG TFLITE", size=13, color=GREEN, bold=True)
    add_rect(s11, 9.00, 1.74, 3.70, 0.50, BG_DARK, CYAN, 1.0, rounded=True)
    add_text(s11, 9.00, 1.75, 3.70, 0.48, "Webcam ➔ MediaPipe (21 khớp)\n➔ Chuẩn hóa ➔ MLP / LSTM",
             size=10.2, color=WHITE, bold=True, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)

    t11_sh = s11.shapes.add_table(3, 4, Inches(9.00), Inches(2.38), Inches(3.70), Inches(1.48))
    t11 = t11_sh.table
    t11.columns[0].width = Inches(1.12)
    t11.columns[1].width = Inches(0.92)
    t11.columns[2].width = Inches(0.84)
    t11.columns[3].width = Inches(0.82)
    for c, htxt in enumerate(["Model", "Test Acc", "Size", "Latency"]):
        style_table_cell(t11.cell(0, c), htxt, size=9.8, color=BG_DARK, bg=GREEN, bold=True)
    for r, row in enumerate([
        ["MLP (Tĩnh)", "99,44%", "8,9 KB", "0,03 ms"],
        ["LSTM (16f)", "98,99%", "54,5 KB", "0,08 ms"],
    ], start=1):
        bg = BG_DARK if r == 1 else CARD_ALT
        for c, val in enumerate(row):
            style_table_cell(t11.cell(r, c), val, size=10.2, color=GREEN if c == 1 else WHITE,
                             bg=bg, bold=(c in (0, 1)))

    add_text(s11, 9.00, 3.96, 3.70, 0.52,
             "Huấn luyện ~10.000 mẫu tọa độ khớp tay · Xuất sẵn TFLite & PyTorch (.pt) trong notebook chuẩn.",
             size=10.2, color=MUTED, line_spacing=1.18)

    # Bottom: 6-Gesture Control Mapping Strip
    add_card(s11, 0.45, 4.78, 12.43, 2.16, accent=CYAN)
    add_text(s11, 0.65, 4.90, 12.0, 0.34, "ÁNH XẠ 6 CỬ CHỈ BÀN TAY VÀO ĐIỀU KHIỂN GUNDAM", size=13.5, color=CYAN, bold=True)
    gestures = [
        ("XÒE TAY (Open)", "Chém kiếm ánh sáng [1]", CYAN),
        ("NẮM TAY (Close)", "Bật khiên Phòng thủ [3]", GREEN),
        ("CHỈ NGÓN (Pointer)", "Bắn Súng năng lượng [2]", TEAL),
        ("KÝ HIỆU OK", "Tung Chiêu cuối [R]", AMBER),
        ("XOAY NGÓN (CW/CCW)", "Xoay Camera 360°", PURPLE),
        ("VẪY NHANH (Move)", "Né đòn đúng nhịp [Space]", ORANGE),
    ]
    for i, (gname, gact, gcol) in enumerate(gestures):
        gx = 0.65 + (i % 3) * 4.08
        gy = 5.34 + (i // 3) * 0.74
        add_rect(s11, gx, gy, 3.88, 0.62, BG_DARK, gcol, 1.1, rounded=True)
        add_text(s11, gx + 0.14, gy + 0.05, 3.60, 0.26, gname, size=11, color=gcol, bold=True)
        add_text(s11, gx + 0.14, gy + 0.32, 3.60, 0.26, "➔  " + gact, size=10.8, color=WHITE)

    set_notes(s11, """[Thời lượng: 55 giây]
Ứng dụng Deep Learning thứ nhất là nhận diện cử chỉ bàn tay cho điều khiển không chạm. Hệ thống dùng MediaPipe trích 21 tọa độ khớp tay chuẩn hóa rồi đưa vào hai mạng học sâu siêu nhẹ xuất định dạng TFLite: mạng MLP cho 4 cử chỉ tĩnh đạt 99,44% chỉ nặng 8,9 KB và mạng LSTM theo dõi chuỗi 16 khung hình cho 4 chuyển động động đạt 98,99% nặng 54,5 KB, phản hồi dưới 0,1 mili-giây. Nhờ biểu diễn bằng tọa độ khớp tay nên bất biến với ánh sáng và nền phòng, ánh xạ thẳng vào 6 thao tác chiến đấu và xoay camera.""")

    # =========================================================================
    # SLIDE 12: DEEP LEARNING (2) — BOT AI ONNX QUA 30 LEVEL (SLIDE TRONG TAM)
    # =========================================================================
    s12 = prs.slides.add_slide(blank)
    add_header(s12, 12, "DEEP LEARNING (2): BOT AI MẠNH DẦN QUA 30 LEVEL (ONNX LIVE)",
               "Thay Bot quy tắc cố định bằng PPO + GRU & AlphaZero chạy offline trên Unity Inference Engine 2.6.1",
               "11 · DEEP BOT AI")

    # Top: Both REAL benchmark charts side by side
    add_photo_frame(s12, 0.45, 1.20, 6.08, 3.12, img_path("Slide12_BotAI_WinRate_4Models.png"), "s12_wr",
                    caption="Đối chứng tỷ lệ thắng 4 chính sách Bot từ Level 1 → 30", accent=CYAN, contain=True)
    add_photo_frame(s12, 6.80, 1.20, 6.08, 3.12, img_path("Slide12_BotAI_Tactical_Lv30.png"), "s12_tc",
                    caption="Tỷ lệ Phá Guard & Phòng thủ trước EarthPrison tại Boss Level 30", accent=AMBER, contain=True)

    # Bottom Left: Architecture + Progressive Mechanism
    add_card(s12, 0.45, 4.48, 5.45, 2.48, accent=CYAN, left_stripe=True, top_stripe=False)
    add_text(s12, 0.68, 4.58, 5.05, 0.30, "KIẾN TRÚC CHẠY LIVE (GundamBotPolicy.onnx · 247,6 KB)", size=12, color=CYAN, bold=True)
    add_bullets(s12, 0.68, 4.92, 5.05, 1.98, [
        ("Đầu vào & Mạng: ", "state[32] + opp_history[6×6] + action_mask[6] qua PPO + Unrolled GRU (sai số ONNX 1,91e-06)."),
        ("6 hành động chiến thuật: ", "QuickStrike, HeavyCombo, GuardBreak, DelayedFeint (+0,36s), TacticalGuard (-50%), SquadOverdrive."),
        ("Mạnh dần 30 Level (1 file ONNX): ", "Mở chiêu theo vùng + giảm nhiệt độ τ(L): 2,0→0,15 + mở cổng GRU α(L): 0→1 + tự cân bằng DDA."),
    ], font_size=11.2, accent_color=CYAN, space_after=5)

    # Bottom Right: 4-Model Quantitative Table
    add_card(s12, 6.12, 4.48, 6.76, 2.48, accent=GREEN)
    add_text(s12, 6.30, 4.58, 6.40, 0.30, "KẾT QUẢ ĐỐI CHỨNG THỰC NGHIỆM (4 KIỂU NGƯỜI CHƠI)", size=12, color=GREEN, bold=True)
    t12_sh = s12.shapes.add_table(5, 6, Inches(6.28), Inches(4.94), Inches(6.44), Inches(1.88))
    t12 = t12_sh.table
    widths12 = [1.86, 0.72, 0.80, 0.86, 1.05, 1.15]
    for c, w in enumerate(widths12):
        t12.columns[c].width = Inches(w)
    for c, htxt in enumerate(["Chính sách Bot", "Lv.1", "Lv.15", "Lv.30", "Phá Guard", "Thủ EarthPrison"]):
        style_table_cell(t12.cell(0, c), htxt, size=9.6, color=BG_DARK, bg=CYAN, bold=True)
    rows12 = [
        ["Rule-Based Modulo (Cũ)", "0%", "0%", "12,5%", "0,0%", "0,0%"],
        ["Heuristic Greedy (1 bước)", "0%", "12,5%", "51,2%", "43,3%", "0,0%"],
        ["PPO + GRU (ONNX · Chính)", "0%", "20,0%", "53,8%", "36,8%", "57,1%"],
        ["Expectimax-AlphaZero", "0%", "16,7%", "45,8%", "34,1%", "43,1%"],
    ]
    for r, rdata in enumerate(rows12, start=1):
        is_best = (r == 3)
        bg = RGBColor(0x0D, 0x33, 0x3F) if is_best else (BG_DARK if r % 2 == 1 else CARD_ALT)
        for c, val in enumerate(rdata):
            col = GREEN if (is_best and c in (3, 5)) else (ORANGE if (r == 2 and c == 5) else (CYAN if is_best and c == 0 else WHITE))
            style_table_cell(t12.cell(r, c), val, size=9.8, color=col, bg=bg, bold=(is_best or c == 0),
                             align=PP_ALIGN.LEFT if c == 0 else PP_ALIGN.CENTER)

    set_notes(s12, """[Thời lượng: 70 giây — Slide trọng tâm]
Ứng dụng Deep Learning thứ hai là hệ thống Bot AI tiến hóa qua 30 cấp độ, đã huấn luyện xong, xuất ONNX và chạy trực tiếp offline trong Unity bằng Unity Inference Engine 2.6.1.
Bot cũ chỉ đánh chẵn/lẻ cố định, còn thuật toán tham lam Greedy bị thiển cận 1 bước nên không bao giờ chọn TacticalGuard (tỷ lệ 0,0%) và dễ bị Earth Prison quét sạch.
Mô hình PPO + Unrolled GRU đọc trạng thái 32 chiều cùng 6 lượt gần nhất của người chơi để chọn 1 trong 6 chiêu chiến thuật. Chỉ với 1 file ONNX 247,6 KB, Bot tự mạnh dần từ Level 1 đến 30 qua Action Masking, giảm nhiệt độ Boltzmann và mở dần cổng đọc vị GRU. Tại Boss Level 30, PPO+GRU đạt tỷ lệ thắng 53,8% (so với 12,5% của Bot cũ) và chủ động phòng thủ trước Earth Prison đạt 57,1%. Em đã gắn sẵn bảng AI HUD [B/F3] để đổi nóng cả 4 thuật toán ngay trong lúc demo.""")

    # =========================================================================
    # SLIDE 13: CONG NGHE, KIEN TRUC & KIEM THU TU DONG
    # =========================================================================
    s13 = prs.slides.add_slide(blank)
    add_header(s13, 13, "NỀN TẢNG CÔNG NGHỆ & KIỂM CHỨNG CHẤT LƯỢNG",
               "Tổng quan gọn nhẹ bộ công cụ kỹ thuật và quy trình kiểm thử tự động trong Unity 6",
               "12 · TECH STACK")

    tech_cards = [
        ("01 · ENGINE & ĐỒ HỌA", "Unity 6 (6000.5) + URP 17.5", CYAN, [
            ("Đồ họa tùy biến: ", "Shader dòng chảy dung nham, URP Renderer Index 1 cho quang học đáy biển 42 m, không gian vũ trụ không trọng lực."),
            ("15 Build Scenes liền mạch: ", "Chuyển cảnh 2 chiều giữa Sảnh chờ, 3 Chapter Story, World Map 2D và 10 chiến trường."),
        ]),
        ("02 · KIẾN TRÚC AR-READY", "AR Foundation 6.5.1 (ARCore / ARKit)", TEAL, [
            ("Tách camera điều khiển: ", "Hỗ trợ UseExternalCamera & XR Simulation để đặt đấu trường lên mặt phẳng thật không sửa logic chiến đấu."),
            ("Tương tác không chạm: ", "Sẵn sàng kết nối mô hình nhận diện 21 khớp tay MediaPipe vào thao tác điều khiển."),
        ]),
        ("03 · DEEP LEARNING OFFLINE", "Unity Inference Engine 2.6.1 (Sentis)", GREEN, [
            ("Huấn luyện & Xuất chuẩn: ", "Python (PyTorch / TensorFlow / MediaPipe) → xuất ONNX opset 15 chạy offline hoàn toàn trên CPU/GPU."),
            ("Cơ chế Fallback & 60 FPS: ", "Tự lùi về Rule-Based nếu thiếu file model; AlphaZero MCTS chia Coroutine 4 mô phỏng/frame."),
        ]),
        ("04 · KIỂM THỬ TỰ ĐỘNG", "Play Mode Verification & Tensor Leak Test", AMBER, [
            ("Kiểm tra cảnh & chiến đấu: ", "Tự động xác minh shader, collider, camera 360°, sát thương và chuyển cảnh qua 15 scene."),
            ("Kiểm chứng ONNX (0 Error): ", "BotAiVerification chạy 20 chu kỳ tạo/suy luận/hủy Worker & Tensor liên tục — 0 rò rỉ bộ nhớ."),
        ]),
    ]
    for i, (tag13, sub13, col, blts) in enumerate(tech_cards):
        tx = 0.45 + (i % 2) * 6.35
        ty = 1.24 + (i // 2) * 2.94
        add_card(s13, tx, ty, 6.08, 2.72, accent=col, left_stripe=True, top_stripe=False)
        add_text(s13, tx + 0.24, ty + 0.14, 5.65, 0.30, tag13, size=11, color=col, bold=True)
        add_text(s13, tx + 0.24, ty + 0.44, 5.65, 0.36, sub13, size=15.5, color=WHITE, bold=True)
        add_bullets(s13, tx + 0.24, ty + 0.90, 5.65, 1.72, blts, font_size=12, accent_color=col, space_after=7)

    set_notes(s13, """[Thời lượng: 45 giây]
Tóm tắt về nền tảng công nghệ: đồ án chạy trên Unity 6 và URP 17.5, tích hợp sẵn AR Foundation 6.5.1 ở mức AR-Ready. Hai mô hình Deep Learning huấn luyện trên Python được xuất sang chuẩn ONNX opset 15 và chạy offline trực tiếp trong Unity nhờ Unity Inference Engine 2.6.1 với cơ chế fallback an toàn. Dự án đi kèm bộ script Play Mode Verification tự động kiểm tra chuyển cảnh, va chạm, camera và xác nhận 0 lỗi rò rỉ bộ nhớ Tensor qua 20 chu kỳ.""")

    # =========================================================================
    # SLIDE 14: KICH BAN LIVE DEMO (3 PHAN DOAN COT LOI)
    # =========================================================================
    s14 = prs.slides.add_slide(blank)
    add_header(s14, 14, "TRÌNH DIỄN TRỰC TIẾP SẢN PHẨM (LIVE DEMO · 4–5 PHÚT)",
               "3 phân đoạn cốt lõi — Trực quan, liền mạch, có sẵn video dự phòng",
               "13 · LIVE DEMO")

    demo_cols = [
        ("01", "SẢNH CHỜ & STORY 6 MAP", "~1,5 PHÚT", CYAN, [
            ("HomeLobby 3D: ", "Xoay ngắm Gundam 360°, xem nhanh chọn Striker & Trang bị."),
            ("01 CAMPAIGN (3 Chapter): ", "Vào Chapter 2 (Sunken Harbor 42 m) cho thấy góc nhìn sau lưng Gundam."),
            ("Mở AI HUD [B/F3]: ", "Cho thấy model PPO+GRU ONNX đang chạy trực tiếp cho 3 RX-78-2."),
        ]),
        ("02", "NÚI LỬA · EARTH PRISON · AI LIVE", "~2,0 PHÚT", AMBER, [
            ("Volcanic Caldera (Lava): ", "Trình diễn Kiếm [1], Súng [2], Né [Space], Chiêu cuối Earth Prison [R]."),
            ("Đổi nóng Bot AI [B/F3]: ", "Kéo Level 1 → 30, đổi Modulo / Greedy / PPO+GRU xem xác suất 6 chiêu & V(s)."),
            ("World Map 2D ➔ Vũ trụ: ", "Nhảy sang Orbital Frontier xoay freeOrbit 360° ngắm Trái Đất."),
        ]),
        ("03", "DEEP LEARNING CỬ CHỈ TAY", "~1,0 PHÚT", GREEN, [
            ("Chạy Webcam trực tiếp: ", "Mở cửa sổ python app.py theo dõi 21 điểm khớp tay MediaPipe."),
            ("Cử chỉ tĩnh (99,44%): ", "Trình diễn Open, Close, Pointer, OK nhận diện tức thì (< 0,1 ms)."),
            ("Cử chỉ động (98,99%): ", "Trình diễn xoay ngón tay (CW/CCW) & vẫy tay điều khiển camera/né."),
        ]),
    ]
    for i, (num, dtitle, dtime, col, blts) in enumerate(demo_cols):
        dx = 0.45 + i * 4.21
        add_card(s14, dx, 1.24, 4.01, 4.78, accent=col)
        add_rect(s14, dx + 0.18, 1.44, 0.56, 0.46, col, rounded=True)
        add_text(s14, dx + 0.18, 1.45, 0.56, 0.44, num, size=16, color=BG_DARK, bold=True,
                 align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)
        add_text(s14, dx + 0.84, 1.42, 3.00, 0.30, dtitle, size=12.5, color=WHITE, bold=True)
        add_text(s14, dx + 0.84, 1.70, 3.00, 0.24, dtime, size=10.5, color=col, bold=True)
        add_rect(s14, dx + 0.18, 2.04, 3.65, 0.015, BORDER_DIM)
        add_bullets(s14, dx + 0.18, 2.20, 3.65, 3.68, blts, font_size=12.2, accent_color=col, space_after=10)

    # Bottom cheat sheet bar
    add_card(s14, 0.45, 6.14, 12.43, 0.80, accent=CYAN, fill=CARD_ALT, top_stripe=False, left_stripe=True)
    add_text(s14, 0.68, 6.22, 12.05, 0.30,
             "PHÍM TẮT DEMO:  [1] Kiếm · [2] Súng · [3] Guard · [Space] Né · [R] Earth Prison · [F2] Đầy Ult · [B / F3] AI HUD · [F] Reset Cam",
             size=10.8, color=CYAN, bold=True)
    add_text(s14, 0.68, 6.56, 12.05, 0.28,
             "Phương án dự phòng: Đã chuẩn bị sẵn clip quay màn hình Full HD đủ 3 phân đoạn phòng trường hợp máy chiếu / Unity Editor chậm.",
             size=10.5, color=MUTED)

    set_notes(s14, """[Thời lượng: 20 giây giới thiệu + 4 phút 30 giây Live Demo]
Sau đây em xin mời quý Thầy Cô xem phần demo trực tiếp gồm 3 điểm nhấn ngắn gọn:
(1) Sảnh chờ Hangar 3D và Story Campaign 6 bản đồ với góc nhìn sau lưng Gundam;
(2) Trận chiến trên bản đồ Núi lửa Lava với chiêu cuối Earth Prison, bật bảng AI HUD [B/F3] đổi nóng thuật toán Deep Learning ONNX và nhảy sang chiến trường Ngoài vũ trụ từ World Map 2D;
(3) Demo trực tiếp nhận diện cử chỉ bàn tay bằng mô hình MLP/LSTM qua webcam.""")

    # =========================================================================
    # SLIDE 15: KET LUAN, HAN CHE & HUONG PHAT TRIEN (Q&A)
    # =========================================================================
    s15 = prs.slides.add_slide(blank)
    set_bg(s15, BG_NAVY)
    end_bg = make_cover_hero_image(img_path("Slide08_Map_VuTru_ToanCanh.png"), "s15_end_bg", dark_left=False, overlay_alpha=205)
    s15.shapes.add_picture(end_bg, Inches(0), Inches(0), Inches(SLIDE_W), Inches(SLIDE_H))

    add_rect(s15, 0, 0, SLIDE_W, 0.06, CYAN)
    add_rect(s15, 0.45, 0.26, 0.07, 0.70, CYAN)
    add_text(s15, 0.62, 0.20, 11.5, 0.44, "KẾT LUẬN, HẠN CHẾ & HƯỚNG PHÁT TRIỂN", size=26, color=WHITE, bold=True)
    add_text(s15, 0.62, 0.65, 11.5, 0.30, "Tổng kết kết quả thực hiện & định hướng mở rộng tiếp theo", size=13, color=CYAN)

    # Left: Achievements
    add_card(s15, 0.45, 1.24, 6.08, 4.18, accent=GREEN, left_stripe=True, top_stripe=False)
    add_text(s15, 0.68, 1.40, 5.65, 0.36, "KẾT QUẢ ĐÃ HOÀN THIỆN", size=15.5, color=GREEN, bold=True)
    add_bullets(s15, 0.68, 1.88, 5.65, 3.40, [
        ("Game Gundam 3D trọn vẹn: ", "Sảnh chờ Hangar 3D, Trang bị, 10 bản đồ 3D, 3 Chapter Story (6 map góc sau lưng Gundam) & 30 màn World Map 2D."),
        ("Deep Learning Cử chỉ tay: ", "Huấn luyện & kiểm chứng MLP (99,44% · 8,9 KB) và LSTM (98,99% · 54,5 KB) chạy thực tế qua webcam."),
        ("Deep Learning Bot AI chạy Live ONNX: ", "Huấn luyện PPO+GRU & AlphaZero, tích hợp Unity Sentis 2.6.1 (53,8% win rate & 57,1% phòng thủ EarthPrison tại Boss Lv.30)."),
    ], font_size=13, accent_color=GREEN, space_after=10)

    # Right: Limitations & Future Work
    add_card(s15, 6.80, 1.24, 6.08, 4.18, accent=AMBER, left_stripe=True, top_stripe=False)
    add_text(s15, 7.03, 1.40, 5.65, 0.36, "HẠN CHẾ HIỆN TẠI & HƯỚNG PHÁT TRIỂN", size=15.5, color=AMBER, bold=True)
    add_bullets(s15, 7.03, 1.88, 5.65, 3.40, [
        ("Hạn chế hiện tại: ", "Chưa đóng gói APK kiểm thử thực địa trên điện thoại Android ARCore và chưa tối ưu hóa LOD/mesh sâu cho máy di động yếu."),
        ("Giai đoạn 1 — Tối ưu Mobile AR: ", "Áp dụng LOD Group, SRP Batcher, Lightmap baking đạt 60 FPS Android và nối trực tiếp cử chỉ tay từ camera điện thoại."),
        ("Giai đoạn 2 — Mở rộng Gameplay: ", "Phát triển đấu PvP trực tuyến và bổ sung thêm đơn vị Gundam cùng chế độ sự kiện theo mùa."),
    ], font_size=13, accent_color=AMBER, space_after=10)

    # Bottom Thank You / Q&A Banner
    add_card(s15, 0.45, 5.68, 12.43, 1.26, accent=CYAN, fill=CARD_BG)
    add_text(s15, 0.65, 5.80, 12.03, 0.50, "TRÂN TRỌNG CẢM ƠN QUÝ THẦY CÔ TRONG HỘI ĐỒNG!",
             size=22, color=WHITE, bold=True, align=PP_ALIGN.CENTER)
    add_text(s15, 0.65, 6.32, 12.03, 0.42, "HỎI & ĐÁP (Q&A)  ·  Rất mong nhận được ý kiến đóng góp từ quý Thầy Cô!",
             size=14, color=CYAN, bold=True, align=PP_ALIGN.CENTER)

    set_notes(s15, """[Thời lượng: 45 giây]
Tổng kết lại, đồ án AR_Transformer_Gundam đã hoàn thiện đồng bộ cả trải nghiệm game Gundam 3D đa môi trường với 10 chiến trường và 30 màn chơi, lẫn việc huấn luyện và tích hợp thực tế hai mô hình Deep Learning nhận diện cử chỉ tay và Bot AI ONNX chạy trực tiếp trong Unity. Hạn chế hiện tại là chưa build APK kiểm thử thực địa và tối ưu LOD chuyên sâu cho điện thoại cấu hình thấp — đây cũng là bước phát triển trực tiếp tiếp theo. Em xin trân trọng cảm ơn quý Thầy Cô và sẵn sàng trả lời câu hỏi của Hội đồng.""")

    prs.save(OUT_PPTX)
    print(f"[PPTX] Saved 15-slide presentation -> {OUT_PPTX} ({os.path.getsize(OUT_PPTX) / (1024*1024):.2f} MB)")


if __name__ == "__main__":
    build_deck()
