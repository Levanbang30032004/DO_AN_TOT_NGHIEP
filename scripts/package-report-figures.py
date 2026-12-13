"""Package unmodified live PNGs as an editable Word document and print gallery.
Uses only the standard library plus Pillow to READ image dimensions.
PDF printing is done by the companion Chrome script.
"""
from pathlib import Path
import csv, hashlib, html, json, re, shutil, zipfile
from xml.etree import ElementTree as ET
from xml.sax.saxutils import escape
from PIL import Image

REPO = Path(__file__).resolve().parent.parent
WS = REPO.parent.parent
OUT = WS / 'Ban_giao_hinh_bao_cao_20261212'
QA = REPO / '.qa/test-results/report-figures-20261212'
DOC = 'Hinh_chuong_3_bao_cao'

TITLES = [
'Kết quả biên dịch và khởi chạy website', 'Giao diện trang chủ website',
'Giao diện đăng nhập', 'Quản lý danh sách tài khoản', 'Xét duyệt hồ sơ doanh nghiệp',
'Quản lý danh sách lớp', 'Quản lý chương trình đào tạo và số tín chỉ',
'Tiếp nhận danh sách đăng ký học phần từ Excel', 'Danh sách đăng ký học phần đã xác nhận',
'Thiết lập định mức và phân công giảng viên thủ công',
'Xem trước phương án phân công tự động cân bằng GPA',
'Danh sách kết quả phân công giảng viên chính thức',
'Quản lý đợt, doanh nghiệp và vị trí thực tập',
'Sinh viên ứng tuyển và doanh nghiệp xác nhận tiếp nhận',
'Xem trước phân bổ sinh viên đến doanh nghiệp tự động',
'Quản lý nhật ký và nộp báo cáo thực tập', 'Theo dõi và thẩm định kết quả thực tập',
'Quản lý đợt và xét duyệt đề tài khóa luận',
'Quản lý nhóm, đề tài thống nhất và nguyện vọng lịch sử',
'Xem trước kết quả ghép đề tài tự động — luồng lịch sử',
'Theo dõi báo cáo tiến độ và thẩm định điều kiện bảo vệ',
'Phiếu đánh giá thực tập của giảng viên và doanh nghiệp',
'Quản lý hội đồng và lịch bảo vệ khóa luận',
'Đánh giá khóa luận và xác nhận điểm hội đồng',
'Tổng hợp, công bố và xem kết quả riêng từng học phần',
]
OLD = ['3.6','3.7','3.9','3.15','3.23','3.26','3.29','3.31','3.30',
       '3.32, 3.33','3.36','3.34','3.37, 3.39, 3.41','3.43, 3.47','3.49',
       '3.50–3.52','3.54','3.55, 3.56','3.57, 3.58','3.59','3.62, 3.63',
       'Lấy mới','Lấy mới','Lấy mới','Lấy mới']
NOTES = [
'Ảnh chụp từ Chrome của bản MVC đang chạy; dữ liệu tổng hợp có nhãn TEST/DEMO. Không dùng hình dựng, không sửa số liệu trên ảnh.',
'Ngày chụp 12/12/2026. Đồng hồ nghiệp vụ thử nghiệm cố định ở 14/12/2026 (UTC+7) để xem kết quả đã lưu; không đổi đồng hồ máy tính.',
'Hình 3.11 dùng GPA-01 hiện hành, không dùng ảnh thuật toán cũ. Đợt215 có23 phân công bổ sung dự kiến,1 phân công cũ,3 hồ sơ chưa thể phân công.',
'Hình 3.5: không có yêu cầu đăng ký doanh nghiệp công khai trong DB tổng hợp. Giữ ảnh danh sách trống và hồ sơ đối tác đã xác minh, không tạo yêu cầu hoặc duyệt lại để chụp.',
'Hình 3.19–3.20: nguyện vọng/ghép đề tài cũ được bảo toàn, không phải bước bắt buộc sau FIXLAB-04. Bản xem trước hiện có0 nhóm ghép mới,1 nhóm giữ nguyên và1 nhóm chưa ghép.',
'Hình 3.25 đổi tên theo chính sách đã xác nhận: thực tập và đồ án công bố riêng. Không tổng hợp hai học phần theo tín chỉ, không đưa GV-08 vào báo cáo.',
'Điểm trên fixture: thực tập7,50 từ DN8,00/GVHD7,00 (50/50); đồ án7,90 từ GVHD8,00/DN7,00/hội đồng8,20. Trọng số đồ án30/20/50 chỉ là cấu hình kiểm thử đã được xác nhận, không khẳng định quy định nhà trường.',
]

def readable(text):
    # Caption typography only; original screenshot bytes are never modified.
    return re.sub(r'(chương|đợt|fixture|nhóm|tải|hiển thị|và|điểm|DN|GVHD|hội đồng|nhận|cuối|nghiệp|số|phiếu|viên|có|thiếu|trọng số)(?=\d)', r'\1 ', text).replace('mã 98f6b83','mã 98f6b83')

NOTES = [readable(n) for n in NOTES]

def key(i):
    m = re.fullmatch(r'3\.(\d+)([a-z]?)', i['Id'])
    assert m, i['Id']
    return int(m[1]), m[2]

items = sorted(json.loads((OUT/'danh_muc_anh.json').read_text('utf-8-sig')), key=key)
assert {i['Figure'] for i in items} == {f'3.{n}' for n in range(1,26)}
assert len({i['Id'] for i in items}) == len(items)
for i in items:
    i['Title'], i['Note'] = readable(i['Title']), readable(i['Note'])
    p = OUT/i['File']
    assert p.is_file() and hashlib.sha256(p.read_bytes()).hexdigest() == i['Sha256']
    with Image.open(p) as image:
        i['ImageWidth'], i['ImageHeight'] = image.size
(OUT/'danh_muc_anh.json').write_text(json.dumps(items,ensure_ascii=False,indent=2),'utf-8')

rows=[]
for n,title in enumerate(TITLES,1):
    selected=[i for i in items if i['Figure']==f'3.{n}']
    roles=', '.join(dict.fromkeys(i['Role'] for i in selected))
    panels=', '.join(i['Id'] for i in selected)
    rows.append([f'3.{n}', title, roles, panels, OLD[n-1]])
with (OUT/'danh_muc_anh.csv').open('w',encoding='utf-8-sig',newline='') as f:
    w=csv.writer(f); w.writerow(['Hình mới','Nội dung hiện hành','Vai trò','Các ảnh thành phần','Hình cũ']);w.writerows(rows)

# WordprocessingML: PNG bytes are embedded without recompression/resizing.
def para(text='',style=None,bold=False,center=False):
    props=(f'<w:pStyle w:val="{style}"/>' if style else '')+('<w:jc w:val="center"/>' if center else '')
    return '<w:p><w:pPr>'+props+'</w:pPr><w:r>'+('<w:rPr><w:b/></w:rPr>' if bold else '')+'<w:t xml:space="preserve">'+escape(text)+'</w:t></w:r></w:p>'
def pagebreak(): return '<w:p><w:r><w:br w:type="page"/></w:r></w:p>'
def table(data):
    body=[]
    for j,row in enumerate(data):
        cells=''.join('<w:tc><w:tcPr><w:tcW w:w="'+str(width)+'" w:type="dxa"/>'+('<w:shd w:fill="E4F4EF"/>' if j==0 else '')+'</w:tcPr>'+para(text,bold=j==0)+'</w:tc>' for text,width in zip(row,[650,5900,1350,2200,1500]))
        body.append('<w:tr>'+cells+'</w:tr>')
    return '<w:tbl><w:tblPr><w:tblW w:w="0" w:type="auto"/><w:tblBorders>'+''.join(f'<w:{side} w:val="single" w:sz="4" w:color="D7E2E6"/>' for side in ['top','left','bottom','right','insideH','insideV'])+'</w:tblBorders></w:tblPr>'+''.join(body)+'</w:tbl>'

body=[para('BỘ HÌNH CHƯƠNG 3', 'Title'),para('Xây dựng website quản lý thực tập và khóa luận tốt nghiệp','Heading1'),para('Ảnh thực tế từ bản demo hiện hành · 12/12/2026'),para(f'25 số hình · {len(items)} ảnh PNG gốc · nguồn mã 98f6b83',bold=True),para('Cách sử dụng','Heading1'),para('Mở tệp Word để sao chép hình và chú thích vào báo cáo; mở PDF để xem nhanh. Thư mục PNG chứa ảnh nguyên bản độ phân giải 1800×1200px. Hình có nhiều vai trò được tách thành (a), (b), (c)… để giữ rõ nội dung.'),para('Lưu ý đối chiếu nghiệp vụ','Heading1')]
body += [para(n) for n in NOTES]
for start in [0,13]:
    body += [pagebreak(),para('DANH MỤC VÀ ĐỐI CHIẾU HÌNH','Heading1'),table([['Hình','Nội dung','Vai trò','Ảnh thành phần','Hình cũ']]+rows[start:start+13])]
relationships=['<Relationship Id="rIdStyles" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>','<Relationship Id="rIdFooter" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/footer" Target="footer1.xml"/>']
for idx,i in enumerate(items,1):
    caption=f"Hình {i['Id']}. {i['Title']}"
    # One landscape page per actual screenshot, fitted without cropping.
    cx=int(9.13*914400);cy=int(cx*i['ImageHeight']/i['ImageWidth'])
    if cy>int(6.1*914400):
        cy=int(6.1*914400);cx=int(cy*i['ImageWidth']/i['ImageHeight'])
    drawing=f'''<w:p><w:pPr><w:jc w:val="center"/></w:pPr><w:r><w:drawing><wp:inline distT="0" distB="0" distL="0" distR="0"><wp:extent cx="{cx}" cy="{cy}"/><wp:docPr id="{idx}" name="{escape(caption)}"/><a:graphic><a:graphicData uri="http://schemas.openxmlformats.org/drawingml/2006/picture"><pic:pic><pic:nvPicPr><pic:cNvPr id="0" name="{Path(i['File']).name}"/><pic:cNvPicPr/></pic:nvPicPr><pic:blipFill><a:blip r:embed="rIdImage{idx}"/><a:stretch><a:fillRect/></a:stretch></pic:blipFill><pic:spPr><a:xfrm><a:off x="0" y="0"/><a:ext cx="{cx}" cy="{cy}"/></a:xfrm><a:prstGeom prst="rect"><a:avLst/></a:prstGeom></pic:spPr></pic:pic></a:graphicData></a:graphic></wp:inline></w:drawing></w:r></w:p>'''
    body += [pagebreak(),drawing,para(caption,'Caption',center=True),para(f"Vai trò: {i['Role']} · Nguồn: bản MVC đang chạy · Ảnh gốc: {Path(i['File']).name}", 'Meta',center=True)]
    if i['Note']:body.append(para(i['Note'],'Meta'))
    relationships.append(f'<Relationship Id="rIdImage{idx}" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/image" Target="media/image{idx}.png"/>')
body.append('<w:sectPr><w:footerReference w:type="default" r:id="rIdFooter"/><w:pgSz w:w="16838" w:h="11906" w:orient="landscape"/><w:pgMar w:top="650" w:right="850" w:bottom="650" w:left="850" w:header="250" w:footer="250"/></w:sectPr>')
ns='xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships" xmlns:wp="http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing" xmlns:a="http://schemas.openxmlformats.org/drawingml/2006/main" xmlns:pic="http://schemas.openxmlformats.org/drawingml/2006/picture"'
document='<?xml version="1.0" encoding="utf-8"?><w:document '+ns+'><w:body>'+''.join(body)+'</w:body></w:document>'
styles='''<w:styles xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:docDefaults><w:rPrDefault><w:rPr><w:rFonts w:ascii="Times New Roman" w:hAnsi="Times New Roman" w:eastAsia="Times New Roman"/><w:sz w:val="24"/><w:lang w:val="vi-VN"/></w:rPr></w:rPrDefault><w:pPrDefault><w:pPr><w:spacing w:after="70" w:line="260" w:lineRule="auto"/></w:pPr></w:pPrDefault></w:docDefaults><w:style w:type="paragraph" w:styleId="Title"><w:name w:val="Title"/><w:rPr><w:b/><w:color w:val="0A2640"/><w:sz w:val="40"/></w:rPr></w:style><w:style w:type="paragraph" w:styleId="Heading1"><w:name w:val="heading 1"/><w:pPr><w:keepNext/><w:spacing w:before="130" w:after="100"/></w:pPr><w:rPr><w:b/><w:color w:val="0A2640"/><w:sz w:val="30"/></w:rPr></w:style><w:style w:type="paragraph" w:styleId="Caption"><w:name w:val="caption"/><w:pPr><w:keepNext/></w:pPr><w:rPr><w:b/><w:sz w:val="24"/></w:rPr></w:style><w:style w:type="paragraph" w:styleId="Meta"><w:name w:val="Metadata"/><w:rPr><w:color w:val="445D70"/><w:sz w:val="20"/></w:rPr></w:style></w:styles>'''
content_types='<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Default Extension="png" ContentType="image/png"/>'+''.join(f'<Override PartName="/{part}" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.{typ}+xml"/>' for part,typ in [('word/document.xml','document.main'),('word/styles.xml','styles'),('word/footer1.xml','footer')])+'</Types>'
rels='<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">'
with zipfile.ZipFile(OUT/(DOC+'.docx'),'w',zipfile.ZIP_DEFLATED) as z:
    z.writestr('[Content_Types].xml',content_types)
    z.writestr('_rels/.rels',rels+'<Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/></Relationships>')
    z.writestr('word/document.xml',document)
    z.writestr('word/styles.xml',styles)
    z.writestr('word/_rels/document.xml.rels',rels+''.join(relationships)+'</Relationships>')
    z.writestr('word/footer1.xml','<w:ftr xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">'+para('Bộ hình báo cáo đồ án · 12/12/2026',style='Meta',center=True)+'</w:ftr>')
    for idx,i in enumerate(items,1):z.write(OUT/i['File'],f'word/media/image{idx}.png')
with zipfile.ZipFile(OUT/(DOC+'.docx')) as z:
    assert z.testzip() is None
    for n in z.namelist():
        if n.endswith(('.xml','.rels')):ET.fromstring(z.read(n))
    assert len([n for n in z.namelist() if n.startswith('word/media/')])==len(items)

# Same gallery prints to PDF with Chrome. No fabricated app UI or bitmap edits.
h=html.escape
parts=['<!doctype html><html lang="vi"><meta charset="utf-8"><title>Bộ hình chương 3</title><style>@page{size:A4 landscape;margin:10mm 12mm}*{box-sizing:border-box}body{margin:0;font:12pt/1.3 "Times New Roman",serif;color:#16334b}.page{break-after:page;page-break-after:always;min-height:180mm}.page:last-child{break-after:auto}h1{font-size:24pt;color:#0a2640;margin:8mm 0}h2{font-size:16pt;margin:4mm 0}p{margin:3mm 0}li{margin:2.5mm 0}table{border-collapse:collapse;width:100%;font-size:11pt}td,th{border:1px solid #d8e4e8;padding:2mm 2.5mm;vertical-align:top}th{background:#e7f5f0;text-align:left}.figure{text-align:center}.figure img{width:231mm;height:154mm;object-fit:contain;display:block;margin:0 auto}.caption{font-size:12pt;font-weight:bold;margin-top:2mm}.meta{font-size:10pt;color:#445d70}.note{font-size:10pt;text-align:left;max-width:250mm;margin:2mm auto}</style>']
parts += ['<section class="page"><h1>BỘ HÌNH CHƯƠNG 3</h1><h2>Xây dựng website quản lý thực tập và khóa luận tốt nghiệp</h2><p>Ảnh thực tế từ bản demo hiện hành · 12/12/2026</p>',f'<p><b>25 số hình · {len(items)} ảnh PNG gốc · nguồn mã 98f6b83</b></p>','<h2>Cách sử dụng</h2><p>Dùng Word để sao chép ảnh và chú thích vào báo cáo. PDF để xem nhanh; PNG để chèn ảnh gốc. Các chữ(a), (b), (c)… tách màn hình theo vai trò.</p><h2>Lưu ý đối chiếu nghiệp vụ</h2><ul>']
parts += ['<li>'+h(n)+'</li>' for n in NOTES]
parts += ['</ul></section>']
for start in [0,13]:
    parts += ['<section class="page"><h2>Danh mục và đối chiếu hình</h2><table><tr>'+''.join('<th>'+h(c)+'</th>' for c in ['Hình','Nội dung hiện hành','Vai trò','Ảnh thành phần','Hình cũ'])+'</tr>']
    parts += ['<tr>'+''.join('<td>'+h(v)+'</td>' for v in row)+'</tr>' for row in rows[start:start+13]]
    parts += ['</table></section>']
for i in items:
    parts += ['<section class="page figure"><img src="'+h(i['File'])+'" alt="'+h(i['Title'])+'"><p class="caption">'+h(f"Hình {i['Id']}. {i['Title']}")+'</p><p class="meta">'+h(f"Vai trò: {i['Role']} · Ảnh gốc: {Path(i['File']).name}")+'</p>']
    if i['Note']:parts += ['<p class="note">'+h(i['Note'])+'</p>']
    parts += ['</section>']
parts += ['</html>']
(OUT/(DOC+'.html')).write_text(''.join(parts),'utf-8')

guide='''BỘ HÌNH BÁO CÁO ĐỒ ÁN — CHƯƠNG 3 — 12/12/2026

1. Mở Hinh_chuong_3_bao_cao.docx để lấy hình và chú thích vào báo cáo.
2. PDF là bản xem nhanh cùng nội dung; PNG là ảnh gốc, không chỉnh số liệu.
3. danh_muc_anh.csv ánh xạ25 số hình mới, các ảnh thành phần và số hình cũ.
4. danh_muc_anh.json lưu đường dẫn nguồn, thời điểm chụp và SHA256 từng ảnh.
5. Các giới hạn/trạng thái trống và khác biệt chính sách được ghi ở đầu Word/PDF.

MỞ LẠI WEBSITE TRÊN MÁY NÀY
Mở PowerShell tại F:\\DO_AN_TOT_NGHIEP\\source\\DoAnTotNghiep:
  .\\scripts\\start-report-figures.ps1
Sau khi thấy REPORT-FIGURES, truy cập:
  http://localhost:5127/Account/Login
Tài khoản có sẵn, chỉ đọc trên máy, ngoài Git:
  F:\\DO_AN_TOT_NGHIEP\\.qa\\fixlab10\\logins.json
Chọn các vai trò Admin, Student, Lecturer, Employer.
Tài khoản giảng viên xác nhận hội đồng662 là ThesisLecturer tại:
  F:\\DO_AN_TOT_NGHIEP\\.qa\\fixlab08\\logins.json
Không gửi các tệp tài khoản/mật khẩu vào báo cáo hoặc ZIP chia sẻ.

Phiên5127 chỉ xem, tìm/lọc, xuất dữ liệu và tạo3 loại xem trước tạm;
không lưu/chốt/xóa, không thay main5107. Xem trước tạm hết hiệu lực sau
restart; đăng nhập rồi tạo lại từ màn hình chức năng, không dùng URL token cũ.
Host tái sử dụng binary Release đã build, có kiểm hash nguồn/binary;
nếu nguồn thay đổi script dừng để yêu cầu build/receipt đúng phiên bản.
Guard: RAM trống tối thiểu1,8GiB; C/F tối thiểu21GiB;5127 phải trống.
Không đóng ứng dụng khác hoặc hạ guard. Không bật main hoặc mở5117.
Dừng đúng phiên chụp:
  .\\scripts\\stop-report-figures.ps1

ĐƯỜNG DẪN ĐÃ CHỤP (đăng nhập đúng vai trò)
Admin: /Admin/Supervision?module=Internship&roundId=211 (kết quả100SV/12GV)
       /Admin/Supervision?module=Internship&roundId=215 (tạo xem trước GPA-01)
       /Admin/InternshipAllocation?workflow=Preferences&roundId=216
       /Admin/ThesisAgreement?roundId=113
       /Admin/Defense/Group/93
       /Admin/InternshipGrading?roundId=218&search=D261202SV023
       /Admin/ThesisDefense/Grading?roundId=113&search=D261202SV023
Student: /Student/Progress/Internship/357
         /Student/ThesisAgreement?roundId=113
         /Student/Results
Lecturer: /Lecturer/Evaluations/Details/45
          /Lecturer/Thesis/Reports/93
Employer: /Employer/Evaluations/Details/44
          /Employer/Internships/Placement/357
Chi tiết đầy đủ theo từng ảnh có trong danh_muc_anh.json.

'''+'LƯU Ý NGHIỆP VỤ\n'+'\n'.join('- '+n for n in NOTES)+'\n'
receipts=sorted(QA.glob('preservation-*.json'),key=lambda p:p.stat().st_mtime)
if receipts:
    sessions=[json.loads(p.read_text('utf-8-sig')) for p in receipts]
    assert all(r['AllDataAndPrivateFilesUnchanged'] and r['Stopped'] for r in sessions)
    proof={'AllSessionsPreserved':True,'Sessions':sessions}
    schema=QA/'schema-data-readonly.json'
    if schema.exists():proof['SchemaAndOfficialData']=json.loads(schema.read_text('utf-8-sig'))
    (OUT/'kiem_tra_bao_toan.json').write_text(json.dumps(proof,ensure_ascii=False,indent=2),'utf-8')
    guide+='\nBẢO TOÀN: SQL main/shared và toàn bộ tệp nghiệp vụ/keys đối chiếu trước/sau khớp. Host tác vụ đã dừng theo yêu cầu. Xem kiem_tra_bao_toan.json.\n'
(OUT/'HUONG_DAN.txt').write_text(readable(guide),'utf-8-sig')
print(json.dumps({'Figures':25,'Images':len(items),'Word':str(OUT/(DOC+'.docx')),'Html':str(OUT/(DOC+'.html'))},ensure_ascii=False))
