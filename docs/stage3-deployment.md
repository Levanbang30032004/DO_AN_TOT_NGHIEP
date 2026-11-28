# Giai đoạn 3 — chuẩn bị triển khai chính, chưa áp dụng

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
