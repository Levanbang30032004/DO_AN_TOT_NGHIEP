# Đối chiếu tuyển dụng thực tập — 03/12/2026

Chẩn đoán SQL chỉ đọc trên `DO_AN_TOT_NGHIEP`, lấy mẫu lúc 11:34 giờ Việt Nam.
Không thay hạn tin, xét duyệt, tiếp nhận học phần hoặc gửi thông báo trên main.

| Tin | Công ty / Employer | Đợt / khoa | Trạng thái | Hạn ứng tuyển UTC+7 | Nguyên nhân không xuất hiện bên sinh viên |
| --- | --- | --- | --- | --- | --- |
| #1 — `[TEST_S2_20261121] Vi tri thuc tap minh hoa` | CompanyId 334 / EmployerUserId 334, hợp lệ | #1 / khoa #2 | Approved | 28/11/2026 23:59 | Đợt Closed, tin hết hạn; chỉ tiêu 1 đã có 1 phân công. Không có học phần chính thức của đợt này. Giữ nguyên lịch sử. |
| #2 — `Kĩ Sư` | HQC, CompanyId 14 / EmployerUserId 14, xác minh Approved, tài khoản hoạt động có vai trò Employer | #5 / khoa #1 | Approved | 02/12/2026 11:40 | Hạn của chính tin đã hết. Đợt #5 vẫn Open; gia hạn đợt không tự gia hạn từng tin. Chỉ tiêu còn 5/5, chưa có hồ sơ ứng tuyển. |

Tổng cộng hai tin: Approved 2; Pending/Rejected/Closed đều 0. Tất cả liên kết
CompanyId → EmployerUserId hợp lệ; CompanyId là mã hồ sơ doanh nghiệp, không
được mặc định đồng nhất với UserId. Đợt #1–#4 hiện Closed, không có đăng ký
học phần chính thức; đợt #5 có 321 Enrolled, 318 GPA hợp lệ và đúng chương
trình/phạm vi, ba thiếu GPA. Không dùng đăng ký khóa luận thay thực tập.

## Nguyên nhân thiếu thông báo

- Tin #2 được tạo 01/12/2026 23:45:40, duyệt 23:46:14 (UTC+7).
- Batch #1/phạm vi #9 được xác nhận 02/12/2026 22:38:52, sau hạn tin 11:40.
- Lúc duyệt tin, chưa có đăng ký học phần chính thức để xác định người nhận.
  Luồng cũ chỉ gửi tin mới ngay lúc duyệt, không tự gửi bù sau khi học vụ thay đổi.
- Tin #2 có hai thông báo chờ duyệt cho hai Admin, một thông báo chờ duyệt
  cho Employer và một kết quả xét duyệt cho Employer; không có thông báo tin
  tuyển cho Student. Tin #1 không có thông báo vị trí trong dữ liệu hiện tại.
- Không thể giải quyết bằng sửa số trên chuông: SQL không có thông báo tương
  ứng cho sinh viên. Thông báo mở đợt là sự kiện riêng, không chứng minh đã
  được cấp quyền ứng tuyển.

Hai lượt truy vấn chẩn đoán có timeout khi RAM khoảng 1 GiB. Sau khi tách
truy vấn con thành SELECT nhỏ: SELECT 1 22 ms, tin tuyển 46 ms, tổng đợt
237 ms; không thấy request/blocking còn chạy tại thời điểm lấy mẫu sau đó.
Đây là số đo chẩn đoán, chưa thay cho kiểm login/Chrome sau sửa.

## Thay đổi mã nguồn

- Thông báo tin mới nêu doanh nghiệp, vị trí, hạn ứng tuyển và liên kết chi tiết.
- Admin xem số tin Pending; doanh nghiệp thấy giải thích chờ duyệt, hết hạn
  và việc sửa tin phải duyệt lại. Student tìm theo tên tin/doanh nghiệp/địa điểm,
  xem tin theo khoa/lịch; nút ứng tuyển kiểm cả học vụ, chỉ tiêu, hồ sơ đã nộp
  và phân công đã có. Trường hợp thiếu học phần có hướng dẫn liên hệ nhà trường.
- `/Admin/InternshipRounds/PositionAnnouncements/{id}` là bản xem trước chỉ đọc.
  Admin xác nhận riêng qua POST mới gửi bổ sung cho người hiện đủ điều kiện.
  Token gắn Admin/tin/phiên bản/tập người nhận, có hạn 15 phút; xác nhận kiểm
  lại trong transaction Serializable và khóa ghi hiện có. Biên nhận trong
  AuditLogs, không đổi schema. Không gửi lại cho người đã nhận, kể cả đã đọc.
- Không gửi tin chưa duyệt, hết hạn, đủ chỉ tiêu, ngoài lịch, doanh nghiệp mất
  quyền; không gửi cho người sai khoa, thiếu GPA/học phần, đã ứng tuyển hoặc
  đã có phân công trong đợt. Không ghi thông báo từ Student GET hay tự bật worker.
- Không tự gửi bù trên main. Sau khi tiếp nhận học phần hoặc cập nhật học vụ,
  Admin chủ động mở bản xem trước khi tin vẫn còn hạn.

## Trải nghiệm bằng dữ liệu thật

1. Employer: `/Employer/Internships`. Với tin #2, chọn **Sửa và gửi duyệt lại**,
   nhập hạn mới có căn cứ trong lịch đợt #5 (hiện kết thúc 05/12/2026 23:59).
   Lượt kiểm này chưa thay hạn đó. Lưu tin sẽ về Pending và báo Admin.
2. Admin: `/Admin/InternshipRounds/Positions`, xem Pending và chi tiết, duyệt
   khi nội dung/hạn hợp lệ. Employer nhận kết quả; Student hiện đủ điều kiện
   nhận tin mới. Không tự duyệt tin chỉ vì muốn trình diễn.
3. Nếu tin được duyệt trước khi học vụ sẵn sàng, Admin chọn **Xem trước thông
   báo bổ sung**, kiểm số người nhận rồi xác nhận. Tin #2 hiện đã hết hạn nên
   bản xem trước chủ động chặn gửi.
4. Student: `/Student/Internships?roundId=5`; tìm vị trí/doanh nghiệp, mở chi
   tiết và **Nộp hồ sơ ứng tuyển** khi đủ điều kiện. CV PDF tối đa 5 MB hoặc CV
   mặc định; không dùng báo cáo đồ án làm CV nếu không có nội dung phù hợp.
5. Employer: `/Employer/Internships/Applications`, xem CV, tiếp nhận/từ chối
   kèm lý do. Tiếp nhận tạo phân công; từ chối giữ lịch sử hồ sơ.
6. Student: `/Student/Internships/Applications`, xem kết quả; hồ sơ đã tiếp nhận
   tiếp tục tại `/Student/Internships/Placements`. Chuông và `/Notifications`
   hiển thị sự kiện đúng tài khoản; đánh dấu đọc không làm mất lịch sử.

## Kết quả đã kiểm

- Build cuối web và runner: 0 lỗi, 0 cảnh báo, 23,51 giây. Dùng một thư mục
  artifacts, không chạy hồi quy toàn hệ thống.
- Native SQL tổng hợp: 27/27 đạt; main TestServer SELECT-only: 11/11 đạt.
  Kiểm Native bao gồm tiếp nhận học phần tổng hợp, duyệt tin trước khi học vụ
  sẵn sàng, xem trước/gửi bổ sung, xác nhận lặp không tạo thông báo trùng,
  thiếu GPA, CV riêng tư, tiếp nhận/từ chối, tin đủ chỉ tiêu và hết hạn.
- Chrome tổng hợp: 42 mục đạt qua checkpoint liên tiếp, giữ các bước đã đạt.
  Employer tạo tin bằng form, Admin duyệt, Student nhận thông báo và ứng tuyển
  bằng PDF, Employer tải CV và từ chối/tiếp nhận, Student xem cả hai kết quả.
  Có kiểm desktop/mobile, chuông chưa đọc và biểu mẫu CV khóa khi đã phân công.
- Chrome tại localhost:5107/main: 32/32 đạt trên ba vai trò được phép; chỉ
  xem dữ liệu, chặn mọi POST nghiệp vụ trong runner. Tin thật #2 vẫn hết hạn,
  không xuất hiện cho Student; Admin/Employer thấy nguyên nhân. Bản xem trước
  bổ sung của #2 bị chặn đúng lý do, không có nút xác nhận gửi.
- Thời gian POST đăng nhập đến trang tuyển dụng trên main, mỗi vai trò một
  lượt: Admin 2.991 ms, Employer 459 ms, Student 585 ms. Lượt Admin đầu gồm
  chi phí tải ban đầu; đây không phải kết quả benchmark tải đồng thời.
- Log host main cuối: 0 SQL command failures, 0 SQL timeout; các lượt Chrome
  tổng hợp cuối cũng ghi 0 SQL timeout. Giữ lại chẩn đoán timeout ban đầu.
  Không tăng timeout, sửa SQL Server hoặc bỏ kiểm phiên/quyền.
- SHA256 của 10 bảng Users, Students, Companies, InternshipPositions,
  InternshipRounds, CourseEnrollments, CourseEnrollmentBatches,
  InternshipApplications, InternshipPlacements và Notifications trước/sau
  kiểm main giống nhau. Không đổi GPA, mật khẩu, hạn tin hoặc dữ liệu main.
- RAM trước build cuối 2,37 GiB, sau bàn giao 1,90 GiB. C/F cuối 91,83/43,10
  GiB trống. Host kiểm chính và host tổng hợp đã dừng; cổng 5107 trống.

Kiểm ghi chỉ dùng database tổng hợp hiện có, hồ sơ/chương trình/doanh nghiệp
tổng hợp đã có. Đợt tổng hợp #208, phạm vi #222, ba sinh viên tổng hợp (hai
đạt GPA, một thiếu GPA); tin #4–#7 và hồ sơ kiểm được giữ để đối chiếu.
Không reset fixture, tạo database/tài khoản hoặc đưa dữ liệu này sang main.

Trong lúc kiểm, runner ban đầu giả định thông báo luôn ở trang đầu và đếm
cả link/nút trong chuông. Đã sửa runner để kiểm phân trang và đúng biểu mẫu.
Employer tổng hợp có 40 thông báo từ các mốc thời gian kiểm thử tương lai;
thông báo ứng tuyển đã có trong SQL nhưng nằm sau trang đầu. Không sửa lịch sử
hoặc thay đổi quy tắc sắp xếp thông báo của ứng dụng để làm kiểm đạt.

Kết quả/checkpoint riêng trong workspace `.qa/recruitment-20261203` và trong
Git root `.qa/test-results/recruitment-20261203`. Tài khoản sử dụng từ kho
bàn giao cục bộ đã được phép; không công khai mật khẩu hoặc sao chép dữ liệu
thật vào fixture. Chủ dự án tự nghiệm thu nghiệp vụ và tự commit/push.

## Chạy bản mới

Tại `F:\DO_AN_TOT_NGHIEP\source\DoAnTotNghiep`:

```powershell
dotnet run --no-build --no-restore --artifacts-path artifacts
```

Mở `http://localhost:5107/Account/Login`, dùng các tài khoản đã được cấp và
làm theo luồng ở phần trên. Tin #2 cần doanh nghiệp tự sửa hạn có căn cứ rồi
Admin duyệt lại nếu muốn tiếp tục tuyển. Chưa thay hạn hoặc gửi bù trên main.
