# Giao diện xem trước danh sách học phần — 02/12/2026

## Thay đổi giao diện

Theo yêu cầu làm lại trang `/Admin/CourseEnrollments/Preview/{token}`, chỉ
đổi `Areas/Admin/Views/CourseEnrollments/Preview.cshtml` và thêm CSS riêng
`wwwroot/css/course-enrollment-preview.css`. Giữ template MVC/Bootstrap 3,
font/icon hiện có, navy/mint, nền sáng/thẻ trắng; không thêm dependency.

- Tiêu đề, ba bước quy trình và thẻ thông tin học phần/mã đợt/khoa/nguồn/thời
  điểm xem trước. Không đưa token kỹ thuật vào nội dung hiển thị.
- Bốn thẻ số liệu lấy trực tiếp snapshot toàn nguồn: tổng dòng (kèm mã tìm
  thấy), dòng không có lỗi, dòng cần xử lý, đạt GPA. Không gọi dòng hợp lệ là
  đã đăng ký hoặc khẳng định đủ điều kiện tham gia. Giữ nguyên số liệu khi lọc.
- Thông báo nhẹ có chữ rõ trạng thái Chỉ xem trước / Chưa tiếp nhận và giải
  thích xuất Excel chưa thay thế xác nhận chính thức. Lỗi toàn nguồn hiển thị
  riêng, không bị ẩn vào thống kê dòng.
- Bảng bốn cột: sinh viên/lớp/số dòng nguồn; GPA và nhãn GPA; kết quả dữ liệu
  cùng toàn bộ lỗi; toàn bộ cảnh báo. Mã sinh viên không bị xuống dòng giữa
  mã. Mobile chuyển từng hàng thành thẻ, giữ vai trò bảng và nhãn trường;
  tablet có cuộn nội bộ khi cần, không làm tràn ngang trang.
- Bộ lọc GET, trạng thái rỗng có nút quay về toàn bộ dữ liệu; phân trang giữ
  token/search/filter. Giữ link xuất toàn bộ kết quả và chuẩn bị danh sách khác.
- Phần tiếp nhận tách riêng: chỉ có form khi `snapshot.CanConfirm` và
  `ViewData.ModelState.IsValid`, như trước. Checkbox `confirm=true` vẫn required,
  POST/anti-forgery và route token giữ nguyên. Danh sách có lỗi có hướng dẫn
  chuẩn bị lại, không thêm nút bỏ qua kiểm tra. Giải thích chi tiết thu gọn.
- Nút tối thiểu 44px, nhãn biểu mẫu rõ, focus bàn phím, trạng thái có chữ/icon
  để không chỉ dựa vào màu. CSS chỉ áp dụng trong `.ce-preview`.

Không sửa service/validator, cách tính GPA, cơ chế token/hết hạn, phân quyền,
SQL/schema hoặc nội dung file Excel. Không tự xác nhận bất kỳ danh sách nào.

## Giải thích ảnh Excel chủ dự án hỏi

Dòng “CHỈ XEM TRƯỚC — CHƯA TIẾP NHẬN DANH SÁCH CHÍNH THỨC” nằm trên sheet
LuuY của tệp xuất preview; đây là trạng thái của thao tác, không phải lỗi Excel.
Sheet XemTruoc chứa dữ liệu, lỗi và cảnh báo từng dòng. Xuất tệp chỉ đọc snapshot,
không gọi ConfirmAsync hoặc tạo batch chính thức.

Ảnh web chọn 339 tài khoản, gồm K62/TEST, khác phạm vi 321 K63 đã đối chiếu.
Lỗi chương trình trong nguồn cần xử lý trước khi tiếp nhận; GPA đạt không thay
thế điều kiện dữ liệu. K62 giữ chưa đối chiếu, TEST ngoài danh sách chính thức
theo chỉ đạo chủ dự án. Hai ảnh còn ghi nguồn khác nhau (Excel và web), nên
cần xem lần preview mới nhất thay vì suy hai ảnh là cùng snapshot.

## Kiểm thực tế và trạng thái

Build web/Gv08.Checks đạt **0 lỗi, 0 cảnh báo**, 38,39 giây, artifacts chung.
Chỉ thêm view/CSS, không cần chạy lại Native có ghi hoặc 456 hồi quy. JS của
runner và `git diff --check` đạt. Chrome bản cuối đã đạt **31 ca**, tám ảnh:
hợp lệ/lỗi ở 1440/768/390px, lọc rỗng mobile và lỗi xác nhận desktop. Đã kiểm
ảnh trực tiếp sau tinh chỉnh độ ưu tiên CSS của dấu bước hiện tại; bước 2
có dấu navy rõ, desktop/tablet không tràn trang, mobile hiển thị từng thẻ.

Các ca đã đạt xác nhận số liệu toàn nguồn không đổi khi lọc, đủ lỗi/cảnh báo,
phân trang, xuất Excel, checkbox và lỗi POST thiếu xác nhận, cùng ba vai trò
ngoài Admin không đọc được preview. Không có lỗi JavaScript hoặc tải CSS.
Host/Chrome đã đóng, cổng đóng, không còn tiến trình host kiểm thử. Một
lỗi selector kiểm thử ban đầu tính nhầm form đăng xuất của layout là form
tiếp nhận đã được sửa về phạm vi `.ce-preview`; không đổi nghiệp vụ ứng dụng.

Runner tại workspace `.qa/course-preview-ui-20261202/run.ps1`, các chế độ
`build` / `chrome`. Đích SQL chỉ `DO_AN_STAGE1_TEST_STAGE3_20261128`; dùng
Gv08 --browser, không Initialize/reset/seed/tạo DB. Chrome tạo preview trong
bộ nhớ từ sinh viên tổng hợp đã có và mã không tìm thấy để hiển thị lỗi;
không ghi tài khoản/sinh viên/học vụ giả vào main hoặc nhấn Confirm thành công.

Các trạng thái kiểm: danh sách hợp lệ còn thiếu GPA (giữ cảnh báo, vẫn được
tiếp nhận nếu dữ liệu hợp lệ); danh sách có lỗi; lọc rỗng; phân trang; nguồn
Existing; xuất Excel; checkbox/server từ chối thiếu xác nhận; quyền ba vai trò
ngoài Admin; ảnh 1440/768/390px. Bằng chứng được giữ ngoài Git tại thư mục
runner; không log thông tin sinh viên thật hoặc connection string.

RAM đầu lượt đo 0,76 GiB, lúc build 1,24 GiB; C/F đầu 90,46/45,28 GiB,
lúc build 93,25/45,28 GiB. Chrome cuối bắt đầu 1,36 GiB sau các lần guard
chặn; cuối lượt RAM 1,35 GiB, C/F 93,25/45,28 GiB. Giữ dự trù 21 GiB và
artifacts chung; chỉ thêm log/ảnh/manifest đang cần dùng, không sao chép
App_Data/keys/dữ liệu thật vào output. Không đổi SQL hoặc đóng ứng dụng chủ dự án.
Phiên website 5107 do chủ dự án tự khởi động lại để nạp binary mới; không tự
restart phiên đó. Sau restart cần tạo preview mới (token cũ có hạn và nằm trong
bộ nhớ); chọn phạm vi/sinh viên phù hợp, K62/TEST không tự trở thành danh sách
chính thức. Hai README đã cập nhật riêng, giữ nội dung trước. Không stage,
commit hoặc push. Không có thao tác ghi hoặc DDL database chính trong lượt UI này.
