from pathlib import Path
from zipfile import ZipFile,ZIP_DEFLATED
from copy import deepcopy
from lxml import etree as E
from docx import Document
import hashlib,json

ROOT=Path(__file__).resolve().parents[2]
WORK=ROOT/'work/ProductDescription/Template'
FINAL=ROOT/'Docs/Planning/Mo_Ta_San_Pham_AR_Transformer_Gundam_Theo_Mau.docx'
NS={'w':'http://schemas.openxmlformats.org/wordprocessingml/2006/main','r':'http://schemas.openxmlformats.org/officeDocument/2006/relationships'}
W='{'+NS['w']+'}'
def txt(e):return ''.join(e.xpath('.//w:t/text()',namespaces=NS))
def find_toc(body):
    for i,x in enumerate(body):
        if any(t.strip().startswith('TOC ') for t in x.xpath('.//w:instrText/text()',namespaces=NS)):return i
    raise AssertionError('Missing native TOC')
with ZipFile(FINAL) as z:parts={n:z.read(n) for n in z.namelist()}
doc=E.fromstring(parts['word/document.xml']);body=doc.find('w:body',NS)
with ZipFile(WORK/'word_fields_updated.docx') as z:updated=E.fromstring(z.read('word/document.xml'))
ub=updated.find('w:body',NS)
start=find_toc(ub);depth=0;end=None
for i in range(start,len(ub)):
    for fc in ub[i].xpath('.//w:fldChar',namespaces=NS):
        t=fc.get(W+'fldCharType')
        if t=='begin':depth+=1
        elif t=='end':depth-=1
    if depth==0:end=i;break
assert end is not None and end>start
tocparts=[deepcopy(e) for e in list(ub)[start:end+1]]
oldtoc=find_toc(body);body.remove(body[oldtoc])
for i,e in enumerate(tocparts):body.insert(oldtoc+i,e)
# Copy only editable heading paragraphs with Word-generated TOC bookmarks.
heads={txt(e):e for e in ub if e.find('./w:pPr/w:pStyle',NS) is not None and e.find('./w:pPr/w:pStyle',NS).get(W+'val') in ['2','3']}
for i,e in enumerate(list(body)):
    st=e.find('./w:pPr/w:pStyle',NS)
    if st is not None and st.get(W+'val') in ['2','3']:
        assert txt(e) in heads
        body.replace(e,deepcopy(heads[txt(e)]))
names=set(doc.xpath('.//w:bookmarkStart/@w:name',namespaces=NS))
targets=[]
for instruction in doc.xpath('.//w:instrText/text()',namespaces=NS):
    if 'PAGEREF' in instruction:targets.append(instruction.split()[1])
assert all(t in names for t in targets)
assert len(targets)==16
parts['word/document.xml']=E.tostring(doc,xml_declaration=True,encoding='UTF-8',standalone=True)
with ZipFile(FINAL,'w',ZIP_DEFLATED) as z:
    for n,v in parts.items():z.writestr(n,v)
ref=WORK/'reference.docx'
with ZipFile(ref) as a,ZipFile(FINAL) as b:
    preserve=[n for n in a.namelist() if n not in ['word/document.xml','word/_rels/document.xml.rels','docProps/core.xml']]
    assert all(a.read(n)==b.read(n) for n in preserve)
    original_rels=E.fromstring(a.read('word/_rels/document.xml.rels'))
    final_rels=E.fromstring(b.read('word/_rels/document.xml.rels'))
    rr={r.get('Id'):dict(r.attrib) for r in final_rels}
    assert all(dict(r.attrib)==rr[r.get('Id')] for r in original_rels)
    assert all(r in rr for r in doc.xpath('.//@r:embed | .//@r:id',namespaces=NS))
source=Path(r'G:/Dụng cụ lập trình/Unity/23703661_PhamLeKhanhAn_Lab3.docx')
assert hashlib.sha256(source.read_bytes()).hexdigest()==(WORK/'reference_sha256.txt').read_text().strip()
new=Document(FINAL)
assert len(new.sections)==2 and len(new.tables[0].rows)==4
assert all(len(new.sections[i]._sectPr.xpath('./w:pgMar'))==1 for i in [0,1])
(WORK/'final_structure_validation.json').write_text(json.dumps({'status':'PASS','tocEntries':len(targets),'sections':2,'memberRows':3,'unknownMemberSlots':'2 blank rows, intentional','preserveOnlyPartsUnchanged':len(preserve),'originalUnchanged':True,'headerFooterUnchanged':True,'stylesAndNumberingUnchanged':True},indent=2),encoding='utf-8')
print('FINALIZED_TEMPLATE_WITH_NATIVE_TOC')
