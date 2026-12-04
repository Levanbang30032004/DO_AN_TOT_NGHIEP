# Giai đoạn 3 — đã triển khai database chính, 29/11/2026

## Bản sửa khóa GV-03 được phê duyệt — 03/12/2026

Chủ dự án đã phê duyệt đối chiếu khóa bằng phiên bản chương trình trong
TR_GV03_Assignments, thay phép so nhãn lớp với mã khóa. Không đổi các điều
kiện GPA, tài khoản, khoa, scope, định mức hoặc bảo toàn kết quả lịch sử.
Giữ các script và biên nhận GV-07 bên dưới làm lịch sử, không chạy lại.

SQL bổ sung `database/deployment/20261203_GV03_CohortIdentity.sql` chạy qua
`scripts/deploy-gv03-cohort-identity.ps1 -Mode ... -Authorized`. Runner kiểm
proof Native đúng hash SQL, backup hiện hành, diễn tập và hash toàn bộ bảng,
tệp/keys; không tự dừng phiên, tạo DB hoặc nới fingerprint. Kết quả đang có:
11/11 SQL, backup + thực phục hồi/rehearsal + CHECKDB đạt; Shared Apply đạt.
Main Apply/Verify đã đạt, fingerprint main 513A26E4…6C78FAE; build web/Gv03 và
MainReadOnly17/17 đạt. Không chạy lại DDL. Đã thực hiện Preview/Confirm qua
service:318 phân công thực tập #5, gồm158 PDF +160 Auto; ba thiếu GPA chưa
phân công, khóa luận #2 Draft giữ nguyên. Sau lưu: MainReadOnly17/17,
Chrome30/30, kiểm metadata/tệp/keys và CHECKDB đạt. Checkpoint workspace
`.qa/gv03-cohort-fix-20261203`; website5107 đang chạy artifacts tương thích.

## GV-08 — không đổi schema, chỉ kiểm main, 30/11/2026

Chủ dự án xác nhận nghiệm thu kỹ thuật GV-07 trong yêu cầu GV-08 từ commit
`2b8a96a75f44b79ecbfab4750c4e6693e7074221`. Chủ dự án đã trực tiếp MainApply
và Verify GV-07 thành công như biên nhận bên dưới. Lượt GV-08 không chạy lại
MainApply, không tạo DB/DDL, không reset fixture hoặc đổi cấu hình SQL Server.

Main hiện **40 bảng nghiệp vụ, 369 cột nghiệp vụ + sysdiagrams, 22 trigger,
một sequence**, 339 Student, 23 Lecturer, 367 Users, bốn vai trò. Fingerprint
vẫn `C99C1C31328874D9A16DA0AC46C4881DB8A0BF4EA45695FEFCBD10634B4927F6`;
startup verifier giữ nguyên hai fingerprint, không nới guard. Mã GV-08 dùng
AuditLogs với namespace riêng; không thay model hoặc cấu trúc database.

`scripts/verify-gv08-readonly.ps1` đã đạt: metadata đúng, hash toàn bộ dữ liệu
41 bảng trước/sau khớp; TestServer chỉ đọc đạt 17 kiểm tra cho bốn vai trò,
không SQL ghi hoặc audit mới, không tài khoản/điểm/danh sách giả. Chạy Verify
hiện có sau đó đạt: bảo toàn 37 bảng gốc theo snapshot bảo vệ, private files,
DataProtection keys, full metadata và CHECKDB. Không sao chép secrets/keys hoặc
đưa tệp nghiệp vụ vào artifacts; giữ nguyên backup/manifest lịch sử.

Không có enrollment hoặc biên nhận tổng hợp GV-08 giả trên main. Luồng dương
tính dùng DB tổng hợp chung; main chờ nguồn GV-01/GV-02 chính thức để nhập qua
chức năng đã có. Việc kiểm tương thích main không đồng nghĩa tự cấp/chọn chương
trình, tín chỉ, học phần hoặc công bố cho sinh viên thật. Kết quả build/test,
dung lượng và checkpoint RAM còn chờ ở [README GV-08](../README.md#gv08-main).


**Cập nhật GV-07 ngày 30/11/2026:** chủ dự án đã trực tiếp chạy MainApply và
Verify thành công bằng PowerShell. Biên nhận `GV07Main` lúc 15:27:53 UTC+7
có schema `C99C1C31328874D9A16DA0AC46C4881DB8A0BF4EA45695FEFCBD10634B4927F6`,
hash SQL/backup khớp và Preserved=true. Schema đích có 40 bảng nghiệp vụ +
sysdiagrams, 22 trigger, một sequence. Trợ lý không chạy lại MainApply;
đã Verify độc lập và Verify sau kiểm thử đạt, bảo toàn dữ liệu 37 bảng gốc,
tệp/keys, full metadata và CHECKDB. Native --continue đạt 32; Chrome đạt 46;
MainReadOnly/TestServer bốn vai trò đạt 41. Không đổi mã ứng dụng, không chạy lại
456 hồi quy hoặc reset fixture. Chỉ sửa hai selector trong bộ Chrome.
SELECT main xác nhận 41 bảng, 22 trigger, một sequence, giữ 339 Student,
23 Lecturer, 367 Users và chưa tạo hội đồng/phiếu giả. Chi tiết tại
[README hiện hành](../README.md#gv07-main). Các dòng “main đang chờ” dưới đây
là lịch sử trước lần chủ dự án triển khai, không phải trạng thái hiện tại.

## GV-07 — SQL dùng chung và rehearsal đã đạt, main đang chờ kiểm tra cuối

`database/deployment/20261130_GV07.sql`, SHA-256
`730DB68152A0B8D95359D3CBC8B3AA128DB09466F834329C787E556BE2BF2A0C`,
thêm DefenseCouncils, DefenseCouncilMembers, ThesisDefenseSchedules,
ThesisEnterpriseAssignments và hai cột nullable vào Evaluations
(DefenseScheduleId, ThesisEnterpriseAssignmentId). Giữ 17 trigger cũ, thêm 5;
không thêm sequence hoặc đổi điểm, tài khoản, đào tạo/enrollment cũ.
Runner `scripts/deploy-gv07.ps1` dùng lại guard/snapshot/storage backup,
kiểm đúng baseline GV-06, không writer, đủ dung lượng, COPY_ONLY/CHECKSUM,
VERIFYONLY, phục hồi thực tế trên bản RESTRICTED_USER hiện có và rehearsal
đúng hash script/backup/schema/data. Không tạo DB mới. Các bước SharedApply,
Backup, Rehearse đã đạt; MainApply/Verify còn chờ kết quả kiểm liên quan.
Lần nối tiếp gặp timeout ở bước đọc/verifier khi SQL Server báo thiếu bộ nhớ
vật lý (RAM máy dưới 1 GiB); chưa chạy MainApply. Không nới metadata guard,
không đổi cấu hình SQL để tiếp tục. Cần chạy phần native còn lại và Chrome đạt
khi đủ tài nguyên, rồi đối chiếu lại hash/data/storage trước main.
Schema sau rehearsal: sạch
`487961B99085EC9915C8C5B547D91B3E5832C4903338C4E81EA034B7941CB3CE`,
main phục hồi `C99C1C31328874D9A16DA0AC46C4881DB8A0BF4EA45695FEFCBD10634B4927F6`.
Runtime tiếp tục kiểm toàn bộ metadata bằng đúng hai fingerprint này; giữ
sysdiagrams/ordinal đã được duyệt, không nới guard để chấp nhận schema lạ.
Chi tiết và trạng thái cuối tại [README GV-07](../README.md#gv07-main).

## GV-06 đã triển khai main — 30/11/2026

`scripts/deploy-gv06.ps1 -Mode MainApply -Authorized` đã đạt sau native GV-06
và Chrome. Tái sử dụng backup GV-06 COPY_ONLY/CHECKSUM/VERIFYONLY và bản phục hồi
RESTRICTED_USER đã có; không tạo DB mới. Rehearsal gắn SQL SHA-256
`6DD3CC9A6444B76071FED5E696D737477BCD4C547F2587E81C9E34CB32442F11`, backup hash,
schema trước `BC9C3911C1E14DA93F1DA766EEA3D28EBA46354BBA20107CD5712FEC3BFB1D64`
và schema sau main `C8209B9D27E4E7DA05C4A173663B856C84DFD45357B6DB9B7E31875D4D3D0E23`.
Schema sạch tương ứng `310AB09CB89F8885F40948DB9372209233DE8F406A11589B09C7E83C055B9C62`.
Runtime verifier vẫn kiểm toàn bộ metadata bằng đúng hai fingerprint hiện hành;
không chấp nhận schema trước GV-06 hoặc biến thể khác.

SQL chỉ bổ sung minh chứng/liên kết phiên bản vào Evaluations và FK/CHECK/index,
không thêm bảng/trigger. Main giữ 36 bảng nghiệp vụ + sysdiagrams, 17 trigger và
một sequence. Chính sách theo đợt dùng AuditLogs; DDL không tự áp dụng 50/50,
không thay điểm/phiếu/chính sách cũ, không tạo enrollment hoặc dữ liệu thật.
Admin xác nhận cho đợt mới qua `/Admin/InternshipGrading`; GV-07/GV-08 chưa bật.

Sau DDL, TestServer main chỉ đọc đạt 34 kiểm tra. `-Mode Verify -Authorized`
đối chiếu đủ 37 bảng theo cột gốc, storage/keys, metadata và CHECKDB đều đạt.
Manifest/backup riêng được bảo vệ và giữ lịch sử ngoài Git. Chi tiết chức năng,
kiểm thử, dung lượng và phần chờ ở [README GV-06](../README.md#gv06-main).

Các trạng thái GV-05 trở về trước dưới đây là lịch sử.

GV-05 đã áp dụng main ngày 30/11/2026: không thêm bảng/trigger, chỉ bốn cột
nhật ký (minh chứng, hai cờ yêu cầu sửa, rowversion). Runner
`scripts/deploy-gv05.ps1` có SharedApply/Backup/Rehearse/MainApply/Verify,
yêu cầu `-Authorized`, đối chiếu toàn bộ dữ liệu cũ và tệp/keys, backup checksum,
phục hồi thực tế và script hash trước main. Kết quả mới nhất tại
[README GV-05](../README.md#gv05-main); manifest và backup giữ riêng ngoài Git.

## Cập nhật tiếp: GV-04 đã triển khai trên main

Ngày 29/11/2026 đã áp dụng [SQL GV-04](../database/deployment/20261129_GV04.sql)
qua [runner có guard](../scripts/deploy-gv04.ps1). Không thêm bảng: main vẫn
36 bảng nghiệp vụ + sysdiagrams; 15 trigger cũ giữ nguyên, thêm hai trigger GV-04,
một sequence và metadata bổ sung cho đối tác/vị trí/phân bổ. Giữ 339 Student,
23 Lecturer, 367 Users và toàn bộ dữ liệu cũ. Chưa tạo phân bổ trường chính thức.

- Tái sử dụng backup GV-04 COPY_ONLY/CHECKSUM/VERIFYONLY và bản phục hồi
  RESTRICTED_USER đã có. Rehearsal cuối gắn SQL SHA-256
  `179A12601D1994EEB6CA90E9EF93C336C6813999F88A11D4BD5F5CFC6047C392`,
  backup SHA-256 `53F87558EE2BCD9C952188F0AF45EF602B7A4A33FFF30447C8B53BDC5625D655`,
  schema trước GV-04 `86E638E1398FEA23361639EA6D1744D8C40E37EB8BFF8DE3E54DDA63634F9AE4`
  và schema sau main `79E752AC1DFC06FF493C895CAC692E09F39F4D35224108BD730F43686CD575F3`.
  Receipt/backup cũ giữ trong kho bảo vệ; không chép vào Git.
- Trước DDL kiểm main/storage khớp backup, CHECKDB main/recovery đạt, đủ 20 GiB
  cộng dự trù, writer dừng. MainApply dùng transaction Serializable, kiểm toàn
  bộ cột/digest/count cũ của 37 bảng, toàn bộ định nghĩa trigger trước đó và
  fingerprint sau đúng rehearsal trước commit. Sau host chỉ đọc, đối chiếu
  37 bảng/tệp/keys và CHECKDB tiếp tục đạt; không nhập fixture vào main/recovery.
- Startup verifier chấp nhận đúng hai raw fingerprint cuối: sạch
  `1123B8CE68F63168011B8EF53276D37EB69D2ECD6D32269BEDF8E13273384EBF`, main như trên;
  bao gồm sequence và toàn bộ trigger/constraint. Cấu hình Development vẫn bật,
  appsettings.json bàn giao vẫn tắt. Không chạy lại MainApply trên main đã có GV-04.
- 21 kiểm tra TestServer trên main chỉ đọc đạt cho bốn vai trò; interceptor chặn
  ghi EF, worker tắt, keys cũ được đọc với AutoGenerateKeys=false. Không dùng bản
  phục hồi để chạy host, không gửi mail hoặc thay tài khoản/GPA/học vụ.

Hướng dẫn sử dụng, kết quả và phần thiếu nguồn ở [README GV-04](../README.md#gv04-main).
Các mục 15 trigger/main trước GV-04 phía dưới giữ làm lịch sử.

## Cập nhật tiếp: GV-03 đã triển khai trên main

Theo yêu cầu mới nhất ngày 29/11/2026, GV-03 đã được áp dụng sau kiểm tra trên DB
tổng hợp và phục hồi/rehearsal thật. Main hiện có 36 bảng nghiệp vụ + sysdiagrams,
15 trigger, 339 Student và 23 Lecturer. Những số liệu 35 bảng/10 trigger/320 SV
trong phần Giai đoạn 3 bên dưới là lịch sử trước GV-03. Kết quả đầy đủ và phần
chờ nằm ở [README GV-03](../README.md#gv03-main).

- SQL mới: [20261129_GV03.sql](../database/deployment/20261129_GV03.sql), chạy qua
  [deploy-gv03.ps1](../scripts/deploy-gv03.ps1) trong transaction có kiểm metadata,
  đúng server/database, writer dừng, backup/hash/storage và đối chiếu dữ liệu.
  Không chạy lại Apply trên main đã có GV-03; không chạy Initialize/reset/seed.
- Backup trước GV-03 gồm SQL COPY_ONLY/CHECKSUM/VERIFYONLY và tệp/keys riêng.
  Dùng lại bản phục hồi RESTRICTED_USER đã có; chỉ phục hồi backup thật vào đúng
  bản này, không fixture/host/worker/mail trên bản phục hồi. Receipt rehearsal
  ràng buộc hash SQL hiện tại, hash backup, schema trước/sau và dữ liệu; giữ các
  manifest/receipt cũ. Không tạo database hoặc bộ artifacts mới theo chức năng.
- Thêm 6 cột phân công nullable vào CourseEnrollments và một bảng
  RoundLecturerQuotas. Quota chính thức tham chiếu InternshipRound/ThesisRound;
  quota trình diễn dùng DemoCourseReference/DemoDepartmentId, không tự gán vào
  các đợt khác có sẵn. Cùng một bản phương án cho hai học phần không nhân đôi tải.
- Định mức trình diễn 20 SV/GV/đợt do chủ dự án chốt; 23 dòng quota trên main.
  Không tự nhận giá trị này là định mức nhà trường, không đổi MaxThesisQuota.
  Phân công PDF và tự động trình diễn nằm trong school-plan.dat được DataProtection
  mã hóa; không tạo enrollment, placement, nhóm hoặc GPA để làm đầy dữ liệu.
- Giữ nguyên 10 trigger cũ và bất biến danh sách/batch; thêm 5 trigger quota,
  phân công và đồng bộ placement/nhóm/thành viên. Thay giảng viên phải có lý do,
  không phá lịch sử đã đánh giá/hoàn tất, không để thành viên nhóm khác GVHD.
- Startup verifier chỉ chấp nhận hai fingerprint đầy đủ GV-03:
  sạch `6E69595DDD308690976E22CD889AF52755E765C2E64C255D0830FFBC5E6C28B2`,
  main `86E638E1398FEA23361639EA6D1744D8C40E37EB8BFF8DE3E54DDA63634F9AE4`.
  Model tắt/bật là 30/36 bảng; metadata query vẫn kiểm toàn bộ cấu trúc.
- Giữ cấu hình Stage3 cục bộ bật và cấu hình bàn giao tắt. Đã kiểm startup và
  đăng nhập mới qua TestServer chỉ đọc; host/cổng kiểm thử đã dừng, cổng 5107 đóng.
  Muốn chạy web dùng binary mới trong artifacts/bin/DoAnTotNghiep/debug, content
  root tại Git root; các binary Giai đoạn 3 cũ chưa có verifier GV-03 sẽ bị chặn.

19 Student và 20 Lecturer mới đã được cấp qua dịch vụ Admin hiện có; 328 Users cũ
giữ nguyên. Hai Excel mật khẩu được bảo vệ ngoài Git/wwwroot, bàn giao đường dẫn
riêng. Không ghi đường dẫn nguồn thật, dữ liệu cá nhân hoặc mật khẩu vào tài liệu.
Runner cấp tài khoản trong tests/Gv03.Checks là công cụ một lần, có guard main,
receipt, nguồn và trạng thái trước ghi; không chạy lại trên dữ liệu đã bổ sung.
Lần tiếp theo dùng chức năng Admin sau khi đối chiếu nguồn, không reset tài khoản.

43 native SQL/HTTP và 24 Chrome đạt, 39 mật khẩu/role/profile và hai đăng nhập HTTP
mới đạt trên main với interceptor chặn ghi; dữ liệu cũ trong 37 bảng được đối chiếu.
31 tệp cũ/keys giữ hash; chỉ thêm đúng tệp phương án mã hóa. Còn 1 GVHD trùng User
cần xác minh, 5 sai khác họ tên giữ nguyên và nguồn đào tạo/GPA để xác nhận chính thức.

## Lịch sử triển khai Giai đoạn 3 trước GV-03

## Trạng thái hiện hành — main đã triển khai ngày 29/11/2026

Theo phê duyệt mới nhất, đã sửa tương thích đúng sysdiagrams và column_id của
Companies.VerifiedByUserId, kiểm chứng trên bản phục hồi đang có rồi Apply trên
DO_AN_TOT_NGHIEP. Những mục dừng lỗi 51103 phía dưới là lịch sử trước lần sửa này.

- Main hiện có **35 bảng nghiệp vụ + dbo.sysdiagrams = 36 bảng, 10 trigger**,
  fingerprint `071268F24CE9F9804B8F538B299EE1F54B50462934AC34280797148BE3C40B64`.
  5 bảng mới rỗng; Students.TrainingProgramVersionId nullable đều NULL ở 320 SV.
- Baseline sạch 0945C7… và baseline main 63745F… là hai raw fingerprint đầy đủ
  được chấp nhận. Startup verifier chấp nhận raw schema sạch 084A52… và schema
  main 071268… tương ứng. Không thay canonical query, bỏ cột/bảng hay tắt guard.
  Mọi trạng thái khác bị từ chối; thân DDL/transaction/trigger giữ nguyên.
- Dự đoán metadata sau DDL trước khi áp dụng bằng schema sạch DB chung cộng 5
  cột/2 index sysdiagrams và đúng cột Companies đã duyệt; tái tạo baseline main
  cũng khớp. Bản phục hồi và main đều khớp raw fingerprint dự đoán.
- Backup COPY_ONLY/CHECKSUM hiện có vẫn phù hợp: VERIFYONLY, backup hash, toàn bộ
  legacy count/digest và file/keys đều đạt trước Apply. Giữ nguyên manifest gốc;
  backup không phụ thuộc vào một hash SQL tương lai. Receipt rehearsal mới bắt
  buộc gắn đúng hash script hiện tại và backup; Apply kiểm receipt này trước ghi.
- Dùng lại DO_AN_STAGE1_TEST_RESTORE_STAGE3_20261129, không RESTORE đè hoặc tạo DB
  mới. Receipt mới `rehearsal-compat-7a0ed50f6b944a9593f97f4ec9ce1739.json` trong
  kho ACL hạn chế ghi Applied/Preserved=true và đúng schema trước/sau/hash SQL.
- Main sau DDL và sau HTTP: 31 bảng cũ khớp số dòng/digest với backup; đủ 320
  Student, password/GPA/credits/điểm/AuditLogs nguyên vẹn; 31 tệp private gồm 4
  keys khớp SHA-256. CHECKDB main và bản phục hồi đạt.
- Stage3:Enabled=true chỉ trong appsettings.Development.json cục bộ đang dùng
  main, các cấu hình khác không đổi; appsettings.json bàn giao vẫn false.
  Startup verifier thực tế đạt khi chạy binary mới trên localhost:5107.
- 16 guard checks và 34 kiểm tra HTTP thật đạt. Đăng nhập bốn vai trò bằng tài
  khoản có sẵn, kiểm hasher không yêu cầu rehash; Admin đào tạo/chương trình/
  scope/mapping/học phần và Student hoạt động; các role khác bị chặn khỏi Admin.
  Không tạo dữ liệu giả, không chạy lại toàn bộ suite, không thay cơ chế cookie.
- Host trước bảo trì PID23432 đã được xác minh đúng project và dừng riêng.
  Website đã chạy lại từ artifacts/bin/DoAnTotNghiep/debug trên cùng cổng, giữ
  chạy để phục hồi trạng thái sử dụng; worker nhắc hạn tắt. Không dừng IDE/Chrome.

## Trình tự vận hành hiện tại

1. Dùng binary mới có full metadata verifier hai biến thể và OUTPUT compatibility.
   Main đã áp dụng; không chạy lại Apply hoặc Initialize.
2. Admin nhập nguồn đào tạo/khóa/chương trình/tín chỉ và danh sách học phần chính
   thức qua GV-01/GV-02 khi được cung cấp. Tài khoản không thay thế enrollment;
   không tự gán K63/program/credits và không nhập fixture để làm đầy trang.
3. Giữ backup trước DDL, receipt gốc, receipt rehearsal mới và bản phục hồi riêng
   chứa dữ liệu thật. Không đưa vào Git/môi trường fixture; dọn khi được xác nhận.
4. Nếu lỗi vận hành: dừng thao tác ghi bị ảnh hưởng, giữ dữ liệu và schema; có thể
   tắt Stage3 với binary hiện tại tương thích trigger cho luồng cũ. Không DROP
   bảng hoặc tự restore đè main. Đối soát mọi thay đổi phát sinh sau backup.
5. Kiểm đúng phần thay đổi ở bước tiếp theo, dùng artifacts/DB chung và dự trù
   ít nhất 20 GiB. Không tự chạy 17 console/12 Chrome cho thay đổi không liên quan.

GV-01/GV-02 đã tích hợp main; nguồn dữ liệu chính thức và nghiệm thu do chủ dự án
thực hiện. Sẵn sàng chuyển GV-03, chưa làm nghiệp vụ phân công mới trong lượt này.
Kết quả chi tiết tại [README hiện hành](../README.md#stage3-main-live). Giữ toàn
bộ kết quả lịch sử bên dưới để truy vết, gồm lỗi 51103 đã được xử lý.

## Kết quả thực chạy ngày 29/11/2026

Chủ dự án đã cấp phép triển khai main nếu toàn bộ điều kiện an toàn đạt.
**Chưa áp dụng main: SQL chính trả lỗi 51103 trên bản phục hồi vì metadata
baseline không khớp.** Giữ Stage3:Enabled=false. Không cần duyệt lại thiết kế
5 bảng; hiện còn một bước kiểm chứng tương thích kỹ thuật chưa đạt.

### Đích và dữ liệu đã kiểm

- Server DESKTOP-MBJNK14, SQL Server 16.00.1000, compatibility 160. Windows
  identity có quyền đọc metadata/backup và đã thực hiện restore riêng; không
  thay quyền SQL hoặc kích hoạt tài khoản ứng dụng.
- Main có 30 bảng nghiệp vụ và dbo.sysdiagrams, tổng 31 bảng/0 trigger, 320
  Student. Không thay GPA, tín chỉ, mật khẩu, điểm/publication hoặc AuditLogs.
- Đã DROP đúng hai DB tổng hợp được cấp phép sau kiểm 7 dòng fixture và không
  có session/lock khác: DO_AN_STAGE1_TEST_DEPLOY_TOOL_20261129_27A20FF99C và
  DO_AN_STAGE1_TEST_DEPLOY_TOOL_20261129_4AFA641351. SQL Server quản lý xóa file;
  không ngắt session cưỡng chế hoặc xóa MDF/LDF bằng filesystem.
- Giữ DO_AN_TOT_NGHIEP, DO_AN_STAGE1_TEST_STAGE3_20261128, DoAn, aaa, hệ thống và
  mọi backup. DB chung vẫn khớp fingerprint 35 bảng/10 trigger đã kiểm chứng.

### Backup và phục hồi đã thực hiện

- Một backup mới COPY_ONLY/CHECKSUM, 12.09 MiB; VERIFYONLY đạt. Sao lưu đồng bộ
  27 tệp App_Data và 4 tệp keys, đối chiếu hash nguồn/bản sao. Backup hash còn
  khớp sau phục hồi; các backup cũ được giữ.
- Tệp và manifest ở thư mục ACL hạn chế ngoài Git:
  `%LOCALAPPDATA%/DoAnStage3Protected-20261129/stage3-DO_AN_TOT_NGHIEP-20261128T182314Z-898b889191484538806bcfcb4e656f40/`.
- Đã RESTORE vào DO_AN_STAGE1_TEST_RESTORE_STAGE3_20261129, ONLINE/RESTRICTED_USER,
  CHECKDB đạt, 31 bảng khớp count/digest với nguồn; bản này chứa dữ liệu thật,
  không dùng cho fixture, không mở website/worker/email, không tự xóa.
- SQL đã duyệt được thử trực tiếp trên bản phục hồi với opt-in dành cho bản
  phục hồi, main opt-in vẫn tắt. Lỗi 51103 xuất hiện trước DDL. Dữ liệu và schema
  của main/bản phục hồi không đổi sau thử. Main không nhận DDL/DML trong lượt này.
- Keys được kiểm nội dung/hash trên cùng máy và identity; chưa chạy host phục
  hồi hoặc kiểm chuyển identity giải mã. Log SQL cũ chưa đọc được do quyền OS.

### Khác biệt metadata đầy đủ

Phép so sánh canonical 30 bảng đã được xác minh với main có đúng 9 node XML
khác nhau: 7 node của bảng phụ sysdiagrams, 2 node biểu diễn trước/sau của
column_id VerifiedByUserId. Không đổi baseline để tiếp tục.

| Đối tượng | Main | Baseline |
| --- | --- | --- |
| Companies.VerifiedByUserId | int NULL, column_id 12 | int NULL, column_id 11; FK và các thuộc tính còn lại khớp |
| dbo.sysdiagrams.name | sysname NOT NULL, collation SQL_Latin1_General_CP1_CI_AS | Không có |
| dbo.sysdiagrams.principal_id | int NOT NULL | Không có |
| dbo.sysdiagrams.diagram_id | int IDENTITY(1,1) NOT NULL | Không có |
| dbo.sysdiagrams.version | int NULL | Không có |
| dbo.sysdiagrams.definition | varbinary(max) NULL | Không có |
| dbo.sysdiagrams PK | clustered unique PK(diagram_id) | Không có |
| dbo.sysdiagrams unique | nonclustered unique(principal_id,name) | Không có |

- Baseline guard: `0945C7C971EDB32BAB7F2146D8BF38F57D417824E83B022871DF495E3F331ACF`.
- Main và bản phục hồi trước/sau:
  `63745FD2DB82B684B66C7EF71CBF06505B6E113BEF483119B833C022ADBF6B11`.
- Schema 35 bảng sạch của DB chung/startup verifier:
  `084A525DFB4526183E3801AAA50E1F912E3F3CC14DF391C3267A9E3D91756B7B`.

Không DROP sysdiagrams, tạo lại cột cũ, nới fingerprint hoặc bật Stage3 để vượt
guard. Nếu giữ bảng phụ khi bổ sung 5 bảng, đích sẽ có 35 bảng nghiệp vụ và
1 bảng phụ; startup verifier cũng phải được kiểm chứng trên metadata thực tế.

### Công cụ và kiểm tra bổ sung

- Backup/Rehearse/Apply có xác nhận đúng server/database, guard target, backup
  mới, VERIFYONLY, ACL hạn chế, kiểm dữ liệu trước/sau và không tự chạy Apply.
  Apply yêu cầu cả backup lẫn rehearsal thành công khớp artifact; vì rehearsal
  hiện thất bại tại 51103, không gọi Apply main.
- Sửa duyệt OrderedDictionary qua psbase.Keys để nhãn Keys không che danh sách
  thư mục. Backup thật sau sửa bao gồm 4 tệp DataProtection keys.
- Rút gọn thư mục vật lý RESTORE, kiểm tối đa 259 ký tự. Path thử cũ dài 265,
  còn [sys.master_files.physical_name](https://learn.microsoft.com/en-us/sql/relational-databases/system-catalog-views/sys-master-files-transact-sql?view=sql-server-ver16)
  có kiểu nvarchar(260). Restore mới đã đạt;
  chưa kết luận đây là nguyên nhân duy nhất của assertion cũ.
- Assert-FreeSpace giữ thêm 20 GiB ngoài dự trù tác vụ theo AGENTS.
- Runner `tests/Stage3.SqlChecks/deployment-tool.ps1` mặc định chạy 13 kiểm tra
  chỉ đọc DB chung/guard: 13 Passed, 0 Failed. Không tạo tài nguyên. Harness
  isolated cũ chỉ còn đường opt-in có phê duyệt riêng; không chạy trong lượt này.
- Không chạy lại các suite EF/HTTP/Chrome đã đạt, không build/restore dependency
  hoặc tạo bộ output mới. GV-01/GV-02 trên main và đăng nhập bốn tác nhân chưa
  kiểm vì điều kiện triển khai chưa đạt; Stage3 vẫn false trong appsettings.json,
  Development không override, không có override true trong tiến trình xác minh.

### Bước còn thiếu trước khi áp dụng main

Xử lý và kiểm chứng tương thích SQL preflight/startup verifier trên bản phục hồi
đã giữ, bảo toàn 5 bảng/FK nullable và dữ liệu cũ. Chưa thực hiện sửa tương thích
hoặc đổi fingerprint trong lượt này. Khi các guard đều đạt: kiểm nguồn còn khớp
backup/cửa sổ bảo trì, Apply riêng trên main, kiểm 35 bảng nghiệp vụ/10 trigger và
dữ liệu, rồi mới bật Stage3 và kiểm đăng nhập/GV-01/GV-02. Không nhập fixture vào
main, không tự gán chương trình/tín chỉ/enrollment. Giữ bản phục hồi và backup để
đối chiếu, chỉ dọn sau xác nhận; chưa chuyển sang GV-03.

Kết quả chi tiết và tiến độ GV-01…GV-08 ở đầu hai README. Bằng chứng local:
workspace `.qa/stage3-rollout-20261129/rollout-result.json`, receipt backup và
rehearsal trong kho bảo vệ; không đưa backup, keys hoặc dữ liệu thật lên Git.

## Quy trình và kết quả lịch sử ngày 28–29/11/2026 trước lượt này

Phần bên dưới giữ lịch sử kiểm thử ban đầu. Những câu “chưa mở main/chưa backup”
trong phần lịch sử đã được cập nhật bằng kết quả thực chạy ở phía trên. Lệnh mẫu
không tự cấp quyền thực hiện; áp dụng quy định DB chung và dung lượng hiện hành.


Thiết kế được phê duyệt từ `81fd48f`; chỉ database thử
`DO_AN_STAGE1_TEST_STAGE3_20261128` đã được tạo và áp dụng. Tất cả tài khoản,
chương trình, tín chỉ, mapping và danh sách trong DB này là tổng hợp. Không sao
chép 318 K63 hoặc dữ liệu cá nhân thật. Không có lệnh nào của lượt này mở main.

## Artifact và điều kiện trước triển khai

- [SQL chính](../database/deployment/20261128_Stage3_APPROVED.sql): chỉ bổ sung
  5 bảng, Students.TrainingProgramVersionId nullable, FK/index/check và 10 trigger.
  Không seed, backfill hoặc sửa học lực/tài khoản/điểm. Không DROP/TRUNCATE/reset.
  `@ApplyReviewedDraft=0` trả về ngay; main còn cần `@AllowMainDeployment=1`.
- [SQL thử](../database/proposals/20261128_Stage3_CourseEnrollments_DRAFT.sql)
  luôn từ chối main. Các launcher chỉ chấp nhận `DO_AN_STAGE1_TEST_*`.
- Cả hai script kiểm **toàn bộ metadata 30 bảng** trước DDL: cột/thứ tự/type/
  length/precision/null/identity/default/computed/collation, PK/unique/index và
  filter/include, FK/cột/thao tác delete-update/trust, CHECK và trigger. Không chỉ
  kiểm OBJECT_ID. Khác metadata thì dừng; không tự sửa baseline để tiếp tục.
- Chốt bản app tương thích, môi trường .NET 10/SQL Server, thư mục file/keys,
  dung lượng, quyền SQL tối thiểu và quyền đọc metadata cần cho verifier.
  SQL test sử dụng quyền Windows được cấp, chưa chứng minh quyền production.

## Sao lưu và thứ tự thực hiện khi được duyệt riêng

1. Chủ dự án nghiệm thu kết quả thử và cấp phép triển khai main bằng quyết định
   riêng. DBA đối chiếu metadata/main, connection đích và cửa sổ bảo trì; lượt
   hiện tại chưa làm bước đọc main này.
2. Dừng writer, worker nhắc hạn và host cũ. Chụp đồng bộ database + storage riêng
   tư + DataProtection keys. Backup database với CHECKSUM vào tên tệp mới, quyền
   truy cập hạn chế; không ghi đè backup có sẵn, không đưa file/secret vào Git.
3. Chạy VERIFYONLY/CHECKSUM và rehearsal restore sang môi trường riêng đã được
   cấp phép; kiểm đọc tệp/keys và publication/audit. VERIFYONLY không thay một
   lần restore thực tế. Lịch, retention, mã hóa, đường dẫn và RPO/RTO do DBA chốt.
4. Chuẩn bị binary mới với OUTPUT tắt trên 5 bảng cũ và model có hai chế độ.
   Giữ `Stage3:Enabled=false`; kiểm baseline app/DB tương thích trong bảo trì.
5. DBA chạy artifact chính sau khi đổi **hai** opt-in trên đúng DB đã được duyệt.
   Một transaction XACT_ABORT, lỗi rollback toàn bộ. Script từ chối partial retry
   hoặc baseline khác; không tự DROP đối tượng để chạy lại.
6. Kiểm metadata 35 bảng/10 trigger. Chỉ bật `Stage3:Enabled=true` trên bản mới:
   startup verifier phải khớp fingerprint 35 bảng; mismatch dừng startup. Hai
   model dùng cache key riêng, không truy vấn cột mới khi còn chế độ 30 bảng.
   Fingerprint chuẩn hóa CRLF/LF; không bỏ kiểm tra nếu đổi SQL/metadata thực tế.
7. Kiểm đăng nhập bốn vai trò, lưu hồ sơ/danh mục/đợt cũ, CRUD đào tạo, input lỗi,
   confirm/rollback, quyền, scope/GPA và Student chỉ xem chính mình. Không tự gán
   chương trình hoặc tín chỉ cho K63. Nguồn/văn bản thật phải do trường cung cấp.
8. Khi đã kiểm thành công và chủ dự án cho phép, mở writer/worker theo cấu hình
   được duyệt; theo dõi lỗi transaction/concurrency và storage. Không bật worker
   chỉ vì schema đã được áp dụng.

## Phục hồi

- DDL chưa commit: rollback toàn bộ; giữ log tổng hợp và điều tra nguyên nhân.
- Sau DDL nhưng trước sử dụng: giữ schema, tắt Stage3, dùng binary tương thích
  OUTPUT cho luồng cũ hoặc tiếp tục bảo trì. Không quay về binary cũ chưa hỗ trợ
  trigger. Nguồn enrollment tắt trả Unavailable và chặn thao tác cần danh sách.
- Sau khi có batch/dữ liệu mới: dừng writer mới, giữ lịch sử; sửa tiến hoặc
  restore đồng bộ DB/storage/keys với phê duyệt riêng và kế hoạch đối soát thay
  đổi sau backup. Không DROP bảng để rollback, không xóa batch/enrollment.

## Tái chạy kiểm tra riêng

Từ Git root, dùng artifacts đã build trên ổ tạm:

```powershell
$checkArtifacts = Join-Path $env:TEMP 'DoAnStage3Approved-20261128'
./scripts/stage3-sql.ps1 -Mode Inspect -Database DO_AN_STAGE1_TEST_STAGE3_20261128
./scripts/stage3-sql.ps1 -Mode Check -Database DO_AN_STAGE1_TEST_STAGE3_20261128 -AllowTestDatabaseWrites
./scripts/run-stage3-native.ps1 -Database DO_AN_STAGE1_TEST_STAGE3_20261128 -Assembly "$checkArtifacts/bin/Stage3.SqlChecks/debug/Stage3.SqlChecks.dll" -AllowTestDatabaseWrites
./scripts/run-stage3-native.ps1 -Database DO_AN_STAGE1_TEST_STAGE3_20261128 -Assembly "$checkArtifacts/bin/Stage3.SqlChecks/debug/Stage3.SqlChecks.dll" -AllowTestDatabaseWrites -Browser
```

Check tạo dữ liệu tổng hợp và rollback từng ca; ca batch cũ cần commit một fixture
để kiểm chặn bổ sung ngoài transaction. EF/HTTP/Chrome tạo thêm fixture tổng hợp
theo tag ngẫu nhiên và giữ dữ liệu đã chốt để đối soát, không reset hoặc xóa DB.
Launcher đọc server local nhưng dựng mới connection chỉ cho master/test, không
in connection string. Tài khoản Windows cần được phép kết nối SQL Server thử.
Native browser tự dừng host/cổng; các lệnh inspect/check không mở host website.

Không chạy Initialize lần nữa với tên đã tồn tại. Database thử giữ lại để chủ
dự án xem; mọi thao tác xóa/backup/restore sau này cần quyết định tương ứng.
Kết quả thực chạy tại [README](../README.md#stage3-approved); main, backup/restore
thật, SMTP/Internet và dữ liệu K63 chưa được kiểm hoặc áp dụng trong lượt này.
