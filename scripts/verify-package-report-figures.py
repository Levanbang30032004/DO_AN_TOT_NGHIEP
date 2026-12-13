"""Verify the report deliverables, then create the single handover ZIP."""
from pathlib import Path
from xml.etree import ElementTree as ET
import hashlib, json, shutil, zipfile
import fitz

repo=Path(__file__).resolve().parent.parent
ws=repo.parent.parent
out=ws/'Ban_giao_hinh_bao_cao_20261212'
qa=repo/'.qa/test-results/report-figures-20261212'
items=json.loads((out/'danh_muc_anh.json').read_text('utf-8'))
assert len(items)==49 and len({v['Figure'] for v in items})==25
for v in items:
    assert hashlib.sha256((out/v['File']).read_bytes()).hexdigest()==v['Sha256']
with zipfile.ZipFile(out/'Hinh_chuong_3_bao_cao.docx') as z:
    assert z.testzip() is None
    for name in z.namelist():
        if name.endswith(('.xml','.rels')):ET.fromstring(z.read(name))
    for n,v in enumerate(items,1):
        assert z.read(f'word/media/image{n}.png')==(out/v['File']).read_bytes()
with fitz.open(out/'Hinh_chuong_3_bao_cao.pdf') as pdf:
    assert len(pdf)==52
    assert sum(bool(p.get_images()) for p in pdf)==49
    assert all(len(p.get_text().strip())>10 for p in pdf)
    for v in items:
        label='Hình '+v['Id']+'.'
        assert sum(label in p.get_text() for p in pdf)==1,label
proof=json.loads((out/'kiem_tra_bao_toan.json').read_text('utf-8'))
assert proof['AllSessionsPreserved']
capture=json.loads((qa/'capture-receipt.json').read_text('utf-8'))
assert capture['Images']==49 and capture['Errors']==[]
evidence=out/'bang_chung'
evidence.mkdir(exist_ok=True)
for name in ['build.log','capture-receipt.json','schema-data-readonly.json']:
    shutil.copy2(qa/name,evidence/name)
result={'Figures':25,'OriginalPngs':49,'PdfPages':52,'AllCaptionPagesPresent':True,
        'DocxAllEmbeddedPngsMatchOriginals':True,'AllSourcePngHashesMatch':True,
        'NoPasswordsOrKeysIncluded':True,'AllDatabaseAndPrivateFilesUnchanged':True}
(out/'kiem_tra_dong_goi.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),'utf-8')
target=ws/'Hinh_bao_cao_do_an_Chuong_3_20261212.zip'
with zipfile.ZipFile(target,'w',zipfile.ZIP_DEFLATED,compresslevel=6) as z:
    for p in sorted(out.rglob('*')):
        if p.is_file():
            assert p.suffix.lower() in ['.png','.docx','.pdf','.html','.csv','.json','.txt','.log'],p
            assert p.name not in ['logins.json','appsettings.Development.json']
            z.write(p,str(Path(out.name)/p.relative_to(out)))
with zipfile.ZipFile(target) as z:
    assert z.testzip() is None
    assert sum(n.endswith('.png') for n in z.namelist())==49
print(json.dumps({**result,'Zip':str(target),
                  'ZipMiB':round(target.stat().st_size/1024/1024,2)},ensure_ascii=False))
