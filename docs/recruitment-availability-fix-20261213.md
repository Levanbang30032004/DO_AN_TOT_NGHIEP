# Sửa liên kết thông báo và khả năng xem tin tuyển — 13/12/2026

Đã sửa mã và kiểm riêng trên `DO_AN_STAGE1_TEST_STAGE3_20261128`, bổ sung
luồng Chrome Admin/Employer/Student và kiểm sau restart theo yêu cầu mới.
**Tác vụ không restart 5107, ghi main hoặc gửi bù thông báo trên main.**
Đối chiếu cuối lúc 20:30 ngày 13/12/2026 (UTC+7): phiên 5107 do chủ dự án
mở lúc 17:40, PID27432, binary Debug đã chứa các phương thức sửa lỗi.
Trạng thái “chưa nạp Debug” ở lượt đối chiếu trước đã được thay bởi bằng
chứng phiên mới này; không cần khởi động lại chỉ để lặp kiểm.

## Nguyên nhân trên main, chỉ đối chiếu bằng SELECT

Tại 17:18–17:36 ngày 13/12/2026 (UTC+7), Student Lê Văn Bằng #115 có
GPA 2,70, học phần thực tập #5 hợp lệ, đúng khoa/ngành/chương trình và GVHD
chính thức. Không có hồ sơ ứng tuyển hay bố trí thực tập. Hai tin mới #3/#4
đã duyệt, doanh nghiệp được xác minh, Employer hoạt động, Partnership=None
(được phép tuyển dụng), còn lần lượt 10/15 chỗ và hạn đến 15/12.

Tuy nhiên, `InternshipRounds.RegistrationStart` của đợt #5 đang lưu
`2026-12-13T16:42:00 UTC`, tức **23:42 ngày 13/12/2026 tại Việt Nam**.
Hạn đăng ký đợt là 23:59 ngày 15/12. Tin #3/#4 được duyệt lúc 17:00/17:08,
đều trước giờ mở. `Positions(actor)` và `RecruitmentAnnouncementService`
chặn đúng lịch; không phải lỗi GPA hoặc Partnership=None. Không dời lịch
hoặc bỏ điều kiện để đưa hai tin vào danh sách sớm. Sau giờ mở, danh sách
tự đánh giá lại; thông báo bổ sung cần Admin xem trước/xác nhận, không có
job tự gửi bù tại giờ mở hoặc ghi thông báo khi Student GET.

Thông báo #2780 ngày 03/12 của Student dẫn tới tin #2. Tin này đã Closed,
hạn kết thúc 05/12; Student chưa có hồ sơ ứng tuyển tại đây. `DetailsAsync`
từ chối đúng bằng 404. Trang trắng do `InternshipControllerBase` chuyển
ngoại lệ nghiệp vụ thành `ContentResult text/plain`.

Bằng chứng cục bộ: `.qa/test-results/recruitment-availability-20261213/`
gồm các truy vấn trong `read-main.ps1`, JSON sinh viên, tin, đăng ký học
phần, thông báo và audit lịch/duyệt. Các tệp chỉ chứa kết quả SELECT, không
có lệnh ghi main hoặc thông tin đăng nhập.

## Thay đổi

- `StudentInternshipsController.Position` bắt riêng 403/404 và trả Razor
  navy/mint qua `InternshipControllerBase.UnavailablePosition`, giữ status.
  Không đọc lại tin để lấy tên/lý do nội bộ, không tiết lộ doanh nghiệp/nội
  dung ngoài phạm vi. Có đường về tuyển dụng, thông báo và hồ sơ ứng tuyển.
  Giữ nguyên `DetailsAsync` và ngoại lệ đọc lịch sử hồ sơ của chính Student.
- `InternshipRecruitmentService.Lists` bổ sung thời gian đăng ký vào projection
  đợt của Student. Danh sách giải thích giờ mở khi chưa tới hạn; vẫn giữ
  toàn bộ bộ lọc, quyền, thời hạn và kiểm học vụ hiện tại.
- Đưa chức năng thông báo bổ sung đã có vào danh sách và chi tiết tin của
  Admin. Giữ GET xem trước và POST xác nhận, CSRF, phiên bản, hạn token,
  fingerprint người nhận, transaction/lock và biên nhận chống gửi trùng.
- `RecruitmentAnnouncementService` giải thích giờ mở, làm mới nguồn học vụ
  theo request và chặn công ty Suspended. `NotificationRecipientResolver`
  kiểm thêm ngành mục tiêu, tin được duyệt/còn hạn, doanh nghiệp hợp lệ và
  chỉ tiêu dùng chung. Không dùng Partnership=Active làm điều kiện tuyển
  dụng; None tiếp tục hợp lệ. Khi duyệt ban đầu, resolver nhận trạng thái
  Approved đang được xử lý trong transaction trước SaveChanges, tránh đọc
  nhầm trạng thái Pending cũ trong SQL.

## Kiểm thử đúng phạm vi

Release build: 0 lỗi, 0 cảnh báo. Không chạy lại toàn bộ FIXLAB.

- 31 ca SQL/HTTP: trước/sau giờ mở bằng TimeProvider; HTML404 và không lộ
  nội dung; hai tin mới trên fixture; học vụ/GPA/khoa/ngành; gửi bổ sung qua
  Controller đến SQL; gửi lại cùng request không tạo trùng; CSRF; quota;
  Suspended; tin hết hạn; lịch sử ứng tuyển; bảo toàn thông báo và dữ liệu cũ.
- 5 ca riêng: đóng một tin mới của chính bộ kiểm khi còn hạn, trả HTML404,
  giữ thông báo, từ chối Student đang đăng nhập truy cập preview Admin, và
  đối chiếu hàng SQL có trước.
- 9 ca Chrome: HTML404 tại 1440/1366/1024; quay về thông báo; hai tin đã duyệt
  hiện trong giờ mở; không lộ tin Suspended; hồ sơ cũ vẫn đọc được nhưng
  không cho nộp lại; liên kết Admin đến preview có số người nhận thực tế.
  Không lỗi JavaScript/CSS, không tràn toàn trang.

Tái sử dụng fixture #217, tài khoản, GPA, enrollment và lịch có sẵn. Chỉ thêm
hai tin tổng hợp #63/#64 bằng service và các thông báo tương ứng. Gửi bổ sung
#63 và duyệt trong giờ mở #64 đều lưu thật; sau đó đóng riêng #64 để kiểm
liên kết tin Closed. Không reset hoặc sửa hàng lịch sử; các hàng có trước
được so toàn bộ giá trị và khớp. Không sao chép dữ liệu thật sang test.
Toàn bộ 214 tệp nghiệp vụ/event/keys khớp. Host Chrome chỉ đọc trên 5127 đã
dừng theo manifest. PID25104 là phiên main ở lượt kiểm trước; phiên 5107
cuối lượt bổ sung là PID27432 do chủ dự án mở, không được restart bởi tác vụ.

Kết quả: `native-results.json` (31), `closed-link-results.json` (5),
`chrome-results.json` (9), `chrome-preservation.json`, `main-after.json`.
Ảnh: `student-unavailable-1440.png`, `student-unavailable-1366.png`,
`student-unavailable-1024.png`, `student-available-jobs.png`,
`student-existing-application-history.png`, `admin-supplement-preview.png`.

## Cách xem và cập nhật binary khi có thay đổi nguồn tiếp theo

Từ thư mục `source/DoAnTotNghiep`, sau khi tự dừng 5107:

```powershell
.\scripts\build-local-debug.ps1
dotnet run --no-build --no-restore --launch-profile http
```

`build-local-debug.ps1` giữ guard RAM/dung lượng, từ chối ghi binary khi còn
host Debug và không tự đóng ứng dụng. Không dùng DLL cũ với `--no-build`.

1. Student mở `/Notifications`, vào tin cũ #2: nhận trang hướng dẫn HTML404.
2. `/Student/Internships?roundId=5` giải thích giờ mở trước 23:42, sau đó
   hiển thị tin còn hợp lệ theo điều kiện thực tế. Không tự sửa lịch.
3. Admin mở `/Admin/InternshipRounds/Positions?roundId=5`, chọn **Thông báo
   bổ sung** của tin #3 hoặc #4. Trước giờ mở sẽ bị chặn và nêu thời gian;
   sau giờ mở có thể xem số người mới đủ điều kiện, rồi tự quyết định xác
   nhận gửi. Tác vụ này chưa gửi trên main.

Main cuối lượt: 40 bảng nghiệp vụ, 369 cột, 22 trigger, 1 sequence; 318
phân công chính thức, ba thiếu GPA chưa phân công, khóa luận #2 Draft,
GPA Student 2,70, 318 thông báo tin #2 giữ nguyên; #3/#4 vẫn 0 thông báo.
Không thay schema, lịch, GPA, dữ liệu main, cấu hình hoặc trạng thái nghiệm
thu; không stage/commit/push.

## Luồng thông báo đã kiểm bổ sung lúc 20:24–20:25 (UTC+7)

Không viết lại hệ thống thông báo. Đã đọc `NotificationEvents`,
`NotificationWriter`, `NotificationService`, `NotificationRealtimeDispatcher`,
`NotificationHub` và JavaScript hiện có: ghi Notifications cùng transaction
nghiệp vụ, commit xong mới phát `NotificationsChanged` tới đúng UserId.
SignalR chỉ báo có thay đổi; nội dung và số chưa đọc được giao diện lấy từ
SQL qua `/Notifications/Summary`. Cookie và phiên được kiểm ở Hub; client
không được chọn UserId hoặc gửi nội dung cho người khác. Không phát hiện
lỗi cần sửa trong Hub/JavaScript, nên giữ nguyên các thành phần này.

Hai tin main #3/#4 chưa có hàng Notifications cho Student. Do đó vấn đề tại
thời điểm chẩn đoán là **không tạo lời mời vì chưa tới lịch**, không phải
SignalR làm mất những thông báo đã lưu. Không có cơ chế tự gửi bù vào giờ mở.

Chrome thật dùng tài khoản và fixture #217 sẵn có, một tin tổng hợp mới
`[TEST RECRUITMENT REALTIME 20261213] Kỹ sư phần mềm` (#65), không đổi GPA,
lịch hoặc hồ sơ cũ. TimeProvider riêng ở host kiểm là 21/12/2026 19:24
(UTC+7), nằm trong lịch đã lưu của fixture; không đổi đồng hồ máy/SQL.

| Thao tác qua giao diện | Kết quả thực tế đối chiếu SQL/Chrome |
|---|---|
| Employer #982 gửi biểu mẫu đăng tin | Tin #65 Pending; 24 thông báo cho các Admin hoạt động; Admin #595 nhận badge/inbox ngay, không tải lại |
| Chưa duyệt | Student #706 chưa được mời, bộ đếm không tăng |
| Admin duyệt | Tin Approved; một thông báo kết quả duyệt cho Employer; lưu 18 lời mời Student đúng khoa/ngành |
| Student #706 giữ trang thông báo đang mở | Nhận sự kiện SignalR và badge/inbox mới sau 1,17 giây, không reload |
| Student #684 chưa đăng nhập khi duyệt | Có hàng SQL và thấy lời mời khi đăng nhập sau đó |
| Student thiếu GPA/đã có bố trí/chưa có học phần | Không được mời; badge của tài khoản thiếu GPA không đổi |
| Lặp POST duyệt bằng request cũ | HTTP409; số và nội dung các hàng thông báo không đổi |
| Student nhấn lời mời | Mở đúng tin #65 được phép; tải CV và nộp biểu mẫu thật |
| Kiểm sau ứng tuyển | Application #37 của Student #706 ở trạng thái Pending; thông báo Employer #23344 lưu SQL; chưa tạo placement hoặc giữ chỗ |
| Khởi động lại đúng host 5127 | Tin, hồ sơ, toàn bộ thông báo scoped khớp trước restart; bốn phiên Admin/Employer/Student online/offline xem được thông báo đã lưu; không POST lại nghiệp vụ |

Hai thông báo Employer trỏ cùng chi tiết tin #65 là hai sự kiện khác nhau:
“Tin tuyển đang chờ duyệt” và “Kết quả xét duyệt tin tuyển”, mỗi sự kiện một
hàng. Thông báo hồ sơ mới #23344 trỏ danh sách hồ sơ. SELECT cuối xác nhận
0 người nhận Student trùng, 0 người nhận sai khoa/ngành, 18 lời mời, một
hồ sơ và 0 placement của tin này.

Kết quả mới: `chrome-chain.json` **18/18**, `chrome-restart.json` **7/7**,
không exception JavaScript hoặc lỗi tải CSS/static asset. Tái sử dụng 36 ca
SQL/HTTP và 9 ca Chrome desktop1440/1366/1024 đã đạt, không chạy lại FIXLAB.
Ca 404 trong chuỗi mới dùng ID không tồn tại; tin thực tế Closed/hết hạn
và quyền đọc lịch sử đã được kiểm riêng trong 36+9 ca trước đó.

### Phân biệt điều kiện xem, nhận lời mời và ứng tuyển

Danh sách/chi tiết Student có thể hiện tin đúng khoa/ngành trong lịch dù
Student chưa đủ học vụ, đã có bố trí hoặc tin hết chỗ. Giao diện khi đó
giải thích lý do và không cho nộp mới. Lời mời yêu cầu thêm GPA2–4, học phần
chính thức, chưa ứng tuyển tin đó/chưa có bố trí và còn chỗ. POST ứng tuyển
kiểm lại điều kiện trong transaction/khóa chỉ tiêu. Không nới các guard.

Đã đối chiếu GVHD: main Student #115 có GVHD #1333. Fixture #217 có 24 người
có GVHD và ba người đồng thời thiếu GPA/chưa có GVHD (#976–#978); cả ba
không được mời. Theo mã/chính sách tuyển dụng chủ động hiện hành,
`CourseEnrollmentEligibility` không lấy thiếu GVHD làm điều kiện từ chối
độc lập trước khi nộp hồ sơ; luồng nguyện vọng/phân bổ mới có guard GVHD
riêng. Không tự đặt thêm chính sách chặn ứng tuyển vì thiếu GVHD. Bộ fixture
này chưa có người đủ GPA/học phần nhưng chỉ thiếu riêng GVHD, nên không
khẳng định đã chạy ca UI cô lập cho tình huống đó; đối chiếu nguồn và SQL
được ghi rõ, không sửa hồ sơ/GPA để tạo tình huống giả.

## Hai tin main và danh sách trình duyệt trước khi gửi bổ sung

Đọc SQL lúc 20:13 và kiểm bảo toàn cuối lúc 20:30 ngày13/12 (UTC+7):

| Tin | Chỉ tiêu còn | Hạn ứng tuyển tại Việt Nam | Đủ điều kiện ngay lúc đọc | Đã nhận | Dự kiến sau giờ mở nếu dữ liệu không đổi |
|---|---:|---|---:|---:|---:|
| #3 Kĩ Sư Máy Tính | 10 | 15/12/2026 16:38 | 0 | 0 | 318 người mới |
| #4 Kĩ Sư Công Nghệ Thông Tin | 15 | 15/12/2026 17:02 | 0 | 0 | 318 người mới |

Hai danh sách dự kiến đều có Student #115. Đây là **318 người cho mỗi tin,
tương ứng 636 thông báo cho cùng tập 318 người**, không phải 636 sinh viên.
Danh sách chỉ được đánh giá giả định tại giờ mở16:42:01 UTC để trình duyệt,
không thay lịch, không gửi SQL và không cam kết danh sách bất biến. Ba người
thiếu GPA vẫn bị loại. CSV có mã/tên/GPA/trạng thái đã nhận được giữ riêng
ngoài Git, ACL riêng tại workspace:

- `.qa/recruitment-audience-20261213/position-3.csv`
- `.qa/recruitment-audience-20261213/position-4.csv`

**Cần chủ dự án phê duyệt trước mọi thao tác gửi bổ sung main.** Sau 23:42,
Admin mở danh sách tin của đợt #5, chọn “Thông báo bổ sung” ở từng tin và
đối chiếu preview hiện tại. Service kiểm lại toàn bộ điều kiện, fingerprint
và người chưa nhận tại lúc xác nhận; không dùng CSV thay bộ kiểm nghiệp vụ,
không gửi lại cho người đã nhận. Không tự điều chỉnh lịch, chạy SQL bù hoặc
tạo job gửi tự động trong tác vụ này.

## Mã nguồn và công cụ kiểm bổ sung

Các file ứng dụng sửa đúng phạm vi: `StudentInternshipsController.cs`,
`InternshipControllerBase.cs`, `InternshipRecruitmentService.Lists.cs`,
`InternshipViewModels.cs`, `RecruitmentAnnouncementService.cs`,
`NotificationRecipientResolver.cs`; view `Positions`, `Position`,
`PositionAnnouncements`, mới `PositionUnavailable` và CSS
`internship-unavailable.css`. Giao diện chi tiết Position/CSS đã có của lượt
trước được giữ, không thiết kế lại hệ thống hoặc đổi entity/mapping.

Bộ kiểm: `tests/Gv03.Checks/RecruitmentAvailabilityChecks.cs`,
`RecruitmentRealtimeHost.cs`, `RecruitmentMainAudience.cs`, các nhánh CLI ở
`Program.cs`; `scripts/start-recruitment-realtime.ps1`,
`stop-recruitment-realtime.ps1`, `check-recruitment-realtime.cjs`.
Host chỉ nối đúng DB tổng hợp, chỉ cho POST tạo/duyệt/ứng tuyển tin tổng hợp
có nhãn riêng thuộc đợt217; giữ CSRF, quyền và guard SQL. Phần đọc danh sách
main dùng interceptor chỉ đọc và DataProtection tạm trong RAM, không tạo
keys main. Receipt ràng buộc mã nguồn/binary; không bỏ bảo vệ để chạy.

Thư mục bằng chứng tại Git root:
`.qa/test-results/recruitment-realtime-20261213/` gồm `main-audience.json`,
`main-runtime-final.json`, `main-final.json`, `sql-final.json`,
`evidence-after-chain.json`, hai kết quả Chrome, build/receipt và biên nhận
`preservation-*.json`. Lượt login đầu tiên bị timeout chờ tải trang đã được
giữ ở `failure.json`; lượt chạy hoàn chỉnh sau đó và restart đều đạt. Không
xóa bằng chứng lỗi hoặc dùng nó làm kết quả của lượt đã đạt.

## URL, ảnh và hướng dẫn ba vai trò

Website main của chủ dự án vẫn ở **http://localhost:5107**; tác vụ không sở
hữu hoặc tắt phiên này. Đường dẫn để kiểm bằng tài khoản thật hiện có:

1. Student: `/Notifications`, nhấn thông báo cũ của tin #2 để xem HTML404;
   vào `/Student/Internships?roundId=5` để xem giờ mở và các tin hợp lệ khi
   đã trong lịch. Không có thao tác sửa GPA/lịch.
2. Admin: `/Admin/InternshipRounds/Positions?roundId=5`; mở tin #3/#4 hoặc
   “Thông báo bổ sung” để xem lý do chặn trước giờ mở. Chưa xác nhận gửi nếu
   chưa được chủ dự án phê duyệt riêng.
3. Employer: `/Employer/Internships`, xem trạng thái tin và `/Notifications`
   để xem kết quả duyệt. Không đăng lại hai tin để lặp kiểm.

Host tổng hợp đã **dừng** sau lượt chụp/kiểm. Khi cần xem lại dữ liệu đã lưu,
từ `F:\DO_AN_TOT_NGHIEP\source\DoAnTotNghiep`:

```powershell
.\scripts\start-recruitment-realtime.ps1
# http://localhost:5127/Account/Login
# Kết thúc xem:
.\scripts\stop-recruitment-realtime.ps1
```

Script yêu cầu RAM≥1,8GiB, C/F≥21GiB, cổng5127 trống và đúng receipt; không
đóng ứng dụng khác hay thay 5107. Không chạy lại chuỗi tạo/duyệt/ứng tuyển
chỉ để xem bằng chứng. Đăng nhập lần lượt bằng tài khoản cục bộ sẵn có:
Admin/Employer trong workspace `.qa/fixlab10/logins.json`, Student online
với vai trò fixture `RejectedStudent` trong `.qa/fixlab07/logins.json`,
Student offline từ `.qa/fixlab03-workflow-20261208/logins.json`. Mật khẩu
không được chép vào tài liệu/Git. Trên host tổng hợp:

- Admin: `/Admin/InternshipRounds/Positions?roundId=217&search=RECRUITMENT%20REALTIME`
- Employer: `/Employer/Internships/Position/65` và `/Notifications`
- Student: `/Notifications`, `/Student/Internships/Position/65` và
  `/Student/Internships/Applications` (Student online đã nộp, không nộp lại).

Ảnh Chrome thật trong thư mục bằng chứng: `admin-pending-notice.png`,
`employer-approved-notice.png`, `student-live-notice.png`,
`student-offline-login.png`, `student-application-saved.png`,
`student-unavailable.png`, và `restart-admin/employer/online/offline.png`.
Các ảnh tổng hợp hiển thị ngày nghiệp vụ của TimeProvider, không phải ngày
hiện tại của máy hoặc dữ liệu main.

## Bảo toàn cuối lượt

Main SELECT cuối: 40 bảng nghiệp vụ/369 cột/22 trigger/1 sequence; 318 GVHD
chính thức, ba thiếu GPA chưa phân công, khóa luận2 Draft, GPA #115=2,70;
318 thông báo lịch sử tin #2 còn nguyên, tin #3/#4 vẫn0. Hash toàn bộ hàng
main và hàng shared có trước khớp qua từng phiên. 214 tệp cũ giữ hash, chỉ
thêm một CV tổng hợp do nộp thật; sau restart215 tệp khớp, không thêm tệp.
Giữ toàn bộ event/keys/binding và fixture216/217/08, không thay schema/điểm.

Host5127 đã dừng đúng PID14408/manifest; 5107 vẫn PID27432. Cuối lượt RAM
2,13GiB, C90,81GiB/F42,63GiB; giữ nguyên guard và ứng dụng của chủ dự án.
Không bật luồng lưu trữ mới main, không đổi trạng thái nghiệm thu FIXLAB,
không stage/commit/push. Phần còn chờ là quyết định gửi bổ sung hai tin main,
không phải lỗi giao diện hoặc thông báo SQL còn chưa xử lý.
