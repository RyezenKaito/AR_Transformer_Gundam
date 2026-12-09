from pathlib import Path
from docx import Document
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_CELL_VERTICAL_ALIGNMENT
from PIL import Image
import json, sys

sys.stdout.reconfigure(encoding='utf-8')
ROOT=Path(__file__).resolve().parents[2]
WORK=ROOT/'work/ProductDescription'
DEST=ROOT/'Docs/Planning/Mo_Ta_San_Pham_AR_Transformer_Gundam.docx'
doc=Document()
sec=doc.sections[0]
sec.page_width=Inches(8.5); sec.page_height=Inches(11)
sec.top_margin=sec.bottom_margin=sec.left_margin=sec.right_margin=Inches(1)
sec.header_distance=sec.footer_distance=Inches(.45)
for name in ['Normal','Title','Subtitle','Heading 1','Heading 2','Caption','Header','Footer','List Bullet','List Number']:
    s=doc.styles[name]; s.font.name='Times New Roman'; s.font.color.rgb=RGBColor(0,0,0)
    s.font.size=Pt(12)
    rf=s.element.get_or_add_rPr().get_or_add_rFonts()
    for a in ['ascii','hAnsi','eastAsia','cs']: rf.set(qn('w:'+a),'Times New Roman')
    for a in ['asciiTheme','hAnsiTheme','eastAsiaTheme','cstheme']:
        if qn('w:'+a) in rf.attrib: del rf.attrib[qn('w:'+a)]
    s.paragraph_format.space_after=Pt(6); s.paragraph_format.line_spacing=1.1
doc.styles['Title'].font.size=Pt(19); doc.styles['Title'].font.bold=True
doc.styles['Title'].paragraph_format.space_after=Pt(8)
doc.styles['Heading 1'].font.size=Pt(15);doc.styles['Heading 1'].font.bold=True
doc.styles['Heading 1'].paragraph_format.space_before=Pt(0)
doc.styles['Heading 2'].font.size=Pt(12);doc.styles['Heading 2'].font.bold=True
doc.styles['Heading 2'].paragraph_format.space_before=Pt(8)
doc.styles['Caption'].font.size=Pt(10);doc.styles['Caption'].font.italic=True
doc.styles['Caption'].paragraph_format.line_spacing=1.0
doc.styles['Header'].font.size=Pt(9);doc.styles['Footer'].font.size=Pt(9)
for border in doc.styles['Title'].element.xpath('./w:pPr/w:pBdr/w:bottom'):border.set(qn('w:val'),'nil')
header=sec.header.paragraphs[0];header.text='AR TRANSFORMER GUNDAM';header.alignment=WD_ALIGN_PARAGRAPH.RIGHT
foot=sec.footer.paragraphs[0];foot.text='Mô tả sản phẩm, bản thử nghiệm tháng 12/2026'
tab=OxmlElement('w:ptab')
for k,v in [('alignment','right'),('relativeTo','margin'),('leader','none')]:tab.set(qn('w:'+k),v)
foot.add_run()._r.append(tab)
foot.add_run('Trang ')
field=OxmlElement('w:fldSimple');field.set(qn('w:instr'),'PAGE');foot._p.append(field)
doc.core_properties.title='Mô tả sản phẩm AR Transformer Gundam'
doc.core_properties.subject='Mô tả, mục đích, ý nghĩa, đối tượng sử dụng và hướng dẫn có hình minh họa'
doc.core_properties.author='Nhóm phát triển AR Transformer Gundam'
doc.core_properties.keywords='Gundam, Unity, chiến thuật theo lượt, mô tả sản phẩm'

def p(text='',boldlead=None,style=None):
    z=doc.add_paragraph(style=style)
    if boldlead and text.startswith(boldlead):z.add_run(boldlead).bold=True;z.add_run(text[len(boldlead):])
    else:z.add_run(text)
    return z
def h(text,level=1):return doc.add_paragraph(text,'Heading '+str(level))
def newpage(title):doc.add_page_break();h(title)
def table(headers,rows,widths):
    t=doc.add_table(rows=1, cols=len(headers));t.alignment=WD_TABLE_ALIGNMENT.CENTER;t.autofit=False
    for c,w in zip(t.columns,widths):c.width=Inches(w)
    for i,x in enumerate(headers):t.rows[0].cells[i].text=x
    repeat=OxmlElement('w:tblHeader');t.rows[0]._tr.get_or_add_trPr().append(repeat)
    for row in rows:
        cells=t.add_row().cells
        for c,s in zip(cells,row):c.text=s
    for ri,row in enumerate(t.rows):
        trpr=row._tr.get_or_add_trPr();trpr.append(OxmlElement('w:cantSplit'))
        for ci,c in enumerate(row.cells):
            c.width=Inches(widths[ci]);c.vertical_alignment=WD_CELL_VERTICAL_ALIGNMENT.CENTER
            pr=c._tc.get_or_add_tcPr()
            sh=OxmlElement('w:shd');sh.set(qn('w:fill'),'D9D9D9' if ri==0 else 'FFFFFF');pr.append(sh)
            mar=OxmlElement('w:tcMar')
            for side,val in [('top','65'),('bottom','65'),('left','90'),('right','90')]:
                e=OxmlElement('w:'+side);e.set(qn('w:w'),val);e.set(qn('w:type'),'dxa');mar.append(e)
            pr.append(mar)
            borders=OxmlElement('w:tcBorders')
            for side in ['top','left','bottom','right']:
                e=OxmlElement('w:'+side)
                for k,v in [('val','single'),('sz','4'),('color','D9D9D9')]:e.set(qn('w:'+k),v)
                borders.append(e)
            pr.append(borders)
            for par in c.paragraphs:
                par.paragraph_format.space_after=Pt(2);par.paragraph_format.line_spacing=1.0
                par.paragraph_format.keep_with_next=ri==0
                for r in par.runs:r.font.size=Pt(11);r.bold=ri==0
    return t

figures=[]
def fig(path,caption,width=6.0,alt=''):
    im=Image.open(path); im.verify()
    par=p();par.alignment=WD_ALIGN_PARAGRAPH.CENTER
    par.paragraph_format.space_after=Pt(3);par.paragraph_format.keep_with_next=True
    shape=par.add_run().add_picture(str(path),width=Inches(width))
    shape._inline.docPr.set('descr',alt or caption)
    c=p(caption,style='Caption');c.alignment=WD_ALIGN_PARAGRAPH.CENTER
    figures.append({'source':str(path),'caption':caption})

# 1. Product description
p('MÔ TẢ SẢN PHẨM','MÔ TẢ SẢN PHẨM')
doc.add_paragraph('AR TRANSFORMER GUNDAM','Title')
p('Trò chơi chiến thuật theo lượt kết hợp phản xạ phòng thủ',style='Subtitle')
fig(WORK/'frame_01.png','Hình 1. RX-0 Unicorn trong cảnh giới thiệu được dựng bằng Blender.',width=6.5)
p('AR Transformer Gundam là dự án trò chơi 3D lấy cảm hứng từ thế giới Gundam. Người chơi lựa chọn mẫu máy, xem chỉ số và bộ kỹ năng, sau đó tham gia các trận đấu theo lượt. Bên cạnh việc tính toán mục tiêu và tài nguyên Burst, người chơi cần phản ứng đúng thời điểm để né hoặc đỡ đòn của đối thủ.')
table(['Nội dung','Thông tin sản phẩm'],[
    ('Thể loại','Chiến thuật theo lượt, chủ đề robot chiến đấu Mecha.'),
    ('Trải nghiệm chính','Chuẩn bị Gundam, chọn màn Story, phá giáp và sử dụng Full Burst.'),
    ('Nền tảng demo','Máy tính Windows, chạy bản thử trong Unity Editor 6000.5.8f1.'),
    ('Giai đoạn','Nguyên mẫu đang phát triển; bản mô tả cập nhật ngày 04/12/2026.')
],[1.35,5.15])
p('Phạm vi trình diễn: Gameplay hiện được giới thiệu trong môi trường ảo. AR là hướng phát triển của dự án; tài liệu này không mô tả AR hoặc AI học sâu như chức năng đã hoàn thiện.',boldlead='Phạm vi trình diễn:')

# 2. Purpose, significance, audience, status
newpage('1. Mục đích, ý nghĩa và đối tượng sử dụng')
h('1.1 Mục đích',2)
p('Nhóm xây dựng một trải nghiệm Gundam cho phép người chơi đưa ra quyết định chiến thuật qua chỉ số, lựa chọn kỹ năng và quản lý Burst. Cơ chế Dodge/Parry bổ sung thao tác phản xạ trong lượt tấn công của địch, giúp người chơi tiếp tục tham gia thay vì chỉ chờ kết quả.')
h('1.2 Ý nghĩa của sản phẩm',2)
p('Về trải nghiệm, sản phẩm kết nối việc quan sát mô hình 3D với quá trình chuẩn bị và chiến đấu. Về kỹ thuật, dự án là môi trường thực hành tích hợp giao diện, dữ liệu nhân vật, animation, hiệu ứng hình ảnh và thời điểm gây sát thương trong Unity. Kiến trúc dữ liệu riêng theo Gundam hỗ trợ bổ sung nhân vật và kiểm thử mà không cần dựng lại toàn bộ sân đấu.')
h('1.3 Đối tượng sử dụng',2)
p('Người yêu thích Gundam và robot Mecha; người chơi quan tâm tới chiến thuật theo lượt kết hợp phản xạ; giảng viên, sinh viên và khách tham quan muốn tìm hiểu một sản phẩm trò chơi do nhóm sinh viên phát triển.')
h('1.4 Chức năng và mức độ hoàn thiện',2)
table(['Nhóm chức năng','Nội dung có thể giới thiệu'],[
    ('Lobby và lựa chọn Gundam','Giao diện hangar 3D, xem mẫu máy, biểu đồ chỉ số và bảng thông tin nhân vật.'),
    ('Story PvE','Hai màn Chapter 1: Desert Outpost (1-1) và Street City (1-2), mỗi màn có ba đối thủ.'),
    ('Chiến đấu','Lượt theo Speed; chọn mục tiêu; HP, Armor và Burst; kỹ năng, Dodge/Parry và kết quả trận.'),
    ('Inventory và Shop','Có giao diện quản lý, lựa chọn nội dung; kinh tế và phạm vi vật phẩm còn tiếp tục hoàn thiện.'),
    ('Challenge','Cinematic minh họa đấu kiếm theo nhịp, dựng trước bằng Blender; chưa phải minigame tương tác.'),
    ('AR, AI và PvP Rank','Các hướng phát triển tiếp theo; không thuộc phần gameplay được xác nhận trong video hiện tại.')
],[1.4,5.1])
p('Điểm nổi bật: kết hợp quyết định theo lượt với phản xạ có thời điểm, đồng thời thể hiện cá tính từng Gundam bằng chuyển động, bộ kỹ năng và hiệu ứng riêng.',boldlead='Điểm nổi bật:')

# 3. Start and lobby
newpage('2. Hướng dẫn bắt đầu và sử dụng Lobby')
h('2.1 Chuẩn bị bản demo',2)
p('Người tham quan có thể sử dụng máy demo do nhóm chuẩn bị, với chuột và bàn phím. Phần hướng dẫn dưới đây chạy trong sân ảo, không yêu cầu điện thoại hoặc thao tác quét AR.')
p('Nếu chạy từ mã nguồn: mở thư mục dự án bằng Unity Hub với Unity 6000.5.8f1, chờ import và biên dịch xong; mở scene HomeLobby tại Assets/Game/Scenes/HomeLobby.unity, rồi nhấn Play trong Editor. Nhấp vào cửa sổ Game để nhận thao tác bàn phím.',boldlead='Nếu chạy từ mã nguồn:')
fig(WORK/'frame_05.png','Hình 2. Lobby với Gundam 3D, thông số và các nút điều hướng.')
h('2.2 Thao tác tại Lobby',2)
p('Bước 1. Quan sát Gundam đang trang bị ở trung tâm. Biểu đồ bên trái tóm tắt sáu chỉ số; bảng bên phải hiển thị thông tin mẫu máy.',boldlead='Bước 1.')
p('Bước 2. Chọn SWITCH GUNDAM để xem danh sách và chuyển sang mẫu máy khác. Kéo ở vùng xem trước để quan sát mô hình.',boldlead='Bước 2.')
p('Bước 3. Sử dụng các mục LABORATORY, BATTLE, INVENTORY và SHOP trên thanh menu để truy cập nhóm chức năng tương ứng.',boldlead='Bước 3.')
p('Bước 4. Để vào trận, chọn BATTLE hoặc nút DEPLOY ở góc dưới phải. Nhãn nút có thể là Play trong một số bản giao diện trước.',boldlead='Bước 4.')

# 4. Character and story
newpage('3. Chọn Gundam và xuất kích vào Story')
fig(WORK/'frame_04.png','Hình 3. SWITCH GUNDAM: danh sách mẫu máy và UNIT SPECIFICATION.')
h('3.1 Chuẩn bị nhân vật',2)
p('Chọn một Gundam trong danh sách, kiểm tra trạng thái sở hữu và chọn trang bị khi mẫu máy đã được mở. Các mẫu chưa sở hữu có thể hiển thị nút PURCHASE. Người hướng dẫn có thể chuẩn bị sẵn Unicorn để khách trải nghiệm bộ kỹ năng đã được trình diễn.')
p('Sáu chỉ số chiến đấu gồm Max HP, Attack, Defense, Speed, Break Dmg và Armor. Burst là tài nguyên riêng, tối đa 5 ô; không phải một trục trên biểu đồ chỉ số.')
h('3.2 Chọn màn chơi',2)
p('Lobby → BATTLE → STORY → CHAPTER 1 → Chọn màn → DEPLOY',boldlead='Lobby')
p('Chọn STORY, sau đó nhấn thẻ CHAPTER 1. Danh sách màn xuất hiện bên trái; chọn 1-1 hoặc 1-2 để cập nhật bảng nhiệm vụ bên phải. Kiểm tra bản đồ, thông tin địch và Gundam đang trang bị trước khi nhấn DEPLOY để xuất kích.')
table(['Màn chơi','Bối cảnh','Đội hình địch'],[
    ('1-1, Desert Outpost','Sa mạc và cứ điểm tiếp tế.','3 RX-78-2 Gundam Part 1, thiên về đánh xa.'),
    ('1-2, Street City','Đường phố giữa các khối nhà.','3 RX-78-2 Gundam Part 2, thiên về cận chiến.')
],[1.65,2.05,2.8])
p('Quay lại: trong danh sách màn, dùng ESC // BACK hoặc ← CHAPTERS để đóng bảng màn chơi. Từ bản đồ Chapter, dùng Back để trở lại chọn chế độ. Rank đang phát triển.',boldlead='Quay lại:')

# 5. Combat instructions
newpage('4. Hướng dẫn chiến đấu trong bản demo')
fig(WORK/'frame_09.png','Hình 4. Trận Story: thứ tự lượt, mục tiêu, HP/Armor, Burst và bốn ô kỹ năng.')
p('Bước 1. Chờ YOUR TURN. Chọn địch trực tiếp trên sân; dấu khóa mục tiêu cho biết đối tượng đang được nhắm. Có thể dùng phím mũi tên trái/phải để chuyển mục tiêu.',boldlead='Bước 1.')
p('Bước 2. Nhấn một ô kỹ năng để xem thông tin dự kiến. Nhấn lại ô đó hoặc Space để xác nhận. Trên bàn phím, phím 1–4 dùng để chọn bốn chiêu. Chiêu thiếu Burst chưa thể thi triển.',boldlead='Bước 2.')
table(['Kỹ năng','Burst tiêu hao','Cách sử dụng'],[
    ('Skill 1','0','Đòn cơ bản, hỗ trợ tích lũy Burst.'),
    ('Skill 2','1','Kỹ năng đặc trưng; với Unicorn là tự cường hóa.'),
    ('Skill 3','2','Đòn tấn công mạnh hơn; với Unicorn là Beam Magnum.'),
    ('Full Burst','5','Chỉ dùng khi đủ 5/5 ô, có chuỗi trình diễn đặc biệt.')
],[1.15,1.15,4.2])
p('Bước 3. Khi địch ra đòn, theo dõi vùng timing và chọn một phản ứng: Dodge để né hoặc Parry để đỡ. Bấm nút trên HUD; phím E/A tương ứng Dodge, Q/D tương ứng Parry. Hiệu quả còn phụ thuộc Speed hoặc Defense so với đối thủ.',boldlead='Bước 3.')
p('Bước 4. Theo dõi HP, Armor và năm ô Burst ở góc dưới trái. Hạ hết ba địch để thắng; HP của nhân vật về 0 sẽ thua. Bảng kết quả cho phép thử lại, về Lobby hoặc sang màn tiếp theo khi có. Dùng PAUSE hoặc phím P để tạm dừng.',boldlead='Bước 4.')

# 6. Concept, roadmap and scope
newpage('5. Challenge và hướng phát triển')
fig(ROOT/'Media/SSRC/Footage/Challenge_WIN_RawCheck_11.png','Hình 5. Cinematic Challenge dựng bằng Blender, minh họa thao tác lên/xuống theo nhịp.')
h('5.1 Ý tưởng Challenge',2)
p('Trong thiết kế dự kiến, khi boss còn dưới 50% HP và Ultimate sau giảm trừ đủ khả năng kết liễu, trận đấu chuyển sang màn va chạm kiếm theo nhịp. Người chơi thực hiện chuỗi thao tác lên/xuống đúng thời điểm. Thắng sẽ mở đòn kết liễu; thua khiến boss hồi 10% HP tối đa và đầy Armor.')
p('Trạng thái hiện tại: phân đoạn này là phim minh họa được render trước, không nhận thao tác thật. Mô hình học sâu để boss tham gia cơ chế nhịp chưa được tích hợp vào bản demo.',boldlead='Trạng thái hiện tại:')
h('5.2 Các hướng phát triển tiếp theo',2)
table(['Hướng mở rộng','Nội dung dự kiến'],[
    ('Nội dung và đội hình','Mở rộng Story, hệ thống đội ba Gundam và thêm bộ kỹ năng cho các mẫu máy.'),
    ('Challenge tương tác','Chuyển cinematic thành luồng chơi có input, chấm nhịp và kết quả thắng/thua.'),
    ('AI và AR','Nghiên cứu boss có mô hình học sâu; triển khai và kiểm thử trải nghiệm AR trên thiết bị phù hợp.'),
    ('Phát hành','Tối ưu cho Android, mở rộng iOS/iPadOS, hoàn thiện PvP Rank và các hệ thống tiến trình.')
],[1.4,5.1])
p('Ảnh minh họa lấy từ bản demo Unity và cinematic Blender của dự án. Tên nút tiếng Anh được giữ để đối chiếu với giao diện; nội dung dự kiến chưa phải chức năng đã hoàn thiện.')

DEST.parent.mkdir(parents=True,exist_ok=True)
doc.save(DEST)
manifest={'document':str(DEST),'expectedPages':6,'figures':figures,'sources':[
    'ProjectSettings/ProjectVersion.txt','ProjectSettings/EditorBuildSettings.asset',
    'Assets/Game/Features/Story/Runtime/StoryBattleHud.cs',
    'Assets/Game/Features/Story/Runtime/StoryBattleController.cs',
    'Assets/Game/Features/Characters/Unicorn/Resources/CombatProfiles/Unicorn/Profile.asset',
    'Docs/Planning/SSRC_Product_Video_Plan.md'],
    'requirements':['Mô tả chi tiết','Mục đích','Ý nghĩa','Đối tượng sử dụng','Hướng dẫn có hình minh họa'],
    'sharing':'Google Drive upload and public viewer verification tracked separately.'}
(WORK/'document_manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
print(str(DEST))
