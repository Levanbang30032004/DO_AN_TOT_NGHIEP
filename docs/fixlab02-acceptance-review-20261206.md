# Đối chiếu nghiệm thu FIXLAB-02 — cập nhật 07/12/2026

**Đã nghiệm thu chính thức:** chủ dự án xác nhận FIXLAB-02 R2 tại commit
`0e3c2625d6662670e5d71ff8aacc5e0d4c612f1c`. Các ghi chú chờ nghiệm thu bên
dưới là lịch sử trước xác nhận. Tiếp tục FIXLAB-03 theo phạm vi mới.

## Kết quả desktop R2 đã được chủ dự án nghiệm thu

Production khớp commit `973d329d19b7b9f81ace8bcab0d70d5f6cbdadf5`; không sửa
hoặc kiểm lại allocator GPA-01. Chỉ kiểm desktop/laptop 1440/1366/1024 px,
không kiểm riêng mobile, giữ responsive đã có. FIXLAB-03 chưa tiếp tục.

**Đã đạt kỹ thuật:** Chrome end-to-end 37/37, kiểm worksheet tải qua giao
diện 8/8; build công cụ 0 lỗi/0 cảnh báo. Đã được chủ dự án nghiệm thu tại commit nêu trên.

- Excel thực tế: không lọc103, mã chính xác1, chưa phân công3, theo GV9,
  kết hợp1, rỗng0, xuất từ trang2 vẫn103, điều kiện xung đột0. Đã mở worksheet
  bằng ClosedXML, kiểm dòng dữ liệu, GPA số/trống và scope thống kê toàn đợt.
  Tái sử dụng một tệp đã tải thành công khi production không đổi; tải bảy
  tệp còn lại qua link View → Controller → Service. Không chạy lại 8 ca service đã đạt.
- Biểu đồ số lượng/GPA lấy dữ liệu SQL thật; quota, tải, chỗ còn và khoảng
  chênh GPA có hiển thị. Roster có tìm tên, lọc trạng thái, trang5 dòng;
  Review trang20 dòng, lọc GPA thiếu/trạng thái/GV, tìm tên, kết hợp điều
  kiện và trạng thái rỗng. Không tràn toàn trang ở ba kích thước desktop.
- Luồng thật: tạo preview có99 SV đủ điều chuyển +3 bị chặn, giữ1 phân công
  có sẵn. Đổi chéo SV ở trang1 và trang2; lọc/tìm vẫn giữ hai lựa chọn. Khi
  chưa lưu, nút và submit xác nhận đều bị chặn. POST thực tế gửi đủ99 dòng,
  không chỉ hai dòng đang lọc; Controller/Service lưu thành công và giữ đúng
  cả hai GV. Hủy hộp thoại không ghi; xác nhận thật lưu đủ100 phân công.
- SQL sau lưu: đợt tổng hợp **#211**,103 đăng ký/100 phân công/3 thiếu GPA;
  **3 Manual** (1 cố định +2 đổi chéo), **97 Auto**. Đối chiếu trực tiếp hai
  StudentId/LecturerId sau lưu trùng lựa chọn trên Chrome. Không lỗi JS/CSS/
  tài nguyên tĩnh trong lượt đạt. Khoảng chênh trung bình trên dữ liệu SQL
  này hiển thị0,17; không nhầm với mẫu allocator thuần0,141414 đã kiểm trước.

Phạm vi ghi đã được chủ dự án trả lời rõ **“Cho phép ghi đúng phạm vi tổng
hợp nêu trên”**: thêm một đợt `[TEST FIXLAB-02 R2 DESKTOP] 100 SV / 12 GV`
trong DB tổng hợp dùng chung, tái sử dụng103 hồ sơ/12 GV, quota10. Không tạo
tài khoản, database hoặc schema; không sửa GPA, reset/xóa phân công cũ.
Đối chiếu hash toàn bộ bản ghi có trước trong40 bảng shared đạt. Main dùng
SELECT-only trước/sau: cả41 bảng giữ hash,40 bảng nghiệp vụ +sysdiagrams,
**318 =158 School +160 Auto**, ba GPA thiếu chưa phân công, khóa luận#2 Draft.

Tự động xét duyệt ban đầu chặn bước ghi do yêu cầu cũ; đã chờ xác nhận cụ
thể của chủ dự án rồi mới thực hiện, không chạy vòng qua chặn. Lượt Chrome
chỉ đọc đầu bị về đăng nhập khi tải tệp thứ hai; giữ ảnh/log lỗi, không
ghi toàn lượt đó là đạt. Công cụ sau đó khởi tạo host main khi cần để giảm
bộ nhớ, giữ nguyên kiểm phiên/phân quyền và SQL SELECT-only. Lượt cuối dùng
một host kiểm tổng hợp, đăng nhập thật, thao tác thật và lưu SQL thật; không
dùng Simulation/InspectPayload hoặc HTML replay để thay kiểm end-to-end.

URL nghiệm thu:

1. Main: http://localhost:5107/Admin/Supervision?module=Internship&roundId=5
2. Kiểm Excel/roster fixture cũ: http://localhost:5127/Admin/Supervision?module=Internship&roundId=209
3. Kết quả vừa lưu thật: http://localhost:5127/Admin/Supervision?module=Internship&roundId=211

Đăng nhập Admin main bằng tài khoản của chủ dự án; tài khoản tổng hợp có sẵn
trong tệp riêng ngoài Git `F:\DO_AN_TOT_NGHIEP\.qa\fixlab02-acceptance-20261206\shared-login.txt`.
Chọn GV ở biểu đồ, mở roster, thử tìm/lọc/phân trang và tải Excel. #211 đã
chốt100 người nên Auto chỉ còn ba GPA thiếu; không xóa phân công hoặc sửa
GPA để chạy lại. Dùng ảnh và biên nhận lưu thật dưới đây để đối chiếu bước
điều chuyển/chốt. Các trang mẫu không còn được đăng ký trên host nghiệm thu.
Hai URL chủ dự án dùng là phiên chỉ đọc để bảo toàn dữ liệu; chức năng lưu
đã được kiểm riêng qua đường chạy SQL tổng hợp được phê duyệt.

Bằng chứng ở Git root:

- `.qa/test-results/fixlab02-desktop-20261207/chrome.json`:37/37;
  `saved-sql-result.json`, `moved-students.json`, `fixture.json`,
  `host-stopped.json`:SQL và kiểm dừng host tạm PID4612, exit0.
- Ảnh thật: `cross-page-edits.png`, `saved-review.png`,
  `official-result-desktop.png`, `count-chart-preview.png`, `gpa-chart-preview.png`
  trong thư mục desktop trên. Đã xem ảnh điều chuyển và kết quả chính thức.
- `.qa/test-results/fixlab02-refinement-20261206/excel-browser-worksheets.json`:
  tám worksheet đạt; `browser-export-*.xlsx` là tệp thật, `main-after-receipt.json`
  là kiểm bảo toàn main; ảnh count/GPA/roster desktop trong cùng thư mục.

Tài nguyên: đầu lượt RAM1,48 GiB, đã dừng/chờ khi dưới guard; chủ dự án giải
phóng RAM, trước ca E2E đạt2,33 GiB. Không đóng ứng dụng người dùng, chỉnh
SQL Server hoặc giảm guard. C đầu103,73 GiB/F44,16 GiB; tài nguyên cuối ghi
tại `resources-after.json`. Dùng artifacts chung, không restore/output lớn mới.
Host tạm phục vụ E2E đã dừng sau đối chiếu PID/command line/cổng. Host nghiệm
thu5107/5127 được mở lại khi đủ tài nguyên và giữ theo yêu cầu trực tiếp nghiệm thu;
manifest tại thư mục refinement. Không stage/commit/push.

Kiểm bàn giao cuối: host PID16868 khớp command line và cả hai cổng; đăng nhập
thật, xem209/211 và tải Excel chính xác1 dòng đều đạt; endpoint Simulation404.
C/F bàn giao103,62/44,15 GiB, RAM2,03 GiB. Xem `handover-smoke.json`,
`handover-verdict.json`, `resources-handover.json` trong thư mục desktop.

## Ghi nhận ngày 06/12 trước lượt kiểm desktop — lịch sử

Các trạng thái chờ RAM/chưa kiểm ở phần dưới là lịch sử; kết quả mới nhất
là mục ngày07/12 bên trên. Không lấy số kiểm cũ cộng vào37 kiểm desktop mới.

## Bản hoàn thiện R2 từ HEAD 455ba50

**Chờ chủ dự án nghiệm thu chính thức; FIXLAB-03 tiếp tục tạm dừng.**
Chủ dự án thống nhất giữ **thuật toán tham lam GPA-01**, không bắt buộc zíc
zắc. Xem [đặc tả phương pháp thực tế](fixlab02-gpa01.md). Xác nhận phương
pháp không thay thế nghiệm thu chức năng. Không thay đổi file allocator.

Đã sửa mã Excel để truyền module/roundId/lecturerId/search/filter từ View
đến Controller và Service, dùng chung `ReadListAsync` với danh sách. Xuất
toàn bộ kết quả trước phân trang; không lặp dựng lại snapshot qua từng trang.
Sheet `TaiVaGPA_ToanDot` giữ toàn đợt và ghi rõ phạm vi, kèm điều kiện của
sheet `PhanCong`. Ô GPA giữ kiểu số hoặc trống.

Đã thêm hai biểu đồ riêng số lượng/GPA lấy từ Balance thực tế, vạch quota,
số lượng, chỗ còn và chênh trung bình. Review có tìm mã/tên, lọc GV/trạng
thái/khoảng GPA, 20 dòng/trang; roster từng GV có tìm/lọc, 5 dòng/trang, thu/
mở và bộ chọn GV. Tổng/đang lọc/đang hiển thị/trang được ghi riêng. Bộ lọc
client chỉ ẩn dòng, giữ input/option trong form; không disable hoặc xóa dữ
liệu trang khác. Guard xác nhận chặn cả nút và submit khi có lựa chọn/lý do
chưa lưu. Đây là hoàn thiện UI hiện có, không mở nghiệp vụ FIXLAB-03 mới.

Mobile giữ số SV cạnh thanh GPA và trên biểu đồ số lượng; tăng cỡ chữ phụ,
vùng chạm và bố cục bộ lọc. Nhãn quota NULL là **Chưa cấu hình định mức**.
Màu navy/mint được giữ.

Build có phạm vi đã đạt 0 lỗi/0 cảnh báo; allocator 13/13. Kiểm worksheet ở
service 8/8: tất cả103, chính xác1, chưa phân công3, theo GV9, kết hợp1,
không kết quả0, từ trang2 vẫn103, xung đột0. Đối chiếu trước/sau kiểm service
trên main41 bảng/shared40 bảng giữ nguyên hash: 318 phân công #5 (158 School
+160 Auto), ba thiếu GPA chưa phân công, khóa luận #2 Draft; fixture #209
vẫn103/100. Không có thao tác ghi database.
**Kiểm Chrome và tệp tải qua View/Controller đang chờ chạy:** RAM đo lần
cuối 1,47 GiB, dưới guard1,8 GiB để mở hai host. Đã đề nghị chủ dự án giải
phóng RAM; không tự đóng ứng dụng hoặc giảm guard. Chưa có ảnh R2 và chưa
ghi các kiểm UI là đạt. Khi chạy Chrome xong sẽ đối chiếu bảo toàn một lần nữa.

Bằng chứng R2 tại Git root `.qa/test-results/fixlab02-refinement-20261206`.
Host cũ PID26928 đã đối chiếu PID/command line/cổng và dừng đúng phiên trước
build; không thay thế phiên người dùng. Hiện 5107/5127 chưa mở lại. Host mới chỉ khởi động khi đủ RAM
và đúng hash nguồn/binary trong `build-receipt.json`, giữ SELECT-only và
gateway chặn ghi. Không tạo DB/reset/seed/sửa GPA/xóa phân công/đổi schema.

C/F trước build95,95/44,16 GiB, lần đo cuối vẫn95,95/44,16 GiB; artifacts
chung, không restore hoặc tạo output lớn mới. Script Chrome mới tại
`tests/Gv03.Checks/fixlab02-refinement-browser.cjs` đã kiểm cú pháp, chưa chạy.
Nó sẽ tải tám tệp theo bộ lọc, kiểm viewport1440/768/390/320 và gửi FormData
của mẫu100 vào endpoint kiểm DTO trong bộ nhớ để xác minh MVC nhận đủ các
trang ẩn. Endpoint này chỉ có trong host tổng hợp và không truy cập database.

## Lượt đối chiếu trước R2 — bằng chứng lịch sử

Phần dưới mô tả bản trước sửa và kết quả đã bàn giao, không phải kết quả R2.
Các phát hiện Excel/UX là căn cứ cho yêu cầu sửa hiện tại. Chi tiết zíc zắc
đã được chủ dự án quyết định không bắt buộc; không còn là điều kiện chưa đạt.

**Trạng thái: chờ chủ dự án trực tiếp kiểm tra và xác nhận. Chưa nghiệm thu chính thức.**
FIXLAB-03 tạm dừng theo yêu cầu mới nhất; không phát triển thêm hoặc chọn cách
lưu phản hồi bền vững trong lượt này.

## Bản được đối chiếu và phạm vi kiểm tra

Mã chức năng được đối chiếu là commit `8e6377711ca32bd5dc1388da71ea7cd1c4b60047`.
Trong khi làm việc, HEAD chuyển sang `01e8a644e9b58555ff030b3cba8ee520849e16b7`,
chỉ thêm/sửa sáu tệp công cụ nghiệm thu. So sánh `Areas`, `Features`, `wwwroot`,
`Data`, `Models`, `Program.cs`, `DoAnTotNghiep.csproj` với `8e63777` không có
khác biệt. Không reset hoặc thay thế commit mới. Agent không stage/commit/push.

Lượt này chỉ bổ sung công cụ chạy/đối chiếu chỉ đọc và tài liệu. Không sửa mã
chức năng FIXLAB-02 để che khác biệt khi nghiệm thu. Không ghi database main
hoặc database tổng hợp, không tạo database, DDL, migration, seed hoặc reset.

Tận dụng kết quả cũ tại `.qa/test-results/fixlab02`: thuật toán 13/13, SQL
10/10, Chrome 29/29, fixture #209 đã có 100 phân công. Bảy tệp production
trong biên nhận hash FIXLAB-03 vẫn khớp; allocator cũng không thay đổi.
Không chạy lại bộ hồi quy toàn hệ thống hoặc các ca SQL/Chrome có ghi.
Kết quả mới 13/13 và 37/37 dưới đây được báo riêng, không cộng thành một bộ
hồi quy đầy đủ hay coi là xác nhận nghiệm thu của chủ dự án.

## Website đang mở để nghiệm thu

Hai địa chỉ loopback dùng chung tiến trình nhiệm vụ PID `26928`:

| Mục đích | URL |
| --- | --- |
| Hồ sơ thật: thực tập #5 | http://localhost:5107/Admin/Supervision?module=Internship&roundId=5 |
| Hồ sơ tổng hợp #209 đã lưu từ lần kiểm trước | http://localhost:5127/Admin/Supervision?module=Internship&roundId=209 |
| Tính mẫu 100 SV/12 GV trong bộ nhớ | http://localhost:5127/Acceptance/Fixlab02/Simulation?scenario=100 |
| Quota khác nhau, thiếu chỗ | http://localhost:5127/Acceptance/Fixlab02/Simulation?scenario=capacity |
| GPA thiếu/ngoài khoảng, chưa đủ học vụ | http://localhost:5127/Acceptance/Fixlab02/Simulation?scenario=missing |
| Phân công cũ cố định | http://localhost:5127/Acceptance/Fixlab02/Simulation?scenario=existing |
| Khớp chuyên môn | http://localhost:5127/Acceptance/Fixlab02/Simulation?scenario=expertise |

Đây là phiên **nghiệm thu chỉ đọc**, không phải cấu hình vận hành thông thường.
Gateway chặn thao tác lưu quota, chốt, điều chuyển và các thao tác ghi khác
bằng HTTP 409; EF còn có interceptor SELECT-only. Đăng nhập, xem trước trong
cache, xem danh sách và tải Excel được phép. Không thay đồng hồ hoặc gia hạn
lịch. Nhắc việc nền bị tắt. Website tổng hợp tách cookie và dùng khóa bảo vệ
tạm trong bộ nhớ; không chép dữ liệu/tệp/keys main sang môi trường tổng hợp.

Main dùng tài khoản Admin hiện có của chủ dự án. Tài khoản tổng hợp **đã tồn
tại**, không tạo/reset mật khẩu; thông tin bàn giao riêng ngoài Git tại:
`F:\DO_AN_TOT_NGHIEP\.qa\fixlab02-acceptance-20261206\shared-login.txt`.
Không đưa mật khẩu hoặc dữ liệu cá nhân main vào báo cáo/ảnh.

Trang mẫu gọi trực tiếp `SupervisionBalancer` thật và render Razor `Review`
đã biên dịch của ứng dụng. Banner ghi rõ **MẪU TỔNG HỢP TRONG BỘ NHỚ — KHÔNG
PHẢI PHÂN CÔNG DATABASE**; không tạo token cache để chốt, không có form chốt,
không tạo CourseEnrollments. Excel mẫu mang nhãn riêng, không thay thế tệp
xuất chính thức. Đây là công cụ kiểm thử, chỉ đăng ký trong host tổng hợp.

Giữ host để chủ dự án trực tiếp nghiệm thu theo yêu cầu rõ trong phiên này;
không mở lại demo 5117. Manifest: `.qa/test-results/fixlab02-acceptance-20261206/host-manifest.json`.
Khi chủ dự án muốn trả cổng để tự chạy ứng dụng, từ Git root dùng
`powershell -NoProfile -File .\scripts\stop-fixlab02-acceptance.ps1`.
Script đối chiếu PID, command line và quyền sở hữu cổng trước khi gửi tín
hiệu dừng; không cưỡng chế dừng ứng dụng khác. Khởi động lại bằng
`scripts/start-fixlab02-acceptance-readonly.ps1` sau khi cổng trống và qua
guard. Script chấp nhận commit hậu duệ chỉ khi production vẫn khớp `8e63777`.

## Hướng dẫn thao tác

1. Mở URL main #5, đăng nhập Admin của anh. Kiểm tra 321 đăng ký, 318 phân
   công chính thức và ba chờ phân công; xem biểu đồ GPA, tải, quota/chỗ còn.
2. Nhấn tên GV trên biểu đồ để tới thẻ tương ứng. Mở **Xem … sinh viên** để
   đối chiếu mã, lớp, GPA và danh sách giữ nguyên. Thử tìm mã SV, lọc trạng
   thái/GV và phân trang. Thống kê/biểu đồ vẫn tính toàn đợt.
3. Có thể nhập căn cứ/lý do vào **Phân công tự động · xem trước**. Main không
   còn sinh viên đủ điều kiện chưa có GV: kết quả đúng là giữ 318, không có
   bổ sung hợp lệ và ba GPA thiếu bị chặn. Không xóa phân công hoặc sửa GPA.
4. Mở URL tổng hợp #209, đăng nhập bằng tệp bàn giao riêng. Có 103 đăng ký,
   100 phân công giữ nguyên và ba thiếu GPA. Đây là fixture có sẵn, không
   phải kết quả mới được ghi trong lượt nghiệm thu này.
5. Mở URL **Simulation?scenario=100**. Xem 100 bổ sung dự kiến, 12 GV,
   20 chỗ còn lại; bốn GV nhận 9, tám GV nhận 8. Cuộn tới biểu đồ/thẻ GV,
   mở roster để xem GPA và lý do cho từng lựa chọn. Tải lại trang cho cùng
   dữ liệu để đối chiếu kết quả; token hiển thị trong mẫu không dùng để ghi.
6. Chọn các nút **Khác quota / thiếu chỗ**, **GPA thiếu**, **Giữ phân công
   cũ**, **Chuyên môn**. Các số đếm mong đợi có trong bảng kiểm bên dưới.
7. Thử **Xuất danh sách đang chọn** trên trang #209: tệp có GPA và sheet
   thống kê toàn đợt, nhưng đang có lỗi bỏ qua search/trạng thái mô tả dưới
   đây. **Xuất Excel mẫu tổng hợp** ở trang Simulation là tệp riêng trong
   bộ nhớ; không dùng tệp đó để kết luận lỗi xuất chính thức đã được sửa.
8. Kiểm tra trên Chrome desktop và chế độ điện thoại 390/320 px; menu thu
   gọn, các bảng có vùng cuộn riêng. Trên điện thoại, cuộn qua biểu đồ xuống
   thẻ GV để xem đầy đủ số lượng/định mức. Không thử lưu/chốt: phiên này chặn
   ghi đúng theo yêu cầu bảo toàn database.

## Thuật toán thực tế GPA-01

Nguồn triển khai: [SupervisionBalancer](../Areas/Admin/Services/SupervisionBalancer.cs),
[SupervisionService](../Areas/Admin/Services/SupervisionService.cs),
[view model](../Areas/Admin/ViewModels/SupervisionModels.cs),
[Index](../Areas/Admin/Views/Supervision/Index.cshtml),
[Review](../Areas/Admin/Views/Supervision/Review.cshtml),
[_Balance](../Areas/Admin/Views/Supervision/_Balance.cshtml).

### Đầu vào và ràng buộc

Service chỉ lấy CourseEnrollments `Enrolled` thuộc học phần/đợt được chọn,
kiểm điều kiện qua `CourseEnrollmentEligibility`, đúng khoa/phạm vi chương
trình và GPA 2.0–4.0; không thêm điều kiện nợ môn/tín chỉ tích lũy. Nguồn PDF
chưa chốt được giữ lại để xác nhận trước, không tự chuyển sang nguồn Auto.
GV phải đang hoạt động, đúng vai trò/khoa, có `RoundLecturerQuotas.StudentLimit`
của đúng đợt và còn chỗ. Quota NULL hoặc 0 không cấp thêm chỗ.

Phân công chính thức là cố định. Auto ép `ReplaceExisting=false`, tính cả
tải cũ, không phân công lại kể cả GPA lịch sử hiện thiếu/không hợp lệ. GPA
thiếu chiếm tải nhưng không tham gia tính trung bình như một điểm 0.

### Thứ tự chọn có thể tái lập

1. Sắp sinh viên theo GPA giảm dần, mã sinh viên `Ordinal`, rồi ID.
2. Với mỗi sinh viên chưa có GV, loại người không đủ điều kiện; ghi lý do
   thiếu GPA/học vụ. Nếu không còn GV có chỉ tiêu, để chưa phân công và báo
   nguyên nhân, không nới quota.
3. Trong số GV còn chỗ, chỉ xét **tải tuyệt đối thấp nhất**. Tải là tổng số
   SV cũ và mới của đợt; không chia theo tỷ lệ phần trăm quota.
4. Trong cùng mức tải, ưu tiên nhiều từ khóa kỹ năng/chuyên môn trùng hơn.
   Tách từ bằng ký tự ngoài chữ/số/`+ # .`, đổi hoa invariant, bỏ từ dài dưới
   hai ký tự và đếm giao tập từ. Đây là đối sánh từ khóa; không hiểu đồng nghĩa,
   không phải điều kiện chuyên môn bắt buộc, không suy diễn năng lực khi thiếu dữ liệu.
5. Nếu điểm chuyên môn bằng nhau, chọn GV làm tăng ít nhất độ phân tán GPA
   quanh trung bình mục tiêu. Sau đó hòa thì theo mã GV `Ordinal`, rồi ID.
6. Tăng tải/tổng GPA/số GPA hợp lệ của GV vừa chọn rồi xét sinh viên tiếp theo.
   Mỗi quyết định trả lời giải thích chứa GPA-01, tải trước khi nhận, kết quả
   khớp chuyên môn và quy tắc hòa; không dùng ngẫu nhiên.

Gọi `μ` là trung bình các GPA hợp lệ trong đầu vào: các phân công cũ và các
sinh viên chưa phân công đủ điều kiện. Khi thiếu chỉ tiêu, mục tiêu này vẫn
tính cả sinh viên hợp lệ cuối cùng không được xếp chỗ. Với GV `j`, `S_j` là
tổng GPA đã biết, `n_j` là số GPA hợp lệ (khác tổng tải nếu có GPA thiếu).

```text
D_j = (S_j − μ × n_j)² / n_j       nếu n_j > 0; D_j = 0 nếu n_j = 0
Δ_j = (S_j + g − μ × (n_j + 1))² / (n_j + 1) − D_j
```

Trong nhóm đã hòa về tải và chuyên môn, chọn `Δ_j` nhỏ nhất. Tổng `D_j`
tương đương tổng bình phương độ lệch trung bình GV có trọng số `n_j`.
Tính bằng `decimal`; chỉ định dạng hai chữ số trên giao diện, không làm
tròn GPA trung gian hoặc đổi GPA thiếu thành 0. Thứ tự mã/ID cố định giúp
kết quả và lời giải thích giữ nguyên khi đảo thứ tự danh sách đầu vào.

**Khác với mô tả đề xuất trong tài liệu gốc:** code không chạy các lượt thuận/
nghịch kiểu zíc zắc. Đây là tham lam theo thứ tự tải → chuyên môn → mức tăng
độ phân tán GPA → mã/ID. Cân bằng số lượng là ưu tiên trước GPA; không phải
tối ưu toàn cục. Chuyên môn/tải cũ/quota khác nhau có thể làm chênh lệch GPA
lớn hơn mẫu. Không có cam kết một ngưỡng chênh GPA cho mọi dữ liệu. Nếu yêu
cầu bắt buộc đúng cơ chế zíc zắc, bản `8e63777` không có cơ chế đó. Chủ dự
án sau đó xác nhận giữ GPA-01, không yêu cầu thay đổi sang zíc zắc.

### Mẫu 100 sinh viên, 12 giảng viên

Mẫu kiểm độc lập dùng GPA `2 + 2 × (i − 1) / 99`, `i=1..100`; 12 GV mỗi
người quota 10, chưa có tải cũ và không có từ khóa chuyên môn. Đây là dữ liệu
minh họa có nhãn, không thay GPA hồ sơ thật hoặc khẳng định là danh sách của thầy.

| GV mẫu | Số SV | GPA trung bình hiển thị |
| --- | ---: | ---: |
| 01 | 9 | 3,03 |
| 02 | 9 | 3,01 |
| 03 | 9 | 2,99 |
| 04 | 9 | 2,97 |
| 05 | 8 | 3,07 |
| 06 | 8 | 3,05 |
| 07 | 8 | 3,03 |
| 08 | 8 | 3,01 |
| 09 | 8 | 2,99 |
| 10 | 8 | 2,97 |
| 11 | 8 | 2,95 |
| 12 | 8 | 2,93 |

Tổng 100, còn 20/120 chỗ; chênh tải 1 SV. Chênh GPA trung bình chưa làm tròn
là `0.1414141414141414141414141416`, giao diện `0,14`. Assertion ≤0,15 chỉ là
tiêu chí của mẫu kiểm này, không phải quy định trường hoặc bảo đảm chung.

## Đối chiếu yêu cầu và kết quả

| Yêu cầu | Đánh giá | Căn cứ |
| --- | --- | --- |
| Tận dụng service, CourseEnrollments, RoundLecturerQuotas | Đạt qua source/đối chiếu | Không thêm bảng/cột/kho nghiệp vụ |
| Cân bằng số lượng, GPA, chuyên môn, định mức | Đạt trong các mẫu đã kiểm, có giới hạn | Thứ tự ưu tiên/công thức phía trên; không tối ưu toàn cục |
| Lượt thuận/nghịch zíc zắc trong đề xuất gốc | Không bắt buộc theo quyết định mới | Chủ dự án đã thống nhất giữ tham lam GPA-01; không coi là thiếu sót nghiệm thu |
| Tái lập và giải thích | Đạt kiểm thuật toán | Đảo đầu vào vẫn cùng quyết định/lời giải thích; không random |
| 100 SV/12 GV | Đạt | 4×9 + 8×8; chênh trung bình 0,141414… |
| Quota 2/5/7/NULL/0, 20 SV | Đạt | 14 xếp chỗ, 6 chưa xếp, không vượt quota |
| GPA NULL/1,99/4,01 và chưa đủ học vụ | Đạt | Chỉ GPA 2,0 đủ điều kiện được xếp; 4 trường hợp bị chặn |
| Hai phân công cũ, một GPA thiếu | Đạt | Giữ hai, thêm tám, tải cuối 5/5 |
| Java/Python cùng mức tải | Đạt trong mẫu từ khóa | Cả hai được ghép đúng chuyên môn |
| Biểu đồ GPA, thẻ số lượng/quota/chỗ còn/min/max/khoảng/roster | Đạt kiểm hiển thị | Ảnh thật, Chrome 37 kiểm; khoảng GPA có nhãn minh họa |
| Biểu đồ so sánh số lượng | Một phần | Desktop có số SV cạnh thanh GPA, thẻ có thanh tải; chưa có biểu đồ số lượng riêng. Mobile ẩn số SV cạnh thanh GPA, vẫn xem được trong thẻ |
| Tìm kiếm, lọc GV/trạng thái, phân trang danh sách chính | Đạt kiểm hiện tại | Mã SV đúng 1 dòng; chưa phân công 3; trang 20 dòng; thống kê toàn đợt không đổi |
| Preview phân biệt kết quả chính thức | Đạt | Nhãn dự kiến, số giữ nguyên, lý do chặn, chưa cấp quyền phân công |
| Chốt có xác nhận, guard quyền/stale/hết hạn | Tận dụng bằng chứng đã có, source không đổi | SQL 10/10 và Chrome 29/29 cũ; lượt mới không chốt vì cấm ghi DB |
| Excel tải được, GPA, thống kê toàn đợt | Đạt cấu trúc, chưa đạt lọc search/trạng thái | Tải thật hai tệp; 103 dòng thay vì 1 hoặc 3 |
| Desktop/mobile, navy/mint, bố cục không tràn trang | Đạt kiểm kích thước, còn cải thiện UX | 1440/768/390/320 px; ảnh thật, không lỗi JS/tài nguyên |
| Tìm/lọc/phân trang danh sách lớn trong Review/roster | Cần cải thiện | Bảng preview 100 dòng và roster cuộn dài; chưa có công cụ riêng như bảng Index |
| Gửi phương án/phản hồi bền vững | Dừng riêng, không thuộc phạm vi nghiệm thu 02 hiện tại | Chưa dùng AuditLogs/Notifications/PDF làm kho; FIXLAB-03 tạm dừng |
| Bảo toàn dữ liệu/schema | Đạt đối chiếu trước/sau | Hash main 41 bảng và shared 40 bảng giữ nguyên; verifier đạt |
| Nghiệm thu chính thức | Chưa xác nhận | Chỉ chủ dự án quyết định sau trực tiếp kiểm tra |

### Lỗi Excel cần sửa trước khi coi xuất theo bộ lọc là đạt

`Index.cshtml` tạo link Export chỉ gồm `module`, `roundId`, `lecturerId`.
Controller/`ExportAsync` không nhận `search`/`filter`; service gọi `ListAsync`
với hai giá trị NULL. Vì thế tìm mã chính xác chỉ hiện 1 dòng nhưng xuất 103;
lọc `Unassigned` chỉ hiện 3 dòng nhưng xuất 103. Lọc theo GV có được truyền.

Bằng chứng mới: `export-after-search.xlsx`, `export-after-unassigned.xlsx`,
`excel-review.json`. Đã đọc trực tiếp XML worksheet trong tệp ZIP để đếm dòng
dữ liệu, không chỉ dựa vào kích thước tệp/tên link. Cả hai có 103 dòng.
Đề xuất cải thiện: truyền cùng search/filter qua view/controller/service,
giữ sheet thống kê toàn đợt có nhãn rõ và kiểm lại hai trường hợp 1/3 dòng.
Chưa sửa production trong lượt đối chiếu commit này.

Các cải thiện khác: thay `? chỗ còn` bằng **Chưa cấu hình định mức**; tăng
khả năng đọc chữ phụ trên mobile; có tìm kiếm/phân trang preview/roster và
biểu đồ số lượng rõ hơn. Ảnh cho thấy bố cục navy/mint, thẻ, biểu đồ và nhãn
dự kiến nhất quán; đánh giá đẹp/dễ dùng cuối cùng dành cho chủ dự án.

## Bằng chứng kỹ thuật và ảnh thật

Thư mục mới tại Git root: `.qa/test-results/fixlab02-acceptance-20261206`.

- `algorithm.json`: 13/13; chạy lại đúng allocator cần nghiệm thu, không DB.
- `browser-review.json`: 37/37 kiểm chỉ đọc và các phát hiện Excel báo riêng;
  **không có nghĩa mọi yêu cầu đều đạt**. `browser-errors.json` là `[]`.
- `main-before/after-receipt.json`: 40 bảng nghiệp vụ + sysdiagrams, hash
  trước/sau giữ nguyên; 318 = 158 School + 160 Auto, ba GPA thiếu chưa phân
  công; khóa luận #2 Draft; DatabaseWrites=0.
- `shared-before/after-receipt.json`: 40 bảng giữ nguyên; #209 vẫn 103 đăng
  ký/100 phân công/3 chưa phân công; DatabaseWrites=0.
- `source-hashes.json`, `prior-evidence-source-comparison.json`,
  `acceptance-verdict.json`: bản nguồn, đối chiếu bằng chứng cũ và kết luận còn chờ.
- `shared-desktop.png`, `shared-mobile.png`: trang Admin thật trên fixture sẵn có.
- `shared-gpa-chart.png`, `lecturer-roster.png`: biểu đồ và danh sách GV thực tế.
- `actual-preview-desktop.png`: preview thật giữ 100 phân công, chặn ba GPA thiếu.
- `simulation-desktop.png`, `simulation-mobile.png`, `simulation-gpa-chart.png`,
  `simulation-roster.png`: ảnh Chrome thật của mẫu trong bộ nhớ, không phải mockup.
- `simulation-100.xlsx`: 100 dòng mẫu, có nhãn riêng, không phải tệp xuất chính thức.

Đã xem ảnh desktop/mobile, biểu đồ 12 GV và roster để đối chiếu bố cục thực.
Lượt chụp bổ sung chi tiết mobile bị automatic approval review chặn do hết
hạn mức xét duyệt; thông báo nói rõ đây là lỗi không hoàn thành xét duyệt,
không phải kết luận thao tác không an toàn. Không chạy vòng qua chặn. Các
ảnh desktop/mobile và 37 kiểm hiện có vẫn đủ làm bằng chứng của lượt kiểm
đã hoàn thành. `review-failure.txt` là lỗi quyền truy cập tệp bàn giao lúc
đầu, không phải kết quả cuối; được giữ làm lịch sử.

Lệnh đã chạy tuần tự từ Git root, qua guard:

```powershell
dotnet build tests/Gv03.Checks/Gv03.Checks.csproj --artifacts-path artifacts --no-restore -m:1 -p:UseSharedCompilation=false -v:minimal
dotnet artifacts/bin/Gv03.Checks/debug/Gv03.Checks.dll --fixlab02-acceptance-unit
dotnet artifacts/bin/Gv03.Checks/debug/Gv03.Checks.dll --fixlab02-acceptance-main-read-only before
dotnet artifacts/bin/Gv03.Checks/debug/Gv03.Checks.dll --fixlab02-acceptance-shared-read-only before
powershell -NoProfile -File .\scripts\start-fixlab02-acceptance-readonly.ps1
node tests/Gv03.Checks/fixlab02-acceptance-browser.cjs
dotnet artifacts/bin/Gv03.Checks/debug/Gv03.Checks.dll --fixlab02-acceptance-main-read-only after
dotnet artifacts/bin/Gv03.Checks/debug/Gv03.Checks.dll --fixlab02-acceptance-shared-read-only after
```

Build có phạm vi đạt 0 lỗi/0 cảnh báo; chỉ build công cụ cần cho host nghiệm thu,
không restore/thay dependency. Trước lượt làm việc C/F 97,34/44,16 GiB, RAM
1,31 GiB; đã chờ chủ dự án giải phóng RAM. Trước Chrome 1,95 GiB; sau kiểm
C/F 96,89/44,16 GiB, RAM 1,85 GiB. Giữ reserve mỗi ổ 20 GiB + dự trù 1 GiB,
RAM tối thiểu 1,2 GiB; riêng khởi chạy hai website yêu cầu 1,8 GiB. Không đóng
ứng dụng người dùng hoặc đổi SQL Server. Dùng artifacts chung, giữ log/ảnh/
biên nhận tách khỏi binary; không tạo bộ output lớn mới hoặc dọn dữ liệu.

Không đánh dấu FIXLAB-02 đã nghiệm thu trong README hoặc kế hoạch. Chỉ cập
nhật trạng thái nghiệm thu chính thức sau khi chủ dự án trực tiếp kiểm tra
và xác nhận; FIXLAB-03 tiếp tục tạm dừng.
