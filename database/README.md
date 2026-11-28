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
