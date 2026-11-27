---
core: dotnet-test/run-tests
binding-revision: "1"
mode: extend
---

# Ngữ cảnh chạy kiểm tra của đồ án

Đọc [hướng dẫn kỹ thuật](../../../AGENTS.md) và
[quy tắc nghiệp vụ bàn giao](../../../docs/business-rules.md) nếu chưa được nạp.
Ngữ cảnh này bổ sung Skill gốc, không thay đổi package, runner hay bộ kiểm tra.

## Vị trí hiện hành từ 27/11/2026

Tests chuẩn bàn giao nằm trong `tests` ngay tại Git root. Solution hiện hành là
`DoAnTotNghiep.slnx` tại Git root, gồm web và các console checks; bản ngoài workspace
được giữ làm lịch sử. Dùng [testing.md](../../../docs/testing.md): restore/build
với `--artifacts-path artifacts`, `npm ci`, `npm run checks`, `npm run checks:chrome`.
Runner mặc định chọn 17 suite SQLite RAM/TestServer, không chạy SQL hoặc SMTP thật.
`StudentAccounts.Checks` chỉ build, không chạy vì phụ thuộc SQL. Chrome mở host
loopback tổng hợp và kiểm cổng đã đóng khi kết thúc. Không dùng kết quả RAM để kết
luận native SQL. Những lệnh workspace dưới đây giữ để tra cứu bản cũ, không phải
lệnh chạy chuẩn từ clone riêng.

## Vị trí và cơ chế lịch sử trong workspace đầy đủ

- Git/project root: `source/DoAnTotNghiep` trong workspace đồ án.
  Workspace root nằm hai cấp phía trên project root.
- Solution ở workspace root: `DO_AN_TOT_NGHIEP.slnx`; hiện chỉ liệt kê ứng dụng web.
- Các project kiểm tra dưới `tests` là executable console `net10.0`, không phải project
  xUnit/MSTest/NUnit/TUnit đã cấu hình test adapter.
- Không chọn `dotnet test` chỉ vì có thư mục `tests` hoặc package MVC.Testing.
  Exit code thành công của solution không chứng minh các console checks đã chạy.
- Không thêm test SDK, adapter, package hoặc thay bộ kiểm tra để khớp ví dụ trong Skill.

## Lệnh tham khảo khi người dùng yêu cầu chạy kiểm tra

Các lệnh dưới đây chạy từ **workspace root**, không phải Git root của ứng dụng.
Không chạy chúng chỉ để xác nhận việc cài Skill; `dotnet run` có thể restore/build.

Kiểm tra cấp tài khoản trong bộ nhớ:

```powershell
dotnet run --project .\tests\StudentProvisioning.UnitChecks\StudentProvisioning.UnitChecks.csproj
```

Project này dùng SQLite trong RAM; source hiện có không đọc connection string SQL Server
hoặc khởi động ứng dụng chính. Kiểm tra lại điều này nếu source thay đổi.

Kiểm tra HTTP chế độ chỉ đọc, chỉ khi đã được phép truy cập SQL Server:

```powershell
dotnet run --project .\tests\StudentAccounts.Checks\StudentAccounts.Checks.csproj -- --read-only
```

Project HTTP lấy content root từ working directory rồi nối `source/DoAnTotNghiep`.
Cờ `--read-only` vẫn kết nối SQL Server; không đồng nghĩa kiểm tra offline.
Xác minh đích kết nối và chế độ interceptor trước khi chạy.

## Giới hạn database và báo cáo

- `tests/Stage1.Checks` mặc định dùng SQLite RAM/TestServer; `browser-checks.cjs`
  dùng Playwright/Chrome đã có và tự dừng bridge loopback sau khi kiểm tra.
  Chế độ SQL của bộ này chỉ dành cho database `DO_AN_STAGE1_TEST_*` được cho phép,
  có schema và chưa có Users, qua `STAGE1_SQL_TEST_CONNECTION` cùng hai cờ
  `--sql-server --allow-test-database-writes`. Có cờ không đồng nghĩa đã có quyền chạy.
  Runner không tự tạo SQL database/schema và từ chối database chính; ghi rõ test CLI core
  và bộ đổi/khôi phục mật khẩu riêng cho bốn vai trò vẫn dùng RAM khi báo kết quả.
  Lệnh/kết quả hiện hành nằm trong README ở workspace root.
- Không tự thêm `--allow-main-rollback-tests` hoặc bỏ cơ chế bảo vệ.
  Chế độ ghi thử/rollback trên database chính cần được cho phép riêng cho thao tác đó.
- Không tự tạo database SQL Server thử, seed fixtures, chạy script `.qa`, bootstrap Admin,
  migration hoặc script khởi tạo để làm cho kiểm tra chạy được.
- Trong workspace đầy đủ có tài liệu cấp tài khoản hàng loạt tại docs của workspace;
  bản bàn giao tuân thủ [quy tắc hiện hành](../../../docs/business-rules.md).
- Báo cáo đúng lệnh, working directory, exit code và kết quả console thực tế.
  Phân biệt lỗi restore/build với lỗi assertion. Không tự gán số test Passed/Failed/Skipped
  nếu chương trình không cung cấp các số đó; chỉ đếm khi có bằng chứng đầy đủ.
- Chỉ đọc bộ hướng dẫn hiện có khi yêu cầu dừng ở tư vấn/cấu hình.
