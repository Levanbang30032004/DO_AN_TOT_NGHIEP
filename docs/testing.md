> **Quy định kiểm tra hiện hành từ 28/11/2026:** GPA từ 2.0/4 và danh sách học phần chính thức đúng sinh viên/học phần/đợt/khoa/khóa. Các mô tả xác minh nợ môn bên dưới là lịch sử đã được thay thế. Completion hiện kiểm ca biên GPA, có/thiếu/rút/trùng/sai phạm vi enrollment, mở đợt độc lập, quyền/CSRF, nhóm và tiếp nhận lại. Source fixture chỉ chạy RAM; schema main đã tích hợp theo README. Reader Excel chuẩn bị được kiểm bằng workbook tổng hợp, không tự nhập nguồn thật. Xem [quy định mới](course-enrollment-policy.md).

## Kiểm tra GV-08 — 30/11/2026

Runner opt-in `tests/Gv08.Checks`, ngoài 17 suite mặc định. GV-07 đã được chủ
nghiệm thu kỹ thuật. Dùng lại fixture/điểm nguồn đã công bố trong
`DO_AN_STAGE1_TEST_STAGE3_20261128`; không reset GV-07 hoặc tạo DB. Chỉ biên
nhận tổng hợp của sinh viên tổng hợp được công bố/thu hồi. Các thay đổi GPA,
ánh xạ, enrollment, điểm nguồn và trạng thái chương trình trong kiểm invariant
được rollback/khôi phục; so sánh digest toàn bộ audit nguồn không đổi.

Kết quả đã đạt: native GV-08 77, Chrome 47, main chỉ đọc 17; không lỗi/skip.
MVC/Razor: ba kiểm tra, giữ nguyên 289 action cũ + 13 GV-08 = 302 action,
166 view discoverable. Build Debug cuối đạt, 0 warning/error. Kiểm bổ sung
locale en-US/vi-VN còn chờ chạy tiếp vì RAM sau build xuống 0,63 rồi 0,50/0,43 GiB;
runner dừng trước SQL, không hạ guard. Xem checkpoint và trạng thái mới nhất
ở [README GV-08](../README.md#gv08-main).

Native kiểm công thức/tín chỉ không bằng và bằng nhau, điểm 0, tín chỉ thập
phân, làm tròn cuối; nguồn/program nhiều khóa/phiên bản, Draft/tín chỉ đã duyệt
bị sửa bị SQL history guard chặn; thiếu/chưa công bố/thu hồi/đổi điểm nguồn;
trộn sinh viên/đợt/phiên bản; chọn lần học có căn cứ; đơn/batch/atomic/replay/
expiry/stale; thu hồi/công bố lại và snapshot lịch sử; GPA/ánh xạ hiện tại không
thay nguồn lịch sử; bốn vai trò/IDOR/CSRF/Excel/bộ lọc/phân trang. Trường hợp
điểm 0 và tín chỉ bằng nhau được kiểm ở hàm decimal; luồng SQL dương tính dùng
các tín chỉ đã xác nhận trong fixture. Không tạo chính sách/tín chỉ mặc định
để phục vụ kiểm. Luồng sửa phiếu nguồn GV-07 tái sử dụng kết quả đã đạt; GV-08
kiểm việc nguồn bị đổi làm mất hiệu lực và phải xác nhận lại tổng hợp.

Chrome dùng `channel: chrome`, bốn vai trò, trang danh sách/chi tiết/preview/
batch/biên nhận lịch sử/Student Results, tải Excel, thu hồi/công bố lại,
IDOR/permissions và 320/390/768/1440 px; không lỗi JS/static asset, host và cổng
đã đóng. Main chỉ đọc qua TestServer/interceptor chặn SQL ngoài SELECT; ticket
nội bộ từ tài khoản có sẵn, không login/reset/mật khẩu, sinh key, worker hay
listener. Script đối chiếu hash cả 41 bảng trước/sau; Verify GV-07 hiện có đọc
backup/script/storage/tệp/keys/full metadata và CHECKDB, không MainApply.

Chạy từ Git root sau kiểm RAM/C/F (ít nhất 20 GiB + dự trù 2 GiB mỗi ổ):

```powershell
powershell -NoProfile -File scripts/check-gv08.ps1 -Mode Continue -Build
powershell -NoProfile -File scripts/check-gv08.ps1 -Mode Browser
powershell -NoProfile -File scripts/verify-gv08-readonly.ps1
```

`Native` chạy phần nghiệp vụ; `Continue` dùng
`.qa/test-results/gv08-20261130/checkpoint.txt` = `publication-complete` để bỏ
phần công bố đã đạt, chỉ tiếp tục HTTP/Excel/guard/biên nhận/locale. Không xóa
checkpoint, selection.json hoặc fixture GV-07. Browser dùng đúng hai biên nhận
tổng hợp đã có. Launcher không log connection string, không cài package mới,
chạy tuần tự và đặt workstation GC riêng tiến trình thử. Nếu đã build đúng mã,
bỏ `-Build` để tránh lặp build khi RAM thấp. Sau khi output thử được dọn, dùng
`-Build` để tái tạo. Snapshot main chỉ chứa tên bảng/count/hash, không dữ liệu
sinh viên. Không dùng script trong archive/reference/proposals.


GV-05: `tests/Gv05.Checks` là runner opt-in, tham chiếu web, không thêm package.
Sau build bằng artifacts chung, chạy DLL với `--shared` và biến môi trường
`GV05_SQL_TEST_CONNECTION` lấy từ cấu hình cục bộ, chỉ trỏ đúng
`DO_AN_STAGE1_TEST_STAGE3_20261128`. Runner kiểm guard trước ghi, tái sử dụng
fixture tổng hợp hiện có, bổ sung nhật ký kiểm tra và giữ lịch sử; không reset.
Phép đổi readiness/GPA dùng rollback. Không chạy trên main hoặc bản phục hồi.
ThesisWorkflow chạy RAM cần `Stage3__Enabled=false` cho riêng tiến trình để
không kế thừa cấu hình Development main. Main dùng TestServer read guard riêng,
không ghi fixture hay thử thay đổi mật khẩu. Xem [kết quả GV-05](../README.md#gv05-main).

# Build và kiểm tra từ repository riêng

## GV-07 — kiểm có phạm vi

`tests/Gv07.Checks` là executable net10.0 opt-in, chỉ nhận đúng database tổng
hợp dùng chung qua GV07_SQL_TEST_CONNECTION. Không dotnet test, reset/seed
database đang có, không main hoặc bản phục hồi cho fixture. Tái dùng tài khoản,
doanh nghiệp và chương trình tổng hợp hiện có; tạo thêm đợt/nhóm/phiếu tổng hợp.
`--native` chuẩn bị và kiểm luồng; `--continue` nối tiếp fixture sau công bố
7.04 để kiểm thu hồi/phiếu điều chỉnh/công bố lại; `--smoke` chỉ đọc/HTTP trên
fixture hoàn thành. Không chạy lại native đầy đủ trên fixture đã chấm.
`--browser` khởi động bridge tổng hợp cho browser-checks.cjs, tự dừng host và
kiểm cổng đóng. Test file/minutes/report nằm riêng trong .qa/test-results,
không dùng kho main. Các ca FK/unique/trigger âm tính dùng transaction rollback.
Hồi quy liên quan Grading/FinalResults/ThesisWorkflow dùng Stage3__Enabled=false
riêng tiến trình. Main dùng Gv04.Checks TestServer chỉ đọc với interceptor chặn
ghi SQL, tắt worker/sinh key; không thử đăng nhập/đổi mật khẩu tài khoản thật.
Build/restore dùng artifacts chung và kiểm dự trữ 20 GiB cộng peak trước chạy.
Kết quả thực chạy và tài nguyên còn thiếu ở [README GV-07](../README.md#gv07-main).


## Kiểm tra GV-06 — 30/11/2026

`tests/Gv06.Checks` là console opt-in trên đúng database tổng hợp dùng chung
`DO_AN_STAGE1_TEST_STAGE3_20261128`, qua `GV06_SQL_TEST_CONNECTION`; không in
connection string. Build bằng `--artifacts-path artifacts`. `--native` tạo bổ sung
fixture tổng hợp qua luồng GV-01–05 và kiểm chấm/công bố/thu hồi/điều chỉnh.
Fixture được giữ ngay trước kiểm tra; `--resume` chỉ tiếp tục trên fixture đã
chuẩn bị khi chưa lưu phiếu, không reset hoặc tạo database. Không chạy lại toàn
suite trên fixture đã hoàn thành. Phép thử đợt chưa xác nhận dùng rollback.
Chrome tại `tests/Gv06.Checks/browser-checks.cjs` dùng lại fixture native, qua
`--browser`; kiểm biểu mẫu thật, responsive, Excel và dừng host/giải phóng cổng.
Kết quả cuối ghi ở [README GV-06](../README.md#gv06-main).

Hồi quy liên quan chạy RAM: Grading, FinalResults, ThesisWorkflow với
`Stage3__Enabled=false` riêng tiến trình. Kiểm hợp đồng MVC/Razor và main chỉ
đọc tái sử dụng Gv04.Checks đã bổ sung phạm vi GV-06. Main không dùng fixture,
không listener/worker/sinh key, SQL interceptor chặn mọi lệnh ngoài SELECT.

## Kiểm tra GV-04 — 29/11/2026

Runner opt-in [Gv04.Checks](../tests/Gv04.Checks/Gv04.Checks.csproj) được thêm vào
solution; không nằm trong runner mặc định 17 console/12 Chrome. Không chạy bằng
dotnet test, không EnsureCreated/Initialize/reset/seed database đang có.
Kết quả: 57 native SQL/HTTP từ lượt trước; tiếp tục kiểm 17 invariant/tải tệp/
thuật toán, 43 Chrome và 21 main chỉ đọc đều đạt. Sáu suite RAM chịu ảnh hưởng
EmployerAccess/Stage4/Grading/FinalResults/Notifications/Reporting đạt 815 assertion.
MVC giữ 222 action + 20 GV-04 = 242; 141 Razor view discoverable; 1.576 guard tĩnh đạt.

Trước mỗi build/test kiểm ổ hệ thống và ổ output đủ 20 GiB cộng dự trù; chạy từ
Git root, dùng artifacts chung. Khi cần kiểm lại phần thay đổi:

```powershell
dotnet build tests/Gv04.Checks/Gv04.Checks.csproj --no-restore --artifacts-path artifacts -c Debug
dotnet artifacts/bin/Gv04.Checks/debug/Gv04.Checks.dll --contracts --verify-old-add-gv04
```

WebApplicationFactory cần ASPNETCORE_TEST_CONTENTROOT_DOANTOTNGHIEP là Git root.
SQL chỉ dùng GV04_SQL_TEST_CONNECTION trỏ chính xác database tổng hợp dùng chung
`DO_AN_STAGE1_TEST_STAGE3_20261128`, không log connection string. Các mode
`--native-shared --allow-test-database-writes`, `--invariants-shared --allow-test-database-writes`
và browser host yêu cầu opt-in/phạm vi đã được phép. Native tạo bộ dữ liệu tổng
hợp bổ sung qua service, không reset DB; không chạy lại chỉ để có fixture sạch.
Invariants dùng fixture native còn phù hợp trước bước Chrome, kiểm SQL qua
transaction rollback. Chrome tái sử dụng fixture, quota và luồng hủy có lý do/
phân bổ lại; giữ lịch sử, tự dừng host và xác minh cổng đã đóng:

```powershell
node tests/Gv04.Checks/browser-checks.cjs artifacts/bin/Gv04.Checks/debug/Gv04.Checks.dll
```

Mode `--main-read-only --owner-authorized` tách riêng, chỉ dùng khi được giao xác
nhận main: TestServer không listener, chỉ GET, interceptor chỉ nhận SELECT, không
fixture, không thử/reset mật khẩu; dùng keys cũ và tắt sinh key mới/worker. Không
dùng main/recovery thay database tổng hợp cho các mode ghi. Main được đối chiếu
với backup/tệp/keys trước/sau kiểm. Các suite RAM lịch sử phải chạy với Stage3
tắt trong tiến trình thử; không lấy appsettings.Development.json của main để
bật SQL verifier trên SQLite và không đổi cấu hình main cho việc kiểm RAM.

Đã dọn binary kiểm thử tạm, giữ web Debug và mọi metadata nhỏ/config/source/
keys/backup/log/kết quả. Cần build lại runner trước khi chạy mode còn cần thiết.
Kết quả chi tiết và dữ liệu thiếu ở [README GV-04](../README.md#gv04-main).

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
