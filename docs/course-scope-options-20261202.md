# Sửa chọn phạm vi chương trình theo đợt — 02/12/2026

## Nguyên nhân đã xác minh

Ảnh chọn học phần Thực tập, đợt “Báo Cáo Đồ Án Tốt Nghiệp Năm 2026” đang mở
đăng ký. Kiểm main bằng SELECT cho thấy đợt đang chọn là **ID 5**, trong khi
phạm vi K63/0001/CT001 v1 có cùng tên đợt lại thuộc **ID 2 đã đóng**. ID 3 cũng
trùng tên nhưng thuộc chương trình khác; ID 4 có hậu tố -3. ID 5 chưa có phạm
vi chương trình được phê duyệt.

Giao diện cũ tải tất cả phạm vi của học phần, không lọc theo đợt, không hiển
thị ID để phân biệt tên trùng. Server từ chối cặp đợt/phạm vi khác nhau đúng
quy định, nhưng thông báo chung không giúp tìm ra nguyên nhân. Hướng dẫn
chọn dòng cuối theo tên ở hội thoại trước là không chính xác.

## Bản sửa

- `CourseEnrollmentPreparationService.PopulateAsync` chỉ tải phạm vi của đúng
  đợt đã chọn; chưa chọn đợt thì không có phạm vi. `ScopesAsync` dùng lại kiểm
  quyền Admin, Stage3, học phần và sự tồn tại của đợt, chỉ trả chương trình
  Approved với khóa hoạt động. Không đổi điều kiện tiếp nhận phía server.
- `GET /Admin/CourseEnrollments/Scopes` phục vụ bộ chọn, vẫn chỉ dành cho Admin.
  Không thêm API ghi, database hoặc bảng/cột. JSON chỉ gồm ID/tên phạm vi.
- Đổi đợt sẽ xóa phạm vi cũ, tải lựa chọn mới và hủy phản hồi cho đợt trước.
  Trong lúc tải không cho xem trước. Không tự chọn chương trình, tự gán phạm
  vi hoặc chuyển sang đợt khác. Hướng dẫn nêu rõ mã đợt chưa có phạm vi.
- Nhãn đợt ở biểu mẫu đối chiếu/mẫu Excel/thiết lập phạm vi có ID; nhãn phạm
  vi có ID và tên/mã khóa. Link thiết lập chuyển đúng học phần/ID đợt; GET
  thiết lập giữ đợt đó, không lưu dữ liệu. Không JavaScript có GET tải lại.
- `EvaluateAsync` tiếp tục chặn cặp không khớp; thông báo nay nêu mã phạm vi
  và mã đợt để Admin đối chiếu. Không bỏ guard/schema verifier hoặc mở lại đợt.

Các file chính: hai controller `CourseEnrollmentsController` /
`TrainingCatalogsController`, hai partial service
`CourseEnrollmentPreparationService*.cs`, hai view
`CourseEnrollments/Index.cshtml` / `TrainingCatalogs/Scope.cshtml`,
`wwwroot/js/course-enrollments.js` và `tests/Gv08.Checks/CourseScopes.cs`.

## Kiểm chứng hiện tại

Build web + Gv08.Checks qua artifacts chung đạt **0 lỗi, 0 cảnh báo**,
28,45 giây. Cú pháp JS và `git diff --check` đạt.

Native `Gv08.Checks --course-scopes` đạt **13/13**, 0 lỗi/bỏ qua, trên database
tổng hợp `DO_AN_STAGE1_TEST_STAGE3_20261128` và fixture đã có. Kiểm phạm vi
đúng đợt, xóa lựa chọn cũ, đợt không có scope, riêng hai học phần, ID nhãn,
Admin và ba vai trò bị chặn, đợt/học phần sai, server từ chối cặp sai kèm ID
và số sinh viên/phạm vi/đăng ký/batch không đổi. Không tạo/reset/seed DB;
không chạy lại 456 hồi quy hoặc Native hàng loạt có ghi từ lượt trước.

Chrome đã hoàn tất **20/20**, không lỗi JavaScript. Kiểm tải đúng phạm vi,
đợt không có phạm vi, đổi đợt liên tục và hủy phản hồi cũ, xóa lựa chọn, nhãn
ID, link thiết lập đúng đợt, GET thiết lập giữ ID, cặp sai bị server trả 422,
cặp hợp lệ vào preview thành công, tách hai học phần, GET fallback khi tắt
JavaScript và chặn ba vai trò ngoài Admin. Không xác nhận học phần hoặc tạo
phạm vi. Hai ảnh desktop 1440×1000 / mobile 390×844 đã kiểm trực tiếp, không
tràn ngang trang; host/Chrome kiểm thử đóng, cổng đã kiểm đóng và không còn
tiến trình Gv08 --browser. Dùng fixture/DB tổng hợp có sẵn, không reset.

Các lần trước bị guard RAM chặn 1,15 / 1,18 / 1,13 rồi 0,98 GiB là lịch sử;
lượt Chrome đạt bắt đầu ở 1,22 GiB. Giữ yêu cầu tối thiểu 1,2 GiB.
Chưa khởi động lại phiên 5107 của chủ dự án. Đã kiểm hash DLL phiên đang chạy
khác bản artifacts mới, không tự đóng/restart website hoặc chép đè DLL đang dùng.
Đợt #5 trên main vẫn cần phạm vi từ căn cứ hợp lệ trước khi có thể chuẩn bị
đúng danh sách. Chưa tạo/phê duyệt phạm vi hoặc xác nhận học phần trên main.

Đã kiểm SELECT lại sau build/Native: đợt #5 vẫn Open và không có phạm vi,
phạm vi #3 thuộc đợt #2; 339 sinh viên giữ nguyên, 321 K63 đã ánh xạ và tổng
đăng ký học phần vẫn bằng 0. Kết quả riêng tại `main-readonly.json` trong
thư mục kiểm; không có thao tác ghi main trong lượt sửa này.

Lệnh tiếp tục từ workspace:

```powershell
& 'F:\DO_AN_TOT_NGHIEP\.qa\course-scope-options-20261202\run.ps1' -Mode chrome
```

Không cần chạy lại Native/build đã đạt khi chỉ tiếp tục xem bằng chứng.
Runner giữ guard RAM/C/F và đích DB tổng hợp, không in connection string.
Chrome chỉ GET/preview bị từ chối; auth có nhật ký phiên tổng hợp, không ghi
phạm vi/đăng ký mới. Bằng chứng riêng tại workspace
`.qa/course-scope-options-20261202`, fixture kiểm tại Git root
`.qa/test-results/course-scope-options-20261202`; không đưa vào Git.

Tài nguyên lúc build: RAM 1,55 GiB, C/F 90,08/45,28 GiB; Native RAM 1,20 GiB,
C/F 90,09/45,28 GiB. Cuối lượt RAM 1,38 GiB, C/F 90,19/45,28 GiB. Giữ một
artifacts chung; chỉ thêm log/kết quả/ảnh cần bàn giao trong .qa. Không đổi
SQL Server hoặc đóng ứng dụng người dùng. Lỗi xét duyệt công cụ do giới hạn
sử dụng ở lượt trước đã được giải quyết; build và kiểm sau đó đã chạy đủ.
Không stage, commit hoặc push.
