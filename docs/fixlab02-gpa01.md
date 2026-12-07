# GPA-01: phân công tham lam cân bằng tải và GPA

Ngày 06/12/2026, chủ dự án xác nhận giữ phương pháp GPA-01 đang triển khai;
không bắt buộc lượt thuận/nghịch zíc zắc. Xác nhận phương pháp không phải
nghiệm thu chính thức FIXLAB-02. Tài liệu này mô tả code thực tế, không đặt
thêm quy chế đào tạo hoặc tiêu chuẩn GPA của nhà trường.

## Nguồn và giới hạn

[SupervisionService](../Areas/Admin/Services/SupervisionService.cs) chuẩn bị
đầu vào từ `CourseEnrollments` đã tiếp nhận, trạng thái Enrolled, đúng học
phần/đợt/khoa/phạm vi đào tạo; kiểm điều kiện qua cơ chế học vụ hiện có.
Sinh viên mới cần GPA hợp lệ 2.0–4.0. Không kiểm thêm nợ môn hoặc ngưỡng tín
chỉ tích lũy. Nguồn PDF được giữ đúng quy trình xác nhận riêng trước Auto.

Giảng viên đang hoạt động, có vai trò Lecturer, cùng khoa; định mức lấy từ
`RoundLecturerQuotas.StudentLimit` đúng đợt. Đây là định mức **sinh viên**,
khác định mức nhóm khóa luận. Quota NULL hoặc 0 không cho nhận thêm sinh viên.

[SupervisionBalancer](../Areas/Admin/Services/SupervisionBalancer.cs) là hàm
thuần, không gọi SQL, ghi file hoặc dùng ngẫu nhiên. Bản sửa Excel/UI lần
này giữ nguyên toàn bộ file thuật toán. Không thêm bảng/cột hoặc thay schema.

## Thứ tự ưu tiên

1. Giữ cố định phân công chính thức, tính cả tải cũ. Auto không ghi đè phân
   công cũ kể cả khi nhận cờ ReplaceExisting. GPA lịch sử thiếu vẫn chiếm tải,
   nhưng không được quy thành điểm 0.
2. Sắp sinh viên theo GPA giảm dần, mã sinh viên theo Ordinal rồi ID. Sinh
   viên mới không đủ điều kiện được để chưa phân công kèm nguyên nhân.
3. Chỉ xét GV còn chỉ tiêu; chọn **tải tuyệt đối thấp nhất**, gồm cả cũ và
   mới. Không dùng tỷ lệ tải/quota và không cố ép mọi GV có số lượng bằng nhau
   khi quota/tải cũ không cho phép.
4. Trong cùng mức tải, ưu tiên số từ khóa kỹ năng/chuyên môn trùng nhau.
   Code đổi hoa invariant, tách theo ký tự ngoài chữ/số/`+ # .`, bỏ từ ngắn
   hơn hai ký tự và đếm giao tập từ. Không suy diễn đồng nghĩa hoặc chuyên
   môn khi dữ liệu trống. Chuyên môn là ưu tiên trong cùng mức tải, không
   phải ràng buộc ghép bắt buộc.
5. Nếu điểm chuyên môn bằng nhau, chọn mức tăng độ phân tán GPA nhỏ nhất.
   Nếu vẫn hòa, chọn mã GV theo Ordinal, rồi ID.
6. Cập nhật tải/tổng GPA/số GPA hợp lệ rồi xét sinh viên kế tiếp. Hết chỉ
   tiêu thì giữ chưa phân công và nêu lý do; không tự tăng quota hoặc sửa GPA.

Mỗi quyết định có lời giải thích chứa GPA-01, tải trước khi nhận, số từ khóa
trùng và quy tắc hòa. Với cùng dữ liệu, kết quả và giải thích không phụ
thuộc thứ tự danh sách đầu vào. Không có bước đảo chiều GV theo từng lượt.

## Hàm cân bằng GPA

`μ` là trung bình GPA hợp lệ của các phân công cố định và sinh viên mới đủ
điều kiện trong đầu vào. Khi thiếu sức chứa, mục tiêu vẫn tính cả sinh viên
đủ điều kiện cuối cùng không được nhận chỗ. `S_j` là tổng GPA hợp lệ của GV
`j`; `n_j` là số GPA hợp lệ, có thể nhỏ hơn tổng tải vì GPA thiếu.

```text
D_j = (S_j − μ × n_j)² / n_j       nếu n_j > 0; nếu không thì D_j = 0
Δ_j = (S_j + g − μ × (n_j + 1))² / (n_j + 1) − D_j
```

Trong nhóm đã hòa tải và chuyên môn, chọn `Δ_j` nhỏ nhất. Tổng `D_j` là tổng
bình phương độ lệch trung bình có trọng số số GPA hợp lệ. Tính bằng decimal;
chỉ định dạng hai chữ số ở màn hình/Excel, không làm tròn các bước giữa.

Đây là thuật toán tham lam có ưu tiên rõ ràng. Không cam kết tối ưu toàn
cục, chuyên môn khớp tuyệt đối hoặc một ngưỡng chênh GPA cho mọi đầu vào.
Tải cũ, quota khác nhau và chuyên môn có thể làm chênh lệch GPA lớn hơn mẫu.

## Mẫu đã kiểm chứng

100 sinh viên có GPA `2 + 2 × (i−1)/99`, `i=1..100`; 12 GV mỗi người quota
10, chưa có tải cũ và không có từ khóa chuyên môn: bốn GV nhận 9 SV, tám GV
nhận 8 SV. Tổng 100, còn 20 chỗ; chênh GPA trung bình chưa làm tròn là
`0.1414141414141414141414141416`. Ngưỡng ≤0,15 là assertion của mẫu kiểm,
không phải quy chế trường hoặc bảo đảm chung của GPA-01.

Bộ kiểm còn bao gồm quota 2/5/7/NULL/0, thiếu sức chứa, GPA NULL/ngoài khoảng,
chưa đủ học vụ, phân công cũ có GPA thiếu, tải ban đầu, Java/Python và GPA
bằng nhau. Không thay dữ liệu thật để tái tạo mẫu; dùng fixture đã có và
mẫu có nhãn trong bộ nhớ.

## Thống kê, Excel và chốt

Biểu đồ số lượng và GPA là hai biểu đồ riêng, cùng lấy `Balance` của toàn
đợt từ service. Preview gồm chính thức giữ nguyên và bổ sung dự kiến; thẻ
hiển thị tải/quota/chỗ còn, GPA min/max/trung bình và khoảng GPA minh họa.
Khoảng GPA không phải xếp loại chính thức. GPA thiếu không tham gia trung
bình nhưng vẫn được báo riêng và giữ tải chính thức.

Excel dùng cùng `ReadListAsync` với Index: module/round/GV/search/filter,
lấy toàn bộ kết quả trước phân trang trong một lần dựng danh sách. Sheet
`TaiVaGPA_ToanDot` luôn là toàn đợt, có chú thích phạm vi; không thay bằng
thống kê của phần đang lọc.

Tìm kiếm/phân trang Review và roster chỉ đổi phần đang xem, không xóa hoặc
disable các input ở trang ẩn. Toàn bộ Changes vẫn được gửi khi lưu kiểm tra;
xác nhận bị chặn nếu có lựa chọn hoặc lý do chưa lưu. Confirm sử dụng token
preview đã kiểm ở server, không dựa vào phần bảng đang nhìn thấy. Guard quyền,
hạn token, fingerprint/rowversion và transaction hiện hành được giữ.

FIXLAB-03 cùng nghiệp vụ gửi/phản hồi bền vững vẫn tạm dừng; thay đổi bộ lọc
không mở thêm nghiệp vụ đó. Chủ dự án quyết định nghiệm thu chính thức sau
khi kiểm tra URL và bằng chứng trong [báo cáo nghiệm thu](fixlab02-acceptance-review-20261206.md).
