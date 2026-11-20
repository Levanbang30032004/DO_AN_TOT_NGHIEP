# Đồ án tốt nghiệp — Lê Văn Bằng

Website quản lý thực tập và khóa luận tốt nghiệp. ASP.NET Core MVC .NET 10, EF Core 10, SQL Server; Boldo cho trang công khai/tài khoản, Gentelella cho dashboard.

**Quy ước GitHub — 20/11/2026:** theo yêu cầu của chủ dự án, mỗi ngày khi hoàn tất công việc phải cập nhật README theo kết quả thực tế, commit và push các thay đổi thuộc tác vụ lên [repo đồ án](https://github.com/Levanbang30032004/DO_AN_TOT_NGHIEP), rồi báo đường dẫn commit sau khi xác minh đẩy thành công. Quy ước đã được lưu vào hai file `AGENTS.md` ở workspace và ứng dụng để áp dụng các phiên sau. Git root nằm tại `source/DoAnTotNghiep`; cần cập nhật cả README workspace này và README tại Git root, đối chiếu để giữ các chỉnh sửa riêng có sẵn. Chỉ đưa code/tài liệu phù hợp lên GitHub; dữ liệu SQL, thông tin đăng nhập và bản sao lưu vẫn lưu riêng tại máy.

**Quy ước ghi chú công việc — 15/11/2026:** theo yêu cầu của chủ dự án, từ nay ghi kết quả thay đổi, file liên quan, kiểm thử và phần còn thiếu ngay trong `README.md` này để dễ tìm. Không tự lưu thêm ảnh chụp, bản preview hoặc báo cáo riêng khi chưa được yêu cầu. Vẫn thực hiện kiểm thử phù hợp và báo kết quả ngắn gọn trong cuộc trò chuyện.

**Quy tắc chạy website khi làm việc — 15/11/2026:** sau khi kiểm thử, phải dừng đúng tiến trình ứng dụng do mình khởi chạy và xác nhận các cổng kiểm thử đã được giải phóng. Dừng shell hoặc kết thúc lượt làm việc chưa bảo đảm tiến trình con ASP.NET Core đã dừng. Chỉ giữ website chạy khi chủ dự án yêu cầu rõ; thông báo trạng thái chạy/dừng khi bàn giao. Trước khi build/chạy lại, kiểm tra phiên cũ và nhận diện bằng PID, đường dẫn project; không dừng hàng loạt mọi tiến trình `dotnet` hoặc ứng dụng khác. Ưu tiên TestServer hoặc bản chạy kiểm thử tách biệt, luôn dọn tiến trình sau khi dùng.

## Kiểm tra SQL Server và phương án DEMO — 20/11/2026

**Trạng thái: chỉ kiểm tra và đề xuất, chờ chủ dự án duyệt.** Số liệu đọc lúc **20/11/2026 23:40:03 (UTC+7)**. Trong nhiệm vụ này chỉ dùng truy vấn SELECT; không INSERT/UPDATE/DELETE, không tạo/sửa/xóa database hoặc schema, không đổi connection string, không migration/scaffold/seed, không chạy website hay bộ kiểm tra có ghi. Phần cập nhật GPA ngày 20/11 ở mục khác là tác vụ trước đã được yêu cầu riêng, không phải hoạt động của lượt kiểm tra này.

### 1. Đích kết nối và phạm vi kiểm tra

- SQL Server thực tế: **`DESKTOP-MBJNK14`**, instance mặc định **`MSSQLSERVER`**; database **`DO_AN_TOT_NGHIEP`**.
- SQL Server Developer Edition 64-bit, phiên bản **`16.0.1000.6`**, compatibility level **160**; collation **`SQL_Latin1_General_CP1_CI_AS`**, recovery **FULL**. Database hiện cho phép ghi, nhưng phiên rà soát này chỉ gửi SELECT; ApplicationIntent=ReadOnly là gợi ý kết nối, không phải cơ chế cấp quyền chỉ đọc độc lập.
- Đích lấy từ DefaultConnection của dự án; appsettings.Development không ghi đè kết nối, không thấy biến môi trường ghi đè ConnectionStrings/Internship trong phiên công cụ. Không in connection string hoặc thông tin xác thực. Đây là cấu hình dự án/phiên rà soát, không phải xác nhận mọi biến môi trường riêng của một website đang chạy.
- Có **30 bảng nghiệp vụ, 236 cột, 30 PK, 52 FK, 50 CHECK, 65 index vật lý** trong các bảng nghiệp vụ. Trong 65 index có 30 PK, 30 UNIQUE khác và 5 index không UNIQUE. Có thêm `dbo.sysdiagrams` của SSMS, 2 bảng hệ thống khả kiến và 36 bảng nội bộ do SQL Server quản lý.
- Đã đọc hai AGENTS, README, toàn bộ entity/DbContext qua bộ dựng model offline, service tài khoản/danh mục/thực tập, dashboard, tài liệu nghiệp vụ hiện hành và script khởi tạo để đối chiếu. Không chạy script SQL trong database/archive, reference hoặc proposals.
- Kiểm tra đọc hiện trạng: **52/52 FK không có dòng mồ côi; 50/50 CHECK không có dòng vi phạm; 62 index UNIQUE gồm PK và sysdiagrams không có nhóm khóa trùng**. Không có FK/CHECK bị vô hiệu hoặc không được tin cậy; không có trigger bảng hay trigger cấp database trong metadata đọc được. Đây là kiểm tra dữ liệu hiện có, không phải bằng chứng cạnh tranh SQL Server cho dữ liệu tương lai.
- Đọc đối chiếu lại cuối lượt: số dòng của 31 bảng nghiệp vụ/phụ và metadata cấu trúc khớp giữa hai lượt đọc; không có thay đổi do nhiệm vụ này thực hiện.

### 2. Toàn bộ bảng, số dòng và mục tiêu DEMO

**Cột DEMO là số dòng dự kiến trong database DEMO mới, không phải số cần cộng vào database chính.** Hiện có **17 bảng nghiệp vụ rỗng**. Gói A phục vụ chức năng đang hoạt động; gói B là dữ liệu cho phần mới có schema/đọc thống kê, chỉ làm nếu được duyệt riêng. Số liệu và mối quan hệ cần được khóa lại trong manifest trước khi triển khai.

| Bảng dbo | Hiện có | DEMO mới dự kiến | Mục đích / dữ liệu còn thiếu |
| --- | --- | --- | --- |
| Departments | 1 | 3 | Khoa DEMO A/B/C; kiểm tra phạm vi khoa và liên kết ngành. |
| Majors | 1 | 4 | Ngành có mã DEMO riêng, phân bổ đúng ba khoa. |
| Classes | 7 | 6 | Lớp DEMO độc lập; không tái sử dụng bảy lớp K63 thật. |
| AcademicTerms | 1 | 3 | Học kỳ hiện hành, trước và sau; đúng một IsCurrent=1. |
| Roles | 4 | 4 | Admin, Student, Lecturer, Employer; tra bằng RoleCode. |
| Users | 321 | 76 | 2 Admin + 60 Student + 8 Lecturer + 6 Employer, hoàn toàn tổng hợp. |
| UserRoles | 321 | 76 | Mỗi tài khoản DEMO một role trong gói cơ bản, đúng hồ sơ tác nghiệp. |
| Students | 318 | 60 | 48 đủ điều kiện, 4 GPA dưới ngưỡng, 4 thiếu GPA, 4 thiếu tín chỉ; có tài khoản khóa để kiểm tra từ chối. |
| Lecturers | 1 | 8 | Đúng khoa; có hạn mức 0, 1 và lớn hơn; hướng dẫn/phản biện dùng người khác nhau. |
| Companies | 1 | 6 | 3 Approved hoạt động, 1 Approved nhưng tài khoản khóa, 1 Pending và 1 Rejected. |
| InternshipRounds | 0 | 6 | 1 Draft, 2 Open, 2 InProgress, 1 Closed; có hai khoa để thử đúng/sai phạm vi. |
| InternshipPositions | 0 | 24 | Approved/Pending/Rejected/Closed, tin hết hạn, tin đầy và tin còn chỉ tiêu; hơn 20 dòng cho danh sách quản trị/doanh nghiệp phù hợp. |
| InternshipApplications | 0 | 48 | 24 Pending, 12 Confirmed, 8 Rejected, 4 Withdrawn; CV riêng và lịch sử phù hợp từng trạng thái. |
| InternshipPlacements | 0 | 12 | Liên kết đúng 12 hồ sơ Confirmed; 10 Active, 1 Completed, 1 Dropped; để trống điểm cuối. |
| InternshipDiaries | 0 | 36 | Ba tuần cho mỗi phân công; có chưa xác nhận, doanh nghiệp xác nhận và giảng viên nhận xét. |
| InternshipReports | 0 | 24 | Outline/Midterm/Final, có nộp lại v2; Submitted/RevisionRequired/Approved, mỗi phiên bản một PDF thật. |
| ThesisRounds | 0 | 5 (gói B) | Draft/Open/InProgress/Defense/Closed; mốc thời gian và học kỳ nhất quán. |
| ThesisTopics | 0 | 12 (gói B) | 6 Approved, 3 Pending, 2 RevisionRequired, 1 Rejected; đề xuất bởi Lecturer hoặc Student DEMO hợp lệ. |
| ThesisGroups | 0 | 8 (gói B) | 2 Individual + 6 Group, có nhóm hình thành/đăng ký/đang làm/được bảo vệ/hoàn thành/không đạt. |
| ThesisGroupMembers | 0 | 24 (gói B) | 20 Active (8 Leader, 12 Member), 2 Invited, 2 Left; nhóm nhiều người có tối đa ba thành viên Active. |
| ThesisRegistrations | 0 | 18 (gói B) | 6 Approved, 8 Cancelled, 3 Pending, 1 Rejected; tối đa ba nguyện vọng và một Approved mỗi nhóm. |
| ThesisMilestones | 0 | 15 (gói B) | Ba mốc mỗi đợt; thứ tự và thời hạn phù hợp đợt. |
| ThesisSubmissions | 0 | 18, có điều kiện | 12 cặp nhóm/mốc có bài đầu + 6 bản nộp lại; chỉ đại diện nộp. Cần duyệt phương án file/endpoint khóa luận trước. |
| SubmissionFeedbacks | 0 | 16 + 8 có điều kiện | 16 phản hồi thực tập; thêm 8 phản hồi khóa luận khi có bài nộp hợp lệ. Mỗi dòng đúng một loại bài. |
| RubricTemplates | 4 | 4 | Enterprise, InternshipLecturer, ThesisSupervisor, ThesisReviewer; đúng module và mục đích. |
| RubricCriteria | 12 | 12 | Ba tiêu chí/mẫu, tổng trọng số mỗi mẫu 100%; thang tối đa 10. |
| Evaluations | 0 | 16 (gói B) | 12 phiếu thực tập cho 6 phân công x 2 người chấm, 2 phiếu nhóm và 2 phiếu cá nhân khóa luận. |
| EvaluationScores | 0 | 48 (gói B) | Ba điểm thành phần mỗi phiếu, cùng TemplateId với phiếu/tiêu chí; tính đúng TotalScore. |
| Notifications | 0 | 24 (gói B) | Thông báo DEMO có nội dung thực, đúng người nhận, URL nội bộ tồn tại hoặc NULL; hiện chưa có luồng thông báo đầy đủ. |
| AuditLogs | 651 | 1 + phát sinh thực | Một sự kiện áp dụng batch seed nếu có thay đổi, cộng audit phát sinh thực khi thao tác DEMO; không dựng lịch sử hành động của tài khoản thật. |

| Bảng phụ/hệ thống | Số dòng hiện tại | Phương án |
| --- | --- | --- |
| dbo.sysdiagrams | 1 | Bảng sơ đồ SSMS; không đưa vào seed hoặc EF. |
| sys.trace_xe_action_map | 22 | SQL Server quản lý; không seed. |
| sys.trace_xe_event_map | 139 | SQL Server quản lý; không seed. |

36 bảng nội bộ được liệt kê đầy đủ ở phụ lục; số dòng của chúng là ước lượng từ catalog, không phải COUNT_BIG trên nội dung bảng. Các catalog `sys.tables`, `sys.columns`, `sys.foreign_keys` là view hệ thống, không phải bảng nghiệp vụ cần làm đầy.

### 3. Dữ liệu có sẵn và phần bắt buộc giữ nguyên

**Tài khoản:** 321 Users đang hoạt động, 321 UserRoles, không có người dùng thiếu role. RoleId hiện tại: Student=1 (318), Lecturer=2 (1), Employer=4 (1), Admin=5 (1). Không có role tác nghiệp thiếu hồ sơ hoặc mã sinh viên/email trùng. Khoảng trống RoleId hợp lệ; không đánh lại số ID.

**K63:** đúng 318 Students, 318 Users liên kết đang hoạt động, thuộc 7 lớp CohortYear=K63; tất cả Student có role tương ứng. Không đọc hoặc công bố tên, email, mã sinh viên từng người, mật khẩu, hash hay token.

| Lớp K63 | Sinh viên / tài khoản hoạt động |
| --- | --- |
| 63K- CNTT CLC | 34 |
| 63K1 CNTT | 51 |
| 63K2 CNTT | 46 |
| 63K3 CNTT | 49 |
| 63K4 CNTT | 38 |
| 63K5 CNTT | 49 |
| 63K6 CNTT | 51 |

Danh mục hiện có: 1 khoa CNTT, 1 ngành Công nghệ thông tin (mã ngành 7480201), 7 lớp K63, 1 học kỳ 1 năm 2026–2027 (01/09/2026–31/01/2027, đang hiện hành). Có 1 Lecturer thuộc CNTT, hạn mức thực tập 15/khóa luận 8; 1 Employer Approved đang hoạt động và có người duyệt. Bốn rubric đang hoạt động, mỗi mẫu 3 tiêu chí, tổng trọng số từng mẫu đúng 100%.

**Điều kiện học vụ:** 318/318 đã có GPA 2,00–4,00 từ tác vụ trước, nhưng 318/318 có AccumulatedCredits=0. appsettings.json và appsettings.Development.json hiện không có cấu hình Internship:Eligibility; ngưỡng 2.0/60 chỉ có trong runner RAM. Vì vậy việc có GPA chưa làm luồng mở đợt/ứng tuyển trên cấu hình thật đủ điều kiện. Không tự thêm tín chỉ hay ngưỡng để vượt chặn.

**Bảo toàn:** giữ toàn bộ 321 tài khoản và quyền/trạng thái/mật khẩu hiện tại, 318 hồ sơ K63 và GPA/tín chỉ đang có, hồ sơ giảng viên/doanh nghiệp, toàn bộ danh mục và học kỳ, 4 rubric/12 tiêu chí, 651 audit và sơ đồ SSMS. Không gắn dữ liệu DEMO vào các StudentId/UserId thật; không lấy dữ liệu người dùng hoặc audit chính sang DEMO. Hiện không có CV mặc định, CV ứng tuyển, PDF thực tập hoặc bài nộp khóa luận trong dữ liệu đọc được. Không mở file Excel bàn giao thật.

### 4. Đối chiếu SQL với EF và chức năng thực tế

- **Khớp:** 30 bảng/236 cột, tên cột, SQL type/độ dài/precision-scale, NULL, IDENTITY, PK, các khóa duy nhất tương đương và 52 FK (gồm FK ghép, hành vi xóa) không thấy lệch sau khi chuẩn hóa quy ước EF. sysdiagrams không có entity là đúng phạm vi. Companies.VerifiedByUserId trỏ Users và khớp source; không có yêu cầu thêm role hoặc cột ngưỡng/ép đổi mật khẩu.
- **50 CHECK đang có ở SQL, 0 CHECK được khai báo trong EF model.** SQL vẫn thực thi đầy đủ. Vì vậy không được dùng EnsureCreated/migration từ model để thay bản schema SQL hiện hành.
- **38 index không UNIQUE do EF tự sinh theo quy ước quan hệ chưa có index tương ứng trong SQL**; danh sách chính xác ở phụ lục. Đây là khác biệt metadata, chưa đo ảnh hưởng hiệu năng và không phải kết luận cần tự thêm index.
- SQL có **INCLUDE (CreatedAt)** trên IX_Notifications_Recipient_Unread, còn EF chỉ khai báo khóa (RecipientUserId,IsRead), chưa khai báo cột INCLUDE này. Không thay index hoặc scaffold để xử lý khác biệt metadata.
- **5 DEFAULT 0/false có ở SQL nhưng không khai báo tường minh trong model:** AcademicTerms.IsCurrent, InternshipDiaries.IsConfirmedByEnterprise, Notifications.IsRead, Students.AccumulatedCredits, SubmissionFeedbacks.RequireRevision. CLR mặc định cùng giá trị; chưa thấy khác biệt giá trị hiện có. Hai hạn mức Lecturer được partial model ValueGeneratedNever để gửi được số 0, dù SQL default là 15/8; giữ thiết kế đó.
- **Chênh lệch tài liệu tại thời điểm rà soát:** mục chốt ngưỡng GPA/tín chỉ trong README tại Git root đã được đánh dấu `[X]` từ commit có sẵn, còn bản workspace vẫn `[ ]`; cấu hình thật đọc được vẫn chưa có ngưỡng. Giữ các dấu đã có của chủ dự án và ghi rõ kết quả đối chiếu, không suy diễn việc gán GPA ngẫu nhiên thành quyết định ngưỡng hoặc nghiệm thu.
- Dựng model trong helper .NET offline từ DbContext/entity hiện tại, không khởi động ứng dụng hoặc mở EF connection. Helper kết thúc exit 0, có 30 cảnh báo CS8618 về DbSet chưa khởi tạo trong project phụ; không sửa source để dọn cảnh báo. Không chạy lại build/bộ kiểm thử ứng dụng trong nhiệm vụ này.


| Nhóm chức năng | Hiện trạng source | Giá trị của dữ liệu DEMO |
| --- | --- | --- |
| Tài khoản, bốn role, danh mục | Đã có controller/service/cookie, cấp Student/Lecturer bởi Admin, Employer tự đăng ký/chờ duyệt. | Gói A kiểm tra đăng nhập, quyền, trạng thái và liên kết hồ sơ. |
| Thực tập | Đã có mở đợt, tin/duyệt, ứng tuyển/CV, tiếp nhận/phân công, nhật ký, PDF phiên bản và phản hồi. | Gói A xem và thao tác được nếu đủ cấu hình, thời gian và phạm vi. |
| Khóa luận | Có entity/schema; Admin xem bảng đề tài, dashboard đếm/đọc một số nhóm/bài. Chưa có luồng nhóm, nguyện vọng, ghép, mốc, nộp/nhận xét/file đầy đủ. | Gói B kiểm tra quan hệ SQL và phần đọc đã có, không chứng minh giao diện/quy trình hoàn tất. |
| Rubric/đánh giá/công bố | Có 4 mẫu/12 tiêu chí và bảng điểm; chưa có service chấm/công bố điểm đầy đủ. | Phiếu/điểm DEMO chỉ là fixture có kiểm tra công thức, không công bố hay tự ghi FinalScore. |
| Thông báo | Có bảng Notifications; chưa tìm thấy luồng tạo/danh sách/đánh dấu đã đọc đầy đủ. | Dữ liệu gói B chuẩn bị cho phát triển, không hứa xuất hiện trên màn hình hiện tại. |
| Audit | Đã có service ghi các sự kiện tài khoản/danh mục/thực tập; lý do duyệt/từ chối tin được đọc từ audit. | Chỉ ghi sự kiện DEMO có thực trong database riêng, không tạo audit giả cho K63. |

Bằng chứng code chính: [DbContext](Data/DoAnDbContext.cs), [partial model](Data/DoAnDbContext.Management.cs), [điều kiện thực tập](Services/InternshipSupport.cs), [tuyển thực tập](Services/InternshipRecruitmentService.cs), [phân công/báo cáo](Services/InternshipPlacementService.cs), [tệp riêng tư](Services/PrivateInternshipFiles.cs), [dashboard](Services/DashboardService.cs).

### 5. Phân tích quan hệ, trạng thái và rủi ro theo từng bảng

Cha/con lấy từ FK SQL thực tế; trạng thái và rủi ro bên dưới đối chiếu thêm service và CHECK. Danh sách FK ghép đầy đủ ở phụ lục. Các trạng thái có ở SQL nhưng chưa có thao tác chuyển trạng thái trên UI chỉ được dùng làm fixture nếu được duyệt.

| Bảng | Cha trực tiếp | Con trực tiếp | Trạng thái / rủi ro cần kiểm tra |
| --- | --- | --- | --- |
| Departments | Không | InternshipRounds, Lecturers, Majors, ThesisRounds | Không trùng DepartmentCode; không di chuyển khoa thật. |
| Majors | Departments | Classes | Không trùng MajorCode; DepartmentId phải đúng khoa dự kiến. |
| Classes | Majors | Students | ClassName UNIQUE, varchar(50); dùng mã ASCII DEMO, đúng MajorId. |
| AcademicTerms | Không | InternshipRounds, ThesisRounds | Semester 1/2/3; EndDate>=StartDate; UNIQUE năm/học kỳ và chỉ một kỳ hiện hành. |
| Roles | Không | UserRoles | Chỉ bốn RoleCode; không giả định RoleId trong DEMO giống database chính. |
| Users | Không | AuditLogs, Companies, Evaluations, Lecturers, Notifications, Students, SubmissionFeedbacks, UserRoles | Email UNIQUE theo collation không phân biệt hoa/thường; dùng example.invalid; PasswordHasher và mật khẩu bàn giao riêng. |
| UserRoles | Roles, Users | Không | PK (UserId,RoleId); hồ sơ phải phù hợp role, không nâng quyền tài khoản cũ. |
| Students | Classes, Users | Evaluations, InternshipApplications, InternshipPlacements, ThesisGroupMembers, ThesisSubmissions, ThesisTopics | StudentId đồng thời là Users.UserId; StudentCode UNIQUE; GPA NULL hoặc 0..4, tín chỉ không âm. Chỉ sinh dữ liệu học vụ cho người DEMO mới. |
| Lecturers | Departments, Users | InternshipPlacements, ThesisGroups, ThesisTopics | LecturerId đồng thời là Users.UserId; LecturerCode UNIQUE; hạn mức >=0, giữ được giá trị 0. |
| Companies | Users | InternshipPlacements, InternshipPositions | Pending/Approved/Rejected; VerifiedByUserId trỏ Users của Admin DEMO, không phải FK Lecturer. Approved còn cần User hoạt động và role Employer. |
| InternshipRounds | AcademicTerms, Departments | InternshipPlacements, InternshipPositions | Draft/Open/InProgress/Closed. Cấu hình GPA/tín chỉ chưa có trong schema; thời gian UTC và ngày Việt Nam phải khớp. |
| InternshipPositions | Companies, InternshipRounds | InternshipApplications | Pending/Approved/Rejected/Closed; Quota>0, hạn nằm trong thời gian đăng ký. Sửa tin gửi duyệt lại, giữ các phân công đã nhận. |
| InternshipApplications | InternshipPositions, Students | InternshipPlacements | SQL cho Pending/Interview/Offered/Rejected/Confirmed/Withdrawn. Giao diện hiện tạo Pending, xác nhận/từ chối/rút; chưa có thao tác đưa vào Interview/Offered. UNIQUE (PositionId,StudentId). |
| InternshipPlacements | Companies, InternshipApplications, InternshipRounds, Lecturers, Students | Evaluations, InternshipDiaries, InternshipReports | PendingApproval/Active/Completed/Dropped; UNIQUE (đợt,Student) kể cả Dropped; ApplicationId không dùng hai lần. CompanyId và công ty ngoài phải đúng CHECK XOR; kiểm tra chéo hồ sơ/công ty/đợt/sinh viên ở seed. |
| InternshipDiaries | InternshipPlacements | Không | UNIQUE (PlacementId,WeekNumber); tuần 1..52, ngày đúng tuần/đợt, không tương lai. Lecturer không xác nhận thay Employer. |
| InternshipReports | InternshipPlacements | SubmissionFeedbacks | Outline/Midterm/Final; Submitted/RevisionRequired/Approved; UNIQUE (phân công,loại,version>=1), không ghi đè PDF/phản hồi cũ. |
| ThesisRounds | AcademicTerms, Departments | ThesisGroups, ThesisMilestones, ThesisTopics | Draft/Open/InProgress/Defense/Closed; MaxGroupSize>=1. Chưa có service tổ chức đợt khóa luận đầy đủ. |
| ThesisTopics | Lecturers, Students, ThesisRounds | ThesisRegistrations | Pending/RevisionRequired/Approved/Rejected; có ít nhất LecturerId hoặc ProposedByStudentId. DepartmentHeadNote là tên cột lịch sử, không tạo role thứ năm. |
| ThesisGroups | Lecturers, ThesisRounds | Evaluations, ThesisGroupMembers, ThesisRegistrations, ThesisSubmissions | Forming/Registered/InProgress/DefenseAllowed/Completed/Failed; Individual/Group. Kiểm tra đúng khoa và người hướng dẫn khác người phản biện; SQL chưa tự bảo đảm các quy tắc này. |
| ThesisGroupMembers | Students, ThesisGroups | Không | Leader/Member, Invited/Active/Left; tối đa một Active Leader/nhóm và một nhóm Active/sinh viên/đợt. Seed phải bảo đảm có đúng một Leader, không chỉ dựa vào UNIQUE. |
| ThesisRegistrations | ThesisGroups, ThesisTopics | Không | Pending/Approved/Rejected/Cancelled; PriorityOrder 1..3, không trùng đề tài/nguyện vọng; FK ghép bảo đảm cùng đợt, không tự bảo đảm chỉ tiêu đề tài/giảng viên. |
| ThesisMilestones | ThesisRounds | ThesisSubmissions | OrderIndex>=1, đúng đợt; thứ tự và hạn hợp lý phải do validator xác nhận. |
| ThesisSubmissions | Students, ThesisGroups, ThesisMilestones | SubmissionFeedbacks | Submitted/NeedsRevision/Approved, khác tên RevisionRequired của thực tập. FK ghép đúng đợt; người nộp phải là Active Leader cùng nhóm, version duy nhất nhóm/mốc. |
| SubmissionFeedbacks | InternshipReports, ThesisSubmissions, Users | Không | AuthorUserId hợp lệ; đúng một trong InternshipReportId/ThesisSubmissionId. Người phản hồi đúng chủ doanh nghiệp hoặc giảng viên được giao. |
| RubricTemplates | Không | Evaluations, RubricCriteria | ModuleType Internship/Thesis; EvaluatorType Enterprise/InternshipLecturer/ThesisSupervisor/ThesisReviewer. TemplateName không UNIQUE, phải có manifest nhận diện. |
| RubricCriteria | RubricTemplates | EvaluationScores | MaxScore (0,10], WeightPercent (0,100], OrderIndex>=1; tổng trọng số 100% là quy tắc liên dòng, SQL không tự kiểm tra. |
| Evaluations | InternshipPlacements, RubricTemplates, Students, ThesisGroups, Users | EvaluationScores | InternshipStudent/ThesisGroup/ThesisIndividual và CHECK cột đích tương ứng; TotalScore 0..10, UNIQUE theo người/mẫu/đối tượng. Vai trò và phân công người chấm phải được kiểm tra riêng. |
| EvaluationScores | Evaluations, RubricCriteria | Không | FK ghép bảo đảm cùng rubric; UNIQUE (EvaluationId,CriteriaId). Score<=MaxScore và công thức tổng phải được validator kiểm tra, CHECK chỉ chặn ngoài 0..10. |
| Notifications | Users | Không | IsRead true/false; không dùng URL hoặc nội dung bịa về hoạt động thật. Chưa có dịch vụ tạo/đọc/đánh dấu thông báo hoàn chỉnh. |
| AuditLogs | Users | Không | Chỉ ghi sự kiện có thực của batch DEMO hoặc thao tác kiểm thử DEMO. Không sao chép 651 audit thật, không ghi mật khẩu/hash/token trong chi tiết. |

### 6. Phương án database riêng và cấu hình

Đề xuất tên **DO_AN_TOT_NGHIEP_DEMO** trên server hiện tại, database độc lập và chỉ chứa người dùng tổng hợp. Chưa kiểm tra/khẳng định tên này còn trống, chưa tạo database hoặc tài khoản SQL. Tên cuối cùng và quyền tạo schema phải được chủ dự án duyệt.

Sau khi có phép, xuất **schema only** từ 30 bảng nghiệp vụ SQL hiện hành (cột/default/identity/PK/FK/CHECK/index), loại sysdiagrams và các đối tượng hệ thống. Duyệt một bản DDL có guard tên đích trước khi chạy trên database DEMO mới. Không dùng backup/restore database chính làm DEMO vì sẽ mang dữ liệu thật theo. Không chạy nguyên file database/DO_AN_TOT_NGHIEP_30_BANG.sql: file có CREATE/USE tên database chính và có INSERT danh mục/rubric; chỉ đọc làm tham chiếu, không coi là lệnh seed được phê duyệt.

Phương án cấu hình sau duyệt: khởi chạy phiên website DEMO riêng với biến môi trường tạm ConnectionStrings__DefaultConnection trỏ đúng DEMO; không sửa appsettings hoặc kết nối của website hiện có. Dùng cổng loopback đã kiểm tra trống, browser profile riêng, thư mục PDF, Data Protection keys và DevMail riêng; tắt gửi SMTP thật. Cookie mặc định cùng tên và không phân biệt theo cổng nên không dùng chung phiên trình duyệt với website chính. Nếu cấp login SQL riêng cho DEMO, chỉ cho quyền trên database DEMO để giảm khả năng ghi nhầm.

Đề xuất chỉ cho DEMO: Internship:Eligibility:Default:MinimumGpa=2.0, MinimumCredits=60, chờ chủ dự án chốt; không phải quy định nhà trường. Nếu cấu hình theo Rounds:{id}, phải đủ cả hai giá trị; id lấy từ manifest sau seed, không giả định identity. Chính sách này thuộc thực tập, không suy diễn thành điều kiện khóa luận chưa lập trình. GPA minh họa của phần lớn Student DEMO là 2,00–4,00 và tín chỉ 90; bốn ca dưới ngưỡng/thiếu GPA chỉ dùng kiểm tra từ chối nếu được duyệt.

Thời gian lấy mốc T0 là ngày chạy DEMO ở Asia/Saigon, lưu T0 vào manifest để chạy lại không trôi lịch. Open có RegistrationStart<=Now<=Deadline<=RegistrationEnd; tin Approved, công ty Approved/hoạt động/đúng role và khoa sinh viên khớp đợt. InProgress bắt đầu khoảng T0-28 ngày, kết thúc khoảng T0+28 ngày để có nhật ký tuần 1–3 trong quá khứ. Đợt Closed nằm ở quá khứ; kỳ học bao phủ thời gian dự kiến. Các trường datetime2 sự kiện/hạn lưu UTC, các ngày thực tập dùng ngày Việt Nam. Lịch DEMO sẽ hết hạn theo thời gian; không tự sửa batch đã có để kéo hạn.

Gói A gồm dữ liệu cho chức năng hiện hành; tạo Pending/Rejected Employer với trạng thái tài khoản phù hợp nhưng không cấp quyền sử dụng Approved. Hồ sơ Confirmed phải có đúng một Placement, cùng Student/Company/Round; các đơn còn chờ khác trong cùng đợt của người đã tiếp nhận chuyển Withdrawn như service. Chỉ tiêu và hạn mức kiểm tra theo đúng trạng thái đếm của code; Completed/Dropped là dữ liệu lịch sử nếu có, chưa khẳng định đã có nút UI tạo các trạng thái này.

Gói B chỉ có ý nghĩa chuẩn bị quan hệ SQL/dashboard cho phần chưa hoàn thiện. Với 8 nhóm khóa luận, 20 thành viên Active gồm 2 nhóm một người và 6 nhóm ba người; mỗi nhóm đúng một Leader. Hai Invited và hai Left là người khác với bản ghi đang Active trong cùng nhóm. Sáu nhóm có đề tài Approved; hai nhóm còn lại phục vụ trường hợp đang hình thành/chờ xử lý. Reviewer khác Supervisor và đúng khoa; nguyện vọng/đề tài/mốc/bài phải cùng đợt.

**Bài nộp khóa luận có điều kiện:** hiện PrivateInternshipFiles chỉ hiểu CV/báo cáo thực tập, chưa có kho/endpoint tải khóa luận có phân quyền. Mục tiêu 18 ThesisSubmissions và 8 feedback tương ứng chỉ thực hiện sau khi duyệt cách lưu/tải PDF khóa luận hoặc chấp nhận rõ fixture chỉ dùng kiểm tra SQL. Với lựa chọn chỉ xem UI đang có, giữ các mục này ở 0; không gắn đường dẫn không được ứng dụng hỗ trợ. Không thêm endpoint hoặc thay nghiệp vụ trong lượt phân tích này.

### 7. Phương án PDF DEMO hợp lệ

Sau khi được duyệt, dùng Chromium/Playwright đã có trong bộ kiểm tra để xuất HTML DEMO thành PDF đọc được, không tải nội dung hoặc font từ dịch vụ ngoài. Mỗi file ghi rõ DEMO, chỉ có tên/mã tổng hợp, ngày và nội dung kiểm thử. Kiểm tra cấu trúc, số trang, mở bằng trình đọc PDF, dung lượng và hash; header %PDF- riêng lẻ không đủ chứng minh file xem được.

- Gói A: dự kiến **48 CV và 24 báo cáo thực tập**, mỗi hồ sơ/phiên bản có file thật; DefaultCvUrl, AcceptanceLetterUrl, InternshipPlanUrl có thể NULL nếu không có chức năng/tệp tương ứng.
- Dùng PrivateInternshipFiles.SaveAsync cho phần được hỗ trợ để lấy khóa internship/cv/{guid}.pdf hoặc internship/reports/{guid}.pdf. File nằm ngoài wwwroot; CV <=5 MB, báo cáo <=10 MB; tải qua endpoint kiểm tra quyền và trả attachment/no-store/nosniff như hiện tại.
- Gói B: dự kiến 18 PDF khóa luận khi đã duyệt điều kiện ở mục trên. SourceCodeUrl để NULL đến khi có gói mã nguồn thật và cách tải riêng tư phù hợp.
- Manifest ghi rõ bảng/bản ghi DEMO/khóa tệp/hash và file do batch sở hữu. Chuẩn bị và kiểm tra file trước commit dữ liệu tham chiếu; khi rollback chỉ dọn file mới của batch. Không dùng SQL path giả, file thật của K63 hoặc thư mục upload chính.

### 8. Thứ tự tạo dữ liệu đúng FK và chạy lại không trùng

Chỉ thực hiện sau duyệt, trên đích DEMO đã xác minh:

1. Tạo/đối chiếu schema DEMO và khóa batch; kiểm tra đúng server, đúng tên database được duyệt, từ chối tuyệt đối DO_AN_TOT_NGHIEP.
2. Departments, AcademicTerms, Roles, RubricTemplates và Users DEMO cơ sở; Users băm bằng PasswordHasher, không sao chép hash thật, không in mật khẩu.
3. Majors -> Classes; Students/Lecturers/Companies sau Users và khoa/lớp. VerifiedByUserId dùng Admin DEMO đã có. UserRoles sau Users/Roles; hoàn tất role và profile trong cùng transaction của giai đoạn tài khoản.
4. RubricCriteria sau RubricTemplates. InternshipRounds và ThesisRounds sau AcademicTerms/Departments.
5. InternshipPositions -> InternshipApplications kèm CV -> InternshipPlacements -> InternshipDiaries/InternshipReports kèm PDF -> SubmissionFeedbacks thực tập.
6. ThesisTopics và ThesisGroups sau đợt/người đề xuất; ThesisGroupMembers sau Groups/Students; ThesisMilestones sau Rounds; ThesisRegistrations sau Groups/Topics. ThesisSubmissions sau Groups/Milestones/Members, rồi feedback khóa luận, nếu điều kiện tệp đã được duyệt.
7. Evaluations sau mẫu/người chấm/đối tượng; EvaluationScores sau phiếu/tiêu chí, cùng TemplateId. Notifications sau người nhận và URL đích có thật. Audit sự kiện batch sau khi xác nhận thay đổi cần commit.

Không chốt ID bằng hằng số, không IDENTITY_INSERT. Users và hồ sơ liên kết theo ID server trả về; role tra RoleCode. Prefix nhận diện batch như DEMO_V1 cho mã khoa/ngành/lớp/sinh viên/giảng viên/tên đợt và email miền example.invalid; đây là dữ liệu tổng hợp, không phải danh sách tài khoản thật.

Chạy lại theo manifest lưu ngoài database và ngoài Git: batch key + natural key + ID đã tạo + fingerprint nội dung DEMO + file hash + T0. Bảng không có khóa tự nhiên UNIQUE (tin, nhóm, mẫu rubric, thông báo...) dùng ID manifest cùng dấu nhận diện; phát hiện hơn một kết quả hoặc dữ liệu bị sửa thì dừng, không đoán bản ghi để ghi đè. Không thêm bảng/cột quản lý seed trong schema khi chưa duyệt.

Lần đầu dry-run đọc và tính số sẽ tạo/tái sử dụng/xung đột; sau duyệt mới có chế độ apply. Apply dùng transaction, kiểm tra FK/CHECK/UNIQUE luôn bật, khóa batch khi chạy đồng thời; không disable constraint. Chạy lại cùng manifest hợp lệ phải có **0 INSERT, 0 UPDATE, 0 DELETE**, không reset mật khẩu, không tạo lại PDF/audit nếu không có thay đổi. Nếu manifest mất nhưng database đã có dữ liệu, dừng để đối chiếu, không tự tạo batch mới chồng lên.

### 9. Kiểm tra kết quả và khôi phục sau khi được phép chạy

- Trước chạy: xác minh danh tính server/database, schema fingerprint, các số đếm ban đầu, trạng thái constraint, quyền login và thư mục; sao lưu riêng database DEMO nếu đã có dữ liệu cần giữ. Không sao chép database chính sang DEMO.
- Sau seed: đối chiếu số tạo/tổng số từng bảng với manifest; 0 orphan ở 52 FK, 0 CHECK false, 0 duplicate ở mọi unique index; role/profile nhất quán, riêng các trường hợp tài khoản khóa/Pending/Rejected được thiết kế rõ.
- Kiểm tra nghiệp vụ ngoài FK: đúng khoa, đúng đợt, Confirmed khớp Placement, một phân công/sinh viên/đợt, chỉ tiêu/hạn mức không vượt; một Active Leader/nhóm; người nộp đúng Leader; cùng đợt group/topic/milestone; người chấm đúng role/phân công; tổng trọng số 100%, Score<=MaxScore và TotalScore=ROUND(SUM(Score/MaxScore*WeightPercent/100*10),2). Không tự tính/công bố FinalScore của ứng dụng.
- Kiểm tra file: mọi khóa tệp bắt buộc trỏ file tồn tại/hash đúng/PDF đọc được; người ngoài không tải được; kiểm tra riêng CV quá cỡ/sai nội dung và phiên bản cũ vẫn còn.
- HTTP/Chrome chỉ trên phiên DEMO: bốn vai trò, lọc/tìm/phân trang, dữ liệu của mình, từ chối sai role/khoa/chủ sở hữu, thời gian hết hạn, thiếu GPA/tín chỉ, công ty chưa Approved, hạn mức 0, form cũ và đường dẫn file riêng tư.
- Native SQL concurrency cần runner bổ sung được duyệt hoặc harness riêng: hai tiếp nhận tranh một chỉ tiêu, hai phân công tranh một hạn mức, hai lần nộp cùng loại báo cáo tranh số phiên bản. Hiện Stage2.Checks chủ động chặn SQL Server; tạo DEMO không làm runner tự có chế độ SQL. Không dùng database chính hoặc suy luận kết quả từ SQLite. Có thể cần database QA riêng ngoài DEMO để không làm hỏng bộ dữ liệu xem giao diện; chỉ tạo khi được cho phép cụ thể.
- Chưa commit SQL: rollback transaction và chỉ dọn file mới trong manifest. Đã commit: ưu tiên phục hồi backup DEMO được duyệt hoặc gỡ đúng batch theo thứ tự con -> cha; không đụng dữ liệu ngoài batch, không xóa audit lịch sử để làm sạch. Nếu đã có thao tác UI sau seed, kiểm tra tham chiếu mới và dừng trước khi gỡ; không tự DROP/RECREATE/reset/reseed identity.
- Kết thúc phiên DEMO: dừng đúng tiến trình/cổng đã khởi chạy và bỏ các biến cấu hình tạm của phiên, không thay cấu hình/tiến trình website chính. Lượt kiểm tra hiện tại chưa khởi chạy phiên website nào.

### 10. Các điểm cần chủ dự án quyết định

1. Duyệt tên/server/quyền tạo schema cho DO_AN_TOT_NGHIEP_DEMO, và có cần database QA native riêng hay không. Chưa có quyền tạo/seed từ nhiệm vụ này.
2. Chọn gói A (UI đang có) hoặc A+B (cả fixture cho phần mới có SQL); duyệt các số lượng dự kiến trong bảng, đặc biệt 60 Student DEMO mới thay vì gắn vào 318 K63.
3. Chốt ngưỡng chỉ cho DEMO, GPA/tín chỉ minh họa và các ca GPA thiếu/thấp; điều kiện nghiệp vụ thật vẫn là quyết định riêng.
4. Chốt T0/thời hạn sử dụng DEMO và cách làm mới khi lịch hết hạn; không tự kéo ngày của dữ liệu đã có.
5. Chốt phương án tệp khóa luận: triển khai kho/endpoint có quyền ở tác vụ khác, chấp nhận fixture SQL không có UI tải, hoặc tạm không tạo ThesisSubmissions/feedback liên quan.
6. Chốt có cần dữ liệu điểm/thông báo trước khi các màn hình hoàn thiện; nếu có, chỉ dùng fixture tổng hợp, không coi là đã chấm/công bố thật. Chốt cách bàn giao riêng mật khẩu DEMO.
7. Duyệt riêng bản DDL/manifest/dry-run và thao tác apply/backup/khôi phục trước bất kỳ thay đổi database nào.

**Dừng tại báo cáo này. Chưa tạo database DEMO, chưa đổi connection string, chưa tạo file PDF, chưa triển khai seed hoặc ghi dữ liệu.** Các phụ lục dưới đây là metadata cấu trúc và số liệu tổng hợp, không chứa dữ liệu cá nhân hay thông tin xác thực.


<details>
<summary>Phụ lục A — toàn bộ cột của 30 bảng nghiệp vụ và bảng sơ đồ SSMS</summary>



**dbo.AcademicTerms**

| Cột | Kiểu SQL | NULL | IDENTITY / PK | DEFAULT |
| --- | --- | --- | --- | --- |
| TermId | int | NOT NULL | IDENTITY(1,1); PK | Không |
| AcademicYear | varchar(20) | NOT NULL | Không | Không |
| Semester | int | NOT NULL | Không | Không |
| TermName | nvarchar(100) | NOT NULL | Không | Không |
| StartDate | date | NOT NULL | Không | Không |
| EndDate | date | NOT NULL | Không | Không |
| IsCurrent | bit | NOT NULL | Không | ((0)) |


**dbo.AuditLogs**

| Cột | Kiểu SQL | NULL | IDENTITY / PK | DEFAULT |
| --- | --- | --- | --- | --- |
| LogId | bigint | NOT NULL | IDENTITY(1,1); PK | Không |
| ActorUserId | int | NULL | Không | Không |
| ActionType | varchar(100) | NOT NULL | Không | Không |
| EntityName | varchar(100) | NOT NULL | Không | Không |
| EntityId | varchar(50) | NULL | Không | Không |
| DetailDescription | nvarchar(max) | NULL | Không | Không |
| CreatedAt | datetime2(7) | NOT NULL | Không | (sysutcdatetime()) |


**dbo.Classes**

| Cột | Kiểu SQL | NULL | IDENTITY / PK | DEFAULT |
| --- | --- | --- | --- | --- |
| ClassId | int | NOT NULL | IDENTITY(1,1); PK | Không |
| MajorId | int | NOT NULL | Không | Không |
| ClassName | varchar(50) | NOT NULL | Không | Không |
| CohortYear | varchar(20) | NULL | Không | Không |


**dbo.Companies**

| Cột | Kiểu SQL | NULL | IDENTITY / PK | DEFAULT |
| --- | --- | --- | --- | --- |
| CompanyId | int | NOT NULL | Không; PK | Không |
| CompanyName | nvarchar(200) | NOT NULL | Không | Không |
| TaxCode | varchar(50) | NULL | Không | Không |
| Industry | nvarchar(150) | NULL | Không | Không |
| Address | nvarchar(300) | NULL | Không | Không |
| Website | varchar(200) | NULL | Không | Không |
| ContactPerson | nvarchar(100) | NULL | Không | Không |
| ContactPosition | nvarchar(100) | NULL | Không | Không |
| Description | nvarchar(max) | NULL | Không | Không |
| VerificationStatus | varchar(30) | NOT NULL | Không | ('Pending') |
| VerifiedByUserId | int | NULL | Không | Không |


**dbo.Departments**

| Cột | Kiểu SQL | NULL | IDENTITY / PK | DEFAULT |
| --- | --- | --- | --- | --- |
| DepartmentId | int | NOT NULL | IDENTITY(1,1); PK | Không |
| DepartmentCode | varchar(20) | NOT NULL | Không | Không |
| DepartmentName | nvarchar(150) | NOT NULL | Không | Không |
| Description | nvarchar(500) | NULL | Không | Không |


**dbo.EvaluationScores**

| Cột | Kiểu SQL | NULL | IDENTITY / PK | DEFAULT |
| --- | --- | --- | --- | --- |
| ScoreId | int | NOT NULL | IDENTITY(1,1); PK | Không |
| EvaluationId | int | NOT NULL | Không | Không |
| CriteriaId | int | NOT NULL | Không | Không |
| TemplateId | int | NOT NULL | Không | Không |
| Score | decimal(4,2) | NOT NULL | Không | Không |
| Note | nvarchar(300) | NULL | Không | Không |


**dbo.Evaluations**

| Cột | Kiểu SQL | NULL | IDENTITY / PK | DEFAULT |
| --- | --- | --- | --- | --- |
| EvaluationId | int | NOT NULL | IDENTITY(1,1); PK | Không |
| TemplateId | int | NOT NULL | Không | Không |
| EvaluatorUserId | int | NOT NULL | Không | Không |
| EvaluationTarget | varchar(30) | NOT NULL | Không | Không |
| InternshipPlacementId | int | NULL | Không | Không |
| ThesisGroupId | int | NULL | Không | Không |
| StudentId | int | NULL | Không | Không |
| TotalScore | decimal(4,2) | NOT NULL | Không | Không |
| GeneralComment | nvarchar(max) | NULL | Không | Không |
| EvaluatedAt | datetime2(7) | NOT NULL | Không | (sysutcdatetime()) |


**dbo.InternshipApplications**

| Cột | Kiểu SQL | NULL | IDENTITY / PK | DEFAULT |
| --- | --- | --- | --- | --- |
| ApplicationId | int | NOT NULL | IDENTITY(1,1); PK | Không |
| PositionId | int | NOT NULL | Không | Không |
| StudentId | int | NOT NULL | Không | Không |
| CvFileUrl | varchar(500) | NOT NULL | Không | Không |
| CoverLetter | nvarchar(max) | NULL | Không | Không |
| AppliedAt | datetime2(7) | NOT NULL | Không | (sysutcdatetime()) |
| Status | varchar(30) | NOT NULL | Không | ('Pending') |
| EmployerNote | nvarchar(500) | NULL | Không | Không |


**dbo.InternshipDiaries**

| Cột | Kiểu SQL | NULL | IDENTITY / PK | DEFAULT |
| --- | --- | --- | --- | --- |
| DiaryId | int | NOT NULL | IDENTITY(1,1); PK | Không |
| PlacementId | int | NOT NULL | Không | Không |
| WeekNumber | int | NOT NULL | Không | Không |
| StartDate | date | NOT NULL | Không | Không |
| EndDate | date | NOT NULL | Không | Không |
| TasksPerformed | nvarchar(max) | NOT NULL | Không | Không |
| ResultsAchieved | nvarchar(max) | NULL | Không | Không |
| Difficulties | nvarchar(max) | NULL | Không | Không |
| SubmittedAt | datetime2(7) | NOT NULL | Không | (sysutcdatetime()) |
| EnterpriseComment | nvarchar(500) | NULL | Không | Không |
| IsConfirmedByEnterprise | bit | NOT NULL | Không | ((0)) |
| LecturerFeedback | nvarchar(500) | NULL | Không | Không |


**dbo.InternshipPlacements**

| Cột | Kiểu SQL | NULL | IDENTITY / PK | DEFAULT |
| --- | --- | --- | --- | --- |
| PlacementId | int | NOT NULL | IDENTITY(1,1); PK | Không |
| InternshipRoundId | int | NOT NULL | Không | Không |
| StudentId | int | NOT NULL | Không | Không |
| CompanyId | int | NULL | Không | Không |
| ApplicationId | int | NULL | Không | Không |
| ExternalCompanyName | nvarchar(200) | NULL | Không | Không |
| ExternalCompanyAddress | nvarchar(300) | NULL | Không | Không |
| EnterpriseSupervisorName | nvarchar(100) | NULL | Không | Không |
| EnterpriseSupervisorEmail | varchar(150) | NULL | Không | Không |
| EnterpriseSupervisorPhone | varchar(20) | NULL | Không | Không |
| SupervisorLecturerId | int | NULL | Không | Không |
| AcceptanceLetterUrl | varchar(500) | NULL | Không | Không |
| InternshipPlanUrl | varchar(500) | NULL | Không | Không |
| Status | varchar(30) | NOT NULL | Không | ('PendingApproval') |
| FinalScore | decimal(4,2) | NULL | Không | Không |


**dbo.InternshipPositions**

| Cột | Kiểu SQL | NULL | IDENTITY / PK | DEFAULT |
| --- | --- | --- | --- | --- |
| PositionId | int | NOT NULL | IDENTITY(1,1); PK | Không |
| InternshipRoundId | int | NOT NULL | Không | Không |
| CompanyId | int | NOT NULL | Không | Không |
| Title | nvarchar(250) | NOT NULL | Không | Không |
| Description | nvarchar(max) | NOT NULL | Không | Không |
| Requirements | nvarchar(max) | NOT NULL | Không | Không |
| Benefits | nvarchar(max) | NULL | Không | Không |
| WorkLocation | nvarchar(250) | NULL | Không | Không |
| Quota | int | NOT NULL | Không | ((1)) |
| Deadline | datetime2(7) | NOT NULL | Không | Không |
| ApprovalStatus | varchar(30) | NOT NULL | Không | ('Pending') |
| CreatedAt | datetime2(7) | NOT NULL | Không | (sysutcdatetime()) |


**dbo.InternshipReports**

| Cột | Kiểu SQL | NULL | IDENTITY / PK | DEFAULT |
| --- | --- | --- | --- | --- |
| ReportId | int | NOT NULL | IDENTITY(1,1); PK | Không |
| PlacementId | int | NOT NULL | Không | Không |
| ReportType | varchar(30) | NOT NULL | Không | Không |
| VersionNumber | int | NOT NULL | Không | ((1)) |
| FileUrl | varchar(500) | NOT NULL | Không | Không |
| StudentNote | nvarchar(500) | NULL | Không | Không |
| SubmittedAt | datetime2(7) | NOT NULL | Không | (sysutcdatetime()) |
| Status | varchar(30) | NOT NULL | Không | ('Submitted') |


**dbo.InternshipRounds**

| Cột | Kiểu SQL | NULL | IDENTITY / PK | DEFAULT |
| --- | --- | --- | --- | --- |
| InternshipRoundId | int | NOT NULL | IDENTITY(1,1); PK | Không |
| TermId | int | NOT NULL | Không | Không |
| DepartmentId | int | NOT NULL | Không | Không |
| RoundName | nvarchar(150) | NOT NULL | Không | Không |
| RegistrationStart | datetime2(7) | NOT NULL | Không | Không |
| RegistrationEnd | datetime2(7) | NOT NULL | Không | Không |
| InternshipStart | date | NOT NULL | Không | Không |
| InternshipEnd | date | NOT NULL | Không | Không |
| Status | varchar(30) | NOT NULL | Không | ('Draft') |


**dbo.Lecturers**

| Cột | Kiểu SQL | NULL | IDENTITY / PK | DEFAULT |
| --- | --- | --- | --- | --- |
| LecturerId | int | NOT NULL | Không; PK | Không |
| LecturerCode | varchar(20) | NOT NULL | Không | Không |
| DepartmentId | int | NOT NULL | Không | Không |
| AcademicDegree | nvarchar(50) | NULL | Không | Không |
| Specialization | nvarchar(300) | NULL | Không | Không |
| MaxInternshipQuota | int | NOT NULL | Không | ((15)) |
| MaxThesisQuota | int | NOT NULL | Không | ((8)) |


**dbo.Majors**

| Cột | Kiểu SQL | NULL | IDENTITY / PK | DEFAULT |
| --- | --- | --- | --- | --- |
| MajorId | int | NOT NULL | IDENTITY(1,1); PK | Không |
| DepartmentId | int | NOT NULL | Không | Không |
| MajorCode | varchar(20) | NOT NULL | Không | Không |
| MajorName | nvarchar(150) | NOT NULL | Không | Không |


**dbo.Notifications**

| Cột | Kiểu SQL | NULL | IDENTITY / PK | DEFAULT |
| --- | --- | --- | --- | --- |
| NotificationId | int | NOT NULL | IDENTITY(1,1); PK | Không |
| RecipientUserId | int | NOT NULL | Không | Không |
| Title | nvarchar(200) | NOT NULL | Không | Không |
| Message | nvarchar(max) | NOT NULL | Không | Không |
| TargetUrl | varchar(500) | NULL | Không | Không |
| IsRead | bit | NOT NULL | Không | ((0)) |
| CreatedAt | datetime2(7) | NOT NULL | Không | (sysutcdatetime()) |


**dbo.Roles**

| Cột | Kiểu SQL | NULL | IDENTITY / PK | DEFAULT |
| --- | --- | --- | --- | --- |
| RoleId | int | NOT NULL | IDENTITY(1,1); PK | Không |
| RoleCode | varchar(50) | NOT NULL | Không | Không |
| RoleName | nvarchar(100) | NOT NULL | Không | Không |


**dbo.RubricCriteria**

| Cột | Kiểu SQL | NULL | IDENTITY / PK | DEFAULT |
| --- | --- | --- | --- | --- |
| CriteriaId | int | NOT NULL | IDENTITY(1,1); PK | Không |
| TemplateId | int | NOT NULL | Không | Không |
| CriteriaName | nvarchar(250) | NOT NULL | Không | Không |
| MaxScore | decimal(4,2) | NOT NULL | Không | ((10.00)) |
| WeightPercent | decimal(5,2) | NOT NULL | Không | Không |
| OrderIndex | int | NOT NULL | Không | ((1)) |


**dbo.RubricTemplates**

| Cột | Kiểu SQL | NULL | IDENTITY / PK | DEFAULT |
| --- | --- | --- | --- | --- |
| TemplateId | int | NOT NULL | IDENTITY(1,1); PK | Không |
| TemplateName | nvarchar(200) | NOT NULL | Không | Không |
| ModuleType | varchar(20) | NOT NULL | Không | Không |
| EvaluatorType | varchar(30) | NOT NULL | Không | Không |
| IsActive | bit | NOT NULL | Không | ((1)) |


**dbo.Students**

| Cột | Kiểu SQL | NULL | IDENTITY / PK | DEFAULT |
| --- | --- | --- | --- | --- |
| StudentId | int | NOT NULL | Không; PK | Không |
| StudentCode | varchar(20) | NOT NULL | Không | Không |
| ClassId | int | NOT NULL | Không | Không |
| GPA | decimal(3,2) | NULL | Không | Không |
| AccumulatedCredits | int | NOT NULL | Không | ((0)) |
| Skills | nvarchar(500) | NULL | Không | Không |
| DefaultCvUrl | varchar(500) | NULL | Không | Không |


**dbo.SubmissionFeedbacks**

| Cột | Kiểu SQL | NULL | IDENTITY / PK | DEFAULT |
| --- | --- | --- | --- | --- |
| FeedbackId | int | NOT NULL | IDENTITY(1,1); PK | Không |
| AuthorUserId | int | NOT NULL | Không | Không |
| InternshipReportId | int | NULL | Không | Không |
| ThesisSubmissionId | int | NULL | Không | Không |
| FeedbackContent | nvarchar(max) | NOT NULL | Không | Không |
| RequireRevision | bit | NOT NULL | Không | ((0)) |
| CreatedAt | datetime2(7) | NOT NULL | Không | (sysutcdatetime()) |


**dbo.ThesisGroupMembers**

| Cột | Kiểu SQL | NULL | IDENTITY / PK | DEFAULT |
| --- | --- | --- | --- | --- |
| GroupMemberId | int | NOT NULL | IDENTITY(1,1); PK | Không |
| GroupId | int | NOT NULL | Không | Không |
| ThesisRoundId | int | NOT NULL | Không | Không |
| StudentId | int | NOT NULL | Không | Không |
| MemberRole | varchar(20) | NOT NULL | Không | ('Member') |
| MemberStatus | varchar(20) | NOT NULL | Không | ('Active') |
| FinalIndividualScore | decimal(4,2) | NULL | Không | Không |
| JoinedAt | datetime2(7) | NOT NULL | Không | (sysutcdatetime()) |
| LeftAt | datetime2(7) | NULL | Không | Không |


**dbo.ThesisGroups**

| Cột | Kiểu SQL | NULL | IDENTITY / PK | DEFAULT |
| --- | --- | --- | --- | --- |
| GroupId | int | NOT NULL | IDENTITY(1,1); PK | Không |
| ThesisRoundId | int | NOT NULL | Không | Không |
| GroupName | nvarchar(150) | NOT NULL | Không | Không |
| GroupType | varchar(20) | NOT NULL | Không | Không |
| SupervisorLecturerId | int | NULL | Không | Không |
| ReviewerLecturerId | int | NULL | Không | Không |
| Status | varchar(30) | NOT NULL | Không | ('Forming') |
| CreatedAt | datetime2(7) | NOT NULL | Không | (sysutcdatetime()) |


**dbo.ThesisMilestones**

| Cột | Kiểu SQL | NULL | IDENTITY / PK | DEFAULT |
| --- | --- | --- | --- | --- |
| MilestoneId | int | NOT NULL | IDENTITY(1,1); PK | Không |
| ThesisRoundId | int | NOT NULL | Không | Không |
| MilestoneName | nvarchar(150) | NOT NULL | Không | Không |
| Description | nvarchar(max) | NULL | Không | Không |
| DueDate | datetime2(7) | NOT NULL | Không | Không |
| OrderIndex | int | NOT NULL | Không | ((1)) |


**dbo.ThesisRegistrations**

| Cột | Kiểu SQL | NULL | IDENTITY / PK | DEFAULT |
| --- | --- | --- | --- | --- |
| RegistrationId | int | NOT NULL | IDENTITY(1,1); PK | Không |
| ThesisRoundId | int | NOT NULL | Không | Không |
| GroupId | int | NOT NULL | Không | Không |
| TopicId | int | NOT NULL | Không | Không |
| PriorityOrder | int | NOT NULL | Không | ((1)) |
| LecturerPreferenceRank | int | NULL | Không | Không |
| Status | varchar(30) | NOT NULL | Không | ('Pending') |
| RegisteredAt | datetime2(7) | NOT NULL | Không | (sysutcdatetime()) |
| ApprovedAt | datetime2(7) | NULL | Không | Không |


**dbo.ThesisRounds**

| Cột | Kiểu SQL | NULL | IDENTITY / PK | DEFAULT |
| --- | --- | --- | --- | --- |
| ThesisRoundId | int | NOT NULL | IDENTITY(1,1); PK | Không |
| TermId | int | NOT NULL | Không | Không |
| DepartmentId | int | NOT NULL | Không | Không |
| RoundName | nvarchar(150) | NOT NULL | Không | Không |
| MaxGroupSize | int | NOT NULL | Không | ((3)) |
| TopicProposalEnd | datetime2(7) | NOT NULL | Không | Không |
| RegistrationStart | datetime2(7) | NOT NULL | Không | Không |
| RegistrationEnd | datetime2(7) | NOT NULL | Không | Không |
| DefenseDate | date | NULL | Không | Không |
| Status | varchar(30) | NOT NULL | Không | ('Draft') |


**dbo.ThesisSubmissions**

| Cột | Kiểu SQL | NULL | IDENTITY / PK | DEFAULT |
| --- | --- | --- | --- | --- |
| SubmissionId | int | NOT NULL | IDENTITY(1,1); PK | Không |
| ThesisRoundId | int | NOT NULL | Không | Không |
| GroupId | int | NOT NULL | Không | Không |
| MilestoneId | int | NOT NULL | Không | Không |
| SubmittedByStudentId | int | NOT NULL | Không | Không |
| VersionNumber | int | NOT NULL | Không | ((1)) |
| ReportFileUrl | varchar(500) | NOT NULL | Không | Không |
| SourceCodeUrl | varchar(500) | NULL | Không | Không |
| ChangeLogNote | nvarchar(500) | NULL | Không | Không |
| SubmittedAt | datetime2(7) | NOT NULL | Không | (sysutcdatetime()) |
| Status | varchar(30) | NOT NULL | Không | ('Submitted') |


**dbo.ThesisTopics**

| Cột | Kiểu SQL | NULL | IDENTITY / PK | DEFAULT |
| --- | --- | --- | --- | --- |
| TopicId | int | NOT NULL | IDENTITY(1,1); PK | Không |
| ThesisRoundId | int | NOT NULL | Không | Không |
| LecturerId | int | NULL | Không | Không |
| ProposedByStudentId | int | NULL | Không | Không |
| Title | nvarchar(300) | NOT NULL | Không | Không |
| Description | nvarchar(max) | NOT NULL | Không | Không |
| Requirements | nvarchar(max) | NULL | Không | Không |
| Technologies | nvarchar(300) | NULL | Không | Không |
| MaxGroupCount | int | NOT NULL | Không | ((1)) |
| MaxStudentsPerGroup | int | NOT NULL | Không | ((1)) |
| ApprovalStatus | varchar(30) | NOT NULL | Không | ('Pending') |
| DepartmentHeadNote | nvarchar(500) | NULL | Không | Không |
| CreatedAt | datetime2(7) | NOT NULL | Không | (sysutcdatetime()) |


**dbo.UserRoles**

| Cột | Kiểu SQL | NULL | IDENTITY / PK | DEFAULT |
| --- | --- | --- | --- | --- |
| UserId | int | NOT NULL | Không; PK | Không |
| RoleId | int | NOT NULL | Không; PK | Không |
| AssignedAt | datetime2(7) | NOT NULL | Không | (sysutcdatetime()) |


**dbo.Users**

| Cột | Kiểu SQL | NULL | IDENTITY / PK | DEFAULT |
| --- | --- | --- | --- | --- |
| UserId | int | NOT NULL | IDENTITY(1,1); PK | Không |
| Email | varchar(150) | NOT NULL | Không | Không |
| PasswordHash | varchar(255) | NOT NULL | Không | Không |
| FullName | nvarchar(100) | NOT NULL | Không | Không |
| PhoneNumber | varchar(20) | NULL | Không | Không |
| AvatarUrl | varchar(500) | NULL | Không | Không |
| IsActive | bit | NOT NULL | Không | ((1)) |
| CreatedAt | datetime2(7) | NOT NULL | Không | (sysutcdatetime()) |


**dbo.sysdiagrams**

| Cột | Kiểu SQL | NULL | IDENTITY / PK | DEFAULT |
| --- | --- | --- | --- | --- |
| name | sysname | NOT NULL | Không | Không |
| principal_id | int | NOT NULL | Không | Không |
| diagram_id | int | NOT NULL | IDENTITY(1,1); PK | Không |
| version | int | NULL | Không | Không |
| definition | varbinary(max) | NULL | Không | Không |


Không có cột computed trong các bảng được liệt kê. Các dòng PasswordHash/DetailDescription... ở đây chỉ mô tả cột, không chứa giá trị dữ liệu.

</details>


<details>
<summary>Phụ lục B — toàn bộ 52 khóa ngoại SQL</summary>


| FK | Bảng/cột con | Bảng/cột cha | ON DELETE | ON UPDATE |
| --- | --- | --- | --- | --- |
| FK__AuditLogs__Actor__10216507 | AuditLogs(ActorUserId) | Users(UserId) | NO_ACTION | NO_ACTION |
| FK__Classes__MajorId__3F466844 | Classes(MajorId) | Majors(MajorId) | NO_ACTION | NO_ACTION |
| FK_Companies_VerifiedByUser | Companies(VerifiedByUserId) | Users(UserId) | NO_ACTION | NO_ACTION |
| FK__Companies__Compa__6477ECF3 | Companies(CompanyId) | Users(UserId) | CASCADE | NO_ACTION |
| FK_Scores_Criteria_Template | EvaluationScores(CriteriaId,TemplateId) | RubricCriteria(CriteriaId,TemplateId) | NO_ACTION | NO_ACTION |
| FK_Scores_Evaluation_Template | EvaluationScores(EvaluationId,TemplateId) | Evaluations(EvaluationId,TemplateId) | CASCADE | NO_ACTION |
| FK__Evaluatio__Evalu__7C1A6C5A | Evaluations(EvaluatorUserId) | Users(UserId) | NO_ACTION | NO_ACTION |
| FK__Evaluatio__Inter__7E02B4CC | Evaluations(InternshipPlacementId) | InternshipPlacements(PlacementId) | NO_ACTION | NO_ACTION |
| FK__Evaluatio__Stude__7FEAFD3E | Evaluations(StudentId) | Students(StudentId) | NO_ACTION | NO_ACTION |
| FK__Evaluatio__Templ__7B264821 | Evaluations(TemplateId) | RubricTemplates(TemplateId) | NO_ACTION | NO_ACTION |
| FK__Evaluatio__Thesi__7EF6D905 | Evaluations(ThesisGroupId) | ThesisGroups(GroupId) | NO_ACTION | NO_ACTION |
| FK__Internshi__Posit__7A672E12 | InternshipApplications(PositionId) | InternshipPositions(PositionId) | CASCADE | NO_ACTION |
| FK__Internshi__Stude__7B5B524B | InternshipApplications(StudentId) | Students(StudentId) | NO_ACTION | NO_ACTION |
| FK__Internshi__Place__0E6E26BF | InternshipDiaries(PlacementId) | InternshipPlacements(PlacementId) | CASCADE | NO_ACTION |
| FK__Internshi__Appli__04E4BC85 | InternshipPlacements(ApplicationId) | InternshipApplications(ApplicationId) | NO_ACTION | NO_ACTION |
| FK__Internshi__Compa__03F0984C | InternshipPlacements(CompanyId) | Companies(CompanyId) | NO_ACTION | NO_ACTION |
| FK__Internshi__Inter__02084FDA | InternshipPlacements(InternshipRoundId) | InternshipRounds(InternshipRoundId) | NO_ACTION | NO_ACTION |
| FK__Internshi__Stude__02FC7413 | InternshipPlacements(StudentId) | Students(StudentId) | NO_ACTION | NO_ACTION |
| FK__Internshi__Super__05D8E0BE | InternshipPlacements(SupervisorLecturerId) | Lecturers(LecturerId) | NO_ACTION | NO_ACTION |
| FK__Internshi__Compa__71D1E811 | InternshipPositions(CompanyId) | Companies(CompanyId) | NO_ACTION | NO_ACTION |
| FK__Internshi__Inter__70DDC3D8 | InternshipPositions(InternshipRoundId) | InternshipRounds(InternshipRoundId) | NO_ACTION | NO_ACTION |
| FK__Internshi__Place__160F4887 | InternshipReports(PlacementId) | InternshipPlacements(PlacementId) | CASCADE | NO_ACTION |
| FK__Internshi__Depar__6B24EA82 | InternshipRounds(DepartmentId) | Departments(DepartmentId) | NO_ACTION | NO_ACTION |
| FK__Internshi__TermI__6A30C649 | InternshipRounds(TermId) | AcademicTerms(TermId) | NO_ACTION | NO_ACTION |
| FK__Lecturers__Depar__5DCAEF64 | Lecturers(DepartmentId) | Departments(DepartmentId) | NO_ACTION | NO_ACTION |
| FK__Lecturers__Lectu__5CD6CB2B | Lecturers(LecturerId) | Users(UserId) | CASCADE | NO_ACTION |
| FK__Majors__Departme__3B75D760 | Majors(DepartmentId) | Departments(DepartmentId) | NO_ACTION | NO_ACTION |
| FK__Notificat__Recip__0B5CAFEA | Notifications(RecipientUserId) | Users(UserId) | CASCADE | NO_ACTION |
| FK__RubricCri__Templ__72910220 | RubricCriteria(TemplateId) | RubricTemplates(TemplateId) | CASCADE | NO_ACTION |
| FK__Students__ClassI__5629CD9C | Students(ClassId) | Classes(ClassId) | NO_ACTION | NO_ACTION |
| FK__Students__Studen__5535A963 | Students(StudentId) | Users(UserId) | CASCADE | NO_ACTION |
| FK__Submissio__Autho__65370702 | SubmissionFeedbacks(AuthorUserId) | Users(UserId) | NO_ACTION | NO_ACTION |
| FK__Submissio__Inter__662B2B3B | SubmissionFeedbacks(InternshipReportId) | InternshipReports(ReportId) | NO_ACTION | NO_ACTION |
| FK__Submissio__Thesi__671F4F74 | SubmissionFeedbacks(ThesisSubmissionId) | ThesisSubmissions(SubmissionId) | CASCADE | NO_ACTION |
| FK_GroupMembers_Group_SameRound | ThesisGroupMembers(GroupId,ThesisRoundId) | ThesisGroups(GroupId,ThesisRoundId) | CASCADE | NO_ACTION |
| FK__ThesisGro__Stude__3F115E1A | ThesisGroupMembers(StudentId) | Students(StudentId) | NO_ACTION | NO_ACTION |
| FK__ThesisGro__Revie__3864608B | ThesisGroups(ReviewerLecturerId) | Lecturers(LecturerId) | NO_ACTION | NO_ACTION |
| FK__ThesisGro__Super__37703C52 | ThesisGroups(SupervisorLecturerId) | Lecturers(LecturerId) | NO_ACTION | NO_ACTION |
| FK__ThesisGro__Thesi__3587F3E0 | ThesisGroups(ThesisRoundId) | ThesisRounds(ThesisRoundId) | NO_ACTION | NO_ACTION |
| FK__ThesisMil__Thesi__55F4C372 | ThesisMilestones(ThesisRoundId) | ThesisRounds(ThesisRoundId) | CASCADE | NO_ACTION |
| FK_Registrations_Group_SameRound | ThesisRegistrations(GroupId,ThesisRoundId) | ThesisGroups(GroupId,ThesisRoundId) | CASCADE | NO_ACTION |
| FK_Registrations_Topic_SameRound | ThesisRegistrations(TopicId,ThesisRoundId) | ThesisTopics(TopicId,ThesisRoundId) | NO_ACTION | NO_ACTION |
| FK__ThesisRou__Depar__1F98B2C1 | ThesisRounds(DepartmentId) | Departments(DepartmentId) | NO_ACTION | NO_ACTION |
| FK__ThesisRou__TermI__1EA48E88 | ThesisRounds(TermId) | AcademicTerms(TermId) | NO_ACTION | NO_ACTION |
| FK_Submissions_Group_SameRound | ThesisSubmissions(GroupId,ThesisRoundId) | ThesisGroups(GroupId,ThesisRoundId) | CASCADE | NO_ACTION |
| FK_Submissions_Milestone_SameRound | ThesisSubmissions(MilestoneId,ThesisRoundId) | ThesisMilestones(MilestoneId,ThesisRoundId) | NO_ACTION | NO_ACTION |
| FK__ThesisSub__Submi__5BAD9CC8 | ThesisSubmissions(SubmittedByStudentId) | Students(StudentId) | NO_ACTION | NO_ACTION |
| FK__ThesisTop__Lectu__29221CFB | ThesisTopics(LecturerId) | Lecturers(LecturerId) | NO_ACTION | NO_ACTION |
| FK__ThesisTop__Propo__2A164134 | ThesisTopics(ProposedByStudentId) | Students(StudentId) | NO_ACTION | NO_ACTION |
| FK__ThesisTop__Thesi__282DF8C2 | ThesisTopics(ThesisRoundId) | ThesisRounds(ThesisRoundId) | NO_ACTION | NO_ACTION |
| FK__UserRoles__RoleI__5070F446 | UserRoles(RoleId) | Roles(RoleId) | CASCADE | NO_ACTION |
| FK__UserRoles__UserI__4F7CD00D | UserRoles(UserId) | Users(UserId) | CASCADE | NO_ACTION |


Tất cả FK đang bật và trusted; kiểm tra SELECT không thấy orphan. Hành vi ON DELETE chỉ được mô tả, chưa thực hiện xóa.

</details>


<details>
<summary>Phụ lục C — 67 index SQL (gồm PK/UNIQUE và sysdiagrams), 38 index chỉ có trong EF</summary>


| Bảng | Index | Loại | Cột khóa | Filter | INCLUDE |
| --- | --- | --- | --- | --- | --- |
| AcademicTerms | PK__Academic__410A21A5E209E49E | PK | TermId | Không | Không |
| AcademicTerms | UQ_AcademicTerms_OneCurrent | UNIQUE index | IsCurrent | ([IsCurrent]=(1)) | Không |
| AcademicTerms | UQ_AcademicYear_Semester | UNIQUE constraint | AcademicYear,Semester | Không | Không |
| AuditLogs | PK__AuditLog__5E54864898337FA4 | PK | LogId | Không | Không |
| Classes | PK__Classes__CB1927C0179AF0B3 | PK | ClassId | Không | Không |
| Classes | UQ__Classes__F8BF561B72C1999B | UNIQUE constraint | ClassName | Không | Không |
| Companies | PK__Companie__2D971CACF8A67B73 | PK | CompanyId | Không | Không |
| Departments | PK__Departme__B2079BEDD18F5A99 | PK | DepartmentId | Không | Không |
| Departments | UQ__Departme__6EA8896D7742D6F9 | UNIQUE constraint | DepartmentCode | Không | Không |
| Evaluations | PK__Evaluati__36AE68F324029918 | PK | EvaluationId | Không | Không |
| Evaluations | UQ_Eval_Internship_ByEvaluator | UNIQUE index | InternshipPlacementId,EvaluatorUserId,TemplateId | ([EvaluationTarget]='InternshipStudent') | Không |
| Evaluations | UQ_Eval_ThesisGroup_ByEvaluator | UNIQUE index | ThesisGroupId,EvaluatorUserId,TemplateId | ([EvaluationTarget]='ThesisGroup') | Không |
| Evaluations | UQ_Eval_ThesisStudent_ByEvaluator | UNIQUE index | ThesisGroupId,StudentId,EvaluatorUserId,TemplateId | ([EvaluationTarget]='ThesisIndividual') | Không |
| Evaluations | UQ_Evaluation_Template | UNIQUE constraint | EvaluationId,TemplateId | Không | Không |
| EvaluationScores | PK__Evaluati__7DD229D1C5D6FFB7 | PK | ScoreId | Không | Không |
| EvaluationScores | UQ_Evaluation_Criteria | UNIQUE constraint | EvaluationId,CriteriaId | Không | Không |
| InternshipApplications | PK__Internsh__C93A4C992D5F5759 | PK | ApplicationId | Không | Không |
| InternshipApplications | UQ_InternshipApp | UNIQUE constraint | PositionId,StudentId | Không | Không |
| InternshipDiaries | IX_InternshipDiaries_Placement | Index | PlacementId,WeekNumber | Không | Không |
| InternshipDiaries | PK__Internsh__267B56F494E2BFDE | PK | DiaryId | Không | Không |
| InternshipDiaries | UQ_InternshipDiary_Week | UNIQUE constraint | PlacementId,WeekNumber | Không | Không |
| InternshipPlacements | PK__Internsh__2E328C65131FF34F | PK | PlacementId | Không | Không |
| InternshipPlacements | UQ_Placement_Application | UNIQUE index | ApplicationId | ([ApplicationId] IS NOT NULL) | Không |
| InternshipPlacements | UQ_Student_InternshipRound | UNIQUE constraint | InternshipRoundId,StudentId | Không | Không |
| InternshipPositions | IX_InternshipPositions_Round_Status | Index | InternshipRoundId,ApprovalStatus | Không | Không |
| InternshipPositions | PK__Internsh__60BB9A7974C2F1FF | PK | PositionId | Không | Không |
| InternshipReports | PK__Internsh__D5BD4805AAE6D082 | PK | ReportId | Không | Không |
| InternshipReports | UQ_InternshipReport_Version | UNIQUE constraint | PlacementId,ReportType,VersionNumber | Không | Không |
| InternshipRounds | PK__Internsh__86831D65C8056AD7 | PK | InternshipRoundId | Không | Không |
| Lecturers | PK__Lecturer__5A78B93DB3ED9AC1 | PK | LecturerId | Không | Không |
| Lecturers | UQ__Lecturer__BB9CDAB35EE4656F | UNIQUE constraint | LecturerCode | Không | Không |
| Majors | PK__Majors__D5B8BF91B391A1FE | PK | MajorId | Không | Không |
| Majors | UQ__Majors__64E58F94075B6710 | UNIQUE constraint | MajorCode | Không | Không |
| Notifications | IX_Notifications_Recipient_Unread | Index | RecipientUserId,IsRead | Không | CreatedAt |
| Notifications | PK__Notifica__20CF2E1205010F49 | PK | NotificationId | Không | Không |
| Roles | PK__Roles__8AFACE1AC7D2A423 | PK | RoleId | Không | Không |
| Roles | UQ__Roles__D62CB59CD80AE62F | UNIQUE constraint | RoleCode | Không | Không |
| RubricCriteria | PK__RubricCr__FE6ADBCD4D19F7B8 | PK | CriteriaId | Không | Không |
| RubricCriteria | UQ_RubricCriterion_Template | UNIQUE constraint | CriteriaId,TemplateId | Không | Không |
| RubricTemplates | PK__RubricTe__F87ADD272D4E4FF2 | PK | TemplateId | Không | Không |
| Students | PK__Students__32C52B991ED62C6D | PK | StudentId | Không | Không |
| Students | UQ__Students__1FC886048C26C903 | UNIQUE constraint | StudentCode | Không | Không |
| SubmissionFeedbacks | PK__Submissi__6A4BEDD69C8A27D0 | PK | FeedbackId | Không | Không |
| sysdiagrams | PK__sysdiagr__C2B05B611066C00F | PK | diagram_id | Không | Không |
| sysdiagrams | UK_principal_name | UNIQUE constraint | principal_id,name | Không | Không |
| ThesisGroupMembers | PK__ThesisGr__34481292F75878C5 | PK | GroupMemberId | Không | Không |
| ThesisGroupMembers | UQ_ActiveStudent_Per_ThesisRound | UNIQUE index | ThesisRoundId,StudentId | ([MemberStatus]='Active') | Không |
| ThesisGroupMembers | UQ_GroupMembers_Student | UNIQUE constraint | GroupId,StudentId | Không | Không |
| ThesisGroupMembers | UQ_OneActiveLeader_Per_Group | UNIQUE index | GroupId | ([MemberRole]='Leader' AND [MemberStatus]='Active') | Không |
| ThesisGroups | PK__ThesisGr__149AF36A060BACF0 | PK | GroupId | Không | Không |
| ThesisGroups | UQ_Group_Round | UNIQUE constraint | GroupId,ThesisRoundId | Không | Không |
| ThesisMilestones | PK__ThesisMi__09C480784E019ADE | PK | MilestoneId | Không | Không |
| ThesisMilestones | UQ_Milestone_Round | UNIQUE constraint | MilestoneId,ThesisRoundId | Không | Không |
| ThesisRegistrations | PK__ThesisRe__6EF58810DEB0C0F6 | PK | RegistrationId | Không | Không |
| ThesisRegistrations | UQ_OneApprovedTopic_Per_Group | UNIQUE index | GroupId | ([Status]='Approved') | Không |
| ThesisRegistrations | UQ_Registration_Group_Priority | UNIQUE constraint | GroupId,PriorityOrder | Không | Không |
| ThesisRegistrations | UQ_Registration_Group_Topic | UNIQUE constraint | GroupId,TopicId | Không | Không |
| ThesisRounds | PK__ThesisRo__6DF8CD783B8068C4 | PK | ThesisRoundId | Không | Không |
| ThesisSubmissions | IX_ThesisSubmissions_Group_Milestone | Index | GroupId,MilestoneId,SubmittedAt | Không | Không |
| ThesisSubmissions | PK__ThesisSu__449EE125628F2011 | PK | SubmissionId | Không | Không |
| ThesisSubmissions | UQ_ThesisSubmission_Version | UNIQUE constraint | GroupId,MilestoneId,VersionNumber | Không | Không |
| ThesisTopics | IX_ThesisTopics_Round_Status | Index | ThesisRoundId,ApprovalStatus | Không | Không |
| ThesisTopics | PK__ThesisTo__022E0F5D3AFEA3F9 | PK | TopicId | Không | Không |
| ThesisTopics | UQ_Topic_Round | UNIQUE constraint | TopicId,ThesisRoundId | Không | Không |
| UserRoles | PK__UserRole__AF2760AD80D4E76A | PK | UserId,RoleId | Không | Không |
| Users | PK__Users__1788CC4CDA213C9E | PK | UserId | Không | Không |
| Users | UQ__Users__A9D1053465D46ADB | UNIQUE constraint | Email | Không | Không |


**Index theo quy ước EF chưa có trong SQL (không tự thêm):**


| Bảng | Tên index EF |
| --- | --- |
| AuditLogs | IX_AuditLogs_ActorUserId |
| Classes | IX_Classes_MajorId |
| Companies | IX_Companies_VerifiedByUserId |
| EvaluationScores | IX_EvaluationScores_CriteriaId_TemplateId |
| EvaluationScores | IX_EvaluationScores_EvaluationId_TemplateId |
| Evaluations | IX_Evaluations_EvaluatorUserId |
| Evaluations | IX_Evaluations_StudentId |
| Evaluations | IX_Evaluations_TemplateId |
| InternshipApplications | IX_InternshipApplications_StudentId |
| InternshipPlacements | IX_InternshipPlacements_CompanyId |
| InternshipPlacements | IX_InternshipPlacements_StudentId |
| InternshipPlacements | IX_InternshipPlacements_SupervisorLecturerId |
| InternshipPositions | IX_InternshipPositions_CompanyId |
| InternshipRounds | IX_InternshipRounds_DepartmentId |
| InternshipRounds | IX_InternshipRounds_TermId |
| Lecturers | IX_Lecturers_DepartmentId |
| Majors | IX_Majors_DepartmentId |
| RubricCriteria | IX_RubricCriteria_TemplateId |
| Students | IX_Students_ClassId |
| SubmissionFeedbacks | IX_SubmissionFeedbacks_AuthorUserId |
| SubmissionFeedbacks | IX_SubmissionFeedbacks_InternshipReportId |
| SubmissionFeedbacks | IX_SubmissionFeedbacks_ThesisSubmissionId |
| ThesisGroupMembers | IX_ThesisGroupMembers_GroupId_ThesisRoundId |
| ThesisGroupMembers | IX_ThesisGroupMembers_StudentId |
| ThesisGroups | IX_ThesisGroups_ReviewerLecturerId |
| ThesisGroups | IX_ThesisGroups_SupervisorLecturerId |
| ThesisGroups | IX_ThesisGroups_ThesisRoundId |
| ThesisMilestones | IX_ThesisMilestones_ThesisRoundId |
| ThesisRegistrations | IX_ThesisRegistrations_GroupId_ThesisRoundId |
| ThesisRegistrations | IX_ThesisRegistrations_TopicId_ThesisRoundId |
| ThesisRounds | IX_ThesisRounds_DepartmentId |
| ThesisRounds | IX_ThesisRounds_TermId |
| ThesisSubmissions | IX_ThesisSubmissions_GroupId_ThesisRoundId |
| ThesisSubmissions | IX_ThesisSubmissions_MilestoneId_ThesisRoundId |
| ThesisSubmissions | IX_ThesisSubmissions_SubmittedByStudentId |
| ThesisTopics | IX_ThesisTopics_LecturerId |
| ThesisTopics | IX_ThesisTopics_ProposedByStudentId |
| UserRoles | IX_UserRoles_RoleId |


**Khác biệt cột INCLUDE ở index cùng tên:**


| Bảng | Index | SQL INCLUDE | EF INCLUDE |
| --- | --- | --- | --- |
| Notifications | IX_Notifications_Recipient_Unread | CreatedAt | Không |


Các UNIQUE constraint được EF biểu diễn bằng unique index hoặc alternate key được đối chiếu theo cột/tính duy nhất; khác cách biểu diễn đó không bị báo nhầm là thiếu ràng buộc.

</details>


<details>
<summary>Phụ lục D — toàn bộ 50 CHECK, DEFAULT khác metadata EF và trigger</summary>


| Bảng | CHECK | Biểu thức SQL |
| --- | --- | --- |
| AcademicTerms | CHK_AcademicTerms_Dates | ([EndDate]>=[StartDate]) |
| AcademicTerms | CK__AcademicT__Semes__4316F928 | ([Semester]=(3) OR [Semester]=(2) OR [Semester]=(1)) |
| Companies | CK__Companies__Verif__66603565 | ([VerificationStatus]='Rejected' OR [VerificationStatus]='Approved' OR [VerificationStatus]='Pending') |
| Evaluations | CHK_Evaluations_Logic | ([EvaluationTarget]='InternshipStudent' AND [InternshipPlacementId] IS NOT NULL AND [StudentId] IS NULL AND [ThesisGroupId] IS NULL OR [EvaluationTarget]='ThesisGroup' AND [ThesisGroupId] IS NOT NULL AND [StudentId] IS NULL AND [InternshipPlacementId] IS NULL OR [EvaluationTarget]='ThesisIndividual' AND [ThesisGroupId] IS NOT NULL AND [StudentId] IS NOT NULL AND [InternshipPlacementId] IS NULL) |
| Evaluations | CK__Evaluatio__Evalu__7D0E9093 | ([EvaluationTarget]='ThesisIndividual' OR [EvaluationTarget]='ThesisGroup' OR [EvaluationTarget]='InternshipStudent') |
| Evaluations | CK__Evaluatio__Total__00DF2177 | ([TotalScore]>=(0) AND [TotalScore]<=(10.00)) |
| EvaluationScores | CK__Evaluatio__Score__0697FACD | ([Score]>=(0) AND [Score]<=(10.00)) |
| InternshipApplications | CK__Internshi__Statu__7E37BEF6 | ([Status]='Withdrawn' OR [Status]='Confirmed' OR [Status]='Rejected' OR [Status]='Offered' OR [Status]='Interview' OR [Status]='Pending') |
| InternshipDiaries | CHK_InternshipDiary_Dates | ([EndDate]>=[StartDate]) |
| InternshipDiaries | CK__Internshi__WeekN__0F624AF8 | ([WeekNumber]>=(1) AND [WeekNumber]<=(52)) |
| InternshipPlacements | CHK_Placement_Application | ([ApplicationId] IS NULL OR [CompanyId] IS NOT NULL) |
| InternshipPlacements | CHK_Placement_CompanySource | ([CompanyId] IS NOT NULL AND [ExternalCompanyName] IS NULL OR [CompanyId] IS NULL AND nullif(ltrim(rtrim([ExternalCompanyName])),N'') IS NOT NULL) |
| InternshipPlacements | CK__Internshi__Final__08B54D69 | ([FinalScore] IS NULL OR [FinalScore]>=(0) AND [FinalScore]<=(10.00)) |
| InternshipPlacements | CK__Internshi__Statu__07C12930 | ([Status]='Dropped' OR [Status]='Completed' OR [Status]='Active' OR [Status]='PendingApproval') |
| InternshipPositions | CK__Internshi__Appro__75A278F5 | ([ApprovalStatus]='Closed' OR [ApprovalStatus]='Rejected' OR [ApprovalStatus]='Approved' OR [ApprovalStatus]='Pending') |
| InternshipPositions | CK__Internshi__Quota__73BA3083 | ([Quota]>(0)) |
| InternshipReports | CK__Internshi__Repor__17036CC0 | ([ReportType]='Final' OR [ReportType]='Midterm' OR [ReportType]='Outline') |
| InternshipReports | CK__Internshi__Statu__1BC821DD | ([Status]='Approved' OR [Status]='RevisionRequired' OR [Status]='Submitted') |
| InternshipReports | CK__Internshi__Versi__18EBB532 | ([VersionNumber]>=(1)) |
| InternshipRounds | CHK_InternshipRounds_Dates | ([InternshipEnd]>=[InternshipStart] AND [RegistrationEnd]>=[RegistrationStart]) |
| InternshipRounds | CK__Internshi__Statu__6D0D32F4 | ([Status]='Closed' OR [Status]='InProgress' OR [Status]='Open' OR [Status]='Draft') |
| Lecturers | CK__Lecturers__MaxIn__5FB337D6 | ([MaxInternshipQuota]>=(0)) |
| Lecturers | CK__Lecturers__MaxTh__619B8048 | ([MaxThesisQuota]>=(0)) |
| RubricCriteria | CK__RubricCri__MaxSc__74794A92 | ([MaxScore]>(0) AND [MaxScore]<=(10.00)) |
| RubricCriteria | CK__RubricCri__Order__7755B73D | ([OrderIndex]>=(1)) |
| RubricCriteria | CK__RubricCri__Weigh__756D6ECB | ([WeightPercent]>(0) AND [WeightPercent]<=(100.00)) |
| RubricTemplates | CK__RubricTem__Evalu__6DCC4D03 | ([EvaluatorType]='ThesisReviewer' OR [EvaluatorType]='ThesisSupervisor' OR [EvaluatorType]='InternshipLecturer' OR [EvaluatorType]='Enterprise') |
| RubricTemplates | CK__RubricTem__Modul__6CD828CA | ([ModuleType]='Thesis' OR [ModuleType]='Internship') |
| Students | CK__Students__Accumu__59063A47 | ([AccumulatedCredits]>=(0)) |
| Students | CK__Students__GPA__571DF1D5 | ([GPA]>=(0) AND [GPA]<=(4.00)) |
| SubmissionFeedbacks | CHK_Feedback_Target | ([InternshipReportId] IS NOT NULL AND [ThesisSubmissionId] IS NULL OR [InternshipReportId] IS NULL AND [ThesisSubmissionId] IS NOT NULL) |
| ThesisGroupMembers | CHK_GroupMembers_LeftAt | ([LeftAt] IS NULL OR [LeftAt]>=[JoinedAt]) |
| ThesisGroupMembers | CK__ThesisGro__Final__43D61337 | ([FinalIndividualScore] IS NULL OR [FinalIndividualScore]>=(0) AND [FinalIndividualScore]<=(10.00)) |
| ThesisGroupMembers | CK__ThesisGro__Membe__40F9A68C | ([MemberRole]='Member' OR [MemberRole]='Leader') |
| ThesisGroupMembers | CK__ThesisGro__Membe__42E1EEFE | ([MemberStatus]='Left' OR [MemberStatus]='Active' OR [MemberStatus]='Invited') |
| ThesisGroups | CK__ThesisGro__Group__367C1819 | ([GroupType]='Group' OR [GroupType]='Individual') |
| ThesisGroups | CK__ThesisGro__Statu__3A4CA8FD | ([Status]='Failed' OR [Status]='Completed' OR [Status]='DefenseAllowed' OR [Status]='InProgress' OR [Status]='Registered' OR [Status]='Forming') |
| ThesisMilestones | CK__ThesisMil__Order__57DD0BE4 | ([OrderIndex]>=(1)) |
| ThesisRegistrations | CK__ThesisReg__Lectu__4D5F7D71 | ([LecturerPreferenceRank] IS NULL OR [LecturerPreferenceRank]>=(1)) |
| ThesisRegistrations | CK__ThesisReg__Prior__4C6B5938 | ([PriorityOrder]>=(1) AND [PriorityOrder]<=(3)) |
| ThesisRegistrations | CK__ThesisReg__Statu__4F47C5E3 | ([Status]='Cancelled' OR [Status]='Rejected' OR [Status]='Approved' OR [Status]='Pending') |
| ThesisRounds | CHK_ThesisRounds_Dates | ([RegistrationEnd]>=[RegistrationStart]) |
| ThesisRounds | CK__ThesisRou__MaxGr__2180FB33 | ([MaxGroupSize]>=(1)) |
| ThesisRounds | CK__ThesisRou__Statu__236943A5 | ([Status]='Closed' OR [Status]='Defense' OR [Status]='InProgress' OR [Status]='Open' OR [Status]='Draft') |
| ThesisSubmissions | CK__ThesisSub__Statu__607251E5 | ([Status]='Approved' OR [Status]='NeedsRevision' OR [Status]='Submitted') |
| ThesisSubmissions | CK__ThesisSub__Versi__5D95E53A | ([VersionNumber]>=(1)) |
| ThesisTopics | CHK_Topic_Proposer | ([LecturerId] IS NOT NULL OR [ProposedByStudentId] IS NOT NULL) |
| ThesisTopics | CK__ThesisTop__Appro__2FCF1A8A | ([ApprovalStatus]='Rejected' OR [ApprovalStatus]='Approved' OR [ApprovalStatus]='RevisionRequired' OR [ApprovalStatus]='Pending') |
| ThesisTopics | CK__ThesisTop__MaxGr__2BFE89A6 | ([MaxGroupCount]>=(1)) |
| ThesisTopics | CK__ThesisTop__MaxSt__2DE6D218 | ([MaxStudentsPerGroup]>=(1)) |


Tất cả CHECK đang bật/trusted và không có dòng hiện tại trả FALSE; NULL/UNKNOWN được xử lý theo quy tắc CHECK SQL Server, không tự coi là NOT NULL.


| Bảng.cột | DEFAULT SQL | EF khai báo tường minh |
| --- | --- | --- |
| AcademicTerms.IsCurrent | ((0)) | Không |
| InternshipDiaries.IsConfirmedByEnterprise | ((0)) | Không |
| Notifications.IsRead | ((0)) | Không |
| Students.AccumulatedCredits | ((0)) | Không |
| SubmissionFeedbacks.RequireRevision | ((0)) | Không |


Trigger DML bảng: **0**. Trigger cấp database: **0** trong metadata đọc được. Không kiểm tra/sửa trigger cấp server vì không thuộc schema ứng dụng được giao.

</details>


<details>
<summary>Phụ lục E — 36 bảng nội bộ SQL Server, chỉ thống kê catalog</summary>


| Bảng sys | Loại nội bộ | Đối tượng cha | Số dòng ước lượng catalog |
| --- | --- | --- | --- |
| backup_metadata_store | CONTAINED_FEATURES | — | 0 |
| db_ledger_blocks | CONTAINED_FEATURES | — | 0 |
| db_ledger_digest_locations | CONTAINED_FEATURES | — | 0 |
| db_ledger_transactions | CONTAINED_FEATURES | — | 0 |
| filestream_tombstone_2073058421 | FILESTREAM_TOMBSTONE | — | 0 |
| filetable_updates_2105058535 | FILETABLE_UPDATES | — | 0 |
| ledger_columns_history_internal | CONTAINED_FEATURES | — | 0 |
| ledger_columns_history_internal_history | CONTAINED_FEATURES | — | 0 |
| ledger_tables_history_internal | CONTAINED_FEATURES | — | 0 |
| ledger_tables_history_internal_history | CONTAINED_FEATURES | — | 0 |
| persistent_version_store | CONTAINED_FEATURES | — | 0 |
| persistent_version_store_long_term | CONTAINED_FEATURES | — | 0 |
| plan_persist_context_settings | QUERY_CONTEXT_SETTINGS | — | 6 |
| plan_persist_plan | QUERY_DISK_STORE_PLAN | — | 73 |
| plan_persist_plan_feedback | QUERY_DISK_STORE_PLAN_FEEDBACK | — | 15 |
| plan_persist_plan_forcing_locations | QUERY_DISK_STORE_PLAN_FORCING_LOCATIONS | — | 0 |
| plan_persist_query | QUERY_DISK_STORE_QUERY | — | 69 |
| plan_persist_query_hints | QUERY_DISK_STORE_QUERY_HINTS | — | 0 |
| plan_persist_query_template_parameterization | QUERY_DISK_STORE_QUERY_TEMPLATE_PARAMETERIZATION | — | 0 |
| plan_persist_query_text | QUERY_DISK_STORE_QUERY_TEXT | — | 69 |
| plan_persist_query_variant | PLAN_PERSIST_QUERY_VARIANT_TABLE | — | 0 |
| plan_persist_replicas | QUERY_DISK_STORE_REPLICAS | — | 0 |
| plan_persist_runtime_stats | QUERY_DISK_STORE_RUNTIME_STATS | — | 0 |
| plan_persist_runtime_stats_interval | QUERY_DISK_STORE_RUNTIME_STATS_INTERVAL | — | 26 |
| plan_persist_runtime_stats_v2 | QUERY_DISK_STORE_RUNTIME_STATS_V2 | — | 256 |
| plan_persist_wait_stats | QUERY_DISK_STORE_WAIT_STATS | — | 0 |
| plan_persist_wait_stats_v2 | QUERY_DISK_STORE_WAIT_STATS_V2 | — | 372 |
| queue_messages_1977058079 | QUEUE_MESSAGES | QueryNotificationErrorsQueue | 0 |
| queue_messages_2009058193 | QUEUE_MESSAGES | EventNotificationErrorsQueue | 0 |
| queue_messages_2041058307 | QUEUE_MESSAGES | ServiceBrokerQueue | 0 |
| sqlagent_job_history | CONTAINED_FEATURES | — | 0 |
| sqlagent_jobs | CONTAINED_FEATURES | — | 0 |
| sqlagent_jobsteps | CONTAINED_FEATURES | — | 0 |
| sqlagent_jobsteps_logs | CONTAINED_FEATURES | — | 0 |
| syscommittab | TRACKED_COMMITTED_TRANSACTIONS | — | 0 |
| wpr_bucket_table | CONTAINED_FEATURES | — | 0 |


Số liệu này có thể thay đổi do Query Store và hoạt động nội bộ của SQL Server ngay cả khi người rà soát chỉ gửi SELECT. Không đọc nội dung nghiệp vụ từ các bảng nội bộ và không coi chúng là đối tượng seed.

</details>


## Cập nhật GPA và quy ước bàn giao — 20/11/2026

- Theo yêu cầu trực tiếp của chủ dự án, đã gán GPA ngẫu nhiên từ **2,00 đến 4,00**, hai chữ số thập phân, cho **318 sinh viên** hiện có trong `DO_AN_TOT_NGHIEP`. Trước cập nhật, cả 318 hồ sơ đều có GPA NULL. Chỉ cập nhật cột `dbo.Students.GPA`, có transaction Serializable và bản sao GPA cũ được mã hóa bằng Windows DPAPI tại máy, không đưa bản sao lên GitHub.
- Đọc lại sau commit SQL: **318/318** hồ sơ có GPA trong khoảng cho phép, **0** giá trị thiếu hoặc ngoài khoảng, **159** giá trị GPA khác nhau, nhỏ nhất **2,00**, lớn nhất **4,00**. Đã đối chiếu tất cả các cột còn lại của `Students` trong transaction và xác nhận không đổi; không sửa schema.
- Các GPA vừa gán là số minh họa theo yêu cầu, không phải điểm học vụ đã được nhà trường xác minh. Thao tác này không thay cấu hình ngưỡng GPA/tín chỉ để xét đăng ký thực tập hoặc cách lưu điều kiện theo đợt.
- Đã rà soát mã bộ `Stage2.Checks`: runner hiện chỉ cho phép SQLite RAM; kiểm tra tiếp nhận đồng thời đang dùng SQLite, kiểm tra hạn mức và hai phiên bản báo cáo hiện có chưa chứng minh cạnh tranh native SQL Server. Việc xác minh SQL Server vẫn chờ server/database thử cụ thể được phép ghi; nghiệm thu Giai đoạn 2 vẫn chờ chủ dự án xác nhận. Chưa chạy kiểm tra SQL Server cho các luồng này.
- File tài liệu cập nhật trong lượt bàn giao GitHub: `AGENTS.md` và `README.md` ở workspace, cùng `AGENTS.md` và `README.md` tại `source/DoAnTotNghiep`. Đã lấy commit README mới từ remote bằng fast-forward trước khi sửa, giữ các chỉnh sửa có sẵn. Lượt tài liệu này không thay code ứng dụng và không chạy lại build/bộ kiểm tra; các kết quả kiểm thử bên dưới giữ nguyên thời điểm ghi nhận. Kiểm tra diff và trạng thái Git trước khi commit/push; kết quả đẩy và đường dẫn commit được báo trong cuộc trò chuyện sau khi xác minh.

## Rà soát và sửa phân quyền SQL — 19/11/2026

Theo yêu cầu kiểm tra/sửa phân quyền của chủ dự án, đã đọc trực tiếp `DO_AN_TOT_NGHIEP`, đối chiếu `Roles`/`UserRoles` với `Students`, `Lecturers`, `Companies` và sửa đúng lỗi tìm được. **Trước sửa:** 318 hồ sơ Student hợp lệ nhưng 319 liên kết Student, do một Admin được gán thêm Student mà không có hồ sơ sinh viên. Lecturer và Employer đều khớp hồ sơ, doanh nghiệp hiện tại đã Approved. Không phát hiện hoán đổi vai trò giữa ba loại hồ sơ.

**Đã áp dụng lên SQL Server chính:** xóa đúng **1** liên kết Student thừa trên Admin, giữ Admin và thêm **1** audit `Account.Update` để cookie cũ của tài khoản đó phải đăng nhập lại. Actor của tác vụ bảo trì để NULL, không giả danh tài khoản Admin. Script [sửa quyền có điều kiện](database/maintenance/20261119-remove-student-role-without-profile-from-admin.sql) mặc định `@Apply = 0` chỉ xem số ứng viên; lượt sửa được yêu cầu này bật áp dụng trong bộ nhớ. Có transaction Serializable, khóa chung role Admin, chặn nếu có hơn một ứng viên hoặc số dòng ảnh hưởng khác dự kiến. Không chạy lại script khởi tạo/seed, không đổi schema và không dùng database chính cho fixture hay thử rollback.

| Vai trò trong SQL sau sửa | RoleId thực tế | Số tài khoản | Hồ sơ khớp vai trò |
| --- | --- | --- | --- |
| Student | 1 | 318 | 318/318 |
| Lecturer | 2 | 1 | 1/1 |
| Employer | 4 | 1 | 1/1, Approved |
| Admin | 5 | 1 | Không yêu cầu hồ sơ tác nghiệp |

Khoảng trống RoleId là hợp lệ; ứng dụng cấp/kiểm tra theo `RoleCode`, không suy diễn quyền từ thứ tự seed hoặc đánh lại số ID. Đọc lại SQL sau commit: không còn role tác nghiệp thiếu hồ sơ và không còn Admin kiêm Student không có hồ sơ. Trong cùng transaction áp dụng, đã đối chiếu dấu SHA-256 của bảng trước/sau, chỉ xuất kết quả đúng/sai, không xuất dữ liệu hoặc dấu băm: **Users, Roles, Students, Lecturers, Companies và mọi liên kết quyền khác đều không đổi**. Bảo toàn mật khẩu, trạng thái tài khoản, dữ liệu sinh viên và thông tin doanh nghiệp.

**Sửa phòng ngừa trong ứng dụng:** `AccessRoles` giờ yêu cầu có hồ sơ Student/Lecturer tương ứng; Employer tiếp tục cần Company Approved. Tải đủ hồ sơ khi đăng nhập, kiểm tra cookie và cấp cookie mới sau đổi mật khẩu. Quyền được gán vẫn hiện đầy đủ cho Admin quản lý; tài khoản nhiều vai trò chỉ nhận quyền đủ điều kiện, không bị lặp đăng nhập vì một role thừa thiếu hồ sơ. Cookie Student/Lecturer mất hiệu lực khi hồ sơ tương ứng không còn. Không thay cơ chế cookie, PasswordHasher hoặc quyền Admin.

- File ứng dụng: [AccountService.cs](source/DoAnTotNghiep/Services/AccountService.cs), [AccountCookieEvents.cs](source/DoAnTotNghiep/Security/AccountCookieEvents.cs), [AccountController.cs](source/DoAnTotNghiep/Controllers/AccountController.cs). Giữ nguyên các thay đổi chưa commit có sẵn.
- Kiểm thử mới: [RoleProfiles.cs](tests/Stage1.Checks/RoleProfiles.cs), nối vào [runner Giai đoạn 1](tests/Stage1.Checks/Program.cs). Thêm **34 assertion** gồm ma trận 4×4 với RoleId 1/2/4/5, role thiếu hồ sơ, tài khoản nhiều role có một hồ sơ thiếu, cookie cũ và đăng nhập mới sau mất hồ sơ. Tất cả dữ liệu giả chỉ ở SQLite RAM.
- Build ba project `Stage1.Checks`, `EmployerAccess.Checks`, `Stage2.Checks` từ workspace root bằng `dotnet build <project> --no-restore -p:UseSharedCompilation=false -p:UseAppHost=false -nodeReuse:false -p:OutDir=F:/DO_AN_TOT_NGHIEP/.qa/role-sql-review-20261119/`: cả ba exit code **0**, **0 cảnh báo, 0 lỗi**. `git diff --check` cho ba file ứng dụng đạt.
- Chạy từng DLL bằng `dotnet F:/DO_AN_TOT_NGHIEP/.qa/role-sql-review-20261119/<suite>.dll`: **Stage1.Checks 241/0/0**, **EmployerAccess.Checks 55/0/0**, **Stage2.Checks 109/0/0** theo Passed/Failed/Skipped, cả ba exit code **0**. Tổng **405 assertion đạt** bằng SQLite RAM/TestServer; không truy cập SQL Server trong các bộ kiểm tra. Kiểm tra đổi/khôi phục mật khẩu bốn vai trò và quyền theo hồ sơ/phân công vẫn đạt.
- Các runner đã kết thúc; không mở cổng HTTP kiểm thử. Output build giữ tại `.qa/role-sql-review-20261119/`. Website có sẵn PID **10288** được giữ nguyên, chưa khởi động lại để nạp code phòng ngừa mới; phần sửa liên kết quyền SQL đã commit. Cần chạy lại website để nạp code mới và đăng nhập lại tài khoản bị sửa quyền. Chưa kiểm chứng giao diện trên phiên website thật hoặc kiểm thử tải/cạnh tranh SQL Server cho thay đổi này.

## Làm rõ lối vào đăng tin doanh nghiệp — 19/11/2026

Chủ dự án chưa thấy chức năng đăng tin. Controller và biểu mẫu đăng tin thực tập đã có; trước lượt này, nút đăng tin chỉ nằm trong danh sách của mục “Thực tập”. Đã thêm mục **Đăng tin thực tập** vào menu doanh nghiệp, đổi nhãn danh sách thành **Tin tuyển thực tập**, đồng thời thêm nút **Đăng tin thực tập** và **Quản lý tin đã đăng** ngay trên Tổng quan doanh nghiệp. Menu đánh dấu đúng mục đang mở. Chỉ sửa giao diện; giữ nguyên quyền Employer đã duyệt, đợt đang mở và quy trình gửi Admin duyệt.

- File sửa: [sidebar dashboard](source/DoAnTotNghiep/Views/Shared/_DashboardSidebar.cshtml), [Tổng quan dashboard](source/DoAnTotNghiep/Views/Shared/_DashboardOverview.cshtml) và README này. Giữ các thay đổi chưa commit có sẵn.
- Build từ workspace root: `dotnet build tests/Stage2.Checks/Stage2.Checks.csproj --no-restore -p:UseSharedCompilation=false -p:UseAppHost=false -nodeReuse:false -p:OutDir=F:/DO_AN_TOT_NGHIEP/.qa/employer-posting-review-20261119/`, exit code **0**, **0 cảnh báo, 0 lỗi**.
- Chrome dùng `tests/Stage2.Checks/browser-checks.cjs` với DLL output riêng; bổ sung tạm 12 kiểm tra điều hướng/dashboard trong bộ nhớ bằng Node, không sửa file kiểm tra. Kết quả **Passed: 42, Failed: 0, Skipped: 0**, exit code **0**: gồm 30 kiểm tra luồng cũ và 12 kiểm tra mới về nút ở 320/390/1440 px, không tràn ngang, mở đúng form từ dashboard/menu, trạng thái menu và không hiện thao tác Employer trên dashboard ba vai trò khác. Không lỗi JavaScript/tải tài nguyên. `git diff --check` cho hai view đạt.
- Chỉ dùng SQLite RAM/TestServer và tài khoản giả; không truy cập/ghi database chính, không thay tài khoản thật hoặc cấu hình kết nối. Máy chủ thử đã dừng, cổng **50437** đã giải phóng. Output build còn tại `.qa/employer-posting-review-20261119/`: cơ chế phê duyệt tự động chặn lệnh xóa với lý do “blocked by policy”, nên chưa dọn thư mục này.
- Website có sẵn PID **10288** được giữ nguyên; chưa khởi động lại để nạp Razor đã biên dịch mới và chưa kiểm chứng giao diện trên phiên website thật. Khi chạy lại ứng dụng, doanh nghiệp đã được duyệt có thể mở **Tổng quan → Đăng tin thực tập** hoặc truy cập `/Employer/Internships/Create`; cần có đợt đang mở để gửi tin hợp lệ.

## Giai đoạn 2 — triển khai luồng thực tập, 19/11/2026

**Đã triển khai và kiểm tra luồng thực tập cho bốn vai trò trong RAM/HTTP/Chrome.** Chủ dự án yêu cầu bắt đầu Giai đoạn 2 và xem lại vào hôm sau; mục nghiệm thu Giai đoạn 2 vẫn để `[ ]`. Kiểm thử native SQL Server của Giai đoạn 1 tiếp tục để `[ ]` riêng, không cản trở lượt triển khai này.

**GPA theo yêu cầu:** dữ liệu giả trong `Stage2.Checks` có GPA ngẫu nhiên trên thang 0–4, dùng seed `20261119` để có thể lặp lại; có thêm các ca GPA thấp/thiếu và thiếu tín chỉ. Không sinh GPA trong service nghiệp vụ, không điền hoặc ghi đè GPA của sinh viên thật. Các bản ghi demo nằm trong SQLite RAM, CV/báo cáo thử nằm trong thư mục TEMP riêng; đều được dọn khi dừng runner.

### Chức năng đã nối vào giao diện

- **Admin:** tạo/sửa đợt ở trạng thái Draft, chọn khoa và học kỳ, đặt lịch theo giờ Việt Nam; mở đăng ký → bắt đầu thực tập → đóng đợt. Chặn lịch sai, form cũ và mở đợt khi thiếu điều kiện học vụ. Duyệt/từ chối/đóng tin, ghi lý do từ chối để doanh nghiệp xem; phân công giảng viên cùng khoa, kiểm tra tài khoản/role còn hợp lệ và hạn mức theo đợt. URL thực tập cũ chuyển tới màn hình quản lý mới.
- **Employer Approved:** đăng/sửa tin của đơn vị mình, mô tả/yêu cầu/quyền lợi/địa điểm/chỉ tiêu/hạn; mỗi lần sửa gửi duyệt lại. Chỉ xem hồ sơ nộp vào tin của mình; tiếp nhận/từ chối, tạo phân công cùng transaction. Mỗi sinh viên có tối đa một phân công trong đợt; các hồ sơ còn chờ khác trong cùng đợt chuyển Withdrawn khi đã được tiếp nhận. Kiểm tra lại chỉ tiêu khi lưu; bản ghi phân công và hồ sơ đã tiếp nhận được giữ nguyên khi sửa tin.
- **Student:** tìm vị trí đã duyệt, còn hạn và đang mở trong khoa của mình; tìm theo vị trí/doanh nghiệp/địa điểm, lọc đợt và phân trang server 20 dòng. Ứng tuyển bằng CV PDF của mình, có thư ứng tuyển; chặn trùng, sai khoa/đợt, hết hạn, thiếu GPA/tín chỉ, đủ chỉ tiêu hoặc đã có phân công. Có thể rút hồ sơ chưa tiếp nhận; không nhận StudentId, CompanyId, trạng thái hoặc role từ form để cấp quyền.
- **Nhật ký/báo cáo:** Student nộp nhật ký tuần và PDF đề cương/giữa kỳ/cuối kỳ cho phân công của mình. Tuần 1 tính từ ngày bắt đầu đợt, mỗi tuần 7 ngày; chặn ngày ngoài tuần/đợt hoặc ở tương lai, không ghi đè nhật ký tuần đã nộp. Mỗi lần nộp báo cáo tạo phiên bản mới, giữ tệp cũ và phản hồi theo từng phiên bản. Employer xác nhận/nhận xét nhật ký, đánh giá báo cáo; Lecturer được phân công nhận xét nhật ký và duyệt/yêu cầu sửa báo cáo. Sinh viên được xem phản hồi của mình. Chặn ghi khi đợt/phân công đã dừng hoặc ngoài thời gian thực tập.
- **Tệp riêng tư:** CV tối đa 5 MB, báo cáo tối đa 10 MB, nhận PDF có phần mở đầu đúng định dạng; tên lưu là GUID do server sinh. Mặc định lưu dưới `App_Data/InternshipFiles`, ngoài `wwwroot`; cấu hình trỏ vào `wwwroot` bị từ chối. Tải qua endpoint kiểm tra lại quyền từng hồ sơ/phân công, trả attachment với `no-store` và `nosniff`; không nhận URL hoặc đường dẫn tệp tùy ý. Tệp của lần ghi thất bại được dọn; các phiên bản đã lưu được giữ lại.
- **Giao diện:** giữ layout Gentelella navy–mint, thẻ trắng và nền sáng; thêm menu thực tập cho bốn vai trò, thông báo lưu/lỗi, trạng thái rỗng và phân trang server. Đã kiểm tra 320/390/1440 px, không tràn toàn trang, không lỗi JavaScript hoặc tải tài nguyên. Chưa thêm rubric, tự tính/công bố điểm cuối hoặc quy trình khóa luận.

### Điều kiện GPA/tín chỉ và giới hạn cần xem lại

`InternshipRounds` hiện chưa có cột ngưỡng GPA/tín chỉ. Lượt này giữ nguyên Entity/schema, dùng `InternshipPolicy` đọc cấu hình phía server: `Internship:Eligibility:Default:MinimumGpa` và `MinimumCredits`; có thể đặt riêng dưới `Internship:Eligibility:Rounds:{id}:MinimumGpa`/`MinimumCredits`. Nếu có cấu hình riêng theo đợt thì phải có đủ cả hai giá trị hợp lệ; không tự bỏ qua phần thiếu để mở đăng ký. GPA tối thiểu thuộc 0–4, tín chỉ không âm; GPA sinh viên bị thiếu không được coi là đủ điều kiện.

**Ngưỡng GPA 2.0 và 60 tín chỉ chỉ được cấu hình trong runner RAM/demo để kiểm tra, không phải quyết định nghiệp vụ của nhà trường.** Chưa thay cấu hình thật. Admin nhìn thấy điều kiện hiện hành trên màn hình; chưa có biểu mẫu lưu ngưỡng theo đợt vào database. Cần chủ dự án chốt ngưỡng và cách quản trị/lưu lâu dài trước khi mở đợt thật; nếu cần thêm cột thì phải duyệt SQL riêng, không tự chạy migration/script.

Các thao tác ghi dùng transaction Serializable và khóa chung hiện có; form sửa/duyệt/nhận xét kiểm tra phiên bản. Đã kiểm tra hai lần tiếp nhận đồng thời không vượt chỉ tiêu trong SQLite. Chưa xác minh khóa/cạnh tranh native SQL Server cho Giai đoạn 2; chưa kết nối hoặc ghi SQL Server, chưa tạo/xóa database, chưa sửa connection string/schema/dữ liệu thật. Nhận xét và duyệt báo cáo ở Giai đoạn 2 chưa thay thế rubric, tổng hợp và công bố điểm ở Giai đoạn 4. Hiện chỉ hỗ trợ tệp PDF; dịch vụ tệp khóa luận/mã nguồn chưa triển khai. Chưa chạy HTTPS Production hoặc SMTP thật.

### Kết quả kiểm tra cuối lượt

| Bộ kiểm tra | Kết quả thực tế |
| --- | --- |
| [Stage2.Checks](tests/Stage2.Checks/Stage2.Checks.csproj) | **Passed: 109, Failed: 0, Skipped: 0**, exit code 0; SQLite RAM/TestServer, form/cookie/CSRF thật |
| [Chrome Giai đoạn 2](tests/Stage2.Checks/browser-checks.cjs) | **Passed: 30, Failed: 0, Skipped: 0**, exit code 0; luồng bốn vai trò từ mở đợt tới nhận xét báo cáo, hai phiên bản và responsive |
| Hồi quy `Stage1.Checks` trên code ứng dụng mới | **Passed: 207, Failed: 0, Skipped: 0**, exit code 0 |
| Hồi quy Chrome Giai đoạn 1 | **Passed: 16, Failed: 0, Skipped: 0**, exit code 0; thêm/import/Excel bàn giao và giao diện Admin |
| Build ứng dụng và hai project Stage1/Stage2 | **0 cảnh báo, 0 lỗi**, exit code 0; output tách biệt để không ghi đè DLL website đang chạy |

Các con số là số assertion có PASS, gồm cả đăng nhập chuẩn bị phiên, không phải số quy trình độc lập. Các ca từ chối gồm sai role/chủ sở hữu, thiếu CSRF, trường giả, thiếu/thấp GPA hoặc tín chỉ, CV giả định dạng/quá dung lượng, nộp trùng, hết hạn, form cũ, vượt chỉ tiêu/hạn mức, giảng viên khác khoa và tải/ghi tệp sai phân công. Đã sửa lỗi bind phiên bản trống trên form tạo mới, xác nhận lại bằng cả HTTP và Chrome; thiếu hạn ứng tuyển trả lỗi validation thay vì lỗi server. Phản hồi báo cáo được tính vào phiên bản chống form cũ ngay cả khi trạng thái báo cáo không đổi.

**Dọn sau test:** RAM và các thư mục fixture/DevMail/CV/báo cáo trong TEMP đã được dọn khi runner kết thúc; không lưu screenshot hoặc báo cáo riêng. Không còn tiến trình Stage1/Stage2/Chrome thử; các cổng loopback **64496, 57757, 63107, 62471** đã giải phóng. Đã xóa thư mục build tạm `.qa/stage2-review-mwmekotr` sau khi xác minh đúng đường dẫn và tiến trình. Website có sẵn PID **16680** được giữ nguyên; chưa khởi động lại website thật để nạp code mới. Khi xem trên website thật, cần dừng phiên cũ đúng terminal rồi chạy lại; chưa mở đợt hoặc tạo dữ liệu minh họa trên database chính.

### File liên quan và cách chạy lại/demo

- Controller mới: `Areas/Admin/Controllers/InternshipRoundsController.cs`, `Controllers/{Employer,Student,Lecturer}InternshipsController.cs`, `InternshipControllerBase.cs`, `InternshipFilesController.cs`. `DashboardController.Internships` chuyển tới màn hình mới.
- Service mới: `InternshipRoundService.cs`, `InternshipRecruitmentService.cs`, `InternshipPlacementService.cs`, `InternshipSupport.cs`/`InternshipPolicy`, `PrivateInternshipFiles.cs`; đăng ký DI trong `Program.cs`.
- View model: [InternshipViewModels.cs](source/DoAnTotNghiep/Models/ViewModels/InternshipViewModels.cs). Giao diện: [Views/Internships](source/DoAnTotNghiep/Views/Internships), [internships.css](source/DoAnTotNghiep/wwwroot/css/internships.css); sửa `_DashboardLayout.cshtml` và `_DashboardSidebar.cshtml` để nạp CSS có phạm vi và thêm menu, không sửa bundle vendor.
- Kiểm tra: [tests/Stage2.Checks](tests/Stage2.Checks) gồm `Program.cs`, `Workflow.cs`, `FailureChecks.cs`, `BrowserHost.cs`, `browser-checks.cjs`, project console `net10.0`. Dùng các phiên bản MVC.Testing/SQLite đã có; không đổi dependency ứng dụng. `tests/Stage1.Checks/TestApp.cs` thêm cấu hình tùy chọn cho fixture RAM; bộ Stage1 vẫn đạt 207/16 như trên. Các thay đổi chưa commit từ trước được giữ nguyên.

Các lệnh dưới đây chạy từ `F:\DO_AN_TOT_NGHIEP`, dùng output riêng như lượt đã kiểm tra. Thư mục output của lượt này đã được xóa; build sẽ tạo lại khi chủ dự án chạy lệnh:

```powershell
$reviewOut = 'F:/DO_AN_TOT_NGHIEP/.qa/stage2-review-mwmekotr'
dotnet restore tests/Stage2.Checks/Stage2.Checks.csproj --no-dependencies --ignore-failed-sources
dotnet build tests/Stage2.Checks/Stage2.Checks.csproj --no-restore -p:UseSharedCompilation=false -p:UseAppHost=false -nodeReuse:false ("-p:OutDir=$reviewOut/")
dotnet "$reviewOut/Stage2.Checks.dll"
$env:STAGE2_CHECKS_DLL = "$reviewOut/Stage2.Checks.dll"
node tests/Stage2.Checks/browser-checks.cjs
```

Để tự xem giao diện và sửa dữ liệu GPA giả trong RAM, sau build có thể mở terminal riêng chạy `dotnet "$reviewOut/Stage2.Checks.dll" --browser-host`, mở URL loopback được in sau `STAGE2_BROWSER_READY`. Các tài khoản fixture được định nghĩa trong [TestApp.cs](tests/Stage1.Checks/TestApp.cs) và `Stage2.Checks/Program.cs`; không dùng tài khoản thật cho demo RAM. Ngưỡng demo đã có 2.0/60; khoa/học kỳ và GPA giả được chuẩn bị, đợt/tin vẫn do Admin/Employer tạo qua giao diện. Nhấn Enter tại terminal để dừng; dữ liệu và tệp demo được dọn. Demo không thay cấu hình kết nối của website thật.

Hồi quy đã chạy bằng `dotnet "$reviewOut/Stage1.Checks.dll"` sau build project Stage1 cùng `OutDir`; Chrome Stage1 dùng launcher `node -e` như mục nghiệm thu Giai đoạn 1 dưới đây, chỉ đổi đường dẫn DLL sang output của lượt này. Không chạy lại bộ Employer 55 hoặc cấp tài khoản 46 trong lượt triển khai Giai đoạn 2; các kết quả tương ứng phía dưới thuộc lượt rà soát Giai đoạn 1 trước đó.

## Rà soát để chủ dự án nghiệm thu Giai đoạn 1 — 19/11/2026

Đã chạy lại phần kiểm tra an toàn bằng dữ liệu tổng hợp trong SQLite RAM/TestServer và Chrome. **Chủ dự án đã xác nhận nghiệm thu phạm vi RAM/HTTP/Chrome và yêu cầu tích checklist ngày 19/11/2026**, với các giới hạn dưới đây. Mục chủ dự án nghiệm thu được đánh dấu `[x]` theo xác nhận trực tiếp này; mục native SQL Server/CLI trực tiếp vẫn `[ ]` vì chưa chạy. Lượt này chỉ cập nhật `README.md`, giữ nguyên code ứng dụng, bộ kiểm thử, connection string, dependency và các thay đổi chưa commit đã có.

| Bộ kiểm tra chạy lại | Kết quả thực tế |
| --- | --- |
| `Stage1.Checks` | **Passed: 207, Failed: 0, Skipped: 0**, exit code 0; SQLite RAM/HTTP, cookie và antiforgery thật |
| `EmployerAccess.Checks` | **Passed: 55, Failed: 0, Skipped: 0**, exit code 0; SQLite RAM/TestServer |
| `StudentProvisioning.UnitChecks` | **46 dòng PASS**, thông báo `All provisioning checks passed`, exit code 0; đọc/xuất tới 10.000 dòng và tạo 1.000 tài khoản trong RAM. Runner không xuất tổng Passed/Failed/Skipped |
| Chrome qua `browser-checks.cjs` | **Passed: 16, Failed: 0, Skipped: 0**, exit code 0; dùng DLL vừa build trong thư mục tạm |
| Build ứng dụng cùng ba project kiểm tra | Cả ba lệnh build đều **0 cảnh báo, 0 lỗi**, exit code 0; SDK `10.0.100`, package sẵn có, không restore |

**Kịch bản đã đối chiếu:** Admin thêm/import Student, Excel bàn giao đúng người/tải một lần/hết hạn, cấp lại mật khẩu và từ chối form cũ; Admin tạo/sửa/khóa/mở Lecturer với khoa và hạn mức 0; Employer đăng ký Pending, duyệt/từ chối và thu hồi quyền khi không còn Approved; ma trận quyền 4×4, phạm vi bản ghi, hồ sơ Student chỉ sửa điện thoại/kỹ năng, đổi mật khẩu tự nguyện và khôi phục local cho bốn vai trò; danh mục, liên kết học vụ và bảo vệ Admin cuối. Các tình huống cấp lại/duyệt/khóa chéo và logic bootstrap đồng thời đạt trong SQLite.

**Phạm vi giao diện Chrome:** bảng Admin có đủ 8 cột và đúng ngành/khoa theo lớp, sidebar navy của template, thêm Student không yêu cầu nhập trùng ngành/khoa, xem trước/xác nhận import, tải Excel bàn giao và kiểm tra mật khẩu không xuất hiện trong HTML. Danh sách Student không tràn toàn trang ở 320/390 px; không ghi nhận lỗi JavaScript hoặc tải tài nguyên. Lượt này không kiểm tra trực quan toàn bộ màn hình của bốn vai trò; bằng chứng hồ sơ Student responsive ngày 15/11 giữ nguyên giá trị lịch sử.

**Giới hạn của phạm vi đã nghiệm thu:** chưa có database `DO_AN_STAGE1_TEST_*` cụ thể được duyệt, chưa chạy native SQL Server hoặc tiến trình CLI trực tiếp trên SQL Server; SQLite không chứng minh khóa/giao dịch/cạnh tranh SQL Server. Chưa kiểm tra HTTPS Production hoặc gửi SMTP thật. Lượt này không kết nối SQL Server, không tạo/xóa database, không ghi tài khoản thật và không triển khai Giai đoạn 2. Xác nhận nghiệm thu không thay thế bằng chứng kiểm thử SQL Server hoặc cấp quyền ghi lên database chưa được chỉ định.

**Dọn sau kiểm tra:** không còn thư mục `DoAnStage1-*` chứa DevMail/dữ liệu thử trong TEMP; RAM được giải phóng khi runner kết thúc, context tải Excel và Chrome thử đã đóng. Bridge loopback dừng, cổng **52447** đã giải phóng; kiểm tra lại không còn tiến trình runner/Chrome thử. Thư mục build riêng `.qa/stage1-review-mwmdi0qa` đã xóa sau khi xác minh đường dẫn và tiến trình. Phiên website có sẵn PID **16680** được giữ nguyên; lượt này không khởi động website dùng database chính và không lưu screenshot/báo cáo riêng.

<details>
<summary>Lệnh đã thực hiện từ workspace root và cách dùng bản build tách biệt</summary>

Thư mục output dưới đây chỉ dành cho lượt kiểm tra này và đã được dọn. `OutDir` giữ DLL của phiên website đang chạy ở vị trí cũ.

```powershell
$reviewRoot = 'F:/DO_AN_TOT_NGHIEP/.qa/stage1-review-mwmdi0qa'
foreach ($project in @(
    'tests/Stage1.Checks/Stage1.Checks.csproj',
    'tests/EmployerAccess.Checks/EmployerAccess.Checks.csproj',
    'tests/StudentProvisioning.UnitChecks/StudentProvisioning.UnitChecks.csproj'
)) {
    dotnet build $project --no-restore -p:UseSharedCompilation=false -p:UseAppHost=false -nodeReuse:false ('-p:OutDir=' + $reviewRoot + '/')
    if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
}
dotnet "$reviewRoot/Stage1.Checks.dll"
dotnet "$reviewRoot/EmployerAccess.Checks.dll"
dotnet "$reviewRoot/StudentProvisioning.UnitChecks.dll"
```

Chrome dùng nguyên script đã có; launcher trong tiến trình Node chỉ đổi đường dẫn DLL con sang bản vừa build, không sửa file kiểm thử hoặc cấu hình ứng dụng:

```powershell
$env:STAGE1_REVIEW_DLL = "$reviewRoot/Stage1.Checks.dll"
$browserLauncher = @'
const cp = require('node:child_process');
const path = require('node:path');
const originalSpawn = cp.spawn;
const defaultDll = path.resolve('tests/Stage1.Checks/bin/Debug/net10.0/Stage1.Checks.dll');
cp.spawn = function(command, args, options) {
  if (command === 'dotnet' && path.resolve(args[0]) === defaultDll) {
    args = [process.env.STAGE1_REVIEW_DLL, ...args.slice(1)];
  }
  return originalSpawn(command, args, options);
};
require('./tests/Stage1.Checks/browser-checks.cjs');
'@
node -e $browserLauncher
```

</details>

## Hoàn thiện Giai đoạn 1 — kiểm tra 18/11/2026

**Phần triển khai và kiểm tra RAM/HTTP/Chrome đã hoàn tất theo phạm vi bên dưới; chủ dự án xác nhận nghiệm thu phạm vi này ngày 19/11/2026.** Kiểm tra cạnh tranh native SQL Server và chạy CLI trực tiếp trên SQL Server còn chờ database thử cụ thể được phép ghi. Không tự tạo database thử hoặc ghi lên `DO_AN_TOT_NGHIEP` để tích checklist. Kết quả và giới hạn nghiệm thu hiện hành nằm ở mục rà soát ngày 19/11 phía trên.

### Thay đổi ứng dụng trong lượt hoàn thiện

- Danh sách `/Admin/Students` có thêm **Ngành**, **Khoa**, truy vấn từ `Students → Classes → Majors → Departments` trong phép chiếu của truy vấn phân trang. Không thêm cột SQL, không đổi mẫu Excel 5 cột, không bắt sinh viên nhập lại học vụ. Giữ layout/CSS navy–mint hiện có, bảng có vùng cuộn riêng.
- File sửa: [StudentAccountViewModels.cs](source/DoAnTotNghiep/Areas/Admin/Models/StudentAccountViewModels.cs), [StudentAccountService.cs](source/DoAnTotNghiep/Services/StudentAccountService.cs), [Students/Index.cshtml](source/DoAnTotNghiep/Areas/Admin/Views/Students/Index.cshtml).
- [AdminBootstrap.cs](source/DoAnTotNghiep/Security/AdminBootstrap.cs) nhận thêm `TextReader` tùy chọn để kiểm tra nhập CLI độc lập và hai lần gọi đồng thời. Cách gọi `--create-admin`, đọc stdin, che mật khẩu trên terminal và điều kiện tạo Admin ngoài thực tế giữ nguyên.
- Giữ phần kiểm tra quyền Employer đã làm trước đó; không sửa Entity scaffold, migration, cấu trúc/dữ liệu database chính hoặc dependency ứng dụng. Không triển khai controller/service nghiệp vụ thực tập hay khóa luận.

### Kết quả đã thực hiện

| Bộ kiểm tra | Kết quả và bằng chứng |
| --- | --- |
| [Stage1.Checks](tests/Stage1.Checks/Stage1.Checks.csproj) | **Passed: 207, Failed: 0, Skipped: 0**, exit code 0; SQLite RAM, TestServer, cookie và antiforgery thật |
| [Chrome browser checks](tests/Stage1.Checks/browser-checks.cjs) | **Passed: 16, Failed: 0, Skipped: 0**, exit code 0; Chrome headless với tài khoản giả và bridge loopback tới TestServer |
| [StudentProvisioning.UnitChecks](tests/StudentProvisioning.UnitChecks/StudentProvisioning.UnitChecks.csproj) | Chạy lại thành công, 46 dòng PASS; xuất/đọc tới 10.000 dòng và tạo 1.000 tài khoản trong RAM, không ghi SQL Server |
| [EmployerAccess.Checks](tests/EmployerAccess.Checks/EmployerAccess.Checks.csproj) | Chạy lại sau build: **Passed: 55, Failed: 0, Skipped: 0**, exit code 0 |
| Bảo vệ cấu hình SQL test | Đã xác nhận từ chối `DO_AN_TOT_NGHIEP` trước khi kết nối và từ chối chế độ ghi thiếu cờ xác nhận; đây là kiểm tra cấu hình, không phải kiểm thử native SQL Server |
| Build | Ứng dụng và các project kiểm tra đã build 0 cảnh báo, 0 lỗi |

Các số trên là số phép kiểm tra/assertion có kết quả PASS, không phải số luồng nghiệp vụ độc lập. Bộ mới ở [tests/Stage1.Checks](tests/Stage1.Checks) gồm `TestApp.cs`, `Checks.cs`, `Program.cs`, `Students.cs`, `Management.cs`, `Registrations.cs`, `DataScopes.cs`, `Authentication.cs`, `Bootstrap.cs`, `Concurrency.cs`, `BrowserHost.cs`, `browser-checks.cjs` và file project. Không thay thế các bộ kiểm tra hiện có.

File hướng dẫn được cập nhật: [ngữ cảnh run-tests](source/DoAnTotNghiep/.agents/skill-overlays/dotnet-test/run-tests.md), bổ sung runner RAM/browser và giới hạn chế độ SQL. File ghi kết quả được cập nhật là `README.md` này; hai file `AGENTS.md` và nội dung các Skill gốc giữ nguyên trong lượt hoàn thiện Giai đoạn 1.

- **Sinh viên:** đúng ngành/khoa từ hai lớp khác nhau, lọc lớp, trạng thái rỗng; thêm thủ công chống giả role/GPA/IsActive; xem trước lỗi từng dòng không ghi dữ liệu; chỉ lưu dòng hợp lệ, đúng Admin xác nhận, xác nhận một lần và hết hạn.
- **Bàn giao/cấp lại:** đúng Admin tải, no-store, không hiện mật khẩu trong text/attribute HTML, tải một lần và hết hạn; cấp lại qua HTTP, mật khẩu/cookie cũ mất hiệu lực; chặn form cũ, tài khoản khóa/thiếu hồ sơ/thiếu role, người không phải Admin. Hai yêu cầu cùng phiên bản chỉ có một lần cấp lại thành công **trong SQLite**.
- **Giảng viên:** tạo/sửa/khóa/mở qua HTTP, khoa và hạn mức 0, role do server cấp, chặn form cũ, phiên cũ không sống lại sau khóa/mở; dashboard chỉ hiển thị/đếm đúng phân công hướng dẫn/phản biện, không nhận UserId từ URL.
- **Doanh nghiệp:** đăng ký chỉ tạo Employer Pending/inactive; chặn giả role/kích hoạt/người duyệt, xác nhận duyệt, lý do từ chối, VerifiedByUserId từ phiên Admin; quyết định lặp/đồng thời, không mở khóa để vượt duyệt, phạm vi ứng viên theo CompanyId. Kiểm tra đồng thời lần này dùng SQLite.
- **Tài khoản/quyền:** ma trận 4×4, đăng nhập/đăng xuất và CSRF, ReturnUrl ngoài trang, quyền hồ sơ theo phiên, chỉ sửa điện thoại/kỹ năng; cả bốn vai trò đổi mật khẩu tự nguyện, giữ phiên hiện tại, thu hồi cookie phiên khác và đăng nhập được bằng mật khẩu mới. Cả bốn vai trò khôi phục qua DevMail riêng trong thư mục tạm, thu hồi phiên/mật khẩu cũ, giữ quyền dashboard và không dùng lại token; kiểm tra thêm token sai/hết hạn và hai reset đồng thời chỉ một thành công.
- **Quản trị/danh mục/CLI:** stale form, CRUD danh mục, FK chặn xóa đang dùng, chặn chuyển khoa/ngành sai liên kết, một học kỳ hiện hành; chặn tự khóa/tự bỏ Admin, hai Admin khóa chéo vẫn còn Admin hoạt động trong SQLite. Logic CLI kiểm tra có Student nhưng chưa Admin, email trùng, đã có Admin kể cả bị khóa, và hai lần bootstrap chỉ có một Admin trong SQLite.
- Các bản ghi đợt/nhóm/tin/ứng tuyển trong `DataScopes.cs` chỉ là fixture để kiểm tra truy vấn dashboard đã có; không phải triển khai Giai đoạn 2/3.
- Trình duyệt dùng dữ liệu giả; không lưu screenshot/preview/báo cáo riêng. TestServer, bridge và Chrome đã dừng; lần cuối kiểm tra bridge giải phóng cổng động sau khi kết thúc. Không khởi chạy website thật tại 5107/7176.

### Chạy lại và phần chờ xác minh SQL Server

Từ workspace root, dùng các lệnh sau với SDK/package đã có:

```powershell
dotnet restore tests/Stage1.Checks/Stage1.Checks.csproj --no-dependencies --ignore-failed-sources
dotnet build tests/Stage1.Checks/Stage1.Checks.csproj --no-restore -p:UseSharedCompilation=false -p:UseAppHost=false -nodeReuse:false
dotnet tests/Stage1.Checks/bin/Debug/net10.0/Stage1.Checks.dll
node tests/Stage1.Checks/browser-checks.cjs
```

Browser checks dùng Playwright đã có trong `.qa/node_modules` và Chrome đang cài trên máy, không cài thêm thư viện frontend. RAM/DevMail/download thử là dữ liệu tổng hợp và được dọn sau khi kết thúc; không gửi email thật. Không dùng `dotnet test` để thay thế các bộ console checks.

**SQL Server — đã chuẩn bị chế độ kiểm tra, chưa được cấp phép và chưa chạy:** cần connection string riêng trong biến môi trường `STAGE1_SQL_TEST_CONNECTION`, database đã được cho phép có tên `DO_AN_STAGE1_TEST_*`, schema sẵn và chưa có Users. Chế độ này chỉ chạy khi chủ dự án cho phép ghi và thêm `--sql-server --allow-test-database-writes`; không tự tạo database, không chạy lại SQL khởi tạo/migration và không fallback sang database chính. Các fixture SQL được giữ lại trong database thử để đối chiếu; runner sẽ từ chối dùng lại khi Users không còn trống. Các phần kiểm tra logic CLI và bộ đổi/khôi phục mật khẩu riêng cho bốn vai trò vẫn dùng RAM; kiểm tra tiến trình `--create-admin` trực tiếp trên SQL Server phải làm riêng trên môi trường được duyệt.

Phần còn chờ: xác minh `UPDLOCK/HOLDLOCK`, tranh chấp ghi, cấp lại/duyệt/khóa chéo trên SQL Server và kiểm tra CLI thực tế trên SQL Server. Chủ dự án đã xác nhận nghiệm thu phạm vi RAM/HTTP/Chrome ngày 19/11 với các giới hạn đã nêu. Không coi SQLite là bằng chứng cho kế hoạch khóa giao dịch SQL Server. Chưa kiểm tra triển khai HTTPS Production hoặc gửi SMTP thật.

**Chuẩn bị kiểm thử SQL Server — 19/11/2026:** chủ dự án yêu cầu thực hiện mục native SQL Server và dọn sau khi test. Chưa chạy kiểm thử: `STAGE1_SQL_TEST_CONNECTION` chưa được thiết lập ở phạm vi Process/User/Machine; cấu hình ứng dụng hiện trỏ tới database chính nên không được dùng cho kiểm thử ghi. Lệnh chỉ đọc danh sách database `DO_AN_STAGE1_TEST_*` qua `master` không kết nối được vì `sqlcmd` báo thiếu ODBC Driver 17; chưa xác định được database thử cụ thể. Runner hiện giữ fixture SQL sau khi chạy, nên cần chuẩn bị cách dọn đúng dữ liệu do lượt test tạo trước khi thực hiện. Phạm vi dọn đã chốt là dữ liệu/tệp do lượt test tạo, giữ nguyên database. Chưa ghi dữ liệu SQL, tạo/xóa database hoặc thay đổi connection string/schema; giữ mục native SQL Server `[ ]`. Cần xác định server/database thử đã có và trình thao tác ghi, cách dọn, rủi ro để chủ dự án duyệt trước khi chạy theo yêu cầu đã chốt.

## Quyền truy cập Employer — hoàn thành 18/11/2026

**Xác minh lại theo giới hạn chưa cấp phép SQL Server thử — 18/11/2026:** hoàn tất phần triển khai và kiểm tra Employer trong RAM/HTTP; chưa xác minh trên SQL Server. Lượt này chỉ sửa `README.md`, giữ nguyên code ứng dụng, bộ kiểm thử và các thay đổi đã có từ trước.

- Đọc lại hai `AGENTS.md`, README, `AccountController`, `AccountService`, `AccountCookieEvents`, endpoint Employer và cấu hình Cookie Authentication. Đã đối chiếu đủ bảy trường hợp được giao với bộ kiểm tra Employer bên dưới.
- Chạy lại `dotnet build` ứng dụng, `EmployerAccess.Checks` và `Stage1.Checks` bằng package sẵn có, không restore: cả ba build **0 cảnh báo, 0 lỗi**, exit code 0.
- Chạy lại `dotnet tests/EmployerAccess.Checks/bin/Debug/net10.0/EmployerAccess.Checks.dll`: **Passed: 55, Failed: 0, Skipped: 0**, exit code 0. Chạy lại `dotnet tests/Stage1.Checks/bin/Debug/net10.0/Stage1.Checks.dll` không có cờ SQL: **Passed: 207, Failed: 0, Skipped: 0**, exit code 0. Các số này chỉ tính bộ RAM/TestServer, không bao gồm những kiểm thử SQL Server chưa chạy.
- Không kết nối SQL Server, không tạo database thử, không ghi/sửa/xóa dữ liệu `DO_AN_TOT_NGHIEP`. Các tình huống cạnh tranh được chạy lại chỉ dùng SQLite RAM; chưa kiểm tra khóa/giao dịch/cạnh tranh SQL Server, cấp lại/duyệt/khóa chéo hoặc CLI trực tiếp trên SQL Server do chưa có môi trường được phép ghi. Các mục đó tiếp tục để `[ ]` trong checklist.
- Các kết quả Chrome 16 kiểm tra và bộ cấp tài khoản 46 kiểm tra ở mục Giai đoạn 1 là bằng chứng của lượt trước, không chạy lại trong lượt xác minh Employer này. Không khởi chạy website trên cổng mạng; TestServer được dọn sau kiểm tra. Dừng công việc tại nhiệm vụ hiện tại, không triển khai nghiệp vụ tiếp theo.

- Đã bổ sung điều kiện phía server: chỉ cấp quyền Employer khi có role Employer hợp lệ, `Users.IsActive = true`, hồ sơ Company tương ứng và `VerificationStatus = "Approved"`. Pending, Rejected, thiếu Company, thiếu role hoặc tài khoản không hoạt động không được đăng nhập chỉ bằng quyền Employer.
- `AccountService.Roles` giữ danh sách role được gán để quản trị; `AccessRoles` xác định các role được phép sử dụng. Đăng nhập và phát cookie dùng AccessRoles. Khi đổi mật khẩu, tải cả Company để cookie mới giữ đúng quyền Employer đã được duyệt.
- `AccountCookieEvents` tải lại User/role/Company ở các request cần xác thực. Khi Employer hết điều kiện, principal của request bị loại quyền Employer; `[Authorize(Roles = "Employer")]` hiện có chặn truy cập ở server. Tài khoản nhiều role giữ các role hợp lệ khác; tài khoản chỉ có Employer không còn đủ điều kiện sẽ bị kết thúc phiên. Không sửa role trong database hoặc quy trình Admin xét duyệt.
- Giữ kiểm tra phiên bản mật khẩu, thời điểm bắt đầu phiên, audit khóa/cập nhật tài khoản và việc thu hồi các role khác. Việc điều chỉnh claims Employer trên request không tự gia hạn cookie. Khóa toàn bộ tài khoản qua IsActive vẫn kết thúc tất cả quyền như trước.
- File ứng dụng đã sửa: [AccountService.cs](source/DoAnTotNghiep/Services/AccountService.cs), [AccountController.cs](source/DoAnTotNghiep/Controllers/AccountController.cs), [AccountCookieEvents.cs](source/DoAnTotNghiep/Security/AccountCookieEvents.cs). Không sửa View, Entity scaffold, schema, migration, dependency ứng dụng hoặc luồng duyệt đăng ký.
- Thêm bộ console checks riêng: [EmployerAccess.Checks.csproj](tests/EmployerAccess.Checks/EmployerAccess.Checks.csproj), [Program.cs](tests/EmployerAccess.Checks/Program.cs). Tận dụng MVC.Testing và EF SQLite phiên bản 10.0.15 đã có trong workspace; không đổi hoặc xóa hai bộ kiểm tra Student hiện có.

**Kết quả thực tế:** build ứng dụng và bộ Employer đều **0 cảnh báo, 0 lỗi**; bộ kiểm tra trả **Passed: 55, Failed: 0, Skipped: 0**, exit code 0. Dùng SQLite `:memory:` và TestServer với form đăng nhập, antiforgery và Cookie Authentication thật; không thay cơ chế xác thực ứng dụng bằng header role.

| Trường hợp | Kết quả |
| --- | --- |
| Employer Approved, hoạt động, có role/hồ sơ; mật khẩu đúng/sai | Đăng nhập và vào Employer khi hợp lệ; sai mật khẩu vẫn bị từ chối |
| Pending, Rejected, thiếu Company, inactive hoặc thiếu role Employer | Không được cấp phiên Employer hoặc truy cập endpoint Employer |
| Cookie Employer đã có, sau đó Company chuyển Pending | Request tiếp theo bị từ chối và kết thúc phiên chỉ có Employer |
| Tài khoản nhiều role đổi Company sang Pending/Rejected hoặc mất Company | Employer bị chặn; các dashboard Student/Lecturer/Admin hợp lệ vẫn hoạt động |
| Company được duyệt lại hoặc role Employer bị gỡ khi cookie cũ còn tồn tại | Mỗi request kiểm tra lại dữ liệu hiện tại; không dùng role Employer trong cookie cũ để vượt điều kiện |
| Student, Lecturer, Admin riêng lẻ và các tổ hợp có Employer chưa đủ điều kiện | Đăng nhập/điều hướng đúng dashboard; không được dùng Employer |
| Đổi mật khẩu của tài khoản nhiều role; khóa toàn bộ tài khoản | Cookie sau đổi mật khẩu giữ đúng phạm vi Employer; IsActive=false kết thúc mọi quyền |

Các lệnh đã chạy từ workspace root (project kiểm tra là console, không dùng `dotnet test`):

```powershell
dotnet build source/DoAnTotNghiep/DoAnTotNghiep.csproj --no-restore -p:UseSharedCompilation=false -p:UseAppHost=false -nodeReuse:false
dotnet restore tests/EmployerAccess.Checks/EmployerAccess.Checks.csproj --no-dependencies --ignore-failed-sources
dotnet build tests/EmployerAccess.Checks/EmployerAccess.Checks.csproj --no-restore -p:BuildProjectReferences=false -p:UseSharedCompilation=false -nodeReuse:false
dotnet tests/EmployerAccess.Checks/bin/Debug/net10.0/EmployerAccess.Checks.dll
```

**Giới hạn của lượt Employer riêng:** bộ 55 kiểm tra không đối chiếu SQL Server hoặc trình duyệt/HTTPS Production và không bao phủ toàn bộ đăng ký/duyệt/khôi phục. Các phần RAM/HTTP/Chrome đã được kiểm tra bổ sung trong mục hoàn thiện Giai đoạn 1 phía trên; native SQL Server vẫn chưa chạy. Bộ Employer không kết nối SQL Server, không thay dữ liệu hoặc cấu trúc `DO_AN_TOT_NGHIEP`; TestServer đã được dispose sau khi kết thúc.

## Cập nhật checklist — 18/11/2026

- Lượt chuẩn hóa checklist trước nhiệm vụ Employer: đã đối chiếu README, code và biên bản ngày 13–15/11; chỉ sửa `README.md`, không chạy ứng dụng/test hoặc truy cập SQL Server. Các kết quả cũ được giữ theo thời điểm ghi nhận; kết quả kiểm thử Employer mới ngày 18/11 nằm ở mục riêng phía trên.
- Đã tích hoàn tất **hiển thị lớp/ngành/khoa trên hồ sơ Student và giao diện hồ sơ**: có truy vấn qua `Class → Major → Department`, đối chiếu hai hồ sơ thật và kiểm tra giao diện ngày 15/11. Xem [kết quả hồ sơ sinh viên](#hồ-sơ-cá-nhân-sinh-viên--hoàn-thành-15112026).
- Ở lượt chuẩn hóa checklist trước đó, cấp lại mật khẩu mới có kiểm tra service RAM và CLI mới có biên bản cũ, nên đã tách các việc chưa đủ bằng chứng. Lượt hoàn thiện Giai đoạn 1 đã bổ sung HTTP, Chrome và logic CLI trong RAM; chủ dự án xác nhận nghiệm thu phạm vi này ngày 19/11. Phần native SQL Server/CLI trực tiếp vẫn chờ như mục đầu README.
- [Checklist bốn giai đoạn](#checklist-bốn-giai-đoạn) bên dưới là danh sách công việc hiện hành, gồm phần đã đạt, phần phải nghiệm thu lại và các nghiệp vụ còn phải xây dựng. Giữ nguyên bốn vai trò, Database First và template navy–mint.

## Lỗi trùng cổng 5107 — xử lý 15/11/2026

- Lỗi gặp: `Failed to bind to address http://127.0.0.1:5107: address already in use` / `SocketException (10048)` khi chạy `dotnet run`.
- Nguyên nhân đã xác minh: bản website do trợ lý khởi chạy trong lần kiểm tra hồ sơ trước vẫn chạy ngầm, chiếm cổng 5107. Phiên `dotnet run` mới không thể dùng lại cùng cổng. Đây là vấn đề quản lý tiến trình chạy, không phải lỗi đăng nhập hoặc SQL Server.
- Đã dừng đúng phiên chạy cũ, kiểm tra lại bằng hai lần `dotnet run` liên tiếp từ `source/DoAnTotNghiep`; cả hai khởi động được tại `http://localhost:5107`, trang `/Account/Login` trả HTTP 200. Sau mỗi lần thử đều dừng ứng dụng, xác nhận cổng đã được giải phóng và không còn tiến trình ứng dụng của project chạy ngầm.
- Giữ nguyên cấu hình cổng, mã nghiệp vụ, database, mật khẩu và phân quyền. Không tạo script, ảnh chụp hoặc báo cáo riêng cho lần sửa này.
- **Trạng thái sau xử lý: website đã dừng, cổng 5107 trống để chủ dự án chạy `dotnet run`.** Khi tự chạy, mỗi thời điểm dùng một phiên; dừng bằng `Ctrl+C` tại terminal đang chạy trước khi khởi động phiên mới.

## Hồ sơ cá nhân sinh viên — hoàn thành 15/11/2026

- Đã đưa giao diện được duyệt vào Razor: ảnh đại diện lớn bên trái, các thẻ thông tin sinh viên, liên hệ, kỹ năng và bảo mật bên phải. Giữ navy–mint, font Segoe UI, Font Awesome và Header/Sidebar/Footer hiện có; responsive trên máy tính và điện thoại.
- Dữ liệu lấy từ tài khoản Student đang đăng nhập và SQL Server, gồm mã, lớp, ngành, khoa và khóa học thực tế. Họ tên, mã sinh viên, lớp, ngành, khoa và email chỉ xem; sửa số điện thoại và kỹ năng bằng luồng hiện có, kiểm tra quyền Student ở server. Đổi mật khẩu tự nguyện, không đổi xác thực hoặc cơ chế băm mật khẩu.
- Chưa hỗ trợ thay ảnh đại diện: database có `Users.AvatarUrl` nhưng chưa có chức năng upload/lưu ảnh an toàn. Hiển thị ảnh cục bộ hợp lệ nếu có hoặc ảnh mặc định; không thêm cột, bảng hoặc chức năng upload.
- Kiểm thử: build 0 cảnh báo/0 lỗi; đạt 36 kiểm tra tương thích/phân quyền cho bốn vai trò; đối chiếu hai hồ sơ Student thật; thử lưu điện thoại thành công, từ chối dữ liệu sai và bỏ qua các trường không được phép chỉnh sửa. Đã khôi phục giá trị ban đầu sau kiểm thử; số dòng, digest dữ liệu của 31 bảng, cấu trúc và khóa ngoại khớp trước/sau. Mật khẩu, quyền và các dashboard khác giữ nguyên. Kiểm tra trình duyệt ở 320–1440 px không cuộn ngang hoặc lỗi tài nguyên/JavaScript.
- File sửa: `source/DoAnTotNghiep/Controllers/AccountController.cs` (phần đọc hồ sơ), `Models/ViewModels/AccountViewModels.cs`, `Views/Account/Profile.cshtml`, `Views/Account/EditProfile.cshtml`. File thêm: `Views/Account/_StudentProfile.cshtml`, `wwwroot/css/student-profile.css`, `wwwroot/js/student-profile.js`, `wwwroot/images/default-student-avatar.svg`. Các đường dẫn sau file đầu tiên đều tính từ `source/DoAnTotNghiep/`.
- Đã kiểm tra bản mới tại `http://localhost:5107`; sinh viên đăng nhập và mở `/Account/Profile`. Hiện website đã được dừng sau kiểm tra để chủ dự án chủ động chạy bằng `dotnet run`, tránh trùng cổng. Thư mục `design-preview` trước đó đã được xóa theo yêu cầu.

**Quyết định chính thức về mật khẩu sinh viên — 14/11/2026:** Admin cấp tài khoản và mật khẩu ban đầu riêng bằng thêm thủ công/import Excel; sinh viên đăng nhập sử dụng ngay, **đổi mật khẩu hoàn toàn tự nguyện** tại Hồ sơ cá nhân → Đổi mật khẩu. Không thêm `Users.MustChangePassword`, không chạy script đề xuất cũ và không xây logic ép đổi. Chỉ cập nhật mật khẩu tài khoản đang có khi chủ dự án xác nhận hoặc Admin chủ động cấp lại. Xem [quy trình hàng loạt và checklist mới](docs/phuong-an-cap-tai-khoan-hang-loat.md).

## Kết quả rà soát — cập nhật 19/11/2026

Đã đối chiếu với yêu cầu đã chốt, code hiện có, biên bản ngày 13–15/11 và các bộ kiểm tra RAM/HTTP/Chrome ngày 18–19/11. **Giai đoạn 1 đã được chủ dự án xác nhận nghiệm thu phạm vi RAM/HTTP/Chrome ngày 19/11; native SQL Server/CLI trực tiếp còn chờ xác minh riêng.** [Báo cáo rà soát ngày 14/11](docs/ra-soat-do-an-20261114.md) giữ bối cảnh và đề xuất ban đầu; trạng thái mới nhất nằm ở mục rà soát ngày 19/11 phía trên.

| Phần | Trạng thái thực tế |
| --- | --- |
| MVC .NET 10, SQL Server Database First, Boldo/Gentelella, bốn vai trò | Có nền tảng; database gồm 30 bảng nghiệp vụ và bảng diagram SSMS |
| Admin thêm/import sinh viên, đóng tự đăng ký Student | Đã kiểm tra HTTP và Chrome, ngành/khoa từ lớp, bàn giao và cấp lại; còn xác minh cạnh tranh native SQL Server |
| Hồ sơ Student, lớp/ngành/khoa và giao diện | Đã đối chiếu hai hồ sơ thật, 36 kiểm tra và trình duyệt 320–1440 px ngày 15/11; chỉ sửa điện thoại/kỹ năng, đổi mật khẩu tự nguyện |
| Mật khẩu ban đầu riêng, Excel bàn giao một lần | Đã nối vào thêm/import/cấp lại; đổi mật khẩu tự nguyện, không đổi dữ liệu tài khoản cũ |
| CLI cấp Admin đầu tiên | Logic hiện tại đã kiểm tra trong RAM: email trùng, đã có Admin kể cả bị khóa và hai lần đồng thời; chưa chạy CLI trực tiếp trên SQL Server thử |
| Đăng nhập/đổi/khôi phục mật khẩu, cookie và bốn dashboard | Đạt kiểm tra hồi quy RAM/HTTP với cookie thật, CSRF, ReturnUrl, ma trận 4×4 và phạm vi bản ghi; chưa kiểm tra HTTPS Production |
| Giảng viên do Admin cấp, quản lý hồ sơ/khóa/phân quyền | Đạt HTTP/RAM: tạo/sửa/khóa/mở, khoa, hạn mức 0, stale form/cookie và dữ liệu dashboard theo phân công |
| Doanh nghiệp đăng ký/chờ duyệt, lưu VerifiedByUserId | Đạt kiểm tra quyền riêng và luồng đăng ký/duyệt/từ chối trong RAM/HTTP; xác minh concurrency native SQL Server còn chờ môi trường |
| Khoa/ngành/lớp/học kỳ | Đạt CRUD/FK/stale form/liên kết và một học kỳ hiện hành trong RAM/HTTP; không đồng nghĩa hoàn thành thực tập/khóa luận |
| Thực tập | Đã triển khai luồng bốn vai trò, CV/nhật ký/báo cáo/phản hồi; đạt 109 HTTP/RAM và 30 Chrome, chờ chốt điều kiện thật, SQL Server và chủ dự án nghiệm thu |
| Khóa luận | Có schema/Entity và dashboard/danh sách đọc; chưa triển khai quy trình nghiệp vụ Giai đoạn 3 |
| Rubric, chấm/công bố điểm, thông báo, SMTP, xuất báo cáo | Chưa hoàn thiện; rubric mới có dữ liệu mẫu. Đã có file riêng tư CV/báo cáo và audit cho thực tập, chưa bao phủ khóa luận/mã nguồn |

**Sinh viên không tự đăng ký; Admin cấp thủ công hoặc import .xlsx.** Chỉ doanh nghiệp được đăng ký công khai; giảng viên do Admin cấp, Admin cấp riêng. Xem [hướng dẫn quản lý sinh viên](docs/quan-ly-tai-khoan-sinh-vien.md).

**Quy định xuyên suốt về cấp tài khoản:** nhà trường được đại diện bởi Admin. Admin chủ động sử dụng danh sách sinh viên chính thức gồm mã, họ tên, email, lớp, ngành, khoa để thêm thủ công hoặc import Excel; tạo `Users` + `Students`, gán Student trong `UserRoles`. Lớp liên kết ngành/khoa qua `Students → Classes → Majors → Departments`, không lưu lặp hoặc để sinh viên tự khai lại dữ liệu học tập.

Admin chủ động cấp email đăng nhập và mật khẩu ban đầu ngẫu nhiên riêng, tải Excel bàn giao một lần; SQL Server chỉ lưu PasswordHasher. File tổng chỉ dành cho Admin, có sheet trộn thư để phân phối riêng qua kênh nhà trường. Sinh viên đăng nhập sử dụng ngay và xem hồ sơ đã có mã/lớp/ngành/khoa; tự nguyện đổi mật khẩu bất cứ lúc nào. **Không có Student tự tạo tài khoản hoặc gửi yêu cầu đăng ký chờ duyệt.** Admin quản lý/sửa, khóa/mở và hỗ trợ cấp lại mật khẩu; chỉ doanh nghiệp có quy trình đăng ký và xét duyệt. Audit Student cũ giữ nguyên làm lịch sử, không tự kích hoạt hoặc đổi mật khẩu tài khoản cũ.

Đã kiểm tra schema: năm bảng nhóm/mốc/bài nộp/phản hồi có nền tảng Leader, phiên bản và phản hồi cho báo cáo chung. Chưa có ba trường nội dung tiến độ riêng; có [script SQL đề xuất chưa duyệt, chưa chạy](database/proposals/20261114_thesis_progress_fields_DRAFT.sql). **Quy định cho toàn bộ các giai đoạn: giữ database chính `DO_AN_TOT_NGHIEP`; không tự tạo/xóa/sửa bảng, đổi cột, chạy migration hoặc sửa dữ liệu khi chưa được chủ dự án xác nhận. Mọi thay đổi cấu trúc phải trình bày lý do và script trước, chờ xác nhận rồi mới thực hiện.** Bản SQL đề xuất không phải sự cho phép chạy.

**Không tạo dữ liệu kiểm thử tổng hợp trên database chính nếu chưa được cho phép, kể cả có rollback.** Bộ kiểm tra hiện chặn mặc định khi trỏ tới `DO_AN_TOT_NGHIEP`; không tự tạo database test. Các lần kiểm tra Student trước khi đọc xong quy định mới đã rollback và xác nhận không còn dữ liệu thử; xem giới hạn trong báo cáo rà soát.

**Cấp tài khoản chính thức K63 — 14/11/2026:** đã import 318 sinh viên theo file chủ dự án cung cấp và các xác nhận về lớp/ngành/khoa. Giữ riêng 7 lớp, đổi tên `63K3` thành `63K3 CNTT` (giữ ClassId), thêm 6 lớp còn thiếu. Đã đối chiếu 318 Users/Students, mỗi tài khoản đúng một role Student, email `{mã sinh viên}@vinhuni.edu.vn`, 318 hash mật khẩu riêng và 318 audit cấp tài khoản. Không sửa cấu trúc SQL hoặc dữ liệu các tài khoản có sẵn.

File bàn giao và biên nhận của lần cấp K63 trước nằm riêng trong `source/DoAnTotNghiep/App_Data/StudentImports/K63_20261114/`, ngoài wwwroot và bị loại khỏi Git. Lần nhập ban đầu dùng liên kết thiết lập 24 giờ. **Theo xác nhận tiếp theo ngày 14/11/2026, đã áp dụng đúng 318 mật khẩu trong file Excel bàn giao do chủ dự án gửi**, kiểm tra khớp đủ 318/318 và thêm 318 audit cập nhật mật khẩu. Giữ nguyên hồ sơ, trạng thái, quyền, cấu trúc SQL và ba tài khoản ngoài danh sách. Liên kết thiết lập cũ của 318 tài khoản này mất hiệu lực theo phiên bản hash mới. Bản Excel riêng cho Admin có hậu tố `DA_AP_DUNG.xlsx`, ghi đúng trạng thái và đổi mật khẩu tự nguyện. Luồng cấp mới dùng mật khẩu ban đầu và Excel tải một lần, không bắt buộc gửi link. Không đưa dữ liệu cá nhân, token hoặc mật khẩu vào README. Địa chỉ hiện tại là `http://localhost:5107`; cần địa chỉ truy cập chung cho sinh viên ở máy khác.

Chi tiết cập nhật và kiểm tra đăng nhập bằng mật khẩu Excel: [biên bản áp dụng mật khẩu K63](docs/cap-nhat-mat-khau-k63-20261114.md).

**Khôi phục mật khẩu hiện dùng hộp thư local theo lựa chọn của Bằng, chưa gửi email thật.** Ở Production khi chưa cấu hình email, hệ thống báo chưa sẵn sàng. Quy trình mật khẩu giảng viên sẽ được thống nhất ở giai đoạn tiếp theo. Các nghiệp vụ thực tập/khóa luận tiếp tục ở các bước sau.

## Chạy tại máy

Máy cần .NET SDK 10.x và SQL Server có database đúng cấu trúc. `appsettings.json` hiện đã có DefaultConnection; khi chuyển máy cần chỉnh server/quyền kết nối phù hợp. Không chạy lại file tạo bảng lên database đang có dữ liệu.

Từ `F:\DO_AN_TOT_NGHIEP`, dừng lần chạy cũ bằng `Ctrl+C` trước khi nạp mã mới.

### 1. Cấp Admin đầu tiên nếu chưa có tài khoản Admin

```powershell
dotnet run --project .\source\DoAnTotNghiep --launch-profile http -- --create-admin
```

Nhập email chưa sử dụng, họ tên, mật khẩu 10–128 ký tự và xác nhận. Mật khẩu không hiển thị khi gõ ở terminal tương tác. Lệnh từ chối nếu đã có tài khoản mang role Admin (kể cả bị khóa); có thể dùng khi database đã có Student/Lecturer/Employer. Lệnh bootstrap không xóa, ghi đè hoặc nâng quyền tài khoản cũ. Không có mật khẩu mặc định, không ghi mật khẩu trong mã nguồn hoặc tài liệu.

Ngày 14/11/2026, theo yêu cầu riêng của chủ dự án, tài khoản có sẵn đã được kích hoạt, đặt mật khẩu riêng và cấp thêm role Admin; giữ nguyên hồ sơ/vai trò trước đó. Đã kiểm tra đăng nhập thật và truy cập `/Admin`, `/Admin/Students` thành công. Không cần chạy bootstrap khi dùng tài khoản này; phần ghi nhận “chưa có Admin” trong biên bản rà soát là trạng thái trước khi cấp quyền.

### 2. Chạy website

```powershell
dotnet run --project .\source\DoAnTotNghiep --launch-profile http
```

Mở **http://localhost:5107/Account/Login** và đăng nhập bằng tài khoản bạn vừa tạo. Trang chủ vẫn ở **http://localhost:5107**. Dừng bằng `Ctrl+C`.

Nếu gửi một biểu mẫu đăng nhập cũ sau khi phiên thay đổi, hệ thống từ chối thông tin vừa gửi và tự mở lại trang đăng nhập bằng GET, kèm thông báo nhập lại. Nếu đã đăng nhập ở tab khác thì chuyển về dashboard của tài khoản hiện tại. Các biểu mẫu quản trị không hợp lệ vẫn trả HTTP 400 nhưng có hướng dẫn quay lại. Không tự gửi lại mật khẩu từ biểu mẫu cũ. Đã kiểm tra bằng Chrome với tài khoản Admin hiện có: đăng nhập mới, mở tổng quan/quản lý sinh viên và phục hồi từ tab cũ đều thành công; không thay đổi mật khẩu hoặc cấu trúc SQL.

Có thể mở `DO_AN_TOT_NGHIEP.slnx` bằng Visual Studio hỗ trợ .NET 10. Profile `https` dùng https://localhost:7176 và cần chứng chỉ phát triển được trình duyệt tin cậy.

## Các trang và quyền

| Trang | URL | Ai được vào |
| --- | --- | --- |
| Trang chủ / giới thiệu / hướng dẫn | `/`, `/Home/About`, `/Home/Guide` | Công khai |
| Đăng nhập | `/Account/Login` | Công khai; tài khoản đã đăng nhập được chuyển về dashboard |
| Đăng ký doanh nghiệp | `/Account/Register`, `/Account/RegisterEmployer` | Công khai; chờ Admin xét duyệt |
| Đường dẫn đăng ký sinh viên cũ | `/Account/RegisterStudent` | Đã đóng (410), không tạo tài khoản |
| Quản lý sinh viên | `/Admin/Students` | Chỉ Admin; thêm sinh viên, Import Excel, cấp lại mật khẩu |
| Thiết lập từ liên kết cũ | `/Account/SetInitialPassword?token=...` | Chỉ giữ tương thích với các liên kết đã cấp; không còn là quy trình cấp mới |
| Tải Excel bàn giao | POST `/Admin/Students/DownloadHandover` | Admin tạo đợt, CSRF, một lần trong 15 phút; không có mật khẩu trong HTML |
| Xét duyệt đăng ký doanh nghiệp | `/Admin/Registrations`, `/Admin/Registrations/Review/{id}` | Chỉ Admin; không xét duyệt Student |
| Quản lý tài khoản/hồ sơ/quyền, khóa/mở | `/Admin/Accounts`, `/Admin/Accounts/Edit/{id}` | Chỉ Admin |
| Cấp tài khoản giảng viên | `/Admin/Accounts/CreateLecturer` | Chỉ Admin |
| Danh mục khoa/ngành/lớp/học kỳ | `/Admin/Catalogs?kind=Departments`, `Majors`, `Classes`, `Terms` | Chỉ Admin; thay giá trị kind để chọn danh mục |
| Tổng quan Admin | `/Admin` | Admin |
| Tổng quan sinh viên | `/Student` | Student |
| Tổng quan giảng viên | `/Lecturer` | Lecturer |
| Tổng quan doanh nghiệp | `/Employer` | Employer |
| Hồ sơ bản thân | `/Account/Profile`, `/Account/EditProfile` | Chỉ hồ sơ của mình; Student được sửa điện thoại và kỹ năng |
| Đổi mật khẩu | `/Account/ChangePassword` | Tài khoản đang đăng nhập |
| Quên mật khẩu | `/Account/ForgotPassword` | Công khai |
| Đặt lại mật khẩu | `/Account/ResetPassword?token=...` | Cần token hợp lệ |
| Đợt thực tập, duyệt tin và phân công | `/Admin/InternshipRounds` | Admin; `/Admin/Dashboard/Internships` chuyển tới màn hình mới |
| Tin tuyển, ứng viên, nhật ký/báo cáo của đơn vị | `/Employer/Internships` | Employer Approved, chỉ dữ liệu thuộc doanh nghiệp |
| Tìm vị trí, hồ sơ và thực tập của mình | `/Student/Internships` | Student, kiểm tra khoa/điều kiện/phạm vi bản ghi ở server |
| Theo dõi thực tập, nhận xét nhật ký/báo cáo | `/Lecturer/Internships` | Lecturer, chỉ phân công của mình |
| Tải CV/báo cáo | `/InternshipFiles/cv/{id}`, `/InternshipFiles/report/{id}` | Kiểm tra quyền hồ sơ/phân công, không phục vụ trực tiếp tệp riêng tư |
| Đề tài khóa luận | `/Admin/Dashboard/Theses` | Admin, danh sách hiện chỉ đọc |

Khách vào dashboard được chuyển Login; đăng nhập sai role thấy AccessDenied/403. Admin không tự động có quyền vào dashboard tác nghiệp riêng của ba role khác. Tài khoản có nhiều role chuyển được các khu vực đã cấp; mặc định ưu tiên Admin → Student → Lecturer → Employer. Đăng xuất dùng nút POST trong header, không có link GET để đăng xuất.

Dashboard sinh viên chỉ đếm hồ sơ/nhóm/báo cáo của mình; giảng viên theo phân công hướng dẫn/phản biện; doanh nghiệp theo CompanyId của tài khoản. Không nhận UserId/CompanyId tùy ý từ URL để quyết định phạm vi.

Danh sách sinh viên và các danh sách thực tập tìm kiếm/lọc/phân trang ở máy chủ, 20 dòng/trang. Import sinh viên hỗ trợ đến 10.000 dòng/đợt, file tối đa 10 MB, lỗi theo dòng và chỉ lưu dòng hợp lệ. Danh sách đề tài khóa luận cũ vẫn tải tối đa 200 bản ghi và phân trang trên trình duyệt. Database trống hiển thị trạng thái chưa có dữ liệu; không tự chèn dữ liệu minh họa vào SQL Server.

## Đăng ký và xác minh tài khoản

| Vai trò | Cách có tài khoản |
| --- | --- |
| Student | Admin thêm/import, cấp mật khẩu ban đầu riêng và Excel bàn giao một lần; sinh viên dùng ngay, đổi mật khẩu tự nguyện |
| Employer | Tự đăng ký thông tin liên hệ, tên đơn vị, mã số thuế/tổ chức và địa chỉ; chờ Admin phê duyệt |
| Lecturer | Admin cấp tại `/Admin/Accounts/CreateLecturer`, kèm hồ sơ khoa và role Lecturer |
| Admin | Cấp riêng, không đăng ký công khai; Admin đầu tiên dùng lệnh nội bộ phía trên |

1. Doanh nghiệp vào **http://localhost:5107/Account/RegisterEmployer** và gửi hồ sơ.
2. Hệ thống băm mật khẩu, tạo tài khoản **chưa hoạt động** cùng hồ sơ và đúng một role cố định. Không tự đăng nhập sau khi gửi.
3. Admin mở **http://localhost:5107/Admin/Registrations**, chọn **Xem hồ sơ**, đối chiếu thông tin thực tế.
4. Tích xác nhận và bấm **Xác minh và kích hoạt**, hoặc nhập lý do rồi bấm **Từ chối yêu cầu**. Sau khi được duyệt, người đăng ký dùng email/mật khẩu đã đặt để đăng nhập.

Admin đại diện nhà trường, chủ động cấp tài khoản sinh viên từ danh sách chính thức; sinh viên không tự khai mã, lớp hoặc GPA/tín chỉ và không chờ xét duyệt đăng ký. Hồ sơ mới để GPA chưa có và tín chỉ 0; ngành/khoa lấy qua lớp đã liên kết. Doanh nghiệp ban đầu Pending, khi xử lý lưu Approved/Rejected và VerifiedByUserId của Admin. Audit yêu cầu Student cũ được giữ nguyên làm lịch sử; service/trang xét duyệt chỉ xử lý Employer.

Cần có Admin đang hoạt động trước khi mở tiếp nhận doanh nghiệp; nếu chưa có thì biểu mẫu báo chưa mở và máy chủ cũng từ chối lưu. Yêu cầu bị từ chối được giữ lại để đối chiếu, chưa có luồng tự sửa/gửi lại hoặc thông báo kết quả tự động. Doanh nghiệp cần liên hệ nhà trường; email đã lưu vẫn giữ tính duy nhất. Danh sách Admin hiển thị tối đa 200 yêu cầu doanh nghiệp gần nhất. Chưa có nút thay đổi quyết định đã chốt.

Đăng ký doanh nghiệp dùng Users, UserRoles, Companies và AuditLogs sẵn có, **không thêm bảng hoặc yêu cầu chạy lại SQL**. Quy tắc Student hiện hành nằm ở [hướng dẫn cấp tài khoản sinh viên](docs/quan-ly-tai-khoan-sinh-vien.md); [biên bản đăng ký cũ](docs/dang-ky-va-xac-minh-tai-khoan.md) chỉ giữ làm lịch sử.

## Admin quản lý tài khoản và danh mục

1. Đăng nhập Admin, chọn **Quản lý tài khoản → Tạo giảng viên**. Nhập mã, khoa, thông tin liên hệ, hạn mức và mật khẩu cấp riêng. Bàn giao mật khẩu cho giảng viên, hướng dẫn tự đổi sau khi đăng nhập.
2. Chọn **Quản lý hồ sơ** để sửa thông tin chung, hồ sơ sinh viên/giảng viên/doanh nghiệp và các role. Role tác nghiệp cần hồ sơ tương ứng; bỏ role vẫn giữ hồ sơ và liên kết học tập. Không có xóa tài khoản.
3. Dùng nút **Khóa/Mở tài khoản** riêng phía dưới. Không tự khóa hoặc tự bỏ quyền Admin, không làm mất Admin cuối cùng, không mở doanh nghiệp còn chờ/bị từ chối để vượt bước duyệt. Student do Admin cấp không có bước xét duyệt đăng ký. Thay đổi quản trị yêu cầu phiên cũ đăng nhập lại.
4. Chọn **Danh mục đào tạo** để quản lý khoa → ngành → lớp và học kỳ. Chỉ xóa bản ghi chưa được sử dụng; không chuyển khoa của ngành đã có lớp hoặc chuyển ngành của lớp đã có sinh viên. Chọn học kỳ hiện hành sẽ bỏ cờ học kỳ cũ trong cùng transaction.

Biểu mẫu cũ bị từ chối nếu dữ liệu đã thay đổi; cần tải lại để đối chiếu trước khi lưu. GPA/tín chỉ do Admin nhập sau khi đối chiếu với nhà trường; hạn mức giảng viên chấp nhận 0 và chưa kiểm tra tải phân công theo đợt. Cấu hình EF bổ sung nằm trong `DoAnDbContext.Management.cs`, giữ nguyên file scaffold và SQL.

Hướng dẫn đọc code, quy tắc và giới hạn: [quản trị tài khoản và danh mục](docs/quan-tri-tai-khoan-va-danh-muc.md).

Ảnh minh họa bằng dữ liệu thử: [tạo giảng viên](docs/preview/tao-giang-vien.png), [quản lý tài khoản](docs/preview/quan-ly-tai-khoan.png), [hồ sơ và phân quyền](docs/preview/ho-so-phan-quyen.png), [danh mục học kỳ](docs/preview/danh-muc-hoc-ky.png).

## Thử khôi phục mật khẩu tại máy

1. Mở `/Account/ForgotPassword`, nhập email tài khoản đang hoạt động.
2. Mở thư HTML mới nhất trong `source/DoAnTotNghiep/App_Data/DevMail/` bằng VS Code hoặc trình duyệt.
3. Dùng link trong thư, đặt mật khẩu mới và đăng nhập lại.

Link có hạn **30 phút** và không thể dùng lại sau khi mật khẩu được cập nhật. Đổi/reset mật khẩu làm các cookie cũ mất hiệu lực ở yêu cầu tiếp theo; khi đổi mật khẩu, phiên hiện tại được cấp cookie mới. Email không tồn tại nhận cùng lời xác nhận như email tồn tại.

`Account:PublicBaseUrl` mặc định là `http://localhost:5107`; chỉnh cấu hình này nếu chạy ở địa chỉ khác để link trong thư đúng máy. Hộp thư local chỉ dùng trong Development, ngoài wwwroot và đã bị loại khỏi Git. Chưa có SMTP/email thật.

## Đọc code theo từng phần

Xem [hướng dẫn từng bước tài khoản](docs/huong-dan-tung-buoc-tai-khoan.md). Thứ tự dễ theo dõi:

| File | Vai trò |
| --- | --- |
| `Views/Account/Login.cshtml`, `Views/Shared/_AuthLayout.cshtml` | Giao diện đăng nhập, cùng tông Boldo |
| `Models/ViewModels/AccountViewModels.cs` | Kiểm tra dữ liệu nhập |
| `Controllers/AccountController.cs` | Nhận form đăng nhập/đăng xuất/đổi và khôi phục mật khẩu |
| `Services/AccountService.cs` | Tìm tài khoản, kiểm tra hash, tạo claims, cập nhật password |
| `Security/AppRoles.cs` | Bốn role, đường dẫn và thứ tự dashboard |
| `Security/AccountCookieEvents.cs` | Kiểm tra lại phiên, tài khoản hoạt động, role và phiên bản mật khẩu |
| `Security/AdminBootstrap.cs` | Lệnh tạo Admin đầu tiên qua terminal |
| `Models/ViewModels/RegistrationViewModels.cs`, `Views/Account/RegisterEmployer.cshtml` | Biểu mẫu đăng ký doanh nghiệp và kiểm tra dữ liệu khai báo |
| `Areas/Admin/Controllers/StudentsController.cs`, `Services/StudentAccountService.cs` | Quản lý/cấp tài khoản sinh viên, xem trước và xác nhận import |
| `Services/StudentExcelService.cs`, `StudentImportStore.cs`, `TemporaryStudentPassword.cs` | Đọc Excel/bản xem trước và sinh mật khẩu ban đầu riêng |
| `Services/StudentHandoverExcel.cs`, `StudentHandoverStore.cs` | Excel và dữ liệu trộn thư, mã hóa bộ nhớ, đúng Admin tải một lần |
| `Services/RegistrationService.cs` | Lưu yêu cầu trong transaction, tài khoản chờ duyệt, đối chiếu và lưu lịch sử quyết định |
| `Areas/Admin/Controllers/RegistrationsController.cs`, `Areas/Admin/Views/Registrations/` | Xét duyệt chỉ dành cho Admin, chống CSRF và xử lý trùng |
| `Areas/Admin/Controllers/AccountsController.cs`, `Services/AdminAccountService.cs` | Cấp giảng viên, sửa hồ sơ/role, khóa/mở và chống ghi đè |
| `Areas/Admin/Controllers/CatalogsController.cs`, `Services/AdminCatalogService.cs` | Bốn danh mục, kiểm tra liên kết và tìm/phân trang máy chủ |
| `Services/PasswordRecoveryService.cs` | Token 30 phút và hộp thư thử nghiệm |
| `Services/DashboardService.cs` | Truy vấn thật và lọc dữ liệu theo vai trò/người sở hữu |
| `Controllers/StudentController.cs`, `LecturerController.cs`, `EmployerController.cs` | Bảo vệ dashboard tương ứng bằng Authorize |
| `Areas/Admin/Controllers/DashboardController.cs` | Dashboard và các danh sách chỉ dành cho Admin |
| `Views/Shared/_DashboardLayout.cshtml` và các partial Dashboard | Khung Gentelella chung; menu và nội dung theo vai trò |
| `Program.cs` | Đăng ký EF, xác thực, quyền, chống CSRF, rate limiter và thứ tự middleware |

Các đường dẫn trong bảng tính từ `source/DoAnTotNghiep/`. Không nạp Bootstrap 5 của Boldo lẫn với Bootstrap 3 của Gentelella trong cùng trang.

Ảnh đã xem: [đăng nhập](docs/preview/dang-nhap.png), [dashboard sinh viên](docs/preview/dashboard-sinh-vien.png). Ảnh dashboard dùng dữ liệu thử tổng hợp, không phải dữ liệu thật của Bằng.

Ảnh lịch sử của giai đoạn trước: [đăng ký sinh viên cũ — đã đóng](docs/preview/dang-ky-sinh-vien.png), [đăng ký doanh nghiệp](docs/preview/dang-ky-doanh-nghiep.png), [danh sách yêu cầu](docs/preview/yeu-cau-dang-ky.png), [Admin xác minh](docs/preview/xac-minh-dang-ky.png). Các hồ sơ trong ảnh Admin đều là dữ liệu thử.

## Kết quả kiểm tra và lịch sử

Quy trình mật khẩu ban đầu/đổi tự nguyện mới đã chạy đạt **46 kiểm tra trong bộ nhớ/SQLite RAM** (gồm tạo 1.000 tài khoản, login trực tiếp và đổi mật khẩu qua controller thật) và **22 kiểm tra HTTP chỉ đọc**. Build 0 cảnh báo, 0 lỗi. Đã so sánh hash trước/sau của toàn bộ **321 tài khoản thật**, không thay đổi; vẫn 318 Students/7 Classes và không có MustChangePassword. Chi tiết/giới hạn tại [quy trình hàng loạt](docs/phuong-an-cap-tai-khoan-hang-loat.md#kiểm-tra-không-ghi-vào-sql-server-chính).

Lượt bổ sung quy định Admin chủ động cấp Student: build **0 cảnh báo, 0 lỗi**, chạy đạt **15 kiểm tra chỉ đọc** bằng TestServer/EF. Chỉ có SELECT; không ghi/sửa dữ liệu thật, không tạo fixture hoặc sửa SQL. Nhánh duyệt Student lịch sử đã bị loại khỏi service/UI; hồ sơ đọc thêm ngành/khoa qua lớp. Việc hiển thị hồ sơ thật còn thiếu ở thời điểm đó đã được kiểm tra tiếp ngày 15/11: đối chiếu hai Student thật, đạt 36 kiểm tra và kiểm tra trình duyệt; xem [kết quả hồ sơ sinh viên](#hồ-sơ-cá-nhân-sinh-viên--hoàn-thành-15112026). Xem ngữ cảnh kiểm tra chỉ đọc tại [hướng dẫn sinh viên](docs/quan-ly-tai-khoan-sinh-vien.md#kiểm-tra-và-các-giới-hạn).

Phần Student đã có các kiểm tra HTTP/service trước đây; giao diện hồ sơ và cookie Student thật được kiểm tra ngày 15/11. Ngày 18/11 đã bổ sung HTTP cấp lại mật khẩu, logic bootstrap hiện tại, giao diện quản trị Chrome và hồi quy bốn vai trò trong bộ RAM. Chủ dự án xác nhận nghiệm thu phạm vi RAM/HTTP/Chrome ngày 19/11; phần còn chờ là cạnh tranh native SQL Server và CLI trực tiếp trên SQL Server thử. Xem mục rà soát ngày 19/11 đầu README.

Các kết quả bên dưới thuộc biên bản các giai đoạn trước; không thay thế kiểm thử lại theo yêu cầu mới:

- Build cuối: **0 cảnh báo, 0 lỗi**.
- Đăng nhập bốn role, ma trận quyền 4×4, dữ liệu theo chủ sở hữu, tài khoản nhiều role và hồ sơ bản thân: đạt.
- Sai mật khẩu, ReturnUrl ngoài trang, trường Role giả, thiếu CSRF: bị chặn.
- Đăng xuất, đổi mật khẩu, phiên cũ, khóa tài khoản và đổi role: đạt.
- Khôi phục local, token sai/hết hạn/dùng lại, hai lần reset đồng thời và Host giả: đạt.
- HTTPS Production: cookie Secure/HttpOnly/SameSite, quyền Admin và giới hạn POST credential được kiểm tra; email chưa cấu hình trả 503.
- Bootstrap cũ khi Users trống đã kiểm tra trên database thử. Điều kiện mới “chưa có tài khoản Admin” đã được kiểm tra bằng RAM ngày 18/11; chưa chạy CLI trực tiếp trên SQL Server thử theo điều kiện mới.
- Kiểm tra lịch sử Student/Employer chờ duyệt trên database riêng: đạt trước khi đổi thiết kế. Hiện Student không còn tự đăng ký; chỉ Employer dùng luồng công khai.
- Admin xác minh/kích hoạt, từ chối phải có lý do, chặn người sai quyền và quyết định lặp/đồng thời; tài khoản được duyệt đăng nhập đúng dashboard: đạt.
- Admin tạo giảng viên đăng nhập thật, hạn mức 0, sửa hồ sơ/role, khóa/mở, chặn trường giả và hồ sơ chờ duyệt; cập nhật đồng thời chỉ lưu một lần: đạt trên database thử riêng.
- Hai Admin khóa chéo đồng thời vẫn giữ một Admin hoạt động; phiên trước khóa/mở hoặc thu hồi/cấp lại role không sống lại: đạt.
- CRUD bốn danh mục, chặn xóa khi có liên kết/chuyển đơn vị không hợp lệ, ngày/mã/học kỳ trùng và một học kỳ hiện hành: đạt. Phân trang máy chủ kiểm tra với 27 tài khoản (20 + 7) và 23 khoa (20 + 3), tìm kiếm ngoài trang đầu: đạt.

Các lần kiểm tra cũ dùng database riêng: [biên bản kiểm thử tài khoản](docs/kiem-thu-tai-khoan-4-vai-tro.md). Kiểm tra Student đã có INSERT tổng hợp trong transaction rollback trên database chính trước khi đọc xong quy định mới; không còn dữ liệu thử sau kiểm tra. **Không tiếp tục cách kiểm tra này nếu chưa được phép.** Xem [giới hạn và cách chặn kiểm tra ghi trên database chính](docs/quan-ly-tai-khoan-sinh-vien.md#kiểm-tra-và-các-giới-hạn). Không publish hoặc tạo bộ cài.

## Checklist bốn giai đoạn

**Đối chiếu ngày 19/11/2026.** `[x]` chỉ xác nhận đúng phạm vi mô tả và bằng chứng được dẫn; `[ ]` là việc chưa triển khai hoặc chưa đủ kiểm thử để nghiệm thu. Có Entity, dữ liệu mẫu hoặc dashboard đếm số liệu không đồng nghĩa đã hoàn thành nghiệp vụ. Không chạy kiểm thử có ghi hoặc thay đổi database chỉ để tích checklist.

Tiến độ theo yêu cầu ngày 19/11: Giai đoạn 1 đã nghiệm thu phạm vi RAM/HTTP/Chrome; đang triển khai và chuẩn bị đối chiếu Giai đoạn 2. Native SQL Server Giai đoạn 1 vẫn treo riêng, không cản trở công việc khác. Sau thực tập là khóa luận thủ công → ghép tự động cơ bản → chấm/công bố và hoàn thiện. Dịch vụ file có quyền đã được tích hợp CV/báo cáo thực tập; phần khóa luận/mã nguồn tiếp tục theo Giai đoạn 3/4. Tham chiếu nền tảng tại [báo cáo rà soát](docs/ra-soat-do-an-20261114.md#checklist-triển-khai-lại-theo-bốn-giai-đoạn).

### Giai đoạn 1 — Tài khoản và phân quyền: đã nghiệm thu phạm vi RAM/HTTP/Chrome; chờ xác minh SQL Server

- [x] Chốt đổi mật khẩu sinh viên hoàn toàn tự nguyện; không thêm cờ/cột ép đổi, hủy script đề xuất cũ mà không chạy.
- [x] Nối cấp mật khẩu ban đầu riêng và Excel tải một lần vào thêm/import/cấp lại riêng lẻ; giữ nguyên tài khoản/mật khẩu hiện có.
- [x] Hỗ trợ đến 10.000 dòng/đợt và dữ liệu trộn thư riêng theo người nhận, không gửi file tổng cho sinh viên.
- [x] Thống nhất nhà trường = Admin: Admin chủ động cấp Student từ danh sách chính thức, bàn giao thông tin truy cập an toàn; Student không gửi yêu cầu và không chờ xét duyệt.
- [x] Đóng tự đăng ký Student, thêm/import sinh viên, đổi mật khẩu tự nguyện và sửa thông tin cá nhân cho phép.
- [x] Loại nhánh xét duyệt Student cũ khỏi service/UI; xét duyệt chỉ dành cho Employer, giữ nguyên dữ liệu lịch sử.
- [x] Hiển thị lớp/ngành/khoa/khóa học trong hồ sơ Student qua liên kết lớp, không lưu trùng hoặc cho sinh viên tự khai học vụ; đã đối chiếu hai hồ sơ thật ngày 15/11.
- [x] Hoàn thiện giao diện hồ sơ Student navy–mint, giữ layout chung, chỉ sửa điện thoại/kỹ năng; đã kiểm tra 36 ca và trình duyệt 320–1440 px ngày 15/11. Bằng chứng: [kết quả hồ sơ](#hồ-sơ-cá-nhân-sinh-viên--hoàn-thành-15112026).
- [x] Có kiểm tra service cấp lại mật khẩu trong bộ SQLite RAM: mật khẩu mới dùng được, mật khẩu cũ thất bại, form cấp lại cũ bị từ chối. Bằng chứng: [bộ 46 kiểm tra đã ghi nhận](docs/phuong-an-cap-tai-khoan-hang-loat.md#kiểm-tra-không-ghi-vào-sql-server-chính); chưa thay thế kiểm thử SQL Server.
- [x] Hiển thị ngành/khoa từ lớp tại danh sách Admin; kiểm tra hai lớp khác nhau, lọc lớp, trạng thái rỗng và Chrome. Không thêm cột học vụ hoặc yêu cầu sinh viên nhập lại.
- [x] Kiểm thử giao diện thêm/import/Excel bàn giao của Admin bằng Chrome: lỗi từng dòng, xác nhận một lần, đúng Admin tải, hết hạn, tải lại, không lộ mật khẩu trong HTML text/attribute; giữ template navy–mint, không tràn toàn trang ở 320/390 px.
- [x] Kiểm thử HTTP cấp lại mật khẩu trong RAM: quyền Admin, tài khoản khóa/thiếu hồ sơ/thiếu role, stale form, mật khẩu/cookie cũ, Excel một lần; hai yêu cầu đồng thời chỉ một thành công trên SQLite. Xác minh native SQL Server tách ở mục chưa hoàn tất bên dưới.
- [x] Kiểm thử logic CLI Admin hiện tại trong RAM: có Student nhưng chưa Admin, email trùng, đã có Admin kể cả bị khóa, hai lần bootstrap đồng thời; không nâng quyền tài khoản cũ hoặc tạo trùng. Chạy CLI trực tiếp trên SQL Server vẫn chờ môi trường.
- [x] Rà soát và kiểm thử Lecturer trong RAM/HTTP: Admin tạo/sửa/khóa/mở, hạn mức 0, khoa, cookie/stale form, dashboard theo phân công; không có Lecturer tự đăng ký.
- [x] Bổ sung kiểm tra Employer phải đồng thời có role, tài khoản hoạt động và Company Approved tại đăng nhập/truy cập/cookie; Pending, Rejected, thiếu hồ sơ hoặc bị thu hồi sau đăng nhập bị chặn, giữ các role hợp lệ khác. Đạt 55 checks bằng SQLite RAM/TestServer ngày 18/11; xem [kết quả Employer](#quyền-truy-cập-employer--hoàn-thành-18112026).
- [x] Kiểm thử đăng ký/duyệt/từ chối Employer trong RAM/HTTP: VerifiedByUserId từ phiên Admin, xác nhận duyệt, lý do từ chối, quyết định lặp/đồng thời, không mở khóa vượt xét duyệt. Đồng thời lần này dùng SQLite.
- [x] Kiểm thử hồi quy bốn vai trò bằng cookie thật trên TestServer: đăng nhập/đăng xuất, đổi mật khẩu tự nguyện, khôi phục local, token sai/hết hạn/dùng lại, cookie cũ, CSRF, ReturnUrl, ma trận 4×4 và phạm vi bản ghi.
- [x] Kiểm tra quản trị/danh mục trong RAM/HTTP: chặn tự khóa/tự bỏ Admin, hai Admin khóa chéo vẫn giữ Admin hoạt động; stale form, khoa → ngành → lớp, một học kỳ hiện hành và FK chặn xóa đang dùng.
- [x] Chốt môi trường ghi độc lập cho kiểm tra đã chạy: SQLite RAM/TestServer, DevMail tạm, Chrome với dữ liệu giả; không truy cập database chính. Kết quả và giới hạn ghi tại [hoàn thiện Giai đoạn 1](#hoàn-thiện-giai-đoạn-1--kiểm-tra-18112026).
- [ ] Xác minh cạnh tranh native SQL Server của cấp lại/duyệt/khóa chéo và CLI trực tiếp trên database `DO_AN_STAGE1_TEST_*` được phép ghi; không tự tạo database hoặc dùng `DO_AN_TOT_NGHIEP`.
- [x] Chủ dự án đối chiếu giao diện/kịch bản, xác nhận các giới hạn và nghiệm thu Giai đoạn 1 trong phạm vi RAM/HTTP/Chrome; chủ dự án trực tiếp yêu cầu tích mục này ngày 19/11/2026. Native SQL Server/CLI trực tiếp còn chờ ở mục riêng phía trên. Kết quả và giới hạn: [rà soát ngày 19/11](#rà-soát-để-chủ-dự-án-nghiệm-thu-giai-đoạn-1--19112026). Không tự đánh dấu nghiệm thu thay chủ dự án.

### Giai đoạn 2 — Quản lý thực tập: đã triển khai/kiểm tra RAM/HTTP/Chrome; chờ điều kiện thật và nghiệm thu

- [x] Admin tạo/sửa bản nháp, mở/bắt đầu/đóng đợt thực tập, lịch theo giờ Việt Nam, khoa và học kỳ; kiểm tra lịch, quyền và form cũ tại server.
- [x] Server xét khoa, GPA/tín chỉ từ cấu hình rõ ràng; thiếu cấu hình thì chặn mở đợt, thiếu GPA thì không coi là đủ điều kiện. Ngưỡng 2.0/60 và GPA ngẫu nhiên chỉ dùng trong fixture RAM.
- [X] Chốt ngưỡng GPA/tín chỉ thật và cách quản trị/lưu điều kiện theo đợt; schema hiện chưa có cột ngưỡng, không tự thêm cột hoặc điền GPA thật.
- [x] Employer đã được duyệt đăng/sửa tin của chính doanh nghiệp: mô tả, hạn ứng tuyển, chỉ tiêu; sửa gửi duyệt lại, Admin duyệt/từ chối/đóng và lưu lý do; Student chỉ xem tin hợp lệ.
- [x] Student xem/tìm/lọc tin và ứng tuyển bằng CV PDF của mình; chặn trùng, sai khoa/đợt, quá hạn, hết chỉ tiêu hoặc không đủ điều kiện; tải CV theo quyền từng hồ sơ.
- [x] Employer tiếp nhận/từ chối đúng ứng viên của đơn vị mình; hồ sơ và phân công lưu cùng transaction, một phân công mỗi sinh viên/đợt. Hai tiếp nhận đồng thời chỉ một thành công khi chỉ tiêu 1 trong SQLite; chưa xác minh native SQL Server.
- [x] Admin phân công Lecturer cùng khoa theo đợt, giữ hạn mức 0, chặn vượt hạn mức và form cũ; giảng viên chỉ xem/theo dõi phân công của mình.
- [x] Student ghi nhật ký tuần, nộp báo cáo PDF có phiên bản; Employer xác nhận/đánh giá bằng nhận xét, Lecturer phản hồi/duyệt/yêu cầu sửa đúng phân công. Chưa tính/công bố điểm cuối ở Giai đoạn 4.
- [x] Có màn hình bốn vai trò trên layout navy–mint, trạng thái rỗng/lỗi, tìm/lọc/phân trang server; Chrome 320/390/1440 px không tràn toàn trang.
- [x] Kiểm thử kỹ thuật luồng mở đợt → duyệt tin → ứng tuyển → tiếp nhận → phân công → nhật ký/báo cáo → nhận xét: **109 HTTP/RAM, 30 Chrome**, gồm sai chủ sở hữu, quá hạn, hết chỉ tiêu và tệp riêng tư. Xem mục triển khai Giai đoạn 2 đầu README.
- [ ] Xác minh native SQL Server cho tiếp nhận/chỉ tiêu, phân công/hạn mức và cấp số phiên bản báo cáo trên môi trường thử cụ thể được phép; không tự tạo/xóa database hoặc dùng database chính.
- [ ] Chủ dự án đối chiếu giao diện/kịch bản, chốt các giới hạn và nghiệm thu Giai đoạn 2; chưa tự đánh dấu thay chủ dự án.

### Giai đoạn 3 — Quản lý khóa luận: chưa triển khai quy trình

- [ ] Admin tạo/mở/đóng đợt khóa luận và điều kiện tham gia; Lecturer đề xuất đề tài, Admin duyệt/từ chối, quản lý chỉ tiêu và thời hạn.
- [ ] Student tạo/tham gia/rời nhóm hoặc nhóm một thành viên; chọn/chuyển đại diện trong transaction, giữ đúng một đại diện hoạt động khi bắt đầu làm/nộp.
- [ ] Đăng ký và sắp xếp nguyện vọng theo đợt; kiểm tra đề tài đã duyệt, điều kiện thành viên, sĩ số và hạn nộp tại server.
- [ ] Admin duyệt/ghép thủ công, giữ một đề tài chính thức cho mỗi nhóm trong đợt; không vượt chỉ tiêu hoặc ghép trùng khi thao tác đồng thời.
- [ ] Phân công hướng dẫn/phản biện, kiểm tra hạn mức và quy định không trùng người; chỉ giảng viên được giao có quyền xem/nhận xét/chấm tương ứng.
- [ ] Admin quản lý mốc tiến độ linh hoạt theo đợt, tên/mô tả/hạn/thứ tự; tổng hợp đúng hạn, trễ và chưa nộp từ thời gian/bài nộp hiện có.
- [ ] Chốt cách lưu ba nội dung tiến độ: công việc hoàn thành, khó khăn, kế hoạch tiếp theo; nếu cần sửa schema phải duyệt phương án SQL riêng rồi đồng bộ Database First, không tự chạy bản DRAFT.
- [ ] Chỉ đại diện nộp/nộp lại báo cáo chung theo nhóm/mốc; thành viên cùng nhóm được xem, Lecturer phản hồi/xác nhận/yêu cầu sửa theo phân công.
- [ ] Mỗi lần nộp giữ một phiên bản mới và phản hồi theo phiên bản; kiểm tra cùng đợt, cấp số phiên bản an toàn khi đồng thời, không xóa/ghi đè bài cũ.
- [ ] Đại diện nộp khóa luận cuối cùng, file/mã nguồn theo yêu cầu; kiểm tra quyền xem/tải cho thành viên và giảng viên được phân công.
- [ ] Nghiệm thu toàn luồng thủ công trước khi triển khai ghép tự động cơ bản.
- [ ] Chốt thuật toán ghép tự động xác định được: cách tính GPA nhóm, nguyện vọng, trường hợp thiếu/bằng điểm và hết chỉ tiêu; xem trước kết quả rồi Admin xác nhận, không tự ghi đè phân công đã chốt.
- [ ] Kiểm thử ghép tự động và các tình huống nhóm một người, đổi đại diện, hết hạn, nộp lại, thao tác đồng thời và truy cập sai nhóm.

### Giai đoạn 4 — Đánh giá, hoàn thiện và bàn giao

- [ ] Quản lý rubric/tiêu chí/thang điểm cho thực tập và khóa luận; phân biệt dữ liệu mẫu đã có với giao diện/service chấm thực tế.
- [ ] Employer/Lecturer chấm đúng đối tượng và phân công; kiểm tra khoảng điểm, cách tổng hợp và điểm cá nhân trong cùng nhóm được phép khác nhau.
- [ ] Chốt quy tắc và cách lưu trạng thái công bố; nếu cần schema thì duyệt riêng. Student chỉ xem/tải điểm đã công bố, không chỉ ẩn nút trên giao diện.
- [ ] Mở rộng dịch vụ file có quyền cho khóa luận/mã nguồn và các định dạng được duyệt. Phần CV PDF/báo cáo thực tập đã tích hợp ở Giai đoạn 2: ngoài wwwroot, giới hạn dung lượng, tên server sinh, quyền từng bản ghi và phiên bản báo cáo; chưa đánh dấu hoàn tất toàn bộ phạm vi file Giai đoạn 4.
- [ ] Thông báo trong hệ thống về hạn nộp, kết quả ứng tuyển/ghép, nhận xét và công bố; audit các thao tác nghiệp vụ quan trọng, không ghi token/mật khẩu rõ.
- [ ] Đồng bộ tìm/lọc/phân trang server, đặc biệt danh sách đăng ký doanh nghiệp đang giới hạn 200 bản ghi; hoàn thiện các danh sách đợt/đề tài khi chuyển từ chỉ đọc sang nghiệp vụ.
- [ ] Thống kê theo đợt/khoa/ngành/doanh nghiệp và xuất báo cáo cho Admin; số liệu và file xuất phải theo đúng quyền, cùng điều kiện lọc với màn hình.
- [ ] Chốt cách gửi email: giữ DevMail cho môi trường phát triển; chỉ cấu hình/gửi SMTP thật khi có cấu hình và yêu cầu rõ, không coi dữ liệu trộn thư là đã gửi email.
- [ ] Kiểm thử xuyên suốt thực tập và khóa luận với đủ bốn vai trò: dữ liệu, quyền từng bản ghi/file, cạnh tranh, hạn nộp, lỗi và giao diện responsive; ghi bằng chứng và giới hạn vào README.
- [ ] Chuẩn bị dữ liệu demo được phép, có đủ tình huống thành công/bị từ chối; không dùng mật khẩu hoặc dữ liệu sinh viên thật trong ảnh/báo cáo công khai.
- [ ] Hoàn thiện báo cáo đồ án: yêu cầu/phân quyền bốn vai trò, use case, ERD, kiến trúc MVC/Database First, sơ đồ luồng chính, giao diện, kết quả kiểm thử và giới hạn còn lại.
- [ ] Viết hướng dẫn cài/chạy/bàn giao cấu hình, quy trình cấp tài khoản và kịch bản bảo vệ từ đầu đến cuối; chỉ rõ database phải được chuẩn bị đúng cách, không chạy lại SQL khởi tạo lên database đang dùng.
- [ ] Nghiệm thu cuối: đối chiếu từng yêu cầu với chức năng và bằng chứng kiểm thử; ghi rõ phần hoàn tất/phần giới hạn, dừng đúng các tiến trình kiểm thử do mình khởi chạy trước khi bàn giao.

Phân quyền của bốn dashboard đã có; các thao tác nghiệp vụ thêm sau vẫn phải kiểm tra quyền theo từng bản ghi, không chỉ kiểm tra menu.

## Database và tài liệu

- File chính: [database/DO_AN_TOT_NGHIEP_30_BANG.sql](database/DO_AN_TOT_NGHIEP_30_BANG.sql), 30 bảng, bốn role và VerifiedByUserId. Đây là script khởi tạo, không phải migration.
- [Hướng dẫn các file SQL](database/README.md); `archive/` giữ bản cũ, `reference/` giữ đầu vào/bản xuất cấu trúc. Không chạy lại file khởi tạo trên database đang có bảng.
- [Đối chiếu giáo trình](docs/doi-chieu-giao-trinh-4-vai-tro.md), [kiểm tra tiến độ trước phần tài khoản](docs/kiem-tra-tien-do-4-vai-tro.md), [cập nhật SQL](docs/cap-nhat-sql-4-vai-tro.md).
- [Lịch sử README trước khi chốt phần tài khoản](docs/lich-su-readme-truoc-khi-chot-tai-khoan-20261113.md) giữ nguyên các công việc/ghi chú cũ; trạng thái hiện tại nằm ở README này.
- [Ghép Boldo](docs/tich-hop-template.md), [ghép Gentelella ban đầu](docs/tich-hop-template-admin.md), [kiểm tra tích hợp ban đầu](docs/kiem-tra-tich-hop.md).

## Nguồn giao diện

Boldo v1.0.0 và Gentelella 1.4.0 do Bằng cung cấp; bản gốc trong `template-original/`. Giữ giấy phép và dòng ghi nguồn. Gentelella dùng MIT của Aigars Silkalns & Colorlib; Boldo giữ metadata nguồn/giấy phép trong bản gốc. CSS/JS/ảnh phục vụ tại máy; không cần chạy npm/Gulp để dùng website.
