# Thiết kế Giai đoạn 3 từ b9d2f01 — trình phê duyệt

Phạm vi: GV-01, GV-02 và kiểm tra GPA + danh sách học phần chính thức. Đây là
**một phương án được khuyến nghị**, không phải nhiều lựa chọn. SQL mới chỉ được
soạn tại [Stage3 DRAFT](../database/proposals/20261128_Stage3_CourseEnrollments_DRAFT.sql),
chưa chạy, chưa kiểm chứng native, chưa được áp dụng hay đưa vào EF mapping.

## Kết luận rà soát 30 bảng hiện có

Đối chiếu 30 entity, DoAnDbContext, baseline sạch, service quản lý danh mục/đợt,
nguyện vọng, tiếp nhận, nguồn điều kiện và preview. Không truy vấn database chính.
Số bảng/cột dưới đây là bằng chứng từ source, không thay thế kiểm tra metadata
SQL Server sau khi được cấp phép.

| Nhóm bảng đã đối chiếu | Quyết định |
| --- | --- |
| Users, Roles, UserRoles, Students, Lecturers, Companies | Giữ nguyên mô hình bốn tác nhân. Students lưu GPA và tín chỉ tích lũy, không có chương trình chính thức hoặc đăng ký học phần. Chỉ đề xuất thêm một FK nullable TrainingProgramVersionId vào Students; không tạo tài khoản, sửa GPA/password/credits khi nhập học phần. |
| Departments, Majors, Classes, AcademicTerms | Dùng lại khoa/ngành/lớp/học kỳ. Classes.CohortYear varchar(20) nullable là nhãn chưa đối chiếu, không phải danh mục khóa. AcademicYear là năm học, không phải khóa đào tạo. Không thêm CohortId vào cả Classes và Students vì chương trình hiện tại đã xác định khóa/ngành; tránh hai nguồn mapping mâu thuẫn. |
| InternshipRounds, InternshipPositions, InternshipApplications, InternshipPlacements, InternshipDiaries, InternshipReports | Dùng lại đợt và quá trình thực tập. Applications là hồ sơ ứng tuyển; Placements là phân công/tiếp nhận, không phải danh sách học phần. Unique Student+Round của placement không thay unique của enrollment; tuyển dụng vẫn là kênh hỗ trợ. |
| ThesisRounds, ThesisTopics, ThesisGroups, ThesisGroupMembers, ThesisRegistrations, ThesisMilestones, ThesisSubmissions | Dùng lại đợt/đề tài/nhóm/nguyện vọng/mốc/báo cáo. ThesisRegistrations là nguyện vọng đề tài theo nhóm, không phải đăng ký học phần từng sinh viên. Không thêm cột học phần vào nhóm để thay danh sách chính thức; một đại diện vẫn nộp báo cáo chung. |
| RubricTemplates, RubricCriteria, Evaluations, EvaluationScores, SubmissionFeedbacks | Giữ nguyên đánh giá/điểm/phản hồi. Không đổi công thức, trọng số, quota, template hoặc dữ liệu đã chấm. |
| Notifications, AuditLogs | Dùng lại thông báo và audit. AuditLogs không thay bảng enrollment vì không có FK/unique Student+Round và truy vấn lịch sử khác truy vấn nghiệp vụ. Audit giữ sự kiện tiếp nhận/thay đổi, không chứa nguyên Excel/dữ liệu cá nhân không cần thiết. |

## Phương án cuối cùng: 5 bảng, chỉ thêm 1 cột nghiệp vụ vào bảng cũ

Giữ đúng 5 thực thể vì mỗi thực thể có vòng đời/khóa riêng. Không thêm bảng
TrainingPrograms riêng, bảng dòng preview, bảng sự kiện enrollment hoặc bảng
xác minh nợ môn. Tổng sau khi được duyệt và áp dụng Giai đoạn 3 là **35 bảng**;
các bảng của giai đoạn sau không thuộc script này.

| Bảng | Nghiệp vụ và lý do không thể chỉ thêm cột vào bảng cũ | Quan hệ/lịch sử |
| --- | --- | --- |
| TrainingCohorts | Danh mục khóa ổn định, dùng chung nhiều ngành/chương trình. CohortYear ở Classes là text không có PK/FK và có thể trống. Thêm nhãn vào Students không quản lý được danh mục chung. | CohortCode unique varchar(20), Name nvarchar(100), IsActive, creator/UTC, rowversion. Khóa đã có chương trình không đổi mã; không suy hoặc tự backfill K63. |
| TrainingProgramVersions | Hai số tín chỉ thuộc chương trình+khóa+ngành+phiên bản, không thuộc mỗi sinh viên/lớp/đợt. Thêm vào Majors hoặc Students sẽ lặp dữ liệu và sửa lịch sử. | CohortId/MajorId FK; ProgramCode, VersionNumber unique trong khóa/ngành; credits decimal(5,2) nullable khi Draft, dương khi Approved; tổng computed decimal(6,2). Draft → Approved → Retired; nội dung đã duyệt bất biến, tạo version mới khi sửa. Không hardcode 4/8. |
| RoundTrainingScopes | Quan hệ một đợt với một hoặc nhiều chương trình đã duyệt; hai đợt có cùng số ID vẫn khác loại. Chỉ thêm một ProgramId vào đợt sẽ làm mất quan hệ nhiều phạm vi. | FK ProgramVersion và đúng một FK InternshipRound/ThesisRound (XOR), unique đợt+program. Scope được phê duyệt khi tạo và bất biến. Không chép CohortId/MajorId/DepartmentId/ProgramCode vào scope; suy từ quan hệ. |
| CourseEnrollmentBatches | Biên nhận nguồn, người/thời điểm tiếp nhận và xác nhận cho Excel hoặc bổ sung thủ công. Không lặp nguồn/hashes trên hàng nghìn dòng và không dùng AuditLogs làm FK cha. | Một batch thuộc một scope; SourceReference, SHA256, InputKind, ReceivedBy/At, ConfirmedBy/At, ConfirmationKey unique, fingerprint. Chỉ persist khi xác nhận; không bảng preview, không status thừa, số dòng tính từ enrollment. Batch đã xác nhận bất biến. |
| CourseEnrollments | Quan hệ sinh viên-đợt độc lập với cấp tài khoản/ứng tuyển/nhóm. Không bảng nào đang có đúng nghĩa và ràng buộc này. | StudentId, ScopeId, BatchId, một trong hai FK đợt; unique Student+InternshipRound và Student+ThesisRound kể cả đã rút. Composite FK buộc batch/scope/đợt khớp. Không chép tên/lớp/GPA/tín chỉ hay người/ngày xác nhận từ batch. Enrolled/Withdrawn, rowversion; không xóa/ghi đè nguồn hoặc tự khôi phục. |

**Một cột thêm:** Students.TrainingProgramVersionId int NULL FK tới chương trình
đã duyệt, có index. Khóa và ngành của mapping được xác định từ program; Class.Major
phải khớp. Không thêm FK CohortId trùng nguồn. Chuyển chương trình là tác vụ Admin
riêng có preview/audit sau duyệt, không phải tác dụng phụ của nhập học phần.
Không tự gán chương trình cho 318 tài khoản hoặc đọc mã lớp để đoán khóa.

Enrollment đóng băng chương trình bằng scope. Mapping Student hiện tại có thể
được điều chỉnh có thẩm quyền sau này mà không đổi FK của enrollment cũ hoặc
điểm đã công bố. Khi thao tác mới, nguồn điều kiện đối chiếu mapping hiện tại
với scope; không lấy một enrollment cũ của chương trình khác để cấp quyền.

## Chuẩn hóa và tính toàn vẹn

- Mô tả khóa/ngành/chương trình/khoa và hai số tín chỉ chỉ lưu tại đúng chủ thể;
  không lưu chuỗi/JSON chứa danh sách ID. Không đưa GPA/tên/email vào các bảng mới.
- Batch chỉ lưu ScopeId, không lặp FK đợt. Enrollment giữ trực tiếp FK đợt làm
  khóa nghiệp vụ Student+Round; ScopeId là cột kiểm soát composite FK cần thiết
  để unique xuyên nhiều chương trình và ngăn ghép nhầm batch/scope. Không để các
  khóa này độc lập trôi khỏi nhau.
- FK/XOR/UNIQUE/CHECK xử lý quan hệ, trạng thái, độ chính xác và duplicate. Các
  điều kiện liên bảng mà CHECK không biểu diễn được dùng guard trigger theo tập:
  scope-program cùng khoa với đợt, Student-program cùng ngành với lớp, bất biến
  chương trình/scope/batch/enrollment. Cập nhật bảng cha Majors/Classes/Rounds cũng
  được kiểm để không làm trôi phạm vi sau khi thêm scope. Trigger không sửa dữ liệu,
  không tính GPA/điểm và không tạo audit thay service.
- Unique/hash/ConfirmationKey chặn hai Admin nhận lại cùng nguồn hoặc cùng
  sinh viên/đợt; service vẫn kiểm trùng trước để trả lỗi rõ ràng. SQL Server riêng
  phải kiểm tranh chấp thật, không suy từ SQLite.
- Không cascade xóa nguồn/lịch sử. Batch/enrollment ghi cùng AuditLogs trong
  transaction Serializable và khóa nghiệp vụ dùng chung. SQL không tự sinh
  người duyệt hoặc cấp quyền. Ứng dụng kiểm Admin tại Controller và Service.
- GPA dưới 2.0 **không bị loại khỏi danh sách chính thức**: không có CHECK hay
  trigger từ chối enrollment vì GPA. Kết quả đủ điều kiện tham gia được kiểm riêng.

## Luồng và giao diện sau khi schema được duyệt

### Tương thích EF Core và chi phí bảo trì

SQL DRAFT có 10 guard trigger: 5 trên bảng mới, 5 trên Students, Classes,
Majors, InternshipRounds và ThesisRounds. Đây là thay đổi hành vi ghi trên
bảng cũ, cần kiểm hồi quy riêng; không chỉ có cột FK mới. Chọn guard theo tập
để giữ một nguồn khóa/ngành/khoa và khóa nội dung lịch sử. Đổi lại, DBA phải
kiểm đồng thời, deadlock và cập nhật bảng cha; không coi trigger thay service.

EF Core SQL Server dùng OUTPUT khi SaveChanges; bảng có trigger cần cấu hình
`ToTable(table => table.UseSqlOutputClause(false))` cho đúng 10 bảng này sau
khi schema thử được kiểm chứng. Cần kiểm lấy ID, refresh rowversion và lỗi
concurrency bằng provider SQL Server thật. Không tự thêm mapping vào ứng dụng
hiện tại khi schema chưa được duyệt. Tham chiếu:
[Microsoft — SaveChanges, triggers and OUTPUT](https://learn.microsoft.com/en-us/ef/core/providers/sql-server/misc#savechanges-triggers-and-the-output-clause).

Không mở writer với bản app cũ sau khi bật trigger; chuẩn bị release tương
thích và bảo trì có cửa sổ. Rollback ứng dụng vẫn cần giữ cấu hình OUTPUT
tương thích trigger, hoặc duy trì chế độ chỉ đọc chờ sửa tiến được duyệt.

```mermaid
flowchart LR
    A[Khóa đào tạo] --> B[Chương trình theo ngành, phiên bản và tín chỉ]
    B --> C[Phê duyệt chương trình]
    C --> D[Phạm vi chương trình của đợt]
    C --> M[Ánh xạ Student từ danh sách có thẩm quyền]
    D --> E[Excel hoặc bổ sung MSSV thủ công]
    M --> E
    E --> F[Đối chiếu, lỗi và cảnh báo GPA]
    F --> G[Admin xác nhận tiếp nhận]
    G --> H[Batch, enrollment, audit cùng transaction]
    H --> I[Danh sách chính thức và xuất đối chiếu]
    H --> J[Student xem học phần, tín chỉ, điều kiện]
```

Admin có bốn màn hình cùng shell Gentelella: Khóa (search/page), Chương trình
(lọc khóa/ngành/version, hai tín chỉ/tổng tự tính), Phạm vi đợt (chọn program
Approved cùng khoa), Danh sách học phần (bộ lọc module/đợt/program/trạng thái/GPA,
preview nguồn rồi xác nhận bằng thao tác rõ ràng). Trường đã dùng chỉ đọc; chỉnh
bằng version mới, không nút sửa tín chỉ lịch sử. Student chỉ có màn hình của mình.
Các form CRUD/xác nhận này **chưa mở khi chưa có schema**; không làm UI giả lưu.

Service sau duyệt: TrainingCatalogService (khóa/program/version),
RoundTrainingScopeService (scope/mapping có thẩm quyền), CourseEnrollmentService
(preview/confirm/list/export), adapter enrollment đọc đúng scope/program. Đây
là trách nhiệm thiết kế, chưa tạo các lớp rỗng hoặc repository giả. DbContext,
service nguồn và policy có lifetime Scoped khi adapter cần DbContext; cache
singleton chỉ giữ DTO, không giữ context/service. Đọc query async, projection
gọn, server paging; không gọi một query cho mỗi sinh viên.

## Phần an toàn trước phê duyệt

Bước chuẩn bị danh sách nối reader/validator hiện có với **query 30 bảng đang
có** để đối chiếu MSSV, lớp/ngành/khoa, trạng thái tài khoản và GPA. Mẫu kỹ thuật
ghi rõ không phải biểu mẫu nhà trường. Chưa có mapping chương trình thì ghi rõ
chưa đối chiếu, không tin khóa/program do form hoặc Excel tự khai. Preview/export
xem trước không tạo batch/enrollment, không sửa hồ sơ, không gửi thông báo và
không có endpoint xác nhận giả. Nguồn official hiện hành vẫn chưa tích hợp.

## Backup, chuyển đổi, phục hồi và nghiệm thu sau duyệt

1. Chủ dự án duyệt thiết kế; DBA so metadata baseline với SQL đích, quyền thư
   mục/file/DB, dung lượng và cửa sổ triển khai. Duyệt riêng môi trường SQL thử.
2. Trên SQL thử được phép: backup thử có CHECKSUM, kiểm VERIFYONLY và rehearsal
   restore database cùng storage/DataProtection riêng. Không dùng dữ liệu thật.
   Script này không CREATE DATABASE/USE/backup/restore hoặc tự chạy baseline.
3. Áp dụng DRAFT chỉ khi opt-in explicit và DB tên cho phép. Một transaction,
   XACT_ABORT, preflight tránh apply lặp/partial. Chỉ thêm cấu trúc, không seed,
   UPDATE học vụ hoặc gán mapping. NULL giữ trạng thái chưa có căn cứ của dữ liệu cũ.
4. Kiểm native: 5 bảng, cột/FK/index/precision, null/XOR, scope/major/khoa/program,
   chuyển bảng cha, SaveChanges/OUTPUT/identity/rowversion, nội dung đã duyệt bất biến, batch history, cùng SV+đợt khác
   scope, source/hash/key trùng, thấp GPA vẫn có enrollment nhưng không tham gia,
   rút không tự khôi phục, hai Admin cạnh tranh, stale/rollback/audit/file và query
   count/plan. SQL parser hoặc kiểm tra text không thay các ca này.
5. Chỉ sau schema được kiểm chứng/phê duyệt mới cập nhật có giới hạn entity và
   mapping, không scaffold toàn bộ. Tích hợp CRUD/confirmation/adapter rồi hồi quy.
6. Áp dụng thật cần phê duyệt riêng, backup/restore rehearsal và đối chiếu snapshot
   theo phạm vi cho phép. Không có quyền triển khai main từ việc duyệt tài liệu.
7. Lỗi DDL trước commit rollback toàn bộ. Sau khi đã có dữ liệu mới: dừng writer
   Giai đoạn 3, giữ bảng và lịch sử, sửa tiến hoặc restore đồng bộ có phê duyệt;
   không DROP bảng để rollback. Bản app cũ vẫn đọc 30 bảng khi nguồn official
   chưa được bật; không cho app cũ ghi workflow mới khi đã bắt đầu vận hành.

Tiến độ GV-01…GV-08, file và kết quả kiểm thử từng lượt nằm tại
[README](../README.md#stage3-implementation), không tạo PROJECT_PROGRESS.md.
