# FIXLAB-03: bàn giao phần điều chuyển preview — 05/12/2026

Đã triển khai phần độc lập không cần đổi cấu trúc database. Gửi phương án và
phản hồi nhiều phiên bản chưa triển khai; xem [đối chiếu và quyết định còn
thiếu](fixlab03-storage-review.md). Không tự đánh dấu hoàn tất FIXLAB-03.

## Hành vi mới

Admin tạo Auto preview rồi chọn lại GV hoặc để lại chưa phân công theo từng
dòng đủ điều kiện; nhập lý do và lưu kiểm tra. Thao tác này chỉ thay preview
tạm, không sửa CourseEnrollments. Biểu đồ/roster cập nhật sau khi lưu đạt.
Lựa chọn chưa lưu làm nút chốt tạm vô hiệu và có thông báo rõ ràng. Không có
điều khiển điều chuyển ở dòng thiếu GPA hoặc phân công chính thức đã giữ lại.

Service kiểm lại toàn bộ phương án cùng lúc, nên có thể đổi chéo hai GV đã
hết chỗ. Nếu tổng tải vượt quota, cả yêu cầu bị từ chối và preview đã lưu
giữ nguyên; không tự bỏ bớt SV để làm yêu cầu đạt. Có lý do tối đa 500 ký tự.

Điều chỉnh và chốt dùng cùng khóa SQL/transaction Serializable hiện có.
Sau lấy khóa phải đọc lại token: hai yêu cầu điều chỉnh đồng thời chỉ một
yêu cầu thay được preview nguồn. Thành công tạo token mới và bỏ token cũ,
giữ hạn gốc 15 phút; lỗi commit khôi phục cache nguồn nếu còn hạn. Không
biến cache thành nơi lưu trữ bền vững hoặc tạo bảng/tệp nghiệp vụ mới.

Khi chốt, dòng khác gợi ý ban đầu được ghi AssignmentSource=Manual; dòng
giữ/khôi phục gợi ý là Auto. Audit xác nhận hiện hành ghi cùng nguồn; không
thêm namespace lưu workflow trong AuditLogs. Giữ toàn bộ phân công cũ.
Fingerprint thêm mã SV và nguồn đối chiếu PDF để gắn đủ đầu vào liên quan.

## Mã nguồn

- [Service điều chỉnh](../Areas/Admin/Services/SupervisionService.Adjustments.cs),
  [service hiện có](../Areas/Admin/Services/SupervisionService.cs).
- [Controller](../Areas/Admin/Controllers/SupervisionController.cs),
  [view model](../Areas/Admin/ViewModels/SupervisionModels.cs),
  [Review](../Areas/Admin/Views/Supervision/Review.cshtml),
  [JS](../wwwroot/js/supervision.js), [CSS](../wwwroot/css/supervision.css).
- Kiểm có phạm vi: [FixlabAdjustments](../tests/Gv03.Checks/FixlabAdjustments.cs),
  [fixture tổng hợp](../tests/Gv03.Checks/FixlabShared.cs),
  [main chỉ đọc](../tests/Gv03.Checks/FixlabChecks.cs),
  [CLI](../tests/Gv03.Checks/Program.cs),
  [Chrome](../tests/Gv03.Checks/fixlab-browser.cjs).

## Kết quả kiểm thực tế

Build riêng web/Gv03.Checks đạt 0 lỗi/0 cảnh báo. SQL tổng hợp đạt **32/32**:
scope, quyền, không ghi khi preview/điều chỉnh, dòng chính thức/GPA thiếu,
quota thiếu/vượt/đổi rồi trả lại, reason/duplicate, token/expiry, đổi chéo ở
quota đầy và hai điều chỉnh đồng thời. Không chạy lại toàn bộ bộ hồi quy.

Tái sử dụng 15 hồ sơ tổng hợp, 2 GV và chương trình đã duyệt trong DB tổng
hợp dùng chung; thêm một đợt kiểm #210 qua service hiện hành. Một phân công
cố định giữ lại, 11 người còn lại được chốt bằng UI; cuối có 2 Manual và
10 Auto, ba thiếu GPA chưa phân công. Không tạo tài khoản/DB hoặc reset
fixture, không đổi GPA/mapping/quota của đợt khác. Hash dữ liệu cũ ngoài
phạm vi tác vụ được đối chiếu sau mỗi lượt.

Chrome thật đã thực hiện tạo preview, chọn lại GV, nhập lý do, lưu qua POST,
đổi token, chặn giả mạo SV chính thức/vượt quota/CSRF, xem 1440/768/390/320 px,
chốt và đối chiếu đúng nguồn Manual/Auto. Lượt này đi qua 43 kiểm tra đạt
trước khi ca tổng hợp JS/tài nguyên báo chưa đạt. Có một lỗi kiểm thông báo
HTML-encode đã sửa cách đọc phần chữ hiển thị; không bỏ assertion HTTP422.

Sau khi dữ liệu đã chốt, giữ fixture nguyên trạng để kiểm lại. Lượt cuối
**30/30** gồm đọc/xem/xuất/quyền/nguồn của trạng thái đã hoàn tất và 5 ca
client dùng HTML Review thật đã ghi; các submit ghi trong ca client bị chặn.
Ca client kiểm thay đổi chưa lưu/hoàn tác/lý do/trạng thái submit và parser,
không thay thế bằng một lần chốt mới. `browser-errors.json` cuối là `[]`.
Lỗi JS/tài nguyên ở lượt trước không tái lập trong lượt cuối; chưa khẳng
định đã tìm được nguyên nhân. Có lượt đăng nhập quay về Login sau HTTP302;
đã thêm logger chỉ trong test để ghi mã SQL, không sửa auth, timeout hoặc
ghi SQL/params/credential. Không gộp số ca của các lượt thành một lượt đạt.

Main kiểm trước/sau bằng interceptor SELECT-only: schema verifier đạt,
hash cả **41 bảng** (40 nghiệp vụ + sysdiagrams) giữ nguyên; thực tập #5 vẫn
318 phân công (158 School + 160 Auto), ba GPA thiếu chưa phân công và khóa
luận #2 Draft. Không có ghi main hoặc thay đổi schema/entity/DbContext.

Bằng chứng ngoài Git tại `.qa/test-results/fixlab03`: native/chrome JSON,
hai biên nhận main và hash baseline, HTML lỗi kiểm quota, ảnh, fixture,
manifest host và lịch sử lỗi. Ảnh điều chỉnh thật được giữ ở
`adjust-desktop.png`, `adjust-mobile.png`, `adjusted-roster.png`; các ảnh
preview tổng quát có thể là trạng thái đã chốt ở lượt kiểm lại. Không dùng
ảnh client replay để khẳng định chốt SQL.

C/F đầu 97,36/44,16 GiB, sau kiểm 97,35/44,16 GiB; RAM sau kiểm 1,45 GiB.
Một lượt Chrome bị chặn trước khi chạy vì RAM 1,17 GiB, giữ guard 1,2 GiB.
RAM đo trong lượt khác có lúc 0,97 GiB; không tự đóng ứng dụng người dùng,
đổi SQL Server hoặc hạ guard. Dùng artifacts chung, build một worker và
workstation GC. Giữ output hiện dùng, logs, ảnh và toàn bộ checkpoint cũ.

Các lệnh có phạm vi, từ Git root và sau guard tài nguyên:

```powershell
dotnet build tests/Gv03.Checks/Gv03.Checks.csproj --artifacts-path artifacts --no-restore -m:1 -p:UseSharedCompilation=false -v:minimal
dotnet artifacts/bin/Gv03.Checks/debug/Gv03.Checks.dll --fixlab03-main-read-only before
dotnet artifacts/bin/Gv03.Checks/debug/Gv03.Checks.dll --fixlab03-shared --allow-test-database-writes
node tests/Gv03.Checks/fixlab-browser.cjs --adjustments
dotnet artifacts/bin/Gv03.Checks/debug/Gv03.Checks.dll --fixlab03-main-read-only after
```

Không tự chạy lại để tạo thêm lượt chốt: fixture đã hoàn tất, runner tái
sử dụng dữ liệu và phân biệt ca client. Phần phản hồi bền vững còn chờ chủ
dự án chọn phạm vi, không suy diễn lời “tiếp” thành phê duyệt kho lưu mới.

## Nghiệm thu

Admin tự chạy website từ source rồi mở:
http://localhost:5107/Admin/Supervision?module=Internship&roundId=5

Đợt main có 318 người đã phân công và ba thiếu GPA, nên không có SV hợp lệ
mới để điều chuyển. Không bỏ phân công hoặc sửa GPA để thử. Luồng điều
chuyển được kiểm trên đợt tổng hợp #210 và các ảnh ở trên. Website không
hiển thị phản hồi GV đã nhận hoặc đồng ý khi chưa có chức năng đó.

Các host Chrome do tác vụ mở đã đối chiếu PID/command line/cổng rồi dừng,
cổng được trả lại theo manifest; không để host nền hoặc mở lại5117.
Hai README/bản đồ source được cập nhật, giữ thay đổi FIXLAB-02 chưa commit;
không tự stage/commit/push hoặc đánh dấu nghiệm thu thay chủ dự án.
