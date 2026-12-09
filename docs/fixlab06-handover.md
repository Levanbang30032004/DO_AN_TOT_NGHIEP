# FIXLAB-06 — phân bổ thực tập theo nguyện vọng

Triển khai từ `a9da3da8c6c843dc414757502d9efb2cfdc166c0`, cập nhật ngày
09/12/2026 (UTC+7). Đã thao tác thật từ Chrome đến SQL trên
`DO_AN_STAGE1_TEST_STAGE3_20261128`. Kiểm phần còn thiếu tại commit
`709d96dc74fc7459e1bacac5f9d88ba9f245c287` đã hoàn tất, dùng đúng29 hash
source/binary và fixture216 hiện có, không build hoặc sửa thuật toán/giao diện.
**Chờ chủ dự án nghiệm thu; chưa bật main,
chưa chuyển FIXLAB-07.** FIXLAB-02 R2 giữ trạng thái đã nghiệm thu; FIXLAB-03,
04 và 05 R2 giữ kết quả kỹ thuật, chưa tự đánh dấu nghiệm thu.

## Nghiệp vụ đã triển khai

- Admin đọc trực tiếp học phần và kho nguyện vọng FIXLAB-05 R2; không phải
  xuất rồi nhập JSON. Có nguồn sinh viên, học vụ/GVHD, trạng thái và lý do,
  danh sách nguyện vọng thu gọn, chỉ tiêu dùng chung, preview, điều chỉnh,
  chốt, theo dõi tiếp nhận và Excel.
- Preview phân biệt rõ với SQL chính thức và việc doanh nghiệp tiếp nhận.
  Có tìm kiếm, lọc trạng thái/doanh nghiệp/nguyện vọng đạt, phân trang20 dòng,
  thống kê và biểu diễn mức đáp ứng theo các thứ tự thực tế, kể cả NV4 trở đi.
  Điều chỉnh chưa áp dụng giữ trong sessionStorage theo token khi đổi trang
  hoặc tìm kiếm; nút chốt khóa đến khi toàn bộ thay đổi được service kiểm lại.
- Chốt ghi `InternshipPlacements` nguồn School, trạng thái PendingApproval,
  EmployerDecision Pending, đúng CourseEnrollmentId và GVHD đã phân công.
  Chưa tạo hồ sơ ứng tuyển; không đổi kết quả GVHD. Thông báo chỉ gửi sau chốt.
- Employer dùng màn hình tiếp nhận hiện có, chỉ xem và xử lý công ty của mình;
  đồng ý có thông tin người hướng dẫn cơ sở, từ chối bắt buộc có lý do. Từ chối
  chuyển Dropped và giải phóng chỗ; sinh viên đó không tự được xét lại ở một
  lượt phân bổ nguyện vọng tiếp theo. Admin đối chiếu riêng theo quyền hiện có.
- Student xem kết quả đã chốt, doanh nghiệp/vị trí, GVHD, trạng thái tiếp nhận,
  lý do được phép và bước tiếp theo. Không thấy preview Admin. Sau tiếp nhận
  mở tiếp nhật ký/báo cáo hiện có. Thiếu GPA/GVHD hoặc chưa đăng ký được thông
  báo theo dữ liệu thực tế, không tạo kết quả giả.

## Thuật toán và lịch đã được phê duyệt

Chủ dự án đã chọn **từng lượt NV1 → NVn**, trong mỗi vị trí đang tranh chỗ
ưu tiên **GPA giảm dần → mã sinh viên so sánh Ordinal → StudentId tăng dần**.
Mã chính sách: `FIXLAB06-NV-GPA-CODE-v1`. Không dùng Random hoặc điểm khớp
kỹ năng tự khai. Thuật toán Auto cũ và GPA-01 không được viết lại.

1. Đọc CourseEnrollments của đợt và phiên bản nguyện vọng đã lưu. Kiểm tài
   khoản/học phần/phạm vi/GPA2.0–4.0/GVHD. Loại khỏi tập xét những người đã có
   bố trí còn hiệu lực, đã bị doanh nghiệp từ chối hoặc chưa đủ nguồn.
2. Kiểm từng lựa chọn: đúng đợt/ngành, phiên bản vị trí, doanh nghiệp được
   duyệt/hoạt động, Employer hoạt động, vị trí Approved và AllocationEnabled.
   Nguồn đổi được ghi lý do, giữ nguyên nguyện vọng gốc.
3. Khởi tạo tải bằng `InternshipCapacity.Seats`: mọi placement chưa Dropped,
   gồm cả chỗ đang chờ tiếp nhận và các nguồn phân bổ hiện có.
4. Với mỗi thứ tự từ nhỏ đến lớn, nhóm những người chưa được bố trí theo vị
   trí ở thứ tự đó. Sắp theo quy tắc GPA/mã/ID và nhận đến khi hết chỉ tiêu.
   Người đã nhận chỗ dừng; người chưa nhận tiếp tục thứ tự sau. Không có trần
   NV3/5/10 và không chuyển ra ngoài nguyện vọng hợp lệ.
5. Người còn lại có trạng thái hết chỉ tiêu hoặc lỗi nguồn cụ thể. Điều chỉnh
   chỉ cho chọn trong các nguyện vọng còn hợp lệ hoặc giữ lại chưa phân bổ;
   tính lại toàn bộ sức chứa trước khi chốt.

Cùng dữ liệu và chính sách cho cùng kết quả, không phụ thuộc thứ tự duyệt
đầu vào. Phương pháp ưu tiên từng lượt **không bảo đảm tối đa số người**.
Ví dụ X/Y mỗi nơi1 chỗ: A(GPA4) chọn X; B(3.5) chọn X rồi Y; C(3) chọn Y.
Theo lượt cho A→X, C→Y; theo từng sinh viên GPA cho A→X, B→Y. Đây là khác biệt
chính sách đã được chủ dự án xác nhận, không đổi sang cách thứ hai.

Đã duyệt phân bổ **sau hạn đăng ký của đợt**, khi Open/InProgress và chưa
quá ngày kết thúc thực tập. Deadline ứng tuyển của vị trí không chặn luồng
này. Các kiểm học vụ, ngành, doanh nghiệp và chỉ tiêu vẫn giữ nguyên.

## Nhất quán, quyền và lưu trữ

Preview dùng `InternshipAllocationStore` tạm hiện có, gắn Admin, đợt, chính
sách, fingerprint SQL/lịch sử nguyện vọng và hạn15 phút. Khởi động lại mất
preview; SQL đã chốt vẫn giữ. Review/export/adjust/confirm kiểm chủ sở hữu.
POST có antiforgery và kiểm vai trò/tài khoản tại service.

Thứ tự khóa: khóa đợt kho05 → transaction SQL Serializable → khóa sức chứa
hiện có → đọc từng lịch sử nguyện vọng. Cùng thứ tự khóa đợt với StudentSave;
không mở một giao thức hoặc kho phân bổ bền vững khác. Khi chốt đọc lại tất
cả nguồn, so fingerprint, kiểm lại chính phương án đã điều chỉnh và quota;
nguồn đổi/hết hạn/chốt lặp bị từ chối, không ghi một phần phương án.

SQL hiện không có cột riêng cho thứ tự đạt và phiên bản nguyện vọng. Phạm vi
khả thi giữ schema: preview/Excel có dữ liệu có cấu trúc; `AllocationReason`
ghi đúng chức năng một câu giải thích cho người đọc, ví dụ “Phân bổ theo NV5,
bản đăng ký2. …”. **Không nhét JSON, không đọc ngược câu này thành kho dữ liệu**,
không dùng AuditLogs/Notifications làm kho nguyện vọng. Audit chỉ ghi sự kiện
phân bổ hiện có, thông báo chỉ đưa người dùng đến kết quả SQL.

Chưa cung cấp báo cáo lịch sử thứ tự đạt dưới dạng cột SQL có cấu trúc. Nếu
cần chức năng đó phải quyết định riêng nơi lưu đúng mục đích; không tự thêm
cột/kho. Kho05, event, key ring, binding và kho03 giữ nguyên. Không sao chép
kho tổng hợp sang main.

## Dữ liệu và kết quả thực tế

Đợt tổng hợp **#216**,29 học phần,25 GVHD,3 thiếu GPA và1 chưa có GVHD.
22 người có nguyện vọng đã lưu;20 đủ nguồn xét,2 không còn vị trí hợp lệ,
2 chưa đăng ký,1 đã có bố trí cố định. Có6 vị trí cạnh tranh tại6 doanh nghiệp;
thêm ca vị trí ngừng phân bổ/doanh nghiệp tạm dừng riêng để kiểm nguồn.

Chuẩn bị ban đầu có28 học phần; SupervisionService Auto xét toàn bộ25 người
đủ điều kiện. Không xóa hay đảo phân công để tạo ca thiếu GVHD: bổ sung học
phần cho1 hồ sơ tổng hợp sẵn có sau bước phân công qua service hợp lệ, thành29.
`completed-fixture.json` và kiểm SQL là số thực tế; `prepared.json` lưu các
con số dự kiến của bước chuẩn bị trước khi phát hiện khác biệt này. Không
dùng những con số dự kiến28/24 để báo kết quả cuối.

Preview ban đầu7 người; ca đổi quota có kiểm phiên bản làm preview cũ bị chặn,
sau đối chiếu nguyện vọng preview mới8 người (40% trên20 đủ nguồn). Chrome
giữ điều chỉnh qua nhiều trang rồi hoãn1 người, chốt đúng7 (35%). Workbook
tải thật của phương án đã chốt:

| Thứ tự đạt | NV1 | NV2 | NV4 | NV5 | NV6 | Tổng |
|---|---:|---:|---:|---:|---:|---:|
| Số sinh viên | 2 | 1 | 1 | 2 | 1 | 7 |

Tỷ lệ NV1 là10% trên20 đủ nguồn. Người hoãn không được chốt, không tự bù
một người khác vào phương án Admin vừa điều chỉnh.

SQL sau thao tác có8 placements gồm1 cố định và7 mới. Trong7 mới:1 Accepted/
Active,1 Rejected/Dropped có lý do,5 Pending. Tổng còn hiệu lực7, gồm6 Pending
(có1 cố định). Không vượt quota, không tạo InternshipApplications và không
thay GVHD/GPA. Những con số này là checkpoint sau kiểm, giao diện lấy dữ liệu
thực tế và sẽ thay đổi nếu chủ dự án tiếp tục thao tác.

## Kiểm thử và bằng chứng

Artifacts cục bộ ở Git root `.qa/test-results/fixlab06`, ngoài Git:

| Phạm vi | Kết quả |
|---|---|
| Build cuối | 0 lỗi,0 cảnh báo, dùng artifacts chung |
| Thuật toán thuần | `unit.json`:11/11; thứ tự/GPA/mã/ID, đủ/thiếu chỗ, NV6, tính xác định, điều chỉnh sai |
| Service và nguồn | `native.json`:18/18; dữ liệu thật tổng hợp, quota dùng chung, stale nguyện vọng/quota, Excel NV5, lịch, hết hạn, preview không ghi SQL |
| Chrome chốt thật | `chrome-allocate-partial.json`:25 bước đạt trước khi locator kiểm thử bị trùng sau khi Employer đã đồng ý; không coi lượt dừng là suite hoàn chỉnh |
| Chrome tiếp tục | `chrome-complete.json`:19/19; không chốt lại, từ chối có lý do, Student, quyền, nhật ký, desktop và JS/CSS |
| SQL/worksheet/bảo toàn cuối | `sql-verified.json`:23/23; có chặn tự xét lại người bị từ chối, đọc nội dung workbook, hash toàn bộ nguồn cũ |
| Sau khởi động lại host | `chrome-restart.json`:27/27; Admin/Employer/Student, preview cũ404, preview mới không chốt, không tự phân bổ lại người bị từ chối, ba kích thước desktop, không lỗi JS/CSS |
| Menu/liên kết/quyền sau restart | `chrome-restart-links.json`:14/14; đi từ menu, chọn đợt, mở form nhật ký/PDF, chặn Student/Employer/khách truy cập ngoài quyền; chỉ GET và đăng nhập |
| SQL và tệp sau restart | `restart-sql-preservation.json`:SELECT xác nhận8 placements=7 mới+1 cũ,1 Accepted/1 Rejected/6 Pending,0 xung đột học phần/GVHD,0 Applications; main40/369/22/1 và318/3/Draft,15 hash tệp05 cũ khớp |

Kiểm Chrome thật dùng channel Chrome tại1440/1366/1024px. Không kiểm mobile
riêng hoặc chạy lại suite FIXLAB-02/03/04/05 không bị ảnh hưởng. Locator bị
trùng đã sửa để chọn đúng mã sinh viên; không sửa dữ liệu để né lỗi kiểm thử.

Lượt cuối dùng đúng `node tests/Gv03.Checks/fixlab06-browser.cjs restart`;
không chạy các phase allocate/complete đã lưu nghiệp vụ. Bổ sung kiểm hẹp
menu/quyền và SQL chỉ đọc bằng công cụ cục bộ trong thư mục artifacts06,
không sửa source ứng dụng hoặc binary. Hai lần chuẩn bị lệnh SQL bị dừng
do cấu hình công cụ sqlcmd/ODBC17 của máy; chuyển sang ADO.NET có sẵn trong
Windows PowerShell, không cài driver và không ghi SQL.

Sau restart nguồn có29 học phần,13 người còn đủ nguồn để xét. Preview mới
đề xuất2 người (NV1:1, NV3:1),15.4% trên13 đủ nguồn; đây chỉ là bộ nhớ tạm,
**không chốt hoặc ghi thêm placement**.7 phân bổ mới và1 ban đầu giữ nguyên.
Student đã tiếp nhận mở được cả trang theo dõi, form ghi nhật ký tuần và form
nộp báo cáo PDF (GET200); không nộp thêm nhật ký/báo cáo để lặp kiểm thử.

Menu Admin → Phân bổ thực tập → Theo nguyện vọng → chọn đợt216 hoạt động;
liên kết kết quả chính thức giữ đợt. Menu Student/Employer dẫn đúng màn hình.
Student bị chặn vào Admin và placement của người khác; Employer bị chặn
xem toàn bộ nguyện vọng hoặc placement công ty khác; khách phải đăng nhập.
Không có lỗi JavaScript hoặc tài nguyên CSS/script tải thất bại trên các trang kiểm.

- [Admin preview mới1440](../.qa/test-results/fixlab06/admin-preview-current-1440.png),
  [1366](../.qa/test-results/fixlab06/admin-preview-current-1366.png),
  [1024](../.qa/test-results/fixlab06/admin-preview-current-1024.png),
  [nguồn sau restart1440](../.qa/test-results/fixlab06/admin-source-restart-1440.png).
- [Employer đã tiếp nhận1440](../.qa/test-results/fixlab06/employer-accepted-restart-1440.png),
  [1366](../.qa/test-results/fixlab06/employer-accepted-restart-1366.png),
  [1024](../.qa/test-results/fixlab06/employer-accepted-restart-1024.png),
  [từ chối có lý do](../.qa/test-results/fixlab06/employer-rejected-restart-1440.png).
- [Student đã được tiếp nhận1440](../.qa/test-results/fixlab06/student-accepted-restart-1440.png),
  [1366](../.qa/test-results/fixlab06/student-accepted-restart-1366.png),
  [1024](../.qa/test-results/fixlab06/student-accepted-restart-1024.png).
- [Preview8 người trước chốt — bằng chứng lịch sử](../.qa/test-results/fixlab06/admin-preview-1440.png),
  [Employer chờ tiếp nhận trước đây](../.qa/test-results/fixlab06/employer-pending-1440.png).
- [Excel preview toàn bộ29 dòng](../.qa/test-results/fixlab06/chrome-preview-all.xlsx),
  [Excel lọc NV5](../.qa/test-results/fixlab06/chrome-preview-nv5.xlsx).
- [Excel kết quả chính thức lọc1 sinh viên Active](../.qa/test-results/fixlab06/official-accepted.xlsx),
  [biên nhận SQL](../.qa/test-results/fixlab06/sql-verified.json).

Excel preview dùng cùng bộ lọc danh sách, xuất toàn bộ trước phân trang.
`ThongKeToanPhuongAn` và `ChiTieuToanPhuongAn` luôn toàn phương án; sheet
`PhamVi` ghi rõ phạm vi và trạng thái dự kiến. Workbook NV5 có đúng2 sinh
viên; workbook toàn bộ29 dòng, gồm cả ca không đủ nguồn và bố trí đã có.

Main chỉ đọc: hash cả41 bảng khớp baseline, **40 bảng nghiệp vụ/369 cột/
22 trigger/1 sequence**,318 phân công thực tập#5,3 thiếu GPA chưa phân công
và khóa luận#2 Draft giữ nguyên. Toàn bộ bản ghi SQL trước FIXLAB-06 và mọi
event/keys/binding05 trước tác vụ khớp hash. Không migration/DDL, đổi mapping/
verifier, reset hoặc tạo database mới. Không stage, commit hoặc push.

Kiểm hash41 bảng/worksheet/native23/23 ở lượt trước được tái sử dụng, không
chạy lại. Lượt sau restart chỉ SELECT những chỉ số bảo toàn nêu ở bảng trên,
so lại15 hash event/keys/binding05; không ghi main hoặc sửa GPA/dữ liệu lịch sử.

## Mở website và nghiệm thu

Lượt cuối ban đầu bị chặn khi RAM còn0.56 GiB; sau khi chủ dự án giải phóng,
preflight đạt2.12 GiB, C103.55/F43.08 GiB và cả hai cổng trống mới mở host.
HostPID492 đã được dừng bằng script sau kiểm, đối chiếu manifest/command
line/cả hai cổng; `host-stopped.json` xác nhận bản ghi SQL có trước tác vụ
giữ nguyên, cổng5107/5127 đã giải phóng. Không giữ host nền khi chưa được
yêu cầu riêng. RAM sau dừng1.62 GiB; script tiếp tục kiểm guard khi mở lại,
không hạ ngưỡng hoặc tự đóng ứng dụng người dùng.

Từ Git root:

```powershell
Set-Location F:\DO_AN_TOT_NGHIEP\source\DoAnTotNghiep
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/start-fixlab06-trial.ps1
```

Script kiểm hash source/binary, RAM trống≥1.8 GiB, C/F mỗi ổ≥21 GiB và hai
cổng trống. Không thay phiên người dùng. 5127 chỉ cho ghi preview/điều chỉnh/
chốt và EmployerDecision thuộc đợt216;5107 chỉ đọc, nghiệp vụ mới tắt trên
main. Không mở đồng thời host05/06. Tài khoản sẵn có được xác minh, không reset,
trong tệp ACL riêng ngoài Git:
`F:\DO_AN_TOT_NGHIEP\.qa\fixlab06\logins.json`.

1. Đăng nhập Admin, menu **Phân bổ thực tập** → **Phân bổ theo nguyện vọng**;
   chọn đợt `[TEST FIXLAB-06]`. URL trực tiếp:
   http://localhost:5127/Admin/InternshipAllocation?workflow=Preferences&roundId=216.
   Đối chiếu29 học phần, nguyện vọng/nguồn lỗi và sức chứa hiện tại.
2. Nhập nguồn/lý do, **Tạo phương án theo nguyện vọng**. Dữ liệu đã chốt vẫn
   giữ nguyên; preview mới chỉ xét người còn đủ nguồn. Tìm/lọc, mở chi tiết,
   chuyển trang, đổi lựa chọn và **Kiểm tra và áp dụng các điều chỉnh**.
   Excel tải theo bộ lọc, các thống kê có phạm vi ghi rõ.
3. Nút **Chốt … phân bổ · chờ doanh nghiệp** ghi dữ liệu thật tổng hợp; chỉ
   bấm khi muốn nghiệm thu lưu tiếp. Mỗi chỗ chờ vẫn tính vào quota. Không
   xóa các kết quả đã lưu để tái diễn bộ8 người ban đầu; dùng ảnh/Excel đã có.
4. Chọn **Kết quả chính thức / tiếp nhận** để xem đợt216 và lọc trạng thái.
   Employer vào http://localhost:5127/Employer/Allocations, dùng tài khoản
   `Employer` trong tệp riêng: có kết quả đồng ý/từ chối đã lưu. Các cơ sở khác
   còn chỗ chờ theo quyền của chính tài khoản; không đặt lại mật khẩu.
5. Student vào http://localhost:5127/Student/Allocations. `Student` đã tiếp
   nhận, `RejectedStudent` thấy lý do từ chối; `MissingStudent` và
   `NoSupervisorStudent` thấy điều kiện còn thiếu. Lecturer có menu phân bổ
   hiện có và chỉ xem người được mình hướng dẫn.
6. Kết thúc dùng `scripts/stop-fixlab06-trial.ps1`; script đối chiếu PID,
   command line và cả hai cổng theo manifest, chỉ dừng host của tác vụ.

Host dùng TimeProvider riêng tại thời điểm hợp lệ của fixture, không đổi
đồng hồ máy/lịch SQL. Chế độ vận hành thật dùng thời gian thực. Khi website
tắt, các URL trên chưa phục vụ; khởi chạy script trước khi truy cập.

## Chuẩn bị vận hành chính thức và phạm vi còn lại

Ứng dụng dùng cùng service/kho FIXLAB-05 trong Trial hoặc Production, không
có điều kiện hardcode đợt216 trong nghiệp vụ ứng dụng. Whitelist216 chỉ nằm
ở host nghiệm thu. Cờ `Internship:PreferenceAllocation:Enabled` mặc địnhfalse.
[Overlay cấu hình](fixlab06.production.example.json) chỉ bổ sung cờ này;
guard ProductionActivation/SQL/env/private files/key binding của05 vẫn bắt
buộc. Không đổi FileDirectory đang phục vụ tệp hiện hữu, DeploymentId hoặc
keys khi cập nhật. Việc bật05 và06 trên main cần phê duyệt riêng sau nghiệm thu.

Chưa tự cho phép phân bổ ngoài nguyện vọng, tự xét lại sau từ chối hoặc mở
lại thời hạn để sửa nguyện vọng. Không mở rộng chấm điểm và không triển khai07.
Khôi phục kho05/multi-node theo giới hạn đã bàn giao05;06 không thêm kho để
phải khôi phục riêng. Đây chưa phải lần triển khai Production/main thực tế.

## Nhóm file thay đổi

- Service: `InternshipAllocationService{,.Workflow,.Preferences}.cs`,
  `InternshipPreferenceService.Workflow.cs` (đọc lịch sử có khóa),
  `InternshipPartnerService.cs` (phiên bản vị trí).
- `AllocationModels.cs`, Admin `InternshipAllocationController.cs`, Index và
  các view `PreferenceIndex`, `PreferenceReview`, `_PreferenceRows`,
  `_PreferenceCapacity`; Inbox dùng chung Student/Employer/Lecturer.
- `wwwroot/css/allocation.css`, `wwwroot/js/allocation-preferences.js`,
  `appsettings.json` (mặc định tắt).
- `AllocationPreference{Checks,Unit,Host,Verify}.cs`, `Program.cs`,
  `fixlab06-browser.cjs`, script start/stop; giữ cơ chế bảo vệ database.
- Hai README, hai AGENTS, `docs/business-rules.md`, kế hoạch, phạm vi kiểm,
  cấu hình mẫu và tài liệu này. Không thay entity/DbContext/schema.
