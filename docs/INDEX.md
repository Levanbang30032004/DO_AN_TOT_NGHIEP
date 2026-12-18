# Mục lục tài liệu

Đọc tài liệu theo mục đích. CLEANUP-01 chỉ tổ chức hướng dẫn; không thay mã
nghiệp vụ, cấu hình hoặc trạng thái nghiệm thu. Các tài liệu FIXLAB/GV vẫn
giữ nguyên đường dẫn, nội dung và bằng chứng.

## Sử dụng và bảo trì hiện tại

| Nhu cầu | Tài liệu |
|---|---|
| Giới thiệu, môi trường, chạy website | [README](../README.md) |
| Quy tắc đang áp dụng, cùng các quyết định gốc | [AGENTS](../AGENTS.md), [nghiệp vụ](business-rules.md) |
| Tìm controller/service/view/tài nguyên | [Bản đồ source](../PROJECT_MAP.md), [bảo trì](MAINTENANCE_GUIDE.md) |
| Chạy kiểm có phạm vi, dùng lại fixture | [Kiểm thử](testing.md) |
| Gửi email cho tài khoản sinh viên mới và kiểm thử SMTP | [Email cấp tài khoản](student-account-email.md) |
| Phê duyệt và trạng thái chuyển Production | [FIXLAB-10C](fixlab10c-deployment-approval.md) |
| Kho chính thức, keys, checkpoint và rollback | [Chuẩn bị main](main-activation-preparation-20261213.md), [vận hành](fixlab10-operations.md) |
| Nghiệp vụ và tiến độ từng giai đoạn | [Kế hoạch FIXLAB](fixlab-plan.md), [mục lục lịch sử](history-index.md) |
| Phạm vi, kết quả và khôi phục CLEANUP-01 | [Bàn giao dọn dẹp](cleanup01-handover.md) |

## Lưu ý khi đọc tài liệu cũ

- Dòng “chưa kích hoạt/chưa triển khai” mô tả thời điểm tài liệu được viết;
  đọc xác nhận10C và cấu hình hiệu lực trước khi kết luận trạng thái hiện tại.
- Một biên nhận PASS là bằng chứng của bản nguồn/binary/fixture được ghi
  trong biên nhận, không tự chứng minh bản khác đã đạt hoặc đã nghiệm thu.
- Không sửa hash, nới guard hoặc chạy lại toàn bộ fixture để làm một script
  trial cũ hoạt động. CLEANUP ghi nhận hash drift riêng và giữ nguyên dữ liệu.
- Phê duyệt triển khai có điều kiện không phải nghiệm thu toàn bộ. Không
  dùng lịch sử cấp quyền DDL để thay giới hạn40 bảng hiện hành.

## Tài liệu và mẫu cấu hình

Mẫu `.production.example.json` và `.trial.example.json` vẫn là mẫu, không
thay thế cấu hình riêng tư trong RuntimeMain. Không chép secret/keys/tệp
nghiệp vụ vào repository hoặc output publish. Các nguồn SQL trong
[database](../database/README.md) được giữ để bảo trì/đối chiếu; đọc tài liệu
không cấp quyền thực thi migration hoặc script triển khai.

Các mẫu được giữ nguyên: [FIXLAB-03 Production](fixlab03.production.example.json),
[FIXLAB-05 Production](fixlab05.production.example.json),
[FIXLAB-05 Trial](fixlab05.trial.example.json),
[FIXLAB-06 Production](fixlab06.production.example.json),
[FIXLAB-10 Production](fixlab10.production.example.json). Nội dung
[đề tài minh họa JSON](demo-thesis-topics-20261202.json) đi kèm tài liệu
trình diễn, không phải dữ liệu được phép tự nhập vào main.
