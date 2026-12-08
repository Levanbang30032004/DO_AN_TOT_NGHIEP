# FIXLAB-05: quyết định thử nghiệm và thiết kế kho nguyện vọng

## FIXLAB-05 R2 — quy tắc hiện hành 1–N (thay 1–3)

Yêu cầu mới từ `eb903a346b6241ec46c38d2c468c8b1381dbb7c3` thay quy tắc tối đa3:
Student tự chọn từ1 đến số doanh nghiệp có vị trí hợp lệ trong phạm vi của mình,
mỗi doanh nghiệp một lần, mỗi nguyện vọng một vị trí, thứ tự liên tục1–N. Không
bắt buộc chọn hết; không có mức trần5/10 thay thế. Các điều kiện học vụ/GVHD/
ngành/vị trí/thời hạn/sức chứa vẫn giữ nguyên. Chưa phân bổ hoặc bật main.

Định dạng event/purpose/keys/binding cũ không đổi; bản cũ1–3 tiếp tục đọc và
hash nguyên vẹn. Bản mới chứa trên3 lựa chọn. Admin thống kê `ByPriority` động;
Excel có sheet `NhuCauTheoThuTu` dạng doanh nghiệp/thứ tự/số lượng, không tạo
hàng chục cột NV. JSON `FIXLAB06.PreferenceInput.v2` giữ đủ Choices/priority,
version/fingerprint, `MustRevalidateSqlAndPreferences=true`; chưa có thuật toán06.

Form gửi toàn danh sách bằng một trường JSON để tránh trần collection/form-key
mặc định biến thành giới hạn nghiệp vụ. Giới hạn kỹ thuật: dữ liệu JSON1 MiB,
request2 MiB, event mã hóa1 MiB, tối đa1000 phiên bản theo cơ chế kho cũ. Vượt
mức báo lỗi rõ ràng, không cắt hoặc lưu một phần. Không suy giới hạn số nguyện
vọng từ các mốc dung lượng này.

Bản chưa lưu giữ trong sessionStorage theo Student/đợt, chỉ chứa mã vị trí và
metadata form/phiên bản, không lưu hồ sơ/cấu hình bí mật. Đây là bản tạm trong
thẻ trình duyệt, không phải kho nghiệp vụ hoặc nguyện vọng nhà trường đã nhận.
Tìm kiếm/chuyển trang danh mục rồi quay lại giữ lựa chọn; lưu thành công xóa
đúng bản tạm được xác nhận. Nếu bản hệ thống đã đổi, giữ bản tạm và buộc đối
chiếu phiên bản; không tự ghi đè hoặc bỏ lựa chọn không còn hợp lệ.

Các số liệu/quy tắc1–3 trong phần R1 bên dưới là lịch sử; quy tắc này được ưu tiên.

Từ commit `6b7cff22438798aab90f6a2cfa891b49f5123e54`. **Chủ dự án đã phê
duyệt thử nghiệm riêng** ngày08/12/2026 theo tài liệu này: kho nguyện vọng
DataProtection riêng dưới InternshipFiles; kiểm tổng hợp, chưa bật main,
giữ40 bảng/318 phân công và dữ liệu lịch sử. Không hỏi lại quyền thử nghiệm.
Quy tắc đã chốt: **tối đa3 nguyện vọng, mỗi doanh nghiệp một lần**, mỗi
nguyện vọng chọn một vị trí, thứ tự1..N, không bắt buộc đủ3; sửa trong hạn.
Phê duyệt này độc lập với FIXLAB-03. Những từ “đề xuất/cần phê duyệt” bên
dưới ghi phân tích trước khi quyết định, không thay trạng thái đã duyệt này.

## Dữ liệu và vòng đời

Một danh sách thuộc đúng sinh viên/đợt thực tập: EnrollmentId, StudentId,
RoundId, các lựa chọn PositionId/CompanyId/priority liên tục1..N, phiên bản,
mã thao tác, thời điểm/người lưu, fingerprint học phần/GVHD/lịch và phiên
bản vị trí. Lịch sử lưu từng lần thay toàn danh sách; không lưu CV, hồ sơ
ứng tuyển hoặc trạng thái tiếp nhận trong nguyện vọng.

Student được xem/tìm cơ sở; ghi/sắp xếp trong cửa sổ đăng ký của đợt Open
khi có học phần hợp lệ, GPA2.0–4.0, GVHD chính thức và chưa có bố trí còn
hiệu lực. Khi lưu phải kiểm lại toàn danh sách trong một thao tác: không
trùng, không thiếu thứ tự, vị trí đúng đợt/ngành, doanh nghiệp/vị trí hợp lệ,
còn thời hạn. Không giữ chỗ hoặc tự tạo Applications/Placements. Sau hạn,
chỉ đọc. Vị trí/ngành/chỉ tiêu thay đổi không được âm thầm thay lựa chọn;
hiển thị cần đối chiếu và FIXLAB-06 phải kiểm lại khi lập phương án.

## Cơ chế đã đối chiếu

| Nguồn | Có thể dùng | Phần còn thiếu / không dùng thay |
| --- | --- | --- |
| Companies | Đối tác, liên hệ, lĩnh vực/địa chỉ, trạng thái duyệt/tài khoản | Không có sinh viên/đợt/thứ tự và lịch sử danh sách |
| InternshipPositions | Vị trí, đợt, ngành, AllocationEnabled, Quota, Deadline, RowVersion | Không có quan hệ lựa chọn theo sinh viên và ưu tiên |
| CourseEnrollments | Học phần/GVHD chính thức | Không phải lựa chọn nơi thực tập |
| InternshipApplications | Hồ sơ ứng tuyển, CV, quyết định tuyển | Không có priority; CoverLetter/EmployerNote không dùng lưu nguyện vọng |
| InternshipPlacements | Bố trí/chờ tiếp nhận/kết quả đang có hiệu lực | Ghi trước sẽ cấp quyền/giữ chỗ sai vòng đời |
| ThesisRegistrations | Đề tài/nhóm/đợt khóa luận và ưu tiên | FK và vòng đời khác học phần, không tái sử dụng |
| InternshipAllocationStore | Cache preview15 phút gắn Admin | Mất khi restart, không là đăng ký bền vững |
| PrivateInternshipFiles | Kho riêng tư hiện có cho CV/báo cáo PDF | Chưa có định dạng/khóa/quyền/lịch sử nguyện vọng; không nhét JSON vào PDF |
| Kho event FIXLAB-03 | Đã kiểm cho phương án phân công | Phê duyệt giới hạn; không dùng đường dẫn/purpose/binding/phiên bản chung |
| AuditLogs/Notifications | Audit/thông báo đúng mục đích | Không làm kho nghiệp vụ nguyện vọng |

Không có giải pháp đầy đủ đúng mục đích chỉ bằng các cột hiện tại. Không
đổi40 bảng/369 cột/22 trigger/1 sequence hoặc mapping/verifier.

## Khuyến nghị để chủ dự án duyệt

Cho thử nghiệm **kho event nguyện vọng mã hóa riêng** bằng DataProtection,
dưới vùng riêng tư hiện có `Internship:FileDirectory`, thư mục con
`preferences/<round>/<student>`. Không tái sử dụng event/keys/binding của
FIXLAB-03, không ghi đè CV/báo cáo/school-plan.dat. Cấu hình mặc định tắt,
tách Trial/Production với SQL/env/DeploymentId/purpose riêng. Main chưa bật.

- Student chỉ đọc/ghi danh sách của mình; Admin đọc theo đợt/quyền, xuất
  dữ liệu; Lecturer/Employer không đọc toàn bộ nguyện vọng. Không có quyền
  Employer tự thay lựa chọn hoặc xem hồ sơ ngoài phạm vi.
- Khóa tệp liên tiến trình theo đợt/sinh viên, kiểm expected version và
  requestId, kiểm nguồn SQL dưới transaction/khóa cùng nghiệp vụ hiện có.
  Lưu toàn danh sách vào event bất biến: temp/write-through/flush rồi move
  nguyên tử, hash nối lịch sử và mã hóa. Không tạo đăng ký một phần.
- Lưu nguyện vọng không ghi assignment SQL, nên không có dual-write
  assignment; nguồn SQL có thể đổi ngay sau lưu và phải kiểm lại ở mỗi lần
  xem/lưu/FIXLAB-06. Không coi snapshot là bảo đảm chỗ tiếp nhận.
- Sai key/binding, thiếu event hoặc chuỗi lỗi: chặn đọc/ghi, không tự tạo
  lại lịch sử. Key ring lưu bền vững ngoài publish/wwwroot, backup đồng bộ
  SQL+kho thực tập+keys+manifest; dừng writer khi chụp checkpoint. DPAPI
  cần đúng máy/tài khoản hoặc phương án chuyển key được kiểm chứng.
- Kiểm tổng hợp trước: quyền, đồng thời, stale, idempotency, hết hạn, nguồn
  đổi, thiếu chỉ tiêu, restart, lỗi publish/keys/chuỗi, phục hồi; rồi chờ
  chủ dự án nghiệm thu và duyệt riêng trước khi bật main.

Đề xuất **tối đa3 nguyện vọng**, mỗi nguyện vọng chọn1 vị trí; mỗi doanh
nghiệp xuất hiện tối đa1 lần trong danh sách, thứ tự1..N, không bắt buộc đủ3.
Thời hạn dùng RegistrationStart/End của đợt, đồng thời không chọn vị trí đã
hết Deadline. Chỉ tiêu còn lại lấy cùng InternshipCapacity; quy tắc tranh
chỗ thuộc FIXLAB-06, chưa đặt GPA/thứ tự gửi làm chính sách phân bổ.

Nếu không duyệt kho này: giữ phần danh mục/tìm hiểu/học vụ và Admin đọc
danh sách/chỉ tiêu thật; ngừng riêng lưu/sắp xếp nguyện vọng, thống kê nhu
cầu và đầu vào đã đăng ký của FIXLAB-06. Không gắn nhãn “chưa đăng ký” cho
mọi sinh viên khi chưa có nguồn dữ liệu nguyện vọng hợp lệ; hiển thị chưa
có dữ liệu thay số0 giả. Không có nút lưu khi backend chưa được phép triển khai.

## Kết quả triển khai

Đã triển khai đúng phạm vi được phê duyệt, lưu và đổi thứ tự qua Chrome thật,
kiểm phiên bản/đồng thời/quyền/restart/checkpoint/khôi phục. Main vẫn tắt. Xem
[bàn giao và giới hạn vận hành](fixlab05-handover.md); chưa nghiệm thu chính thức.
