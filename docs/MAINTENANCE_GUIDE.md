# Hướng dẫn tìm và bảo trì code

GV-05: `/{role}/Progress` dùng `ExecutionProgressController` và
`ExecutionProgressService*.cs`. Nguồn là enrollment chính thức; dự kiến GV-03
không cấp quyền thực hiện. Nhật ký có minh chứng, yêu cầu sửa và rowversion tại
`InternshipPlacementService.Diaries.cs`; giữ nội dung trước sửa trong AuditLogs.
Thẩm định lưu receipt audit ràng buộc snapshot hiện hành; đổi nội dung/điều kiện
làm receipt mất hiệu lực. Không sửa điểm, công bố hoặc trạng thái hoàn thành cũ.
SQL/runner GV-05 không thêm bảng hoặc đổi 17 trigger hiện có.

**GV-04 đã triển khai ngày 29/11/2026:** main có 36 bảng nghiệp vụ + sysdiagrams,
17 trigger, một sequence; dữ liệu GV-03 giữ nguyên. Xem
[bàn giao và cách dùng](../README.md#gv04-main). Các số 15 trigger bên dưới là lịch sử.

| Màn hình GV-04 | Controller / service / view |
| --- | --- |
| Admin đối tác, cấp/liên kết Employer, vị trí/quota | `Areas/Admin/Controllers/PartnersController.cs`, `Features/Internship/Services/InternshipPartnerService.cs`, `Areas/Admin/Views/Partners` |
| Admin phân bổ, preview/adjust/confirm/cancel/history/export | `Areas/Admin/Controllers/InternshipAllocationController.cs`, `Features/Internship/Services/InternshipAllocationService*.cs`, `InternshipAllocationStore.cs`, `Areas/Admin/Views/InternshipAllocation` |
| Employer tiếp nhận, Student/Lecturer theo dõi | `Features/{Employer,Student,Lecturer}/Controllers/*AllocationsController.cs`, `Features/Internship/Views/Allocations/Inbox.cshtml` |
| Quota chung giữa ứng tuyển/phân bổ | `Features/Internship/Services/InternshipCapacity.cs`, `InternshipRecruitmentService.cs`, hai trigger GV-04 |
| SQL/EF/verifier và kiểm tra | `database/deployment/20261129_GV04.sql`, `Data/DoAnDbContext.Gv04.cs`, `Stage3SchemaVerifier.cs`, `scripts/deploy-gv04.ps1`, `tests/Gv04.Checks` |

CSS GV-04 ở `wwwroot/css/allocation.css`; view model ở
`Features/Internship/ViewModels/AllocationModels.cs`. CompanyId là ID hồ sơ;
CompanyNavigation/EmployerUserId mới xác định User. Khi tải CV/báo cáo phải tải
đủ navigation để kiểm quyền ở bộ nhớ. Nhãn `.sr-only` trong bảng cần khung
`.table-responsive` có `position:relative` để không tràn trang ở 320px.

Giai đoạn 3 được phê duyệt từ `81fd48f`: [thiết kế](stage3-design.md),
[triển khai/khôi phục](stage3-deployment.md), [kết quả](../README.md#stage3-approved).
GV-03 đã triển khai main ngày 29/11/2026: 36 bảng nghiệp vụ + sysdiagrams,
15 trigger, 339 Student/23 Lecturer. [README GV-03](../README.md#gv03-main)
ghi kết quả và phần chờ. Stage3 cục bộ bật, cấu hình bàn giao tắt; model 30/36
bảng được tách bằng Stage3ModelCacheKeyFactory và kiểm full metadata trước bật.
Giữ Database First, OUTPUT compatibility trên các bảng có trigger; không
scaffold/migrate/reset hoặc chạy lại các lệnh triển khai lịch sử.

Cập nhật 28/11/2026. Mở `source/DoAnTotNghiep` làm thư mục project trong VS Code.
Đọc [PROJECT_MAP](../PROJECT_MAP.md) để tra Chức năng → URL → Controller → View →
Service → ViewModel → bảng SQL. [Danh sách di chuyển](source-moves.csv) có từng
đường dẫn trước/sau; tìm bằng tên file cũ nếu tab IDE đang mở báo file đã chuyển.

## Tìm theo việc cần sửa

| Việc cần sửa | Điểm bắt đầu | Các file liên quan |
| --- | --- | --- |
| Phân công GV-03, quota chính thức/trình diễn | [SupervisionController](../Areas/Admin/Controllers/SupervisionController.cs) | [SupervisionService](../Areas/Admin/Services/SupervisionService.cs), [model](../Areas/Admin/ViewModels/SupervisionModels.cs), [store dự kiến mã hóa](../Features/Shared/Services/SupervisionDraftStore.cs), [view Admin](../Areas/Admin/Views/Supervision/Index.cshtml); Student/Lecturer có controller riêng và view Shared/Supervision. Quota theo sinh viên, không đổi quota nhóm cũ. |
| Đăng nhập, đăng xuất, đổi mật khẩu | [AccountController](../Features/Account/Controllers/AccountController.cs) | [AccountService](../Features/Account/Services/AccountService.cs), [AccountViewModels](../Features/Account/ViewModels/AccountViewModels.cs), [Login](../Features/Account/Views/Account/Login.cshtml), [cookie](../Security/AccountCookieEvents.cs) |
| Hồ sơ sinh viên/giảng viên/doanh nghiệp | [Profile](../Features/Account/Views/Account/Profile.cshtml) | [_StudentProfile](../Features/Account/Views/Account/_StudentProfile.cshtml), [_RoleProfile](../Features/Account/Views/Account/_RoleProfile.cshtml), [AccountProfileService](../Features/Account/Services/AccountProfileService.cs), `student-profile.css/js` |
| Khóa/chương trình/phiên bản/tín chỉ/scope/mapping | [TrainingCatalogsController](../Areas/Admin/Controllers/TrainingCatalogsController.cs) | [TrainingCatalogService](../Areas/Admin/Services/TrainingCatalogService.cs), [models](../Areas/Admin/ViewModels/TrainingCatalogModels.cs), [views](../Areas/Admin/Views/TrainingCatalogs/Index.cshtml); role + mode gate, stale/rowversion, audit và transaction. |
| Xác nhận/danh sách học phần chính thức | [CourseEnrollmentService](../Areas/Admin/Services/CourseEnrollmentService.cs) | [đối chiếu official](../Areas/Admin/Services/CourseEnrollmentPreparationService.Official.cs), [List](../Areas/Admin/Views/CourseEnrollments/List.cshtml), [SQL source](../Features/Shared/Services/SqlCourseEnrollmentSource.cs); cache request theo đợt, không singleton chứa DbContext. |
| Chuẩn bị danh sách học phần | [CourseEnrollmentsController](../Areas/Admin/Controllers/CourseEnrollmentsController.cs) | [PreparationService](../Areas/Admin/Services/CourseEnrollmentPreparationService.cs), [store](../Areas/Admin/Services/CourseEnrollmentPreparationStore.cs), [form](../Areas/Admin/ViewModels/CourseEnrollmentPreparationModels.cs), [Index](../Areas/Admin/Views/CourseEnrollments/Index.cshtml), [Preview](../Areas/Admin/Views/CourseEnrollments/Preview.cshtml); cache DTO 15 phút theo Admin; mode off chỉ chuẩn bị, mode on cho xác nhận sau revalidate; không tự suy khóa/program. |
| Admin cấp tài khoản Student, Excel, bàn giao | [StudentsController](../Areas/Admin/Controllers/StudentsController.cs) | [StudentAccountService](../Areas/Admin/Services/StudentAccountService.cs), [StudentExcelService](../Areas/Admin/Services/StudentExcelService.cs), [StudentAccountViewModels](../Areas/Admin/ViewModels/StudentAccountViewModels.cs), [Import](../Areas/Admin/Views/Students/Import.cshtml) |
| Admin cấp Lecturer, sửa hồ sơ/quota | [AccountsController](../Areas/Admin/Controllers/AccountsController.cs) | [AdminAccountService](../Areas/Admin/Services/AdminAccountService.cs), [CreateLecturer](../Areas/Admin/Views/Accounts/CreateLecturer.cshtml), [ManagementViewModels](../Areas/Admin/ViewModels/ManagementViewModels.cs) |
| Dashboard doanh nghiệp | [EmployerController](../Features/Employer/Controllers/EmployerController.cs) | [DashboardService.GetAsync](../Features/Shared/Services/DashboardService.cs), [RoleDashboard](../Views/Shared/RoleDashboard.cshtml), [_DashboardOverview](../Views/Shared/_DashboardOverview.cshtml), [DashboardViewModels](../Features/Shared/ViewModels/DashboardViewModels.cs) |
| Dashboard Student/Lecturer/Admin | Controller trong `Features/Student/Controllers`, `Features/Lecturer/Controllers` hoặc [DashboardController Admin](../Areas/Admin/Controllers/DashboardController.cs) | Cùng DashboardService/overview; Admin dùng [Index riêng](../Areas/Admin/Views/Dashboard/Index.cshtml) |
| Menu bên trái | [_DashboardSidebar](../Views/Shared/_DashboardSidebar.cshtml) | Được nạp bởi [_DashboardLayout](../Views/Shared/_DashboardLayout.cshtml); [_AdminSidebar](../Areas/Admin/Views/Shared/_AdminSidebar.cshtml) là adapter cũ, đọc nội dung trước khi sửa |
| Giao diện sinh viên | Controller trong [Features/Student](../Features/Student/Controllers/StudentController.cs) | CV: [StudentCv/Index](../Features/Student/Views/StudentCv/Index.cshtml); thực tập: `Features/Internship/Views/Internships`; khóa luận: `Features/Thesis/Views`; kết quả: `Features/Evaluation/Views/Evaluations`; hồ sơ: Account |
| Đăng ký/ứng tuyển thực tập | [StudentInternshipsController](../Features/Student/Controllers/StudentInternshipsController.cs) | [InternshipRecruitmentService](../Features/Internship/Services/InternshipRecruitmentService.cs), [ApplicationForm](../Features/Internship/Views/Internships/ApplicationForm.cshtml), [InternshipViewModels](../Features/Internship/ViewModels/InternshipViewModels.cs) |
| CV mặc định và chọn CV cho đơn | [StudentCvController](../Features/Student/Controllers/StudentCvController.cs) | [StudentCvService](../Features/Student/Services/StudentCvService.cs), [PrivateInternshipFiles](../Features/Internship/Services/PrivateInternshipFiles.cs), InternshipRecruitmentService; đơn đã gửi giữ phiên bản CV riêng |
| GPA và danh sách học phần khóa luận | [ThesisEligibilityPolicy](../Features/Thesis/Services/ThesisEligibilityPolicy.cs) | [ThesisRegistrationService](../Features/Thesis/Services/ThesisRegistrationService.cs), [ThesisAssignmentService](../Features/Thesis/Services/ThesisAssignmentService.cs), [ThesisMatchingService](../Features/Thesis/Services/ThesisMatchingService.cs), [_Academic](../Features/Thesis/Views/ThesisWorkflow/_Academic.cshtml), [quy định hiện hành](course-enrollment-policy.md) |
| GPA và danh sách học phần thực tập | `InternshipPolicy` trong [InternshipSupport](../Features/Internship/Services/InternshipSupport.cs) | GPA ≥2.0/4 và có tên trong danh sách học phần đúng phạm vi; không có tín chỉ tối thiểu. [Readiness](../Areas/Admin/Services/RoundReadinessService.cs) tìm/lọc/phân trang học vụ; [thiết kế và phần chờ duyệt](course-enrollment-policy.md) |
| Phân công Lecturer thực tập | [InternshipRoundsController](../Areas/Admin/Controllers/InternshipRoundsController.cs) | [InternshipPlacementService](../Features/Internship/Services/InternshipPlacementService.cs), [Placement](../Features/Internship/Views/Internships/Placement.cshtml) |
| Phân công hướng dẫn/phản biện khóa luận | [ThesisWorkflowController Admin](../Areas/Admin/Controllers/ThesisWorkflowController.cs) | [ThesisAssignmentService](../Features/Thesis/Services/ThesisAssignmentService.cs), [Assignment](../Features/Thesis/Views/ThesisWorkflow/Assignment.cshtml); ghép tự động ở [ThesisMatchingService](../Features/Thesis/Services/ThesisMatchingService.cs) |
| Đề xuất/duyệt đề tài | [LecturerThesisTopicsController](../Features/Lecturer/Controllers/LecturerThesisTopicsController.cs), [ThesisTopicsController Admin](../Areas/Admin/Controllers/ThesisTopicsController.cs) | [ThesisTopicService](../Features/Thesis/Services/ThesisTopicService.cs), `Features/Thesis/Views/ThesisTopics` |
| Báo cáo thực tập và phản hồi | [InternshipPlacementService](../Features/Internship/Services/InternshipPlacementService.cs) | Controller Student/Lecturer/EmployerInternships, [ReportForm](../Features/Internship/Views/Internships/ReportForm.cshtml), Placement, [InternshipFilesController](../Features/Internship/Controllers/InternshipFilesController.cs) |
| Mốc/báo cáo chung của nhóm khóa luận | [ThesisMilestoneService](../Features/Thesis/Services/ThesisMilestoneService.cs), [ThesisReportService](../Features/Thesis/Services/ThesisReportService.cs) | [StudentThesisController](../Features/Student/Controllers/StudentThesisController.cs), [LecturerThesisController](../Features/Lecturer/Controllers/LecturerThesisController.cs), [Reports](../Features/Thesis/Views/ThesisWorkflow/Reports.cshtml), [PrivateThesisFiles](../Features/Thesis/Services/PrivateThesisFiles.cs) |
| Rubric, form chấm và điểm thành phần | [EvaluationService](../Features/Evaluation/Services/EvaluationService.cs) | [RubricService](../Features/Evaluation/Services/RubricService.cs), [GradingRules](../Features/Evaluation/Services/GradingRules.cs), [GradingDecimalBinder](../Features/Evaluation/Binding/GradingDecimalBinder.cs), [Grade](../Features/Evaluation/Views/Evaluations/Grade.cshtml) |
| Tổng hợp/công bố/thu hồi và Student xem kết quả | [FinalResultService](../Features/Evaluation/Services/FinalResultService.cs) | [FinalResultPolicy](../Features/Evaluation/Services/FinalResultPolicy.cs), [FinalResultsController Admin](../Areas/Admin/Controllers/FinalResultsController.cs), [StudentResultsController](../Features/Student/Controllers/StudentResultsController.cs), [Published](../Features/Evaluation/Views/Evaluations/Published.cshtml) |
| Thông báo, email, realtime và nhắc hạn | `Features/Notifications` | [NotificationEvents](../Features/Notifications/Services/NotificationEvents.cs), [NotificationService](../Features/Notifications/Services/NotificationService.cs), [EmailSender](../Features/Notifications/Services/EmailSender.cs), [NotificationHub](../Features/Notifications/Hubs/NotificationHub.cs), [DeadlineReminderService](../Features/Notifications/Services/DeadlineReminderService.cs), `wwwroot/js/notifications.js` |

Quyết định thay thế ngày 28/11: cả hai học phần cần GPA hợp lệ từ 2.0/4 và
đăng ký học phần chính thức đã tiếp nhận đúng khoa, khóa đào tạo, chương trình và đợt.
Không quản lý/xác minh nợ môn, không yêu cầu tín chỉ tích lũy tối thiểu.
[CourseEnrollmentEligibility](../Features/Shared/Services/CourseEnrollmentEligibility.cs)
thay hai model/interface/provider xác minh cũ. Nguồn production
`UnavailableCourseEnrollmentSource` chưa xác nhận danh sách khi schema chưa
được duyệt/tích hợp; không cho GPA hoặc tài khoản thay thế enrollment.
Mở đợt độc lập với điều kiện từng sinh viên. Student xem kết quả riêng ở
`/Student/AcademicEligibility`, từ Hồ sơ; Admin dùng RoundReadiness để tìm/lọc/
phân trang cả hai học phần, không còn cột/bộ lọc xác minh nợ môn.
[Thiết kế Giai đoạn 3](stage3-design.md) là thiết kế hiện
hành: 5 bảng giai đoạn đầu, 13 bảng tổng thể, bỏ hai bảng xác minh. Các bản nháp
cũ giữ lịch sử và dừng vô điều kiện. Đã thay đổi SQL thử; không áp dụng database chính.
Một đại diện hợp lệ nộp báo cáo nhóm theo mốc; các thành viên đọc chung.

## CSS và JavaScript nằm ở đâu

Giữ nguyên URL `wwwroot/css`, `wwwroot/js` để các trang, template và cache hiện có
tiếp tục hoạt động. Controller/View nằm trong Features không làm thay đổi URL CSS.

| Màn hình/phạm vi | CSS | JavaScript |
| --- | --- | --- |
| Trang công khai Boldo | [site.css](../wwwroot/css/site.css) | [site.js](../wwwroot/js/site.js) |
| Tài khoản/form và một số tiện ích form dashboard | [account.css](../wwwroot/css/account.css) | [account.js](../wwwroot/js/account.js) |
| Dashboard, sidebar, Admin Gentelella | [admin.css](../wwwroot/css/admin.css) | [admin.js](../wwwroot/js/admin.js) |
| Hồ sơ Student/Lecturer/Employer | [student-profile.css](../wwwroot/css/student-profile.css) | [student-profile.js](../wwwroot/js/student-profile.js) |
| Chuẩn bị danh sách học phần | [course-enrollments.css](../wwwroot/css/course-enrollments.css) | [course-enrollments.js](../wwwroot/js/course-enrollments.js) |
| Thực tập và CV | [internships.css](../wwwroot/css/internships.css) | Đọc section Scripts trong view; không có internships.js riêng |
| Đợt khóa luận | [thesis-rounds.css](../wwwroot/css/thesis-rounds.css) | [thesis-rounds.js](../wwwroot/js/thesis-rounds.js) |
| Đề tài khóa luận | [thesis-topics.css](../wwwroot/css/thesis-topics.css) | [thesis-topics.js](../wwwroot/js/thesis-topics.js) |
| Nhóm khóa luận | [thesis-groups.css](../wwwroot/css/thesis-groups.css) | [thesis-groups.js](../wwwroot/js/thesis-groups.js) |
| Nguyện vọng, ghép, mốc, báo cáo khóa luận | [thesis-workflow.css](../wwwroot/css/thesis-workflow.css) | [thesis-workflow.js](../wwwroot/js/thesis-workflow.js) |
| Rubric, chấm, công bố/kết quả | [grading.css](../wwwroot/css/grading.css) | [grading.js](../wwwroot/js/grading.js) |
| Báo cáo tổng hợp | [reporting.css](../wwwroot/css/reporting.css) | [reporting.js](../wwwroot/js/reporting.js) |
| Chuông/hộp thư realtime | Đọc layout/dashboard và view | [notifications.js](../wwwroot/js/notifications.js), SignalR ở `wwwroot/lib/signalr` |

Từ view, tìm `section Styles`, `section Scripts`, `Layout`, `partial` và các khóa
ViewData. Theo sang layout để biết chính xác CSS/JS đang nạp. Sửa CSS theo class
phạm vi màn hình; giữ navy/mint, Bootstrap 3/Gentelella và Boldo. Không sửa bundle
vendor chỉ để điều chỉnh một màn hình.

## Các file Shared có thể ảnh hưởng nhiều vai trò

- [Views/Shared/_DashboardLayout](../Views/Shared/_DashboardLayout.cshtml): tài
  nguyên, shell và thứ tự script chung; [sidebar](../Views/Shared/_DashboardSidebar.cshtml),
  [header](../Views/Shared/_DashboardHeader.cshtml), [footer](../Views/Shared/_DashboardFooter.cshtml)
  ảnh hưởng các dashboard, kể cả Admin qua adapter.
- [RoleDashboard](../Views/Shared/RoleDashboard.cshtml),
  [_DashboardOverview](../Views/Shared/_DashboardOverview.cshtml) và
  [DashboardService](../Features/Shared/Services/DashboardService.cs): số liệu và
  nội dung theo RoleCode; tránh sửa nhánh Employer làm thay nhánh Student.
- [_Layout](../Views/Shared/_Layout.cshtml), [_AuthLayout](../Views/Shared/_AuthLayout.cshtml),
  [_Header](../Views/Shared/_Header.cshtml), [_Footer](../Views/Shared/_Footer.cshtml):
  trang công khai và tài khoản.
- [_ViewImports](../_ViewImports.cshtml), [_ViewStart](../_ViewStart.cshtml),
  [Program](../Program.cs): namespace Razor, Tag Helpers, layout mặc định, vị trí
  tìm view, DI và routing. `Areas/Admin/Views/_ViewStart` vẫn chọn `_AdminLayout`.
- [ManagementSupport](../Features/Shared/Services/ManagementSupport.cs),
  [Security/AppRoles](../Security/AppRoles.cs), filter CSRF và cookie: tiện ích
  transaction/version/audit, claims/phân quyền/xác thực được dùng nhiều nơi.
- [NotificationBadge/Default](../Views/Shared/Components/NotificationBadge/Default.cshtml)
  giữ ở đường dẫn convention của ViewComponent dù lớp component ở Notifications.
- `Features/Internship/Views`, `Features/Thesis/Views`,
  `Features/Evaluation/Views` dùng chung giữa các vai trò trong cùng nghiệp vụ.
  Đây là chia sẻ theo chức năng; không cần sao chép vào từng thư mục vai trò.

## Thêm một chức năng MVC

1. Chọn nhóm nghiệp vụ hiện có. Chức năng Admin đặt trong `Areas/Admin`; điểm vào
   theo vai trò đặt Controller trong `Features/Student`, `Lecturer` hoặc `Employer`.
2. Đặt Controller, Service, ViewModel và View vào thư mục tương ứng của nhóm.
   Namespace theo đường dẫn, ví dụ `DoAnTotNghiep.Features.Student.Controllers`.
   Chỉ tạo thành phần thực sự cần; giữ HTTP ở controller, nghiệp vụ ở service.
   Nếu dùng entity trùng tên namespace Student/Lecturer/Evaluation, đặt alias
   bên trong namespace như `InternshipSupport.cs`; giữ nguyên tên/mapping entity.
3. Dùng `[Authorize]`/role, CSRF và kiểm tra quyền/sở hữu phía service theo luồng
   hiện có. Thêm action vào controller đang tồn tại khi cùng trách nhiệm; nếu
   tạo controller mới, đặt route tường minh theo URL mong muốn, tránh trùng route.
4. Đăng ký service vào `Program.cs` với lifetime phù hợp. Không đổi dependency,
   DbContext, schema hoặc tạo migration để hoàn tất thao tác tổ chức thư mục.
5. View có đường dẫn `Features/<nhóm>/Views/<tên controller>/<Action>.cshtml`.
   Các nhóm hiện có đã được đăng ký trong `ViewLocationFormats` của Program;
   nhóm mới cần thêm vị trí tương ứng. View dùng chung trong module có thể được
   gọi bằng đường dẫn `~/Features/.../Views/...cshtml` như base controller hiện tại.
6. Để tên ngắn cho partial cùng thư mục; partial/layout xuyên module dùng đường
   dẫn tường minh hoặc convention Shared. Đọc `_ViewStart` gần nhất trước khi
   chọn layout. `_ViewImports` ở project root cung cấp Tag Helpers và ViewModel.
7. CSS/JS tùy chỉnh tiếp tục ở `wwwroot/css`, `wwwroot/js`; nạp trong section của
   trang, dùng `asp-append-version`. Menu tại sidebar chung, giữ phân quyền hiển thị.
8. Thêm dòng vào PROJECT_MAP; cập nhật hướng dẫn/README. Dùng `rg` theo tên action,
   service hoặc URL để tìm các tham chiếu trước khi đổi tên/di chuyển tiếp.
9. Chạy build và suite liên quan theo [testing](testing.md). Completion kiểm hợp
   đồng MVC trước lượt tái cấu trúc; nếu thêm/đổi endpoint có chủ đích về sau, phải
   duyệt thay đổi hợp đồng trong `tests/Completion.Checks/mvc-contract.json` cùng
   code, không tự ghi lại snapshot chỉ để làm test xanh. Chạy Chrome cho view/form.

## Giới hạn và cách kiểm chứng

Không dùng database chính cho kiểm thử ghi, kể cả rollback. Runner chuẩn dùng
SQLite RAM/TestServer, fixture tổng hợp, thư/file tạm và SMTP giả; Chrome mở host
loopback riêng rồi dừng và kiểm tra cổng. `StudentAccounts.Checks` chỉ build,
không chạy vì phụ thuộc SQL. Native SQL, SMTP thật, học vụ production và những
nghiệp vụ chờ quyết định vẫn được theo dõi trong [báo cáo hiện hành](completion-20261127.md).

Lượt 27/11 chỉ tổ chức source; lượt 28/11 thay điều kiện học vụ theo [quyết định mới](course-enrollment-policy.md). Giữ cách tính
điểm và 30 entity/DbContext. Không chạy SQL nháp, migration, seed hoặc bootstrap
Admin trên database chính, không sửa dữ liệu/tài khoản thật.
Kết quả kiểm thử mới được ghi riêng ở đầu README; các kết quả lịch sử bên dưới
không thay thế bằng chứng của lượt này. Chủ dự án tự nghiệm thu, commit và push.
