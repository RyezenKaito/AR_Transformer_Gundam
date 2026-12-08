# -*- coding: utf-8 -*-
"""
Build the official IUH-branded thesis presentation strictly from:
  Template Powerpoint v2 (ty le 16-9).pptx
Output:
  Presentation/AR_Transformer_Gundam_IUH_v2.pptx
"""
import os
import shutil
from PIL import Image
from pptx import Presentation
from pptx.util import Inches, Pt
from pptx.dml.color import RGBColor
from pptx.enum.text import PP_ALIGN, MSO_ANCHOR
from pptx.enum.shapes import MSO_SHAPE

ROOT = r"D:\AR_Transformer_Gundam"
TPL_PATH = os.path.join(ROOT, "Template Powerpoint v2 (ty le 16-9).pptx")
IMG_DIR = os.path.join(ROOT, "Presentation", "SlideImages")
OUT_PATH = os.path.join(ROOT, "Presentation", "AR_Transformer_Gundam_IUH_v2.pptx")

# Copy Warehouse Sector 09 Audition preview screenshot into SlideImages if available
SCRATCH_AUDITION = r"C:\Users\LENOVO\.gemini\antigravity\brain\961ff97d-2b3d-49e8-abf2-02905f0e2c93\scratch\warehouse_audition_preview.png"
CROP_CACHE_DIR = r"C:\Users\LENOVO\.gemini\antigravity\brain\961ff97d-2b3d-49e8-abf2-02905f0e2c93\scratch\crop_cache"
DEST_AUDITION = os.path.join(IMG_DIR, "Slide13_Boss_WarehouseAudition.png")
if os.path.exists(SCRATCH_AUDITION) and not os.path.exists(DEST_AUDITION):
    shutil.copy2(SCRATCH_AUDITION, DEST_AUDITION)
os.makedirs(CROP_CACHE_DIR, exist_ok=True)

# Official IUH Template Color Palette (high-contrast light academic theme)
IUH_BLUE      = RGBColor(0x1B, 0x3C, 0x8B)   # Primary IUH Royal Blue
IUH_NAVY      = RGBColor(0x0E, 0x22, 0x52)   # Deep Navy Heading
IUH_GOLD      = RGBColor(0xE8, 0x9B, 0x00)   # IUH Gold Accent
IUH_GOLD_BG   = RGBColor(0xFE, 0xF7, 0xE6)   # Soft Gold Card Tint
IUH_SKY       = RGBColor(0x02, 0x84, 0xC7)   # Tech Cyan / Sky Accent
IUH_SKY_BG    = RGBColor(0xEC, 0xF6, 0xFC)   # Soft Sky Card Tint
CARD_BG       = RGBColor(0xF5, 0xF8, 0xFD)   # Light Cool Card Surface
CARD_BORDER   = RGBColor(0xC8, 0xD7, 0xEE)   # Clean Card Border
GREEN         = RGBColor(0x15, 0x80, 0x3D)   # Emerald Success
GREEN_BG      = RGBColor(0xEB, 0xFA, 0xF0)
CRIMSON       = RGBColor(0xBE, 0x12, 0x3C)   # Boss / Alert Accent
CRIMSON_BG    = RGBColor(0xFF, 0xF0, 0xF3)
ORANGE        = RGBColor(0xC2, 0x41, 0x0C)   # Volcano Accent
TEXT_DARK     = RGBColor(0x1E, 0x29, 0x3B)   # Primary Body Slate
TEXT_MUTED    = RGBColor(0x47, 0x55, 0x69)   # Secondary Caption Slate
WHITE         = RGBColor(0xFF, 0xFF, 0xFF)
FOOTER_LIGHT  = RGBColor(0xE2, 0xEC, 0xFF)
TABLE_ALT     = RGBColor(0xF1, 0xF5, 0xFB)
TABLE_HI      = RGBColor(0xDC, 0xF2, 0xFF)

FONT_MAIN = "Segoe UI"
TOTAL_SLIDES = 16


def clear_template_slides(prs: Presentation):
    """Remove all sample slides from the template while preserving Slide Master & all 12 Layouts."""
    sldIdLst = prs.slides._sldIdLst
    for sldId in list(sldIdLst):
        rId = sldId.rId
        prs.part.drop_rel(rId)
        sldIdLst.remove(sldId)


def img_path(name: str) -> str:
    return os.path.join(IMG_DIR, name)


def add_notes(slide, text: str):
    notes = slide.notes_slide
    tf = notes.notes_text_frame
    tf.text = text.strip()


def add_rect(slide, x, y, w, h, fill=None, border=None, border_pt=1.0, rounded=False, radius=0.06):
    shape_type = MSO_SHAPE.ROUNDED_RECTANGLE if rounded else MSO_SHAPE.RECTANGLE
    sh = slide.shapes.add_shape(shape_type, Inches(x), Inches(y), Inches(w), Inches(h))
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
    sh.shadow.inherit = False
    return sh


def add_textbox(slide, x, y, w, h, text="", size=13, bold=False, italic=False,
                color=TEXT_DARK, align=PP_ALIGN.LEFT, valign=MSO_ANCHOR.TOP, line_spacing=1.18):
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
    if text:
        r = p.add_run()
        r.text = text
        r.font.name = FONT_MAIN
        r.font.size = Pt(size)
        r.font.bold = bold
        r.font.italic = italic
        r.font.color.rgb = color
    return tb


def add_bullets(slide, x, y, w, h, items, size=12.5, color=TEXT_DARK, bullet_color=IUH_BLUE,
                space_after=4, line_spacing=1.16):
    """items: list of str or (bold_prefix, rest_text)."""
    tb = slide.shapes.add_textbox(Inches(x), Inches(y), Inches(w), Inches(h))
    tf = tb.text_frame
    tf.word_wrap = True
    tf.margin_left = Inches(0.04)
    tf.margin_right = Inches(0.04)
    tf.margin_top = Inches(0.02)
    tf.margin_bottom = Inches(0.02)
    for idx, item in enumerate(items):
        p = tf.paragraphs[0] if idx == 0 else tf.add_paragraph()
        p.line_spacing = line_spacing
        p.space_after = Pt(space_after)
        rb = p.add_run()
        rb.text = "▪  "
        rb.font.name = FONT_MAIN
        rb.font.size = Pt(size)
        rb.font.bold = True
        rb.font.color.rgb = bullet_color
        if isinstance(item, tuple):
            lead, rest = item
            r1 = p.add_run()
            r1.text = lead
            r1.font.name = FONT_MAIN
            r1.font.size = Pt(size)
            r1.font.bold = True
            r1.font.color.rgb = IUH_NAVY
            if rest:
                r2 = p.add_run()
                r2.text = rest
                r2.font.name = FONT_MAIN
                r2.font.size = Pt(size)
                r2.font.color.rgb = color
        else:
            r1 = p.add_run()
            r1.text = item
            r1.font.name = FONT_MAIN
            r1.font.size = Pt(size)
            r1.font.color.rgb = color
    return tb


def add_picture_fit(slide, path, x, y, w, h, caption=None, border_color=CARD_BORDER,
                    bg_fill=RGBColor(0x0F, 0x17, 0x2A), crop_box=None):
    """Place an image centered inside (x, y, w, h) preserving aspect ratio, with crisp frame & optional bottom caption.
    crop_box: optional normalized (left, top, right, bottom) tuple in 0..1 to crop source before embedding.
    """
    cap_h = 0.26 if caption else 0.0
    box_h = h - cap_h
    add_rect(slide, x, y, w, h, fill=bg_fill, border=border_color, border_pt=1.0, rounded=False)
    use_path = path
    if os.path.exists(path):
        with Image.open(path) as im:
            if crop_box is not None:
                iw0, ih0 = im.size
                l = int(round(iw0 * crop_box[0]))
                t = int(round(ih0 * crop_box[1]))
                r = int(round(iw0 * crop_box[2]))
                b = int(round(ih0 * crop_box[3]))
                cropped = im.crop((l, t, r, b))
                cname = f"{os.path.splitext(os.path.basename(path))[0]}_{l}_{t}_{r}_{b}.png"
                use_path = os.path.join(CROP_CACHE_DIR, cname)
                cropped.save(use_path)
                iw, ih = cropped.size
            else:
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
        slide.shapes.add_picture(use_path, Inches(px), Inches(py), width=Inches(pw), height=Inches(ph))
    if caption:
        add_rect(slide, x, y + box_h, w, cap_h, fill=RGBColor(0x13, 0x27, 0x4F), border=None)
        add_textbox(slide, x + 0.05, y + box_h + 0.01, w - 0.10, cap_h - 0.02,
                    caption, size=9.2, bold=False, color=WHITE, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)


def add_pill(slide, x, y, w, h, text, fill=IUH_BLUE, text_color=WHITE, size=10.5, bold=True, border=None):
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


def add_card(slide, x, y, w, h, title=None, accent=IUH_BLUE, fill=CARD_BG, border=CARD_BORDER, title_size=13.5):
    add_rect(slide, x, y, w, h, fill=fill, border=border, border_pt=1.0, rounded=True, radius=0.05)
    add_rect(slide, x, y, w, 0.07, fill=accent, border=None, rounded=False)
    if title:
        add_textbox(slide, x + 0.12, y + 0.11, w - 0.24, 0.32, title,
                    size=title_size, bold=True, color=accent)


def add_table(slide, x, y, w, h, headers, rows, col_widths=None, highlight_row=None, font_size=10.5):
    nrows = len(rows) + 1
    ncols = len(headers)
    tbl_shape = slide.shapes.add_table(nrows, ncols, Inches(x), Inches(y), Inches(w), Inches(h))
    tbl = tbl_shape.table
    if col_widths:
        for i, cw in enumerate(col_widths):
            tbl.columns[i].width = Inches(cw)
    # Header row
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
    # Body rows
    for ri, row in enumerate(rows):
        is_hi = (highlight_row is not None and ri == highlight_row)
        bg = TABLE_HI if is_hi else (WHITE if ri % 2 == 0 else TABLE_ALT)
        for c, val in enumerate(row):
            cell = tbl.cell(ri + 1, c)
            cell.fill.solid()
            cell.fill.fore_color.rgb = bg
            cell.vertical_anchor = MSO_ANCHOR.MIDDLE
            cell.margin_left = cell.margin_right = Inches(0.06)
            cell.margin_top = cell.margin_bottom = Inches(0.03)
            p = cell.text_frame.paragraphs[0]
            p.alignment = PP_ALIGN.CENTER if c > 0 else PP_ALIGN.LEFT
            r = p.add_run()
            r.text = str(val)
            r.font.name = FONT_MAIN
            r.font.size = Pt(font_size)
            r.font.bold = is_hi or (c == 0)
            r.font.color.rgb = IUH_NAVY if (is_hi or c == 0) else TEXT_DARK
    return tbl_shape


def new_content_slide(prs, slide_num, section_tag, title, subtitle=None):
    """Create a slide from IUH White Content layout (Layout[1] 'Title and Content') with consistent header, safe margins, and native blue-pill footer."""
    slide = prs.slides.add_slide(prs.slide_layouts[1])
    # Remove default template placeholders so our structured cards & footer never collide with them
    for ph in list(slide.placeholders):
        sp = ph._element
        sp.getparent().remove(sp)

    # Section tag pill + single-line Slide Title cleanly below IUH royal-blue top banner (y = 1.24..1.94)
    add_pill(slide, 0.52, 1.29, 2.02, 0.28, section_tag.upper(), fill=IUH_GOLD_BG, text_color=IUH_BLUE, size=9.4, bold=True, border=IUH_GOLD)
    add_textbox(slide, 2.64, 1.23, 9.50, 0.40, title, size=18.5, bold=True, color=IUH_BLUE, valign=MSO_ANCHOR.MIDDLE)
    if subtitle:
        add_textbox(slide, 0.52, 1.65, 11.62, 0.26, subtitle, size=11.0, italic=False, color=TEXT_MUTED)
        rule_y = 1.95
    else:
        rule_y = 1.72
    add_rect(slide, 0.52, rule_y, 11.62, 0.025, fill=IUH_GOLD)
    add_rect(slide, 0.52, rule_y, 2.40, 0.025, fill=IUH_BLUE)

    # Native footer inside IUH bottom-left blue rounded bar (y=6.88..7.38) + page number badge on bottom-right white area
    add_textbox(slide, 0.48, 6.96, 6.80, 0.36,
                "AR_Transformer_Gundam  ·  Đồ án Chuyên ngành CNTT  ·  ĐH Công nghiệp TP.HCM (IUH)",
                size=10, bold=False, color=FOOTER_LIGHT, valign=MSO_ANCHOR.MIDDLE)
    add_pill(slide, 11.15, 6.95, 0.98, 0.34, f"{slide_num:02d} / {TOTAL_SLIDES:02d}",
             fill=IUH_BLUE, text_color=WHITE, size=10.5, bold=True)
    return slide


def build_all():
    prs = Presentation(TPL_PATH)
    clear_template_slides(prs)

    # =========================================================================
    # SLIDE 1 — TRANG BÌA (Official IUH Title Slide — Layout[0])
    # =========================================================================
    s1 = prs.slides.add_slide(prs.slide_layouts[0])
    for ph in list(s1.placeholders):
        sp = ph._element
        sp.getparent().remove(sp)

    # Left-side structured title block on the bright IUH campus watermark background
    add_pill(s1, 0.65, 1.38, 4.35, 0.36, "ĐỒ ÁN CHUYÊN NGÀNH / TỐT NGHIỆP  ·  2026",
             fill=IUH_BLUE, text_color=WHITE, size=11, bold=True)
    add_textbox(s1, 0.65, 1.88, 6.80, 0.72, "AR_TRANSFORMER_GUNDAM",
                size=34, bold=True, color=IUH_NAVY)
    add_rect(s1, 0.65, 2.62, 2.40, 0.07, fill=IUH_GOLD)
    add_textbox(s1, 0.65, 2.82, 6.65, 1.05,
                "Xây dựng Game Chiến đấu Gundam 3D đánh theo lượt đa chiến trường — Tích hợp Deep Learning (Bot AI ONNX & Cử chỉ tay), Boss Audition Domain và Online Cloud 4P",
                size=15.5, bold=False, color=TEXT_DARK, line_spacing=1.25)

    # 4 core tech pills (2x2)
    techs = [
        ("Unity 6 · URP 17.5", IUH_BLUE),
        ("Unity Inference Engine (ONNX)", IUH_SKY),
        ("PyTorch PPO+GRU · MediaPipe", GREEN),
        ("FastAPI Cloud WebSocket 4P", IUH_GOLD),
    ]
    for i, (lbl, col) in enumerate(techs):
        col_i = i % 2
        row_i = i // 2
        add_pill(s1, 0.65 + col_i * 3.25, 4.02 + row_i * 0.46, 3.10, 0.36, lbl,
                 fill=WHITE, text_color=col, size=10.5, bold=True, border=col)

    # Student / Instructor metadata card at bottom-left
    add_card(s1, 0.65, 5.12, 6.55, 1.82, title="THÔNG TIN THỰC HIỆN ĐỒ ÁN", accent=IUH_BLUE, fill=WHITE)
    add_bullets(s1, 0.78, 5.56, 6.30, 1.32, [
        ("Sinh viên thực hiện: ", "[Họ và tên Sinh viên — MSSV]"),
        ("Giảng viên hướng dẫn: ", "[Học vị, Họ và tên GVHD]"),
        ("Đơn vị đào tạo: ", "Khoa Công nghệ Thông tin — Đại học Công nghiệp TP.HCM (IUH)"),
    ], size=12, space_after=5)

    # Right hero showcase collage (1 large Hangar 3D + 2 crisp mini shots) with sleek IUH gold/blue frame
    add_rect(s1, 7.50, 1.40, 5.20, 5.54, fill=WHITE, border=IUH_BLUE, border_pt=2.0, rounded=True, radius=0.04)
    add_picture_fit(s1, img_path("Slide03_TrangChu_SanhCho.png"), 7.64, 1.54, 4.92, 2.86,
                    caption="Sảnh Hangar 3D & Unicorn Gundam thực tế trong Unity 6", border_color=IUH_GOLD)
    add_picture_fit(s1, img_path("Slide08_Map_VuTru_Orbital.png"), 7.64, 4.48, 2.40, 1.64,
                    caption="Chiến trường Vũ trụ 360°", border_color=CARD_BORDER)
    aud_cover = DEST_AUDITION if os.path.exists(DEST_AUDITION) else img_path("Slide10_Map_NhaKho_Warehouse.png")
    add_picture_fit(s1, aud_cover, 10.16, 4.48, 2.40, 1.64,
                    caption="Boss Audition Warehouse", border_color=CARD_BORDER)
    add_textbox(s1, 7.64, 6.22, 4.92, 0.60,
                "6 Chiến trường 3D · 3 Gundam chơi được · 6 Boss 3D\nBot AI PPO+GRU ONNX · Boss Audition Warehouse Sector 09",
                size=10.5, bold=True, color=IUH_BLUE, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)
    add_notes(s1, "Kính chào quý Thầy Cô Hội đồng chấm đồ án Trường ĐH Công nghiệp TP.HCM. Hôm nay em xin trình bày đồ án AR_Transformer_Gundam: tựa game chiến đấu Gundam 3D đánh theo lượt đa chiến trường trên Unity 6, tích hợp 2 hệ thống Deep Learning chạy thật (Bot AI PPO+GRU ONNX và Nhận diện cử chỉ tay), cơ chế Boss cuối Audition Domain tại Warehouse Sector 09 và kết nối Online 4 người.")

    # =========================================================================
    # SLIDE 2 — TỔNG QUAN TRÒ CHƠI & VÒNG LẶP GAMEPLAY
    # =========================================================================
    s2 = new_content_slide(prs, 2, "01 · TỔNG QUAN",
                           "TỔNG QUAN TRÒ CHƠI & VÒNG LẶP GAMEPLAY",
                           "Sản phẩm hoàn thiện trọn vòng lặp chơi game kết hợp Deep Learning chạy thực tế & Đồng bộ Cloud Online")

    # Top 4-step Gameplay Loop horizontal flow (y=2.10..3.32)
    steps = [
        ("BƯỚC 1", "Sảnh & Trang bị", "Xoay 360°, chọn 1/3 Gundam,\nlắp Modules & mua đồ Shop", IUH_BLUE),
        ("BƯỚC 2", "Chế độ & Map", "Orbital · Training · Challenge\n6 Map 3D & Online 4P", IUH_SKY),
        ("BƯỚC 3", "Chiến đấu 3D", "Đánh theo lượt, 4 kỹ năng,\nParry/Dodge thời gian thực", GREEN),
        ("BƯỚC 4", "Audition & Shop", "≤50% HP nhảy 15s Warehouse,\nnhận Credits/F-Core nâng cấp", IUH_GOLD),
    ]
    for i, (num, st_title, desc, col) in enumerate(steps):
        sx = 0.52 + i * 2.98
        add_card(s2, sx, 2.10, 2.68, 1.24, title=f"{num} · {st_title}", accent=col, fill=CARD_BG, title_size=11.0)
        add_textbox(s2, sx + 0.10, 2.54, 2.48, 0.72, desc, size=10.4, color=TEXT_DARK)
        if i < 3:
            arr = s2.shapes.add_shape(MSO_SHAPE.RIGHT_ARROW, Inches(sx + 2.71), Inches(2.56), Inches(0.24), Inches(0.28))
            arr.fill.solid(); arr.fill.fore_color.rgb = IUH_GOLD; arr.line.fill.background()

    # Bottom 2 balanced columns (y=3.50..6.54)
    add_card(s2, 0.52, 3.50, 5.70, 3.04, title="TRẢI NGHIỆM GAMEPLAY CỐT LÕI", accent=IUH_BLUE, fill=WHITE, title_size=12.5)
    add_bullets(s2, 0.66, 3.94, 5.42, 2.50, [
        ("Thể loại chiến thuật 3D: ", "Đánh theo lượt (1v1, 1v3) kết hợp phản xạ Né (Dodge) / Đỡ (Parry) thời gian thực, camera xoay tự do 360°."),
        ("3 Gundam chơi được trọn bộ: ", "Unicorn, Strike Rouge Ootori và Extreme Gundam (EXA) — mỗi mẫu có 4 kỹ năng, animation & VFX riêng."),
        ("Hệ sinh thái đầy đủ: ", "6 chiến trường 3D (30 màn), Challenge (Easy → Boss cuối), Training luyện tập, Kho đồ, Modules và Cửa hàng."),
        ("Chơi trực tuyến (Online 4P): ", "Tạo phòng / Invite Code chơi Co-op đánh Boss & PvP Arena đồng bộ HP/Armor realtime qua Cloud Server."),
    ], size=10.8, space_after=4, line_spacing=1.14)

    add_card(s2, 6.44, 3.50, 5.70, 3.04, title="ĐIỂM NỔI BẬT KỸ THUẬT & AI CỦA ĐỒ ÁN", accent=IUH_GOLD, fill=IUH_GOLD_BG, title_size=12.5)
    add_bullets(s2, 6.58, 3.94, 5.42, 2.50, [
        ("Bot AI Deep Learning ONNX: ", "Huấn luyện PPO + Unrolled GRU (247,6 KB) & AlphaZero (310,3 KB), suy luận trực tiếp trong Unity qua Inference Engine 2.6."),
        ("Tiến hóa qua 30 cấp độ: ", "Chỉ 1 tệp ONNX duy nhất nhưng tự mở khóa 2→6 chiêu, đọc vị nhịp né người chơi và dựng khiên chống chiêu cuối."),
        ("Final Boss & Audition Domain: ", "Boss Map 6 (Full Armor Unicorn) ở ≤50% HP kéo người chơi vào Warehouse Sector 09 đấu nhịp điệu Audition 15 giây."),
        ("Deep Learning Cử chỉ tay: ", "MediaPipe 21 khớp + MLP (99,44%) / LSTM (98,99%) xuất TFLite chạy dưới 0,1 ms, sẵn sàng điều khiển không chạm."),
    ], size=10.8, bullet_color=IUH_GOLD, space_after=4, line_spacing=1.14)
    add_notes(s2, "Slide này tóm tắt vòng lặp gameplay 4 bước và 4 điểm nổi bật kỹ thuật: Bot AI Deep Learning ONNX chạy live offline trong Unity, Boss Map 6 Audition Domain tại Warehouse Sector 09, 3 nhân vật Gundam điều khiển được và đồng bộ Online Cloud 4 người.")

    # =========================================================================
    # SLIDE 3 — SẢNH CHỜ HANGAR 3D & GIAO DIỆN CHỌN CHẾ ĐỘ
    # =========================================================================
    s3 = new_content_slide(prs, 3, "02 · HỆ SINH THÁI",
                           "SẢNH CHỜ HANGAR 3D & MÀN HÌNH CHỌN CHẾ ĐỘ BATTLE",
                           "Trung tâm điều khiển trực quan với Hangar 3D tương tác 360° và Bản đồ Hologram chiến thuật")

    add_picture_fit(s3, img_path("Slide03_TrangChu_SanhCho.png"), 0.52, 2.10, 6.85, 3.84,
                    caption="Sảnh chính HomeLobby — Hangar 3D xoay 360°, thanh điều hướng & ví Credits / Crystals")
    # 3 crisp highlight badges directly below Hangar showcase
    s3_badges = [
        ("XOAY HANGAR 360°", "Zoom & ngắm chi tiết giáp", IUH_BLUE),
        ("BẢN ĐỒ HOLOGRAM", "Chọn nhanh đủ 6 Map 3D", IUH_SKY),
        ("CLOUD SYNC LIVE", "Lưu tiến trình & PvP 4P", GREEN),
    ]
    for i, (bt, bd, bcol) in enumerate(s3_badges):
        bx = 0.52 + i * 2.33
        add_card(s3, bx, 6.02, 2.19, 0.54, fill=CARD_BG, accent=bcol)
        add_textbox(s3, bx + 0.06, 6.09, 2.07, 0.20, bt, size=9.2, bold=True, color=bcol, align=PP_ALIGN.CENTER)
        add_textbox(s3, bx + 0.06, 6.29, 2.07, 0.22, bd, size=8.6, color=TEXT_MUTED, align=PP_ALIGN.CENTER)

    add_card(s3, 7.56, 2.10, 4.58, 2.00, title="SẢNH CHỜ HANGAR 3D", accent=IUH_BLUE, fill=WHITE, title_size=12.2)
    add_bullets(s3, 7.68, 2.52, 4.34, 1.50, [
        ("Tương tác 3D trực tiếp: ", "Kéo chuột xoay 360°, cuộn zoom quanh mô hình Gundam có animation thở sống động."),
        ("Điều hướng thống nhất: ", "HOME · BATTLE · STRIKER · MODULES · INVENTORY · SHOP · SETTINGS."),
        ("Tự động đồng bộ Cloud: ", "Tài khoản, Credits, F-Core và tiến trình tự động lưu lên server."),
    ], size=10.6, space_after=3, line_spacing=1.12)

    add_card(s3, 7.56, 4.22, 4.58, 2.34, title="MÀN HÌNH BATTLE (3 CHẾ ĐỘ + PVP 4P)", accent=IUH_SKY, fill=IUH_SKY_BG, title_size=12.0)
    add_bullets(s3, 7.68, 4.64, 4.34, 1.84, [
        ("01 ORBITAL FRONTIER: ", "5 màn vũ trụ (LV 26–30) kết thúc bằng Boss Map 6."),
        ("02 TRAINING: ", "Chọn 1/6 pin Hologram tập tự do (5/5 Burst, Heal, Reset)."),
        ("03 CHALLENGE: ", "Chinh phạt 6 Map Easy → Boss + Audition Warehouse."),
        ("ONLINE PVP ARENA · 4P: ", "Tạo / nhập Invite Code 4 ký tự đấu trực tuyến 4 người."),
    ], size=10.4, bullet_color=IUH_SKY, space_after=3, line_spacing=1.12)
    add_notes(s3, "Màn hình HomeLobby đặt Gundam giữa Hangar công nghiệp 3D cho phép xoay ngắm 360 độ. Khi vào mục BATTLE, bản đồ Hologram hiển thị đủ 6 chiến trường cùng 3 chế độ gọn gàng (Orbital Frontier, Training, Challenge) và nút Online PvP Arena 4 người.")

    # =========================================================================
    # SLIDE 4 — 3 GUNDAM CHƠI ĐƯỢC, KHO ĐỒ & NÂNG CẤP MODULES
    # =========================================================================
    s4 = new_content_slide(prs, 4, "02 · NHÂN VẬT",
                           "HỆ THỐNG 3 GUNDAM CHƠI ĐƯỢC, KHO ĐỒ & MODULES",
                           "Mở rộng đội hình 3 Gundam đầy đủ kỹ năng chiến đấu, kết hợp hệ thống nâng cấp & trang bị đồng bộ")

    add_picture_fit(s4, img_path("Slide04_ChonGundam_Striker.png"), 0.52, 2.10, 5.72, 2.50,
                    caption="Màn hình GUNDAM ROSTER (03/03) — Xem trước 3D, chỉ số & trang bị ngay")
    add_picture_fit(s4, img_path("Slide04_KhoDo_Inventory.png"), 6.42, 2.10, 5.72, 2.50,
                    caption="Kho đồ Inventory, Cửa hàng Shop & lắp Modules cộng thẳng chỉ số chiến đấu",
                    crop_box=(0.0, 0.335, 1.0, 0.675))

    # 3 Hero Cards across the bottom (y=4.74..6.54)
    heroes = [
        ("01 · UNICORN GUNDAM", "RX-0 · BALANCED ATTACKER",
         "HP 650 · ARM 190 · ATK 110 · SPD 146\nSkill: Twin Vulcan, Psycho-Frame Awakening,\nBeam Magnum, Psycho-Frame Full Burst", IUH_BLUE),
        ("02 · STRIKE ROUGE OOTORI", "MBF-02 · RANGED ASSAULT",
         "HP 450 · ARM 145 · ATK 100 · SPD 157\nSkill: V-Fin Pulse, Anti-Ship Blade,\nOotori Missiles (AOE), Full Burst", CRIMSON),
        ("03 · EXTREME GUNDAM (EXA)", "EXA / ECLIPSE · PRISM STRIKER",
         "HP 560 · ARM 155 · ATK 100 · SPD 145\nSkill: EXA Pulse (Lock), Resonance Guard,\nPrism Crossfire (AOE), EXA Full Burst", IUH_SKY),
    ]
    for i, (hname, hrole, hdesc, col) in enumerate(heroes):
        hx = 0.52 + i * 3.92
        add_card(s4, hx, 4.74, 3.78, 1.80, title=hname, accent=col, fill=CARD_BG, title_size=12.2)
        add_textbox(s4, hx + 0.12, 5.14, 3.54, 0.24, hrole, size=9.8, bold=True, color=TEXT_MUTED)
        add_textbox(s4, hx + 0.12, 5.40, 3.54, 1.06, hdesc, size=10.5, color=TEXT_DARK, line_spacing=1.22)
    add_notes(s4, "Đồ án hỗ trợ 3 Gundam chơi được hoàn chỉnh với bộ 4 kỹ năng, animation và hiệu ứng riêng gồm Unicorn, Strike Rouge Ootori và nhân vật thứ 3 mới tích hợp là Extreme Gundam (EXA). Người chơi kiếm Credits và F-Core sau mỗi trận để mua vật phẩm và nâng cấp Modules tăng trực tiếp HP, Armor, ATK, SPD.")

    # =========================================================================
    # SLIDE 5 — CHIẾN ĐẤU 3D THEO LƯỢT & PHẢN XẠ THỜI GIAN THỰC
    # =========================================================================
    s5 = new_content_slide(prs, 5, "03 · CHIẾN ĐẤU",
                           "CƠ CHẾ CHIẾN ĐẤU 3D THEO LƯỢT & PHẢN XẠ THỜI GIAN THỰC",
                           "Kết hợp chiều sâu chiến thuật Burst Economy (0–5) với nhịp phản xạ Né / Đỡ đòn giàu kịch tính")

    # 3 Combat Moment Screenshots
    imgs_s5 = [
        ("Slide05_ChienDau_KiemAnhSang.png", "Tấn công cận chiến — Chém kiếm ánh sáng áp sát"),
        ("Slide05_ChienDau_BanSung.png", "Tấn công tầm xa — Pháo Beam năng lượng phá giáp"),
        ("Slide05_ChienDau_NeDon.png", "Lượt địch — Canh nhịp phản xạ Parry / Dodge"),
    ]
    for i, (fn, cap) in enumerate(imgs_s5):
        add_picture_fit(s5, img_path(fn), 0.52 + i * 3.92, 2.12, 3.78, 2.38, caption=cap)

    add_card(s5, 0.52, 4.62, 6.20, 1.92, title="LƯỢT NGƯỜI CHƠI — HỆ THỐNG BURST & 4 KỸ NĂNG", accent=IUH_BLUE, fill=WHITE, title_size=12.0)
    add_bullets(s5, 0.66, 5.04, 5.92, 1.44, [
        ("Khởi đầu 2 Burst (tối đa 5): ", "Mỗi cuối lượt cộng +1 Burst; dùng Skill 1 (0 Burst) cộng thêm +1 Burst để tích nhịp."),
        ("Phân tầng chiến thuật: ", "[1] Đánh thường (0B) · [2] Kỹ năng / Buff giáp (1B) · [3] Hạng nặng / AOE phá giáp (2B) · [4] Chiêu cuối Full Burst (5B)."),
        ("Cơ chế Giáp (Armor Break): ", "Địch còn giáp giảm 50% sát thương HP; phá vỡ giáp (Armor = 0) gây choáng & nhận trọn 100% sát thương."),
    ], size=10.5, space_after=3, line_spacing=1.13)

    add_card(s5, 6.90, 4.62, 5.24, 1.92, title="LƯỢT ĐỊCH — PARRY / DODGE & CAMERA 360°", accent=IUH_GOLD, fill=IUH_GOLD_BG, title_size=12.0)
    add_bullets(s5, 7.04, 5.04, 4.96, 1.44, [
        ("Parry [Q/D] (cửa sổ 0,20s): ", "Bật khiên I-Field; nếu DEF×1,25 > ATK địch sẽ chặn 100% sát thương (Perfect Block), ngược lại giảm 50%."),
        ("Dodge [E/A] (cửa sổ 0,40s): ", "Tự động né 100% nếu SPD cao hơn địch; giúp game đánh theo lượt vẫn mang nhịp điệu hành động."),
        ("Camera sau lưng Gundam: ", "Đặt lệch vai phải bao quát đội hình địch; giữ chuột phải xoay 360° & cuộn zoom tự do."),
    ], size=10.5, bullet_color=IUH_GOLD, space_after=3, line_spacing=1.13)
    add_notes(s5, "Hệ thống chiến đấu kết hợp giữa tính toán tài nguyên Burst (0 đến 5) và kỹ năng phản xạ Parry/Dodge đúng nhịp khi địch ra đòn. Người chơi phải cân bằng giữa phá giáp Armor Break để nhân đôi sát thương và giữ Burst tung chiêu cuối.")

    # =========================================================================
    # SLIDE 6 — ĐIỂM NHẤN THỊ GIÁC: CHIÊU CUỐI & BẢN ĐỒ CHIẾN DỊCH 30 MÀN
    # =========================================================================
    s6 = new_content_slide(prs, 6, "03 · ĐIỂM NHẤN",
                           "CHIÊU CUỐI ĐIỆN ẢNH & CHIẾN DỊCH 6 KHU VỰC (30 MÀN)",
                           "Hiệu ứng chiêu cuối đa góc quay kết nối trực tiếp vào tiến trình 30 màn chơi tăng dần độ khó")

    add_picture_fit(s6, img_path("Slide06_ChieuCuoi_BayCao.png"), 0.52, 2.12, 3.74, 2.75,
                    caption="Bước 1: Kích hoạt phản lực bay vọt lên không trung")
    add_picture_fit(s6, img_path("Slide06_ChieuCuoi_EarthPrison.png"), 4.40, 2.12, 3.74, 2.75,
                    caption="Bước 2: Triển khai lồng sét Earth Prison (5 nhịp AOE)")
    add_picture_fit(s6, img_path("Slide07_BanDoTheGioi_2D.png"), 8.28, 2.12, 3.86, 2.75,
                    caption="Bản đồ Thế giới 2D — 6 chiến tuyến × 5 màn = 30 Level")

    # 3 KPI Highlight Cards at bottom (y=5.02..6.54)
    kpis = [
        ("360 DMG AOE · 5 NHỊP", "Chiêu cuối Earth Prison & Full Burst",
         "Vòm năng lượng giam giữ toàn đội hình địch;\nBot Deep AI biết bật khiên phòng thủ trước chiêu này.", IUH_BLUE),
        ("6 MAP 3D · 30 LEVEL", "Tiến trình độ khó tăng tiến liên tục",
         "City Street → Warehouse → Desert → Harbor\n→ Volcanic Caldera → Orbital Frontier Boss.", IUH_SKY),
        ("6 MODEL BOSS 3D RIÊNG", "Bộ Boss & đối thủ đa dạng kỹ năng",
         "Full Armor Unicorn, Sky Defender, Justice,\nKamiki Burning, Hao Ling & Blue Flame.", GREEN),
    ]
    for i, (big, sub, body, col) in enumerate(kpis):
        kx = 0.52 + i * 3.92
        add_card(s6, kx, 5.02, 3.78, 1.52, fill=CARD_BG, accent=col)
        add_textbox(s6, kx + 0.12, 5.14, 3.54, 0.36, big, size=15.5, bold=True, color=col)
        add_textbox(s6, kx + 0.12, 5.49, 3.54, 0.24, sub, size=10.8, bold=True, color=IUH_NAVY)
        add_textbox(s6, kx + 0.12, 5.75, 3.54, 0.72, body, size=10.2, color=TEXT_DARK)
    add_notes(s6, "Chiêu cuối điện ảnh mang lại cao trào thị giác khi Gundam bay lên và tung đòn diện rộng 5 nhịp. Toàn bộ chiến dịch trải dài trên 6 bản đồ 3D tương ứng 30 cấp độ, đồng thời tích hợp bộ 6 model Boss 3D hoàn chỉnh có hoạt ảnh và kỹ năng riêng.")

    # =========================================================================
    # SLIDE 7 — QUY TRÌNH 7 BƯỚC XÂY DỰNG 1 MAP 3D & THU THẬP PACKAGE
    # =========================================================================
    s7 = new_content_slide(prs, 7, "04 · MAP PIPELINE",
                           "QUY TRÌNH 7 BƯỚC XÂY DỰNG MAP 3D & THU THẬP PACKAGE",
                           "Chuẩn hóa sản xuất từ khâu thu thập tài nguyên, chuyển URP 17.5 đến dựng cảnh tự động bằng C# Builder")

    # 7-step visual pipeline (Row 1: steps 1..4, Row 2: steps 5..7)
    pipe_r1 = [
        ("B1", "Quy hoạch làn đấu", "Chốt tỷ lệ Gundam 18m,\nkhoảng trống 8–10m ở tâm"),
        ("B2", "Thu thập Package", "4 nguồn: Asset Store, NASA,\nBlender/GLB, Code Procedural"),
        ("B3", "Chuyển Shader URP", "Chống lỗi hồng Shader:\nConvert sang URP 17.5 Lit"),
        ("B4", "Dựng bằng C# Builder", "Kitbashing tự động + giữ\nPrefab sạch dễ bảo trì"),
    ]
    for i, (tag, t, d) in enumerate(pipe_r1):
        px = 0.52 + i * 2.94
        add_card(s7, px, 2.10, 2.72, 1.18, title=f"{tag} · {t}", accent=IUH_BLUE, fill=CARD_BG, title_size=11)
        add_textbox(s7, px + 0.10, 2.52, 2.52, 0.70, d, size=10, color=TEXT_DARK)
        if i < 3:
            a = s7.shapes.add_shape(MSO_SHAPE.RIGHT_ARROW, Inches(px + 2.74), Inches(2.55), Inches(0.18), Inches(0.24))
            a.fill.solid(); a.fill.fore_color.rgb = IUH_GOLD; a.line.fill.background()

    pipe_r2 = [
        ("B5", "Ánh sáng & Shader riêng", "Lava Advection, Quang học\nđáy biển 42m, Skybox 360°", IUH_SKY),
        ("B6", "Neo Camera & Battle", "Gắn StoryArenaHost, điểm\nđứng, freeOrbit & RenderIdx", GREEN),
        ("B7", "Kiểm thử tự động", "Play Mode Verification:\n0 Error, 0 Pink, 0 Collider lỗi", IUH_GOLD),
    ]
    for i, (tag, t, d, col) in enumerate(pipe_r2):
        px = 0.52 + i * 3.92
        add_card(s7, px, 3.40, 3.68, 1.12, title=f"{tag} · {t}", accent=col, fill=WHITE, title_size=11)
        add_textbox(s7, px + 0.10, 3.80, 3.48, 0.66, d, size=10.2, color=TEXT_DARK)
        if i < 2:
            a = s7.shapes.add_shape(MSO_SHAPE.RIGHT_ARROW, Inches(px + 3.71), Inches(3.84), Inches(0.18), Inches(0.24))
            a.fill.solid(); a.fill.fore_color.rgb = IUH_GOLD; a.line.fill.background()

    # Compact summary table of the 6 Maps & Packages (y=4.64..6.54)
    add_table(s7, 0.52, 4.64, 11.62, 1.90,
              headers=["Map 3D", "Package / Nguồn tài nguyên chính", "Kỹ thuật đồ họa & Shader đặc trưng"],
              rows=[
                  ["01 · City Street", "Unity Urban / Abandoned Buildings + Road Kit", "Đại lộ 18m giữa cao ốc, ánh sáng đô thị & sương chiều sâu"],
                  ["02 · Warehouse Sector 09", "Sci-Fi Warehouse Kit (788 URP Renderers)", "Cầu thép vàng, 27–32 đèn — dùng cho cả Audition Domain"],
                  ["03 · Desert Outpost", "Desert Buildings + InfinitaStudio Mountains", "Hẻm núi đá đỏ Red Canyon, hạt bụi gió & nắng gắt"],
                  ["04 · Sunken Harbor", "Harbor Props + Submerged Cranes + Flora", "URP Renderer Index 1 quang học đáy biển 42m, đàn cá & bọt khí"],
                  ["05 · Volcanic Caldera", "Procedural Basalt Island + Custom Lava", "Shader Lava Advection chảy động không lặp + mây tro 360°"],
                  ["06 · Orbital Frontier", "NASA Earth Satellite + Sci-Fi Warships", "Không trọng lực freeOrbit 360°, Trái Đất tự xoay & thiên thạch"],
              ],
              col_widths=[2.35, 4.25, 5.02], font_size=9.4)
    add_notes(s7, "Để tạo ra 6 bản đồ chất lượng đồng đều và không lỗi shader, nhóm chuẩn hóa quy trình 7 bước: từ quy hoạch làn giao chiến tỷ lệ 18m, thu thập 4 nguồn package, chuyển toàn bộ vật liệu sang URP 17.5 để tránh lỗi hồng, dựng cảnh bằng C# Editor Builder, thiết lập ánh sáng/shader riêng cho từng bối cảnh rồi chạy script kiểm thử tự động.")

    # =========================================================================
    # SLIDE 8 — CHIẾN TRƯỜNG 3D (1): NÚI LỬA LAVA & NGOÀI VŨ TRỤ
    # =========================================================================
    s8 = new_content_slide(prs, 8, "04 · CHIẾN TRƯỜNG 3D",
                           "CHIẾN TRƯỜNG 3D (1): VOLCANIC CALDERA & ORBITAL FRONTIER",
                           "Hai chiến trường cao cấp ứng dụng Shader Advection động và chế độ bay không trọng lực freeOrbit 360°")

    # Top Horizontal Row: Map 05 Volcanic Caldera (y=2.08..4.26)
    add_card(s8, 0.52, 2.08, 11.62, 2.18, fill=WHITE, accent=ORANGE)
    add_picture_fit(s8, img_path("Slide08_Map_NuiLua_Lava.png"), 0.64, 2.20, 3.65, 1.96,
                    caption="Giao chiến trên đảo đá basalt giữa hồ dung nham")
    add_picture_fit(s8, img_path("Slide08_Map_NuiLua_ToanCanh.png"), 4.39, 2.20, 3.22, 1.96,
                    caption="Toàn cảnh miệng núi lửa & mây tro 360°")
    add_textbox(s8, 7.76, 2.20, 4.26, 0.34, "MAP 05 · VOLCANIC CALDERA (NÚI LỬA LAVA)",
                size=12.0, bold=True, color=ORANGE)
    add_bullets(s8, 7.76, 2.58, 4.26, 1.56, [
        ("Shader Lava Advection: ", "Dung nham chảy biến dạng liên tục theo trường vận tốc, không lặp texture cứng."),
        ("Ánh sáng & Khí quyển: ", "Khói nhiệt bốc quanh hồ lava, ánh cam phản xạ trực tiếp lên giáp Gundam."),
        ("Cấp độ Chiến dịch: ", "Màn LV 21–25 (Challenge Extreme), tiền đề trước Boss Map 6."),
    ], size=10.3, bullet_color=ORANGE, space_after=4, line_spacing=1.14)

    # Bottom Horizontal Row: Map 06 Orbital Frontier (y=4.36..6.54)
    add_card(s8, 0.52, 4.36, 11.62, 2.18, fill=WHITE, accent=IUH_SKY)
    add_picture_fit(s8, img_path("Slide08_Map_VuTru_Orbital.png"), 0.64, 4.48, 3.65, 1.96,
                    caption="Chiến đấu không trọng lực trước Trái Đất tự xoay")
    add_picture_fit(s8, img_path("Slide08_Map_VuTru_ToanCanh.png"), 4.39, 4.48, 3.22, 1.96,
                    caption="Hạm đội chiến hạm, tiểu hành tinh & thiên thạch")
    add_textbox(s8, 7.76, 4.48, 4.26, 0.34, "MAP 06 · ORBITAL FRONTIER (VŨ TRỤ — BOSS)",
                size=12.0, bold=True, color=IUH_SKY)
    add_bullets(s8, 7.76, 4.86, 4.26, 1.56, [
        ("Camera freeOrbit 360°: ", "Bỏ hoàn toàn mặt đất, cho phép xoay camera cả trên lẫn dưới đội hình."),
        ("Trái Đất vệ tinh NASA: ", "Quả địa cầu tự xoay kèm hạm đội chiến hạm & vệt thiên thạch bay lướt."),
        ("Sân đấu Boss cuối (LV 26–30): ", "Đối đầu Full Armor Unicorn // Overlord kích hoạt Audition Domain."),
    ], size=10.3, bullet_color=IUH_SKY, space_after=4, line_spacing=1.14)
    add_notes(s8, "Hai chiến trường ấn tượng nhất: Volcanic Caldera dùng shader lava advection chảy thực tế và bầu trời mây tro 360 độ; còn Orbital Frontier loại bỏ hoàn toàn mặt đất để Gundam chiến đấu không trọng lực trước Trái Đất vệ tinh NASA tự xoay — đây cũng là sân đấu của Boss cuối Map 6.")

    # =========================================================================
    # SLIDE 9 — CHIẾN TRƯỜNG 3D (2): CẢNG CHÌM ĐÁY BIỂN & TIỀN ĐỒN SA MẠC
    # =========================================================================
    s9 = new_content_slide(prs, 9, "04 · CHIẾN TRƯỜNG 3D",
                           "CHIẾN TRƯỜNG 3D (2): SUNKEN HARBOR & DESERT OUTPOST",
                           "Hai bối cảnh tương phản mạnh giữa quang học đáy biển 42m và nắng gắt hẻm núi đá đỏ Red Canyon")

    # Top Horizontal Row: Map 04 Sunken Harbor (y=2.08..4.26)
    add_card(s9, 0.52, 2.08, 11.62, 2.18, fill=WHITE, accent=IUH_SKY)
    add_picture_fit(s9, img_path("Slide09_Map_DayBien_Harbor.png"), 0.64, 2.20, 3.65, 1.96,
                    caption="Đáy biển sâu 42m với cần cẩu cảng đổ nát & rong biển")
    add_picture_fit(s9, img_path("Slide09_Map_DayBien_MatNuoc.png"), 4.39, 2.20, 3.22, 1.96,
                    caption="Góc ngước lên mặt sóng xuyên sáng & tia caustics")
    add_textbox(s9, 7.76, 2.20, 4.26, 0.34, "MAP 04 · SUNKEN HARBOR (ĐÁY BIỂN 42M)",
                size=12.0, bold=True, color=IUH_SKY)
    add_bullets(s9, 7.76, 2.58, 4.26, 1.56, [
        ("URP Renderer riêng (Index 1): ", "Mô phỏng hấp thụ quang phổ RGB dưới độ sâu 42m và ánh sáng xuyên sóng."),
        ("Sinh động môi trường: ", "Đàn cá bơi, rong biển đung đưa, bọt khí nổi & bụi cát bùng khi tiếp đất."),
        ("Cấp độ Chiến dịch (LV 16–20): ", "Bot AI mở khóa chiến thuật kết hợp GuardBreak & TacticalGuard."),
    ], size=10.3, bullet_color=IUH_SKY, space_after=4, line_spacing=1.14)

    # Bottom Horizontal Row: Map 03 Desert Outpost (y=4.36..6.54)
    add_card(s9, 0.52, 4.36, 11.62, 2.18, fill=WHITE, accent=IUH_GOLD)
    add_picture_fit(s9, img_path("Slide09_Map_SaMac_Desert.png"), 0.64, 4.48, 3.65, 1.96,
                    caption="Tiền đồn hoang mạc với kiến trúc gỗ-tôn & bụi gió")
    add_picture_fit(s9, img_path("Slide09_Map_SaMac_VachNui.png"), 4.39, 4.48, 3.22, 1.96,
                    caption="Vách núi đá sa thạch Red Canyon & nắng gắt")
    add_textbox(s9, 7.76, 4.48, 4.26, 0.34, "MAP 03 · DESERT OUTPOST (TIỀN ĐỒN SA MẠC)",
                size=12.0, bold=True, color=IUH_GOLD)
    add_bullets(s9, 7.76, 4.86, 4.26, 1.56, [
        ("Tông ánh sáng tương phản: ", "Nắng vàng gắt + đổ bóng mềm tách biệt hoàn toàn với các map tối/ẩm."),
        ("Cảnh quan Red Canyon: ", "Hẻm núi đá sa thạch tự nhiên kết hợp tiền đồn sa mạc & hạt cát gió thổi."),
        ("Cột mốc mở khóa AI (LV 11–15): ", "Mở dần cổng trí nhớ GRU (α > 0) giúp Bot bắt nhịp né đòn người chơi."),
    ], size=10.3, bullet_color=IUH_GOLD, space_after=4, line_spacing=1.14)
    add_notes(s9, "Sunken Harbor sử dụng URP Renderer tách biệt ở Index 1 để tái hiện sắc xanh quang học dưới độ sâu 42 mét và mặt sóng xuyên sáng. Đối lập hoàn toàn là Desert Outpost rực nắng giữa hẻm núi đá đỏ — nơi Bot AI bắt đầu mở khóa khả năng đọc vị người chơi.")

    # =========================================================================
    # SLIDE 10 — CHIẾN TRƯỜNG 3D (3): ĐÔ THỊ, NHÀ KHO SECTOR 09 & KHU PHỤ TRỢ
    # =========================================================================
    s10 = new_content_slide(prs, 10, "04 · CHIẾN TRƯỜNG 3D",
                            "CHIẾN TRƯỜNG 3D (3): ĐÔ THỊ, NHÀ KHO & SÀN LUYỆN TẬP",
                            "Hoàn thiện trọn bộ chiến trường đô thị — công nghiệp — không gian nghiên cứu với tỷ lệ Gundam 18m")

    grid_s10 = [
        (0.52, 2.08, "Slide10_Map_ThanhPho_City.png", "MAP 01 · CITY STREET (LV 1–5)",
         "Đại lộ đô thị 18m kẹp giữa hai dãy cao ốc hiện đại — màn khởi đầu làm quen chiến thuật."),
        (6.44, 2.08, "Slide10_Map_NhaKho_Warehouse.png", "MAP 02 · WAREHOUSE SECTOR 09",
         "Nhà kho Sci-Fi mái cao 20m, cầu thép vàng & 32 đèn — đồng thời là sàn nhảy Audition Boss."),
        (0.52, 4.36, "Slide10_Map_SanhHangar_MegaKit.png", "SÀN LUYỆN TẬP · SCI-FI HANGAR",
         "Không gian luyện tập & kiểm thử nhanh combo với đầy đủ công cụ +5 Burst, Heal, Reset."),
        (6.44, 4.36, "Slide10_Map_DaoNghienCuu_Biogear.png", "KHU KHÁM PHÁ · BIOGEAR LAB",
         "Đảo nghiên cứu công nghệ cao giữa biển với tháp năng lượng & mái vòm thử nghiệm."),
    ]
    for gx, gy, fn, gtitle, gdesc in grid_s10:
        add_card(s10, gx, gy, 5.70, 2.18, fill=CARD_BG, accent=IUH_BLUE)
        add_picture_fit(s10, img_path(fn), gx + 0.10, gy + 0.15, 3.16, 1.90)
        add_textbox(s10, gx + 3.36, gy + 0.18, 2.24, 0.50, gtitle, size=11.0, bold=True, color=IUH_BLUE)
        add_textbox(s10, gx + 3.36, gy + 0.74, 2.24, 1.30, gdesc, size=10.3, color=TEXT_DARK, line_spacing=1.20)
    add_notes(s10, "Hoàn thiện bộ môi trường 3D là City Street làm màn khởi đầu, Warehouse Sector 09 vừa là Map 2 vừa được chọn làm sàn đấu không gian riêng cho chế độ Audition của Boss, cùng các khu luyện tập Hangar và đảo nghiên cứu Biogear Lab.")

    # =========================================================================
    # SLIDE 11 — DEEP LEARNING (1): NHẬN DIỆN CỬ CHỈ BÀN TAY
    # =========================================================================
    s11 = new_content_slide(prs, 11, "05 · DEEP LEARNING (1)",
                            "DEEP LEARNING (1): NHẬN DIỆN CỬ CHỈ TAY (MEDIAPIPE + TFLITE)",
                            "Nhận diện thời gian thực dưới 0,1 ms từ 21 điểm khớp tay chuẩn hóa — sẵn sàng điều khiển không chạm")

    # Left visuals: Confusion Matrices + Train/Val Accuracy & Loss curves
    add_picture_fit(s11, img_path("Slide11_HandGesture_Dark.png"), 0.52, 2.08, 5.56, 2.24,
                    caption="Ma trận nhầm lẫn (Confusion Matrix): MLP 99,44% & LSTM 98,99%")
    add_picture_fit(s11, img_path("Slide11_HandGesture_Plot2.png"), 0.52, 4.42, 5.56, 2.12,
                    caption="Đường cong hội tụ độ chính xác (Accuracy) & hàm mất mát (Loss)",
                    bg_fill=WHITE, crop_box=(0.0, 0.0, 0.672, 1.0))

    # Right column: Comparison table + 6-gesture mapping
    add_textbox(s11, 6.28, 2.08, 5.86, 0.28, "KẾT QUẢ HUẤN LUYỆN THỰC TẾ (~10.000 MẪU TỌA ĐỘ CHUẨN HÓA)",
                size=11.2, bold=True, color=IUH_BLUE)
    add_table(s11, 6.28, 2.40, 5.86, 1.48,
              headers=["Mô hình (TFLite)", "Đầu vào", "Accuracy", "Dung lượng", "Độ trễ"],
              rows=[
                  ["Model 1 · MLP", "4 cử chỉ tĩnh (42đ)", "99,44%", "8,9 KB", "0,03 ms"],
                  ["Model 2 · LSTM", "4 động tác (16 frame)", "98,99%", "54,5 KB", "0,08 ms"],
              ],
              col_widths=[1.55, 1.55, 0.96, 0.94, 0.86], highlight_row=0, font_size=10)

    add_card(s11, 6.28, 4.02, 5.86, 2.52, title="ÁNH XẠ 6 CỬ CHỈ TAY & ƯU ĐIỂM KIẾN TRÚC", accent=GREEN, fill=GREEN_BG)
    add_bullets(s11, 6.42, 4.46, 5.58, 2.00, [
        ("Tại sao dùng 21 khớp thay vì ảnh RGB? ", "Bất biến theo ánh sáng và phông nền phòng; giảm đầu vào còn 42 số thực nên model siêu nhẹ (<55 KB)."),
        ("4 cử chỉ tĩnh (MLP): ", "Xòe tay → Chém kiếm [1]  ·  Chỉ ngón → Bắn súng [2]  ·  Nắm tay → Phòng thủ [3]  ·  Ký hiệu OK → Chiêu cuối [4]."),
        ("2 cử chỉ động (LSTM): ", "Xoay ngón tay → Xoay Camera 360°  ·  Vẫy nhanh → Né đòn thời gian thực."),
        ("Đánh giá chống Overfitting: ", "Chia 75%/25% stratified, dùng Dropout, Confusion Matrix mọi lớp đều > 98,5%."),
    ], size=10.6, bullet_color=GREEN, space_after=4)
    add_notes(s11, "Ứng dụng Deep Learning đầu tiên là hệ thống nhận diện cử chỉ bàn tay. Thay vì đưa ảnh RGB nặng vào CNN, hệ thống dùng MediaPipe tách 21 điểm khớp tay chuẩn hóa theo cổ tay rồi đưa vào 2 mạng TFLite siêu nhẹ: MLP đạt 99,44% chỉ nặng 8,9 KB và LSTM chuỗi 16 khung hình đạt 98,99% nặng 54,5 KB, suy luận dưới 0,1 ms.")

    # =========================================================================
    # SLIDE 12 — DEEP LEARNING (2): KIẾN TRÚC BOT AI MẠNH DẦN QUA 30 LEVEL
    # =========================================================================
    s12 = new_content_slide(prs, 12, "06 · DEEP LEARNING (2)",
                            "DEEP LEARNING (2): KIẾN TRÚC BOT AI MẠNH DẦN QUA 30 LEVEL",
                            "Một tệp ONNX duy nhất (247,6 KB) chạy offline trong Unity 6 — vừa nhìn trận đấu hiện tại, vừa nhớ thói quen người chơi")

    # Top architecture diagram (3 boxes connected by arrows, y=2.08..3.68)
    add_card(s12, 0.52, 2.08, 3.62, 1.60, title="ĐẦU VÀO (OBSERVATION)", accent=IUH_BLUE, fill=CARD_BG, title_size=11.4)
    add_bullets(s12, 0.62, 2.50, 3.42, 1.12, [
        ("state[32]: ", "HP, Armor, Burst, Guard, Level/30, Map one-hot, đội hình."),
        ("opp_history[6×6]: ", "Ghi nhớ 6 lượt đánh/né/đỡ gần nhất của người chơi."),
        ("action_mask[6]: ", "Khóa chiêu chưa mở / đang hồi."),
    ], size=9.9, space_after=2, line_spacing=1.12)

    a1 = s12.shapes.add_shape(MSO_SHAPE.RIGHT_ARROW, Inches(4.20), Inches(2.74), Inches(0.26), Inches(0.30))
    a1.fill.solid(); a1.fill.fore_color.rgb = IUH_GOLD; a1.line.fill.background()

    add_card(s12, 4.52, 2.08, 3.74, 1.60, title="MẠNG PPO + UNROLLED GRU", accent=IUH_SKY, fill=IUH_SKY_BG, title_size=11.4)
    add_bullets(s12, 4.62, 2.50, 3.54, 1.12, [
        ("Nhánh MLP (Mắt nhìn): ", "Đọc thế trận tức thời 32 chiều."),
        ("Nhánh Unrolled GRU (Trí nhớ): ", "Bắt bài nhịp né & đọc nguy cơ chiêu cuối."),
        ("2 Đầu ra: ", "Policy Logits [6] + Value V(s) (opset 15)."),
    ], size=9.9, bullet_color=IUH_SKY, space_after=2, line_spacing=1.12)

    a2 = s12.shapes.add_shape(MSO_SHAPE.RIGHT_ARROW, Inches(8.32), Inches(2.74), Inches(0.26), Inches(0.30))
    a2.fill.solid(); a2.fill.fore_color.rgb = IUH_GOLD; a2.line.fill.background()

    add_card(s12, 8.64, 2.08, 3.50, 1.60, title="6 HÀNH ĐỘNG CHIẾN THUẬT", accent=GREEN, fill=GREEN_BG, title_size=11.4)
    add_bullets(s12, 8.74, 2.50, 3.30, 1.12, [
        ("Cơ bản: ", "QuickStrike · HeavyCombo."),
        ("Phản công: ", "DelayedFeint (nhử trễ +0,36s) · GuardBreakShot (xuyên khiên)."),
        ("Cao cấp: ", "TacticalGuard (giảm 50% dmg) · SquadOverdrive (+25% đội)."),
    ], size=9.9, bullet_color=GREEN, space_after=2, line_spacing=1.12)

    # Bottom: 4 progressive difficulty mechanisms (4 neat vertical cards y=3.82..6.54)
    add_textbox(s12, 0.52, 3.76, 11.62, 0.28, "LÀM SAO CHỈ 1 TỆP ONNX (247,6 KB) MÀ BOT MẠNH DẦN MƯỢT TỪ LEVEL 1 → 30?",
                size=11.5, bold=True, color=IUH_NAVY)
    mechs = [
        ("1. MỞ KHÓA CHIÊU\n(Action Masking)", "Map 1 (Lv 1–5): Chỉ 2 chiêu cơ bản.\nMap 2–4: Mở GuardBreak, Feint, TacticalGuard.\nMap 5–6: Mở đủ 6 chiêu + phối hợp đội.", IUH_BLUE),
        ("2. GIẢM ĐỘ \"PHÓNG KHOÁNG\"\n(Boltzmann τ: 2.0 → 0.15)", "Level thấp (τ = 2.0): Chọn đòn ngẫu nhiên, dễ làm quen.\nLevel cao (τ = 0.15): Đánh sắc bén sát phương án tối ưu.", IUH_SKY),
        ("3. MỞ CỔNG ĐỌC VỊ\n(GRU Gate α: 0 → 1)", "Lv 1–10 (α = 0): Tắt trí nhớ, không bắt bài người mới.\nLv 11–30 (α → 1): Bật dần GRU để nhử né & chặn Ultimate.", GREEN),
        ("4. TỰ CÂN BẰNG DDA\n(Chống gây nản)", "Nếu người chơi thua 2 trận liên tiếp cùng màn, game tự cộng +0,25 nhiệt độ τ giúp vượt ải công bằng.", IUH_GOLD),
    ]
    for i, (mtitle, mbody, col) in enumerate(mechs):
        mx = 0.52 + i * 2.94
        add_card(s12, mx, 4.10, 2.78, 2.44, fill=WHITE, accent=col)
        add_textbox(s12, mx + 0.10, 4.22, 2.58, 0.62, mtitle, size=11.0, bold=True, color=col)
        add_textbox(s12, mx + 0.10, 4.88, 2.58, 1.56, mbody, size=10.3, color=TEXT_DARK, line_spacing=1.22)
    add_notes(s12, "Trọng tâm AI thứ hai là Bot AI Deep Reinforcement Learning dùng PPO kết hợp Unrolled GRU. Thay vì viết cứng 30 file hay chỉ nhân máu, hệ thống chỉ dùng 1 file ONNX 247 KB kết hợp 4 cơ chế: mở khóa dần 2 lên 6 chiêu, hạ nhiệt độ Boltzmann từ 2,0 xuống 0,15, mở cổng đọc vị GRU từ Level 11 và cân bằng DDA nếu người chơi thua liên tiếp.")

    # =========================================================================
    # SLIDE 13 — KẾT QUẢ THỰC NGHIỆM BOT AI ONNX (4 MÔ HÌNH ĐỐI CHỨNG)
    # =========================================================================
    s13 = new_content_slide(prs, 13, "06 · THỰC NGHIỆM AI",
                            "KẾT QUẢ THỰC NGHIỆM & ĐỐI CHỨNG 4 CHÍNH SÁCH BOT AI",
                            "Đo kiểm trên 4 kiểu người chơi giả lập từ Lv.1 → Lv.30 — PPO+GRU vượt trội về tư duy dài hạn")

    add_picture_fit(s13, img_path("Slide12_BotAI_WinRate_4Models.png"), 0.52, 2.10, 5.72, 2.48,
                    caption="Tỷ lệ thắng tăng tiến mượt từ Level 1 → Level 30 của 4 mô hình Bot")
    add_picture_fit(s13, img_path("Slide12_BotAI_Tactical_Lv30.png"), 6.42, 2.10, 5.72, 2.48,
                    caption="Khả năng phá Guard & chủ động dựng khiên chống Ultimate tại Boss Lv.30")

    # Benchmark Table + 3 key takeaway pills
    add_table(s13, 0.52, 4.70, 8.20, 1.84,
              headers=["Chính sách Bot", "Win Lv.1", "Win Lv.15", "Win Lv.20", "Win Lv.30", "Phá Guard", "Thủ EarthPrison"],
              rows=[
                  ["Rule-Based Modulo (Cũ)", "0%", "0%", "6,2%", "12,5%", "0%", "0%"],
                  ["Heuristic Greedy (1 bước)", "0%", "12,5%", "28,8%", "51,2%", "43,3%", "0,0%"],
                  ["PPO + GRU (ONNX · Chính)", "0%", "20,0%", "47,5%", "53,8%", "36,8%", "57,1%"],
                  ["Expectimax-AlphaZero", "0%", "16,7%", "41,7%", "45,8%", "34,1%", "43,1%"],
              ],
              col_widths=[2.35, 0.78, 0.90, 0.90, 0.94, 1.05, 1.28], highlight_row=2, font_size=9.5)

    add_card(s13, 8.88, 4.70, 3.26, 1.84, title="KẾT LUẬN ĐỐI CHỨNG", accent=GREEN, fill=GREEN_BG, title_size=11.5)
    add_bullets(s13, 8.98, 5.10, 3.06, 1.38, [
        ("Greedy thiển cận: ", "0,0% thủ trước chiêu cuối vì chỉ ham sát thương tức thời."),
        ("PPO+GRU vượt trội: ", "53,8% thắng Lv.30 & 57,1% dựng khiên chặn EarthPrison."),
        ("Suy luận siêu nhanh: ", "1,05 ms CPU (sai số ONNX 1,91e-06), chạy live ổn định 60 FPS."),
    ], size=9.8, bullet_color=GREEN, space_after=3)
    add_notes(s13, "Số liệu thực nghiệm chứng minh rõ vì sao cần Deep Reinforcement Learning: thuật toán Greedy chỉ tính 1 bước nên tỷ lệ dựng khiên phòng thủ trước chiêu cuối Earth Prison là 0%, trong khi PPO+GRU tối ưu phần thưởng nhiều lượt đạt 57,1% phòng thủ chủ động và tỷ lệ thắng 53,8% tại Boss Level 30 với độ trễ chỉ ~1 ms.")

    # =========================================================================
    # SLIDE 14 — ĐIỂM NHẤN: CHẾ ĐỘ CHALLENGE, BOSS MAP 6 & AUDITION WAREHOUSE
    # =========================================================================
    s14 = new_content_slide(prs, 14, "07 · BOSS & AUDITION",
                            "CHẾ ĐỘ CHALLENGE: BOSS MAP 6 & AUDITION WAREHOUSE",
                            "Khi Boss Full Armor Unicorn xuống ≤ 50% HP, hiệu ứng Blur/Warp kéo người chơi vào đấu nhịp điệu 15 giây")

    # Left: Real Unity live-rendered screenshot of Full Armor Unicorn in Warehouse Sector 09 Audition Domain!
    aud_img = DEST_AUDITION if os.path.exists(DEST_AUDITION) else img_path("Slide10_Map_NhaKho_Warehouse.png")
    add_picture_fit(s14, aud_img, 0.52, 2.08, 6.26, 3.42,
                    caption="Unity 6 Live: Player Unicorn vs Boss Full Armor Unicorn tại Warehouse Sector 09")

    # Bottom-left highlight strip under image (generous height for crisp 2-line specs)
    add_card(s14, 0.52, 5.58, 6.26, 0.96, fill=CRIMSON_BG, accent=CRIMSON)
    add_textbox(s14, 0.64, 5.70, 6.02, 0.78,
                "BOSS CUỐI MAP 6: FULL ARMOR UNICORN // OVERLORD (Scale 1,15× · 3.000 HP · 550 ARM)\n4 kỹ năng riêng (Orbit Shield, Gatling, Bazooka, Rainbow Psycho-Field) + điều khiển bằng ONNX Deep AI",
                size=9.7, bold=True, color=CRIMSON, line_spacing=1.22, valign=MSO_ANCHOR.MIDDLE)

    # Right: 5-stage flow of Boss Domain & AAA Audition VFX
    add_card(s14, 6.96, 2.08, 5.18, 4.46, title="CƠ CHẾ AUDITION DOMAIN & MINIGAME 15 GIÂY", accent=IUH_BLUE, fill=WHITE, title_size=12.0)
    add_bullets(s14, 7.10, 2.50, 4.90, 3.96, [
        ("1. Chế độ 03 CHALLENGE (6 Map liên hoàn): ", "Độ khó tăng tiến Easy (City) → Extreme (Volcano) → Map 6 (Orbital Frontier) đối đầu duy nhất 1 Boss khổng lồ."),
        ("2. Kích hoạt ở ≤ 50% HP (hoặc phím [F8] Demo): ", "Đến lượt Boss khi máu ≤ 50%, chạy chuyển cảnh URP Gaussian Blur + Radial Warp nạp Additive scene Warehouse Sector 09."),
        ("3. Luật chơi Audition 15 giây (124 BPM): ", "Bấm đúng chuỗi mũi tên (↑↓←→ / WASD), có mũi tên ĐỎ (Chance — nhập ngược hướng) rồi nhấn SPACE đúng Sweet Spot nhịp 4."),
        ("4. Hiệu ứng AAA & Phản hồi đa tầng: ", "Zero-GC Object Pool (128 mảnh kính Shatter khi đúng/sai, sóng xung kích, rung phím 22Hz, đèn spotlight Warehouse nháy theo nhịp)."),
        ("5. Kết quả phân định sinh tử (-50% HP): ", "Thắng 15s (≤ 3 lỗi): Boss mất ngay 50% HP! Thất bại (> 3 lỗi): Người chơi mất 50% HP rồi quay lại Orbital Frontier tiếp tục trận đấu."),
    ], size=10.2, bullet_color=IUH_BLUE, space_after=4, line_spacing=1.13)
    add_notes(s14, "Điểm nhấn sáng tạo nhất về trải nghiệm người chơi là Boss Map 6 Full Armor Unicorn trong chế độ Challenge. Khi Boss tụt xuống dưới 50% máu, hiệu ứng URP Gaussian Blur và Warp kéo người chơi sang không gian nhà kho Warehouse Sector 09 để đấu Audition 15 giây với hiệu ứng vỡ kính, rung phím và đèn nháy theo nhịp 124 BPM: thắng cắt 50% máu Boss, sai quá 3 lần mất 50% máu người chơi.")

    # =========================================================================
    # SLIDE 15 — KIẾN TRÚC KỸ THUẬT, ONLINE 4P & KỊCH BẢN LIVE DEMO
    # =========================================================================
    s15 = new_content_slide(prs, 15, "08 · KIẾN TRÚC & DEMO",
                            "KIẾN TRÚC KỸ THUẬT, ONLINE 4P & KỊCH BẢN LIVE DEMO",
                            "Đồng bộ kiến trúc đồ họa, AI offline, máy chủ Cloud thời gian thực và quy trình trình diễn 5 phút")

    # Top row: 4 compact architecture cards (y=2.10..3.94)
    arch = [
        ("UNITY 6 · URP 17.5", "16 Build Scenes đã cấu hình sạch.\nURP Post-Processing (Gaussian Blur,\nBloom), glTFast 6.20, 0 Pink Shaders.", IUH_BLUE),
        ("INFERENCE ENGINE 2.6", "2 model ONNX thật chạy offline\n(PPO+GRU 248 KB, AlphaZero 310 KB).\nFallback an toàn + 0 Memory Leak.", IUH_SKY),
        ("ONLINE CLOUD 4P", "FastAPI + WebSocket live trên Render\n(gundam-cloud-api.onrender.com).\nCo-op Squad 4P & PvP Arena realtime.", GREEN),
        ("KIỂM THỬ TỰ ĐỘNG", "dotnet build 0 Error · Unity Console\n0 Error · Audit 6 Boss & 3 Hero:\n0 Missing Scripts, 0 Duplicate GUID.", IUH_GOLD),
    ]
    for i, (at, ab, col) in enumerate(arch):
        ax = 0.52 + i * 2.94
        add_card(s15, ax, 2.10, 2.78, 1.82, title=at, accent=col, fill=CARD_BG, title_size=11)
        add_textbox(s15, ax + 0.10, 2.54, 2.58, 1.30, ab, size=10.2, color=TEXT_DARK, line_spacing=1.22)

    # Bottom row: 3 Live Demo Phases (y=4.08..6.54)
    add_textbox(s15, 0.52, 4.04, 11.62, 0.28, "KỊCH BẢN LIVE DEMO TRỰC TIẾP TRƯỚC HỘI ĐỒNG (~5 PHÚT)",
                size=11.5, bold=True, color=IUH_NAVY)
    demos = [
        ("PHẦN 1 · LOBBY & 3 GUNDAM (1p)",
         "• Xoay Hangar 360°, đổi giữa Unicorn / Strike Rouge / Extreme Gundam.\n• Xem nhanh Kho đồ, Modules & nút Online PvP 4P (CLOUD LIVE).", IUH_BLUE),
        ("PHẦN 2 · BOSS MAP 6 & AUDITION (2p30)",
         "• Vào 03 CHALLENGE → CH-6 Orbital Frontier đấu Full Armor Unicorn.\n• Bật AI HUD [B/F3] đổi nóng 4 chính sách AI & kéo Level 1→30.\n• Bấm [F8] kích hoạt Blur/Warp → nhảy Audition 15s tại Warehouse Sector 09.", CRIMSON),
        ("PHẦN 3 · ĐA CHIẾN TRƯỜNG & CỬ CHỈ (1p30)",
         "• Vào 02 TRAINING mở nhanh Sunken Harbor (đáy biển 42m) & Volcanic Caldera.\n• Chạy nhanh Webcam MediaPipe + TFLite demo cử chỉ tay 99,44%.", GREEN),
    ]
    for i, (dt, db, col) in enumerate(demos):
        dx = 0.52 + i * 3.92
        add_card(s15, dx, 4.38, 3.78, 2.16, title=dt, accent=col, fill=WHITE, title_size=11.0)
        add_textbox(s15, dx + 0.10, 4.80, 3.58, 1.66, db, size=10.2, color=TEXT_DARK, line_spacing=1.22)
    add_notes(s15, "Về mặt kiến trúc, toàn bộ 16 scene chạy sạch 0 Error trên Unity 6 URP 17.5, kết hợp ONNX chạy offline và máy chủ FastAPI WebSocket đang chạy thực tế trên Render cho chế độ Online Co-op & PvP 4 người. Ngay sau đây em xin phép chuyển sang phần Live Demo 3 phân đoạn trong khoảng 5 phút.")

    # =========================================================================
    # SLIDE 16 — KẾT LUẬN & CẢM ƠN (Official IUH Slide End — Layout[11])
    # =========================================================================
    s16 = prs.slides.add_slide(prs.slide_layouts[11])
    for ph in list(s16.placeholders):
        sp = ph._element
        sp.getparent().remove(sp)

    # Keep ALL content cleanly inside left white half x=0.60..6.35 (never touches IUH campus chevron!)
    add_pill(s16, 0.62, 1.38, 2.85, 0.34, "KẾT LUẬN & HƯỚNG PHÁT TRIỂN",
             fill=IUH_BLUE, text_color=WHITE, size=10.5, bold=True)

    add_card(s16, 0.62, 1.84, 5.75, 2.02, title="KẾT QUẢ ĐẠT ĐƯỢC", accent=GREEN, fill=GREEN_BG, title_size=12.5)
    add_bullets(s16, 0.74, 2.26, 5.50, 1.54, [
        ("Game 3D hoàn chỉnh: ", "Sảnh Hangar, 3 Gundam chơi được, 6 chiến trường 3D (30 Level), 6 Boss 3D và Audition Warehouse Sector 09."),
        ("2 hệ thống Deep Learning chạy thật: ", "Bot AI PPO+GRU ONNX (53,8% win / 57,1% thủ Ult) và Cử chỉ tay TFLite (99,44%)."),
        ("Online Cloud 4P Live: ", "Hoạt động Co-op Squad & PvP Arena qua WebSocket."),
    ], size=10.8, bullet_color=GREEN, space_after=4)

    add_card(s16, 0.62, 3.98, 5.75, 1.48, title="HẠN CHẾ & HƯỚNG PHÁT TRIỂN", accent=IUH_GOLD, fill=IUH_GOLD_BG, title_size=12.5)
    add_bullets(s16, 0.74, 4.40, 5.50, 1.00, [
        ("Nâng cấp trải nghiệm: ", "Bổ sung bộ BGM/SFX đầy đủ, nút cảm ứng Touch cho Audition Mobile và gán đủ 5 Boss phụ cho Map 1–5."),
        ("Triển khai thực địa: ", "Tối ưu LOD/Lightmap đóng gói bản build PC (.exe) & Android (.apk), đồng bộ animation PvP trực tuyến."),
    ], size=10.5, bullet_color=IUH_GOLD, space_after=4)

    # Big Thank You & Q&A callout inside bottom-left white zone
    add_rect(s16, 0.62, 5.64, 5.75, 1.24, fill=IUH_BLUE, border=IUH_GOLD, border_pt=2.0, rounded=True, radius=0.08)
    add_textbox(s16, 0.76, 5.76, 5.46, 0.50, "TRÂN TRỌNG CẢM ƠN QUÝ THẦY CÔ!",
                size=19, bold=True, color=WHITE, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)
    add_textbox(s16, 0.76, 6.26, 5.46, 0.48, "Rất mong nhận được câu hỏi và góp ý từ Hội đồng (Q&A)\nAR_Transformer_Gundam  ·  ĐH Công nghiệp TP.HCM (IUH)",
                size=11, bold=False, color=RGBColor(0xFD, 0xE6, 0x8A), align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)
    add_notes(s16, "Em xin tổng kết lại 3 trụ cột đã hoàn thiện cùng định hướng tối ưu phát triển sắp tới. Em xin chân thành cảm ơn quý Thầy Cô đã lắng nghe và rất mong nhận được câu hỏi góp ý từ Hội đồng.")

    os.makedirs(os.path.dirname(OUT_PATH), exist_ok=True)
    prs.save(OUT_PATH)
    print(f"SUCCESS: Saved {len(prs.slides)} slides to {OUT_PATH}")


if __name__ == "__main__":
    build_all()
