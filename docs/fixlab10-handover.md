# FIXLAB-10 — kiểm tích hợp và chuẩn bị vận hành

Ngày10/12/2026 (UTC+7), từ `a9300d7d93054a8ecdbdcb2cc92968ddc5e6f6e6`.
**Phần A đã kiểm trên bản Release; phần B đã có publish sạch, checkpoint và
diễn tập phục hồi main trên bản phục hồi sẵn có. Phần C chưa được phê duyệt.**
Chưa tuyên bố toàn bộ đồ án đã nghiệm thu hoặc đã triển khai chính thức.
FIXLAB-02 R2 đã nghiệm thu;03–10 vẫn chờ chủ dự án xác nhận.

## Phiên bản và thay đổi thực tế

- Giữ nguyên GPA-01, thuật toán từng lượt NV1–NVn và giao diện09. Không đổi
  entity/mapping/schema/verifier/dependency, chính sách học vụ hoặc điểm.
- Thêm `ReleaseReadiness` và lệnh `--check-readiness` trong binary ứng dụng:
  đọc SQL/schema, cấu hình/đường dẫn và key ring/giải mã school-plan theo identity
  thực tế. Không mở HTTP, tạo keys, provision tài khoản hoặc kích hoạt workflow.
  Exit0 chỉ xác nhận SQL/schema, phải đọc Warnings; không thay quyết định go-live.
- Thêm script publish một bản Release, kiểm danh mục cấm, manifest hash và
  dependency; bản mẫu Production không chứa bí mật, mọi workflow mới vẫn tắt.
- Thêm kiểm tích hợp có checkpoint, host thử5127 và allowlist lưu nhật ký/báo
  cáo mới của đúng một placement tổng hợp. Các GET dùng SQL interceptor chỉ đọc;
  POST ngoài scope trả409, POST trong scope vẫn qua auth/CSRF và service thật.
  Giữ nguyên reader09; không nới SQL guard cũ để cho ghi main.
- Bổ sung nhãn scope thử nghiệm chỉ khi có cấu hình Acceptance riêng. Ứng dụng
  vận hành thông thường không hiện nhãn này.
- Bổ sung backup/checksum/copy tệp/keys/cấu hình có ACL và diễn tập vào đúng
  bản phục hồi cũ. Có bằng chứng giải mã bản sao, SQL phục hồi đầy đủ và đối chiếu
  dữ liệu cũ; không sử dụng VERIFYONLY thay bằng chứng restore.

Mã chính: `Features/Shared/Services/ReleaseReadiness.cs`, `Program.cs`, nhãn
trong `Views/Shared/_DashboardLayout.cshtml`; `scripts/publish-fixlab10.ps1`,
`verify-publish.cjs`, `check-fixlab10-main-readiness.ps1`,
`backup-fixlab10-checkpoint.ps1`, `rehearse-fixlab10-existing.ps1`,
`fixlab10-operations-common.ps1`,
`{start,stop}-fixlab10-trial.ps1`, `write-fixlab10-build-receipt.ps1`,
`check-fixlab10-{chrome,restart}.cjs`; `tests/Gv03.Checks/Release*.cs` và CLI
dispatch. Hai README/AGENTS, kế hoạch, tài liệu triển khai/vận hành đã cập nhật.
Không tự stage, commit hoặc push.

## Tích hợp mới: cùng hồ sơ, cùng hai đợt, cùng bản Release

Chỉ thêm nội dung cần chứng minh giao thoa giữa các chức năng trước đây kiểm
riêng. Dùng hai hồ sơ tổng hợp có GPA sẵn có và một hồ sơ thiếu GPA; không thêm
tài khoản hoặc chỉnh GPA. Tất cả ghi qua service vào DB tổng hợp chung.

| Phạm vi | Kết quả lưu thật |
| --- | --- |
| Thực tập#218 | Ba đăng ký, hai GVHD, một thiếu GPA chưa phân công; quota riêng hai GV. GPA-01 tạo phương án, GV đề nghị đổi, Admin đổi chéo thành v2, hai GV đồng ý lại, Admin chốt. |
| Nguyện vọng → phân bổ | Student lưu một lựa chọn hợp lệ theo quy tắc1–N; không sinh Application/Placement lúc lưu. Sau hạn, xét từng lượt và chốt nguồn School, Pending giữ một chỗ. |
| Tuyển dụng → tiếp nhận | Employer đăng vị trí khác, Admin duyệt, Student khác gửi CV trong hạn, Employer xác nhận. Cùng đợt có đúng hai placements357/358, không trùng sinh viên. Hạn ứng tuyển vẫn giữ đúng luồng riêng, không dùng nó chặn phân bổ nguyện vọng sau hạn. |
| Placement357 | Employer tiếp nhận; Student nộp nhật ký tuần1 và ba loại Outline/Midterm/Final; GVHD duyệt, thẩm định; hai phiếu riêng8 và7, Admin xác nhận chính sách50/50 rồi công bố7,50. |
| Khóa luận#113 | Ba đăng ký, hai GVHD, một thiếu GPA; workflow hai phiên bản và đủ đồng ý trước chốt; giữ quan hệ GVHD trong toàn chuỗi. |
| Nhóm93 | Cá nhân qua nhóm một thành viên: Lecturer ghi nhận đề tài → Admin duyệt trong hạn → chốt sau hạn → InProgress → mốc tổng hợp của đợt thử riêng. PDF/ZIP v1 → yêu cầu sửa → v2 → duyệt → thẩm định. |
| Hội đồng/điểm | Hội đồng có người chấm và người xác nhận, quy tắc xung đột tường minh; lịch đúng đợt được xác nhận và công bố. Phiếu cá nhân GVHD8, DN7, hai thành viên7/9; người được chỉ định xác nhận hội đồng8,2 theo biên bản PDF. Tỷ lệ minh họa30/20/50 được Admin xác nhận riêng, tổng7,90. Không tự lấy trung bình hội đồng hoặc đặt tỷ lệ mặc định nhà trường. |
| Kết quả Student | Hai biên nhận độc lập: thực tập7,50 và đồ án7,90. Không tổng hợp tín chỉ/GPA hoặc dùng phiếu của học phần này cho học phần kia. |
| Ghi thật Chrome | StudentWrite là hồ sơ tổng hợp001, placement358; đã nộp đúng một nhật ký qua Razor → Controller → Service → SQL. Sau restart vẫn đúng một dòng. Không chốt lại357, phương án, lịch hoặc điểm đã có để lặp kiểm. |

Nhóm94 được giữ như trạng thái chưa có đề tài, có GVHD thực tế; không giả có
nút nộp khi chưa đủ điều kiện. Không thêm mốc vào đợt lịch sử. Một số lượt đầu
bị chặn đúng bởi lịch/cache preview/loại báo cáo/target đánh giá của harness;
đã chỉnh lời gọi kiểm theo API hiện có rồi tiếp checkpoint, không sửa guard
ứng dụng, xóa/reset đợt hoặc nhập SQL trực tiếp để ép đạt.

Clock thử qua TimeProvider: BaseUtc lưu trong `fixture.json`; đi qua các mốc
đăng ký, thực hiện và bảo vệ trong kiểm native. Host nghiệm thu cố định tại
BaseUtc+4 ngày, tức14/12/2026 13:19 UTC+7 của fixture, còn trong tuần1 thực tập.
Không thay đồng hồ máy hoặc dời lịch main. Ngày công bố tương lai trong dữ
liệu tổng hợp thuộc clock thử này, không phải lịch công bố của trường.

## Kiểm mới và bằng chứng tái sử dụng

Tất cả bằng chứng cục bộ tại `.qa/test-results/fixlab10/`, ngoài Git.

| Bằng chứng mới | Kết quả và giới hạn |
| --- | --- |
| Build Release + Gv03.Checks | 0 lỗi,0 cảnh báo; console checks, không dùng `dotnet test` để thay runner. |
| `integration-core.json` | 5/5: hai học phần qua gửi/phản hồi/sửa/gửi lại/chốt, giữ thiếu GPA. |
| `integration-chain.json` | Lượt tiếp cuối3/3: đủ nhật ký/báo cáo, thẩm định, phiếu50/50, công bố7,50. Các stage trước đã lưu được giữ, không chạy lại. |
| `integration-thesis.json` | Lượt tiếp cuối2/2: ba thành phần và công bố7,90. Stage đề tài/v1-v2/lịch đã đạt được giữ trong `fixture.Completed`; không coi2 là tổng mọi kiểm khóa luận. |
| `fixture.json` | Chín checkpoint tích hợp hoàn tất, ID SQL cụ thể để đối chiếu, không phải dữ liệu mẫu hardcode trên giao diện. |
| `production-checks.json` | 20/20; hash DLL đúng publish, content root publish, Environment=Production/TestServer, Stage3/schema SQL tổng hợp, bốn vai trò, Razor, cookie Secure/HttpOnly, logout CSRF, CSS/JS, chặn anonymous và Trial không thể kích hoạt trong Production. Chưa kiểm IIS/TLS mạng thật. |
| `chrome-review.json` | 20/20 Chrome thật1440/1366/1024, Dashboard/menu/breadcrumb, route chính, hai kết quả, Excel, lọc trống, quyền/ID giả, logout và nhật ký lưu thật/CSRF. |
| `chrome-restart.json` | 20/20 sau restart process; không ghi lại nhật ký. Tải PDF/ZIP thật và chặn PDF từ Student khác; không lỗi JS/tài nguyên CSS/script hoặc tràn trang. |
| `excel-verified.json` | Đọc XML worksheet của XLSX tải từ nút UI:3 dòng dữ liệu đúng đợt218,2 sheet kể cả phạm vi. Bằng chứng27 dòng qua trang2 ở09 vẫn được tái sử dụng, không giả3 dòng là kiểm xuyên nhiều trang. |
| `publish-guard.json` | 8/8: gói sạch được nhận; QA/login, event, keys, CV, cấu hình local hoặc secret trong cấu hình mặc định/mẫu đều bị chặn, giá trị bí mật không được in ra. |
| `operations-snapshot-verified.json` | Snapshot PowerShell dành riêng phát hành đọc đầy đủ41 bảng/cột, khớp bản phục hồi; không dùng danh sách loại trừ của helper Stage3 lịch sử. |
| `restore-full-verification.json` | Full schema verifier và41 hash bảng phục hồi thực tế khớp main, gồm toàn bộ CourseEnrollments; nhật ký Chrome đúng một dòng; hash PDF tải về khớp tệp riêng tư service đọc từ SQL. ZIP tải thật qua quyền Student và kiểm CRC. |
| `backup-decryption.json` | Bản sao main giải mã school-plan; bản sao shared giải mã63 workflow events,58 preference events cùng binding/head, không tạo key mới. Chỉ cùng máy/tài khoản Windows hiện tại. |
| `preservation.json`, `main-invariants.json` | Main41 bảng khớp tuyệt đối trước/sau; mọi dòng có trước trong shared và183 tệp lịch sử khớp;40/369/22/1,318/3/Draft giữ nguyên. |

Tái sử dụng kết quả02 R2 (thuật toán100/12, quota/GPA thiếu/phân công cũ,
Excel lọc và điều chuyển nhiều trang),03 (20 cấu hình,39 Chrome,47 SQL/khôi
phục,34 restart),04 (15 native,33+14+13 Chrome, bảo vệ nhóm/GVHD),05 R2
(31 backend,18 Chrome,5 xung đột,9 worksheet/JSON),06 (11 thuật toán,18 nguồn,
23 SQL,27+14 restart/liên kết),07 (33 backend,8 quota chung/tranh chỗ,
19 restart),08 (nhật ký/report/revision/đại diện/thẩm định,21 native và29
Chrome restart),09 (17 native,11 SQL guard,12 bổ sung,32 mục Chrome có4 mục
giữ checkpoint và10 lượt cuối). Không cộng tất cả thành một con số suite mới.
Các service thuật toán/khóa/phân quyền và schema không đổi; kiểm10 tập trung
chuỗi tích hợp và khả năng phát hành.

## Publish, cấu hình mặc định và cấu hình đang dùng

Gói duy nhất: `artifacts/publish/fixlab10`, Release framework-dependent net10.0,
719 tệp, khoảng457,23MiB. Razor biên dịch trong DLL; `wwwroot`, deps/runtimeconfig,
web.config, mẫu `production.example.json` và `OPERATIONS.txt` có đủ. Manifest
`publish-receipt.json` lưu từng hash, kích thước và dependency thực tế.
Không có App_Data, database, logins/fixture, CV/PDF/ZIP riêng, backup hoặc key ring.

| Nguồn | Hiệu lực đã đối chiếu |
| --- | --- |
| appsettings.json bàn giao | Connection rỗng; Stage3=false; workflow03/05/06 tắt; Activation.Approved=false, căn cứ rỗng. |
| Development local hiện hành | Windows authentication, SQL `DO_AN_TOT_NGHIEP`, Stage3=true; chưa bật03/05/06. Không sửa file local hoặc cờ main. |
| Kho main hiện có | InternshipFiles/ThesisFiles/Avatars/Supervision mặc định dưới App_Data của source; application keys mặc định trong profile người dùng. Có school-plan.dat, không có phương án/nguyện vọng main mới. |
| `check-fixlab10-main-readiness.ps1` | Process chỉ đọc của binary publish với Environment=Production, kết nối main hiện có và đường dẫn tuyệt đối trỏ lại kho/keys gốc; không nạp Trial, không ghi cấu hình main. SQL/schema,4 application keys và school-plan giải mã được bằng Windows hiện tại. Đây là candidate config, chưa tự áp dụng thành cấu hình vận hành. |
| Trial nghiệm thu | Exact shared DB; kho/keys03 và05 gốc riêng biệt, binding/DeploymentId giữ nguyên. Workflow bật riêng Trial, HTTP ghi chỉ trong scope công bố. |

[Hướng dẫn vận hành](fixlab10-operations.md) nêu môi trường/SQL/start/stop,
storage/DPAPI, lỗi thường gặp và cập nhật. Mẫu cấu hình vẫn tắt:
[Production tổng hợp](fixlab10.production.example.json),
[03](fixlab03.production.example.json),[05](fixlab05.production.example.json),
[06](fixlab06.production.example.json). Không sao chép Trial sang main hoặc
đồng loạt đổi Enabled=true; Stage3 chỉ sau fingerprint chính xác đã đạt.

Máy hiện có SDK10.0.100, ASP.NET Core Runtime10.0.0; danh sách .NET runtime
được ghi từ máy. Chưa cài/nâng runtime, Hosting Bundle, domain, chứng chỉ,
proxy hoặc SMTP. Production/TestServer không chứng minh IIS/HTTPS public đã đạt.

## Backup, phục hồi và rollback

Hai checkpoint riêng, ACL riêng, ngoài Git:
`F:\DO_AN_TOT_NGHIEP\.qa\fixlab10-backup-main` và
`F:\DO_AN_TOT_NGHIEP\.qa\fixlab10-backup-shared`. Chứa SQL COPY_ONLY/CHECKSUM,
manifest/hash/thời điểm, storage và keys theo môi trường, binding, cấu hình
riêng tư. Host/writer tác vụ đã dừng, không còn cổng5107/5127 hoặc session khác
trên nguồn lúc lấy checkpoint. Không khóa/dừng SQL Server hoặc ứng dụng người dùng.

Đã RESTORE DATABASE thật vào **DO_AN_STAGE1_TEST_RESTORE_STAGE3_20261129** có
sẵn, giữ RESTRICTED_USER, không có host/worker/email trên bản phục hồi. Đúng
hai MDF/LDF cũ trong vùng phục hồi đã duyệt; không tạo database hay xóa file.
Trước thay nội dung rehearsal, có COPY_ONLY/CHECKSUM của bản phục hồi cũ để
giữ lịch sử. Sau restore: CHECKDB đạt, full metadata và41 bảng khớp main;
main/shared không bị restore đè. `restore-rehearsal.json` nằm cùng checkpoint
main, `restore-full-verification.json` là đối chiếu đầy đủ41 bảng bổ sung.
Helper deployment cũ chỉ đối chiếu36 bảng vì loại5 bảng thời Stage3; công cụ10
đã có helper `Get-ReleaseDataSnapshot` đọc toàn bộ bảng/cột cho các lần
backup/rehearsal sau, đã kiểm lại41 bảng; không sửa helper lịch sử hoặc schema
verifier. Manifest checkpoint ban đầu giữ nguyên số36 để bảo toàn bằng chứng,
`restore-full-verification.json` và `operations-snapshot-verified.json` là hai
đối chiếu đầy đủ41 bảng bổ sung, không tự viết lại kết quả cũ thành41.
Không lấy kết quả36 bảng ban đầu thay bằng chứng41 bảng cuối.

Kiểm lại checkpoint đã có từ Git root (chỉ đọc tệp và VERIFYONLY):

```powershell
.\scripts\backup-fixlab10-checkpoint.ps1 -Verify
.\scripts\backup-fixlab10-checkpoint.ps1 -Database DO_AN_TOT_NGHIEP -Verify
dotnet artifacts/bin/Gv03.Checks/release/Gv03.Checks.dll --fixlab10-backup-read-only
```

Không chạy lại `rehearse-fixlab10-existing.ps1` hoặc tạo backup trùng để lặp
bằng chứng. Script rehearsal đã có cờ maintenance, đích cố định và bảo vệ khi
biên nhận/bản sao trạng thái phục hồi cũ đã tồn tại. Checkpoint mới hoặc phục
hồi khi đã có dữ liệu phát sinh cần đối chiếu/phê duyệt đúng phạm vi riêng.

Đã giải mã các payload từ bản sao keys/tệp. Giữ nguyên Identity trong binding,
không sửa nó để chạy kho ở đường dẫn khác. Khi phục hồi vận hành, phải về đúng
đường dẫn/DeploymentId/Application và identity đã đối chiếu hoặc có phương án
di chuyển riêng. Chưa phục hồi toàn SQL shared sang một DB thứ hai vì bản phục
hồi sẵn có chứa main, không được biến thành môi trường tổng hợp. Main SQL đã
phục hồi thật; phục hồi checkpoint03/05 trên shared tái sử dụng các kiểm đã đạt.

Thứ tự vận hành khi được cho phép: dừng đúng writer → chụp SQL+tệp+keys+cấu
hình cùng mốc → kiểm hash/checksum → phục hồi SQL vào đích đã duyệt → đưa về
đúng bộ storage/keys/binding → giải mã bằng service identity thật → verifier,
đối chiếu SQL/tệp và recovery03 → kiểm quyền bốn vai trò → mới mở ghi. SQL/tệp
lệch checkpoint thì giữ chặn, không xóa event/keys, reset kho hoặc chốt lặp.

Rollback binary/config: dừng đúng host, tắt03/05/06, dùng bản binary trước
còn tương thích, giữ nguyên SQL đã commit và tệp/keys. Khôi phục dữ liệu là
quyết định riêng, không dùng backup cũ ghi đè dữ liệu mới hoặc xóa phân công.
Các script10 không tự kích hoạt main. Backup/checkpoint mới chỉ tạo khi có
maintenance; đã tồn tại thì dùng `-Verify`, không tạo nhiều bản lớn hoặc ghi đè.

## GV-08: phương án vô hiệu hóa, chưa áp dụng

Menu và liên kết thông thường đã ẩn ở09. Route Admin `/Admin/CombinedResults`
còn GET danh sách/chi tiết/Receipt/Batch/Export và POST Preview/Publish/Withdraw/
Batch; Student `/Student/CombinedResults` còn đọc và tải riêng. Các lời gọi
service tương ứng vẫn tồn tại. Không thêm đường gọi từ dashboard mới hoặc tạo
thêm biên nhận GV08 trong kiểm10.

Phương án trình duyệt riêng: thêm cấu hình `Evaluation:CombinedResults:Enabled`
và guard server trong controller lẫn các entrypoint service trước đọc/tạo
preview/công bố/thu hồi/batch/export; thống nhất trả409 tiếng Việt khi tắt.
Guard không chỉ kiểm menu và không chạm FinalResultService của từng học phần.
Các AuditLogs GV08 lịch sử giữ nguyên; nếu cần đọc biên nhận cũ, chủ dự án
phải chọn rõ ngoại lệ chỉ đọc cho Admin thay vì tự mở quyền. Kiểm dự kiến gồm
URL trực tiếp, POST/batch, service gọi thẳng, hai trạng thái cấu hình và hash
dữ liệu cũ. **Chưa thêm cấu hình/guard này hoặc tự tắt endpoint** vì yêu cầu
hiện tại chỉ phê duyệt chuẩn bị phương án; phần này cần quyết định riêng.

## Nghiệm thu chung trên một phiên bản

Host tác vụ đã dừng theo AGENTS. Từ Git root:

```powershell
Set-Location F:\DO_AN_TOT_NGHIEP\source\DoAnTotNghiep
.\scripts\start-fixlab10-trial.ps1
```

Guard RAM≥1,8GiB, C/F≥21GiB,5127 trống và source/binary hash đúng. Không chiếm
5107 hoặc mở5117; không tự rebuild nếu hash đã khác. URL:
**http://localhost:5127/Account/Login**. Tài khoản có sẵn đã kiểm mật khẩu,
không reset; nhãn Admin/Student/Lecturer/Employer/StudentWrite/MissingStudent
trong `F:\DO_AN_TOT_NGHIEP\.qa\fixlab10\logins.json`, ACL riêng, ngoài Git.

1. Admin: Tổng quan → Thực tập → Phân công, chọn218:3 đăng ký/2 GVHD/1 thiếu
   GPA. Phương án và phản hồi: mở đợt218/khóa luận113, xem v1/v2 và đồng ý/chốt.
2. Nguyện vọng/phân bổ: chọn218, xem một nguyện vọng và placement đã tiếp nhận;
   chọn216 để đối chiếu bộ cạnh tranh nhiều lượt đã kiểm, không chốt lại.
3. Tuyển dụng: chọn218 hoặc217, xem tin/hồ sơ/CV/tiếp nhận thực tế; lọc/trang2
   ở217. Dữ liệu216/217 và kết quả cũ chỉ đọc trong host10.
4. Student: xem GVHD, nơi thực tập, timeline357, khóa luận93 và hai kết quả
   công bố riêng. Lecturer: xem lịch sử phương án, timeline và nội dung đã
   duyệt/thẩm định; Employer xem đơn vị mình, tiếp nhận và hồ sơ ứng tuyển.
5. Admin: Khóa luận → Sinh viên và đề tài, chọn113; xem nhóm93 đã chính thức,
   nhóm94 chưa có đề tài; hội đồng/lịch và Đánh giá đồ án có ba thành phần thật.
6. StudentWrite: menu Hồ sơ thực tập → chọn đợt218/placement358. Nhật ký
   Chrome đã có đúng một dòng. Có thể nộp báo cáo mới trong hạn; dữ liệu03–09,
   điểm và phân công giữ chỉ đọc. Không coi host này cho phép chốt lại mọi luồng.
7. Thử xuất Excel từ Tiến độ, tìm kết quả trống, tải PDF/ZIP đúng quyền;
   đăng xuất rồi kiểm URL riêng yêu cầu đăng nhập. Đóng/mở nhóm/sidebar và
   kiểm breadcrumb tại ba độ rộng desktop.

URL trực tiếp để đối chiếu (thao tác thường đi từ menu):

| Vai trò | URL |
| --- | --- |
| Admin phân công | http://localhost:5127/Admin/Supervision?module=Internship&roundId=218 |
| Admin phân bổ | http://localhost:5127/Admin/InternshipAllocation?workflow=Preferences&roundId=218 |
| Admin khóa luận | http://localhost:5127/Admin/ThesisAgreement?roundId=113 |
| Admin điểm thực tập | http://localhost:5127/Admin/InternshipGrading?roundId=218 |
| Admin điểm đồ án | http://localhost:5127/Admin/ThesisDefense/Grading?roundId=113 |
| Student | http://localhost:5127/Student/Results |
| Lecturer | http://localhost:5127/Lecturer/Progress/Internship/357 |
| Employer | http://localhost:5127/Employer/Progress/Internship/357 |
| StudentWrite | http://localhost:5127/Student/Internships/Placement/358 |

Kết thúc: `scripts/stop-fixlab10-trial.ps1` kiểm PID/command line/cổng trước
stop marker. Không đóng phiên người dùng. Lệnh lặp kiểm chỉ đọc:
`dotnet artifacts/bin/Gv03.Checks/release/Gv03.Checks.dll --fixlab10-verify-read-only`.
Không chạy lại các CLI ghi core/chain/thesis chỉ để trình diễn.

## Bảng nghiệm thu FIXLAB-01 đến10

Commit bên dưới là mốc mã đã đối chiếu theo file chức năng, không phải khẳng
định một commit duy nhất chứa toàn bộ lịch sử. Phiên nghiệm thu chung là
a9300d7 + working tree10 đã kiểm, cùng một binary Release và một host5127.

| Giai đoạn/phạm vi | Mốc/bằng chứng | URL/menu, nhãn tài khoản và thao tác → kỳ vọng | Giới hạn/xác nhận |
| --- | --- | --- | --- |
| 01 rà nghiệp vụ | `fixlab-plan.md`, `business-rules.md` | Admin/Hướng dẫn: đối chiếu hai học phần và quy trình đã chốt | Đã rà soát theo chủ dự án; không tự suy ra nghiệm thu toàn hệ thống |
| 02 R2 GVHD GPA | `8e63777`, nghiệm thu tại`0e3c262`; R2/09 và core10 | Admin/Phân công218, xem quota/GPA/giải thích →2 chính thức và1 thiếu GPA | **Đã nghiệm thu chính thức**; giữ GPA-01 |
| 03 phương án/phản hồi | `2b89f63`; readiness03 + core10 | Admin/Lecturer/Phương án →v2 đủ đồng ý, chốt rồi Student thấy GVHD | Chờ nghiệm thu; main tắt, cần DPAPI/backup/activation |
| 04 thống nhất đề tài | `29b8a6f`; bàn giao04 + thesis10 | Admin/Student/Lecturer/Đề tài113 →nhóm93 chốt,94 chưa chốt; lịch sử giữ | Chờ nghiệm thu; trao đổi ngoài hệ thống, chưa chat/đổi đề tài sau chốt |
| 05 R2 nguyện vọng1–N | file hiện hành tại`709d96d`; R2 + chain10 | Student/nguyện vọng211; Admin/đợt218/216 →đọc thứ tự/bản lưu thật | Chờ nghiệm thu; main tắt; bản tạm khác kho đăng ký |
| 06 phân bổ | `709d96d`;06 + chain10 | Admin/phân bổ216/218, Employer/tiếp nhận →giữ7+1 cũ, xét đúng NV | Chờ nghiệm thu; không tối ưu toàn cục/suy diễn kỹ năng, không tự xét lại người bị từ chối |
| 07 tuyển dụng | `65c9596`;07 + chain10 | Employer/tin/hồ sơ218; Student/CV; Admin/duyệt →tiếp nhận tạo358 | Chờ nghiệm thu; None/Active tuyển được, Suspended chặn; quota chung |
| 08 tiến độ | `a93f66d`;08 + chain/thesis10 + Chrome | Bốn vai trò/tiến độ357/93, StudentWrite358 →v1-v2, thẩm định và lưu thật | Chờ nghiệm thu; không có ngày thực hiện khóa luận riêng trong schema |
| 09 UI chung | `a9300d7`;09 + Chrome10 | Bốn Dashboard, sidebar/breadcrumb1440/1366/1024 →đúng quyền/phạm vi | Chờ nghiệm thu; GV08 chỉ ẩn menu |
| 10 tích hợp/phát hành | working tree từ`a9300d7`; chứng từ trong tài liệu này | Chung5127; binary publish/readiness/checkpoint/restore →đối chiếu được | A/B có bằng chứng kỹ thuật; C chờ nghiệm thu/identity/hạ tầng/activation |

## Kịch bản bảo vệ đồ án

Khoảng20–25 phút, ghi rõ đây là SQL tổng hợp; không đổi GPA/SQL trực tiếp.

1. Giới thiệu hai học phần độc lập, bốn vai trò và Dashboard thực tế (2phút).
2. Admin: học phần, GPA/quota và giải thích GPA-01; xem phương án v1/v2,
   phản hồi Lecturer và chốt đã lưu. Student xem GVHD sau chốt (4phút).
3. Nguyện vọng1–N từ211/216, từng lượt NV/GPA/mã/ID, phân bổ216/218, doanh
   nghiệp tiếp nhận; nêu riêng kênh tuyển dụng và CV/hồ sơ217/218 (4phút).
4. Timeline357/93: nhật ký/báo cáo, lịch sử v1-v2, PDF/ZIP và thẩm định;
   StudentWrite nộp một báo cáo mới358 nếu cần thao tác live (4phút).
5. Khóa luận113: GVHD → đề tài → Admin duyệt/chốt → hội đồng/lịch/phiếu
   cá nhân/biên bản. Student mở hai kết quả7,50/7,90 riêng (4phút).
6. Excel/bộ lọc, thử quyền sai, Nhật ký hệ thống; giải thích schema giữ nguyên,
   kho mã hóa và checkpoint/restore. Chốt phần điều kiện go-live còn chờ (3phút).

Không thao tác chốt/xóa lại dữ liệu đã có để làm lại kịch bản. Với các bước
đã khóa sau hoàn thành, trình bày trạng thái, lịch sử/biên nhận và bằng chứng
ghi thật; không dùng ảnh thay thao tác live ở bước còn được phép.

## Ảnh website thực tế

[Admin](../.qa/test-results/fixlab10/admin-dashboard-1440.png),
[Student](../.qa/test-results/fixlab10/student-dashboard-1440.png),
[Lecturer](../.qa/test-results/fixlab10/lecturer-dashboard-1440.png),
[Employer](../.qa/test-results/fixlab10/employer-dashboard-1440.png).
Có cả1366/1024 trong cùng thư mục.

[Phương án](../.qa/test-results/fixlab10/admin-plan-1440.png),
[phân bổ](../.qa/test-results/fixlab10/admin-allocation-1440.png),
[đề tài](../.qa/test-results/fixlab10/admin-thesis-topic-1440.png),
[điểm đồ án](../.qa/test-results/fixlab10/admin-thesis-results-1440.png),
[hai kết quả Student](../.qa/test-results/fixlab10/student-results-1440.png),
[nhật ký lưu qua Chrome](../.qa/test-results/fixlab10/student-write-diary-1440.png),
[timeline khóa luận](../.qa/test-results/fixlab10/student-thesis-1440.png).
Ảnh công khai/đăng nhập và phần02–09 dùng ảnh thực đã kiểm ở09; không tạo mockup.

## Điều kiện còn lại trước kích hoạt chính thức

Đối chiếu filesystem cuối: **817 hash source/binary**, **719 hash tệp publish**
khớp; DLL ứng dụng trong publish và bộ kiểm Release giống nhau. Biên nhận
tổng hợp: `.qa/test-results/fixlab10/integration-receipt.json`. Host cuối
PID5712 đã dừng đúng manifest và có `host-stopped.json`; không mở lại sau đó.
RAM trước mở host cuối đạt guard1,8GiB; kiểm tài nguyên gần nhất có C95,31GiB/
F40,96GiB. Không có phép đo tài nguyên sau cùng vì lỗi xét duyệt bên dưới.

Bước kiểm Git cuối bị hệ thống xét duyệt tự động dừng trước thực thi do
“refresh token was revoked”; đây là lỗi xác thực, không phải kết luận thao
tác không an toàn. Đã gửi yêu cầu chủ dự án đăng nhập lại; không bỏ qua cơ
chế duyệt hoặc tự stage/commit/push. Kiểm source/binary/tài liệu trong vùng
workspace vẫn hoàn tất; kiểm Git cuối chờ chạy lại sau khi xác thực được.

1. Chủ dự án nghiệm thu các chức năng03–10; chưa tự thay trạng thái nghiệm thu.
2. Xác nhận identity/máy triển khai. Đã kiểm giải mã bằng Windows hiện tại,
   chưa khẳng định một AppPool/service identity/máy khác giải mã được. Câu hỏi
   identity đã được gửi; nếu thay identity phải kiểm lại trước kích hoạt.
3. Chốt cấu hình Production thật, quyền ghi tối thiểu SQL/storage, HTTPS/domain
   hoặc topology proxy/IIS và runtime phù hợp. Chưa công khai Internet/SMTP.
4. Khi đến giờ triển khai, kiểm checkpoint còn đồng bộ; dữ liệu phát sinh sau
   checkpoint hiện tại cần backup mới được duyệt, không restore backup cũ đè.
5. Quyết định riêng phương án GV08 và phạm vi bật03/05/06, DeploymentId ổn định
   cùng căn cứ `ProductionActivation.Reference`; không dùng quyền Trial thay.
6. Sau các điều kiện trên, phê duyệt riêng phần C triển khai/kích hoạt main.

Giới hạn nghiệp vụ04/06/08 đã nêu giữ nguyên, không mở rộng schema hoặc kho.
Kết quả kỹ thuật và rehearsal không thay nghiệm thu, quyền kích hoạt hoặc
bằng chứng giải mã trên một máy/tài khoản khác.
