# FIXLAB-07 — khu vực tuyển dụng thực tập

Triển khai từ `2ec89d6795af7c397e77f8af0c9a2b3381806d9b`, bàn giao kỹ thuật
ngày09/12/2026 (UTC+7). **Chờ chủ dự án nghiệm thu chính thức.** Không triển
khai FIXLAB-08, không tự nghiệm thu03/04/05 R2/06. FIXLAB-02 R2 giữ trạng thái
đã nghiệm thu. Không chạy lại các bộ kiểm02–06 đã đạt và không bị ảnh hưởng.

## Chức năng sử dụng được

Tận dụng route, controller và service tuyển dụng hiện có, không tạo một phân
hệ hoặc vai trò mới. Hai luồng được thể hiện riêng trên menu và màn hình:

| Tuyển dụng chủ động | Nhà trường điều phối |
|---|---|
| Employer đăng tin → Admin duyệt → Student gửi CV → Employer nhận/từ chối | Học phần → GVHD → nguyện vọng1–N → Admin phân bổ → Employer phản hồi |
| InternshipApplications và placements nguồn Application | Kho05 và placements nguồn School của06 |
| Hồ sơ ứng tuyển không giữ chỗ trước khi được tiếp nhận | Nguyện vọng/preview không giữ chỗ; placement PendingApproval đã giữ chỗ |

Student có danh sách thẻ tin tuyển, chi tiết công việc/doanh nghiệp/quyền lợi,
chỉ tiêu còn lại, hạn và điều kiện thực tế. Có tìm vị trí/doanh nghiệp, lọc
doanh nghiệp/địa điểm/đợt/chỉ tiêu và phân trang server20 tin. Được xem tin
đúng khoa/ngành trong hạn; khi chưa đủ học vụ, đã ứng tuyển hoặc có bố trí
còn hiệu lực thì giải thích rõ và không mở nộp đơn mới.

Student dùng CV mặc định hoặc tải PDF mới tối đa5 MiB, giữ thư ứng tuyển đúng
mục đích. Form HTTP bắt buộc có phiên bản tin; controller/service kiểm lại
quyền, nguồn và điều kiện. Hồ sơ của tôi có phản hồi, trạng thái, thời điểm,
CV, bộ lọc/phân trang và rút theo quyền hiện hành. Hồ sơ đã tiếp nhận nối
đến thực tập/nhật ký/báo cáo, giữ GVHD đã phân công. Tin hết hạn hoặc bị đóng
vẫn xem được qua hồ sơ đã gửi của chính mình để đối chiếu, không mở ứng tuyển lại.

Employer có menu riêng Tin tuyển, Đăng tin, Hồ sơ ứng tuyển, Sinh viên nhà
trường giới thiệu và Sinh viên đang thực tập. Tạo/sửa tin với ngành mục tiêu
hiện có, hạn, nội dung, chỉ tiêu; Admin duyệt lại sau sửa. Quyền chỉnh sửa
giữ nguyên: trong lịch hợp lệ, không chuyển đợt khi đã có hồ sơ, không giảm
quota dưới tải dùng chung. Không mở quyền sửa định mức hoặc phạm vi bằng
cách bỏ guard. Employer chỉ tải CV và quyết định hồ sơ thuộc công ty mình.

Admin có danh sách/thống kê tin và hồ sơ, bộ lọc, phân trang, duyệt/từ chối
có lý do/đóng tin theo quyền hiện có. Các thẻ thống kê tính trên toàn phạm vi
đợt, tách khỏi bộ lọc danh sách; ghi rõ ngay trên màn hình. Tin đang nhận hồ
sơ còn kiểm doanh nghiệp và thời hạn; công ty Suspended không được tính.
Admin chỉ theo dõi hồ sơ ứng tuyển, không được cấp quyền nhận thay Employer.

## Chính sách và kiểm soát nghiệp vụ

Chủ dự án đã xác nhận riêng: doanh nghiệp được duyệt, tài khoản Employer
hoạt động có PartnershipStatus **None hoặc Active** được tuyển dụng;
**Suspended bị chặn**. Điều kiện Active của nguyện vọng/phân bổ giữ nguyên.
Quyết định đã ghi vào hai AGENTS và `docs/business-rules.md`, không hỏi lại.

Giữ GPA2.0–4.0, học phần chính thức đã tiếp nhận, đúng đợt/khoa/ngành và lịch.
Không áp dụng nợ môn/tín chỉ tích lũy tối thiểu. Tin chưa duyệt, hết hạn,
Employer không hợp lệ hoặc hết chỗ bị chặn ở server. Không có tuyển dụng
việc làm độc lập khỏi đợt thực tập trong giai đoạn này.

Các thao tác ứng tuyển và tiếp nhận dùng transaction Serializable cùng khóa
`InternshipCapacity`/`GV04.Capacity`; định nghĩa tải chung là placements chưa
Dropped, kể cả School PendingApproval và nguồn Application/legacy. Nguyện
vọng và hồ sơ đang chờ chưa giữ chỗ. Khi tiếp nhận đọc lại học vụ, ngành,
quota, placement còn hiệu lực, gắn CourseEnrollmentId và GVHD hiện có;
không đổi phân công GVHD. Không tự rút các hồ sơ khác hoặc xóa nguyện vọng
khi một hồ sơ được nhận; lần nhận tiếp theo bị chặn và hồ sơ giữ để đối chiếu.

Giữ trạng thái Pending/Interview/Offered/Confirmed/Rejected/Withdrawn đang
có; không tự mở bước phỏng vấn hoặc mời mới. Student chỉ rút hồ sơ chưa
tiếp nhận; cùng vị trí không được nộp trùng lại kể cả đã rút/từ chối. Những
chính sách này giữ nghiệp vụ hiện hành, không tạo đăng ký mới để hợp thức hóa
phân bổ School. Deadline tuyển dụng và lịch phân bổ06 tiếp tục khác nhau.

PDF được kiểm phần mở rộng, dung lượng và chữ ký nội dung theo cơ chế hiện
có, lưu ngoài wwwroot bằng key bất biến. Tải kiểm chủ sở hữu/người có quyền;
thay CV mặc định không sửa CV của đơn đã gửi. Không thêm định dạng mới, kho
nghiệp vụ, schema hoặc dùng AuditLogs/Notifications thay hồ sơ. Audit ghi sự
kiện hiện có; thông báo dẫn đến trạng thái SQL, không giữ dữ liệu nghiệp vụ.

## Kết quả kiểm thực tế

Đợt mới **#217**,27 học phần/24 GVHD/3 thiếu GPA, tái dùng hồ sơ tổng hợp đã có.
Không thay GPA hoặc dữ liệu kết quả216. Trên đợt217 đã có26 tin/28 hồ sơ/
6 placements để kiểm toàn bộ trường hợp, gồm5 Active và1 School PendingApproval.
Ca tranh một chỗ đồng thời lưu đúng1 kết quả. Đây là số checkpoint kiểm thử,
không phải dữ liệu nhà trường hoặc số cố định trong giao diện.

Luồng Chrome dùng tin **#59**, hồ sơ **#32** của Student705 được nhận và **#33**
của Student706 bị từ chối có lý do. Có đúng1 chỗ được sử dụng trên quota1;
Student đã nhận thấy GVHD và mở thực tập, người bị từ chối thấy phản hồi.
Mỗi Student này có đúng1 thông báo kết quả ứng tuyển mới. CV tải thật qua
Employer khớp SHA256 với bản PDF đã nộp.

| Phạm vi | Bằng chứng tại Git root `.qa/test-results/fixlab07` |
|---|---|
| Build cuối | 0 lỗi/0 cảnh báo, artifacts dùng chung; không restore hoặc đổi package |
| Service/SQL có ghi | `native.json`:33/33; đăng/duyệt, học vụ/GPA, CV sai/oversize, trùng, form cũ, quyền, nhận/từ chối/rút, None/Suspended, lịch, đồng thời và bảo toàn |
| Sửa lỗi danh sách quota | `review-readonly.json`:6/6; đọc hai hồ sơ đã có, chặn nhận khi full, giữ kết quả, thống kê công ty tạm dừng, không ghi SQL |
| School Pending + Application | `consistency.json`:8/8; cùng chiếm quota2, nhận thêm/giảm quota bị chặn, không hủy hồ sơ hoặc bố trí |
| Chrome ghi thật | `chrome-workflow-first-partial.json`:29 bước đạt trước khi dừng ở lỗi còn hiện nút tiếp nhận; không coi lượt dừng là suite đạt |
| Chrome tiếp sau sửa | `chrome-continue.json`:24/24; tiếp checkpoint, không gửi/nhận lại đơn32, lưu từ chối33, kiểm Student/Employer/Admin và JS/CSS |
| Menu/bộ lọc/phân trang/quyền | `chrome-navigation.json`:16/16; page1 có20 bản ghi, page2 đúng phần còn lại và giữ bộ lọc; Admin không có nút quyết định thay Employer, Lecturer/khách bị chặn |
| Chrome sau restart | `chrome-restart.json`:19/19; ba vai trò, trạng thái/CV/GVHD/nhật ký được giữ, không POST nghiệp vụ |
| SQL, CV, thông báo và bảo toàn | `sql-verified.json`:28 hồ sơ/6 placements,0 sai liên kết,0 vượt quota;216 vẫn8; hash41 bảng main và03/05 khớp |

Chrome thật dùng channel Chrome tại **1440/1366/1024px**, kiểm không tràn toàn
trang, không lỗi JavaScript hoặc tài nguyên CSS/script tải thất bại. Có ảnh
toàn trang bổ sung để xem cả kết quả phía dưới. Không kiểm riêng điện thoại.

Đã sửa các lỗi phát hiện: projection bộ chọn không dịch được sang SQL; tải
trong danh sách ứng viên khiến còn hiện nút nhận khi full; thống kê/chi tiết
của công ty tạm dừng. Bộ kiểm cũng sửa FormFile thiếu Headers và overload
đối số; các lỗi công cụ không được báo thành nghiệp vụ đạt. Kiểm lại phần
bị ảnh hưởng, không chạy lại các suite02–06 hoặc native33 đã đạt.

## Bằng chứng và ảnh giao diện

- [Admin toàn trang](../.qa/test-results/fixlab07/admin-final-full-1440.png),
  [1366](../.qa/test-results/fixlab07/admin-results-restart-1366.png),
  [1024](../.qa/test-results/fixlab07/admin-results-restart-1024.png).
- [Student toàn trang](../.qa/test-results/fixlab07/student-final-full-1440.png),
  [danh sách vị trí](../.qa/test-results/fixlab07/student-jobs-1440.png),
  [chi tiết vị trí](../.qa/test-results/fixlab07/student-position-1440.png),
  [1024](../.qa/test-results/fixlab07/student-applications-restart-1024.png).
- [Employer toàn trang](../.qa/test-results/fixlab07/employer-final-full-1440.png),
  [1366](../.qa/test-results/fixlab07/employer-results-restart-1366.png),
  [1024](../.qa/test-results/fixlab07/employer-results-restart-1024.png),
  [form đăng tin](../.qa/test-results/fixlab07/employer-position-form-1440.png).
- [Phân trang tin với bộ lọc được giữ](../.qa/test-results/fixlab07/employer-job-page2-1440.png).
- [CV tải thật qua UI](../.qa/test-results/fixlab07/chrome-default-cv.pdf),
  [SQL và bảo toàn](../.qa/test-results/fixlab07/sql-verified.json),
  [chỉ tiêu chung](../.qa/test-results/fixlab07/consistency.json).

Artifacts và tài khoản tổng hợp nằm ngoài Git. Không đưa mật khẩu hoặc nội
dung hồ sơ thật vào báo cáo. Tên role trong tệp tài khoản như RejectedStudent/
OtherEmployer chỉ là nhãn chọn tài khoản kiểm; SQL vẫn đúng bốn vai trò.

## Bảo toàn dữ liệu và giới hạn

Main giữ hash cả41 bảng, **40 bảng nghiệp vụ/369 cột/22 trigger/1 sequence**
và sysdiagrams;318 phân công thực tập#5,3 thiếu GPA chưa phân công, khóa
luận#2 Draft, điểm/học vụ lịch sử giữ nguyên. Đợt216 giữ toàn bộ dữ liệu
trước07, trong đó7 phân bổ mới+1 có trước. Không sửa GPA hoặc kết quả để
tạo ca kiểm. Không migration/DDL, đổi mapping/verifier, reset hoặc tạo DB.

Tổng hợp giữ hash mọi bản ghi trước07, ngoại trừ đúng cập nhật CV mặc định
của Student705 qua UI đã được khoanh phạm vi. Mọi cột khác của Student705
và mọi Student khác vẫn được đối chiếu; không nới schema verifier. CV các
đơn cũ giữ key/bản gốc. Hồ sơ/tin/đợt kiểm mới được ghi qua service hợp lệ.
58 hash tệp event/keys/binding05 có trước07 và48 tệp workflow/keys03 được
đối chiếu khớp. Không chép dữ liệu tổng hợp sang main, không bật03/05/06.

Các giới hạn giữ nguyên: không tuyển việc làm ngoài đợt, không mở vai trò
Recruiter, không cấp quyền Admin nhận thay Employer, không mở quy trình sửa
hồ sơ/đăng lại sau rút trái quy định. Không làm mới CV/đơn của người dùng
để trình diễn. Chấm điểm, trọng số, GPA tốt nghiệp và FIXLAB-08 ngoài phạm vi.

## Mở website và nghiệm thu

Từ Git root, chạy:

```powershell
Set-Location F:\DO_AN_TOT_NGHIEP\source\DoAnTotNghiep
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/start-fixlab07-trial.ps1
```

Script kiểm hash source/binary, RAM trống≥1.8 GiB, C/F mỗi ổ≥21 GiB và hai
cổng trống; không thay phiên người dùng. 5127 chỉ ghi tuyển dụng thuộc đợt217
và CV của Student705 theo whitelist.5107 chỉ đọc main, workflow mới tắt.
Không mở chồng host05/06/07. TimeProvider riêng giữ thời điểm hợp lệ của
fixture, không đổi đồng hồ máy hoặc lịch SQL. Ứng dụng vận hành dùng giờ thật.

Tài khoản sẵn có, được xác minh và không reset, tại:
`F:\DO_AN_TOT_NGHIEP\.qa\fixlab07\logins.json` (ACL riêng ngoài Git).

1. **Admin** → menu **Quản lý tuyển dụng**, chọn đợt `[TEST FIXLAB-07]`.
   URL: http://localhost:5127/Admin/InternshipRounds/Positions?roundId=217.
   Tìm `Chrome`, xem tin59, thống kê và liên kết hồ sơ; **Tin chờ xét duyệt**
   dùng bộ lọc thật. **Hồ sơ ứng tuyển** cho theo dõi, không có nút nhận thay.
2. **Employer** → http://localhost:5127/Employer/Internships?roundId=217.
   Menu **Hồ sơ ứng tuyển**, chọn vị trí Chrome hoặc URL
   http://localhost:5127/Employer/Internships/Applications?roundId=217&positionId=59.
   Hồ sơ32 đã nhận,33 bị từ chối; tải CV và xem lý do. Thử các bộ lọc và page2
   của tin/hồ sơ native để kiểm danh sách dài. **Sinh viên nhà trường giới thiệu**
   tiếp tục đến màn hình riêng, không trộn với ứng viên chủ động.
3. **Student** → http://localhost:5127/Student/Internships?roundId=217 và menu
   **Hồ sơ ứng tuyển của tôi**: xem kết quả đã nhận và **Xem kết quả tiếp nhận
   và thực hiện thực tập**. Tài khoản nhãn `RejectedStudent` thấy lý do từ
   chối. Người đã nhận không nộp thêm cùng đợt; đây là guard nghiệp vụ.
4. Nếu muốn nghiệm thu thêm lượt ghi: Employer **Đăng tin thực tập** trong
   đợt217, Admin duyệt, dùng Student chưa có bố trí (ví dụ RejectedStudent)
   nộp CV PDF hợp lệ. Có thể dùng `cv-sample.pdf` trong artifacts07. Không
   xóa hoặc reset tin59/hồ sơ32/33, không sửa kết quả216 để lặp màn trình diễn.
5. Kết thúc dùng `scripts/stop-fixlab07-trial.ps1`; đối chiếu PID, command
   line và cả hai cổng, chỉ dừng đúng phiên tác vụ. Khi website tắt, mở script
   trước khi truy cập các URL trên.

Sau kiểm thử, host tác vụ đã được dừng theo AGENTS; không giữ tiến trình nền
khi chưa được yêu cầu riêng. Lệnh mở lại vẫn giữ toàn bộ guard tài nguyên.

## Triển khai và file mã nguồn

Đây là phần hoàn thiện luồng tuyển dụng đã có, không thêm cơ chế chỉ chạy
với fixture. Bộ lọc và quyền đọc từ SQL thật; chỉ host/công cụ kiểm chứa
whitelist217. Khi chủ dự án cập nhật website chính: dùng binary đã build,
giữ cấu hình SQL/Stage3, Internship FileDirectory, tệp CV/báo cáo và key ring
hiện tại. Không sao chép cấu hình/kho05/03 tổng hợp lên main. Không có DDL
hoặc migration cần chạy. Lượt này không tự triển khai hoặc ghi thử main.

Các nhóm file đổi:

- `Features/Internship/Services/InternshipRecruitmentService.cs`, partial
  `.Lists.cs`: lọc/thống kê/phân trang, ngành, công ty, phiên bản, CV, bảo toàn
  hồ sơ khác và liên kết GVHD khi nhận. `InternshipSupport.cs`: refresh nguồn
  học vụ. `InternshipAllocationService.Workflow.cs`: bộ lọc Accepted bao gồm
  kết quả Application, giữ điều kiện School cũ.
- `InternshipViewModels.cs`; controller Student/EmployerInternships và Admin
  InternshipRounds: chuyển đầy đủ bộ lọc, validation form HTTP.
- Razor Positions/Position/PositionForm/Applications/ApplicationForm/_Nav,
  `_RecruitmentPager`; sidebar chỉ chỉnh mục thực tập liên quan.
- `wwwroot/css/recruitment.css`, `wwwroot/js/recruitment.js`: navy/mint,
  thông tin trạng thái, xác nhận thao tác và chống nhấn lặp.
- `RecruitmentChecks.cs`, `RecruitmentHost.cs`, `RecruitmentReviewChecks.cs`,
  `fixlab07-browser.cjs`, flagsProgram, scripts start/stop có bảo vệ SQL/host.
- Hai README, hai AGENTS, business-rules, kế hoạch, phạm vi kiểm và bàn giao.

Không thêm dependency, entity/mapping/schema hoặc kho nghiệp vụ. Không tự
stage, commit hoặc push; chưa tự đánh dấu nghiệm thu chính thức.
