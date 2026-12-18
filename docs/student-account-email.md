# Email cấp tài khoản cho sinh viên mới

## Admin

1. Thêm một sinh viên hoặc xem trước và xác nhận file Excel bằng quy trình hiện tại.
2. Sau khi tài khoản được lưu, chọn **Gửi email cấp tài khoản** để mở lượt mới. Kiểm tra số người nhận, đánh dấu **Gửi thông tin tài khoản qua email cho sinh viên** rồi xác nhận.
3. Theo dõi trạng thái trong lượt hoặc qua **Quản lý sinh viên → Lịch sử gửi email**. Có thể gửi lại những dòng gửi thất bại. Trạng thái **Chưa xác nhận tiếp nhận** cần đối chiếu với máy chủ email trước khi quyết định cách hỗ trợ sinh viên. Hệ thống không tự gửi lại các dòng này.
4. Tải Excel bàn giao một lần trong 15 phút nếu cần. Sau khi sinh viên thiết lập mật khẩu qua email, mật khẩu ban đầu trong Excel mất hiệu lực. Tài khoản cũ, dòng lỗi, dòng trùng và chức năng cấp lại mật khẩu cũ không tham gia lượt gửi mới.

Tính năng lưu đối tượng nhận của đúng lượt đã commit. Mỗi thư dành cho một người, không chứa mật khẩu, GPA, tín chỉ hoặc danh sách sinh viên. Liên kết có hạn 30 phút, nằm sau dấu `#` để trình duyệt không gửi token trong URL HTTP. Việc mở liên kết chưa đổi mật khẩu. Thay đổi chỉ có hiệu lực sau POST hợp lệ. Nhân viên quản trị chỉ xem được lượt do mình tạo.

## Cấu hình Development và kiểm thử

Bật có chủ đích `StudentAccountEmail__Enabled=true`. Gán `StudentAccountEmail__Directory` tới thư mục tuyệt đối riêng tư, nằm ngoài `wwwroot` và tách khỏi các kho Production. Kho tự tách theo tên môi trường. Bảo toàn ACL, key ring DataProtection và tên ứng dụng hiện có khi khởi động lại muốn đọc tiếp hàng đợi. Chỉ cấp quyền đọc/ghi cho tài khoản chạy app. Tắt tính năng bằng cách bỏ hoặc đặt `Enabled=false`. Không có migration.

Chỉ dùng database thử nghiệm biệt lập hoặc SQLite RAM trong bộ kiểm. `Email__Provider=DevMail` trong Development ghi thư giả vào thư mục `Account__DevMailDirectory` riêng. SMTP thử nghiệm phải là địa chỉ loopback dạng số. SMTP không STARTTLS chỉ được dịch vụ hiện tại chấp nhận ở môi trường `Testing`. Bộ kiểm mới sử dụng transport giả cục bộ. Chỉ địa chỉ thuộc `.invalid` hoặc `.test` đủ điều kiện trong Development/Testing. Cấu hình `Account__PublicBaseUrl` là URL loopback của phiên thử và giữ `Notifications__Reminders__Enabled=false`.

`StudentAccountEmail__SendIntervalMs` mặc định 3000, cho phép 250–3600000. Một worker nhận gửi lần lượt. Lỗi SMTP từ chối tạm thời được thử tối đa ba lần mỗi chu kỳ với khoảng chờ tăng dần. Trường hợp mất kết nối sau khi có thể đã giao thư hoặc dừng giữa gửi được đánh dấu chưa xác nhận và có thể tiếp tục kiểm các sinh viên khác. Tác vụ chỉ mở lượt trong 7 ngày kể từ tạo. Bản ghi lịch sử được giữ để đối chiếu, chủ vận hành quản lý thời gian lưu kho theo chính sách quyền riêng tư.

## Gmail khi có phê duyệt vận hành

Cấu hình tại môi trường triển khai đã được duyệt với `Email__Provider=Smtp`, `Email__Smtp__Host=smtp.gmail.com`, `Email__Smtp__Port=587`, `Email__Smtp__StartTls=true`, cùng `Email__Smtp__From`, `Email__Smtp__FromName`, `Email__Smtp__Username` và `Email__Smtp__Password`. Nếu tổ chức cho phép App Password, bật xác minh hai bước và lưu App Password bằng kho bí mật hoặc biến môi trường của máy chủ. Trường học/doanh nghiệp có thể áp chính sách chặn tùy chọn này. [Cấu hình SMTP Gmail](https://support.google.com/mail/answer/7104828) · [Điều kiện App Password](https://support.google.com/mail/answer/185833).

Cần `Account__PublicBaseUrl` trỏ đến HTTPS mà sinh viên truy cập được. Chỉ bật `StudentAccountEmail__Enabled` sau khi đã bố trí kho tệp/keys riêng tư, cấu hình chính thức được duyệt và hiệu chỉnh tốc độ theo hạn mức tài khoản. Website chỉ chạy localhost trên laptop không cung cấp đường dẫn thiết lập từ thiết bị của sinh viên.

Launcher Production ưu tiên các khóa trong `RuntimeMain/production.active.json` so với biến môi trường cùng tên. Nếu cấu hình được duyệt hiện đặt `Email.Provider=Disabled`, cần duyệt lại cấu hình active khi chuyển sang `Smtp` và khi thay địa chỉ HTTPS. Giữ mật khẩu SMTP ngoài tệp cấu hình được commit. Nhập bí mật trực tiếp vào cơ chế lưu bí mật trên máy chạy website, không đưa vào lệnh có giá trị rõ hoặc gửi qua chat.

## Đối chiếu triển khai

| Phần | Tệp chính |
|---|---|
| Tạo sinh viên và mở lượt sau commit | `StudentsController.cs`, `StudentAccountService.cs`, `StudentAccountViewModels.cs`, các View `Students/Index`, `Created` và `Import` |
| Lưu, gửi, lịch sử và thử lại | `StudentAccountMailStore.cs`, `StudentAccountMailService.cs`, `StudentAccountMailWorker.cs`, `StudentAccountEmailsController.cs`, `StudentMailViewModels.cs`, `Areas/Admin/Views/StudentAccountEmails/` |
| Thiết lập mật khẩu bằng liên kết | `StudentAccountSetupController.cs`, `SetStudentAccountPassword.cshtml`, `StudentAccountPasswordUnavailable.cshtml`, `student-account-setup.js` |
| SMTP dùng chung và đăng ký dịch vụ | `EmailSender.cs`, `Program.cs` |
| Kiểm thử cô lập | `tests/StudentAccountMail.Checks/` |

| Nhóm kiểm | Kết quả |
|---|---|
| Tạo thủ công và import 1, 10, 318 sinh viên giả | Đạt. Kiểm luôn dòng sai email, mã/email cũ, GPA và tín chỉ. 318 địa chỉ trong lô lớn nhận đúng một thư mỗi người qua transport giả. |
| Xác nhận và phân quyền | Đạt. Trước xác nhận không phát sinh thư. Bấm lại không gửi trùng. Admin khác và Student không mở hoặc gửi thay chủ lượt. |
| SMTP và lỗi | Đạt. Một thư MIME thực đi qua listener SMTP giả loopback, có một người nhận và cả HTML/văn bản. Mô phỏng từ chối vĩnh viễn, lỗi tạm thời và trạng thái bị gián đoạn. |
| Token và tài khoản | Đạt. Kiểm token bị sửa, hết hạn sau 30 phút, sử dụng lại, token cũ sau thử lại, cập nhật mật khẩu và đăng nhập. Mật khẩu trước đó không đăng nhập được. |
| Bàn giao và dữ liệu | Đạt trên fixture. Excel tải được, hồ sơ cũ và số bản ghi thực tập/nhóm khóa luận được giữ. |
| Khôi phục và log | Hai tiến trình Release dùng chung kho mã hóa trong lượt thử trên SQL Server tổng hợp `DO_AN_STAGE1_TEST_STAGE3_20261128`. Sau khi tiến trình đầu dừng ngay tại bước SMTP giả đã tiếp nhận, tiến trình sau xử lý đúng một lượt đang chờ và giữ lượt gián đoạn ở trạng thái chưa xác nhận. Hai tài khoản giả mới giữ nguyên. Các đường ứng dụng chỉ log loại lỗi/trạng thái. Token không đi qua URL HTTP. |

Build Debug và Release đạt 0 lỗi và 0 cảnh báo. 35 ca kiểm email và 67 ca hồi quy cấp tài khoản chạy trên TestServer hoặc SQLite RAM. Lượt thử khởi động lại dùng đúng database SQL tổng hợp nêu trên với hai tài khoản giả mới. Các bộ kiểm không dùng database Production.

Chrome đã kiểm xác nhận gửi, thư của đúng người nhận, thiết lập mật khẩu, đăng nhập và trạng thái Admin ở 1440 px. Trang trạng thái không tràn chiều ngang toàn trang tại 390 px. Phiên `--browser-host` chỉ mở cổng loopback `5127`. Khi dùng fixture này, mở `/__synthetic-mailbox` để xem thư giả mới nhất. Thêm `?to=<địa chỉ .invalid vừa tạo>` để xem riêng thư của một sinh viên. Hộp thư này thuộc công cụ kiểm thử và không có trong ứng dụng Production.
