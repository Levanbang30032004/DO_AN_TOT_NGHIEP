const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),crypto=require('node:crypto'),{chromium}=require('playwright');
const repo=path.resolve(__dirname,'..'),workspace=path.resolve(repo,'../..'),out=path.join(workspace,'Ban_giao_hinh_bao_cao_20261212'),qa=path.join(repo,'.qa/test-results/report-figures-20261212'),base='http://localhost:5127';
fs.mkdirSync(path.join(out,'PNG'),{recursive:true});
const logins=JSON.parse(fs.readFileSync(path.join(workspace,'.qa/fixlab10/logins.json'),'utf8').replace(/^\uFEFF/,''));
const extra=JSON.parse(fs.readFileSync(path.join(workspace,'.qa/fixlab08/logins.json'),'utf8').replace(/^\uFEFF/,''));
const manifestPath=path.join(out,'danh_muc_anh.json'),items=fs.existsSync(manifestPath)?JSON.parse(fs.readFileSync(manifestPath,'utf8')):[],errors=[];
function save(){fs.writeFileSync(manifestPath,JSON.stringify(items,null,2));}
function has(id){return items.some(i=>i.Id===id)&&fs.existsSync(path.join(out,items.find(i=>i.Id===id).File));}
async function open(page,url){const r=await page.goto(url.startsWith('file:')?url:base+url,{waitUntil:'domcontentloaded'});if(r)assert.equal(r.status(),200,url);await page.waitForLoadState('load');await page.evaluate(()=>document.fonts.ready);await page.waitForFunction(()=>!document.getElementById('nprogress'));return page;}
async function snap(page,id,title,role,options={}){
 if(has(id))return;
 if(options.scroll){const l=page.locator(options.scroll).first();assert(await l.count(),id+' missing section '+options.scroll);await l.scrollIntoViewIfNeeded();await page.evaluate(()=>scrollBy(0,-85));}
 const file='PNG/Hinh_'+id.replaceAll('.','_')+'.png';
 if(options.element){const l=page.locator(options.element).first();assert(await l.count(),id+' missing panel');await l.screenshot({path:path.join(out,file)});}else await page.screenshot({path:path.join(out,file),fullPage:false});
 const content=await page.locator('body').innerText();assert.doesNotMatch(content,/An unhandled exception|System\.InvalidOperationException|Đã xảy ra lỗi máy chủ/);
 items.push({Id:id,Figure:'3.'+id.split('.')[1].replace(/[a-z]$/,''),Title:title,Role:role,File:file,Url:page.url().replace(/localhost:5127/,'localhost:5127'),CapturedAt:new Date().toISOString(),Width:1440,ViewportHeight:960,DeviceScale:1.25,Note:options.note||'',Sha256:crypto.createHash('sha256').update(fs.readFileSync(path.join(out,file))).digest('hex')});save();console.log('CAPTURE '+id+' '+title);
}
async function login(page,role){let a=logins.find(a=>a.Role===role);if(role==='CouncilLecturer')a=extra.find(a=>a.Role==='ThesisLecturer');assert(a,'Existing credential '+role);await open(page,'/Account/Login');await page.locator('[name=Email]').fill(a.Email);await page.locator('[name=Password]').fill(a.Password);await Promise.all([page.waitForURL(u=>!u.pathname.startsWith('/Account/Login'),{waitUntil:'domcontentloaded'}),page.getByRole('button',{name:'Đăng nhập',exact:true}).click()]);}
async function postForm(page,form){await Promise.all([page.waitForNavigation({waitUntil:'domcontentloaded'}),form.locator('button[type=submit],button:not([type])').first().click()]);await page.waitForLoadState('load');await page.waitForFunction(()=>!document.getElementById('nprogress'));}
async function at(page,id,title,role,url,options={}){if(has(id))return;await open(page,url);await snap(page,id,title,role,options);}
(async()=>{let browser;try{
 browser=await chromium.launch({channel:'chrome',headless:true,args:['--disable-gpu','--renderer-process-limit=2']});
 const status=await (await fetch(base+'/_acceptance/status')).json();assert.equal(status.stage,'REPORT-FIGURES');assert(status.readOnly);
 const before=await browser.newContext({viewport:{width:1440,height:960},deviceScaleFactor:1.25}),publicPage=await before.newPage();publicPage.on('pageerror',e=>errors.push(e.message));
 await at(publicPage,'3.2','Giao diện trang chủ website','Công khai','/');await at(publicPage,'3.3','Giao diện đăng nhập','Công khai','/Account/Login');
 const buildLog=fs.readFileSync(path.join(qa,'build.log'),'utf8').replace(/^\uFEFF/,'');assert(buildLog.includes('Build succeeded.')&&buildLog.includes('0 Error(s)'));
 const esc=s=>s.replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;');
 const command='dotnet build tests/Gv03.Checks/Gv03.Checks.csproj -c Release --no-restore\n  --artifacts-path artifacts -m:1 -p:UseSharedCompilation=false\n\n'+buildLog+'\n.\\scripts\\start-report-figures.ps1\n'+JSON.stringify(status,null,2)+'\n\nGET http://localhost:5127/Account/Login → HTTP 200\n';
 const evidence=path.join(qa,'build-run.html');fs.writeFileSync(evidence,'<!doctype html><html lang="vi"><meta charset="utf-8"><title>Kết quả biên dịch và khởi chạy thực tế</title><style>body{margin:0;background:#0c2033;color:#deedf4;font:16px/1.35 Consolas,monospace;padding:38px}h1{font:600 28px Segoe UI;color:#72e4c3}pre{white-space:pre-wrap;overflow-wrap:anywhere}small{color:#9bb5c7;font:17px Segoe UI}</style><h1>Kết quả lệnh thực tế · bản Release</h1><small>Biên nhận console được trình bày từ build.log và phản hồi host đang chạy; dữ liệu tổng hợp, chỉ đọc.</small><pre>'+esc(command)+'</pre></html>');await at(publicPage,'3.1','Kết quả biên dịch Release và khởi chạy website','Môi trường triển khai',require('node:url').pathToFileURL(evidence).href,{note:'Nội dung lấy nguyên văn từ stdout build và JSON trạng thái host đang chạy; không phải giao diện mô phỏng nghiệp vụ.'});await before.close();
 for(const role of ['Admin','Student','Lecturer','Employer','CouncilLecturer']){
 const ctx=await browser.newContext({viewport:{width:1440,height:960},deviceScaleFactor:1.25,acceptDownloads:true}),page=await ctx.newPage();page.setDefaultTimeout(40000);page.on('pageerror',e=>errors.push(e.message));page.on('response',r=>{if(r.status()>=400&&/\.(css|js)(\?|$)/.test(r.url()))errors.push('static '+r.status()+' '+r.url());});
 try{await login(page,role);
 if(role==='Admin'){
 await at(page,'3.4','Quản lý danh sách tài khoản','Admin','/Admin/Accounts');
 await at(page,'3.5a','Danh sách hồ sơ doanh nghiệp được xét duyệt','Admin','/Admin/Registrations');
 if(!has('3.5b')){await open(page,'/Admin/Registrations');const link=page.locator('a[href*="/Registrations/Review"]').first();if(await link.count()){await open(page,await link.getAttribute('href'));await snap(page,'3.5b','Chi tiết kết quả xét duyệt hồ sơ doanh nghiệp','Admin');}else{await at(page,'3.5b','Hồ sơ doanh nghiệp và trạng thái xác minh đã lưu','Admin','/Admin/Partners/-6',{note:'DB tổng hợp hiện không có yêu cầu đăng ký doanh nghiệp qua cổng công khai; hình 3.5a thể hiện đúng trạng thái trống, hình 3.5b thể hiện hồ sơ đối tác đã xác minh. Không tạo hoặc duyệt hồ sơ mới để chụp.'});}}
 await at(page,'3.6','Quản lý danh sách lớp','Admin','/Admin/Catalogs?kind=Classes');
 await at(page,'3.7a','Quản lý các phiên bản chương trình đào tạo và tín chỉ','Admin','/Admin/Training?category=Programs');
 await at(page,'3.7b','Chi tiết chương trình và số tín chỉ hai học phần','Admin','/Admin/Training?category=Programs&search=S3288309af');
 if(!has('3.8a')||!has('3.8b')){
  await open(page,'/Admin/CourseEnrollments?module=Internship&roundId=218');await page.locator('[name=ScopeId]').selectOption('236');await page.locator('[name=SourceReference]').fill('Danh sách tổng hợp FIXLAB-10 đã được xác nhận; chỉ đối chiếu Excel để chụp báo cáo');
  const template=await ctx.request.get(base+'/Admin/CourseEnrollments/Template?module=Internship&roundId=218');assert.equal(template.status(),200);fs.writeFileSync(path.join(qa,'template.xlsx'),await template.body());
  // Real XLSX input is supplied by the preparation script, never a fake success response.
  await page.locator('input[type=file][name=File]').setInputFiles(path.join(qa,'danh-sach-doi-chieu.xlsx'));await snap(page,'3.8a','Tiếp nhận danh sách đăng ký học phần từ tệp Excel','Admin',{scroll:'.course-preparation-form'});
  const form=page.locator('.course-preparation-form');await postForm(page,form);assert.match(page.url(),/CourseEnrollments\/Preview\//);await snap(page,'3.8b','Kết quả đối chiếu tệp Excel trước xác nhận học phần','Admin',{note:'Các hồ sơ đã được tiếp nhận trước đây được nhận diện để chống trùng; không bấm xác nhận hoặc tiếp nhận lại.'});
 }
 await at(page,'3.9','Danh sách đăng ký học phần đã xác nhận','Admin','/Admin/CourseEnrollments/List?module=Internship&roundId=211');
 if(!has('3.10a')||!has('3.10b')){
  await open(page,'/Admin/Supervision?module=Internship&roundId=211');const quota=page.locator('details.x_panel').filter({hasText:'Định mức'}).first();await quota.locator('summary').click();await snap(page,'3.10a','Thiết lập định mức giảng viên theo từng học phần','Admin',{scroll:'details.x_panel[open]'});
  await snap(page,'3.10b','Lựa chọn sinh viên và giảng viên để phân công thủ công','Admin',{scroll:'form[enctype="multipart/form-data"]',note:'Màn hình thao tác thật; phiên chụp chặn thay định mức và xác nhận phân công.'});
 }
 if(!has('3.11a')||!has('3.11b')||!has('3.11c')){
  await open(page,'/Admin/Supervision?module=Internship&roundId=215');const form=page.locator('form.supervision-auto-form');await form.locator('[name=Reference]').fill('Nguồn tổng hợp sẵn có của FIXLAB; chụp thuật toán GPA-01 hiện hành');await form.locator('[name=Reason]').fill('Xem trước cân bằng số lượng và GPA, không chốt hoặc thay dữ liệu');await postForm(page,form);assert.match(page.url(),/Supervision\/Review\//);assert.match(await page.locator('main').innerText(),/GPA-01/);await snap(page,'3.11a','Phương án phân công tự động GPA-01: xem trước, chưa chính thức','Admin');await snap(page,'3.11b','Biểu đồ số lượng, tải hiện tại và định mức của phương án GPA-01','Admin',{scroll:'.supervision-count-chart'});await snap(page,'3.11c','Biểu đồ GPA trung bình và độ chênh lệch giữa giảng viên','Admin',{scroll:'.supervision-gpa-chart'});
 }
 await at(page,'3.12','Danh sách phân công giảng viên chính thức','Admin','/Admin/Supervision?module=Internship&roundId=211&filter=Official',{scroll:'.supervision-filters'});
 await at(page,'3.13a','Quản lý các đợt thực tập','Admin','/Admin/InternshipRounds?search=FIXLAB');await at(page,'3.13b','Danh sách doanh nghiệp đối tác','Admin','/Admin/Partners');await at(page,'3.13c','Quản lý vị trí thực tập theo đợt','Admin','/Admin/InternshipRounds/Positions?roundId=217');
 if(!has('3.15')){
  await open(page,'/Admin/InternshipAllocation?workflow=Preferences&roundId=216');const form=page.locator('form[action$="/InternshipAllocation/Preview"]');await form.locator('[name=Reference]').fill('Nguyện vọng tổng hợp đã lưu; chỉ xem trước để chụp báo cáo');await form.locator('[name=Reason]').fill('Kiểm phương án từ dữ liệu hiện tại, giữ nguyên các phân bổ đã chốt');await postForm(page,form);assert.match(page.url(),/InternshipAllocation\/Review\//);await snap(page,'3.15','Xem trước phân bổ tự động theo từng lượt nguyện vọng','Admin',{note:'Quy tắc hiện hành: NV1–NVn, GPA giảm dần, mã sinh viên và ID; giữ nguyên kết quả đã chốt của đợt216, không phân bổ lại người bị từ chối.'});
 }
 await at(page,'3.18a','Quản lý đợt khóa luận tốt nghiệp','Admin','/Admin/ThesisRounds?search=FIXLAB');await at(page,'3.18b','Xét duyệt đề tài gắn với giảng viên đã phân công','Admin','/Admin/ThesisAgreement?roundId=113');await at(page,'3.18c','Nội dung đề tài khóa luận đã được chốt','Admin','/Admin/ThesisAgreement/Group/93');
 await at(page,'3.20','Xem trước đối chiếu kết quả ghép đề tài tự động','Admin','/Admin/ThesisWorkflow/Matching/113',{note:'Luồng ghép nguyện vọng cũ được giữ để đối chiếu lịch sử. Nhóm đã có đề tài được giữ nguyên; không tạo lại nguyện vọng hoặc thay GVHD để minh họa.'});
 await at(page,'3.23a','Quản lý thành phần hội đồng bảo vệ','Admin','/Admin/ThesisDefense?roundId=113');await at(page,'3.23b','Lịch bảo vệ khóa luận đã công bố','Admin','/Admin/Defense/Group/93');
 await at(page,'3.24c','Ba thành phần đánh giá khóa luận và điểm đã công bố','Admin','/Admin/ThesisDefense/Grading?roundId=113',{scroll:'table'});
 await at(page,'3.25a','Chính sách 50/50 và công bố kết quả thực tập','Admin','/Admin/InternshipGrading?roundId=218',{scroll:'table'});
 await at(page,'3.25b','Chính sách ba thành phần và công bố kết quả đồ án','Admin','/Admin/ThesisDefense/Grading?roundId=113',{scroll:'table',note:'Đồ án và thực tập công bố độc lập; không tổng hợp theo tín chỉ hoặc tính GPA tốt nghiệp.'});
 }else if(role==='Student'){
 await at(page,'3.14a','Sinh viên xem hồ sơ ứng tuyển và kết quả tiếp nhận','Student','/Student/Internships/Applications?roundId=217');
 await at(page,'3.16a','Sinh viên quản lý nhật ký và báo cáo thực tập','Student','/Student/Progress/Internship/357');
 await at(page,'3.19a','Thông tin nhóm khóa luận và thành viên','Student','/Student/ThesisGroups?roundId=113');await at(page,'3.19b','Đề tài thống nhất sau phân công giảng viên hướng dẫn','Student','/Student/ThesisAgreement?roundId=113',{note:'Quy trình FIXLAB-04: GVHD ghi nhận nội dung đã trao đổi, Admin duyệt/chốt; sinh viên không bắt buộc đăng ký lại nguyện vọng cũ.'});
 await at(page,'3.19c','Đăng ký nguyện vọng đề tài: màn hình lịch sử được bảo toàn','Student','/Student/Thesis/Preferences/93',{note:'Màn hình nguyện vọng cũ chỉ đọc vì nhóm đã hoàn tất luồng thống nhất đề tài mới; không minh họa đây là bước bắt buộc hiện hành.'});
 await at(page,'3.25c','Sinh viên xem kết quả công bố riêng từng học phần','Student','/Student/Results');
 }else if(role==='Lecturer'){
 await at(page,'3.17','Giảng viên theo dõi và thẩm định kết quả thực tập','Lecturer','/Lecturer/Progress/Internship/357');await at(page,'3.21a','Giảng viên theo dõi báo cáo tiến độ khóa luận','Lecturer','/Lecturer/Thesis/Reports/93');await at(page,'3.21b','Thẩm định nội dung và điều kiện bảo vệ khóa luận','Lecturer','/Lecturer/Progress/Thesis/93',{scroll:'[data-appraisal]'});
 await at(page,'3.22a','Phiếu đánh giá thực tập của giảng viên hướng dẫn','Lecturer','/Lecturer/Evaluations/Details/45');await at(page,'3.24a','Phiếu đánh giá khóa luận theo từng sinh viên','Lecturer','/Lecturer/Evaluations/Details/46');
 }else if(role==='Employer'){
 await at(page,'3.14b','Doanh nghiệp xem hồ sơ và kết quả xác nhận tiếp nhận','Employer','/Employer/Internships/Applications?roundId=217');await at(page,'3.16b','Doanh nghiệp theo dõi nhật ký và phản hồi báo cáo','Employer','/Employer/Internships/Placement/357');await at(page,'3.22b','Phiếu đánh giá thực tập của doanh nghiệp','Employer','/Employer/Evaluations/Details/44');
 }else{
 await at(page,'3.24b','Thành viên có thẩm quyền xác nhận điểm hội đồng theo biên bản','Lecturer','/Lecturer/Defense/CouncilResult/93/705',{note:'Điểm hội đồng8,2 được xác nhận theo biên bản; không tự lấy trung bình hai phiếu7 và9.'});
 }
 }finally{await ctx.close();}
 }
 assert.deepEqual(errors,[]);const expected=Array.from({length:25},(_,i)=>'3.'+(i+1));assert(expected.every(n=>items.some(i=>i.Figure===n)),'Missing figure number');
 fs.writeFileSync(path.join(qa,'capture-receipt.json'),JSON.stringify({Figures:25,Images:items.length,Chrome:'Google Chrome',Source:'Live MVC screenshots and actual build stdout',Errors:errors,DatabaseWrites:0,MainActivated:false,CheckedAt:new Date().toISOString()},null,2));console.log('ALL25 FIGURES CAPTURED: '+items.length+' images');
}catch(e){fs.writeFileSync(path.join(qa,'capture-failure.json'),JSON.stringify({Error:e.stack,Captured:items.map(i=>i.Id),Errors:errors},null,2));console.error(e.stack);process.exitCode=1;}finally{save();if(browser)await browser.close();}})();
