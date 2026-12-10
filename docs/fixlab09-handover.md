# FIXLAB-09 — đồng bộ giao diện và điều hướng toàn website

**Hoàn tất triển khai và kiểm kỹ thuật, chờ chủ dự án nghiệm thu.**

Ngày 10/12/2026, UTC+7. Tiếp tục từ `a93f66dab79f0025d4f5d0242ad9fc834c51798f`.
Trong quá trình làm việc, chủ dự án đã cập nhật HEAD đến `8667bbf`; giữ các
thay đổi đó. Tác vụ không stage, commit hoặc push. FIXLAB-02 R2 giữ trạng thái
đã nghiệm thu; **không tự nghiệm thu FIXLAB-03 đến FIXLAB-09, chưa FIXLAB-10**.

## Các vấn đề đã sửa

- Sidebar Admin trước đây có 34 liên kết trải dài; nay nhóm theo nghiệp vụ,
  có thu gọn/mở rộng, cuộn riêng và nhớ lựa chọn theo vai trò trong trình duyệt.
  Nhóm chứa trang hiện tại luôn mở, chỉ một mục được đánh dấu đang chọn.
- Sidebar và breadcrumb dùng cùng `WorkspaceNavigation`, phân biệt học phần,
  trang danh sách/chi tiết/biểu mẫu và bộ lọc tin chờ duyệt. Không đổi route,
  entity hoặc trạng thái SQL để đổi nhãn. Không lặp tiêu đề trên breadcrumb.
- Đồng bộ token navy/mint, chữ, khoảng cách, card, bảng, biểu mẫu, thông báo,
  phân trang và nút trên Gentelella hiện có. Bảng rộng cuộn tại bảng; sidebar
  không đẩy nút đăng xuất ra ngoài màn hình. Giữ phần responsive sẵn có.
- Dashboard Student cũ có chỉ số “sinh viên” thực chất đếm thành viên nhóm;
  thay bằng đăng ký học phần của chính sinh viên, với tên và phạm vi rõ ràng.
  Dashboard không còn tải toàn bộ component tiến độ để dựng trang tổng quan.
- Bổ sung màn Nhật ký hệ thống chỉ đọc dữ liệu AuditLogs hiện có, phân trang
  SQL 20 dòng, tìm người/sự kiện/đối tượng và lọc loại sự kiện. Không hiện JSON
  biên nhận, nội dung kho mã hóa hoặc khóa tệp riêng; không có thao tác sửa/xóa.
- Ẩn liên kết tổng hợp điểm theo tín chỉ GV-08 khỏi sidebar và trang kết quả
  thông thường. Student xem kết quả công bố độc lập từng học phần. **Giữ nguyên
  controller, service, route, khả năng xử lý và dữ liệu GV-08 lịch sử**; không
  tự vô hiệu hóa endpoint ghi hoặc xóa biên nhận trong giai đoạn giao diện.
- Trang công khai/đăng nhập/giới thiệu/hướng dẫn dùng ngữ cảnh Trường Đại học
  Vinh, không số liệu thành tích/logo/tuyên bố nhà trường tự tạo. Hướng dẫn
  phân biệt tuyển dụng với nguyện vọng 1–N; khóa luận nhận GVHD trước thống nhất
  đề tài; không trộn điểm thực tập và khóa luận. Sửa tràn 12 px tại 1024 px
  do gutter của template bằng chiều rộng container desktop phù hợp.

## Menu cuối cùng

Mọi vai trò có Tổng quan/Thông báo và nhóm Tài khoản/Hướng dẫn/Trang công khai.
Liên kết chỉ xuất hiện theo tính năng đang bật; phân quyền controller/service
vẫn là căn cứ thực hiện nghiệp vụ, không dựa vào việc ẩn menu.

| Vai trò | Nhóm và chức năng chính |
| --- | --- |
| Admin | Quản lý đào tạo: sinh viên, giảng viên/tài khoản, danh mục, chương trình, tiếp nhận học phần. Thực tập: đợt, GVHD, phương án/phản hồi, đối tác, nguyện vọng, phân bổ, tiếp nhận, tiến độ. Tuyển dụng: tin, chờ duyệt, hồ sơ. Đồ án: đợt, GVHD, sinh viên/đề tài, danh mục, nhóm/mốc, tiến độ, hội đồng/lịch. Đánh giá: phiếu, tiêu chí, từng học phần, công bố. Quản trị: doanh nghiệp, thông báo, nhật ký, báo cáo. |
| Student | Thực tập: học phần/GVHD, nguyện vọng, nơi thực tập/tiếp nhận, tiến độ/nhật ký/báo cáo, hồ sơ. Tuyển dụng: vị trí, ứng tuyển, CV. Đồ án: khóa luận của tôi, nhóm, đề tài/báo cáo, tiến độ, bảo vệ. Kết quả từng học phần. |
| Lecturer | Phương án cần phản hồi; thực tập: sinh viên hướng dẫn, hồ sơ/tiếp nhận, tiến độ/thẩm định; đồ án: sinh viên/đề tài, đề xuất, nhóm/báo cáo, tiến độ/thẩm định; phiếu đánh giá và nhiệm vụ bảo vệ. |
| Employer | Tin tuyển, đăng tin, hồ sơ ứng tuyển; sinh viên nhà trường giới thiệu, sinh viên đang thực tập, nhật ký/báo cáo; phiếu thực tập và hồ sơ đánh giá đồ án được giao. Không mở khu vực quản lý khóa luận chung. |

## Dashboard và nguồn dữ liệu

| Vai trò | Dữ liệu thực và hành động tiếp theo |
| --- | --- |
| Admin | Tổng hồ sơ, đợt mở, đăng ký có/chưa có GVHD, tin chờ duyệt, nội dung chờ phản hồi/cần sửa, phương án đã gửi chưa chốt, số đăng ký nguyện vọng của đợt mở mới nhất ghi rõ tên. Card mở danh sách nghiệp vụ thực. |
| Student | Số đăng ký của mình, nơi thực tập đã tiếp nhận, nhóm và hồ sơ ứng tuyển; tối đa 6 ngữ cảnh học phần gần nhất với GVHD, doanh nghiệp/vị trí, đề tài và bước tiếp theo. Không lấy lịch đăng ký/bảo vệ thay ngày thực hiện khóa luận. |
| Lecturer | Sinh viên phân công chính thức không đếm trùng; nhóm hướng dẫn không cộng nhóm chỉ phản biện; lịch hội đồng được giao, nội dung chờ/cần sửa và phương án cần phản hồi. |
| Employer | Tin đang nhận/chờ duyệt, hồ sơ đến đơn vị, sinh viên chờ tiếp nhận/đang thực tập, chỗ còn, nội dung chờ/cần sửa. Số chỗ dùng đúng phạm vi tin đang nhận, trừ chỗ giữ theo `InternshipCapacity`; không mặc định đồng ý khi nhà trường mới giới thiệu. |

SQL đọc dùng `AsNoTracking`, `CountAsync`, projection theo vai trò; danh sách
riêng có giới hạn thay vì tải cả bảng để dựng tổng quan. Bốn thông báo gần
nhất thuộc người đăng nhập, liên kết kiểm qua `NotificationService.SafeUrl`.
Kho 03/05 đọc theo cấu hình đã duyệt, không sao chép sang kho khác. Thiếu/không
đọc được kho có thông báo, không giả thành số 0. Giữ dashboard tương thích khi
Stage3 tắt và ẩn liên kết phụ thuộc Stage3; không bỏ schema verifier.

## Mã nguồn thay đổi

- Menu/breadcrumb/layout: `Features/Shared/ViewModels/WorkspaceNavigation.cs`,
  `Views/Shared/_DashboardSidebar.cshtml`, `_WorkspaceBreadcrumb.cshtml`,
  `_DashboardLayout.cshtml`, `_DashboardOverview.cshtml`, `_DashboardFooter.cshtml`.
- Dashboard: `Features/Shared/Services/DashboardService.cs`,
  `DashboardService.Workspace.cs`, `DashboardService.Legacy.cs`,
  `Features/Shared/ViewModels/DashboardViewModels.cs`,
  `Features/Internship/Services/InternshipPreferenceService.cs`,
  `Areas/Admin/Views/Dashboard/Index.cshtml`.
- Nhật ký: `Areas/Admin/Controllers/AuditLogsController.cs`,
  `Services/AdminAuditService.cs`, `ViewModels/AuditLogModels.cs`,
  `Views/AuditLogs/Index.cshtml`, đăng ký service trong `Program.cs`.
- Style/script: `wwwroot/css/admin.css`, `wwwroot/css/site.css`,
  `wwwroot/js/admin.js`. Không thay thư viện Bootstrap/Gentelella toàn website.
- Nội dung/nhãn: `Features/Shared/Views/Home/{Index,About,Guide}.cshtml`,
  `PortalNavigation.cs`, `Views/Shared/_{AuthLayout,Header,Footer}.cshtml`,
  `Features/Evaluation/Views/Evaluations/Student.cshtml`, các view
  Progress/Details, Preferences/Registrations, Allocations/Inbox và
  Admin InternshipAllocation/InternshipGrading/ThesisDefense Policy.
- Công cụ kiểm chỉ đọc: `tests/Gv03.Checks/Ui{ReviewChecks,ReviewFactory,ReviewHost,ReadOnlySql}.cs`,
  nhánh lệnh `Program.cs`, `scripts/check-fixlab09-{chrome,final}.cjs`,
  `scripts/{start,stop}-fixlab09-trial.ps1`, `write-fixlab09-build-receipt.ps1`.
- Hai README, hai AGENTS, `docs/fixlab-plan.md` và tài liệu này. Danh sách đối
  chiếu gồm cả file đã có trong commit trung gian của chủ dự án và file mới
  trong working tree; không tự ghi đè commit hoặc thay đổi ngoài phạm vi.

## Kiểm thử

Chỉ kiểm phần giao diện/điều hướng bị ảnh hưởng, trên Chrome thật desktop
1440/1366/1024 px; không kiểm riêng mobile và không chạy lại toàn bộ suite02–08.
Tái sử dụng fixture216/217, dữ liệu08, binary/artifacts dùng chung.
Business clock của host09 giữ mốc fixture08 là **17/12/2026 19:24 UTC+7**
qua TimeProvider; không đổi đồng hồ máy và không dời lịch SQL. Số liệu/tin
hết hạn được tính theo mốc này, không giả làm ngày vận hành main.

| Bằng chứng cục bộ `.qa/test-results/fixlab09/` | Kết quả |
| --- | --- |
| Build `Gv03.Checks`, bao gồm ứng dụng | 0 lỗi, 0 cảnh báo |
| `native.json` | 17/17: SQL dashboard theo vai trò, hai kho đọc thực, menu/route/phạm vi |
| `reader-guards.json` | 11/11: chỉ SELECT/khóa capacity đúng câu lệnh; chặn DML/DDL và batch nối thêm |
| `supplement.json` | 12/12: Audit phân trang/lọc/quyền, Stage3 tắt bốn vai trò, mọi href menu chọn đúng mục |
| `capacity.json` | 2/2: tin đang nhận và số chỗ trống cùng phạm vi, khớp SQL; tại thời điểm fixture là 0/0, không chèn tin giả |
| `chrome.json`, checkpoint/history | 32 mục ghi nhận, gồm 4 mục kế thừa checkpoint đã đạt; không phải 32 ca nghiệp vụ độc lập |
| `chrome-final.json` | 10/10: bốn dashboard ở ba độ rộng, độ tương phản thẻ hướng dẫn, Audit tìm/trang2/trống/quyền; không lỗi JavaScript |
| `excel-verified.json` | Đọc worksheet tải qua UI: 27 dòng dữ liệu, 2 sheet, xuất toàn bộ lọc khi đang trang2 |
| `preservation.json` | Hash SQL/schema và 183 tệp riêng tư khớp trước/sau |

Chrome đã kiểm đăng nhập, đóng/mở nhóm/sidebar, active menu, breadcrumb, mọi
liên kết menu bốn vai trò, route02–08, tìm/lọc/trang2/trống, form giữ CSRF và
phiên bản, tải CV/minh chứng và Excel. Giữ timeline 1/5 nội dung xác nhận và
lịch sử đúng phiên bản, không dùng điểm làm phần trăm. Student bị chặn Admin;
Employer chưa tiếp nhận không mở hồ sơ tiến độ, không vào khóa luận chung.
Endpoint GV-08 GET lịch sử vẫn trả 200 theo đúng quyền. Không gửi lại nghiệp vụ
chốt/phản hồi hay ghi bản sao để lặp kiểm thử giao diện.

Lỗi tràn public1024 đã được sửa rồi kiểm tiếp đúng checkpoint. Giữ
`chrome-failure.json` làm lịch sử, không xóa bằng chứng lỗi cũ. Báo cáo tổng hợp
cuối `chrome-summary.json` giữ 66 request kiểm nghiệp vụ/menu và snapshot
menu bốn vai trò, ghi nguồn checkpoint tương ứng; không coi lỗi lịch sử là
lỗi còn tồn tại. Sau khi xem ảnh toàn trang còn phát hiện h2 của thẻ hướng
dẫn bị CSS navy ghi đè; đã sửa trắng/nền navy, chữ mô tả14px và kiểm lại
riêng dashboard/Audit, không chạy lại nghiệp vụ02–08.

Reload dashboard trong lượt Chrome cuối: Admin 343ms, Student 145ms, Lecturer 291ms, Employer 164ms. Đây là đo cục bộ
trên fixture, không phải cam kết hiệu năng production.

## Bảo toàn và khả năng triển khai

Đối chiếu đủ SQL trước/sau cả main lẫn shared: main41 bảng kể cả sysdiagrams,
shared40 bảng; tên/cột/khóa/hash dữ liệu đều khớp. Main giữ **40 bảng nghiệp vụ,
369 cột, 22 trigger, 1 sequence, 318 GVHD thực tập5, ba thiếu GPA chưa phân công,
khóa luận2 Draft**. Vì hash toàn bảng khớp, dữ liệu216 (7 mới +1 trước),217,
nhật ký/báo cáo/thẩm định/điểm/GPA và lịch sử không đổi. **183 tệp** CV/minh
chứng/báo cáo/event/keys/binding giữ nguyên, không có tệp nghiệp vụ mới.

Không migration, DDL, index, schema, database hoặc kho mới. Không đổi GPA-01,
thuật toán phân bổ, chính sách học vụ/tiếp nhận/thẩm định/đánh giá và cấu hình
main. Thay đổi giao diện nằm trên pipeline thật, có thể triển khai cùng bản
ứng dụng hiện tại sau quy trình nghiệm thu/triển khai được phê duyệt; không
khẳng định đã publish hoặc mở workflow03/05/06 trên main.

## Mở website nghiệm thu

Chạy từ `F:\DO_AN_TOT_NGHIEP\source\DoAnTotNghiep`:

```powershell
.\scripts\start-fixlab09-trial.ps1
```

Launcher yêu cầu RAM trống ≥1,8 GiB, C/F mỗi ổ ≥21 GiB, cổng5127 trống và
hash source/binary đúng bản build đã kiểm. Không tự build hoặc thay phiên5107.
URL đăng nhập: **http://localhost:5127/Account/Login**. Sau đăng nhập, mỗi vai
trò đến Dashboard riêng: `/Admin`, `/Student`, `/Lecturer`, `/Employer`.
Tài khoản đã có nằm riêng, ngoài Git và có ACL:
`F:\DO_AN_TOT_NGHIEP\.qa\fixlab09\logins.json`. Không chép mật khẩu vào báo cáo.

1. Đăng nhập từng vai trò, xem các card/phạm vi, đóng/mở nhóm menu và sidebar.
2. Admin: Quản trị → Nhật ký hệ thống, tìm `Internship`, sang trang2 rồi tìm
   từ không có kết quả. Thực tập → phân công/phương án/nguyện vọng/phân bổ;
   đợt216 dùng luồng nguyện vọng tại
   `/Admin/InternshipAllocation?workflow=Preferences&roundId=216`.
3. Admin: Tiến độ thực tập, chọn đợt217, thử bộ lọc/phân trang/xuất Excel;
   mở chi tiết để kiểm breadcrumb và liên kết hiện có.
4. Student: xem học phần/GVHD, nơi thực tập/tiếp nhận, timeline, CV và kết quả
   từng học phần. Lecturer: sinh viên/đề tài, phương án và tiến độ. Employer:
   tin/hồ sơ, tiếp nhận, tiến độ đúng sinh viên của đơn vị.
5. Mở Trang công khai → Giới thiệu/Hướng dẫn/Đăng nhập; kiểm cả hai học phần.

**Phiên5127 này chỉ đọc để nghiệm thu giao diện**: có nhãn ngay trên trang;
cho xem/tìm/lọc/xuất/tải tệp, trả409 tiếng Việt cho thao tác lưu/chốt/xóa.
SQL interceptor vẫn chặn ghi kể cả request GET. Chặn này thuộc công cụ09,
không đưa vào ứng dụng vận hành hoặc thay guard nghiệp vụ. Các form thật vẫn
giữ validation/CSRF/phiên bản; kiểm ghi nghiệp vụ tiếp tục dùng bằng chứng02–08.
Không dùng phiên này để nghiệm thu lại khả năng lưu chưa thay đổi của02–08.

Khi kiểm xong, dừng **đúng phiên09**:

```powershell
.\scripts\stop-fixlab09-trial.ps1
```

Script đối chiếu PID, command line, manifest và cổng trước khi gửi stop marker;
không đóng Chrome/ứng dụng người dùng hoặc force-kill phiên khác. Sau bàn giao
tác vụ đã dừng host theo AGENTS, chủ dự án dùng lệnh trên để mở khi cần.
`handover-status.json` xác nhận PID16168 đã dừng, hai cổng5107/5127 trống;
RAM trống2,38GiB, C95,77GiB/F42,34GiB lúc18:46 ngày10/12/2026 UTC+7.
Đã đối chiếu798 hash source/binary của `build-receipt.json`, không sai lệch.

## Ảnh thực tế

Ảnh đầy đủ, không mockup, ở `.qa/test-results/fixlab09/` trong Git root:

- Dashboard bốn vai trò: [Admin](../.qa/test-results/fixlab09/admin-dashboard-1440.png),
  [Student](../.qa/test-results/fixlab09/student-dashboard-1440.png),
  [Lecturer](../.qa/test-results/fixlab09/lecturer-dashboard-1440.png),
  [Employer](../.qa/test-results/fixlab09/employer-dashboard-1440.png).
  Cùng thư mục có bản1366/1024 và ảnh cover1440.
- [Phân công](../.qa/test-results/fixlab09/admin-supervision-1440.png),
  [phương án](../.qa/test-results/fixlab09/admin-plans-1440.png),
  [đề tài](../.qa/test-results/fixlab09/admin-topics-1440.png),
  [nguyện vọng](../.qa/test-results/fixlab09/admin-preferences-1440.png),
  [phân bổ](../.qa/test-results/fixlab09/admin-allocation-1440.png).
- [Timeline Student](../.qa/test-results/fixlab09/student-timeline-1440.png),
  [form nhật ký1024](../.qa/test-results/fixlab09/student-diary-form-1024.png),
  [hồ sơ ứng tuyển](../.qa/test-results/fixlab09/employer-applications-1440.png),
  [đăng tin](../.qa/test-results/fixlab09/employer-position-form-1440.png),
  [nhật ký hệ thống](../.qa/test-results/fixlab09/admin-audit.png).
- [Trang chủ](../.qa/test-results/fixlab09/public-home-1440.png),
  [hướng dẫn](../.qa/test-results/fixlab09/public-guide-1440.png),
  [đăng nhập](../.qa/test-results/fixlab09/public-login-1440.png).

Ảnh/tài khoản/artifacts cục bộ không đưa lên Git. Giới hạn ngày thực hiện
khóa luận của08 giữ nguyên; không tạo ngày, quyền hoặc dữ liệu thay thế để
làm đẹp giao diện. Việc tắt hẳn endpoint GV-08 cần quyết định nghiệp vụ riêng.
