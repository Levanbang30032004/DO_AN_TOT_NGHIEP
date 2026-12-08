# Vận hành thử nghiệm kho phương án FIXLAB-03

Chủ dự án phê duyệt thử nghiệm bằng tệp mã hóa theo
[quyết định lưu trữ](fixlab03-storage-review.md). Thử trên
`DO_AN_STAGE1_TEST_STAGE3_20261128`; cờ `Supervision:Workflow:Enabled` mặc
định tắt. Cấu hình triển khai nay phân biệt Trial/Production, gắn đúng SQL,
môi trường, DeploymentId, đường dẫn riêng tư và key ring bền vững. Trial
không thể bật trên main; Production còn cần cờ và căn cứ kích hoạt riêng.
Chưa triển khai/bật main trước nghiệm thu và phê duyệt riêng. Xem
[cấu hình triển khai, vô hiệu hóa và điều kiện còn thiếu](fixlab03-production-readiness.md).

## Luồng sử dụng

Admin tạo Auto preview từ đăng ký học phần hiện có, kiểm các dòng rồi chọn
**Lưu phương án để gửi giảng viên**. Bản nháp có phiên bản và danh sách cố
định; chọn **Gửi phương án cho giảng viên** để xuất hiện trong hộp phương
án của đúng Lecturer. Bản dự kiến không cấp quyền hướng dẫn chính thức và
không gửi kết quả cho Student.

Lecturer vào `/Lecturer/Supervision/Plans`, chỉ xem sinh viên được dự kiến
giao cho mình, chọn đồng ý hoặc đề nghị điều chỉnh có lý do. Admin xem phản
hồi tại `/Admin/Supervision/Plans`, sửa lựa chọn/lý do thành phiên bản mới và
gửi lại. Phản hồi cũ được giữ ở phiên bản cũ; cần đủ đồng ý mới của các GV
có sinh viên trong phiên bản đang gửi trước khi Admin chốt. Không tự chốt
theo phản hồi hoặc cho Lecturer chuyển SV.

Nếu nguồn/quota/học vụ đổi, phiên bản cũ không được gửi/chốt. Admin tạo lại
phiên bản từ dữ liệu hiện tại rồi gửi và lấy phản hồi lại. Sau khi chốt,
CourseEnrollments mới được cập nhật và Student/Lecturer nhận thông báo kết
quả trong cùng transaction SQL. Audit chỉ ghi các xác nhận GV03 hiện hành;
Notifications chỉ thông báo kết quả, không chứa payload phương án/phản hồi.

## Kho và ranh giới transaction

Tận dụng `Supervision:DraftDirectory` hiện có, thêm `plans/<module>/<round>/<id>`;
giữ nguyên `school-plan.dat`. Mỗi tệp `.evt` là ảnh trạng thái được DataProtection
bảo vệ, có sequence và hash nối tệp trước. Tệp tạm được flush xuống đĩa rồi
đổi tên nguyên tử trong cùng thư mục; không ghi đè event đã có. Hạn mức event,
phiên bản, dung lượng được kiểm. Không đặt kho dưới wwwroot; từ chối reparse
point ở các thành phần đường dẫn. File tạm mồ côi không được đọc thành event.

`plans/deployment.dat` mã hóa định danh môi trường, SQL, ứng dụng bảo vệ,
đường dẫn kho và keys. Giữ tệp này trong backup cùng toàn bộ event; sai định
danh sẽ bị chặn. Kho Trial cũ đã được tiếp nhận qua công cụ cục bộ sau khi
kiểm chuỗi/hash, không ghi lại các event. Không xóa binding để chuyển kho
tổng hợp sang main. Cập nhật binary không được thay đường dẫn/DeploymentId.

Mọi mutation lấy khóa tệp theo đợt trước, sau đó SQL Serializable và khóa
Supervision hiện có. Đọc lại sequence dưới khóa để ngăn form cũ và đồng thời.
Phản hồi có RequestId để gửi lặp cùng nội dung không nhân đôi; phản hồi khác
cần chỉ rõ phản hồi trước. Mỗi bản mới có token mới, không nhận phản hồi của
token cũ. Bản dự kiến bền vững không dùng thời hạn15 phút của cache preview.

Chốt ghi ý định vào tệp trước khi update SQL. SQL ghi CourseEnrollments,
audit xác nhận GV03 và thông báo trong một transaction. Sau SQL commit mới
append trạng thái Committed vào tệp. Nếu bị ngắt, phương án giữ Committing,
không tự chốt lại; Admin dùng **Kiểm tra / khôi phục trạng thái**.

| Trạng thái sau gián đoạn | Cách xử lý |
| --- | --- |
| Chưa publish event, chỉ có tệp tạm | Không coi là phiên bản mới; đọc event đã hoàn tất trước đó |
| Có ý định chốt, SQL chưa commit | SQL rollback; nếu toàn bộ rowversion/phân công nguồn còn nguyên và không có biên nhận thì trở về trạng thái gửi để Admin xem xét lại |
| SQL commit, chưa ghi Committed | Đối chiếu đủ biên nhận GV03 cho đúng token/học phần/đợt/enrollment/GV/nguồn/người chốt; đánh dấu đã chốt, không ghi phân công hoặc thông báo lần nữa |
| Thiếu/không khớp biên nhận, SQL đã khác hoặc bản Committed thiếu SQL | RecoveryRequired; chặn sửa/gửi/chốt và yêu cầu đối chiếu khôi phục |
| Tệp bị sửa/thiếu giữa chuỗi hoặc không giải mã được | Từ chối đọc/ghi, báo Admin; không tự dùng lịch sử thiếu hoặc tạo kho thay thế |

## Sao lưu và khôi phục

Dừng đúng host/writer theo PID/command line/cổng và manifest trước khi lấy
bản sao. Giữ một checkpoint đồng bộ gồm backup SQL đã kiểm chứng, toàn bộ
kho Supervision kể cả school-plan/plans và DataProtection key ring tương ứng.
Không chép keys main hoặc dữ liệu thật vào kho thử nghiệm. Không xóa keys
cũ còn dùng để giải mã event. Giữ quyền thư mục riêng tư, không đưa nội dung
hoặc mật khẩu vào Git/log/dịch vụ ngoài.

Keys thử nghiệm được bảo vệ bằng DPAPI Windows; cần giữ đúng ngữ cảnh máy/
tài khoản hoặc phương án khôi phục DPAPI được quản trị viên chuẩn bị. Chép
tệp XML key sang máy khác không tự bảo đảm giải mã được. Nếu thiếu keys hoặc
SQL/tệp không khớp, giữ writer dừng và khôi phục đúng bộ checkpoint; không sửa
GPA, xóa phân công, bỏ schema guard hoặc chỉnh event để ép hợp lệ.

Sau phục hồi, chạy đối chiếu trạng thái từ giao diện trước khi cho ghi lại.
Kho không thể tự nhận biết một bộ DB/tệp/keys bị cố ý quay lui đồng bộ về
cùng một thời điểm trước đây; do đó cần lưu checkpoint/manifest sao lưu bên
ngoài bộ đang vận hành để đối chiếu thời điểm khôi phục. Tệp đơn lẻ được bảo
vệ không thay thế backup và giám sát vận hành.

Lượt thử không tạo database mới, không chạy DDL và không mở workflow main.
Bằng chứng native/Chrome/khôi phục đặt tại Git root
`.qa/test-results/fixlab03-workflow-20261208`; kết quả cuối được ghi trong
[bàn giao FIXLAB-03](fixlab03-handover.md), không tự đánh dấu nghiệm thu.
