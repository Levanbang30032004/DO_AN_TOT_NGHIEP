# Website quản lý thực tập và khóa luận tốt nghiệp

Đồ án tốt nghiệp của Lê Văn Bằng, xây dựng bằng ASP.NET Core MVC .NET 10,
C#, Razor và EF Core 10 Database First trên SQL Server. Website có bốn
vai trò: Admin, Student, Lecturer và Employer.

## Chạy website chính trên laptop

Tại workspace `F:\DO_AN_TOT_NGHIEP`, chạy:

```powershell
.\KHOI_DONG_WEBSITE.ps1
```

Nếu terminal đang ở thư mục repository này:

```powershell
& '..\..\KHOI_DONG_WEBSITE.ps1'
```

Mở **https://localhost:5107/Account/Login**. Giữ terminal mở trong lúc sử
dụng; dừng đúng phiên bằng Ctrl+C. Cổng5107 phục vụ HTTPS, không dùng HTTP.
Không mở trùng cổng hoặc tự thay phiên do người dùng chạy.

Launcher dùng bản publish Release, Production và RuntimeMain đã được
phê duyệt. Nó vẫn kiểm RAM≥1,8GiB, dung lượng C/F≥21GiB, identity,
chứng chỉ, keys, checkpoint và receipt; thiếu điều kiện phải xử lý đúng
nguyên nhân. `dotnet run --no-build` dùng binary/profile phát triển,
không thay cho lệnh vận hành Production.

FIXLAB-10C được bàn giao **có điều kiện**: đã có active config và căn cứ
phê duyệt, Stage3/03/05/06/nhắc hạn theo phạm vi được duyệt, Email Disabled.
Không đồng nghĩa đã nghiệm thu toàn bộ. Smoke đăng nhập bốn vai trò,
Excel/tệp sau triển khai còn được ghi theo kết quả thực tế trong
[hồ sơ10C](docs/fixlab10c-deployment-approval.md). CLEANUP-01 không khởi
động website hoặc thay đổi trạng thái này; lúc kiểm kê5107/5127 trống.

## Môi trường và cài đặt source

- Windows, .NET10 SDK để phát triển; ASP.NET Core/.NET10 Runtime để chạy
  bản publish framework-dependent, SQL Server và Windows identity đã cấu hình.
- Node.js≥20 và package-lock hiện có phục vụ công cụ kiểm Chrome; không
  phải một ứng dụng frontend riêng.
- Main là `DO_AN_TOT_NGHIEP`. Kiểm có ghi dùng database tổng hợp hiện có
  `DO_AN_STAGE1_TEST_STAGE3_20261128`, đúng fixture và guard của từng runner.
- Clone source không kèm secret, dữ liệu người dùng, SQL backup, certificate
  private key hoặc DataProtection keys. Cấu hình/kho của laptop là tài nguyên
  riêng tư; không sao chép cấu hình Trial sang main hoặc khởi tạo DB để chạy.

Đọc [AGENTS](AGENTS.md), [nghiệp vụ](docs/business-rules.md) và
[bản đồ source](PROJECT_MAP.md) trước khi sửa. Build phát triển dùng output
chung theo [hướng dẫn kiểm](docs/testing.md); không ghi đè publish/binary
đang được Production hoặc trial sử dụng. Không chạy migration/scaffold lại.
Khi cần cập nhật Debug cục bộ, dùng [build-local-debug.ps1](scripts/build-local-debug.ps1)
sau khi tự dừng phiên phát triển và đạt guard. Build Debug không cập nhật Production.

## Chức năng và chính sách hiện hành

| Vai trò | Phạm vi |
|---|---|
| Admin | Tài khoản, dữ liệu đào tạo/học phần, đợt, phân công GVHD, xét duyệt, phân bổ thực tập, hội đồng, công bố kết quả |
| Student | Học phần/GVHD, nguyện vọng cơ sở thực tập, ứng tuyển, kết quả tiếp nhận, đề tài/nhóm, nhật ký và báo cáo, xem điểm đã công bố |
| Lecturer | Phương án và phản hồi, sinh viên hướng dẫn, thống nhất đề tài, tiến độ, thẩm định và đánh giá đúng phân công |
| Employer | Hồ sơ/vị trí tuyển dụng, tiếp nhận sinh viên, theo dõi và đánh giá đúng quyền |

Giữ GPA-01 đã nghiệm thu; nguyện vọng1–N, mỗi doanh nghiệp một lần;
phân bổ từng lượt NV1→NVn, GPA giảm dần rồi mã sinh viên Ordinal và ID.
Tuyển dụng cho doanh nghiệp hợp lệ None/Active, chặn Suspended; điều phối
nguyện vọng/phân bổ vẫn cần Active. Mở tính năng không bỏ điều kiện học
vụ, GVHD, lịch, ngành hoặc chỉ tiêu.

Hai học phần công bố riêng: thực tập50% doanh nghiệp+50% GVHD theo chính
sách từng đợt; đồ án có ba thành phần với trọng số Admin xác nhận.
GV-08 nằm ngoài luồng sử dụng thông thường; giữ mã và dữ liệu lịch sử.
Không đổi318 phân công chính thức, GPA, lịch, đối tác hoặc điểm để trình diễn.

## Cấu trúc và kiểm thử

- `Features/`: controller/service/view model/view theo chức năng;
  `Areas/Admin/`: quản trị; `Views/Shared/`: layout/partial dùng chung.
- `Data/`, `Models/Entities/`, `Security/`: dữ liệu và bảo mật;
  `wwwroot/`: toàn bộ tài nguyên giao diện, gồm vendor.
- `tests/`, `scripts/`, `.agents/`: kiểm có phạm vi và hướng dẫn bảo trì;
  `database/`: nguồn SQL lịch sử, không phải quyền thực thi DDL.
- `artifacts/`, `.qa/`, `App_Data/` và RuntimeMain ngoài repo có phụ thuộc
  vận hành/kiểm/khôi phục; không xóa theo tên thư mục.

Chọn bộ kiểm theo [testing](docs/testing.md) và receipt/fixture tương ứng;
không chạy lại toàn bộ FIXLAB khi phần liên quan không đổi. Bộ console
không mặc định là xUnit/MSTest. Trial có hash drift phải báo rõ, không sửa
receipt hoặc nới guard. CLEANUP chỉ kiểm toàn vẹn, đường dẫn và tài liệu;
không có thay đổi source nên không build hoặc kiểm ghi SQL.

Giữ40 bảng nghiệp vụ,369 cột,22 trigger,1 sequence và sysdiagrams.
Không tạo/reset DB, thêm schema, xóa tệp nghiệp vụ, keys hoặc lịch sử.
Backup/rollback phải đồng bộ SQL+tệp+event+keys+binding và giữ dữ liệu mới;
xem [vận hành](docs/fixlab10-operations.md) trước mọi thao tác khôi phục.

## Tài liệu bàn giao và lịch sử

[Mục lục tài liệu](docs/INDEX.md) dẫn đến kế hoạch, bàn giao từng giai đoạn,
quy tắc và hướng dẫn bảo trì. [CLEANUP-01](docs/cleanup01-handover.md) ghi
kiểm kê, các tệp được giữ, hash bảo vệ và khôi phục tài liệu.

Gói ảnh báo cáo chương3 ở workspace: `Hinh_bao_cao_do_an_Chuong_3_20261212.zip`
và `Ban_giao_hinh_bao_cao_20261212`; giữ49 PNG gốc, Word/PDF và hướng dẫn.
Hai README nguyên bản hơn7.000 dòng/tệp được lưu nguyên byte ngoài repo tại
`CLEANUP_ARCHIVE_20261215/originals`, có manifest SHA256 và restore an toàn.

<a id="gv08-main"></a>
<a id="gv07-main"></a>
<a id="gv04-main"></a>
<a id="stage3-approved"></a>
<a id="gv03-main"></a>
<a id="gv06-main"></a>
<a id="stage3-main-live"></a>
<a id="teacher-requirements"></a>
<a id="gv05-main"></a>

Các liên kết lịch sử trên tiếp tục tồn tại. Tra quyết định và bằng chứng gốc
qua [mục lục lịch sử](docs/history-index.md), archive hoặc Git tại commit
`627f60f3b4664d9c4122df35f657811f3b5e95a5`. Trạng thái cũ không thay
xác nhận mới của chủ dự án. Không tự stage, commit hoặc push.
