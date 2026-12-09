from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED
from copy import deepcopy
from lxml import etree as E
from docx import Document
from docx.oxml.ns import qn
import hashlib,re,shutil,json,sys
sys.stdout.reconfigure(encoding='utf-8')
ROOT=Path(__file__).resolve().parents[2]
WORK=ROOT/'work/ProductDescription/Template'
REF=WORK/'reference.docx'
ORIGINAL=ROOT/'Docs/Planning/Mo_Ta_San_Pham_AR_Transformer_Gundam.docx'
FINAL=ROOT/'Docs/Planning/Mo_Ta_San_Pham_AR_Transformer_Gundam_Theo_Mau.docx'
PREVIOUS=WORK/'previous-description.docx'
if not PREVIOUS.exists():shutil.copy2(ORIGINAL,PREVIOUS)
assert hashlib.sha256(REF.read_bytes()).hexdigest()==(WORK/'reference_sha256.txt').read_text().strip()
assert (WORK/'artifact.md').is_file()
W='http://schemas.openxmlformats.org/wordprocessingml/2006/main'
R='http://schemas.openxmlformats.org/officeDocument/2006/relationships'
PKG='http://schemas.openxmlformats.org/package/2006/relationships'
NS={'w':W,'r':R}
def el(tag,**attrs):
    x=E.Element(qn(tag))
    for k,v in attrs.items():x.set(qn('w:'+k),str(v))
    return x
def xml(x):return E.tostring(x,xml_declaration=True,encoding='UTF-8',standalone=True)
def text(x):return ''.join(x.xpath('.//w:t/text()',namespaces=NS))
def replace(x,s):
    ts=x.xpath('.//w:t',namespaces=NS)
    if ts:
        ts[0].text=s
        for t in ts[1:]:t.text=''
    else:
        r=el('w:r');t=el('w:t');t.text=s;r.append(t);x.append(r)
def setsize(r,size):
    rp=r.find(qn('w:rPr'))
    if rp is None:rp=el('w:rPr');r.insert(0,rp)
    for tag in ['sz','szCs']:
        x=rp.find(qn('w:'+tag))
        if x is None:x=el('w:'+tag);rp.append(x)
        x.set(qn('w:val'),str(int(size*2)))
    f=rp.find(qn('w:rFonts'))
    if f is None:f=el('w:rFonts');rp.insert(0,f)
    for k in ['ascii','hAnsi','cs','eastAsia']:f.set(qn('w:'+k),'Times New Roman')
    for k in list(f.attrib):
        if k.endswith('Theme'):del f.attrib[k]
def replace_ppr(p,pattern,keep=False):
    old=p.find(qn('w:pPr'))
    if old is not None:p.remove(old)
    pr=deepcopy(pattern)
    if keep and pr.find(qn('w:keepNext')) is None:pr.append(el('w:keepNext'))
    p.insert(0,pr)
def newp(s,pattern,size=None,bold=False):
    p=el('w:p');p.append(deepcopy(pattern));r=el('w:r');p.append(r)
    if size:setsize(r,size)
    if bold:
        rp=r.find(qn('w:rPr'))
        if rp is None:rp=el('w:rPr');r.insert(0,rp)
        rp.append(el('w:b'))
    t=el('w:t');t.text=s;r.append(t);return p

with ZipFile(REF) as z:parts={n:z.read(n) for n in z.namelist()}
rd=Document(REF)
patterns={name:deepcopy(rd.paragraphs[i]._p.pPr) for name,i in [('body',38),('h1',37),('h2',46),('image',47),('caption',48)]}
doc=E.fromstring(parts['word/document.xml']);body=doc.find(qn('w:body'))
original_children=list(body)
cover=[deepcopy(x) for x in original_children[:23]]
replace(cover[4],'BÁO CÁO MÔ TẢ SẢN PHẨM')
replace(cover[6],'Tên sản phẩm: AR TRANSFORMER GUNDAM')
replace(cover[7],'Chủ đề: Thiết kế và phát triển trò chơi Gundam 3D kết hợp chiến thuật theo lượt và phản xạ phòng thủ')
member_table=cover[10]
# Widen the class column to keep the verified class code on one line.
grid=member_table.find(qn('w:tblGrid'))
grid[-1].set(qn('w:w'),str(int(grid[-1].get(qn('w:w')))+600))
tw=member_table.find('./w:tblPr/w:tblW',namespaces=NS)
tw.set(qn('w:w'),str(int(tw.get(qn('w:w')))+600))
rows=member_table.findall(qn('w:tr'))
for row in rows:
    cw=row.findall(qn('w:tc'))[-1].find('./w:tcPr/w:tcW',namespaces=NS)
    if cw is not None:cw.set(qn('w:w'),str(int(grid[-1].get(qn('w:w')))))
cells=rows[1].findall(qn('w:tc'))
replace(cells[3],'DHKHMT19CTT')
for no in [2,3]:
    row=deepcopy(rows[1]);cs=row.findall(qn('w:tc'))
    for i,c in enumerate(cs):replace(c,str(no) if i==0 else '')
    member_table.append(row)
# Compensate added member rows using documented cover spacers.
del cover[11:13]
for e in list(body):body.remove(e)
for e in cover:body.append(e)
body.append(deepcopy(rd.paragraphs[22]._p))
toc=el('w:p');tp=el('w:pPr');tp.append(el('w:pStyle',val='18'));toc.append(tp)
for typ,value in [('begin',None),(None,' TOC \\o "1-2" \\h \\z \\u '),('separate',None),(None,None),('end',None)]:
    r=el('w:r');setsize(r,14)
    if typ:r.append(el('w:fldChar',fldCharType=typ))
    elif value:
        t=el('w:instrText');t.set('{http://www.w3.org/XML/1998/namespace}space','preserve');t.text=value;r.append(t)
    else:
        t=el('w:t');t.text='';r.append(t)
    toc.append(r)
body.append(toc)
br=el('w:p');r=el('w:r');r.append(el('w:br',type='page'));br.append(r);body.append(br)

with ZipFile(PREVIOUS) as z:
    olddoc=E.fromstring(z.read('word/document.xml'))
    oldrels=E.fromstring(z.read('word/_rels/document.xml.rels'))
    relmap={x.get('Id'):x.get('Target') for x in oldrels}
    relationships=E.fromstring(parts['word/_rels/document.xml.rels'])
    image_map={};newparts={}
    for e in olddoc.xpath('.//*[@r:embed]',namespaces=NS):
        rid=e.get(qn('r:embed'))
        if rid in image_map:continue
        newrid='rIdGundamImage'+str(len(image_map)+1)
        target='media/gundam_product_'+str(len(image_map)+1)+'.png'
        image_map[rid]=newrid
        item=E.SubElement(relationships,'{'+PKG+'}Relationship',Id=newrid,Type=R+'/image',Target=target)
        newparts['word/'+target]=z.read('word/'+relmap[rid])
    source_body=olddoc.find(qn('w:body'))
    for e in list(source_body)[3:]:
        if e.tag==qn('w:sectPr'):continue
        e=deepcopy(e)
        if e.tag==qn('w:p'):
            st=e.find('./w:pPr/w:pStyle',namespaces=NS)
            role=st.get(qn('w:val')) if st is not None else ''
            s=text(e)
            if role in ['Heading1','Heading2']:
                level=1 if role=='Heading1' else 2
                m=re.match(r'(\d+)(.*)',s)
                if m:replace(e,str(int(m.group(1))+1)+m.group(2))
                replace_ppr(e,patterns['h'+str(level)],True)
                for run in e.findall(qn('w:r')):
                    setsize(run,16 if level==1 else 13)
            elif e.xpath('.//w:drawing',namespaces=NS):replace_ppr(e,patterns['image'],True)
            elif role=='Caption':
                replace_ppr(e,patterns['caption'])
                for run in e.findall(qn('w:r')):
                    setsize(run,10);rp=run.find(qn('w:rPr'))
                    for b in list(rp.findall(qn('w:b'))):rp.remove(b)
                    if rp.find(qn('w:i')) is None:rp.append(el('w:i'))
            elif e.xpath('.//w:br[@w:type="page"]',namespaces=NS):
                pr=e.find(qn('w:pPr'))
                if pr is not None:e.remove(pr)
            else:
                replace_ppr(e,patterns['body'])
                for run in e.findall(qn('w:r')):setsize(run,10.5)
        else:
            for par in e.xpath('.//w:p',namespaces=NS):
                st=par.find('./w:pPr/w:pStyle',namespaces=NS)
                if st is not None:st.set(qn('w:val'),'1')
                for run in par.findall(qn('w:r')):setsize(run,10.5)
        for drawing in e.xpath('.//*[@r:embed]',namespaces=NS):drawing.set(qn('r:embed'),image_map[drawing.get(qn('r:embed'))])
        # Native Word drawing IDs must be unique alongside retained logo.
        for idel in e.xpath('.//*[local-name()="docPr"]'):idel.set('id',str(1000+int(idel.get('id','0'))))
        body.append(e)

# Add chapter 1 heading and tagline directly before original hero image.
start=len(cover)+3
body.insert(start,newp('1. Tổng quan sản phẩm',patterns['h1'],16,True))
body.insert(start+1,newp('Trò chơi chiến thuật theo lượt kết hợp phản xạ phòng thủ',patterns['body'],10.5))
body.append(deepcopy(original_children[-1]))
parts['word/document.xml']=xml(doc)
parts['word/_rels/document.xml.rels']=xml(relationships)
with ZipFile(PREVIOUS) as z:parts['docProps/core.xml']=z.read('docProps/core.xml')
parts.update(newparts)
with ZipFile(FINAL,'w',ZIP_DEFLATED) as z:
    for n,data in parts.items():z.writestr(n,data)

preserve=[n for n in parts if n not in ['word/document.xml','word/_rels/document.xml.rels','docProps/core.xml'] and n not in newparts]
with ZipFile(REF) as a,ZipFile(FINAL) as b:
    assert all(a.read(n)==b.read(n) for n in preserve)
new=Document(FINAL)
assert len(new.sections)==2
assert len(new.inline_shapes)>=5
assert 'Lab:' not in '\n'.join(p.text for p in new.paragraphs)
(WORK/'template_build_validation.json').write_text(json.dumps({'status':'PASS','preservedOriginalParts':len(preserve),'newImages':len(newparts),'sourceSHA256':hashlib.sha256(REF.read_bytes()).hexdigest(),'document':str(FINAL)},indent=2),encoding='utf-8')
print('TEMPLATE_APPLIED',FINAL)
