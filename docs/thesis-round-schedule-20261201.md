# Điều chỉnh thời gian và giao diện quản lý đợt — 01/12/2026

Chủ dự án yêu cầu làm lại trang đợt khóa luận/trang kiểm tra sẵn sàng và bổ
sung sửa thời gian khi kế hoạch thay đổi đột xuất. Đã triển khai trong mã,
build và kiểm có phạm vi; chủ dự án chọn **tự khởi động lại website5107**.
Chưa thay lịch nào trên database chính.

## Sử dụng

Vào `/Admin/ThesisRounds`, chọn **Điều chỉnh thời gian** ở đợt chưa đóng.
Biểu mẫu `/Admin/ThesisRounds/AdjustSchedule/{id}` hiển thị lịch hiện tại và
cho nhập hạn đề xuất, bắt đầu/kết thúc đăng ký, ngày bảo vệ. Cần lý do/căn cứ
và tích xác nhận trước khi lưu. Trường ngày giờ dùng giờ Việt Nam, lưu UTC;
ngày bảo vệ tiếp tục là ngày theo lịch Việt Nam.

Lịch đề xuất không sau bắt đầu đăng ký; kết thúc đăng ký phải muộn hơn bắt
đầu; ngày bảo vệ phải sau ngày kết thúc đăng ký. Đợt đã mở phải giữ ngày bảo
vệ hợp lệ. Không lưu nếu không thay đổi, thiếu căn cứ, thiếu xác nhận hoặc
biểu mẫu đã cũ. Đợt đã đóng không được điều chỉnh/mở lại.

Đổi lịch giữ nguyên trạng thái, tên/khoa/sĩ số của đợt. Có thể gia hạn/rút
ngắn khoảng đăng ký hợp lệ; sau khi đổi, thời gian mới được dùng cho các
kiểm tra tiếp theo. Không tự chuyển bước. Lịch bảo vệ từng nhóm và hạn báo
cáo được quản lý riêng, không tự dịch theo lịch đợt. Không thay đăng ký,
nhóm, thẩm định, chính sách, phiếu hoặc kết quả đã có.

Với ảnh chủ dự án gửi: đợt đang mở đăng ký tới **10/12/2026 12:00**, nên ở
ngày 01/12/2026 server chặn chuyển thực hiện là đúng. Admin có thể điều chỉnh
lịch khi có căn cứ thực tế; không cần sửa dữ liệu trực tiếp bằng SQL hoặc bỏ
điều kiện server để chuyển bước.

## Bảo vệ và giao diện

- Controller và service đều kiểm Admin thực tế. POST có anti-forgery; chỉ bind
  các trường lịch, lý do, xác nhận và phiên bản, không dùng identity/status do
  client gửi để sửa đợt.
- `AdjustScheduleAsync` dùng transaction Serializable và khóa đợt như các
  thao tác hiện hành. Kiểm lại version gồm các trường đợt và revision AuditLogs.
  Bản ghi `Thesis.RoundScheduleAdjusted` append-only lưu người/thời điểm,
  lý do, múi giờ, toàn bộ lịch trước và sau. Ghi lịch/nhật ký cùng giao dịch;
  lỗi audit phải rollback. Lịch cũ và token chuyển bước cũ không được tái sử dụng.
- Trang danh sách tách thông tin đợt, các mốc lịch, trạng thái và tác vụ; hiển
  thị điều kiện thời gian trước khi nhấn nút. `ThesisRoundTransition` chỉ là
  hướng dẫn trình bày; `SetStatusAsync` vẫn kiểm đầy đủ server trong transaction.
- Trang sẵn sàng có giai đoạn, lịch, bước tiếp theo, bốn chỉ số chính; GPA và
  nguồn danh sách mở xem chi tiết. Đợt đã mở không còn dùng cảnh báo “không thể
  mở bản nháp” làm kết luận cho bước tiếp theo; thông tin này vẫn có để đối chiếu.
- CSS có phạm vi, giữ navy/mint và MVC/Gentelella. Mobile danh sách đợt thành
  thẻ, bảng học vụ cuộn nội bộ, giữ đủ dữ liệu và lọc/phân trang.

Không đổi schema, DbContext, dependency, cấu hình SQL, tài khoản, thư mục
nghiệp vụ hoặc keys. Không cần MainApply/migration. Chức năng điều chỉnh này
chỉ dành cho **đợt khóa luận**, chưa mở rộng sang đợt thực tập.

## File liên quan

- [ThesisRoundService](../Features/Thesis/Services/ThesisRoundService.cs),
  [view model](../Features/Thesis/ViewModels/ThesisRoundViewModels.cs),
  [controller](../Areas/Admin/Controllers/ThesisRoundsController.cs).
- [Danh sách đợt](../Areas/Admin/Views/ThesisRounds/Index.cshtml),
  [điều chỉnh thời gian](../Areas/Admin/Views/ThesisRounds/AdjustSchedule.cshtml),
  [CSS đợt](../wwwroot/css/thesis-rounds.css).
- [Trang sẵn sàng](../Areas/Admin/Views/RoundReadiness/Index.cshtml),
  [service sẵn sàng](../Areas/Admin/Services/RoundReadinessService.cs),
  [view model sẵn sàng](../Areas/Admin/ViewModels/RoundReadinessViewModel.cs),
  [CSS sẵn sàng](../wwwroot/css/round-readiness.css).
- [Runner](../tests/ThesisRounds.Checks/Program.cs),
  [kiểm điều chỉnh lịch](../tests/ThesisRounds.Checks/ScheduleAdjustments.cs).
- Hai AGENTS và [business-rules](business-rules.md) cập nhật yêu cầu mới,
  hai README ghi riêng kết quả/trạng thái. Giữ các sửa đổi trước của chủ dự án.

## Kiểm tra thực tế

- Build web, ThesisRounds.Checks và host Gv08.Checks bằng artifacts dùng chung:
  **0 warning/error**. Không chạy native GV-08 hoặc toàn bộ 456 hồi quy.
- **134 kiểm tra đạt, 0 lỗi, 0 bỏ qua** trong `ThesisRounds.Checks`: luồng
  tạo/sửa bản nháp/chuyển bước liên quan, biên thời gian UTC+7, quyền bốn vai
  trò; chức năng mới kiểm gia hạn/rút ngắn, dữ liệu không đổi khi từ chối,
  trường ngoài phạm vi không bị sửa, audit trước/sau, token cũ, audit rollback
  và đợt đã đóng. Chạy SQLite RAM/TestServer, không dùng main hoặc reset SQL fixture.
- Runner cũ kế thừa `Stage3:Enabled` từ Development nên lần đầu không khởi
  động được với cấu hình `Data Source=:memory:`. Đã cấu hình tường minh chỉ
  runner RAM không bật Stage3, vẫn kiểm provider SQLite trước seed. Không
  nới/tắt verifier của ứng dụng/SQL. Một assertion nhãn empty state cũ cũng
  được cập nhật theo giao diện mới. Kết quả cuối 134/0/0 nêu trên.
- Chrome dùng `Gv08.Checks --browser` trên **DB tổng hợp hiện có**, không tạo
  hoặc reset DB. Bốn trang chính và hai trạng thái bổ sung, mỗi trang desktop
  1440×1000/mobile390×844: **6 trang, 12 ảnh**, HTTP200, không lỗiJS, không tràn
  ngang toàn trang. Đã kiểm Reason/Confirm và focus trên form, không gửi POST
  nghiệp vụ. Host thử dừng, cổng đóng sau mỗi lượt.
- Kiểm giao diện trên SQL là GET/đọc; chưa thực hiện cập nhật lịch bằng native
  SQL. Thao tác ghi/rollback mới được kiểm trong SQLite RAM, không suy rộng
  thành bằng chứng đã thử ghi trên main.
- `git diff --check` và kiểm cú pháp runner JavaScript đạt; các ảnh tồn tại,
  đã xem ảnh giao diện chính, có kết quả JSON/log để đối chiếu.

Log .NET: `.qa/test-results/round-schedule-20261201` tại Git root; giữ
`checks-startup-attempt.log`, `checks-label-attempt.log` làm lịch sử và
`checks.log` là kết quả cuối. Chrome/script/12 PNG ở workspace
`.qa/round-schedule-20261201`, gồm `browser.json`, `browser-extra.json` và log.
Ảnh là giao diện thật với dữ liệu tổng hợp; không chỉnh ảnh hoặc đưa dữ liệu
người dùng thật ra dịch vụ ngoài.

## Tài nguyên và nạp bản mới

Trước tác vụ: RAM1,25GiB, C/F89,08/47,37GiB. Có lúc RAM1,03GiB nên guard
chặn trước build; sau khi chủ dự án giải phóng đạt1,69–1,80GiB mới build/kiểm.
Cuối lượt: RAM1,74GiB, C/F88,96/46,91GiB. Giữ bộ output runner liên quan mới
trong `artifacts`, không tạo bộ artifacts khác; 12 ảnh khoảng3,03MiB ở `.qa`.
Không đổi SQL Server hoặc đóng ứng dụng người dùng.

Chủ dự án chọn tự khởi động lại web. Phiên5107 PID18980/binary `bin/Debug`
vẫn được giữ nguyên khi bàn giao; bản mới đã build ở artifacts. Sau khi dừng
phiên cũ, chạy từ Git root bằng PowerShell:

```powershell
Set-Location 'F:\DO_AN_TOT_NGHIEP\source\DoAnTotNghiep'
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet .\artifacts\bin\DoAnTotNghiep\debug\DoAnTotNghiep.dll --urls http://localhost:5107
```

Lệnh này dùng cấu hình Development hiện có tại project; không chép cấu hình
hoặc tạo dữ liệu. Không chạy `--create-admin`, reset/seed hoặc MainApply.
Website mới trên5107 chưa được xác minh trong lượt này vì chủ dự án tự khởi
động lại. Không stage/commit/push; chưa tự đánh dấu nghiệm thu.
