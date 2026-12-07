"""
Generates a clean, presenter-friendly Microsoft Word (.docx) oral defense guide:
TAI_LIEU_THUYET_TRINH_QUY_TRINH_LAM_MAP_3D.docx
Plain-language explanation of the 7-step 3D map creation pipeline, real collected packages/assets,
~2-minute spoken script, and Q&A cheat sheet for AR_Transformer_Gundam (Unity 6000.5.8f1, URP 17.5.0).
"""
from __future__ import annotations

import os
from typing import List

import matplotlib
matplotlib.use("Agg")
import matplotlib.patches as patches
import matplotlib.pyplot as plt
from docx import Document
from docx.enum.table import WD_ALIGN_VERTICAL, WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement, parse_xml
from docx.oxml.ns import nsdecls, qn
from docx.shared import Cm, Pt, RGBColor

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
FIG_DIR = os.path.join(SCRIPT_DIR, "_easy_map_figures")
OUT_DOCX = os.path.join(PROJECT_ROOT, "Presentation", "TAI_LIEU_THUYET_TRINH_QUY_TRINH_LAM_MAP_3D.docx")

# Print-friendly high-contrast palette
NAVY = RGBColor(0x0F, 0x2C, 0x59)
BLUE = RGBColor(0x1D, 0x4E, 0xD8)
CRIMSON = RGBColor(0xB9, 0x1C, 0x1C)
GREEN = RGBColor(0x06, 0x5F, 0x46)
AMBER = RGBColor(0x92, 0x40, 0x0E)
DARK_TEXT = RGBColor(0x1E, 0x29, 0x3B)
MUTED_TEXT = RGBColor(0x47, 0x55, 0x69)

HEX_NAVY = "0F2C59"
HEX_BLUE_BG = "EFF6FF"
HEX_GREEN_BG = "ECFDF5"
HEX_AMBER_BG = "FFFBEB"
HEX_RED_BG = "FEF2F2"
HEX_ZEBRA = "F8FAFC"
HEX_BORDER = "CBD5E1"


def generate_pipeline_diagram() -> str:
    """Generates a crisp white-background 7-step Map Creation Pipeline flowchart with zero overlap."""
    os.makedirs(FIG_DIR, exist_ok=True)
    plt.rcParams["font.family"] = "DejaVu Sans"

    fig, ax = plt.subplots(figsize=(10.6, 4.35), dpi=200)
    ax.set_xlim(0, 10.6)
    ax.set_ylim(0, 4.35)
    ax.axis("off")
    fig.patch.set_facecolor("white")

    ax.text(
        5.30, 4.08,
        "QUY TRÌNH 7 BƯỚC TẠO NÊN 1 BẢN ĐỒ (MAP 3D) TRONG ĐỒ ÁN AR_TRANSFORMER_GUNDAM",
        ha="center", va="center", fontsize=9.8, fontweight="bold", color="#0F2C59"
    )

    def box(x, y, w, h, step_lbl, title, sub, fc, ec, tc):
        ax.add_patch(patches.FancyBboxPatch(
            (x, y), w, h, boxstyle="round,pad=0.07",
            facecolor=fc, edgecolor=ec, linewidth=1.4
        ))
        # Step badge
        ax.text(x + w / 2, y + h * 0.80, step_lbl, ha="center", va="center",
                fontsize=7.3, fontweight="bold", color=ec)
        ax.text(x + w / 2, y + h * 0.54, title, ha="center", va="center",
                fontsize=8.3, fontweight="bold", color=tc)
        ax.text(x + w / 2, y + h * 0.21, sub, ha="center", va="center",
                fontsize=7.0, color="#334155")

    def arrow(x1, y1, x2, y2, color="#1D4ED8"):
        ax.annotate("", xy=(x2, y2), xytext=(x1, y1),
                    arrowprops=dict(arrowstyle="-|>", color=color, lw=1.7, mutation_scale=13))

    # Row 1: Steps 1 -> 2 -> 3 -> 4 (left to right)
    w1, h1 = 2.22, 1.38
    y_top = 2.38
    xs_top = [0.22, 2.86, 5.50, 8.14]

    box(xs_top[0], y_top, w1, h1, "BƯỚC 1", "Ý tưởng & Quy hoạch",
        "Chủ đề riêng · Chuẩn cao 2,6m\nChừa sàn (0,0,0) & trần ≥18m",
        "#EFF6FF", "#2563EB", "#0F2C59")
    box(xs_top[1], y_top, w1, h1, "BƯỚC 2", "Thu thập 4 nguồn",
        "Unity Packages · Asset Store\nFile .GLB (Sources/) · NASA/Code",
        "#ECFEFF", "#0891B2", "#164E63")
    box(xs_top[2], y_top, w1, h1, "BƯỚC 3", "Chuẩn hóa URP 17.5",
        "Python đổi trục GLB · URP/Lit\n0 Shader hồng · Giữ nguyên gốc",
        "#FEF3C7", "#D97706", "#92400E")
    box(xs_top[3], y_top, w1, h1, "BƯỚC 4", "Dựng cảnh tự động",
        "C# Editor Builder + Kitbashing\nĐẩy vật cản ra biên · Prefab riêng",
        "#ECFDF5", "#059669", "#065F46")

    arrow(xs_top[0] + w1 + 0.05, y_top + h1 / 2, xs_top[1] - 0.05, y_top + h1 / 2, "#2563EB")
    arrow(xs_top[1] + w1 + 0.05, y_top + h1 / 2, xs_top[2] - 0.05, y_top + h1 / 2, "#0891B2")
    arrow(xs_top[2] + w1 + 0.05, y_top + h1 / 2, xs_top[3] - 0.05, y_top + h1 / 2, "#D97706")

    # Row 2: Steps 5 -> 6 -> 7 (right to left snake flow for clean zero-crossing layout!)
    w2, h2 = 2.95, 1.38
    y_bot = 0.42
    xs_bot = [0.42, 3.82, 7.22]  # Left=Step 7, Mid=Step 6, Right=Step 5

    box(xs_bot[2], y_bot, w2, h2, "BƯỚC 5", "Ánh sáng, Shader & VFX riêng",
        "Đáy biển 42m (URP Renderer 1) · 154 mặt Lava\nTrái Đất NASA · Âm thanh tổng hợp 0 bản quyền",
        "#F3E8FF", "#7C3AED", "#5B21B6")
    box(xs_bot[1], y_bot, w2, h2, "BƯỚC 6", "Gắn Camera & Nối toàn Game",
        "Camera 360° sau lưng Gundam (AR Hook sẵn)\nCatalog · Build Settings · 6 Ghim Lobby · AI",
        "#DBEAFE", "#1D4ED8", "#0F2C59")
    box(xs_bot[0], y_bot, w2, h2, "BƯỚC 7", "Kiểm thử tự động & Tối ưu",
        "Script Verification (42–107 test/map · 975/30 màn)\n0 Missing Script · BoxCollider nhẹ · Additive",
        "#DCFCE7", "#15803D", "#14532D")

    # Connector Step 4 (top-right) down into Step 5 (bottom-right)
    arrow(9.25, y_top - 0.06, 9.25, y_bot + h2 + 0.06, "#059669")
    # Step 5 -> Step 6 -> Step 7 (right to left)
    arrow(xs_bot[2] - 0.05, y_bot + h2 / 2, xs_bot[1] + w2 + 0.05, y_bot + h2 / 2, "#7C3AED")
    arrow(xs_bot[1] - 0.05, y_bot + h2 / 2, xs_bot[0] + w2 + 0.05, y_bot + h2 / 2, "#1D4ED8")

    # Subtle bottom caption strip
    ax.text(
        5.30, 0.14,
        "Mọi bản đồ đều tuân theo quy trình khép kín trên — đảm bảo tái tạo 1 nút bấm, 0 lỗi hồng shader và chạy mượt trên Unity 6 URP.",
        ha="center", va="center", fontsize=7.5, style="italic", color="#475569"
    )

    out_path = os.path.join(FIG_DIR, "fig_map_pipeline_7steps.png")
    plt.tight_layout(pad=0.2)
    plt.savefig(out_path, facecolor="white")
    plt.close(fig)
    return out_path


def set_cell_shading(cell, fill_hex: str):
    tcPr = cell._tc.get_or_add_tcPr()
    shd = parse_xml(f'<w:shd {nsdecls("w")} w:fill="{fill_hex}"/>')
    tcPr.append(shd)


def set_cell_margins(cell, top=55, bottom=55, left=85, right=85):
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


def add_banner(doc: Document, badge: str, title: str, subtitle: str):
    tbl = doc.add_table(rows=1, cols=1)
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    tbl.rows[0]._tr.get_or_add_trPr().append(OxmlElement("w:cantSplit"))
    cell = tbl.cell(0, 0)
    cell.width = Cm(16.6)
    set_cell_shading(cell, HEX_NAVY)
    set_cell_margins(cell, top=135, bottom=135, left=175, right=175)
    tcPr = cell._tc.get_or_add_tcPr()
    tcPr.append(parse_xml(
        f'<w:tcBorders {nsdecls("w")}>'
        f'<w:top w:val="none"/><w:left w:val="none"/><w:right w:val="none"/>'
        f'<w:bottom w:val="single" w:sz="18" w:space="0" w:color="10B981"/>'
        f'</w:tcBorders>'
    ))

    p0 = cell.paragraphs[0]
    p0.alignment = WD_ALIGN_PARAGRAPH.LEFT
    p0.paragraph_format.space_after = Pt(3)
    r0 = p0.add_run(badge)
    r0.font.name = "Times New Roman"
    r0.font.size = Pt(9.8)
    r0.font.bold = True
    r0.font.color.rgb = RGBColor(0x6E, 0xE7, 0xB7)

    p1 = cell.add_paragraph()
    p1.alignment = WD_ALIGN_PARAGRAPH.LEFT
    p1.paragraph_format.space_after = Pt(4)
    p1.paragraph_format.line_spacing = 1.12
    r1 = p1.add_run(title)
    r1.font.name = "Times New Roman"
    r1.font.size = Pt(16.2)
    r1.font.bold = True
    r1.font.color.rgb = RGBColor(0xFF, 0xFF, 0xFF)

    p2 = cell.add_paragraph()
    p2.alignment = WD_ALIGN_PARAGRAPH.LEFT
    p2.paragraph_format.space_after = Pt(0)
    r2 = p2.add_run(subtitle)
    r2.font.name = "Times New Roman"
    r2.font.size = Pt(10.6)
    r2.font.italic = True
    r2.font.color.rgb = RGBColor(0xE2, 0xE8, 0xF0)

    sp = doc.add_paragraph()
    sp.paragraph_format.space_before = Pt(0)
    sp.paragraph_format.space_after = Pt(5)
    sp.paragraph_format.line_spacing = Pt(5)


def add_section_heading(doc: Document, text: str):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(10)
    p.paragraph_format.space_after = Pt(4.5)
    p.paragraph_format.keep_with_next = True
    pPr = p._p.get_or_add_pPr()
    pPr.append(parse_xml(f'<w:pBdr {nsdecls("w")}><w:bottom w:val="single" w:sz="10" w:space="3" w:color="{HEX_NAVY}"/></w:pBdr>'))
    r = p.add_run(text)
    r.font.name = "Times New Roman"
    r.font.size = Pt(13.6)
    r.font.bold = True
    r.font.color.rgb = NAVY
    return p


def add_sub_heading(doc: Document, text: str):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(7)
    p.paragraph_format.space_after = Pt(2.5)
    p.paragraph_format.keep_with_next = True
    r = p.add_run(text)
    r.font.name = "Times New Roman"
    r.font.size = Pt(12.0)
    r.font.bold = True
    r.font.color.rgb = BLUE
    return p


def add_body(doc: Document, text: str, bold_prefix: str = "", space_after: float = 3.8):
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
    p.paragraph_format.line_spacing = 1.18
    p.paragraph_format.space_after = Pt(space_after)
    if bold_prefix:
        rb = p.add_run(bold_prefix)
        rb.font.name = "Times New Roman"
        rb.font.size = Pt(11.4)
        rb.font.bold = True
        rb.font.color.rgb = DARK_TEXT
    r = p.add_run(text)
    r.font.name = "Times New Roman"
    r.font.size = Pt(11.4)
    r.font.color.rgb = DARK_TEXT
    return p


def add_bullet(doc: Document, bold_prefix: str, text: str, space_after: float = 2.6):
    p = doc.add_paragraph(style="List Bullet")
    p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
    p.paragraph_format.line_spacing = 1.17
    p.paragraph_format.space_after = Pt(space_after)
    if bold_prefix:
        rb = p.add_run(bold_prefix)
        rb.font.name = "Times New Roman"
        rb.font.size = Pt(11.3)
        rb.font.bold = True
        rb.font.color.rgb = DARK_TEXT
    r = p.add_run(text)
    r.font.name = "Times New Roman"
    r.font.size = Pt(11.3)
    r.font.color.rgb = DARK_TEXT
    return p


def add_callout(doc: Document, title: str, paragraphs: List[str], accent_hex: str = "1D4ED8", bg_hex: str = HEX_BLUE_BG, italic_body: bool = False):
    tbl = doc.add_table(rows=1, cols=1)
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    tbl.rows[0]._tr.get_or_add_trPr().append(OxmlElement("w:cantSplit"))
    cell = tbl.cell(0, 0)
    cell.width = Cm(16.6)
    set_cell_shading(cell, bg_hex)
    set_cell_margins(cell, top=70, bottom=70, left=140, right=125)

    border_map = {
        "1D4ED8": "BFDBFE",
        "059669": "A7F3D0",
        "D97706": "FDE68A",
        "B91C1C": "FECACA",
    }
    b_col = border_map.get(accent_hex, "CBD5E1")
    title_color_map = {
        "1D4ED8": NAVY,
        "059669": GREEN,
        "D97706": AMBER,
        "B91C1C": CRIMSON,
    }
    t_rgb = title_color_map.get(accent_hex, NAVY)

    tcPr = cell._tc.get_or_add_tcPr()
    tcPr.append(parse_xml(
        f'<w:tcBorders {nsdecls("w")}>'
        f'<w:top w:val="single" w:sz="4" w:space="0" w:color="{b_col}"/>'
        f'<w:bottom w:val="single" w:sz="4" w:space="0" w:color="{b_col}"/>'
        f'<w:right w:val="single" w:sz="4" w:space="0" w:color="{b_col}"/>'
        f'<w:left w:val="single" w:sz="24" w:space="0" w:color="{accent_hex}"/>'
        f'</w:tcBorders>'
    ))

    p0 = cell.paragraphs[0]
    p0.alignment = WD_ALIGN_PARAGRAPH.LEFT
    p0.paragraph_format.line_spacing = 1.14
    p0.paragraph_format.space_after = Pt(2.8)
    p0.paragraph_format.keep_with_next = True
    r0 = p0.add_run(title)
    r0.font.name = "Times New Roman"
    r0.font.size = Pt(11.2)
    r0.font.bold = True
    r0.font.color.rgb = t_rgb

    for idx, para_text in enumerate(paragraphs):
        p = cell.add_paragraph()
        p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
        p.paragraph_format.line_spacing = 1.17
        p.paragraph_format.space_after = Pt(0 if idx == len(paragraphs) - 1 else 3.2)
        r = p.add_run(para_text)
        r.font.name = "Times New Roman"
        r.font.size = Pt(11.1)
        r.font.italic = italic_body
        r.font.color.rgb = DARK_TEXT

    sp = doc.add_paragraph()
    sp.paragraph_format.space_before = Pt(0)
    sp.paragraph_format.space_after = Pt(4)
    sp.paragraph_format.line_spacing = Pt(4)


def add_styled_table(doc: Document, headers: List[str], rows: List[List[str]], col_widths_cm: List[float], font_pt: float = 10.2):
    tbl = doc.add_table(rows=1 + len(rows), cols=len(headers))
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    set_table_borders(tbl)

    hdr_row = tbl.rows[0]
    hdr_trPr = hdr_row._tr.get_or_add_trPr()
    hdr_trPr.append(OxmlElement("w:tblHeader"))
    hdr_trPr.append(OxmlElement("w:cantSplit"))
    for j, text in enumerate(headers):
        cell = hdr_row.cells[j]
        cell.width = Cm(col_widths_cm[j])
        cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
        set_cell_shading(cell, HEX_NAVY)
        set_cell_margins(cell, top=55, bottom=55, left=75, right=75)
        p = cell.paragraphs[0]
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p.paragraph_format.space_after = Pt(0)
        p.paragraph_format.keep_with_next = True
        r = p.add_run(text)
        r.font.name = "Times New Roman"
        r.font.size = Pt(font_pt)
        r.font.bold = True
        r.font.color.rgb = RGBColor(0xFF, 0xFF, 0xFF)

    for i, row_vals in enumerate(rows):
        row = tbl.rows[i + 1]
        row._tr.get_or_add_trPr().append(OxmlElement("w:cantSplit"))
        bg = HEX_ZEBRA if i % 2 == 1 else "FFFFFF"
        for j, val in enumerate(row_vals):
            cell = row.cells[j]
            cell.width = Cm(col_widths_cm[j])
            cell.vertical_alignment = WD_ALIGN_VERTICAL.TOP
            set_cell_shading(cell, bg)
            set_cell_margins(cell, top=50, bottom=50, left=75, right=75)
            p = cell.paragraphs[0]
            p.alignment = WD_ALIGN_PARAGRAPH.LEFT
            p.paragraph_format.line_spacing = 1.14
            p.paragraph_format.space_after = Pt(0)
            r = p.add_run(val)
            r.font.name = "Times New Roman"
            r.font.size = Pt(font_pt)
            if j == 0:
                r.font.bold = True
                r.font.color.rgb = NAVY
            else:
                r.font.color.rgb = DARK_TEXT

    sp = doc.add_paragraph()
    sp.paragraph_format.space_before = Pt(0)
    sp.paragraph_format.space_after = Pt(4)
    sp.paragraph_format.line_spacing = Pt(4)


def add_figure(doc: Document, img_path: str, caption: str, width_cm: float = 16.4):
    p_img = doc.add_paragraph()
    p_img.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_img.paragraph_format.space_before = Pt(3)
    p_img.paragraph_format.space_after = Pt(2)
    p_img.paragraph_format.keep_with_next = True
    run = p_img.add_run()
    run.add_picture(img_path, width=Cm(width_cm))

    p_cap = doc.add_paragraph()
    p_cap.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_cap.paragraph_format.space_after = Pt(5)
    rc = p_cap.add_run(caption)
    rc.font.name = "Times New Roman"
    rc.font.size = Pt(10.0)
    rc.font.italic = True
    rc.font.color.rgb = MUTED_TEXT


def build_doc():
    fig_path = generate_pipeline_diagram()
    doc = Document()

    for s in doc.sections:
        s.page_width = Cm(21.0)
        s.page_height = Cm(29.7)
        s.top_margin = Cm(1.75)
        s.bottom_margin = Cm(1.75)
        s.left_margin = Cm(2.2)
        s.right_margin = Cm(2.2)
        s.different_first_page_header_footer = True

        hdr = s.header.paragraphs[0]
        hdr.alignment = WD_ALIGN_PARAGRAPH.RIGHT
        rh = hdr.add_run("Tài liệu Thuyết trình dễ hiểu — Quy trình xây dựng Bản đồ 3D (Map Pipeline)")
        rh.font.name = "Times New Roman"
        rh.font.size = Pt(9.5)
        rh.font.italic = True
        rh.font.color.rgb = MUTED_TEXT

        ftr = s.footer.paragraphs[0]
        ftr.alignment = WD_ALIGN_PARAGRAPH.CENTER
        add_page_number(ftr)

    add_banner(
        doc,
        "TÀI LIỆU CẦM TAY THUYẾT TRÌNH BẢO VỆ ĐỒ ÁN · AR_TRANSFORMER_GUNDAM",
        "GIẢI THÍCH DỄ HIỂU: CÁCH LÀM NÊN 1 MAP 3D TRONG ĐỒ ÁN",
        "Quy trình 7 bước thực tế • Thu thập Package & chống lỗi hồng URP • Mẫu lời nói thuyết trình (~2 phút) • Bảng tủ Q&A"
    )

    # =========================================================================
    # PHẦN 1
    # =========================================================================
    add_section_heading(doc, "PHẦN 1. HIỂU BẢN CHẤT TRONG 1 PHÚT — 7 BƯỚC LÀM NÊN 1 MAP 3D")

    add_body(
        doc,
        "Làm một bản đồ 3D trong Unity không phải chỉ là tải mô hình về rồi kéo thả vào màn hình. Trong đồ án AR_Transformer_Gundam (Unity 6000.5.8f1, URP 17.5.0), cả 6 chiến trường chính và không gian Nhà máy Audition của Boss đều được xây dựng theo một quy trình khép kín gồm 7 bước chuẩn hóa như sơ đồ dưới đây:"
    )

    add_figure(
        doc,
        fig_path,
        "Hình 1. Sơ đồ quy trình 7 bước xây dựng, chuẩn hóa URP, tích hợp và kiểm thử tự động cho mỗi bản đồ 3D."
    )

    add_sub_heading(doc, "Bước 1: Lên ý tưởng bối cảnh, kích thước & quy hoạch \"làn giao chiến\"")
    add_bullet(
        doc,
        "Chọn chủ đề không trùng lặp: ",
        "Mỗi map mang một bầu không khí riêng (Thành phố → Nhà kho → Sa mạc → Đáy biển 42m → Miệng núi lửa → Ngoài vũ trụ + Nhà máy Audition) và luôn đối chiếu ảnh/video tham khảo trước khi dựng."
    )
    add_bullet(
        doc,
        "Quy hoạch 3 vùng an toàn theo chiều cao Gundam (2,6 m): ",
        "Luôn chừa vùng tâm (0, 0, 0) phẳng và thoáng để đặt đội hình 1v1 / 1v3; chừa khoảng không phía trên cao ít nhất 18 m để robot bay lên tung chiêu cuối Earth Prison không bị đụng trần; còn các công trình lớn đẩy ra vòng ngoài để không chắn tầm nhìn camera xoay 360°."
    )

    add_sub_heading(doc, "Bước 2: Thu thập Package & Tài nguyên từ 4 nguồn thực tế")
    add_bullet(
        doc,
        "Nguồn 1 — Unity Registry Packages (Packages/manifest.json): ",
        "Cài các gói nền tảng chính chủ của Unity: URP 17.5.0 (đồ họa thống nhất), Input System 1.20.0 (điều khiển chuột/phím/cảm ứng), PostProcessing 3.5.4 (hiệu ứng mờ/ánh sáng), ProBuilder 6.1.4 (dựng khối nhanh), glTFast 6.20.0 (hỗ trợ mô hình GLB), AR Foundation / ARCore / ARKit 6.5.1 (mở rộng AR di động) và Unity Sentis 2.6.1 (chạy AI offline)."
    )
    add_bullet(
        doc,
        "Nguồn 2 — Gói Asset 3D miễn phí / Unity Asset Store (Prefab có sẵn): ",
        "Thu thập các gói phù hợp chủ đề như SciFi Warehouse Kit, InfinitaStudio Mountains, Abandoned/Desert Buildings, Flora-Form, Shipping Container Environment, Industrial Tanks, TheTalesFactory PBR Rocks, Free Island Collection, WaterWorks, TirgamesAssets/Factory, FreeSciFi, SF_Fighter, R35, SpaceSkies Free, Quaternius MegaKit CC0..."
    )
    add_bullet(
        doc,
        "Nguồn 3 — File 3D định dạng .GLB rời (lưu bản gốc ở thư mục Sources/): ",
        "Thu thập thêm mô hình đặc thù như khu phố 77.066 tam giác, nhà gỗ & chòi canh sa mạc, cần cẩu cảng biển 255.362 tam giác, tàu chiến không gian 49.230 tam giác và gói tiểu hành tinh 23.076 tam giác."
    )
    add_bullet(
        doc,
        "Nguồn 4 — Tự sinh bằng code (Procedural) & Ảnh công khai: ",
        "Riêng Map Núi lửa được sinh hoàn toàn bằng code (hạt giống seed 83417) kèm texture đá bazan 2048×2048; Trái Đất ở Map Vũ trụ dùng ảnh NASA Blue Marble; toàn bộ âm thanh nền (tiếng núi lửa gầm, tiếng đáy biển, nhạc Audition 124 BPM) đều tự tổng hợp sóng PCM bằng code nên 100% không vướng bản quyền."
    )

    add_sub_heading(doc, "Bước 3: Nhập liệu có chọn lọc & Chống \"lỗi hồng Shader\" sang URP 17.5.0")
    add_callout(
        doc,
        "ĐIỂM KỸ THUẬT GHI ĐIỂM RẤT MẠNH KHI BẢO VỆ",
        [
            "• Vấn đề hay gặp nhất khi thu thập package ngoài: Gói cũ thường viết cho Built-in hoặc HDRP, vừa kéo vào Unity 6 URP sẽ bị vật liệu hồng rực (Pink/Magenta Shader), lỗi biên dịch script cũ, hoặc nặng hơn là ghi đè hỏng Project Settings.",
            "• Cách xử lý bài bản của đồ án: (1) Với gói HDRP (như SphereCity), viết script Python lọc chỉ trích xuất mô hình & ảnh trong thư mục Art/, tuyệt đối không lấy cài đặt HDRP; (2) Với file .GLB, viết bộ script Python (Tools/import_*_glb.py) tự giải mã mesh, đảo hệ trục glTF sang Unity và đổi kênh vật liệu Metallic/Roughness sang Metallic/Smoothness của URP; (3) Nhân bản Material sang thư mục riêng của từng map rồi chuyển sang Universal Render Pipeline/Lit — giữ nguyên 100% gói gốc không bị hỏng (ví dụ Nhà máy Audition tự chuyển 37 material, xác nhận 0 Shader hồng); (4) Với gói WaterWorks bị lỗi API cũ trên Unity 6, tự viết lớp Adapter tương thích mới."
        ],
        accent_hex="D97706",
        bg_hex=HEX_AMBER_BG
    )

    add_sub_heading(doc, "Bước 4: Dựng cảnh bằng Editor Builder C# (Kitbashing + Procedural)")
    add_body(
        doc,
        "Thay vì kéo thả thủ công dễ bị lệch tỷ lệ và khó sửa lại, mỗi bản đồ đều được viết một công cụ dựng tự động trong Scripts/Editor/ (ví dụ WarehouseBattleBuilder.cs, VolcanoBuilder.cs, OrbitalFrontierBuilder.cs, FactoryDomainBuilder.cs). Chỉ cần bấm 1 nút trên menu Tools của Unity là công cụ tự sao lưu bản cũ vào Backups/, chuẩn hóa kích thước, lắp ghép công trình/địa hình theo tọa độ chính xác và đóng gói thành Prefab môi trường tách biệt hoàn toàn với nhân vật và hệ thống đánh."
    )

    add_sub_heading(doc, "Bước 5: Thiết lập Ánh sáng, Skybox, Shader đặc trưng & Hiệu ứng riêng")
    add_body(
        doc,
        "Để mỗi bản đồ có \"chất riêng\" chứ không bị khô cứng, hệ thống kết hợp ánh sáng, sương mù, Reflection Probe và các Shader HLSL tự viết cho URP: điển hình là URP Renderer riêng (Index 1) hấp thụ màu dưới 42 m đáy biển ở Sunken Harbor; 154 mặt dung nham chảy cùng hiệu ứng khí nóng HeatHaze ở Volcano; Trái Đất NASA tự xoay cùng chế độ không trọng lực ở Orbital Frontier; và hiệu ứng làm mờ URP Blur Warp chuyển sang Nhà máy Audition đặt tách biệt tại Y = −200."
    )

    add_sub_heading(doc, "Bước 6: Neo chiến trường, Camera sau lưng Gundam & Kết nối toàn game")
    add_bullet(
        doc,
        "Neo đội hình & Camera chuẩn: ",
        "Đặt Gundam tại tâm (0, 0, 0), đội hình bot phía trước; thiết lập Camera sau lưng lệch vai phải xoay tự do 360°, tự tránh xuyên tường, nới tầm nhìn xa (farClip = 10.000 m) để không cắt mất Trái Đất/núi xa, và tích hợp sẵn cổng UseExternalCamera cho camera AR."
    )
    add_bullet(
        doc,
        "Đăng ký đồng bộ 4 điểm: ",
        "(1) Tạo thẻ dữ liệu trong EnvironmentCatalog.asset; (2) Thêm đường dẫn Scene vào EditorBuildSettings.asset; (3) Nối với 6 ghim 3D Hologram trong sảnh chờ HomeLobby và chế độ 08 CHALLENGE; (4) Gắn bậc độ khó Deep Learning Bot AI tương ứng từ Map 1 đến Map 6."
    )

    add_sub_heading(doc, "Bước 7: Kiểm thử tự động (Automated Verification) & Tối ưu hiệu năng")
    add_body(
        doc,
        "Mỗi map đều đi kèm một script kiểm thử tự động (*Verification.cs) kiểm tra 0 Missing Scripts, 0 Shader hồng, 0 lỗi Console, góc camera hợp lệ và chuyển qua lại giữa các bản đồ không bị dính Renderer cũ (đạt từ 42 đến 107 bài kiểm tra mỗi map và 975 bài kiểm tra trên đủ 30 màn). Đồng thời tối ưu hiệu năng bằng cách chuyển TerrainData cũ sang mesh tĩnh, đơn giản hóa collider vật cản nặng thành BoxCollider và dùng nạp cảnh Additive cho Nhà máy Boss để tránh tải lại map gốc."
    )

    # =========================================================================
    # PHẦN 2
    # =========================================================================
    add_section_heading(doc, "PHẦN 2. BẢNG TỔNG HỢP PACKAGE & KỸ THUẬT THỰC TẾ THEO TỪNG MAP")

    pkg_headers = ["Gói Unity Registry (Packages/manifest.json)", "Vai trò thực tế trong quy trình làm Map & Game"]
    pkg_rows = [
        ["Universal Render Pipeline (URP) 17.5.0", "Hệ đồ họa lõi của toàn bộ 6 map & sảnh chờ; cho phép chạy đa Renderer (Index 0 chuẩn, Index 1 quang học đáy biển)."],
        ["Input System 1.20.0 & uGUI 2.5.0", "Điều khiển camera 360° (chuột/phím/cảm ứng), chiến đấu theo lượt, HUD bản đồ và minigame Audition."],
        ["PostProcessing 3.5.4 & Timeline 1.8.12", "Hiệu ứng làm mờ chuyển cảnh (Gaussian DoF Blur, Bloom, Chromatic Aberration) và hoạt cảnh chiêu cuối."],
        ["ProBuilder 6.1.4 & glTFast 6.20.0", "Dựng hình khối nhanh trong Editor và hỗ trợ xử lý các mô hình 3D chuẩn glTF/GLB."],
        ["AR Foundation / ARCore / ARKit 6.5.1", "Hạ tầng sẵn sàng ghép đấu trường vào không gian thực tế tăng cường (AR) trên di động."],
        ["Unity Inference Engine (Sentis) 2.6.1", "Chạy trực tiếp mô hình Deep Learning Bot AI (.onnx) offline ngay trong từng bản đồ chiến đấu."],
    ]
    add_styled_table(doc, pkg_headers, pkg_rows, [6.2, 10.4], font_pt=10.1)

    map_headers = ["Bản đồ (Scene)", "Package & Tài nguyên đã thu thập", "Kỹ thuật xử lý & Điểm nhấn riêng", "Kiểm thử"]
    map_rows = [
        [
            "Map 1: City Street\n(StreetCity_Battle)",
            "File GLB street_city_buildings_8.glb (73 mesh, 77.066 tam giác, lưu gốc tại Sources/).",
            "Python đổi trục & PBR URP; dựng đại lộ rộng 18m có collider, vạch đường, đèn phố; phóng 4× khối nhà.",
            "45 test battle\n118 test chuyển map"
        ],
        [
            "Map 2: Warehouse 09\n(Warehouse_Battle)",
            "Unity Asset Store: SciFi Warehouse Kit (tường, cửa kho, cầu thang, kệ, thùng, ống gió).",
            "Ghép kho 48×42×18m chừa trần cao cho Ultimate; nhân bản material URP/Lit giữ nguyên gói gốc; shader biển hiệu.",
            "42 test battle\n106 test chuyển map"
        ],
        [
            "Map 3: Desert Outpost\n(Desert_Battle)",
            "2 GLB (old_shack, watchtower) + InfinitaStudio Mountains, Abandoned & Desert Buildings, Factory, Flora-Form.",
            "22 công trình, 32 cây, 28 xương rồng, 1.500 bụi cỏ; shader sa thạch phong hóa ErodedSandstone & 6 vùng bụi gió.",
            "66/66 test đạt"
        ],
        [
            "Map 4: Sunken Harbor\n(SunkenHarbor_Battle)",
            "Shipping Container, Industrial Tanks, TheTalesFactory PBR Rocks, Free Island, Flora-Form, WaterWorks, harbor_crane.glb.",
            "Đáy biển sâu 42m; viết Adapter sửa WaterWorks trên Unity 6; URP Renderer Index 1 + UnderwaterOptics + 30 cá + âm thanh PCM.",
            "80/80 test đạt"
        ],
        [
            "Map 5: Volcanic Caldera\n(Volcano_Battle)",
            "100% dựng thủ tục (Procedural, seed 83417) + texture Basalt_Albedo 2048×2048 + 5 shader tự viết.",
            "Sàn basalt 54×40m, 154 mặt lava chảy cuộn, HeatHaze, 71 điểm khói, skybox tro động, tiếng núi lửa tổng hợp PCM.",
            "62 test battle\n130 test chuyển map"
        ],
        [
            "Map 6: Orbital Frontier\n(OrbitalFrontier_Battle)",
            "Ảnh NASA Blue Marble + 2 GLB (AlienShip, Asteroids) + FreeSciFi, SF_Fighter, R35, Omega, Barking_Dog, SpaceSkies.",
            "Không trọng lực (zeroGravity), camera freeOrbit (farClip 10.000m), Trái Đất xoay, 7 tàu chiến, 88 asteroid, 6 thiên thạch.",
            "107/107 test đạt"
        ],
        [
            "Map Boss: Nhà máy Audition\n(FactoryAuditionDomain)",
            "Tái sử dụng gói TirgamesAssets/Factory (FactoryNight.unity) + shader BossDomainWarpOverlay tự viết.",
            "FactoryDomainBuilder tự chuyển 37 material sang URP/Lit (0 hồng), 9 đèn neon, đặt tại Y=−200 nạp Additive + Blur Warp.",
            "0 Error · 0 Pink\n0 Missing Scripts"
        ],
    ]
    add_styled_table(doc, map_headers, map_rows, [3.3, 4.9, 5.8, 2.6], font_pt=9.5)

    # =========================================================================
    # PHẦN 3
    # =========================================================================
    add_section_heading(doc, "PHẦN 3. MẪU LỜI NÓI THUYẾT TRÌNH (~2 PHÚT — ĐỌC TỰ NHIÊN)")

    add_callout(
        doc,
        "[0:00 – 0:40] MỞ ĐẦU — THU THẬP TÀI NGUYÊN & XỬ LÝ TƯƠNG THÍCH URP",
        [
            "\"Kính thưa Hội đồng, tiếp theo em xin trình bày quy trình xây dựng một bản đồ 3D hoàn chỉnh trong đồ án từ khâu thu thập tài nguyên đến khi đưa vào game chạy ổn định.",
            "Để tạo ra 6 chiến trường khác biệt hẳn nhau cùng không gian Nhà máy Audition cho Boss, em kết hợp 4 nguồn tài nguyên: các gói chính chủ từ Unity Package Manager (như URP 17.5, Input System, PostProcessing, AR Foundation, Unity Sentis), các bộ mô hình 3D miễn phí trên Asset Store, các tệp mô hình .GLB rời và cả phần địa hình/âm thanh tự sinh bằng code.",
            "Khó khăn lớn nhất khi gom nhiều gói bên ngoài về Unity 6 URP là lỗi vật liệu bị hồng (Pink Shader) hoặc script cũ không biên dịch được. Để giải quyết triệt để, em viết các script Python giải mã .GLB đổi đúng hệ trục và kênh vật liệu URP, nhân bản vật liệu sang URP/Lit vào thư mục riêng để không làm hỏng gói gốc, đồng thời viết lớp Adapter sửa lỗi tương thích cho gói nước WaterWorks.\""
        ],
        accent_hex="1D4ED8",
        bg_hex=HEX_BLUE_BG,
        italic_body=True
    )

    add_callout(
        doc,
        "[0:40 – 1:25] DỰNG CẢNH TỰ ĐỘNG & THỔI \"LINH HỒN\" RIÊNG CHO TỪNG MAP",
        [
            "\"Thay vì chỉ kéo thả thủ công dễ bị lệch tỷ lệ, em viết công cụ Editor Builder bằng C# cho từng bản đồ. Khi dựng, em luôn giữ nguyên tắc: chừa vùng sàn trung tâm phẳng và trần cao tối thiểu 18 mét theo chuẩn chiều cao Gundam 2,6 mét để camera xoay 360 độ và chiêu cuối bay cao không bị che khuất.",
            "Sau phần khung kiến trúc, em tạo điểm nhấn đồ họa riêng bằng Shader và hệ thống ánh sáng cho từng map: ví dụ Map Cảng chìm dưới độ sâu 42 mét sử dụng một URP Renderer riêng để mô phỏng quang học hấp thụ màu dưới nước; Map Núi lửa được sinh hoàn toàn bằng code với 154 mặt dung nham chảy và hiệu ứng bẻ cong khí nóng; còn Map Vũ trụ bật chế độ không trọng lực với Trái Đất từ ảnh NASA và tầm nhìn xa 10.000 mét.\""
        ],
        accent_hex="059669",
        bg_hex=HEX_GREEN_BG,
        italic_body=True
    )

    add_callout(
        doc,
        "[1:25 – 2:00] GẮN CAMERA, KẾT NỐI HỆ THỐNG & KIỂM THỬ TỰ ĐỘNG",
        [
            "\"Bước cuối cùng, em neo đội hình Gundam và cấu hình góc camera sau lưng có sẵn cổng mở rộng cho camera AR, đăng ký bản đồ vào hệ thống Catalog, Build Settings, 6 ghim 3D Hologram tại sảnh chờ và gắn cấp độ AI tương ứng.",
            "Đặc biệt, mỗi bản đồ đều có bộ script kiểm thử tự động xác nhận 0 lỗi Missing Script, 0 shader hồng và chuyển cảnh mượt qua lại giữa toàn bộ các map — đạt từ 42 đến 107 bài kiểm tra cho từng bản đồ và 975 bài kiểm tra trên đủ 30 màn chơi ạ!\""
        ],
        accent_hex="B91C1C",
        bg_hex=HEX_RED_BG,
        italic_body=True
    )

    # =========================================================================
    # PHẦN 4
    # =========================================================================
    add_section_heading(doc, "PHẦN 4. BẢNG \"TỦ\" TRẢ LỜI NHANH Q&A HỘI ĐỒNG VỀ THIẾT KẾ MAP 3D")

    qa_headers = ["Nếu thầy/cô hỏi về cách làm Map...", "Câu trả lời gọn, chắc kỹ thuật bằng lời đời thường"]
    qa_rows = [
        [
            "1. Dùng nhiều package miễn phí trên Asset Store thì phần công sức kỹ thuật của em nằm ở đâu?",
            "\"Dạ, gói Asset chỉ là 'gạch rời' thô thôi ạ. Phần kỹ thuật em làm gồm: xử lý tương thích Built-in/HDRP sang Unity 6 URP không bị hồng shader, viết script Python chuyển đổi file GLB, viết C# Editor Builder ghép bố cục chuẩn tỷ lệ Gundam, viết các shader riêng (dung nham, đáy biển 42m, khí nóng, hành tinh), gắn camera chiến đấu và kiểm thử tự động hàng trăm tiêu chí ạ.\""
        ],
        [
            "2. Gặp lỗi mô hình bị màu hồng (Pink Shader) khi tải package về thì em xử lý thế nào?",
            "\"Dạ nguyên nhân là gói cũ dùng shader Built-in hoặc HDRP chưa khớp với URP 17.5. Em nhân bản material sang thư mục riêng của map rồi dùng code tự chuyển sang URP/Lit và ánh xạ lại đúng các kênh Albedo, Normal, Metallic/Smoothness và Alpha, nhờ vậy vừa hết 100% lỗi hồng vừa giữ nguyên gói gốc sạch sẽ ạ.\""
        ],
        [
            "3. Tại sao em lại viết script Editor Builder bằng C# thay vì kéo thả tay cho nhanh?",
            "\"Dạ kéo thả tay dễ bị lệch vị trí, mất đồng bộ và rất khó sửa khi cần đổi tỷ lệ. Viết Editor Builder giúp dựng lại toàn bộ map chỉ bằng 1 nút bấm, tự động sao lưu bản cũ, bảo đảm sàn đấu luôn đúng tâm (0,0,0) và tách riêng Prefab môi trường không đụng chạm tới code chiến đấu ạ.\""
        ],
        [
            "4. Hiệu ứng dưới đáy biển 42m ở Map Sunken Harbor có làm các map khác bị xanh lè theo không?",
            "\"Dạ không ạ, em cấu hình riêng một URP Renderer (HarborRenderer ở Index 1) và chỉ gán cho camera của map Sunken Harbor; còn các map khác vẫn dùng Renderer mặc định (Index 0), có kiểm thử tự động xác nhận chuyển map sang Sa mạc hay Vũ trụ vẫn trả về ánh sáng bình thường ạ.\""
        ],
        [
            "5. Các map có hàng trăm chi tiết và file GLB lớn (như cần cẩu 255 nghìn tam giác) có làm nặng máy không?",
            "\"Dạ em tối ưu bằng 4 cách: dùng mô hình modular tái sử dụng chung vật liệu, chuyển địa hình TerrainData cũ thành mesh gọn nhẹ, thay MeshCollider nặng của các vật thể lớn bằng BoxCollider đơn giản, và riêng Nhà máy Audition nạp theo kiểu Additive để không phải tải lại toàn bộ map Vũ trụ ạ.\""
        ],
        [
            "6. Sao phải tự viết script Python nhập file .GLB thay vì cứ thả thẳng vào Unity?",
            "\"Dạ vì nhiều file .GLB tải ngoài có hệ trục tọa độ và kênh vật liệu Metallic-Roughness khác với Unity URP. Script Python giúp em tách chính xác từng nhóm mesh, đảo trục đúng hướng, giữ nguyên bản gốc ở thư mục Sources/ và chuyển mượt sang cấu trúc prefab chiến trường của dự án ạ.\""
        ],
        [
            "7. Các map này có gắn được với tính năng AR của đồ án không?",
            "\"Dạ có ạ, ngoài việc đã cài sẵn gói AR Foundation/ARCore/ARKit 6.5.1, toàn bộ chiến trường đều neo gọn trong khối BattleContent quanh gốc tọa độ và Camera chiến đấu có sẵn hàm UseExternalCamera để chuyển sang camera AR khi triển khai trên thiết bị di động ạ.\""
        ],
    ]
    add_styled_table(doc, qa_headers, qa_rows, [5.4, 11.2], font_pt=10.2)

    add_callout(
        doc,
        "6 ĐIỂM NHỚ NHANH ĐỂ NÓI TỰ TIN PHẦN QUY TRÌNH LÀM MAP 3D",
        [
            "① 7 bước khép kín: Ý tưởng/Quy hoạch → Thu thập 4 nguồn → Chuẩn hóa URP 17.5 → C# Editor Builder → Ánh sáng/Shader/VFX → Gắn Camera/Game → Kiểm thử tự động.",
            "② 4 nguồn tài nguyên thật: Unity Registry (URP 17.5, AR 6.5.1, Sentis 2.6.1) · Asset Store miễn phí · File .GLB giải mã bằng Python · Tự sinh Procedural (Volcano seed 83417, NASA Earth, âm thanh PCM 0 bản quyền).",
            "③ Trị dứt điểm lỗi hồng Shader: Nhân bản Material sang URP/Lit ở thư mục riêng từng map, giữ nguyên gói gốc (Nhà máy Audition tự chuyển 37/37 material, đạt 0 hồng).",
            "④ Quy hoạch chuẩn tỷ lệ: Lấy Gundam cao 2,6 m làm mốc → luôn chừa tâm sàn (0, 0, 0) trống và trần ≥ 18 m cho Ultimate + Camera xoay 360° (farClip 10.000 m).",
            "⑤ Điểm nhấn đồ họa riêng từng map: Đáy biển 42m dùng URP Renderer Index 1 (HarborRenderer); Núi lửa có 154 mặt lava + 71 điểm khói; Vũ trụ không trọng lực (zeroGravity).",
            "⑥ Kiểm thử tự động & Tối ưu: 42–107 test/map và 975 test trên đủ 30 màn (0 Error, 0 Pink Shader, 0 Missing Scripts); dùng BoxCollider nhẹ & nạp Nhà máy kiểu Additive."
        ],
        accent_hex="059669",
        bg_hex=HEX_GREEN_BG
    )

    os.makedirs(os.path.dirname(OUT_DOCX), exist_ok=True)
    doc.save(OUT_DOCX)
    print("Saved:", OUT_DOCX)


if __name__ == "__main__":
    build_doc()
