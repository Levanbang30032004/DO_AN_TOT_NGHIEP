# Database bàn giao

Ứng dụng hiện hành là EF Core Database First với 30 bảng. Không có migration,
seed hoặc script tự chạy khi khởi động. **Không chạy bất kỳ tệp nào trong thư mục
này lên database chính `DO_AN_TOT_NGHIEP`.**

- `baseline/30-tables-clean-DRAFT.sql`: DDL sạch trích từ schema workspace đã rà
  soát; không tài khoản, mật khẩu/hash, học lực, dữ liệu sinh viên, đường dẫn server
  hoặc backup. Không CREATE DATABASE/USE. Mặc định chỉ trả thông báo và RETURN.
  Chưa chạy native; cần DBA duyệt để dùng trên DB thử riêng trống được cho phép.
- `proposals/*_DRAFT.sql`: bảng học vụ/đính chính đề xuất **WAITING_APPROVAL**,
  không nằm trong 30 bảng hiện hành. Không scaffold, không áp dụng lên môi trường nào.

Bản SQL gốc ngoài Git root và archive/reference lịch sử không được chép nguyên
khối vì có lệnh chọn/tạo database và có thể có dữ liệu không thuộc phạm vi bàn giao.
Baseline sạch có 30 CREATE TABLE, không INSERT dữ liệu hay tự tạo Admin. Metadata
bốn role/catalog và tài khoản thử cần quy trình tạo tổng hợp riêng được duyệt; RAM
checks đã tự tạo fixtures, không cần chạy SQL này.

DDL nháp và mapping được kiểm tra tĩnh; chưa xác nhận schema đang chạy hoàn toàn
trùng snapshot hoặc tính hợp lệ native trên máy mới. Kịch bản và điều kiện ghi
tại [native-sql-validation.md](../docs/native-sql-validation.md).

Quyết định thay thế 28/11: bỏ AcademicVerifications/AcademicVerificationEvents,
không tạo cột/bảng lưu nợ môn. Hai SQL DRAFT học vụ ngày27 còn nguyên phần DDL
lịch sử nhưng đã thêm PRINT/RETURN vô điều kiện trước mọi DDL và guard cũ; không
sử dụng để triển khai. [Thiết kế hiện hành](../docs/course-enrollment-policy.md)
giữ 13 bảng đề xuất, Giai đoạn3 là 5 bảng danh mục/chương trình/scope/batch/enrollment.
Chưa có DDL mới được phê duyệt, chạy native hoặc áp dụng. Không sửa 30 entity/mapping.

Giai đoạn 3 từ `b9d2f01`: một phương án cuối cùng tại
[stage3-design.md](../docs/stage3-design.md); script
[20261128_Stage3_CourseEnrollments_DRAFT.sql](proposals/20261128_Stage3_CourseEnrollments_DRAFT.sql)
thêm 5 bảng, một FK nullable trong Students, indexes/constraints và 10 guard
trigger (5 bảng mới và 5 bảng cũ). Mặc định không chạy, từ chối main, không seed.
Mới soạn/kiểm tĩnh, chưa chạy SQL Server. Chưa sửa entity/DbContext. Sau duyệt
phải kiểm native và cấu hình EF OUTPUT cho bảng có trigger trước mở writer;
không bật DDL với bản app chưa tương thích. Backup/rollout/phục hồi trong thiết kế.

## Giai đoạn 3 đã phê duyệt từ 81fd48f

Trạng thái mới thay các câu WAITING_APPROVAL ở lịch sử phía trên: SQL đã áp dụng
trên DO_AN_STAGE1_TEST_STAGE3_20261128, 35 bảng/10 trigger, dữ liệu hoàn toàn tổng
hợp. Không truy cập main. Có full metadata preflight, dấu CreationTransactionId
trên batch và guard ngăn thêm enrollment sau commit. Entity/mapping hai mode đã
được tích hợp và kiểm native; không sinh migration/scaffold.

[Artifact triển khai](deployment/20261128_Stage3_APPROVED.sql) chưa chạy trên main;
mặc định hai opt-in đều tắt. [Hướng dẫn](../docs/stage3-deployment.md) gồm backup,
compatibility, thứ tự triển khai và phục hồi. Chỉ lệnh opt-in SQL riêng mới kết
nối DB thử; runner RAM/Chrome mặc định không chạy SQL. Kết quả thực tại
[README](../README.md#stage3-approved).
