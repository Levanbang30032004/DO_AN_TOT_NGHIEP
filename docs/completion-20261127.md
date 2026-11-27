# Hoàn thiện tiếp sau rà soát — 27/11/2026

Đã đối chiếu thay đổi local tại commit tham chiếu `ff1d729`, giữ các phần chưa
commit. Không thay database/schema/học lực/tài khoản hoặc trạng thái thật, không
gửi email/thông báo thật, không bật worker, không stage/commit/push. Ma trận đầy đủ:
[bốn vai trò](feature-matrix.md). Phân biệt code, bằng chứng kiểm thử và điều kiện
sử dụng thực tế; báo cáo này không thay quyết định nghiệm thu của chủ dự án.

## Trạng thái 12 nhóm công việc

| Mục | Trạng thái | Đã có và kiểm tra | Phần chưa thực hiện / nguyên nhân |
| --- | --- | --- | --- |
| 1. Điều kiện học lực | PARTIAL | Admin preview chỉ đọc, đếm dữ liệu thiếu/tín chỉ0/đạt ngưỡng; nút Open và server chặn thiếu cấu hình; cấu hình theo học phần/đợt | WAITING_APPROVAL ngưỡng và nguồn học vụ chính thức; bảng quy tắc/import có lịch sử mới ở proposal |
| 2. Vòng đời đợt | PARTIAL | Preview tác động; khóa luận thiếu đề tài Approved/quota/ngày bảo vệ hoặc sai lịch không được mở; giữ Draft sửa được | WAITING_APPROVAL gia hạn/hủy/phục hồi sau Open; chưa sửa đợt thật và không chuyển ngược trạng thái |
| 3. Thực tập ngoài trường / giấy tờ | WAITING_APPROVAL | Rà soát cột hiện có, đề xuất request/versions/quyền/xác minh người chấm | Chưa có UI/Controller/Service hoàn chỉnh cho các mục này; cần schema và chính sách người duyệt |
| 4. CV mặc định | DONE | Hồ sơ→/Student/Cv, lưu/thay/download, chọn mặc định hoặc tệp mới khi ứng tuyển; CSRF/version/quyền/rollback/orphan có checks | Có thể dùng với storage có quyền ghi; ứng tuyển vẫn cần học lực/đợt hợp lệ. PDF chỉ kiểm ext/size/signature, chưa có antivirus/parser đầy đủ |
| 5. Khóa luận hiện hành | DONE trong phạm vi RAM/Chrome | Đề xuất/duyệt, nhóm/đại diện, nguyện vọng, ghép, phân công, mốc, báo cáo nhóm, chấm/công bố đã kiểm tra lại | Đợt chính chưa được sửa; ProposedByStudentId/LecturerPreferenceRank WAITING_APPROVAL, native SQL chưa kiểm chứng |
| 6. Đính chính | WAITING_APPROVAL | Schema/FK/index nháp và quy trình thu hồi mọi kết quả phụ thuộc, snapshot/events, chống stale/replay | Không có bảng hay endpoint sửa điểm mới, chưa thể dùng đính chính thực tế |
| 7. Thông báo | PARTIAL | Mở sớm gửi lịch dự kiến ngay cho Student đủ điều kiện, chống lặp; nhắc hạn/realtime/rollback/công bố được chạy lại | Thay lịch/hủy sau Open và kênh Employer Rejected WAITING_APPROVAL; worker chính vẫn tắt |
| 8. Email/reset mật khẩu | PARTIAL | IEmailSender + SMTP STARTTLS cấu hình + DevMail Development, fake SMTP/loopback, token một lần và phản hồi chung | WAITING_APPROVAL máy chủ/credentials/HTTPS origin; TLS và delivery SMTP thật chưa kiểm chứng, chưa nối thông báo từ chối |
| 9. Giao diện/lỗi | DONE trong phạm vi kiểm tra | Crawl bốn vai trò, form/menu/redirect/phân trang,320/390/768/1440,403/404/500; sửa status pages làm SignalR401 thành400; Guide mô tả CV đúng | Không tuyên bố mọi trạng thái dữ liệu có thể phát sinh đã được kiểm tra; các workflow trạng thái mới chờ chính sách |
| 10. Native SQL Server | WAITING_APPROVAL | Ma trận ca kiểm tra/backup/restore và guard môi trường riêng | Chưa có DB thử riêng được phép ghi; SQLite không thay bằng chứng native |
| 11. Đóng gói | PARTIAL khi đang xác minh | tests/docs/database/scripts/solution và npm lock nằm trong Git root; config chung không chứa kết nối local | Phải hoàn tất kiểm chứng bản sao nguồn sạch; không đưa dữ liệu thật/backup/App_Data/build output lên Git |
| 12. Triển khai | PARTIAL | Runbook HTTPS/cookie/keys/storage/secrets/SMTP/backup/rate limit, loại cấu hình local khỏi publish | WAITING_APPROVAL host/domain/proxy/ACL/backup/Production; chưa deploy hoặc truy cập từ máy khác |

`DONE trong phạm vi RAM/Chrome` nghĩa phần mã hiện hành đã chạy bằng fixture, không
có nghĩa dữ liệu chính hoặc deployment đủ điều kiện sử dụng. Không có mục BLOCKED
về nghiệp vụ khi đã có thể bàn giao proposal; các quyết định còn thiếu để WAITING_APPROVAL.

## Lỗi và giới hạn ưu tiên

| Mức | Vấn đề / bằng chứng | Hướng xử lý / file |
| --- | --- | --- |
| P0 | Chưa tái hiện lỗi P0 trong phạm vi test tổng hợp; chưa có chứng cứ để khẳng định môi trường thật không còn lỗi | Giữ kiểm chứng native và nghiệm thu của chủ dự án |
| P1 | Thiếu ngưỡng học vụ chính thức; snapshot SELECT ngày26 có tín chỉ0 và đợt không phù hợp tuyển/đề xuất | Không tự điền học lực; dùng [preview](../Services/RoundReadinessService.cs#L11), duyệt [quy tắc/import và phục hồi](proposals-20261127.md) |
| P1 | Thực tập ngoài trường, giấy tiếp nhận/kế hoạch có phiên bản, danh tính người chấm chưa có workflow | [Thiết kế đề xuất](proposals-20261127.md); không tạo placement/phiếu điểm giả |
| P1 | Chưa có quy trình đính chính đã triển khai | [SQL nháp](../database/proposals/20261127_EvaluationCorrectionRequests_DRAFT.sql), không mở UPDATE trước duyệt |
| P1 | Native locking/decimal/unique/rollback/concurrency/backup chưa kiểm chứng | [Kịch bản SQL riêng](native-sql-validation.md); không chạy thử trên main |
| P1 trước deploy | SMTP thật, proxy/trusted forwarded headers, key persistence/restore và ACL chưa xác minh môi trường đích | [Runbook](deployment.md), không public website từ kết quả localhost |
| P2 | Employer Rejected không có cookie nên không đọc được thông báo từ chối trong inbox | Cần chính sách email đã xác minh hoặc token tra cứu; không kích hoạt tài khoản |
| P2 | Interview/Offered, Completed/Dropped, DefenseAllowed và hai cột mở rộng chưa có thao tác riêng | [Quyết định chuyển trạng thái](proposals-20261127.md), không tự thêm nút |
| P2 | CV chỉ xác minh PDF signature; cleanup chạy khi thay CV, không phải worker storage toàn hệ thống | [StudentCvService](../Services/StudentCvService.cs#L25), [PrivateInternshipFiles](../Services/PrivateInternshipFiles.cs); cần thiết kế riêng nếu yêu cầu quét nội dung/virus |
| P2 | Rate limit theo process/IP; known/unknown reset cùng phản hồi nhưng chưa chứng minh đồng nhất thời gian SMTP | [Program](../Program.cs), [recovery](../Services/PasswordRecoveryService.cs); đánh giá hạ tầng nếu nhiều instance |
| P2 đã sửa | Reexecute trang lỗi cho POST SignalR làm401 đổi thành400 | [Program](../Program.cs#L138) chỉ render status page GET/HEAD ngoài hub; có regression |
| P2 đã sửa | Publish có thể kèm appsettings.Development và package metadata | MSBuild Content inventory tái hiện PreserveNewest; [csproj](../DoAnTotNghiep.csproj) loại khỏi publish |

## Kiểm thử mới và cách chạy

Kết quả cuối sẽ được đối chiếu tại README sau khi hoàn tất build/test bản nguồn
cuối. Các số đang có: Debug console17 suite **3.236/0/0**, Chrome12 suite
**1.704/0/0**, crawl176 HTML destinations tại bốn viewport. Đang xác minh thêm hai
ca GET/POST exception thực trong Production TestServer và bản sao nguồn độc lập.
Không dùng kết quả cũ ngày26. Lệnh chuẩn ở [testing.md](testing.md).

Lần build bản sao đầu bị hết dung lượng ổF khi copy native dependencies; đây là
lỗi môi trường build, không tính là assertion nghiệp vụ. Output do phiên này tạo
được chuyển nguyên vẹn sang thư mục tạm ổC để tiếp tục; không xóa file người dùng.

## File thay đổi và điều kiện sử dụng

- CV: [controller](../Controllers/StudentCvController.cs), [service](../Services/StudentCvService.cs),
  [form](../Models/ViewModels/StudentCvForm.cs), [view](../Views/StudentCv/Index.cshtml),
  private file helper, application service/view model/form và link profile.
- Readiness: Admin controller/view, RoundReadinessService/ViewModel; hai round
  services và view danh sách. Không ghi ngưỡng hoặc học lực vào database.
- Thông báo: NotificationEvents/NotificationRecipientResolver; giữ commit filter/
  SignalR/worker đã có, không bật worker chính.
- Email: EmailSender/PasswordRecoveryService/AccountController/Program; cấu hình
  email thật và quyền storage còn cần vận hành cấp, không nằm trong repo.
- Lỗi/Guide: HomeController, StatusPage, Program, Guide. Sai request401/CSRF vẫn
  giữ mã từ server; không reexecute POST chỉ để tạo HTML.
- Bàn giao: solution/tests/scripts/package lock/docs/database/AGENTS/overlay,
  csproj, gitignore, appsettings và hai README. Bản Development riêng được giữ ở
  máy và ignore; SQL nháp chỉ kiểm tra văn bản, chưa chạy.

Tài liệu tham chiếu ngày26 trong README được giữ làm lịch sử; các hàng CV/mở sớm/
đường dẫn tests cũ được thay thế bởi báo cáo và ma trận hiện hành. Không chép dữ
liệu thật hoặc file riêng tư chỉ để làm link lịch sử trong clone hoạt động.
