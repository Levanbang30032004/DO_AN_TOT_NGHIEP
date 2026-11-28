# Quy tắc nghiệp vụ áp dụng khi bàn giao

Bản tóm tắt quy tắc đã được chủ dự án chốt, cập nhật 28/11/2026. Trong workspace
đầy đủ, đọc thêm `AGENTS.md` ở workspace; khi clone riêng repository, dùng tài liệu
này cùng `AGENTS.md` tại Git root. Không dùng tài liệu lịch sử để tự đổi quy tắc.

## Hướng triển khai chính thức từ yêu cầu giảng viên — 28/11/2026

Chủ dự án đã cho phép bắt đầu yêu cầu mới từ commit `d04e8c7`. Trục nghiệp vụ:
**Đăng ký học phần → Phân công → Thực hiện → Đánh giá → Tổng hợp kết quả**.
Danh sách đăng ký do nhà trường cung cấp; Admin tiếp nhận bằng mã sinh viên hiện
có, tách khỏi cấp tài khoản, nguyện vọng và placement. Nhà trường xét học vụ trước khi cung cấp danh sách; website không xác minh nợ môn. Tuyển dụng
vẫn giữ như kênh hỗ trợ. Một giảng viên hướng dẫn nhiều sinh viên không đồng nghĩa
những sinh viên đó cùng làm một nhóm đề tài.

Giai đoạn 3 từ b9d2f01 đã nối màn hình chuẩn bị Excel/thủ công với dữ liệu hiện
có và kiểm tra chương trình trong snapshot; xem [thiết kế trình duyệt](stage3-design.md).
Chưa có xác nhận nhập học phần, cấu hình tín chỉ, phân bổ trường chủ động, hội
đồng hoặc công thức điểm mới được đưa vào vận hành. Số tín chỉ 4/8/12/15 và định
mức8 là ví dụ, không phải dữ liệu K63. Không suy khóa từ MSSV/tên lớp hoặc lấy
`Classes.CohortYear` chưa đối chiếu làm ánh xạ chính thức.

Điểm thực tập 50/50, ba thành phần đồ án và tổng hợp theo tín chỉ đang chờ quy
định chính thức. Tiếp tục giữ điểm/phiếu/biên nhận đã công bố và công thức cũ bên
dưới. `MaxThesisQuota` đang tính theo nhóm; không đổi ý nghĩa sang số sinh viên
cho đợt cũ. Thiết kế mới phải ghi đơn vị định mức và phiên bản áp dụng theo đợt.

Tiến độ tám nhóm yêu cầu, thiết kế schema duy nhất, quyết định cần duyệt và kết
quả thực chạy nằm tại [mục yêu cầu giảng viên trong README](../README.md#stage3-implementation).
Không tạo `PROJECT_PROGRESS.md` hoặc hồ sơ tiến độ riêng. Các đề xuất học vụ cũ
vẫn chỉ là DRAFT; việc bắt đầu yêu cầu mới không phải phê duyệt chạy SQL hay
phê duyệt schema hoặc ghi dữ liệu thật. Quyết định học vụ cũ đã được thay bằng [GPA và danh sách học phần](course-enrollment-policy.md).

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
- Quyết định thay thế ngày 28/11/2026: cả thực tập và khóa luận cần GPA hợp lệ
  từ 2.0/4, có tên trong danh sách đăng ký học phần chính thức đã được nhà trường
  xét duyệt và Admin tiếp nhận, Student hoạt động, đúng khoa, khóa đào tạo, chương trình, đợt
  và thời gian/ràng buộc nghiệp vụ. Không kiểm tra nợ môn hoặc tín chỉ tích lũy
  tối thiểu. Danh sách tài khoản và danh sách học phần là hai danh sách riêng;
  không mặc định toàn bộ 318 K63 đã được xét duyệt đăng ký học phần.
  Mở đợt/lập nhóm độc lập học vụ. Schema nguồn chưa triển khai thì chưa xác nhận
  tên trong danh sách; không bật fixture hoặc bỏ guard cho sinh viên đạt GPA.
  Xem [quy định và 13 bảng đề xuất](course-enrollment-policy.md). Hai bảng
  AcademicVerifications/AcademicVerificationEvents và SQL xác minh cũ đã bị
  thay thế. Quy định ngày 27/11 và quy định trước đó ngày 28/11 hết hiệu lực.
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
