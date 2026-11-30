# GV-08 — sử dụng và trình bày báo cáo

GV-08 dùng schema hiện hành, giữ 40 bảng nghiệp vụ, 369 cột nghiệp vụ và
sysdiagrams, 22 trigger, một sequence. Không có script DDL GV-08. Trạng thái
kiểm chứng cuối ở [README](../README.md#gv08-main).

## Nội dung cho Chương 2

Kết quả tổng hợp là một biên nhận riêng, không ghi đè điểm học phần. Nguồn
tín chỉ là phiên bản chương trình được xác nhận gắn với hai đăng ký học phần;
không suy từ khóa/lớp hoặc ánh xạ hồ sơ hiện tại. Hai đăng ký phải thuộc đúng
sinh viên, cùng phiên bản chương trình và đúng đợt của từng điểm nguồn.

```mermaid
flowchart LR
    P[GV-01: khóa, ngành, chương trình và tín chỉ] --> E[Phạm vi và đăng ký học phần chính thức]
    E --> I[GV-06: công bố điểm thực tập]
    E --> T[GV-07: công bố điểm đồ án cá nhân]
    I --> C[GV-08: kiểm chứng và tổng hợp]
    T --> C
    C --> R[AuditLogs: biên nhận tổng hợp riêng]
    R --> S[Sinh viên xem kết quả của mình]
```

Công thức: `(thực tập × tín chỉ thực tập + đồ án × tín chỉ đồ án) / tổng tín chỉ`.
Decimal, làm tròn cuối hai chữ số AwayFromZero. Điểm 0 hợp lệ, thiếu không
thành 0. Không đổi thành GPA toàn khóa, hệ 4, điểm chữ hoặc xếp loại tốt nghiệp.

Các điểm kiểm soát có thể mô tả trong thiết kế: chọn nguồn rõ ràng khi nhiều
lần học; kiểm chứng cả hai biên nhận; token bảo vệ bằng DataProtection, gắn
Admin/nguồn/phiên bản/hạn 20 phút; transaction Serializable; batch toàn bộ
hoặc không ghi; biên nhận append-only; thu hồi có lý do; nguồn thay đổi phải
ngừng hiển thị công bố tổng hợp. Thẩm định gốc được đối chiếu theo biên nhận,
không xét lại GPA hiện tại để phủ nhận điểm đã công bố.

## Thao tác cho Chương 3

1. Admin mở **Tổng hợp theo tín chỉ GV-08** tại `/Admin/CombinedResults`.
   Lọc mã/tên, lớp, khóa, ngành, chương trình, đợt và trạng thái. Bảng phân
   biệt dự kiến/đã công bố, giải thích nguồn còn thiếu; mỗi trang 20 sinh viên.
2. Vào **Nguồn và lịch sử**. Kiểm hai đăng ký, kết quả cá nhân, nguồn chương
   trình/tín chỉ, nguồn danh sách, hai chính sách học phần và công thức.
   Nếu nhiều lần học, chọn rõ từng đăng ký/kết quả và nhập căn cứ xác nhận.
3. Chọn **Xem trước kết quả tổng hợp**, đối chiếu từng bước tính, đánh dấu
   xác nhận rồi công bố. Không tự nhập điểm hoặc tín chỉ ở GV-08.
4. Với danh sách có nguồn xác định duy nhất hoặc lựa chọn đã được xác nhận
   trước, chọn tối đa 100 sinh viên trên danh sách, nhập căn cứ và xem trước.
   Kiểm toàn bộ trước khi xác nhận. Nếu nguồn một người thay đổi thì phải
   xem trước lại; không có công bố một phần.
5. Sinh viên vào `/Student/Results` → **Xem kết quả tổng hợp theo tín chỉ**,
   hoặc sidebar **Kết quả theo tín chỉ**. Chỉ xem/tải công bố hiện hành của
   mình; khi chưa công bố/thu hồi/nguồn sai, không có điểm dự kiến để tải.
6. Thu hồi tại chi tiết Admin, nhập lý do và xác nhận. Không sửa/xóa lịch sử.
   Các biên nhận **Công bố** trong bảng lịch sử mở snapshot được lưu lúc đó,
   có nhãn rõ là bản lịch sử. Đối chiếu trạng thái hiện tại trước khi dùng.
7. Excel trên danh sách giữ nguyên bộ lọc, tách cột dự kiến/đã công bố, không
   chứa mật khẩu. Sinh viên chỉ tải bảng kết quả đang công bố của chính mình.

Lecturer/Employer giữ chức năng chấm đã có; không được mở danh sách tổng hợp,
biên nhận Admin hoặc công bố/tải kết quả tổng hợp qua URL của Student.

Main hiện thiếu nguồn chương trình, tín chỉ, mapping và đăng ký học phần
chính thức. Chỉ nhập từ nguồn nhà trường qua GV-01/GV-02 đã có; không dùng
fixture kiểm thử hoặc tự chọn tín chỉ để chụp màn hình dương tính trên main.
Minh họa luồng đầy đủ phải dùng database tổng hợp được duyệt, không đổi dữ liệu
sinh viên thật. Ảnh báo cáo phải loại thông tin tài khoản và dữ liệu riêng.

## Mã nguồn và kiểm chứng

Xem [PROJECT_MAP](../PROJECT_MAP.md), [nghiệp vụ](business-rules.md),
[kiểm thử](testing.md) và [triển khai](stage3-deployment.md). Các controller,
service, view model và Razor được tách theo convention MVC hiện hành; không
thêm dependency hoặc framework. Không chạy MainApply GV-07 để dùng GV-08.
