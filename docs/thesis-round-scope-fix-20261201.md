# Sửa đối chiếu học vụ khi chưa chọn đợt — 01/12/2026

Ảnh chủ dự án gửi ở trang `/Student/Thesis` hiển thị “Chưa chọn đúng học phần
và đợt”, nhưng thẻ kết luận “Chưa đủ điều kiện”, khóa/chương trình “chưa đối
chiếu”. Nguyên nhân: `ListAsync` gọi `policy.ForRound(roundId ?? 0).Assess`
ngay cả khi đang xem **Tất cả đợt**. Assessment không có đợt hợp lệ nên trả về
kết quả thiếu căn cứ; giao diện trình bày kết quả đó như đã xét một đợt cụ thể.

Đã sửa:

- Không đánh giá học vụ khi chưa chọn đợt. Bộ chọn đợt đưa lên đầu trang;
  trạng thái trung tính yêu cầu chọn đợt, không báo thiếu điều kiện, thiếu
  chương trình hoặc đề nghị liên hệ nhà trường chỉ vì đang xem tất cả đợt.
- Chọn đợt hợp lệ trong phạm vi nhóm của sinh viên mới tải assessment. ID0,
  âm, không tồn tại hoặc ngoài phạm vi trả404, không dùng để đối chiếu.
- Trang Nguyện vọng của một nhóm vẫn kiểm theo đúng đợt gắn với nhóm, không
  phụ thuộc bộ lọc tổng quan. Không tự chọn đợt mới nhất hoặc sao chép kết quả.
- Nhãn chương trình nêu rõ nguồn từ **đăng ký học phần của đợt**. Nếu thực
  sự thiếu đăng ký hoặc chương trình, vẫn giữ nguyên kết quả chưa đủ căn cứ;
  không tự suy chương trình/tín chỉ từ K63, GPA hay tài khoản chính đã xác nhận.

File: [service](../Features/Thesis/Services/ThesisRegistrationService.cs),
[Index](../Features/Thesis/Views/ThesisWorkflow/Index.cshtml),
[_Academic](../Features/Thesis/Views/ThesisWorkflow/_Academic.cshtml),
[CSS](../wwwroot/css/thesis-preferences.css),
[runner](../tests/ThesisWorkflow.Checks/Program.cs),
[kiểm phạm vi](../tests/ThesisWorkflow.Checks/RoundScope.cs).

## Kết quả thực tế

- Build web, ThesisWorkflow.Checks/Stage1.Checks và Gv08.Checks đạt
  **0warning/error**; không thay dependency hoặc cấu hình ứng dụng.
- `ThesisWorkflow.Checks --round-scope-only`: **15 đạt, 0 lỗi, 0 bỏ qua**.
  Kiểm service và HTTP cho chưa chọn, chọn đúng, sai phạm vi/ID, thiếu đăng ký
  thực tế, giữ quyền đại diện và bảo toàn hồ sơ/đăng ký/audit khi chỉ đọc.
  Dùng fixture SQLite RAM, không truy cập SQL hoặc reset fixture tổng hợp.
- Runner RAM đặt `Stage3:Enabled=false` tường minh để không kế thừa cấu hình
  Development kết nối SQL. Verifier của ứng dụng và host SQL giữ nguyên.
- Chrome trên runner RAM hiện có: **6 cặp tài khoản/trang, 12 ảnh** desktop
  1440×1000/mobile390×844: đại diện và thành viên, mỗi người xem tất cả đợt,
  đợt đã chọn và Nguyện vọng. HTTP200, không lỗiJS, không tràn document; ba
  field chọn đề tài và focus chỉ mở cho đại diện, thành viên không có form.
  Có kiểm thêm chiều rộng720px; không gửi form nghiệp vụ. Host đã dừng/cổng đóng.
- Đã xem ảnh chưa chọn đợt và form đại diện trên desktop/mobile. Lượt này
  hoàn tất phần kiểm form đại diện/thành viên và CSS mobile còn chờ RAM ở
  [lượt giao diện trước](thesis-preferences-ui-20261201.md).
- Các kiểm tĩnh và `git diff --check` đạt; không chạy toàn bộ suite hoặc456hồi quy.

Log .NET ở Git root `.qa/test-results/thesis-round-scope-20261201/checks.log`.
Script Chrome/checkpoint12PNG mới ở workspace `.qa/thesis-preferences-20261201`:
`ram.json`, `ram.log`, `ram-Representative-*`, `ram-Member-*`.
Gallery `index.html` đã cập nhật, hiện gồm12cặp vai trò/trang,24ảnh, kết hợp
12ảnh lịch sử từ lượt SQL tổng hợp trước. Ảnh RAM mới là bằng chứng bản sửa
này; không coi ảnh shared cũ của trang tổng quan là ảnh sau sửa phạm vi.

RAM đầu1,38GiB, có lúc1,04GiB bị guard chặn trước kiểm; sau khi chủ dự án
giải phóng đạt1,87GiB chạy15kiểm và1,82GiB chạyChrome. Cuối1,99GiB;
C/F88,77/46,17GiB. Không còn kiểm liên quan bị chặnRAM. Output tiếp tục dùng
artifacts hiện có, không tạo thêm DB/bộoutput, không dọn dữ liệu nghiệp vụ.

Không sửa dữ liệu chính, schema, DbContext, GPA, mapping, chương trình, tín
chỉ hoặc danh sách học phần. Chủ dự án chọn tự khởi động lại website5107;
không tự dừng web. Bản mới đã build trong artifacts; cần khởi động lại bằng
binary mới để nạp service/Razor. Chưa xác minh runtime5107 sau lần khởi động
lại do chủ dự án thực hiện. Hai README cập nhật riêng, không stage/commit/push.
