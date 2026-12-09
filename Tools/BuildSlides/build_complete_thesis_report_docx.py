# -*- coding: utf-8 -*-
"""
Build the complete AR_Transformer_Gundam Capstone Word Report strictly matching the exact
form, cover border (bo vien), IUH logo, font sizes, line spacing (1.5), Nhan xet cua Giang vien,
Roman/Arabic pagination, auto TOC / Danh muc Hinh / Danh muc Bang, and clean academic table
styling of:
  D:/Downloads/422001503103_Nhom_03_BaoCao_ChuanChinh.docx
Output:
  D:/AR_Transformer_Gundam/Presentation/BAO_CAO_DO_AN_HOAN_CHINH_AR_TRANSFORMER_GUNDAM.docx
"""
import copy
import os
from docx import Document
from docx.shared import Cm, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_ALIGN_VERTICAL
from docx.oxml import OxmlElement, parse_xml
from docx.oxml.ns import qn, nsdecls

ROOT = r"D:\AR_Transformer_Gundam"
REF_TEMPLATE = r"D:\Downloads\422001503103_Nhom_03_BaoCao_ChuanChinh.docx"
CAP_DIR = os.path.join(ROOT, "Presentation", "CaptureScreens")
SLIDE_IMG_DIR = os.path.join(ROOT, "Presentation", "SlideImages")
FIG_DIR = os.path.join(ROOT, "Tools", "BuildSlides", "_report_figures")
ADV_FIG_DIR = os.path.join(ROOT, "Tools", "BuildSlides", "_advisor_docx_figures")
ADV_CHART_DIR = os.path.join(ROOT, "Tools", "SkillAdvisorAI", "Reports")
BOT_CHART_DIR = os.path.join(ROOT, "Tools", "BotAI", "Reports")
OUT_DOCX = os.path.join(ROOT, "Presentation", "BAO_CAO_DO_AN_CHUAN_FORM_IUH_AR_TRANSFORMER_GUNDAM.docx")

FONT_BODY = "Times New Roman"
FONT_CODE = "Consolas"
BORDER_GRAY = "A6A6A6"
HDR_TINT = "EAEFF7"

chap_fig_idx = {}
chap_tbl_idx = {}
total_figs = 0
total_tbls = 0


def set_cell_shading(cell, hex_color):
    tcPr = cell._tc.get_or_add_tcPr()
    for old in tcPr.findall(qn("w:shd")):
        tcPr.remove(old)
    tcPr.append(parse_xml(f'<w:shd {nsdecls("w")} w:fill="{hex_color}"/>'))


def set_cell_margins(cell, top=60, bottom=60, left=100, right=100):
    tcPr = cell._tc.get_or_add_tcPr()
    for old in tcPr.findall(qn("w:tcMar")):
        tcPr.remove(old)
    tcMar = OxmlElement("w:tcMar")
    for side, val in [("top", top), ("bottom", bottom), ("left", left), ("right", right)]:
        node = OxmlElement(f"w:{side}")
        node.set(qn("w:w"), str(val))
        node.set(qn("w:type"), "dxa")
        tcMar.append(node)
    tcPr.append(tcMar)


def style_academic_table(table, border_color=BORDER_GRAY):
    tblPr = table._tbl.tblPr
    for old in tblPr.findall(qn("w:tblBorders")):
        tblPr.remove(old)
    tblPr.append(parse_xml(
        f'<w:tblBorders {nsdecls("w")}>'
        f'<w:top w:val="single" w:sz="4" w:space="0" w:color="{border_color}"/>'
        f'<w:left w:val="single" w:sz="4" w:space="0" w:color="{border_color}"/>'
        f'<w:bottom w:val="single" w:sz="4" w:space="0" w:color="{border_color}"/>'
        f'<w:right w:val="single" w:sz="4" w:space="0" w:color="{border_color}"/>'
        f'<w:insideH w:val="single" w:sz="4" w:space="0" w:color="{border_color}"/>'
        f'<w:insideV w:val="single" w:sz="4" w:space="0" w:color="{border_color}"/>'
        f'</w:tblBorders>'
    ))


def replace_paragraph_runs(p, segments):
    """Replace text runs inside a paragraph while preserving paragraph pPr (borders, alignment, spacing)."""
    for r in list(p.runs):
        r._r.getparent().remove(r._r)
    for seg in segments:
        text, bold, italic, size_pt = seg
        r = p.add_run(text)
        r.font.name = FONT_BODY
        if bold is not None:
            r.bold = bold
        if italic is not None:
            r.italic = italic
        if size_pt is not None:
            r.font.size = Pt(size_pt)


def fill_existing_table(table, headers, rows_data, col_widths_cm=None, font_size=12.0, center_col0=False):
    # Resize rows cleanly
    target_rows = len(rows_data) + 1
    while len(table.rows) > target_rows:
        tr = table.rows[-1]._tr
        tr.getparent().remove(tr)
    while len(table.rows) < target_rows:
        table.add_row()

    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    table.autofit = False
    style_academic_table(table)

    all_rows = [headers] + rows_data
    for ri, rdata in enumerate(all_rows):
        row = table.rows[ri]
        row._tr.get_or_add_trPr().append(parse_xml(f'<w:cantSplit {nsdecls("w")}/>'))
        if ri == 0:
            row._tr.get_or_add_trPr().append(parse_xml(f'<w:tblHeader {nsdecls("w")}/>'))
        for ci, val in enumerate(rdata):
            cell = row.cells[ci]
            if col_widths_cm:
                cell.width = Cm(col_widths_cm[ci])
            set_cell_margins(cell, 55, 55, 95, 95)
            cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
            if ri == 0:
                set_cell_shading(cell, HDR_TINT)
            else:
                set_cell_shading(cell, "FFFFFF")
            p = cell.paragraphs[0]
            p.alignment = WD_ALIGN_PARAGRAPH.CENTER if (ri == 0 or (ci == 0 and center_col0) or (ci == 1 and len(all_rows[0]) == 2 and ri > 0 and len(str(val)) <= 12)) else WD_ALIGN_PARAGRAPH.LEFT
            p.paragraph_format.space_before = Pt(0)
            p.paragraph_format.space_after = Pt(0)
            p.paragraph_format.line_spacing = 1.15
            for r in list(p.runs):
                r._r.getparent().remove(r._r)
            r = p.add_run(str(val))
            r.font.name = FONT_BODY
            r.font.size = Pt(font_size)
            r.bold = (ri == 0) or (ci == 0 and font_size <= 11.5)


def pick(*paths):
    for p in paths:
        if p and os.path.exists(p):
            return p
    return None


def add_h1(doc, title, page_break=True):
    if page_break:
        doc.add_page_break()
    p = doc.add_paragraph(title, style="Heading 1")
    return p


def add_h2(doc, title):
    return doc.add_paragraph(title, style="Heading 2")


def add_h3(doc, title):
    return doc.add_paragraph(title, style="Heading 3")


def add_p(doc, text, bold_prefix=None, indent=True):
    p = doc.add_paragraph(style="Normal")
    p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
    if indent:
        p.paragraph_format.first_line_indent = Cm(0.85)
    if bold_prefix:
        rb = p.add_run(bold_prefix)
        rb.bold = True
        rb.font.name = FONT_BODY
    r = p.add_run(text)
    r.font.name = FONT_BODY
    return p


def add_bullets(doc, items):
    for item in items:
        p = doc.add_paragraph(style="Normal")
        p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
        p.paragraph_format.left_indent = Cm(0.85)
        p.paragraph_format.first_line_indent = Cm(-0.35)
        p.paragraph_format.space_after = Pt(4)
        rb0 = p.add_run("- ")
        rb0.font.name = FONT_BODY
        if isinstance(item, tuple):
            rb = p.add_run(item[0])
            rb.bold = True
            rb.font.name = FONT_BODY
            r = p.add_run(item[1])
            r.font.name = FONT_BODY
        else:
            r = p.add_run(str(item))
            r.font.name = FONT_BODY


def add_table(doc, chap_num, caption, headers, rows_data, col_widths_cm=None, font_size=11.0):
    global total_tbls
    total_tbls += 1
    chap_tbl_idx[chap_num] = chap_tbl_idx.get(chap_num, 0) + 1
    tno = f"{chap_num}.{chap_tbl_idx[chap_num]}"

    pc = doc.add_paragraph(f"Bảng {tno}. {caption}", style="Table Caption")
    pc.paragraph_format.keep_with_next = True

    tbl = doc.add_table(rows=len(rows_data) + 1, cols=len(headers))
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    tbl.autofit = False
    style_academic_table(tbl)

    # Header row
    hdr = tbl.rows[0]
    hdr._tr.get_or_add_trPr().append(parse_xml(f'<w:tblHeader {nsdecls("w")}/>'))
    hdr._tr.get_or_add_trPr().append(parse_xml(f'<w:cantSplit {nsdecls("w")}/>'))
    for ci, h in enumerate(headers):
        cell = hdr.cells[ci]
        if col_widths_cm:
            cell.width = Cm(col_widths_cm[ci])
        set_cell_shading(cell, HDR_TINT)
        set_cell_margins(cell, 55, 55, 85, 85)
        cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
        p = cell.paragraphs[0]
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p.paragraph_format.space_before = Pt(0)
        p.paragraph_format.space_after = Pt(0)
        p.paragraph_format.line_spacing = 1.15
        r = p.add_run(h)
        r.bold = True
        r.font.name = FONT_BODY
        r.font.size = Pt(font_size)

    for ri, rdata in enumerate(rows_data):
        row = tbl.rows[ri + 1]
        row._tr.get_or_add_trPr().append(parse_xml(f'<w:cantSplit {nsdecls("w")}/>'))
        for ci, val in enumerate(rdata):
            cell = row.cells[ci]
            if col_widths_cm:
                cell.width = Cm(col_widths_cm[ci])
            set_cell_margins(cell, 50, 50, 85, 85)
            cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
            p = cell.paragraphs[0]
            p.alignment = WD_ALIGN_PARAGRAPH.CENTER if (len(str(val)) <= 10 and ci > 0) else WD_ALIGN_PARAGRAPH.LEFT
            p.paragraph_format.space_before = Pt(0)
            p.paragraph_format.space_after = Pt(0)
            p.paragraph_format.line_spacing = 1.15
            r = p.add_run(str(val))
            r.font.name = FONT_BODY
            r.font.size = Pt(font_size)
            if ci == 0:
                r.bold = True

    sp = doc.add_paragraph(style="Normal")
    sp.paragraph_format.space_after = Pt(4)
    return tbl


def add_figure(doc, chap_num, path, caption, width_cm=15.0):
    global total_figs
    if not path or not os.path.exists(path):
        add_p(doc, f"[Thiếu hình minh họa: {path}]", indent=False)
        return
    total_figs += 1
    chap_fig_idx[chap_num] = chap_fig_idx.get(chap_num, 0) + 1
    fno = f"{chap_num}.{chap_fig_idx[chap_num]}"

    pi = doc.add_paragraph(style="Normal")
    pi.alignment = WD_ALIGN_PARAGRAPH.CENTER
    pi.paragraph_format.space_before = Pt(6)
    pi.paragraph_format.space_after = Pt(2)
    pi.paragraph_format.line_spacing = 1.0
    pi.paragraph_format.keep_with_next = True
    pi.add_run().add_picture(path, width=Cm(width_cm))

    doc.add_paragraph(f"Hình {fno}. {caption}", style="Figure Caption")


def add_figure_pair(doc, chap_num, path1, path2, caption, each_cm=7.5):
    global total_figs
    if not (path1 and path2 and os.path.exists(path1) and os.path.exists(path2)):
        if path1 and os.path.exists(path1):
            add_figure(doc, chap_num, path1, caption)
        return
    total_figs += 1
    chap_fig_idx[chap_num] = chap_fig_idx.get(chap_num, 0) + 1
    fno = f"{chap_num}.{chap_fig_idx[chap_num]}"

    tbl = doc.add_table(rows=1, cols=2)
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    tbl.autofit = False
    # Invisible borders for image layout table
    tbl._tbl.tblPr.append(parse_xml(
        f'<w:tblBorders {nsdecls("w")}>'
        '<w:top w:val="none"/><w:left w:val="none"/><w:bottom w:val="none"/>'
        '<w:right w:val="none"/><w:insideH w:val="none"/><w:insideV w:val="none"/>'
        '</w:tblBorders>'
    ))
    for ci, pth in enumerate([path1, path2]):
        cell = tbl.cell(0, ci)
        cell.width = Cm(7.9)
        set_cell_margins(cell, 20, 20, 35, 35)
        p = cell.paragraphs[0]
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p.paragraph_format.space_before = Pt(0)
        p.paragraph_format.space_after = Pt(0)
        p.paragraph_format.line_spacing = 1.0
        p.paragraph_format.keep_with_next = True
        p.add_run().add_picture(pth, width=Cm(each_cm))

    doc.add_paragraph(f"Hình {fno}. {caption}", style="Figure Caption")


def add_code_block(doc, title, code_text):
    tbl = doc.add_table(rows=1, cols=1)
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    tbl.autofit = False
    tbl.columns[0].width = Cm(15.8)
    style_academic_table(tbl, border_color=BORDER_GRAY)
    cell = tbl.cell(0, 0)
    cell.width = Cm(15.8)
    set_cell_shading(cell, "F7F9FC")
    set_cell_margins(cell, 80, 80, 120, 120)
    p = cell.paragraphs[0]
    p.alignment = WD_ALIGN_PARAGRAPH.LEFT
    p.paragraph_format.space_before = Pt(0)
    p.paragraph_format.space_after = Pt(0)
    p.paragraph_format.line_spacing = 1.12
    rt = p.add_run(f"# {title}\n")
    rt.bold = True
    rt.font.name = FONT_CODE
    rt.font.size = Pt(9.5)
    rc = p.add_run(code_text.strip())
    rc.font.name = FONT_CODE
    rc.font.size = Pt(8.8)
    sp = doc.add_paragraph(style="Normal")
    sp.paragraph_format.space_after = Pt(4)


def prepare_template():
    doc = Document(REF_TEMPLATE)

    # 1) Update Cover Page (Section 0) — PRESERVE P00 (cover border drawing), P01-P02, P03 (IUH logo), P07, P10, P11
    replace_paragraph_runs(doc.paragraphs[4], [
        ("BÁO CÁO ĐỒ ÁN CHUYÊN NGÀNH", True, None, 14.0),
        ("\nPHÁT TRIỂN GAME 3D & ỨNG DỤNG TRÍ TUỆ NHÂN TẠO", True, None, 14.0),
    ])
    replace_paragraph_runs(doc.paragraphs[5], [
        ("XÂY DỰNG GAME CHIẾN ĐẤU GUNDAM 3D ĐÁNH THEO LƯỢT", True, None, 16.0),
        ("\nAR_TRANSFORMER_GUNDAM TÍCH HỢP DEEP LEARNING & DOCKER CLOUD", True, None, 15.0),
    ])
    replace_paragraph_runs(doc.paragraphs[6], [
        ("(A 3D Turn-Based Gundam Tactical Game Integrating Deep RL Next-Move Advisor & Docker Cloud 4P)", True, True, None),
    ])
    replace_paragraph_runs(doc.paragraphs[8], [
        ("GIẢNG VIÊN HƯỚNG DẪN: [Học vị, Họ và tên Giảng viên hướng dẫn]", None, None, None),
    ])
    replace_paragraph_runs(doc.paragraphs[9], [
        ("Nhóm thực hiện", None, None, None),
    ])

    # Update Cover Student Table (Table 0)
    fill_existing_table(
        doc.tables[0],
        ["Họ tên sinh viên", "Mã số sinh viên"],
        [
            ["Phạm Hồng Phúc", "23708731"],
            ["Quách Ứng Duy", "23699521"],
            ["Phạm Khánh An", "[MSSV]"],
        ],
        col_widths_cm=[7.5, 4.5],
        font_size=13.0,
    )

    # 2) Update Nhận xét của Giảng viên (P13 — keep exact 12 dot-leader lines P14..P25, P26 Điểm đánh giá, Table 1 signature!)
    replace_paragraph_runs(doc.paragraphs[13], [
        ("Giảng viên hướng dẫn: ", True, None, None),
        ("[Học vị, Họ và tên Giảng viên hướng dẫn]", None, None, None),
    ])

    # 3) Update Lời cảm ơn (P28..P30 — keep P27 heading & P31 'Nhóm thực hiện')
    replace_paragraph_runs(doc.paragraphs[28], [(
        "Nhóm chúng em xin gửi lời cảm ơn chân thành đến Giảng viên hướng dẫn đã tận tình định hướng, góp ý về kiến trúc hệ thống, mô hình Học sâu Tăng cường (Deep Reinforcement Learning), hạ tầng đóng gói Docker Cloud và quy trình kiểm thử sản phẩm trong suốt quá trình thực hiện đồ án AR_Transformer_Gundam.",
        None, None, None)])
    replace_paragraph_runs(doc.paragraphs[29], [(
        "Nhóm cũng xin cảm ơn Quý Thầy Cô Khoa Công nghệ Thông tin, Trường Đại học Công nghiệp Thành phố Hồ Chí Minh đã tạo điều kiện học tập và môi trường nghiên cứu thuận lợi. Cảm ơn cộng đồng mã nguồn mở của Unity 6, Unity Inference Engine (Sentis), PyTorch, ONNX, FastAPI, Docker và PostgreSQL đã cung cấp các công cụ mạnh mẽ giúp nhóm huấn luyện mô hình trên GPU NVIDIA GeForce RTX 3060, triển khai máy chủ đám mây và đóng gói ứng dụng hoàn chỉnh.",
        None, None, None)])
    replace_paragraph_runs(doc.paragraphs[30], [(
        "Nhóm chịu trách nhiệm hoàn toàn về nội dung, mã nguồn, số liệu thực nghiệm và các hạn chế còn tồn tại trong báo cáo; rất mong nhận được ý kiến đóng góp quý báu từ Quý Thầy Cô để tiếp tục hoàn thiện hệ thống.",
        None, None, None)])

    # 4) Update Tóm tắt (P33..P36)
    replace_paragraph_runs(doc.paragraphs[33], [(
        "Đề tài xây dựng hoàn chỉnh trò chơi chiến thuật đánh theo lượt 3D mang tên AR_Transformer_Gundam trên nền tảng Unity 6 (URP 17.5). Hệ thống bao gồm 3 mẫu Gundam điều khiển được (Unicorn PG, Strike Rouge RG, Extreme EXA), 6 chiến trường 3D với 30 màn Chiến dịch, chế độ Tập luyện mở khóa 6 điểm bản đồ trên bàn Hologram 3D, chế độ Thử thách có Lãnh Địa Boss Audition 50% HP, hệ thống Trang bị 7 vị trí sạch mô hình 3D, Cài đặt Song ngữ Tiếng Việt – English trực tiếp và bộ trộn Nhạc nền Động Cyber-Mecha 6 trạng thái.",
        None, None, None)])
    replace_paragraph_runs(doc.paragraphs[34], [(
        "Trọng tâm học thuật của đồ án là ứng dụng Học sâu Tăng cường (PPO + GAE + Unrolled GRU) cho bài toán Trợ lý Chiến thuật Gợi ý Đòn đánh Tiếp theo (GundamSkillAdvisor.onnx — 96.975 tham số, 434,8 KB Opset-15) chạy offline trực tiếp trong Unity Inference Engine (Sentis CPU). Mạng nhận trạng thái 40 chiều, chuỗi lịch sử 6 lượt của Boss và Action Masking nội đồ thị để đồng thời xuất xác suất kỹ năng tối ưu (hiệu chuẩn nhiệt độ T = 1,15), xác suất thắng P(Win) và 6 mã giải thích XAI điều kiện hóa, song song với Bot AI địch GundamBotPolicy.onnx (253,5 KB).",
        None, None, None)])
    replace_paragraph_runs(doc.paragraphs[35], [(
        "Kết quả đánh giá trên 400 trận đấu Boss (3 Gundam × 4 cấp độ) cho thấy Deep PPO+GRU Advisor đạt tỷ lệ thắng 72,5%, vượt trội 25,7% so với luật Heuristic (46,8%) và 56,0% so với Random (16,5%); sai số hiệu chuẩn ECE giảm từ 0,1698 xuống 0,0719; độ nhất quán XAI đạt 100%; độ trễ suy luận trung bình đạt 0,393 ms trên CPU Sentis (< 1,5 ms khi tối ưu đồng thời cặp Kỹ năng – Mục tiêu) với sai số Parity PyTorch–Sentis dưới 10^-4. Về hạ tầng trực tuyến, Backend được container hóa bằng Docker Compose (FastAPI + WebSocket + PostgreSQL 16) và triển khai thực tế tại https://gundam-cloud-api.onrender.com, hỗ trợ xác thực PBKDF2-SHA256, phòng Online 4 người và đóng gói thành ứng dụng độc lập Transformer_Gundam.exe.",
        None, None, None)])
    replace_paragraph_runs(doc.paragraphs[36], [(
        "Từ khóa: Unity 6; URP; Deep Reinforcement Learning; PPO; GRU; ONNX Sentis; Gợi ý đòn đánh tiếp theo; XAI; Docker Compose; FastAPI; WebSocket; PostgreSQL.",
        None, True, None)])

    # 5) Update Abstract (P38..P41)
    replace_paragraph_runs(doc.paragraphs[38], [(
        "This project designs and implements AR_Transformer_Gundam, a complete 3D turn-based tactical mecha game built with Unity 6 (URP 17.5). The game features three playable Gundams (Unicorn PG, Strike Rouge RG, Extreme EXA), six 3D arenas across 30 campaign stages, a Training mode unlocking six 3D Hologram deployment pins, a 50%-HP Boss Audition Rhythm Domain, clean 7-slot stat equipment, live Vietnamese/English localization, and a 6-track dynamic Cyber-Mecha BGM mixer.",
        None, None, None)])
    replace_paragraph_runs(doc.paragraphs[39], [(
        "The core AI contribution applies Deep Reinforcement Learning (PPO + GAE + Unrolled GRU) to build an in-game Next-Move Tactical Skill Advisor (GundamSkillAdvisor.onnx — 96,975 parameters, 434.8 KB, ONNX Opset-15) running completely offline via Unity Inference Engine (Sentis CPU). Taking a 40-dimensional state vector, a 6×6 Boss action history sequence, and an in-graph action mask, the multi-head network jointly outputs calibrated skill probabilities (T = 1.15), turn-by-turn win probability P(Win), and skill-conditioned XAI explanations, operating alongside the enemy Deep Bot AI (GundamBotPolicy.onnx).",
        None, None, None)])
    replace_paragraph_runs(doc.paragraphs[40], [(
        "Across 400 benchmark boss battles (3 Gundams × 4 difficulty tiers), the Deep PPO+GRU Advisor achieves a 72.5% win rate (+25.7% over Rule-Based Heuristic at 46.8% and +56.0% over Random at 16.5%), reduces calibration error ECE from 0.1698 to 0.0719, reaches 100% XAI consistency, and executes in 0.393 ms on Sentis CPU (< 1.5 ms for joint Skill-Target optimization) with PyTorch-to-Sentis numerical parity below 10^-4. The multiplayer backend is containerized with Docker Compose (FastAPI + WebSocket + PostgreSQL 16), deployed live on Render Cloud, and validated with standalone Windows 64-bit Transformer_Gundam.exe builds.",
        None, None, None)])
    replace_paragraph_runs(doc.paragraphs[41], [(
        "Keywords: Unity 6; Deep Reinforcement Learning; PPO; Unrolled GRU; ONNX Sentis; Next-Move Skill Advisor; XAI; Docker Compose; FastAPI; WebSocket; PostgreSQL.",
        None, True, None)])

    # 6) Update Danh mục từ viết tắt (Table 2)
    fill_existing_table(
        doc.tables[2],
        ["Từ viết tắt", "Diễn giải"],
        [
            ["AI / DRL", "Artificial Intelligence / Deep Reinforcement Learning – Trí tuệ nhân tạo / Học tăng cường sâu"],
            ["PPO", "Proximal Policy Optimization – Thuật toán tối ưu chính sách gần"],
            ["GAE", "Generalized Advantage Estimation – Ước lượng hàm lợi thế tổng quát"],
            ["GRU", "Gated Recurrent Unit – Mạng nơ-ron hồi tiếp có cổng ghi nhớ chuỗi"],
            ["ONNX", "Open Neural Network Exchange – Chuẩn trao đổi mô hình mạng nơ-ron"],
            ["Sentis", "Unity Inference Engine (com.unity.ai.inference) – Bộ suy luận ONNX offline trong Unity"],
            ["XAI", "Explainable Artificial Intelligence – Trí tuệ nhân tạo có thể giải thích"],
            ["ECE", "Expected Calibration Error – Sai số hiệu chuẩn độ tin cậy xác suất"],
            ["URP", "Universal Render Pipeline – Đường ống kết xuất đồ họa tối ưu của Unity 6"],
            ["REST / WS", "Representational State Transfer / WebSocket – Giao thức API HTTP và kết nối thời gian thực"],
            ["BGM", "Background Music – Hệ thống nhạc nền động thích ứng theo trạng thái trận đấu"],
            ["HUD / UX", "Heads-Up Display / User Experience – Giao diện hiển thị trực quan và trải nghiệm người chơi"],
        ],
        col_widths_cm=[3.2, 12.6],
        font_size=11.5,
    )

    # 7) Update Headers on Section 1 & Section 2
    for si in [1, 2]:
        hdr = doc.sections[si].header
        if hdr and len(hdr.paragraphs) > 0:
            replace_paragraph_runs(hdr.paragraphs[0], [
                ("AR_Transformer_Gundam — Báo cáo Đồ án", None, True, 11.0),
                ("\tNhóm thực hiện", None, True, 11.0),
            ])

    # 8) Cleanly strip all old body elements AFTER the Section 1->2 break (keeping final w:sectPr!)
    body = doc.element.body
    children = list(body)
    sect_breaks = [i for i, ch in enumerate(children) if ch.tag.endswith("}p") and ch.find(".//" + qn("w:sectPr")) is not None]
    assert len(sect_breaks) >= 2, f"Expected >=2 section breaks, got {sect_breaks}"
    cut_after = sect_breaks[1]  # index 52: end of Section 1 (front matter)
    for ch in children[cut_after + 1:]:
        if ch.tag.endswith("}sectPr"):
            continue  # Preserve Section 2 page setup / margins / Arabic footer!
        body.remove(ch)

    return doc


def append_chapters(doc):
    # =========================================================================
    # CHƯƠNG 1. GIỚI THIỆU ĐỀ TÀI
    # =========================================================================
    add_h1(doc, "CHƯƠNG 1. GIỚI THIỆU ĐỀ TÀI", page_break=False)

    add_h2(doc, "1.1. Lý do chọn đề tài")
    add_p(doc, "Trong những năm gần đây, dòng game chiến thuật 3D đánh theo lượt (3D Turn-Based Tactical RPG) phát triển mạnh nhờ kết hợp được tính thẩm mỹ của đồ họa thời gian thực với chiều sâu tư duy chiến thuật. Song song đó, sự phổ biến của Unity Inference Engine (Sentis), công nghệ đóng gói container Docker và kiến trúc WebSocket thời gian thực mở ra khả năng tích hợp trực tiếp mô hình học sâu (Deep Learning) cùng dịch vụ trực tuyến đa người chơi ngay trong quy mô đồ án đại học.")
    add_p(doc, "Tuy nhiên, khi khảo sát các đồ án game sinh viên hiện nay, nhóm nhận thấy ba khoảng trống kỹ thuật rõ rệt: thứ nhất, trí tuệ nhân tạo thường chỉ dừng ở tập luật rẽ nhánh tĩnh (if/else) hoặc chạy ngầm điều khiển quái vật khiến người chơi và hội đồng chấm bài khó kiểm chứng được năng lực thực sự của mô hình học sâu; thứ hai, dữ liệu trò chơi thường lưu rời rạc cục bộ bằng PlayerPrefs, thiếu hệ thống xác thực tài khoản bảo mật, chưa container hóa bằng Docker nên khó triển khai hoặc kiểm thử Online giữa nhiều máy tính khác mạng; thứ ba, nhiều dự án chỉ dừng ở một màn demo rời rạc, thiếu vòng lặp sản phẩm hoàn chỉnh từ Đăng nhập, Sảnh chờ, Cửa hàng, Trang bị, Tân thủ, Nhạc nền động cho đến đóng gói ứng dụng độc lập (.exe).")
    add_p(doc, "Từ thực tiễn đó, đề tài AR_Transformer_Gundam được thực hiện nhằm xây dựng một sản phẩm game Gundam 3D đánh theo lượt hoàn chỉnh, biến mạng Deep Reinforcement Learning (PPO + Unrolled GRU) thành Trợ lý Chiến thuật Gợi ý Đòn đánh Tiếp theo trực quan kèm giải thích XAI và bảng đo Telemetry [F4] sống ngay trong trận Boss; đồng thời đóng gói trọn bộ máy chủ Online 4 người bằng Docker Compose (FastAPI + WebSocket + PostgreSQL 16) và phát hành thành ứng dụng Windows 64-bit Transformer_Gundam.exe.")

    add_h2(doc, "1.2. Mục tiêu nghiên cứu")
    add_h3(doc, "1.2.1. Mục tiêu tổng quát")
    add_p(doc, "Thiết kế, xây dựng, huấn luyện, tích hợp và kiểm thử hoàn chỉnh hệ thống trò chơi AR_Transformer_Gundam kết hợp đồng bộ ba trụ cột: (1) Đồ họa 3D đa chiến trường trên Unity 6 URP 17.5 kèm cơ chế Lãnh Địa Boss Audition 50% HP; (2) Mô hình Deep Reinforcement Learning dự đoán và gợi ý đòn đánh tiếp theo chạy offline trên Unity Sentis CPU song song Bot AI địch; (3) Hạ tầng Cloud Backend container hóa bằng Docker Compose phục vụ đồng bộ tài khoản và phòng chơi Online 4 người.")

    add_h3(doc, "1.2.2. Mục tiêu cụ thể")
    add_table(
        doc, 1,
        "Năm trụ cột mục tiêu kỹ thuật và tiêu chí nghiệm thu của đồ án",
        ["Trụ cột", "Mục tiêu triển khai cụ thể", "Tiêu chí nghiệm thu thực tế"],
        [
            ("1. Đồ họa 3D & Gameplay", "Xây dựng 3 mẫu Gundam 3D, 6 chiến trường URP (30 màn Chiến dịch), Tập luyện, Thử thách và Boss Audition 50% HP.", "Chạy ổn định trên Unity 6 URP 17.5; xuất Transformer_Gundam.exe đạt 0 lỗi biên dịch."),
            ("2. Deep Learning Đòn đánh tiếp theo", "Huấn luyện mạng PPO+GRU (GundamSkillAdvisor.onnx) dự đoán kỹ năng tối ưu, P(Win) và lý do XAI chạy offline trên CPU Sentis.", "Win Rate ≥ 70% (đạt 72,5% trên 400 trận), độ trễ < 1,5 ms (đạt 0,393 ms), Parity < 10^-4."),
            ("3. Docker & Cloud Online 4P", "Đóng gói Backend FastAPI + PostgreSQL 16 bằng Docker Compose, triển khai Cloud HTTPS/WSS cho phòng 4 người.", "Cloud /health và /api/rooms trả HTTP 200 live; tạo/vào phòng WebSocket 2–4 máy thành công."),
            ("4. UX, Tân thủ & Song ngữ", "Màn hình Login AAA, Sảnh 3D, Shop, Kho đồ, Trang bị 7 vị trí sạch mô hình 3D, Hologram khóa 6 Pin theo Tập luyện, Cài đặt VI/EN.", "100% tiếng Việt rõ dấu (Lobby Vietnamese SDF); đổi ngôn ngữ VI ↔ EN tức thì không khởi động lại."),
            ("5. Âm thanh Động Cyber-Mecha", "Tích hợp 6 track nhạc nền WAV 44,1 kHz Stereo (Login, Lobby, Combat, Boss, Victory, Defeat) có Crossfade & Auto-Ducking.", "Tự chuyển nhạc theo cảnh, hạ về 0% khi vào Audition, 35% khi Tạm dừng, hỗ trợ phím [M]."),
        ],
        col_widths_cm=[3.0, 6.8, 6.0],
        font_size=10.5,
    )

    add_h2(doc, "1.3. Đối tượng, phạm vi và phương pháp nghiên cứu")
    add_bullets(doc, [
        ("Đối tượng nghiên cứu: ", "Kiến trúc trò chơi chiến thuật 3D trên Unity 6 URP, bài toán ra quyết định chuỗi Markov (MDP/POMDP) bằng Deep RL PPO+GRU xuất ONNX Opset-15 cho Unity Sentis, và kiến trúc vi dịch vụ đóng gói bằng Docker Compose + WebSocket."),
        ("Phạm vi triển khai: ", "Hoàn thiện bản phát hành Windows 64-bit độc lập (Transformer_Gundam.exe), triển khai máy chủ Cloud thực tế trên Render (https://gundam-cloud-api.onrender.com), tích hợp sẵn nền tảng AR Foundation 6.5.1 làm cơ sở mở rộng sang thiết bị di động."),
        ("Phương pháp thực hiện: ", "Kết hợp mô hình hóa toán học MDP, huấn luyện tăng tiến (Curriculum 4 cấp Boss) trên PyTorch CUDA, kiểm chứng đối chiếu số học Sim-to-Real Parity giữa Python ONNXRuntime và Unity Sentis, thực nghiệm định lượng 400 trận đấu và kiểm thử hộp đen trên nhiều máy tính thực tế.")
    ])

    # =========================================================================
    # CHƯƠNG 2. PHÂN TÍCH YÊU CẦU VÀ MÔI TRƯỜNG PHẦN CỨNG – PHẦN MỀM
    # =========================================================================
    add_h1(doc, "CHƯƠNG 2. PHÂN TÍCH YÊU CẦU VÀ MÔI TRƯỜNG PHẦN CỨNG – PHẦN MỀM")

    add_h2(doc, "2.1. Phân tích yêu cầu chức năng và phi chức năng")
    add_p(doc, "Hệ thống phục vụ hai nhóm người dùng chính: Người chơi sử dụng ứng dụng Windows độc lập (Transformer_Gundam.exe) và Quản trị viên giám sát hoạt động trực tuyến thông qua Web Admin Console. Sáu nhóm yêu cầu chức năng trọng yếu bao gồm:")
    add_bullets(doc, [
        ("Xác thực Tài khoản & Quản lý Phiên: ", "Hỗ trợ đăng ký, đăng nhập theo máy chủ Cloud (S1/S2 có đo ping live) hoặc Cục bộ (S3 Offline), ghi nhớ tài khoản, chế độ Chơi khách, cô lập tiến độ cấp 1 theo từng tài khoản và tự động tách phiên khi mở nhiều cửa sổ trên cùng một máy tính."),
        ("Sảnh chính Hangar 3D & Nâng cấp: ", "Tương tác xoay/thu phóng mô hình Gundam 3D, chuyển đổi 3 mẫu Gundam chơi được, xem biểu đồ radar 6 chỉ số, nâng cấp trực tiếp HP/ATK/DEF/SPD, nhận quà Hộp thư và Nhiệm vụ."),
        ("Kinh tế, Kho đồ & Trang bị 7 vị trí: ", "Mua sắm mô-đun/nguyên liệu tại Cửa hàng, quản lý/bán hàng loạt trong Kho đồ, gắn mô-đun vào 7 vị trí cơ thể (Đầu, Thân/Lõi, Tay trái, Tay phải, Chân trái, Chân phải, Ba-lô) có xem trước thay đổi 6 chỉ số mà không làm vướng ngoại hình 3D Gundam."),
        ("Trung tâm Chiến đấu 4 Chế độ & Hologram 3D: ", "Gồm 01 Chiến Dịch (6 bản đồ · 30 màn), 02 Tập Luyện (mở khóa chọn tự do 6 Pin bản đồ Hologram với 5/5 Burst và giảm 35% sát thương địch), 03 Thử Thách (6 bản đồ tăng khó + Trùm Cuối + 1,5X thưởng), và 04 Đấu Trường Online 4P (tạo/vào phòng bằng mã 4 ký tự)."),
        ("Chiến đấu Theo lượt, Boss Audition & Trợ lý AI: ", "Vòng lặp Burst 0–5, phá giáp giảm 50% sát thương, phản xạ Né/Đỡ đòn, chuyển cảnh Lãnh Địa Boss Audition 4 phím khi Boss ≤ 50% HP, kích hoạt Trợ lý Gợi ý Đòn đánh Tiếp theo (GundamSkillAdvisor.onnx) kèm bảng Telemetry [F4]."),
        ("Cài đặt Hệ thống & Song ngữ trực tiếp: ", "Chỉnh âm lượng Tổng/BGM độc lập, chuyển đổi trực tiếp Tiếng Việt ↔ English, chọn chất lượng Đồ họa (Thấp/Vừa/Cao), giới hạn FPS (30/60/MAX), đồng bộ Cloud thủ công, xem lại Hướng dẫn Tân thủ và Đăng xuất.")
    ])

    add_h2(doc, "2.2. Môi trường phần cứng phát triển, huấn luyện AI và vận hành")
    add_p(doc, "Toàn bộ quá trình dựng 6 chiến trường 3D URP, huấn luyện mạng học sâu PPO+GRU bằng PyTorch CUDA, vận hành Docker Compose và biên dịch ứng dụng Windows 64-bit được thực hiện trên cấu hình phần cứng thực tế được tổng hợp ở Bảng 2.1.")
    add_table(
        doc, 2,
        "Thông số phần cứng thực tế máy phát triển/huấn luyện và yêu cầu cấu hình người chơi",
        ["Thành phần", "Cấu hình máy phát triển & huấn luyện thực tế", "Cấu hình tối thiểu máy người chơi (.exe)"],
        [
            ("Vi xử lý (CPU)", "12th Gen Intel(R) Core(TM) i5-12500H (12 nhân / 16 luồng)", "Intel Core i3 thế hệ 8 / AMD Ryzen 3 trở lên"),
            ("Bộ nhớ RAM", "16 GB DDR4 (15,7 GB khả dụng)", "8 GB RAM (khuyến nghị 16 GB khi mở 2 cửa sổ)"),
            ("GPU Rời (Train/3D)", "NVIDIA GeForce RTX 3060 Laptop GPU (4 GB VRAM, CUDA 12.8)", "GPU hỗ trợ DirectX 11/12 (≥ 2 GB VRAM)"),
            ("GPU Tích hợp", "Intel(R) Iris(R) Xe Graphics (1 GB)", "Tương thích đồ họa tích hợp ở mức Đồ họa Thấp"),
            ("Hệ điều hành", "Microsoft Windows 11 Home Single Language 64-bit (Build 26300)", "Windows 10 / 11 64-bit"),
            ("Suy luận AI Runtime", "Unity Sentis CPU: 0,393 ms / lượt (không cần GPU rời khi chơi)", "Chạy hoàn toàn offline trên CPU (< 1,5 ms đa mục tiêu)"),
        ],
        col_widths_cm=[3.2, 6.8, 5.8],
        font_size=10.5,
    )

    add_h2(doc, "2.3. Môi trường phần mềm và ngăn xếp công nghệ (Tech Stack)")
    add_table(
        doc, 2,
        "Danh mục phần mềm, thư viện và công nghệ tích hợp thực tế trong dự án",
        ["Nhóm công nghệ", "Công cụ / Thư viện", "Phiên bản", "Vai trò kỹ thuật cụ thể"],
        [
            ("Game Engine & Render", "Unity Editor · URP · Post-Processing", "6000.5.8f1 · URP 17.5.0", "Engine 3D, ánh sáng PBR, SMAA, xuất Win64 Mono .exe"),
            ("In-Game AI Inference", "Unity Inference Engine (Sentis)", "com.unity.ai.inference 2.6.1", "Chạy offline GundamSkillAdvisor.onnx & GundamBotPolicy.onnx"),
            ("XR / AR Readiness", "AR Foundation · ARCore · ARKit", "6.5.1", "Tích hợp sẵn hạ tầng mở rộng AR cho Android/iOS"),
            ("UI & Điều khiển", "Unity uGUI · TextMeshPro · Input System", "uGUI 2.5.0 · Input 1.20.0", "Giao diện song ngữ SDF không vỡ dấu, điều khiển bàn phím/chuột"),
            ("3D Asset Pipeline", "glTFast · ProBuilder · Timeline", "glTFast 6.20.0 · ProBuilder 6.1.4", "Nạp mô hình Gundam GLB/FBX, xây dựng hình khối 6 bản đồ"),
            ("Deep Learning Train", "Python · PyTorch CUDA · ONNX · ORT", "3.12 · 2.8.0+cu128 · 1.17 · 1.32", "Huấn luyện PPO+GRU trên RTX 3060, xuất Opset-15, đo Parity"),
            ("Cloud Backend API", "FastAPI · Uvicorn · Psycopg3 · Pydantic", "0.115.6 · 0.32.1 · 3.2.3 · 2.10.3", "17 REST endpoints, 2 kênh WebSocket, xác thực PBKDF2-SHA256"),
            ("Container & Database", "Docker · Docker Compose · PostgreSQL", "python:3.12-slim · postgres:16-alpine", "Đóng gói 2 container độc lập, triển khai Cloud Render HTTPS/WSS"),
            ("Âm thanh & Tài liệu", "Python Wave DSP · python-docx · pptx", "docx 1.2.0 · pptx 1.0.2 · mpl 3.10.8", "Tổng hợp 6 track WAV Stereo 44,1 kHz, sinh báo cáo/slide tự động"),
        ],
        col_widths_cm=[3.1, 4.3, 3.3, 5.1],
        font_size=10.0,
    )

    # =========================================================================
    # CHƯƠNG 3. KIẾN TRÚC HỆ THỐNG VÀ ỨNG DỤNG DOCKER CLOUD BACKEND
    # =========================================================================
    add_h1(doc, "CHƯƠNG 3. KIẾN TRÚC HỆ THỐNG VÀ ỨNG DỤNG DOCKER CLOUD BACKEND")

    add_h2(doc, "3.1. Kiến trúc tổng thể 4 tầng của hệ thống")
    add_p(doc, "AR_Transformer_Gundam được tổ chức theo kiến trúc 4 tầng phân tách rõ trách nhiệm giữa lớp hiển thị 3D thời gian thực, lớp suy luận học sâu cục bộ (Offline AI), lớp dịch vụ API/WebSocket đóng gói bằng Docker và lớp cơ sở dữ liệu quan hệ PostgreSQL 16. Thiết kế tách biệt này giúp suy luận Deep Learning luôn giữ độ trễ dưới 1 ms ngay cả khi người chơi ở chế độ Offline, đồng thời đảm bảo tính nhất quán dữ liệu hồ sơ và phòng chơi Online 4 người trên mọi máy khách.")
    add_figure(doc, 3, os.path.join(FIG_DIR, "fig_system_4layer_arch.png"),
               "Sơ đồ kiến trúc tổng thể 4 tầng của hệ thống AR_Transformer_Gundam.")

    add_h2(doc, "3.2. Ứng dụng Docker và Docker Compose đóng gói hạ tầng máy chủ")
    add_p(doc, "Nhằm loại bỏ sự lệ thuộc vào cấu hình máy chủ cục bộ và đảm bảo khả năng triển khai đồng nhất từ môi trường phát triển lên Cloud Production, toàn bộ tầng Backend được đóng gói trong thư mục Backend/ gồm 2 container độc lập quản lý bởi Backend/docker-compose.yml:")
    add_bullets(doc, [
        ("Container 1 — gundam_cloud_db (postgres:16-alpine): ", "Sử dụng image Alpine tối gọn của PostgreSQL 16, ánh xạ cổng 5432, gắn persistent volume gundam_pgdata vào /var/lib/postgresql/data để bảo toàn dữ liệu tài khoản khi khởi động lại, và cấu hình healthcheck bằng lệnh pg_isready chu kỳ 5 giây."),
        ("Container 2 — gundam_cloud_api (python:3.12-slim): ", "Xây dựng từ Backend/Dockerfile, cài đặt các thư viện FastAPI, Uvicorn, Psycopg3 và Pydantic, khai báo phụ thuộc depends_on với điều kiện db: service_healthy để đảm bảo cơ sở dữ liệu đã sẵn sàng trước khi nhận kết nối, đi kèm HEALTHCHECK gọi GET /health mỗi 15 giây."),
        ("Triển khai đồng nhất Local Docker ↔ Render Cloud: ", "Lệnh docker compose up --build -d khởi chạy toàn bộ cụm dịch vụ tại http://localhost:8000 để phát triển cục bộ; cùng Dockerfile đó được triển khai trực tiếp lên Render Cloud tại https://gundam-cloud-api.onrender.com phục vụ người chơi kết nối qua Internet không cần chung mạng Wi-Fi.")
    ])
    add_figure(doc, 3, os.path.join(FIG_DIR, "fig_docker_cloud_deployment.png"),
               "Kiến trúc ứng dụng Docker Compose (2 Container) và triển khai Cloud Online 4P trên Render.")

    add_h2(doc, "3.3. Thiết kế Cơ sở dữ liệu 4 bảng và cơ chế bảo mật tài khoản")
    add_table(
        doc, 3,
        "Lược đồ 4 bảng Cơ sở dữ liệu PostgreSQL 16 trong container gundam_cloud_db",
        ["Tên bảng", "Khóa / Ràng buộc", "Các cột dữ liệu trọng yếu", "Chức năng nghiệp vụ"],
        [
            ("accounts", "username (PK), player_id (UNIQUE)", "username_display, password_hash, password_salt, token_hash, token_expires_at, tutorial_status", "Quản lý đăng ký/đăng nhập, băm mật khẩu PBKDF2-SHA256 + salt ngẫu nhiên, cấp Bearer Token 30 ngày."),
            ("players", "player_id (PK)", "commander_name, credits, crystals, profile_json (JSONB), version, updated_at", "Lưu trữ toàn bộ tiến độ Gundam, cấp độ, kho đồ, trang bị 7 vị trí và 30 màn đã vượt."),
            ("transactions", "id (SERIAL PK), run_id (UNIQUE)", "player_id, tx_type, delta_credits, delta_cores, stage_id, note, created_at", "Ghi nhật ký giao dịch/chiến thắng, dùng rewardRunId chống cộng thưởng trùng lặp (idempotency)."),
            ("live_config", "config_key (PK)", "event_title, banner_notice, reward_multiplier, motd, updated_at", "Đẩy cấu hình sự kiện và hệ số phần thưởng từ xa tới mọi client mà không cần build lại .exe."),
        ],
        col_widths_cm=[2.6, 3.2, 5.2, 4.8],
        font_size=10.0,
    )

    add_h2(doc, "3.4. Giao thức 17 REST API, 2 kênh WebSocket và Web Admin Console")
    add_table(
        doc, 3,
        "Tổng hợp các nhóm giao thức REST API và WebSocket của Cloud Backend",
        ["Nhóm chức năng", "Phương thức & Đường dẫn Endpoint", "Mô tả luồng xử lý"],
        [
            ("Giám sát & Cấu hình", "GET /, GET /health, GET/PUT /api/config", "Phục vụ Web Admin Console, kiểm tra sức khỏe Docker/DB và cập nhật Live Config."),
            ("Xác thực Tài khoản", "POST /api/auth/register, POST /api/auth/login", "Xác thực định dạng tài khoản, băm mật khẩu PBKDF2, sinh acc_<hex8> và cấp Token 30 ngày."),
            ("Đồng bộ Hồ sơ", "GET /api/players, GET/PUT /api/player/{id}, POST .../victory, POST .../gift, GET /api/transactions", "Tải/lưu JSON hồ sơ, ghi nhận chiến thắng chống lặp và gửi quà tiếp tế thời gian thực."),
            ("Phòng Online 4P", "GET/POST /api/rooms, GET /api/rooms/{code}, POST .../join, /ready, /leave, /launch", "Tạo phòng tối đa 4 người với mã mời 4 ký tự, cập nhật trạng thái Sẵn sàng & xuất kích."),
            ("Đồng bộ Trận đấu", "GET /api/rooms/{code}/battle, POST .../battle/init, /battle/hit, /battle/self", "Đồng bộ HP, Giáp, tổng sát thương và nhật ký đòn đánh giữa các thành viên trong trận."),
            ("WebSocket Live", "WS /ws/{player_id}, WS /ws/dashboard", "Đẩy sự kiện phòng chơi, quà tiếp tế và danh sách người chơi trực tuyến theo thời gian thực."),
        ],
        col_widths_cm=[3.2, 6.2, 6.4],
        font_size=10.0,
    )
    add_p(doc, "Phía ứng dụng Unity (CloudSyncClient.cs) đồng thời tích hợp cơ chế phát hiện đa phiên IsSecondaryInstance: khi người dùng mở 2 cửa sổ Transformer_Gundam.exe trên cùng máy tính để kiểm thử, cửa sổ thứ 2 tự động cô lập phiên bằng mã định danh pilot_xxxx riêng biệt, tránh ghi đè dữ liệu PlayerPrefs. Hình 3.3 minh họa giao diện Web Admin Console đang hoạt động thực tế trên Render Cloud.")
    add_figure(doc, 3, pick(os.path.join(CAP_DIR, "Cap12_Docker_Cloud_WebConsole.png")),
               "Giao diện Web Admin Console trực tuyến tại https://gundam-cloud-api.onrender.com/ (API OK · DB Connected · WS Real-Time Live).")

    # =========================================================================
    # CHƯƠNG 4. THIẾT KẾ ĐỒ HỌA 3D, 6 CHIẾN TRƯỜNG, GAMEPLAY VÀ ÂM THANH ĐỘNG
    # =========================================================================
    add_h1(doc, "CHƯƠNG 4. THIẾT KẾ ĐỒ HỌA 3D, 6 CHIẾN TRƯỜNG, GAMEPLAY VÀ ÂM THANH ĐỘNG")

    add_h2(doc, "4.1. Thiết kế 3 mẫu Gundam điều khiển được và bộ kỹ năng chiến thuật")
    add_p(doc, "Để tạo chiều sâu chiến thuật thực sự cho cả người chơi lẫn mạng Deep Reinforcement Learning, hệ thống xây dựng 3 mẫu Gundam 3D hoàn chỉnh với bộ 4 kỹ năng và vai trò chiến đấu khác biệt nhau rõ rệt (Bảng 4.1).")
    add_table(
        doc, 4,
        "Đặc thù vai trò và bộ 4 kỹ năng của 3 mẫu Gundam chơi được trong AR_Transformer_Gundam",
        ["Mẫu Gundam", "Vai trò", "Skill 1 (0 Burst)", "Skill 2 (1 Burst)", "Skill 3 (2 Burst)", "Tuyệt chiêu [4] (5 Burst)"],
        [
            ("Unicorn Gundam (PG)", "Công thủ toàn diện / Bùng nổ", "Twin Vulcan / Saber (sát thương ổn định, tích Burst)", "Psycho-Frame Buff (tự cường hóa ATK cho lượt dồn ST)", "Beam Magnum Shot (xuyên giáp, sát thương đơn cao)", "Full Burst Execution (3,40x ST, kết liễu Boss vỡ giáp)"),
            ("Strike Rouge (RG)", "Đột kích cơ động / Phá giáp & AOE", "Beam Rifle Quick Shot (đơn mục tiêu, tích Burst)", "Armor-Shatter Slash (1,45x phá giáp đơn cực mạnh)", "Multi-Lock AOE Barrage (đánh toàn địch khi ≥ 2 mục tiêu)", "Phoenix Full Burst (sát thương bùng nổ kèm phá giáp)"),
            ("Extreme Gundam (EXA)", "Xung kích Lăng kính / Phòng thủ", "Prism Saber Strike (đòn cơ bản tích Burst)", "Aegis Barrier / DEF Up (dựng giáp, giảm ST nhận khi HP thấp)", "Heavy Armor Breaker (1,80x phá giáp cực mạnh)", "Extreme Overdrive Ulti (dồn sát thương cực đại sau vỡ giáp)"),
        ],
        col_widths_cm=[2.6, 2.4, 2.7, 2.7, 2.7, 2.7],
        font_size=9.5,
    )

    add_h2(doc, "4.2. Quy trình dựng 6 chiến trường 3D URP và lộ trình 30 màn Chiến dịch")
    add_p(doc, "Sáu khu vực chiến trường được thiết kế trên đường ống kết xuất URP 17.5 với hệ ánh sáng, vật liệu PBR, sương mù và bầu trời Skybox riêng biệt, phân bổ thành 30 màn chơi (5 màn / khu vực) nâng dần độ khó từ Cấp 1 đến Trùm Cuối Cấp 30 tại Vành Đai Quỹ Đạo:")
    add_figure_pair(doc, 4,
                    os.path.join(SLIDE_IMG_DIR, "Slide10_Map_ThanhPho_City.png"),
                    os.path.join(SLIDE_IMG_DIR, "Slide10_Map_NhaKho_Warehouse.png"),
                    "Chiến trường 01 (Đại Lộ Thành Phố) và Chiến trường 02 (Nhà Kho Khu 09).")
    add_figure_pair(doc, 4,
                    os.path.join(SLIDE_IMG_DIR, "Slide09_Map_SaMac_Desert.png"),
                    os.path.join(SLIDE_IMG_DIR, "Slide09_Map_DayBien_Harbor.png"),
                    "Chiến trường 03 (Tiền Đồn Sa Mạc) và Chiến trường 04 (Cảng Chìm Đáy Biển).")
    add_figure_pair(doc, 4,
                    os.path.join(SLIDE_IMG_DIR, "Slide08_Map_NuiLua_Lava.png"),
                    os.path.join(SLIDE_IMG_DIR, "Slide08_Map_VuTru_Orbital.png"),
                    "Chiến trường 05 (Miệng Núi Lửa) và Chiến trường 06 (Vành Đai Quỹ Đạo — Đấu trường Trùm Cuối).")

    add_h2(doc, "4.3. Cơ chế chiến đấu theo lượt và Lãnh Địa Boss Audition 50% HP")
    add_bullets(doc, [
        ("Kinh tế Burst (0–5) và Cơ chế Giáp (Armor Break): ", "Người chơi khởi đầu với 2 Burst và hồi +1 Burst mỗi lượt. Khi mục tiêu còn thanh Giáp, sát thương HP bị giảm 50% — buộc người chơi phải phối hợp kỹ năng phá giáp trước khi giải phóng Tuyệt chiêu 5 Burst."),
        ("Phản xạ Né đòn (Dodge) / Đỡ đòn (Parry): ", "Trong lượt tấn công của địch, vòng nhịp thời gian thực xuất hiện cho phép nhấn đúng thời điểm để né tránh 100% hoặc đỡ giảm 50% sát thương."),
        ("Lãnh Địa Boss 50% HP (FactoryAuditionDomain): ", "Khi Trùm Cuối giảm xuống dưới 50% HP, trận đấu tự động kích hoạt chuyển cảnh Lãnh Địa sang minigame nhịp điệu 4 làn phím mũi tên. Hoàn thành chuỗi nhịp điệu giúp phá trạng thái cuồng nộ và gây lượng sát thương đột biến lên Boss (Hình 4.4).")
    ])
    add_figure(doc, 4, os.path.join(SLIDE_IMG_DIR, "Slide13_Boss_WarehouseAudition.png"),
               "Màn chơi Lãnh Địa Boss 50% HP (FactoryAuditionDomain) với cơ chế nhịp điệu 4 làn phím mũi tên.")

    add_h2(doc, "4.4. Tối ưu Trang bị 7 vị trí sạch 3D, Hologram Tập luyện và Nhạc nền Động Cyber-Mecha")
    add_bullets(doc, [
        ("Trang bị 7 vị trí tăng chỉ số giữ mô hình 3D sạch (GundamPartRig): ", "Mỗi Gundam có 7 khe lắp mô-đun độc lập giúp tăng trực tiếp % HP, ATK, DEF, Tốc độ, Phá giáp và Giáp trong cả Sảnh lẫn Chiến đấu, đồng thời bật cấu hình ShowMountedVisuals = false để không gắn các khối phụ kiện 3D thừa đè lên giáp Gundam."),
        ("Logic bàn Hologram 3D & 4 chế độ Chiến đấu (BattleController & BattleMapPin): ", "6 thẻ bản đồ trên Hologram 3D chỉ mở khóa cho chọn tự do khi ở chế độ 02 TẬP LUYỆN (hoặc bước Tutorial Pin 01) và tự động khóa mờ ở Chiến dịch, Thử thách, Online 4P; thẻ 06 VÀNH ĐAI QUỸ ĐẠO được kẹp biên trên chống cắt chữ; thẻ 04 ĐẤU TRƯỜNG ONLINE 4P đồng bộ trạng thái mờ mặc định và chỉ sáng viền cyan khi bấm chọn."),
        ("Hệ thống Nhạc nền Động Cyber-Mecha BGM (GundamBgmManager): ", "Tổng hợp 6 bản nhạc WAV 44,1 kHz Stereo (Login, Lobby Hangar, Battle Combat, Boss Theme, Victory, Defeat) bằng Python DSP theo phong cách Cyber-Mecha Anime Electronic-Rock/Synthwave; dùng bộ trộn Dual A/B Equal-Power Crossfade, tự động giảm về 0% khi vào Lãnh Địa Audition, 35% khi Tạm dừng và tăng cường độ Climax khi Boss yếu máu hoặc Full Burst (Hình 4.5).")
    ])
    add_figure(doc, 4, os.path.join(FIG_DIR, "fig_bgm_combat_stateflow.png"),
               "Máy trạng thái hệ thống Nhạc nền Động Cyber-Mecha BGM (6 track WAV) và tương tác Lãnh Địa Audition.")

    # =========================================================================
    # CHƯƠNG 5. ỨNG DỤNG DEEP LEARNING — MÔ HÌNH GỢI Ý ĐÒN ĐÁNH TIẾP THEO
    # =========================================================================
    add_h1(doc, "CHƯƠNG 5. ỨNG DỤNG DEEP LEARNING — MÔ HÌNH GỢI Ý ĐÒN ĐÁNH TIẾP THEO")

    add_h2(doc, "5.1. Đặt bài toán và lý do phát triển mô hình Trợ lý Đòn đánh Tiếp theo")
    add_p(doc, "Việc chuyển đổi trọng tâm ứng dụng Deep Learning từ Bot AI ẩn phía sau (GundamBotPolicy.onnx — điều khiển quái vật) sang Trợ lý Chiến thuật Gợi ý Đòn đánh Tiếp theo (GundamSkillAdvisor.onnx) mang lại đồng thời hai lợi ích: nâng cao trải nghiệm người chơi trong các trận đánh Boss khó và cung cấp bằng chứng trực quan minh bạch trước hội đồng bảo vệ. Không thể tái sử dụng trực tiếp trọng số của GundamBotPolicy.onnx do sự khác biệt hoàn toàn giữa không gian trạng thái 32 chiều / 6 chiêu cố định của quái vật với không gian trạng thái 40 chiều + chuỗi lịch sử Boss 6×6 / 4 kỹ năng đặc thù theo từng trong 3 Gundam của người chơi. Việc duy trì song song cả hai mô hình ONNX trong trận đấu tạo nên kịch bản giàu ý nghĩa học thuật: AI Trợ lý hỗ trợ người chơi đối đầu trực diện Boss AI.")

    add_h2(doc, "5.2. Mô hình hóa MDP và kiến trúc mạng PlayerSkillAdvisorNet")
    add_p(doc, "Bài toán gợi ý kỹ năng theo lượt được mô hình hóa thành Quá trình Quyết định Markov quan sát bán phần (POMDP) và giải bằng mạng nơ-ron Đa nhánh – Đa đầu ra PlayerSkillAdvisorNet gồm 96.975 tham số (434,8 KB, ONNX Opset-15):")
    add_bullets(doc, [
        ("Tách biệt đầu vào tĩnh và chuỗi thời gian: ", "Tensor state [1, 40] biểu diễn trạng thái tức thời (HP/Giáp/Burst người chơi và mục tiêu, One-Hot 3 Gundam, sát thương và phá giáp dự kiến, trạng thái vỡ giáp, cờ Boss ≤ 50% HP, số địch còn sống); tensor boss_history [1, 6, 6] lưu lịch sử 6 lượt hành động gần nhất của Boss; tensor action_mask [1, 4] chặn tuyệt đối kỹ năng thiếu Burst hoặc đang bị Tutorial khóa."),
        ("UnrolledGRUCell thuần toán tử cơ bản: ", "Tự cài đặt 6 bước hồi tiếp GRU (hidden 48/64) bằng Linear + Sigmoid + Tanh thay cho khối nn.GRU nguyên khối, giúp xuất ONNX Opset-15 tương thích 100% trên Unity Sentis CPU mà không gặp lỗi toán tử không hỗ trợ."),
        ("Action Masking nội đồ thị: ", "Thực hiện phép che raw * mask + (1 - mask) * (-1e4) ngay bên trong đồ thị mạng trước Softmax để loại trừ hoàn toàn các gợi ý bất hợp lệ."),
        ("Ba đầu ra Đa nhiệm có điều kiện hóa XAI: ", "(1) skill_logits [1, 4] áp Softmax hiệu chuẩn nhiệt độ T = 1,15; (2) win_prob [1, 1] ước lượng P(Win | s) theo từng lượt; (3) reason_logits [1, 6] nối thêm phân phối xác suất của kỹ năng vừa chọn để triệt tiêu xung đột giữa nhánh Policy và nhánh giải thích XAI (đạt 100% XAI Consistency).")
    ])
    add_figure(doc, 5, os.path.join(ADV_FIG_DIR, "fig1_advisor_net_arch.png"),
               "Kiến trúc mạng đa nhánh – đa đầu ra PlayerSkillAdvisorNet (GundamSkillAdvisor.onnx — 96.975 tham số).")
    add_figure(doc, 5, os.path.join(ADV_FIG_DIR, "fig2_execution_pipeline.png"),
               "Luồng suy luận offline trên Unity Sentis CPU và tối ưu đồng thời cặp (Kỹ năng, Mục tiêu).")

    add_h2(doc, "5.3. Huấn luyện PPO+GAE, hiệu chuẩn ECE và kiểm chứng Sim-to-Real Parity")
    add_p(doc, "Mạng được huấn luyện trên GPU NVIDIA GeForce RTX 3060 (PyTorch 2.8.0+cu128) bằng thuật toán PPO kết hợp GAE theo lộ trình học tăng tiến (Curriculum 4 cấp Boss). Để đảm bảo mô hình vận hành chính xác khi tích hợp vào Unity C#, nhóm triển khai 4 biện pháp kỹ thuật trọng điểm:")
    add_bullets(doc, [
        ("Đối chiếu Sim-to-Real Parity (PyTorch/ONNXRuntime vs. Unity Sentis): ", "Xuất bộ vector kiểm chuẩn AdvisorParityVectors.json (55 KB) từ Python và kiểm thử trực tiếp trong Unity Sentis, xác nhận sai số tuyệt đối cực đại giữa hai môi trường nhỏ hơn 10^-4."),
        ("Hiệu chuẩn độ tin cậy bằng Temperature Scaling: ", "Tìm nhiệt độ tối ưu T = 1,15 (lưu tại AdvisorCalibration.json), giảm sai số hiệu chuẩn kỳ vọng ECE từ 0,1698 xuống 0,0719 (giảm 57,7%), giúp phần trăm tự tin trên HUD phản ánh trung thực độ chênh lệch chiến thuật."),
        ("Tối ưu đồng thời cặp (Kỹ năng*, Mục tiêu*): ", "Tại các lượt có 2–3 địch còn sống, BossSkillAdvisorController thực hiện tối đa 3 lần suy luận CPU liên tiếp (tổng độ trễ ≈ 1,18 ms < 1,5 ms) cho từng mục tiêu và chọn cặp (Kỹ năng, Mục tiêu) tối đa hóa xác suất thắng P(Win)."),
        ("Bảng Telemetry [F4] trực tiếp giữa trận Boss: ", "Cho phép nhấn phím [F4] quan sát trực tiếp 4 thanh Softmax, P(Win), độ trễ thực (ms · Sentis CPU), giải thích XAI và công tắc chuyển đổi tức thời giữa ONNX PPO+GRU và Heuristic.")
    ])

    add_h2(doc, "5.4. Kết quả thực nghiệm định lượng trên 400 trận đấu Boss")
    add_table(
        doc, 5,
        "So sánh hiệu năng định lượng các phương pháp trên 400 trận đấu Boss (3 Gundam × 4 cấp độ)",
        ["Chỉ tiêu đánh giá", "Random Policy", "Rule-Based / Heuristic", "Deep PPO+GRU (ONNX)", "Mức cải thiện nổi bật"],
        [
            ("Tỷ lệ thắng trung bình (400 trận)", "16,5%", "46,8%", "72,5%", "+25,7% so với Heuristic (+56,0% vs Random)"),
            ("Sai số hiệu chuẩn độ tin cậy (ECE)", "N/A", "N/A", "0,0719 (trước HC: 0,1698)", "Giảm 57,7% sai số quá tự tin (T = 1,15)"),
            ("Độ nhất quán giải thích XAI", "N/A", "Tĩnh theo luật", "100,0%", "Không xung đột giữa Kỹ năng chọn & Lý do XAI"),
            ("Độ trễ suy luận (Sentis CPU)", "< 0,01 ms", "< 0,05 ms", "0,393 ms / lượt (< 1,2 ms 3 địch)", "Mượt 60+ FPS, chạy 100% offline không cần mạng"),
            ("Sai số Parity PyTorch vs. Sentis", "N/A", "N/A", "< 10^-4", "Khớp toán học tuyệt đối Python ↔ Unity C#"),
            ("Dung lượng tệp mô hình ONNX", "0 KB", "0 KB", "434,8 KB (96.975 tham số)", "Nhỏ gọn, nhúng sẵn trong Resources của file .exe"),
        ],
        col_widths_cm=[3.8, 2.2, 3.0, 3.3, 3.5],
        font_size=9.8,
    )
    add_figure_pair(doc, 5,
                    os.path.join(ADV_CHART_DIR, "01_Advisor_WinRate_By_Gundam_Boss.png"),
                    os.path.join(ADV_CHART_DIR, "02_Advisor_Training_Convergence.png"),
                    "Tỷ lệ thắng trên 400 trận theo từng Gundam/cấp Boss (trái) và đường cong hội tụ huấn luyện PPO+GRU (phải).")
    add_figure_pair(doc, 5,
                    os.path.join(ADV_CHART_DIR, "03_Advisor_SkillDistribution_ArmorState.png"),
                    os.path.join(ADV_CHART_DIR, "04_Advisor_Calibration_Reliability_ECE.png"),
                    "Phân bố lựa chọn kỹ năng theo trạng thái Giáp Boss (trái) và biểu đồ độ tin cậy hiệu chuẩn ECE (phải).")
    add_figure_pair(doc, 5,
                    os.path.join(BOT_CHART_DIR, "01_WinRate_Progression_4Models.png"),
                    os.path.join(BOT_CHART_DIR, "02_Tactical_Counterplay_Lv30.png"),
                    "Kết quả đối chiếu mô hình Bot AI địch GundamBotPolicy.onnx (hoạt động song song Trợ lý Gợi ý Đòn đánh).")

    # =========================================================================
    # CHƯƠNG 6. HIỆN THỰC CÁC MÀN HÌNH, KIỂM THỬ VÀ ĐÓNG GÓI WINDOWS .EXE
    # =========================================================================
    add_h1(doc, "CHƯƠNG 6. HIỆN THỰC CÁC MÀN HÌNH, KIỂM THỬ VÀ ĐÓNG GÓI WINDOWS .EXE")

    add_h2(doc, "6.1. Minh họa toàn bộ các màn hình thực tế của hệ thống")
    add_p(doc, "Tất cả ảnh minh họa dưới đây được chụp trực tiếp ở độ phân giải gốc Full-HD 1920 × 1080 từ bản dựng hoàn chỉnh của AR_Transformer_Gundam trên Unity 6, thể hiện xuyên suốt hành trình người chơi từ màn hình Đăng nhập đến trận đánh Boss tích hợp Deep Learning và phòng chơi Online 4P:")

    add_figure(doc, 6, pick(os.path.join(CAP_DIR, "Cap01_Login_Splash_AAA.png")),
               "Màn hình Đăng nhập / Đăng ký AAA với Key Art 3 Gundam, chọn Máy chủ Cloud đo ping và bật/tắt nhạc.")
    add_figure(doc, 6, pick(os.path.join(CAP_DIR, "Cap02_Lobby_Hangar_3D.png")),
               "Màn hình Sảnh chính Hangar 3D Tiếng Việt với Gundam xoay tương tác, bảng nâng cấp chỉ số và CLOUD TRỰC TUYẾN.")
    add_figure(doc, 6, pick(os.path.join(CAP_DIR, "Cap03_Striker_3Gundams.png"), os.path.join(SLIDE_IMG_DIR, "Slide04_ChonGundam_Striker.png")),
               "Màn hình Đổi Gundam (Striker Bay) quản lý 3 mẫu Gundam chơi được và thông số kỹ năng.")
    add_figure_pair(doc, 6,
                    pick(os.path.join(CAP_DIR, "Cap04a_Shop_VN.png")),
                    pick(os.path.join(CAP_DIR, "Cap04b_Inventory_VN.png"), os.path.join(SLIDE_IMG_DIR, "Slide04_KhoDo_Inventory.png")),
                    "Màn hình Cửa Hàng (trái) và Kho Đồ (phải) bản Tiếng Việt.")
    add_figure(doc, 6, pick(os.path.join(CAP_DIR, "Cap05_Weaponry_7Slots_Clean.png")),
               "Màn hình Trang Bị (Weaponry) 7 vị trí cộng chỉ số chiến đấu với mô hình Gundam 3D sạch.")
    add_figure(doc, 6, pick(os.path.join(CAP_DIR, "Cap06_Battle_Hologram_Training.png")),
               "Màn hình Chiến Đấu ở chế độ 02 TẬP LUYỆN: mở khóa 6 Pin Hologram 3D, thẻ 06 gọn khung và 4 thẻ chế độ đồng bộ.")
    add_figure(doc, 6, pick(os.path.join(CAP_DIR, "Cap09_Campaign_WorldMap_6Maps.png"), os.path.join(SLIDE_IMG_DIR, "Slide07_BanDoTheGioi_2D.png")),
               "Màn hình Bản đồ Chiến dịch 6 khu vực với lộ trình 30 màn chơi.")
    add_figure(doc, 6, pick(os.path.join(CAP_DIR, "Cap07_Online_Squad_4P_Cloud.png")),
               "Màn hình Đội hình Online 4P kết nối Cloud Render với Mã mời 4 ký tự và danh sách 4 vị trí.")
    add_figure(doc, 6, pick(os.path.join(CAP_DIR, "Cap08_Settings_Bilingual_Full.png")),
               "Bảng Cài Đặt Hệ Thống đầy đủ: Âm lượng Tổng, BGM, Đổi ngôn ngữ VI/EN, Đồ họa, FPS và Cloud Sync.")
    add_figure(doc, 6, pick(os.path.join(CAP_DIR, "Cap10_Combat_DeepSkillAdvisor_HUD.png")),
               "Màn hình Chiến đấu Boss Full Armor Unicorn tích hợp Trợ lý Deep Skill Advisor gợi ý đòn đánh tiếp theo và lý do XAI.")
    add_figure(doc, 6, pick(os.path.join(CAP_DIR, "Cap11_Combat_Advisor_Telemetry_F4.png")),
               "Bảng Telemetry [F4] trực tiếp trong trận Boss: 4 thanh xác suất Softmax, P(Win), độ trễ Sentis CPU và công tắc ONNX/Heuristic.")

    add_h2(doc, "6.2. Kết quả kiểm thử chức năng tổng thể")
    add_table(
        doc, 6,
        "Ma trận kết quả kiểm thử chức năng các phân hệ cốt lõi (14 kịch bản trọng yếu)",
        ["Mã TC", "Phân hệ", "Kịch bản kiểm thử thực tế", "Kết quả xác minh", "Đánh giá"],
        [
            ("TC-01", "Đăng nhập / Đăng ký", "Đăng ký tài khoản mới và đăng nhập lại trên S1 Cloud", "Tạo acc_<hex8>, lưu Postgres 16, vào Sảnh cấp 1", "PASS"),
            ("TC-02", "Chơi khách Offline", "Chọn máy chủ S3 Offline hoặc Chơi Khách", "Vào Sảnh cục bộ bình thường không lỗi mạng", "PASS"),
            ("TC-03", "Trang bị 7 vị trí", "Gắn mô-đun Tay phải, kiểm tra chỉ số & thân Gundam 3D", "Tăng đúng % chỉ số, mô hình Gundam sạch không khối thừa", "PASS"),
            ("TC-04", "Hologram Tập luyện", "Bấm 6 Pin ở Chiến dịch/Thử thách rồi chuyển sang Tập luyện", "Khóa mờ ở Chiến dịch/Thử thách; mở sáng chọn tự do ở Tập luyện", "PASS"),
            ("TC-05", "Thẻ 04 Online 4P", "Quan sát trạng thái mặc định và sau khi bấm thẻ 04", "Mờ đồng bộ thẻ 01–03; bấm vào sáng cyan & đổi nút xuất kích", "PASS"),
            ("TC-06", "Đổi ngôn ngữ live", "Mở Cài đặt chuyển TIẾNG VIỆT ↔ ENGLISH", "Toàn bộ UI Sảnh và Chiến đấu đổi tức thì không vỡ dấu", "PASS"),
            ("TC-07", "Nhạc nền động BGM", "Chuyển Login → Hangar → Battle → Boss → Pause → Audition", "Crossfade mượt, Pause duck 35%, Audition duck 0%, phím [M]", "PASS"),
            ("TC-08", "Deep Skill Advisor", "Vào trận Boss Map 6 kiểm tra thẻ gợi ý & Action Masking", "Hiện kỹ năng tối ưu, không gợi ý Ulti khi Burst < 5", "PASS"),
            ("TC-09", "Telemetry [F4]", "Nhấn [F4] và đổi công tắc ONNX ↔ Heuristic giữa trận", "Hiện đủ 4 thanh Softmax, P(Win), độ trễ Sentis CPU & XAI", "PASS"),
            ("TC-10", "Parity AI Python/C#", "Đối chiếu AdvisorParityVectors.json giữa ORT & Sentis", "Sai số tuyệt đối cực đại < 10^-4 trên 100% mẫu", "PASS"),
            ("TC-11", "Audition Boss 50% HP", "Đánh Trùm Cuối xuống dưới 50% HP", "Chuyển Lãnh Địa nhịp điệu 4 phím mũi tên mượt mà", "PASS"),
            ("TC-12", "Docker Compose Local", "Chạy docker compose up -d và kiểm tra GET /health", "Cả 2 container healthy, PostgreSQL 16 kết nối ổn định", "PASS"),
            ("TC-13", "Cloud Online 4P", "Tạo phòng và nhập mã 4 ký tự từ cửa sổ/máy thứ 2", "Render HTTP 200, vào chung phòng & đồng bộ WebSocket", "PASS"),
            ("TC-14", "Build Win64 .EXE", "Sửa CS0234 AnimRandomStart.cs & xuất Standalone Win64", "0 Error(s), chạy độc lập Transformer_Gundam.exe mượt mà", "PASS"),
        ],
        col_widths_cm=[1.5, 2.7, 5.2, 4.9, 1.5],
        font_size=9.5,
    )

    add_h2(doc, "6.3. Đóng gói ứng dụng Windows 64-bit (.exe) và kiểm nghiệm chơi Online")
    add_p(doc, "Trong quá trình kiểm thử xuất bản ứng dụng độc lập (File → Build Profiles → Windows 64-bit Mono), hệ thống phát hiện lỗi biên dịch CS0234 tại Assets/Scripts/AnimRandomStart.cs do khai báo dư namespace UnityEngine.Rendering.HighDefinition (HDRP) trong dự án URP. Sau khi khắc phục và chạy kiểm thử biên dịch mô phỏng Standalone Player (loại bỏ hoàn toàn UNITY_EDITOR và thư viện UnityEditor*.dll), toàn bộ mã nguồn đạt 0 Error(s).")
    add_p(doc, "Bản phát hành Transformer_Gundam.exe được cấu hình chuẩn cho trải nghiệm Online: Startup Scene 0 là HomeLobby.unity; bật Run In Background = True nhằm duy trì kết nối WebSocket khi chuyển cửa sổ; chế độ hiển thị Windowed 1280×720 hỗ trợ thay đổi kích thước; bật Allow downloads over HTTP = Always Allowed để tương thích cả Cloud HTTPS Render lẫn Local Docker. Khi phân phối cho người chơi khác, toàn bộ thư mục xuất (gồm file .exe, thư mục *_Data, UnityPlayer.dll và MonoBleedingEdge) được nén thành 1 tệp .zip duy nhất và đã kiểm nghiệm kết nối tạo/vào phòng Online thành công qua Internet.")

    # =========================================================================
    # KẾT LUẬN VÀ HƯỚNG PHÁT TRIỂN (exact reference H1 format — no chapter number)
    # =========================================================================
    add_h1(doc, "KẾT LUẬN VÀ HƯỚNG PHÁT TRIỂN")
    add_h2(doc, "Kết luận")
    add_p(doc, "Đồ án AR_Transformer_Gundam đã hoàn thành toàn diện các mục tiêu đề ra và bàn giao một sản phẩm hoàn chỉnh cả về mặt kỹ thuật công nghệ lẫn trải nghiệm người dùng:")
    add_bullets(doc, [
        ("Sản phẩm Game 3D hoàn thiện đầu cuối: ", "Đầy đủ chuỗi tính năng Đăng nhập AAA, Sảnh Hangar 3D, 3 mẫu Gundam, Cửa hàng/Kho đồ/Trang bị 7 vị trí sạch mô hình 3D, 6 chiến trường 3D (30 màn), Lãnh Địa Boss Audition 50% HP, Nhạc nền Động Cyber-Mecha, Cài đặt Song ngữ VI/EN và bản phát hành Windows 64-bit Transformer_Gundam.exe."),
        ("Ứng dụng Deep Learning trực quan và có minh chứng định lượng: ", "Mô hình Trợ lý Gợi ý Đòn đánh Tiếp theo GundamSkillAdvisor.onnx (PPO + Unrolled GRU) đạt tỷ lệ thắng 72,5% (+25,7% vượt Heuristic) trên 400 trận, chạy offline CPU Sentis trong 0,393 ms, hiệu chuẩn độ tin cậy ECE = 0,0719, độ nhất quán XAI 100%, sai số Parity < 10^-4 và có bảng Telemetry [F4] kiểm chứng sống giữa trận."),
        ("Hạ tầng Docker Cloud Online 4P thực chiến: ", "Đóng gói chuẩn hóa 2 container Docker (FastAPI + PostgreSQL 16), triển khai thực tế tại https://gundam-cloud-api.onrender.com (HTTP 200) cùng Web Admin Console và cơ chế phòng chơi Online 4 người qua WebSocket.")
    ])

    add_h2(doc, "Hướng phát triển tương lai")
    add_bullets(doc, [
        ("Triển khai thực tế tăng cường (AR) trên di động Android/iOS: ", "Khai thác bộ gói AR Foundation 6.5.1 (ARCore/ARKit) đã tích hợp sẵn để chiếu đấu trường Gundam 3D trực tiếp lên mặt phẳng thực tế ngoài đời."),
        ("Mở rộng đấu trường PvP Xếp hạng (Ranked Matchmaking): ", "Xây dựng thuật toán ghép trận theo điểm Elo toàn cầu và đồng bộ toàn bộ hoạt ảnh đòn đánh 3D giữa 4 máy khách theo thời gian thực."),
        ("Cá nhân hóa Trợ lý Deep AI theo phong cách người chơi: ", "Tận dụng lịch sử chiến đấu lưu trên Cloud PostgreSQL để tinh chỉnh (Fine-tune) chính sách gợi ý phù hợp phong cách thiên công hoặc thiên thủ của từng chỉ huy.")
    ])

    # =========================================================================
    # TÀI LIỆU THAM KHẢO
    # =========================================================================
    add_h1(doc, "TÀI LIỆU THAM KHẢO")
    refs = [
        "[1] J. Schulman, F. Wolski, P. Dhariwal, A. Radford, and O. Klimov, \"Proximal Policy Optimization Algorithms,\" arXiv preprint arXiv:1707.06347, 2017.",
        "[2] J. Schulman, P. Moritz, S. Levine, M. Jordan, and P. Abbeel, \"High-Dimensional Continuous Control Using Generalized Advantage Estimation,\" International Conference on Learning Representations (ICLR), 2016.",
        "[3] K. Cho et al., \"Learning Phrase Representations using RNN Encoder-Decoder for Statistical Machine Translation,\" EMNLP, 2014.",
        "[4] C. Guo, G. Pleiss, Y. Sun, and K. Q. Weinberger, \"On Calibration of Modern Neural Networks,\" ICML, 2017.",
        "[5] Unity Technologies, \"Unity 6 Documentation — Universal Render Pipeline (URP 17.5) & Unity Inference Engine (Sentis 2.6),\" 2025–2026.",
        "[6] ONNX Community, \"Open Neural Network Exchange (ONNX) Opset-15 Specification & ONNX Runtime,\" Linux Foundation AI & Data, 2025.",
        "[7] S. Ramírez, \"FastAPI Modern Web Framework & WebSocket Documentation,\" 2025.",
        "[8] Docker Inc., \"Docker Compose Specification & Multi-Container Healthcheck Reference,\" 2025.",
        "[9] PostgreSQL Global Development Group, \"PostgreSQL 16 Official Documentation,\" 2025.",
    ]
    for rtxt in refs:
        add_p(doc, rtxt, indent=False)

    # =========================================================================
    # PHỤ LỤC
    # =========================================================================
    add_h1(doc, "PHỤ LỤC")
    add_h2(doc, "Phụ lục A. Cấu hình đóng gói Backend/Dockerfile và Backend/docker-compose.yml")
    dockerfile_path = os.path.join(ROOT, "Backend", "Dockerfile")
    compose_path = os.path.join(ROOT, "Backend", "docker-compose.yml")
    if os.path.exists(dockerfile_path):
        add_code_block(doc, "Backend/Dockerfile", open(dockerfile_path, encoding="utf-8").read())
    if os.path.exists(compose_path):
        add_code_block(doc, "Backend/docker-compose.yml", open(compose_path, encoding="utf-8").read())

    add_h2(doc, "Phụ lục B. Danh mục 13 tệp ảnh chụp màn hình Full-HD 1920×1080 thực tế")
    add_table(
        doc, 7,
        "Danh mục bộ ảnh chụp màn hình thực tế lưu tại Presentation/CaptureScreens/",
        ["Mã ảnh", "Tên tệp PNG (1920×1080)", "Nội dung màn hình minh họa"],
        [
            ("Cap01", "Cap01_Login_Splash_AAA.png", "Đăng nhập / Đăng ký AAA + Key Art 3 Gundam + Ping Cloud"),
            ("Cap02", "Cap02_Lobby_Hangar_3D.png", "Sảnh chính Hangar 3D Tiếng Việt + CLOUD TRỰC TUYẾN"),
            ("Cap03", "Cap03_Striker_3Gundams.png", "Danh sách 3 mẫu Gundam chơi được (Unicorn, Rouge, EXA)"),
            ("Cap04a", "Cap04a_Shop_VN.png", "Cửa Hàng mô-đun & vật phẩm bản Tiếng Việt"),
            ("Cap04b", "Cap04b_Inventory_VN.png", "Kho Đồ lưu trữ vật phẩm & chức năng bán hàng loạt"),
            ("Cap05", "Cap05_Weaponry_7Slots_Clean.png", "Trang Bị 7 vị trí cộng chỉ số với mô hình 3D sạch"),
            ("Cap06", "Cap06_Battle_Hologram_Training.png", "Chiến Đấu Hologram 3D (TẬP LUYỆN mở 6 Pin + 4 chế độ)"),
            ("Cap07", "Cap07_Online_Squad_4P_Cloud.png", "Phòng Đội hình Online 4P Cloud kèm Mã mời 4 ký tự"),
            ("Cap08", "Cap08_Settings_Bilingual_Full.png", "Cài Đặt Hệ Thống: BGM, Đổi ngôn ngữ VI/EN, Đồ họa, FPS"),
            ("Cap09", "Cap09_Campaign_WorldMap_6Maps.png", "Bản đồ Chiến dịch 6 khu vực (30 màn chơi)"),
            ("Cap10", "Cap10_Combat_DeepSkillAdvisor_HUD.png", "Trận Boss tích hợp Trợ lý Deep Skill Advisor & XAI"),
            ("Cap11", "Cap11_Combat_Advisor_Telemetry_F4.png", "Bảng Telemetry [F4] trực tiếp: Softmax, P(Win), Sentis CPU"),
            ("Cap12", "Cap12_Docker_Cloud_WebConsole.png", "Web Admin Console trực tiếp trên Render Cloud"),
        ],
        col_widths_cm=[1.8, 6.2, 7.8],
        font_size=10.0,
    )


def main():
    doc = prepare_template()
    append_chapters(doc)
    os.makedirs(os.path.dirname(OUT_DOCX), exist_ok=True)
    doc.save(OUT_DOCX)
    sz_mb = os.path.getsize(OUT_DOCX) / (1024 * 1024)
    print(f"CLONED_IUH_REPORT_OK: {OUT_DOCX} ({sz_mb:.2f} MB, {total_figs} figures, {total_tbls} body tables)")


if __name__ == "__main__":
    main()
