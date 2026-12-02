# Hoàn thiện giao diện Nguyện vọng đề tài — 01/12/2026

**Cập nhật tiếp theo cùng ngày:** đã hoàn tất kiểm Chrome form đại diện,
thành viên,720px và CSSmobile còn chờ ở cuối tài liệu này; đồng thời sửa lỗi
đánh giá khi chưa chọn đợt. Xem [kết quả15kiểm và12ảnh mới](thesis-round-scope-fix-20261201.md).
Các trạng thái chờRAM bên dưới được giữ để tra cứu lịch sử lượt trước.

Theo ảnh phản hồi của chủ dự án, đã thay cách dàn nội dung thành cột chữ dài
bằng bố cục có thứ bậc. Giữ navy/mint, Gentelella/Bootstrap 3 và các thành phần
đang có; không thêm thư viện hoặc tài nguyên từ dịch vụ ngoài.

## Thay đổi

- Header chức năng ngắn, thanh thông tin nhóm/đợt và trạng thái riêng.
- Ba thẻ học vụ: GPA, danh sách học phần, khóa/chương trình. GPA đạt không
  được trình bày như đã đủ toàn bộ điều kiện đăng ký; kết luận tiếp tục lấy
  `CourseEligibilityAssessment` và giữ nguyên nguyên nhân từ server.
- Khu chọn ba nguyện vọng có số thứ tự, nhãn bắt buộc/tùy chọn, gợi ý ưu tiên;
  khu bên cạnh trình bày nguyện vọng đã lưu và trạng thái từng nguyện vọng.
- Khi không được phép lưu, không render form đăng ký; hiển thị nguyên nhân,
  hướng dẫn đối chiếu và liên kết quay lại. Chỉ đại diện được thao tác theo
  `Model.CanSave`; danh sách đề tài đã duyệt do service trả về vẫn xem tham khảo
  trong phần mở rộng. Không tự mở quyền, chốt đề tài hoặc xác nhận học vụ.
- Quy định chi tiết thu gọn, giữ đủ thông tin về học vụ của tất cả thành viên.
  Phần học vụ dùng chung cũng áp dụng ở trang `/Student/Thesis`.
- Responsive một cột cho nội dung chính, focus rõ, nút/input tối thiểu44px,
  trạng thái có cả chữ/icon. CSS chỉ tác động lớp của trang và partial mới.

File: [Preferences](../Features/Thesis/Views/ThesisWorkflow/Preferences.cshtml),
[_Academic](../Features/Thesis/Views/ThesisWorkflow/_Academic.cshtml),
[Index](../Features/Thesis/Views/ThesisWorkflow/Index.cshtml),
[CSS](../wwwroot/css/thesis-preferences.css).

Không sửa controller/service/view model, route, quyền, ModelState, tên field,
Version, anti-forgery, công thức hay điều kiện học vụ. POST đăng ký vẫn dùng
action và ba tên trường hiện hành. Không sửa DbContext, schema hoặc dữ liệu main.

## Kiểm tra thực tế

- Build web và Gv08.Checks đạt0warning/error; build ThesisWorkflow.Checks
  và Stage1.Checks phụ thuộc đạt0warning/error. Không chạy các suite console
  hoặc 456 hồi quy; không viết thêm test cho thay đổi view/CSS này.
- Chrome dùng `Gv08.Checks --browser` và fixture hiện có trên DB tổng hợp:
  **6 cặp vai trò/trang, 12 ảnh** ở1440×1000 và390×844. Các trang gồm
  Student/Thesis, Student/Thesis/Preferences/3, Admin, Admin/Reports,
  Admin/ThesisWorkflow/Preferences/3, Lecturer/Thesis/Preferences/3.
- HTTP200, không lỗiJS hoặc document tràn ngang. Kiểm ba thẻ học vụ,
  phần mở rộng đề tài, giao diện nguyện vọng bị khóa đúng trạng thái, không
  có form không được phép. Không gửi POST nghiệp vụ, reset fixture hoặc tạoDB.
- Đã xem ảnh desktop/mobile của trang sinh viên. Nhãn nguồn dữ liệu mới ở
  Tổng quan/báo cáo từ lượt trước cũng đã được build và kiểm hiển thị đạt.
  Không còn trạng thái “nhãn chưa build” của mục operational-data ở README cũ.
- Lượt Chrome đầu bị timeout khi chờ `networkidle` trên kết nối nền. Đã đổi
  chờ `load` và kiểm nội dung cụ thể; lượt sau đạt6/6, giữ checkpoint/log cũ.
  Host thử đã dừng và xác nhận cổng đóng; không can thiệp website5107.
- Kiểm tĩnh action/fields/version/CSRF/CanSave, cú pháp JS, cân bằng CSS và
  `git diff --check` đạt. Chưa gửi form đăng ký hoặc thay đổi nguyện vọng.

## Phần còn chờ tài nguyên

Đã build runner hiện có để kiểm riêng form của đại diện và trạng thái thành
viên trên SQLite RAM, nhưng chưa mở host/Chrome vì RAM0,74–1,11GiB, dưới
guard1,2GiB. **Chưa xác minh Chrome nhánh được sửa, nhánh thành viên và bố cục
720px**; không coi build thành bằng chứng runtime cho các nhánh này.

Sau khi xem ảnh, đã tinh chỉnh thêm CSS mobile để nhãn trạng thái nhóm xuống
hàng riêng, GPA/danh sách học phần đứng hai cột ở390px (dưới360px về một cột).
Tinh chỉnh CSS cuối này chưa chụp lại vì RAM thấp; 12 ảnh giữ nguyên trạng thái
trước tinh chỉnh đó, desktop không thay đổi. Cần kiểm lại mobile ở lượt tiếp.
Trạng thái thiếu tên trong danh sách học phần giống ảnh main của chủ dự án
chưa được tái hiện riêng trong lượt Chrome này; không sửa fixture để làm ảnh.

Tiếp tục từ Git root, sau khi đủ RAM/C/F:

```powershell
powershell -NoProfile -File F:\DO_AN_TOT_NGHIEP\.qa\thesis-preferences-20261201\browser.ps1 -Mode ram
```

Runner RAM sử dụng fixture SQLite trong bộ nhớ của ThesisWorkflow.Checks;
`Stage3__Enabled=false` chỉ đặt cho tiến trình RAM riêng để không kết nối SQL.
Không thay cấu hình ứng dụng/SQL hoặc nới schema verifier. Không chạy nguyên
browser-checks của workflow vì gồm các thao tác ghép/chốt không thuộc phạm vi
giao diện lần này. Chế độ `-Mode shared` dùng DB tổng hợp hiện có, chỉ GET.

Script/checkpoint/log/gallery/PNG nằm tại workspace
`.qa/thesis-preferences-20261201`; `index.html` mở toàn bộ ảnh hiện có. Chạy
`gallery.cjs` sau khi kiểm thêm để cập nhật gallery. Không đưa dữ liệu thật,
connection string hoặc mật khẩu vào bằng chứng/tài liệu.

RAM đầu0,86GiB, sau đạt1,36GiB build/Chrome; cuối giảm0,74GiB. C/F đầu
88,60/46,91GiB; sau build runner liên quan88,72/46,17GiB. Giữ output trong
artifacts dùng chung, không tạo bộ artifacts hoặc DB mới. Chủ dự án vẫn tự
khởi động lại web theo lựa chọn đã xác nhận; phiên5107 không bị dừng trong
lượt này. Bản view đã build trong artifacts; cần nạp binary mới để thấy
Razor mới. Chưa tự đánh dấu nghiệm thu, không stage/commit/push.
