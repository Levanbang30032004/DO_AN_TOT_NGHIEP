> **ĐÃ ĐƯỢC THAY THẾ — 28/11/2026.** Toàn bộ quy định, provider và schema xác minh trong tài liệu dưới đây chỉ còn là lịch sử. Quyết định mới bỏ xác minh nợ môn cho cả hai học phần, dùng GPA từ 2.0/4 và danh sách học phần chính thức. Xem [quy định và thiết kế hiện hành](course-enrollment-policy.md). Không triển khai các lựa chọn hoặc SQL DRAFT cũ. Không có dữ liệu/hồ sơ thật nào bị xóa hoặc chuyển.

# Điều kiện học vụ khóa luận — quyết định 27/11/2026

**Cập nhật hướng thiết kế từ d04e8c7:** [README](../README.md#teacher-requirements)
là phương án tổng thể duy nhất đang trình duyệt, gồm sổ xác minh dùng chung và
lịch sử với FK/XOR phân biệt InternshipRound và ThesisRound. Draft bảng riêng
bên dưới chưa được áp dụng và không chạy cùng thiết kế mới. Không có bảng học vụ
thực tế nào được gộp hoặc chuyển dữ liệu trong lượt này. Hai provider giữ tách
phạm vi; kết quả thực tập không xác nhận khóa luận hoặc ngược lại. Câu mô tả phạm
vi ngày27 bên dưới không phủ nhận quy định thực tập riêng ngày28.

Quy định đã chốt: **GPA ≥ 2.0 trên thang 4 và không nợ bất kỳ môn học nào**.
Không có ngưỡng tín chỉ tối thiểu. Quy định này chỉ áp dụng khóa luận/đồ án tốt
nghiệp, không áp dụng thực tập. Cấu hình `Thesis:Eligibility:*` cũ không thể thay
ngưỡng2.0 hoặc lấy tín chỉ thay thế nợ môn. GPA null/ngoài0–4 không đạt điều kiện.

## Hiện trạng được đối chiếu

Đã đọc Student, DbContext, baseline và các service/controller/view. Student chỉ có
GPA và AccumulatedCredits, không có học phần đã/không đạt hoặc xác minh nợ môn.
SELECT metadata trên database chính ngày27/11 xác nhận30 bảng nghiệp vụ hiện hành
và `sysdiagrams`, không thấy bảng/cột nguồn nợ môn. Không lấy bản ghi sinh viên,
không ghi schema/dữ liệu. Không thể suy từ GPA, tín chỉ hoặc việc có nhóm ra không nợ môn.

SELECT lịch đợt cho thấy đợt khóa luận hiện `Open`, có ngày bảo vệ nhưng **0 đề tài
Approved**. Không tự đổi trạng thái/lịch hoặc sửa đề tài. Không thể gọi Open lại
đợt đang Open. Bản nháp khác chỉ mở khi đúng lịch, có ngày bảo vệ và đề tài Approved
của giảng viên cùng khoa hoạt động có quota; mở đợt không xác nhận học vụ Student.

## Mã hiện có và giới hạn

- [ThesisEligibilityPolicy](../Features/Thesis/Services/ThesisEligibilityPolicy.cs): GPA cố định2.0,
  không đọc credits. Trả riêng GpaPassed, DebtStatus, OfficialStatus, CanRegister,
  lý do. Trạng thái chính thức: Chưa xác minh / Đủ điều kiện / Không đủ điều kiện.
- Nguồn `UnverifiedThesisAcademicSource` mặc định luôn trả null. Không có config,
  form hoặc tham số HTTP để bật không nợ môn. Không có entity/DbSet/migration mới.
- `IThesisAcademicVerificationSource` là nguồn snapshot tin cậy cho kiểm tra thuần
  và tests; **chưa phải adapter database**. Snapshot cần đúng Student/đợt, căn cứ,
  người xác nhận, thời điểm không ở tương lai, còn hiệu lực, history ID và version.
  Source thật sau duyệt phải kiểm cả thẩm quyền người xác minh, tính xác thực nguồn
  và lịch sử; số ID dương tự nó không chứng minh quyền xác minh.
- GET nguyện vọng và POST gửi/sửa đều xét mọi thành viên Active, GPA và bằng chứng.
  Trường giả GPA/credits/status/không nợ môn từ form không được dùng. Admin chốt mới
  thủ công hoặc ghép tự động cũng xét lại; nguồn bằng chứng nằm trong hash preview.
  Nhóm đã chốt từ trước được giữ nguyên, không tự thu hồi hoặc sửa lịch sử.
- Nhắc hạn đăng ký khóa luận dùng cùng điều kiện, không còn kiểm credits. Không bật
  worker chính. Điều kiện, người nhận và cách xét thực tập giữ nguyên.
- Student xem GPA, điều kiện GPA, xác minh nợ môn và lý do tại `/Student/Thesis`
  và trang nguyện vọng. Admin xem số đếm và danh sách lọc/phân trang trong
  `/Admin/RoundReadiness?module=Thesis&id=ID`; chỉ đọc, chưa có nút xác nhận học vụ.

GPA1.99: không đạt;2.00/2.01: đạt GPA; null/âm/>4: chưa hợp lệ. GPA đạt nhưng chưa
xác minh vẫn không được gửi nguyện vọng chính thức. Có nợ môn thì không đủ điều
kiện. Chỉ GPA đạt và snapshot hợp lệ không nợ môn mới được qua điều kiện học vụ;
các guard lịch/nhóm/quyền/đề tài/quota tiếp tục áp dụng. Trên môi trường chính,
nguồn chưa được tích hợp nên chưa sinh viên nào được hệ thống tự xác nhận không nợ môn.

## Dữ liệu và quy trình cần duyệt

Nguồn chính thức phải xác định theo Student và đợt: danh sách học phần còn nợ
(hoặc xác nhận chính thức không còn môn nợ), kỳ/thời điểm chốt, mã tài liệu nguồn,
hash tệp và vị trí lưu riêng. Người kiểm tra/xác nhận phải do nhà trường chỉ định;
giữ bốn vai trò, có thể dùng Admin đại diện học vụ, không tự cấp thêm quyền.

Luồng đề xuất: nguồn chính thức → yêu cầu đối chiếu → preview thiếu/trùng/sai
Student/khoa/đợt → người có thẩm quyền xác minh → ghi quyết định có lý do và bằng
chứng → tạo phiên bản mới cùng event lịch sử trong một transaction. Không cập
nhật GPA/tín chỉ trong luồng này. Đọc GPA hiện tại mỗi lần đăng ký/chốt mới, không
dùng GPA snapshot cũ để vượt guard. GPA giảm dưới2 vẫn bị chặn dù xác minh nợ môn còn hiệu lực.

Cần chốt: người có quyền xác minh, nguồn học phần có thẩm quyền, ngày chốt và thời
hạn hiệu lực, xử lý học phần đang chờ điểm, thu hồi/đính chính, tác động tới nhóm đã
được duyệt. Không tự chọn thời hạn hoặc áp dụng hồi tố lên nhóm/điểm đã xác nhận.

| Trạng thái | Căn cứ / quyền | Cho đăng ký chính thức |
| --- | --- | --- |
| Chưa xác minh | Thiếu/không hợp lệ/hết hiệu lực bằng chứng, chưa có kết luận có thẩm quyền | Không |
| Đủ điều kiện | GPA hiện tại2.0–4.0; xác minh không nợ môn còn hiệu lực, đúng Student/đợt, căn cứ/người/lịch sử hợp lệ | Có, sau kiểm các guard khác |
| Không đủ điều kiện | GPA hợp lệ dưới2.0 hoặc xác minh còn nợ môn | Không |

## Schema đề xuất — WAITING_APPROVAL

[SQL DRAFT](../database/proposals/20261127_ThesisAcademicVerifications_DRAFT.sql)
đề xuất `ThesisAcademicVerifications` và `ThesisAcademicVerificationEvents`.
FK tới Students/ThesisRounds/Users; unique một kết luận hiện hành mỗi Student/đợt;
rowversion, trạng thái ba mức, nợ môn nullable (null không có nghĩa không nợ môn),
nguồn/hash, người/ngày/hạn xác minh; events có snapshot trước/sau, actor/lý do,
operation key chống lặp và index tra lịch sử. Không cascade xóa lịch sử.

SQL mặc định RETURN, từ chối database chính; chưa chạy native, chưa scaffold hoặc
thêm vào DbContext. Ràng buộc trạng thái phải có bằng chứng/người/thời điểm; CHECK
không thay kiểm quyền và xác thực nguồn. Bất biến events phải được cưỡng chế bằng
quyền DB hoặc trigger được duyệt. Sau khi duyệt, mới xây UI/API xác nhận, adapter
thật và tests transaction/concurrency/native SQL. Draft GPA/tín chỉ tổng quát cũ
đã đánh dấu không còn áp dụng cho Thesis; không chạy nó để làm module này hoạt động.

Kết quả kiểm thử lần này ở [completion-20261127.md](completion-20261127.md).
