# FIXLAB-03: bàn giao phần điều chuyển preview — 05/12/2026

## Chuẩn bị vận hành từ cca73e2 — 08/12/2026

Đã bổ sung cấu hình Trial/Production với kiểm SQL/môi trường/đường dẫn/
key ring và định danh kho mã hóa; main mặc định tắt. Menu Lecturer có số
phương án cần phản hồi, danh mục Admin/Lecturer tìm kiếm/lọc/phân trang,
tên đợt thực tế và ba thống kê đồng ý/chờ/đề nghị sửa. Phiên bản cũ không
được hiển thị như phương án chính thức mới của giảng viên đã rời phạm vi.
Lỗi kho không làm mất trang xem phân công chính thức; badge báo cần kiểm tra.

Đã sửa lỗi thật: NotificationService trước đây loại bỏ đường dẫn kết quả
`/Student/Supervision` và `/Lecturer/Supervision`. Nay chỉ nhận đúng đường
dẫn và vai trò tương ứng; không nới sang URL tùy ý. Thuật toán GPA-01 giữ nguyên.

Build cuối0 lỗi/0 cảnh báo. Kết quả mới, không cộng với các bộ lịch sử:

| Phạm vi mới | Kết quả thực tế |
| --- | --- |
| Cấu hình triển khai | 20/20: sai boolean/mode/SQL/môi trường/keys/public path bị chặn; Trial không thể bật main; Production cần căn cứ riêng; gắn binding giữ hash event cũ |
| Chrome end-to-end hai học phần | 39/39: menu, yêu cầu sửa, phiên bản mới, đồng ý lại, phản hồi cũ/chốt trùng bị chặn; Student không thấy dự kiến, nhận thông báo thật và mở được kết quả |
| SQL, tệp và khôi phục | 47/47: từng enrollment khớp phương án đã đồng ý, giữ phân công cố định/GPA thiếu/quota; checkpoint Committing của cả hai module được khôi phục hai lần không ghi SQL/thông báo lặp; kho lỗi không phá trang chính thức |
| Chrome sau restart process | 34/34: Admin/Lecturer của hai học phần ở1440/1366/1024px; tên đợt, lọc, trạng thái/phiên bản/phản hồi, Student và liên kết thông báo bền vững; không lỗi JS/CSS |
| Bàn giao nháp mới | 9/9 chỉ đọc: Admin có nút gửi thật; Lecturer không thấy nháp chưa gửi, Student chưa có GVHD ở đợt mới; không bỏ bước lấy đồng ý |
| Main SELECT-only | 41 bảng giữ hash,40 nghiệp vụ +sysdiagrams;318=158 School+160 Auto,3 thiếu GPA chưa phân công, khóa luận#2 Draft |

Đợt thực tập#214 đã chốt24 người, khóa luận#109 đã chốt6; mỗi đợt giữ1
phân công có sẵn và3 thiếu GPA chưa phân công. Mỗi phương án có2 phiên bản,
4 phản hồi; Student kiểm thử nhận đúng2 thông báo mới, mỗi học phần1 thông
báo sau chốt. Không chạy lại native34/34 và kho7/7 cũ khi phần tương ứng
không đổi; kiểm khôi phục hẹp mới đã bao gồm binding. Lượt restart đầu
dừng do selector trùng toast ẩn, đã sửa selector và kiểm lại; giữ bằng chứng
`restart-selector-first-attempt.json`, không có thao tác nghiệp vụ lặp.

Bằng chứng mới tại Git root `.qa/test-results/fixlab03-readiness-20261208`:
`deployment-checks.json`, `chrome.json`, `sql-before.json`, `sql-after.json`,
`restart-chrome.json`, `handover-chrome.json`, `browser-completed.json`,
`owner-readiness.json`. Ảnh thật: `admin-response-statistics.png`,
`admin-thesis-1440.png`, `admin-thesis-1024.png`, `lecturer1-thesis-1366.png`,
`student-actual-notification.png`, `owner-draft-ready.png`.

### Trực tiếp nghiệm thu bản mới

Hai đợt đã kiểm xong được giữ nguyên. Để chủ dự án tự thao tác từ bước gửi,
đã chuẩn bị riêng **thực tập#215 — [TEST FIXLAB-03 FILE READINESS-OWNER]**:
27 đăng ký tổng hợp có sẵn,1 phân công cố định,23 dự kiến,3 thiếu GPA;
hai quota14. Phương án còn **Draft**, chưa gửi/chốt,0 phản hồi. Bổ sung qua
service trong DB tổng hợp hiện có, không tạo tài khoản/DB, sửa GPA hoặc
reset đợt khác; đối chiếu giữ nguyên mọi bản ghi có trước.

- Đăng nhập/menu Admin: http://localhost:5127/Admin/Supervision/Plans
- Nháp mới: http://localhost:5127/Admin/Supervision/Plans/6893e5ad-27a8-44be-8266-21f7695ba781
- Menu Lecturer: http://localhost:5127/Lecturer/Supervision/Plans
- Student: http://localhost:5127/Student/Supervision và http://localhost:5127/Notifications
- Lịch sử đã kiểm: #214 `bdc6aaba-9557-45aa-943b-e4637e4da0b8`;
  khóa luận#109 `66c21961-fa42-48ea-be8d-cbf1b229f3e2`.

Tài khoản bốn phiên Admin/Lecturer1/Lecturer2/Student vẫn ở tệp riêng có
ACL ngoài Git: `F:\DO_AN_TOT_NGHIEP\.qa\fixlab03-workflow-20261208\logins.json`.
Student hiện là hồ sơ002 để kiểm kết quả mới; không reset mật khẩu. Dùng
các hồ sơ Chrome riêng hoặc đăng xuất khi đổi vai.

1. Admin vào **Phương án và phản hồi**, tìm `READINESS-OWNER`, mở bản nháp.
   Xem roster/quota/biểu đồ và chọn **Gửi phương án cho giảng viên**.
2. Lecturer1 vào **Phương án cần phản hồi** từ menu, mở đợt#215, chọn đề
   nghị điều chỉnh và nhập lý do. Lecturer2 có thể gửi đồng ý.
3. Admin tải lại, xem thống kê/nội dung phản hồi; đổi chéo SV giữa hai GV
   để giữ quota, nhập lý do và **Lưu phiên bản điều chỉnh**, sau đó gửi lại.
4. Hai Lecturer tải lại đúng bản mới, gửi đồng ý lại. Admin kiểm đủ đồng ý,
   chốt qua hộp thoại rồi mở **Xem kết quả chính thức**.
5. Student kiểm **Thông báo của tôi**, mở liên kết kết quả, tìm đợt#215.
   Không xóa phân công hay sửa GPA để trình diễn lại.

Host thử được giữ phục vụ nghiệm thu:5107 chỉ đọc/main workflow tắt;
5127 cho phép riêng workflow tổng hợp. Công cụ start/stop tiếp tục đối
chiếu resource, source/binary hash, PID/command line và cả hai cổng.
Biên nhận cuối `handover-verdict.json`: PID1860 khớp cả hai cổng và hash
source/binary. RAM đầu2,06 GiB, trước Chrome2,30 GiB sau khi chủ dự án giải
phóng, cuối1,40 GiB; C/F đầu103,97/44,14 GiB, cuối103,62/44,14 GiB. Có lúc
RAM xuống0,92 GiB nên guard đã dừng trước build/host; không đóng ứng dụng
người dùng hoặc hạ ngưỡng. Tái sử dụng artifacts chung, không tạo output
lớn mới, không dọn dữ liệu/kho/keys. Chưa stage/commit/push.

### Nhóm mã nguồn thay đổi trong lượt này

- `SupervisionWorkflowDeployment.cs`, `SupervisionWorkflowStore.cs`,
  `SupervisionService.Workflow.cs`, `SupervisionService.cs`: readiness,
  binding môi trường, tên đợt thật, đếm phản hồi/menu và nhãn phiên bản cũ.
- `SupervisionWorkflowModels.cs`, `SupervisionPlansController.cs`, Razor
  Admin/Lecturer/partial `_PlanFilters`, `_DashboardSidebar`,
  `supervision-workflow.css`, `supervision-catalog.js`: giao diện đồng bộ.
- `NotificationService.cs`: chỉ cho đúng vai trò mở liên kết phân công.
- `Program.cs`, `appsettings.json`: DI và cấu hình mặc định tắt; không có
  connection string trong mẫu `fixlab03.production.example.json`.
- Công cụ Gv03: factory/host/CLI phù hợp guard mới; kiểm cấu hình, fixture
  khóa luận, SQL/khôi phục và ba kịch bản Chrome có phạm vi.

### Phần còn thiếu trước main

Chờ chủ dự án nghiệm thu và phê duyệt **kích hoạt riêng**. Sau đó cần đối
chiếu tài khoản chạy thật, ACL/DPAPI, kho/keys bền vững riêng và checkpoint
backup SQL+tệp+keys đã kiểm chứng. Chưa kiểm restore toàn bộ SQL hoặc
chuyển keys sang máy/tài khoản Windows khác; kiểm hiện tại là khôi phục
checkpoint tệp và đối chiếu trên SQL tổng hợp cùng máy. Không dùng kết quả
đó để khẳng định đã triển khai hoặc đã phục hồi main.

Xem [điều kiện kích hoạt riêng, cấu hình mẫu và khôi phục](fixlab03-production-readiness.md).
**Chưa nghiệm thu FIXLAB-03, chưa bật main, chưa sang FIXLAB-04.** Phần bên
dưới là biên nhận lượt thử đầu08/12, không thay kết quả cập nhật tại mục này.

## Thử nghiệm gửi phương án, phản hồi và chốt — 08/12/2026

**Đã triển khai và kiểm kỹ thuật trên DB tổng hợp; chờ chủ dự án nghiệm thu
FIXLAB-03. Chưa bật nghiệp vụ lưu trữ mới trên main.** FIXLAB-02 R2 đã được
nghiệm thu riêng tại `0e3c262`, không làm lại thuật toán GPA-01.

Triển khai theo [phê duyệt tệp mã hóa](fixlab03-storage-review.md): mở rộng
kho riêng tư Supervision bằng event mã hóa DataProtection, phiên bản và
phản hồi bất biến; không ghi đè school-plan.dat, không dùng AuditLogs hoặc
Notifications làm kho workflow. Service chỉ bật khi cờ thử nghiệm được đặt
và đúng DB `DO_AN_STAGE1_TEST_STAGE3_20261128`; ngay cả bật nhầm cờ trên main
cũng bị chặn. Không thêm/sửa bảng, cột, FK, trigger hoặc schema verifier.

### Luồng đã thao tác thật

Admin tạo preview → lưu nháp bền vững → gửi. Lecturer chỉ thấy danh sách
đúng phạm vi, đồng ý hoặc đề nghị điều chỉnh có lý do. Admin xem phản hồi,
điều chuyển qua nhiều trang → lưu phiên bản mới → gửi lại. Phản hồi cũ còn
trong lịch sử, không được coi là phản hồi bản mới. Cần đủ đồng ý của các GV
có SV trong phiên bản đang gửi trước khi Admin chốt. Student không xem được
kho dự kiến và chỉ nhận thông báo kết quả khi SQL chốt thành công.

Nguồn/quota/học vụ đổi làm bản cũ không thể gửi/chốt; có thao tác tạo lại
phiên bản từ nguồn hiện tại. Bản đã chốt chỉ xem lịch sử, có liên kết kết quả
chính thức. Các lựa chọn ẩn khi lọc/phân trang vẫn nằm trong POST; chưa lưu
thì chặn chốt. Giao diện desktop navy/mint, hai biểu đồ/roster hiện có được
tận dụng, không kiểm riêng mobile.

### Kết quả kiểm thực tế

| Phạm vi | Kết quả |
| --- | --- |
| Build web/Gv03.Checks có phạm vi, artifacts chung, no restore | 0 lỗi/0 cảnh báo ở bản cuối |
| Native SQL + kho mã hóa | 34/34: scope/quyền, chống gửi lặp, phản hồi cũ/đồng thời, quota đổi/rebase, restart keys, ciphertext sửa, rollback trước commit, hồi phục sau commit và chống chốt lặp |
| Kiểm kho bổ sung | 7/7: khóa giữa hai process, sai/khôi phục keys, thiếu event giữa chuỗi, chặn wwwroot, SQL/tệp lệch checkpoint thành RecoveryRequired và không ghi SQL |
| Chrome end-to-end Admin + hai Lecturer + Student | 19/19: gửi, đề nghị sửa, đổi chéo qua hai trang, gửi bản2, đồng ý lại, CSRF/quyền, hủy/chốt thật; 1440/1366/1024 px; không lỗi JS/tài nguyên |
| Đối chiếu SQL/tệp sau Chrome | Đợt #213:24 phân công +3 thiếu GPA,2 phiên bản/4 phản hồi; hai điều chuyển khớp SQL và nguồn Manual |
| Kiểm hẹp sau chỉnh hiển thị/restart | 14/14: dữ liệu bản đã chốt và lịch sử còn nguyên, form phản hồi thật bản đang gửi, không dải cảnh báo rỗng, GPA rõ; Admin/Lecturer ở ba kích thước desktop |
| Main trước/sau | SELECT-only;41 bảng giữ hash,40 nghiệp vụ +sysdiagrams;318=158 School+160 Auto,3 thiếu GPA chưa phân công, khóa luận#2 Draft |

Các bộ được ghi riêng, không cộng thành một bộ hồi quy toàn hệ thống. Bản
đầu Chrome phát hiện đường dẫn nested partial; giữ phương án đã lưu để sửa
và chạy tiếp, không reset fixture. Ảnh kiểm tiếp phát hiện banner rỗng/GPA
xuống dòng; đã sửa và kiểm hẹp14/14, không chốt lại đợt đã hoàn tất.

Tái sử dụng hồ sơ tổng hợp và2 GV trong DB dùng chung: đợt #212 kiểm native
12 GPA hợp lệ +3 thiếu, #213 kiểm Chrome24+3, #214 để chủ dự án tự thao tác
24+3. Mỗi đợt giữ1 phân công cố định. Không tạo tài khoản/database, không
sửa GPA hoặc ghi đè các đợt cũ; dữ liệu có trước ngoài các enrollment đủ
điều kiện của đúng đợt đang thử được đối chiếu hash. Đợt#214 đang gửi, chưa
chốt23 người còn lại; chủ dự án có thể dùng thật các nút phản hồi/chốt.

### URL và hướng dẫn nghiệm thu

- Admin phương án chờ phản hồi #214:
  http://localhost:5127/Admin/Supervision/Plans/bdc6aaba-9557-45aa-943b-e4637e4da0b8
- Lecturer phản hồi cùng phương án:
  http://localhost:5127/Lecturer/Supervision/Plans/bdc6aaba-9557-45aa-943b-e4637e4da0b8
- Kết quả đã chốt qua Chrome #213:
  http://localhost:5127/Admin/Supervision/Plans/1756862e-73bf-45e8-8874-4fd34a92373b
- Main giữ luồng đã nghiệm thu, không bật workflow mới:
  http://localhost:5107/Admin/Supervision?module=Internship&roundId=5

Thông tin tài khoản Admin/Lecturer1/Lecturer2/Student **đã có**, bàn giao
trong tệp riêng ngoài Git, ACL hạn chế:
`F:\DO_AN_TOT_NGHIEP\.qa\fixlab03-workflow-20261208\logins.json`.
Không reset mật khẩu. Dùng các hồ sơ Chrome riêng hoặc đăng xuất khi đổi vai.

1. Admin mở #214, xem thống kê, roster và bảng phản hồi.
2. Lecturer1 chọn đề nghị điều chỉnh và nhập lý do; Lecturer2 có thể đồng ý.
3. Admin tải lại, điều chuyển ở bảng, nhập lý do và lưu bản mới; gửi lại.
4. Cả hai Lecturer mở lại đúng bản mới và gửi đồng ý.
5. Admin tải lại, kiểm thông tin, chốt qua hộp thoại; xem kết quả chính thức.
   Ba thiếu GPA và phân công cố định giữ nguyên. Không sửa GPA hoặc xóa
   phân công để chạy lại. Phản hồi ở bước2 không thay cho phản hồi bước4.

Website thử được giữ theo yêu cầu nghiệm thu; chỉ5127 bật workflow tổng hợp,
5107 chặn ghi. `scripts/start-fixlab03-workflow-trial.ps1` kiểm source/binary
receipt và RAM/cổng; `scripts/stop-fixlab03-workflow-trial.ps1` chỉ dừng đúng
PID/command line/cổng theo manifest. Không mở5117 hoặc thay host người dùng.

### Tệp, khôi phục và giới hạn vận hành

Nguồn mới: `SupervisionWorkflowStore`, `SupervisionService.Workflow`, view
model/controller/Views SupervisionPlans, controller/view Lecturer và CSS/JS
workflow. Điểm chốt SQL cũ được tái sử dụng qua helper, giữ toàn bộ guard;
chỉ workflow thử mới thêm thông báo GV sau chốt. Cờ tắt giữ luồng main cũ.

Kho và SQL không có transaction chung: ghi intent trước SQL, ghi receipt
sau SQL. Trạng thái không chắc chắn chặn chốt; **Kiểm tra/khôi phục** đối
chiếu biên nhận GV03 hiện có, không chạy lại assignments. Thiếu/sai keys,
thiếu event hoặc checkpoint lệch bị chặn. Xem [hướng dẫn vận hành](fixlab03-workflow-operations.md)
về backup SQL+tệp+keys và điều kiện DPAPI. Kiểm khôi phục gồm checkpoint
tệp, key reload và đối chiếu SQL trên cùng máy; **chưa thử di chuyển sang
máy/tài khoản Windows khác hoặc restore toàn bộ DB**. Không coi đây là bảo
đảm khôi phục khi thiếu keys/checkpoint đồng bộ; vẫn chỉ ở giai đoạn thử nghiệm.

Bằng chứng cục bộ tại Git root `.qa/test-results/fixlab03-workflow-20261208`:
`native.json`, `storage-safety.json`, `chrome.json`, `browser-sql.json`,
`final-smoke.json`, `owner-acceptance.json`, `build-receipt.json`, manifest,
ảnh `admin-owner-plan.png`, `lecturer-owner-plan.png`, `lecturer-reply-form.png`,
`admin-final-committed.png`. Keys/tệp mã hóa và backup rehearsal nằm trong
cùng khu riêng cục bộ; không đưa vào Git. Chưa stage/commit/push.

Kiểm bàn giao cuối10/10 chỉ đọc: #214 vẫn23 dự kiến/1 cố định/0 phản hồi,
giao diện preview dẫn đúng lưu phương án, không có đường tắt chốt bỏ phản
hồi, bản đã chốt đọc đúng sau restart, form Lecturer đang nhận phản hồi.
HostPID4624 đã đối chiếu command line/cả hai cổng và hash source/binary;
giữ chạy để chủ dự án nghiệm thu theo yêu cầu. `handover-smoke.json` và
`handover-verdict.json` ghi bằng chứng cuối; không chạy lại bộ kiểm đã đạt.
RAM đầu1,76 GiB, cuối2,69 GiB; C/F đầu103,61/44,15 GiB, cuối103,98/44,15
GiB. Giữ reserve20 GiB+dự trù1 GiB, dùng artifacts chung, không đóng ứng
dụng người dùng, không tạo output lớn mới hoặc dọn dữ liệu/tệp/keys.

## Biên nhận phần preview ngày05/12 — lịch sử

Các ghi chú chưa có phê duyệt lưu trữ bên dưới là lịch sử trước quyết định
thử nghiệm mới. FIXLAB-03 vẫn chờ chủ dự án nghiệm thu riêng, chưa bật main.

Đã triển khai phần độc lập không cần đổi cấu trúc database. Gửi phương án và
phản hồi nhiều phiên bản chưa triển khai; xem [đối chiếu và quyết định còn
thiếu](fixlab03-storage-review.md). Không tự đánh dấu hoàn tất FIXLAB-03.

## Hành vi mới

Admin tạo Auto preview rồi chọn lại GV hoặc để lại chưa phân công theo từng
dòng đủ điều kiện; nhập lý do và lưu kiểm tra. Thao tác này chỉ thay preview
tạm, không sửa CourseEnrollments. Biểu đồ/roster cập nhật sau khi lưu đạt.
Lựa chọn chưa lưu làm nút chốt tạm vô hiệu và có thông báo rõ ràng. Không có
điều khiển điều chuyển ở dòng thiếu GPA hoặc phân công chính thức đã giữ lại.

Service kiểm lại toàn bộ phương án cùng lúc, nên có thể đổi chéo hai GV đã
hết chỗ. Nếu tổng tải vượt quota, cả yêu cầu bị từ chối và preview đã lưu
giữ nguyên; không tự bỏ bớt SV để làm yêu cầu đạt. Có lý do tối đa 500 ký tự.

Điều chỉnh và chốt dùng cùng khóa SQL/transaction Serializable hiện có.
Sau lấy khóa phải đọc lại token: hai yêu cầu điều chỉnh đồng thời chỉ một
yêu cầu thay được preview nguồn. Thành công tạo token mới và bỏ token cũ,
giữ hạn gốc 15 phút; lỗi commit khôi phục cache nguồn nếu còn hạn. Không
biến cache thành nơi lưu trữ bền vững hoặc tạo bảng/tệp nghiệp vụ mới.

Khi chốt, dòng khác gợi ý ban đầu được ghi AssignmentSource=Manual; dòng
giữ/khôi phục gợi ý là Auto. Audit xác nhận hiện hành ghi cùng nguồn; không
thêm namespace lưu workflow trong AuditLogs. Giữ toàn bộ phân công cũ.
Fingerprint thêm mã SV và nguồn đối chiếu PDF để gắn đủ đầu vào liên quan.

## Mã nguồn

- [Service điều chỉnh](../Areas/Admin/Services/SupervisionService.Adjustments.cs),
  [service hiện có](../Areas/Admin/Services/SupervisionService.cs).
- [Controller](../Areas/Admin/Controllers/SupervisionController.cs),
  [view model](../Areas/Admin/ViewModels/SupervisionModels.cs),
  [Review](../Areas/Admin/Views/Supervision/Review.cshtml),
  [JS](../wwwroot/js/supervision.js), [CSS](../wwwroot/css/supervision.css).
- Kiểm có phạm vi: [FixlabAdjustments](../tests/Gv03.Checks/FixlabAdjustments.cs),
  [fixture tổng hợp](../tests/Gv03.Checks/FixlabShared.cs),
  [main chỉ đọc](../tests/Gv03.Checks/FixlabChecks.cs),
  [CLI](../tests/Gv03.Checks/Program.cs),
  [Chrome](../tests/Gv03.Checks/fixlab-browser.cjs).

## Kết quả kiểm thực tế

Build riêng web/Gv03.Checks đạt 0 lỗi/0 cảnh báo. SQL tổng hợp đạt **32/32**:
scope, quyền, không ghi khi preview/điều chỉnh, dòng chính thức/GPA thiếu,
quota thiếu/vượt/đổi rồi trả lại, reason/duplicate, token/expiry, đổi chéo ở
quota đầy và hai điều chỉnh đồng thời. Không chạy lại toàn bộ bộ hồi quy.

Tái sử dụng 15 hồ sơ tổng hợp, 2 GV và chương trình đã duyệt trong DB tổng
hợp dùng chung; thêm một đợt kiểm #210 qua service hiện hành. Một phân công
cố định giữ lại, 11 người còn lại được chốt bằng UI; cuối có 2 Manual và
10 Auto, ba thiếu GPA chưa phân công. Không tạo tài khoản/DB hoặc reset
fixture, không đổi GPA/mapping/quota của đợt khác. Hash dữ liệu cũ ngoài
phạm vi tác vụ được đối chiếu sau mỗi lượt.

Chrome thật đã thực hiện tạo preview, chọn lại GV, nhập lý do, lưu qua POST,
đổi token, chặn giả mạo SV chính thức/vượt quota/CSRF, xem 1440/768/390/320 px,
chốt và đối chiếu đúng nguồn Manual/Auto. Lượt này đi qua 43 kiểm tra đạt
trước khi ca tổng hợp JS/tài nguyên báo chưa đạt. Có một lỗi kiểm thông báo
HTML-encode đã sửa cách đọc phần chữ hiển thị; không bỏ assertion HTTP422.

Sau khi dữ liệu đã chốt, giữ fixture nguyên trạng để kiểm lại. Lượt cuối
**30/30** gồm đọc/xem/xuất/quyền/nguồn của trạng thái đã hoàn tất và 5 ca
client dùng HTML Review thật đã ghi; các submit ghi trong ca client bị chặn.
Ca client kiểm thay đổi chưa lưu/hoàn tác/lý do/trạng thái submit và parser,
không thay thế bằng một lần chốt mới. `browser-errors.json` cuối là `[]`.
Lỗi JS/tài nguyên ở lượt trước không tái lập trong lượt cuối; chưa khẳng
định đã tìm được nguyên nhân. Có lượt đăng nhập quay về Login sau HTTP302;
đã thêm logger chỉ trong test để ghi mã SQL, không sửa auth, timeout hoặc
ghi SQL/params/credential. Không gộp số ca của các lượt thành một lượt đạt.

Main kiểm trước/sau bằng interceptor SELECT-only: schema verifier đạt,
hash cả **41 bảng** (40 nghiệp vụ + sysdiagrams) giữ nguyên; thực tập #5 vẫn
318 phân công (158 School + 160 Auto), ba GPA thiếu chưa phân công và khóa
luận #2 Draft. Không có ghi main hoặc thay đổi schema/entity/DbContext.

Bằng chứng ngoài Git tại `.qa/test-results/fixlab03`: native/chrome JSON,
hai biên nhận main và hash baseline, HTML lỗi kiểm quota, ảnh, fixture,
manifest host và lịch sử lỗi. Ảnh điều chỉnh thật được giữ ở
`adjust-desktop.png`, `adjust-mobile.png`, `adjusted-roster.png`; các ảnh
preview tổng quát có thể là trạng thái đã chốt ở lượt kiểm lại. Không dùng
ảnh client replay để khẳng định chốt SQL.

C/F đầu 97,36/44,16 GiB, sau kiểm 97,35/44,16 GiB; RAM sau kiểm 1,45 GiB.
Một lượt Chrome bị chặn trước khi chạy vì RAM 1,17 GiB, giữ guard 1,2 GiB.
RAM đo trong lượt khác có lúc 0,97 GiB; không tự đóng ứng dụng người dùng,
đổi SQL Server hoặc hạ guard. Dùng artifacts chung, build một worker và
workstation GC. Giữ output hiện dùng, logs, ảnh và toàn bộ checkpoint cũ.

Các lệnh có phạm vi, từ Git root và sau guard tài nguyên:

```powershell
dotnet build tests/Gv03.Checks/Gv03.Checks.csproj --artifacts-path artifacts --no-restore -m:1 -p:UseSharedCompilation=false -v:minimal
dotnet artifacts/bin/Gv03.Checks/debug/Gv03.Checks.dll --fixlab03-main-read-only before
dotnet artifacts/bin/Gv03.Checks/debug/Gv03.Checks.dll --fixlab03-shared --allow-test-database-writes
node tests/Gv03.Checks/fixlab-browser.cjs --adjustments
dotnet artifacts/bin/Gv03.Checks/debug/Gv03.Checks.dll --fixlab03-main-read-only after
```

Không tự chạy lại để tạo thêm lượt chốt: fixture đã hoàn tất, runner tái
sử dụng dữ liệu và phân biệt ca client. Phần phản hồi bền vững còn chờ chủ
dự án chọn phạm vi, không suy diễn lời “tiếp” thành phê duyệt kho lưu mới.

## Nghiệm thu

Admin tự chạy website từ source rồi mở:
http://localhost:5107/Admin/Supervision?module=Internship&roundId=5

Đợt main có 318 người đã phân công và ba thiếu GPA, nên không có SV hợp lệ
mới để điều chuyển. Không bỏ phân công hoặc sửa GPA để thử. Luồng điều
chuyển được kiểm trên đợt tổng hợp #210 và các ảnh ở trên. Website không
hiển thị phản hồi GV đã nhận hoặc đồng ý khi chưa có chức năng đó.

Các host Chrome do tác vụ mở đã đối chiếu PID/command line/cổng rồi dừng,
cổng được trả lại theo manifest; không để host nền hoặc mở lại5117.
Hai README/bản đồ source được cập nhật, giữ thay đổi FIXLAB-02 chưa commit;
không tự stage/commit/push hoặc đánh dấu nghiệm thu thay chủ dự án.
