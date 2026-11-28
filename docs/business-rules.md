# Quy tắc nghiệp vụ áp dụng khi bàn giao

Bản tóm tắt quy tắc đã được chủ dự án chốt, cập nhật 28/11/2026. Trong workspace
đầy đủ, đọc thêm `AGENTS.md` ở workspace; khi clone riêng repository, dùng tài liệu
này cùng `AGENTS.md` tại Git root. Không dùng tài liệu lịch sử để tự đổi quy tắc.

## Hướng triển khai chính thức từ yêu cầu giảng viên — 28/11/2026

Chủ dự án đã cho phép bắt đầu yêu cầu mới từ commit `d04e8c7`. Trục nghiệp vụ:
**Đăng ký học phần → Phân công → Thực hiện → Đánh giá → Tổng hợp kết quả**.
Danh sách đăng ký do nhà trường cung cấp; Admin tiếp nhận bằng mã sinh viên hiện
có, tách khỏi cấp tài khoản, xác minh nợ môn, nguyện vọng và placement. Tuyển dụng
vẫn giữ như kênh hỗ trợ. Một giảng viên hướng dẫn nhiều sinh viên không đồng nghĩa
những sinh viên đó cùng làm một nhóm đề tài.

Trong lượt đầu chỉ rà soát, thiết kế và chuẩn bị kiểm tra dữ liệu xem trước.
Chưa có xác nhận nhập học phần, cấu hình tín chỉ, phân bổ trường chủ động, hội
đồng hoặc công thức điểm mới được đưa vào vận hành. Số tín chỉ 4/8/12/15 và định
mức8 là ví dụ, không phải dữ liệu K63. Không suy khóa từ MSSV/tên lớp hoặc lấy
`Classes.CohortYear` chưa đối chiếu làm ánh xạ chính thức.

Điểm thực tập 50/50, ba thành phần đồ án và tổng hợp theo tín chỉ đang chờ quy
định chính thức. Tiếp tục giữ điểm/phiếu/biên nhận đã công bố và công thức cũ bên
dưới. `MaxThesisQuota` đang tính theo nhóm; không đổi ý nghĩa sang số sinh viên
cho đợt cũ. Thiết kế mới phải ghi đơn vị định mức và phiên bản áp dụng theo đợt.

Tiến độ tám nhóm yêu cầu, thiết kế schema duy nhất, quyết định cần duyệt và kết
quả thực chạy nằm tại [mục yêu cầu giảng viên trong README](../README.md#teacher-requirements).
Không tạo `PROJECT_PROGRESS.md` hoặc hồ sơ tiến độ riêng. Các đề xuất học vụ cũ
vẫn chỉ là DRAFT; việc bắt đầu yêu cầu mới không phải phê duyệt chạy SQL hay
phê duyệt nguồn nợ môn thật.

## Quy tắc đang vận hành và phải bảo toàn

- Đúng bốn vai trò: Admin, Student, Lecturer, Employer. Admin đại diện nhà trường.
- Admin cấp tài khoản Student từ danh sách chính thức, bằng Excel hoặc thủ công.
  Student không tự đăng ký, không chờ duyệt và không buộc đổi mật khẩu lần đầu.
- Admin cấp tài khoản Lecturer. Employer tự đăng ký và cần Admin duyệt trước khi
  có quyền sử dụng. Không kích hoạt tài khoản chỉ để đọc thông báo từ chối.
- Một đại diện hợp lệ nộp báo cáo tiến độ chung của nhóm theo từng mốc; thành viên
  được đọc báo cáo chung. Không buộc từng thành viên nộp báo cáo nhóm riêng.
- Giữ thuật toán ghép đang có: nguyện vọng, GPA, chỉ tiêu và quy tắc đã triển khai.
  Student đề xuất đề tài và Lecturer xếp hạng nhóm chưa được phê duyệt.
- Điểm thực tập: doanh nghiệp 60%, giảng viên 40%. Điểm khóa luận: hướng dẫn 50%,
  phản biện 50%. Ưu tiên phiếu cá nhân hợp lệ trước phiếu nhóm cùng người chấm;
  thang 10, làm tròn hai chữ số, thiếu thành phần thì không công bố.
- Quy định chủ dự án chốt ngày 27/11/2026 cho khóa luận/đồ án: GPA ≥ 2.0/4 và
  không nợ bất kỳ môn học nào; chỉ đủ điều kiện chính thức khi cả hai được đáp ứng.
  Không yêu cầu tín chỉ tối thiểu thay cho không nợ môn. Thiếu GPA hợp lệ hoặc thiếu
  bằng chứng xác minh nợ môn thì chưa xác nhận đăng ký. Lập nhóm/mở đợt là thao tác
  riêng, không xác nhận học vụ. Không bỏ ràng buộc đề tài, thời gian, sĩ số, quota.
- Quy định thực tập được chủ dự án chốt ngày 28/11/2026: GPA hợp lệ từ 2.0/4,
  không nợ bất kỳ môn học nào có xác minh riêng theo sinh viên/học phần/đợt;
  Student đang hoạt động, đúng khoa và thời gian đăng ký. Không yêu cầu tín chỉ
  tích lũy tối thiểu; cấu hình ngưỡng cũ không thay thế quy định này. GPA đạt nhưng
  thiếu chứng cứ nợ môn vẫn chưa đủ điều kiện. Mở đợt chỉ công bố lịch/phạm vi.
  Nguồn xác minh thật/schema đang chờ duyệt; adapter mặc định trả chưa xác minh.
  Xem [thiết kế xác minh thực tập](internship-academic-verification.md).
  Không dùng fixture làm chính sách, không sửa học lực để vượt guard.
- Giữ Boldo/Gentelella, navy/mint và Database First với 30 bảng hiện hành.
- Database chính `DO_AN_TOT_NGHIEP` chỉ được SELECT cần thiết trong nhiệm vụ này.
  Không ghi thử dù có rollback, không seed/reset/scaffold/migration/ALTER schema.
- Không tự thay GPA, tín chỉ, mật khẩu, quyền, trạng thái nghiệp vụ, thông báo hoặc
  điểm thật. SQL trong `database/proposals` chỉ là bản nháp chờ duyệt.
- Không đưa dữ liệu sinh viên thật, Excel bàn giao, mật khẩu/hash, cấu hình bí mật
  hoặc backup vào Git. Thư mục file riêng tư và khóa DataProtection lưu riêng.
- Giữ thay đổi chưa commit của chủ dự án. Cập nhật README theo kết quả thực chạy;
  không tự stage/commit/push, không tự đánh dấu nghiệm thu.

Đề xuất hiện hành: [các quyết định còn thiếu](proposals-20261127.md).
