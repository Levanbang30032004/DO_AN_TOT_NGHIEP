# Rà soát nội dung hiển thị — 01/12/2026

Phạm vi: nhãn, hướng dẫn và thông báo thuộc mã ứng dụng, giao diện bốn vai trò,
cùng dấu hiệu mất ký tự trong dữ liệu văn bản trên main. Không sửa dữ liệu
nghiệp vụ, tài khoản, schema, phân quyền hoặc công thức điểm.

## Các sửa đổi

- Menu dùng chung: sửa bốn chuỗi mất dấu thành “Doanh nghiệp đối tác”, “Phân bổ
  thực tập”, “Sinh viên nhà trường giới thiệu”, “Nơi thực tập và tiếp nhận”.
- Nhập sinh viên: “Import Excel sinh viên” thành “Nhập danh sách sinh viên từ
  Excel”; Việt hóa tiêu đề kết quả, nút xác nhận, “worksheet” và nhãn chọn tệp.
  Giữ tên cột kỹ thuật MaSinhVien/HoTen/Email/Lop/SoDienThoai và URL/form cũ.
- Trang đào tạo: diễn đạt “Ánh xạ sinh viên” thành “Chương trình của sinh viên”,
  làm rõ nút và văn bản xác nhận, giữ nguyên dữ liệu ánh xạ và điều kiện lưu.
- Danh sách học phần: “Batch” thành “Đợt tiếp nhận”; dịch trạng thái đợt từ mã
  InProgress/Draft/... theo đúng học phần bằng helper trình bày UiText.
- Hội đồng và hồ sơ bảo vệ: dịch trạng thái Draft/Active/Closed và
  Confirmed/Published/Cancelled bằng UiText, không thay mã lưu trong database.
- Kiểm tra sẵn sàng: dịch trạng thái và bỏ câu cũ “Schema quản lý danh sách đang
  chờ duyệt”. Nội dung mới nêu đúng việc có tài khoản khác với đã đăng ký học phần.
  Các điều kiện xét duyệt trong service được giữ nguyên.
- Cập nhật selector/nội dung kỳ vọng ở ba bộ kiểm tra cũ tương ứng nhãn đã đổi;
  không thêm bài kiểm tra sao chép logic của nhãn hoặc chạy toàn bộ hồi quy.

Các tệp chính: Views/Shared/_DashboardSidebar.cshtml;
Features/Shared/ViewModels/UiText.cs; các view Admin của Accounts, Students,
CourseEnrollments, TrainingCatalogs, ThesisDefense và RoundReadiness;
Features/Evaluation/Views/Defense; TrainingCatalogModels và RoundReadinessService.

## Bằng chứng đã kiểm

- Quét tĩnh 384 tệp C#/Razor/JS/CSS của ứng dụng, 16.109 đoạn chuỗi: UTF-8 hợp
  lệ, không còn ứng viên mất dấu theo các mẫu dò đã dùng sau khi loại dấu hỏi
  thuộc URL/biểu thức. Đây không phải chứng nhận chính tả bằng từ điển tiếng Việt.
- Main: chỉ SELECT tuần tự MAXDOP 1, quét 97 cột văn bản thuộc 38 bảng, 1.826
  ô có nội dung. Không phát hiện dấu hỏi hoặc các dấu hiệu mã hóa hỏng được dò.
  Không xuất giá trị tên, nội dung hồ sơ, email, mật khẩu, token hay connection
  string. Không đọc PasswordHash/tệp riêng/nội dung AuditLogs để làm kiểm ngữ.
  Dấu “Â” đơn lẻ trong tên hợp lệ đã được loại khỏi tiêu chí báo lỗi; không sửa
  dữ liệu dựa trên heuristic này. Không khẳng định đã đọc và duyệt từng câu của
  mọi dữ liệu do người dùng nhập hoặc nội dung trong tệp đính kèm.
- Build web và runner TestServer trong artifacts chung: đạt, 0 lỗi/cảnh báo.
  Build này gồm các sửa nhãn trừ hai sửa cuối ở RoundReadiness nêu bên dưới.
- Chrome trên DB tổng hợp dùng chung: 92 cặp vai trò/URL (74 URL khác nhau),
  gồm Admin 45, Student 17, Lecturer 16, Employer 14; HTTP 200, không lỗi JS
  hoặc chuỗi mất dấu được kiểm. Đã mở ảnh kiểm các trang Training và
  CourseEnrollments, thấy nhãn menu và hướng dẫn mới. Không gửi form nghiệp vụ;
  chỉ đăng nhập bằng tài khoản fixture hiện có. Không import/seed/reset DB.
- Một URL sai trong kịch bản `/Student/Evaluations` trả 404: Student dùng
  `/Student/Results`, không có route Evaluations. Đã sửa danh sách URL và chạy
  tiếp từ checkpoint; không coi đó là lỗi website hoặc thêm route mới.
- 1.651 guard tĩnh bàn giao, cú pháp hai tệp JS kiểm liên quan và
  git diff --check đạt. Host Chrome/TestServer đã dừng, cổng thử đóng.

Log và công cụ rà trong workspace `.qa/ui-audit-20261201`, ngoài Git root:
source-audit.json, database-audit.json, browser-audit.json, browser-audit.log,
browser-audit-continue.log và ảnh giao diện kiểm. Giữ log lỗi URL đầu làm lịch sử.

## Phần còn chờ

Sau khi kiểm 90 trang, tìm thêm trạng thái thô và câu cảnh báo cũ ở
RoundReadiness. Lần build đầu bị dừng trước lệnh khi RAM0,42GiB. Sau khi chủ dự án giải phóng RAM còn1,47GiB, build cuối đã đạt0warning/error, kiểm
riêng hai trang RoundReadiness của thực tập/đồ án đạt. Giữ90trang đã đạt và
bổ sung2trang, không chạy lại toàn bộ. MainReadOnly/TestServer hiện có đạt17
kiểm tra: metadata fingerprint nguyên vẹn, account/profile counts, bốn vai trò,
không dữ liệu giả, interceptor chỉSELECT và AuditLogs không tăng. Runner chỉ
chạy mode --main-read-only; không tiếp tục kiểm nghiệm vụ GV-08 hoặc ghi main.
Không còn kiểm thử bị chặn vì RAM trong phạm vi rà nội dung này. Guard tĩnh
cuối1.652đạt; JavaScript/diff đạt. Log bổ sung: browser-audit-final.log,
main-readonly-final.log. Không nhận các kết quả này là đã kiểm từng câu/tệp
nghiệp vụ hay mọi trạng thái có thể phát sinh.
Website cổng 5107 vẫn là phiên dotnet run cũ dùng bin/Debug/net10.0,
không dùng binary mới trong artifacts. Đã hỏi chủ dự án về khởi động lại riêng
website, chưa nhận lựa chọn rõ ràng; chưa dừng/đổi phiên của người dùng. Tải lại
trình duyệt không cập nhật Razor đã biên dịch trong binary cũ. Mã sửa sẵn sàng
để build/khởi động lại sau khi đủ RAM và được xác nhận cho phiên đang chạy.

RAM đầu rà 0,46 GiB; sau chủ dự án giải phóng 2,07 GiB, build và Chrome đã
chạy tuần tự; sau đó còn 0,42 GiB. C/F khoảng 85,60/47,37 GiB, đủ dự trữ
20 GiB và dự trù 2 GiB. Không thay SQL Server, schema verifier hoặc đóng ứng
dụng người dùng. Không tạo database, MainApply, stage, commit hoặc push.

Ba ảnh báo cáo mục 3.4.3 đã chụp trước sửa nội dung vẫn là ảnh lịch sử, không
chỉnh nội dung ảnh hoặc tự tạo thêm lượt import để chụp lại trong nhiệm vụ này.
