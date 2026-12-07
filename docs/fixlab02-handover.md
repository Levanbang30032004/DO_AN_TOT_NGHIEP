# Bàn giao kỹ thuật FIXLAB-02 — 05/12/2026

**Cập nhật phương pháp 06/12/2026:** chủ dự án thống nhất giữ tham lam
GPA-01, không bắt buộc zíc zắc. Xem [đặc tả thuật toán](fixlab02-gpa01.md)
và [báo cáo hoàn thiện R2](fixlab02-acceptance-review-20261206.md).
Nội dung dưới là biên nhận triển khai ban đầu; chưa nghiệm thu chính thức,
không thay kết quả kiểm R2. FIXLAB-03 tiếp tục tạm dừng.

Đã triển khai từ commit `26edf1e` theo kế hoạch chủ dự án xác nhận.
Chủ dự án trực tiếp nghiệm thu; kết quả kiểm dưới đây là kiểm kỹ thuật.

## Hành vi đã triển khai

Admin mở `/Admin/Supervision`, chọn học phần/đợt, xem thống kê chính thức,
nhập căn cứ/lý do và tạo phương án tự động. Xem trước không ghi phân công.
GPA-01 dùng danh sách CourseEnrollments đã tiếp nhận của đúng đợt; phân
công chính thức là đầu vào cố định, không bị Auto thay thế kể cả gửi cờ
ReplaceExisting. Sinh viên chưa đủ điều kiện/thiếu GPA/thiếu quota có lý do.

Thứ tự quyết định có thể tái lập:

1. Sắp sinh viên chưa phân công theo GPA giảm dần, mã sinh viên ordinal và ID.
2. Chỉ xét Lecturer hoạt động/cùng khoa có RoundLecturerQuotas còn chỗ.
3. Chọn mức tải thấp nhất trong các GV còn chỗ; tải bao gồm phân công cũ.
4. Trong cùng mức tải, ưu tiên số từ khóa kỹ năng/chuyên môn trùng nhau.
5. Giảm mức tăng độ phân tán GPA quanh GPA trung bình đầu vào hợp lệ; GPA
   chính thức đã có được tính, GPA thiếu không quy thành 0.
6. Khi vẫn bằng nhau, chọn theo mã giảng viên ordinal rồi ID; không dùng ngẫu nhiên.

Mục tiêu GPA là tổng bình phương độ lệch trung bình có trọng số số GPA đã
biết. Tính bằng decimal, chỉ định dạng hai chữ số khi hiển thị. Đây là tham
lam theo thứ tự ưu tiên; không cam kết tối ưu toàn cục hoặc chuyên môn khớp
tuyệt đối. Nếu không có dữ liệu chuyên môn trùng, lời giải thích nói rõ;
không giả tạo năng lực/chuyên môn hay nới học vụ để phân công đủ.

Index và Review có biểu đồ GPA 0–4, định mức/tải/chỗ còn, trung bình/min/max,
các khoảng GPA minh họa và danh sách từng GV. Thống kê lấy toàn đợt, độc lập
lọc/phân trang bảng sinh viên. Review phân biệt chính thức giữ nguyên với
bổ sung dự kiến; có hạn 15 phút và hộp thoại xác nhận. Xác nhận vẫn kiểm
fingerprint/rowversion/học vụ trong transaction Serializable và applock hiện
có. Kỹ năng sinh viên được đưa thêm vào fingerprint; quota đổi rồi trả lại
cũng làm preview cũ hết hiệu lực. Excel có GPA kiểu số, sheet tải/GPA toàn đợt.

Chưa có gửi phương án, phản hồi nhiều phiên bản hay kho nghiệp vụ mới trong
AuditLogs. Preview tiếp tục là cache có hạn và thuộc Admin tạo nó. Không đổi
schema, entity, DbContext, trigger, fingerprint schema, dependency hoặc vai trò.

## File mã nguồn

- [SupervisionBalancer](../Areas/Admin/Services/SupervisionBalancer.cs): chính sách,
  giải thích và tổng hợp GPA/tải; không truy cập database.
- [SupervisionService](../Areas/Admin/Services/SupervisionService.cs): nối Auto vào
  danh sách chính thức, giữ guard xác nhận và xuất Excel.
- [SupervisionPreviewStore](../Areas/Admin/Services/SupervisionPreviewStore.cs):
  tính cả roster giữ nguyên và thống kê GV vào ngân sách cache, không chỉ các
  dòng mới; giữ thời hạn và quyền sở hữu preview.
- [SupervisionModels](../Areas/Admin/ViewModels/SupervisionModels.cs): số liệu, roster,
  GPA và giải thích cho màn hình chính thức/preview.
- [Index](../Areas/Admin/Views/Supervision/Index.cshtml),
  [Review](../Areas/Admin/Views/Supervision/Review.cshtml),
  [_Balance](../Areas/Admin/Views/Supervision/_Balance.cshtml),
  [CSS](../wwwroot/css/supervision.css), [JS](../wwwroot/js/supervision.js).
- [FixlabChecks](../tests/Gv03.Checks/FixlabChecks.cs),
  [FixlabShared](../tests/Gv03.Checks/FixlabShared.cs),
  [browser runner](../tests/Gv03.Checks/fixlab-browser.cjs),
  [CLI routing](../tests/Gv03.Checks/Program.cs).

## Kết quả đã chạy

| Kiểm tra | Kết quả thực tế |
| --- | --- |
| Build riêng web + Gv03.Checks, artifacts chung, no restore, 1 worker | 0 lỗi, 0 cảnh báo |
| Thuật toán trong bộ nhớ | 13/13; 100 SV/12 GV, tải 8–9, chênh GPA trung bình 0,1414 với dải mẫu 2–4; tái lập khi đảo thứ tự đầu vào; quota khác nhau/thiếu chỗ/GPA thiếu/chuyên môn/phân công cũ |
| SQL tổng hợp có phạm vi | 10/10; đúng scope, Auto không thay phân công cũ, preview không ghi; quyền, hết hạn, quota thay đổi/đổi về giá trị cũ |
| Chrome thật | 29/29; 1440/768/390/320 px, biểu đồ/roster/lọc/trống/Excel; preview → hủy xác nhận → xác nhận; stale/replay/CSRF/anonymous; không lỗi JS hoặc tài nguyên tĩnh |
| Main trước/sau | SELECT-only interceptor, verifier đạt; cả 41 bảng có hash dữ liệu giữ nguyên; 318 phân công (158 School + 160 Auto), ba chưa phân công, khóa luận #2 Draft |
| Kết thúc host | Đối chiếu PID1852, command line và cổng53625; dừng qua stdin, exit 0, cổng đã trả lại |

Sau lượt Chrome, đã bổ sung ngân sách cache cho roster giữ nguyên; bản cuối
được build lại 0 lỗi/0 cảnh báo, kiểm lại SQL 10/10 và đối chiếu main chỉ đọc.
`native-initial.json` giữ kết quả lúc có một phân công cố định; `native.json`
ghi lượt kiểm cuối khi fixture đã có đủ 100 phân công, không reset dữ liệu.
`source-hashes.json` ghi hash mã nguồn và DLL của bản backend đã kiểm cuối.

Kiểm SQL/Chrome tái sử dụng 103 hồ sơ tổng hợp và 12 giảng viên đã có trong
`DO_AN_STAGE1_TEST_STAGE3_20261128`, thêm đúng một đợt kiểm #209 có scope/quota/
danh sách qua service hiện hành. Không tạo tài khoản hoặc sửa GPA/chương trình
của hồ sơ. Một phân công tổng hợp được giữ cố định; UI chốt 99 người mới, tổng
100 và còn ba thiếu GPA. Đợt/fixture được giữ để đối chiếu, không reset để chạy
lại. 22 GV hoạt động của khoa vẫn được hiển thị; 12 người có quota được phân
công, những người chưa có quota không được dùng. Dữ liệu cũ ngoài phạm vi tác
vụ được kiểm hash, không ghi đè hoặc xóa. Không ghi dữ liệu kiểm thử lên main.

Bằng chứng cục bộ (không đưa vào Git): `.qa/test-results/fixlab02` tại Git root,
gồm `algorithm.json`, `native.json`, `chrome.json`, `main-before.json`, hai
`main-*-receipt.json`, `fixture.json`, manifest/đối chiếu dừng host, Excel tổng
hợp và sáu ảnh. Các tệp lỗi Chrome trước lượt đạt được giữ làm lịch sử; kết
quả cuối là `chrome.json` có Failed=0. Lượt đầu gặp timeout đăng nhập; sau
khi RAM đủ và ghi nhận HTTP, đăng nhập thật và luồng kiểm đều đạt. Một assertion
nhận diện nhãn đã được sửa để tính cả chữ hoa do CSS; không bỏ kiểm preview.

Ảnh tiêu biểu: `admin-desktop.png`, `admin-mobile.png`, `preview-desktop.png`,
`preview-mobile.png`, `gpa-chart-preview.png`; ảnh biểu đồ chính thức trước
xác nhận là `gpa-chart-desktop.png`. Đã xem ảnh thực tế để kiểm bố cục.

Các lệnh đã dùng từ Git root, qua guard RAM/dung lượng của dự án:

```powershell
dotnet build tests/Gv03.Checks/Gv03.Checks.csproj --artifacts-path artifacts --no-restore -m:1 -p:UseSharedCompilation=false -v:minimal
dotnet artifacts/bin/Gv03.Checks/debug/Gv03.Checks.dll --fixlab-unit
dotnet artifacts/bin/Gv03.Checks/debug/Gv03.Checks.dll --fixlab-main-read-only before
dotnet artifacts/bin/Gv03.Checks/debug/Gv03.Checks.dll --fixlab-shared --allow-test-database-writes
node tests/Gv03.Checks/fixlab-browser.cjs
dotnet artifacts/bin/Gv03.Checks/debug/Gv03.Checks.dll --fixlab-main-read-only after
```

Không tự chạy lại ca ghi chỉ để tái tạo ảnh: fixture #209 đã có 100 phân công.
Runner tái sử dụng trạng thái đã hoàn tất, không xóa/phân công lại. Guard đọc
trước từng build/test: RAM ≥1,2 GiB; mỗi ổ ≥20 GiB cộng dự trù 1 GiB; workstation
GC và build tuần tự. C/F đầu 103,13/44,16 GiB, cuối 97,58/44,16 GiB; RAM cuối 1,70 GiB. Có chờ khi RAM xuống 1,18 GiB, không hạ guard/đóng ứng dụng người
dùng hoặc đổi SQL Server. Output web/Gv03.Checks hiện dùng giữ tại artifacts;
không tạo bộ output theo ngày hay xóa log/fixture/dữ liệu/keys.

## Nghiệm thu trực tiếp

Chủ dự án tự chạy website từ source hiện tại, đăng nhập Admin rồi mở:
http://localhost:5107/Admin/Supervision?module=Internship&roundId=5

Màn hình này phải hiển thị 321 đăng ký, 318 chính thức và ba chưa phân công.
Tạo preview tự động trên main chỉ đưa ba trường hợp GPA thiếu vào danh sách
cần xử lý; 318 phân công cũ giữ nguyên, không có dòng mới để xác nhận. Mẫu
100/12 đã được kiểm trong môi trường tổng hợp và có ảnh/biên nhận ở trên.
Không tự tăng quota, sửa GPA hoặc bỏ phân công main để làm lại ví dụ này.

Khóa luận #2 tiếp tục Draft, không tự mở để thử phân công. Host tác vụ đã
dừng theo quy tắc bàn giao; không mở lại demo5117, không để host nền.
Hai README và bản đồ source đã cập nhật; không stage/commit/push.
