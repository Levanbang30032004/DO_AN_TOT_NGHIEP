# FIXLAB-08 — timeline và quản lý tiến độ

Triển khai từ `65c9596cb8d8176c6f85725151ced1cac8bb4618`, ngày10/12/2026
(UTC+7). **Đã triển khai và kiểm thực tế trong phạm vi schema hiện tại;
chờ chủ dự án nghiệm thu.** Không tự nghiệm thu03–07 hoặc08, không tiếp tục09.
FIXLAB-02 R2 giữ trạng thái đã nghiệm thu. Không chạy lại các bộ02–07 đã đạt.

## Nghiệp vụ đã triển khai

Tận dụng `ExecutionProgressService`, trang `/[vai trò]/Progress`, các luồng
nhật ký/báo cáo và GV-05 hiện có. Không tạo hệ thống timeline song song,
database, bảng/cột, kho nghiệp vụ hoặc cấu hình lưu trữ mới.

- Thực tập chia các kỳ liên tục tối đa7 ngày từ `InternshipStart`, tuần cuối
  dừng đúng `InternshipEnd`. Timeline và validation dùng chung
  `InternshipCalendar`; ngày hiện tại lấy `TimeProvider`, UTC+7.
- Hiển thị tuần hiện tại, số ngày còn lại, doanh nghiệp/vị trí/GVHD/liên hệ,
  người hướng dẫn tại cơ sở khi có dữ liệu. Tuần tương lai không mở nộp;
  tuần đã qua chưa có nhật ký là **chưa nộp**, không tự tạo hạn riêng.
- Từ từng tuần mở đúng form hoặc nhật ký, lịch sử nội dung trước chỉnh sửa,
  minh chứng và phản hồi doanh nghiệp/GVHD. Giữ yêu cầu sửa, xác nhận, phiên
  bản và kiểm ngày của nghiệp vụ hiện hành. Thông báo validation hiển thị một lần.
- Hồ sơ thực tập chỉ hiển thị nộp mới khi còn thời gian và còn tuần/loại
  báo cáo cần nộp; sau hạn chỉ mở bổ sung theo yêu cầu sửa hợp lệ. Bản đã
  duyệt chỉ có thao tác yêu cầu sửa phù hợp, không hiện quyết định duyệt lại
  trái guard. Link hồ sơ Admin trỏ đúng controller `InternshipRounds`.
- Ba loại báo cáo thực tập hiện hành được theo dõi riêng: đề cương, giữa kỳ,
  cuối kỳ. Tệp PDF và từng phiên bản/phản hồi được giữ lại; chỉ bản hiện hành
  được phản hồi. Không mở nộp lại bản đã duyệt nếu chưa có yêu cầu sửa hợp lệ.
- Khóa luận hiển thị đề tài chính thức, GVHD, hình thức cá nhân/nhóm, từng
  thành viên và đại diện. Mốc/hạn/trạng thái/phiên bản/PDF/ZIP/phản hồi lấy từ
  dữ liệu thật. Link theo mốc chọn đúng mốc trên form; mốc đã duyệt bị loại
  khỏi lựa chọn nộp, toàn bộ mốc đã duyệt thì ẩn form nộp mới.
- Chỉ đại diện được nộp báo cáo chung. Thành viên hoạt động cùng xem một lịch
  sử; không tạo bản sao theo sinh viên. Người ngoài nhóm bị chặn cả trang và
  tệp. Đề tài chưa chốt không mở timeline thực hiện hoặc link nộp bài.
- Lịch bảo vệ chỉ đọc `ThesisDefenseSchedules.Status=Published`, có hội đồng,
  thời gian, phòng/địa điểm và liên kết nghiệp vụ bảo vệ hiện hành. Không làm
  lộ lịch chưa công bố hoặc mở thêm quyền Employer đối với khóa luận.
- Lecturer chỉ theo dõi học phần/GVHD thuộc phạm vi chính thức, tìm/lọc/phân
  trang, xem nội dung/tệp, phản hồi và thẩm định theo GV-05. Admin theo dõi,
  không được xác nhận thay GVHD hoặc doanh nghiệp.
- Employer chỉ đọc nội dung của sinh viên đã được tiếp nhận hợp lệ và có
  trạng thái Active/Completed. Luồng chờ tiếp nhận vẫn ở menu riêng; trang
  thực hiện, báo cáo và minh chứng không còn cấp quyền đọc trước tiếp nhận.
  Có liên kết khu vực đánh giá thực tập hiện hành; không mở quyền chấm mới.
- Admin lọc học phần, đợt, khoa, ngành, lớp, GVHD, doanh nghiệp, trạng thái và
  mã/tên/đề tài. Thống kê tính trên toàn kết quả đúng bộ lọc, trước phân trang20.
  Phân biệt sinh viên không trùng, nhóm, hồ sơ, báo cáo hiện hành và nội dung
  chờ phản hồi. Một nhóm nhiều thành viên xuất hiện một lần.

## Chỉ số và thời hạn

Nhật ký: **số tuần đã được doanh nghiệp xác nhận và không còn yêu cầu sửa /
tổng tuần theo lịch đợt**. Báo cáo thực tập đã nộp/được GVHD duyệt được hiển
thị riêng, không cộng trọng số vào nhật ký. Khóa luận: **mốc hiện hành được
GVHD duyệt / tổng mốc hiện hành**; schema chưa có cờ mốc tùy chọn, nên không
tự đặt mốc nào là tùy chọn. Chưa có mẫu số thì không tạo phần trăm.

100% một chỉ số không phải đã có điểm hoặc đã công bố kết quả. Hoàn thành
nội dung, thẩm định GV-05, chấm điểm, bảo vệ và công bố vẫn là các bước riêng.
Giữ nguyên điều kiện Ready, định dạng/fingerprint biên nhận và khóa giao dịch
của GV-05; thay hiển thị không làm mất các biên nhận lịch sử.

Hạn mốc khóa luận là `ThesisMilestones.DueDate`; bài nộp trễ vẫn được ghi
nhận theo service hiện hành khi đợt đang thực hiện/bảo vệ. Thực tập nộp mới
trong cửa sổ của đợt; yêu cầu sửa hợp lệ dùng guard review hiện có. Không
đặt hạn riêng cho mỗi tuần hoặc từng loại báo cáo khi chưa có căn cứ.

## Giới hạn dữ liệu đã đối chiếu

| Nơi lưu hiện có | Có thể sử dụng đúng mục đích | Phần chưa có |
|---|---|---|
| InternshipRounds | InternshipStart, InternshipEnd | Không cần cột mới để tính tuần |
| InternshipDiaries | WeekNumber, StartDate, EndDate, trạng thái xác nhận/sửa, minh chứng | Không có deadline riêng từng tuần |
| ThesisRounds | RegistrationStart, RegistrationEnd, TopicProposalEnd, DefenseDate, Status | Không có ngày bắt đầu/kết thúc **thực hiện** riêng |
| ThesisMilestones | DueDate, OrderIndex, tên/mô tả | Không có ngày bắt đầu mốc hoặc cờ mốc tùy chọn |
| ThesisSubmissions, SubmissionFeedbacks | Phiên bản, trạng thái, tệp, phản hồi | Đủ cho nộp/duyệt/nộp lại hiện hành |

Chưa hỗ trợ hai ngày thực hiện khóa luận riêng vì không có nguồn lưu phù
hợp đã được xác nhận. Không dùng ngày đăng ký hoặc ngày bảo vệ làm ngày
thực hiện một cách mặc định, không tận dụng Notes/AuditLogs/tệp05 để lưu
thay. Giao diện nêu rõ giới hạn, hiển thị ngày hết đăng ký và ngày bảo vệ dự
kiến với đúng tên, các hạn mốc và lịch bảo vệ đã công bố. Đây là phần cần
căn cứ/quyết định riêng nếu muốn bổ sung; các nghiệp vụ theo mốc vẫn vận hành.

Không sửa GPA, công bố điểm, kết quả bảo vệ, thành viên, GVHD hoặc hạn mốc để
trình diễn. Không tạo dữ liệu người hướng dẫn tại doanh nghiệp khi chưa có;
hiển thị “Chưa ghi nhận thông tin”.

## Kiểm thử và bằng chứng

Tái sử dụng đợt217, placement351/354 và các nhóm chính thức89/90/14, nhóm
chưa chốt91. Không tạo/reset database hoặc sửa dữ liệu gốc. Clock thử cố
định **17/12/2026 19:24 UTC+7**, không đổi đồng hồ máy, không áp dụng main.
Nhóm14 có nhiều thành viên; nhóm90 là cá nhân; nhóm89 có đại diện686.

| Kiểm | Kết quả / bằng chứng trong `.qa/test-results/fixlab08` |
|---|---|
| Build bản bàn giao | 0 lỗi, 0 cảnh báo; nguồn/binary có hash trong build-receipt.json |
| Lịch và guards đầu lượt | 11 ca đạt trước khi sửa giả định GVHD của bộ kiểm; không xóa nhật ký vừa tạo |
| Native tiếp từ checkpoint | 21/21 trong native.json: nội dung/lịch sử, quyền, phản hồi, nộp lại, duyệt, thẩm định, Excel, restart |
| Bổ sung biên lịch chỉ đọc | calendar-read-only.json: form tuần cuối3 ngày, chặn sau kết thúc, lịch đợt216, giao ngày/năm UTC+7 |
| Phạm vi nghĩa vụ sau hạn | 2/2 trong obligation-read-only.json:22 hồ sơ chưa mở nghĩa vụ không bị gán nợ/quá hạn;5 bố trí hợp lệ giữ hạn báo cáo thật; nút nộp mới bị khóa sau hạn |
| Chrome thao tác có ghi | Đã nộp/sửa/xác nhận nhật ký28; báo cáo31→32; báo cáo khóa luận11→12 và13 có ZIP, duyệt/thẩm định nhóm89 |
| Chrome sau restart | 29/29 trong chrome-restart.json; sáu màn hình tại1440/1366/1024px; không tràn toàn trang, không lỗi JS/CSS |
| Menu và validation bổ sung | 3/3 trong chrome-navigation.json: chọn học phần/đợt/trạng thái bằng form, menu Employer, server chặn ngày nhật ký tương lai |
| Liên kết và nút sau rà soát | 4/4 trong chrome-final-links.json: hồ sơ Admin, tuần hợp lệ Student, yêu cầu sửa bản đã duyệt, quyền Employer; chỉ đọc, không lặp nghiệp vụ đã lưu |
| SQL, worksheet và tải tệp | sql-browser-verified.json; worksheet thật27/1/1/0 dòng, đủ sheet PhamVi; hash PDF/ZIP tải về khớp tệp đã nộp |

Lượt Chrome có ghi đã xong nghiệp vụ rồi dừng ở đăng nhập lặp; bộ kiểm được
sửa để tái sử dụng phiên, giữ rate limiter và kiểm phần đọc sau restart.
Hai nhãn tiếng Việt trong script kiểm cũng đã được sửa. Ca âm phát hiện
thông báo validation lặp, đã bỏ phần lặp và kiểm lại ca đó. Không chốt/nộp
lại các kết quả chỉ để lặp kiểm. Không chạy lại các bộ02–07.

SQL xác nhận main **41 hash bảng gồm sysdiagrams**, shared **40 hash bảng
gốc** đều không đổi. Cả hai giữ **40 bảng nghiệp vụ /369 cột /22 trigger /
1 sequence**. Main giữ318 GVHD, ba thiếu GPA chưa phân công, khóa luận2 Draft.
Đợt216 giữ8 placements;217 giữ26 tin/28 hồ sơ/6 placements. **161 hash tệp
cũ**, gồm báo cáo/event/keys/binding03/05, khớp. Dữ liệu08 chỉ thêm nhật ký,
báo cáo, phản hồi và biên nhận qua cơ chế hiện hành trong DB tổng hợp.

## Mã nguồn thay đổi

- `Features/Shared/Services/ExecutionProgressService*.cs`: projection chung,
  phạm vi quyền, counters, timeline/version, scope Excel và truy vấn chi tiết.
- `Features/Shared/ViewModels/ExecutionProgressModels.cs`, Views/Progress,
  `Views/Shared/Components/ExecutionProgress/Default.cshtml`: dữ liệu/hiển thị
  bốn vai trò, timeline, tiến độ và thông báo thẩm định.
- `Features/Internship/Services/InternshipCalendar.cs`,
  `InternshipPlacementService*.cs`, `InternshipSupport.cs`: lịch chung,
  form hợp lệ, bảo vệ quyền đọc và lịch sử phản hồi nhật ký.
- `Features/Student/Controllers/StudentInternshipsController.cs`,
  Internship/ViewModels và Views/Internships: mở đúng tuần/loại báo cáo,
  anchor, form và phản hồi bản hiện hành.
- `Features/Thesis/Controllers/ThesisWorkflowControllerBase.cs`,
  `ThesisReportService.cs`, Thesis/ViewModels và Views/ThesisWorkflow/Reports:
  chọn đúng mốc, ẩn lựa chọn/nút nộp khi mốc đã duyệt.
- `wwwroot/css/execution-progress.css`, `wwwroot/js/execution-progress.js`:
  navy/mint desktop, timeline dọc, bộ lọc nội dung, xác nhận thẩm định.
- `tests/Gv03.Checks/ProgressChecks.cs`, `ProgressHost.cs`, Program; các
  `scripts/*fixlab08*`: checks có phạm vi, host Trial, guard/hash/PID/cổng,
  Chrome và đối chiếu chỉ đọc. Không đổi entity/mapping/schema verifier.

## Mở website và nghiệm thu

Host tác vụ được dừng sau bàn giao theo AGENTS. Không quản lý hoặc thay thế
phiên5107 của chủ dự án. Từ Git root `F:\DO_AN_TOT_NGHIEP\source\DoAnTotNghiep`:

```powershell
.\scripts\start-fixlab08-trial.ps1
```

Yêu cầu RAM trống≥1.8 GiB, C/F≥21 GiB và5127 trống; launcher kiểm hash đúng
binary/nguồn và không tự build hoặc thay host. Dừng đúng phiên bằng
`scripts/stop-fixlab08-trial.ps1`; script đối chiếu PID/command line/cổng trước
khi gửi marker dừng. Nếu nguồn/binary thay đổi, build có guard rồi cập nhật
receipt bằng `scripts/write-fixlab08-build-receipt.ps1`, không bỏ bước kiểm.

Tài khoản đã có, đã xác minh, **không reset**:
`F:\DO_AN_TOT_NGHIEP\.qa\fixlab08\logins.json` (ACL riêng, ngoài Git).
Các nhãn ThesisLeader/ThesisLecturer/TeamMember chỉ là nhãn bàn giao; hệ thống
vẫn đúng bốn vai trò. Không đăng mật khẩu vào README hoặc chat.

| Nhãn tài khoản | URL trực tiếp / thao tác |
|---|---|
| Admin | http://localhost:5127/Admin/Progress?Module=Internship&RoundId=217 — lọc, trang2, xuất Excel; chuyển học phần rồi áp dụng để chọn đợt khóa luận |
| Student | http://localhost:5127/Student/Progress/Internship/354 — tuần hiện tại2/5, nhật ký xác nhận1/5, báo cáo duyệt1/3, mở từng tuần hoặc lịch sử |
| Lecturer | http://localhost:5127/Lecturer/Progress/Internship/354 — đọc, phản hồi đúng bản hiện hành theo quyền |
| Employer | http://localhost:5127/Employer/Progress/Internship/354 — nhật ký, báo cáo, lịch sử và link đánh giá; menu tiếp nhận tách riêng |
| ThesisLeader / ThesisLecturer | http://localhost:5127/Student/Progress/Thesis/89 hoặc http://localhost:5127/Lecturer/Progress/Thesis/89 — hai mốc đã duyệt, thẩm định, giữ v1/v2/PDF/ZIP |
| TeamMember | http://localhost:5127/Student/Progress/Thesis/14 — tiến độ chung, lịch sử, không có quyền nộp thay đại diện |
| IndividualStudent | http://localhost:5127/Student/Progress/Thesis/90 — cá nhân; nhóm91 cùng tài khoản chưa chốt, không mở thực hiện |
| MissingStudent / PendingStudent | Dùng menu Tiến độ hoặc Nhật ký và báo cáo để xem lý do chưa đủ điều kiện; không mở quyền thực hiện |

1. Chạy launcher, mở `/Account/Login`, đăng nhập đúng nhãn từ tệp riêng.
2. Chọn **Tiến độ và thẩm định** trên menu; chọn học phần, áp dụng, chọn đợt.
3. Kiểm các số liệu, tìm mã/tên, lọc, chuyển trang và tải Excel theo bộ lọc.
4. Mở timeline; thử tìm tuần/mốc, mở lịch sử, tải minh chứng/PDF/ZIP và xem
   phản hồi. Phân biệt phần trăm nội dung với thẩm định và điểm.
5. Dùng Student để ghi tuần2 nếu muốn kiểm thêm; chỉ bản mới của placement354
   được phép ghi trên host bàn giao. Nhật ký/báo cáo cũ, nhóm14 và các fixture
   khác được bảo vệ. Nhóm89 đã thẩm định; không cần nộp/chốt lại để trình diễn.

Ảnh Chrome thực tế, chụp sau restart:

- [Admin](../.qa/test-results/fixlab08/restart-admin-internship-cover.png)
- [Student thực tập](../.qa/test-results/fixlab08/restart-student-internship-cover.png)
- [Lecturer](../.qa/test-results/fixlab08/restart-lecturer-internship-cover.png)
- [Employer](../.qa/test-results/fixlab08/restart-employer-internship-cover.png)
- [Student khóa luận](../.qa/test-results/fixlab08/restart-student-thesis-cover.png)

Ảnh toàn trang cho cả ba chiều rộng và JSON kiểm nằm cùng thư mục, không
đưa vào Git. Mã dùng bảng/kho báo cáo hiện hành, có thể triển khai cùng ứng
dụng sau quy trình phát hành của chủ dự án; lượt này **không publish/chạy
main, không bật03/05/06 trên main**, không stage/commit/push.
