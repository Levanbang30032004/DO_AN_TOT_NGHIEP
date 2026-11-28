# Kịch bản native SQL Server — WAITING_APPROVAL

Chưa có SQL Server thử riêng được phép ghi. Không thực thi các bước ghi dưới đây
trên `DO_AN_TOT_NGHIEP`, kể cả có rollback. Các console/Chrome mặc định dùng RAM;
SQLite không chứng minh locking/deadlock/rowversion/collation/decimal của SQL Server.

## Điều kiện để bắt đầu

- Chủ dự án chỉ định server/database thử riêng, người cấp quyền, thời gian và phạm
  vi được ghi. Database trống, không Users/dữ liệu thật, tên `DO_AN_STAGE1_TEST_*`
  nếu dùng chế độ SQL Stage1 hiện có. Không tự tạo DB trên máy chủ chính.
- DBA rà soát [baseline 30 bảng](../database/baseline/30-tables-clean-DRAFT.sql)
  và đối chiếu schema đích. Baseline không có CREATE DATABASE/USE hoặc dữ liệu thật;
  chốt mặc định RETURN, chỉ dùng sau duyệt. Hai proposal là thay đổi độc lập chưa
  thuộc baseline và không được thực thi để làm test hiện hành chạy.
- Cấp secret kết nối qua môi trường, không tham số CLI/log. Kiểm DB_NAME và từ chối
  database chính trước bất kỳ transaction ghi nào; dùng tài khoản chỉ có quyền ở
  DB thử. Không dùng connection string chính rồi đổi cờ bypass.
- Chỉ Stage1 có chế độ native đã có sẵn và guard tên riêng. Các suite khác hiện
  không tự nhận cờ SQL; phải phát triển adapter kiểm thử khi đã được phép, không
  báo kết quả RAM như kết quả native. `StudentAccounts.Checks --read-only` vẫn kết
  nối DB, không nằm trong lệnh offline mặc định.

## Ma trận cần chạy bằng dữ liệu tổng hợp

| Phần | Kịch bản | Bằng chứng cần lưu |
| --- | --- | --- |
| Mapping 30 bảng | PK/FK, composite cùng đợt, CHECK, unique/filtered indexes, nullability, max length, date/datetime2/decimal | Đối chiếu sys.columns/keys/indexes và DbContext, không xuất dữ liệu người dùng |
| Academic fields | decimal biên0..4, tín chỉ không âm, cấu hình thiếu/malformed/override | Chặn chính xác và không UPDATE hồ sơ để vượt điều kiện |
| Hai Admin | Cùng mở đợt, duyệt tin, đổi phân công, công bố/thu hồi từ hai connection | Một kết quả hợp lệ, request stale409; AuditLogs không có thành công giả |
| Ứng tuyển/quota | Cùng Student/đợt, hai ứng viên giành slot cuối; xác nhận và rút đồng thời | Không quá quota, không hai placement/đợt, đơn thua được giải thích |
| Nhóm/ghép | Nhận lời mời/rời/chuyển đại diện và ghép tự động đồng thời | Một đại diện, cùng đợt, không vượt quota; determinism đúng thuật toán hiện hành |
| Điểm | Lưu phiếu trùng, cá nhân/nhóm cùng người chấm; publish/revoke đồng thời | Công thức/rounding đúng, thiếu thành phần bị chặn, biên nhận source chính xác |
| Rollback và realtime | Cố tình fail SaveChanges/Commit, deadlock victim, retry cùng version | Không thông báo thành công trước commit, không mất khóa nghiệp vụ, không audit giả |
| File/database | Ghi file rồi DB lỗi; commit có thể đã thành công nhưng acknowledgement lỗi | Không xóa file đang được tham chiếu; orphan được ghi nhận/dọn có kiểm soát |
| Nhắc hạn | 7/3/1 ngày, restart hai worker, đổi deadline trong kịch bản đã được duyệt | Một event/người/đối tượng/hạn; người nhận còn quyền tại thời điểm tạo |
| Hiệu năng | Query plan, truy vấn danh sách/phân trang/export/readiness và vòng tranh chấp | Số bản ghi tổng hợp, thời gian/SQL plan; đề xuất index riêng, không tự ALTER |
| Backup/restore | Dữ liệu tổng hợp và tệp có hash, keys, khôi phục sang máy/DB thử khác | Đọc đủ tệp tham chiếu, quyền đúng, không mất publication/audit; đo RPO/RTO |

Phân biệt phiên bản stale ở ứng dụng với rowversion native. Khóa Admin hiện dùng
để serialize nhiều thao tác có thể là nút thắt cần đo; không tự bỏ khóa để làm benchmark.
SQL log chỉ giữ tên test, số đếm và kết luận, không ghi secrets/fixture passwords.

## Kết thúc môi trường thử

Thu hồi secret và quyền tạm theo quyết định chủ dự án, giữ báo cáo tổng hợp; không
tự DROP database hoặc xóa backup. Khi chưa đủ bằng chứng native, mọi mục trên vẫn
chờ kiểm chứng, không đánh dấu nghiệm thu hay triển khai.

## Giai đoạn 3 — chưa được chạy

Theo [thiết kế cuối cùng](stage3-design.md), kiểm SQL DRAFT bổ sung trên database
thử đã được cấp phép riêng, không main. Xác nhận 5 bảng/1 cột nullable, mọi
candidate key/FK/XOR/unique, bất biến program/scope/batch/enrollment và cập nhật
Classes/Majors/Rounds không phá mapping. 10 bảng có trigger cần kiểm EF OUTPUT
với cấu hình tương thích, ID/rowversion refresh và stale conflict. Thử đa dòng
và hai connection khi tạo scope đồng thời đổi khoa/ngành; không dựa kiểm đơn dòng.

Kiểm confirm transaction/audit chỉ sau tích hợp service thực: cả lô thành công
hoặc rollback, replay/source trùng, hai Admin, GPA/mapping đổi sau preview, thấp
GPA vẫn giữ trong danh sách nhưng không tham gia. Không có confirm endpoint hoặc
adapter DB thật để tuyên bố các ca này đã đạt ở lượt hiện tại. Kết quả RAM/cache
và kiểm text không thay thế những ca native này.
