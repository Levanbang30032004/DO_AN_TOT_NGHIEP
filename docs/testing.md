> **Quy định kiểm tra hiện hành từ 28/11/2026:** GPA từ 2.0/4 và danh sách học phần chính thức đúng sinh viên/học phần/đợt/khoa/khóa. Các mô tả xác minh nợ môn bên dưới là lịch sử đã được thay thế. Completion hiện kiểm ca biên GPA, có/thiếu/rút/trùng/sai phạm vi enrollment, mở đợt độc lập, quyền/CSRF, nhóm và tiếp nhận lại. Source fixture chỉ chạy RAM; production chưa tích hợp schema danh sách. Reader Excel chuẩn bị được kiểm bằng workbook tổng hợp, không nhập vào DB. Xem [quy định mới](course-enrollment-policy.md).

# Build và kiểm tra từ repository riêng

## Kiểm tra GV-03 đã thực chạy ngày 29/11/2026

Chỉ kiểm phần mới và ảnh hưởng trực tiếp: 43 native SQL/HTTP, 24 Chrome GV-03,
unit cân bằng tải/quota/GPA đều đạt. 212 action cũ giữ nguyên + 10 GV-03 = 222,
132 Razor view discoverable; snapshot chỉ thêm 10 action sau đối chiếu toàn bộ
212 action cũ. Main kiểm 39 mật khẩu/role/profile và hai đăng nhập HTTP mới qua
TestServer chặn ghi SQL, nhắc hạn tắt, không gửi mail hoặc fixture. Hai Excel được
kiểm số dòng/mật khẩu riêng/giữ chỗ/quota trong kho riêng, không log ô dữ liệu.

Runner mới [Gv03.Checks](../tests/Gv03.Checks/Gv03.Checks.csproj), được thêm vào
solution; dùng lại source TestApp/Checks/BrowserHost và đúng phiên bản package
kiểm tra đã có. Mặc định runner chỉ unit; SQL từ chối mọi DB ngoài đúng database
tổng hợp dùng chung. Browser dùng lại fixture tổng hợp của lượt native thành công,
không reset/seed database; host loopback được dừng và xác minh cổng đã đóng.

Trước build/restore/test, kiểm C và mọi ổ output đủ 20 GiB cộng dự trù. Chạy từ
Git root, dùng artifacts chung; không lấy lệnh lịch sử làm quyền tự chạy toàn bộ:

```powershell
dotnet restore tests/Gv03.Checks/Gv03.Checks.csproj --artifacts-path artifacts
dotnet build tests/Gv03.Checks/Gv03.Checks.csproj --no-restore --artifacts-path artifacts -c Debug
dotnet artifacts/bin/Gv03.Checks/debug/Gv03.Checks.dll --unit
```

Native dùng biến môi trường GV03_SQL_TEST_CONNECTION trỏ đúng DB tổng hợp được
phép, không in connection string: cờ `--native-shared --allow-test-database-writes`.
Chrome: `node tests/Gv03.Checks/browser-checks.cjs artifacts/bin/Gv03.Checks/debug/Gv03.Checks.dll`
với cùng môi trường đã guard và ASPNETCORE_TEST_CONTENTROOT_DOANTOTNGHIEP là Git root.
Không chạy provisioning/main-login runner như fixture hoặc chạy lại cấp tài khoản.
Binary runner tạm đã dọn sau kiểm; build lại khi thật sự cần. Giữ web Debug và
mọi cấu hình/source/keys/backup/log/kết quả. Xem [bàn giao](../README.md#gv03-main).

## Quy trình nền và kết quả trước GV-03

Giai đoạn 3 được phê duyệt từ `81fd48f`. Bộ kiểm tra mặc định vẫn 17 console
RAM/TestServer và 12 Chrome; không tự chạy SQL. Stage3.SqlChecks là runner thứ
hai có SQL (cùng StudentAccounts.Checks), chỉ build mặc định, phải opt-in riêng
và từ chối main. Solution có web + 19 console project.

`tests/Stage3.SqlChecks/native-schema.ps1` chạy trên connection được guard: PK,
FK/composite, CHECK/XOR/unique, precision, TID batch, đa dòng, 10 trigger, history
và rollback. Metadata fingerprint kiểm đủ cấu trúc 30/35 bảng, chuẩn hóa CRLF/LF.
`Stage3.SqlChecks` kiểm thật EF identity/computed/rowversion, model bật/tắt,
HTTP Excel/thủ công, role/CSRF/IDOR/overposting, stale GPA/cache/replay, confirm
transaction/audit, hai Admin, lỗi SQL audit rollback, phân trang/export, Student,
N+1 và deadlock có kiểm soát. Lỗi SQL audit phải đúng số 51297 của fault injector,
không tính một lỗi DbUpdate khác là thành công. Fixture hoàn toàn tổng hợp.

Chrome native tạo khóa/program, nhập hai tín chỉ/tổng, duyệt, mapping, scope,
upload Excel, preview/confirm SQL, export và Student GPA thấp. Host native và
host RAM tự dừng và kiểm cổng. Không kiểm SQL bằng dotnet test hoặc EnsureCreated.
Lệnh/guard và ý nghĩa dữ liệu được giữ tại [stage3-deployment](stage3-deployment.md).
Kết quả thực chạy và giới hạn ở [README](../README.md#stage3-approved).

Hợp đồng MVC thêm đúng 13 action, tổng 212; giữ 199 action đã có, không regenerate
snapshot để chấp nhận khác biệt cũ. 128 compiled Razor view được kiểm discoverable.
Policy chuyển Scoped cùng adapter; fixture nào tạo service thủ công phải resolve
policy từ scope, không lấy từ root provider. Không nới điều kiện để test đạt.

Chạy tại Git root, nơi có `DoAnTotNghiep.csproj`, `DoAnTotNghiep.slnx`, `package.json`.
Cần .NET SDK 10, Node.js >=20 và Google Chrome đã cài. Dependency Node chỉ phục vụ
kiểm tra, không thay framework giao diện. Không cần SQL Server hoặc SMTP thật để
chạy các lệnh dưới đây. Không khởi chạy ứng dụng chính bằng kết nối database thật.

```powershell
dotnet restore DoAnTotNghiep.slnx --artifacts-path artifacts
dotnet build DoAnTotNghiep.slnx -c Debug --no-restore --artifacts-path artifacts
dotnet build DoAnTotNghiep.slnx -c Release --no-restore --artifacts-path artifacts
npm ci
npm run checks
npm run checks:chrome
```

`npm run checks` chạy 17 executable console bằng SQLite RAM/TestServer. Không dùng
`dotnet test` để thay thế: chưa có test adapter. Thêm `-- Completion.Checks` sau lệnh
npm để chọn một suite. `CHECK_ARTIFACTS` có thể đặt đường dẫn tuyệt đối tới artifacts;
`CHECK_CONFIGURATION=Release` chọn binary Release; mặc định Debug. Script Chrome
dùng `channel: chrome`, không cần tự tải Chromium. Log dưới `artifacts/results`;
node_modules, artifacts và file test tạm không thuộc Git hoặc gói publish.

Launcher luôn truyền `ASPNETCORE_TEST_CONTENTROOT_DOANTOTNGHIEP` bằng Git root cho
process con. Đây là setting content root được WebApplicationFactory hỗ trợ; nó
tránh việc suy tìm solution từ thư mục artifacts ở ổ/thư mục khác trước khi tới
ConfigureWebHost. Nếu chạy DLL trực tiếp ngoài cây nguồn, phải đặt setting này
bằng đường dẫn source hiện hành. Không dùng đường dẫn hardcode từ máy người phát triển.
Tham chiếu cơ chế: [WebApplicationFactory của ASP.NET Core](https://github.com/dotnet/aspnetcore/blob/v10.0.0/src/Mvc/Mvc.Testing/src/WebApplicationFactory.cs).

Kiểm tra tĩnh bộ bàn giao bằng `node scripts/verify-handoff.cjs`; script chỉ đọc
đường dẫn project/source/docs/README và chốt an toàn SQL, không thực thi SQL.
Kiểm tra gói web bằng `dotnet publish DoAnTotNghiep.csproj -c Release --no-build
--no-restore --artifacts-path artifacts -o DUONG_DAN_PUBLISH_RIENG`, sau đó
`node scripts/verify-publish.cjs DUONG_DAN_PUBLISH_RIENG`. Không dùng thư mục nguồn
làm output publish. Script kiểm inventory và cấu hình JSON, không chạy ứng dụng;
không thay một lần rà soát secrets toàn lịch sử Git hoặc kiểm chứng môi trường thật.

Các browser suite chạy tuần tự; mỗi suite tạo dữ liệu RAM, đăng nhập cookie thật
và mở bridge HTTP loopback tạm, dùng tệp riêng tư trong thư mục tạm rồi dừng host.
Launcher kiểm tra cổng đã đóng khi script kết thúc. Thất bại sẽ có exit code khác 0.
Không chạy song song build với browser host đang giữ DLL. Không dừng tiến trình
khác để khắc phục khóa file; dừng đúng host do phiên kiểm tra tạo.

| Nhóm | Console | Chrome | Phạm vi |
| --- | --- | --- | --- |
| Completion | Có | Có | CV mặc định/ứng tuyển/version/cleanup, preview học vụ, mở sớm, SMTP giả, lỗi HTTP |
| Usability | Có | Có | Crawl menu/link/form/redirect bốn vai trò, guard cấu hình/trạng thái, viewport |
| FinalResults / Grading | Có | Có | Rubric, hai thành phần, ưu tiên cá nhân, công bố/thu hồi/quyền tải |
| Stage1 / Stage2 | Có | Có | Tài khoản/doanh nghiệp, tuyển thực tập/tiếp nhận/nhật ký/báo cáo |
| ThesisRounds / ThesisGroups | Có | Qua workflow/crawl | Ngày giờ, vòng đời, quota, nhóm/đại diện/quyền |
| ThesisTopics / ThesisWorkflow | Có | Có | Đề xuất/duyệt, nguyện vọng/ghép/phân công/mốc/báo cáo nhóm |
| Reporting / Notifications | Có | Có | Bộ lọc/phân trang/Excel, SignalR/quyền/nhắc hạn/chống trùng |
| HomePortal / Profile | Có | Có | Trang công khai/tài khoản, About/Guide, profile/quyền/upload |
| Stage4 / EmployerAccess / StudentProvisioning.UnitChecks | Có | Qua các suite trên | Tích hợp công bố, khóa Employer, import/cấp tài khoản synthetic |

`StudentProvisioning.UnitChecks` hiện in các dòng `PASS:` thay vì tổng riêng;
launcher chỉ đếm những dòng quan sát được. `StudentAccounts.Checks` được build để
phát hiện lệch API nhưng **không được chạy mặc định**, vì runner cũ kết nối SQL.
Không đưa cờ SQL/connection string vào launcher RAM. Xem [giới hạn native SQL](native-sql-validation.md).

Giá trị GPA/tín chỉ trong fixture chỉ kiểm guard. Không chuyển chúng vào cấu hình
triển khai. Email chỉ ghi DevMail vào thư mục tạm hoặc gửi tới transport giả/
TcpListener SMTP loopback do test tạo; không gửi tới máy chủ thật. Token nhạy cảm
không được in ra log hoặc đưa vào screenshot bàn giao.

Từ 28/11/2026, Completion có thêm ma trận GPA thực tập null/âm/1.99/2.0/2.01/4/
trên4, nợ môn có/không/chưa xác minh, chứng cứ hết hạn/sai phạm vi/thiếu metadata,
form giả, ngoài lịch đăng ký và kiểm tra lại lúc tiếp nhận. Chrome kiểm trạng thái
chưa xác minh, nguyên nhân chặn, tìm/lọc/phân trang roster thực tập và responsive.
`TestApp.UseVerifiedInternshipFixtures` mặc định false; các luồng thành công cũ
phải bật provider giả rõ ràng, chỉ SQLite RAM. Không bật provider giả trên SQL
hoặc production và không mượn xác minh Thesis để cấp điều kiện Internship.

Kết quả chạy của ngày 27/11/2026 được ghi tại [README](../README.md) và
[báo cáo hiện hành](completion-20261127.md), tách rõ kết quả RAM/Chrome và native SQL.

Lượt tổ chức source theo chức năng được ghi riêng ở đầu README.
Completion kiểm thêm hợp đồng 193 action MVC trước khi di chuyển và khả năng tìm
Razor view đã biên dịch; snapshot tại `tests/Completion.Checks/mvc-contract.json`.
`verify-handoff.cjs` kiểm thêm [danh sách di chuyển](source-moves.csv), link trong
[PROJECT_MAP](../PROJECT_MAP.md), đường dẫn Razor tường minh và tài nguyên static.
Xem [hướng dẫn bảo trì](MAINTENANCE_GUIDE.md) trước khi thêm nhóm chức năng mới.
