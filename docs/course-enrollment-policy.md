# GPA và danh sách học phần chính thức — quyết định thay thế 28/11/2026

Quyết định mới của chủ dự án từ commit `0210f62` thay thế yêu cầu xác minh nợ
môn ngày 27/11 và yêu cầu thực tập trước đó ngày 28/11. Nhà trường xét duyệt học
vụ trước khi cung cấp danh sách. Website không lưu, xác minh hoặc suy đoán nợ môn.

Điều kiện cho thao tác đăng ký/tiếp nhận/chốt mới của cả hai học phần:

- GPA hợp lệ trong khoảng **2.0–4.0**, lấy từ hồ sơ do nhà trường quản lý.
- Có bản đăng ký còn hiệu lực trong danh sách học phần chính thức đã được Admin
  tiếp nhận; đúng sinh viên, loại học phần, đợt, khoa, khóa đào tạo và phiên bản chương trình thuộc scope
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

Record trùng, sai học phần/đợt/khoa/khóa/chương trình, thiếu mapping/tín chỉ chương trình, scope chưa duyệt, thiếu nguồn/batch/người/
thời điểm tiếp nhận hoặc bản đăng ký đã rút đều không cho đăng ký. Ghép khóa luận
đóng dấu version snapshot enrollment để preview cũ không xác nhận sau khi nguồn
thay đổi. Thuật toán ưu tiên nguyện vọng/GPA/chỉ tiêu và biên nhận điểm giữ nguyên.

Admin xem mã, tên, lớp, khóa đã đối chiếu hoặc nhãn chưa đối chiếu, GPA, tình
trạng danh sách và lý do ở `/Admin/RoundReadiness`; tìm kiếm/lọc/phân trang 20 dòng
cho cả hai học phần. Không còn cột/bộ lọc nợ môn. Student xem kết quả chính mình
ở `/Student/AcademicEligibility`, từ Hồ sơ; tham số giả StudentId không chọn được
hồ sơ người khác. Hai màn hình chỉ đọc, không xác nhận nhập danh sách.

## Thiết kế Giai đoạn 3 đã phê duyệt — kiểm trên SQL thử

Thiết kế cuối cùng được khuyến nghị sau rà soát từ `b9d2f01` nằm tại
[thiết kế Giai đoạn 3](stage3-design.md), thay phần đề xuất logic trước đó.
Giữ **30 bảng hiện hành**; trên database chính sau phê duyệt triển khai riêng mới
là **35 bảng**. Đã áp dụng trên DO_AN_STAGE1_TEST_STAGE3_20261128 và tích hợp
entity/mapping có hai chế độ; database chính chưa được truy cập hoặc áp dụng.

| Bảng đề xuất | Nội dung và ràng buộc chính |
| --- | --- |
| TrainingCohorts | Mã khóa unique, tên, trạng thái, người/ngày tạo, rowversion; không suy khóa từ MSSV/lớp. |
| TrainingProgramVersions | Khóa + ngành + mã chương trình + phiên bản unique; hai tín chỉ decimal(5,2), tổng computed decimal(6,2); Draft/Approved/Retired; nội dung đã duyệt bất biến. |
| RoundTrainingScopes | ProgramVersionId và đúng một FK đợt Internship/Thesis (XOR); unique đợt+program; cùng khoa; nguồn/người/ngày phê duyệt; bất biến. Không lặp khóa/ngành/khoa. |
| CourseEnrollmentBatches | CreationTransactionId do SQL sinh, chỉ thêm enrollment trong transaction tạo batch; một scope, nguồn/hash/fingerprint, Excel/Manual, người/ngày nhận/xác nhận, ConfirmationKey unique. Biên nhận chỉ persist khi confirm; không lặp đợt, row count hoặc trạng thái preview. |
| CourseEnrollments | Student, scope, batch và đúng một FK đợt. Unique Student+đợt kể cả đã rút; composite FK Batch+Scope, Scope+đợt; Enrolled/Withdrawn và rowversion. Không lặp GPA/tên/tín chỉ/người/ngày xác nhận. |

Chỉ đề xuất thêm **Students.TrainingProgramVersionId int NULL FK**; không thêm
CohortId vào Classes/Students. Chương trình xác định khóa/ngành; lớp phải đúng
ngành. Enrollment giữ lịch sử qua scope bất biến khi mapping hiện tại được
điều chỉnh có thẩm quyền. Không tự backfill 318 K63. Các trigger theo tập kiểm
scope/đợt cùng khoa và bảo vệ khi bảng cha thay đổi; transaction/unique/FK cần
kiểm native riêng. Không thêm phân công GV hoặc đổi cách lưu điểm trong phase này.

[SQL DRAFT bổ sung](../database/proposals/20261128_Stage3_CourseEnrollments_DRAFT.sql)
mặc định RETURN, từ chối database chính, không seed/reset. Đã chạy native và
áp dụng trên SQL thử; artifact chính riêng chưa chạy.  Kế hoạch backup, rehearsal,
chuyển đổi và phục hồi nằm trong tài liệu thiết kế; không dùng script lịch sử.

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
   và ghi batch, enrollment, AuditLogs cùng transaction. ConfirmationKey unique chặn
   replay; lỗi rollback toàn bộ, không phát thông báo trước commit.
5. Sửa nguồn, bổ sung, rút hoặc đề nghị khôi phục phải có lý do và audit trước/
   sau; không xóa batch/enrollment hoặc tự kích hoạt lại dòng đã rút. Cần phê
   duyệt riêng quy trình tác động tới nhóm/phân công/kết quả đã có.

AuditLogs lưu actor, thời điểm, operation, nguồn/hash, ID batch/enrollment và
snapshot cần thiết; CourseEnrollmentBatches lưu nguồn tiếp nhận. Không tạo bảng
sự kiện xác minh mới. Nếu được duyệt lưu tệp gốc, dùng storage riêng tư có quyền Admin theo batch,
không wwwroot, Git, log hoặc dịch vụ ngoài. Không ghi toàn bộ Excel vào audit.

[CourseEnrollmentPreviewValidator](../Areas/Admin/Services/CourseEnrollmentPreviewValidator.cs)
và [CourseEnrollmentExcelReader](../Areas/Admin/Services/CourseEnrollmentExcelReader.cs)
đã đăng ký DI và được nối với
[CourseEnrollmentPreparationService](../Areas/Admin/Services/CourseEnrollmentPreparationService.cs)
ở `/Admin/CourseEnrollments`. Khi bật mode đã kiểm metadata, Admin chọn module/đợt/scope có thật, nhập Excel hoặc
MSSV thủ công, đối chiếu tài khoản/GPA, tìm/lọc/phân trang và xuất toàn bộ kết quả.
Mẫu tải xuống là mẫu kỹ thuật rỗng, ghi rõ không phải biểu mẫu nhà trường.
Preview riêng từng Admin, TTL 15 phút, mỗi người một snapshot; tạo mới thay
snapshot cũ. Mỗi lần đọc/xuất kiểm lại quyền Admin hiện hành. Cache chỉ chứa DTO,
không giữ DbContext hoặc tệp Excel; không ghi database hay gửi thông báo.

Khi Stage3 đã bật sau kiểm metadata, có CRUD đào tạo tại `/Admin/Training`,
confirm tại `POST /Admin/CourseEnrollments/Confirm/{token}` và danh sách chính thức
ở `/Admin/CourseEnrollments/List`; tìm/lọc/page/export đọc SQL thực tế. Revalidate
GPA/tài khoản/mapping/scope/đợt/enrollment sau preview; stale409, TTL404, replay409,
transaction Serializable cùng khóa nghiệp vụ, batch/enrollment/audit commit cùng
nhau. Dòng GPA thấp vẫn có enrollment, chưa được tham gia. Không dùng form làm
nguồn quyền/eligibility hoặc tạo lại tài khoản.

`Stage3:Enabled=false` mặc định: giữ model 30 bảng, không truy vấn FK/bảng mới,
không mở quản lý/confirm chính thức và trả Unavailable. Bật mode phải qua verifier
metadata 35 bảng/10 trigger; policy và adapter scoped, cache theo đợt trong một
request tránh N+1. Main chưa áp dụng nên chưa được bật trong lượt này.
Xem [quy trình triển khai](stage3-deployment.md) và [README](../README.md#stage3-approved).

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

## Phần còn chờ trước database chính

- Thiết kế đã được phê duyệt và SQL thử được cấp phép. Phần còn chờ là chủ dự
  án nghiệm thu kết quả thử, phê duyệt triển khai main, metadata/backup/restore/
  quyền production và nguồn khóa/chương trình/tín chỉ/mapping thật.
- Các phase phân công mới, phân bổ doanh nghiệp, hội đồng, công thức và kết quả
  theo tín chỉ vẫn cần quyết định riêng. Giữ thực tập 60/40 và khóa luận 50/50.

Kiểm chứng SQL sau duyệt phải bao gồm XOR/composite FK/unique, hai Admin xác nhận
cùng lúc, reimport/replay, stale preview, GPA/mapping đổi, rollback audit/file/
thông báo và bảo toàn kết quả cũ. SQLite RAM không thay thế kiểm chứng native.
Tiến độ GV-01…GV-08 và kết quả thực chạy ghi tại [README](../README.md#stage3-approved),
không tạo PROJECT_PROGRESS.md.
