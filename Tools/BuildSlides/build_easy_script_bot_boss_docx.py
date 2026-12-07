"""
Generates a clean, presenter-friendly Microsoft Word (.docx) oral defense guide:
TAI_LIEU_THUYET_TRINH_DE_HIEU_BOT_VA_BOSS.docx
Plain-language explanation, ~2-minute spoken script, live demo cues, and Q&A cheat sheet
for the Deep Learning Bot AI & Map 6 Final Boss (Factory Audition Domain) in AR_Transformer_Gundam.
"""
from __future__ import annotations

import os
from typing import List

from docx import Document
from docx.enum.table import WD_ALIGN_VERTICAL, WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement, parse_xml
from docx.oxml.ns import nsdecls, qn
from docx.shared import Cm, Pt, RGBColor

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
OUT_DOCX = os.path.join(PROJECT_ROOT, "Presentation", "TAI_LIEU_THUYET_TRINH_DE_HIEU_BOT_VA_BOSS.docx")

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


def set_cell_shading(cell, fill_hex: str):
    tcPr = cell._tc.get_or_add_tcPr()
    shd = parse_xml(f'<w:shd {nsdecls("w")} w:fill="{fill_hex}"/>')
    tcPr.append(shd)


def set_cell_margins(cell, top=60, bottom=60, left=100, right=100):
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
    set_cell_margins(cell, top=105, bottom=105, left=160, right=160)
    tcPr = cell._tc.get_or_add_tcPr()
    tcPr.append(parse_xml(
        f'<w:tcBorders {nsdecls("w")}>'
        f'<w:top w:val="none"/><w:left w:val="none"/><w:right w:val="none"/>'
        f'<w:bottom w:val="single" w:sz="18" w:space="0" w:color="3B82F6"/>'
        f'</w:tcBorders>'
    ))

    p0 = cell.paragraphs[0]
    p0.alignment = WD_ALIGN_PARAGRAPH.LEFT
    p0.paragraph_format.space_after = Pt(3)
    r0 = p0.add_run(badge)
    r0.font.name = "Times New Roman"
    r0.font.size = Pt(9.8)
    r0.font.bold = True
    r0.font.color.rgb = RGBColor(0x93, 0xC5, 0xFD)

    p1 = cell.add_paragraph()
    p1.alignment = WD_ALIGN_PARAGRAPH.LEFT
    p1.paragraph_format.space_after = Pt(4)
    p1.paragraph_format.line_spacing = 1.12
    r1 = p1.add_run(title)
    r1.font.name = "Times New Roman"
    r1.font.size = Pt(16.5)
    r1.font.bold = True
    r1.font.color.rgb = RGBColor(0xFF, 0xFF, 0xFF)

    p2 = cell.add_paragraph()
    p2.alignment = WD_ALIGN_PARAGRAPH.LEFT
    p2.paragraph_format.space_after = Pt(0)
    r2 = p2.add_run(subtitle)
    r2.font.name = "Times New Roman"
    r2.font.size = Pt(10.8)
    r2.font.italic = True
    r2.font.color.rgb = RGBColor(0xE2, 0xE8, 0xF0)

    sp = doc.add_paragraph()
    sp.paragraph_format.space_before = Pt(0)
    sp.paragraph_format.space_after = Pt(5)
    sp.paragraph_format.line_spacing = Pt(5)


def add_section_heading(doc: Document, text: str):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(5.2)
    p.paragraph_format.space_after = Pt(3.0)
    p.paragraph_format.keep_with_next = True
    pPr = p._p.get_or_add_pPr()
    pPr.append(parse_xml(f'<w:pBdr {nsdecls("w")}><w:bottom w:val="single" w:sz="10" w:space="3" w:color="{HEX_NAVY}"/></w:pBdr>'))
    r = p.add_run(text)
    r.font.name = "Times New Roman"
    r.font.size = Pt(13.8)
    r.font.bold = True
    r.font.color.rgb = NAVY
    return p


def add_sub_heading(doc: Document, text: str):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(5.5)
    p.paragraph_format.space_after = Pt(2.0)
    p.paragraph_format.keep_with_next = True
    r = p.add_run(text)
    r.font.name = "Times New Roman"
    r.font.size = Pt(12.2)
    r.font.bold = True
    r.font.color.rgb = BLUE
    return p


def add_bullet(doc: Document, bold_prefix: str, text: str, space_after: float = 2.0):
    p = doc.add_paragraph(style="List Bullet")
    p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
    p.paragraph_format.line_spacing = 1.13
    p.paragraph_format.space_after = Pt(space_after)
    if bold_prefix:
        rb = p.add_run(bold_prefix)
        rb.font.name = "Times New Roman"
        rb.font.size = Pt(10.8)
        rb.font.bold = True
        rb.font.color.rgb = DARK_TEXT
    r = p.add_run(text)
    r.font.name = "Times New Roman"
    r.font.size = Pt(10.8)
    r.font.color.rgb = DARK_TEXT
    return p


def add_body(doc: Document, text: str, bold_prefix: str = "", space_after: float = 4.0):
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
    p.paragraph_format.line_spacing = 1.2
    p.paragraph_format.space_after = Pt(space_after)
    if bold_prefix:
        rb = p.add_run(bold_prefix)
        rb.font.name = "Times New Roman"
        rb.font.size = Pt(10.8)
        rb.font.bold = True
        rb.font.color.rgb = DARK_TEXT
    r = p.add_run(text)
    r.font.name = "Times New Roman"
    r.font.size = Pt(10.8)
    r.font.color.rgb = DARK_TEXT
    return p


def add_callout(doc: Document, title: str, paragraphs: List[str], accent_hex: str = "1D4ED8", bg_hex: str = HEX_BLUE_BG, italic_body: bool = False):
    tbl = doc.add_table(rows=1, cols=1)
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    tbl.rows[0]._tr.get_or_add_trPr().append(OxmlElement("w:cantSplit"))
    cell = tbl.cell(0, 0)
    cell.width = Cm(16.6)
    set_cell_shading(cell, bg_hex)
    set_cell_margins(cell, top=55, bottom=55, left=130, right=120)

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
    p0.paragraph_format.line_spacing = 1.15
    p0.paragraph_format.space_after = Pt(3)
    p0.paragraph_format.keep_with_next = True
    r0 = p0.add_run(title)
    r0.font.name = "Times New Roman"
    r0.font.size = Pt(11.3)
    r0.font.bold = True
    r0.font.color.rgb = t_rgb

    for idx, para_text in enumerate(paragraphs):
        p = cell.add_paragraph()
        p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
        p.paragraph_format.line_spacing = 1.13
        p.paragraph_format.space_after = Pt(0 if idx == len(paragraphs) - 1 else 2.5)
        r = p.add_run(para_text)
        r.font.name = "Times New Roman"
        r.font.size = Pt(10.5)
        r.font.italic = italic_body
        r.font.color.rgb = DARK_TEXT

    sp = doc.add_paragraph()
    sp.paragraph_format.space_before = Pt(0)
    sp.paragraph_format.space_after = Pt(4)
    sp.paragraph_format.line_spacing = Pt(4)


def add_styled_table(doc: Document, headers: List[str], rows: List[List[str]], col_widths_cm: List[float], font_pt: float = 10.6):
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
        set_cell_margins(cell, top=60, bottom=60, left=85, right=85)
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
            set_cell_margins(cell, top=38, bottom=38, left=75, right=75)
            p = cell.paragraphs[0]
            p.alignment = WD_ALIGN_PARAGRAPH.LEFT
            p.paragraph_format.line_spacing = 1.11
            p.paragraph_format.space_after = Pt(0)
            r = p.add_run(val)
            r.font.name = "Times New Roman"
            r.font.size = Pt(font_pt - 0.6)
            if j == 0:
                r.font.bold = True
                r.font.color.rgb = NAVY
            else:
                r.font.color.rgb = DARK_TEXT

    sp = doc.add_paragraph()
    sp.paragraph_format.space_before = Pt(0)
    sp.paragraph_format.space_after = Pt(4)
    sp.paragraph_format.line_spacing = Pt(4)


def build_doc():
    doc = Document()

    for s in doc.sections:
        s.page_width = Cm(21.0)
        s.page_height = Cm(29.7)
        s.top_margin = Cm(1.45)
        s.bottom_margin = Cm(1.45)
        s.left_margin = Cm(2.0)
        s.right_margin = Cm(2.0)
        s.different_first_page_header_footer = True

        hdr = s.header.paragraphs[0]
        hdr.alignment = WD_ALIGN_PARAGRAPH.RIGHT
        rh = hdr.add_run("Tài liệu Thuyết trình dễ hiểu — Deep Learning Bot AI & Final Boss Map 6")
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
        "GIẢI THÍCH DỄ HIỂU: DEEP LEARNING BOT AI & FINAL BOSS MAP 6",
        "Hiểu bản chất trong 1 phút • Mẫu lời nói thuyết trình (~2 phút) • Kịch bản Demo • Bảng tủ Q&A Hội đồng"
    )

    # =========================================================================
    # PHẦN 1
    # =========================================================================
    add_section_heading(doc, "PHẦN 1. HIỂU BẢN CHẤT TRONG 1 PHÚT (KHÔNG DÙNG TOÁN PHỨC TẠP)")

    add_sub_heading(doc, "1.1. Tại sao phải dùng Deep Learning cho Bot thay vì code luật cũ?")
    add_bullet(
        doc,
        "Bot cũ rất \"máy móc\": ",
        "Cứ lượt chẵn đánh thường, lượt lẻ đánh combo. Nếu lên map sau game chỉ bơm thêm máu và sát thương thì người chơi chỉ thấy quái \"trâu hơn\", chứ không cảm thấy quái \"khôn hơn\"."
    )
    add_bullet(
        doc,
        "Bot mới có \"bộ não\" thật: ",
        "Thay vì lập trình tay hàng loạt câu lệnh if-else, hệ thống cho Bot tự tập đánh hơn 348.000 lượt trên máy tính bằng Học tăng cường sâu (PPO). Đánh trúng, phá khiên hoặc thủ đúng lúc sẽ được thưởng điểm; đánh dở bị né hoặc thua sẽ bị trừ điểm — nhờ vậy Bot tự rút ra chiến thuật khôn nhất."
    )
    add_bullet(
        doc,
        "Đóng gói siêu nhẹ, chạy offline hoàn toàn: ",
        "Sau khi huấn luyện xong, toàn bộ bộ não được xuất thành duy nhất 1 tệp ONNX nặng chỉ 247,6 KB (GundamBotPolicy.onnx), nhúng thẳng vào Unity chạy trực tiếp qua Unity Sentis 2.6.1 — không cần Internet, không cần bật server Python ngoài khi chơi."
    )

    add_sub_heading(doc, "1.2. Bộ não Bot suy nghĩ kiểu gì? (Hiểu nhanh 2 chữ PPO và GRU)")
    add_body(doc, "Hãy tưởng tượng bộ não 247 KB của Bot được ghép từ hai nửa hoạt động song song:")
    add_bullet(
        doc,
        "Nửa 1 — Mắt nhìn tình huống hiện tại (MLP): ",
        "Quan sát máu hai bên, xem người chơi có đang dựng khiên Guard không, xem thanh năng lượng Chiêu cuối (Ultimate) của người chơi đã đầy 100% chưa, và đang ở bản đồ số mấy."
    )
    add_bullet(
        doc,
        "Nửa 2 — Trí nhớ ngắn hạn đọc thói quen (GRU): ",
        "Ghi nhớ 6 lượt gần nhất của người chơi để \"đọc vị\" lối đánh và phản đòn khắc chế:"
    )
    add_callout(
        doc,
        "3 TÌNH HUỐNG KHẮC CHẾ DỄ KỂ TRƯỚC HỘI ĐỒNG",
        [
            "• Thấy người chơi hay dựng khiên thủ (Guard) → Bot tự chọn bắn xuyên giáp (GuardBreakShot) phá khiên.",
            "• Thấy người chơi hay bấm Space né quá sớm → Bot chọn đòn nhử trễ nhịp (DelayedFeint) để bắt bài.",
            "• Thấy thanh Chiêu cuối của người chơi đầy 100% sắp dội bom diện rộng → Bot tự dựng khiên phòng thủ (TacticalGuard) giảm 50% sát thương để sống sót."
        ],
        accent_hex="059669",
        bg_hex=HEX_GREEN_BG
    )

    add_sub_heading(doc, "1.3. Chỉ có 1 tệp não 247 KB, làm sao Bot mạnh dần qua 6 Map (30 Level)?")
    add_body(
        doc,
        "Thay vì huấn luyện 30 con AI riêng biệt cho nặng máy, bộ não duy nhất này được gắn 3 \"núm vặn\" tăng dần từ Map 1 đến Map 6, cộng thêm cơ chế chống nản tự động:"
    )
    add_bullet(
        doc,
        "Núm 1 — Mở khóa kỹ năng (Action Mask): ",
        "Map 1 chỉ mở 2 chiêu cơ bản; lên các map sau mở dần đủ 6 kỹ năng chiến thuật (phá giáp, nhử trễ nhịp, dựng khiên, kích xung đồng đội)."
    )
    add_bullet(
        doc,
        "Núm 2 — Độ nghiêm túc (Nhiệt độ chọn chiêu τ): ",
        "Ở Map đầu vặn lỏng (τ = 2,00) để Bot đánh phóng khoáng, đôi lúc chọn chiêu chưa tối ưu giúp người mới dễ làm quen; càng lên Map cao càng vặn chặt (đến τ = 0,15 ở Map 6) giúp Boss chọn gần như chuẩn tuyệt đối."
    )
    add_bullet(
        doc,
        "Núm 3 — Cổng mở trí nhớ đọc bài (Hệ số α): ",
        "Ở Map 1–2 tắt hẳn nhánh nhớ 6 lượt (α = 0) để Bot chưa bắt bài người chơi. Từ Map 3 trở lên mở dần tới 100% (α = 1) để Bot đọc thói quen ngày càng sắc bén."
    )
    add_bullet(
        doc,
        "Cơ chế cân bằng động (DDA chống nản): ",
        "Nếu người chơi thua 2 trận liên tiếp, game tự nới lỏng độ khó nhẹ tay một chút (+0,25); ngược lại nếu thắng dễ 3 trận liền, AI tự siết chặt hơn (−0,10) để trận đấu luôn kịch tính."
    )

    add_sub_heading(doc, "1.4. Điểm nhấn: Final Boss Map 6 (Chế độ 08 CHALLENGE → CH-6)")
    add_bullet(
        doc,
        "Tiến trình 6 bản đồ: ",
        "Qua 5 map đầu (Thành phố → Nhà kho → Sa mạc → Cảng chìm → Núi lửa), đội hình bot tăng dần từ 1 lên 3 con, tăng máu, sát thương và độ khôn AI."
    )
    add_bullet(
        doc,
        "Boss khổng lồ duy nhất ở Map 6 (Vũ trụ): ",
        "Chỉ xuất hiện đúng 1 con Final Boss kích thước lớn gấp 1,58 lần, máu gấp 4,6 lần, chạy não AI ở cấp tối đa Level 30."
    )
    add_bullet(
        doc,
        "Pha 2 — Kéo vào Nhà máy chơi Audition 15 giây: ",
        "Khi người chơi đánh Boss xuống còn ≤ 50% máu, tới lượt Boss nó kích hoạt hiệu ứng làm mờ chuyển cảnh (URP Blur Warp), kéo cả hai sang không gian Nhà máy riêng (nạp chồng Additive) bắt chơi Audition trong 15 giây (nhịp 124 BPM, bấm mũi tên + Space đúng nhịp). Nếu sai quá 3 lần (tới lỗi thứ 4) → người chơi mất 50% máu; nếu thắng (trụ hết 15s với ≤ 3 lỗi) → Boss mất ngay 50% máu, sau đó chuyển cảnh trả về Vũ trụ đánh tiếp mà không mất bất kỳ thông số máu hay năng lượng nào."
    )

    # =========================================================================
    # PHẦN 2
    # =========================================================================
    add_section_heading(doc, "PHẦN 2. MẪU LỜI NÓI THUYẾT TRÌNH (~2 PHÚT — ĐỌC TỰ NHIÊN)")

    add_callout(
        doc,
        "[0:00 – 0:30] MỞ ĐẦU — ĐẶT VẤN ĐỀ & GIẢI PHÁP CỐT LÕI",
        [
            "\"Kính thưa Hội đồng, phần tiếp theo em xin trình bày cách xây dựng AI cho Bot và Boss để game thực sự khó dần và thông minh hơn qua 6 bản đồ.",
            "Trước đây, Bot trong game chỉ đánh theo luật chẵn/lẻ cố định, nên nếu lên màn cao mà chỉ tăng máu và sát thương thì người chơi sẽ thấy Bot chỉ 'trâu hơn' chứ không 'khôn hơn'. Vì vậy, em đã áp dụng Học tăng cường sâu (PPO kết hợp mạng nhớ GRU), huấn luyện hơn 348 nghìn lượt rồi xuất ra duy nhất 1 tệp mô hình ONNX chỉ 247 KB nhúng trực tiếp vào Unity để chạy hoàn toàn offline bằng Unity Sentis, không cần server ngoài.\""
        ],
        accent_hex="1D4ED8",
        bg_hex=HEX_BLUE_BG,
        italic_body=True
    )

    add_callout(
        doc,
        "[0:30 – 1:15] THÂN BÀI — 4 TẦNG TĂNG SỨC MẠNH QUA 6 MAP",
        [
            "\"Để chỉ dùng 1 bộ não AI mà vẫn tạo ra sức mạnh tăng dần từ Dễ đến Khó qua 6 bản đồ, em kết hợp 4 tầng:",
            "• Thứ nhất là tăng dần đội hình từ 1 lên 3 Bot cùng chỉ số máu và sát thương theo từng bản đồ.",
            "• Thứ hai là mở khóa dần từ 2 lên 6 kỹ năng chiến thuật, đồng thời điều chỉnh độ chặt của xác suất chọn chiêu để màn đầu Bot đánh nhẹ tay, màn cuối đánh sắc bén nhất.",
            "• Thứ ba là mở dần nhánh trí nhớ 6 lượt từ Map 3 trở đi giúp Bot tự đọc thói quen người chơi — thấy thủ nhiều thì phá giáp, thấy né sớm thì đánh trễ nhịp, thấy sắp đầy chiêu cuối thì tự dựng khiên phòng thủ.",
            "• Và thứ tư là cơ chế riêng của Final Boss ở Map 6 (chế độ Challenge): chỉ có 1 con Boss khổng lồ duy nhất chạy AI mạnh nhất; khi còn nửa máu tới lượt nó, game tạo hiệu ứng làm mờ chuyển cảnh kéo người chơi vào không gian Nhà máy chơi Audition 15 giây — sai quá 3 lần mình mất 50% máu, còn thắng thì Boss mất 50% máu rồi quay về Vũ trụ đánh tiếp.\""
        ],
        accent_hex="1D4ED8",
        bg_hex=HEX_BLUE_BG,
        italic_body=True
    )

    add_callout(
        doc,
        "[1:15 – 2:00] CON SỐ THỰC NGHIỆM & DẪN VÀO DEMO TRỰC TIẾP",
        [
            "\"Về mặt số liệu thực nghiệm, ở cấp Boss cuối, Bot Deep Learning của em đạt tỷ lệ thắng 53,8% so với Bot luật cũ chỉ 12,5%. Đặc biệt, khi em so sánh với thuật toán Tham lam (Greedy), Greedy vì chỉ nhìn 1 bước nên 0% biết dựng khiên trước chiêu cuối, còn mô hình PPO+GRU của em tự học được cách chủ động dựng khiên tới 57,1%.",
            "Sau đây em xin phép Demo trực tiếp màn Boss Map 6, bật bảng AI HUD (phím B hoặc F3) để Hội đồng xem mạng AI tính xác suất từng chiêu theo thời gian thực, và bấm phím F8 để trình diễn pha chuyển cảnh làm mờ vào Nhà máy chơi Audition ạ!\""
        ],
        accent_hex="B91C1C",
        bg_hex=HEX_RED_BG,
        italic_body=True
    )

    add_callout(
        doc,
        "CHECKLIST THAO TÁC DEMO TRỰC TIẾP TRÊN UNITY (30 GIÂY GHI ĐIỂM)",
        [
            "Bước 1: Tại sảnh chờ (HomeLobby) → chọn BATTLE → bấm thẻ 08 CHALLENGE → chọn CH-6 ORBITAL FRONTIER · FINAL BOSS → bấm DEPLOY.",
            "Bước 2: Bấm nút AI HUD (hoặc phím B / F3) ở góc trên để chiếu trực tiếp mô hình GundamBotPolicy.onnx đang suy luận xác suất 6 chiêu theo thời gian thực.",
            "Bước 3: Bấm nút DEMO AUDITION [F8] (hoặc đánh Boss xuống ≤ 50% HP) để trình diễn hiệu ứng làm mờ URP Warp kéo vào Nhà máy Audition 15s (nhịp 124 BPM), bấm vài phím mũi tên + Space rồi quay về Vũ trụ nguyên trạng."
        ],
        accent_hex="D97706",
        bg_hex=HEX_AMBER_BG
    )

    # =========================================================================
    # PHẦN 3
    # =========================================================================
    add_section_heading(doc, "PHẦN 3. BẢNG \"TỦ\" TRẢ LỜI NHANH Q&A HỘI ĐỒNG & 6 CON SỐ VÀNG")

    qa_headers = ["Câu hỏi Hội đồng hay hỏi", "Câu trả lời gọn gàng bằng lời đời thường"]
    qa_rows = [
        [
            "1. Sao không dùng luật Greedy hay if-else cho nhẹ?",
            "\"Dạ, em có chạy đối chứng trực tiếp luôn ạ: Greedy chỉ nhìn sát thương ngay trước mắt nên khi người chơi đầy chiêu cuối, nó 0% biết bật khiên phòng thủ nên dễ bị quét sạch. Còn Deep RL nhìn dài nhiều lượt nên tự biết dựng khiên 57,1% ạ.\""
        ],
        [
            "2. Chạy mạng AI trong Unity có nặng hay giật lag không?",
            "\"Dạ không ạ, vì game đánh theo lượt nên vài giây Bot mới suy luận 1 lần (chỉ tốn khoảng 4,85 ms trong Editor, còn bản build chỉ ~1 ms), và tệp mô hình ONNX chỉ nặng 247,6 KB, chạy hoàn toàn offline không cần mạng.\""
        ],
        [
            "3. Sao chỉ dùng 1 tệp 247 KB mà không train 30 con AI cho 30 màn?",
            "\"Dạ nếu train 30 tệp sẽ nặng bộ nhớ và khó bảo trì. Em nhúng thẳng chỉ số Level vào đầu vào mạng kết hợp 3 núm điều chỉnh (mở chiêu, độ chặt xác suất τ và cổng trí nhớ α) nên 1 tệp duy nhất điều tiết mượt toàn bộ 6 map / 30 level ạ.\""
        ],
        [
            "4. Chữ GRU nghĩa là gì trong bài của em?",
            "\"Dạ hiểu đơn giản nó là bộ nhớ ngắn hạn giúp Bot nhớ lại 6 lượt đánh gần nhất của người chơi để đoán xem bạn hay né sớm hay hay dựng khiên thủ, từ đó chọn đòn khắc chế lại ạ.\""
        ],
        [
            "5. Kéo sang map Nhà máy rồi quay lại Vũ trụ có bị mất máu hay mất lượt không?",
            "\"Dạ không mất ạ, em nạp map Nhà máy theo kiểu chồng cảnh (Additive) ở vùng tách biệt Y = −200 rồi che bằng hiệu ứng làm mờ, nên toàn bộ máu, năng lượng và bộ não AI của màn Vũ trụ vẫn nằm nguyên trong bộ nhớ, chơi xong 15 giây Audition là trả lại y nguyên ạ.\""
        ],
        [
            "6. Nhạc Audition lấy ở đâu, có vướng bản quyền không?",
            "\"Dạ không ạ, em tự viết code tổng hợp sóng âm thanh nhịp 124 BPM (trống kick, snare, bass, synth) ngay trong Unity luôn, không dùng tệp MP3 bên ngoài nên chạy offline 100% và không vướng bản quyền.\""
        ],
        [
            "7. Nếu người chơi yếu quá đánh mãi không qua thì sao?",
            "\"Dạ em có tích hợp bộ cân bằng động DDA: nếu người chơi thua 2 trận liên tiếp, game tự động nới lỏng nhẹ nhiệt độ chọn chiêu của Bot (+0,25) để người chơi có cơ hội vượt qua mà không bị nản ạ.\""
        ],
    ]
    add_styled_table(doc, qa_headers, qa_rows, [5.4, 11.2], font_pt=10.0)

    add_callout(
        doc,
        "6 CON SỐ VÀNG NÊN NHỚ TRONG ĐẦU TRƯỚC KHI LÊN BẢO VỆ",
        [
            "① 348.160 lượt tự luyện (PPO + GRU)   •   ② 247,6 KB (1 tệp ONNX duy nhất, chạy offline Unity Sentis)",
            "③ 4,85 ms/lượt (~1 ms bản build, 0 giật lag)   •   ④ 53,8% tỷ lệ thắng Lv.30 (Bot cũ chỉ 12,5%)",
            "⑤ 57,1% chủ động dựng khiên trước Ultimate (Greedy 0,0%)   •   ⑥ Boss 1,58× / 4,6× HP · Audition 15s · 124 BPM · >3 lỗi −50% HP"
        ],
        accent_hex="059669",
        bg_hex=HEX_GREEN_BG
    )

    os.makedirs(os.path.dirname(OUT_DOCX), exist_ok=True)
    doc.save(OUT_DOCX)
    print("Saved:", OUT_DOCX)


if __name__ == "__main__":
    build_doc()
