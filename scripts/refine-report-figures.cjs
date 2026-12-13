// Reframe selected live pages; never hide, replace or fabricate UI/data.
const fs=require('fs'),path=require('path'),assert=require('assert/strict'),crypto=require('crypto'),{chromium}=require('playwright');
const repo=path.resolve(__dirname,'..'),ws=path.resolve(repo,'../..'),out=path.join(ws,'Ban_giao_hinh_bao_cao_20261212'),qa=path.join(repo,'.qa/test-results/report-figures-20261212'),base='http://localhost:5127',mp=path.join(out,'danh_muc_anh.json');
const all=JSON.parse(fs.readFileSync(mp,'utf8')),accounts=JSON.parse(fs.readFileSync(path.join(ws,'.qa/fixlab10/logins.json'),'utf8').replace(/^\uFEFF/,''));
(async()=>{const b=await chromium.launch({channel:'chrome',headless:true,args:['--disable-gpu','--renderer-process-limit=2']});const errors=[];try{
const p=await b.newPage({viewport:{width:1440,height:960},deviceScaleFactor:1.25});p.on('pageerror',e=>errors.push(e.message));
async function login(role){await p.context().clearCookies();const a=accounts.find(x=>x.Role===role);await p.goto(base+'/Account/Login');await p.locator('[name=Email]').fill(a.Email);await p.locator('[name=Password]').fill(a.Password);await Promise.all([p.waitForURL(u=>!u.pathname.includes('/Account/Login')),p.getByRole('button',{name:'Đăng nhập',exact:true}).click()]);}
async function capture(id,reference,selector,title,note,url){const original=all.find(x=>x.Id===reference);assert(original);const r=await p.goto(url||original.Url);assert.equal(r.status(),200);await p.evaluate(()=>document.fonts.ready);await p.waitForFunction(()=>!document.getElementById('nprogress'));const l=p.locator(selector).first();assert(await l.count());await l.evaluate(el=>el.scrollIntoView({block:'start'}));await p.evaluate(()=>scrollBy(0,-65));const file='PNG/Hinh_'+id.replaceAll('.','_')+'.png';await p.screenshot({path:path.join(out,file)});const row={...original,Id:id,Figure:'3.'+id.split('.')[1].replace(/[a-z]$/,''),Title:title||original.Title,File:file,Url:p.url(),CapturedAt:new Date().toISOString(),Note:note||original.Note,Sha256:crypto.createHash('sha256').update(fs.readFileSync(path.join(out,file))).digest('hex')};const i=all.findIndex(x=>x.Id===id);if(i<0)all.push(row);else all[i]=row;fs.writeFileSync(mp,JSON.stringify(all,null,2));console.log('REFRAMED '+id);}
if(!process.argv.includes('--lecturer-only')){
await login('Admin');
await capture('3.11b','3.11a','.supervision-count-chart','Biểu đồ số lượng sinh viên, định mức và số chỗ còn lại','Cùng phương án GPA-01 đợt215: 23 bổ sung và 1 phân công cũ, mỗi giảng viên có tải12/14; không chốt dữ liệu.');
await capture('3.11c','3.11a','.supervision-gpa-chart','Biểu đồ so sánh GPA trung bình giữa các giảng viên','Cùng phương án GPA-01 đợt215; hai giảng viên có12 sinh viên với GPA trung bình hiển thị2,62 và2,63; số hiển thị được làm tròn.');
await capture('3.11d','3.11a','.supervision-roster-heading','Thống kê tải, GPA và danh sách sinh viên của từng giảng viên','Thẻ giảng viên lấy cùng dữ liệu xem trước; không phải kết quả chính thức.');
await capture('3.8c','3.8b','table','Chi tiết kiểm tra Excel: học vụ và chống tiếp nhận trùng','Ba mã sinh viên có thật trong fixture218, trong đó hai đủ GPA và một thiếu GPA; hệ thống không tiếp nhận lại các đăng ký cũ.');
await capture('3.24c','3.24c','table',null,'Ba điểm8,00/7,00/8,20; chính sách thử nghiệm đã xác nhận30/20/50, điểm cuối7,90.',base+'/Admin/ThesisDefense/Grading?roundId=113&search=D261202SV023');
await capture('3.25b','3.25b','table',null,'Công bố riêng học phần đồ án, không cộng với thực tập hoặc tính GPA tốt nghiệp.',base+'/Admin/ThesisDefense/Grading?roundId=113&search=D261202SV023');
await capture('3.25a','3.25a','table',null,'Hai điểm doanh nghiệp8,00 và GVHD7,00; trọng số50/50, điểm thực tập7,50 đã được công bố.',base+'/Admin/InternshipGrading?roundId=218&search=D261202SV023');
}
await login('Lecturer');
await capture('3.17b','3.17','[data-appraisal]','Trạng thái thẩm định nội dung thực tập đã lưu','Không thu hồi hoặc chấm lại kết quả để chụp ảnh.',base+'/Lecturer/Progress/Internship/357');
assert.deepEqual(errors,[]);const receipt=JSON.parse(fs.readFileSync(path.join(qa,'capture-receipt.json'),'utf8'));receipt.Images=all.length;receipt.Reframed=true;receipt.Errors=errors;fs.writeFileSync(path.join(qa,'capture-receipt.json'),JSON.stringify(receipt,null,2));
}finally{await b.close()}})().catch(e=>{console.error(e.stack);process.exitCode=1});
