# GPA và danh sách học phần chính thức — quyết định thay thế 28/11/2026

Quyết định mới của chủ dự án từ commit `0210f62` thay thế yêu cầu xác minh nợ
môn ngày 27/11 và yêu cầu thực tập trước đó ngày 28/11. Nhà trường xét duyệt học
vụ trước khi cung cấp danh sách. Website không lưu, xác minh hoặc suy đoán nợ môn.

Điều kiện cho thao tác đăng ký/tiếp nhận/chốt mới của cả hai học phần:

- GPA hợp lệ trong khoảng **2.0–4.0**, lấy từ hồ sơ do nhà trường quản lý.
- Có bản đăng ký còn hiệu lực trong danh sách học phần chính thức đã được Admin
  tiếp nhận; đúng sinh viên, loại học phần, đợt, khoa và khóa đào tạo thuộc scope
  đã duyệt. Hai học phần có cùng số ID đợt vẫn là hai phạm vi riêng.
- Tài khoản Student đang hoạt động, có role hiện hành; đúng thời gian và các
  ràng buộc đề tài, thành viên, đại diện, chỉ tiêu, phân công tương ứng.
- Không đặt ngưỡng tín chỉ tích lũy. Tín chỉ học phần theo chương trình là dữ
  liệu phục vụ đào tạo/tổng hợp kết quả sau này, không thay cho đăng ký học phần.

Danh sách tài khoản không phải danh sách học phần. Không mặc định 318 tài khoản
K63 đã được xét duyệt. Lập nhóm và mở đợt không xác nhận điều kiện từng sinh viên.
Quy định mới áp dụng cho kiểm tra thao tác mới; không tự sửa bản ghi đã chốt,
phân công, báo cáo hoặc kết quả đã công bố, không tự thu hồi điểm.

## Code hiện hành và giới hạn nguồn

[CourseEnrollmentEligibility](../Features/Shared/Services/CourseEnrollmentEligibility.cs)
kiểm tra GPA và snapshot danh sách đã tiếp nhận. Hai policy Internship/Thesis gọi
chung quy tắc này với module/đợt riêng. Không còn các interface, model, provider
hoặc giá trị mặc định về xác minh nợ môn. Snapshot danh sách chỉ là contract đọc,
không phải entity EF, bảng mới hay dữ liệu form do Student khai.

`UnavailableCourseEnrollmentSource` báo **chưa tích hợp nguồn danh sách**, không
trả sinh viên đã đăng ký. Khi có schema, adapter phải đọc CourseEnrollments cùng
CourseEnrollmentBatches, scope/chương trình và ánh xạ khóa có thẩm quyền trong
phạm vi server. Không dùng một cấu hình bool, số tín chỉ, lớp hoặc fixture làm
bằng chứng. Source chưa tích hợp khác với source đã đọc được nhưng không có dòng.

Record trùng, sai học phần/đợt/khoa/khóa, scope chưa duyệt, thiếu nguồn/batch/người/
thời điểm tiếp nhận hoặc bản đăng ký đã rút đều không cho đăng ký. Ghép khóa luận
đóng dấu version snapshot enrollment để preview cũ không xác nhận sau khi nguồn
thay đổi. Thuật toán ưu tiên nguyện vọng/GPA/chỉ tiêu và biên nhận điểm giữ nguyên.

Admin xem mã, tên, lớp, khóa đã đối chiếu hoặc nhãn chưa đối chiếu, GPA, tình
trạng danh sách và lý do ở `/Admin/RoundReadiness`; tìm kiếm/lọc/phân trang 20 dòng
cho cả hai học phần. Không còn cột/bộ lọc nợ môn. Student xem kết quả chính mình
ở `/Student/AcademicEligibility`, từ Hồ sơ; tham số giả StudentId không chọn được
hồ sơ người khác. Hai màn hình chỉ đọc, không xác nhận nhập danh sách.

## Thiết kế Giai đoạn 3 để phê duyệt — WAITING_APPROVAL

Giữ **30 bảng hiện hành**. Giai đoạn 3 đề nghị thêm **5 bảng**, mở rộng nullable
Classes và Students; chưa có entity/mapping/DDL mới được áp dụng. Thiết kế dùng
int cho PK/FK chính, UTC datetime2(7), rowversion cho sửa đồng thời. Không cascade
xóa đăng ký hoặc lịch sử. Không có bảng/cột lưu nợ môn.

| Bảng | Cột và ràng buộc đề xuất |
| --- | --- |
| TrainingCohorts | CohortId int PK; CohortCode varchar(20) UNIQUE NOT NULL; Name nvarchar(100); IsActive bit; CreatedBy FK Users, CreatedAt UTC; rowversion. Mã khóa do trường xác nhận, không parse MSSV hoặc tên lớp. |
| TrainingProgramVersions | ProgramVersionId int PK; ProgramCode varchar(30); MajorId FK Majors; CohortId FK TrainingCohorts; VersionNo int >0; InternshipCredits/ThesisCredits decimal(5,2) NULL khi Draft, >0 khi Approved; TotalCredits tính bằng tổng; Status Draft/Approved/Retired; SourceReference nvarchar(300), ApprovedBy FK Users, ApprovedAt UTC; UNIQUE(MajorId,CohortId,ProgramCode,VersionNo). Khóa phiên bản khi đã được dùng. Không seed tín chỉ minh họa. |
| RoundTrainingScopes | ScopeId int PK; InternshipRoundId/ThesisRoundId int nullable, CHECK XOR; DepartmentId FK Departments; MajorId, CohortId, ProgramVersionId; ApprovedBy/At, SourceReference, rowversion. Composite FK tới đúng phiên bản chương trình/khóa/ngành; composite FK đợt+khoa và ngành+khoa bảo đảm cùng khoa. Unique có filter cho mỗi loại đợt + chương trình/khóa/ngành. Scope đã dùng không sửa tại chỗ. |
| CourseEnrollmentBatches | BatchId int PK; hai FK đợt XOR; InputKind Excel/Manual; SourceReference nvarchar(300) bắt buộc; SourceHash varbinary(32); PrivateStorageKey varchar(400) nullable; ReceivedBy/At, ConfirmedBy/At FK Users/UTC; RowCount int >0; OperationKey uniqueidentifier UNIQUE; scope/reference fingerprint. Chỉ lưu batch khi xác nhận thành công; preview để trong cache riêng có hạn, không thêm bảng preview. |
| CourseEnrollments | EnrollmentId int PK; StudentId FK Students; ScopeId FK RoundTrainingScopes; BatchId FK CourseEnrollmentBatches; hai FK đợt XOR; RegistrationStatus varchar(12) CHECK Enrolled/Withdrawn; AcceptedBy FK Users, AcceptedAt UTC; rowversion. Unique có filter (StudentId,InternshipRoundId) và (StudentId,ThesisRoundId), kể cả dòng đã rút. Composite FK ScopeId+đợt và BatchId+đợt tới khóa unique cha ngăn dùng scope/batch của đợt khác. ThesisSupervisorLecturerId FK nullable chỉ dành cho Thesis khi Giai đoạn phân công được duyệt. |

Các composite FK cần unique index tương ứng trên bảng cha: đợt `(Id,DepartmentId)`,
Majors `(MajorId,DepartmentId)`, program `(ProgramVersionId,CohortId,MajorId)`,
scope/batch `(Id,InternshipRoundId)` và `(Id,ThesisRoundId)`. Không tạo FK Module+
RoundId không có bảng đích; module được xác định từ FK đợt có giá trị. Index đọc
enrollment theo scope/status/student, batch theo đợt/thời điểm; xác nhận chi phí
và execution plan trên SQL thử trước triển khai. Index khóa chính đơn không thay
thế ràng buộc cùng phạm vi của các quan hệ này.

Classes thêm CohortId nullable FK để tham chiếu; Students thêm CohortId và
TrainingProgramVersionId nullable FK theo ánh xạ chính thức. CohortYear hiện có
được giữ nguyên, không backfill tự động. Khi xác nhận, server kiểm mapping sinh
viên với program/scope. Enrollment đóng băng chương trình qua scope; không FK
lịch sử enrollment vào bộ thuộc tính mapping hiện tại có thể đổi của Student.
Chuyển khóa/ngành phải đối chiếu riêng: giữ enrollment cũ, không tự sửa FK đã chốt
hoặc cho mapping mới đi qua phạm vi cũ. Chưa có quyền cập nhật mapping thật.

Nhận danh sách không sửa GPA, tín chỉ tích lũy hoặc tài khoản. GPA từ Students
được hiển thị riêng trong preview và kiểm lại khi đăng ký/phân công; không lấy
GPA từ tệp tải lên để ghi đè. Việc tiếp nhận danh sách và đạt GPA là hai kết quả
khác nhau: nguồn có hồ sơ GPA chưa đạt cần cảnh báo/đối chiếu, không âm thầm loại
dòng rồi xác nhận như danh sách đầy đủ.

## Tiếp nhận và bảo vệ dữ liệu đề xuất

1. Admin chọn đợt và scope/chương trình đã duyệt từ server, nhận văn bản nguồn
   chính thức; ánh xạ mẫu Excel do trường cung cấp. Không tái dùng mẫu cấp tài khoản.
2. Đọc Excel hoặc thêm MSSV thủ công → đối chiếu tài khoản hiện có, khoa, khóa đã
   xác nhận; kiểm dòng trùng, sai metadata, enrollment đã có; giữ mã dạng chuỗi.
3. Preview toàn bộ lỗi/cảnh báo/GPA. Token preview gắn Admin, module/đợt, phiên
   bản scope/chương trình, hash nguồn và snapshot tham chiếu; hết hạn thì đọc lại.
4. Khi schema và luồng ghi được duyệt, xác nhận trong transaction Serializable,
   khóa cùng phạm vi với đăng ký/phân công, kiểm lại quyền/GPA/mapping/scope/version
   và ghi batch, enrollment, AuditLogs cùng transaction. OperationKey unique chặn
   replay; lỗi rollback toàn bộ, không phát thông báo trước commit.
5. Sửa nguồn, bổ sung, rút hoặc đề nghị khôi phục phải có lý do và audit trước/
   sau; không xóa batch/enrollment hoặc tự kích hoạt lại dòng đã rút. Cần phê
   duyệt riêng quy trình tác động tới nhóm/phân công/kết quả đã có.

AuditLogs lưu actor, thời điểm, operation, nguồn/hash, ID batch/enrollment và
snapshot cần thiết; CourseEnrollmentBatches lưu nguồn tiếp nhận. Không tạo bảng
sự kiện xác minh mới. File nguồn ở storage riêng tư có quyền Admin theo batch,
không wwwroot, Git, log hoặc dịch vụ ngoài. Không ghi toàn bộ Excel vào audit.

[CourseEnrollmentPreviewValidator](../Areas/Admin/Services/CourseEnrollmentPreviewValidator.cs)
và [CourseEnrollmentExcelReader](../Areas/Admin/Services/CourseEnrollmentExcelReader.cs)
chỉ chuẩn bị đọc/xem trước, chưa đăng ký DI hoặc mở action nhập/xác nhận. Reader
nhận ánh xạ worksheet/cột tường minh, chặn macro/liên kết ngoài/công thức, giới
hạn file/dòng/cột/giải nén, không suy MSSV từ số. Validator dùng snapshot server,
không tin scope hoặc danh sách tham chiếu bind từ form. IsValidData không xác nhận
tên trong danh sách, còn GpaPassed chỉ nói về GPA hiện tại.

## Rà soát 13 bảng còn lại của phương án tổng thể

Phương án 15 bảng trước đây đã bỏ **AcademicVerifications** và
**AcademicVerificationEvents**, còn **13 bảng**, tổng dự kiến **43** nếu toàn bộ
được phê duyệt. Không thêm bảng thay thế để lưu nợ môn.

| Bảng giữ lại | Quyết định giảm độ phức tạp và lý do giữ |
| --- | --- |
| TrainingCohorts | Cần danh mục khóa độc lập, không suy từ lớp; dùng chung hai học phần. |
| TrainingProgramVersions | Gộp chương trình/tín chỉ vào một bản phiên bản; chưa cần bảng môn/tín chỉ riêng cho hai học phần này. |
| RoundTrainingScopes | Giữ quan hệ một đợt/nhiều khóa-chương trình; không nhân bản đợt theo từng khóa. |
| CourseEnrollmentBatches | Một receipt nguồn cho cả Excel/thủ công; preview không tạo thêm bảng. |
| CourseEnrollments | Một sổ dùng chung, FK đợt XOR; không trộn với Users, đơn tuyển dụng hoặc nguyện vọng nhóm. |
| RoundLecturerQuotas | Cần phiên bản đơn vị định mức theo đợt, bảo toàn quota nhóm Legacy; không tự đổi sang số SV. |
| AllocationSuitabilities | Cần phạm vi chuyên môn đã duyệt của Lecturer/Position; không ghép bằng chuỗi Specialization/Industry tự do. |
| EvaluationPolicyVersions | Cần chính sách/trọng số/làm tròn có phiên bản cho công thức mới; dùng lại rubric/phiếu hiện có. |
| DefenseCouncils | Cần danh tính hội đồng theo đợt; không tạo role mới. |
| DefenseCouncilMembers | Quan hệ nhiều giảng viên/hội đồng và nhiệm vụ/quyền chấm riêng; không nhét danh sách vào JSON. |
| DefenseAssignments | Lịch, phòng, nhóm và xung đột phải là quan hệ có ràng buộc; không nhân bản nhóm/báo cáo. |
| PrivateEvidenceFiles | Một bảng metadata cho phiếu/tài liệu bổ sung; bỏ parent AcademicVerification. Giấy tờ placement có thể dùng lại cột hiện có ở phạm vi đơn giản. |
| CombinedResultPublications | Cần đúng cặp enrollment và snapshot hai kết quả/tín chỉ/chính sách; không sửa biên nhận kết quả học phần cũ. |

Không gộp hội đồng/thành viên/lịch hoặc batch/enrollment vào một bảng vì sẽ mất
khóa ngoại, quyền hoặc lịch sử nguồn. Chỉ triển khai từng phase sau duyệt, không
bắt Giai đoạn 3 tạo cả 13 bảng. Chín bảng mở rộng của thiết kế trước vẫn là danh
mục đề xuất cho các phase sau, không phải quyền chạy ALTER TABLE.

## Các phê duyệt còn cần

- Thiết kế 5 bảng Giai đoạn 3 và mapping khóa/chương trình; mẫu nguồn, phạm vi
  từng đợt, tín chỉ chính thức, thời điểm/cửa sổ tiếp nhận, bổ sung/rút/khôi phục.
- DDL chi tiết theo thiết kế được duyệt và database SQL Server thử riêng được
  cấp phép. Chưa tạo bảng/database, chạy SQL nháp, migration hoặc scaffold.
- Các phase phân công mới, phân bổ doanh nghiệp, hội đồng, công thức và kết quả
  theo tín chỉ vẫn cần quyết định riêng. Giữ thực tập 60/40 và khóa luận 50/50.

Kiểm chứng SQL sau duyệt phải bao gồm XOR/composite FK/unique, hai Admin xác nhận
cùng lúc, reimport/replay, stale preview, GPA/mapping đổi, rollback audit/file/
thông báo và bảo toàn kết quả cũ. SQLite RAM không thay thế kiểm chứng native.
Tiến độ GV-01…GV-08 và kết quả thực chạy ghi tại [README](../README.md#course-enrollment-decision),
không tạo PROJECT_PROGRESS.md.
