> **Snapshot lịch sử:** các điều kiện và thiết kế xác minh học vụ trong báo cáo ngày 27/11 đã được thay bởi [quyết định 28/11 về danh sách học phần](course-enrollment-policy.md). Giữ nguyên bằng chứng kiểm tra cũ; không dùng làm kết quả kiểm thử mới hoặc hướng dẫn triển khai xác minh.

# Hoàn thiện tiếp sau rà soát — 27/11/2026

Đã tiếp nhận lại mã tại HEAD `c72f111` do chủ dự án đẩy, kế thừa rà soát trên nền
`ff1d729`; không lập trình lại các chức năng đã hoàn thành. Giữ thay đổi local.
Không thay database/schema/học lực/tài khoản hoặc trạng thái thật, không
gửi email/thông báo thật, không bật worker, không stage/commit/push. Ma trận đầy đủ:
[bốn vai trò](feature-matrix.md). Phân biệt code, bằng chứng kiểm thử và điều kiện
sử dụng thực tế; báo cáo này không thay quyết định nghiệm thu của chủ dự án.

## Bổ sung quy định GPA và xác minh nợ môn — lượt mới 27/11/2026

Quy định mới của chủ dự án thay nhận định "chưa chốt ngưỡng khóa luận" bên dưới:
**GPA ≥2.0/4 và không nợ môn**, không dùng tín chỉ tối thiểu. Thực tập giữ riêng.
Xem [thiết kế hiện hành](thesis-academic-verification.md). Phần học lực khóa luận
ở bảng12 mục lịch sử được cập nhật bằng mục này; ngưỡng đã chốt, nguồn/schema
xác minh nợ môn vẫn chờ duyệt. Không coi GPA đạt là đủ điều kiện chính thức.

Đã hoàn thiện GPA cố định và giao diện chỉ đọc; GET/POST nguyện vọng kiểm mọi
thành viên, cả khi gọi thẳng endpoint hoặc giả GPA/credits/trạng thái từ form.
Chốt đề tài mới và ghép tự động kiểm lại học vụ; không đổi thứ tự xếp GPA/nguyện
vọng hoặc quota, không thu hồi nhóm đã chốt từ trước. Nhắc hạn Thesis dùng cùng
điều kiện và bỏ credits, worker thật vẫn tắt. Không sửa entity/DbContext.

Hai SELECT metadata/lịch đợt trên main cho biết30 bảng nghiệp vụ + sysdiagrams,
không có nguồn nợ môn; Student chỉ có GPA và AccumulatedCredits. Đợt đang Open,
0 đề tài được duyệt, có ngày bảo vệ; giữ nguyên. Không đọc tên/mã/email/GPA của
sinh viên thật trong lượt SELECT này. Không thể dùng việc có tín chỉ hoặc nhóm
làm bằng chứng không nợ môn. Mở bản nháp chỉ cần các guard tổ chức đợt, không
đồng nghĩa xác nhận học vụ cá nhân.

`UnverifiedThesisAcademicSource` luôn trả chưa xác minh. Test snapshot nguồn đã
xác minh chỉ nằm trong TestApp RAM và opt-in từng bộ kiểm tra; không có config
Production/URL/form để bật giá trị không nợ môn. **Chưa sinh viên thật nào được
ứng dụng tự xác nhận không nợ môn.**

Kết quả hồi quy mới: đang hoàn tất, sẽ ghi theo log lần chạy này; không sử dụng
số3.244/1.704 của lượt bàn giao trước làm kết quả cho thay đổi GPA.

Schema [ThesisAcademicVerifications DRAFT](../database/proposals/20261127_ThesisAcademicVerifications_DRAFT.sql)
và events: Student/đợt, ba trạng thái, nợ môn nullable, nguồn/hash/tệp riêng,
người/ngày/hạn xác nhận, lý do, rowversion, unique kết luận hiện hành, snapshot
trước/sau và operation key. Cần duyệt nguồn học vụ/người xác minh/hiệu lực/thu
hồi và quyền events bất biến. Chưa chạy DDL hoặc truy vấn bảng đề xuất. Draft
ngưỡng GPA/tín chỉ cũ được đánh dấu không còn dùng cho Thesis.

Files/tests: ThesisEligibilityPolicy; ThesisRegistration/Assignment/Matching;
RoundReadiness service/controller/view/model; DeadlineReminderService; Program;
Student workflow view/model/partial; Guide; ThesisAcademicChecks, Completion
Chrome; TestApp và fixture ThesisGroups/ThesisWorkflow/Notifications/Reporting/
Usability; business-rules/proposals và hai README. Phạm vi Student.cs,
DoAnDbContext và dữ liệu thật được giữ nguyên.

## Trạng thái 12 nhóm công việc

| Mục | Trạng thái | Đã có và kiểm tra | Phần chưa thực hiện / nguyên nhân |
| --- | --- | --- | --- |
| 1. Điều kiện học lực | PARTIAL | Admin preview chỉ đọc, đếm dữ liệu thiếu/tín chỉ0/đạt ngưỡng; nút Open và server chặn thiếu cấu hình; cấu hình theo học phần/đợt | WAITING_APPROVAL ngưỡng và nguồn học vụ chính thức; bảng quy tắc/import có lịch sử mới ở proposal |
| 2. Vòng đời đợt | PARTIAL | Preview tác động; khóa luận thiếu đề tài Approved/quota/ngày bảo vệ hoặc sai lịch không được mở; giữ Draft sửa được | WAITING_APPROVAL gia hạn/hủy/phục hồi sau Open; chưa sửa đợt thật và không chuyển ngược trạng thái |
| 3. Thực tập ngoài trường / giấy tờ | WAITING_APPROVAL | Rà soát cột hiện có, đề xuất request/versions/quyền/xác minh người chấm | Chưa có UI/Controller/Service hoàn chỉnh cho các mục này; cần schema và chính sách người duyệt |
| 4. CV mặc định | DONE | Hồ sơ→/Student/Cv, lưu/thay/download, chọn mặc định hoặc tệp mới khi ứng tuyển; CSRF/version/quyền/rollback/orphan có checks | Có thể dùng với storage có quyền ghi; ứng tuyển vẫn cần học lực/đợt hợp lệ. PDF chỉ kiểm ext/size/signature, chưa có antivirus/parser đầy đủ |
| 5. Khóa luận hiện hành | DONE trong phạm vi RAM/Chrome | Đề xuất/duyệt, nhóm/đại diện, nguyện vọng, ghép, phân công, mốc, báo cáo nhóm, chấm/công bố đã kiểm tra lại | Đợt chính chưa được sửa; ProposedByStudentId/LecturerPreferenceRank WAITING_APPROVAL, native SQL chưa kiểm chứng |
| 6. Đính chính | WAITING_APPROVAL | Schema/FK/index nháp và quy trình thu hồi mọi kết quả phụ thuộc, snapshot/events, chống stale/replay | Không có bảng hay endpoint sửa điểm mới, chưa thể dùng đính chính thực tế |
| 7. Thông báo | PARTIAL | Mở sớm gửi lịch dự kiến ngay cho Student đủ điều kiện, chống lặp; nhắc hạn/realtime/rollback/công bố được chạy lại | Thay lịch/hủy sau Open và kênh Employer Rejected WAITING_APPROVAL; worker chính vẫn tắt |
| 8. Email/reset mật khẩu | PARTIAL | IEmailSender + SMTP STARTTLS cấu hình + DevMail Development, fake SMTP/loopback, token một lần và phản hồi chung | WAITING_APPROVAL máy chủ/credentials/HTTPS origin; TLS và delivery SMTP thật chưa kiểm chứng, chưa nối thông báo từ chối |
| 9. Giao diện/lỗi | DONE trong phạm vi kiểm tra | Crawl bốn vai trò, form/menu/redirect/phân trang,320/390/768/1440,403/404/500; sửa status pages làm SignalR401 thành400; Guide mô tả CV đúng | Không tuyên bố mọi trạng thái dữ liệu có thể phát sinh đã được kiểm tra; các workflow trạng thái mới chờ chính sách |
| 10. Native SQL Server | WAITING_APPROVAL | Ma trận ca kiểm tra/backup/restore và guard môi trường riêng | Chưa có DB thử riêng được phép ghi; SQLite không thay bằng chứng native |
| 11. Đóng gói | DONE trong phạm vi gói nguồn kiểm tra | tests/docs/database/scripts/solution và npm lock nằm trong Git root; bản sao loại config riêng restore/build Debug và Release, publish được | Chưa chạy Git clone từ remote mới trong lượt này; kiểm bản sao nguồn local độc lập, không mang dữ liệu thật/backup/App_Data/build output |
| 12. Triển khai | PARTIAL | Runbook HTTPS/cookie/keys/storage/secrets/SMTP/backup/rate limit, loại cấu hình local khỏi publish | WAITING_APPROVAL host/domain/proxy/ACL/backup/Production; chưa deploy hoặc truy cập từ máy khác |

`DONE trong phạm vi RAM/Chrome` nghĩa phần mã hiện hành đã chạy bằng fixture, không
có nghĩa dữ liệu chính hoặc deployment đủ điều kiện sử dụng. Không có mục BLOCKED
về nghiệp vụ khi đã có thể bàn giao proposal; các quyết định còn thiếu để WAITING_APPROVAL.

## Lỗi và giới hạn ưu tiên

| Mức | Vấn đề / bằng chứng | Hướng xử lý / file |
| --- | --- | --- |
| P0 | Chưa tái hiện lỗi P0 trong phạm vi test tổng hợp; chưa có chứng cứ để khẳng định môi trường thật không còn lỗi | Giữ kiểm chứng native và nghiệm thu của chủ dự án |
| P1 | Thiếu ngưỡng học vụ chính thức; snapshot SELECT ngày26 có tín chỉ0 và đợt không phù hợp tuyển/đề xuất | Không tự điền học lực; dùng [preview](../Areas/Admin/Services/RoundReadinessService.cs#L11), duyệt [quy tắc/import và phục hồi](proposals-20261127.md) |
| P1 | Thực tập ngoài trường, giấy tiếp nhận/kế hoạch có phiên bản, danh tính người chấm chưa có workflow | [Thiết kế đề xuất](proposals-20261127.md); không tạo placement/phiếu điểm giả |
| P1 | Chưa có quy trình đính chính đã triển khai | [SQL nháp](../database/proposals/20261127_EvaluationCorrectionRequests_DRAFT.sql), không mở UPDATE trước duyệt |
| P1 | Native locking/decimal/unique/rollback/concurrency/backup chưa kiểm chứng | [Kịch bản SQL riêng](native-sql-validation.md); không chạy thử trên main |
| P1 trước deploy | SMTP thật, proxy/trusted forwarded headers, key persistence/restore và ACL chưa xác minh môi trường đích | [Runbook](deployment.md), không public website từ kết quả localhost |
| P2 | Employer Rejected không có cookie nên không đọc được thông báo từ chối trong inbox | Cần chính sách email đã xác minh hoặc token tra cứu; không kích hoạt tài khoản |
| P2 | Interview/Offered, Completed/Dropped, DefenseAllowed và hai cột mở rộng chưa có thao tác riêng | [Quyết định chuyển trạng thái](proposals-20261127.md), không tự thêm nút |
| P2 | CV chỉ xác minh PDF signature; cleanup chạy khi thay CV, không phải worker storage toàn hệ thống | [StudentCvService](../Features/Student/Services/StudentCvService.cs#L25), [PrivateInternshipFiles](../Features/Internship/Services/PrivateInternshipFiles.cs); cần thiết kế riêng nếu yêu cầu quét nội dung/virus |
| P2 | Rate limit theo process/IP; known/unknown reset cùng phản hồi nhưng chưa chứng minh đồng nhất thời gian SMTP | [Program](../Program.cs), [recovery](../Features/Account/Services/PasswordRecoveryService.cs); đánh giá hạ tầng nếu nhiều instance |
| P2 đã sửa | Reexecute trang lỗi cho POST SignalR làm401 đổi thành400 | [Program](../Program.cs#L138) chỉ render status page GET/HEAD ngoài hub; có regression |
| P2 đã sửa | Publish có thể kèm appsettings.Development và package metadata | MSBuild Content inventory tái hiện PreserveNewest; [csproj](../DoAnTotNghiep.csproj) loại khỏi publish |
| P2 đã sửa trong lượt tiếp nhận c72f111 | Đặt artifacts ở ngoài cây source làm WebApplicationFactory đi tìm solution ở thư mục profile và lỗi trước khi khởi động TestServer | [run-checks](../scripts/run-checks.cjs) và [browser-host](../scripts/browser-host.cjs) truyền content root tường minh cho process con; xác nhận bằng chạy bản sao sạch ở ổC |

## Kiểm thử mới và cách chạy

Restore nguồn sạch thành công. Build solution Debug và Release từ bản sao độc
lập đều **0 warning / 0 error**. `npm ci` thành công từ lock. Console Debug17 suite
đạt **3.244/0/0** (lượt đầy đủ3.238, sau đó chạy lại Completion mới74 thay68; các
suite khác không đổi). Console Release chạy đầy đủ17 suite đạt **3.244/0/0**.
Đây là các lượt mới từ bản sao nguồn độc lập; số3.236 trong bàn giao trước không
được dùng làm kết quả cuối. Lệnh chuẩn ở [testing.md](testing.md).

Chrome mới từ bản sao sạch chạy đủ12 suite: **1.704/0/0**; exit0.
Crawler kiểm 176 trang HTML tại 320/390/768/1440 px. Cả 12 host loopback đã
xác nhận dừng và giải phóng cổng. Không dùng số1.704 cũ thay bằng chứng lần này.
Không tính số assertion là số use case độc lập hoặc nghiệm thu.

| Suite | Console Debug | Console Release | Chrome |
| --- | --- | --- | --- |
| Completion.Checks | 74 | 74 | 48 |
| EmployerAccess.Checks | 55 | 55 | Không có suite riêng; không tính Skipped |
| FinalResults.Checks | 141 | 141 | 34 |
| Grading.Checks | 146 | 146 | 52 |
| HomePortal.Checks | 573 | 573 | 151 |
| Notifications.Checks | 183 | 183 | 64 |
| Profile.Checks | 155 | 155 | 96 |
| Reporting.Checks | 205 | 205 | 67 |
| Stage1.Checks | 241 | 241 | 16 |
| Stage2.Checks | 109 | 109 | 30 |
| Stage4.Checks | 85 | 85 | Không có suite riêng; không tính Skipped |
| StudentProvisioning.UnitChecks | 46 | 46 | Không có suite riêng; không tính Skipped |
| ThesisGroups.Checks | 97 | 97 | Không có suite riêng; không tính Skipped |
| ThesisRounds.Checks | 97 | 97 | Không có suite riêng; không tính Skipped |
| ThesisTopics.Checks | 129 | 129 | 43 |
| ThesisWorkflow.Checks | 169 | 169 | 33 |
| Usability.Checks | 739 | 739 | 1070 |

Mọi giá trị trong bảng là Passed; Failed0/Skipped0 ở các runner đã chạy.
StudentProvisioning chỉ in46 dòng PASS, được đếm từ output thực tế. Debug toàn bộ
chạy trước sáu ca bổ sung; sau đó Completion được build/chạy lại74 và dùng kết quả
mới nhất, không cộng chồng hai lượt. Release chạy cả17 suite sau bổ sung đạt3.244.
Các ca native SQL chưa chạy được ghi WAITING_APPROVAL, không tự cộng vào Skipped.


Lượt build bản sao đầu bị hết dung lượng ổF khi copy native dependencies; đây là
lỗi môi trường build, không tính là assertion nghiệp vụ. Output do phiên này tạo
được chuyển nguyên vẹn sang thư mục tạm ổC để tiếp tục; không xóa file người dùng.
Restore gặp khóa NuGet/mạng sandbox đã được chạy lại qua quyền tải package cho
phép; không xóa cache/lock của người dùng và không cài thêm dependency ứng dụng.

Nguồn kiểm tra riêng được tạo từ file mã/tài liệu bàn giao, không có Git metadata,
appsettings.Development/Production, App_Data, .qa, node_modules, bin/obj hoặc dữ liệu
riêng. Sau đó `npm ci` chỉ cài dev dependencies từ lock. Đây là bản sao nguồn sạch
của working tree để kiểm chứng tính độc lập, không tuyên bố đã clone remote hoặc
các thay đổi mới đã được push. Output ở `%TEMP%/DoAnCompletion20261127`, ngoài Git.

Đã thêm sáu ca rate limit thực qua HTTP: recovery5 yêu cầu/10phút/IP, login15/phút,
register10/10phút, IP khác độc lập và mở lại trang trợ giúp vẫn được. Không gửi thư
cho địa chỉ tồn tại. Completion hiện **74/0/0**, gồm cả hai ca exception thực GET/
POST ở Production TestServer và fake SMTP. Không đổi cấu hình rate limit ứng dụng.

Gói publish sạch: `dotnet publish` Release không khởi động web, inventory **633 tệp**,
chỉ một appsettings dùng chung, không có config riêng, test assemblies/framework
test, thư mục private/source hoặc file xuất dữ liệu. [verify-publish](../scripts/verify-publish.cjs)
đọc inventory và JSON, không đọc database. Kiểm này không thay quét bí mật toàn lịch
sử Git hoặc kiểm chứng môi trường Production; dependency binaries vẫn là package
đã restore. Không phát hành/deploy gói publish này.

`verify-handoff` cuối đạt **429 kiểm tra tĩnh** trên source gốc và bản sao sạch,
gồm đường dẫn README/docs/project references và guard SQL DRAFT. Năm fixture âm
của kiểm publish (App_Data, config local, Excel, test DLL, cấu hình có giá trị
kết nối giả) đều bị từ chối, giá trị giả không bị in ra output. Đây là kiểm tiện
ích bàn giao, được ghi riêng và không cộng vào3.244 console hoặc1.704 Chrome.

## File thay đổi và điều kiện sử dụng

- CV: [controller](../Features/Student/Controllers/StudentCvController.cs), [service](../Features/Student/Services/StudentCvService.cs),
  [form](../Features/Student/ViewModels/StudentCvForm.cs), [view](../Features/Student/Views/StudentCv/Index.cshtml),
  private file helper, application service/view model/form và link profile.
- Readiness: Admin controller/view, RoundReadinessService/ViewModel; hai round
  services và view danh sách. Không ghi ngưỡng hoặc học lực vào database.
- Thông báo: NotificationEvents/NotificationRecipientResolver; giữ commit filter/
  SignalR/worker đã có, không bật worker chính.
- Email: EmailSender/PasswordRecoveryService/AccountController/Program; cấu hình
  email thật và quyền storage còn cần vận hành cấp, không nằm trong repo.
- Lỗi/Guide: HomeController, StatusPage, Program, Guide. Sai request401/CSRF vẫn
  giữ mã từ server; không reexecute POST chỉ để tạo HTML.
- Bàn giao: solution/tests/scripts/package lock/docs/database/AGENTS/overlay,
  csproj, gitignore, appsettings và hai README. Bản Development riêng được giữ ở
  máy và ignore; SQL nháp chỉ kiểm tra văn bản, chưa chạy.
- Lượt tiếp nhận c72f111 chỉ sửa launcher content root, mở rộng verify-handoff
  kiểm cả link README, thêm verify-publish và RateLimitChecks; cập nhật tài liệu/
  hai README. Không đổi service nghiệp vụ, công thức điểm, schema hoặc package.

## Thứ tự hoàn thiện tiếp theo sau phạm vi an toàn

1. Nhà trường duyệt ngưỡng và nguồn học vụ, quy trình xác minh/import; chọn cách
   xử lý đợt hiện có dựa preview tác động. Không dùng fixture để mở khóa dữ liệu thật.
2. Duyệt schema/quyền/lịch sử cho thực tập ngoài trường, giấy tiếp nhận/kế hoạch
   và đính chính. Khi có quyết định mới triển khai Controller/Service/UI/test phụ thuộc.
3. Duyệt kênh xác minh và trả kết quả Employer Rejected; cấu hình SMTP/HTTPS origin
   trên môi trường thử, kiểm TLS/delivery, không kích hoạt tài khoản để xem inbox.
4. Cấp SQL Server thử riêng được phép ghi; chạy [ma trận native](native-sql-validation.md)
   về ràng buộc, cạnh tranh, transaction và backup/file restore. Không dùng main.
5. Chốt host/proxy/ACL/keys/backup, kiểm từ máy khác và nghiệm thu bởi chủ dự án
   trước khi public Production. Không suy từ số assertion ra nghiệm thu hệ thống.

Tài liệu tham chiếu ngày26 trong README được giữ làm lịch sử; các hàng CV/mở sớm/
đường dẫn tests cũ được thay thế bởi báo cáo và ma trận hiện hành. Không chép dữ
liệu thật hoặc file riêng tư chỉ để làm link lịch sử trong clone hoạt động.
