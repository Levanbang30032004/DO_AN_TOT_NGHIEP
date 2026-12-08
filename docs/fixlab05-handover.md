# FIXLAB-05 R2 — bàn giao kỹ thuật ngày 08/12/2026

Tiếp tục từ `eb903a346b6241ec46c38d2c468c8b1381dbb7c3`. Đã triển khai và kiểm
nghiệp vụ thực tế. **Chờ chủ dự án nghiệm thu; chưa bật main; chưa triển khai
thuật toán phân bổ FIXLAB-06.** Kết quả FIXLAB-02/03/04 giữ nguyên.

## Quy tắc hiện hành và phạm vi thay đổi

Quy tắc1–3 của FIXLAB-05 R1 đã được chủ dự án **thay bằng1–N**: mỗi nguyện vọng
chọn một vị trí, mỗi doanh nghiệp một lần, thứ tự liên tục1–N. N phụ thuộc các
doanh nghiệp có vị trí SQL hợp lệ đối với Student. Sinh viên không phải chọn
hết, không có mức trần3/5/10. Số6 trong fixture chỉ là quy mô kiểm thử.

Giữ học phần chính thức, GPA2.0–4.0, GVHD chính thức hợp lệ, ngành/phạm vi,
doanh nghiệp/vị trí đã duyệt và hoạt động, thời hạn và sức chứa dùng chung.
Không giữ chỗ, tạo hồ sơ ứng tuyển, phân công hoặc gửi kết quả tiếp nhận khi
lưu. Không dùng AuditLogs/Notifications/cột ghi chú làm kho nguyện vọng.

- Student thêm/bỏ/đổi vị trí, tăng/giảm ưu tiên, xem số đã chọn; danh sách dài
  cuộn trong khu vực riêng, danh sách đã lưu và lịch sử dễ đối chiếu.
- Bản đang sửa được giữ tạm theo Student/đợt trong sessionStorage của cùng thẻ;
  tìm kiếm/chuyển trang danh mục/quay lại không mất lựa chọn. Chỉ chứa ID vị trí
  và metadata form, không phải đăng ký đã gửi cho nhà trường. Có cảnh báo chưa
  lưu, xác nhận bỏ bản tạm và xử lý xung đột với bản hệ thống rõ ràng. Chỉ xóa
  đúng bản tạm của request đã được xác nhận lưu thành công.
- Admin có số người tham gia/đã đăng ký/chưa đăng ký, tổng nguyện vọng, thống
  kê theo thứ tự động và theo doanh nghiệp, chỉ tiêu/tải/chỗ còn lại. Bộ lọc lấy
  ưu tiên thực tế, hỗ trợ NV4 trở lên. Danh sách sinh viên thu gọn, mở chi tiết
  để xem tất cả lựa chọn, không tạo bảng hàng chục cột NV.
- Excel giữ mọi lựa chọn của **sinh viên thỏa bộ lọc** trước phân trang; mỗi
  nguyện vọng một dòng. `NhuCauToanDot` tổng hợp doanh nghiệp/sức chứa;
  `NhuCauTheoThuTu` dạng doanh nghiệp/thứ tự/số lượng, toàn đợt và không chịu
  bộ lọc. `PhamVi` ghi rõ phạm vi từng sheet.
- JSON chuyển sang `FIXLAB06.PreferenceInput.v2`: giữ toàn bộ Choices/priority,
  phiên bản/fingerprint, thống kê ưu tiên động; giữ
  `MustRevalidateSqlAndPreferences=true`. Chưa có thuật toán phân bổ.

## Tương thích, khóa và giới hạn kỹ thuật

Không đổi định dạng event, keys, purpose, DeploymentId hoặc binding. Đọc cả
bản cũ1–3 và bản mới trên3; không reset/ghi đè event cũ. Giữ khóa liên tiến
trình, Serializable/khóa quản trị SQL, expected version, requestId, fingerprint,
chuỗi hash/checkpoint và cơ chế phục hồi FIXLAB-05 đã kiểm ở R1.

Form gửi danh sách trong một trường JSON để trần collection/form-key của MVC
không biến thành giới hạn nghiệp vụ. Server kiểm toàn bộ danh sách từ nguồn
SQL, không nhận giới hạn hay số lượng do client xác nhận. Giới hạn kỹ thuật:
payload JSON1 MiB, toàn request2 MiB, event mã hóa1 MiB; giữ giới hạn vận hành
1000 phiên bản của kho cũ. Vượt mức bị từ chối rõ ràng, không cắt hoặc lưu một
phần; kích thước event được kiểm trước khi ghi head/event. Đây không phải trần
số nguyện vọng. Lựa chọn không còn hợp lệ vẫn được giữ để đối chiếu, không tự
thay cơ sở hoặc xóa lịch sử.

Bản nháp cũ không tự cập nhật expected version để ghi đè: giữ lựa chọn và yêu
cầu người dùng đối chiếu trước. Sau đối chiếu, dùng đúng phiên bản hiện tại;
chưa tự lưu. Bản tạm cần cùng thẻ trình duyệt, không được cam kết tồn tại khi
đóng thẻ/xóa dữ liệu trình duyệt. Kho mã hóa mới là nguồn đăng ký bền vững.

## Kết quả kiểm thử mới

Kết quả ở Git root `.qa/test-results/fixlab05/r2`:

| Phạm vi | Bằng chứng |
| --- | --- |
| Build | 0 lỗi,0 cảnh báo; artifacts chung, không restore lại |
| Backend R2 | `native.json`:31/31, lưu4/5/6, đổi NV1/NV6, xóa giữa, trùng công ty/vị trí, thứ tự sai, vị trí sai, hết hạn, đồng thời, stale/gửi lặp, restart, thống kê/NV4/NV5/NV6, worksheet/JSON, giới hạn dung lượng |
| Chrome lưu thật | `chrome-save-partial.json`:13 bước đầu đạt, đã lưu5 lựa chọn thành phiên bản13; tiếp tục phần còn lại sau sửa lỗi, không coi lượt bị dừng là suite đạt |
| Chrome tiếp tục | `chrome-continue.json`:18/18; JSON lỗi/request quá lớn, restart giữ đủ5 lựa chọn, AdminNV4/NV5, Excel/JSON, desktop1440/1366/1024px, không lỗi JS/CSS |
| Chrome bản nháp xung đột | `chrome-conflict.json`:5/5, giữ đủ lựa chọn sau409, đối chiếu đúng phiên bản mới và không tự lưu |
| Workbook/JSON/main/event | `verified.json`:9/9; workbook tải thật5 dòngNV1–NV5, thống kê/JSON khớp, hash tệp cũ/main giữ nguyên |

Ca giữ bản chưa lưu đã kiểm qua thao tác thật: tạo5 lựa chọn, sang danh mục,
tìm kiếm rồi chuyển trang2, quay lại vẫn đủ5 theo đúng thứ tự. Đã thử chọn
trùng công ty, đưa NV5 lên NV1, bỏ lựa chọn ở giữa và thêm lại trước khi lưu.
Sau restart phiên bản13 giữ đủ5 lựa chọn. Bộ lọc NV4/NV5 đọc đúng sinh viên và
Excel tải từ NV4 xuất đủ cả5 lựa chọn. Không chỉ kiểm tải file thành công.

Hai lỗi phát hiện trong R2 đã sửa: JSON chứa phần tử null làm hỏng trang thông
báo lỗi; bridge không giữ Content-Length làm ca vượt dung lượng trả lỗi chung.
Đã kiểm lại đúng phần bị ảnh hưởng. Không chạy lại FIXLAB-02/03/04 hoặc toàn
bộ suite FIXLAB-05 R1. Kết quả quyền/khôi phục R1 không bị thay đổi được tái sử dụng.

Ảnh và tệp thực tế (cục bộ, ngoài Git):

- [Student đã lưu5 lựa chọn,1440](../.qa/test-results/fixlab05/r2/student-five-restart-1440.png).
- [Student1024](../.qa/test-results/fixlab05/r2/student-five-restart-1024.png).
- [Admin lọcNV4,1440](../.qa/test-results/fixlab05/r2/admin-nv4-1440.png).
- [Admin lọcNV4,1024](../.qa/test-results/fixlab05/r2/admin-nv4-1024.png).
- [Bản nháp được giữ khi xung đột](../.qa/test-results/fixlab05/r2/student-draft-conflict.png).
- [Excel tải qua UI, đã đọc worksheet](../.qa/test-results/fixlab05/r2/chrome-nv4.xlsx).
- [JSON tải qua UI, đã đối chiếu](../.qa/test-results/fixlab05/r2/chrome-input.json).
- [Excel6 lựa chọn kiểm backend](../.qa/test-results/fixlab05/r2/native-nv4.xlsx).
- [JSON6 lựa chọn kiểm backend](../.qa/test-results/fixlab05/r2/native-input.json).

## Bảo toàn dữ liệu và triển khai

Hash tất cả event trước R2, key ring và environment.dat khớp
`old-files.json`. Bản gốc1–3 không bị ghi lại. Main giữ hash cả41 bảng,40 bảng
nghiệp vụ/369 cột/22 trigger/1 sequence;318 phân công,3 thiếu GPA chưa phân
công, khóa luận#2 Draft và dữ liệu/điểm lịch sử giữ nguyên. Không đổi mapping,
verifier, schema, migration, reset hoặc tạo database.

Fixture tái sử dụng đợt211 của R1:103 học phần/100 GVHD/3 thiếu GPA. Chỉ thêm
3 đối tác/tài khoản/vị trí tổng hợp qua service hiện có để đủ6 doanh nghiệp;
giữ mọi bản ghi SQL trước đó. Trong luồng kiểm nguyện vọng và Chrome, SQL
không phát sinh Applications/Placements/assignment hoặc thay GPA. Nguồn dự
kiến của FIXLAB-06 luôn phải kiểm lại SQL/phiên bản trước phân bổ.

Trial/Production giữ [cấu hình hiện có](fixlab05.production.example.json), mặc
định tắt; main chưa được duyệt bật. Không sao chép dữ liệu tổng hợp lên main.
Không đổi Internship:FileDirectory đang phục vụ CV/báo cáo chỉ vì đường dẫn
ví dụ. Dữ liệu, keys và binding phải được giữ khi cập nhật website. Phục hồi
kho/backupSQL/multi-node vẫn theo giới hạn trong
[thiết kế kho](fixlab05-storage-review.md); R2 không tuyên bố đã phục hồi toàn
bộ SQL Server hoặc kiểm network share. Không tạo database phục hồi mới.

## Hướng dẫn nghiệm thu

Host tác vụ đã dừng sau kiểm thử theo AGENTS.md. Mở lại từ Git root:

```powershell
Set-Location F:\DO_AN_TOT_NGHIEP\source\DoAnTotNghiep
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/start-fixlab05-trial.ps1
```

Script kiểm hash source/binary, RAM tối thiểu1.8 GiB, C/F ít nhất20 GiB+dự
trù1 GiB, ACL và cả hai cổng; không thay phiên người dùng. 5127 chỉ cho ghi
nguyện vọng;5107 chỉ đọc, main vẫn tắt. Dừng đúng phiên bằng
`scripts/stop-fixlab05-trial.ps1` sau trải nghiệm.

Tài khoản đã có ở `F:\DO_AN_TOT_NGHIEP\.qa\fixlab05\logins.json`, ACL riêng,
không đổi mật khẩu. Không chép nội dung tệp vào Git/báo cáo.

1. Student vào http://localhost:5127/Student/InternshipPreferences/Mine?roundId=211
   hoặc menu **Nguyện vọng cơ sở thực tập**, chọn đợt211. Đang có5 nguyện vọng,
   phiên bản13. Thử thêm doanh nghiệp còn lại để có6; không cần đổi GPA hoặc
   xóa nguyện vọng cũ để trình diễn.
2. Thử ↑/↓, bỏ lựa chọn giữa, tìm thêm cơ sở, tìm kiếm/chuyển trang rồi quay
   lại. Bản tạm được ghi rõ chưa gửi. Chọn các doanh nghiệp khác nhau và bấm
   **Lưu toàn bộ nguyện vọng** để tạo phiên bản mới.
3. Admin vào
   http://localhost:5127/Admin/InternshipPreferences/Registrations?roundId=211&priority=4.
   Hiện103 tham gia,1 đăng ký/102 chưa đăng ký,5 nguyện vọng; đổi bộ lọcNV5,
   mở chi tiết, xem thống kê, tải Excel và JSON. Số liệu thay đổi theo thao tác lưu thực tế.
4. Giới hạn thời gian được kiểm qua TimeProvider thử nghiệm trong cửa sổ hợp
   lệ sau tiếp nhận học phần; không đổi đồng hồ máy hoặc lịch SQL. Website
   vận hành thường dùng thời gian thật.

## File thay đổi trong R2

- `Features/Internship/Services/InternshipPreferenceService.Workflow.cs`: bỏ
  trần số lượng, giữ xác minh SQL/khóa, ưu tiên động, Excel/JSONv2.
- `InternshipPreferenceStore.cs`: đọc event nhiều lựa chọn, kiểm giới hạn
  dung lượng trước ghi; giữ định dạng/keys/binding/hash/khôi phục.
- `Features/Internship/ViewModels/InternshipPreferenceModels.cs`,
  `Controllers/InternshipPreferencesController.cs`: model động, toàn bộ JSON
  form, lỗi rõ ràng và metadata đối chiếu bản nháp.
- `Features/Internship/Views/Preferences/{Index,Mine,Position,Registrations,Student}.cshtml`;
  `wwwroot/js/internship-preferences.js`, `wwwroot/css/internship-preferences.css`.
- `tests/Gv03.Checks/PreferenceR2Checks.cs`, `fixlab05-r2-browser.cjs`, flags
  trong `Program.cs`; `PreferenceHost.cs` giữ Content-Length khi chuyển request.
- Hai README, hai AGENTS, `docs/fixlab-plan.md`, `business-rules.md`,
  `fixlab05-storage-review.md`, tài liệu này. Không thêm dependency hoặc kho nghiệp vụ.

Không stage, commit hoặc push. Sau nghiệm thu mới tiếp tục FIXLAB-06.
