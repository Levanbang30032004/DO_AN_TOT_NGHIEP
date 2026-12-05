# Bản đồ source code

**FIXLAB-03 preview — 05/12/2026:** `SupervisionService.Adjustments.cs` thêm
điều chuyển nguyên phương án tạm, giữ hạn/token/khóa và phân công cũ;
`POST /Admin/Supervision/Adjust/{token}` chỉ Admin/CSRF. Review có select theo
dòng, lý do và cảnh báo chưa lưu; `ConfirmAsync` ghi đúng nguồn Manual/Auto.
Không lưu workflow phản hồi mới; xem [giới hạn](docs/fixlab03-storage-review.md)
và [bàn giao](docs/fixlab03-handover.md). Kiểm thêm `FixlabAdjustments.cs`,
runner Chrome dùng cờ `--adjustments`; tái sử dụng artifacts và DB tổng hợp.

**FIXLAB-02 — 05/12/2026:** `/Admin/Supervision?module=Internship&roundId=5`
giữ phân công thật; `Areas/Admin/Services/SupervisionBalancer.cs` là thuật
toán GPA-01 có thể tái lập, được `SupervisionService` dùng trong Auto preview.
`SupervisionModels` bổ sung số liệu/giải thích; `Views/Supervision/{Index,Review,
_Balance}.cshtml`, `supervision.css/js` hiển thị GPA/tải/roster và phân biệt
dự kiến/chính thức. Excel thêm GPA/sheet thống kê. Không thay schema/entity/
DbContext, không mở phản hồi bền vững. Kiểm có phạm vi trong
`tests/Gv03.Checks/{FixlabChecks,FixlabShared}.cs`, `fixlab-browser.cjs`;
[biên nhận](docs/fixlab02-handover.md) ghi kết quả và URL nghiệm thu.

**GV-08 — 30/11/2026:** `/Admin/CombinedResults` (lọc/thống kê/phân trang,
chọn nguồn, preview, công bố đơn/danh sách, thu hồi, biên nhận lịch sử, Excel);
`/Student/CombinedResults` (xem/tải đúng công bố của mình), liên kết từ
`Student/Results` và sidebar. Controller Admin/Student trong Areas/Features
đúng convention. Nghiệp vụ: `Features/Evaluation/Services/CombinedResultService*.cs`,
view model `CombinedResultModels`, view Admin `Views/CombinedResults`, view
chung `Evaluations/{Combined,_CombinedSource}.cshtml`, CSS có phạm vi
`combined-results.css`. `FinalResultService.CombinedSource` và
`ThesisDefenseService.Published` kiểm nguồn công bố với dấu thẩm định gốc,
không xét lại GPA hiện tại. Không sửa công thức hoặc luồng ghi GV-06/GV-07.
Biên nhận namespace `GV08.CombinedResult` trong AuditLogs; không thêm schema,
model, dependency hoặc DDL. Kiểm tập trung `tests/Gv08.Checks`, launcher
`scripts/check-gv08.ps1`, main chỉ đọc `scripts/verify-gv08-readonly.ps1`.
302 MVC action (289 cũ giữ nguyên + 13 GV-08), 166 Razor view. Xem
[quy tắc GV-08](docs/business-rules.md) và [bàn giao](README.md#gv08-main).
Các trạng thái số bảng hoặc “chưa triển khai” của các giai đoạn bên dưới là lịch sử.


**GV-07 — 30/11/2026:** `Admin/ThesisDefense` (hội đồng, lịch, doanh nghiệp,
policy, grading, batch/Excel); `/{Admin|Student|Lecturer|Employer}/Defense`
(hồ sơ, lịch, phiếu cá nhân, xác nhận hội đồng và tải tệp đúng phạm vi).
`Features/Evaluation/Services/ThesisDefenseService*.cs`, `ThesisGradingService`,
`FinalResultService.Thesis`, `RoundGradingPolicyService.Thesis` mở rộng hệ thống
chấm hiện có. Phiếu thành viên dùng Evaluations/EvaluationScores; một điểm
hội đồng theo sinh viên dùng biên nhận trong AuditLogs, không tự trung bình.
`Models/Entities/ThesisDefense.cs`, `Data/DoAnDbContext.Gv07.cs`, SQL/runner
`20261130_GV07.sql` / `deploy-gv07.ps1`, `tests/Gv07.Checks`.
Xem trạng thái SQL/main, schema và kiểm tra tại [README GV-07](README.md#gv07-main).

**GV-06 — 30/11/2026:** `/Admin/InternshipGrading`, `Policy/{roundId}`, Excel
và xem trước/công bố hàng loạt; controller/views trong `Areas/Admin`.
`Features/Evaluation/Services/{RoundGradingPolicyService,InternshipGradingService,
EvaluationService.Gv06,FinalResultService.Batch,RubricService.Gv06}.cs`;
`EvaluationFilesController` phục vụ PDF riêng, `Evaluations/Revise/{id}` theo vai trò.
`Data/DoAnDbContext.Gv06.cs`, SQL `20261130_GV06.sql`, runner `deploy-gv06.ps1`,
`tests/Gv06.Checks`. Chính sách theo đợt nằm trong AuditLogs; chỉ bật thực tập
50/50 sau Admin xác nhận. GV-07/GV-08 chưa bật; biên nhận cũ giữ tỷ lệ lịch sử.
Thẩm định GV-05 gắn nội dung placement, tách khỏi FinalScore/rowversion kỹ thuật.

**GV-05 — 30/11/2026:** `/{Admin|Student|Lecturer|Employer}/Progress`;
`Features/Shared/{Controllers/ExecutionProgressController.cs,Services/ExecutionProgressService*.cs,ViewModels/ExecutionProgressModels.cs,Views/Progress}`.
Nhật ký bổ sung/lịch sử/minh chứng dùng `InternshipPlacementService.Diaries.cs`,
`InternshipFilesController`, `Data/DoAnDbContext.Gv05.cs`; nhắc hạn ở
`DeadlineReminderService.Execution.cs`. Không thêm bảng, không thay công thức điểm.

**Cập nhật GV-04 — 29/11/2026:** main có 36 bảng nghiệp vụ + sysdiagrams,
17 trigger và một sequence cấp ID đối tác. Trạng thái mới nhất nằm ở
[README GV-04](README.md#gv04-main); các mô tả 35 bảng/main chưa áp dụng phía dưới
là lịch sử. Admin: `Areas/Admin/Controllers/{Partners,InternshipAllocation}Controller.cs`
và Views tương ứng. Dùng chung: `Features/Internship/Services/InternshipPartnerService.cs`,
`InternshipAllocationService*.cs`, `InternshipCapacity.cs`, `InternshipAllocationStore.cs`,
`ViewModels/AllocationModels.cs`, `Views/Allocations/Inbox.cshtml`.
Student/Lecturer/Employer có controller `*AllocationsController` theo vai trò.
SQL/mapping: `database/deployment/20261129_GV04.sql`, `Data/DoAnDbContext.Gv04.cs`;
triển khai: `scripts/deploy-gv04.ps1`; kiểm tra opt-in: `tests/Gv04.Checks`.
Liên kết Employer dùng CompanyNavigation/EmployerUserId, không dùng CompanyId làm
UserId khi kiểm quyền, gửi thông báo, tải tệp hoặc xác định người chấm.

Giai đoạn 3 từ `81fd48f`: [thiết kế đã duyệt](docs/stage3-design.md),
[triển khai](docs/stage3-deployment.md), [kết quả](README.md#stage3-approved).
SQL thử có 35 bảng; main chưa áp dụng. Khi Stage3 tắt, model 30 bảng và nguồn
Unavailable bảo toàn luồng cũ. Khi bật qua metadata gate có quản lý đào tạo,
nhập/preview/confirm/list/export và nguồn SQL chính thức.

Cập nhật 28/11/2026. Đường dẫn trong tài liệu tính từ Git/project root
`source/DoAnTotNghiep` khi làm trong workspace đầy đủ.

Mở nhóm chức năng trong `Features`; Admin ở `Areas/Admin`. Trong nhóm có
`Controllers`, `Services`, `ViewModels`, `Views` khi thực sự có thành phần riêng.
Controller Student/Lecturer/Employer dùng service và view chung của Internship,
Thesis, Evaluation; không tạo bản sao theo vai trò. Các bảng dưới đây được đối
chiếu từ source và DbContext, không phải kết quả truy vấn database trong lượt này.

Điều kiện đăng ký thực tập: [InternshipSupport](Features/Internship/Services/InternshipSupport.cs)
và [InternshipRecruitmentService](Features/Internship/Services/InternshipRecruitmentService.cs).
Danh sách điều kiện chỉ đọc: [RoundReadinessService](Areas/Admin/Services/RoundReadinessService.cs)
và [view Admin](Areas/Admin/Views/RoundReadiness/Index.cshtml). Quy định thay thế
28/11: GPA 2.0–4.0 và đăng ký học phần chính thức đúng khoa/khóa/chương trình/đợt; không xác
minh nợ môn, không yêu cầu tín chỉ tối thiểu. [Quy tắc dùng chung](Features/Shared/Services/CourseEnrollmentEligibility.cs)
chưa xác nhận enrollment khi schema chưa được triển khai. Student xem riêng
kết quả qua [AcademicEligibilityController](Features/Student/Controllers/AcademicEligibilityController.cs)
và [service](Features/Student/Services/AcademicEligibilityService.cs); từ Hồ sơ.
[Thiết kế Giai đoạn 3](docs/stage3-design.md) có 5 bảng và một FK nullable trong Students, tổng thể còn
13 bảng đề xuất. [Excel reader](Areas/Admin/Services/CourseEnrollmentExcelReader.cs)
được tái dùng cho preview; confirm/list/export và adapter SQL nằm trong các service mới khi mode được bật.

## Cấu trúc trước và sau

Trước:

```text
Controllers/                 # Tài khoản, vai trò và base controller lẫn nhau
Services/                    # Tất cả nghiệp vụ cùng một cấp
Models/ViewModels/           # View model của nhiều chức năng
Areas/Admin/{Controllers,Models,Views}/
Views/{Account,Home,StudentCv,Internships,Thesis*,Evaluations,Rubrics,...}/
Views/Shared/
```

Sau:

```text
Features/
  Account/{Controllers,Services,ViewModels,Views/Account}/
  Student/{Controllers,Services,ViewModels,Views/StudentCv}/
  Lecturer/Controllers/
  Employer/Controllers/
  Internship/{Controllers,Services,ViewModels,Views/Internships}/
  Thesis/{Controllers,Services,ViewModels,Views/{ThesisGroups,ThesisTopics,ThesisWorkflow}}/
  Evaluation/{Controllers,Services,ViewModels,Binding,Views/{Evaluations,Rubrics,FinalResults}}/
  Notifications/{Controllers,Services,ViewModels,Hubs,ViewComponents,Views/Notifications}/
  Shared/{Controllers,Services,ViewModels,Views/Home}/
Areas/Admin/{Controllers,Services,ViewModels,Views}/
Views/Shared/                # Layout, sidebar, dashboard và partial dùng chung
_ViewImports.cshtml          # Import/tag helper cho cả Features, Views và Areas
_ViewStart.cshtml            # Layout mặc định; Admin/module có override riêng
Data/                       # DbContext Database First giữ nguyên
Models/Entities/             # 30 entity cũ + 5 mới; Student thêm FK nullable, mapping theo mode
Security/                   # Claims, cookie, CSRF, bootstrap giữ cơ chế cũ
wwwroot/{css,js,template,admin-template,lib}/  # URL tài nguyên giữ nguyên
tests/                      # Bộ console/Chrome chuẩn tại Git root
```

Danh sách từng file cũ → mới nằm tại [source-moves.csv](docs/source-moves.csv).
Đọc [hướng dẫn bảo trì](docs/MAINTENANCE_GUIDE.md) để đi từ màn hình cần sửa đến code.
Không cần tìm theo số dòng trong tài liệu lịch sử; namespace/path đã thay đổi.

## Tra theo chức năng

Các URL phân cách bằng dấu `;` là lối vào tiêu biểu. `{id}`/`{module}` là tham
số route, không phải ID dữ liệu thật. Các action POST giữ kiểm tra CSRF và quyền.

| Chức năng | URL | Controller | View | Service | ViewModel | Bảng SQL |
|---|---|---|---|---|---|---|
| Đăng nhập, đăng xuất, điều hướng | `/Account/Login; /Account/Dashboard; POST /Account/Logout` | [AccountController.cs](Features/Account/Controllers/AccountController.cs) | [Login.cshtml](Features/Account/Views/Account/Login.cshtml) | [AccountService.cs](Features/Account/Services/AccountService.cs) | [AccountViewModels.cs](Features/Account/ViewModels/AccountViewModels.cs) | Users, UserRoles, Roles, Students, Lecturers, Companies |
| Đổi mật khẩu tự nguyện | `/Account/ChangePassword` | [AccountController.cs](Features/Account/Controllers/AccountController.cs) | [ChangePassword.cshtml](Features/Account/Views/Account/ChangePassword.cshtml) | [AccountService.cs](Features/Account/Services/AccountService.cs) | [AccountViewModels.cs](Features/Account/ViewModels/AccountViewModels.cs) | Users, AuditLogs |
| Quên/đặt lại/thiết lập mật khẩu được cấp | `/Account/ForgotPassword; /Account/ResetPassword; /Account/SetInitialPassword` | [AccountController.cs](Features/Account/Controllers/AccountController.cs) | [ForgotPassword.cshtml](Features/Account/Views/Account/ForgotPassword.cshtml)<br>[ResetPassword.cshtml](Features/Account/Views/Account/ResetPassword.cshtml)<br>[SetInitialPassword.cshtml](Features/Account/Views/Account/SetInitialPassword.cshtml) | [PasswordRecoveryService.cs](Features/Account/Services/PasswordRecoveryService.cs)<br>[InitialPasswordService.cs](Features/Account/Services/InitialPasswordService.cs)<br>[EmailSender.cs](Features/Notifications/Services/EmailSender.cs) | [AccountViewModels.cs](Features/Account/ViewModels/AccountViewModels.cs) | Users, AuditLogs; token bảo vệ, không có bảng token mới |
| Hồ sơ và avatar bốn vai trò | `/Account/Profile; /Account/EditProfile; /Account/UploadAvatar` | [AccountController.cs](Features/Account/Controllers/AccountController.cs) | [Profile.cshtml](Features/Account/Views/Account/Profile.cshtml)<br>[_StudentProfile.cshtml](Features/Account/Views/Account/_StudentProfile.cshtml)<br>[_RoleProfile.cshtml](Features/Account/Views/Account/_RoleProfile.cshtml) | [AccountProfileService.cs](Features/Account/Services/AccountProfileService.cs)<br>[PrivateAvatarFiles.cs](Features/Account/Services/PrivateAvatarFiles.cs) | [AccountViewModels.cs](Features/Account/ViewModels/AccountViewModels.cs) | Users, Students, Lecturers, Companies, Classes, Majors, Departments |
| Doanh nghiệp tự đăng ký | `/Account/RegisterEmployer; /Account/RegistrationSubmitted` | [AccountController.cs](Features/Account/Controllers/AccountController.cs) | [RegisterEmployer.cshtml](Features/Account/Views/Account/RegisterEmployer.cshtml) | [RegistrationService.cs](Features/Account/Services/RegistrationService.cs) | [RegistrationViewModels.cs](Features/Account/ViewModels/RegistrationViewModels.cs) | Users, Companies, UserRoles, Roles, AuditLogs |
| Admin: khóa/program/credits/scope/mapping | `/Admin/Training; /Cohort; /Program; /Scope; /Mapping` (các đường dẫn con dưới /Admin/Training) | [TrainingCatalogsController](Areas/Admin/Controllers/TrainingCatalogsController.cs) | [TrainingCatalogs](Areas/Admin/Views/TrainingCatalogs/Index.cshtml) | [TrainingCatalogService](Areas/Admin/Services/TrainingCatalogService.cs) | [TrainingCatalogModels](Areas/Admin/ViewModels/TrainingCatalogModels.cs) | TrainingCohorts, TrainingProgramVersions, RoundTrainingScopes, Students, danh mục cũ, AuditLogs; chỉ khi gate bật |
| Admin: tiếp nhận/danh sách chính thức | `POST /Admin/CourseEnrollments/Confirm/{token}; /Admin/CourseEnrollments/List; /Admin/CourseEnrollments/OfficialExport` | [CourseEnrollmentsController](Areas/Admin/Controllers/CourseEnrollmentsController.cs) | [List](Areas/Admin/Views/CourseEnrollments/List.cshtml), Preview | [CourseEnrollmentService](Areas/Admin/Services/CourseEnrollmentService.cs) | [CourseEnrollmentModels](Areas/Admin/ViewModels/CourseEnrollmentModels.cs) | CourseEnrollmentBatches, CourseEnrollments, scope/program/student, AuditLogs |
| Admin: chuẩn bị danh sách học phần | `/Admin/CourseEnrollments; POST /Admin/CourseEnrollments/Preview; /Admin/CourseEnrollments/Preview/{token}; /Template; /Export/{token}` | [CourseEnrollmentsController.cs](Areas/Admin/Controllers/CourseEnrollmentsController.cs) | [Index](Areas/Admin/Views/CourseEnrollments/Index.cshtml), [Preview](Areas/Admin/Views/CourseEnrollments/Preview.cshtml) | [PreparationService](Areas/Admin/Services/CourseEnrollmentPreparationService.cs), [store DTO](Areas/Admin/Services/CourseEnrollmentPreparationStore.cs), reader/validator hiện có | [PreparationModels](Areas/Admin/ViewModels/CourseEnrollmentPreparationModels.cs) | Chỉ đọc Users/UserRoles/Roles/Students/Classes/Majors/Departments và đợt. Không có bảng mới được ghi. |
| Admin: tổng quan | `/Admin; /Admin/Dashboard` | [DashboardController.cs](Areas/Admin/Controllers/DashboardController.cs) | [Index.cshtml](Areas/Admin/Views/Dashboard/Index.cshtml)<br>[Table.cshtml](Areas/Admin/Views/Dashboard/Table.cshtml) | [DashboardService.cs](Features/Shared/Services/DashboardService.cs) | [DashboardViewModels.cs](Features/Shared/ViewModels/DashboardViewModels.cs)<br>[AdminTableViewModels.cs](Areas/Admin/ViewModels/AdminTableViewModels.cs) | Các bảng tài khoản, thực tập và khóa luận qua truy vấn tổng hợp |
| Admin: cấp/sửa/khóa tài khoản Lecturer và hồ sơ | `/Admin/Accounts; /Admin/Accounts/CreateLecturer; /Admin/Accounts/Edit/{id}; /Admin/Accounts/SetStatus/{id}` | [AccountsController.cs](Areas/Admin/Controllers/AccountsController.cs) | [Index.cshtml](Areas/Admin/Views/Accounts/Index.cshtml)<br>[CreateLecturer.cshtml](Areas/Admin/Views/Accounts/CreateLecturer.cshtml)<br>[Edit.cshtml](Areas/Admin/Views/Accounts/Edit.cshtml) | [AdminAccountService.cs](Areas/Admin/Services/AdminAccountService.cs) | [ManagementViewModels.cs](Areas/Admin/ViewModels/ManagementViewModels.cs) | Users, UserRoles, Roles, Students, Lecturers, Companies, Classes, Departments, AuditLogs |
| Admin: cấp Student, import và bàn giao | `/Admin/Students; /Admin/Students/Create; /Admin/Students/Import; /Admin/Students/ConfirmImport` | [StudentsController.cs](Areas/Admin/Controllers/StudentsController.cs) | [Index.cshtml](Areas/Admin/Views/Students/Index.cshtml)<br>[Create.cshtml](Areas/Admin/Views/Students/Create.cshtml)<br>[Import.cshtml](Areas/Admin/Views/Students/Import.cshtml) | [StudentAccountService.cs](Areas/Admin/Services/StudentAccountService.cs)<br>[StudentExcelService.cs](Areas/Admin/Services/StudentExcelService.cs)<br>[StudentImportStore.cs](Areas/Admin/Services/StudentImportStore.cs)<br>[StudentHandoverStore.cs](Areas/Admin/Services/StudentHandoverStore.cs)<br>[StudentHandoverExcel.cs](Areas/Admin/Services/StudentHandoverExcel.cs)<br>[TemporaryStudentPassword.cs](Areas/Admin/Services/TemporaryStudentPassword.cs) | [StudentAccountViewModels.cs](Areas/Admin/ViewModels/StudentAccountViewModels.cs) | Users, Students, UserRoles, Roles, Classes, Majors, Departments, AuditLogs; cache/tệp bàn giao riêng |
| Admin: cấp lại mật khẩu theo thao tác được yêu cầu | `POST /Admin/Students/ReissuePassword/{id}` | [StudentsController.cs](Areas/Admin/Controllers/StudentsController.cs) | [Created.cshtml](Areas/Admin/Views/Students/Created.cshtml) | [StudentAccountService.cs](Areas/Admin/Services/StudentAccountService.cs) | [StudentAccountViewModels.cs](Areas/Admin/ViewModels/StudentAccountViewModels.cs) | Users, AuditLogs |
| Admin: duyệt doanh nghiệp đăng ký | `/Admin/Registrations; /Admin/Registrations/Review/{id}` | [RegistrationsController.cs](Areas/Admin/Controllers/RegistrationsController.cs) | [Index.cshtml](Areas/Admin/Views/Registrations/Index.cshtml)<br>[Review.cshtml](Areas/Admin/Views/Registrations/Review.cshtml) | [RegistrationService.cs](Features/Account/Services/RegistrationService.cs) | [RegistrationViewModels.cs](Features/Account/ViewModels/RegistrationViewModels.cs) | Users, Companies, AuditLogs, Notifications |
| Admin: danh mục đào tạo | `/Admin/Catalogs` | [CatalogsController.cs](Areas/Admin/Controllers/CatalogsController.cs) | [Index.cshtml](Areas/Admin/Views/Catalogs/Index.cshtml)<br>[Edit.cshtml](Areas/Admin/Views/Catalogs/Edit.cshtml)<br>[Delete.cshtml](Areas/Admin/Views/Catalogs/Delete.cshtml) | [AdminCatalogService.cs](Areas/Admin/Services/AdminCatalogService.cs) | [ManagementViewModels.cs](Areas/Admin/ViewModels/ManagementViewModels.cs) | AcademicTerms, Departments, Majors, Classes, AuditLogs; kiểm tra tham chiếu trước khi xóa |
| Admin: đợt thực tập, duyệt tin và phân công | `/Admin/InternshipRounds; /Admin/InternshipRounds/Positions; /Admin/InternshipRounds/Placement/{id}` | [InternshipRoundsController.cs](Areas/Admin/Controllers/InternshipRoundsController.cs)<br>[InternshipControllerBase.cs](Features/Internship/Controllers/InternshipControllerBase.cs) | [Rounds.cshtml](Features/Internship/Views/Internships/Rounds.cshtml)<br>[Positions.cshtml](Features/Internship/Views/Internships/Positions.cshtml)<br>[Placement.cshtml](Features/Internship/Views/Internships/Placement.cshtml) | [InternshipRoundService.cs](Features/Internship/Services/InternshipRoundService.cs)<br>[InternshipRecruitmentService.cs](Features/Internship/Services/InternshipRecruitmentService.cs)<br>[InternshipPlacementService.cs](Features/Internship/Services/InternshipPlacementService.cs) | [InternshipViewModels.cs](Features/Internship/ViewModels/InternshipViewModels.cs) | InternshipRounds, InternshipPositions, InternshipApplications, InternshipPlacements, Lecturers, AuditLogs, Notifications |
| Admin: đợt khóa luận | `/Admin/ThesisRounds` | [ThesisRoundsController.cs](Areas/Admin/Controllers/ThesisRoundsController.cs) | [Index.cshtml](Areas/Admin/Views/ThesisRounds/Index.cshtml)<br>[Form.cshtml](Areas/Admin/Views/ThesisRounds/Form.cshtml) | [ThesisRoundService.cs](Features/Thesis/Services/ThesisRoundService.cs) | [ThesisRoundViewModels.cs](Features/Thesis/ViewModels/ThesisRoundViewModels.cs) | ThesisRounds, AcademicTerms, Departments, ThesisTopics, ThesisGroups, AuditLogs |
| Admin: kiểm tra sẵn sàng mở đợt/học vụ | `/Admin/RoundReadiness?module=Thesis&id={id}` | [RoundReadinessController.cs](Areas/Admin/Controllers/RoundReadinessController.cs) | [Index.cshtml](Areas/Admin/Views/RoundReadiness/Index.cshtml) | [RoundReadinessService.cs](Areas/Admin/Services/RoundReadinessService.cs)<br>[ThesisEligibilityPolicy.cs](Features/Thesis/Services/ThesisEligibilityPolicy.cs)<br>[InternshipSupport.cs](Features/Internship/Services/InternshipSupport.cs) | [RoundReadinessViewModel.cs](Areas/Admin/ViewModels/RoundReadinessViewModel.cs) | Students, Classes, Majors, Departments, ThesisRounds, ThesisTopics, InternshipRounds, CourseEnrollments khi Stage3 bật |
| Admin: phân công GV-03 | `/Admin/Supervision`, `/Quota`, `/Preview`, `/Review/{token}`, `/Confirm/{token}`, `/Template`, `/Export`, `/History/{id}` | [SupervisionController](Areas/Admin/Controllers/SupervisionController.cs) | [Index](Areas/Admin/Views/Supervision/Index.cshtml), [Review](Areas/Admin/Views/Supervision/Review.cshtml), [History](Areas/Admin/Views/Supervision/History.cshtml) | [SupervisionService](Areas/Admin/Services/SupervisionService.cs), [preview store](Areas/Admin/Services/SupervisionPreviewStore.cs) | [SupervisionModels](Areas/Admin/ViewModels/SupervisionModels.cs) | CourseEnrollments, RoundLecturerQuotas, Lecturers, Students, AuditLogs, Notifications; dự kiến mã hóa riêng, không sinh enrollment/nhóm |
| Student/Lecturer: hướng dẫn được phân công | `/Student/Supervision`, `/Lecturer/Supervision` | [Student](Features/Student/Controllers/StudentSupervisionController.cs), [Lecturer](Features/Lecturer/Controllers/LecturerSupervisionController.cs) | [Shared Supervision](Features/Shared/Views/Supervision/Index.cshtml) | SupervisionService.MineAsync, [draft store](Features/Shared/Services/SupervisionDraftStore.cs) | MySupervisionRow | Chỉ đọc theo authenticated UserId; tách rõ chính thức, PDF và bổ sung trình diễn, không cấp quyền thực hiện từ dự kiến |
| Admin: duyệt đề tài | `/Admin/ThesisTopics` | [ThesisTopicsController.cs](Areas/Admin/Controllers/ThesisTopicsController.cs)<br>[ThesisTopicControllerBase.cs](Features/Thesis/Controllers/ThesisTopicControllerBase.cs) | [Index.cshtml](Features/Thesis/Views/ThesisTopics/Index.cshtml)<br>[Details.cshtml](Features/Thesis/Views/ThesisTopics/Details.cshtml) | [ThesisTopicService.cs](Features/Thesis/Services/ThesisTopicService.cs) | [ThesisTopicViewModels.cs](Features/Thesis/ViewModels/ThesisTopicViewModels.cs) | ThesisTopics, ThesisRounds, Lecturers, Departments, AuditLogs, Notifications |
| Admin: ghép nguyện vọng, phân công hướng dẫn/phản biện | `/Admin/ThesisWorkflow; /Admin/ThesisWorkflow/Matching/{roundId}; /Admin/ThesisWorkflow/Assignment/{id}` | [ThesisWorkflowController.cs](Areas/Admin/Controllers/ThesisWorkflowController.cs)<br>[ThesisWorkflowControllerBase.cs](Features/Thesis/Controllers/ThesisWorkflowControllerBase.cs) | [Index.cshtml](Features/Thesis/Views/ThesisWorkflow/Index.cshtml)<br>[Matching.cshtml](Features/Thesis/Views/ThesisWorkflow/Matching.cshtml)<br>[Assignment.cshtml](Features/Thesis/Views/ThesisWorkflow/Assignment.cshtml) | [ThesisMatchingService.cs](Features/Thesis/Services/ThesisMatchingService.cs)<br>[ThesisAssignmentService.cs](Features/Thesis/Services/ThesisAssignmentService.cs)<br>[ThesisEligibilityPolicy.cs](Features/Thesis/Services/ThesisEligibilityPolicy.cs) | [ThesisWorkflowViewModels.cs](Features/Thesis/ViewModels/ThesisWorkflowViewModels.cs)<br>[ThesisMatchingViewModels.cs](Features/Thesis/ViewModels/ThesisMatchingViewModels.cs) | ThesisGroups, ThesisGroupMembers, ThesisRegistrations, ThesisTopics, ThesisRounds, Students, Lecturers, AuditLogs, Notifications |
| Admin: mốc và tiến độ nhóm | `/Admin/ThesisWorkflow/Milestones/{roundId}; /Admin/ThesisWorkflow/Progress/{roundId}` | [ThesisWorkflowController.cs](Areas/Admin/Controllers/ThesisWorkflowController.cs) | [Milestones.cshtml](Features/Thesis/Views/ThesisWorkflow/Milestones.cshtml)<br>[Progress.cshtml](Features/Thesis/Views/ThesisWorkflow/Progress.cshtml) | [ThesisMilestoneService.cs](Features/Thesis/Services/ThesisMilestoneService.cs)<br>[ThesisReportService.cs](Features/Thesis/Services/ThesisReportService.cs) | [ThesisWorkflowViewModels.cs](Features/Thesis/ViewModels/ThesisWorkflowViewModels.cs) | ThesisMilestones, ThesisSubmissions, SubmissionFeedbacks, ThesisGroups, AuditLogs |
| Admin: rubric và tiêu chí | `/Admin/Rubrics` | [RubricsController.cs](Areas/Admin/Controllers/RubricsController.cs) | [Index.cshtml](Features/Evaluation/Views/Rubrics/Index.cshtml)<br>[Form.cshtml](Features/Evaluation/Views/Rubrics/Form.cshtml)<br>[Details.cshtml](Features/Evaluation/Views/Rubrics/Details.cshtml) | [RubricService.cs](Features/Evaluation/Services/RubricService.cs)<br>[GradingRules.cs](Features/Evaluation/Services/GradingRules.cs) | [GradingViewModels.cs](Features/Evaluation/ViewModels/GradingViewModels.cs) | RubricTemplates, RubricCriteria, Evaluations, AuditLogs |
| Admin: xem phiếu và tổng hợp/công bố/thu hồi điểm | `/Admin/Evaluations; /Admin/FinalResults` | [EvaluationsController.cs](Areas/Admin/Controllers/EvaluationsController.cs)<br>[FinalResultsController.cs](Areas/Admin/Controllers/FinalResultsController.cs) | [Index.cshtml](Features/Evaluation/Views/Evaluations/Index.cshtml)<br>[Index.cshtml](Areas/Admin/Views/FinalResults/Index.cshtml)<br>[Preview.cshtml](Areas/Admin/Views/FinalResults/Preview.cshtml) | [EvaluationService.cs](Features/Evaluation/Services/EvaluationService.cs)<br>[FinalResultService.cs](Features/Evaluation/Services/FinalResultService.cs)<br>[FinalResultPolicy.cs](Features/Evaluation/Services/FinalResultPolicy.cs) | [GradingViewModels.cs](Features/Evaluation/ViewModels/GradingViewModels.cs)<br>[FinalResultViewModels.cs](Features/Evaluation/ViewModels/FinalResultViewModels.cs) | Evaluations, EvaluationScores, RubricTemplates, RubricCriteria, InternshipPlacements, ThesisGroups, ThesisGroupMembers, AuditLogs, Notifications |
| Admin: báo cáo Excel | `/Admin/Reports` | [ReportsController.cs](Areas/Admin/Controllers/ReportsController.cs) | [Index.cshtml](Areas/Admin/Views/Reports/Index.cshtml) | [AdminReportingService.cs](Areas/Admin/Services/AdminReportingService.cs) | [ReportingViewModels.cs](Areas/Admin/ViewModels/ReportingViewModels.cs) | Các bảng thực tập/khóa luận/đánh giá; tổng hợp theo bộ lọc, không có bảng báo cáo mới |
| Admin: gửi thông báo | `/Admin/Notifications` | [NotificationsController.cs](Areas/Admin/Controllers/NotificationsController.cs) | [Index.cshtml](Areas/Admin/Views/Notifications/Index.cshtml)<br>[Create.cshtml](Areas/Admin/Views/Notifications/Create.cshtml)<br>[Preview.cshtml](Areas/Admin/Views/Notifications/Preview.cshtml) | [NotificationBroadcastService.cs](Features/Notifications/Services/NotificationBroadcastService.cs)<br>[NotificationRecipientResolver.cs](Features/Notifications/Services/NotificationRecipientResolver.cs) | [NotificationBroadcastViewModels.cs](Features/Notifications/ViewModels/NotificationBroadcastViewModels.cs) | Notifications, AuditLogs, Users, UserRoles và bảng xác định người nhận |
| Dashboard sinh viên | `/Student` | [StudentController.cs](Features/Student/Controllers/StudentController.cs) | [RoleDashboard.cshtml](Views/Shared/RoleDashboard.cshtml)<br>[_DashboardOverview.cshtml](Views/Shared/_DashboardOverview.cshtml) | [DashboardService.cs](Features/Shared/Services/DashboardService.cs) | [DashboardViewModels.cs](Features/Shared/ViewModels/DashboardViewModels.cs) | Users và dữ liệu hồ sơ/thực tập/khóa luận theo vai trò và người sở hữu |
| Dashboard giảng viên | `/Lecturer` | [LecturerController.cs](Features/Lecturer/Controllers/LecturerController.cs) | [RoleDashboard.cshtml](Views/Shared/RoleDashboard.cshtml)<br>[_DashboardOverview.cshtml](Views/Shared/_DashboardOverview.cshtml) | [DashboardService.cs](Features/Shared/Services/DashboardService.cs) | [DashboardViewModels.cs](Features/Shared/ViewModels/DashboardViewModels.cs) | Users và dữ liệu hồ sơ/thực tập/khóa luận theo vai trò và người sở hữu |
| Dashboard doanh nghiệp | `/Employer` | [EmployerController.cs](Features/Employer/Controllers/EmployerController.cs) | [RoleDashboard.cshtml](Views/Shared/RoleDashboard.cshtml)<br>[_DashboardOverview.cshtml](Views/Shared/_DashboardOverview.cshtml) | [DashboardService.cs](Features/Shared/Services/DashboardService.cs) | [DashboardViewModels.cs](Features/Shared/ViewModels/DashboardViewModels.cs) | Users và dữ liệu hồ sơ/thực tập/khóa luận theo vai trò và người sở hữu |
| Student: CV mặc định | `/Student/Cv; /Student/Cv/Download` | [StudentCvController.cs](Features/Student/Controllers/StudentCvController.cs) | [Index.cshtml](Features/Student/Views/StudentCv/Index.cshtml) | [StudentCvService.cs](Features/Student/Services/StudentCvService.cs)<br>[PrivateInternshipFiles.cs](Features/Internship/Services/PrivateInternshipFiles.cs) | [StudentCvForm.cs](Features/Student/ViewModels/StudentCvForm.cs) | Students.DefaultCvUrl, InternshipApplications.CvUrl; tệp riêng ngoài wwwroot |
| Student: tìm tin, ứng tuyển và rút hồ sơ | `/Student/Internships; /Student/Internships/Apply/{id}; /Student/Internships/Applications` | [StudentInternshipsController.cs](Features/Student/Controllers/StudentInternshipsController.cs) | [Positions.cshtml](Features/Internship/Views/Internships/Positions.cshtml)<br>[Position.cshtml](Features/Internship/Views/Internships/Position.cshtml)<br>[ApplicationForm.cshtml](Features/Internship/Views/Internships/ApplicationForm.cshtml)<br>[Applications.cshtml](Features/Internship/Views/Internships/Applications.cshtml) | [InternshipRecruitmentService.cs](Features/Internship/Services/InternshipRecruitmentService.cs)<br>[InternshipSupport.cs](Features/Internship/Services/InternshipSupport.cs) | [InternshipViewModels.cs](Features/Internship/ViewModels/InternshipViewModels.cs) | InternshipPositions, InternshipApplications, InternshipRounds, Students, InternshipPlacements, AuditLogs, Notifications |
| Student: nhật ký và báo cáo thực tập | `/Student/Internships/Placements; /Student/Internships/Placement/{id}` | [StudentInternshipsController.cs](Features/Student/Controllers/StudentInternshipsController.cs)<br>[InternshipFilesController.cs](Features/Internship/Controllers/InternshipFilesController.cs) | [Placement.cshtml](Features/Internship/Views/Internships/Placement.cshtml)<br>[DiaryForm.cshtml](Features/Internship/Views/Internships/DiaryForm.cshtml)<br>[ReportForm.cshtml](Features/Internship/Views/Internships/ReportForm.cshtml) | [InternshipPlacementService.cs](Features/Internship/Services/InternshipPlacementService.cs)<br>[PrivateInternshipFiles.cs](Features/Internship/Services/PrivateInternshipFiles.cs) | [InternshipViewModels.cs](Features/Internship/ViewModels/InternshipViewModels.cs) | InternshipPlacements, InternshipDiaries, InternshipReports, SubmissionFeedbacks, AuditLogs, Notifications |
| Student: nhóm khóa luận và đại diện | `/Student/ThesisGroups` | [StudentThesisGroupsController.cs](Features/Student/Controllers/StudentThesisGroupsController.cs) | [Index.cshtml](Features/Thesis/Views/ThesisGroups/Index.cshtml)<br>[Details.cshtml](Features/Thesis/Views/ThesisGroups/Details.cshtml) | [ThesisGroupService.cs](Features/Thesis/Services/ThesisGroupService.cs)<br>[ThesisGroupRules.cs](Features/Thesis/Services/ThesisGroupRules.cs) | [ThesisGroupViewModels.cs](Features/Thesis/ViewModels/ThesisGroupViewModels.cs) | ThesisGroups, ThesisGroupMembers, ThesisRounds, Students, AuditLogs, Notifications |
| Student: nguyện vọng và điều kiện học vụ | `/Student/Thesis; /Student/Thesis/Preferences/{id}` | [StudentThesisController.cs](Features/Student/Controllers/StudentThesisController.cs) | [Preferences.cshtml](Features/Thesis/Views/ThesisWorkflow/Preferences.cshtml)<br>[_Academic.cshtml](Features/Thesis/Views/ThesisWorkflow/_Academic.cshtml) | [ThesisRegistrationService.cs](Features/Thesis/Services/ThesisRegistrationService.cs)<br>[ThesisEligibilityPolicy.cs](Features/Thesis/Services/ThesisEligibilityPolicy.cs) | [ThesisWorkflowViewModels.cs](Features/Thesis/ViewModels/ThesisWorkflowViewModels.cs) | ThesisRegistrations, ThesisGroups, ThesisGroupMembers, ThesisTopics, ThesisRounds, Students; nguồn xác minh hiện chưa tích hợp bảng mới |
| Student: đại diện nộp báo cáo chung của nhóm | `/Student/Thesis/Reports/{id}` | [StudentThesisController.cs](Features/Student/Controllers/StudentThesisController.cs) | [Reports.cshtml](Features/Thesis/Views/ThesisWorkflow/Reports.cshtml) | [ThesisReportService.cs](Features/Thesis/Services/ThesisReportService.cs)<br>[PrivateThesisFiles.cs](Features/Thesis/Services/PrivateThesisFiles.cs) | [ThesisWorkflowViewModels.cs](Features/Thesis/ViewModels/ThesisWorkflowViewModels.cs) | ThesisSubmissions, ThesisMilestones, ThesisGroups, ThesisGroupMembers, SubmissionFeedbacks, AuditLogs, Notifications |
| Student: kết quả đã công bố và tải | `/Student/Results; /Student/Results/{module}/{id}; /Student/Results/{module}/{id}/Download` | [StudentResultsController.cs](Features/Student/Controllers/StudentResultsController.cs) | [Student.cshtml](Features/Evaluation/Views/Evaluations/Student.cshtml)<br>[Published.cshtml](Features/Evaluation/Views/Evaluations/Published.cshtml)<br>[_Components.cshtml](Features/Evaluation/Views/FinalResults/_Components.cshtml) | [FinalResultService.cs](Features/Evaluation/Services/FinalResultService.cs)<br>[FinalResultPolicy.cs](Features/Evaluation/Services/FinalResultPolicy.cs) | [FinalResultViewModels.cs](Features/Evaluation/ViewModels/FinalResultViewModels.cs) | Evaluations, EvaluationScores, InternshipPlacements, ThesisGroups, ThesisGroupMembers, AuditLogs |
| Lecturer: đề xuất đề tài | `/Lecturer/ThesisTopics` | [LecturerThesisTopicsController.cs](Features/Lecturer/Controllers/LecturerThesisTopicsController.cs) | [Index.cshtml](Features/Thesis/Views/ThesisTopics/Index.cshtml)<br>[Form.cshtml](Features/Thesis/Views/ThesisTopics/Form.cshtml)<br>[Details.cshtml](Features/Thesis/Views/ThesisTopics/Details.cshtml) | [ThesisTopicService.cs](Features/Thesis/Services/ThesisTopicService.cs) | [ThesisTopicViewModels.cs](Features/Thesis/ViewModels/ThesisTopicViewModels.cs) | ThesisTopics, ThesisRounds, Lecturers, AuditLogs, Notifications |
| Lecturer: hướng dẫn và phản hồi thực tập | `/Lecturer/Internships; /Lecturer/Internships/Placement/{id}` | [LecturerInternshipsController.cs](Features/Lecturer/Controllers/LecturerInternshipsController.cs) | [Placements.cshtml](Features/Internship/Views/Internships/Placements.cshtml)<br>[Placement.cshtml](Features/Internship/Views/Internships/Placement.cshtml) | [InternshipPlacementService.cs](Features/Internship/Services/InternshipPlacementService.cs) | [InternshipViewModels.cs](Features/Internship/ViewModels/InternshipViewModels.cs) | InternshipPlacements, InternshipDiaries, InternshipReports, SubmissionFeedbacks, AuditLogs, Notifications |
| Lecturer: nhóm được phân công, báo cáo và phản hồi | `/Lecturer/Thesis; /Lecturer/Thesis/Reports/{id}` | [LecturerThesisController.cs](Features/Lecturer/Controllers/LecturerThesisController.cs) | [Index.cshtml](Features/Thesis/Views/ThesisWorkflow/Index.cshtml)<br>[Reports.cshtml](Features/Thesis/Views/ThesisWorkflow/Reports.cshtml) | [ThesisAssignmentService.cs](Features/Thesis/Services/ThesisAssignmentService.cs)<br>[ThesisReportService.cs](Features/Thesis/Services/ThesisReportService.cs) | [ThesisWorkflowViewModels.cs](Features/Thesis/ViewModels/ThesisWorkflowViewModels.cs) | ThesisGroups, ThesisGroupMembers, ThesisSubmissions, ThesisMilestones, SubmissionFeedbacks, AuditLogs, Notifications |
| Lecturer: chấm thực tập, hướng dẫn và phản biện | `/Lecturer/Evaluations; /Lecturer/Evaluations/Grade` | [LecturerEvaluationsController.cs](Features/Lecturer/Controllers/LecturerEvaluationsController.cs)<br>[EvaluationControllerBase.cs](Features/Evaluation/Controllers/EvaluationControllerBase.cs) | [Select.cshtml](Features/Evaluation/Views/Evaluations/Select.cshtml)<br>[Grade.cshtml](Features/Evaluation/Views/Evaluations/Grade.cshtml)<br>[Details.cshtml](Features/Evaluation/Views/Evaluations/Details.cshtml) | [EvaluationService.cs](Features/Evaluation/Services/EvaluationService.cs)<br>[GradingRules.cs](Features/Evaluation/Services/GradingRules.cs) | [GradingViewModels.cs](Features/Evaluation/ViewModels/GradingViewModels.cs) | Evaluations, EvaluationScores, RubricTemplates, RubricCriteria, InternshipPlacements, ThesisGroups, ThesisGroupMembers, AuditLogs |
| Employer: đăng/sửa/gửi lại tin | `/Employer/Internships; /Employer/Internships/Create; /Employer/Internships/Edit/{id}` | [EmployerInternshipsController.cs](Features/Employer/Controllers/EmployerInternshipsController.cs) | [Positions.cshtml](Features/Internship/Views/Internships/Positions.cshtml)<br>[PositionForm.cshtml](Features/Internship/Views/Internships/PositionForm.cshtml) | [InternshipRecruitmentService.cs](Features/Internship/Services/InternshipRecruitmentService.cs) | [InternshipViewModels.cs](Features/Internship/ViewModels/InternshipViewModels.cs) | InternshipPositions, InternshipRounds, Companies, AuditLogs, Notifications |
| Employer: xem CV, nhận/từ chối ứng viên | `/Employer/Internships/Applications; POST /Employer/Internships/Decide/{id}; /InternshipFiles/cv/{id}` | [EmployerInternshipsController.cs](Features/Employer/Controllers/EmployerInternshipsController.cs)<br>[InternshipFilesController.cs](Features/Internship/Controllers/InternshipFilesController.cs) | [Applications.cshtml](Features/Internship/Views/Internships/Applications.cshtml) | [InternshipRecruitmentService.cs](Features/Internship/Services/InternshipRecruitmentService.cs)<br>[PrivateInternshipFiles.cs](Features/Internship/Services/PrivateInternshipFiles.cs) | [InternshipViewModels.cs](Features/Internship/ViewModels/InternshipViewModels.cs) | InternshipApplications, InternshipPositions, InternshipPlacements, Companies, Students, AuditLogs, Notifications |
| Employer: xác nhận nhật ký, phản hồi báo cáo | `/Employer/Internships/Placements; /Employer/Internships/Placement/{id}` | [EmployerInternshipsController.cs](Features/Employer/Controllers/EmployerInternshipsController.cs) | [Placements.cshtml](Features/Internship/Views/Internships/Placements.cshtml)<br>[Placement.cshtml](Features/Internship/Views/Internships/Placement.cshtml) | [InternshipPlacementService.cs](Features/Internship/Services/InternshipPlacementService.cs) | [InternshipViewModels.cs](Features/Internship/ViewModels/InternshipViewModels.cs) | InternshipPlacements, InternshipDiaries, InternshipReports, SubmissionFeedbacks, AuditLogs, Notifications |
| Employer: đánh giá thực tập | `/Employer/Evaluations; /Employer/Evaluations/Grade` | [EmployerEvaluationsController.cs](Features/Employer/Controllers/EmployerEvaluationsController.cs)<br>[EvaluationControllerBase.cs](Features/Evaluation/Controllers/EvaluationControllerBase.cs) | [Select.cshtml](Features/Evaluation/Views/Evaluations/Select.cshtml)<br>[Grade.cshtml](Features/Evaluation/Views/Evaluations/Grade.cshtml)<br>[Details.cshtml](Features/Evaluation/Views/Evaluations/Details.cshtml) | [EvaluationService.cs](Features/Evaluation/Services/EvaluationService.cs)<br>[GradingRules.cs](Features/Evaluation/Services/GradingRules.cs) | [GradingViewModels.cs](Features/Evaluation/ViewModels/GradingViewModels.cs) | Evaluations, EvaluationScores, RubricTemplates, RubricCriteria, InternshipPlacements, Companies, AuditLogs |
| Thông báo, chuông, đọc/chưa đọc và realtime | `/Notifications; /Notifications/Summary; /hubs/notifications` | [NotificationsController.cs](Features/Notifications/Controllers/NotificationsController.cs)<br>[NotificationHub.cs](Features/Notifications/Hubs/NotificationHub.cs) | [Index.cshtml](Features/Notifications/Views/Notifications/Index.cshtml)<br>[Default.cshtml](Views/Shared/Components/NotificationBadge/Default.cshtml) | [NotificationService.cs](Features/Notifications/Services/NotificationService.cs)<br>[NotificationWriter.cs](Features/Notifications/Services/NotificationWriter.cs)<br>[NotificationEvents.cs](Features/Notifications/Services/NotificationEvents.cs)<br>[NotificationRealtimeDispatcher.cs](Features/Notifications/Services/NotificationRealtimeDispatcher.cs)<br>[NotificationDispatchLedger.cs](Features/Notifications/Services/NotificationDispatchLedger.cs)<br>[DeadlineReminderService.cs](Features/Notifications/Services/DeadlineReminderService.cs) | [NotificationViewModels.cs](Features/Notifications/ViewModels/NotificationViewModels.cs) | Notifications, AuditLogs và bảng nghiệp vụ để xác định người nhận/hạn; worker theo cấu hình hiện hữu |
| Trang công khai, hướng dẫn và lỗi HTTP | `/; /Home/About; /Home/Guide; /Home/StatusPage; /Home/Error` | [HomeController.cs](Features/Shared/Controllers/HomeController.cs) | [Index.cshtml](Features/Shared/Views/Home/Index.cshtml)<br>[About.cshtml](Features/Shared/Views/Home/About.cshtml)<br>[Guide.cshtml](Features/Shared/Views/Home/Guide.cshtml)<br>[StatusPage.cshtml](Features/Shared/Views/Home/StatusPage.cshtml)<br>[Error.cshtml](Views/Shared/Error.cshtml) | — | [ErrorViewModel.cs](Features/Shared/ViewModels/ErrorViewModel.cs)<br>[PortalNavigation.cs](Features/Shared/ViewModels/PortalNavigation.cs) | Không cần bảng cho nội dung tĩnh; cookie có thể kiểm tra phiên |

## Dùng chung và tên dễ nhầm

- `Views/Shared/_DashboardLayout.cshtml`, `_DashboardSidebar.cshtml`, header,
  footer, `RoleDashboard.cshtml`, `_DashboardOverview.cshtml` phục vụ nhiều vai
  trò. Admin có adapter `_AdminLayout` trỏ về layout chung; giữ để bảo toàn lookup.
- `_Layout`/`_AuthLayout` dùng Boldo; dashboard dùng Gentelella. Giữ partial
  `_Header`, `_Footer`, `_PortalActions`, `_ValidationScriptsPartial` và component
  `Views/Shared/Components/NotificationBadge/Default.cshtml` theo convention MVC.
- `DashboardService` và `ManagementSupport` ở Features/Shared vì được nhiều nhóm
  dùng. `AppRoles`, các filter/cookie ở Security áp dụng xuyên vai trò.
- `RegistrationService` trong Account xử lý Employer đăng ký và Admin xét duyệt;
  `ThesisRegistrationService` trong Thesis xử lý nguyện vọng khóa luận. Hai lớp
  có mục đích khác nhau, không gộp hoặc xóa vì cùng có chữ Registration.
- `AccountService` xác thực/đổi mật khẩu; `AdminAccountService` quản trị hồ sơ;
  `StudentAccountService` cấp Student/import/bàn giao. Giữ từng trách nhiệm.
- `EvaluationService` lưu phiếu thành phần; `FinalResultService` tổng hợp/công bố;
  `ThesisReportService` xử lý báo cáo nhóm, không phải dịch vụ chấm điểm.
- Các `_Feedback` nằm ở các module khác nhau nhận model và TempData khác nhau.
  Các view/adapter Admin cũ vẫn được giữ; không coi tên giống nhau là code thừa.
- Entity và DbContext ở vị trí cũ để giữ mapping Database First thống nhất.
  CSS/JS ở URL cũ để giữ cache/reference template; tra bảng CSS trong hướng dẫn.

## Phụ thuộc và kiểm tra

Luồng chính: Controller theo vai trò → service nghiệp vụ dùng chung → DbContext;
ViewModel phục vụ form, Razor dùng layout/partial; ghi nghiệp vụ có notification
event/ledger/filter như trước. `Program.cs` vẫn đăng ký từng service với lifetime
cũ và các route cũ, chỉ thêm vị trí tìm view trong Features.

Hợp đồng action trước tái cấu trúc lưu trong
[mvc-contract.json](tests/Completion.Checks/mvc-contract.json), được đối chiếu bởi
[SourceOrganizationChecks.cs](tests/Completion.Checks/SourceOrganizationChecks.cs).
Kiểm tra này so route, verb, quyền, filter, binding và khả năng tìm view biên dịch;
các suite HTTP/Chrome kiểm render, form, menu và tài nguyên thực tế.
Lệnh chuẩn: [testing.md](docs/testing.md). Kết quả thực chạy và phần chưa kiểm chứng
của lượt này được ghi ở đầu [README](README.md).

Điểm vào mới: `/Student/AcademicEligibility?module=Internship&roundId={id}` (Thesis tương tự), chỉ GET/Student; view `Features/Student/Views/AcademicEligibility/Index.cshtml`, model `Features/Student/ViewModels/AcademicEligibilityViewModel.cs`. Controller lấy UserId từ cookie; không nhận ID sinh viên cần xem.
