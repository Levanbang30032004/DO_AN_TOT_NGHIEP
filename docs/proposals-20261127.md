> **Cập nhật thay thế 28/11/2026:** phần đề xuất học vụ/xác minh dưới đây là lịch sử đã hết hiệu lực. Cả hai học phần dùng GPA từ 2.0/4 và danh sách học phần chính thức, không xác minh nợ môn hoặc đặt tín chỉ tối thiểu. Thiết kế hiện hành có [13 bảng, trong đó 5 bảng Giai đoạn 3](course-enrollment-policy.md). AcademicVerifications/AcademicVerificationEvents bị loại khỏi phương án; hai SQL DRAFT học vụ cũ dừng vô điều kiện. Các đề xuất nghiệp vụ khác vẫn chờ quyết định riêng; không có quyền chạy SQL từ tài liệu này.

# Các quyết định và schema đang chờ duyệt — 27/11/2026

**Cập nhật 28/11/2026:** điều kiện thực tập đã được chủ dự án chốt GPA ≥2.0/4 và
không nợ bất kỳ môn học nào, không có tín chỉ tối thiểu. Phần đề xuất ngưỡng/cấu
hình thực tập cũ dưới đây được thay thế. Nguồn xác minh, quyền, hiệu lực và schema
vẫn chờ duyệt theo [phương án riêng thực tập](internship-academic-verification.md).
Mở đợt không còn phụ thuộc cấu hình ngưỡng; đăng ký/tiếp nhận mới vẫn chặn nếu
chưa có bằng chứng. Các mục còn lại giữ nguyên phạm vi và trạng thái phê duyệt.

Tất cả mục dưới đây có trạng thái **WAITING_APPROVAL**. Không có migration, bảng
mới, endpoint sửa điểm hay thao tác lên database chính được thực hiện. Mã hiện tại
vẫn dùng 30 bảng. SQL nháp có chốt mặc định không thi hành; chưa được chạy native.

## 1. Học lực và nguồn dữ liệu học vụ

**Cập nhật quyết định mới ngày 27/11/2026:** ngưỡng khóa luận đã được chủ dự án
chốt GPA ≥ 2.0/4 và không nợ môn, không có ngưỡng tín chỉ tối thiểu. Phần đề xuất
ngưỡng GPA/tín chỉ khóa luận cũ bên dưới đã được thay thế, không dùng để cấu hình.
Thực tập vẫn theo cấu hình riêng, chưa có quyết định mới. Xem
[thiết kế xác minh học vụ khóa luận](thesis-academic-verification.md) và
[SQL DRAFT](../database/proposals/20261127_ThesisAcademicVerifications_DRAFT.sql).
Chỉ GPA đã thực hiện; nguồn dữ liệu, quyền xác minh, thời hạn hiệu lực và schema
xác minh vẫn **WAITING_APPROVAL**. Adapter hiện tại luôn trả chưa xác minh và không
truy vấn bảng chưa tồn tại. Lịch sử đề xuất dưới đây không cấp quyền triển khai.

Đã có giao diện chỉ đọc `/Admin/RoundReadiness?module=Internship|Thesis&id=...`:
cấu hình được chọn, các điều kiện chặn, hồ sơ thiếu GPA, tín chỉ 0 và số đạt ngưỡng
trong khoa. Số đạt ngưỡng chỉ là kết quả so sánh dữ liệu, chưa phải xác minh học vụ.
Ngưỡng hiện lấy từ cấu hình riêng theo học phần và ID đợt; override thiếu một vế
không kế thừa vế còn lại từ Default. Chưa có form ghi cấu hình hoặc import học lực.

Cần nhà trường quyết định:

1. GPA tối thiểu trên thang 4, tín chỉ tích lũy tối thiểu cho từng học phần/đợt;
   người duyệt, ngày hiệu lực, phạm vi khoa/ngành và xử lý ngoại lệ có văn bản.
2. Nguồn học vụ chính thức, thời điểm chốt, cách hiểu tín chỉ 0, GPA null, sinh viên
   chuyển ngành/bảo lưu và trường hợp điều chỉnh sau khi đã gửi hồ sơ.
3. Cho phép lưu quy tắc có phiên bản trong database hay giữ cấu hình triển khai.
   [AcademicEligibilityRules SQL nháp](../database/proposals/20261127_AcademicEligibilityRules_DRAFT.sql)
   đề xuất FK từng loại đợt, người phê duyệt, tài liệu nguồn, thời điểm và unique
   quy tắc hiện hành. Không đặt sẵn bất kỳ ngưỡng nghiệp vụ nào.

Quy trình import được đề xuất: nguồn chính thức → Admin tải tệp → ánh xạ mã sinh
viên/lớp/ngành/khoa → preview lỗi, trùng, thiếu, chênh lệch trước/sau → người học vụ
xác nhận → người có thẩm quyền duyệt → áp dụng một transaction có version check
và lịch sử từng thay đổi. Không tạo tài khoản hoặc thay mật khẩu cùng import này.
Phải lưu mã đợt import/hash tệp, người xác minh và nguồn; không lưu mật khẩu/Excel
vào Git. Chưa có bảng lịch sử học vụ nên chưa triển khai import bằng UPDATE trực tiếp.

## 2. Vòng đời và phục hồi đợt

Đã bổ sung kiểm tra trước mở: cấu hình hợp lệ; khóa luận còn đúng thời gian, có
ngày bảo vệ và đề tài Approved của giảng viên hoạt động cùng khoa có quota. Đợt
thiếu điều kiện vẫn Draft, còn sửa bản nháp. Preview thống kê số đơn/phân công hoặc
nhóm/nguyện vọng/mốc liên quan. Không thay lịch hay trạng thái đợt thật.

Cần duyệt thao tác mới (chưa có nút hoặc endpoint thực hiện):

| Tình huống | Phương án cần duyệt | Kiểm soát bắt buộc |
| --- | --- | --- |
| Thực tập InProgress, muốn tuyển thêm | Tạo đợt thay thế hoặc gia hạn có quyết định | Không ép về Open; preview đơn, placement, ngày bắt đầu và công thức đánh giá |
| Khóa luận Open nhưng hết hạn đề xuất, chưa đề tài | Gia hạn riêng cửa sổ đề xuất/đăng ký hoặc thay thế đợt | Không chuyển ngược Draft, không xóa nhóm/nguyện vọng; quyết định phạm vi giữ lại |
| Đợt cần hủy | Trạng thái hủy riêng có lý do, không dùng Closed để ngầm hủy | Thống kê và xử lý từng đơn/nhóm/phân công/điểm đã xác nhận |
| Sửa lịch sau Open | Yêu cầu điều chỉnh có version, lý do, người duyệt | Preview người chịu tác động, thời gian UTC/UTC+7, chống replay; lịch cũ bất biến |

Thiết kế lịch sử `RoundChangeRequests`: Module + đúng một FK đợt; loại thay đổi;
snapshot lịch cũ/mới; người yêu cầu/duyệt; lý do; trạng thái; rowversion; mã chống
trùng. Preview không ghi. Áp dụng chỉ sau duyệt và kiểm lại toàn bộ phụ thuộc trong
transaction. Thông báo thay lịch/hủy dùng khóa sự kiện có phiên bản, không tái dùng
thông báo mở đợt để che lịch cũ. Không tự gỡ guard vì chưa có quyết định.

## 3. Thực tập bên ngoài, giấy tiếp nhận và kế hoạch

Hiện chưa có workflow hoàn chỉnh cho các cột `AcceptanceLetterUrl`,
`InternshipPlanUrl`, `ExternalCompany*`, `EnterpriseSupervisor*`. Một cột URL không
đủ lưu phiên bản, người duyệt, lý do bổ sung và lịch sử. Không tạo placement chính
thức khi Student mới khai báo. Không bỏ 60% doanh nghiệp trong công thức.

Đề xuất tách:

| Bảng đề xuất | Nội dung / ràng buộc |
| --- | --- |
| ExternalInternshipRequests | FK Student, InternshipRound; tên/địa chỉ doanh nghiệp, liên hệ người hướng dẫn; Pending/RevisionRequired/Approved/Rejected/Withdrawn; người duyệt/lý do/thời điểm; rowversion; một yêu cầu đang xử lý mỗi Student/đợt |
| ExternalInternshipRequestEvents | FK request và actor; hành động, thời điểm, snapshot thay đổi chỉ thêm; không xóa lịch sử |
| InternshipDocuments | FK placement hoặc request (đúng một); loại AcceptanceLetter/Plan; version tăng; storage key ngẫu nhiên ngoài wwwroot; hash/size; trạng thái Submitted/RevisionRequired/Approved; người nộp/duyệt, lý do; unique đối tượng/loại/version |
| ExternalSupervisorVerifications | FK request/Company/User; liên hệ, nguồn xác minh, người xác minh, thời điểm, hiệu lực; token hash có hạn nếu chọn xác minh email; không dùng địa chỉ email làm quyền |

Quyền dự kiến: Student sở hữu khai báo/nộp; Admin xét doanh nghiệp và giấy tiếp
nhận; người duyệt kế hoạch cần nhà trường chọn Admin hoặc Lecturer được phân công;
Lecturer chỉ đọc hồ sơ được giao; Employer chỉ đọc/xác nhận placement chính đơn vị.
Download luôn qua controller kiểm tra quyền, không trả storage key, không public.

Phương án chấm ngoài trường: Admin xác minh đơn vị và người hướng dẫn, liên kết
với tài khoản Employer được Approved (giữ bốn vai trò); tạo placement sau duyệt.
Employer đã xác minh chấm đúng phiếu Enterprise, Lecturer 40%. Nếu người ngoài
không có tài khoản, cần quyết định quy trình chứng thực/ủy quyền riêng; chưa cấp
quyền cho email tùy ý, chưa làm phiếu giả. Ghi rõ trách nhiệm xử lý đổi người hướng
dẫn, hết hiệu lực xác minh và xung đột quyền trước khi triển khai.

Ca kiểm chứng thiết kế cần đạt: chưa duyệt không tạo placement; hồ sơ thiếu/đơn vị
trùng bị giữ; URL chéo bị chặn; phiên bản cũ bất biến; sửa sau duyệt thành phiên bản
mới; thay người hướng dẫn thu hồi quyền cũ; chưa có phiếu Enterprise không công bố.
Đây là tiêu chí dự kiến, chưa được tính Passed vì workflow chưa được triển khai.

## 4. Đính chính phiếu đánh giá

[SQL đề xuất](../database/proposals/20261127_EvaluationCorrectionRequests_DRAFT.sql)
lưu yêu cầu, FK phiếu/người, snapshot rubric và điểm cũ/mới, source hash, rowversion,
trạng thái và index một yêu cầu đang xử lý/phiếu. Có bảng events chỉ thêm để giữ lý
do, quyết định, snapshot và người thao tác. Chưa cập nhật entity hoặc mở UPDATE.

Luồng đề nghị:

1. Người chấm hợp lệ gửi lý do, đề xuất điểm theo đúng rubric, version phiếu; chặn
   trùng và replay. Không cho tự sửa điểm ngay khi gửi.
2. Admin xem snapshot, nguồn và **tất cả** kết quả phụ thuộc phiếu. Với phiếu nhóm,
   tính riêng mọi thành viên: có phiếu cá nhân ưu tiên thì xác định nguồn thực dùng.
3. Duyệt/từ chối có lý do, không sửa phạm vi phiếu. Chốt người được áp dụng và hạn
   phê duyệt; nếu rubric, phân công, thành viên hoặc source thay đổi phải preview lại.
4. Thu hồi đầy đủ kết quả đã công bố sử dụng nguồn này; kiểm trong transaction rằng
   không còn publication hiệu lực. Thiếu một kết quả thì không áp dụng đính chính.
5. Ghi event trước/sau bất biến và cập nhật đúng phiếu trong cùng transaction; chặn
   hai Admin áp dụng đồng thời, stale version và áp dụng lại cùng yêu cầu.
6. Tổng hợp lại theo công thức hiện hành. Admin preview và xác nhận công bố lại;
   Student chỉ nhận thông báo sau commit công bố hợp lệ. Rollback không phát thành công.

Cần duyệt: có cho sửa rubric/nhận xét cùng điểm không; người được yêu cầu sửa khi
đã đổi phân công; thời hạn duyệt; yêu cầu hai người hay một Admin; lưu phiên bản
riêng của phiếu hay snapshot JSON + events. JSON không thay FK và kiểm server.
SQL nháp chưa có trigger cưỡng chế bất biến events; quyền DB/app phải khóa UPDATE/
DELETE trên events theo thiết kế được duyệt. Chưa coi đây là cơ chế đã dùng được.

## 5. Các trạng thái và cột mở rộng

| Phần chờ | Quyết định cần có trước khi có nút |
| --- | --- |
| Interview / Offered | Ai chuyển trạng thái, hạn nhận offer, quyền rút/từ chối, cạnh tranh quota; Confirmed vẫn kiểm quota/học lực và một placement/đợt |
| Completed / Dropped | Người xác nhận, lý do bỏ, tác động nhật ký/báo cáo/điểm và công bố, cho phép thay placement hay không |
| DefenseAllowed | Điều kiện học vụ/mốc tiến độ/phiếu duyệt, người cho bảo vệ và thu hồi; không tự coi Active là quyết định bảo vệ |
| ProposedByStudentId | Sinh viên đề xuất hay qua Lecturer bảo trợ, quyền duyệt, quota và liên hệ thuật toán ghép |
| LecturerPreferenceRank | Phương thức xếp hạng, đồng hạng, ưu tiên so với GPA/nguyện vọng và công khai kết quả |

## 6. Thông báo cho Employer bị từ chối

Thông báo nội bộ vẫn không đọc được khi tài khoản Rejected bị chặn đăng nhập.
Không mở khóa. SMTP adapter đã có nhưng **chưa tự nối luồng gửi lý do từ chối**.
Đề xuất thư gửi tới liên hệ đã xác minh; nếu cần trang tra cứu, token ngẫu nhiên
hash, có hạn/dùng một lần, chỉ xem quyết định của chính hồ sơ, không cấp cookie
Employer. Nội dung trả lời chung khi không tìm thấy, rate limit, không lộ hồ sơ khác.
Cần chính sách xác minh email, nội dung được gửi và thời gian lưu. Outbox riêng
(event key duy nhất + trạng thái gửi/retry) cần duyệt schema để tránh mất thư giữa
commit/gửi; không tuyên bố exactly-once SMTP khi chưa có cơ chế này.

## 7. SQL Server và triển khai

Cần môi trường SQL Server thử riêng được chủ dự án cho phép ghi; schema baseline
và cả hai proposal đều **chưa thực thi**. Kịch bản ở [native SQL](native-sql-validation.md),
cấu hình và backup ở [vận hành](deployment.md). Không tạo DB thử trên server chính,
không chạy rollback test trên database thật, không bật worker/SMTP thật hoặc public web.
