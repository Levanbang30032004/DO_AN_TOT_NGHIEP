# Vận hành phiên bản FIXLAB cuối

Cập nhật13/12/2026: đã chuẩn bị candidate Production trên đúng laptop và
checkpoint mới cho RuntimeMain; xem [bàn giao chuẩn bị kích hoạt](main-activation-preparation-20261213.md).
Các đường dẫn, số file publish và checkpoint ngày10/12 bên dưới là bằng
chứng lịch sử được giữ.03/05/06 vẫn chưa được kích hoạt; chưa tự nghiệm thu.

Tài liệu chuẩn bị; chưa cấp quyền triển khai/kích hoạt main. FIXLAB-02 R2
đã nghiệm thu,03–09 chờ chủ dự án. Không dùng tài khoản QA trên main.

## Máy và cấu hình

Ứng dụng MVC net10.0, EF Core Database First, SQL Server hiện có. Bản publish
framework-dependent cần ASP.NET Core Runtime10 phù hợp; IIS cần Hosting Bundle
và HTTPS binding đã kiểm. Máy phát triển hiện có SDK10.0.100; không tự cài/nâng
runtime hoặc thay dependency trong công việc này. Không tự đổi cấu hình SQL Server.

Publish có DLL/Razor biên dịch, tài nguyên tĩnh, deps/runtimeconfig và web.config;
không cần chép source hoặc Views rời khi đã biên dịch. Xem [cấu trúc publish
ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/directory-structure?view=aspnetcore-10.0).

Giữ ít nhất20GiB dự trữ cộng dự trù1GiB trên C/F; build/publish cần RAM1.2GiB,
host/Chrome cần1.8GiB trống. Không đóng ứng dụng người dùng để đạt guard.

`production.example.json` chỉ là mẫu, không tự nạp. Cấp connection string bằng
biến `ConnectionStrings__DefaultConnection` hoặc secret configuration của môi
trường; không ghi vào Git/log hay script chia sẻ. Đích main phải đúng SQL/server
đã đối chiếu và database `DO_AN_TOT_NGHIEP`, không dùng shared làm môi trường thật.
SQL identity cần quyền đúng chức năng; tài khoản phát triển sysadmin không phải
bằng chứng tài khoản triển khai đã đủ hoặc tối thiểu quyền.

Khởi động SQL Server bằng công cụ quản trị máy khi cần; script ứng dụng không
dừng/start/reconfigure SQL. Kiểm kết nối, trạng thái ONLINE và đúng database
trước mở website. Không chạy Initialize, seed, migration hoặc tạo database.

## Kho và keys

Trước publish, kiểm đường dẫn hiện hành của InternshipFiles (CV, nhật ký, báo
cáo, nguyện vọng), ThesisFiles (PDF/ZIP), Avatars, Supervision (school-plan và
plans), key ring ứng dụng, key ring nguyện vọng, binding và deployment configuration.
Đặt các đường dẫn tường minh, bền vững ngoài wwwroot và thư mục binary/publish.
**Không chuyển kho, đổi application name/DeploymentId hoặc tạo keys thay thế
chỉ để lệnh kiểm báo đạt.** Dữ liệu mã hóa phải giữ đúng identity và ngữ cảnh
DPAPI. Keys nguyện vọng tách key ring ứng dụng; kho05 tách kho03.

`ProtectKeysWithDpapi()` không tham số bảo vệ theo người dùng Windows hiện
tại; cần giữ ngữ cảnh đó khi phục hồi. Xem [tài liệu Microsoft về DPAPI](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/implementation/key-encryption-at-rest?view=aspnetcore-10.0).

Tài khoản Windows chạy thực tế cần đọc/ghi đúng thư mục nghiệp vụ và keys;
backup riêng chỉ cho identity và quản trị được phép. Với DPAPI current-user,
khả năng giải mã cùng người dùng trên máy hiện tại không chứng minh chuyển
được sang IIS AppPool identity hoặc máy khác. Chưa có identity đích hoặc chưa
giải mã được thì dừng riêng bước kích hoạt, không xóa key/binding hoặc giải mã
thử bằng tài khoản khác để thay bằng chứng.

## Kiểm trước chạy

Tại thư mục publish đã kiểm:

```powershell
$env:ASPNETCORE_ENVIRONMENT='Production'
dotnet .\DoAnTotNghiep.dll --check-readiness
```

Lệnh chỉ đọc SQL/schema/tệp/keys, không mở HTTP, ghi nghiệp vụ hoặc bật workflow.
Exit0 chứng minh SQL/schema đọc đạt; **không đồng nghĩa được phép go-live**.
Đọc Warnings, storage, identity, key proof và cờ workflow trong JSON. Cấu hình
bí mật được cấp bởi người quản trị; mẫu rỗng mặc định sẽ không kết nối SQL.

Chỉ sau khi được phê duyệt phần C mới nạp cấu hình main đã kiểm và chạy:

```powershell
dotnet .\DoAnTotNghiep.dll
```

Hoặc cấu hình IIS với `web.config` được publish, quyền SQL/storage và HTTPS
đã kiểm. Không bật tin mọi forwarded header; topology/proxy chưa được xác nhận
thì không tự đặt trusted proxies. Cookie Secure ngoài Development yêu cầu HTTPS.
Không dùng HTTP loopback hoặc TestServer làm bằng chứng HTTPS public đã đạt.

## Trạng thái workflow và sử dụng

- Stage3 chỉ bật khi đúng fingerprint40 nghiệp vụ/369 cột/22 trigger/1 sequence;
  main giữ sysdiagrams và fingerprint chính xác riêng. Không nới verifier.
- Phương án03: `/Admin/Supervision/Plans/Readiness`; Trial không được dùng main
  hoặc Production. Production còn cần đúng ExpectedServer/Database/Environment,
  ProtectionApplication, kho/keys/binding và căn cứ kích hoạt riêng.
- Nguyện vọng05 và phân bổ06 mặc định tắt. Kiểm đúng key ring/DeploymentId,
  scope SQL và hạn đợt trước bật có phê duyệt. Không sao chép Trial config.
- Admin quản lý học phần, GVHD, đề tài, phân bổ, hội đồng và công bố. Lecturer
  xử lý đúng sinh viên/nhóm được giao. Student xem/lưu của mình; Employer xử lý
  đơn vị của mình. Dùng menu hiện có, không nhập ID để vượt quyền.
- Student chỉ nhận phân công sau chốt; nguyện vọng không tự tạo hồ sơ ứng tuyển;
  chỉ sau tiếp nhận mới thực hiện thực tập. Khóa luận cần đề tài đã chốt, đại
  diện nộp chung. Thẩm định độc lập với điểm và công bố.
- Thực tập50/50 và đồ án ba trọng số dương tổng100% theo chính sách Admin đã
  xác nhận của từng đợt. Không tính lại kết quả lịch sử, tổng hợp tín chỉ/GPA.
- GV-08 chưa tắt endpoint bằng server guard; mới ẩn menu09. Không xem việc
  chuẩn bị phương án vô hiệu hóa là đã được phê duyệt áp dụng.

## Sao lưu, khôi phục và rollback

Quy trình đồng bộ và các giới hạn kiểm thực tế nằm trong bàn giao FIXLAB-10;
03 dùng [vận hành kho](fixlab03-workflow-operations.md),05 dùng
[thiết kế lưu trữ](fixlab05-storage-review.md). Trước backup giữ writer tắt,
không bỏ qua session/host chưa xác định. Backup SQL COPY_ONLY/CHECKSUM cùng
toàn bộ kho/keys/binding và manifest cùng checkpoint; VERIFYONLY không thay
kiểm phục hồi thực tế. Không restore đè main/shared hoặc tạo database mới.

Khi lỗi: dừng đúng host tác vụ theo PID/command line/cổng; tắt workflow mới
bằng cấu hình; giữ tệp/SQL đã commit. Rollback binary/config khác phục hồi dữ
liệu. Không xóa phân công, event, audit hoặc dùng backup cũ đè dữ liệu mới.
SQL/tệp lệch checkpoint phải giữ chặn ghi và đối chiếu đúng bộ trước phục hồi.

## Sự cố thường gặp

| Hiện tượng | Cách xử lý |
| --- | --- |
| SQL không kết nối | Kiểm service/instance, tên DB, Windows identity/quyền và secret kết nối; không log connection string. |
| Schema verifier chặn | Dừng startup, đối chiếu fingerprint chính xác; không migration hoặc bỏ verifier. |
| Cổng bị chiếm | Xác định chủ sở hữu PID/command line; không tự thay phiên5107/5127 hoặc mở5117. |
| RAM/dung lượng thấp | Dừng trước build/host, báo số thiếu; chủ dự án tự chọn ứng dụng để đóng. |
| Kho không tồn tại/quyền lỗi | Kiểm absolute path, ACL, reparse point và manifest backup; không tạo kho rỗng thay dữ liệu cũ. |
| Keys/binding không đọc được | Giữ writer tắt; kiểm identity, application name, DeploymentId và checkpoint; không đổi/xóa key/binding. |
| Không có nút nghiệp vụ | Kiểm thời hạn, học phần, GPA/GVHD, tiếp nhận/đề tài, quyền và cờ triển khai; không sửa SQL để trình diễn. |

Sau nghiệm thu, dừng đúng phiên thử do tác vụ mở bằng script/manifest tương
ứng; phiên vận hành thật do chủ dự án quản lý. Cập nhật binary trong thư mục
publish không được mang theo App_Data, secret settings hoặc key ring.
