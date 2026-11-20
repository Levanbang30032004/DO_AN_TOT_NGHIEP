# Đồ án tốt nghiệp — Lê Văn Bằng

Website quản lý thực tập và khóa luận tốt nghiệp. ASP.NET Core MVC .NET 10, EF Core 10, SQL Server; Boldo cho trang công khai/tài khoản, Gentelella cho dashboard.

**Quy ước GitHub — 20/11/2026:** theo yêu cầu của chủ dự án, mỗi ngày khi hoàn tất công việc phải cập nhật README theo kết quả thực tế, commit và push các thay đổi thuộc tác vụ lên [repo đồ án](https://github.com/Levanbang30032004/DO_AN_TOT_NGHIEP), rồi báo đường dẫn commit sau khi xác minh đẩy thành công. Quy ước đã được lưu vào hai file `AGENTS.md` ở workspace và ứng dụng để áp dụng các phiên sau. Git root nằm tại `source/DoAnTotNghiep`; cần cập nhật cả README workspace này và README tại Git root, đối chiếu để giữ các chỉnh sửa riêng có sẵn. Chỉ đưa code/tài liệu phù hợp lên GitHub; dữ liệu SQL, thông tin đăng nhập và bản sao lưu vẫn lưu riêng tại máy.

**Quy ước ghi chú công việc — 15/11/2026:** theo yêu cầu của chủ dự án, từ nay ghi kết quả thay đổi, file liên quan, kiểm thử và phần còn thiếu ngay trong `README.md` này để dễ tìm. Không tự lưu thêm ảnh chụp, bản preview hoặc báo cáo riêng khi chưa được yêu cầu. Vẫn thực hiện kiểm thử phù hợp và báo kết quả ngắn gọn trong cuộc trò chuyện.

**Quy tắc chạy website khi làm việc — 15/11/2026:** sau khi kiểm thử, phải dừng đúng tiến trình ứng dụng do mình khởi chạy và xác nhận các cổng kiểm thử đã được giải phóng. Dừng shell hoặc kết thúc lượt làm việc chưa bảo đảm tiến trình con ASP.NET Core đã dừng. Chỉ giữ website chạy khi chủ dự án yêu cầu rõ; thông báo trạng thái chạy/dừng khi bàn giao. Trước khi build/chạy lại, kiểm tra phiên cũ và nhận diện bằng PID, đường dẫn project; không dừng hàng loạt mọi tiến trình `dotnet` hoặc ứng dụng khác. Ưu tiên TestServer hoặc bản chạy kiểm thử tách biệt, luôn dọn tiến trình sau khi dùng.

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
