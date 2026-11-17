---
core: dotnet-test/run-tests
binding-revision: "1"
mode: extend
---

# Ngữ cảnh chạy kiểm tra của đồ án

Đọc [hướng dẫn kỹ thuật](../../../AGENTS.md) và
[quy tắc nghiệp vụ chung](../../../../../AGENTS.md) nếu chưa được nạp.
Ngữ cảnh này bổ sung Skill gốc, không thay đổi package, runner hay bộ kiểm tra.

## Vị trí và cơ chế hiện có

- Git/project root: `source/DoAnTotNghiep` trong workspace đồ án.
  Workspace root nằm hai cấp phía trên project root.
- Solution ở workspace root: `DO_AN_TOT_NGHIEP.slnx`; hiện chỉ liệt kê ứng dụng web.
- Hai project dưới `tests` là executable console `net10.0`, không phải project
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

- Không tự thêm `--allow-main-rollback-tests` hoặc bỏ cơ chế bảo vệ.
  Chế độ ghi thử/rollback trên database chính cần được cho phép riêng cho thao tác đó.
- Không tự tạo database SQL Server thử, seed fixtures, chạy script `.qa`, bootstrap Admin,
  migration hoặc script khởi tạo để làm cho kiểm tra chạy được.
- Tham khảo [quy trình kiểm tra cấp tài khoản](../../../../../docs/phuong-an-cap-tai-khoan-hang-loat.md).
- Báo cáo đúng lệnh, working directory, exit code và kết quả console thực tế.
  Phân biệt lỗi restore/build với lỗi assertion. Không tự gán số test Passed/Failed/Skipped
  nếu chương trình không cung cấp các số đó; chỉ đếm khi có bằng chứng đầy đủ.
- Chỉ đọc bộ hướng dẫn hiện có khi yêu cầu dừng ở tư vấn/cấu hình.
