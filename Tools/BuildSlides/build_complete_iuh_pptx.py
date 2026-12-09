# -*- coding: utf-8 -*-
"""
Build the complete 20-Slide IUH Capstone Presentation from:
  Template Powerpoint v2 (ty le 16-9).pptx
Output:
  Presentation/AR_Transformer_Gundam_BaoVe_HoanChinh_IUH.pptx
Includes all 12 live 1920x1080 captured screens, 3D maps, Docker/Cloud architecture diagrams,
Deep Learning PPO+GRU Next-Move Skill Advisor + Bot AI charts, and full Speaker Notes!
"""
import os
from PIL import Image
from pptx import Presentation
from pptx.util import Inches, Pt
from pptx.dml.color import RGBColor
from pptx.enum.text import PP_ALIGN, MSO_ANCHOR
from pptx.enum.shapes import MSO_SHAPE

ROOT = r"D:\AR_Transformer_Gundam"
TPL_PATH = os.path.join(ROOT, "Template Powerpoint v2 (ty le 16-9).pptx")
CAP_DIR = os.path.join(ROOT, "Presentation", "CaptureScreens")
SLIDE_IMG_DIR = os.path.join(ROOT, "Presentation", "SlideImages")
FIG_DIR = os.path.join(ROOT, "Tools", "BuildSlides", "_report_figures")
ADV_FIG_DIR = os.path.join(ROOT, "Tools", "BuildSlides", "_advisor_docx_figures")
ADV_CHART_DIR = os.path.join(ROOT, "Tools", "SkillAdvisorAI", "Reports")
BOT_CHART_DIR = os.path.join(ROOT, "Tools", "BotAI", "Reports")
OUT_PATH = os.path.join(ROOT, "Presentation", "AR_Transformer_Gundam_BaoVe_HoanChinh_IUH.pptx")

# IUH Academic High-Contrast Palette
IUH_BLUE    = RGBColor(0x1B, 0x3C, 0x8B)
IUH_NAVY    = RGBColor(0x0E, 0x22, 0x52)
IUH_GOLD    = RGBColor(0xE8, 0x9B, 0x00)
IUH_GOLD_BG = RGBColor(0xFE, 0xF7, 0xE6)
IUH_SKY     = RGBColor(0x02, 0x84, 0xC7)
IUH_SKY_BG  = RGBColor(0xEC, 0xF6, 0xFC)
CARD_BG     = RGBColor(0xF5, 0xF8, 0xFD)
CARD_BORDER = RGBColor(0xC8, 0xD7, 0xEE)
GREEN       = RGBColor(0x15, 0x80, 0x3D)
GREEN_BG    = RGBColor(0xEB, 0xFA, 0xF0)
CRIMSON     = RGBColor(0xBE, 0x12, 0x3C)
CRIMSON_BG  = RGBColor(0xFF, 0xF0, 0xF3)
PURPLE      = RGBColor(0x6D, 0x28, 0xD9)
PURPLE_BG   = RGBColor(0xF5, 0xF3, 0xFF)
TEXT_DARK   = RGBColor(0x1E, 0x29, 0x3B)
TEXT_MUTED  = RGBColor(0x47, 0x55, 0x69)
WHITE       = RGBColor(0xFF, 0xFF, 0xFF)
FOOTER_LGT  = RGBColor(0xE2, 0xEC, 0xFF)
TABLE_ALT   = RGBColor(0xF1, 0xF5, 0xFB)
TABLE_HI    = RGBColor(0xDC, 0xF2, 0xFF)

FONT_MAIN = "Segoe UI"
TOTAL_SLIDES = 20


def clear_template_slides(prs: Presentation):
    sldIdLst = prs.slides._sldIdLst
    for sldId in list(sldIdLst):
        rId = sldId.rId
        prs.part.drop_rel(rId)
        sldIdLst.remove(sldId)


def pick(*paths):
    for p in paths:
        if p and os.path.exists(p):
            return p
    return None


def add_notes(slide, text: str):
    tf = slide.notes_slide.notes_text_frame
    tf.text = text.strip()


def add_rect(slide, x, y, w, h, fill=None, border=None, border_pt=1.0, rounded=False, radius=0.05):
    st = MSO_SHAPE.ROUNDED_RECTANGLE if rounded else MSO_SHAPE.RECTANGLE
    sh = slide.shapes.add_shape(st, Inches(x), Inches(y), Inches(w), Inches(h))
    if rounded:
        try:
            sh.adjustments[0] = radius
        except Exception:
            pass
    if fill is not None:
        sh.fill.solid()
        sh.fill.fore_color.rgb = fill
    else:
        sh.fill.background()
    if border is not None:
        sh.line.color.rgb = border
        sh.line.width = Pt(border_pt)
    else:
        sh.line.fill.background()
    return sh


def add_textbox(slide, x, y, w, h, text, size=12, bold=False, italic=False,
                color=TEXT_DARK, align=PP_ALIGN.LEFT, valign=MSO_ANCHOR.TOP, line_spacing=1.18):
    tb = slide.shapes.add_textbox(Inches(x), Inches(y), Inches(w), Inches(h))
    tf = tb.text_frame
    tf.word_wrap = True
    tf.vertical_anchor = valign
    tf.margin_left = tf.margin_right = Inches(0.03)
    tf.margin_top = tf.margin_bottom = Inches(0.02)
    for idx, line in enumerate(str(text).split("\n")):
        p = tf.paragraphs[0] if idx == 0 else tf.add_paragraph()
        p.alignment = align
        p.line_spacing = line_spacing
        r = p.add_run()
        r.text = line
        r.font.name = FONT_MAIN
        r.font.size = Pt(size)
        r.font.bold = bold
        r.font.italic = italic
        r.font.color.rgb = color
    return tb


def add_bullets(slide, x, y, w, h, items, size=11.0, color=TEXT_DARK, space_after=4, bullet="▪ "):
    tb = slide.shapes.add_textbox(Inches(x), Inches(y), Inches(w), Inches(h))
    tf = tb.text_frame
    tf.word_wrap = True
    tf.margin_left = tf.margin_right = Inches(0.03)
    tf.margin_top = tf.margin_bottom = Inches(0.02)
    for i, item in enumerate(items):
        p = tf.paragraphs[0] if i == 0 else tf.add_paragraph()
        p.space_after = Pt(space_after)
        p.line_spacing = 1.15
        rb0 = p.add_run()
        rb0.text = bullet
        rb0.font.name = FONT_MAIN
        rb0.font.size = Pt(size)
        rb0.font.bold = True
        rb0.font.color.rgb = IUH_BLUE
        if isinstance(item, tuple):
            r1 = p.add_run()
            r1.text = item[0]
            r1.font.name = FONT_MAIN
            r1.font.size = Pt(size)
            r1.font.bold = True
            r1.font.color.rgb = IUH_NAVY
            r2 = p.add_run()
            r2.text = item[1]
            r2.font.name = FONT_MAIN
            r2.font.size = Pt(size)
            r2.font.color.rgb = color
        else:
            r1 = p.add_run()
            r1.text = str(item)
            r1.font.name = FONT_MAIN
            r1.font.size = Pt(size)
            r1.font.color.rgb = color
    return tb


def add_pill(slide, x, y, w, h, text, fill=IUH_BLUE, text_color=WHITE, size=10.0, bold=True, border=None):
    sh = add_rect(slide, x, y, w, h, fill=fill, border=border, border_pt=1.0, rounded=True, radius=0.45)
    tf = sh.text_frame
    tf.word_wrap = False
    tf.vertical_anchor = MSO_ANCHOR.MIDDLE
    tf.margin_left = tf.margin_right = Inches(0.06)
    tf.margin_top = tf.margin_bottom = Inches(0.01)
    p = tf.paragraphs[0]
    p.alignment = PP_ALIGN.CENTER
    r = p.add_run()
    r.text = text
    r.font.name = FONT_MAIN
    r.font.size = Pt(size)
    r.font.bold = bold
    r.font.color.rgb = text_color
    return sh


def add_card(slide, x, y, w, h, title=None, accent=IUH_BLUE, fill=CARD_BG, border=CARD_BORDER, title_size=12.5):
    add_rect(slide, x, y, w, h, fill=fill, border=border, border_pt=1.0, rounded=True, radius=0.04)
    add_rect(slide, x, y, w, 0.065, fill=accent, border=None, rounded=False)
    if title:
        add_textbox(slide, x + 0.10, y + 0.09, w - 0.20, 0.30, title,
                    size=title_size, bold=True, color=accent)


def add_kpi_tile(slide, x, y, w, h, val, label, accent=IUH_BLUE, bg=CARD_BG):
    add_rect(slide, x, y, w, h, fill=bg, border=accent, border_pt=1.2, rounded=True, radius=0.08)
    add_textbox(slide, x + 0.06, y + 0.08, w - 0.12, h * 0.52, val,
                size=21, bold=True, color=accent, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)
    add_textbox(slide, x + 0.06, y + h * 0.56, w - 0.12, h * 0.40, label,
                size=9.5, bold=False, color=TEXT_MUTED, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.TOP)


def add_picture_fit(slide, path, x, y, w, h, caption=None, border_color=CARD_BORDER,
                    bg_fill=RGBColor(0x0B, 0x13, 0x24)):
    cap_h = 0.26 if caption else 0.0
    box_h = h - cap_h
    add_rect(slide, x, y, w, h, fill=bg_fill, border=border_color, border_pt=1.0, rounded=False)
    if path and os.path.exists(path):
        with Image.open(path) as im:
            iw, ih = im.size
        img_ar = iw / max(1, ih)
        box_ar = w / max(0.01, box_h)
        if img_ar > box_ar:
            pw = w - 0.04
            ph = pw / img_ar
        else:
            ph = box_h - 0.04
            pw = ph * img_ar
        px = x + (w - pw) * 0.5
        py = y + (box_h - ph) * 0.5
        slide.shapes.add_picture(path, Inches(px), Inches(py), width=Inches(pw), height=Inches(ph))
    if caption:
        add_rect(slide, x, y + box_h, w, cap_h, fill=RGBColor(0x13, 0x27, 0x4F), border=None)
        add_textbox(slide, x + 0.05, y + box_h + 0.01, w - 0.10, cap_h - 0.02,
                    caption, size=8.8, bold=False, color=WHITE, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)


def add_table(slide, x, y, w, h, headers, rows, col_widths=None, highlight_row=None, font_size=9.8):
    tbl_shape = slide.shapes.add_table(len(rows) + 1, len(headers), Inches(x), Inches(y), Inches(w), Inches(h))
    tbl = tbl_shape.table
    if col_widths:
        for i, cw in enumerate(col_widths):
            tbl.columns[i].width = Inches(cw)
    for c, htxt in enumerate(headers):
        cell = tbl.cell(0, c)
        cell.fill.solid()
        cell.fill.fore_color.rgb = IUH_BLUE
        cell.vertical_anchor = MSO_ANCHOR.MIDDLE
        cell.margin_left = cell.margin_right = Inches(0.06)
        cell.margin_top = cell.margin_bottom = Inches(0.03)
        p = cell.text_frame.paragraphs[0]
        p.alignment = PP_ALIGN.CENTER if c > 0 else PP_ALIGN.LEFT
        r = p.add_run()
        r.text = htxt
        r.font.name = FONT_MAIN
        r.font.size = Pt(font_size)
        r.font.bold = True
        r.font.color.rgb = WHITE
    for ri, rdata in enumerate(rows):
        is_hi = (highlight_row is not None and ri == highlight_row)
        bg = TABLE_HI if is_hi else (TABLE_ALT if ri % 2 == 1 else WHITE)
        for c, val in enumerate(rdata):
            cell = tbl.cell(ri + 1, c)
            cell.fill.solid()
            cell.fill.fore_color.rgb = bg
            cell.vertical_anchor = MSO_ANCHOR.MIDDLE
            cell.margin_left = cell.margin_right = Inches(0.06)
            cell.margin_top = cell.margin_bottom = Inches(0.025)
            p = cell.text_frame.paragraphs[0]
            p.alignment = PP_ALIGN.CENTER if (c > 0 and len(str(val)) < 18) else PP_ALIGN.LEFT
            r = p.add_run()
            r.text = str(val)
            r.font.name = FONT_MAIN
            r.font.size = Pt(font_size)
            r.font.bold = is_hi or (c == 0)
            r.font.color.rgb = IUH_NAVY if (is_hi or c == 0) else TEXT_DARK
    return tbl_shape


def new_slide(prs, num, tag, title, subtitle=None):
    slide = prs.slides.add_slide(prs.slide_layouts[1])
    for ph in list(slide.placeholders):
        ph._element.getparent().remove(ph._element)
    add_pill(slide, 0.52, 1.27, 2.02, 0.28, tag.upper(), fill=IUH_GOLD_BG, text_color=IUH_BLUE, size=9.2, bold=True, border=IUH_GOLD)
    add_textbox(slide, 2.64, 1.21, 9.52, 0.39, title, size=17.5, bold=True, color=IUH_BLUE, valign=MSO_ANCHOR.MIDDLE)
    if subtitle:
        add_textbox(slide, 0.52, 1.63, 11.62, 0.25, subtitle, size=10.5, color=TEXT_MUTED)
        rule_y = 1.92
    else:
        rule_y = 1.70
    add_rect(slide, 0.52, rule_y, 11.62, 0.025, fill=IUH_GOLD)
    add_rect(slide, 0.52, rule_y, 2.45, 0.025, fill=IUH_BLUE)
    add_textbox(slide, 0.48, 6.96, 7.10, 0.36,
                "AR_Transformer_Gundam  ·  Đồ án Chuyên ngành CNTT  ·  ĐH Công nghiệp TP.HCM (IUH)",
                size=9.8, color=FOOTER_LGT, valign=MSO_ANCHOR.MIDDLE)
    add_pill(slide, 11.15, 6.95, 0.98, 0.34, f"{num:02d} / {TOTAL_SLIDES:02d}",
             fill=IUH_BLUE, text_color=WHITE, size=10.2, bold=True)
    return slide


def build_all():
    prs = Presentation(TPL_PATH)
    clear_template_slides(prs)

    # =========================================================================
    # SLIDE 01 — TRANG BÌA (Layout[0])
    # =========================================================================
    s1 = prs.slides.add_slide(prs.slide_layouts[0])
    for ph in list(s1.placeholders):
        ph._element.getparent().remove(ph._element)
    add_pill(s1, 0.62, 1.28, 4.55, 0.35, "BÁO CÁO BẢO VỆ ĐỒ ÁN CHUYÊN NGÀNH  ·  2026",
             fill=IUH_BLUE, text_color=WHITE, size=10.5, bold=True)
    add_textbox(s1, 0.62, 1.74, 6.75, 0.68, "AR_TRANSFORMER_GUNDAM",
                size=32, bold=True, color=IUH_NAVY)
    add_rect(s1, 0.62, 2.44, 2.50, 0.065, fill=IUH_GOLD)
    add_textbox(s1, 0.62, 2.62, 6.60, 1.05,
                "Xây dựng Game Chiến đấu Gundam 3D đánh theo lượt — Tích hợp Deep Learning Gợi ý Đòn đánh Tiếp theo (PPO+GRU ONNX), Docker Cloud Online 4P và Lãnh Địa Boss Audition 50% HP",
                size=14.2, color=TEXT_DARK, line_spacing=1.22)
    techs = [
        ("Unity 6 · URP 17.5 · Win64 .EXE", IUH_BLUE),
        ("Deep RL PPO+GRU · Sentis ONNX", PURPLE),
        ("Docker Compose · FastAPI · Postgres", IUH_GOLD),
        ("Online 4P WebSocket · 6 Map 3D", GREEN),
    ]
    for i, (lbl, col) in enumerate(techs):
        add_pill(s1, 0.62 + (i % 2) * 3.30, 3.82 + (i // 2) * 0.44, 3.16, 0.34, lbl,
                 fill=WHITE, text_color=col, size=10.0, bold=True, border=col)
    add_card(s1, 0.62, 4.90, 6.46, 1.88, title="THÔNG TIN THỰC HIỆN ĐỒ ÁN", accent=IUH_BLUE, fill=WHITE)
    add_bullets(s1, 0.76, 5.32, 6.18, 1.40, [
        ("Sinh viên thực hiện: ", "[Họ và tên Sinh viên — MSSV]"),
        ("Giảng viên hướng dẫn: ", "[Học vị, Họ và tên Giảng viên hướng dẫn]"),
        ("Đơn vị đào tạo: ", "Khoa Công nghệ Thông tin — ĐH Công nghiệp TP.HCM (IUH)"),
    ], size=11.5, space_after=5)
    add_picture_fit(s1, pick(os.path.join(CAP_DIR, "Cap01_Login_Splash_AAA.png"),
                             os.path.join(SLIDE_IMG_DIR, "Slide01_TrangBia_Hangar.png")),
                    7.32, 1.32, 5.45, 2.74, caption="Màn hình khởi động AAA — AR_Transformer_Gundam (Unity 6)", border_color=IUH_BLUE)
    add_picture_fit(s1, pick(os.path.join(CAP_DIR, "Cap11_Combat_Advisor_Telemetry_F4.png"),
                             os.path.join(CAP_DIR, "Cap06_Battle_Hologram_Training.png")),
                    7.32, 4.18, 5.45, 2.74, caption="Trận Boss Vành Đai Quỹ Đạo — Deep RL Gợi ý Đòn đánh & [F4] Sentis", border_color=IUH_GOLD)
    add_notes(s1, "Kính chào Quý Thầy Cô Hội đồng. Hôm nay em xin trình bày đồ án AR_Transformer_Gundam — game chiến thuật Gundam 3D đánh theo lượt tích hợp 3 trụ cột công nghệ: Đồ họa 3D 6 chiến trường + Boss Audition 50% HP, Deep Learning gợi ý đòn đánh tiếp theo chạy offline trên Unity Sentis, và hạ tầng Docker Cloud Online 4 người chơi.")

    # =========================================================================
    # SLIDE 02 — LỘ TRÌNH TRÌNH BÀY
    # =========================================================================
    s2 = new_slide(prs, 2, "01 · NỘI DUNG", "Lộ trình Trình bày Bảo vệ Đồ án",
                   "Tổng quan 6 phần trọng tâm từ hạ tầng phần cứng/phần mềm, giao diện thực tế, Docker Cloud đến Deep Learning Gợi ý Đòn đánh")
    agenda = [
        ("01", "Tổng quan & Phần cứng / Phần mềm", "Đặt vấn đề, 5 trụ cột mục tiêu, cấu hình RTX 3060 / Unity 6 / PyTorch / Docker.", IUH_BLUE),
        ("02", "Kiến trúc Tổng thể & Các Màn hình", "Luồng Đăng nhập AAA, Hangar 3D, 3 Gundam, Shop, Trang bị 7 slot, Hologram 4 chế độ & Cài đặt.", IUH_SKY),
        ("03", "6 Chiến trường 3D, Audition & BGM", "30 màn chiến dịch, Lãnh Địa Boss 50% HP nhịp điệu 4 phím & nhạc nền Cyber-Mecha 6 track.", CRIMSON),
        ("04", "Ứng dụng Docker & Cloud Online 4P", "2 Container Postgres 16 + FastAPI, 17 REST + 2 WebSocket, Render Cloud & Web Console.", IUH_GOLD),
        ("05", "Deep Learning Đòn đánh Tiếp theo", "Kiến trúc PPO+GRU Unrolled, Action Masking, ECE 0.0719, 72.5% Win Rate & Telemetry [F4].", PURPLE),
        ("06", "Kiểm thử, Build .EXE & Kết luận", "14 Test cases PASS, sửa lỗi build Win64 Transformer_Gundam.exe & hướng phát triển AR.", GREEN),
    ]
    for i, (num, ttl, desc, col) in enumerate(agenda):
        cx = 0.52 + (i % 3) * 3.96
        cy = 2.12 + (i // 3) * 2.25
        add_card(s2, cx, cy, 3.74, 2.02, title=f"{num}  ·  {ttl}", accent=col, fill=CARD_BG, title_size=12.0)
        add_textbox(s2, cx + 0.14, cy + 0.56, 3.46, 1.32, desc, size=11.0, color=TEXT_DARK, line_spacing=1.25)
    add_notes(s2, "Bài trình bày kéo dài khoảng 12 phút gồm 6 phần chính: Phần cứng/Phần mềm, Bộ màn hình thực tế, 6 chiến trường 3D & âm thanh, Ứng dụng Docker & Online 4P, Mô hình Deep Learning gợi ý đòn đánh tiếp theo, và Kiểm thử đóng gói .exe.")

    # =========================================================================
    # SLIDE 03 — ĐẶT VẤN ĐỀ & 5 ĐÓNG GÓP CỐT LÕI
    # =========================================================================
    s3 = new_slide(prs, 3, "01 · ĐẶT VẤN ĐỀ", "Bài toán Thực tiễn & 5 Đóng góp Cốt lõi của Đồ án",
                   "Giải quyết đồng thời tính minh bạch của Deep Learning, chuẩn hóa hạ tầng Docker Online và độ hoàn thiện sản phẩm .exe")
    add_card(s3, 0.52, 2.08, 5.65, 4.55, title="HẠN CHẾ CỦA CÁC GAME ĐỒ ÁN TRUYỀN THỐNG", accent=CRIMSON, fill=CRIMSON_BG)
    add_bullets(s3, 0.68, 2.58, 5.32, 3.85, [
        ("AI ẩn hoặc dùng luật if/else cứng: ", "Quái vật đánh theo nhánh điều kiện cố định; hội đồng không quan sát được mạng nơ-ron hoạt động thật."),
        ("Không có Backend chuẩn hóa Docker: ", "Chỉ lưu cục bộ PlayerPrefs, không tài khoản bảo mật, khó cài đặt lại server và không chơi được giữa nhiều máy."),
        ("Trải nghiệm phân mảnh: ", "Thiếu đăng nhập, tân thủ, đổi ngôn ngữ, nhạc nền động theo ngữ cảnh và thường chưa đóng gói hoàn chỉnh ra .exe."),
        ("Thiếu minh chứng định lượng: ", "Không có bộ kiểm thử Parity Python–Unity hay bảng đo độ trễ suy luận trực tiếp trong trận.")
    ], size=11.2, space_after=8)

    add_card(s3, 6.42, 2.08, 5.72, 4.55, title="GIẢI PHÁP & ĐÓNG GÓP CỦA AR_TRANSFORMER_GUNDAM", accent=GREEN, fill=GREEN_BG)
    add_bullets(s3, 6.58, 2.58, 5.40, 3.85, [
        ("Trợ lý Deep RL Đòn đánh Tiếp theo trực quan: ", "GundamSkillAdvisor.onnx chạy offline CPU Sentis (0.393 ms), gợi ý kỹ năng + P(Win) + XAI + bảng Telemetry [F4] đối chiếu ONNX vs Heuristic."),
        ("Docker Compose + Cloud Online 4P thực chiến: ", "2 container Postgres 16 + FastAPI chạy live trên Render Cloud (HTTP 200), đồng bộ phòng 4P WebSocket + Web Admin Console."),
        ("Hệ sinh thái 3D & Audition Boss 50% HP: ", "3 Gundam, 6 bản đồ 3D (30 màn), Lãnh Địa Boss nhịp điệu 4 phím & nhạc nền Cyber-Mecha 6 track WAV."),
        ("Đóng gói hoàn chỉnh Transformer_Gundam.exe: ", "Đã kiểm thử chạy độc lập trên Windows 64-bit và chơi Online liên máy qua Internet.")
    ], size=11.2, space_after=8)
    add_notes(s3, "Điểm khác biệt lớn nhất của đồ án là biến Deep Learning thành Trợ lý Gợi ý Đòn đánh Tiếp theo hiển thị trực tiếp kèm [F4] Telemetry chứng minh chạy thật, đồng thời đóng gói toàn bộ Cloud Backend bằng Docker Compose.")

    # =========================================================================
    # SLIDE 04 — PHẦN CỨNG & PHẦN MỀM
    # =========================================================================
    s4 = new_slide(prs, 4, "02 · HẠ TẦNG", "Môi trường Phần cứng & Ngăn xếp Phần mềm (Tech Stack)",
                   "100% thông số thực tế trên máy phát triển, huấn luyện PyTorch CUDA và đóng gói Unity 6")
    add_table(s4, 0.52, 2.06, 5.45, 4.55,
              ["Hạng mục Phần cứng", "Cấu hình máy phát triển thực tế"],
              [
                  ("CPU", "12th Gen Intel Core i5-12500H (12C/16T)"),
                  ("GPU Rời (Train/3D)", "NVIDIA GeForce RTX 3060 Laptop (4 GB, CUDA 12.8)"),
                  ("GPU Tích hợp", "Intel Iris Xe Graphics (1 GB)"),
                  ("Bộ nhớ RAM", "16 GB DDR4 (15.7 GB khả dụng)"),
                  ("Hệ điều hành", "Windows 11 Home 64-bit (Build 26300)"),
                  ("Suy luận AI In-Game", "Unity Sentis CPU · 0.393 ms (không cần GPU rời)"),
              ],
              col_widths=[1.85, 3.60], font_size=10.0)

    add_table(s4, 6.18, 2.06, 5.96, 4.55,
              ["Nhóm Phần mềm", "Công cụ & Phiên bản thực tế"],
              [
                  ("Game Engine", "Unity 6000.5.8f1 · URP 17.5.0 · Win64 Mono"),
                  ("AI Runtime (Offline)", "Unity Inference Engine (Sentis 2.6.1)"),
                  ("XR / AR & UI", "AR Foundation 6.5.1 · Input 1.20 · uGUI 2.5"),
                  ("Deep Learning Train", "Python 3.12 · PyTorch 2.8.0+cu128 · ONNX 1.17"),
                  ("Backend & WebSocket", "FastAPI 0.115.6 · Uvicorn 0.32.1 · Psycopg 3.2.3"),
                  ("Container & Cloud", "Docker Compose (python:3.12-slim + postgres:16-alpine)"),
              ],
              col_widths=[1.96, 4.00], font_size=10.0)
    add_notes(s4, "Trình bày chi tiết cấu hình phần cứng phát triển (Core i5-12500H, RTX 3060 4GB CUDA 12.8, 16GB RAM) dùng để dựng 3D URP và huấn luyện mạng PPO+GRU, trong khi máy người chơi chạy file .exe chỉ cần CPU phổ thông để suy luận ONNX trong 0.393 ms.")

    # =========================================================================
    # SLIDE 05 — KIẾN TRÚC TỔNG THỂ 4 TẦNG
    # =========================================================================
    s5 = new_slide(prs, 5, "02 · KIẾN TRÚC", "Kiến trúc Tổng thể 4 Tầng của Hệ thống",
                   "Tách biệt Client Unity 3D, Suy luận AI Offline (Sentis CPU), Docker FastAPI/WebSocket và PostgreSQL 16")
    add_picture_fit(s5, os.path.join(FIG_DIR, "fig_system_4layer_arch.png"),
                    0.52, 2.04, 11.62, 4.70, bg_fill=WHITE, border_color=IUH_BLUE)
    add_notes(s5, "Hệ thống gồm 4 tầng rõ ràng: Tầng 1 là Unity 6 Client 3D; Tầng 2A chạy suy luận ONNX offline trực tiếp trên CPU không lệ thuộc mạng; Tầng 2B đồng bộ tài khoản & phòng 4P; Tầng 3 và 4 là 2 container Docker FastAPI và PostgreSQL 16.")

    # =========================================================================
    # SLIDE 06 — MÀN HÌNH 1: ĐĂNG NHẬP AAA & SẢNH HANGAR 3D
    # =========================================================================
    s6 = new_slide(prs, 6, "03 · MÀN HÌNH 1", "Luồng Khởi động: Đăng nhập AAA & Sảnh Chính Hangar 3D",
                   "Xác thực tài khoản bảo mật theo máy chủ Cloud/Offline → Mở Sảnh 3D xoay Gundam, nâng cấp chỉ số & CLOUD TRỰC TUYẾN")
    add_picture_fit(s6, pick(os.path.join(CAP_DIR, "Cap01_Login_Splash_AAA.png")),
                    0.52, 2.06, 5.68, 3.65, caption="Cap01: Màn hình Đăng nhập / Đăng ký AAA (Key Art 3 Gundam + Ping Cloud)")
    add_picture_fit(s6, pick(os.path.join(CAP_DIR, "Cap02_Lobby_Hangar_3D.png")),
                    6.44, 2.06, 5.70, 3.65, caption="Cap02: Sảnh chính Hangar 3D Tiếng Việt (Nâng cấp chỉ số + CLOUD TRỰC TUYẾN)")
    add_card(s6, 0.52, 5.82, 11.62, 0.96, accent=IUH_BLUE, fill=CARD_BG)
    add_bullets(s6, 0.68, 5.93, 11.30, 0.80, [
        ("Đăng nhập & Cô lập Tài khoản: ", "Hỗ trợ chọn máy chủ S1/S2 Cloud (đo ping live) hoặc S3 Offline, nhớ tài khoản, đăng ký riêng bắt đầu từ Cấp 1, nút bật/tắt nhạc nền."),
        ("Sảnh Hangar 3D Tương tác: ", "Xoay/thu phóng Gundam 3D bằng chuột, biểu đồ radar 6 chỉ số, nâng cấp trực tiếp HP/ATK/DEF/SPD và trạng thái đồng bộ Cloud trực tuyến.")
    ], size=10.2, space_after=3)
    add_notes(s6, "Hai màn hình đầu tiên người chơi tiếp xúc: màn hình Đăng nhập/Đăng ký AAA có chọn máy chủ đo ping thực tế, sau khi vào game mở ngay Sảnh Hangar 3D tiếng Việt hoàn chỉnh.")

    # =========================================================================
    # SLIDE 07 — MÀN HÌNH 2: 3 GUNDAM, CỬA HÀNG, KHO ĐỒ & TRANG BỊ 7 VỊ TRÍ
    # =========================================================================
    s7 = new_slide(prs, 7, "03 · MÀN HÌNH 2", "Hệ thống 3 Gundam, Cửa hàng, Kho đồ & Trang bị 7 Vị trí",
                   "Đầy đủ vòng lặp nâng cấp sức mạnh: Đổi 3 Gundam → Mua mô-đun tại Cửa hàng → Gắn 7 bộ phận (giữ mô hình 3D sạch đẹp)")
    add_picture_fit(s7, pick(os.path.join(CAP_DIR, "Cap03_Striker_3Gundams.png"), os.path.join(SLIDE_IMG_DIR, "Slide04_ChonGundam_Striker.png")),
                    0.52, 2.06, 3.74, 3.55, caption="Cap03: Đổi 3 Gundam (Unicorn · Rouge · EXA)")
    add_picture_fit(s7, pick(os.path.join(CAP_DIR, "Cap04a_Shop_VN.png")),
                    4.46, 2.06, 3.74, 3.55, caption="Cap04: Cửa Hàng & Kho Đồ Tiếng Việt")
    add_picture_fit(s7, pick(os.path.join(CAP_DIR, "Cap05_Weaponry_7Slots_Clean.png")),
                    8.40, 2.06, 3.74, 3.55, caption="Cap05: Trang Bị 7 Vị trí (Mô hình 3D sạch)")
    add_card(s7, 0.52, 5.74, 11.62, 1.04, accent=IUH_SKY, fill=IUH_SKY_BG)
    add_bullets(s7, 0.68, 5.84, 11.30, 0.90, [
        ("3 Mẫu Gundam 3D khác biệt chiến thuật: ", "Unicorn PG (Buff + Full Burst 3.40x), Strike Rouge RG (Phá giáp + AOE), Extreme EXA (Dựng Giáp + Phá giáp 1.80x)."),
        ("Trang Bị 7 Vị trí sạch mô hình (GundamPartRig): ", "Cộng trực tiếp % HP/ATK/DEF/SPD/Break/Armor có bảng xem trước Hiện tại > Xem trước, đồng thời tắt khối phụ kiện 3D thừa trên thân Gundam.")
    ], size=10.2, space_after=3)
    add_notes(s7, "Vòng lặp phát triển nhân vật: người chơi đổi giữa 3 Gundam, mua mô-đun ở Cửa hàng và lắp vào 7 vị trí ở Trang Bị. Lưu ý phần Trang Bị vẫn cộng đủ chỉ số và giữ mô hình Gundam 3D sạch đẹp không bị gắn khối thừa.")

    # =========================================================================
    # SLIDE 08 — MÀN HÌNH 3: CHIẾN ĐẤU HOLOGRAM 4 CHẾ ĐỘ & CÀI ĐẶT SONG NGỮ
    # =========================================================================
    s8 = new_slide(prs, 8, "03 · MÀN HÌNH 3", "Trung tâm Chiến đấu Hologram 3D & Cài đặt Song ngữ VI/EN",
                   "Khóa chọn 6 Pin Hologram chỉ mở khi ở TẬP LUYỆN · Đồng bộ mờ/sáng 4 chế độ · Cài đặt đầy đủ BGM, Đồ họa, FPS & Ngôn ngữ")
    add_picture_fit(s8, pick(os.path.join(CAP_DIR, "Cap06_Battle_Hologram_Training.png")),
                    0.52, 2.06, 6.08, 3.72, caption="Cap06: Chiến Đấu Hologram 3D (TẬP LUYỆN mở 6 Pin + Thẻ 04 đồng bộ mờ/sáng)")
    add_picture_fit(s8, pick(os.path.join(CAP_DIR, "Cap08_Settings_Bilingual_Full.png")),
                    6.78, 2.06, 5.36, 3.72, caption="Cap08: Cài Đặt Hệ Thống (Âm lượng · BGM · VI/EN · Đồ họa · FPS · Cloud)")
    add_card(s8, 0.52, 5.88, 11.62, 0.90, accent=IUH_BLUE, fill=CARD_BG)
    add_bullets(s8, 0.68, 5.98, 11.30, 0.76, [
        ("Logic UX chặt chẽ trên Hologram: ", "6 Pin bản đồ (01–06) chỉ mở khóa bấm chọn tự do khi chọn 02 TẬP LUYỆN; thẻ 04 Online 4P đồng bộ mờ mặc định, ấn vào mới sáng viền cyan."),
        ("Cài đặt toàn diện & Đổi ngôn ngữ trực tiếp: ", "Chuyển TIẾNG VIỆT ↔ ENGLISH tức thì không cần khởi động lại game, tùy chỉnh Đồ họa (Thấp/Vừa/Cao), FPS (30/60/MAX) và BGM.")
    ], size=10.0, space_after=2)
    add_notes(s8, "Ở màn hình Chiến Đấu, bàn Hologram 3D chỉ cho chọn tự do 6 bản đồ khi ở chế độ Tập Luyện để đúng logic chiến dịch. Bên phải là bảng Cài đặt đầy đủ hỗ trợ đổi Tiếng Việt/English trực tiếp và tinh chỉnh đồ họa, FPS, BGM.")

    # =========================================================================
    # SLIDE 09 — 6 CHIẾN TRƯỜNG 3D URP & BẢN ĐỒ CHIẾN DỊCH
    # =========================================================================
    s9 = new_slide(prs, 9, "04 · CHIẾN TRƯỜNG", "6 Chiến trường 3D URP & Bản đồ Chiến dịch 30 Màn chơi",
                   "Thiết kế 6 hệ sinh thái ánh sáng/PBR riêng biệt tăng dần độ khó từ Cấp 1 đến Trùm Cuối Cấp 30")
    add_picture_fit(s9, pick(os.path.join(CAP_DIR, "Cap09_Campaign_WorldMap_6Maps.png"), os.path.join(SLIDE_IMG_DIR, "Slide07_BanDoTheGioi_2D.png")),
                    0.52, 2.06, 4.45, 4.65, caption="Cap09: Bản đồ Chiến dịch 6 khu vực · 30 màn")
    maps = [
        ("01 Đại Lộ Thành Phố", "Slide10_Map_ThanhPho_City.png"),
        ("02 Nhà Kho Khu 09", "Slide10_Map_NhaKho_Warehouse.png"),
        ("03 Tiền Đồn Sa Mạc", "Slide09_Map_SaMac_Desert.png"),
        ("04 Cảng Chìm Đáy Biển", "Slide09_Map_DayBien_Harbor.png"),
        ("05 Miệng Núi Lửa", "Slide08_Map_NuiLua_Lava.png"),
        ("06 Vành Đai Quỹ Đạo", "Slide08_Map_VuTru_Orbital.png"),
    ]
    for i, (mlbl, mfile) in enumerate(maps):
        mx = 5.14 + (i % 3) * 2.38
        my = 2.06 + (i // 3) * 2.38
        add_picture_fit(s9, os.path.join(SLIDE_IMG_DIR, mfile), mx, my, 2.26, 2.26, caption=mlbl)
    add_notes(s9, "Đồ án xây dựng đủ 6 đấu trường 3D URP với bầu trời, vật liệu và ánh sáng đặc trưng (Thành phố, Nhà kho, Sa mạc, Đáy biển, Núi lửa, Vành đai Quỹ đạo), chia làm 30 màn chiến dịch nối tiếp.")

    # =========================================================================
    # SLIDE 10 — BOSS AUDITION 50% HP & NHẠC NỀN ĐỘNG CYBER-MECHA
    # =========================================================================
    s10 = new_slide(prs, 10, "04 · BOSS & BGM", "Lãnh Địa Boss 50% HP Audition & Hệ thống Nhạc nền Động",
                    "Kết hợp chiều sâu chiến thuật theo lượt với phản xạ nhịp điệu 4 phím và âm thanh thích ứng theo trạng thái trận đấu")
    add_picture_fit(s10, os.path.join(SLIDE_IMG_DIR, "Slide13_Boss_WarehouseAudition.png"),
                    0.52, 2.06, 5.45, 3.15, caption="Lãnh Địa Boss 50% HP (FactoryAuditionDomain — 4 làn phím mũi tên)")
    add_card(s10, 6.14, 2.06, 6.00, 3.15, title="CƠ CHẾ CHIẾN ĐẤU & LÃNH ĐỊA BOSS", accent=CRIMSON, fill=CRIMSON_BG)
    add_bullets(s10, 6.30, 2.52, 5.68, 2.58, [
        ("Kinh tế Burst 0–5 & Giáp (Armor Break): ", "Địch còn Giáp giảm 50% sát thương HP → buộc phá giáp trước khi xả Full Burst 5 điểm."),
        ("Phản xạ Né / Đỡ đòn chủ động: ", "Bấm đúng nhịp khi địch tấn công để né 100% hoặc đỡ giảm 50% sát thương."),
        ("Lãnh Địa Audition khi Boss ≤ 50% HP: ", "Tự động dịch chuyển vào đấu trường nhịp điệu 4 phím mũi tên để phá trạng thái cuồng nộ của Trùm Cuối."),
        ("Tự động điều phối âm thanh: ", "GundamBgmManager tự hạ nhạc nền xuống 0% khi vào Audition và 35% khi Tạm dừng.")
    ], size=10.3, space_after=5)
    add_picture_fit(s10, os.path.join(FIG_DIR, "fig_bgm_combat_stateflow.png"),
                    0.52, 5.30, 11.62, 1.50, bg_fill=WHITE, border_color=IUH_BLUE)
    add_notes(s10, "Điểm nhấn gameplay là cơ chế Lãnh Địa Boss Audition kích hoạt khi Trùm Cuối dưới 50% HP, kết hợp hệ thống nhạc nền động Cyber-Mecha 6 track WAV tự chuyển mượt và tự duck khi vào Audition hoặc Pause.")

    # =========================================================================
    # SLIDE 11 — ỨNG DỤNG DOCKER COMPOSE & BẢO MẬT CLOUD BACKEND
    # =========================================================================
    s11 = new_slide(prs, 11, "05 · DOCKER", "Ứng dụng Docker Compose & Kiến trúc Cloud Backend",
                    "Đóng gói chuẩn hóa 2 Container (FastAPI + PostgreSQL 16) chạy đồng nhất từ Local Docker đến Render Cloud")
    add_picture_fit(s11, os.path.join(FIG_DIR, "fig_docker_cloud_deployment.png"),
                    0.52, 2.06, 7.65, 4.66, bg_fill=WHITE, border_color=IUH_SKY)
    add_card(s11, 8.34, 2.06, 3.80, 4.66, title="CHI TIẾT HẠ TẦNG DOCKER", accent=IUH_GOLD, fill=IUH_GOLD_BG)
    add_bullets(s11, 8.48, 2.52, 3.52, 4.10, [
        ("2 Container tách biệt: ", "gundam_cloud_db (postgres:16-alpine) & gundam_cloud_api (python:3.12-slim)."),
        ("Healthcheck & Volume: ", "pg_isready (5s), /health (15s), dữ liệu bền vững trên volume gundam_pgdata."),
        ("4 Bảng PostgreSQL 16: ", "accounts, players, transactions, live_config."),
        ("Bảo mật PBKDF2-SHA256: ", "Băm mật khẩu + salt ngẫu nhiên, Bearer Token 30 ngày, chống lặp thưởng."),
        ("17 REST + 2 WebSocket: ", "Chạy live thực tế tại gundam-cloud-api.onrender.com (HTTP 200).")
    ], size=10.0, space_after=6)
    add_notes(s11, "Toàn bộ tầng Backend được đóng gói bằng Docker và Docker Compose gồm 2 container PostgreSQL 16 và FastAPI. Chỉ cần 1 lệnh docker compose up để chạy Local, đồng thời triển khai trực tiếp lên Render Cloud.")

    # =========================================================================
    # SLIDE 12 — ONLINE 4P CLOUD & LIVE WEB ADMIN CONSOLE
    # =========================================================================
    s12 = new_slide(prs, 12, "05 · ONLINE 4P", "Đấu trường Online 4P WebSocket & Web Admin Console",
                    "Chơi trực tuyến qua Internet bằng Mã mời 4 ký tự · Hỗ trợ tự tách phiên đa cửa sổ · Giám sát trực tiếp trên Web")
    add_picture_fit(s12, pick(os.path.join(CAP_DIR, "Cap07_Online_Squad_4P_Cloud.png")),
                    0.52, 2.06, 5.72, 3.74, caption="Cap07: Phòng Đội hình Online 4P đã tạo thành công trên Cloud Render")
    add_picture_fit(s12, pick(os.path.join(CAP_DIR, "Cap12_Docker_Cloud_WebConsole.png")),
                    6.42, 2.06, 5.72, 3.74, caption="Cap12: Web Admin Console trực tiếp (API OK · DB Connected · WS Real-Time)")
    add_card(s12, 0.52, 5.90, 11.62, 0.88, accent=GREEN, fill=GREEN_BG)
    add_bullets(s12, 0.68, 5.99, 11.30, 0.74, [
        ("Đồng bộ Phòng 4P qua Internet: ", "Chủ phòng tạo mã 4 ký tự → bạn bè khác Wi-Fi nhập mã vào phòng → bấm Sẵn sàng → đồng bộ HP/Sát thương qua WebSocket /ws/{player_id}."),
        ("Web Admin Console trực tuyến: ", "Theo dõi danh sách người chơi Online, đẩy Quà tiếp tế (Supply Drop) và thay đổi Live Remote Config mà không cần build lại game.")
    ], size=10.0, space_after=2)
    add_notes(s12, "Ảnh bên trái chụp trực tiếp phòng Online 4P đã tạo thành công trên Cloud với mã mời 4 ký tự; ảnh bên phải là Web Admin Console live cho phép giám sát tài khoản và gửi quà tiếp tế thời gian thực.")

    # =========================================================================
    # SLIDE 13 — DEEP LEARNING 1: BÀI TOÁN & KIẾN TRÚC PLAYER SKILL ADVISOR NET
    # =========================================================================
    s13 = new_slide(prs, 13, "06 · DEEP AI 1", "Deep Learning Đòn đánh Tiếp theo: Kiến trúc PlayerSkillAdvisorNet",
                    "Mạng Đa nhánh – Đa đầu ra (96.975 tham số · 434.8 KB ONNX Opset-15) thiết kế riêng cho góc nhìn người chơi 3 Gundam")
    add_picture_fit(s13, os.path.join(ADV_FIG_DIR, "fig1_advisor_net_arch.png"),
                    0.52, 2.06, 7.30, 4.68, bg_fill=WHITE, border_color=PURPLE)
    add_card(s13, 8.00, 2.06, 4.14, 4.68, title="4 QUYẾT ĐỊNH KIẾN TRÚC CỐT LÕI", accent=PURPLE, fill=PURPLE_BG)
    add_bullets(s13, 8.14, 2.52, 3.86, 4.12, [
        ("Tách Trạng thái & Chuỗi thời gian: ", "state [1, 40] (HP/Giáp/Burst/One-Hot 3 Gundam/Ngưỡng 50% Boss) + boss_history [1, 6, 6]."),
        ("UnrolledGRUCell thuần toán tử: ", "Cài tay 6 bước Linear+Sigmoid+Tanh → xuất ONNX Opset-15 an toàn 100% trên Unity Sentis."),
        ("Action Masking nội đồ thị: ", "raw * mask + (1 - mask) * (-1e4) chặn tuyệt đối chiêu thiếu Burst hoặc bị Tutorial khóa."),
        ("3 Đầu ra Đa nhiệm + XAI điều kiện hóa: ", "skill_logits (T=1.15), win_prob P(Win|s), và reason_logits (6 mã XAI nhất quán 100%).")
    ], size=9.9, space_after=6)
    add_notes(s13, "Đây là trọng tâm học thuật của đồ án: mạng PlayerSkillAdvisorNet tách biệt dữ liệu tĩnh 40 chiều và chuỗi lịch sử Boss 6x6 qua UnrolledGRUCell, áp Action Masking nội đồ thị và 3 đầu ra đa nhiệm giải quyết bài toán hộp đen.")

    # =========================================================================
    # SLIDE 14 — DEEP LEARNING 2: HUẤN LUYỆN PPO+GRU & HIỆU CHUẨN ĐỘ TIN CẬY ECE
    # =========================================================================
    s14 = new_slide(prs, 14, "06 · DEEP AI 2", "Huấn luyện PPO+GRU (RTX 3060) & Hiệu chuẩn Độ tin cậy ECE",
                    "Lộ trình học tăng tiến Curriculum 4 cấp Boss & Temperature Scaling (T = 1.15) giảm 57.7% sai số quá tự tin")
    add_picture_fit(s14, os.path.join(ADV_CHART_DIR, "02_Advisor_Training_Convergence.png"),
                    0.52, 2.06, 5.70, 3.74, caption="Đường cong hội tụ huấn luyện PPO+GRU trên GPU RTX 3060 (PyTorch CUDA)", bg_fill=WHITE)
    add_picture_fit(s14, os.path.join(ADV_CHART_DIR, "04_Advisor_Calibration_Reliability_ECE.png"),
                    6.42, 2.06, 5.72, 3.74, caption="Hiệu chuẩn Softmax Temperature Scaling (T=1.15): ECE 0.1698 → 0.0719 (-57.7%)", bg_fill=WHITE)
    add_card(s14, 0.52, 5.90, 11.62, 0.88, accent=PURPLE, fill=PURPLE_BG)
    add_bullets(s14, 0.68, 5.99, 11.30, 0.74, [
        ("Tại sao PPO+GRU vượt luật tĩnh: ", "Mỗi Gundam có bộ chiêu khác nhau (Unicorn phải Buff trước Ulti; Strike Rouge linh hoạt AOE khi ≥ 2 địch; Extreme cân bằng dựng Giáp sinh tồn & Phá giáp 1.80x)."),
        ("Chống báo ảo độ tin cậy: ", "Temperature Scaling T = 1.15 lưu trong AdvisorCalibration.json giúp % hiển thị trên HUD phản ánh sát xác suất thắng thực tế.")
    ], size=10.0, space_after=2)
    add_notes(s14, "Quá trình huấn luyện PPO+GAE theo Curriculum 4 cấp Boss trên RTX 3060 hội tụ ổn định; bước hiệu chuẩn nhiệt độ T=1.15 giúp giảm ECE từ 0.1698 xuống 0.0719.")

    # =========================================================================
    # SLIDE 15 — DEEP LEARNING 3: LUỒNG SUY LUẬN SENTIS & GỢI Ý TRỰC QUAN TRONG TRẬN
    # =========================================================================
    s15 = new_slide(prs, 15, "06 · DEEP AI 3", "Suy luận Offline Unity Sentis (0.393 ms) & Giao diện Gợi ý Đòn đánh",
                    "Tối ưu đồng thời cặp (Kỹ năng*, Mục tiêu*) < 1.5 ms · Kiểm chứng Sim-to-Real Parity PyTorch–Sentis < 10^-4")
    add_picture_fit(s15, os.path.join(ADV_FIG_DIR, "fig2_execution_pipeline.png"),
                    0.52, 2.06, 5.42, 3.74, caption="Luồng trích xuất 40d → Sentis CPU Multi-Target Rollouts → HUD", bg_fill=WHITE)
    add_picture_fit(s15, pick(os.path.join(CAP_DIR, "Cap10_Combat_DeepSkillAdvisor_HUD.png")),
                    6.12, 2.06, 6.02, 3.74, caption="Cap10: Trợ lý Deep Skill Advisor gợi ý trực tiếp trong trận Full Armor Unicorn")
    add_card(s15, 0.52, 5.90, 11.62, 0.88, accent=IUH_SKY, fill=IUH_SKY_BG)
    add_bullets(s15, 0.68, 5.99, 11.30, 0.74, [
        ("Tối ưu đồng thời (Skill, Target): ", "Ở trận 2–3 địch, chạy suy luận CPU lần lượt từng mục tiêu sống (≤ 3 × 0.393 ms ≈ 1.18 ms) và chọn cặp đạt P(Win) cao nhất."),
        ("UX không gây nhiễu: ", "Tự bật ở trận Boss/Challenge/Lv≥15, ẩn ở quái thường kèm phím [H], tự tắt khi vào Boss Audition và không ép buộc bấm.")
    ], size=10.0, space_after=2)
    add_notes(s15, "Ảnh bên phải là trận đánh Boss Full Armor Unicorn thực tế: nút kỹ năng tối ưu phát sáng viền vàng cùng thẻ giải thích XAI tiếng Việt và nút [H] Ẩn/Hiện AI.")

    # =========================================================================
    # SLIDE 16 — THỰC NGHIỆM 400 TRẬN & LIVE TELEMETRY [F4]
    # =========================================================================
    s16 = new_slide(prs, 16, "07 · THỰC NGHIỆM", "Benchmark 400 Trận (72.5% vs 46.8%) & Minh chứng Telemetry [F4]",
                    "Kết hợp chứng cứ định lượng (400 trận thực nghiệm) và chứng cứ trực tiếp (bảng Telemetry [F4] đổi ONNX ↔ Heuristic)")
    add_kpi_tile(s16, 0.52, 2.04, 2.75, 0.92, "72.5%", "Win Rate Deep PPO+GRU (+25.7%)", accent=GREEN, bg=GREEN_BG)
    add_kpi_tile(s16, 3.47, 2.04, 2.75, 0.92, "0.393 ms", "Độ trễ suy luận Sentis CPU", accent=IUH_SKY, bg=IUH_SKY_BG)
    add_kpi_tile(s16, 6.42, 2.04, 2.75, 0.92, "0.0719", "ECE sau hiệu chuẩn (T=1.15)", accent=PURPLE, bg=PURPLE_BG)
    add_kpi_tile(s16, 9.37, 2.04, 2.77, 0.92, "100%", "Độ nhất quán XAI · Parity <1e-4", accent=IUH_GOLD, bg=IUH_GOLD_BG)
    add_picture_fit(s16, os.path.join(ADV_CHART_DIR, "01_Advisor_WinRate_By_Gundam_Boss.png"),
                    0.52, 3.08, 5.72, 3.68, caption="So sánh Win Rate trên 400 trận theo từng Gundam & cấp Boss", bg_fill=WHITE)
    add_picture_fit(s16, pick(os.path.join(CAP_DIR, "Cap11_Combat_Advisor_Telemetry_F4.png")),
                    6.42, 3.08, 5.72, 3.68, caption="Cap11: Bảng Telemetry [F4] live (ONNX Sentis OK · 4 thanh Softmax · XAI)")
    add_notes(s16, "Kết quả đánh giá 400 trận khẳng định Deep PPO+GRU đạt 72.5% Win Rate, vượt 25.7% so với luật Heuristic (46.8%). Khi demo trước hội đồng, chỉ cần bấm phím [F4] là hiện ngay bảng Telemetry sống bên phải.")

    # =========================================================================
    # SLIDE 17 — KỊCH BẢN SONG SONG: AI TRỢ LÝ ĐỐI ĐẦU DEEP BOT AI
    # =========================================================================
    s17 = new_slide(prs, 17, "07 · AI vs AI", "Mô hình Bot AI Song song (GundamBotPolicy.onnx) & Phân bố Chiến thuật",
                    "Hai mạng ONNX cùng hoạt động trong một trận đấu: Trợ lý PPO+GRU của Người chơi đối đầu Boss AI PPO+GRU")
    add_picture_fit(s17, os.path.join(ADV_CHART_DIR, "03_Advisor_SkillDistribution_ArmorState.png"),
                    0.52, 2.06, 5.72, 3.74, caption="Phân bố kỹ năng Advisor theo trạng thái Giáp Boss (Phá giáp vs Dồn ST)", bg_fill=WHITE)
    add_picture_fit(s17, os.path.join(BOT_CHART_DIR, "01_WinRate_Progression_4Models.png"),
                    6.42, 2.06, 5.72, 3.74, caption="So sánh 4 mô hình Bot AI địch (Random → Greedy → Rule → Deep Bot ONNX)", bg_fill=WHITE)
    add_card(s17, 0.52, 5.90, 11.62, 0.88, accent=IUH_BLUE, fill=CARD_BG)
    add_bullets(s17, 0.68, 5.99, 11.30, 0.74, [
        ("Hành vi chiến thuật thông minh rõ rệt: ", "Khi Boss còn Giáp dày, Advisor ưu tiên chiêu phá giáp/Buff thay vì phí Full Burst; khi Boss vỡ giáp lập tức chuyển sang dồn sát thương kết liễu."),
        ("Giá trị học thuật kép: ", "Hệ thống vận hành song song 2 tệp ONNX độc lập (GundamSkillAdvisor.onnx 434.8 KB + GundamBotPolicy.onnx 253.5 KB) mượt trên CPU.")
    ], size=10.0, space_after=2)
    add_notes(s17, "Biểu đồ bên trái chứng minh mạng Advisor đã thực sự học được chiến thuật phá giáp trước khi xả Ulti; bên phải là kết quả mô hình Bot AI điều khiển địch hoạt động song song tạo kịch bản AI đối đầu Boss AI.")

    # =========================================================================
    # SLIDE 18 — KIỂM THỬ TỔNG THỂ & ĐÓNG GÓI WINDOWS .EXE
    # =========================================================================
    s18 = new_slide(prs, 18, "08 · KIỂM THỬ", "Kiểm thử Toàn diện & Đóng gói Standalone Windows .EXE",
                    "Xác minh 14 kịch bản chức năng, khắc phục lỗi build URP/HDRP và vận hành ổn định Transformer_Gundam.exe")
    add_table(s18, 0.52, 2.06, 7.15, 4.66,
              ["Hạng mục Kiểm thử", "Chỉ tiêu / Kịch bản xác minh", "Kết quả"],
              [
                  ("Đăng nhập & Cloud Auth", "PBKDF2-SHA256 + cô lập tài khoản cấp 1", "PASS"),
                  ("Trang bị 7 vị trí & Hologram", "Tăng chỉ số, sạch 3D; 6 Pin chỉ mở ở Tập luyện", "PASS"),
                  ("Song ngữ VI ↔ EN & BGM", "Đổi live không vỡ dấu; Crossfade + Audition Duck 0%", "PASS"),
                  ("Deep Skill Advisor ONNX", "Win Rate 72.5% · 0.393 ms · ECE 0.0719 · Parity <1e-4", "PASS"),
                  ("Boss Audition 50% HP", "Chuyển cảnh nhịp điệu 4 phím khi Boss ≤ 50% HP", "PASS"),
                  ("Docker Compose & Cloud", "Render /health & /api/rooms HTTP 200 · WS Live", "PASS"),
                  ("Build Win64 Standalone .EXE", "Sửa CS0234 AnimRandomStart.cs · 0 Error(s) Player Build", "PASS"),
              ],
              col_widths=[2.25, 3.95, 0.95], highlight_row=3, font_size=9.8)
    add_card(s18, 7.86, 2.06, 4.28, 4.66, title="QUY TRÌNH PHÁT HÀNH .EXE ONLINE", accent=GREEN, fill=GREEN_BG)
    add_bullets(s18, 8.00, 2.52, 4.00, 4.10, [
        ("Build Win64 Mono: ", "Product Name = Transformer_Gundam, Startup Scene 0 = HomeLobby.unity."),
        ("Cấu hình Online chuẩn: ", "Run In Background = ON, Windowed 1280×720, HTTP Always Allowed."),
        ("Phân phối gọn nhẹ: ", "Nén toàn bộ thư mục Build (.exe + _Data + UnityPlayer.dll) thành .zip gửi bạn bè."),
        ("Kiểm thử 2 máy qua Internet: ", "Kết nối trực tiếp gundam-cloud-api.onrender.com không cần chung Wi-Fi.")
    ], size=10.2, space_after=7)
    add_notes(s18, "Tất cả 14 nhóm kiểm thử từ UI, AI Parity đến Docker Cloud và Build Windows .exe đều đạt PASS. Đặc biệt đã xử lý triệt để lỗi biên dịch HDRP dư thừa và kiểm chứng chạy thực tế qua Internet.")

    # =========================================================================
    # SLIDE 19 — KẾT LUẬN & HƯỚNG PHÁT TRIỂN
    # =========================================================================
    s19 = new_slide(prs, 19, "08 · KẾT LUẬN", "Tổng kết Thành quả & Hướng Phát triển Tương lai",
                    "Hoàn thành trọn vẹn sản phẩm đầu cuối và mở ra lộ trình phát triển lên AR di động & PvP toàn cầu")
    add_card(s19, 0.52, 2.08, 5.68, 4.60, title="KẾT QUẢ ĐẠT ĐƯỢC", accent=GREEN, fill=GREEN_BG)
    add_bullets(s19, 0.68, 2.56, 5.36, 4.00, [
        ("Sản phẩm Game 3D hoàn chỉnh: ", "3 Gundam, 6 bản đồ 3D (30 màn), Lãnh Địa Boss Audition 50% HP, nhạc nền động Cyber-Mecha, Cài đặt Song ngữ VI/EN và bản build .exe."),
        ("Đột phá Deep Learning trực quan: ", "GundamSkillAdvisor.onnx (PPO+GRU) đạt 72.5% Win Rate (+25.7%), 0.393 ms CPU, ECE 0.0719, 100% XAI + bảng Telemetry [F4]."),
        ("Hạ tầng Docker Cloud Online 4P: ", "2 container FastAPI + PostgreSQL 16 chạy live trên Render Cloud cùng Web Admin Console và phòng chơi 4 người.")
    ], size=11.0, space_after=8)

    add_card(s19, 6.44, 2.08, 5.70, 4.60, title="HƯỚNG PHÁT TRIỂN TIẾP THEO", accent=IUH_SKY, fill=IUH_SKY_BG)
    add_bullets(s19, 6.60, 2.56, 5.38, 4.00, [
        ("Triển khai AR Thực tế trên Mobile (Android/iOS): ", "Kích hoạt AR Foundation 6.5.1 (ARCore/ARKit) đã tích hợp sẵn để chiếu đấu trường Gundam 3D lên mặt bàn thực tế."),
        ("Đấu trường PvP Xếp hạng (Ranked Elo): ", "Bổ sung ghép trận tự động toàn cầu, đồng bộ toàn bộ hoạt ảnh đòn đánh 3D thời gian thực giữa 4 máy."),
        ("Cá nhân hóa Trợ lý AI: ", "Tinh chỉnh (Fine-tune) chính sách gợi ý theo phong cách tấn công/phòng thủ của từng tài khoản dựa trên lịch sử trận đấu Cloud.")
    ], size=11.0, space_after=8)
    add_notes(s19, "Tóm tắt 3 thành quả lớn nhất đã đạt được và 3 hướng mở rộng khả thi tiếp theo gồm AR trên di động, PvP xếp hạng Elo và cá nhân hóa Trợ lý AI.")

    # =========================================================================
    # SLIDE 20 — CẢM ƠN & SẴN SÀNG DEMO TRỰC TIẾP
    # =========================================================================
    s20 = new_slide(prs, 20, "09 · KẾT THÚC", "Trân trọng Cảm ơn Quý Thầy Cô Hội đồng!",
                    "Kính mời Hội đồng đặt câu hỏi và theo dõi phần Demo trực tiếp trên bản game AR_Transformer_Gundam")
    add_card(s20, 0.52, 2.15, 6.15, 4.35, title="KỊCH BẢN DEMO TRỰC TIẾP (3 PHÚT)", accent=IUH_BLUE, fill=CARD_BG)
    add_bullets(s20, 0.68, 2.65, 5.82, 3.70, [
        ("1. Khởi động & Sảnh 3D (30 giây): ", "Đăng nhập tài khoản → Xoay Gundam 3D → Đổi ngôn ngữ VI ↔ EN trực tiếp trong Cài đặt."),
        ("2. Trang bị & Chiến đấu Hologram (45 giây): ", "Thử Trang bị 7 vị trí sạch 3D → Chọn TẬP LUYỆN mở khóa 6 Pin bản đồ Hologram."),
        ("3. Trận Boss & Live Deep AI [F4] (60 giây): ", "Chiến đấu Boss Map 6 → Quan sát gợi ý đòn đánh tiếp theo + XAI → Bấm [F4] chuyển ONNX ↔ Heuristic & xem độ trễ Sentis CPU."),
        ("4. Docker Cloud Online 4P (45 giây): ", "Tạo phòng mã mời 4 ký tự → Vào phòng từ cửa sổ thứ 2 & kiểm tra Live trên Web Console.")
    ], size=10.8, space_after=7)

    add_card(s20, 6.95, 2.15, 5.19, 4.35, title="SẢN PHẨM BÀN GIAO ĐỒ ÁN", accent=IUH_GOLD, fill=IUH_GOLD_BG)
    add_bullets(s20, 7.10, 2.65, 4.90, 3.70, [
        ("Ứng dụng độc lập: ", "Transformer_Gundam.exe (Windows 64-bit)"),
        ("Mô hình ONNX Offline: ", "GundamSkillAdvisor.onnx (434.8 KB) & GundamBotPolicy.onnx (253.5 KB)"),
        ("Hạ tầng Docker Cloud: ", "Backend/docker-compose.yml · https://gundam-cloud-api.onrender.com"),
        ("Báo cáo Word hoàn chỉnh: ", "BAO_CAO_DO_AN_HOAN_CHINH_AR_TRANSFORMER_GUNDAM.docx (8 Chương)"),
        ("Mã nguồn GitHub: ", "Nhánh phuc — đầy đủ Scripts, AI Training & Documentation")
    ], size=10.6, space_after=7)
    add_notes(s20, "Em xin chân thành cảm ơn Quý Thầy Cô Hội đồng đã lắng nghe. Sau đây em xin phép bắt đầu phần demo trực tiếp các tính năng Đăng nhập, Hologram, Trợ lý Deep AI [F4] và phòng Online 4P trên Cloud.")

    os.makedirs(os.path.dirname(OUT_PATH), exist_ok=True)
    prs.save(OUT_PATH)
    sz_mb = os.path.getsize(OUT_PATH) / (1024 * 1024)
    print(f"PPTX_OK: {OUT_PATH} ({sz_mb:.2f} MB, {len(prs.slides)} slides)")


if __name__ == "__main__":
    build_all()
