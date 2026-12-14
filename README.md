# Đồ án tốt nghiệp — Lê Văn Bằng

## FIXLAB-10C — đã tạo cấu hình Production; phiên chạy hiện dừng

Chủ dự án chạy launcher thành công lúc22:46 ngày13/12: active/approval hash
khớp, đúng publish, chứng chỉ đã trust; Stage3/03/05/06/nhắc hạn bật,
Email Disabled. HTTPS/Login/CSS/JS200, anonymous bốn khu vực về Login.
Phải dùng **https://localhost:5107**, HTTP cùng cổng không được phục vụ.
Lần kiểm22:57 PID23892 không còn, cổng trống, RAM0,86GiB; không tự restart
dưới guard1,8GiB, chưa kết luận nguyên nhân dừng. Khởi động lại bằng
`KHOI_DONG_WEBSITE.ps1` khi đủ RAM và giữ terminal mở. Chưa hoàn tất smoke
đăng nhập bốn vai trò/Excel/tệp hoặc toàn bộ đối chiếu sau triển khai;
không coi receipt cũ là host đang chạy. Xem [trạng thái10C](docs/fixlab10c-deployment-approval.md).

## FIXLAB-10C — đã được phê duyệt, chờ đủ guard để chuyển đổi

Đã sửa bước đầu của lệnh khởi động: nếu chưa có active config/approval,
`start-main-production.ps1` gọi `activate-main-production.ps1` để kiểm đủ
điều kiện và tạo từ phê duyệt thật đã lưu. Không còn yêu cầu chuẩn bị active
thủ công. Guard RAM mới đã kiểm: đo1,27GiB và chặn trước tạo tệp/trust/mở.
Chưa kích hoạt thành công hoặc smoke bốn vai trò; tiếp tục khi đạt1,8GiB.

Chủ dự án đã phê duyệt theo bảng tại0926ff89: Production/RuntimeMain/HTTPS
localhost5107, Stage3/03/05/06, certificate CurrentUser và nhắc hạn; giữ
Email Disabled và host chạy sau bàn giao. Không cần xin lại quyền. Lần kiểm
trước chuyển RAM0,96GiB dưới guard1,8GiB; chưa tạo active config/trust/bật
workflow hoặc mở host. Đĩa/cổng/identity đạt. Lúc22:17 RAM1,07GiB vẫn thiếu;
đối chiếu đầy đủ SQL timeout nên chưa xác nhận checkpoint còn đồng bộ ở
thời điểm chuyển đổi. Giữ chặn, không kích hoạt dựa trên bằng chứng cũ.
Không tự ghi nhận nghiệm thu toàn bộ. Chi tiết/căn cứ tại
[bàn giao10C](docs/fixlab10c-deployment-approval.md).

## FIXLAB-10C — chờ phê duyệt chuyển sang vận hành có điều kiện

Từ811e581, đã chốt một [bảng xác nhận triển khai](docs/fixlab10c-deployment-approval.md).
Đối chiếu22:02 ngày13/12:41 bảng và mọi tệp checkpoint21:39 vẫn khớp,
không cần backup trùng;722 file publish khớp hash. Giữ40/369/22/1 và318
phân công. Production candidate RuntimeMain/keys/HTTPS đã chuẩn bị, chưa
trust hoặc bật03/05/06. RAM gần nhất1,30GiB chưa đủ mở host; SMTP chưa có.
Đề nghị sau duyệt bật03/05/06 và nhắc hạn theo chính sách hiện có, không
gửi bù tin tuyển hoặc thay dữ liệu nghiệp vụ. Điều kiện0 vị trí tham gia
và lịch đợt5 độc lập với kích hoạt. Không tự nghiệm thu toàn bộ hoặc mở11.

Chỉ sau chủ dự án xác nhận bảng mới chuyển host và smoke bốn vai trò thật.
Đã chuẩn bị lệnh một bước `F:\DO_AN_TOT_NGHIEP\KHOI_DONG_WEBSITE.ps1`;
chưa có active config/approval nên không tự mở website. Không stage/commit/push.

## Chuẩn bị kích hoạt main trên laptop — 13/12/2026

Từ811e581, đã chuẩn bị Production **chưa kích hoạt** cho03/05/06. Cấu hình
Development hiện có chỉ bật Stage3; nguyện vọng bị chặn cả do workflow tắt,
chưa tới lịch23:42 ngày13/12 và main không có vị trí tham gia điều phối:
doanh nghiệp None, AllocationEnabled=false.321 học phần/318 GPA và GVHD,
ba thiếu GPA giữ nguyên; phân bổ chỉ sau23:59 ngày15/12.

Refresh đúng publish FIXLAB-10,722 tệp/457,27MiB, inventory riêng tư đạt;
method IL khớp Release đã kiểm, không chạy lại suite. Candidate tắt trong
`F:\DO_AN_TOT_NGHIEP\RuntimeMain`, kho riêng có ACL và hash main khớp,
giữ4 application keys, chuẩn bị key05 riêng và chứng chỉ localhost chưa trust.
Chủ dự án tự dừng5107 để backup: checkpoint cuối
`.qa/main-activation-backup-20261213T143941Z` tại workspace, SQL COPY_ONLY/
CHECKSUM/VERIFYONLY và41 bảng/tệp khớp, bản sao keys giải mã được. Tái dùng
restore thực tế FIXLAB-10, không restore mới hoặc tạoDB.

Chưa tạo active config/phê duyệt/binding main hoặc bật cờ. Công cụ start có
guard approval/identity/backup/RAM và không tự dừng host.5107/5127 hiện đã
dừng; RAM cuối1,13GiB chưa đủ mở website. Giữ40/369/22/1,318 phân công,
schema/lịch/GPA/đối tác/lịch sử và nghiệm thu hiện tại. Cần chủ dự án duyệt
Production/HTTPS/03/05/06 và quyết định đối tác/vị trí tham gia riêng.
Xem [bàn giao có điều kiện, cấu hình, backup và rollback](docs/main-activation-preparation-20261213.md).

## Sửa tuyển dụng và kiểm thông báo trực tiếp — 13/12/2026

SQL main chỉ đọc xác nhận tin #3/#4 chưa hiện vì đợt #5 mở lúc23:42 ngày13/12
(UTC+7), muộn hơn lúc duyệt/kiểm. Tin #2 đã Closed/hết hạn, Student chưa
ứng tuyển nên404 đúng; đã thay lỗi text/plain bằng Razor navy/mint giữ403/404
và không lộ tin ngoài quyền. Thêm giải thích giờ mở cho Student, liên kết
preview/gửi bổ sung cho Admin; resolver kiểm đúng ngành và công ty Suspended,
giữ học vụ/lịch/quota và chống gửi trùng. Không tự gửi bù hoặc sửa lịch main.
Build 0 lỗi/0 cảnh báo; giữ kết quả SQL/HTTP 36 ca và Chrome desktop 9 ca đã
đạt. Đã kiểm thêm Chrome ba vai trò 18/18 và sau restart 7/7: Employer đăng
tin #65/đợt217, Admin nhận trực tiếp rồi duyệt, Employer nhận kết quả,
Student online nhận trong 1,17 giây không tải lại, Student offline thấy khi
đăng nhập. SQL lưu 18 lời mời đúng khoa/ngành, hồ sơ #37 Pending và thông
báo hồ sơ cho Employer; không trùng khi lặp request/restart, chưa giữ chỗ.
Mọi hàng có trước, 214 tệp cũ và main khớp; chỉ thêm một CV tổng hợp hợp lệ.
Main giữ 40/369/22/1, 318 phân công, ba thiếu GPA, khóa luận2 Draft.

Đọc main lúc 20:30 (UTC+7): mỗi tin #3/#4 vẫn 0 thông báo; dự kiến 318 người
cho mỗi tin sau 23:42 nếu dữ liệu không đổi, bao gồm Student #115. CSV đối
tượng nằm ngoài Git tại workspace `.qa/recruitment-audience-20261213`.
**Chưa gửi bù main**; phải được chủ dự án phê duyệt, xem lại preview tại
thời điểm gửi và không đổi lịch để vượt điều kiện.

Phiên 5107 hiện do chủ dự án mở, PID27432 từ 17:40; DLL Debug đã có phương
thức xử lý trang lỗi và resolver mới. Tác vụ không build/restart phiên này,
không ghi main. Host kiểm 5127 đã dừng đúng manifest; mở lại khi cần bằng
`scripts/start-recruitment-realtime.ps1`, dừng bằng
`scripts/stop-recruitment-realtime.ps1` (RAM≥1,8GiB, C/F≥21GiB).
Xem [bàn giao, nguyên nhân, ảnh và cách kiểm ba vai trò](docs/recruitment-availability-fix-20261213.md).

## Giao diện chi tiết vị trí thực tập — 13/12/2026

Đã chỉnh trang Position dùng chung Admin/Employer/Student: tiêu đề navy/mint,
trạng thái duyệt và hết hạn riêng, thẻ số chỗ còn lại/tải dùng chung, nội dung
công việc và doanh nghiệp, điều kiện học vụ mở rộng. Liên kết hồ sơ và quay
lại giữ đúng vị trí/đợt; giữ quyền và điều kiện ứng tuyển/sửa tin hiện có.
Build Release 0 lỗi/0 cảnh báo; Chrome 15/15, desktop1440/1366/1024, không
tràn trang hoặc lỗi JavaScript. Ảnh/kết quả tại
`.qa/test-results/position-ui-20261213`. Chỉ sửa Razor/CSS, không schema hoặc
dữ liệu nghiệp vụ; phiên kiểm chỉ đọc5127 đã dừng. **Đã cập nhật đúng Debug
và mở lại5107 ngày13/12**, sau khi chủ dự án tự dừng bản cũ và giải phóng RAM.
Build Debug0 lỗi/0 cảnh báo; DLL mới chứa mẫu Position, CSS mới trả200,
đường dẫn Position/3 yêu cầu đăng nhập đúng quyền. Số liệu main40/369/22/1,
318 phân công, ba thiếu GPA và khóa luận2 Draft trước/sau khớp. Sau khi mở
kiểm, đã dừng đúng phiên5107 theo yêu cầu chủ dự án tự chạy; giữ Debug mới,
chưa tự nghiệm thu. Biên nhận Debug/host trong
thư mục kiểm trên. **Phải build đúng đầu ra khi có thay đổi:** `dotnet run --no-build`
mặc định nạp `bin/Debug/net10.0`, không nạp bản Release đã kiểm trong artifacts.
Đã phát hiện và thay binary Debug cũ ngày03/12 được dùng khi mở lại trước đó.
Dừng website từ terminal/IDE, chạy `scripts/build-local-debug.ps1`, rồi mới
mở lại profile `http`. Công cụ giữ guard RAM/dung lượng và từ chối build khi
5107 còn tiến trình; không tự đóng phiên người dùng hoặc sửa database.

## Bộ hình báo cáo chương 3 — 12/12/2026

Đã chụp Chrome thật đủ 25 số hình 3.1–3.25, gồm 49 PNG gốc, Word có
chú thích và PDF 52 trang. Gói tại workspace:
`Hinh_bao_cao_do_an_Chuong_3_20261212.zip`; bản giải nén trong
`Ban_giao_hinh_bao_cao_20261212`. Xem `HUONG_DAN.txt` để mở lại website
chỉ đọc bằng `scripts/start-report-figures.ps1`, URL
http://localhost:5127/Account/Login; dừng bằng `scripts/stop-report-figures.ps1`.
Đã dừng phiên sau chụp theo lựa chọn của chủ dự án, giữ guard tài nguyên.

Ảnh 3.11 dùng GPA-01 hiện hành. 3.19–3.20 có chú thích luồng nguyện vọng
khóa luận lịch sử; 3.25 công bố riêng từng học phần, không tổng hợp theo
tín chỉ/GV-08. Danh sách xét duyệt doanh nghiệp đang trống được thể hiện
đúng thực tế, kèm hồ sơ đối tác đã xác minh. Không tạo dữ liệu để chụp.
SQL main/shared và 214 tệp nghiệp vụ/keys trước–sau khớp; giữ
40 bảng/369 cột/22 trigger/1 sequence, 318 phân công và ba thiếu GPA.
Không kích hoạt main hoặc thay trạng thái nghiệm thu FIXLAB.

<!-- fixlab10-20261210:start -->
## FIXLAB-10 — tích hợp và chuẩn bị vận hành — 10/12/2026

Từ `a9300d7`, đã kiểm hai chuỗi trên cùng bản Release và DB tổng hợp: tiếp
nhận học phần/quota → GPA-01 → gửi/phản hồi/sửa/gửi lại/chốt → nguyện vọng/
phân bổ hoặc tuyển dụng → tiếp nhận → nhật ký/báo cáo → thẩm định → phiếu và
công bố riêng. Đợt218: thực tập7,50 (8/7,50/50); đợt113/nhóm93: đồ án7,90
(8/7/8,2, tỷ lệ minh họa30/20/50 được Admin xác nhận riêng). Giữ GPA thiếu,
GVHD và dữ liệu cũ; không lấy tỷ lệ thử làm mặc định nhà trường.

Build Release0 lỗi/0 cảnh báo; Production/TestServer20/20 với đúng DLL publish;
Chrome20/20 và sau restart20/20 tại1440/1366/1024, có nhật ký lưu thật qua UI,
CSRF/quyền/ID giả, hai kết quả độc lập và PDF/ZIP. Worksheet tải qua UI có3
dòng/2 sheet đúng đợt218; dùng lại chứng cứ lọc/phân trang02–09 đã đạt.
Publish719 tệp (~457,23MiB), manifest/dependency và kiểm riêng tư8/8; không kèm
QA/secrets/data/keys. Có lệnh ứng dụng `--check-readiness` chỉ đọc và mẫu cấu
hình Production mặc định tắt, không tự nạp lên main.

Đã backup đồng bộ main/shared có checksum, ACL và hash SQL+tệp+keys+cấu hình;
phục hồi thật vào bản main RESTRICTED_USER có sẵn, CHECKDB/verifier/41 bảng
khớp. Không tạoDB hoặc restore đè main/shared. Bản sao giải mã63 event03,
58 event05 và school-plan main dưới Windows identity hiện tại; chưa chứng
minh identity/máy khác. Hash main41 bảng/shared mọi dòng cũ và183 tệp lịch sử
khớp;40/369/22/1,318 main, ba thiếu GPA, khóa luận2 Draft và216/217/08 giữ nguyên.

**A đã kiểm tích hợp; B có publish/checkpoint/restore, còn điều kiện identity,
ACL vận hành và hạ tầng Production; C chưa được phê duyệt/kích hoạt.**02 R2 đã
nghiệm thu; không tự nghiệm thu03–10 hoặc bật03/05/06 main. GV08 chỉ chuẩn bị
phương án guard, chưa tự tắt endpoint. Không tự stage/commit/push.

Host tác vụ đã dừng theo manifest. Từ `source/DoAnTotNghiep`, mở
`scripts/start-fixlab10-trial.ps1` khi RAM≥1.8GiB, C/F≥21GiB và5127 trống.
URL: http://localhost:5127/Account/Login. Một phiên cho bốn vai trò, đọc dữ
liệu hiện có và chỉ lưu nhật ký/báo cáo mới của StudentWrite/placement358;
không thay host5107 hoặc mở5117. Tài khoản ngoài Git, ACL riêng:
`F:\DO_AN_TOT_NGHIEP\.qa\fixlab10\logins.json`.
Xem [bàn giao10, checklist01–10, ảnh và kịch bản bảo vệ](docs/fixlab10-handover.md) và
[hướng dẫn vận hành/backup/rollback](docs/fixlab10-operations.md).
<!-- fixlab10-20261210:end -->

<!-- fixlab09-20261210:start -->
## FIXLAB-09 — đồng bộ giao diện, chờ nghiệm thu — 10/12/2026

Đã đồng bộ navy/mint desktop, sidebar nhóm/thu gọn, active menu và breadcrumb
chung cho bốn vai trò. Dashboard dùng SQL và kho03/05 thực theo đúng quyền,
ghi rõ phạm vi, nối bước tiếp theo; sửa chỉ số Student đếm nhầm thành viên
nhóm, giới hạn dữ liệu tổng quan và giữ tương thích Stage3 tắt. Thêm Nhật ký
hệ thống Admin chỉ đọc metadata có tìm/lọc/phân trang20 dòng. Trang công khai
và hướng dẫn đúng quy trình Đại học Vinh. Liên kết GV-08 đã rời menu/luồng
thông thường; controller/service/route/dữ liệu lịch sử giữ nguyên.

Build0 lỗi/0 cảnh báo; native17/17, guard SQL11/11, bổ sung12/12, hai chỉ số
capacity Employer2/2. Chrome thật1440/1366/1024:32 mục ghi nhận (gồm4 mục giữ
checkpoint), lượt cuối10/10; mọi menu, route02–08, tìm/lọc/trang2/trống, CSRF,
quyền, tải tệp và Excel đã kiểm. Không lỗi JS/CSS hoặc tràn ngang; sửa cả độ
tương phản thẻ hướng dẫn sau khi xem ảnh thực tế. Worksheet tải qua UI có27
dòng+sheet phạm vi, không giới hạn trang2. Không lặp kiểm ghi nghiệp vụ đã đạt.

Hash toàn bộ main41/shared40 bảng và183 tệp riêng tư khớp trước/sau; giữ
40/369/22/1,318 main, ba thiếu GPA, khóa luận2 Draft,216/217 và kết quả08.
Không schema/index/migration/database/kho mới; không bật workflow main.
**FIXLAB-09 hoàn tất phần triển khai và kiểm kỹ thuật, chờ chủ dự án nghiệm
thu; không tự nghiệm thu03–09, không tiếp10.**02 R2 đã nghiệm thu giữ nguyên.
Các câu “chưa09” bên dưới là lịch sử08. Không tự stage/commit/push.

Host5127 đã dừng đúng manifest theo AGENTS, không sở hữu/thay phiên5107.
Từ `source/DoAnTotNghiep`, mở lại bằng `scripts/start-fixlab09-trial.ps1` khi
RAM≥1.8GiB, C/F≥21GiB và5127 trống. URL: http://localhost:5127/Account/Login.
Phiên09 có nhãn **chỉ đọc**, cho xem/tìm/lọc/xuất/tải; chặn lưu/chốt/xóa để
bảo vệ fixture. Đây là guard của công cụ nghiệm thu, không sửa luồng lưu vận hành.
Tài khoản riêng ngoài Git: `F:\DO_AN_TOT_NGHIEP\.qa\fixlab09\logins.json`.
Xem [bàn giao09, menu, ảnh bốn vai trò và cách thao tác](docs/fixlab09-handover.md).
<!-- fixlab09-20261210:end -->

<!-- fixlab08-20261210:start -->
## FIXLAB-08 — timeline/tiến độ, chờ nghiệm thu — 10/12/2026

Từ`65c9596`, đã triển khai timeline thực tập/khóa luận trên service và màn hình
tiến độ hiện có, nối đúng tuần/mốc đến form, lịch sử, PDF/ZIP và phản hồi.
Lịch tuần dùng chung với validation, giữ tuần cuối ngắn; không gán quá hạn
riêng cho tuần khi chưa có căn cứ. Hiển thị tiến độ được xác nhận/duyệt,
tách báo cáo, thẩm định và điểm. Admin có thống kê/tìm/lọc/phân trang/Excel
đúng phạm vi; Lecturer/Employer xử lý đúng quyền; nhóm chỉ đại diện nộp.

Build0 lỗi/0 cảnh báo. Native tiếp checkpoint21/21 sau11 ca đầu; bốn biên lịch và hai nhánh nghĩa vụ chỉ đọc; Chrome29/29 + menu3/3 + liên kết4/4 tại1440/1366/1024px, không lỗi JS/CSS.
Đã thao tác thật nộp→yêu cầu sửa→nộp lại→duyệt→thẩm định trên DB tổng hợp.
Worksheet Excel tải qua UI có27/1/1/0 dòng dữ liệu; PDF/ZIP tải về khớp hash.
Main giữ41 hash bảng, shared40 hash bảng gốc;40/369/22/1,318 GVHD, ba thiếu
GPA, khóa luận2 Draft, dữ liệu216/217 và161 hash tệp/keys/event/binding cũ giữ nguyên.

**Chờ nghiệm thu chính thức; chưa09.** Chưa có hai ngày thực hiện khóa luận
riêng trong schema; chỉ dùng hạn mốc, ngày đăng ký và lịch bảo vệ với đúng
nhãn, không tự suy diễn hoặc tạo trường/kho lưu. Giữ trạng thái02 R2 đã nghiệm
thu; không tự nghiệm thu03–07 hoặc bật luồng mới trên main. Các câu “chưa08”
bên dưới là lịch sử07. Không stage/commit/push.

Host tác vụ được dừng theo AGENTS; mở lại riêng5127 bằng
`scripts/start-fixlab08-trial.ps1` khi RAM≥1.8 GiB, C/F≥21 GiB,5127 trống.
Không thay thế phiên5107. URL: http://localhost:5127/Admin/Progress?Module=Internship&RoundId=217.
Tài khoản đã có, ACL riêng: `F:\DO_AN_TOT_NGHIEP\.qa\fixlab08\logins.json`.
Xem [bàn giao, giới hạn schema, ảnh bốn vai trò và hướng dẫn](docs/fixlab08-handover.md).
<!-- fixlab08-20261210:end -->

<!-- fixlab07-20261209:start -->
## FIXLAB-07 — tuyển dụng thực tập, chờ nghiệm thu — 09/12/2026

Từ`2ec89d6`, đã hoàn thiện luồng Employer đăng/sửa tin → Admin duyệt/từ chối
→ Student ứng tuyển bằng CV mặc định/PDF mới → Employer tiếp nhận/từ chối
→ Student xem kết quả và mở nhật ký/báo cáo. Danh sách tin/hồ sơ có tìm/lọc,
phân trang server, thống kê SQL và menu riêng; giữ navy/mint desktop/laptop.
Không trộn ứng tuyển với nguyện vọng05/phân bổ06. Đã duyệt tuyển dụng cho
Employer hợp lệ có PartnershipStatus=None/Active; chặn Suspended.

Build0 lỗi/0 cảnh báo; native33/33, review chỉ đọc6/6, chỉ tiêu chung8/8.
Chrome lượt đầu29 bước đạt rồi dừng vì lỗi nút quota; đã sửa và tiếp đúng
checkpoint24/24, menu/phân trang/quyền16/16, restart19/19. Kiểm1440/1366/1024px,
không lỗi JS/CSS; không kiểm riêng mobile hoặc lặp các bộ02–06 đã đạt.

Đợt tổng hợp217:27 học phần/24 GVHD,26 tin/28 hồ sơ/6 placements,0 vượt quota
và0 sai liên kết. Tin59 có hồ sơ32 được nhận,33 bị từ chối có lý do; CV tải
thật khớp bản đã gửi, mỗi Student nhận đúng1 thông báo kết quả. Chỉ tiêu
School Pending và Application dùng chung, tranh1 chỗ chỉ lưu1 kết quả.
Main giữ hash41 bảng,40/369/22/1,318 phân công,3 thiếu GPA và khóa luận#2 Draft.
Đợt216 giữ7 mới+1 có trước;58 hash05 và48 hash03 khớp. Chỉ CV mặc định705 được
cập nhật có phạm vi qua UI; các dữ liệu cũ khác giữ nguyên.

**FIXLAB-07 hoàn tất kỹ thuật, chưa nghiệm thu chính thức; chưa08, chưa ghi
thử main hoặc bật03/05/06.** Không stage/commit/push. Các câu “chưa07” bên
dưới là lịch sử06. Host tác vụ đã dừng theo AGENTS; mở lại từ Git root bằng
`scripts/start-fixlab07-trial.ps1` khi RAM≥1.8 GiB, C/F≥21 GiB và hai cổng trống.
URL: http://localhost:5127/Admin/InternshipRounds/Positions?roundId=217.
Tài khoản ACL riêng: `F:\DO_AN_TOT_NGHIEP\.qa\fixlab07\logins.json`.
Xem [bàn giao, ảnh ba vai trò, SQL và cách nghiệm thu](docs/fixlab07-handover.md).
<!-- fixlab07-20261209:end -->

<!-- fixlab06-20261209:start -->
## FIXLAB-06 — hoàn tất kiểm kỹ thuật, chờ nghiệm thu — 09/12/2026

Đã triển khai trực tiếp trên service/kho05 R2 và luồng phân bổ hiện có:
xét từng lượt NV1→NVn; tranh chỗ theo GPA giảm dần, mã Ordinal rồi ID, theo
quyết định chủ dự án. Preview/điều chỉnh nhiều trang/chốt SQL, Excel theo bộ
lọc, Employer đồng ý/từ chối và Student xem kết quả đều đã thao tác thật.
Không dùng Random cho luồng mới, không viết lại GPA-01, không tạo kho mới.

Đợt tổng hợp216 có29 học phần/25 GVHD/22 đăng ký/20 đủ nguồn. Preview8 người,
điều chỉnh hoãn1 và chốt7;1 Accepted,1 Rejected có lý do,5 Pending. Giữ thêm
1 bố trí cố định ban đầu. Excel tải thật đủ29 dòng trước phân trang; lọcNV5
đúng2 dòng. Unit11/11, native18/18, Chrome25 bước trước lỗi locator đã sửa
và19/19 tiếp tục; SQL/worksheet/bảo toàn23/23 được tái sử dụng. Tại commit
`709d96d`, Chrome sau restart đạt27/27, menu/liên kết/quyền14/14 tại
1440/1366/1024px. Giữ đúng7 mới+1 cũ, Employer/Student giữ kết quả, nhật ký
và form báo cáo mở được. Preview cũ404; preview mới2 đề xuất chưa chốt, không
tự xét lại người bị từ chối. Không lỗi JS/CSS, không kiểm riêng điện thoại.
Tái dùng29 hash source/binary khớp, không build hoặc chạy lại suite đã đạt.

Main giữ hash41 bảng,40 nghiệp vụ/369 cột/22 trigger/1 sequence,318 phân công,
3 thiếu GPA và khóa luận#2 Draft. SQL/kho/event/keys/binding có trước tác vụ
giữ nguyên. **Main chưa bật; FIXLAB-05 R2 và06 chưa nghiệm thu chính thức.**
Không stage/commit/push hoặc tiếp tục07. Các câu “chưa06” phía dưới là lịch sử05.

Xem [bàn giao, thuật toán, ảnh, Excel và cách nghiệm thu](docs/fixlab06-handover.md).
Mở từ Git root bằng `scripts/start-fixlab06-trial.ps1`; cần≥1.8 GiB RAM,
C/F mỗi ổ≥21 GiB, cổng5107/5127 trống. URL sau khi mở:
http://localhost:5127/Admin/InternshipAllocation?workflow=Preferences&roundId=216.
Student/Employer dùng menu phân bổ hiện có. Tài khoản riêng ngoài Git:
`F:\DO_AN_TOT_NGHIEP\.qa\fixlab06\logins.json`. Không mở trùng host05;
hostPID492 đã dừng đúng manifest/command line/hai cổng theo AGENTS; cả hai
cổng đã giải phóng. Khi mở lại script vẫn yêu cầu đủ guard tài nguyên.
<!-- fixlab06-20261209:end -->

<!-- fixlab05-r2-20261208:start -->
## FIXLAB-05 R2 — quy tắc 1–N, chờ nghiệm thu

Đã thay quy tắc tối đa3 bằng **1–N nguyện vọng, mỗi doanh nghiệp một lần**,
N theo nguồn SQL hợp lệ của Student; không đặt trần5/10. Cho thêm/bỏ/sắp xếp,
đánh số liên tục, giữ bản chưa lưu khi tìm kiếm/chuyển trang danh mục và đối
chiếu form cũ rõ ràng. Admin thống kê/lọc ưu tiên động, danh sách dài thu gọn;
Excel và JSON giữ đủ nguyện vọng sau NV3. JSON đầu vào06 chuyển sang v2,
`MustRevalidateSqlAndPreferences` giữ nguyên; chưa triển khai phân bổ06.

Build0 lỗi/0 cảnh báo; kiểm R2 backend31/31 (lưu4/5/6, đồng thời, lịch sử cũ,
Excel/JSON), Chrome lưu5 lựa chọn thành phiên bản13; kiểm tiếp18/18 gồm restart,
NV4/NV5 và desktop1440/1366/1024px; đối chiếu bản nháp5/5. Workbook tải từ
Chrome đúng5 dòng từNV1–NV5, thống kê và JSON khớp phiên bản/kho. Hash event
cũ/keys/binding không đổi. Main giữ hash41 bảng và40 bảng nghiệp vụ/369 cột/
22 trigger/1 sequence;318 phân công,3 thiếu GPA và khóa luận#2 Draft giữ nguyên.
Không chạy lại FIXLAB-02/03/04 hoặc các suite05 không bị ảnh hưởng.

**Chưa nghiệm thu chính thức FIXLAB-05 R2; chưa bật main; chưa FIXLAB-06.**
Host tác vụ đã dừng theo AGENTS. Mở lại từ Git root bằng
`scripts/start-fixlab05-trial.ps1`, rồi vào
http://localhost:5127/Student/InternshipPreferences/Mine?roundId=211 hoặc
http://localhost:5127/Admin/InternshipPreferences/Registrations?roundId=211&priority=4.
Tài khoản riêng: `F:\DO_AN_TOT_NGHIEP\.qa\fixlab05\logins.json`.
Xem [bàn giao R2, ảnh và tệp Excel/JSON](docs/fixlab05-handover.md).
Đã cập nhật phê duyệt/quy tắc trong AGENTS, business-rules và thiết kế kho.
Không đổi schema, reset DB/kho, đổi keys/binding, stage/commit/push.
Các mô tả1–3 trong R1 bên dưới là lịch sử đã bị quy tắc1–N thay thế.
<!-- fixlab05-r2-20261208:end -->


<!-- fixlab05-20261208:start -->
## Lịch sử FIXLAB-05 R1 — quy tắc1–3 đã được thay thế

Đã triển khai lưu/sửa/sắp xếp **1–3 nguyện vọng, mỗi doanh nghiệp một lần** theo
phê duyệt riêng của chủ dự án. Kho DataProtection riêng trong InternshipFiles,
tách FIXLAB-03; có phiên bản, lịch sử, chống gửi lặp/form cũ, khóa liên tiến trình,
kiểm nguồn SQL, restart/checkpoint/khôi phục. Student có tra cứu, bộ lọc, phân
trang, biểu mẫu lưu thật; Admin có danh sách/chi tiết/thống kê, Excel và đầu vào
FIXLAB-06. Không tạo ứng tuyển, phân công, giữ chỗ hoặc dùng sai AuditLogs/Notifications.

Build0 lỗi/0 cảnh báo; tra cứu/học vụ/Excel30 kiểm, kho37, guard/main15;
Chrome quyền/token12, sau restart23 tại1440/1366/1024px, không lỗi JS/CSS.
Đã lưu phiên bản4/5 qua UI, Excel tải thật đúng3 dòng cho3 lựa chọn; đối chiếu
worksheet/checkpoint/lỗi I/O/khôi phục16 kiểm. Tái dùng kết quả còn phù hợp,
không chạy lại FIXLAB-02/03/04. Main giữ hash41 bảng,40 nghiệp vụ/369 cột/
22 trigger/1 sequence,318 phân công và3 thiếu GPA chưa phân công; khóa luận#2 Draft.

**Main chưa bật; chưa nghiệm thu chính thức FIXLAB-05; chưa triển khai FIXLAB-06.**
Đã dừng riêng host sau kiểm thử theo AGENTS. Mở lại từ Git root bằng
`scripts/start-fixlab05-trial.ps1`; script kiểm hash/cổng/RAM và chỉ mở ghi
nguyện vọng tổng hợp5127, main5107 chỉ đọc. URL sau khi mở:
http://localhost:5127/Student/InternshipPreferences?roundId=211 và
http://localhost:5127/Admin/InternshipPreferences/Registrations?roundId=211.
Tài khoản riêng ngoài Git: `F:\DO_AN_TOT_NGHIEP\.qa\fixlab05\logins.json`.
Xem [hướng dẫn, ảnh thật, phạm vi kiểm và vận hành](docs/fixlab05-handover.md),
[phê duyệt lưu trữ](docs/fixlab05-storage-review.md).
Các PID/URL trạng thái host đang mở trong mục FIXLAB-03/04 phía dưới là lịch sử.

Đính chính điểm: thực tập50% doanh nghiệp+50% GVHD; đồ án ba thành phần theo
trọng số xác nhận, công bố riêng. GV-08 tổng hợp tín chỉ loại khỏi phạm vi
hoàn thiện/báo cáo; giữ code, dữ liệu và biên nhận cũ, chưa tự xóa/ẩn chức năng
hoặc thay schema. FIXLAB-02 R2 đã nghiệm thu; FIXLAB-03/04 giữ kết quả kỹ thuật,
chưa tự nghiệm thu hoặc bật workflow mới trên main. Không stage/commit/push.
<!-- fixlab05-20261208:end -->


<!-- fixlab04-20261208:start -->
## FIXLAB-04: bàn giao đề tài sau phân công GVHD — 08/12/2026

Triển khai từ `2b89f63` theo yêu cầu mới. Chủ dự án đã duyệt lịch: GVHD ghi
nhận trong thời gian đăng ký của đợt Open; Admin duyệt nội dung đến hạn,
chốt đề tài sau hạn. Giữ GVHD chính thức, nhóm/cá nhân, dữ liệu lịch sử và
luồng mốc/báo cáo/chấm điểm. Dùng ThesisTopics/ThesisRegistrations hiện có;
không tạo kho tệp đề tài, dùng sai AuditLogs/Notifications hoặc đổi schema.
Màn hình ba vai trò có menu, học vụ/liên hệ/trạng thái/bước tiếp theo,
tìm/lọc/phân trang; Lecturer ghi nhận, Admin từ chối/sửa lại/duyệt/chốt,
Student không phải đăng ký lại nguyện vọng. Nhóm khác GVHD bị chặn.

Build0 lỗi/0 cảnh báo; native15/15, Chrome ghi nhận/duyệt33/33, chốt và nộp
PDF14/14, sau restart13/13, bàn giao8/8, kiểm giao dịch cuối5/5;
desktop1440/1366/1024px. Nhóm#90
đợt#110 có đúng1 đề tài/đăng ký chính thức, báo cáo thật lưu/tải được. Main
giữ hash41 bảng,40 nghiệp vụ,318 phân công và3 thiếu GPA; khóa luận#2 Draft.
Shared giữ mọi bản ghi trước FIXLAB-04; GPA-01 và kết quả FIXLAB-03 giữ nguyên.

Nghiệm thu đợt#112: http://localhost:5127/Student/ThesisAgreement?roundId=112
**Lịch sử FIXLAB-04: Chrome bàn giao cuối8/8 đạt; host đã được dừng trước FIXLAB-05.**
HEAD `29b8a6f` có31 hash source/binary khớp bản kiểm, không build lại.
HostPID26028 khớp command line/cả hai cổng5107/5127; main chỉ đọc và tắt
workflow mới. Nhóm#91 vẫn trống đề tài. Biên nhận `handover-verdict.json`
ở `.qa/test-results/fixlab04`; chưa tự đánh dấu nghiệm thu chính thức.
Đổi Student thành Lecturer/Admin hoặc dùng menu **Khóa luận của tôi** /
**Sinh viên và đề tài**. Nhóm cá nhân đã chuẩn bị, chưa ghi nhận đề tài;
27 đăng ký,24 GVHD,3 thiếu GPA.
Nhóm kỹ thuật#92 có1 đề tài chính thức; nhóm nghiệm thu#91 vẫn chưa có đề
tài, thống kê toàn đợt27/24/1/26 lấy đúng SQL.
Tài khoản sẵn có ở tệp ACL ngoài Git:
`F:\DO_AN_TOT_NGHIEP\.qa\fixlab04\logins.json`.
Xem [quy trình, nguồn sửa, ảnh, giới hạn và hướng dẫn chuyển mốc kiểm thử](docs/fixlab04-handover.md).
Đợt#111 là lịch sử setup bị SQL chặn timestamp tương lai, không dùng để
nghiệm thu; giữ dữ liệu/guard, không sửa GPA hoặc thời gian máy để lách.

**FIXLAB-04 đã bàn giao kỹ thuật, chờ chủ dự án nghiệm thu; FIXLAB-05 được yêu cầu riêng và đã bàn giao kỹ thuật.**
FIXLAB-02 R2 vẫn đã nghiệm thu; FIXLAB-03 chưa nghiệm thu hoặc bật main.
Phiên main5107 chỉ đọc; chỉ5127 ghi đúng các đợt FIXLAB-04. Chưa thử ghi đề
tài main. Chưa chat/đề xuất riêng Student/đổi đề tài đã chốt; không mở quyền
ngoài quy trình đã duyệt. Không stage/commit/push. Các chỉ dẫn tạm dừng
FIXLAB-04 phía dưới là lịch sử trước yêu cầu mới.
Tài nguyên lúc mở host1,92 GiB RAM; trước Chrome1,72 GiB, bàn giao1,60 GiB.
C/F cuối103,58/44,12 GiB; giữ20 GiB+dự trù1 GiB, artifacts chung. Các lượt
thiếu RAM đã dừng trước startup, không đóng ứng dụng người dùng/hạ guard.
<!-- fixlab04-20261208:end -->

<!-- fixlab03-readiness-20261208:start -->
## FIXLAB-03: hoàn thiện và chuẩn bị vận hành — 08/12/2026

Tiếp tục từ `cca73e2`, giữ GPA-01/FIXLAB-02 đã nghiệm thu. Đã bổ sung menu
chờ phản hồi, tìm/lọc/phân trang phương án, tên đợt/thống kê phản hồi và sửa
liên kết thông báo kết quả. Cấu hình Trial/Production gắn SQL, môi trường,
kho/keys bền vững và DeploymentId; main vẫn mặc định tắt, cần duyệt kích hoạt
riêng. Build0 lỗi/0 cảnh báo, kiểm guard20/20, Chrome hai học phần39/39,
SQL/khôi phục47/47, Chrome sau restart34/34, bàn giao nháp mới9/9.
Admin/Lecturer đã kiểm1440/1366/1024px, không lỗi JS/CSS. Main41 bảng giữ
hash,40 nghiệp vụ và318 phân công còn nguyên. #214 chốt24 người, khóa
luận#109 chốt6; giữ phân công cố định, quota và3 thiếu GPA mỗi đợt. Student
nhận đúng2 thông báo mới và mở được kết quả chính thức. Tái sử dụng các
kết quả cũ còn phù hợp, không chạy lại toàn bộ bộ kiểm.

Website nghiệm thu: http://localhost:5127/Admin/Supervision/Plans
Đợt mới#215 `[TEST FIXLAB-03 FILE READINESS-OWNER]` còn Draft để chủ dự án
tự gửi/phản hồi/chốt;23 dự kiến +1 cố định +3 thiếu GPA,2 quota14.
Lecturer vào http://localhost:5127/Lecturer/Supervision/Plans sau khi Admin
gửi. Tài khoản Admin/Lecturer1/Lecturer2/Student ở tệp riêng ngoài Git:
`F:\DO_AN_TOT_NGHIEP\.qa\fixlab03-workflow-20261208\logins.json`.
Host5107 main chỉ đọc và5127 workflow tổng hợp được giữ phục vụ nghiệm thu,
không mở5117 hoặc thay phiên người dùng. Bằng chứng mới:
`.qa/test-results/fixlab03-readiness-20261208`.
Biên nhận cuối `handover-verdict.json`: hostPID1860/hash build khớp; RAM
đầu2,06 GiB, trước Chrome2,30 GiB, cuối1,40 GiB; C/F đầu103,97/44,14 GiB,
cuối103,62/44,14 GiB. Giữ20 GiB+dự trù1 GiB, artifacts chung, không đóng
ứng dụng người dùng; các lần thiếu RAM đã dừng theo guard.
Xem [bàn giao cập nhật](docs/fixlab03-handover.md) và
[chuẩn bị main/khôi phục](docs/fixlab03-production-readiness.md).
**Chưa nghiệm thu FIXLAB-03, chưa bật main/chưa sang FIXLAB-04.**
Không tạo DB/schema, sửa GPA, stage/commit/push. Các biên nhận dưới là lịch sử.
<!-- fixlab03-readiness-20261208:end -->

<!-- fixlab03-workflow-20261208:start -->
## FIXLAB-03: thử nghiệm gửi phương án, phản hồi và chốt — 08/12/2026

Đã triển khai theo phê duyệt tệp mã hóa của chủ dự án: Admin lưu/gửi, xem
phản hồi, điều chuyển/tạo phiên bản mới/gửi lại; Lecturer xem đúng danh sách,
đồng ý hoặc đề nghị điều chỉnh có lý do; Admin chốt khi đủ đồng ý đúng phiên
bản. Student chỉ nhận kết quả sau chốt. Có giao diện desktop navy/mint và
thao tác thật từ UI tới SQL; không dùng trang mẫu hoặc nút giả để kiểm.

DataProtection bảo vệ event trong kho Supervision hiện có, giữ school-plan.dat.
Khóa tệp liên tiến trình + SQL Serializable, sequence/requestId chống stale/
gửi lặp; intent và đối chiếu biên nhận GV03 phục hồi khi SQL đã commit nhưng
tệp chưa ghi receipt. Không dùng AuditLogs/Notifications làm kho workflow.
Giữ40 bảng; main318 phân công (158 School+160 Auto),3 thiếu GPA và khóa luận#2
Draft giữ nguyên; main41 bảng và dữ liệu cũ ngoài phạm vi tổng hợp được kiểm hash.

Build0 lỗi/0 cảnh báo; native34/34, kiểm kho7/7, Chrome19/19, kiểm hẹp sau sửa
hiển thị/restart14/14. Desktop1440/1366/1024; không kiểm riêng mobile. #213
đã chốt24 người/3 thiếu GPA,2 phiên bản/4 phản hồi; hai đổi chéo khớp SQL.
#214 đang gửi23 người +giữ1 cố định để chủ dự án tự phản hồi/chốt; không reset.

URL Admin: http://localhost:5127/Admin/Supervision/Plans/bdc6aaba-9557-45aa-943b-e4637e4da0b8
URL Lecturer: http://localhost:5127/Lecturer/Supervision/Plans/bdc6aaba-9557-45aa-943b-e4637e4da0b8
Tài khoản cũ bàn giao ngoài Git: `F:\DO_AN_TOT_NGHIEP\.qa\fixlab03-workflow-20261208\logins.json`.
Xem [bàn giao/hướng dẫn](docs/fixlab03-handover.md) và [vận hành/khôi phục](docs/fixlab03-workflow-operations.md).
**Chỉ bật thử trên DB tổng hợp; chưa bật main và chưa nghiệm thu FIXLAB-03.**
Main5107 giữ chế độ chỉ đọc; shared5127 cho phép thao tác workflow tổng hợp.
Host/keys/tệp và bằng chứng ở `.qa/test-results/fixlab03-workflow-20261208`,
artifacts chung; script dừng kiểm PID/command line/cổng. Khôi phục đã kiểm
trên cùng máy; chưa thử chuyển máy/restore toàn DB. Không stage/commit/push.
Kiểm bàn giao cuối10/10, #214 vẫn23 dự kiến/1 cố định/0 phản hồi; hostPID4624
khớp5107/5127 và hash build. RAM đầu1,76 GiB, bàn giao2,69 GiB; C/F đầu
103,61/44,15 GiB, cuối103,98/44,15 GiB. Giữ reserve20 GiB+dự trù1 GiB,
không tự đóng ứng dụng, không tạo bộ output lớn mới. Biên nhận cuối:
`handover-verdict.json` trong thư mục bằng chứng nêu trên.
<!-- fixlab03-workflow-20261208:end -->

<!-- fixlab02-official-acceptance:start -->
## FIXLAB-02 R2 đã nghiệm thu chính thức — 07/12/2026

Chủ dự án xác nhận nghiệm thu **FIXLAB-02 R2 tại commit `0e3c2625d6662670e5d71ff8aacc5e0d4c612f1c`**.
Giữ GPA-01 và kết quả bàn giao; không làm lại hoặc chạy lại kiểm đã đạt khi
không có lỗi mới. Các ghi chú chờ nghiệm thu phía dưới là lịch sử.

Chủ dự án đã **phê duyệt thử nghiệm tệp mã hóa FIXLAB-03** theo
[quyết định lưu trữ](docs/fixlab03-storage-review.md): dùng DataProtection/kho
riêng tư hiện có, phương án/phiên bản/phản hồi bền vững; Admin gửi/điều chỉnh/
gửi lại/chốt, Lecturer đồng ý/đề nghị điều chỉnh. Không hỏi lại quyền thử nghiệm.
Không ghi đè school-plan.dat hoặc dùng sai AuditLogs/Notifications; giữ40 bảng
và318 phân công main. Chỉ thử trên DB tổng hợp hiện có; **chưa bật main** trước
kiểm đạt và nghiệm thu riêng. Hoàn thiện desktop, không stage/commit/push.
<!-- fixlab02-official-acceptance:end -->

<!-- fixlab02-desktop-20261207:start -->
## FIXLAB-02: hoàn tất kiểm desktop từ 973d329 — 07/12/2026

Theo yêu cầu mới: chỉ ưu tiên desktop/laptop, không kiểm riêng mobile;
giữ responsive và GPA-01. Chrome desktop37/37 tại1440/1366/1024; worksheet
tải qua giao diện8/8, số dòng103/1/3/9/1/0/103/0, giữ GPA số/trống và thống
kê toàn đợt. Đổi chéo hai SV ở hai trang, POST đủ99 dòng, lưu preview và
xác nhận thật đạt; SQL đợt tổng hợp#211 có100 phân công (3 Manual,97 Auto),
ba GPA thiếu chưa phân công. Phạm vi ghi được chủ dự án xác nhận riêng;
không tạo tài khoản/DB, reset fixture, sửa GPA hoặc đổi schema. Dữ liệu cũ
shared40 bảng và main41 bảng được đối chiếu giữ nguyên; main318 phân công
(158 School+160 Auto), ba GPA thiếu, khóa luận#2 Draft. Build0 lỗi/0 cảnh báo.

URL main: http://localhost:5107/Admin/Supervision?module=Internship&roundId=5
URL tổng hợp đã lưu thật: http://localhost:5127/Admin/Supervision?module=Internship&roundId=211
Kiểm Excel theo bộ lọc: http://localhost:5127/Admin/Supervision?module=Internship&roundId=209
Host E2E tạm PID4612 đã dừng đúng manifest, exit0; hai URL nghiệm thu mở ở
chế độ chỉ đọc. Các trang mẫu không còn đăng ký. Bằng chứng mới:
`.qa/test-results/fixlab02-desktop-20261207`, các workbook trong thư mục
refinement cũ. Xem [báo cáo](docs/fixlab02-acceptance-review-20261206.md).
RAM trước E2E2,33 GiB sau khi chủ dự án giải phóng; C/F đầu103,73/44,16 GiB,
bàn giao103,62/44,15 GiB, RAM2,03 GiB; host chỉ đọc PID16868 giữ cho nghiệm
thu. Giữ guard và artifacts chung. Lượt Chrome đầu mất phiên được giữ làm lịch
sử, không tính là đạt; lượt cuối dùng một host và SQL thật, không bỏ phân
quyền/kiểm phiên. Không chạy lại allocator/service test đã đạt, không stage/
commit/push. **Đã nghiệm thu tại `0e3c262`; tiếp tục FIXLAB-03 theo yêu cầu mới.**
<!-- fixlab02-desktop-20261207:end -->

<!-- fixlab02-refinement-20261206:start -->
## FIXLAB-02 R2: hoàn thiện Excel và giao diện — 06/12/2026

Tiếp tục từ `455ba50` theo yêu cầu chủ dự án. **Giữ tham lam GPA-01, không
bắt buộc zíc zắc; chưa nghiệm thu chính thức. FIXLAB-03 tiếp tục tạm dừng.**
Xem [đặc tả thuật toán thực tế](docs/fixlab02-gpa01.md) và
[báo cáo nghiệm thu R2](docs/fixlab02-acceptance-review-20261206.md).

Đã sửa View/Controller/Service truyền đủ module/round/GV/search/filter,
xuất toàn bộ kết quả trước phân trang qua cùng luồng đọc/lọc với Index.
Sheet tải/GPA vẫn toàn đợt và ghi rõ phạm vi. Hai biểu đồ riêng số lượng/GPA
lấy từ Balance thực tế; quota/chỗ còn/chênh GPA rõ, không hardcode dữ liệu.
Review tìm mã/tên, lọc GV/trạng thái/khoảng GPA, 20 dòng/trang; roster mỗi
GV có tìm/lọc, 5 dòng/trang, thu/mở, bộ chọn GV và tổng/đang lọc. Dòng ẩn
vẫn giữ input để gửi đầy đủ; có lựa chọn/lý do chưa lưu thì không cho chốt.
Mobile hiện số SV, tăng khả năng đọc/vùng chạm; nhãn quota NULL là **Chưa
cấu hình định mức**; giữ navy/mint.

Build 0 lỗi/0 cảnh báo, allocator 13/13. Worksheet service 8/8: không lọc103,
chính xác1, chưa phân công3, GV9, kết hợp1, rỗng0, từ trang2 vẫn103, xung đột0.
Đã kiểm mã SV, GPA số/trống và sheet thống kê toàn đợt. Đối chiếu trước/sau
service main41 bảng/shared40 bảng giữ hash, 318 phân công #5 (158 School
+160 Auto), ba thiếu GPA, khóa luận #2 Draft và fixture103/100. **Chrome và
worksheet tải thật qua View/Controller còn chờ RAM để chạy**;
không dùng số kiểm cũ thay bằng chứng bản sửa mới.

Host cũ PID26928 đã dừng đúng manifest trước build; 5107/5127 chưa mở lại
khi RAM dưới guard1,8 GiB. Không khởi chạy trùng cổng, đóng ứng dụng người
dùng hoặc giảm guard. Công cụ host mới kiểm hash source/binary theo build
receipt, vẫn chặn SQL ngoài SELECT và thao tác lưu/chốt. Mẫu editor chỉ trong
bộ nhớ để kiểm bộ lọc và payload, không tạo/sửa đăng ký hoặc phân công.
Không đổi GPA/schema/40 bảng nghiệp vụ, không tạo DB/reset/seed hoặc tự
stage/commit/push. Bằng chứng mới: `.qa/test-results/fixlab02-refinement-20261206`;
artifacts chung. C/F trước build và lần đo cuối95,95/44,16 GiB; RAM cuối
1,47 GiB. Chưa có ảnh R2, chưa mở lại website; không coi ảnh/kết quả cũ là
kiểm giao diện mới. Các phần bàn giao cũ phía dưới là lịch sử.
<!-- fixlab02-refinement-20261206:end -->

<!-- fixlab02-acceptance-20261206:start -->
## FIXLAB-02: đang chờ chủ dự án nghiệm thu — 06/12/2026

**Tạm dừng phát triển FIXLAB-03. Chưa nghiệm thu chính thức FIXLAB-02.**
Đã đối chiếu mã chức năng commit `8e63777`. HEAD hiện `01e8a64` chỉ bổ sung
công cụ nghiệm thu; production vẫn khớp `8e63777`, không sửa thuật toán/UI
để thay bản được yêu cầu kiểm. Xem [báo cáo đối chiếu và hướng dẫn từng bước](docs/fixlab02-acceptance-review-20261206.md).

Website đang mở theo yêu cầu trực tiếp nghiệm thu, **chế độ chỉ đọc**:

- Main: http://localhost:5107/Admin/Supervision?module=Internship&roundId=5
- Fixture đã có: http://localhost:5127/Admin/Supervision?module=Internship&roundId=209
- Mẫu 100 SV/12 GV trong bộ nhớ: http://localhost:5127/Acceptance/Fixlab02/Simulation?scenario=100

Main dùng Admin của chủ dự án. Tài khoản tổng hợp hiện có được bàn giao riêng
ngoài Git tại `F:\DO_AN_TOT_NGHIEP\.qa\fixlab02-acceptance-20261206\shared-login.txt`;
không tạo/reset tài khoản. Mẫu có nhãn rõ, dùng allocator/Razor thật nhưng
không tạo đăng ký/phân công hoặc lưu database. Gateway và interceptor chặn
ghi; chỉ xem trước trong cache, xem dữ liệu và tải Excel. Không mở lại5117.
Host PID26928/5107/5127 được giữ để chủ dự án kiểm tra; manifest trong thư mục
bằng chứng. Muốn trả cổng để tự chạy: `scripts/stop-fixlab02-acceptance.ps1`
đối chiếu PID/command line/cổng rồi dừng đúng phiên, không dừng ứng dụng khác.

Kiểm mới: build công cụ 0 lỗi/0 cảnh báo; thuật toán 13/13, Chrome chỉ đọc
37/37 ở 1440/768/390/320 px, không lỗi JS/tài nguyên. Mẫu chia 4×9 + 8×8,
chênh GPA trung bình 0,141414…; kiểm thêm quota/thiếu chỗ/GPA thiếu/chuyên môn/
phân công cũ. Tận dụng SQL 10/10 và Chrome 29/29 đã có, không chạy lại bộ ghi.
Hash trước/sau main cả 41 bảng và shared cả 40 bảng giữ nguyên: main vẫn
318 phân công #5 (158 School +160 Auto), ba GPA thiếu chưa phân công, khóa
luận #2 Draft. Không ghi database, tạo DB mới hoặc đổi schema/40 bảng nghiệp vụ.

**Chưa đạt:** Excel bỏ qua tìm kiếm và lọc trạng thái: màn hình 1/3 dòng
nhưng tệp vẫn 103 dòng. **Khác đề xuất gốc:** thuật toán là tham lam theo
tải → chuyên môn → độ phân tán GPA, chưa có lượt thuận/nghịch zíc zắc.
Preview/roster dài và số lượng trên biểu đồ mobile còn cần cải thiện UX.
37/37 kiểm kỹ thuật không có nghĩa tất cả yêu cầu đều đạt hoặc đã được nghiệm thu.

Ảnh desktop/mobile, biểu đồ, roster, hai tệp Excel lỗi và biên nhận mới tại
`.qa/test-results/fixlab02-acceptance-20261206`. C/F đầu 97,34/44,16 GiB,
sau 96,89/44,16 GiB; RAM sau kiểm 1,85 GiB. Giữ guard, artifacts chung và
bằng chứng cũ. Lượt chụp bổ sung chi tiết mobile bị giới hạn hạn mức xét duyệt
tự động; không chạy vòng qua chặn, dùng bộ ảnh thực tế đã có. Không stage/
commit/push. Chỉ ghi “đã nghiệm thu chính thức” sau khi chủ dự án xác nhận.
<!-- fixlab02-acceptance-20261206:end -->

<!-- fixlab03-preview-20261205:start -->
## FIXLAB-03: điều chuyển trong preview Admin — 05/12/2026

Đã triển khai điều chỉnh phương án tạm trước khi chốt: chọn GV cho từng SV,
để lại chưa phân công, nhập lý do, kiểm lại cả phương án và cập nhật GPA/tải.
Đổi chéo khi hết chỗ được kiểm cùng lúc; vượt quota bị từ chối toàn bộ và
giữ preview đã lưu. Điều chỉnh không kéo dài hạn 15 phút; token cũ hết hiệu
lực. Dùng khóa SQL/transaction hiện có để tuần tự hóa với chốt và sửa quota.
Khi chốt, dòng Admin thay gợi ý mang nguồn Manual, dòng giữ gợi ý mang Auto;
không thay phân công chính thức cũ hoặc cho dòng thiếu GPA vào điều chuyển.

Build 0 lỗi/0 cảnh báo; SQL tổng hợp 32/32. Luồng Chrome thật đã lưu điều
chuyển và chốt đúng nguồn (2 Manual, 10 Auto), giữ một phân công cũ và ba
GPA thiếu. Lượt kiểm cuối 30/30 trên fixture đã chốt và bản Review đã ghi để
kiểm phía client; browser-errors.json rỗng. Không reset để chạy lại; biên
nhận phân biệt lượt thao tác thật với lượt kiểm client, không gộp số ca.
Tái sử dụng 15 SV/2 GV, thêm đợt kiểm #210 trong DB tổng hợp dùng chung.
Main SELECT-only trước/sau: cả 41 bảng giữ hash, 318 phân công #5 giữ nguyên,
ba GPA thiếu chưa phân công và khóa luận #2 Draft; không đổi schema/dữ liệu.

Phần gửi phương án/phản hồi bền vững dừng riêng theo ràng buộc kế hoạch;
chưa dùng AuditLogs, Notifications hoặc tệp nguồn PDF làm kho phản hồi.
Đã trình [hai phương án phạm vi](docs/fixlab03-storage-review.md), chờ chủ dự án
chọn; không coi lời “tiếp” là duyệt một phương án lưu trữ mới.
Xem [biên nhận kỹ thuật](docs/fixlab03-handover.md).
URL khi chủ dự án tự chạy: http://localhost:5107/Admin/Supervision?module=Internship&roundId=5
Main chỉ còn ba GPA thiếu nên không có dòng đủ điều kiện để điều chuyển;
ảnh thao tác thật: `.qa/test-results/fixlab03/adjust-*.png` và `adjusted-roster.png`.
Host kiểm đã dừng theo manifest, không mở5117. C/F đầu 97,36/44,16 GiB, sau
kiểm 97,35/44,16 GiB; RAM sau kiểm 1,45 GiB. Giữ guard, artifacts chung và
toàn bộ kết quả FIXLAB-02; không stage/commit/push. Chưa đánh dấu hoàn tất
toàn bộ FIXLAB-03 hoặc nghiệm thu thay chủ dự án.
<!-- fixlab03-preview-20261205:end -->

<!-- fixlab02-20261205:start -->
## FIXLAB-02: phân công cân bằng GPA đã triển khai — 05/12/2026

Tiếp tục từ commit `26edf1e`, theo kế hoạch chủ dự án đã xác nhận. Đã sửa
`SupervisionService`, bổ sung `SupervisionBalancer` và view model; hoàn thiện
Admin Index/Review, partial `_Balance`, `wwwroot/css/supervision.css` và
`wwwroot/js/supervision.js`. Thuật toán GPA-01 sắp GPA giảm dần, chọn tải
thấp nhất còn định mức, ưu tiên từ khóa chuyên môn trong cùng mức tải rồi
giảm độ phân tán GPA; hòa thì theo mã/ID. Tính cả tải/GPA chính thức đã có,
không ghi đè khi Auto; GPA thiếu không thành 0. Đây là thuật toán tham lam
có thứ tự ưu tiên rõ ràng, không bảo đảm tối ưu toàn cục khi chuyên môn,
tải cũ và sức chứa giới hạn.

Giao diện có biểu đồ GPA 0–4, số lượng/định mức/chỗ còn, GPA trung bình/min/max,
khoảng GPA minh họa, danh sách từng GV và lý do lựa chọn. Preview có nhãn
dự kiến, hạn 15 phút, số phân công giữ nguyên, lý do chặn; xác nhận qua hộp
thoại. Excel thêm GPA và sheet thống kê toàn đợt. Bộ lọc không đổi thống kê
toàn đợt. Chưa triển khai gửi phương án/phản hồi bền vững của FIXLAB-03.

Kiểm thực tế: build web + Gv03.Checks đạt 0 lỗi/0 cảnh báo; thuật toán 13/13
(100 SV/12 GV, mỗi GV 8–9 SV, chênh GPA trung bình 0,1414 trên mẫu 2–4;
quota khác nhau/thiếu chỗ/GPA thiếu/chuyên môn/phân công cũ/tái lập). SQL có
phạm vi đạt 10/10 (quyền, preview không ghi, hết hạn, thay đổi quota và đổi
rồi trả lại). Chrome thật đạt 29/29, kiểm 1440/768/390/320 px, thao tác từ
preview đến xác nhận, hủy hộp thoại, chống stale/replay/CSRF và xuất Excel.
Tái sử dụng 103 hồ sơ tổng hợp/12 GV, chỉ thêm đợt kiểm #209 trong DB tổng
hợp dùng chung; UI xác nhận 99 mới + giữ 1 cũ = 100, ba GPA thiếu chưa phân
công. Không tạo tài khoản/DB, reset fixture hoặc đổi schema.

Main kiểm SELECT-only trước/sau: schema verifier đạt, hash dữ liệu của cả
41 bảng (40 nghiệp vụ + sysdiagrams) giữ nguyên; thực tập #5 vẫn 318 phân
công (158 School + 160 Auto), ba GPA thiếu chưa phân công, khóa luận #2 Draft.
Không ghi main. URL nghiệm thu khi chủ dự án tự chạy website:
http://localhost:5107/Admin/Supervision?module=Internship&roundId=5

Bằng chứng/6 ảnh/Excel tổng hợp và manifest host: `.qa/test-results/fixlab02`;
xem [biên nhận kỹ thuật](docs/fixlab02-handover.md). Host kiểm PID1852/cổng53625
đã đối chiếu command line/cổng trước khi dừng, cổng đã trả lại; không để host
nền khi bàn giao. Không mở lại demo5117. C/F đầu 103,13/44,16 GiB, cuối
97,58/44,16 GiB; RAM cuối 1,70 GiB. Đã chờ khi RAM dưới guard 1,2 GiB, kiểm
tuần tự, giữ reserve 20 GiB + dự trù 1 GiB; giữ output hiện dùng web/Gv03.Checks
tại artifacts chung. Không stage/commit/push, không tự đánh dấu nghiệm thu
thay chủ dự án.
<!-- fixlab02-20261205:end -->

<!-- fixlab-plan-20261205:start -->
## Ràng buộc bắt buộc cho kế hoạch FIXLAB — 05/12/2026

Đã lập [kế hoạch FIXLAB](docs/fixlab-plan.md) theo hai tài liệu góp ý và bổ
sung đủ chín yêu cầu mới: giữ nguyên 40 bảng nghiệp vụ, không thêm bảng/xóa
bảng-cột/tự đổi schema; ưu tiên thuật toán, service, controller, view và quy
trình; tận dụng đúng cơ chế lưu trữ, không dùng AuditLogs thay bảng nghiệp
vụ. Nếu cấu trúc không đáp ứng, báo nguyên nhân và dừng riêng phần đó chờ
xác nhận; các phần độc lập tiếp tục.

Đã đồng bộ quy tắc vào AGENTS workspace/MVC và docs/business-rules.md, lập
ma trận FIXLAB-01–10 và ghi rõ giới hạn preview 15 phút, kho nguồn PDF bất
biến, nguyện vọng doanh nghiệp và luồng đổi đề tài. Đây là đối chiếu source,
chưa kết luận cần thêm bảng. Chưa tìm thấy Fixlab.txt theo đường dẫn lịch sử
trong workspace; không tự chốt chính sách từ những đoạn phiên âm chưa rõ.

Lượt này chỉ cập nhật kế hoạch/hướng dẫn; chưa sửa mã chức năng, chạy website,
build/bộ kiểm hoặc kết nối database. Đã kiểm tra diff, chín ràng buộc và liên
kết nội bộ; không đổi schema/dữ liệu, không stage/commit/push. FIXLAB-02–10
chưa được triển khai/nghiệm thu trong lượt bổ sung này. Giữ biên nhận phiên âm
và các thay đổi README đã có của chủ dự án.
<!-- fixlab-plan-20261205:end -->

<!-- fixlab-transcription-20261205:start -->
## Phiên âm Fixlab cục bộ — 05/12/2026

Theo yêu cầu riêng, chỉ phiên âm bản đầy đủ Fixlab.m4a dài 8 phút 18,987 giây;
không sử dụng hai phần cũ bị trùng. Kết quả UTF-8 có mốc thời gian tại workspace
`PHIEN_AM/Fixlab/Fixlab.txt`: 155 đoạn, 76 đoạn nhận dạng thiếu chắc chắn và 12
khoảng chưa có lời được đánh dấu để nghe đối chiếu. Đây là bản tự động, chưa
xác minh thủ công; không khẳng định chính xác hoàn toàn hoặc đủ mọi lời nói.
Dùng faster-whisper medium INT8 và small INT8 kiểm khoảng thiếu, CPU tuần tự,
môi trường công cụ riêng ngoài Git root. Chỉ tải gói/mô hình; tiến trình mở âm
thanh chặn mạng. UTF-8, thứ tự thời gian và hash nguồn đã kiểm. Không sửa mã
nguồn ứng dụng, cấu hình, schema, database hoặc chạy website/bộ kiểm đồ án.
Chỉ cập nhật hai README làm biên nhận công việc; không stage/commit/push.
RAM đầu 0,65 GiB, sau giải phóng 3,08 GiB, cuối 3,01 GiB; C/F trống đầu
99,73/44,17 GiB, cuối 99,19/41,99 GiB. Không còn tiến trình phiên âm khi bàn giao.
<!-- fixlab-transcription-20261205:end -->

<!-- login-database-recurrence-20261203:start -->
## Kiểm lại thông báo chưa kết nối dữ liệu khi đăng nhập — 03/12/2026

Ảnh mới là nhánh catch SqlException của POST Account/Login; chưa thể kết luận
mật khẩu sai. Lấy mẫu thực tế: RAM 0,37–0,42 GiB, SQL Server service vẫn Running,
chỉ một host người dùng PID16028 chạy artifacts tại5107; Open SQL timeout mã -2
sau 7109 ms, trước khi chạy SELECT1. C/F còn 91,28/43,10 GiB. Không dừng host,
SQL session hoặc sửa cấu hình để vượt lỗi; không build hay mở thêm Chrome.
Sau khi chủ dự án giải phóng RAM: Windows khả dụng1,55 GiB; Open45ms, SELECT1
32ms, COUNT Users16ms (366 tài khoản), không request blocking. SQL vẫn báo
physical memory low ở mẫu này, vì vậy chưa khẳng định tài nguyên đã ổn định lâu dài.
HTTP tuần tự trên chính host5107: đăng nhập/dashboard Admin147/920ms,
Student100/232ms, Lecturer97/219ms, Employer96/248ms; các trang profile/phân công/
doanh nghiệp/thực tập liên quan HTTP200, không timeout trong các phản hồi kiểm.
Dùng tài khoản được phép lưu cục bộ; không kiểm mật khẩu riêng của chủ dự án,
không reset mật khẩu, ghi nghiệp vụ, đổi schema/CommandTimeout hoặc chạy lại bộ
hồi quy. Không sửa mã nguồn trong lượt kiểm lại này. Giữ host người dùng đang chạy.
Bằng chứng HTTP mới tại workspace
`.qa/student-dashboard-timeout-20261203/http-before.json` (tên phase của runner
tái sử dụng; đây là lượt kiểm sau giải phóng RAM mới nhất). C/F sau giải phóng
91,06/43,10 GiB. Không stage/commit/push.
<!-- login-database-recurrence-20261203:end -->

<!-- student-dashboard-memory-20261203:start -->
## Timeout thống kê dashboard Student — 03/12/2026

Stack trace mới xác định `DashboardService.GetAsync` nhánh Student, khi dựng
bốn thẻ thống kê sau xác thực; không phải thông báo sai mật khẩu. Chưa xác định
SELECT nào trong năm CountAsync từ dòng42 vì log không kèm câu SQL/thời điểm.
Đầu lượt RAM0,55GiB, CPU22%, C/F91,28/43,10GiB. SQL lấy mẫu báo available422MiB,
`Available physical memory is running low`, `process_physical_memory_low=true`.
Không thấy transaction người dùng dang dở, blocking hoặc memory grant chờ;
request nền QUERY STORE ASYNC FLUSH/WRITELOG, blocking0, không phải importer.
Năm SELECT tương đương metric cho hồ sơ chủ dự án chạy12–68ms; SELECT1 43ms.
Không có bằng chứng cần sửa công thức/đếm hoặc thêm index/schema vào lượt này.

Runtime build web mặc định `System.GC.Server=true`; máy có16 logical CPU và
11,69GiB RAM, còn các host kiểm trước đặt `DOTNET_gcServer=0`. Đã bổ sung biến
GC này cho cả profile http/https Development trong Properties/launchSettings.json
để lệnh dotnet run cục bộ dùng Workstation GC. Program.cs ghi GC mode và số CPU
ở log Development, không ghi danh tính, mật khẩu/connection string/keys. Đây là
biện pháp giảm áp lực bộ nhớ cục bộ, chưa phải bằng chứng loại bỏ mọi timeout
khi Windows tiếp tục thiếu RAM. Không đổi cấu hình SQL Server hoặc CommandTimeout.
Tham chiếu Microsoft: https://learn.microsoft.com/en-us/dotnet/core/compatibility/deployment/9.0/envvar-precedence

Chủ dự án đã tự dừng host cũ. Build riêng web vào artifacts đạt 0 lỗi/0 cảnh báo
(16,99 giây). Chạy đúng `dotnet run` với profile http, xóa biến GC kế thừa trong
runner để kiểm chính cấu hình launchSettings; log xác nhận Workstation GC, 16 CPU.
Đăng nhập → dashboard HTTP tuần tự trên main: Admin 806/805 ms, Student 105/229 ms,
Lecturer 76/168 ms, Employer 115/244 ms. Profile và các trang phân công/doanh nghiệp/
thực tập liên quan trả HTTP200. Một Chrome, bốn vai trò tuần tự đạt 21/21 kiểm:
đăng nhập, dashboard, tiến độ, chặn truy cập chéo vai trò; không JavaScript error,
HTTP500 hoặc thao tác ghi nghiệp vụ. Log host cuối: 0 SQL command failure/timeout.
Đối chiếu SHA256 trước/sau 10 bảng main đạt, gồm Users, Students, Companies,
InternshipPositions, InternshipRounds, CourseEnrollments, CourseEnrollmentBatches,
InternshipApplications, InternshipPlacements và Notifications. Không sửa dữ liệu,
mật khẩu, schema, cấu hình SQL hoặc CommandTimeout. SQL sau kiểm không còn báo
process_physical_memory_low; đây là kết quả lấy mẫu, không bảo đảm hết timeout
nếu máy lại thiếu RAM. Working set host sau kiểm khoảng 194,7 MiB; không coi là
phép đo đối chứng trước/sau. RAM cuối 1,67 GiB; C/F trống 91,28/43,10 GiB.
Đã đối chiếu manifest và dừng riêng host/launcher tác vụ; cổng5107 trống khi bàn giao.
Chạy từ `F:\DO_AN_TOT_NGHIEP\source\DoAnTotNghiep`:
`dotnet run --no-build --no-restore --artifacts-path artifacts --launch-profile http`.
Mở http://localhost:5107; log phải có `Local runtime GC: Workstation`.
Checkpoint/diagnosis/runner tại workspace `.qa/student-dashboard-timeout-20261203`,
build log tại Git root `.qa/test-results/student-dashboard-timeout-20261203/build.log`.
Không chạy lại toàn bộ bộ kiểm, không reset DB/mật khẩu, không stage/commit/push.
<!-- student-dashboard-memory-20261203:end -->

<!-- allocation-navigation-20261203:start -->
## Sửa 404 khi lọc phân bổ sau khi xem trước — 03/12/2026

URL phản ánh: GET `/Admin/InternshipAllocation/Preview?roundId=5&...&lecturerId=1333`.
Sau POST Preview lỗi nhập liệu, controller hiển thị lại Index tại URL Preview;
form GET bộ lọc thiếu action nên gửi lại vào endpoint chỉ nhận POST và gặp404.
Đã đặt `asp-action="Index"` cho form lọc, thêm GET Preview chỉ chuyển về Index
và giữ các tham số đợt/tìm kiếm/trạng thái/doanh nghiệp/lớp/GV/trang. GET không
tạo bản xem trước hoặc xác nhận phân bổ; POST giữ CSRF, kiểm quyền và nghiệp vụ.
Tệp: `Areas/Admin/Controllers/InternshipAllocationController.cs`,
`Areas/Admin/Views/InternshipAllocation/Index.cshtml`; kiểm riêng tại
`tests/Gv08.Checks/AllocationNavigationChecks.cs`, mode
`--allocation-navigation-read-only`, dùng main TestServer với interceptor SELECT-only.
Đã build artifacts 0 lỗi/0 cảnh báo (31,03 giây), main TestServer SELECT-only
10/10 đạt; Chrome thực tế22/22 đạt, gồm URL cũ phục hồi200, giữ bộ lọc GV,
submit bộ lọc đúng Index, POST vẫn giữ CSRF, không tạo/xác nhận phân bổ bằng GET.
Kiểm kèm phản ánh Admin hiện chữ thô: bảy CSS có version đều HTTP200/text/css,
font và sidebar navy áp dụng đúng trong Chrome mới và sau reload; đã xem ảnh.
Không tái hiện mất CSS; request lỗi ban đầu từ trình duyệt người dùng chưa có
bằng chứng, không khẳng định do cache hoặc sửa static middleware theo suy đoán.
Host kiểm cuối0 SQL command failure/timeout. Dừng đúng host tác vụ3628 sau
đối chiếu manifest/PID/command/cổng;5107 trống. RAM cuối1,92GiB, C/F91,56/43,10GiB.
Chủ dự án chạy `dotnet run --no-build --no-restore --artifacts-path artifacts`
từ Git root rồi Ctrl+F5 tại `/Admin`; không mở trùng host. Bằng chứng/ảnh tại
workspace `.qa/allocation-navigation-20261203`, log tại `.qa/test-results/allocation-navigation-20261203`.
Không thay đối tác/chỉ tiêu/GPA, không tự xác nhận phân bổ hoặc chạy lại bộ hồi quy.
<!-- allocation-navigation-20261203:end -->

<!-- allocation-preview-review-20261203:start -->
## Phản ánh xem trước phân bổ nhưng vẫn chưa phân bổ — 03/12/2026

Ảnh người dùng: phương án Demo=true, 0/14 dòng hợp lệ; chế độ trình diễn chỉ
xem trước/xuất, không tạo bố trí chính thức. Đã kiểm main bằng SELECT nhỏ:
thực tập #5 có 0 InternshipPlacements còn hiệu lực; vị trí #2/HQC có quota5,
Approved nhưng AllocationEnabled=false; doanh nghiệp #14 PartnershipStatus=None,
VerificationStatus=Approved. Các doanh nghiệp #334/#338 cũng chưa thiết lập
hợp tác. Đây là điều kiện nguồn chưa sẵn sàng, không tự bật hợp tác hoặc quota.
Nút xem trước/kiểm tra lại không thay bước Confirm; Confirm chính thức tạo
PendingApproval, sau đó Employer phản hồi tại `/Employer/Allocations`.
Khi có căn cứ hợp tác/chỉ tiêu, Admin quản lý tại `/Admin/Partners`, bật vị trí
nhận phân bổ phù hợp đợt; tạo phương án không chọn trình diễn và xác nhận các
dòng đạt. Không tự tăng5 thành14 hoặc bỏ kiểm học vụ/GVHD. Dòng GVHD chưa liên
kết trong ảnh dùng nguồn dự kiến của chế độ Demo; phải đối chiếu luồng chính thức.
Một lần Open SQL timeout khi RAM0,95GiB; SELECT nhỏ sau đó đọc được. Không sửa
code/schema/data, không build/kiểm ghi hoặc dừng host người dùng29344.
<!-- allocation-preview-review-20261203:end -->

<!-- login-recheck-20261203:start -->
## Kiểm lại phản ánh SQL timeout khi đăng nhập — 03/12/2026

Chủ dự án xác nhận lỗi phát sinh khi đăng nhập. Đầu lượt RAM khả dụng 0,66 GiB,
CPU 16%, C/F 91,65/43,10 GiB. Host người dùng PID14448 đang chạy đúng artifacts
trên5107; không mở host thứ hai, không dừng/thay phiên người dùng.
Sau khi giải phóng RAM, HTTP tuần tự đăng nhập → dashboard bốn vai trò đạt:
Admin 151/255 ms, Student 61/94 ms, Lecturer 77/152 ms, Employer 85/216 ms.
Profile/phân công/doanh nghiệp liên quan trả HTTP200. Một Chrome, bốn context
tuần tự đạt 21/21: đăng nhập thật, dashboard, tiến độ, chặn truy cập chéo vai trò;
không JavaScript error/HTTP500 hoặc POST nghiệp vụ trong lượt này.

Lấy mẫu SQL: SELECT1 69 ms, không có blocking/session người dùng khác,
transaction chưa hoàn tất hoặc memory grant đang chờ tại thời điểm đo.
SQL ghi nhận các wait THREADPOOL/RESOURCE_SEMAPHORE/QUERY_COMPILE trong lịch sử;
các số cộng dồn này không chứng minh truy vấn cụ thể của lần lỗi vừa phản ánh.
Đoạn log Query10100/-2 thiếu SQL/route/timestamp, nên chưa xác định chính xác
SELECT gây lỗi đó. Chưa tái hiện lỗi sau khi RAM tăng 1,6–1,8 GiB; thiếu bộ nhớ
là yếu tố nghi ngờ có cơ sở, không kết luận chỉ từ stack trace.

Không sửa code, build lại, tăng timeout, đổi SQL Server, tắt verifier, reset
mật khẩu hoặc ghi nghiệp vụ để xử lý phản ánh này. Giữ website5107 cho người
dùng; chỉ đóng Chrome kiểm của tác vụ. Checkpoint và chẩn đoán private tại
workspace `.qa/course-list-timeout-20261203` (tên thư mục ban đầu theo trang
học phần vừa mở; phạm vi đã chuyển đúng sang đăng nhập sau khi người dùng làm
rõ). Không chạy lại Native/42 Chrome tuyển dụng/11 main read-only đã đạt.
Cuối lượt RAM 1,72 GiB, C/F 91,73/43,10 GiB; host14448 vẫn giữ cổng5107.
<!-- login-recheck-20261203:end -->

<!-- recruitment-review-20261203:start -->
## Tuyển dụng thực tập và thông báo — 03/12/2026

Đã chẩn đoán main bằng SELECT: có hai tin Approved, không có Pending/Rejected/
Closed. Tin #1 thuộc đợt #1 đã Closed, hết hạn 28/11/2026 23:59 và đủ chỉ tiêu.
Tin #2 “Kĩ Sư” của HQC (CompanyId/EmployerUserId 14), đợt #5/khoa #1,
doanh nghiệp hợp lệ nhưng hạn tin 02/12/2026 11:40 đã hết. Đợt #5 vẫn Open,
có 321 đăng ký chính thức, 318 đạt GPA/đúng phạm vi và ba thiếu GPA; chưa có
hồ sơ ứng tuyển tin #2. Gia hạn đợt không tự gia hạn từng tin tuyển.

Tin #2 duyệt 01/12/2026 23:46; tiếp nhận học phần 02/12/2026 22:38 (UTC+7),
sau hạn tin. Vì thế lúc duyệt chưa có người nhận đủ học vụ; luồng cũ chưa gửi
bổ sung. SQL có thông báo cho Admin/Employer, không có thông báo vị trí cho
Student. Không sửa số chuông, hạn tin hoặc dữ liệu để vượt điều kiện.

Đã sửa mã: thông báo nêu công ty/vị trí/hạn; Admin đếm Pending; Student thấy
lý do thiếu học vụ/đã ứng tuyển/đã phân công. Bổ sung Admin xem trước và xác
nhận gửi thông báo bổ sung, token 15 phút gắn người/tin/phiên bản/tập người nhận,
kiểm lại Serializable, chống trùng kể cả thông báo đã đọc, chặn tin hết hạn.
Không tự gửi bù từ GET hoặc bật worker. Không đổi schema, GPA, mật khẩu.

Build cuối web/Gv08.Checks đạt 0 lỗi/0 cảnh báo (23,51 giây). Native tuyển dụng
27/27 đạt, có kiểm CV riêng tư, tiếp nhận/từ chối và chống trùng. MainReadOnly
11/11 đạt, interceptor SELECT-only, học vụ 321/318 và số chuông khớp SQL.
Tin #1/#2 đọc 447/23 ms trong lượt này. Chrome tổng hợp 42 mục đạt qua các
checkpoint, đủ tạo/duyệt tin, nộp/tải CV, từ chối/tiếp nhận, thông báo kết quả,
chuông, desktop/mobile và biểu mẫu bị chặn khi đã phân công. Chrome main
32/32 đạt, chỉ đọc; POST đăng nhập đến trang tuyển dụng Admin 2.991 ms,
Employer 459 ms, Student 585 ms (mỗi vai trò một lượt, không phải benchmark).
Host main cuối không có SQL command failure/timeout. SHA256 10 bảng liên quan
trước/sau giống nhau, gồm cả Users/Students/Companies/Notifications và các bảng
tin, đợt, học phần, hồ sơ/phân công. Main không có POST nghiệp vụ.
RAM có lúc 0,65–1,07 GiB nên guard đã chặn; trước build cuối 2,37 GiB,
sau kiểm 1,90 GiB. C/F cuối 91,83/43,10 GiB. Hai lượt chẩn đoán
có timeout; tách SELECT nhỏ đo lại 22/46/237 ms (SELECT1/tin/tổng đợt), không
thấy request/blocking còn chạy tại mẫu sau. Không tăng timeout hoặc đổi SQL.

Chi tiết từng tin, mốc thời gian và hướng dẫn trải nghiệm:
`source/DoAnTotNghiep/docs/internship-recruitment-review-20261203.md` (workspace)
hoặc `docs/internship-recruitment-review-20261203.md` (Git root).
Kiểm riêng: `scripts/check-recruitment.ps1 -Mode Native`, `-Mode MainReadOnly`,
`-Mode Browser`. Native chỉ dùng DB tổng hợp hiện có, hồ sơ/chương trình tổng
hợp đã có và checkpoint `.qa/test-results/recruitment-20261203`; không seed/
reset hoặc tạo DB/tài khoản. Main chỉ đọc. Host kiểm Chrome là loopback tạm,
chỉ dùng DB tổng hợp và đã dừng; không mở lại demo5117. Host main kiểm ở5107
cũng đã dừng, cổng trống để chủ dự án tự chạy từ Git root:
`dotnet run --no-build --no-restore --artifacts-path artifacts`.
Tin thật #2 vẫn cần doanh nghiệp sửa hạn có căn cứ và Admin duyệt lại nếu
tiếp tục tuyển; không tự thay hạn/gửi bù. Không stage/commit/push, không chạy
lại các kiểm toàn hệ thống đã đạt. Chi tiết và giới hạn số đo có trong tài liệu.
<!-- recruitment-review-20261203:end -->

<!-- internship-position-ui-20261203:start -->
## Giao diện chi tiết tin tuyển thực tập — 03/12/2026

Thiết kế lại trang Position dùng chung cho Admin/Student/Employer theo màu
navy–mint hiện có: tiêu đề, doanh nghiệp và trạng thái ở phần đầu; nội dung
công việc/yêu cầu/quyền lợi tách rõ; đợt, địa điểm, hạn nộp và chỉ tiêu ở cột
bên. Điều kiện học vụ đầy đủ nằm trong phần mở rộng bằng chuột/bàn phím.
Hiển thị riêng thông báo tin đã hết hạn; giữ điều kiện ứng tuyển phía server.
Không sửa nội dung tin, lịch, chỉ tiêu, hồ sơ, schema hoặc dữ liệu nghiệp vụ.

Tệp: `Features/Internship/Views/Internships/Position.cshtml`, `_Nav.cshtml`,
`wwwroot/css/internship-position.css`. Header gọn chỉ áp dụng trang chi tiết;
các trang khác giữ header hiện hành. Bố cục co về một cột trên màn hình nhỏ.
Build web bằng artifacts đạt 0 lỗi/0 cảnh báo (33,52 giây), không chạy lại
hồi quy toàn hệ thống. C/F trước build 94,80/43,10 GiB; RAM 1,32 GiB.
Lượt đầu Chrome bị guard RAM chặn; đã tiếp tục trong kiểm tuyển dụng cùng ngày.
Đã xem ảnh thực tế và kiểm desktop/mobile, không tràn ngang, mở rộng điều kiện
bằng bàn phím và liên kết quay lại; xem 42 kiểm tổng hợp/32 kiểm main phía trên.
Đã dừng riêng host kiểm UI của tác vụ, cổng 5107 trống để chủ dự án tự chạy.
Từ Git root: `dotnet run --no-build --no-restore --artifacts-path artifacts`.
Checkpoint: workspace `.qa/position-ui-20261203`; tái sử dụng build hiện có.
<!-- internship-position-ui-20261203:end -->

<!-- login-emergency-20261203:start -->
## Khắc phục khẩn cấp timeout đăng nhập/dashboard — 03/12/2026

Đã tạm dừng cấp lại mật khẩu, bổ sung dữ liệu và chức năng khác theo yêu cầu
buổi báo cáo. Dùng main DO_AN_TOT_NGHIEP; không reset/tạo DB, không xóa doanh
nghiệp, đổi mật khẩu, tăng CommandTimeout, sửa SQL Server hoặc nới verifier.

Chẩn đoán: một host cũ từ bin giữ cổng5107; không có session nhập doanh nghiệp,
blocking session hoặc transaction dang dở khi lấy mẫu. RAM đầu1,82 GiB, CPU6%,
C/F94,82/43,11 GiB. SELECT1 61ms, Users theo PK11ms; sau sửa14/7ms. Cached
plan cho truy vấn tiến độ trên dashboard ghi max25.231ms, memory grant13.344KiB;
truy vấn đối chiếu học phần max25.038ms, grant8.744KiB. SQL có lịch sử chờ
RESOURCE_SEMAPHORE/QUERY_COMPILE, phù hợp tình trạng RAM thấp trước đó; không
có bằng chứng import doanh nghiệp đang giữ khóa. AccountService/login và kiểm
cookie vẫn kiểm đủ quyền/hồ sơ/thu hồi phiên; plan xác thực không có memory grant,
thực thi SQL dưới4ms ở lần đo, không sửa cơ chế này để che timeout.

Tái hiện bổ sung bằng Chrome đã xác định chính xác điểm trả lại trang đăng
nhập: POST login302 thành công, nhưng SELECT kiểm Account.Lock/Account.Update
trong AccountCookieEvents timeout30–35giây; SQL lúc đó báo
process_physical_memory_low=true. Các lượt sau cũng có request kiểm phiên nền
timeout khi RAM sát1GiB. Vì vậy không kết luận chỉ từ HTTP tuần tự hoặc coi
thông báo đăng nhập thất bại là sai mật khẩu. Không có session import doanh
nghiệp/transaction treo lúc lấy mẫu; waits lịch sử không chứng minh có khóa hiện hành.

Bản cuối sửa thêm AccountCookieEvents: một projection scalar lấy trạng thái,
vai trò, hồ sơ và kết quả audit thu hồi trong cùng truy vấn; không tải collection
vai trò hay toàn bộ hồ sơ, không lượt audit riêng. Chỉ các endpoint static công
khai đã được đánh dấu bởi MapStaticAssets mới không đọc account/audit SQL;
ảnh/CSS công khai không tạo bão kiểm phiên. Không miễn kiểm controller theo
tiền tố đường dẫn, không cache quyền và không cho qua khi SQL lỗi. Program.cs
và Security/PublicStaticAssetEndpoint.cs bổ sung đúng metadata này.

Đã sửa truy vấn tại ExecutionProgressService: projection đúng trường cần dùng,
không tải PasswordHash/hồ sơ User đầy đủ, không join collection Role để nhân
dòng; preload đợt khóa luận một lần thay truy vấn trong vòng lặp mỗi sinh viên.
Dashboard lấy cùng kết quả thẩm định nhưng bỏ danh mục lọc không hiển thị.
SqlCourseEnrollmentSource tách truy vấn join rộng thành các tập nhỏ theo đợt,
giữ snapshot chương trình/tín chỉ/căn cứ và cache trong request. Plan tiến độ
mới xin4.984KiB (giảm khoảng63%), lần đo26,63ms; không tăng RESOURCE_SEMAPHORE
trong khoảng kiểm sau sửa. Không dùng cache đăng nhập/điểm để bỏ kiểm nghiệp vụ.

Build web/Gv03 0 lỗi/cảnh báo. **21 kiểm MainReadOnly đạt**, so toàn bộ hợp
đồng đối chiếu trước/sau, summary/full progress bốn vai trò và hash bản ghi gốc.
Đăng nhập HTTP thực tế đủ bốn vai trò; lượt ổn định sau khởi động:

| Vai trò | POST đăng nhập | Dashboard |
|---|---:|---:|
| Admin |130ms|196ms|
| Student |129ms|73ms|
| Lecturer |117ms|50ms|
| Employer |142ms|113ms|

Các số trên đo HTTP thực tế trên binary cuối sau warm-up. Bản trung gian từng
có Admin dashboard khởi động đầu6.965ms; không phải số của binary cuối và
không dùng để cam kết hiệu năng trong mọi điều kiện RAM. **24 GET nghiệp vụ**
đều200: hồ sơ, phân công, tiến độ, sinh viên, danh sách học phần, đợt khóa luận,
doanh nghiệp, tuyển dụng/ứng tuyển/tiếp nhận. Log bản mới chưa có failed command
hoặc timeout SQL trong lượt HTTP cuối. **32 kiểm RAM xác thực/static asset**
đạt: publicassets0SQL, privateavatar/trang nghiệp vụ vẫn kiểm quyền, khóa tài
khoản và audit thu hồi vẫn chặn, Employer Pending không được tiếp tục dùng.
**21 kiểm Chrome cuối đạt**, một browser và bốn vai trò tuần tự; mốc log
trước/sau không thêm failed SQL command hoặc lỗi JavaScript/request500.
Giữ các log timeout ở lượt trước làm bằng chứng, không xóa hoặc báo chúng
chưa từng xảy ra. RAM trước lượt Chrome cuối1,62GiB, cuối1,53GiB; CPU đầu5%,
C/F94,81/43,10GiB. SELECT1/Users_PK cuối6/4ms. Giữ bộ nhớ khả dụng khi trình
diễn; lượt Chrome với RAM gần1GiB đã tái hiện lỗi do SQL thiếu bộ nhớ.
SHA256 tổng hợp trước/sau xác nhận toàn bộ Users (kể cả mật khẩu), Students,
Companies và CourseEnrollments không đổi; schema giữ nguyên. Không tự dừng SQL
session, không chạy lại bộ hồi quy toàn hệ thống, không stage/commit/push.

Chủ dự án đã tự dừng host cũ. Bản artifacts đã khởi động và kiểm trên5107;
sau kiểm đã dừng riêng host tác vụ PID11808 theo lựa chọn chủ dự án; cổng5107
đã xác minh trống. Chủ dự án chạy từ
`F:\DO_AN_TOT_NGHIEP\source\DoAnTotNghiep`:
`dotnet run --no-build --no-restore --artifacts-path artifacts`.
Không chạy thêm lệnh khi cổng đã có host. Bằng chứng riêng workspace
`.qa/login-recovery-20261203`; build/log tại Git root
`.qa/test-results/login-recovery-20261203`. File đổi: ExecutionProgressService.cs,
ExecutionProgressService.Rows.cs, SqlCourseEnrollmentSource.cs và
ExecutionProgressViewComponent.cs; kiểm tests/Gv03.Checks/LoginEmergencyReadOnly.cs.
Kiểm bổ sung tests/Gv03.Checks/AuthResourceChecks.cs; không chạy456 hồi quy.
<!-- login-emergency-20261203:end -->

## Kiểm tra phản ánh đăng nhập sinh viên — 03/12/2026

Đã kiểm chỉ đọc đúng hồ sơ được yêu cầu: tài khoản đang hoạt động, có hồ sơ
và quyền Student. Hash toàn bộ giá trị bảng Users khớp backup trước phân
công, gồm PasswordHash; tác vụ phân công không đổi mật khẩu. Hồ sơ thuộc
sheet TaiKhoanDaCo trong file bàn giao, ghi “Giữ nguyên mật khẩu hiện tại”,
không phải mật khẩu mới. Email người dùng cung cấp đã khớp chính xác.
Chủ dự án đã đồng ý cấp lại mật khẩu riêng qua chức năng Admin; không cần
xin lại xác nhận. Lượt đối chiếu trước thao tác bị SQL timeout, chưa gửi POST
cấp lại/chưa có file bàn giao, mật khẩu hiện tại chưa đổi. RAM gần nhất
0,44 GiB; tiếp tục lệnh có phạm vi khi SQL/tài nguyên ổn định. Checkpoint
workspace `.qa/gv03-cohort-fix-20261203/student-login-diagnosis.json`, runner
`.qa/system-acceptance-20261202/reissue-owner-student.ps1 -OwnerAuthorized`.
Không khởi động/dừng website của người dùng, không đổi cấu hình SQL.

<!-- gv03-cohort-fix-20261203:start -->
## Triển khai phân công chính thức: sửa ràng buộc khóa — 03/12/2026

Chủ dự án đã phê duyệt bản sửa một predicate trong TR_GV03_Assignments;
không cần duyệt lại. Thực tập #5 đã lưu **318 phân công chính thức: 158 theo
PDF và 160 tự động**, trong danh sách 321 K63. Ba thiếu GPA giữ nguyên đăng
ký, chưa phân công. Đúng cặp sinh viên/giảng viên PDF chủ dự án yêu cầu đã
được kiểm chứng. 21 GV cùng khoa giữ định mức 20, không vượt quota/ghi đè.
Khóa luận #2 giữ 321 đăng ký và trạng thái Draft, chưa phân công sớm.

Đã đạt **11/11 kiểm Native SQL** cho lỗi nhãn lớp/mã khóa và các trường hợp
sai chương trình, thiếu/thấp GPA, khóa tài khoản, vượt quota, thời điểm tương
lai, xóa phân công. Giữ toàn bộ 40 bảng kiểm thử sau rollback. Đã backup main
hiện hành COPY_ONLY/CHECKSUM/VERIFYONLY, hash đủ 41 bảng và bảo vệ tệp/keys.
Đã dùng chính backup mới để phục hồi trên database phục hồi hiện có, kiểm
CHECKDB và diễn tập bản sửa đạt; không tạo/reset database kiểm thử tổng hợp.

Đã áp dụng riêng trigger trên DB tổng hợp: fingerprint chính xác
8FE0F0EA…BB1A36F; dữ liệu giữ nguyên. Fingerprint main sau diễn tập là
513A26E4…6C78FAE. **Main Apply và Verify đã đạt**, giữ đủ 41 bảng, tệp/keys,
metadata và CHECKDB. Web/Gv03 build 0 lỗi/cảnh báo, MainReadOnly **17/17** đạt.
Verifier chỉ nhận hai fingerprint mới chính xác; không giữ fallback cũ.
Lệnh vận hành gọi đúng Preview/Confirm của SupervisionService đã build và
thực hiện xong, đối chiếu hash từng bản ghi gốc trên toàn bộ 41 bảng; chỉ
cho thay đổi trường phân công/rowversion, lan truyền phân công hợp lệ và
thêm audit/thông báo. Không sửa GPA, chương trình, lớp hoặc thông tin cá nhân.
Sau lưu, MainReadOnly **17/17**, metadata/tệp/keys và CHECKDB tiếp tục đạt.
Website artifacts đã kiểm tại **http://localhost:5107**, HTTP200. Sau kiểm
đã dừng riêng host do tác vụ mở (PID3184) để chủ dự án tự chạy. Từ Git root,
dùng `dotnet run --no-build --no-restore --artifacts-path artifacts` để nạp
đúng binary đã kiểm. Quy ước bàn giao: tác vụ được chạy web để làm/kiểm thử,
xong phải dừng phiên do mình mở, không đóng phiên của người dùng. Chrome
**30/30** đạt: số liệu 321/318/318/3, nhãn Chính thức, cặp PDF, tìm kiếm,
desktop 1920×1080/mobile 390×844 và quyền Admin của bốn vai trò; không business POST
trong lượt Chrome. Năm ảnh thực tế được giữ riêng tại thư mục biên nhận.
RAM trước Chrome 1,63 GiB; C/F trống 94,83/43,11 GiB, giữ dự trù 20 GiB.

SQL `database/deployment/20261203_GV03_CohortIdentity.sql`; runner
`scripts/deploy-gv03-cohort-identity.ps1`, riêng tác vụ này, không gọi lại
MainApply GV-07. Checkpoint/backup/biên nhận được bảo vệ tại workspace
`.qa/gv03-cohort-fix-20261203`; proof kiểm SQL tại Git root
`.qa/test-results/cohort-fix-20261203`. Không chạy lại Main Apply/backup/rehearsal.
`scripts/confirm-main-supervision.ps1 -OwnerAuthorized` là lệnh vận hành đã
thực hiện; không gọi lại để thử. Bản ghi xác nhận từng nguồn và biên nhận
cuối giữ checkpoint để không lặp tác vụ. Trang vận hành:
`/Admin/Supervision?module=Internship&roundId=5`. Khung đối chiếu nguồn
roundId=0 tiếp tục là nguồn dự kiến, không thay cho trạng thái đợt chính thức.
Giữ ba thiếu GPA và khóa luận #2 Draft. Không tắt trigger hoặc nới verifier.
Không stage/commit/push. Các ghi chú chờ phê duyệt ở dưới là lịch sử.
<!-- gv03-cohort-fix-20261203:end -->

<!-- lecturer-profile-edit-20261203:start -->
## Mở rộng chỉnh sửa hồ sơ giảng viên — 03/12/2026

Theo yêu cầu chủ dự án, `/Account/EditProfile` cho giảng viên cập nhật họ tên,
email đăng nhập, số điện thoại, học vị và chuyên môn; ảnh đại diện tiếp tục
dùng chức năng hiện có. Các vai trò khác giữ phạm vi sửa hồ sơ hiện hành.
Mã giảng viên, khoa, vai trò và hạn mức hướng dẫn tiếp tục do Admin quản lý.
Không đổi schema, phân công, GPA hoặc dữ liệu hồ sơ main trong lượt này.

Đổi email cần mật khẩu hiện tại và email không trùng; lưu thành công yêu cầu
đăng nhập lại bằng email mới với mật khẩu cũ. Các phiên đăng nhập và liên kết
khôi phục đã cấp trước lần đổi email bị thu hồi. Hồ sơ giảng viên kiểm phiên
bản, lưu trong transaction và ghi audit trước/sau, không ghi mật khẩu/hash.

Đã build web + Profile.Checks vào artifacts: 0 lỗi, 0 cảnh báo. Bộ kiểm hồ sơ
SQLite RAM/TestServer đạt **192/192**, bao gồm **33** kiểm riêng cho luồng mới.
Không kết nối/ghi SQL main, không chạy lại 456 hồi quy. Kiểm Chrome đang chờ
RAM đạt guard 1,2 GiB (lần gần nhất 1,01 GiB); chưa có kết quả Chrome của bản mới.
Đã đo trước build cuối: RAM 1,27 GiB, ổ C 95,14 GiB, F 44,16 GiB trống;
kết quả/lệnh/checkpoint và resume-chrome.ps1 tại
`.qa/test-results/profile-20261203`.

File ứng dụng: AccountController, AccountProfileService, PasswordRecoveryService,
AccountViewModels, EditProfile.cshtml, _RoleProfile.cshtml trong Features/Account.
Website 5107 hiện là phiên người dùng từ bin cũ; chủ dự án tự nạp artifacts bằng
`dotnet run --no-build --no-restore --artifacts-path artifacts` sau khi dừng
phiên cũ, không chạy hai phiên cùng cổng. Chưa tự stage/commit/push.
<!-- lecturer-profile-edit-20261203:end -->

<!-- supervision-ui-scope-20261202:start -->
## Trang phân công ưu tiên đợt chính thức — 02/12/2026

Cập nhật vận hành: đã khởi động lại riêng website 5107 theo yêu cầu chủ dự
án, dùng binary artifacts hiện có; trang đăng nhập HTTP 200. Không build
hoặc đổi cấu hình/database. Biên nhận cục bộ `last-owner-restart.json` trong
workspace `.qa/system-acceptance-20261202`; không chạy thêm phiên trùng cổng.

Đã sửa `/Admin/Supervision`: khi URL không chọn đợt, mở đợt chưa đóng có
danh sách đã tiếp nhận của đúng học phần (main hiện thực tập #5, khóa luận
#2). URL chọn rõ roundId=0 vẫn giữ phần đối chiếu PDF, không tự xác nhận
nguồn hoặc gợi ý thành phân công. Giữ nguyên route/tham số MVC hiện có.

Đợt thật chỉ liệt kê sinh viên trong đăng ký Enrolled của đợt, thay cho mọi
tài khoản cùng khoa. Thẻ số liệu tính toàn đợt: **321 đã tiếp nhận, 318 đủ
điều kiện học vụ, 0 đã phân công, 321 chờ phân công**; lọc/tìm không đổi các
số tổng. Giữ ba thiếu GPA với đúng lý do. Bỏ banner phạm vi trình diễn khỏi
đợt thật, dùng thẻ trắng/navy/mint và liên kết tới danh sách học phần; đợt
Draft có hướng dẫn riêng. Phần PDF chỉ hiện thống kê nguồn, không hiện thẻ
0 chính thức gây nhầm lẫn; giữ nguyên thông tin lịch sử/giảng viên nguồn.

Build web/Gv03 đạt 0 lỗi/cảnh báo. Kiểm MainReadOnly có phạm vi **17/17**
đạt: số liệu, mặc định đợt, tìm sinh viên, nguồn PDF, thiếu GPA, quyền Admin;
SQL interceptor chỉ SELECT, không thêm audit. Chrome bản mới **29/29** đạt:
desktop 1920, mobile 390px không tràn ngang, số liệu/tìm kiếm/PDF/đợt trống
và quyền bốn vai trò; không lỗi JS hoặc business POST. Kiểm bổ sung đổi học
phần **6/6**: không gửi mã đợt của học phần trước, tải đúng #5/#2 và giữ số
liệu. Bốn ảnh desktop/mobile đã mở kiểm nội dung. Website 5107 đã nạp binary artifacts
mới; chỉ thay phiên do tác vụ tạo, không đóng ứng dụng người dùng/demo.

Không thay trigger, schema verifier, lịch/trạng thái đợt, GPA, định mức hoặc
dữ liệu học phần. Phân công vẫn 0 do lỗi predicate khóa trong trigger đang
chờ duyệt riêng; bản giao diện không thay cho sửa nghiệp vụ này. Không
chạy lại 456 hồi quy, reset DB hoặc stage/commit/push. File đổi: controller,
SupervisionService, view model, view Index, `supervision.css` và `supervision.js`; kiểm đọc
`tests/Gv03.Checks/SupervisionReadOnly.cs`, bằng chứng workspace
`.qa/official-k63-20261202/supervision-ui-*`.
Kiểm sau cùng: 41 bảng giữ toàn bộ bản ghi gốc; 642 đăng ký/21 quota thực
tập đã được duyệt giữ nguyên, không thêm dữ liệu nghiệp vụ trong lượt UI.
Full fingerprint vẫn C99C1C31…B4927F6, 40 bảng nghiệp vụ/369 cột/22 trigger/
một sequence + sysdiagrams. Main HTTP 200; demo 5117 đóng. RAM cuối 1,40 GiB,
C/F 95,85/44,63 GiB. Giữ output Debug hiện hành của web/Gv03 trong artifacts
để có thể chạy tiếp kiểm đọc; không tạo thêm bộ output ngày hoặc bản demo.
<!-- supervision-ui-scope-20261202:end -->

<!-- official-k63-20261202:start -->
## Tiếp nhận chính thức 321 K63 trên main — 02/12/2026

Chủ dự án chọn toàn bộ 321 K63 và xác nhận định mức 20 sinh viên/GV/học phần
cho hồ sơ thật. Đã tiếp nhận qua biểu mẫu chính: thực tập #5/scope #9,
batch #1; khóa luận #2/scope #10, batch #2, mỗi danh sách 321 người. Tổng
642 đăng ký, đúng chương trình #1; mỗi học phần 318 GPA hợp lệ, ba thiếu
GPA giữ tên nhưng chưa được phân công. Không nhập K62/TEST. Căn cứ lưu đúng
quyết định chủ dự án, không tự tạo số hiệu văn bản của nhà trường.

Đã áp dụng định mức 20 cho đúng 21 giảng viên cùng khoa thực tập #5; một
giảng viên khác khoa giữ nguyên. Năm khác biệt tên PDF/hồ sơ được chủ dự
án xác nhận cùng sinh viên theo mã, đã giải quyết Issue nguồn dự kiến và
lưu audit #11120; họ tên/GPA SQL không đổi, giữ bản gốc mã hóa.

**Phân công chính thức còn bị chặn, chưa có dòng gán GVHD được ghi.**
Preview PDF ban đầu 153 dòng đạt; Confirm rollback vì trigger
`TR_GV03_Assignments` so `Classes.CohortYear=K63` với
`TrainingCohorts.CohortCode=0001`. Cả 321 đã ánh xạ đúng chương trình #1
thuộc khóa tên K63, nhưng điều kiện chuỗi cũ chặn. Không sửa lớp/mã khóa,
tắt trigger hoặc bỏ verifier để làm qua. Đã chuẩn bị bản sửa duy nhất
predicate này sang khóa ngoại chương trình/khóa, **chưa chạy DDL**.
[Bản thay đổi để duyệt](docs/gv03-cohort-identity-fix-review-20261202.md).

Sau khi sửa guard được duyệt/kiểm chứng, tiếp tục đúng checkpoint: PDF
158 hồ sơ đủ điều kiện, rồi tự động 160; giữ ba thiếu GPA. Khóa luận #2
còn Draft nên giữ lịch/trạng thái, chưa đặt quota hoặc phân công sớm.
Không tiếp nhận lại hai danh sách hoặc tạo thêm chương trình/đợt.

Đã kiểm hash bản ghi gốc của 41 bảng sau thao tác: giữ nguyên; chỉ thêm
enrollment/batch/quota/audit được phép. Full schema fingerprint vẫn
C99C1C31…B4927F6, 40 bảng nghiệp vụ/369 cột/22 trigger/1 sequence và
sysdiagrams. RAM cuối 1,24 GiB; C/F 95,34/45,08 GiB. Không build/reset DB,
chạy lại suite, mở demo, stage/commit/push. Bằng chứng/checkpoint tại
workspace `.qa/official-k63-20261202`; các đoạn main=0 bên dưới là lịch sử.
<!-- official-k63-20261202:end -->

<!-- pdf-supervision-fixed-20261202:start -->
## Đã sửa 10 liên kết giảng viên theo PDF — 02/12/2026

Theo yêu cầu “sửa cho đúng”, đã đối chiếu đúng mã sinh viên trong PDF
INF31062 và gắn 10 dòng School có LecturerId=NULL sang tài khoản hoạt động
Võ Đức Quang #1333, gồm Lê Văn Bằng (225748020110181, dòng 105/trang 3).
Hash PDF khớp nguồn đã lưu. Không đổi 329 dòng còn lại, Source/Issue/trạng
thái/metadata của bản phân công; giữ bản gốc mã hóa trước sửa, thay file
nguyên tử và kiểm round-trip/hashes. Không tự tăng quota hay đổi 15 dòng
bổ sung cũ, nên bộ lọc thầy Quang hiện có 25 dòng dự kiến, 10 thuộc PDF.

Đã lưu đúng một audit append-only `GV03.PdfLecturerReconciled` #11096.
Đối chiếu hash toàn bộ 41 bảng: mọi bản ghi gốc/audit cũ giữ nguyên, SQL
chỉ thêm biên nhận sửa liên kết; không thay GPA, tài khoản, lớp/ngành, nhóm,
đợt, quota, điểm hoặc đăng ký học phần. Main vẫn 0 CourseEnrollments;
sửa liên kết nguồn không tự cấp quyền tham gia/phân công chính thức.

Chrome website main đạt **13/13**: bộ lọc đúng giảng viên và tìm mã sinh viên
hiện Lê Văn Bằng dưới Võ Đức Quang ở cả thực tập và khóa luận, nguồn School
PDF và trạng thái Dự kiến giữ nguyên; không lỗi JS hoặc business POST.
Full schema verifier giữ fingerprint C99C1C31…B4927F6, không DDL/giảm guard.
Website main đã mở lại từ binary artifacts sẵn có khi cổng 5107 trống,
HTTP 200; demo 5117 không mở lại. Không build hoặc chạy lại suite đã đạt.
RAM sau kiểm 2,06 GiB; C/F 95,43/45,09 GiB. Backup mã hóa, snapshot,
biên nhận và hai ảnh thật ở workspace `.qa/pdf-quang-reconciliation-20261202`;
runner có checkpoint trong `.qa/system-acceptance-20261202`.
Không stage/commit/push. Mục chẩn đoán bên dưới ghi trạng thái trước sửa.
<!-- pdf-supervision-fixed-20261202:end -->

<!-- pdf-supervision-diagnostic-20261202:start -->
## Đối chiếu phân công PDF và bộ lọc Võ Đức Quang — 02/12/2026

Đã đọc đúng PDF INF31062, trang 3/dòng 105: mã 225748020110181 thuộc thầy
Võ Đức Quang. Hash PDF khớp SourceHash của bản phân công mã hóa đang lưu.
Bản nguồn có 177 sinh viên: 167 dòng đã liên kết đúng tài khoản giảng viên
đang hoạt động; 10 dòng của thầy Quang còn LecturerId=NULL, gồm sinh viên
này (StudentId=115). Khi nhập trước đây có hai tài khoản cùng tên nên hệ
thống để chờ đối chiếu, không tự chọn. Tài khoản trùng #13 đã được xóa theo
phê duyệt, tài khoản hoạt động #1333 giữ nguyên, nhưng kho phân công dự kiến
chưa được cập nhật lại. Không phải PDF thiếu tên hoặc sinh viên bị xóa.

Ảnh đang chọn đợt PDF dự kiến (roundId=0): lọc giảng viên theo LecturerId
1333 chỉ hiện 15 dòng DemoAuto gắn tài khoản này, bỏ 10 dòng School chưa có
LecturerId. Main hiện 0 CourseEnrollments/0 phân công GV03 chính thức; tên
và trạng thái Enrolled trong nguồn PDF không thay biên nhận tiếp nhận học phần.
Cần đối chiếu riêng 10 liên kết PDF với tài khoản #1333; chưa thực hiện sửa
kho dự kiến, thêm đăng ký, tự phân công hoặc đổi GPA trong lượt chẩn đoán này.
167 dòng còn lại đã kiểm tài khoản/hồ sơ/tên nguồn: 0 mất sinh viên, 0 giảng
viên thiếu/khóa, 0 sai tên. Chỉ đọc SQL và giải mã cục bộ, không mở demo,
build, reset DB hoặc commit/push. Bằng chứng cục bộ ở workspace
`.qa/system-acceptance-20261202/pdf-supervision-diagnostic.json`.
<!-- pdf-supervision-diagnostic-20261202:end -->

<!-- startup-sql-timeout-20261202:start -->
## SQL timeout khi khởi động — chẩn đoán 02/12/2026

Lỗi SQL -2 tại `Stage3SchemaVerifier.VerifyAsync` xảy ra khi RAM khả dụng
0,74 GiB; SQL Server vẫn Running, mở kết nối được nhưng truy vấn đọc cũng
timeout. Sau khi chủ dự án giải phóng RAM lên 1,59 GiB, `SELECT 1` đạt 10 ms;
đúng MetadataSql của verifier đạt 1.040 ms, fingerprint main
`C99C1C31328874D9A16DA0AC46C4881DB8A0BF4EA45695FEFCBD10634B4927F6`.
Giữ nguyên timeout 30 giây, hai baseline và toàn bộ cơ chế bảo vệ.
Không sửa cấu hình SQL Server, tắt Stage3, build lại hoặc ghi dữ liệu SQL.

Phiên main PID 2292 vẫn giữ cổng 5107; trang đăng nhập trả HTTP 200. Mở
`http://localhost:5107/Account/Login`, không chạy thêm một phiên cùng cổng.
Nếu muốn tự khởi động lại, Ctrl+C trong đúng terminal của phiên cũ trước.
Ứng dụng kiểm schema trước khi bind cổng, nên timeout SQL có thể xuất hiện
trước thông báo trùng cổng. Demo 5117 vẫn đã gỡ.
C/F khi kiểm: 92,84/45,09 GiB. Chỉ chẩn đoán có phạm vi, không chạy lại suite.
Log sạch thông tin bí mật và runner metadata lưu tại workspace
`.qa/system-acceptance-20261202/sql-startup-current.json` và
`diagnose-startup-schema.ps1`. Không stage/commit/push.
<!-- startup-sql-timeout-20261202:end -->

<!-- demo-retired-20261202:start -->
## Đã gỡ website demo riêng — 02/12/2026

Theo yêu cầu chủ dự án, đã dừng host demo 5117 và vô hiệu hóa launcher mở lại.
Chỉ dùng website chính `http://localhost:5107` với tài khoản/hồ sơ thật.
Đã xóa 535 binary DLL/PDB/EXE tái tạo được của hai output AcceptanceDemo,
giải phóng 754,78 MiB. Không dừng main, sửa nghiệp vụ hoặc xóa dữ liệu SQL.
Kiểm sau dọn: main PID 2292/HTTP 200, cổng 5117 đã đóng; C/F còn
92,85/45,09 GiB. Không build hoặc chạy lại bộ kiểm thử nghiệp vụ.
Database kiểm thử dùng chung, fixture, phiếu/biên nhận, tệp, keys, cấu hình,
tài khoản bàn giao và bằng chứng được giữ để bảo toàn lịch sử.

Các kết quả/đường dẫn demo bên dưới chỉ là lịch sử kiểm thử; cổng 5117 không
còn hoạt động. Kết quả demo không được tự chuyển thành học phần/điểm thật.
Căn cứ tiếp nhận danh sách trên main vẫn chờ chủ dự án cung cấp/xác nhận.
Không stage/commit/push. Manifest dọn và trạng thái gỡ lưu cục bộ trong
`.qa/system-acceptance-20261202` tại workspace.
<!-- demo-retired-20261202:end -->

<!-- demo-workflow-20261202:start -->
## Bộ trình diễn 22 giảng viên / 321 sinh viên — 02/12/2026

Đã tiếp tục theo xác nhận phương án bổ sung tổng hợp trong DB dùng chung;
các đoạn chờ cấp quyền bổ sung bên dưới là lịch sử. Không tạo/reset DB hoặc
sao chép dữ liệu thật; main không tiếp nhận danh sách minh họa.

Đã có **22 giảng viên, 321 sinh viên cùng khoa**, 321 đăng ký mỗi học phần,
**318 đủ GPA được phân công, ba thiếu GPA giữ nguyên**. **22 đề tài đã duyệt,
84 nhóm/318 thành viên đã ghép**, giữ GVHD học phần và quota nhóm cũ;
**318 placement Active** qua tuyển dụng/phân bổ và Employer tiếp nhận.
Nhóm mẫu bốn sinh viên đủ nhật ký/báo cáo/thẩm định, phiếu hai học phần riêng,
hội đồng/biên bản, công bố và tổng hợp theo tín chỉ đúng chương trình.
Các nhóm khác còn trạng thái thực hiện; không khẳng định tất cả đã hoàn tất.
Trọng số khóa luận 30/20/50 mang nhãn **KIỂM THỬ**, không phải quy định trường.

Sửa lỗi nhóm có GVHD GV-03 bị chặn nguyện vọng/ghép, giữ đúng phân công và
không đếm tải nhóm hai lần. Sửa GV08 nhầm dấu phẩy/chấm trong mô tả trọng số
là nguồn đổi: chỉ giữ nhãn lịch sử khi ReceiptId/Version điểm nguồn còn
nguyên và được xác minh; kiểm đầy đủ dữ liệu/phiên bản còn lại. Hai biên nhận
cũ trở lại Published bằng SELECT, không sửa chúng. Thu hồi/thay biên nhận
nguồn trên mẫu mới vẫn ẩn tổng hợp và buộc đối chiếu, thu hồi, preview, xác
nhận lại; archive và phiếu gốc giữ nguyên.

Build cuối 0 lỗi/cảnh báo; cache **8/8**, ghép tự động SQLite/TestServer
**63/63**, bất biến native SQL **12/12**; schema verifier và hash **40 bảng
fixture cũ** đạt sau từng giai đoạn. Một SELECT timeout đã tiếp tục thành
công từ dữ liệu lưu, không đổi SQL Server/timeout/reset.
Sửa N+1 của danh sách chấm thực tập: đọc chung slot/phiếu/chính sách/thẩm định,
giữ công thức, fingerprint và kiểm biên nhận. Kiểm đọc native **18/18** đạt:
bốn hồ sơ công bố và một chưa hoàn tất khớp đầy đủ cách tính đơn; lọc/phân
trang giữ số liệu; bốn điểm khóa luận và tổng hợp giữ công bố hiện hành.
Danh sách 318 dòng tải 4.68 giây trong lượt đo, trước sửa
Chrome timeout 120 giây. Không đổi schema hoặc dữ liệu để cải thiện tốc độ.
MainReadOnly cuối **22/22** đạt sau sửa service đọc; chỉ SELECT, không thêm
audit/học phần minh họa. Main giữ **40 bảng nghiệp vụ, 369 cột, 22 trigger,
một sequence và sysdiagrams**. Không chạy lại MainApply.
Chrome host demo bản cuối **76/76**, bốn vai trò/quyền/CSRF và mobile đạt, không lỗi JS.
Chrome bổ sung danh sách điểm khóa luận **5/5** đạt. Trang 318 thành viên trả HTTP200, 20 dòng/trang; lượt đo 44.55 giây, vẫn còn tải chậm ở bước đối chiếu hồ sơ. Đã lưu chín ảnh giao diện thật, kiểm nội dung và nhãn TEST.

Host riêng trước khi gỡ dùng `http://localhost:5117/_demo`; tài khoản lịch sử ở
Git root `.qa/test-results/acceptance-demo-20261202/TAI_KHOAN_KIEM_THU_RIENG.xlsx`,
ngoài Git. Cookie/keys/tệp/DevMail riêng, chỉ TimeProvider đổi mốc; giữ main
5107 và đồng hồ máy. Binary demo mới ở artifacts; không tự restart main.
RAM trước các lượt chạy hợp lệ 1,21–2,30 GiB; RAM đo gần nhất 2,07 GiB.
C/F đầu 92,97/44,36 GiB; sau build hồi quy 92,90/43,44; đã dọn đúng **935,35 MiB**
binary tạm của Stage1/ThesisWorkflow AcceptanceDemo theo manifest, giữ
source/config/keys/tệp/log và output host demo; C/F sau dọn **92,91/44,35 GiB**.
C/F đo cuối **92.86/44.35 GiB**.
Không stage/commit/push hoặc chạy lại 456 hồi quy; chủ dự án tự nghiệm thu.
[Chi tiết dữ liệu, file, kiểm tra và tiếp tục](docs/demo-workflow-20261202.md).
[Hướng dẫn trải nghiệm bốn vai trò](docs/demo-user-guide-20261202.md).
<!-- demo-workflow-20261202:end -->

<!-- port-diagnostic-20261202:start -->
## Chạy website và lỗi trùng cổng — kiểm trực tiếp 02/12/2026

Thông báo `address already in use` / `SocketException (10048)` khi chạy
`dotnet run --no-build` do phiên website cũ đang giữ cổng 5107, không phải
lỗi build. Đã kiểm chỉ đọc: main PID 2292, `/Account/Login` HTTP 200;
demo PID 2672, `http://localhost:5117/_demo` HTTP 200. Các PID chỉ phản ánh
thời điểm kiểm, không dùng để tự dừng phiên ở lần sau.

Mở main tại `http://localhost:5107`; trải nghiệm dữ liệu tổng hợp ở 5117.
Không cần chạy thêm phiên khi website vẫn hoạt động. Nếu chủ dự án muốn
khởi động lại, dừng bằng Ctrl+C trong đúng terminal của phiên cũ trước khi
chạy lại. Lượt này không dừng tiến trình, sửa cấu hình/mã nguồn hoặc ghi SQL.
Các mục lịch sử bên dưới nói cổng trống/website đã dừng không phải trạng thái mới nhất.
<!-- port-diagnostic-20261202:end -->

<!-- system-acceptance-20261202:start -->
## Kiểm hiện trạng toàn hệ thống và sửa bộ chọn theo chương trình — 02/12/2026

Main đã kiểm chỉ đọc: **40 bảng nghiệp vụ, 369 cột, 22 trigger, một sequence
+ sysdiagrams**. 321 K63 thuộc chương trình #1 (0001/K63), 318 đạt GPA; ba
trường hợp GPA chưa đạt vẫn giữ trong tập đối chiếu. 16 K62 và hai TEST giữ
nguyên, không chọn vào danh sách đợt này. Chương trình #1 đã Approved, có
căn cứ, **4 tín chỉ thực tập + 8 tín chỉ khóa luận**. Chưa tiếp nhận học phần.

Đã sửa bộ chọn sinh viên học phần: ràng buộc server vào đúng ProgramVersionId
của scope/học phần/đợt đã duyệt; AllMatching áp dụng cùng giới hạn trên toàn
bộ các trang. Không chọn scope thì không hiện sinh viên; đổi round/scope hủy
request/xóa lựa chọn cũ, tải lại. Không lọc bỏ GPA thấp hoặc sửa nghiệp vụ
Excel/Manual. Mapping hàng loạt vẫn dùng phạm vi riêng, không ghi đè ánh xạ.

Web/Gv08 build **0 lỗi, 0 cảnh báo**; Native picker **13/13**, scope **13/13**;
Chrome fixture cũ **30/30** đạt, không xác nhận học phần/không lỗi JS, host đã
đóng. Kiểm website thật **87 mục đạt**: đăng nhập bốn vai trò, các trang menu,
quyền Admin và dashboard mobile; không lỗi JS. Đây là kiểm đọc/UI, chưa phải
nghiệm thu toàn bộ thao tác có ghi. Dùng lại tài khoản cục bộ được phép mang
nhãn TEST hiện hữu, không tạo fixture/tài khoản main mới.

Đã lập bảng 10 giai đoạn và đề nghị thay đổi theo xác nhận chủ dự án: khóa
luận #2 giữ Draft/4 thành viên, hạn đề xuất 03/12 12:00, đăng ký 03/12 14:00
đến 05/12 23:59, bảo vệ 17/12/2026 (UTC+7): **đã lưu qua Chrome biểu mẫu Admin
theo phê duyệt**. Đã thêm hai scope chương trình #1: thực tập #5 → **#9**,
khóa luận #2 → **#10**, giữ nguyên #8. Kiểm hash trước/sau đạt: sinh viên/GPA,
khóa/chương trình, đợt thực tập, các scope cũ, khóa luận #1 và 0 đăng ký/batch
giữ nguyên; có snapshot/bản sao mã hóa bản ghi liên quan trước ghi.

Hai Excel preview đã kiểm đủ **321 mã riêng biệt, 0 lỗi ánh xạ, 318 đạt GPA,
ba thiếu GPA** mỗi học phần. Lưu ngoài Git tại workspace
`.qa/system-acceptance-20261202/K63_321_XEM_TRUOC_*_CHUA_TIEP_NHAN.xlsx`.
Chưa tiếp nhận học phần; chờ chủ dự án xem và xác nhận căn cứ danh sách.

Đã bổ sung chức năng Admin điều chỉnh lịch thực tập chưa đóng, có phiên bản
kèm revision audit, lý do/xác nhận và lịch trước/sau. Giữ trạng thái, tin,
hồ sơ, phân công và kết quả. **35/35** kiểm TestServer đạt (quyền/CSRF,
rollback audit, token cũ kể cả đổi rồi khôi phục lịch); build 0 lỗi/cảnh báo.
Chrome thao tác lưu/lỗi/token cũ/mobile/bốn vai trò trên host RAM **15/15**,
không lỗi JS; host đã đóng, không ghi lịch main. Ảnh có tiền tố TEST.
Đã kiểm riêng CV còn dang dở **33/33** trên SQLite RAM. MainReadOnly mới
**22/22**, full schema fingerprint/SELECT guard/quyền bốn vai trò đạt.
Baseline số tài khoản cập nhật đúng việc chủ dự án đã duyệt xóa một giảng
viên trùng (366 users, 22 lecturers), không hạ kiểm schema.

Chrome đọc/preview mới **19/19**, không lỗi JS, xác nhận đúng scope #9/#10
và 321 K63. Sau đó chủ dự án đã xác nhận và **đã lưu gia hạn #5 đến
05/12/2026 23:59** qua UI; năm kiểm UI và hash bảo toàn đạt, thêm đúng một
audit. Tin tuyển/ứng tuyển/phân công/nhật ký/báo cáo/phiếu và các mốc khác
không đổi. Lịch phục vụ kiểm thử, chưa phải lịch chính thức nhà trường.

Căn cứ danh sách mới nhất chủ dự án cung cấp chỉ cho **kiểm thử/trình diễn
trên môi trường kiểm thử**, nên **không tiếp nhận hai danh sách trên main**.
Đã soạn đủ 22 đề tài minh họa: mô tả/mục tiêu/yêu cầu/công nghệ, JSON giới
hạn trường đạt, chưa gán giảng viên/đợt hoặc ghi quota/đề tài main. Phân biệt
20 sinh viên với định mức nhóm; đề xuất tối đa năm nhóm, bốn sinh viên/nhóm.
DB tổng hợp chỉ có 14 giảng viên/235 sinh viên nhiều khoa, chưa đủ 22/321;
chờ chủ dự án chọn giữ mẫu sẵn hay cho bổ sung tài khoản/đợt tổng hợp. Không
tự tạo tài khoản hoặc chuyển hồ sơ thật sang fixture. [22 đề tài và quy tắc định mức](docs/demo-thesis-topics-20261202.md).

GV08 Chrome dùng lại fixture cũ **chưa đạt**: dừng ở kiểm đầu do hai kết quả
tổng hợp cần đối chiếu nguồn/phiên bản; chẩn đoán chỉ đọc mở được hai trang,
hai điểm học phần vẫn có biên nhận. Chưa reset/sửa/thu hồi/công bố lại để làm
kiểm đạt. Công cụ `--source-diff` thêm mới để tìm trường khác biệt: lỗi tham
chiếu hằng private trong build đầu đã sửa; **chưa build/chạy lại bản công cụ
sửa** do RAM 0,76–0,79 GiB, dưới guard 1,2. Binary web đang chạy là bản đã
build/kiểm trước đó; không khẳng định đã nghiệm thu GV08 toàn luồng lượt này.

RAM đầu 0,64–1,14 GiB từng chặn; sau 2,16 GiB đã build/kiểm. C/F khi build
93,22/45,28 GiB; Chrome live 93,21/45,28 GiB. Giữ guard RAM 1,2 GiB và dự trù
ổ đĩa; cuối C/F 93,21/45,28 GiB, RAM 1,99 GiB trước MainReadOnly. Website
5107 đã chạy DLL artifacts đúng content root khi cổng trống; không dừng ứng
dụng người dùng. Ảnh thực tế trong `ANH_BAO_CAO/Nghiem_Thu_20261202`
(workspace), phân biệt ảnh đề xuất chưa lưu và tài khoản TEST được phép hiện
hữu; không dùng chúng thay bằng chứng 321 K63 đã đăng ký. Chưa nghiệm thu toàn
bộ luồng có ghi; chờ định mức giảng viên/đề tài/hội đồng và căn cứ nguồn. Không
đổi SQL/đồng hồ, không tạo/reset DB, không chạy lại 456 hồi quy, không stage/
commit/push. [Bảng từng giai đoạn, đề nghị và phần còn chờ](docs/system-acceptance-20261202.md).
<!-- system-acceptance-20261202:end -->
<!-- course-program-audit-20261202:start -->
## Kiểm chỉ đọc lỗi chương trình/khóa ngoài phạm vi — 02/12/2026

Kiểm main lúc 14:49: **321/321 K63 có TrainingProgramVersionId=1**, khóa
0001/K63; 18 chưa ánh xạ (16 K62 + 2 TEST). Chương trình #2 có 0 sinh viên,
thuộc khóa KDT001. Hai chương trình cùng CT001 v1/tên/tín chỉ nhưng khác ID.
Đợt thực tập #5 hiện có **phạm vi #8 gắn chương trình #2**, nên cả 321 K63 bị
WrongProgram và WrongCohort. Scope #1/#8 khớp 0; scope #2/#3 khớp 321 nhưng
thuộc đợt đã đóng. CourseEnrollments=0. Đã kiểm đủ 1.356 cặp sinh viên/scope.

Rà mã: bộ chọn lọc sáu thuộc tính sinh viên, chưa nhận ScopeId/ProgramVersionId;
AllMatching chọn mọi trang theo bộ lọc này, chưa chọn theo chương trình scope.
Đổi scope chưa lọc lại/xóa lựa chọn sinh viên. Validator vẫn chặn dữ liệu lệch.
Chỉ báo cáo, không sửa code ứng dụng/dữ liệu/GPA/schema hoặc xác nhận học phần.
Hash trước/sau dữ liệu mục tiêu đồng nhất; không build/Chrome hoặc chạy kiểm
có ghi, không stage/commit/push. [Báo cáo và thống kê chi tiết](docs/course-program-audit-20261202.md).
<!-- course-program-audit-20261202:end -->

<!-- course-preview-ui-20261202:start -->
## Làm lại giao diện xem trước học phần — 02/12/2026

Đã tách thông tin đợt/nguồn/thời điểm, quy trình ba bước và bốn thẻ thống kê
toàn nguồn: tổng dòng, không có lỗi dòng, cần xử lý, đạt GPA. Bảng gộp thông
tin sinh viên, giữ đầy đủ lỗi/cảnh báo; mobile chuyển thẻ. Phần tiếp nhận
riêng, giữ CanConfirm/ModelState, POST/CSRF và checkbox hiện hành. Giải thích
rõ xuất Excel preview chưa phải danh sách chính thức, không thay nghiệp vụ.
Chỉ sửa Preview.cshtml và thêm course-enrollment-preview.css có phạm vi.

Build web/Gv08 0 lỗi/cảnh báo; Chrome bản cuối **31 ca đạt**, tám ảnh đã tồn
tại/kiểm trực tiếp. Kiểm hợp lệ/lỗi/rỗng, lọc/phân trang/xuất/checkbox/quyền và
1440/768/390px, không lỗi JS/CSS. Dùng DB tổng hợp/fixture cũ; không xác nhận
học phần hoặc ghi main, không tạo/reset DB hay chạy Native có ghi/toàn bộ hồi
quy. Host/Chrome/cổng kiểm đã đóng, giữ artifacts chung. Đã sửa dấu bước navy
và cách trình bày mobile, giữ đủ cảnh báo và không lấy đạt GPA thay hợp lệ dữ liệu.

RAM đầu 0,76 GiB, lúc build 1,24, cuối 1,35 GiB; C/F đầu 90,46/45,28 GiB,
cuối 93,25/45,28 GiB. Phiên website do chủ dự án tự khởi động lại; cần tạo
preview mới sau restart. Không sửa SQL/đóng ứng dụng người dùng, stage/commit/push.
[Chi tiết](docs/course-preview-ui-20261202.md).
<!-- course-preview-ui-20261202:end -->

<!-- course-scope-options-20261202:start -->
## Sửa phạm vi chương trình trùng tên đợt — 02/12/2026

Đã xác minh lựa chọn trong ảnh thuộc đợt #5 đang mở, còn phạm vi K63 cùng tên
thuộc đợt #2 đã đóng. UI cũ liệt kê toàn bộ phạm vi học phần gây nhầm. Đã sửa
lọc theo đúng mã đợt, tải lại/xóa lựa chọn cũ khi đổi đợt, bỏ phản hồi cũ, nêu
ID và hướng dẫn đợt chưa có phạm vi. Link thiết lập giữ đúng đợt; server vẫn
chặn cặp sai và không tự gán/phê duyệt. Không sửa schema hoặc dữ liệu main.

Build 0 lỗi/cảnh báo; Native có phạm vi **13/13**, Chrome **20/20**, hai ảnh
desktop/mobile đã kiểm, bốn vai trò và chế độ tắt JavaScript đạt. JS/diff đạt;
host kiểm thử/cổng đã đóng. Binary mới ở artifacts, chủ dự án tự khởi động
lại 5107 như đã chọn; chưa tự thay phiên web. Main kiểm chỉ đọc vẫn 339 hồ sơ,
321 K63 ánh xạ, 0 đăng ký học phần. Đợt #5 chưa có phạm vi riêng, cần căn cứ
hợp lệ để Admin thiết lập, không dùng phạm vi của đợt #2 đã đóng.

C/F khi build 90,08/45,28 GiB, RAM 1,55 GiB; cuối 90,19/45,28 GiB, RAM 1,38
GiB. Dùng DB/fixture/artifacts chung, không tạo/reset/seed hoặc chạy toàn bộ
hồi quy; không đổi SQL/đóng ứng dụng người dùng. Không
stage/commit/push. [Chi tiết và bước tiếp tục](docs/course-scope-options-20261202.md).
<!-- course-scope-options-20261202:end -->

<!-- supervision-pdf-lookup-20261202:start -->
## Kiểm tra tra cứu phân công PDF — 02/12/2026

Đã đọc PDF cục bộ bốn trang; sinh viên được tra cứu có trong trang 3. Hash
khớp nguồn 177 sinh viên đã đối chiếu trước đó. Khi nhập, một giảng viên có
hai tài khoản trùng tên nên nguồn được giữ chờ liên kết LecturerId; biên nhận
ghi 11 dòng chưa liên kết, không tự suy tài khoản theo tên. Xóa tài khoản phụ
không ghi lại bản phân công PDF bất biến. Bộ lọc họ tên và LecturerId kết hợp
AND nên chọn tài khoản GV hiện hành có thể không trả các dòng chờ liên kết.
Tạm chọn Giảng viên=Tất cả để tìm sinh viên trong đợt PDF; liên kết nguồn PDF
với tài khoản cần được đối chiếu riêng trước phân công chính thức. Sinh viên
và giảng viên hiện hành đều còn trong main; sinh viên chưa có đăng ký học phần.
Lượt tra cứu chỉ đọc, không thay file phân công, nguồn, schema hoặc dữ liệu;
không build/chạy lại hồi quy, không stage/commit/push. Không đưa PII của PDF
vào tài liệu bàn giao.
<!-- supervision-pdf-lookup-20261202:end -->

<!-- inactive-lecturer-removal-20261202:start -->
## Yêu cầu xóa tài khoản giảng viên phụ — 02/12/2026

Chủ dự án đã xác nhận rõ phạm vi xóa kèm bản ghi phụ sau lần kiểm duyệt đầu.
Đã kiểm 30 khóa ngoại, lưu/kiểm bản khôi phục mã hóa DPAPI và xóa đúng tài
khoản chưa hoạt động cùng một hồ sơ giảng viên, một liên kết vai trò, năm
thông báo cá nhân và một cấu hình chỉ tiêu chưa gắn đợt trong Serializable.
Không có phân công/nhóm/điểm liên quan. Tài khoản đang hoạt động giữ nguyên;
đối chiếu 41 bảng và toàn bộ metadata đạt, giữ nguyên dữ liệu khác và audit
lịch sử, thêm một audit xóa. Kiểm lại bằng kết nối chỉ đọc đạt: tài khoản phụ
không còn, tài khoản cần giữ vẫn hoạt động, đủ 339 sinh viên. Tác vụ/bản khôi
phục được giữ riêng tại workspace `.qa/remove-inactive-lecturer-20261202`,
không đưa dữ liệu cá nhân hoặc mật khẩu vào README/Git. RAM trước 1,50 GiB,
C/F 97,27/45,28 GiB; không build hoặc tạo thêm DB.
Không sửa mã ứng dụng/schema, không chạy hồi quy, stage/commit/push.
<!-- inactive-lecturer-removal-20261202:end -->

<!-- bulk-existing-students-20261202:start -->
## Đối chiếu chương trình và chọn sinh viên hàng loạt — 02/12/2026

Đã bổ sung mã cho `/Admin/Training/BulkMapping` và nguồn thứ ba “Chọn sinh
viên có trên hệ thống” tại `/Admin/CourseEnrollments`: sáu bộ lọc, chọn từng
sinh viên/trang/toàn bộ bộ lọc qua mọi trang, đếm và bỏ chọn, preview, căn cứ
và xác nhận Admin. Tái sử dụng ba service hiện có; không tự ghi đè ánh xạ,
không coi toàn bộ tài khoản là danh sách học phần. GPA thấp/thiếu không thành
điểm giả và vẫn được giữ trong nguồn đăng ký hợp lệ; thực tập/khóa luận riêng.

**Đã hoàn tất ánh xạ K63 trên main theo xác nhận của chủ dự án:** 318 ánh xạ
mới + 3 giữ nguyên = **321 K63 thành công**. **18 chưa đối chiếu:** 16 K62 chưa
có chương trình phù hợp đã duyệt, 2 hồ sơ nhãn TEST giữ nguyên và không đưa
vào danh sách học phần. Giữ đủ 339 sinh viên; không sửa GPA, mã, lớp, ngành,
tín chỉ, tài khoản hoặc dữ liệu lịch sử. Dùng TrainingCatalogService với
preview/kiểm lại/giao dịch và ghi 319 audit mới; đối chiếu digest 41 bảng đạt.

Build web/Gv08/tác vụ vận hành 0 lỗi/cảnh báo; Native SQL **26/26**, Chrome
**35 kiểm tra**, bốn vai trò, tám ảnh desktop/mobile đạt. JS/diff đạt, host
kiểm thử đã đóng. Tái sử dụng DB/fixture/artifacts; không reset/tạo DB hoặc chạy
toàn bộ hồi quy. Schema verifier đạt trước/sau; giữ 40 bảng nghiệp vụ +
sysdiagrams, 22 trigger, một sequence. Không DDL, stage/commit/push.

**Chưa xác nhận đăng ký học phần:** main vẫn 0 thực tập / 0 khóa luận. Hai đợt
khóa luận chưa có phạm vi chương trình; Admin cần căn cứ phù hợp trước preview
và chủ dự án xác nhận riêng trước tiếp nhận. Đối chiếu chương trình không tự
đồng nghĩa đủ điều kiện tham gia; giữ GPA ≥ 2,0 và phân công đúng phạm vi.
Phiên 5107 đang chạy binary cũ; chủ dự án tự khởi động lại để nạp bộ chọn mới
như đã chọn trước đó. Ánh xạ main đã lưu, không cần chạy lại tác vụ đối chiếu.

RAM đầu 0,39 GiB, đủ kiểm 1,36–1,45 GiB, cuối 1,60 GiB. C/F đầu 97,54/45,70,
cuối 97,26/45,28 GiB; giữ artifacts chung, không đổi SQL/đóng ứng dụng người dùng.
[Chi tiết file, các bước còn chờ và runner tiếp tục](docs/bulk-existing-students-20261202.md).
<!-- bulk-existing-students-20261202:end -->

<!-- thesis-round-scope-20261201:start -->
## Sửa học vụ khi chưa chọn đợt — 01/12/2026

Đã sửa nguyên nhân trang Tất cả đợt truyền roundId0 vào đánh giá rồi báo
Chưa đủ điều kiện/chưa đối chiếu. Nay bộ chọn đợt nằm đầu trang; chưa chọn
chỉ hướng dẫn chọn, chọn đợt hợp lệ mới hiển thị học vụ tương ứng. IDngoài
phạm vi bị chặn404; thiếu đăng ký thật vẫn giữ nguyên kết quả chưa đủ căn cứ.
Không tự gán chương trình/tín chỉ, sửa GPA, danh sách hoặc dữ liệu chính.

Build0warning/error. Kiểm có phạm vi15/0/0 trên SQLiteRAM/TestServer;
Chrome6cặp đại diện/thành viên/trang,12ảnh desktop/mobile đạt, có720px.
Đã hoàn tất phần form/CSSmobile còn chờRAM ở lượt trước. Không POST nghiệp
vụ hoặc lặp456hồi quy; host dừng/cổng đóng. RAMcuối1,99GiB,C/F88,77/46,17GiB.
Giữ artifacts chung; chủ dự án tự khởi động lại5107 để nạp bản mới.
[Chi tiết nguyên nhân, file và bằng chứng](docs/thesis-round-scope-fix-20261201.md).
Không stage/commit/push. Các mục chờRAM bên dưới là lịch sử.
<!-- thesis-round-scope-20261201:end -->

<!-- thesis-preferences-ui-20261201:start -->
## Giao diện Nguyện vọng đề tài — 01/12/2026

Đã làm lại trang Nguyện vọng: thông tin nhóm/đợt, ba thẻ học vụ, ba mức ưu
tiên đề tài, nguyện vọng đã lưu và hướng dẫn thu gọn. Giữ CanSave, quyền,
Version/CSRF, điều kiện và dữ liệu server; không sửa database chính/schema.
Partial học vụ mới cũng áp dụng ở Student/Thesis; giữ navy/mint/MVC.

Build web/Gv08/ThesisWorkflow và phụ thuộc đạt0warning/error. Chrome6cặp
vai trò/trang,12ảnh desktop/mobile trên fixture SQL dùng chung đạt; không POST
nghiệp vụ, không reset/tạoDB, host dừng/cổng đóng. Nhãn nguồn dữ liệu mới ở
Dashboard/báo cáo của lượt trước nay đã build và kiểm hiển thị đạt.

Còn chờ RAM: Chrome form đại diện/thành viên trên runner SQLite RAM,720px;
tinh chỉnh CSS mobile cuối sau khi xem ảnh chưa chụp lại. RAM đầu0,86GiB,
đủ chạy1,36GiB rồi giảm0,74GiB; guard1,2GiB chặn trước host/Chrome. C/F
đầu88,60/46,91GiB, sau88,72/46,17GiB. Chỉ giữ output artifacts dùng chung.
Chủ dự án tự khởi động lại5107; không tự dừng web, stage/commit/push.
[Chi tiết và lệnh tiếp tục](docs/thesis-preferences-ui-20261201.md).
Ảnh/gallery tại workspace `.qa/thesis-preferences-20261201/index.html`.
Các trạng thái chưa build ở mục operational-data bên dưới là lịch sử.
<!-- thesis-preferences-ui-20261201:end -->

<!-- operational-data-20261201:start -->
## Chủ dự án xác nhận dữ liệu chính đang vận hành — 01/12/2026

Chủ dự án xác nhận website đã đưa vào hoạt động với dữ liệu chính trên
DO_AN_TOT_NGHIEP. Đã sửa ReportText.DataNotice dùng chung cho Tổng quan,
báo cáo và Excel: “Số liệu được tổng hợp từ dữ liệu đang quản lý trong hệ
thống, theo phạm vi và quyền truy cập của bạn.” Cập nhật nhãn kiểm tra liên
quan, hai AGENTS và business-rules; giữ phân quyền/điều kiện học vụ/công bố.
Không sửa dữ liệu, cấu hình hoặc schema main; không stage/commit/push.

Kiểm tĩnh nhãn nguồn, cú pháp JS và diff đạt. RAM0,73GiB, C/F88,61/46,91GiB:
guard chặn trước build nên nhãn mới chưa có trong binary artifacts hoặc
website đang chạy. Chưa chạy Chrome hoặc hồi quy cho thay đổi nhãn này.
Cần build lại khi đủ tài nguyên rồi chủ dự án tự khởi động lại website theo
lựa chọn trước đó; chạy DLL artifacts cũ đơn thuần sẽ chưa có nhãn vừa sửa.
<!-- operational-data-20261201:end -->

<!-- thesis-round-schedule-20261201:start -->
## Điều chỉnh thời gian và giao diện đợt khóa luận — 01/12/2026

Đã thêm Admin điều chỉnh thời gian đợt chưa đóng với lý do/xác nhận, kiểm
version và transaction; AuditLogs lưu đầy đủ lịch cũ/mới, người và thời điểm.
Không tự chuyển trạng thái hoặc đổi lịch từng nhóm/hạn báo cáo/phiếu/điểm.
Làm lại danh sách đợt và trang sẵn sàng: các mốc lịch, bước tiếp theo, thống
kê học vụ theo thẻ; nút chuyển bước giải thích điều kiện thời gian trước khi bấm.

Build0warning/error; ThesisRounds.Checks134/0/0 trên SQLite RAM/TestServer.
Chrome6trang/12ảnh desktop/mobile trên fixture SQL tổng hợp hiện có đạt,
không gửi POST nghiệp vụ; host thử đã dừng/cổng đóng. Chưa kiểm ghi nativeSQL.
Không đổi schema/DbContext hoặc dữ liệu main, không reset/tạo DB hoặc lặp456hồi quy.
RAM thấp1,03GiB đã chặn trước build; sau giải phóng đủ kiểm. Cuối RAM1,74GiB,
C/F88,96/46,91GiB (đầu89,08/47,37GiB). Output giữ trong artifacts dùng chung.

Chủ dự án chọn **tự khởi động lại website5107**; phiên cũ PID18980 được giữ
nguyên. Bản mới đã build trong artifacts, chưa nạp vào phiên5107 trong lượt này.
[Chi tiết file, kiểm tra, ảnh và lệnh chạy bản mới](docs/thesis-round-schedule-20261201.md).
Đã cập nhật hai AGENTS, business-rules và hai README; không stage/commit/push.
<!-- thesis-round-schedule-20261201:end -->

<!-- ui-design-review-20261201:start -->
## Đề nghị hoàn thiện giao diện bốn vai trò — 01/12/2026

Đã rà Chrome 33 cặp vai trò/URL (Admin13, Student8, Lecturer6, Employer6),
chụp 66 ảnh desktop1440×1000/mobile390×844 trên fixture DB tổng hợp hiện có.
33/33 HTTP200, không lỗiJS hoặc tràn ngang document; nhiều bảng vẫn cuộn
ngang nội bộ. Không gửi form nghiệp vụ, tạo/reset DB, build hoặc lặp hồi quy.
Host thử đã dừng/cổng đóng; không can thiệp website5107 hoặc ghi database chính.

Đề nghị ưu tiên menu/cỡ chữ dùng chung; khóa/chương trình và danh sách học
phần; phân công/phân bổ/tiếp nhận; hồ sơ bảo vệ và bảng điểm. Có lỗi nhãn
phiên bản báo cáo hiển thị nguyên văn `v@r.Version` cần sửa. Đây là lượt đánh
giá và đề nghị, chưa sửa view/CSS hoặc áp dụng thiết kế mới; giữ thay đổi đang có.

Chi tiết từng vai trò, URL, bằng chứng, ưu tiên và tiêu chí kiểm:
[Báo cáo rà giao diện](docs/ui-design-review-20261201.md).
Gallery mở tại workspace `.qa/ui-design-review-20261201/index.html`;
66 PNG đã kiểm tồn tại/chữ ký/kích thước, tổng6,52MiB.
RAM1,10GiB bị chặn trước khi mở Chrome; đạt1,37GiB mới chạy; sau đóng1,34GiB.
C/F trước89,08/47,38GiB, sau89,09/47,37GiB. Không còn lượt chụp bị chặn RAM.
Hai README cập nhật độc lập; không stage/commit/push. Các mục dưới là lịch sử.
<!-- ui-design-review-20261201:end -->

<!-- ui-full-review-20261201:start -->
## Rà nội dung toàn ứng dụng — 01/12/2026

Đã mở rộng rà soát sau yêu cầu sửa chính tả: 384 tệp ứng dụng và 16.109 đoạn
chuỗi; quét main chỉ đọc 97 cột văn bản/38 bảng/1.826 ô để tìm dấu mã hóa hỏng,
không xuất thông tin cá nhân hoặc sửa dữ liệu. Sau loại dấu hỏi URL/biểu thức,
không còn chuỗi mất dấu theo mẫu quét. Không khẳng định đã duyệt thủ công mọi
câu trong dữ liệu người dùng hoặc tệp đính kèm.

Đã sửa 4 menu mất dấu, Việt hóa hướng dẫn/nút nhập Excel, “Batch”, chương
trình của sinh viên, trạng thái đợt/hội đồng/lịch và cảnh báo cũ về schema trên
RoundReadiness. Helper UiText chỉ trình bày; mã trạng thái, URL, tên trường
Excel, phân quyền, điều kiện nghiệp vụ và database giữ nguyên. Selector ba
bộ kiểm tra liên quan đã cập nhật, không chạy toàn bộ hồi quy.

Build web/runner đạt 0 warning/error. Chrome DB tổng hợp đã kiểm 92 cặp
vai trò/URL (74 URL khác nhau): Admin45, Student17, Lecturer16, Employer14;
HTTP200, không lỗiJS hoặc chuỗi mất dấu đã kiểm; không gửi form nghiệp vụ.
Host thử đã dừng/cổng đóng. Kiểm tĩnh1.651 guard và git diff --check đạt.
Sau khi chủ dự án giải phóng RAM còn1,47GiB, build cuối đạt0warning/error;
kiểm riêng hai trang RoundReadiness của thực tập và đồ án đạt (không lặp90trang).
MainReadOnly/TestServer đạt17kiểm: fingerprint giữ nguyên, tài khoản/hồ sơ đúng,
phân quyền bốn vai trò và chỉSELECT, không thêm audit hoặc dữ liệu giả.
Kiểm tĩnh cuối1.652guard đạt, JS/diff đạt. Không còn kiểm tra bị chặn vì RAM.

Website5107 vẫn là dotnet run/binary cũ trong bin/Debug/net10.0; chưa tự dừng
phiên của người dùng. Bản mới đã build trong artifacts; cần khởi động lại website bằng bản mới
để thấy bản sửa. Câu hỏi khởi động lại riêng phiên web còn chờ trả lời rõ ràng. RAM
lúc đủ chạy2,07GiB, sau đó0,42GiB; C/F85,60/47,37GiB. Không đổi SQL/config,
schema hoặc dữ liệu main. Không stage/commit/push. Phần ui-text bên dưới là
trạng thái lượt sửa menu trước, được giữ làm lịch sử.

Chi tiết file sửa, bằng chứng và giới hạn: [Rà nội dung giao diện](docs/ui-text-review-20261201.md).
Log/checkpoint ngoài Git root: workspace `.qa/ui-audit-20261201`.
<!-- ui-full-review-20261201:end -->

<!-- ui-text-20261201:start -->
## Sửa nhãn tiếng Việt trong menu — 01/12/2026

Đã sửa bốn chuỗi mất dấu trong `Views/Shared/_DashboardSidebar.cshtml`:
Doanh nghiệp đối tác; Phân bổ thực tập; Sinh viên nhà trường giới thiệu;
Nơi thực tập và tiếp nhận. Partial dùng chung nên thay đổi áp dụng cho các
trang Admin và menu Student/Lecturer/Employer tương ứng. Rà tĩnh nhãn trong
Views/Areas/Features/Security và JS/CSS ứng dụng, không phát hiện thêm chuỗi
mất dấu cùng dạng ngoài bốn chuỗi này; không kết luận đã soát thủ công mọi câu.
Không đổi route, phân quyền, màu sắc, nghiệp vụ hoặc dữ liệu database.

`verify-handoff.cjs` đạt 1.651 guard tĩnh; `git diff --check` đạt. Không viết
hoặc chạy lại suite cho thay đổi nội dung nhãn. RAM đo 0,46–0,49 GiB, C/F
86,10/47,38 GiB: chưa build/Chrome hoặc kiểm runtime. Website5107 là phiên
`dotnet run` đang chạy trước tác vụ, vẫn giữ binary cũ, không tự đóng/khởi động
lại phiên của người dùng. Khi đủ RAM cần build lại và khởi động lại website
để nạp Razor đã sửa; tải lại trang đơn thuần không cập nhật binary cũ.
Hai README được cập nhật độc lập, giữ các chỉnh sửa trước; không stage/commit/push.
Các PNG mục3.4.3 đã chụp trước bản sửa vẫn ghi lại giao diện cũ, không chỉnh ảnh.
<!-- ui-text-20261201:end -->

<!-- report-343-20261201:start -->
## Ảnh báo cáo mục 3.4.3 — 01/12/2026

Đã chụp giao diện thật của chức năng `/Admin/Students/Import`, đăng nhập Admin
fixture trên database dùng chung `DO_AN_STAGE1_TEST_STAGE3_20261128`. Website
`http://localhost:5107` có sẵn (HTTP 200) được giữ nguyên, không khởi chạy lại
hoặc đăng nhập vào main. Host chụp tạm chỉ bind loopback, dùng binary hiện có
khớp source; không build, chạy suite hồi quy hoặc kiểm GV-08.

Ba PNG ở workspace `F:\DO_AN_TOT_NGHIEP\ANH_BAO_CAO\Chuong_3\3.4.3`:
`Hinh_3_20_Nhap_Excel_Sinh_Vien.png`, `Hinh_3_21_Xem_Truoc_Import.png`,
`Hinh_3_22_Ket_Qua_Import.png`. Đã mở kiểm tra từng ảnh: có menu/tiêu đề,
nút tải mẫu/chọn tệp/kiểm tra, 5 hợp lệ/0 lỗi với đầy đủ nút xác nhận, kết quả
đã lưu 5 và nút tải Excel bàn giao. Ảnh vật lý 1920 × 1080, browser zoom 80%
(CSS viewport 2400 × 1350, device scale 0,8), chụp trực tiếp Chrome CDP;
không sửa DOM/CSS/nội dung hoặc xử lý ảnh để giả giao diện. Hai nhãn menu bị
lỗi tiếng Việt đã có trong source được giữ nguyên theo yêu cầu không sửa UI.

Mẫu Excel được tải thật từ hệ thống; giữ đúng 5 cột và dùng lớp fixture G4
hợp lệ. Dữ liệu gồm tên hư cấu, mã BC343 riêng và email example.invalid,
điện thoại trống. Có ba lượt nhập 5 sinh viên tổng hợp (15 tổng cộng) do chụp
lại khi nút xác nhận bị cắt và công cụ tự reset zoom. Bộ ảnh bàn giao là lượt
cuối thống nhất cùng 5 sinh viên; giữ dữ liệu/lịch sử các lượt trước, không
reset/xóa. Không nhập GPA/chương trình/enrollment hoặc thay schema. Không tải
Excel bàn giao chứa mật khẩu; ảnh không chứa mật khẩu, token hoặc connection
string. Kịch bản, workbook tổng hợp và biên nhận kiểm tra ở workspace
`.qa/report-343-20261201`, ngoài Git root.

Main chỉ SELECT đối chiếu: trước/sau đều 367 Users, 339 Students, 734 AuditLogs;
không thực hiện login/import/ghi dữ liệu main. Đây là đối chiếu số đếm và
phạm vi lệnh của tác vụ, không phải kiểm lại hash mọi bảng. Không tạo DB mới,
không MainApply hoặc đổi SQL Server. Host chụp đã dừng, cổng đóng; tiến trình
website 5107 ban đầu vẫn giữ nguyên. Không đóng ứng dụng người dùng.

RAM trước khi được giải phóng 0,40–0,81 GiB, launcher dừng trước SQL/Chrome;
sau giải phóng 2,04 GiB và chạy tuần tự. C/F đầu 86,07/47,38 GiB, cuối
86,11/47,38 GiB, đủ dự trữ 20 GiB cộng 1 GiB dự trù. Không thêm output build,
không sửa mã nguồn, giao diện, schema hay nghiệp vụ; chỉ cập nhật hai README
bàn giao và tạo ảnh/tệp hỗ trợ ngoài Git. Không stage, commit hoặc push.
<!-- report-343-20261201:end -->

<!-- gv08-main-20261130:start -->
<a id="gv08-main"></a>
## GV-08 — tổng hợp theo tín chỉ, bàn giao 30/11/2026

Tiếp tục từ `2b8a96a75f44b79ecbfab4750c4e6693e7074221`. **Chủ dự án đã xác
nhận nghiệm thu kỹ thuật GV-07** trong yêu cầu GV-08; các mô tả “chờ nghiệm thu
GV-07” và “GV-08 chưa triển khai” bên dưới là lịch sử. Chủ dự án đã trực tiếp
MainApply/Verify GV-07 thành công; trợ lý không chạy lại MainApply.

Đã lập trình GV-08 trên schema hiện hành: **40 bảng nghiệp vụ, 369 cột nghiệp
vụ + sysdiagrams = 41 bảng, 22 trigger, một sequence**. Main giữ 339 Student,
23 Lecturer, 367 Users và bốn vai trò. Không thêm bảng/cột/model/DDL/dependency,
không tạo DB hoặc reset fixture. Bản kiểm chứng metadata vẫn đúng
`C99C1C31328874D9A16DA0AC46C4881DB8A0BF4EA45695FEFCBD10634B4927F6`;
verifier và các cơ chế bảo vệ giữ nguyên.

Admin tại `/Admin/CombinedResults`: tìm kiếm, lọc lớp/khóa/ngành/chương trình/
đợt/trạng thái, phân trang/thống kê, chọn nguồn, xem công thức/biên nhận,
preview/công bố từng người hoặc danh sách, thu hồi có lý do, đọc snapshot lịch
sử và Excel đúng bộ lọc. Student qua `/Student/Results` hoặc
`/Student/CombinedResults` chỉ xem/tải kết quả tổng hợp hiện hành của mình.
Lecturer/Employer giữ chức năng đánh giá cũ; không có quyền tổng hợp mới.

Công thức decimal: `(điểm thực tập × tín chỉ thực tập + điểm đồ án × tín chỉ
đồ án) / tổng tín chỉ`, làm tròn cuối hai chữ số AwayFromZero. Tín chỉ từ đúng
phiên bản chương trình đã xác nhận gắn với hai enrollment, không hardcode hoặc
lấy ánh xạ mới thay lịch sử. Hai nguồn phải có biên nhận công bố hợp lệ; thiếu
không thành 0. Nhiều lần học cần chọn rõ và ghi căn cứ; không tự chọn cao nhất/
mới nhất. Không dùng GPA hiện tại/tín chỉ tích lũy để phủ nhận điểm đã công bố;
không đổi thành GPA toàn khóa, hệ 4, điểm chữ hoặc xếp loại tốt nghiệp.

Biên nhận append-only riêng `GV08.CombinedResult` trong AuditLogs, lưu nguồn,
chương trình/tín chỉ/chính sách/điểm/công thức/căn cứ/người/thời điểm. Token gắn
Admin/nguồn/phiên bản, hạn 20 phút; transaction Serializable kiểm lại toàn bộ,
batch tối đa 100 sinh viên, không ghi một phần. Nguồn đổi hoặc thu hồi sẽ ẩn
công bố tổng hợp; công bố lại cần thu hồi, preview và xác nhận mới. Giữ nguyên
phiếu, trọng số và lịch sử GV-06/GV-07, kể cả chính sách cũ có đủ căn cứ.

| Kiểm chứng thực tế | Kết quả |
| --- | --- |
| Build web và Gv08.Checks Debug | Đạt, 0 warning/error, artifacts dùng chung |
| Native GV-08 | 77 đạt, 0 lỗi/skip; fixture chung, không reset GV-07 |
| Chrome GV-08 bản cuối | 47 đạt, 0 lỗi/skip; bốn vai trò, 320/390/768/1440 px |
| MainReadOnly/TestServer | 17 đạt, 0 lỗi/skip; mọi SQL đã kiểm là SELECT |
| MVC/Razor | 3 đạt; giữ nguyên 289 action cũ + 13 GV-08 = 302, 166 view |
| Hash main trước/sau | Toàn bộ dữ liệu 41 bảng và metadata khớp |
| Verify main hiện có | PASS: 37 bảng gốc, private files/keys, full metadata, CHECKDB |
| Guard tĩnh bàn giao | 1.651 đạt; cú pháp JS và git diff --check đạt |
| Kiểm bổ sung locale cuối | Chưa chạy: RAM sau build 0,63 GiB, đo lại 0,50 rồi 0,43 GiB |

Native đã kiểm nguồn thiếu/chưa công bố/thu hồi/đổi, điểm 0/rounding, tín chỉ
bằng và khác nhau, nhiều khóa/phiên bản, chương trình/tín chỉ lịch sử bất biến,
trộn sinh viên/đợt/chương trình, nguồn có căn cứ, đơn/batch/atomic/expiry/replay,
thu hồi/công bố lại, digest lịch sử nguồn, GPA/ánh xạ hiện tại, IDOR/CSRF/quyền
và Excel. Tín chỉ bằng nhau/điểm 0 được kiểm trực tiếp ở hàm decimal; SQL dùng
chương trình fixture đã xác nhận. Luồng sửa phiếu GV-07 dùng lại kết quả trước;
không chạy lại 456 hồi quy. Chrome đã kiểm cả snapshot lịch sử, không lỗi
JavaScript/static asset; host thử dừng và cổng 62586 đóng.

Main chỉ đọc: giữ nguyên dữ liệu cả 41 bảng, không xuất hiện enrollment, điểm,
hội đồng hoặc biên nhận tổng hợp giả; không sinh/chép keys, không worker/email.
Main chưa có nguồn GV-01/GV-02 chính thức để chạy công bố dương tính. Chờ chương
trình/tín chỉ/mapping/danh sách học phần từ nhà trường, nhập qua chức năng đã có;
không tự điền để hoàn thiện minh họa bằng sinh viên thật.

**Checkpoint tài nguyên:** sau build bổ sung định dạng snapshot độc lập locale,
runner dừng trước SQL vì RAM 0,63 GiB (đo lại 0,50 rồi 0,43 GiB). Build vẫn đạt. Giữ
`.qa/test-results/gv08-20261130/checkpoint.txt` = `publication-complete`,
`selection.json`, fixture GV-07 và binary Debug hiện tại. Khi RAM đủ, chạy từ
Git root `powershell -NoProfile -File scripts/check-gv08.ps1 -Mode Continue`
để kiểm HTTP/Excel/guard/lịch sử và hai locale en-US/vi-VN, không lặp phần công
bố đã đạt. Không cần build lại nếu mã/binary chưa đổi. Không giảm guard hoặc
đóng ứng dụng người dùng; node MSBuild thuộc IDE được giữ nguyên.

Log tại Git root: `.qa/test-results/gv08-native-final.log`,
`gv08-browser-final.log`, `gv08-main-final.log`,
`gv08-main-preservation-final.log`, `gv08-contracts-final.log`;
`gv08-continue-final.log` ghi build đạt và bước SQL bổ sung bị chặn. Snapshot
count/hash main trong `.qa/test-results/gv08-20261130/main-{before,after}.json`.
Không ghi connection string, mật khẩu hoặc dữ liệu sinh viên thật vào log.

C/F đầu lượt khoảng 90,28/47,86 GiB; đo sau các lượt kiểm 90,16/47,39 GiB,
luôn đủ dự trữ 20 GiB cộng dự trù 2 GiB tại mỗi bước. Một artifacts chung;
giữ web Debug và Gv08.Checks Debug để tiếp tục checkpoint, không tạo bộ output
10–20 GiB mới. Backup/fixture/tệp riêng/keys/SQL/log được giữ nguyên.

File chính: `CombinedResultService*.cs`, `FinalResultService.CombinedSource`,
`ThesisDefenseService.Published`, `CombinedResultModels`; controller/views
`Admin/CombinedResults`, `StudentCombinedResults`, `Combined/_CombinedSource`;
Program DI, sidebar, Student Results, CSS `combined-results.css`,
`tests/Gv08.Checks`, `scripts/{check-gv08,verify-gv08-readonly}.ps1`, solution,
MVC contract và guard tĩnh; hai AGENTS, hai README, PROJECT_MAP và tài liệu
nghiệp vụ/kiểm thử/triển khai. Hướng dẫn thao tác và nội dung Chương 2/3 ở
[GV-08 — sử dụng và báo cáo](docs/gv08-combined-results.md).

Chưa đánh dấu nghiệm thu GV-08 thay chủ dự án. Phần bổ sung locale còn chờ
RAM; không có triển khai DDL đang chờ. Không tạo PROJECT_PROGRESS.md, không
stage/commit/push và không tự chuyển sang giai đoạn khác.
<!-- gv08-main-20261130:end -->

<!-- gv07-main-20261130:start -->
<a id="gv07-main"></a>
## GV-07 — đã triển khai main và kiểm chứng, 30/11/2026

**Chủ dự án đã trực tiếp triển khai GV-07 bằng PowerShell ngày 30/11/2026.**
Chủ dự án cung cấp hai kết quả:

- MainApply: `PASS main GV07 DDL/preservation:
  C99C1C31328874D9A16DA0AC46C4881DB8A0BF4EA45695FEFCBD10634B4927F6`.
- Verify: `PASS final main preservation: 37 original tables, private files/keys,
  full metadata and CHECKDB.`

Đã đọc lại biên nhận bảo vệ `GV07Main`, ghi lúc
`2026-11-30T08:27:53.0420234Z` (15:27:53 UTC+7): schema đúng như trên,
hash SQL và hash backup khớp, Preserved=true. “37 original tables” là số bảng
cũ được đối chiếu bảo toàn, không phải tổng số bảng sau GV-07. Schema đích là
**40 bảng nghiệp vụ + sysdiagrams = 41 bảng, 22 trigger, một sequence**.

Lượt xác minh tiếp theo không chạy lại MainApply, không tạo database, không
reset fixture, không viết lại GV-07 và không chạy lại 456 hồi quy đã đạt.
Mã vẫn ở commit `e761548`; giữ các chỉnh sửa README từ lượt trước.
RAM đầu lượt 0,53 GiB; C/F 90,30/47,13 GiB. Không có host/runner thử còn sót,
chỉ có ba tiến trình dotnet thuộc công cụ VS Code; giữ nguyên chúng.
Kết quả độc lập sau triển khai được ghi dưới đây, tách với output triển khai
do chủ dự án cung cấp.

**Kết quả kiểm chứng cuối sau lần chủ dự án triển khai — 30/11/2026**

Trợ lý không chạy lại MainApply. Đã chạy Verify độc lập và Verify sau kiểm thử,
cả hai đều đạt: bảo toàn đủ 37 bảng cũ theo snapshot, tệp riêng, DataProtection
keys, toàn bộ metadata và CHECKDB. SELECT main xác nhận **41 bảng = 40 bảng
nghiệp vụ + sysdiagrams, 22 trigger, một sequence**, đủ hai cột mới trong
Evaluations, 339 Student, 23 Lecturer, 367 Users; chưa có DefenseCouncils.
Không tạo lịch, trọng số, phiếu hoặc biên bản giả cho sinh viên thật.

| Phạm vi hoàn tất | Kết quả thực tế |
| --- | --- |
| Native GV-07 `--continue` | 32 đạt, 0 lỗi; tiếp tục đúng fixture có sẵn, không reset |
| Chrome GV-07 | 46 đạt, 0 lỗi; đủ bốn vai trò, responsive 320/390/768/1440 px |
| MainReadOnly/TestServer | 41 đạt, 0 lỗi; đúng fingerprint, đủ số tài khoản, bốn vai trò, mọi lệnh đã kiểm là SELECT |
| Verify main sau kiểm thử | PASS: dữ liệu/tệp/keys/full metadata/CHECKDB khớp bộ bảo vệ |
| Kiểm tra bàn giao cuối | 1.622 guard tĩnh đạt; cú pháp JS và git diff --check đạt |
| 456 hồi quy đã đạt | Tái sử dụng kết quả, không chạy lại vì không đổi mã ứng dụng |

Native đã kiểm điều chỉnh sau thu hồi, phiếu gốc/phiếu kế tiếp, biên nhận hội đồng,
truy cập biên bản lịch sử đúng quyền, công bố lại, làm tròn 7.205 thành 7.21,
batch/replay, token lịch không dùng lại sau hủy và Excel. Hai sinh viên cùng nhóm
có kết quả riêng; phiếu đồ án không làm đổi kết quả thực tập GV-06 9.01.

Chrome đã kiểm hội đồng/khóa thành viên, nguồn và chính sách ba trọng số đã dùng,
phân công doanh nghiệp theo phạm vi, lịch đã chấm không sửa, ba thành phần được
công bố, PDF biên bản, Excel, thu hồi chặn tải và GVHD lập phiếu kế tiếp/công bố
lại. Không có lỗi JavaScript hoặc static asset. Host thử đã dừng; cổng 50240 đóng.

Lần native đầu lượt timeout khi RAM chỉ 0,53 GiB; sau khi chủ dự án đóng bớt
ứng dụng, RAM đo lại 2,34 GiB và phần nối tiếp đã đạt. Không đổi SQL Server,
không nới schema verifier hoặc tự đóng ứng dụng. Hai lỗi trong bộ Chrome đã sửa
riêng selector: chọn checkbox thay vì input hidden cùng tên do Razor sinh, và
kiểm ô nhập bị khóa thay vì gọi isDisabled trên fieldset. Mã ứng dụng không đổi.

Log tại Git root: `.qa/test-results/gv07-continue-6.log`,
`gv07-browser-3.log`, `gv07-main-readonly-1.log`; giữ log lỗi trước làm lịch sử.
Đã dọn đúng 772 DLL/PDB/EXE kiểm thử có thể tái tạo, 747,08 MiB; danh sách tuyệt
đối tại `.qa/test-results/gv07-final-clean-output.json`. Giữ web Debug, metadata,
source/config, fixture/PDF/ZIP, log, keys, SQL và mọi backup. C/F đầu lượt
90,30/47,13 GiB, cuối 90,30/47,86 GiB; đủ dự trữ 20 GiB cộng dự trù ở các bước.

**GV-07 đã triển khai main và hoàn tất kiểm chứng liên quan; chờ chủ dự án xác
nhận nghiệm thu.** Không còn kiểm thử bị chặn vì RAM trong phạm vi lượt này.
Chưa tự cấu hình trọng số/nguồn học phần hoặc chạy luồng dương tính bằng dữ liệu
sinh viên thật. GV-01–GV-06 giữ nguyên trạng thái đã bàn giao; GV-08 chưa triển
khai. Không stage, commit hoặc push.



### Lịch sử trước khi chủ dự án trực tiếp triển khai

Các ghi nhận “main chưa áp dụng”, “MainApply còn chờ” và số bảng/trigger
GV-06 trong phần dưới phản ánh trạng thái trước biên nhận 15:27:53 nêu trên.


**Lượt tiếp tục từ commit `e761548` — 30/11/2026:** cây làm việc sạch trước
lượt này; không viết lại GV-07 và không chạy lại 456 hồi quy đã đạt.

- Đầu lượt RAM 0,49 GiB; C/F 90,30/47,13 GiB. Không có runner/host .NET hoặc
  bridge Node còn sót; ba tiến trình dotnet đang có là công cụ SQL/C# của VS Code,
  được giữ nguyên. Không đóng ứng dụng người dùng hoặc đổi cấu hình SQL Server.
- Đã chạy `Gv07.Checks --continue` trên fixture hiện có với workstation GC riêng
  tiến trình. Exit 1 do SQL timeout tại Stage3SchemaVerifier, trước assertion
  nghiệp vụ và trước thao tác ghi. Log: `.qa/test-results/gv07-continue-4.log`.
  Không reset fixture; phần điều chỉnh/biên nhận/công bố lại/replay vẫn còn chờ.
- Đã xác minh file backup còn đúng SHA-256 trong manifest; hash SQL hiện tại,
  hash SQL trong backup/rehearsal và hash backup liên kết rehearsal đều khớp.
  Rehearsal ghi Preserved=true, schema main phục hồi
  `C99C1C31328874D9A16DA0AC46C4881DB8A0BF4EA45695FEFCBD10634B4927F6`.
  Chưa thể kết luận dữ liệu/tệp/keys main hiện tại còn khớp snapshot chỉ từ hash
  file; runner phải đối chiếu lại chúng trước DDL. Không tạo backup/DB thừa.
- SELECT metadata main xác nhận **37 bảng = 36 nghiệp vụ + sysdiagrams,
  17 trigger, một sequence, chưa có DefenseCouncils**. SQL Server báo
  process_physical_memory_low=True; RAM đo lại 1,07 GiB, SQL dùng khoảng 113 MiB.
  Vì native bắt buộc chưa đạt, chưa chạy Chrome/MainApply/Verify/main TestServer.
  Main vẫn GV-06; không nới schema verifier để chạy mã GV-07 với schema cũ.
- Chưa thêm lịch, trọng số, phiếu hoặc biên bản giả vào main. Không có host thử
  được giữ chạy. Dung lượng cuối C/F 90,30/47,13 GiB; giữ nguyên output web và
  GV07/GV04 đang cần cho kiểm tiếp, fixture/tệp/log/keys/backup.
- Bước nối tiếp vẫn là `--continue` sau khi giải phóng thêm RAM và SQL hết
  tình trạng thiếu bộ nhớ; sau đó Chrome, đối chiếu snapshot/storage, MainApply,
  main TestServer chỉ đọc và Verify/CHECKDB. Chưa triển khai GV-08;
  không stage, commit hoặc push.


Tiếp tục từ commit `4534859`. Mã GV-07, SQL trên database tổng hợp và rehearsal
bản phục hồi đã có đã hoàn thành. **Main chưa áp dụng GV-07**; đang kiểm tra
nối tiếp trước DDL. Các mục GV-06 trở về trước dưới đây là lịch sử theo từng lượt.

### Chức năng và quy tắc triển khai

- Tận dụng EvaluationService, RubricService, RoundGradingPolicyService,
  FinalResultService, batch/receipt/thu hồi và thẩm định GV-05 hiện có.
- Điểm đồ án mới gồm đúng ThesisSupervisor, ThesisEnterprise và DefenseCouncil.
  Admin nhập đủ ba trọng số decimal dương, tổng 100%, nguồn và xác nhận theo
  đợt. Không có tỷ trọng mặc định. Đợt mới thiếu xác nhận không dùng 50/50 cũ;
  chính sách đã có phiếu/điểm/lịch sử công bố bị khóa.
- GV-07 dùng phiếu cá nhân cho từng sinh viên ở cả ba thành phần. Không tự
  suy điểm cá nhân từ phiếu nhóm, không ghép phiếu khác sinh viên hoặc học phần.
  Phiếu nhóm/phản biện và công thức hai thành phần cũ vẫn được giữ cho lịch sử.
  Báo cáo tiến độ nhóm vẫn do một đại diện nộp chung theo GV-05.
- Hội đồng có vai trò do Admin nhập và các cờ phân công: hoạt động, phải có phiếu,
  được xác nhận kết quả. Không đặt số thành viên chính thức của trường.
  Quy tắc cho phép/loại GVHD khỏi hội đồng phải được chọn rõ; không tự chấm cho
  nhóm có chính mình. Không tạo vai trò tài khoản Council.
- Các thành viên chấm độc lập bằng Rubric/Evaluations/EvaluationScores. Người
  được chỉ định xác nhận một điểm hội đồng cho từng sinh viên, kèm nguồn,
  diễn giải, biên bản PDF và danh sách phiếu hiện hành. Không tự lấy trung bình
  thành viên, không đưa từng thành viên thành một thành phần điểm cuối.
- Phân công doanh nghiệp gắn từng ThesisGroupMember và đúng Employer được
  liên kết doanh nghiệp đã duyệt. Không suy từ placement thực tập. Khi thay
  phân công, thu hồi bản cũ và lưu bản mới; phải thu hồi công bố liên quan trước.
  Snapshot điểm giới hạn theo sinh viên; phân công người khác không đổi kết quả.
- Lịch có xem trước/xác nhận/công bố/điều chỉnh/hủy có lý do, thời gian UTC+7 và
  thời lượng do Admin nhập. Kiểm cùng đợt, nhóm đủ enrollment/GPA/GVHD/đề tài/
  báo cáo/thẩm định; không kiểm nợ môn hoặc tín chỉ tích lũy tối thiểu.
  Chống trùng nhóm, phòng và thời gian thành viên kể cả khác hội đồng.
  Thành phần hội đồng khóa khi có lịch hiệu lực; lịch đã có phiếu không sửa/hủy.
  Không tự đánh dấu nhóm hoàn thành hoặc bảo vệ thành công.
- Công bố cần đủ ba thành phần cá nhân hợp lệ và biên nhận hội đồng hiện hành.
  Thiếu điểm giữ trạng thái chưa đủ; điểm 0 hợp lệ. Decimal, làm tròn hai chữ số,
  midpoint away from zero là quy tắc triển khai hiện hành. GV-06 50/50 giữ nguyên.
  GV-08 chưa triển khai; không hardcode tín chỉ hoặc tự nhập dữ liệu còn thiếu.

### Database và quan hệ phục vụ báo cáo Chương 2/3

Bổ sung bốn bảng, dự kiến main **40 bảng nghiệp vụ + sysdiagrams = 41 bảng**,
**22 trigger (giữ 17, thêm 5), một sequence** sau triển khai đạt.
Bảng thứ tư quản lý phân công Employer riêng, tránh cấp quyền theo thực tập.
Kết quả hội đồng dùng biên nhận append-only trong AuditLogs, không cần bảng thứ năm.

| Bảng mới | Khóa và dữ liệu chính |
| --- | --- |
| DefenseCouncils | CouncilId; FK ThesisRoundId, CreatedByUserId; tên, trạng thái, ConflictRule, nguồn, thời gian thành lập, rowversion |
| DefenseCouncilMembers | MemberId; FK CouncilId, LecturerId; nhãn vai trò, IsActive, RequiredToScore, CanConfirm, rowversion; unique thành viên hoạt động trong hội đồng |
| ThesisDefenseSchedules | ScheduleId; FK composite CouncilId/ThesisRoundId và GroupId/ThesisRoundId; StartUtc, EndUtc, RoomCode, Location, trạng thái, người/thời gian xác nhận/công bố, rowversion; unique lịch nhóm còn hiệu lực |
| ThesisEnterpriseAssignments | AssignmentId; FK GroupMemberId, CompanyId, EmployerUserId, ConfirmedByUserId; nguồn, trạng thái, thời gian xác nhận, rowversion; unique phân công đang hoạt động cho thành viên nhóm |

Evaluations thêm hai cột nullable DefenseScheduleId và ThesisEnterpriseAssignmentId.
FK lịch/nhóm bảo đảm phiếu đúng nhóm; phiếu mới bắt buộc ThesisIndividual,
đúng người chấm được phân công. Tái sử dụng EvidenceFileUrl/SupersedesEvaluationId
của GV-06 để giữ PDF và chuỗi phiếu điều chỉnh. Không sửa bảng đào tạo/tài khoản,
không seed hoặc đổi điểm cũ. SQL/Entity/DbContext/verifier được cập nhật đồng bộ.

SQL `database/deployment/20261130_GV07.sql` có SHA-256
`730DB68152A0B8D95359D3CBC8B3AA128DB09466F834329C787E556BE2BF2A0C`.
Đã backup COPY_ONLY/CHECKSUM/VERIFYONLY, phục hồi thực tế trên bản
RESTRICTED_USER hiện có và rehearsal đúng hash SQL/backup; đối chiếu dữ liệu cũ
và CHECKDB đạt, không tạo database mới. Hai schema GV-07 đã kiểm chứng:
sạch `487961B99085EC9915C8C5B547D91B3E5832C4903338C4E81EA034B7941CB3CE`,
bản main phục hồi `C99C1C31328874D9A16DA0AC46C4881DB8A0BF4EA45695FEFCBD10634B4927F6`.
Runtime tiếp tục kiểm toàn bộ metadata; giữ sysdiagrams và ordinal được duyệt.

### File, cách sử dụng và kết quả hiện tại

- Admin: `/Admin/ThesisDefense` quản lý hội đồng; `/Admin/Defense` điều kiện,
  lịch và doanh nghiệp; `/Admin/ThesisDefense/Policy/{round}` nhập trọng số;
  `/Admin/ThesisDefense/Grading` theo dõi, xem trước, batch, công bố và Excel.
- Student/Lecturer/Employer: `/{role}/Defense` đúng phạm vi. Lecturer phân biệt
  phiếu GVHD và phiếu thành viên; chỉ người được chỉ định có màn hình xác nhận
  hội đồng. Student xem điểm qua Results sau công bố; tệp được kiểm quyền.
- File chính: `Models/Entities/ThesisDefense.cs`, `Data/DoAnDbContext.Gv07.cs`;
  `Features/Evaluation/Services/ThesisDefenseService*.cs`, ThesisGradingService,
  FinalResultService.Thesis, RoundGradingPolicyService.Thesis; controller/views
  Defense và Admin/ThesisDefense, model/binding/rubric/files/results hiện có.
  SQL/runner GV-07, `tests/Gv07.Checks`, kiểm MVC/main chỉ đọc và tài liệu.
- Ba hồi quy RAM Grading/FinalResults/ThesisWorkflow: **146 + 141 + 169 = 456 đạt**.
  Giữ 262 action cũ, thêm 27 = 289; 159 Razor view discoverable.
- Native SQL/HTTP đã đi qua 42 assertion: chính sách, khóa, điều kiện, quyền,
  lịch/trùng, FK/unique/trigger, phiếu 0–10, ba thành phần và công bố cá nhân.
  Phần điều chỉnh gặp lỗi EF collection/union đã sửa; đang chạy nối tiếp trên
  fixture hiện có. Timeout SQL xuất hiện khi máy thiếu RAM; không tắt guard,
  không đổi cấu hình SQL Server hoặc reset dữ liệu thử.
- Chrome, kiểm tra main chỉ đọc, đối chiếu cuối và cập nhật dung lượng: còn chờ.
  Chưa tự cấu hình trọng số, lịch, điểm hoặc biên bản cho sinh viên thật.
  Không stage/commit/push, không giữ website chạy; chờ chủ dự án nghiệm thu.
### Trạng thái nối tiếp và phần chờ tài nguyên

Bản mã cuối đã build web/GV07/GV04/Grading/FinalResults với 0 lỗi, 0 cảnh báo;
Grading 146 và FinalResults 141 được chạy lại sau sửa, đều đạt. Tổng cùng
ThesisWorkflow 169 đã đạt là 456. Hợp đồng MVC cuối vẫn giữ 262 action cũ,
tổng 289 action và 159 Razor view. Kiểm tra tĩnh bàn giao 1.621 đạt;
`git diff --check` đạt. Chưa coi phần native còn lại hoặc Chrome là đạt.

Các lượt `--continue` sau sửa EF đều timeout ở bước đọc/startup verifier,
chưa ghi thêm dữ liệu. SQL Server đã báo `process_physical_memory_low=True`;
RAM đo trong lần tiếp tục chỉ 0,54–0,91 GiB, lần cuối 0,68 GiB. Đã dừng build
server, build tuần tự không giữ server và thử workstation GC riêng tiến trình
test; không tắt verifier, không đổi cấu hình SQL, không đóng ứng dụng của chủ dự án.
Cần giải phóng thêm khoảng 1–2 GiB RAM để chạy tiếp kiểm SQL/Chrome ổn định.

Main hiện vẫn ở GV-06: **36 bảng nghiệp vụ + sysdiagrams, 17 trigger, một
sequence**. DDL GV-07 mới chỉ ở DB tổng hợp và bản phục hồi. Verifier của mã
GV-07 yêu cầu schema mới; không chạy bản mã này với schema main cũ hoặc nới
guard để chạy tạm. Không có website/bridge kiểm thử được giữ chạy.
Chưa tạo chính sách/trọng số/điểm/lịch/biên bản giả cho sinh viên thật.

Các bước còn lại: dùng fixture đang có để chạy `Gv07.Checks --continue`,
sau đó Chrome, MainApply, main TestServer chỉ đọc và Verify. Runner continuation
kiểm thêm token lịch đã dùng không được replay sau hủy lịch. Giữ fixture,
phiếu/biên nhận/biên bản đã tạo; không chạy lại native từ đầu hay reset.
Backup/rehearsal cần được đối chiếu hash/data/storage còn khớp trước DDL main.

C/F đầu GV-07 91,47/47,97 GiB; cuối lượt tiếp tục 90,32/47,13 GiB.
Đã dọn 1.546 DLL/PDB/EXE của bốn runner đã kiểm xong, 1.494,52 MiB,
theo danh sách tuyệt đối đã xác minh tại
`.qa/test-results/gv07-completed-clean-output.json`. Giữ web Debug và
Gv07/Gv04 Debug đang cần cho kiểm nối tiếp, cùng metadata/config/source,
fixture/PDF/ZIP, log, keys, SQL và backup. Không stage/commit/push.

| Mã | Trạng thái hiện hành |
| --- | --- |
| GV-01 | Chức năng có trên main; chờ chương trình/tín chỉ/mapping chính thức |
| GV-02 | Chức năng có trên main; không tự tạo enrollment khi thiếu nguồn |
| GV-03 | Giữ phân công và những mục còn cần chủ dự án đối chiếu |
| GV-04 | Đã triển khai main; chờ nguồn đối tác/chỉ tiêu/học vụ thật |
| GV-05 | Đã triển khai main; thẩm định theo nội dung hiện hành, chờ nghiệm thu nguồn thật |
| GV-06 | Đã triển khai main; 50/50 theo đợt xác nhận, bảo toàn lịch sử 60/40 |
| GV-07 | Mã/build/hồi quy và SQL/rehearsal đã có; native còn lại, Chrome và main chưa hoàn tất do thiếu RAM |
| GV-08 | Chưa triển khai; không hardcode tín chỉ hoặc tự đặt nguồn thiếu |

<!-- gv07-main-20261130:end -->


<!-- gv06-main-20261130:start -->
<a id="gv06-main"></a>
## GV-06 và đính chính chính sách điểm — 30/11/2026

Tiếp tục từ commit `73c94ed`. **Đã triển khai GV-06 lên `DO_AN_TOT_NGHIEP`**,
kiểm tra sau triển khai đạt. **Chờ chủ dự án nghiệm thu**.
Các trạng thái GV-06 “chưa triển khai” trong mục GV-05 trở về trước là lịch sử.

### Quy định thống nhất cho GV-06–08

- **GV-06:** điểm thực tập chuyên ngành = (điểm doanh nghiệp + điểm GVHD) / 2,
  đúng 50% + 50%; decimal, làm tròn hai chữ số, midpoint away from zero.
  Admin xác nhận chính sách cho đợt mới trước chấm; không tự dùng mặc định 60/40.
  Điểm/phiếu/biên nhận lịch sử 60/40 giữ nguyên, không tính lại khi đọc.
- **GV-07, giai đoạn sau:** đúng ba thành phần GVHD, doanh nghiệp và hội đồng
  bảo vệ; không dùng phản biện như thành phần điểm độc lập trong công thức mới.
  Trọng số cấu hình có tổng 100%; chưa xác nhận thì không tự đặt hay kích hoạt.
- **GV-08, giai đoạn sau:** (điểm thực tập × tín chỉ thực tập + điểm đồ án × tín
  chỉ đồ án) / tổng tín chỉ; lấy từ đúng chương trình đào tạo GV-01, không
  hardcode hoặc điền nguồn thiếu. Chưa bật công thức tổng hợp tín chỉ.
- Mỗi học phần có phiếu doanh nghiệp và phiếu GVHD độc lập. Không sao chép,
  kế thừa hay dùng điểm học phần này cho học phần khác. Chính sách dùng danh
  sách hai/ba thành phần; công thức đồ án hai thành phần cũ chỉ giữ cho lịch sử.
  Đây là chính sách triển khai theo yêu cầu, chưa khẳng định là văn bản trường.

### Chức năng và file liên quan

Admin mở `/Admin/InternshipGrading`, chọn đợt và xác nhận chính sách 50/50 khi
đợt chưa có phiếu/điểm/lịch sử công bố. Theo dõi hai thành phần, lọc/tìm kiếm,
xuất Excel, xem trước và xác nhận công bố từng sinh viên hoặc tối đa 100 hồ sơ.
Thiếu phiếu giữ “chưa đủ”, điểm 0 là điểm hợp lệ. Đợt đã dùng khóa chính sách.
GVHD/doanh nghiệp chấm phiếu đúng phạm vi sau thẩm định GV-05 hiện hành;
minh chứng PDF riêng có kiểm quyền tải. Sau thu hồi công bố có lý do, người
chấm lập phiên bản điều chỉnh; giữ nguyên phiếu/PDF cũ và lịch sử công bố.
Mẫu đã dùng không sửa; có sao chép thành phiên bản mới mặc định chưa kích hoạt.

File chính: `Areas/Admin/{Controllers/InternshipGradingController.cs,Views/InternshipGrading}`;
`Features/Evaluation/Services/{RoundGradingPolicyService,InternshipGradingService,
EvaluationService.Gv06,FinalResultService.Batch,RubricService.Gv06}.cs`, controller
EvaluationFiles, view/model chấm điểm; `Data/DoAnDbContext.Gv06.cs`, Evaluation
entity, SQL/runner GV-06, `tests/Gv06.Checks`. Cập nhật hai AGENTS, hai README,
`docs/business-rules.md`, PROJECT_MAP và hướng dẫn kiểm tra/triển khai.

Thẩm định GV-05 nay gắn nội dung thực hiện, tách khỏi FinalScore và rowversion
kỹ thuật để công bố/thu hồi không tự làm mất thẩm định. Dấu thẩm định cũ vẫn
giữ trong audit; nếu không khớp snapshot nội dung mới, GVHD phải đối chiếu và
thẩm định lại, không tự xác nhận thay. Main chưa có enrollment chính thức.

### Kết quả thực tế và phần còn chờ

- Build web/runner liên quan: 0 lỗi, 0 cảnh báo.
- SQL/HTTP GV-06: 39 đạt, 0 lỗi trên DB tổng hợp dùng chung; kiểm công bố,
  thu hồi, phiên bản phiếu, PDF/quyền, policy freeze/stale, Excel, batch/replay,
  thẩm định và đọc biên nhận cũ 60/40. Phép thử đợt chưa xác nhận dùng rollback.
- Hồi quy RAM Grading/FinalResults/ThesisWorkflow: 146 + 141 + 169 = 456 đạt.
- Hợp đồng MVC: giữ 251 action cũ, thêm 11 = 262; 148 Razor view discoverable.
- Kiểm tra tĩnh bàn giao: 1.600 đạt; `git diff --check` đạt.
- Chrome GV-06: 32 đạt, 0 lỗi; biểu mẫu chấm/thu hồi/điều chỉnh/công bố thực,
  quyền tải, Excel, thẩm định và responsive 320/390/768/1440 px; không lỗi JS/asset.
- Main TestServer chỉ đọc: 34 đạt, 0 lỗi, bốn vai trò; startup verifier đạt,
  SQL interceptor chỉ nhận SELECT, không mở listener/worker hoặc sinh key.
- Runner `scripts/deploy-gv06.ps1` tái sử dụng backup COPY_ONLY/CHECKSUM đã
  VERIFYONLY và bản phục hồi RESTRICTED_USER có sẵn; rehearsal gắn đúng hash
  SQL/backup rồi mới áp dụng main trong transaction, không tạo database mới.
  Sau DDL/TestServer, toàn bộ dữ liệu ở 37 bảng cũ theo cột gốc, tệp/keys và
  CHECKDB đều đạt. Giữ 339 Student, 23 Lecturer, 367 Users; không nhập fixture.

SQL `database/deployment/20261130_GV06.sql` thêm EvidenceFileUrl và
SupersedesEvaluationId cho Evaluations, FK/CHECK và index phiên bản phiếu;
main vẫn 36 bảng nghiệp vụ + sysdiagrams, 17 trigger cũ và một sequence.
Chính sách theo đợt lưu phiên bản append-only trong AuditLogs, không tạo bảng.
Startup verifier kiểm toàn bộ metadata bằng đúng hai fingerprint đã kiểm:
sạch `310AB09CB89F8885F40948DB9372209233DE8F406A11589B09C7E83C055B9C62`,
main `C8209B9D27E4E7DA05C4A173663B856C84DFD45357B6DB9B7E31875D4D3D0E23`.
SQL SHA-256 `6DD3CC9A6444B76071FED5E696D737477BCD4C547F2587E81C9E34CB32442F11`.
Manifest/backup giữ trong kho bảo vệ ngoài Git, không chép bí mật vào tài liệu.

Đã sửa lỗi công bố làm đổi rowversion và mất thẩm định; kiểm lại luồng đạt.
Một lượt SQL bị timeout; đã tiếp tục fixture hiện có, không reset. Assertion
Chrome được sửa để chấp nhận dấu phẩy thập phân trên giao diện Việt Nam.
Các log giữ riêng ở Git root `.qa/test-results/gv06-*`.
C/F đầu lượt tiếp tục 91,47/47,79 GiB; cuối 91,47/47,97 GiB, các bước đều giữ
dự trữ 20 GiB cộng dự trù. Đã dọn đúng 2.318 binary kiểm thử có thể tái tạo,
2.237,48 MiB; giữ web Debug, metadata/config/source/fixtures/log/keys/backup.
Danh sách xác minh tại `.qa/test-results/gv06-clean-output.json`.
Host thử đã dừng, cổng Chrome đã giải phóng; không giữ website chạy.
Stage3 Development giữ bật; appsettings.json bàn giao vẫn tắt mặc định.

Không tự gán chương trình/tín chỉ/enrollment/điểm thật hoặc chính sách cho đợt
main. Chưa triển khai GV-07/GV-08. Chưa kiểm luồng dương tính bằng dữ liệu học
phần chính thức trên main; chờ nguồn thật và chủ dự án nghiệm thu.
Không stage, commit hoặc push.
<!-- gv06-main-20261130:end -->

<!-- gv05-main-20261130:start -->
<a id="gv05-main"></a>
## GV-05 đã triển khai trên main — 30/11/2026

Tiếp tục phần làm dở từ commit `cf6d59c`. Đã áp dụng GV-05 vào
`DO_AN_TOT_NGHIEP`, kiểm tra sau triển khai đạt; **chờ chủ dự án nghiệm thu**.
Các mục GV-04/GV-03 bên dưới là lịch sử, giữ nguyên phần dữ liệu chờ đối chiếu.

- Tận dụng nhật ký/báo cáo thực tập, mốc/báo cáo nhóm, phản hồi, thông báo,
  audit và dashboard. Không tạo bảng mới, không đổi công thức điểm GV-06–08.
- Bổ sung minh chứng nhật ký riêng, yêu cầu sửa của Employer/GVHD, chỉnh sửa
  có lịch sử nội dung trước sửa và chống stale. Số tuần theo lịch đợt.
  Nhật ký đã xác nhận chỉ sửa khi có yêu cầu hợp lệ; sau sửa phải xác nhận lại.
- Theo dõi tiến độ và xuất Excel tại `/Admin/Progress`, `/Student/Progress`,
  `/Lecturer/Progress`, `/Employer/Progress`. Lọc học phần/đợt/khoa/ngành/lớp/
  GVHD/doanh nghiệp/trạng thái; mỗi vai trò chỉ truy cập phạm vi được phép.
  Dashboard có tóm tắt tiến độ; nhắc hạn nối vào cơ chế hiện có.
- Phân công dự kiến không cấp quyền thực hiện. Thực tập cần enrollment/GVHD
  chính thức và tiếp nhận hợp lệ; đồ án giữ đại diện nộp báo cáo chung.
  Thẩm định của GVHD ghi audit gắn snapshot nội dung hiện hành, có lý do
  thu hồi; dữ liệu/điều kiện thay đổi làm thẩm định cũ mất hiệu lực.
  Thẩm định không thay điểm, trạng thái hoàn thành hay kết quả bảo vệ/công bố.

### SQL, bảo toàn và kiểm tra thực tế

`database/deployment/20261129_GV05.sql` chỉ thêm bốn cột vào InternshipDiaries:
EvidenceFileUrl, EnterpriseRevisionRequired, LecturerRevisionRequired, RowVersion.
Main vẫn **36 bảng nghiệp vụ + sysdiagrams = 37 bảng, 17 trigger, một sequence**.
Giữ đủ **339 Student, 23 Lecturer, 367 Users, 3 doanh nghiệp, 1 placement cũ,
0 CourseEnrollments**. Không nhập dữ liệu giả hoặc đổi tài khoản/mật khẩu/GPA.

Runner `scripts/deploy-gv05.ps1` đã backup COPY_ONLY/CHECKSUM, VERIFYONLY,
sao lưu tệp riêng/keys, phục hồi thực tế vào bản RESTRICTED_USER đã có,
rehearsal đúng hash SQL rồi áp dụng main trong transaction. Không tạo DB mới.
Bản phục hồi GV-04 có rowversion kỹ thuật sinh độc lập ở placements/positions:
đã đối chiếu mọi cột nghiệp vụ, giữ digest lịch sử trước khi tái sử dụng.
Bản phục hồi mới phải khớp toàn bộ snapshot, kể cả rowversion.
Sau DDL và TestServer, đối chiếu 37 bảng cũ/tệp/keys và CHECKDB main đều đạt.
Startup verifier tiếp tục kiểm toàn bộ metadata với đúng hai fingerprint:
sạch `AA9B4761AD775FA08AF2C22742030889D5086F995B1B61937871981D963A1FBF`,
main `BC9C3911C1E14DA93F1DA766EEA3D28EBA46354BBA20107CD5712FEC3BFB1D64`.

| Phạm vi | Kết quả cuối |
| --- | --- |
| Build web và runner liên quan | 0 lỗi, 0 cảnh báo |
| Native GV-05 trên DB tổng hợp dùng chung | 21 đạt, 0 lỗi; phạm vi bốn vai trò, Excel, điều kiện, nhật ký/sửa/lịch sử/stale, readiness và GPA; phần biến đổi readiness/GPA rollback |
| Hồi quy ThesisWorkflow RAM/TestServer | 169 đạt, 0 lỗi; báo cáo nhóm, mốc, phiên bản, phản hồi/quyền và ghép chịu ảnh hưởng |
| Main TestServer chỉ đọc | 25 đạt, 0 lỗi; bốn vai trò, trang Progress, startup verifier; interceptor chặn SQL ghi, worker/key generation tắt |
| Hợp đồng MVC/Razor | Giữ 242 action cũ, thêm đúng 9 GV-05 = 251; 145 view Razor discoverable |
| Kiểm tra tĩnh bàn giao | 1.591 đạt; git diff --check đạt |

Đã sửa lỗi build/runner trong lúc làm và chạy lại đúng phạm vi sau sửa.
SQL Server có lúc thiếu bộ nhớ vật lý/chờ RESOURCE_SEMAPHORE gây timeout;
các bước cuối chạy tuần tự đã đạt. Không tắt guard hoặc đổi cấu hình SQL Server.
Không chạy toàn bộ 17 console/12 Chrome; chưa chạy Chrome GV-05 hoặc kiểm
thẩm định dương tính bằng dữ liệu thật trên main vì chưa có enrollment chính thức.

### File chính và cách dùng

- `Features/Shared/{Controllers/ExecutionProgressController.cs,Services/ExecutionProgressService*.cs,ViewModels/ExecutionProgressModels.cs,Views/Progress}`;
  ViewComponent và `wwwroot/css/execution-progress.css`.
- `Features/Internship/Services/InternshipPlacementService.Diaries.cs`, controller
  Student/files, model/view nhật ký; ThesisReportService/ThesisMilestoneService;
  DeadlineReminderService.Execution.cs, Program, dashboard/sidebar.
- `Data/DoAnDbContext.Gv05.cs`, Stage3 mapping/verifier, InternshipDiary entity;
  SQL/runner GV-05, `tests/Gv05.Checks`, runner main chỉ đọc và hợp đồng MVC.

Admin cấu hình mốc đồ án qua chức năng cũ và theo dõi tại Progress.
Student mở hồ sơ thực tập để ghi/bổ sung nhật ký và nộp báo cáo;
đại diện nhóm mở mốc để nộp báo cáo chung. Employer xác nhận/yêu cầu bổ sung
nhật ký; GVHD xem báo cáo, phản hồi và thẩm định khi đủ nội dung.
Trên main, các danh sách chính thức còn trống được hiển thị đúng, không tự seed.

| Mã | Tiến độ |
| --- | --- |
| GV-01 | Có chức năng; chờ chương trình/tín chỉ/mapping chính thức |
| GV-02 | Có tiếp nhận; chưa tự tạo enrollment khi thiếu nguồn |
| GV-03 | Giữ phân công dự kiến và các mục cần đối chiếu |
| GV-04 | Đã triển khai; chờ nguồn đối tác/chỉ tiêu/học vụ thực tế |
| GV-05 | Đã triển khai main và kiểm tra liên quan đạt; chờ nghiệm thu, kiểm giao diện Chrome và vận hành bằng dữ liệu chính thức |
| GV-06 | Chưa triển khai mới; giữ công thức thực tập hiện hành |
| GV-07 | Chưa triển khai hội đồng/công thức mới |
| GV-08 | Chưa triển khai tổng hợp tín chỉ mới |

C/F đầu lượt 91,52/48,62 GiB; cuối lượt sau dọn 91,49/48,26 GiB,
luôn đủ dự trữ 20 GiB tại các lần kiểm tra. Dọn đúng 1.236 DLL/PDB/EXE tạm của
bốn runner, 1.472,85 MiB; giữ web Debug, metadata, source/config/dữ liệu/keys/
backup/log. Danh sách dọn tại Git root `.qa/test-results/gv05-20261130`.
Website/host kiểm thử đã dừng, không có listener được giữ chạy.
Stage3 Development vẫn bật, appsettings.json bàn giao vẫn tắt mặc định.
Không stage, commit hoặc push. Chưa triển khai GV-06–08.
<!-- gv05-main-20261130:end -->


Website quản lý thực tập và khóa luận tốt nghiệp. ASP.NET Core MVC .NET 10, EF Core 10, SQL Server; Boldo cho trang công khai/tài khoản, Gentelella cho dashboard.

**Quy ước cập nhật README — 20/11/2026, theo yêu cầu mới nhất:** mỗi ngày khi hoàn tất công việc, ghi thay đổi, file liên quan, kết quả kiểm tra thực tế và phần còn chờ vào README. **Chủ dự án tự commit và đẩy lên GitHub; trợ lý không tự stage, commit hoặc push nếu chưa được yêu cầu rõ lại cho tác vụ cụ thể.** Quy ước này thay thế yêu cầu tự commit/push trước đó và đã được cập nhật vào hai file `AGENTS.md`. Git root nằm tại `source/DoAnTotNghiep`; cập nhật cả README workspace này và README tại Git root, giữ các chỉnh sửa riêng có sẵn. Dữ liệu SQL, thông tin đăng nhập và bản sao lưu vẫn lưu riêng tại máy.

**Quy ước ghi chú công việc — 15/11/2026:** theo yêu cầu của chủ dự án, từ nay ghi kết quả thay đổi, file liên quan, kiểm thử và phần còn thiếu ngay trong `README.md` này để dễ tìm. Không tự lưu thêm ảnh chụp, bản preview hoặc báo cáo riêng khi chưa được yêu cầu. Vẫn thực hiện kiểm thử phù hợp và báo kết quả ngắn gọn trong cuộc trò chuyện.

**Quy tắc chạy website khi làm việc — 15/11/2026:** sau khi kiểm thử, phải dừng đúng tiến trình ứng dụng do mình khởi chạy và xác nhận các cổng kiểm thử đã được giải phóng. Dừng shell hoặc kết thúc lượt làm việc chưa bảo đảm tiến trình con ASP.NET Core đã dừng. Chỉ giữ website chạy khi chủ dự án yêu cầu rõ; thông báo trạng thái chạy/dừng khi bàn giao. Trước khi build/chạy lại, kiểm tra phiên cũ và nhận diện bằng PID, đường dẫn project; không dừng hàng loạt mọi tiến trình `dotnet` hoặc ứng dụng khác. Ưu tiên TestServer hoặc bản chạy kiểm thử tách biệt, luôn dọn tiến trình sau khi dùng.

<!-- gv04-main-20261129:start -->
<a id="gv04-main"></a>
## GV-04 đã triển khai trên main — 29/11/2026

Đã tiếp tục phần làm dở từ yêu cầu GV-04 tại commit `23d8dca`, hoàn thiện kiểm
tra và áp dụng SQL vào `DO_AN_TOT_NGHIEP`. Mục này là trạng thái mới nhất; các
mục GV-03/Giai đoạn 3 bên dưới được giữ làm lịch sử. Chờ chủ dự án nghiệm thu.

**Main giữ 36 bảng nghiệp vụ + sysdiagrams = 37 bảng, tăng 15 → 17 trigger và
thêm một sequence cấp ID doanh nghiệp. Giữ đủ 339 Student, 23 Lecturer, 367 Users;
3 doanh nghiệp, 1 vị trí, 1 placement cũ và 0 CourseEnrollments không đổi.**
Stage3 Development cục bộ vẫn bật; appsettings.json bàn giao vẫn tắt mặc định.
Ứng dụng/host kiểm thử đã dừng; cổng Chrome 64006 đã được xác minh giải phóng.

### Chức năng và thay đổi database

- Admin quản lý đối tác: thêm/sửa thông tin, lĩnh vực/liên hệ/trạng thái hợp tác,
  tìm/lọc/phân trang, xem chỉ tiêu và lịch sử. Duyệt doanh nghiệp đăng ký vẫn qua
  chức năng đã có. Có thể cấp Employer mới với Excel bàn giao riêng một lần hoặc
  liên kết Employer đang có; không tạo trùng, reset hoặc đổi quyền tài khoản cũ.
- Tận dụng Companies, InternshipPositions và InternshipPlacements, không thêm
  bảng nghiệp vụ. Tách EmployerUserId khỏi CompanyId, bảo toàn toàn bộ ID/liên
  kết cũ; ID đối tác mới được cấp từ sequence âm, không cần tạo tài khoản giả.
  Bổ sung tối thiểu thông tin vị trí/ngành/quyền phân bổ, nguồn phân bổ, enrollment,
  người/thời gian/lý do phân bổ và phản hồi doanh nghiệp, cùng rowversion.
- Admin phân bổ thủ công/tự động, xem trước, điều chỉnh, kiểm tra lại, xác nhận,
  hủy hợp lệ có lý do, xem audit và xuất Excel theo doanh nghiệp/lớp/GVHD/đợt.
  Tự động ưu tiên ngành và kỹ năng đã có dữ liệu, cân bằng tải doanh nghiệp rồi
  ngẫu nhiên khi tương đương; thiếu điều kiện/vị trí thì giữ dòng chưa phân bổ.
- Phân bổ chính thức kiểm lại Student hoạt động, GPA 2.0–4.0, enrollment đúng
  phạm vi, GVHD chính thức GV-03, đợt và đối tác/vị trí. Pending giữ chỗ; từ chối
  hoặc hủy hợp lệ trả chỗ; một student chỉ có một placement còn hiệu lực/đợt.
  Hai kênh tự ứng tuyển và nhà trường dùng chung bộ đếm/khóa chỉ tiêu. Không hạ
  quota dưới số chỗ đã dùng/giữ, không tạo application giả cho phân bổ của trường.
- Employer chỉ xử lý sinh viên thuộc doanh nghiệp liên kết: tiếp nhận/từ chối
  có lý do, xem lịch/GVHD và cập nhật người hướng dẫn tại đơn vị. Student xem
  nơi thực tập của mình; Lecturer xem sinh viên được giao, kể cả chưa phân bổ.
  Tiếp nhận hợp lệ nối vào nhật ký/báo cáo hiện có. Audit/thông báo nằm cùng
  transaction; xác nhận lại dữ liệu khi stale, chống replay và tranh chỗ cuối.
- Giữ lịch sử đã hủy/từ chối; phân bổ lại tạo bản mới. Không hủy bản đã có nhật
  ký/báo cáo/đánh giá. Giữ GVHD theo GV-03 và các công thức điểm đang vận hành.
  Đã sửa quyền tải CV/báo cáo theo tài khoản Employer liên kết và lỗi tràn ngang
  của nhãn hỗ trợ truy cập trong bảng xem trước ở 320px.
- Schema verifier vẫn kiểm toàn bộ metadata, gồm sequence và 17 trigger, chỉ
  nhận đúng hai fingerprint: schema sạch
  `1123B8CE68F63168011B8EF53276D37EB69D2ECD6D32269BEDF8E13273384EBF`, main
  `79E752AC1DFC06FF493C895CAC692E09F39F4D35224108BD730F43686CD575F3`.
  Không bỏ bảng/cột/constraint hoặc tắt guard.

SQL mới `database/deployment/20261129_GV04.sql` có SHA-256
`179A12601D1994EEB6CA90E9EF93C336C6813999F88A11D4BD5F5CFC6047C392`.
Runner `scripts/deploy-gv04.ps1` đã áp dụng đúng hash rehearsal cuối. Tái sử dụng
backup GV-04 COPY_ONLY/CHECKSUM/VERIFYONLY và bản phục hồi RESTRICTED_USER đã có;
không tạo database mới/backup mới trong lượt tiếp tục này. Đối chiếu trước DDL,
trong transaction, sau DDL và sau host chỉ đọc: toàn bộ hàng/cột cũ ở cả 37 bảng,
tệp riêng và keys khớp backup. Main và bản phục hồi đều đạt CHECKDB. Giữ nguyên
15 định nghĩa trigger trước GV-04 và các manifest/receipt lịch sử.

### Kết quả kiểm tra thực tế và output

| Phạm vi | Kết quả |
| --- | --- |
| Build Debug phần GV-04 | 0 lỗi, 0 cảnh báo; artifacts chung, không restore/dependency mới |
| Native SQL/HTTP GV-04 từ lượt trước | Passed: 57, Failed: 0, Skipped: 0; log còn được đối chiếu, không tạo lại fixture để chạy toàn bộ |
| Kiểm bổ sung khi tiếp tục | Passed: 17, Failed: 0, Skipped: 0; SQL trực tiếp, uniqueness/lịch sử/quota, tải tệp đúng quyền, cập nhật sau thay đổi GPA, cân bằng/ngành/kỹ năng |
| Chrome GV-04 | Passed: 43, Failed: 0, Skipped: 0; hủy/phân bổ lại có lịch sử, preview/adjust/confirm, Excel, Employer nhận/cập nhật, Student/Lecturer; 320/390/768/1440px |
| Hồi quy RAM/TestServer chịu ảnh hưởng | EmployerAccess 55, Stage4 85, Grading 146, FinalResults 141, Notifications 183, Reporting 205; tổng Passed: 815, Failed: 0, Skipped: 0 |
| Main qua TestServer chỉ đọc | Passed: 21, Failed: 0, Skipped: 0; bốn vai trò, startup verifier, chặn ghi SQL, worker tắt, dùng keys cũ và tắt tự sinh key; cookie kiểm thử nội bộ, không thử mật khẩu/reset tài khoản |
| Hợp đồng MVC/Razor | Giữ đủ 222 action cũ, thêm 20 GV-04 = 242; 141 view Razor biên dịch đều discoverable |
| Kiểm tra tĩnh bàn giao | 1.576 kiểm tra đạt sau cập nhật tài liệu; không thực thi SQL archive/reference/proposals |

Không chạy lại toàn bộ 17 console/12 Chrome. Log/kết quả nằm trong
`.qa/test-results`, ngoài output có thể dọn. C/F đầu lượt tiếp tục 91.76/48.19 GiB,
thấp nhất ghi nhận 91.75/45.44 GiB; sau dọn 91.75/48.62 GiB, luôn trên dự trữ
20 GiB. Đã dọn đúng 2.772 binary tạm của GV-04 và sáu runner hồi quy, 3.253,45 MiB,
bằng danh sách đường dẫn tuyệt đối đã kiểm, không đi qua reparse point. Giữ web
Debug, metadata nhỏ, mọi source/cấu hình/dữ liệu/keys/backup/log/kết quả.

File chính (tính từ Git root `source/DoAnTotNghiep`):
Areas/Admin/Controllers/{Partners,InternshipAllocation}Controller.cs và Views tương ứng;
Features/Internship/{Services/InternshipAllocation*,Services/InternshipPartnerService.cs,
Services/InternshipCapacity.cs,ViewModels/AllocationModels.cs,Views/Allocations};
Features/{Employer,Student,Lecturer}/Controllers/*AllocationsController.cs;
Data/{DoAnDbContext.Gv04.cs,DoAnDbContext.Stage3.cs,Stage3SchemaVerifier.cs};
Models/Entities/{Company,InternshipPosition,InternshipPlacement}.cs;
các service Registration/AdminAccount, Recruitment/Placement, Evaluation/FinalResult,
Notifications/Dashboard/Reporting chịu ảnh hưởng liên kết Employer;
Program.cs, sidebar, wwwroot/css/allocation.css, SQL/runner/fingerprint,
tests/Gv04.Checks, tests/Completion.Checks/mvc-contract.json, solution,
scripts/verify-handoff.cjs và tài liệu bản đồ/bảo trì/nghiệp vụ/triển khai/kiểm tra.

### Cách sử dụng và phần còn chờ

1. Admin vào **Doanh nghiệp đối tác** (`/Admin/Partners`), nhập thông tin từ nguồn
   đã được cung cấp, đối chiếu hồ sơ cũ trước khi thêm; duyệt Employer đăng ký qua
   chức năng cũ. Cấp/liên kết tài khoản khi cần và bàn giao Excel riêng.
2. Trong chi tiết đối tác, khai báo vị trí, đợt, ngành mục tiêu, yêu cầu và quota
   thực tế; bật nhận phân bổ khi đủ điều kiện hợp tác/tài khoản.
3. Vào **Phân bổ thực tập** (`/Admin/InternshipAllocation`), chọn đợt/sinh viên,
   thủ công hoặc tự động, ghi nguồn/lý do, xem trước và điều chỉnh; xác nhận các
   dòng đạt để chuyển sang chờ Employer. Lọc/xuất Excel hoặc xem lịch sử tại đây.
4. Employer vào `/Employer/Allocations` để tiếp nhận hoặc từ chối có lý do;
   Student/Lecturer theo dõi tại `/Student/Allocations`, `/Lecturer/Allocations`.
   Sau tiếp nhận, dùng liên kết nhật ký/báo cáo và lịch đang có.
5. Checkbox trình diễn chỉ dùng GVHD dự kiến GV-03 để xem trước/xuất Excel;
   không thể xác nhận thành placement chính thức hoặc cấp quyền nộp nhật ký.

Main chưa có nguồn đối tác/chỉ tiêu phân bổ đã đối chiếu và còn thiếu học vụ
chính thức. Giữ nguyên 3 doanh nghiệp cũ, chưa tự bật hợp tác hoặc gán quota mới.
Không tạo doanh nghiệp, GPA, chương trình/tín chỉ, enrollment hoặc placement giả.
339 dòng GV-03 vẫn là phương án dự kiến; 328 sinh viên có GVHD dự kiến chưa được
coi là đủ điều kiện chính thức. Giữ nguyên 10 liên kết GVHD chờ xác minh, 5 khác
biệt họ tên, 2 giữ chỗ và tài khoản không hoạt động.

| Mã | Trạng thái mới nhất |
| --- | --- |
| GV-01 | Chức năng main có sẵn; chờ chương trình/phiên bản/tín chỉ/mapping chính thức |
| GV-02 | Chức năng tiếp nhận có sẵn; chưa nhập enrollment khi thiếu nguồn/cấu hình đã duyệt |
| GV-03 | Giữ nguyên dữ liệu/phương án đã có; các mục đối chiếu còn chờ chủ dự án |
| GV-04 | Đã triển khai SQL/chức năng/main và kiểm tra liên quan đạt; chờ nghiệm thu và nguồn đối tác/chỉ tiêu/học vụ để phân bổ thật |
| GV-05 | Giữ nhật ký/mốc/báo cáo/phản hồi hiện có; phần mới còn chờ |
| GV-06 | Giữ công thức thực tập 60/40; thay đổi mới chờ quy định |
| GV-07 | Giữ hướng dẫn/phản biện 50/50; hội đồng/lịch/công thức mới còn chờ |
| GV-08 | Giữ công bố/thu hồi/export/lịch sử; tổng hợp tín chỉ mới còn chờ |

Tiếp theo: chủ dự án nghiệm thu GV-04, cung cấp/đối chiếu doanh nghiệp, vị trí,
chỉ tiêu và nguồn học vụ chính thức để Admin sử dụng luồng đã có. Chưa tự triển
khai GV-05…GV-08 hoặc xử lý lại dữ liệu GV-03. Không stage, commit hoặc push.
<!-- gv04-main-20261129:end -->

<!-- gv03-main-20261129:start -->
<a id="gv03-main"></a>
## GV-03 trên main và dữ liệu trình diễn — cập nhật tiếp ngày 29/11/2026

Đây là trạng thái mới nhất, thay cho mô tả hiện trạng trước GV-03 ở các mục
Giai đoạn 3 bên dưới; giữ các mục đó làm lịch sử. Đã thực hiện theo yêu cầu
GV-03 và bản bổ sung tài khoản, chưa tự đánh dấu nghiệm thu thay chủ dự án.

**Main có 36 bảng nghiệp vụ + sysdiagrams = 37 bảng, 15 trigger; 339 Student,
23 Lecturer và 367 Users.** Stage3 cục bộ vẫn bật; appsettings.json bàn giao
vẫn tắt. Ứng dụng và host kiểm thử đã dừng, cổng 5107 không còn lắng nghe.

### Dữ liệu, tài khoản và phân công thực tế

| Nội dung | Kết quả đã kiểm chứng |
| --- | --- |
| Nguồn PDF | Đọc đủ 4 trang, đối chiếu trực tiếp 177 mã/họ tên cùng hàng bảng và 21 GVHD; 161 K63, 16 K62; 175 đã đăng ký, 2 giữ chỗ; không trùng mã |
| Student | 320 → 339; bổ sung 19 hồ sơ/tài khoản, liên kết Users/UserRoles/Students bằng dịch vụ Admin hiện có |
| Lecturer | 3 → 23; bổ sung 20 hồ sơ/tài khoản bằng dịch vụ Admin, mã và email đăng nhập nội bộ; không giả mạo email cá nhân/mã giảng viên trường |
| Tài khoản | 328 Users cũ giữ nguyên → thêm 39 = 367; không đổi mật khẩu/hash, quyền, kích hoạt hoặc hồ sơ cũ; 39 mật khẩu mới ngẫu nhiên riêng, hash bằng PasswordHasher |
| Danh mục từ nguồn | Bổ sung 7 lớp K62 và 2 khóa K62/K63; lớp dùng mã ngắn theo quy ước có sẵn vì ClassName là varchar, nhãn PDF đầy đủ giữ trong sheet đối chiếu |
| Phạm vi trình diễn | Thực tập và Đồ án tốt nghiệp (126.1)_TT_01; chủ dự án xác nhận cùng GVHD cho cả thực tập và đồ án, tính tải theo sinh viên một lần |
| Giữ phân công PDF | Giữ đủ 177 dòng và chính xác tên GVHD nguồn; 167 dòng đã liên kết Lecturer, 10 dòng chờ xác minh 1 tên GVHD trùng User chưa có hồ sơ Lecturer; không chọn hoặc tạo tài khoản trùng |
| Bổ sung trình diễn | 160 phân công tự động ngẫu nhiên có cân bằng tải, cùng khoa và tài khoản hoạt động; giữ 1 phân công cũ; 1 Student ngoài PDF không hoạt động được giữ nguyên, chưa phân công |
| Định mức | 23 cấu hình trình diễn, 20 SV/GV/đợt do chủ dự án thiết lập; lưu riêng với định mức chính thức, Admin chỉnh được; không thay MaxThesisQuota đang tính theo nhóm |
| Phân bố tải | 19 GV có 15 SV, 3 GV có 14 SV, 1 GV có 1 SV; tải cao nhất 15/20, không tăng quota hoặc đổi GVHD PDF để cân bằng |
| Trạng thái học vụ | 339 dòng phương án dự kiến, 328 đã có Lecturer và 11 chưa liên kết/phân công; 0 CourseEnrollments và 0 phân công chính thức mới; giữ nguyên 2 giữ chỗ |
| Dữ liệu cần đối chiếu | 5 khác biệt họ tên của hồ sơ đã có được giữ nguyên; chi tiết chỉ nằm trong Excel/kho riêng; GPA mới để NULL, không tự gán chương trình hoặc tín chỉ học vụ |
| Excel riêng | Hai file DANH_SACH_TAI_KHOAN_SINH_VIEN_BO_SUNG.xlsx và DANH_SACH_TAI_KHOAN_GIANG_VIEN_BO_SUNG.xlsx ngoài Git/wwwroot; ACL chỉ chủ máy, SYSTEM và Administrators; đường dẫn bàn giao trực tiếp cho chủ dự án |

Excel sinh viên có 19 tài khoản mới, 320 tài khoản đã có ghi giữ mật khẩu hiện
tại, 339 dòng phân công và 177 dòng đối chiếu nguyên nguồn (kể cả ngày sinh/lớp).
Excel giảng viên có tài khoản mới/cũ, trường hợp chờ xác minh và tải/định mức.
Không đưa PDF, thông tin cá nhân hoặc mật khẩu vào repository/README/log.
AccumulatedCredits=0 ở hồ sơ mới là giá trị kỹ thuật bắt buộc của chức năng
cấp tài khoản hiện có, không phải số tín chỉ đã xác minh; đã ghi rõ trong Excel.

### Triển khai SQL, nghiệp vụ và kiểm tra

- Bổ sung 6 cột nullable phân công vào CourseEnrollments và đúng một bảng
  RoundLecturerQuotas, phân biệt quota theo đợt chính thức với tham chiếu học phần
  trình diễn. Thêm 5 trigger GV-03; giữ nguyên toàn bộ định nghĩa 10 trigger cũ,
  nguồn/batch/định danh bất biến và sysdiagrams/column_id đã được duyệt.
- Startup verifier so sánh toàn bộ metadata bằng đúng hai fingerprint GV-03:
  schema sạch `6E69595DDD308690976E22CD889AF52755E765C2E64C255D0830FFBC5E6C28B2`,
  main `86E638E1398FEA23361639EA6D1744D8C40E37EB8BFF8DE3E54DDA63634F9AE4`.
  Không bỏ bảng/cột/constraints hoặc tắt guard; model tắt/bật là 30/36 bảng nghiệp vụ.
- Backup trước GV-03 đạt COPY_ONLY/CHECKSUM/VERIFYONLY, có bản sao tệp/keys.
  Tái sử dụng bản phục hồi hạn chế truy cập hiện có để phục hồi thật và rehearsal,
  ràng buộc hash SQL mới + backup + schema trước/sau + digest dữ liệu. Không tạo DB
  thử mới hoặc nhập nguồn thật vào DB tổng hợp; giữ manifest/backup cũ.
- DDL main bảo toàn toàn bộ dữ liệu trước đó. Sau cấp tài khoản, đối chiếu các
  hàng đã có trong cả 37 bảng đạt; sau đăng nhập chỉ đọc, 37 bảng vẫn khớp.
  31 tệp cũ gồm keys còn đúng hash; delta tệp riêng là school-plan.dat được mã hóa.
- Admin có quota, danh sách/tìm/lọc/phân trang, nhập Excel, thủ công/tự động,
  preview/confirm, điều chỉnh có lý do/audit và export; Lecturer/Student xem đúng
  phạm vi. Phương án trình diễn mã hóa riêng, không tự sinh enrollment hoặc nhóm.
  Placement/nhóm tạo sau phải khớp nguồn phân công chính thức; kết quả đã đánh
  giá/hoàn tất được bảo vệ.
- Build Debug phần liên quan: 0 lỗi, 0 cảnh báo. Native SQL/HTTP:
  **Passed: 43, Failed: 0, Skipped: 0**. Chrome GV-03:
  **Passed: 24, Failed: 0, Skipped: 0**, 320/390/768/1440px, host và cổng đã dọn.
  Unit cân bằng tải/quota/GPA và kiểm tra tĩnh bàn giao đạt.
- Kiểm đúng 39 mật khẩu mới và role/profile; đăng nhập HTTP thật một Student và
  một Lecturer mới đạt trên main qua TestServer có interceptor chặn ghi,
  worker nhắc hạn tắt, không gửi email. Hai workbook đủ dòng, 39 mật khẩu riêng,
  2 giữ chỗ và 23 quota không vượt 20.
- Hợp đồng MVC: giữ nguyên đủ 212 action cũ, thêm đúng 10 action GV-03 = 222;
  132 Razor view biên dịch đều tìm được. Không chạy lại toàn bộ 17 console/12 Chrome.

File chính (đường dẫn tính từ Git root source/DoAnTotNghiep):
Areas/Admin/{Controllers,Services,ViewModels,Views}/Supervision*;
Features/{Student,Lecturer}/Controllers/*SupervisionController.cs;
Features/Shared/Services/SupervisionDraftStore.cs và Views/Supervision;
Data/DoAnDbContext.Stage3.cs, Data/Stage3SchemaVerifier.cs, Models/Entities;
database/deployment/20261129_GV03.sql, scripts/deploy-gv03.ps1;
Program.cs, Views/Shared/_DashboardSidebar.cshtml, wwwroot/css/supervision.css;
các service InternshipPlacement/ThesisAssignment/ThesisGroup chịu ảnh hưởng;
tests/Gv03.Checks, tests/Completion.Checks/mvc-contract.json,
scripts/verify-handoff.cjs, solution và tài liệu bảo trì/triển khai/kiểm tra.

Dung lượng C/F trước khoảng 92.85/48.68 GiB, thấp nhất khi kiểm 92.52/48.22 GiB,
sau dọn 92.53/48.68 GiB. Tái sử dụng artifacts chung; dọn đúng 398 binary tạm của
runner GV-03, khoảng 464.76 MiB, theo danh sách tuyệt đối và không qua reparse point.
Giữ web Debug, metadata nhỏ, mọi source/config/keys/dữ liệu/backup/log/kết quả;
không tạo bộ output theo ngày hoặc dọn package cache.

### Tiến độ GV-01…GV-08 và phần chờ

| Mã | Trạng thái mới nhất |
| --- | --- |
| GV-01 | Có chức năng trên main; đã bổ sung khóa/lớp từ nguồn được phép; chương trình/phiên bản/tín chỉ/mapping chính thức còn chờ nguồn |
| GV-02 | Luồng nhập/preview/confirm chính thức có sẵn; chưa tiếp nhận học phần khi thiếu cấu hình đào tạo đã duyệt; tài khoản và giữ chỗ không thay thế enrollment |
| GV-03 | Đã triển khai SQL/chức năng/main và phương án trình diễn theo yêu cầu; 43 native + 24 Chrome đạt; chờ chủ dự án nghiệm thu và xác minh 1 GVHD |
| GV-04 | Giữ tuyển dụng/tiếp nhận cũ; phân bổ doanh nghiệp mới chưa triển khai |
| GV-05 | Giữ nhật ký/mốc/báo cáo/phản hồi, một đại diện nộp báo cáo nhóm; phần mới còn chờ |
| GV-06 | Giữ điểm thực tập 60/40; phiếu/công thức mới chờ quy định |
| GV-07 | Giữ hướng dẫn/phản biện và 50/50; hội đồng/lịch/công thức mới còn chờ |
| GV-08 | Giữ công bố/thu hồi/export/lịch sử; tổng hợp enrollment/tín chỉ mới còn chờ |

Tiếp theo: Admin đối chiếu đúng người của 1 User trùng tên trước khi bổ sung hồ sơ
Lecturer, đối chiếu 5 khác biệt họ tên, tiếp nhận nguồn chương trình/tín chỉ/GPA và
phạm vi đào tạo chính thức để chuyển các dòng đủ điều kiện sang phân công chính
thức. Định mức 20 và phạm vi cùng GVHD hai học phần đã được chủ dự án chốt cho
trình diễn; không coi đó là quy định chính thức của nhà trường. Giữ nguyên tài
khoản không hoạt động và mọi mật khẩu cũ. Không tự stage, commit hoặc push.
<!-- gv03-main-20261129:end -->


<!-- stage3-main-live-20261129:start -->
<a id="stage3-main-live"></a>
## Đã triển khai Giai đoạn 3 trên database chính — 29/11/2026

Thực hiện theo yêu cầu mới nhất của chủ dự án: xử lý đúng hai khác biệt metadata,
tận dụng backup/bản phục hồi có sẵn và áp dụng ngay sau khi kiểm chứng đạt.
**DO_AN_TOT_NGHIEP đã có 35 bảng nghiệp vụ + sysdiagrams, 10 trigger;
Stage3 đang bật trên website Development kết nối main.** Các mục dừng ở lỗi
51103 bên dưới là lịch sử trước lần sửa tương thích này. Chờ chủ dự án nghiệm thu,
sẵn sàng chuyển sang GV-03; chưa tự đánh dấu nghiệm thu toàn đồ án.

### Kết quả triển khai và bảo toàn dữ liệu

| Nội dung | Kết quả thực tế |
| --- | --- |
| Server/database | DESKTOP-MBJNK14 / DO_AN_TOT_NGHIEP, SQL Server 16.00.1000, compatibility 160 |
| Trước → sau | 30 → 35 bảng nghiệp vụ; giữ sysdiagrams nên tổng vật lý 31 → 36 bảng; 0 → 10 trigger |
| Bổ sung | TrainingCohorts, TrainingProgramVersions, RoundTrainingScopes, CourseEnrollmentBatches, CourseEnrollments; Students.TrainingProgramVersionId nullable cùng FK/index/check/trigger đã duyệt |
| Dữ liệu cũ | Digest/count của cả 31 bảng cũ khớp backup trước/sau DDL và sau đăng nhập/GET; đủ 320 Student, giữ password hash/GPA/credits/hồ sơ/báo cáo/điểm/publication/AuditLogs |
| Dữ liệu mới | Cả 5 bảng rỗng, 320 Student có FK mới NULL; không seed, tự gán chương trình/tín chỉ hoặc nhận danh sách học phần giả |
| File và keys | 31 tệp riêng tư, gồm 4 tệp keys, còn khớp SHA-256 với backup; không đưa dữ liệu thật ra dịch vụ ngoài/Git |
| Backup | Tái sử dụng backup COPY_ONLY/CHECKSUM 12.09 MiB hiện có; VERIFYONLY và đối chiếu dữ liệu main/storage xác nhận còn phù hợp trước DDL |
| Rehearsal mới | Dùng lại DO_AN_STAGE1_TEST_RESTORE_STAGE3_20261129; script đã sửa đạt, CHECKDB đạt, metadata đúng giá trị tính trước; không tạo DB/backup mới |
| Main sau DDL | Fingerprint đúng, dữ liệu cũ nguyên vẹn và CHECKDB đạt |
| Website | Chạy lại binary mới tại http://localhost:5107, PID 18464, Development; startup verifier đạt; worker nhắc hạn giữ tắt |
| Stage3 | appsettings.Development.json cục bộ: Enabled=true; các giá trị cấu hình khác giữ nguyên. appsettings.json bàn giao vẫn false; file cục bộ chứa kết nối không đưa vào Git |

### Cách sửa 51103, giữ nguyên kiểm tra an toàn

SQL preflight vẫn kiểm đầy đủ cột/thứ tự/type/default/computed, PK/FK, index,
CHECK và trigger, chấp nhận đúng hai trạng thái raw metadata đã kiểm chứng:

- Baseline sạch: `0945C7C971EDB32BAB7F2146D8BF38F57D417824E83B022871DF495E3F331ACF`.
- Baseline main, giữ sysdiagrams và column_id=12:
  `63745FD2DB82B684B66C7EF71CBF06505B6E113BEF483119B833C022ADBF6B11`.
- Sau triển khai sạch: `084A525DFB4526183E3801AAA50E1F912E3F3CC14DF391C3267A9E3D91756B7B`.
- Sau triển khai main: `071268F24CE9F9804B8F538B299EE1F54B50462934AC34280797148BE3C40B64`.

Fingerprint main sau DDL được tính trước từ schema sạch đã kiểm chứng cộng đúng
delta metadata được duyệt; phép biến đổi cũng tái tạo khớp tuyệt đối baseline
main trước DDL. Rehearsal và main đều khớp giá trị dự đoán. Không xóa sysdiagrams,
tạo lại cột Companies, bỏ so sánh metadata hoặc chấp nhận một fingerprint tùy ý.
Đã đối chiếu toàn bộ thân DDL/transaction/10 trigger với artifact trước sửa:
**không thay đổi**. Chỉ mở rộng allowlist metadata chính xác.

Backup giữ manifest gốc và hash SQL tại thời điểm sao lưu. Rehearsal mới ràng buộc
hash script đã sửa + hash backup + server/database + fingerprint trước/sau;
Apply kiểm đúng receipt này, backup/storage và dữ liệu nguồn trước khi ghi.
Receipt rehearsal cũ thất bại được giữ, không viết lại thành thành công.

### Kiểm tra có phạm vi đã chạy

| Phần | Kết quả |
| --- | --- |
| Build riêng web Debug, artifacts dùng chung, --no-restore | PASS, 0 warning/0 error; không build toàn solution hoặc một bộ Release mới |
| Guard/metadata trên DB chung | 16 Passed, 0 Failed; giữ biến thể sạch, kiểm biến thể main và từ chối fingerprint chưa duyệt; chỉ đọc, không tạo tài nguyên |
| HTTP thật trên main | 34 Passed, 0 Failed ở lần cuối; không cộng các lần sửa kỳ vọng URL của script kiểm tra |
| Đăng nhập | Cả Admin, Student, Lecturer, Employer dùng tài khoản kiểm tra đã tồn tại và gói DPAPI cục bộ; cookie/CSRF thật, không giả claims, không tạo/reset tài khoản |
| Password | Kiểm trước rằng hasher trả Success, không phải SuccessRehashNeeded; digest sau đăng nhập chứng minh password hash không đổi |
| GV-01/GV-02 | Admin GET khóa, chương trình/tín chỉ, form chương trình, scope, mapping, tiếp nhận và danh sách học phần đều 200 trên main |
| Student/quyền | AcademicEligibility, hồ sơ và dashboard đều 200; Student/Lecturer/Employer bị chặn khỏi quản trị đào tạo |
| Sau HTTP | Toàn bộ dữ liệu cũ, file/keys còn khớp backup; không ghi fixture hoặc thử POST nghiệp vụ lên main |

Tận dụng các kết quả native SQL/EF/HTTP/concurrency/Chrome trước đây cho logic
không đổi. Không chạy lại 17 console hoặc 12 Chrome. Các lần kiểm tra đầu đã sửa
kỳ vọng URL dashboard thực tế /Admin, /Student… và Location tuyệt đối/tương đối;
không phải thay code ứng dụng để vượt kiểm tra.

### Database và tài nguyên được giữ

- Hai DB tổng hợp DEPLOY_TOOL_…27A20FF99C và …4AFA641351 đã được dọn ở lượt trước;
  không tạo lại. Giữ DB thử dùng chung DO_AN_STAGE1_TEST_STAGE3_20261128.
- Giữ bản phục hồi chứa dữ liệu thật, ONLINE/RESTRICTED_USER, để đối chiếu; không
  đưa fixture vào hoặc nối với host thử tổng hợp. Giữ main, DoAn, aaa, hệ thống
  và toàn bộ backup cũ; không xóa MDF/LDF/BAK trực tiếp.
- F trước khoảng 49.59 GiB, sau 48.70 GiB; C trước khoảng 93.38 GiB, sau
  93.11 GiB. Chỉ tạo output web Debug cần chạy, trong artifacts chung;
  không tạo bản clone hoặc bộ output kiểm thử mới theo ngày.

### Tiến độ GV-01…GV-08 và phần còn lại

| Mã | Trạng thái sau triển khai main |
| --- | --- |
| GV-01 | Chức năng khóa/chương trình/phiên bản/tín chỉ/scope/mapping đã mở trên main; chờ nguồn chính thức để nhập, không tự đặt dữ liệu |
| GV-02 | Chuẩn bị/preview/confirm/danh sách học phần SQL đã tích hợp main; chờ danh sách chính thức và phạm vi đào tạo; không tự coi 320 tài khoản là đã đăng ký học phần |
| GV-03 | Sẵn sàng chuyển sang phân công giảng viên theo yêu cầu mới sau nghiệm thu; giữ luồng/quota cũ, chưa triển khai phần mới |
| GV-04 | Giữ tuyển dụng/tiếp nhận; phân bổ doanh nghiệp mới còn chờ |
| GV-05 | Giữ nhật ký/mốc/báo cáo/phản hồi và một đại diện nộp chung; phần mới còn chờ |
| GV-06 | Giữ thực tập 60/40 và phiếu cũ; công thức/phiếu mới chờ quy định |
| GV-07 | Giữ hướng dẫn/phản biện và 50/50; hội đồng/lịch/công thức mới còn chờ |
| GV-08 | Giữ publication/revoke/export/history; tổng hợp theo enrollment/credits mới còn chờ |

Chưa nhập dữ liệu đào tạo/học phần thật khi chưa được trường cung cấp; chưa chạy
CRUD thử có ghi trên main hoặc kiểm tải production/SMTP thật. Nếu cần quay về
luồng cũ, giữ schema và dùng binary hiện tại tương thích trigger với Stage3 tắt;
không DROP bảng mới hoặc tự restore đè dữ liệu đang vận hành.

Đã cập nhật hai AGENTS theo quy định mới: tập trung main, kiểm đúng phạm vi, dùng
DB/artifacts chung và giữ dự trù dung lượng; các phép ghi fixture vẫn chỉ ở DB
tổng hợp. Không tự stage/commit/push. Bằng chứng local ở workspace
`.qa/stage3-rollout-20261129/` và Git root `.qa/test-results/stage3-main-20261129/`.
Thông tin đăng nhập chỉ được giải mã trong bộ nhớ, không ghi vào log/báo cáo.
<!-- stage3-main-live-20261129:end -->

<!-- stage3-rollout-20261129:start -->
<a id="stage3-rollout-20261129"></a>
## Triển khai Giai đoạn 3 có điều kiện — kết quả thực tế 29/11/2026

Chủ dự án đã phê duyệt triển khai chính thức khi các điều kiện an toàn đạt.
**Chưa áp dụng SQL lên main: artifact đã duyệt trả lỗi 51103 trên bản phục hồi
vì fingerprint baseline không khớp.** Đây là điều kiện dừng trước DDL đã được
chủ dự án chỉ định; không phải chờ duyệt lại thiết kế hoặc quyền triển khai.
Stage3 vẫn tắt; chưa chuyển sang GV-03 và chưa tự ghi nghiệm thu.

### Database đã dọn và được giữ

- Đã xác minh rồi DROP qua SQL Server đúng hai database
  `DO_AN_STAGE1_TEST_DEPLOY_TOOL_20261129_27A20FF99C` và
  `DO_AN_STAGE1_TEST_DEPLOY_TOOL_20261129_4AFA641351`: mỗi DB khớp baseline 30
  bảng, chỉ 7 dòng fixture đã biết, các bảng khác rỗng, không có session/lock
  khác. Không ALTER SINGLE_USER, cưỡng chế ngắt kết nối hay xóa MDF/LDF bằng tay.
- Giữ main `DO_AN_TOT_NGHIEP`, DB thử dùng chung
  `DO_AN_STAGE1_TEST_STAGE3_20261128`, `DoAn`, `aaa`, mọi DB hệ thống và mọi backup.
- Tạo đúng một DB phục hồi được cấp phép:
  `DO_AN_STAGE1_TEST_RESTORE_STAGE3_20261129`, ONLINE/RESTRICTED_USER. DB này chứa
  dữ liệu thật, được giữ để xử lý tương thích; không trộn với fixture tổng hợp,
  không chạy website/worker/email trên bản phục hồi.

### Backup, phục hồi và bảo toàn dữ liệu

| Nội dung | Kết quả thực chạy |
| --- | --- |
| Đích | SQL Server DESKTOP-MBJNK14, 16.00.1000, compatibility 160, Windows authentication; main ONLINE |
| Backup main | COPY_ONLY + CHECKSUM, tệp mới 12.09 MiB, RESTORE VERIFYONLY và hash tệp đạt; không ghi đè backup cũ |
| Storage/keys | 31 tệp riêng tư được sao lưu và khớp SHA-256, gồm 27 tệp App_Data và 4 tệp DataProtection keys |
| Phục hồi thực tế | RESTORE sang DB riêng đạt, CHECKDB đạt; không chỉ dựa vào VERIFYONLY |
| Dữ liệu cũ | 31 bảng thực tế khớp số dòng và digest trước/sau backup, trên bản phục hồi và sau thử SQL; main không có DDL/DML từ lượt này |
| Student | Toàn bộ 320 hồ sơ Student đang có được giữ cùng tài khoản, password hash, GPA/credits, báo cáo, điểm/publication và AuditLogs; không xuất dữ liệu cá nhân |
| SQL chính trên bản phục hồi | Lỗi 51103 ngay tại guard baseline; không thêm bảng/cột/trigger và không sửa dữ liệu |
| Main trước/sau | 30 bảng nghiệp vụ + dbo.sysdiagrams = 31 bảng; 0 bảng Stage3 mới, 0 trigger; fingerprint nguyên vẹn |
| DB thử dùng chung | Fingerprint 35 bảng/10 trigger vẫn khớp bản đã kiểm chứng |
| Kiểm tra bổ sung | 13 Passed, 0 Failed: runner PowerShell chỉ đọc DB chung và các guard; không tạo thêm DB/fixture/backup/output build |
| Website | Stage3:Enabled=false; chưa bật model 35 bảng hoặc chạy kiểm tra đăng nhập/GV-01/GV-02 trên main khi guard còn không khớp |
| Dung lượng sau lượt này | F khoảng 49.59 GiB, C khoảng 93.38 GiB; không tạo bộ output 10–20 GiB mới |

Backup, storage, keys và manifest nằm trong thư mục ACL hạn chế ngoài Git:
`%LOCALAPPDATA%/DoAnStage3Protected-20261129/stage3-DO_AN_TOT_NGHIEP-20261128T182314Z-898b889191484538806bcfcb4e656f40/`.
Tên thư mục dùng UTC; ngày bàn giao dùng UTC+7. Keys được kiểm byte/hash trên cùng
máy/tài khoản, chưa kiểm bằng host phục hồi hoặc chuyển identity giải mã khác.

### Điểm dừng schema đã xác định chính xác

- Main có thêm `dbo.sysdiagrams`: 5 cột, clustered PK `diagram_id` và unique key
  `(principal_id,name)`; baseline 30 bảng sạch không có bảng phụ này.
- `Companies.VerifiedByUserId` là int nullable và FK khớp, nhưng `column_id=12`
  trên main, `11` trong baseline. Các metadata khác trong phép đối chiếu đầy đủ
  của cột/type/default/computed/PK/FK/index/CHECK/trigger đều khớp.
- Baseline SQL yêu cầu
  `0945C7C971EDB32BAB7F2146D8BF38F57D417824E83B022871DF495E3F331ACF`.
  Main và bản phục hồi, trước/sau, đều là
  `63745FD2DB82B684B66C7EF71CBF06505B6E113BEF483119B833C022ADBF6B11`.
  Không đổi SQL đã duyệt, fingerprint, schema main hoặc startup verifier để bỏ
  qua sai khác; không xóa sysdiagrams hay tạo lại cột cũ để ép khớp.

### Công cụ đã sửa và phần còn thiếu

- Sửa lỗi OrderedDictionary: nhãn Keys che thuộc tính Keys làm bỏ sót kho
  DataProtection. Backup thật đã kiểm được đủ 4 tệp keys sau khi sửa.
- Rút gọn tên thư mục vật lý RESTORE, chặn đường dẫn SQL dài hơn 259 ký tự và
  dự trù thêm mức trống 20 GiB. Đường dẫn thử cũ dài 265 ký tự; lần restore mới
  đã thành công. Chưa khẳng định nguyên nhân duy nhất của assertion cũ vì không
  đọc được ERRORLOG với quyền hiện tại.
- Đổi kiểm tra công cụ sang mặc định chỉ đọc database dùng chung; không chạy
  lại toàn bộ suite hoặc tạo thêm database tổng hợp theo mỗi lần chạy.
- Còn xử lý tương thích giữa artifact SQL, metadata thực tế và startup verifier
  trên chính DB phục hồi đã giữ. Sau khi kiểm chứng xong mới thực hiện trình tự
  main và kiểm tra bốn tác nhân/GV-01/GV-02; chưa bật Stage3 hoặc nhập dữ liệu giả.
  Nếu main có thay đổi kể từ backup, phải đối soát và có backup phù hợp trước
  lần áp dụng thật. Thiết kế 5 bảng/FK nullable giữ nguyên.

| Mã | Trạng thái hiện tại |
| --- | --- |
| GV-01 | Đã triển khai/kiểm kỹ thuật trên SQL thử; main bị chặn ở baseline, chưa vận hành dữ liệu chương trình/tín chỉ thật |
| GV-02 | Đã triển khai/kiểm kỹ thuật trên SQL thử; main chưa bật nguồn enrollment, không tự gán danh sách cho K63 |
| GV-03 | Giữ phân công/ghép/quota cũ; chưa bắt đầu yêu cầu phân công chủ động mới |
| GV-04 | Giữ tuyển dụng/tiếp nhận; phân bổ doanh nghiệp mới chưa triển khai |
| GV-05 | Giữ nhật ký/báo cáo/phản hồi và một đại diện nộp chung; phần mới còn chờ |
| GV-06 | Giữ công thức thực tập 60/40; công thức/phiếu mới chờ quyết định |
| GV-07 | Giữ hướng dẫn/phản biện và 50/50; hội đồng/lịch/công thức mới còn chờ |
| GV-08 | Giữ publication/revoke/export/history; tổng hợp mới theo enrollment/credits còn chờ |

File liên quan: hai README, hai AGENTS, `docs/stage3-deployment.md`,
`scripts/deploy-stage3-main.ps1`, `scripts/stage3-deployment-common.ps1` và
`tests/Stage3.SqlChecks/deployment-tool.ps1`. Bằng chứng cục bộ ở workspace
`.qa/stage3-rollout-20261129/`; không có dữ liệu cá nhân trong báo cáo này.
Không tự stage, commit hoặc push.
<!-- stage3-rollout-20261129:end -->

<!-- disk-cleanup-20261129:start -->
## Dọn output theo phê duyệt — 29/11/2026

Ưu tiên xử lý dung lượng theo phê duyệt riêng của chủ dự án. Giai đoạn 3 và việc
áp dụng database chính tiếp tục tạm dừng; không đánh dấu công cụ triển khai đang
dở là hoàn tất. Không build, restore, chạy Chrome test, tạo database/backup mới,
đổi csproj/dependency hay stage/commit/push trong lượt dọn này.

### Kết quả thực tế

- Đã xóa **108557 tệp output có thể tái tạo**, tổng kích thước
  **119.45 GiB**, theo danh sách từng tệp trong các output
  đã kiểm kê. Không xóa đệ quy thư mục cha hoặc dọn TEMP/Recycle Bin toàn hệ thống.
- Trước dọn: F trống **15.54 MiB**, C trống
  **23.66 GiB**. Sau dọn: F **49.59 GiB**,
  C **93.51 GiB**. Mức tăng dung lượng trống đo thực tế:
  F **49.57 GiB**, C **69.85 GiB**.
- Tệp không xóa được: **0**. Những tệp bị loại khỏi danh sách
  vì cần bảo vệ hoặc chưa chắc chắn được giữ nguyên, không tính là đã xóa.

| Nhóm | Số tệp xóa | Kích thước tệp xóa (GiB) | F trống sau nhóm (GiB) | C trống sau nhóm (GiB) |
| --- | ---: | ---: | ---: | ---: |
| F_QA | 35314 | 38.01 | 38.09 | 23.43 |
| F_Git | 8193 | 9.28 | 47.39 | 23.43 |
| F_Tests | 2607 | 2.20 | 49.59 | 23.43 |
| C_TEMP | 62443 | 69.96 | 49.59 | 93.51 |

### Kiểm chứng và dữ liệu được giữ

- Trước/sau dọn, trước khi cập nhật tài liệu: **29429 tệp
  được giữ khớp tập đường dẫn, kích thước và thời gian ghi**;
  **19833 tệp được đối chiếu thêm SHA-256**. Bao gồm source,
  .git, mọi thay đổi chưa commit, cấu hình, App_Data/StudentImports kể cả bản sao
  trong output, keys, fixtures nguồn, log/kết quả, source/clone tạm và cache offline
  trong phạm vi đã kiểm kê. Thư viện giữ lại và cache offline được đối chiếu
  metadata, không đọc lại toàn bộ binary; source, .git, cấu hình và dữ liệu riêng
  tư thuộc phần đối chiếu nội dung. Không in dữ liệu riêng tư hoặc mật khẩu vào log.
- Git status và danh sách tracked trước/sau dọn giống nhau. Các thay đổi của
  script Giai đoạn 3 từ lượt trước được giữ nguyên. Sau bước bàn giao chỉ bổ sung
  hai README và hai AGENTS theo yêu cầu; không thay source hoặc cấu hình build.
- Metadata trạng thái/đường dẫn/kích thước file của tất cả database người dùng
  và danh mục/kích thước/thời gian ghi backup SQL trước/sau giống nhau. MDF/LDF/BAK,
  SQL, database chính/thử và dữ liệu K63 đều nằm ngoài danh sách xóa.
- Không phát hiện tiến trình sử dụng các đường dẫn output được duyệt tại lúc
  kiểm tra; không dừng tiến trình người dùng. Kiểm từng đường dẫn tuyệt đối,
  không đi theo reparse point và loại mọi tệp tracked khỏi danh sách xóa.
- Nhật ký cục bộ ở workspace: .qa/disk-cleanup-20261129/20261128T180020Z-f69e2c6a/.
  Có danh sách tracked/status, danh sách output đã xác minh/đã xóa nén nhỏ,
  số đo từng nhóm và cleanup-receipt.json; không tạo backup nội dung output.

### Quản lý output từ nay

Hai AGENTS bổ sung yêu cầu kiểm dung lượng trước build/restore/test, giữ tối thiểu
20 GiB trên ổ hệ thống và ổ output cộng đủ dự trù tác vụ; dùng chung Git-root/artifacts,
tách log/kết quả/dữ liệu riêng tư, chỉ giữ Debug/Release cần thiết và dọn output tạm
đã xác minh. Ghi dung lượng trước/sau các lượt kiểm thử lớn vào hai README; giữ
nguyên chất lượng kiểm thử.

Đã đối chiếu source: nhiều project kiểm thử tham chiếu ứng dụng có SkiaSharp,
trong khi output cũ có nhiều bản runtime/DLL/PDB theo project và Debug/Release.
Việc rà soát cách sao chép dependency/PDB và ngăn dữ liệu nghiệp vụ đi vào output
cần một lượt riêng; **chưa sửa cấu hình build trong lượt này**.
<!-- disk-cleanup-20261129:end -->
<!-- stage3-approved-20261129:start -->
<a id="stage3-approved"></a>
## Giai đoạn 3 được phê duyệt — triển khai và kiểm chứng SQL thử, 28–29/11/2026

Tiếp tục đúng **81fd48fc25584fda9ceb53943b9b691d4e1fa5b2**, main, cây làm việc
sạch trước lượt này. Chủ dự án đã phê duyệt thiết kế và cấp phép tạo database
thử trên SQL Server hiện tại. Những mục bên dưới giữ nguyên lịch sử; mô tả cũ
WAITING_APPROVAL/chưa có entity/confirm không còn là trạng thái của bản mới.
**Không tự nghiệm thu thay chủ dự án; chưa áp dụng database chính.**

### Đã triển khai

- Tạo mới **DO_AN_STAGE1_TEST_STAGE3_20261128** sau kiểm tên chưa tồn tại;
  baseline 30 bảng rỗng → bổ sung thành **35 bảng, 10 trigger**. Chỉ dữ liệu tổng
  hợp: tài khoản/khóa/program/tín chỉ/mapping/đợt/danh sách phục vụ test, không
  sao chép K63 hoặc dữ liệu cá nhân thật. Giữ DB thử để đối soát, không reset/xóa.
  Các lệnh SQL thành công chỉ dùng master để kiểm/tạo tên thử và DB thử; không
  SELECT dữ liệu, DDL hoặc DML trên DO_AN_TOT_NGHIEP.
  Kiểm cuối: DB ONLINE, SQL Server16.00.1000;218 Users/188 Students,9 khóa,
  11 program,15 scope,19 batch,110 enrollment,182 audit. Tất cả là fixture
  tổng hợp của các lần chạy, không phải số liệu sinh viên/trường thật.
- [Thiết kế đã duyệt](docs/stage3-design.md) giữ 5 bảng và FK nullable trong
  Students. Bổ sung kỹ thuật **CreationTransactionId** do SQL tự sinh trong
  batch; trigger ngăn giả mạo, sửa/xóa và thêm enrollment sau transaction tạo
  batch. Không đổi nghiệp vụ đã phê duyệt hoặc tạo thêm thực thể/bảng.
- SQL preflight kiểm đầy đủ metadata 30 bảng trước DDL, không chỉ OBJECT_ID:
  columns/type/length/precision/null/default/computed/identity/collation,
  PK/FK/composite/delete-update/trust, CHECK, unique/index/filter/include và
  trigger. Fingerprint chuẩn hóa CRLF/LF; không dùng số bảng thay bằng chứng.
- Thêm 5 entity; Student thêm FK/navigation; mapping thủ công Database First
  và computed/rowversion. **Không scaffold toàn project, không migration**.
  Hai composite scope FK có principal nullable được SQL kiểm; navigation EF
  dùng PK ScopeId để không biến hai FK XOR thành alternate key bắt buộc khác null.
- `Stage3:Enabled=false` mặc định; model 30 bảng bỏ qua bảng/cột mới, source
  Unavailable và không mở ghi chính thức khi main chưa tương thích. Mode 35
  bảng chỉ bật sau startup verifier. Cache key tách model, OUTPUT tắt cho 10
  bảng khi bật; 5 bảng cũ giữ tương thích OUTPUT cả khi tắt mode. Policy/source
  dùng DbContext đều **Scoped**, store singleton chỉ giữ DTO.
- `/Admin/Training`: khóa đào tạo; chương trình theo khóa/ngành/phiên bản;
  hai tín chỉ/tổng computed; sửa Draft, duyệt, ngừng dùng mới; scope theo từng
  loại đợt; ánh xạ Student có nguồn, stale check và audit. Nội dung đã duyệt
  bất biến, không sửa lịch sử hoặc tự gán chương trình/tín chỉ K63.
- `/Admin/CourseEnrollments`: chọn scope server → Excel/thủ công qua reader/
  validator hiện có → preview riêng 15 phút → xác nhận → batch/enrollment/
  AuditLogs **cùng transaction Serializable** và khóa nghiệp vụ. Recheck GPA,
  active/role, mapping, scope/program/đợt và trùng trước lưu. TTL404, stale409,
  replay409; một lô thành công hoặc rollback toàn bộ, không silently bỏ dòng.
- `/Admin/CourseEnrollments/List`: danh sách chính thức, tìm/lọc/trạng thái/GPA,
  phân trang server20, xuất toàn bộ bộ lọc. Dòng GPA thấp vẫn được giữ. Student
  chỉ xem chương trình/tín chỉ và điều kiện của mình ở AcademicEligibility;
  mapping/account/GPA đạt không thay thế enrollment thật. GPA hợp lệ2.0–4.0,
  không nợ môn, không ngưỡng tín chỉ tích lũy. Không tạo/reset/kích hoạt tài
  khoản hay sửa GPA/credits/điểm trong luồng tiếp nhận.
- Adapter SQL đọc snapshot theo module/đợt, cache trong một request. Đã đo
  native **1 SELECT cho vòng đánh giá 26 sinh viên**, không query từng người;
  không coi đây là benchmark tải production hoặc execution-plan nghiệm thu.
- [Artifact triển khai chính](database/deployment/20261128_Stage3_APPROVED.sql)
  đã chuẩn bị, **chưa chạy main**. Hai opt-in mặc định tắt, DDL trùng phần đã
  kiểm native; [hướng dẫn](docs/stage3-deployment.md) có backup/rehearsal,
  compatibility, bảo trì, thứ tự bật app và phục hồi/sửa tiến, không DROP để rollback.

### Tiến độ GV-01…GV-08

| Mã | Đã làm/kế thừa | Trạng thái và phần còn chờ |
| --- | --- | --- |
| GV-01 | Quản lý khóa/program/version/credits/computed/duyệt/scope/mapping, audit, rowversion và SQL thật | **Đã triển khai và kiểm kỹ thuật trên SQL thử**; chờ chủ dự án nghiệm thu, nguồn/mapping/tín chỉ thật và phê duyệt triển khai main |
| GV-02 | Excel/thủ công, preview, confirm transaction/audit/replay/stale, persistence, list/filter/page/export, adapter và Student | **Đã triển khai và kiểm kỹ thuật trên SQL thử**; chờ chủ dự án nghiệm thu và vận hành nguồn/danh sách thật sau triển khai được duyệt |
| GV-03 | Giữ ghép/phân công/quota cũ, policy dùng nguồn SQL khi bật | PARTIAL; phân công chủ động/định mức mới ngoài phạm vi |
| GV-04 | Giữ tuyển dụng/ứng tuyển/tiếp nhận, dùng điều kiện hiện hành | PARTIAL; phân bổ doanh nghiệp hàng loạt/capacity mới ngoài phạm vi |
| GV-05 | Giữ nhật ký/mốc/báo cáo/phản hồi, một đại diện nộp chung | PARTIAL; quy trình hoàn thành/minh chứng mới ngoài phạm vi |
| GV-06 | Giữ thực tập60/40, rubric và biên nhận cũ | PARTIAL; công thức/phiếu mới chờ quyết định riêng |
| GV-07 | Giữ hướng dẫn/phản biện khác người, điểm50/50 | WAITING_APPROVAL cho hội đồng/lịch/quyền/công thức mới |
| GV-08 | Giữ kết quả riêng, publication/revoke/export/history | WAITING_APPROVAL cho tổng hợp theo cặp enrollment/credits/chính sách |

Không triển khai định mức, phân bổ, hội đồng hoặc công thức mới. Không tự ghi
nghiệm thu toàn đồ án hoặc đánh dấu 8/8.

### Kiểm tra thực tế của lượt phê duyệt

| Phần | Kết quả thực chạy |
| --- | --- |
| Debug/Release toàn solution, gồm runner SQL chỉ build | **PASS, mỗi cấu hình0 warning/0 error** |
| Native schema/10 trigger | **53 Passed,0 Failed,0 Skipped**: đa dòng, PK/FK/composite/CHECK/XOR/unique, decimal/GPA, history, TID batch, cấm thêm vào batch đã commit và rollback |
| Native EF/HTTP/concurrency | **55 Passed,0 Failed,0 Skipped**: identity/computed/rowversion, model30/35, ghi legacy, cohort→program→approve→mapping→scope→Excel→preview→confirm→SQL→Student; role/CSRF/IDOR/overposting, thấp GPA, thiếu enrollment, stale GPA, TTL/replay, source1 query/26 SV, hai Admin, lỗi SQL audit51297 rollback toàn lô, rowversion stale và deadlock thật có kiểm soát |
| Native Chrome giao diện mới | **49 Passed,0 Failed,0 Skipped**: tạo/duyệt/mapping/scope, Excel/confirm SQL, export và Student GPA thấp;320/390/768/1440px, không lỗi JS/assets; host/cổng đã đóng |
|17 console suite Debug | **3.672 Passed,0 Failed,0 Skipped** theo kết quả cuối từng suite, không cộng chạy lặp |
| Các console | Completion504; Usability746; FinalResults141; Stage1 241; Stage2 109; ThesisRounds97; ThesisTopics129; ThesisGroups88; ThesisWorkflow169; Grading146; Reporting205; Notifications183; Stage4 85; HomePortal573; Profile155; EmployerAccess55; StudentProvisioning46 PASS quan sát được |
|12 Chrome hồi quy chuẩn | **1.770 Passed,0 Failed,0 Skipped**: Completion102; Usability1082; FinalResults34; Stage1 16; Stage2 30; ThesisTopics43; ThesisWorkflow33; Grading52; Reporting67; Notifications64; HomePortal151; Profile96. Các host/cổng đều đã đóng |
| MVC | **212 action,128 compiled Razor view**; thêm đúng13 action, đối chiếu199 action cũ nguyên vẹn, không regenerate để bỏ khác biệt |
| Static handoff | Đối chiếu source/docs/assets, SQL guard/FK/candidate keys, query metadata runtime/standalone đồng nhất và deployment DDL trùng SQL thử; **1.515 kiểm tra tĩnh đạt**, chỉ kiểm text SQL; không dùng static thay kết quả native |

Kết quả SQL thật khác với RAM: native chạy đúng DB thử bằng Windows identity
được cấp phép, không chạy StudentAccounts.Checks lên main. Native fixtures đã
commit được giữ trong DB thử, gồm cả các lần chạy lại; số test tổng dùng kết
quả cuối, không cộng những lần thất bại/chạy lặp. Thư mục log tổng hợp fixture
ở `$checkArtifacts/results`, `native-schema.log`, `native-workflow.log`,
`native-chrome.log`, `all-chrome.log`; không có dữ liệu thật.

### Lỗi phát hiện và đã sửa

- SQL Server không bind cột vừa ALTER trong cùng batch: tách ALTER/FK/index
  thành các EXEC có giới hạn bên trong transaction. Chạy lại thành công sau
  full baseline preflight; không có schema áp dụng dở.
- Batch bất biến vẫn có thể bị thêm enrollment về sau: thêm dấu transaction
  do SQL sinh và guard, kiểm native cả giả dấu/lô cũ/đa dòng.
- Truy vấn lọc trên record constructor không dịch SQL: lọc/count/page entity
  trước projection, không chuyển sang AsEnumerable hoặc tải hết để lọc.
- Tránh nhập nhầm dấu thập phân theo locale: dùng number input và binder số
  invariant đã có; kiểm Chrome credits3.25+6.75 và tổng SQL10 (chỉ fixture).
- Fingerprint trigger khác do CRLF/LF: chuẩn hóa definition trước XML/hash;
  baseline và schema cuối được kiểm lại, query runtime/script được đối chiếu.
- SQL sandbox không xác thực Windows: native dùng identity đã được cấp phép.
  Probe PowerShell ban đầu lỗi thuộc tính builder; chuyển sang dựng mới target
  master/test với keyword chuẩn, allowlist và ErrorAction Stop trước khi mở.
- Fixture mới resolve PasswordHasher sai root và fixture cũ resolve policy
  khi còn giả định Singleton: sửa dùng scope, không đổi điều kiện nghiệp vụ.
  ThesisWorkflow chạy lại169 PASS; native fault audit phải đúng SQL51297.
- Chrome native kiểm sinh viên trên trang đầu khi danh sách đã phân trang:
  sửa bước test tìm đúng mã qua search rồi kiểm; giao diện thật vẫn phân trang.

### Cách dùng và việc tiếp theo

1. Trong môi trường đã được bật/kiểm schema: Admin → Khóa và chương trình →
   tạo khóa, bản Draft với tín chỉ/nguồn, duyệt. Khi thay nội dung đã dùng, tạo
   version mới; không sửa trực tiếp cấu hình cũ.
2. Đối chiếu chương trình từng sinh viên hiện có từ văn bản chính thức; lập
   scope chương trình của đúng module/đợt, cùng khoa. Không suy K63 từ tên lớp.
3. Tiếp nhận → chọn module/đợt/scope → Excel mẫu kỹ thuật hoặc MSSV mỗi dòng →
   xem mọi lỗi/cảnh báo/GPA → xác nhận rõ ràng. Source school không phải mẫu cấp
   tài khoản. TTL15 phút,10 MB/10.000 dòng, MSSV Text, không công thức/GPA/password.
4. Mở danh sách chính thức tìm/lọc/page/export. Student → Hồ sơ → Điều kiện
   đăng ký học phần; thấy thông tin của mình, mapping không tự cấp quyền tham gia.
5. Chủ dự án nghiệm thu bản thử; main chỉ được triển khai sau quyết định riêng
   và backup/metadata/compatibility/restore rehearsal. Hiện flag main vẫn tắt.
   Rút/khôi phục có ảnh hưởng phân công/điểm và các phase sau cần quy trình riêng.

Lệnh build/kiểm từ Git root:

```powershell
$checkArtifacts = Join-Path $env:TEMP 'DoAnStage3Approved-20261128'
dotnet restore DoAnTotNghiep.slnx --artifacts-path $checkArtifacts --packages "$env:USERPROFILE/.nuget/packages" --source "$env:USERPROFILE/.nuget/packages" -p:NuGetAudit=false
dotnet build DoAnTotNghiep.slnx -c Debug --no-restore --artifacts-path $checkArtifacts
dotnet build DoAnTotNghiep.slnx -c Release --no-restore --artifacts-path $checkArtifacts
$env:CHECK_ARTIFACTS = $checkArtifacts
node scripts/run-checks.cjs
node scripts/run-browsers.cjs
node scripts/verify-handoff.cjs
```

Native launcher chỉ DB thử, có opt-in riêng; lệnh và ý nghĩa dữ liệu tại
[stage3-deployment](docs/stage3-deployment.md). Restore dùng cache có sẵn, không
đổi dependency ứng dụng, không chứng minh restore Internet sạch. Test SQL thêm
project dùng lại package kiểm tra đã có. Chưa kiểm production rights/load/SMTP/
Internet/backup/restore thật hoặc dữ liệu K63; không có script main được chạy.

**Git:** giữ HEAD81fd48f, không stage/commit/push. **Website:** website chính
không khởi động, host SQL/RAM kiểm thử đã dừng và cổng đã được kiểm đóng.
Không tạo PROJECT_PROGRESS.md, không xóa file hoặc sửa lịch sử README.

<details><summary>File thêm/sửa trong Git root; ngoài ra cập nhật README workspace</summary>

- `Areas/Admin/Controllers/CourseEnrollmentsController.cs`
- `Areas/Admin/Controllers/TrainingCatalogsController.cs`
- `Areas/Admin/Services/CourseEnrollmentPreparationService.Official.cs`
- `Areas/Admin/Services/CourseEnrollmentPreparationService.cs`
- `Areas/Admin/Services/CourseEnrollmentPreparationStore.cs`
- `Areas/Admin/Services/CourseEnrollmentService.cs`
- `Areas/Admin/Services/TrainingCatalogService.cs`
- `Areas/Admin/ViewModels/CourseEnrollmentModels.cs`
- `Areas/Admin/ViewModels/CourseEnrollmentPreparationModels.cs`
- `Areas/Admin/ViewModels/TrainingCatalogModels.cs`
- `Areas/Admin/Views/CourseEnrollments/Index.cshtml`
- `Areas/Admin/Views/CourseEnrollments/List.cshtml`
- `Areas/Admin/Views/CourseEnrollments/Preview.cshtml`
- `Areas/Admin/Views/TrainingCatalogs/Cohort.cshtml`
- `Areas/Admin/Views/TrainingCatalogs/Index.cshtml`
- `Areas/Admin/Views/TrainingCatalogs/Mapping.cshtml`
- `Areas/Admin/Views/TrainingCatalogs/Program.cshtml`
- `Areas/Admin/Views/TrainingCatalogs/Scope.cshtml`
- `Data/DoAnDbContext.Management.cs`
- `Data/DoAnDbContext.Stage3.cs`
- `Data/DoAnDbContext.cs`
- `Data/Stage3SchemaVerifier.cs`
- `DoAnTotNghiep.slnx`
- `Features/Shared/Services/SqlCourseEnrollmentSource.cs`
- `Features/Student/Services/AcademicEligibilityService.cs`
- `Features/Student/ViewModels/AcademicEligibilityViewModel.cs`
- `Features/Student/Views/AcademicEligibility/Index.cshtml`
- `Models/Entities/CourseEnrollment.cs`
- `Models/Entities/CourseEnrollmentBatch.cs`
- `Models/Entities/RoundTrainingScope.cs`
- `Models/Entities/Student.cs`
- `Models/Entities/TrainingCohort.cs`
- `Models/Entities/TrainingProgramVersion.cs`
- `PROJECT_MAP.md`
- `Program.cs`
- `README.md`
- `Views/Shared/_DashboardSidebar.cshtml`
- `appsettings.json`
- `database/README.md`
- `database/deployment/20261128_Stage3_APPROVED.sql`
- `database/proposals/20261128_Stage3_CourseEnrollments_DRAFT.sql`
- `docs/MAINTENANCE_GUIDE.md`
- `docs/business-rules.md`
- `docs/course-enrollment-policy.md`
- `docs/deployment.md`
- `docs/feature-matrix.md`
- `docs/stage3-deployment.md`
- `docs/stage3-design.md`
- `docs/testing.md`
- `scripts/run-stage3-native.ps1`
- `scripts/stage3-schema-fingerprint.sql`
- `scripts/stage3-sql.ps1`
- `scripts/verify-handoff.cjs`
- `tests/Completion.Checks/mvc-contract.json`
- `tests/Stage1.Checks/TestApp.cs`
- `tests/Stage3.SqlChecks/Concurrency.cs`
- `tests/Stage3.SqlChecks/Program.cs`
- `tests/Stage3.SqlChecks/Stage3.SqlChecks.csproj`
- `tests/Stage3.SqlChecks/Workflow.cs`
- `tests/Stage3.SqlChecks/browser-checks.cjs`
- `tests/Stage3.SqlChecks/fixture.sql`
- `tests/Stage3.SqlChecks/native-schema.ps1`
- `tests/ThesisWorkflow.Checks/AutomaticMatching.cs`
- `wwwroot/js/training-catalogs.js`

</details>

<!-- stage3-approved-20261129:end -->

<!-- stage3-20261128:start -->
<a id="stage3-implementation"></a>
## Giai đoạn 3 — thiết kế cuối cùng và luồng chuẩn bị, 28/11/2026

Tiếp tục từ **b9d2f01**, nhánh main; working tree sạch trước tác vụ này. Phạm
vi GV-01, GV-02 và GPA + danh sách học phần; không mở rộng sang phân công mới,
hội đồng hoặc công thức điểm mới. Những mục README phía dưới giữ nguyên lịch
sử. Các mô tả cũ về thêm CohortId vào Classes/Students hoặc chưa có DI/form
preview được thay bằng nội dung lượt này, không phải trạng thái hiện tại.

### Kết quả triển khai và quyết định thiết kế

- Rà soát 30 bảng từ entity/DbContext, DDL baseline và service thực tế; không
  SELECT database chính. [Một thiết kế khuyến nghị](docs/stage3-design.md):
  **5 bảng mới, chỉ thêm Students.TrainingProgramVersionId nullable** vào bảng
  cũ. Khi được duyệt và áp dụng mới là 35 bảng; hiện vẫn 30 entity/mapping.
  Không thêm CohortId trùng ở Classes/Students; khóa/ngành xác định qua program.
  Không gộp tài khoản, nguyện vọng, placement và đăng ký học phần.
- [SQL DRAFT bổ sung](database/proposals/20261128_Stage3_CourseEnrollments_DRAFT.sql)
  có PK/FK/composite FK/XOR/unique, tín chỉ decimal và tổng computed, chương
  trình có phiên bản, lịch sử bất biến và rowversion. **Mới soạn/kiểm tĩnh,
  chưa native, chưa áp dụng**. Mặc định RETURN, từ chối main, không seed/reset.
  Có 10 guard trigger, gồm 5 trên bảng cũ Students/Classes/Majors/hai loại đợt;
  cần release EF OUTPUT tương thích và kiểm hồi quy ghi trước vận hành. Kế
  hoạch backup, chuyển đổi, phục hồi và ma trận native đã ghi trong thiết kế.
- `/Admin/CourseEnrollments` đã nối **Controller → Service → EF query** với
  reader/validator hiện có. Chọn module/đợt thật; nhập Excel hoặc MSSV thủ công;
  đối chiếu mã/tên/lớp/khoa, hoạt động/role và GPA; preview lỗi, tìm/lọc/phân
  trang 20 dòng, xuất **toàn bộ** nguồn. Dòng trùng, mã không tìm thấy và GPA
  thấp được giữ để đối chiếu. Không tạo tài khoản hoặc sửa dữ liệu học vụ.
- Mẫu Excel kỹ thuật rỗng ghi rõ không phải mẫu nhà trường, không có sinh viên
  giả/GPA/tín chỉ. Kiểm upload dùng lại reader, không thêm dependency. Kết quả
  riêng từng Admin, cache DTO 15 phút, mỗi người một preview; tạo mới thay cũ.
  Đọc/xuất kiểm lại Admin hiện hành; Admin khác không truy cập được token.
- Quy tắc điều kiện dùng chung kiểm thêm phiên bản chương trình, ngành và tín
  chỉ cấu hình hợp lệ; GPA vẫn 2.0–4.0, không ngưỡng tín chỉ tích lũy. Student
  chỉ thấy chương trình/tín chỉ/tổng của chính mình từ snapshot đã xác nhận,
  hoặc nhãn chưa có nguồn; không hiện số minh họa. Giao diện giữ template cũ.
- **Chưa có xác nhận tiếp nhận, CRUD khóa/program/scope hoặc adapter DB** vì
  schema chưa được duyệt/kiểm native. Không tạo lớp rỗng/form giả lưu. Nguồn
  production vẫn Unavailable, preview không chứng nhận đăng ký hoặc cấp quyền.
  Không chạy SQL/main, không thay entity/DbContext, không đổi 318 tài khoản,
  GPA, mật khẩu, tín chỉ tích lũy hoặc kết quả thật; không gửi thông báo/email thật.

### Tiến độ GV-01…GV-08

Chưa đánh dấu nghiệm thu thay chủ dự án. GV-01 và GV-02 **chưa hoàn thành**.

| Mã | Đã có sau lượt này | Còn chờ | Trạng thái |
| --- | --- | --- | --- |
| GV-01 | Rà soát 30 bảng, thiết kế khóa/program/version/credits/scope và SQL DRAFT; contract điều kiện/tín chỉ | Duyệt thiết kế, SQL thử native, nguồn mapping/tín chỉ chính thức, entity/CRUD/phê duyệt và lưu cấu hình | WAITING_APPROVAL |
| GV-02 | HTTP Excel/thủ công → đối chiếu tài khoản/GPA → preview riêng → tìm/lọc/page/export; quyền/CSRF/giả request/cache đã kiểm | Nguồn và mẫu chính thức, scope được duyệt, adapter DB, confirm transaction/audit/replay, danh sách persist và native | PARTIAL |
| GV-03 | Giữ phân công/ghép/quota hiện có, kiểm GPA+danh sách+program cho thao tác mới | Phân công chủ động và định mức SV/đợt mới | PARTIAL, ngoài phạm vi lượt này |
| GV-04 | Giữ ứng tuyển/tiếp nhận; kiểm điều kiện trước tạo placement | Phân bổ doanh nghiệp hàng loạt/capacity/suitability | PARTIAL, ngoài phạm vi lượt này |
| GV-05 | Giữ nhật ký/mốc/báo cáo/phản hồi, một đại diện nộp chung | Nối enrollment đã persist, minh chứng/quy trình mới | PARTIAL, ngoài phạm vi lượt này |
| GV-06 | Giữ thực tập 60% Employer +40% Lecturer và biên nhận cũ | Công thức/phiếu mới được phê duyệt | PARTIAL, ngoài phạm vi lượt này |
| GV-07 | Giữ hướng dẫn/phản biện khác người và điểm 50/50 | Hội đồng/thành viên/lịch/quyền chấm/công thức mới | WAITING_APPROVAL |
| GV-08 | Giữ kết quả riêng, công bố/thu hồi/xuất và lịch sử | Kết quả kết hợp theo đúng enrollment/program/credits/chính sách | WAITING_APPROVAL |

### Kiểm tra thực tế của lượt Giai đoạn 3

- Build toàn solution Debug và Release: **đều PASS, 0 warning, 0 error**.
- Completion sau thay đổi: **498 Passed, 0 Failed, 0 Skipped**. Kiểm program
  thiếu/sai/credits, GPA biên; preview HTTP/Excel/thủ công, quyền/CSRF/overposting,
  IDOR Admin khác, active recheck, TTL/thay cache, trùng/sai khoa/nguồn, lọc/page,
  export và công thức; mã học phần/đợt và thời điểm snapshot trong Excel. Đo SQLite 1 và 24 MSSV: **3 SELECT/lần, 0 write**; không
  suy thành benchmark SQL Server. Mọi fixture học vụ chỉ trong RAM.
- Chrome Completion: **102 Passed, 0 Failed, 0 Skipped**; form/preview thật,
  phân trang/GPA thấp/tải mẫu/xuất, Excel hỏng, focus lỗi, 320/390/768/1440px.
- Hợp đồng MVC: **199 action, 122 Razor view**; thêm đúng 5 action mới,
  giữ hợp đồng 194 action cũ, không regenerate snapshot để bỏ qua lỗi.
- 17 console suite Debug: **3.666 Passed, 0 Failed, 0 Skipped**; Completion
  được chạy lại với 498 assertion trên bản cuối. Tổng lấy kết quả cuối mỗi suite,
  không cộng lặp: Completion498, Usability746, FinalResults141, Stage1 241,
  Stage2 109, ThesisRounds97, ThesisTopics129, ThesisGroups88, ThesisWorkflow169,
  Grading146, Reporting205, Notifications183, Stage4 85, HomePortal573,
  Profile155, EmployerAccess55, StudentProvisioning46 dòng PASS quan sát được.
- 5 suite Chrome: **1.464 Passed, 0 Failed, 0 Skipped**: Completion102,
  Usability1.082, HomePortal151, Profile96, ThesisWorkflow33. Có chạy lại
  Completion sau điều chỉnh cuối; không cộng kết quả lặp vào tổng.
- `verify-handoff.cjs`: **1.470 kiểm tra tĩnh đạt**; chỉ đọc SQL như text,
  kiểm đường dẫn/asset và cấu trúc FK, không thực thi SQL. Hai mục README
  khớp sau chuẩn hóa link; lịch sử README Git root và 194 MVC contract cũ
  được đối chiếu nguyên vẹn với HEAD.
- Chưa kiểm native SQL Server (FK/index/trigger/OUTPUT/rowversion/tranh chấp),
  confirm rollback/audit/replay trên schema mới, nguồn Excel/mapping chính thức,
  dữ liệu thật/Production hoặc backup/restore thực tế. Không chạy SQL runner.

Lỗi và xử lý trong lượt này: đưa thông báo validation ra ngoài form điều kiện
để lỗi đọc DB vẫn hiện khi danh sách đợt trống; focus lỗi từ JavaScript phù hợp
vị trí mới. Tách tên action POST CreatePreview/GET Preview để route redirect rõ
ràng. Giới hạn nhập thủ công đủ 10.000 mã 20 ký tự với xuống dòng Windows CRLF;
query theo lô 500 mã, không truy vấn mỗi sinh viên. Đối chiếu riêng
trigger với EF OUTPUT; chỉ ghi yêu cầu tương thích trong thiết kế, chưa đổi mapping.

### Cách sử dụng và bước tiếp theo

1. Admin → menu **Chuẩn bị danh sách học phần** → chọn học phần, tải các đợt.
2. Chọn đợt, ghi văn bản/nguồn cần đối chiếu; tải mẫu kỹ thuật nếu chưa có mẫu
   phù hợp. Worksheet DanhSach gồm MaSinhVien, HocPhan, MaDot, KhoaDaoTao.
   MSSV dạng Text, không công thức; tối đa 10 MB/10.000 dòng. Hoặc chọn thủ công,
   mỗi dòng một MSSV. Không nhập GPA/password/tín chỉ vào nguồn này.
3. **Xem trước đối chiếu** → xem lỗi/cảnh báo, tìm/lọc/chuyển trang hoặc xuất
   toàn bộ. Chỉ Admin tạo được xem; hết 15 phút/tạo mới/restart thì cung cấp lại.
   Không có nút confirm; kết quả không cấp quyền đăng ký.
4. Student → Hồ sơ → Điều kiện đăng ký học phần; chọn đúng học phần/đợt để xem
   trạng thái và tín chỉ đã xác nhận hoặc nhãn chưa có nguồn.
5. Chủ dự án duyệt [thiết kế cụ thể](docs/stage3-design.md), sau đó cấp phép SQL
   thử riêng và cung cấp nguồn khóa/program/credits/mapping/phạm vi có thẩm quyền.
   Kiểm native trước cập nhật entity/mapping và triển khai CRUD/confirm/adapter.
   Duyệt thiết kế không tự cho phép áp dụng main. Bảo toàn một đại diện nộp báo cáo.

Lệnh kiểm thử tại Git root, đầu ra tạm ổ C để không ghi artifacts lên ổ F:

```powershell
$checkArtifacts = Join-Path $env:TEMP 'DoAnStage3-20261128'
dotnet restore DoAnTotNghiep.slnx --artifacts-path $checkArtifacts --packages "$env:USERPROFILE/.nuget/packages" --source "$env:USERPROFILE/.nuget/packages" -p:NuGetAudit=false
dotnet build DoAnTotNghiep.slnx -c Debug --no-restore --artifacts-path $checkArtifacts
dotnet build DoAnTotNghiep.slnx -c Release --no-restore --artifacts-path $checkArtifacts
$env:CHECK_ARTIFACTS = $checkArtifacts
node scripts/run-checks.cjs
node scripts/run-browsers.cjs Completion.Checks Usability.Checks HomePortal.Checks Profile.Checks ThesisWorkflow.Checks
node scripts/verify-handoff.cjs
```

Restore dùng cache có sẵn; không đổi dependency hoặc xác nhận restore Internet
sạch. Log tổng hợp fixture tại `$checkArtifacts/results`; không chứa dữ liệu thật.
**Git:** giữ HEAD b9d2f01, thay đổi chưa stage; không stage/commit/push.
Website chính không khởi động; các host RAM do lượt này mở đã dừng,
launcher Chrome xác nhận cổng đã giải phóng trước bàn giao.

### File liên quan

Không xóa file. Cập nhật hai README độc lập, giữ lịch sử riêng. Các file thêm/sửa
trong Git root (ngoài ra có README workspace):

<details><summary>Danh sách file</summary>

- `Areas/Admin/Controllers/CourseEnrollmentsController.cs`
- `Areas/Admin/Services/CourseEnrollmentPreparationService.cs`
- `Areas/Admin/Services/CourseEnrollmentPreparationStore.cs`
- `Areas/Admin/Services/CourseEnrollmentPreviewValidator.cs`
- `Areas/Admin/ViewModels/CourseEnrollmentPreparationModels.cs`
- `Areas/Admin/ViewModels/CourseEnrollmentPreviewModels.cs`
- `Areas/Admin/Views/CourseEnrollments/Index.cshtml`
- `Areas/Admin/Views/CourseEnrollments/Preview.cshtml`
- `Features/Internship/Views/Internships/_Academic.cshtml`
- `Features/Shared/Services/CourseEnrollmentEligibility.cs`
- `Features/Student/Views/AcademicEligibility/Index.cshtml`
- `Features/Thesis/Views/ThesisWorkflow/_Academic.cshtml`
- `PROJECT_MAP.md`
- `Program.cs`
- `README.md`
- `Views/Shared/_DashboardSidebar.cshtml`
- `database/README.md`
- `database/proposals/20261128_Stage3_CourseEnrollments_DRAFT.sql`
- `docs/MAINTENANCE_GUIDE.md`
- `docs/business-rules.md`
- `docs/course-enrollment-policy.md`
- `docs/deployment.md`
- `docs/feature-matrix.md`
- `docs/native-sql-validation.md`
- `docs/stage3-design.md`
- `docs/testing.md`
- `scripts/verify-handoff.cjs`
- `tests/Completion.Checks/CourseEnrollmentPreviewChecks.cs`
- `tests/Completion.Checks/InternshipAcademicChecks.cs`
- `tests/Completion.Checks/Program.cs`
- `tests/Completion.Checks/Stage3PreparationChecks.cs`
- `tests/Completion.Checks/browser-checks.cjs`
- `tests/Completion.Checks/mvc-contract.json`
- `tests/Stage1.Checks/TestApp.cs`
- `tests/ThesisGroups.Checks/Program.cs`
- `wwwroot/css/course-enrollments.css`
- `wwwroot/js/course-enrollments.js`

</details>

<!-- stage3-20261128:end -->

<!-- course-enrollment-20261128:start -->
<a id="course-enrollment-decision"></a>
<a id="teacher-requirements"></a>
## Thay quy định học vụ: GPA và danh sách học phần chính thức — 28/11/2026

Tiếp nhận từ **0210f62**, main, working tree sạch. Đây là quyết định mới thay
quy định bắt buộc xác minh nợ môn ngày27/11 và quy định thực tập trước đó ngày28/11.
Nhà trường xét duyệt học vụ/nợ môn trước khi cấp danh sách học phần; **website
không quản lý hoặc xác minh nợ môn nữa**. Giữ nguyên lịch sử README bên dưới,
không dùng các quy định/schema 15 bảng cũ làm thiết kế đang có hiệu lực.

Cả thực tập và khóa luận cần GPA hợp lệ **2.0–4.0**, có tên trong danh sách học
phần chính thức được trường xét duyệt và Admin tiếp nhận, Student hoạt động,
đúng khoa/khóa đào tạo/phạm vi đợt, thời gian và ràng buộc nghiệp vụ tương ứng.
**Không có tín chỉ tích lũy tối thiểu.** Danh sách tài khoản và danh sách học
phần là hai danh sách khác nhau; không mặc định318 K63 đã đăng ký học phần.
Mở đợt/lập nhóm độc lập với việc từng sinh viên đủ điều kiện.

### Đã điều chỉnh và phần có thể sử dụng

- **DONE trong RAM/HTTP/Chrome:** bỏ UnverifiedThesisAcademicSource,
  UnverifiedInternshipAcademicSource, hai interface/record xác minh, DebtStatus
  và các cột/bộ lọc/guard nợ môn. Hai policy dùng
  [CourseEnrollmentEligibility](Features/Shared/Services/CourseEnrollmentEligibility.cs).
  Cấu hình GPA/tín chỉ cũ không thay quy định mới.
- **DONE trong phạm vi chỉ đọc:** Admin tìm mã/tên/lớp, lọc và phân trang20 dòng
  cho cả hai học phần ở `/Admin/RoundReadiness`. Hiển thị mã, tên, lớp, khóa,
  GPA, trạng thái có tên trong danh sách học phần, kết quả và lý do. Khóa chưa
  được đối chiếu ghi rõ, không suy từ MSSV/CohortYear.
- **DONE trong phạm vi chỉ đọc:** Student mở Hồ sơ → **Điều kiện đăng ký học phần**
  tại `/Student/AcademicEligibility`; chỉ đọc tài khoản trong cookie, không cho
  form/query giả chọn StudentId khác. Kiểm tra riêng học phần và đợt cùng khoa.
- **DONE về guard đã kiểm thử:** thiếu/sai/rút/trùng enrollment, sai khoa/khóa/
  học phần/đợt, GPA thiếu/ngoài thang/dưới2.0 hoặc Student không hoạt động đều
  không được tạo đăng ký mới. Ứng tuyển/tiếp nhận và chốt khóa luận kiểm lại nguồn;
  preview ghép có version enrollment. Giữ quyền, CSRF, lịch, sĩ số, quota và
  thuật toán ghép. Không tự áp dụng lại điều kiện để sửa phân công/điểm đã chốt.
- **PARTIAL Giai đoạn3:** thêm [reader Excel](Areas/Admin/Services/CourseEnrollmentExcelReader.cs),
  bổ sung GPA từ snapshot tham chiếu vào [validator preview](Areas/Admin/Services/CourseEnrollmentPreviewValidator.cs).
  Đọc theo ánh xạ cột/worksheet tường minh; chặn công thức/macro/link ngoài,
  giới hạn dung lượng/giải nén/dòng/cột, giữ MSSV dạng Text và dòng trùng để đối
  chiếu. Bộ chuẩn bị chưa có DI, form nhập, endpoint xác nhận hoặc thao tác ghi.
  Không tái dùng chức năng cấp tài khoản để nhập học phần.

**Chưa sẵn sàng vận hành danh sách thật:** nguồn hiện tại
`UnavailableCourseEnrollmentSource` báo chưa tích hợp schema; không trả về có tên
trong danh sách và không cho toàn bộ sinh viên đạt GPA đăng ký. Không có provider
trả giả “không nợ môn”. Nguồn danh sách đã tích hợp nhưng không có dòng được phân
biệt với nguồn chưa tích hợp. Fixture danh sách chỉ có trong tests/RAM, bị chặn
trên SQL. Chưa xác nhận nhập Excel hoặc ghi enrollment thật.

### Thiết kế trình duyệt và tiến độ GV-01…GV-08

[Quy định và thiết kế hiện hành](docs/course-enrollment-policy.md) bỏ
**AcademicVerifications** và **AcademicVerificationEvents** khỏi phương án15
bảng, còn **13 bảng đề xuất** (tổng43 nếu tất cả được duyệt). Không thêm bảng/cột
nợ môn thay thế. CourseEnrollmentBatches và AuditLogs giữ nguồn, người, thời
điểm và lịch sử; dùng CourseEnrollments để xác định danh sách học phần.

Giai đoạn3 đề nghị duyệt trước **5 bảng**: TrainingCohorts,
TrainingProgramVersions, RoundTrainingScopes, CourseEnrollmentBatches,
CourseEnrollments. Tài liệu đã trình bày kiểu cột, PK/FK/composite FK, XOR,
unique/index, mapping nullable Classes/Students, bất biến chương trình/scope,
preview/xác nhận/replay/rút và kiểm thử SQL riêng. Chưa sinh/áp dụng DDL Giai đoạn3,
scaffold hoặc đổi30 entity/DbContext. Hai SQL DRAFT học vụ cũ còn nguyên lịch sử,
đã được đánh dấu SUPERSEDED và có PRINT/RETURN vô điều kiện trước DDL; không chạy.

**Nghiệm thu vẫn0/8, do chủ dự án quyết định.** Những phần mới dưới đây chưa
được coi là đầy đủ chỉ vì code nền hoặc kiểm tra RAM đã đạt.

| Mã | Đã có trong lượt này/kế thừa | Chưa làm hoặc cần duyệt | Trạng thái |
| --- | --- | --- | --- |
| GV-01 | Thiết kế khóa/chương trình, tín chỉ có phiên bản và phạm vi đợt; giữ danh mục lớp/ngành/khoa hiện có | Schema5 bảng Giai đoạn3, nguồn khóa/tín chỉ/mapping chính thức, UI quản lý và lưu trữ | WAITING_APPROVAL |
| GV-02 | Reader Excel chuẩn bị, preview MSSV/khoa/khóa/đợt/trùng và GPA; quy tắc danh sách chính thức; Admin/Student xem điều kiện | Mẫu/nguồn thật, adapter DB, nhập thủ công/Excel qua HTTP, xác nhận transaction/audit/idempotency và đối soát | PARTIAL |
| GV-03 | Đăng ký/chốt mới kiểm lại GPA+danh sách; giữ ghép/phân công, quota và lịch sử đang có | Phân công trường chủ động, quota theo SV/đợt mới và chuyên môn có cấu trúc | PARTIAL |
| GV-04 | Kênh tuyển dụng/tiếp nhận hiện có kiểm đúng enrollment; không tạo placement khi không đủ điều kiện | Phân bổ doanh nghiệp từ danh sách học phần, capacity/suitability, preview và xác nhận theo quy trình mới | PARTIAL |
| GV-05 | Giữ nhật ký, báo cáo/phiên bản, mốc, phản hồi, tệp riêng tư; một đại diện nộp báo cáo nhóm | Nối enrollment mới, giấy tờ/minh chứng và quy trình hoàn thành được duyệt | PARTIAL |
| GV-06 | Giữ rubric/điểm thực tập60% Employer +40% Lecturer và biên nhận công bố | Chính sách phiên bản/công thức50/50/mẫu phiếu chính thức nếu được duyệt | PARTIAL |
| GV-07 | Giữ hướng dẫn/phản biện khác người và hai thành phần khóa luận50/50 | Hội đồng, thành viên, lịch/phòng, quyền chấm/quorum/cách tổng hợp và schema liên quan | WAITING_APPROVAL |
| GV-08 | Giữ kết quả cá nhân từng học phần, preview/công bố/thu hồi/xuất và snapshot cũ | Đúng cặp enrollment/chương trình/tín chỉ/chính sách, kết quả kết hợp và quy tắc làm tròn | WAITING_APPROVAL |

### Kiểm tra thực chạy trong lượt này

| Kiểm tra | Kết quả |
| --- | --- |
| Build Debug/Release toàn DoAnTotNghiep.slnx | PASS, 0 warning, 0 error cho từng cấu hình |
|17 console suite Debug chuẩn | **3.569 Passed, 0 Failed, 0 Skipped** sau chạy lại Completion và HomePortal theo thay đổi đã chốt; không chạy StudentAccounts.Checks vì phụ thuộc SQL |
| Các suite | Completion405; Usability742; FinalResults141; Stage1 241; Stage2 109; ThesisRounds97; ThesisTopics129; ThesisGroups88; ThesisWorkflow169; Grading146; Reporting205; Notifications183; Stage4 85; HomePortal573; Profile155; EmployerAccess55; StudentProvisioning46 dòng PASS quan sát được |
| Nội dung mới được kiểm | GPA null/âm/1.99/2.0/2.01/4.0/>4; source chưa tích hợp, thiếu/trùng/rút/sai phạm vi enrollment; tài khoản inactive/thiếu role; đăng ký ngoài lịch; nhóm có thành viên thiếu danh sách; tiếp nhận/chốt kiểm lại; CSRF/quyền/query giả; Excel/text0 đầu/công thức/metadata/giới hạn; định dạng ô không được làm tròn mã đợt thập phân; preview không sửa dữ liệu |
| Hợp đồng MVC |194 action và120 Razor view; chỉ thêm GET Student/AcademicEligibility với quyền Student.193 action cũ giữ nguyên hợp đồng; không ghi lại snapshot hàng loạt |
| Chrome phần thay đổi | Completion:78 Passed, 0 Failed, 0 Skipped; 320/390/768/1440px, bàn phím, quyền, tìm/lọc/phân trang và kết quả riêng |
| Chrome hồi quy bổ sung | Usability1.076, HomePortal151, Profile96, ThesisWorkflow33 đều đạt; cùng Completion78 là **1.434 Passed, 0 Failed, 0 Skipped** trên5 suite; mọi host/cổng kiểm thử đã đóng |
| Đường dẫn/schema nháp | verify-handoff: **1.373 kiểm tra đạt** sau cập nhật tài liệu; chỉ đọc SQL như text. Hai mục README khớp sau chuẩn hóa link; giữ lịch sử và đủ8 dòng GV |
| Database/SMTP/website thật | Không truy cập database chính hoặc gửi email thật; fixture SQLite RAM/TestServer, DevMail/tệp tạm và SMTP giả. Chưa nghiệm thu native SQL/schema/nguồn thật |

Có lượt build đầu thiếu assets, sau đó hết dung lượng ổF khi chép native assets;
đã restore từ cache có sẵn và dùng đầu ra riêng dưới thư mục tạm ổC. Khi đổi
artifacts ra ngoài cây nguồn, phát hiện Compile glob bắt lại mã sinh trong
artifacts cũ; đã loại `artifacts/**/*.cs` khỏi project web. Không xóa dữ liệu,
backup hoặc output cũ của chủ dự án. Không đổi dependency/connection string.
HomePortal có assertion yêu cầu quy định nợ môn cũ; đã đổi sang hợp đồng danh
sách học phần và chạy lại573 kiểm tra đạt, giữ nguyên kiểm tra bảo mật.

Lệnh từ Git root cho môi trường kiểm tra này (không chạy app chính):

```powershell
$checkArtifacts = Join-Path $env:TEMP 'DoAnCourseList-20261128'
dotnet restore DoAnTotNghiep.slnx --artifacts-path $checkArtifacts --packages "$env:USERPROFILE/.nuget/packages" --source "$env:USERPROFILE/.nuget/packages" -p:NuGetAudit=false
dotnet build DoAnTotNghiep.slnx -c Debug --no-restore --artifacts-path $checkArtifacts
dotnet build DoAnTotNghiep.slnx -c Release --no-restore --artifacts-path $checkArtifacts
$env:CHECK_ARTIFACTS = $checkArtifacts
node scripts/run-checks.cjs
node scripts/run-browsers.cjs Completion.Checks Usability.Checks HomePortal.Checks Profile.Checks ThesisWorkflow.Checks
node scripts/verify-handoff.cjs
```

Lệnh restore dùng cache offline đã có trên máy này; không chứng minh restore từ
Internet sạch. Log ở `$checkArtifacts/results`. Chrome dùng host loopback RAM
riêng và xác nhận giải phóng cổng sau mỗi suite. Không mở website chính.

### File thay đổi và việc tiếp theo

Các file ứng dụng/tài liệu/test trong Git root được liệt kê dưới đây. Ngoài Git
còn cập nhật README và AGENTS.md workspace; giữ nội dung riêng của cả hai README.
Không xóa file lịch sử, không tạo PROJECT_PROGRESS.md, không stage/commit/push.

<details><summary>Danh sách file thay đổi/thêm trong Git root</summary>

- `Areas/Admin/Services/CourseEnrollmentExcelReader.cs`
- `Areas/Admin/Services/CourseEnrollmentPreviewValidator.cs`
- `Areas/Admin/Services/RoundReadinessService.cs`
- `Areas/Admin/ViewModels/CourseEnrollmentPreviewModels.cs`
- `Areas/Admin/ViewModels/RoundReadinessViewModel.cs`
- `Areas/Admin/Views/RoundReadiness/Index.cshtml`
- `DoAnTotNghiep.csproj`
- `Features/Account/Views/Account/_StudentProfile.cshtml`
- `Features/Internship/Services/InternshipRecruitmentService.cs`
- `Features/Internship/Services/InternshipSupport.cs`
- `Features/Internship/ViewModels/InternshipViewModels.cs`
- `Features/Internship/Views/Internships/Applications.cshtml`
- `Features/Internship/Views/Internships/Rounds.cshtml`
- `Features/Internship/Views/Internships/_Academic.cshtml`
- `Features/Notifications/Services/NotificationEvents.cs`
- `Features/Notifications/Services/NotificationRecipientResolver.cs`
- `Features/Shared/Services/CourseEnrollmentEligibility.cs`
- `Features/Shared/Views/Home/Guide.cshtml`
- `Features/Student/Controllers/AcademicEligibilityController.cs`
- `Features/Student/Services/AcademicEligibilityService.cs`
- `Features/Student/ViewModels/AcademicEligibilityViewModel.cs`
- `Features/Student/Views/AcademicEligibility/Index.cshtml`
- `Features/Thesis/Services/ThesisAssignmentService.cs`
- `Features/Thesis/Services/ThesisEligibilityPolicy.cs`
- `Features/Thesis/Services/ThesisMatchingService.cs`
- `Features/Thesis/Services/ThesisRegistrationService.cs`
- `Features/Thesis/ViewModels/ThesisWorkflowViewModels.cs`
- `Features/Thesis/Views/ThesisWorkflow/_Academic.cshtml`
- `PROJECT_MAP.md`
- `Program.cs`
- `README.md`
- `database/README.md`
- `database/proposals/20261127_AcademicEligibilityRules_DRAFT.sql`
- `database/proposals/20261127_ThesisAcademicVerifications_DRAFT.sql`
- `docs/MAINTENANCE_GUIDE.md`
- `docs/business-rules.md`
- `docs/completion-20261127.md`
- `docs/course-enrollment-policy.md`
- `docs/deployment.md`
- `docs/feature-matrix.md`
- `docs/internship-academic-verification.md`
- `docs/proposals-20261127.md`
- `docs/testing.md`
- `docs/thesis-academic-verification.md`
- `tests/Completion.Checks/CourseEnrollmentPreviewChecks.cs`
- `tests/Completion.Checks/InternshipAcademicChecks.cs`
- `tests/Completion.Checks/Program.cs`
- `tests/Completion.Checks/ReadinessChecks.cs`
- `tests/Completion.Checks/SourceOrganizationChecks.cs`
- `tests/Completion.Checks/ThesisAcademicChecks.cs`
- `tests/Completion.Checks/browser-checks.cjs`
- `tests/Completion.Checks/mvc-contract.json`
- `tests/HomePortal.Checks/Program.cs`
- `tests/Notifications.Checks/Program.cs`
- `tests/Notifications.Checks/ReminderFailures.cs`
- `tests/Notifications.Checks/Reminders.cs`
- `tests/Reporting.Checks/Events.cs`
- `tests/Stage1.Checks/TestApp.cs`
- `tests/Stage2.Checks/Program.cs`
- `tests/ThesisGroups.Checks/Program.cs`
- `tests/ThesisWorkflow.Checks/AutomaticMatching.cs`
- `tests/ThesisWorkflow.Checks/Program.cs`
- `tests/Usability.Checks/Conditions.cs`
- `tests/Usability.Checks/Journeys.cs`
- `tests/Usability.Checks/Program.cs`

</details>

**WAITING_APPROVAL:** thiết kế Giai đoạn3 gồm5 bảng/mapping; nguồn/mẫu danh sách,
khóa/chương trình/tín chỉ và phạm vi chính thức; quy trình bổ sung/rút/khôi phục;
SQL Server thử riêng và DDL chi tiết sau duyệt. Chưa triển khai UI quản lý khóa,
chương trình, scope hoặc xác nhận nhập, chưa sửa dữ liệu318 K63 hoặc điểm công bố.
Các phase quota/phân bổ/hội đồng/công thức mới vẫn chờ quyết định riêng.

Bước tiếp theo sau duyệt là chuẩn bị DDL Giai đoạn3 và kiểm chứng trên SQL thử
riêng được cho phép, rồi mapping Database First có giới hạn, UI/Controller/Service
nhập/xác nhận và adapter danh sách server. Không triển khai những phần này bằng
fixture hoặc cấu hình bỏ qua danh sách. Chủ dự án tự kiểm tra/nghiệm thu/commit/push.

<!-- course-enrollment-20261128:end -->

<!-- teacher-requirements-20261128:start -->
> **Snapshot Giai đoạn1–2 đã được thay thế về học vụ/schema bởi quyết định GPA + danh sách học phần ở mục hiện hành phía trên.** Các quy định nợ môn,15 bảng và kết quả kiểm thử bên dưới chỉ giữ lịch sử, không phải hướng dẫn triển khai mới.

## Yêu cầu giảng viên — Giai đoạn 1–2, ngày 28/11/2026

**Nền tảng: d04e8c7, nhánh main, working tree sạch lúc tiếp nhận. Tiến độ nghiệm
thu: 0/8.** Đây là kết quả rà soát, thiết kế trình duyệt và phần chuẩn bị đã kiểm
tra; chưa phải nghiệm thu tám chức năng mới. Không tạo PROJECT_PROGRESS.md hoặc
báo cáo tiến độ riêng. Giữ nguyên toàn bộ lịch sử README bên dưới.

Trục triển khai chính thức: **Đăng ký học phần → Phân công → Thực hiện → Đánh
giá → Tổng hợp kết quả**. Admin đại diện nhà trường tiếp nhận danh sách, không
tạo lại tài khoản K63. Tuyển dụng/ứng tuyển tiếp tục là kênh hỗ trợ. Yêu cầu mới
được phép bắt đầu; schema, nguồn học vụ và công thức chưa chốt vẫn cần duyệt.

### Đối chiếu tám yêu cầu và trạng thái thực tế

| Mã | Yêu cầu | Đã thực hiện | Chưa thực hiện | Trạng thái | File liên quan | Kiểm thử |
| --- | --- | --- | --- | --- | --- | --- |
| GV-01 | Cấu hình tín chỉ theo khóa | Đối chiếu Students → Classes → Majors → Departments, CohortYear và AcademicTerms; có CRUD lớp/ngành/khoa/học kỳ | Danh mục khóa, ánh xạ chính thức, chương trình/tín chỉ có phiên bản và UI quản lý; ví dụ4/8/12/15 không dùng cho K63 | Đã có danh mục nền; cần bổ sung schema, chờ duyệt; chưa nghiệm thu | Models/Entities/{Student,Class,Major,Department,AcademicTerm}.cs; Areas/Admin/Services/AdminCatalogService.cs | Build mới đạt; chưa có chức năng tín chỉ để kiểm nghiệp vụ |
| GV-02 | Danh sách đăng ký học phần | Rà soát nhập tài khoản và luồng đăng ký cũ; thêm validator preview thuần, 26 assertion mới | Bảng học phần, Excel parser/template chính thức, preview HTTP, xác nhận/import thủ công, nguồn/audit, tìm/lọc/phân trang/xuất | Chưa có luồng nhập; chuẩn bị đã kiểm tra, chờ schema/mẫu nguồn; chưa nghiệm thu | Areas/Admin/Services/CourseEnrollmentPreviewValidator.cs; ViewModels/CourseEnrollmentPreviewModels.cs; StudentExcelService.cs | Completion317 đạt, gồm26 assertion mới; chưa kiểm import thật |
| GV-03 | Phân công giảng viên | Có quota, phân công thực tập thủ công, ghép đề tài và phân công hướng dẫn/phản biện; thông báo/version/transaction | Tính quota đồ án theo SV cho đợt mới, phạm vi chuyên môn chuẩn hóa, preview phân công hàng loạt, điều chỉnh/xác nhận, thống kê chưa phân công/thiếu tổng quota | Có, cần điều chỉnh nghiệp vụ và schema; chờ duyệt; chưa nghiệm thu | InternshipPlacementService.cs; ThesisAssignmentService.cs; ThesisMatchingService.cs; Lecturer.cs | Stage2, ThesisWorkflow, ThesisGroups đạt với nghiệp vụ cũ |
| GV-04 | Phân bổ doanh nghiệp | Có Companies, vị trí/quota, xét tin, ứng tuyển/tiếp nhận tạo InternshipPlacements và thông báo | Chỉ tiêu đối tác theo đợt, phân bổ trường chủ động không cần đơn ứng tuyển, ghép/preview/batch và xác nhận doanh nghiệp | Có kênh hỗ trợ; luồng trường chủ động cần schema/duyệt; chưa nghiệm thu | InternshipRecruitmentService.cs; InternshipPlacementService.cs; Company/InternshipPosition/InternshipPlacement.cs | Stage2, Reporting, Notifications đạt với kênh hiện có |
| GV-05 | Thực hiện và thẩm định | Có nhật ký tuần, Outline/Midterm/Final thực tập, phiên bản báo cáo, mốc và báo cáo nhóm, phản hồi, file riêng tư, tiến độ/thiếu báo cáo | Minh chứng bổ sung, giấy tiếp nhận/kế hoạch chưa có UI, trạng thái hoàn thành theo quy định, lịch bảo vệ chi tiết, nối nguồn enrollment mới | Phần lớn giữ nguyên; bổ sung phần thiếu sau schema/quy định; chưa nghiệm thu | InternshipPlacementService.cs; ThesisReportService.cs; ThesisMilestoneService.cs; AdminReportingService.cs; PrivateThesisFiles.cs | Stage2, ThesisWorkflow, Reporting đạt; không viết lại nhật ký/báo cáo |
| GV-06 | Đánh giá thực tập | Hai loại rubric Enterprise/InternshipLecturer, tiêu chí, chấm/nhận xét đúng phạm vi, khóa phiếu đã lưu, thiếu thành phần không công bố; snapshot công bố | Nguồn mẫu phiếu chính thức, tệp minh chứng, chính sách50/50 có phiên bản và áp dụng theo đợt | Có, cần điều chỉnh; 60/40 vẫn vận hành; chờ duyệt; chưa nghiệm thu | EvaluationService.cs; RubricService.cs; FinalResultPolicy.cs; FinalResultService.cs | Grading, FinalResults đạt; chưa áp dụng50/50 mới |
| GV-07 | Hội đồng và đánh giá đồ án | Có nhóm/cá nhân, hướng dẫn/phản biện khác người, hai loại phiếu, điểm từng SV và snapshot50/50 | Hội đồng/thành viên/lịch-phòng/phân bổ, phiếu hội đồng, tổng hợp điểm hội đồng và ba thành phần, quy tắc kiêm nhiệm | Chưa có hội đồng; cần schema và quy định; chưa nghiệm thu | ThesisGroup*.cs; ThesisAssignmentService.cs; EvaluationService.cs; GradingRules.cs | ThesisGroups/Workflow, Grading, FinalResults đạt với hai thành phần hiện hành |
| GV-08 | Tổng hợp kết quả theo tín chỉ | Có preview/công bố/thu hồi, Student xem/tải Excel từng học phần, lịch sử; không tính hoàn chỉnh nếu thiếu phiếu | Ghép đúng hai enrollment/phiên bản chương trình, tính theo tín chỉ, batch preview/xuất/công bố kết quả kết hợp, chính sách và độ làm tròn được duyệt | Chưa có kết quả kết hợp; cần schema/quy định; chưa nghiệm thu | FinalResultService.cs; FinalResultPolicy.cs; AdminReportingService.cs; StudentResultsController.cs | FinalResults, Reporting đạt với kết quả từng học phần; không coi là GPA toàn khóa |

Đường dẫn service ở bảng viết gọn: Internship thuộc Features/Internship/Services;
Thesis thuộc Features/Thesis/Services; Evaluation thuộc Features/Evaluation/Services.
Entity thuộc Models/Entities, Reporting thuộc Areas/Admin/Services.

### Phát hiện từ source cần xử lý trong các giai đoạn sau

1. Classes.CohortYear là chuỗi nullable20, đã có form sửa, không phải danh mục khóa
   có FK. AcademicTerms.AcademicYear là năm học, không thay cho khóa đào tạo.
   Chưa có chương trình/tín chỉ thực tập-đồ án có phiên bản. Không suy K63 từ MSSV.
2. StudentExcelService/StudentAccountService phục vụ **cấp tài khoản**. Không gọi
   lại Create/ConfirmImport/ReissuePassword hoặc tái sử dụng mẫu5 cột đó cho học
   phần. InternshipApplications là nguyện vọng ứng tuyển; ThesisRegistrations là
   nguyện vọng đề tài theo nhóm; cả hai không phải đăng ký học phần của từng SV.
3. MaxInternshipQuota hiện tính số placement Active/PendingApproval theo đợt.
   MaxThesisQuota đang tính **số nhóm**, kể cả ghép tự động. Đổi sang đếm SV là
   thay đổi nghiệp vụ, phải phân biệt đợt cũ/mới và kiểm toàn bộ sĩ số nhóm.
   Các giá trị mặc định15/8 trong ManagementViewModels/AdminAccountService là
   mặc định cũ, không phải định mức chính thức cho quy trình mới.
4. Specialization và Industry là văn bản tự do; chưa chứng minh tương thích
   chuyên môn/ngành. Chưa có phạm vi chuyên môn đã được duyệt để ghép tự động.
5. InternshipPlacements.ApplicationId/CompanyId/SupervisorLecturerId đã nullable;
   unique(StudentId,InternshipRoundId) đã có. Có thể giữ placement cho phân công
   trường chủ động, không tạo bảng phân công song song. Tuy nhiên baseline có
   CHECK CHK_Placement_CompanySource bắt buộc Company hoặc tên doanh nghiệp ngoài;
   nullable chưa cho phép hồ sơ chờ chưa chọn Company. Cần mở CHECK có điều kiện
   riêng cho SchoolCourseV1 sau duyệt, không điền tên doanh nghiệp giả. Hiện chỉ
   Employer Confirmed tạo placement; quota vị trí đang đếm qua Application nên
   phải sửa đồng bộ khi thêm placement không có đơn.
6. FinalResultPolicy hiện cấu hình hai trọng số, fallback thực tập60/40 và khóa
   luận50/50; kết quả làm tròn2 chữ số theo chính sách cũ. Receipt format2 đã
   đóng băng trọng số, hai phiếu, nguồn và điểm trong AuditLogs; Student đọc
   receipt thay vì lấy trọng số cấu hình mới để tính lại điểm đã công bố.
7. ThesisRounds.DefenseDate mới là ngày chung; chưa có hội đồng, giờ/phòng, phiếu
   hội đồng. Evaluation/Rubric whitelist mới có bốn loại người chấm, không có
   ThesisCouncil. Không thể thêm nhãn UI rồi coi là đã hỗ trợ ba thành phần.
8. AcceptanceLetterUrl/InternshipPlanUrl có trong entity nhưng chưa có upload/
   duyệt/download. Evaluations chưa có tệp phiếu. Nhận xét báo cáo không phải
   điểm đánh giá cuối kỳ. Completed/Dropped có trong dữ liệu/guard nhưng chưa có
   quy trình chuyển hoàn thành đầy đủ để tự áp dụng.
9. Hai nguồn xác minh học vụ hiện trả chưa xác minh. Tên trong danh sách chính
   thức, GPA đạt, tín chỉ học phần hoặc tín chỉ tích lũy đều không thay căn cứ
   không nợ môn. Không tự bật provider fixture hoặc sửa học lực để chạy luồng mới.

Các kết luận này từ30 entity, hai DbContext/mapping, baseline DRAFT, controller/
service/view model/view và tests; **không SELECT database chính trong lượt này**.
Dữ liệu và những lần seed/backup ở lịch sử README không cấp quyền chạy lại.

### Một phương án thiết kế thống nhất — CHỜ PHÊ DUYỆT

Giữ30 bảng hiện tại. Đề xuất **15 bảng bổ sung theo từng giai đoạn**, tổng dự kiến
45 nếu toàn bộ thiết kế được duyệt, cùng mở rộng nullable trên9 bảng cũ. Không
tạo bảng thay thế tài khoản, placement, nhóm đề tài, nhật ký, báo cáo, rubric,
điểm chi tiết hoặc thông báo. Đây là thiết kế logic có kiểu/ràng buộc để duyệt,
**chưa phải DDL đã được thử SQL Server**; chưa tạo SQL mới hay sửa Entity/DbContext.

Đợt mới chọn WorkflowVersion=SchoolCourseV1 sau duyệt. Đợt cũ null tiếp tục toàn
bộ logic Legacy, đơn vị quota và receipt format2. Không tự chuyển đợt/tài khoản/
placement đang có sang chế độ mới. Chương trình, chính sách, scope đã được sử dụng
phải bất biến; sửa bằng phiên bản mới, không thay FK enrollment/lịch sử công bố.

```mermaid
flowchart LR
  A["Danh sách học phần chính thức"] --> B["Phân công sau kiểm học vụ"]
  B --> C["Nhật ký, báo cáo, thẩm định"]
  C --> D["Các phiếu đánh giá đủ thành phần"]
  D --> E["Preview, công bố, xuất kết quả"]
  V["Xác minh không nợ môn theo từng học phần và đợt"] --> B
  R["Ứng tuyển: kênh hỗ trợ"] --> B
```

Bốn danh sách riêng: tài khoản (Users/Students); học phần (CourseEnrollments);
học vụ đủ điều kiện (đánh giá hiện tại + AcademicVerifications); phân công
(InternshipPlacements hoặc supervisor của enrollment đồ án/ThesisGroups).
Trạng thái nhận danh sách không tự chuyển học vụ sang Verified. Tiến độ/thẩm
định/đánh giá tính từ bản ghi đang có, không nhét tất cả vào một status enrollment.

**Quy ước schema chung:** PK/FK dùng int, riêng event/publication dùng bigint;
thời điểm datetime2(7) UTC; rowversion8 cho bản ghi nghiệp vụ mới cần cập nhật;
nguồn SourceReference nvarchar(300), SHA256 varbinary(32), actor FK Users, lý do
nvarchar(1000). Không cascade xóa học vụ/lịch sử/phiếu/kết quả. Các bảng dùng chung
hai học phần có InternshipRoundId int NULL và ThesisRoundId int NULL, CHECK
**đúng một FK có giá trị**, không dùng Module + RoundId không có FK. Status
varchar(20) có CHECK, không nhận giá trị tùy ý. UNIQUE có filter IS NOT NULL
tách hai loại đợt. Quyền actor/đúng khoa/phiên bản/hiệu lực phải kiểm ở server,
không coi CHECK/FK là kiểm tra thẩm quyền.

| Bảng mới | Cột chính, kiểu và ràng buộc đề xuất | Lý do không dùng bảng cũ |
| --- | --- | --- |
| TrainingCohorts | CohortId PK int; CohortCode varchar(20) UNIQUE NOT NULL; Name nvarchar(100); IsActive bit; actor/time/rowversion | CohortYear là text nullable; cần danh mục độc lập K63/K64… và ánh xạ chính thức, không dựa tên lớp |
| TrainingProgramVersions | ProgramVersionId PK; ProgramCode varchar(30), Name nvarchar(200), MajorId FK, CohortId FK, VersionNo int>0; InternshipCredits/ThesisCredits decimal(5,2)>0 khi Approved; TotalCredits computed bằng tổng; Status Draft/Approved/Retired; nguồn/ApprovedBy/ApprovedAt; UNIQUE(MajorId,CohortId,ProgramCode,VersionNo) | Majors không có tín chỉ/khóa/phiên bản; không dùng AccumulatedCredits làm tín chỉ học phần. Chỉ tổng được tính, không seed4/8 |
| RoundTrainingScopes | ScopeId PK; hai FK đợt XOR; ProgramVersionId FK; CohortId/MajorId/ProgramCode ràng buộc bằng composite FK tới đúng version; UNIQUE theo từng đợt + Cohort/Major/Program; metadata phê duyệt | Một đợt có thể bao nhiều khóa/chương trình; đợt cũ chỉ có khoa/học kỳ. Không đổi scope khi đã dùng |
| CourseEnrollmentBatches | BatchId PK; hai FK đợt XOR; InputKind Excel/Manual; nguồn/hash/private StorageKey varchar(400) nullable; ReceivedAt UTC, ReceivedBy FK; OperationKey uniqueidentifier UNIQUE, trạng thái Preview/Confirmed; fingerprint/số dòng | AuditLogs giữ sự kiện nhưng không thay FK của nguồn danh sách/đơn vị nhập; không lưu Excel thật trong Git |
| CourseEnrollments | EnrollmentId PK; StudentId FK, ScopeId FK, BatchId FK; hai FK đợt XOR; RegistrationStatus Enrolled/Withdrawn; AcceptedAt/By, rowversion; ThesisSupervisorLecturerId FK nullable, chỉ cho đồ án; UNIQUE(StudentId,InternshipRoundId) và tương tự Thesis, kể cả đã rút; composite FK ScopeId+đợt và BatchId+đợt tới khóa unique cha | Không thể lấy tài khoản, đơn tuyển dụng hoặc nguyện vọng nhóm làm học phần; không tạo tài khoản/reset khi nhập. Snapshot chương trình qua scope bất biến; phân công trước lập nhóm đồ án cần quan hệ SV-giảng viên riêng |
| RoundLecturerQuotas | QuotaId PK; LecturerId FK; hai FK đợt XOR; QuotaUnit Students/Groups; MaximumCount int>=0; nguồn/ApprovedBy/At; UNIQUE giảng viên+đợt; rowversion | Đợt cũ đếm nhóm, đợt mới đếm SV; cần lưu đúng đơn vị và định mức từng đợt. MaxInternshipQuota/MaxThesisQuota chỉ prefill để Admin đối chiếu, không tự coi là quota mới đã duyệt |
| AllocationSuitabilities | SuitabilityId PK; ScopeId FK; LecturerId hoặc PositionId nullable XOR; Status Draft/Approved/Revoked; nguồn/người/ngày; UNIQUE(ScopeId,LecturerId) hoặc (ScopeId,PositionId) | Specialization/Industry không có cấu trúc để kiểm đúng ngành/phạm vi; không ghép bằng contains/fuzzy text. Position phải thuộc đúng đợt thực tập, Lecturer đúng khoa |
| AcademicVerifications | VerificationId PK; StudentId FK; hai FK đợt XOR; State Pending/Verified/Revoked; HasOutstandingCourses bit NULL không default false; EvidenceReference/Hash; VerifiedBy FK, VerifiedAt/ValidUntil; VersionNo; CurrentEventId bigint FK tới event; UNIQUE SV+đợt; CHECK Verified phải đủ căn cứ/người/thời hạn và debt NOT NULL |30 bảng chưa có nguồn nợ môn; không lấy enrollment hoặc credits thay thế. Một sổ dùng chung, nhưng hai provider hiện có chỉ đọc đúng loại FK/đợt/SV, không dùng chéo chứng cứ |
| AcademicVerificationEvents | EventId PK bigint; VerificationId FK; VersionNo int; OperationKey uniqueidentifier UNIQUE; snapshot trước/sau nvarchar(max), actor/UTC/lý do/hash; UNIQUE(VerificationId,VersionNo); unique(EventId,VerificationId) để composite FK CurrentEvent cùng hồ sơ | Cần lịch sử chứng cứ bất biến, thu hồi/đính chính và version tin cậy. Ghi cùng transaction; quyền DB/trigger append-only phải được duyệt/thử, không chỉ quy ước UI |
| EvaluationPolicyVersions | PolicyVersionId PK; Code varchar(40), VersionNo int; ModuleType Internship/Thesis/Combined; CalculationCode varchar(40); Enterprise/Supervisor/Reviewer/CouncilWeight decimal(7,4) NULL khi Draft; Quota/rounding không suy từ ví dụ; ScoreScale/RoundingDigits/RoundingMode/CouncilAggregationCode nullable chờ quyết định; State Draft/Approved/Retired; nguồn/actor/UTC; UNIQUE(Code,VersionNo) | Cấu hình hai số chưa đủ ba thành phần/phiên bản/ràng buộc chính thức. Approved mới yêu cầu đủ tham số, trọng số thành phần bắt buộc dương và tổng100; không chạy expression tùy ý/SQL từ cấu hình |
| DefenseCouncils | CouncilId PK; ThesisRoundId FK; CouncilCode varchar(30), Name nvarchar(200); State Draft/Confirmed/Closed; CreatedBy/At; UNIQUE(ThesisRoundId,CouncilCode); rowversion | DefenseDate không mô tả được hội đồng; không tạo thêm role |
| DefenseCouncilMembers | CouncilMemberId PK; CouncilId FK, LecturerId FK; Duty Chair/Secretary/Member; VoteWeight decimal(7,4) NULL đến khi chốt cách tổng hợp; State; UNIQUE(CouncilId,LecturerId); nguồn/actor/time | UserRoles chỉ xác định Lecturer, không xác định thành viên/quyền chấm một hội đồng cụ thể |
| DefenseAssignments | DefenseAssignmentId PK; CouncilId FK, GroupId FK, ThesisRoundId; composite FK bảo đảm cùng đợt; StartAt/EndAt UTC CHECK End>Start, Location nvarchar(200); State Active/Cancelled; unique GroupId khi Active; rowversion; không cho giờ/phòng/giảng viên xung đột khi xác nhận | Một group có thể là cá nhân hoặc nhóm; cần lịch/phòng và nối hội đồng, không nhân bản nhóm. Phiếu điểm vẫn có thể theo từng thành viên |
| PrivateEvidenceFiles | EvidenceFileId PK; đúng một FK parent: Evaluation, InternshipPlacement, InternshipReport, ThesisSubmission, RubricTemplate hoặc AcademicVerification; Purpose varchar(30), StorageKey UNIQUE varchar(400), ContentType varchar(100), ByteLength bigint>0, SHA256, UploadedBy/At; bản mới không ghi đè file cũ | Giữ ReportFileUrl/bundle hiện có; thêm nhiều minh chứng/phiếu vào cùng cơ chế private storage, không lạm dụng SubmissionFeedbacks hoặc URL công khai để lưu phiếu |
| CombinedResultPublications | PublicationId PK bigint; StudentId FK; InternshipEnrollmentId/ThesisEnrollmentId FK với composite FK cùng SV; ProgramVersionId/PolicyVersionId FK; hai source publication LogId FK AuditLogs; snapshot credits, điểm thành phần, RawValue/FinalValue decimal(19,8), quy tắc làm tròn/nguồn/hash; Status Published/Withdrawn, actor/UTC/lý do/OperationKey UNIQUE; chỉ một bản Published cho cùng cặp enrollment | Hai cột điểm cuối hiện tại chỉ thuộc từng học phần. Cần ghép đúng hai học phần và đóng băng tín chỉ/nguồn; không thêm bảng điểm từng học phần trùng với cơ chế đã có |

Đối với AcademicVerifications/Events, tạo hồ sơ Pending với CurrentEventId NULL,
ghi event rồi trỏ CurrentEvent cùng transaction; trạng thái Verified chỉ hợp lệ
khi composite FK event trỏ về chính hồ sơ. Rowversion và VersionNo là hai khái
niệm riêng. Các bảng mới dùng chung nguồn chính thức, không import GPA/tín chỉ.
Hai draft xác minh riêng cũ chưa áp dụng; thiết kế chung này thay phần đề xuất
schema của chúng, không có dữ liệu học vụ thực tế nào bị gộp/chuyển trong lượt này.

**Mở rộng9 bảng hiện có (chỉ đề xuất, chưa sửa entity/SQL):**

| Bảng | Cột/ràng buộc thêm | Tác động cũ và kiểm soát |
| --- | --- | --- |
| Classes | CohortId int NULL FK TrainingCohorts | Giữ CohortYear nguyên văn; không parse/UPDATE hàng loạt |
| Students | CohortId int NULL FK; TrainingProgramVersionId int NULL FK | Ánh xạ chính thức từng SV, không đoán theo lớp/MSSV; kiểm chương trình cùng cohort/ngành. Cohort lớp chỉ tham chiếu mặc định, không ghi đè SV chuyển lớp/khóa; enrollment giữ snapshot qua scope |
| InternshipRounds | WorkflowVersion varchar(20) NULL; EvaluationPolicyVersionId int NULL FK; AllocationStart/End datetime2 NULL cặp, CHECK End>=Start khi có | NULL dùng Legacy. Tách cửa sổ ứng tuyển với cửa sổ phân bổ nhà trường; không tự đổi lịch cũ, thời điểm áp dụng cần chốt |
| ThesisRounds | WorkflowVersion varchar(20) NULL; EvaluationPolicyVersionId int NULL FK | NULL giữ quota nhóm và hai thành phần cũ; không tự mở lại đợt |
| InternshipPositions | PositionKind varchar(20) NULL: Recruitment/SchoolCapacity; UNIQUE(CompanyId,InternshipRoundId) filter SchoolCapacity | NULL là Recruitment cũ. Một SchoolCapacity/Company/round dùng Quota hiện có cho khả năng tiếp nhận tổng; không thêm bảng chỉ tiêu đối tác. Loại SchoolCapacity không phải tin Student phải ứng tuyển |
| InternshipPlacements | EnrollmentId int NULL FK unique khi có; PositionId int NULL FK; Origin varchar(20) NULL; CompanyAcceptanceStatus varchar(20) NULL Pending/Accepted/Rejected; DecisionBy int NULL FK Users, DecisionAt UTC NULL, DecisionNote nvarchar(1000) NULL; mở CHECK CHK_Placement_CompanySource chỉ cho Origin=School, EnrollmentId NOT NULL, Status=PendingApproval, ApplicationId/CompanyId/ExternalCompanyName/CompanyAcceptanceStatus đều NULL khi chưa chọn Company | Các nhánh company/ngoài cũ giữ nguyên; không dùng tên giả để qua CHECK. Giữ unique SV/đợt; khi có cả vị trí/đơn phải khớp. Tái dùng PendingApproval, không coi Admin phân bổ là Employer chấp nhận |
| ThesisGroupMembers | EnrollmentId int NULL FK | Member mới trong SchoolCourseV1 phải đúng SV/đợt/scope; giữ unique active SV/đợt hiện có. Mọi thành viên nhóm phải cùng supervisor đã phân công; thay đồng bộ bằng preview Admin, không tự gộp toàn bộ SV của giảng viên |
| RubricTemplates | Mở rộng CHECK EvaluatorType thêm ThesisCouncil (varchar hiện có); không cần bảng rubric mới | GradingRules.Pair, chọn phiếu và quyền phải đổi cùng phase7 sau duyệt. Mẫu đang dùng khóa sửa; tạo bản mẫu mới khi thay tiêu chí |
| Evaluations | PolicyVersionId int NULL FK; CouncilId/CouncilMemberId/DefenseAssignmentId int NULL FK; composite FK cùng hội đồng/group cho phiếu Council, CHECK chỉ loạiCouncil mới có bộ FK này | Dùng lại EvaluationScores. Phiếu cũ NULL, không sửa điểm/template. Chưa cho sửa phiếu đã xác nhận; đính chính vẫn cần quy trình duyệt riêng |

21 bảng còn lại giữ nguyên cấu trúc: AcademicTerms, AuditLogs, Companies,
Departments, EvaluationScores, InternshipApplications, InternshipDiaries,
InternshipReports, Lecturers, Majors, Notifications, Roles, RubricCriteria,
SubmissionFeedbacks, ThesisGroups, ThesisMilestones, ThesisRegistrations,
ThesisSubmissions, ThesisTopics, Users, UserRoles. Bảng30 hiện tại vẫn nguyên;
số9/21 trên chỉ phân loại thiết kế tương lai.

### Luồng đề xuất và cơ chế bảo toàn

**Nhận học phần:** Admin chọn học phần/đợt/scope chương trình đã duyệt → đọc
Excel theo mẫu chính thức hoặc bổ sung MSSV → đối chiếu tài khoản hiện có, khoa,
khóa/chương trình đã xác nhận, trùng nguồn/trùng enrollment → preview toàn bộ lỗi
→ xác nhận bằng token gắn Admin, hash nguồn và version scope → transaction
ghi batch/enrollment + AuditLogs. Không có bước cấp tài khoản/đổi mật khẩu.
Xác nhận lặp cùng OperationKey trả kết quả cũ; danh sách sửa phải preview mới.
Tệp chỉ có MSSV không tự chứng minh học phần/đợt gốc: Admin cần xác nhận văn bản/
metadata nguồn. Không tự chọn template Excel minh họa thành mẫu nhà trường.
Enrolled vẫn có thể PendingVerification, chưa được phân công khi thiếu căn cứ.

**Học vụ:** một quy trình Admin nhận chứng cứ chính thức riêng, nguồn/người/ngày/
hiệu lực được nhà trường chỉ định; event và snapshot ghi cùng transaction.
GPA hiện tại2.0–4.0, không nợ môn có xác minh đúng học phần/đợt, Student hoạt động,
đúng khoa/scope/thời gian mới qua bước phân công chính thức. Không xác minh nguồn
chỉ bằng ID dương, text tài liệu hoặc file do Student tự khai. Trong lúc chưa
duyệt/tích hợp, hai provider mặc định vẫn null; preview danh sách được chuẩn bị
nhưng không bật xác nhận nhập/phân công/chấm mới để vượt guard.

**Định mức và nhóm:** quota mới có đơn vị Students và giá trị được Admin xác nhận
theo đợt; số0 hợp lệ, không fallback thành8/15. Đồ án đếm mọi Active member, không
đếm1 nhóm thành1 SV; nhóm s SV phải còn đủ s chỗ và xử lý nguyên nhóm. Giữ quota
Groups cho các đợt Legacy. Phản biện/hội đồng không tự dùng chung quota hướng dẫn
khi chưa có quy định. Enrollment đồ án lưu supervisor trước khi lập nhóm; khi
vào/chốt nhóm phải cùng supervisor, đồng bộ assignment nhóm/enrollment trong
transaction và giữ đúng quyền đọc. Không tự tạo một nhóm cho tất cả SV cùng GV.

**Một thuật toán đề xuất, chưa triển khai:** chỉ lấy enrollment còn hiệu lực,
đủ học vụ, chưa phân công; Lecturer/Company hoạt động đúng role/khoa/suitability
Approved, có quota còn lại. Xếp SV theo MSSV ổn định; gợi ý giảng viên có tỷ lệ
tải/chỉ tiêu thấp nhất, hòa thì mãGV/ID. Đồ án xử lý nguyên nhóm và không thay
thuật toán nguyện vọng/GPA/đề tài hiện có. Doanh nghiệp chỉ lấy vị trí phù hợp đã
duyệt và còn sức chứa; một nguyện vọng ứng tuyển rõ ràng được ưu tiên, nhiều đơn
không có thứ tự thì đánh dấu cần Admin điều chỉnh, không tự coi thời gian nộp là
thứ tự ưu tiên. Không có nguyện vọng vẫn được đưa vào preview. Thiếu quota hoặc
chưa có chuyên môn chuẩn hóa thì hiện lý do chưa ghép. Thuật toán/tie-break và
đơn vị quota là phần nghiệp vụ trình duyệt, không phải đã chốt áp dụng.

**Phân bổ doanh nghiệp:** SchoolCapacity dùng Quota của InternshipPositions làm
trần tổng Company/round cho đợt mới. Đếm chung placement PendingApproval đang giữ
chỗ hoặc Accepted/Active/Completed của cả kênh trường và tuyển dụng, không tính
Rejected/Dropped; đồng thời giữ quota riêng của tin Recruitment. Không cấp hai
kênh hai bộ chỉ tiêu độc lập rồi nhận quá khả năng doanh nghiệp. Deadline school
phải thuộc cửa sổ phân bổ mới; không dùng deadline ứng tuyển đã hết để ngầm mở
lại tuyển dụng. Chưa có nguồn khả năng tiếp nhận thì không tạo quota mẫu.

Phân công GV thực tập có thể tạo/cập nhật placement PendingApproval chưa có
Company/Application, dùng cùng bản ghi khi phân bổ công ty. Company xem đúng
phạm vi, xác nhận hoặc từ chối có lý do; chỉ chuyển Active khi đã nhận và có GV
hợp lệ, học vụ được kiểm lại tại chuyển trạng thái. Nếu tuyển dụng tiếp nhận
trước, tạo placement gắn enrollment; nếu đã có placement chờ chưa chọn Company,
sau kiểm version có thể nối chính placement đó, giữ GV. Không được ghi đè vị trí
nhà trường đã chốt; xung đột trả409 để Admin đối chiếu. Giữ unique SV/đợt, không
tạo placement thứ hai hoặc bắt Student làm đơn giả. Đợt Legacy giữ nguyên hành vi.

Mọi batch preview đều chỉ đọc, có danh sách chưa phân công/thiếu tổng chỉ tiêu;
Admin được chỉnh gợi ý. Confirm khóa theo đợt/quota, kiểm lại enrollment, học vụ,
source version, scope, sĩ số và tổng tải cả hai kênh; thay đổi thì409, không lưu
một nửa. Ghi assignment/AuditLogs/Notifications cùng transaction, phát realtime
sau commit; không gửi khi preview hoặc rollback. Thu hồi phân công đang có
báo cáo/điểm không tự giải phóng chỗ rồi ghi đè, cần quy trình riêng.

**Thực hiện:** nối tiếp placement/group đã chốt vào đúng nhật ký, các loại báo
cáo, mốc/phiên bản/feedback hiện có. Một đại diện nhóm nộp chung, thành viên đọc;
file theo parent và người được phân công. Bổ sung minh chứng, không viết lại
báo cáo/bundle. Trạng thái trễ căn cứ due date và phiên bản hiện hành; hoàn thành
cần tiêu chuẩn chính thức, không suy từ một phiếu nhận xét hoặc điểm tạm.

**Đánh giá:** tiếp tục Enterprise/InternshipLecturer và hai phiếu đồ án cũ.
Chính sách mới phải có nguồn, version, ngày/người duyệt, đủ thành phần và tham
số đã chốt trước Approved; thực tập50/50 vẫn chỉ là đề xuất chờ xác nhận. Hội
đồng là quan hệ công tác của Lecturer, không phải role thứ năm. Admin tổ chức
hội đồng/lịch; chỉ member được phân công mới chấm đúng nhóm/SV. Chưa chốt kiêm
nhiệm, số phiếu/quorum, tổng hợp thành viên, ba trọng số thì không bật tính/công
bố theo hội đồng. Không tự tạo rubric hoặc tên tiêu chí thành mẫu chính thức.

**Kết quả lịch sử:** giữ điểm trong placement/group member và receipt format2
của đợt Legacy. Sau duyệt, receipt version mới chứa PolicyVersionId, component
IDs và weights/algorithm snapshot, không thay reader cũ bằng rule ba thành phần
cho tất cả đợt. Đổi chương trình/tín chỉ/chính sách không tính lại hay tự công bố
điểm; phiếu đã dùng không sửa. Thu hồi/công bố lại phải preview, kiểm version,
lưu lý do và tạo snapshot mới.

Kết quả kết hợp lấy **đúng cặp enrollment của cùng SV/chương trình**, chọn rõ
nguồn khi có nhiều kỳ; không lấy “điểm mới nhất” theo StudentId. Cần hai kết quả
học phần đã đủ thành phần và công bố hợp lệ, credits/chính sách cùng version,
không nhập thiếu thành0. Công thức theo tín chỉ mới là đề xuất; chưa có quy
tắc làm tròn/quy đổi/xếp loại thì chưa tính kết quả chính thức. RawValue dùng
decimal(19,8) là độ chính xác lưu trữ kỹ thuật, không là quy định làm tròn. Khi
một kết quả nguồn bị thu hồi, chặn hiển thị/xuất kết quả kết hợp hiện hành và
yêu cầu đối chiếu/thu hồi, không tự tính lại; giữ bản lịch sử. Đây không phải
GPA toàn khóa. Ví dụ8 và9 với4/8 ra8.67 chỉ là minh họa của yêu cầu.

### Chuyển đổi, phục hồi và kiểm thử schema sau duyệt

- Chưa chạy SQL, migration, scaffold hay đọc/ghi database chính. Chưa tạo database
  SQL thử. Thiết kế bắt đầu từ mapping30 bảng, không từ một backup sinh viên.
- DDL sau duyệt phải có guard không chạy mặc định, từ chối DO_AN_TOT_NGHIEP khi
  kiểm thử, version/checksum và kế hoạch áp dụng được duyệt riêng. Mọi FK mới
  trên bảng cũ nullable; không seed credits/quota/GPA, không sửa FK cũ hoặc điểm.
- Triển khai từng lô: phase3 khóa/chương trình/scope/batch/enrollment và hai bảng
  học vụ; phase4 quota/suitability và mở rộng placement; phase5 attachments;
  phase6 policy; phase7 ba bảng hội đồng; phase8 kết quả kết hợp. Các FK phase sau
  chỉ thêm khi bảng cha có thật; không chạy một script45 bảng để thay thế30 bảng.
- Dùng SQL Server riêng được cấp phép, tên thuộc DO_AN_STAGE1_TEST_*; nạp fixture
  tổng hợp, không sao318 tài khoản. Kiểm unique/filter/XOR/composite FK, precision,
  UTC, rowversion, trường hợp null, lịch trùng và FK cùng học phần/cùng SV.
- Riêng CHK_Placement_CompanySource: thử nhánh Legacy doanh nghiệp nội bộ/ngoài,
  School chờ công ty đúng enrollment, dữ liệu thiếu Origin/enrollment, application
  có nhưng company null và cố đổi PendingApproval sang Active khi chưa tiếp nhận.
  Mapping EF/SQLite RAM không chứng minh CHECK native này đã cho phép luồng mới.
- Chạy hai scope đồng thời: cùng SV/đợt, chỗ cuối cùng ở hai kênh, quota GV nhóm
  nhiều SV, reimport/OperationKey, stale preview/scope/academic evidence, commit
  lỗi phải rollback cả bản ghi/audit/thông báo; file lỗi phải không lộ hoặc mất
  tài liệu đã tham chiếu. Provider giả không được bật trên SQL để bỏ học vụ.
- Kiểm Legacy chưa có enrollment vẫn đọc đúng; receipt format2 trước/sau đổi
  cấu hình vẫn giữ điểm. Kiểm thiếu thành phần/hội đồng/quorum/nguồn/credits đều
  không công bố. Kiểm đổi membership hoặc thu hồi điểm nguồn chặn đúng phạm vi.
- Trước áp dụng thật cần backup và rehearsal restore được duyệt, snapshot đối
  chiếu metadata và hash/count theo phạm vi cần thiết, cửa sổ triển khai và
  người thực hiện. Nếu chưa có dữ liệu mới có thể quay app về phiên bản tương
  thích, giữ schema additive. Khi đã có dữ liệu mới, dừng writer của luồng mới
  để sửa tiến/khôi phục có kiểm soát; không cho app cũ tiếp tục ghi quota/điểm
  mới, không DROP bảng để rollback, không restore main khi chưa được phép.
- Database First chỉ scaffold có kiểm soát sau duyệt, giới hạn đúng đối tượng
  mới, rà diff theo từng lô; không scaffold lại toàn project hoặc ghi đè entity
  đang có. Hồi quy toàn bộ phase9 và nghiệm thu của chủ dự án còn ở phía sau.

### Phần chuẩn bị đã triển khai và kết quả kiểm tra thực tế

Thêm [validator](Areas/Admin/Services/CourseEnrollmentPreviewValidator.cs) và
[model preview](Areas/Admin/ViewModels/CourseEnrollmentPreviewModels.cs).
Chỉ nhận snapshot tham chiếu truyền vào, xử lý trong bộ nhớ; không DbContext,
file I/O, DI, controller, route, Excel parser, import hay cập nhật học vụ. Scope
chưa được phê duyệt, khóa chưa đối chiếu, trùng/mã sai, sai khoa/học phần/đợt
đều có lỗi riêng; không suy mã số từ MSSV có0 đầu. Metadata nguồn thiếu có cảnh
báo để đối chiếu, không tự chứng nhận nguồn. Snapshot tin cậy phải được adapter
server xây sau duyệt, không được bind từ form. IsValidData không xác nhận nợ môn,
không kiểm chương trình/version chưa có schema, không cấp quyền xác nhận nhập.

| Kiểm tra mới trong lượt Giai đoạn1–2 | Kết quả thực chạy |
| --- | --- |
| Git đầu lượt | main tại d04e8c7, sạch; không checkout/reset/merge |
| Build Debug toàn solution, dùng artifacts riêng và --no-restore | PASS, 0 warning, 0 error; dùng cache đã có, không phải restore sạch mới |
|8 console suite được chọn | **1.358 Passed, 0 Failed, 0 Skipped**: Completion317; Stage2 109; ThesisWorkflow169; ThesisGroups88; Grading146; FinalResults141; Reporting205; Notifications183 |
|26 kiểm tra mới của validator trong Completion | PASS: dữ liệu hợp lệ,0 đầu/trim, hai học phần trùng số ID, mã thiếu/sai/ambiguous/trùng, sai khoa/khóa/metadata, chưa xác nhận khóa/scope, đã đăng ký, tài khoản inactive/thiếu role, nguồn thiếu metadata, rỗng/quá giới hạn, bất biến đầu vào |
| Hợp đồng runtime trong Completion |193 action và119 Razor view vẫn kiểm được; không đổi snapshot MVC hoặc thêm endpoint |
| Chrome, Release, toàn17 suite và native SQL trong lượt này | Không chạy; không chép các số PASS của lượt trước sang lượt này |
| Đường dẫn/hướng dẫn và hai README | PASS: verify-handoff có1.351 kiểm tra; hai mục mới khớp sau chuẩn hóa link theo vị trí, giữ nội dung Git README cũ, đủ8 dòng GV và0/8 nghiệm thu; không có PROJECT_PROGRESS.md |

Console dùng whitelist SQLite RAM/TestServer, private files/DevMail tạm và SMTP
giả theo hướng dẫn run-tests của project. Không khởi chạy website chính hoặc
Chrome trong lượt này; các process console đã kết thúc exit0. Chưa kiểm chứng
SQL Server, Excel nguồn chính thức, import/phân công/hội đồng/công thức mới hoặc
giao diện cho luồng mới. Không tự coi các tests cũ là nghiệm thu GV-01…GV-08.

**File thêm:** Areas/Admin/Services/CourseEnrollmentPreviewValidator.cs;
Areas/Admin/ViewModels/CourseEnrollmentPreviewModels.cs;
tests/Completion.Checks/CourseEnrollmentPreviewChecks.cs.
**File sửa:** tests/Completion.Checks/Program.cs; hai README; PROJECT_MAP.md;
docs/business-rules.md, feature-matrix.md, MAINTENANCE_GUIDE.md, testing.md,
internship-academic-verification.md, thesis-academic-verification.md.
**File xóa:** không có. Entity, DbContext, SQL, dependency, quyền, URL, template,
service nghiệp vụ đang vận hành và chính sách điểm không đổi.

**Lỗi/giới hạn phát hiện:** các khoảng trống và khác biệt đơn vị quota/điểm được
liệt kê ở trên; chưa tự sửa nghiệp vụ chưa duyệt. Không có lỗi build/assertion
trong lượt kiểm tra mới. Mẫu Excel tài khoản hiện tại không phù hợp học phần;
không tái sử dụng để tránh tạo lại318 tài khoản. Các hướng thiết kế xác minh cũ
được liên kết lại tới phương án thống nhất này, không tự coi là đã được duyệt.

### Cần chủ dự án phê duyệt trước triển khai tiếp

1. Phương án15 bảng/9 bảng mở rộng theo từng phase, cùng cơ chế opt-in chỉ đợt
   mới. Trước mắt duyệt phần phase3: khóa/chương trình/scope/batch/enrollment và
   học vụ; chưa áp dụng DDL vào main từ việc duyệt thiết kế.
2. Danh sách khóa/chương trình/tín chỉ chính thức và ánh xạ SV/lớp, kể cả chuyển
   lớp/khóa; mẫu Excel đăng ký học phần và căn cứ nhận danh sách, cửa sổ tiếp
   nhận/bổ sung và phân công. Không suy từ các ví dụ4/8 hoặc dữ liệu MSSV.
3. Nguồn xác minh không nợ môn, định nghĩa môn đang học/chờ điểm/học lại, người
   Admin có thẩm quyền, ngày chốt, hiệu lực, thu hồi/đính chính và dữ liệu minh chứng.
4. Đơn vị quota SV cho đợt mới, định mức từng GV, phạm vi chuyên môn, thuật toán
   preview và quy tắc vào nhóm khi supervisor khác nhau; nguồn khả năng tiếp
   nhận, cách giữ chỗ/Company xác nhận và xử lý chuyển phân công.
5. Mẫu phiếu chính thức cho thực tập, hướng dẫn, phản biện, hội đồng; thẩm quyền
   xác nhận hoàn thành, loại/hạn mức file và quy trình đính chính phiếu.
6. Trọng số thực tập50/50 và ngày áp dụng; ba trọng số đồ án, quorum/cách tổng hợp
   hội đồng, quy tắc kiêm nhiệm, giờ/phòng; công thức kết hợp tín chỉ, chọn kỳ,
   làm tròn/quy đổi/xếp loại. Chưa có quyết định thì policy mới luôn Draft.
7. SQL Server kiểm thử riêng, quyền tạo schema/fixture trên đó và kế hoạch kiểm
   thử/chuyển đổi/backup/restore; chưa có quyền thử ghi database chính.

**Công việc tiếp theo sau duyệt:** chốt từ điển dữ liệu/DDL phase3, thử native SQL
riêng trước; sau đó xây CRUD khóa/chương trình và nhập học phần theo preview/
confirm, nối provider học vụ đúng phạm vi rồi mới sang phân công. Giai đoạn3–9
chưa triển khai. Trạng thái Git bàn giao: thay đổi còn ở working tree, không
stage/commit/push, HEAD d04e8c7. Website chính không được khởi chạy; không tác
động dữ liệu thật,318 tài khoản K63, mật khẩu, GPA, credits, học vụ hoặc điểm.

<!-- teacher-requirements-20261128:end -->

<!-- internship-academic-20261128:start -->
## Điều kiện đăng ký thực tập và quản lý đợt — 28/11/2026

Tiếp tục từ **131c14cd2dafc78f8845c87f185176ec48ff76b5**. Kiểm trên working tree
đang sửa, tách với lượt clone sạch a49afa5 ở mục lịch sử bên dưới. Giữ Feature
Folders, Areas/Admin và bốn vai trò; không triển khai yêu cầu buổi họp chưa chốt,
không đổi Entity, DbContext, SQL, dependency hoặc mã khóa luận.

**Đã triển khai không đổi schema:** GPA hợp lệ từ **2.0/4** và xác minh **không
nợ bất kỳ môn học nào**; Student hoạt động, đúng khoa và cửa sổ đăng ký. Bỏ tín
chỉ tối thiểu; cấu hình ngưỡng thực tập cũ không ghi đè quy định. Server kiểm lại
khi ứng tuyển và khi Employer tiếp nhận, kể cả form giả; không sửa GPA/tín chỉ
để vượt điều kiện. Giữ lịch xét tiếp nhận hiện có sau hạn đăng ký khi đợt còn
hoạt động; giới hạn lại lịch này là quyết định riêng chưa áp dụng.

Mở Draft kiểm Admin, version, lịch, khoa/học kỳ và chưa hết hạn; có thể công bố
sớm. Mở đợt không xác nhận học vụ từng sinh viên. Thông báo lịch có thể đến người
đạt GPA đang chờ xác minh và ghi rõ chưa phải xác nhận đủ điều kiện; thông báo
vị trí/nhắc hạn đủ điều kiện cần chứng cứ hợp lệ. Không gửi thông báo lịch cho
người đã xác minh còn nợ môn, không tạo thông báo trên dữ liệu thật.

Admin có danh sách chỉ đọc theo khoa: đạt/không đạt/thiếu GPA, chưa xác minh,
xác minh còn nợ/không nợ, đủ điều kiện học vụ và không đủ hoặc chưa được xác nhận.
Tìm mã/họ tên, lọc và phân trang 20 dòng tại server; inactive vẫn hiện lý do.
Student thấy kết quả riêng tại chi tiết vị trí/form ứng tuyển; Employer thấy
lý do và nút tiếp nhận không khả dụng khi chưa đạt. Giữ palette/template.

**Chưa thể vận hành xác minh thật:** schema hiện hành chưa có nguồn nợ môn có
thẩm quyền. DI production dùng `UnverifiedInternshipAcademicSource` trả chưa xác
minh, nên **đăng ký/tiếp nhận mới vẫn bị chặn dù GPA đạt**. Chưa có bảng, API ghi
xác minh hoặc import học vụ thật. Không dùng tín chỉ hoặc kết quả khóa luận thay
bằng chứng thực tập. Kiểm đúng sinh viên/học phần/đợt, nguồn/người/lịch sử/phiên
bản và thời hạn chứng cứ; bản thiếu, sai phạm vi hoặc hết hạn không được dùng.

| Nhóm file đã sửa/bổ sung | File liên quan |
| --- | --- |
| Chính sách/đăng ký | `Features/Internship/Services/`: `InternshipSupport.cs`, `InternshipRoundService.cs`, `InternshipRecruitmentService.cs`; `Features/Internship/ViewModels/InternshipViewModels.cs`; `Program.cs` |
| Giao diện | `Features/Internship/Views/Internships/`: `Rounds.cshtml`, `RoundForm.cshtml`, `Position.cshtml`, `ApplicationForm.cshtml`, `Applications.cshtml`, partial mới `_Academic.cshtml` |
| Admin | `Areas/Admin/Controllers/RoundReadinessController.cs`, `Services/RoundReadinessService.cs`, `ViewModels/RoundReadinessViewModel.cs`, `Views/RoundReadiness/Index.cshtml` |
| Thông báo/hướng dẫn | `Features/Notifications/Services/NotificationEvents.cs`, `NotificationRecipientResolver.cs`; `Features/Shared/Views/Home/Guide.cshtml` |
| Kiểm thử | Completion: `InternshipAcademicChecks.cs` mới, `Program.cs`, `ReadinessChecks.cs`, `browser-checks.cjs`, `mvc-contract.json`; Stage1 `TestApp.cs`; Stage2 `Program.cs`, `Workflow.cs`; Notifications `Program.cs`, `Reminders.cs`, `ReminderFailures.cs`; Usability `Program.cs`, `Conditions.cs`; HomePortal `Program.cs` |
| Tài liệu | Hai README, `PROJECT_MAP.md`, `docs/business-rules.md`, `MAINTENANCE_GUIDE.md`, `feature-matrix.md`, `proposals-20261127.md`, `testing.md` và phương án mới bên dưới |

| Kiểm tra thực chạy của lượt này | Kết quả |
| --- | --- |
| Restore solution vào artifacts riêng | PASS, exit 0 |
| Build Debug (web + 18 console project) | PASS, 0 warning, 0 error |
| Build Release toàn solution | PASS, 0 warning, 0 error; lượt này không chạy console/Chrome Release |
| Console Debug, 17 suite chuẩn | PASS: **3.452 Passed, 0 Failed, 0 Skipped** |
| Chrome Debug, 12 suite | PASS: **1.727 Passed, 0 Failed, 0 Skipped**; Completion có 71, 11 suite còn lại có 1.656 |
| Dừng host kiểm thử | PASS: 12 host Chrome đã dừng, 12 cổng loopback được runner xác nhận giải phóng |
| Đường dẫn tài liệu/project/Razor và chốt SQL DRAFT | PASS bằng `node scripts/verify-handoff.cjs`; chỉ đọc SQL dưới dạng văn bản |

Completion có **291** assertion: GPA null/âm/1.99/2.0/2.01/4.0/trên4; tín chỉ0
vẫn đăng ký được nếu đủ điều kiện khác; nợ môn có/không/chưa xác minh; chứng cứ
sai sinh viên/đợt/học phần, hết hạn/thiếu metadata; inactive/sai khoa/thiếu Student;
form giả, ngoài lịch và kiểm tra lại lúc tiếp nhận. Kiểm cả mở hợp lệ/mở sớm,
hết hạn/lịch sai không mở hoặc gửi thông báo; quyền Admin và phân trang20+1.
Chrome thêm tìm/lọc, lý do nợ môn/GPA, trạng thái chưa xác minh và viewport
320/390/768/1440. Hợp đồng có **193 action MVC**, chỉ bổ sung `search` tùy chọn
cho RoundReadiness theo nhiệm vụ; route/HTTP verb/quyền/filter còn lại giữ nguyên.
Tìm được **119 Razor view** biên dịch, thêm một partial thực tập.

Console dùng launcher whitelist, không dùng `dotnet test`. Fixture SQLite RAM,
TestServer/loopback, private files/DevMail tạm và SMTP giả; provider xác minh giả
mặc định tắt, chỉ bật rõ trong các luồng thử thành công. Không truy cập SQL chính,
không tác động 318 tài khoản K63, không SMTP thật, migration/seed/SQL DRAFT hoặc
bootstrap Admin trên database chính. `StudentAccounts.Checks` chỉ build, không
chạy vì chưa có SQL Server thử riêng được cấp phép.

**Lỗi phát hiện và đã sửa:** guard cũ dùng tín chỉ/cấu hình và chưa xác minh nợ
môn. Partial Razor mới ban đầu dùng tên tương đối gây500, đã đổi sang đường dẫn
Features tường minh. Fixture thiếu học kỳ, assertion redirect từ chối quyền/nội
dung cũ và selector Chrome nhầm “Lọc” với “Tìm và lọc” đã sửa. Ngoài lịch đăng ký,
service từ chối422; HTTP giữ404 theo phạm vi đọc tin hiện có. Không nới guard để
làm kiểm thử đạt. Lượt console/Chrome cuối không còn lỗi trong phạm vi kiểm tra.

**Chờ duyệt/chưa kiểm chứng:** chọn nguồn học vụ chính thức chỉ đọc hoặc bảng
xác minh riêng kèm lịch sử; chốt định nghĩa nợ môn, quyền, hiệu lực, thu hồi,
đối chiếu và xử lý sau tiếp nhận. Chưa triển khai schema/luồng ghi. Đọc
[phương án chi tiết](docs/internship-academic-verification.md) và
[quy định nghiệp vụ cập nhật](docs/business-rules.md).
Chưa kiểm chứng native SQL Server, locking/decimal/FK thực tế, nguồn học vụ thật,
SMTP thật hoặc deploy Production. Không coi RAM/Chrome là nghiệm thu toàn hệ
thống. Không tự stage, commit hoặc push; chủ dự án duyệt và tự đẩy lên GitHub.

<!-- internship-academic-20261128:end -->

<!-- clean-clone-audit-20261128:start -->
## Kiểm tra cuối từ Git clone sạch a49afa5 — 28/11/2026

Đã xóa file thừa **`tatus` tại Git root trong working tree bàn giao**. File vẫn
thuộc commit a49afa5 trên GitHub cho đến khi chủ dự án tự commit/push việc xóa.
Giữ nguyên Feature Folders và `Areas/Admin`; lượt này không sửa code ứng dụng,
Entity, DbContext, schema, giao diện, dependency hoặc nghiệp vụ đã thống nhất.

Đã chạy **`git clone` trực tiếp từ origin GitHub**, xác nhận HEAD
`a49afa50bd373241ad06fa98d323b42c4c153b9c` và working tree sạch trước/sau kiểm tra.
Clone giữ nguyên nội dung commit được kiểm chứng; không chép cấu hình Development/
Production, `App_Data`, Excel, database, node_modules hoặc binary từ working tree.
Restore/build tạo artifacts riêng trên ổ C; `npm ci` cài đúng lock file của clone.
Đây là clone mới trên cùng máy Windows, dùng .NET SDK 10.0.100, Node 22.22.3,
Chrome và cache NuGet có sẵn, không phải kiểm chứng trên máy trắng hoặc Linux.

| Kiểm tra mới trên clone | Kết quả thực chạy |
| --- | --- |
| `dotnet restore DoAnTotNghiep.slnx --artifacts-path ...` | PASS, exit 0 |
| `npm ci` | PASS, exit 0; 2 package được cài, audit báo 0 vulnerability tại thời điểm chạy |
| Build Debug toàn solution, web + 18 console project | PASS: 0 warning, 0 error |
| Build Release toàn solution, web + 18 console project | PASS: 0 warning, 0 error |
| Console Debug, 17 suite | PASS: 3.393 Passed, 0 Failed, 0 Skipped |
| Console Release, 17 suite | PASS: 3.393 Passed, 0 Failed, 0 Skipped |
| Chrome **Release**, 12 suite | PASS: 1.711 Passed, 0 Failed, 0 Skipped |
| Đường dẫn trong clone trước/sau chạy | PASS: 1.319 kiểm tra mỗi lượt; tài liệu, 171 cặp di chuyển, project reference, Razor và static asset |
| Cleanup browser | PASS: 12 host thử do runner tạo đã dừng, 12 cổng loopback được xác nhận giải phóng |

Console dùng launcher chuẩn, **không dùng `dotnet test`**. `CHECK_ARTIFACTS` trỏ
đến artifacts riêng; `CHECK_CONFIGURATION` lần lượt là Debug và Release. Chrome
lượt này chạy binary Release trong host thử; cấu hình build Release không đồng
nghĩa đã kiểm chứng triển khai Production. Mỗi lượt StudentProvisioning có 46 dòng PASS thực
quan sát; không cộng các lượt chạy lặp thành số use case độc lập.

Trong cả hai cấu hình, Completion đối chiếu **193 action MVC** với hợp đồng trước
refactor và tìm được **118 Razor view** biên dịch. Các suite HTTP/Chrome kiểm URL,
redirect, đăng nhập/đăng xuất, sidebar/layout, form POST/CSRF, đúng/sai vai trò,
quyền sở hữu, tài nguyên và responsive cho **Admin, Student, Lecturer, Employer**;
cùng các luồng tài khoản, thực tập, nhóm/nguyện vọng/phân công/báo cáo khóa luận,
đánh giá/công bố, hồ sơ và thông báo. Không phát hiện thay đổi ngoài hợp đồng trong
phạm vi hồi quy này. Không còn namespace cũ trong source và tests chuẩn.

Đã đối chiếu Git: Entity, hai file DbContext, `wwwroot`, cấu hình dùng chung và
manifest dependency không đổi giữa commit refactor và commit cha; lượt kiểm tra
hiện tại cũng không đổi code ứng dụng. Bản đồ và hướng dẫn vẫn ở
[PROJECT_MAP](PROJECT_MAP.md), [MAINTENANCE_GUIDE](docs/MAINTENANCE_GUIDE.md),
[danh sách di chuyển](docs/source-moves.csv); lệnh chuẩn tại [testing](docs/testing.md).

**Lỗi/phát hiện:** file `tatus` bị đưa vào commit, đã xóa ở working tree.
Lượt Chrome đầu chỉ hoàn tất 2 suite (1.125 Passed); 10 host tiếp theo không khởi
động được vì thiếu DLL `Microsoft.AspNetCore.Mvc.Testing` trong output. Kiểm kê
xác nhận nhiều DLL dependency không còn ở output Debug/Release dù các console
vừa chạy đạt; bản trong cache NuGet vẫn có. Chưa xác định tiến trình đã loại các
file này. Đã lưu log lỗi, khôi phục output bằng build, kiểm SHA256 các dependency
cần thiết trước khi chạy lại toàn bộ Chrome. Lượt cuối là các số PASS ở bảng trên;
không sửa code ứng dụng hoặc bỏ assertion để xử lý lỗi môi trường.
Kết nối GitHub và truy cập thư mục clone bị sandbox chặn lúc đầu; đã dùng quyền
clone/restore/chạy audit riêng được phê duyệt, không sửa code để né lỗi môi trường.
Ổ F ít dung lượng nên dùng ổ C và chỉ dọn output tạm do lượt kiểm tra trước tạo,
giữ log cũ và artifact của chủ dự án.

**Chưa kiểm chứng:** ghi/cạnh tranh/locking/decimal/FK native SQL Server, SMTP thật,
deploy/Production, máy trắng/Linux hoặc restore không dùng cache. Chưa có SQL
Server thử riêng được cấp phép; `StudentAccounts.Checks` chỉ build ở cả hai cấu
hình, không chạy và không tính thành một suite Skipped của runner RAM.
Tất cả dữ liệu kiểm thử là fixture tổng hợp SQLite RAM/TestServer, storage/DevMail
tạm và SMTP giả; không truy cập/ghi database chính, không tác động dữ liệu thật
hoặc 318 tài khoản K63, không migration, seed, SQL DRAFT hoặc bootstrap Admin.
Không tự nghiệm thu toàn hệ thống, stage, commit hoặc push. Các mục ngày27 bên
dưới giữ làm lịch sử; kết quả clone mới của ngày28 là các số trong mục này.

<!-- clean-clone-audit-20261128:end -->

<!-- source-organization-20261127:start -->
## Tổ chức source theo chức năng — 27/11/2026

Đã di chuyển **171 file: 96 C# và 75 Razor view/partial**. Các thư mục phẳng
Controllers/Services/Models/ViewModels và view nghiệp vụ trước đây được nhóm vào
`Features/Account`, `Student`, `Lecturer`, `Employer`, `Internship`, `Thesis`,
`Evaluation`, `Notifications`, `Shared`. Admin giữ `Areas/Admin`, bổ sung Services
và ViewModels cạnh Controllers/Views. Không tạo thêm project/lớp trung gian hoặc
sao chép view theo vai trò. Đã dọn 17 thư mục cũ rỗng.

- [Bản đồ source: cấu trúc trước/sau, 41 nhóm chức năng và bảng URL/Controller/View/Service/ViewModel/SQL](PROJECT_MAP.md).
- [Hướng dẫn tìm dashboard, sidebar, giao diện Student, học vụ, thực tập, phân công, báo cáo, chấm điểm và CSS](docs/MAINTENANCE_GUIDE.md).
- [Danh sách từng đường dẫn cũ → mới](docs/source-moves.csv).

Namespace/using, DI và tham chiếu kiểm thử đã cập nhật. `Program.cs` thêm vị trí
tìm view Features; tên controller/action, routing, cookie, quyền, CSRF, lifetime
DI, tính điểm và nội dung nghiệp vụ giữ nguyên. `_ViewImports.cshtml` và
`_ViewStart.cshtml` chuyển lên project root để áp dụng cho Features/Views/Areas;
override Admin/module được giữ. Đã cập nhật tham chiếu đường dẫn trong tài liệu,
hướng dẫn kỹ thuật và hai README, giữ các chỉnh sửa riêng của từng bản.

`Views/Shared` tiếp tục giữ layout/sidebar/header/footer, dashboard, validation
partial và NotificationBadge view theo convention MVC vì dùng chung nhiều vai
trò. View Internship/Thesis/Evaluation được chia sẻ theo nghiệp vụ. Giữ adapter
Admin và các partial giống tên nhưng khác model/phạm vi; không xóa vì nghi trùng.
30 entity, hai file DbContext, 11 CSS và 11 JavaScript tùy chỉnh, tài nguyên vendor,
cấu hình và dependency giữ nguyên. Alias cục bộ phân biệt entity với namespace
Student/Lecturer/Evaluation; không đổi tên entity hoặc mapping Database First.

| Kiểm tra thực chạy của lượt tổ chức source | Kết quả |
| --- | --- |
| Restore `DoAnTotNghiep.slnx` tại Git root, artifacts riêng | PASS; lượt cuối thành công sau khi dùng quyền restore đã được cho phép để truy cập khóa NuGet |
| Build Debug toàn solution: web + 18 console project | PASS: 0 warning, 0 error |
| `npm run checks`: 17 suite chuẩn | PASS: **3.393 Passed, 0 Failed, 0 Skipped**; StudentProvisioning có 46 dòng PASS thực quan sát |
| Hợp đồng MVC trước/sau trong Completion | PASS: **193 action**, giữ route/HTTP verb/quyền/filter/binding; tìm được **118 view** biên dịch |
| Đối chiếu nội dung ứng dụng/tài nguyên | PASS: **294 file**; 130 file giống byte, 164 file chỉ đổi namespace/import/đường dẫn; Program được rà diff riêng |
| `node scripts/verify-handoff.cjs` | PASS: kiểm link tài liệu, 171 cặp di chuyển, đường dẫn Razor tường minh, CSS/JS và SQL DRAFT dưới dạng văn bản |
| `npm run checks:chrome` | PASS: 12 suite; 1.711 Passed, 0 Failed, 0 Skipped; 12 host dừng/cổng giải phóng |

Kiểm tra mới: `tests/Completion.Checks/SourceOrganizationChecks.cs` cùng
`mvc-contract.json`; mở rộng `scripts/verify-handoff.cjs`. Completion đã build
và chạy lại **232 Passed, 0 Failed, 0 Skipped** sau khi chuẩn hóa LF/CRLF của
snapshot để dùng được với cách checkout của Git trên Windows.

Lệnh chạy dùng `--artifacts-path` trỏ đến thư mục tạm riêng trên ổ C và
`CHECK_ARTIFACTS` cùng đích theo [testing](docs/testing.md). Đã dọn output
thử do lượt này tạo trên ổ F sau khi gặp thiếu dung lượng; không dọn artifact của
chủ dự án. Console/Chrome dùng SQLite RAM/TestServer, fixture tổng hợp, storage
tạm, DevMail/SMTP giả. Không dùng kết quả cũ thay cho các số trên.

**Chưa kiểm chứng trong lượt này:** native SQL Server, SMTP thật, Production và
deploy; `StudentAccounts.Checks` chỉ build vì phụ thuộc SQL, không tính thành một
suite Skipped của runner RAM. Không truy vấn/ghi thử database chính, không migration,
seed, SQL DRAFT, bootstrap Admin hoặc sửa 318 tài khoản K63. Các quyết định nghiệp
vụ/schema còn chờ ở [báo cáo hiện hành](docs/completion-20261127.md) vẫn giữ
nguyên. Bộ tests chuẩn nằm trong Git root; bản `tests/` ở workspace root giữ làm lịch sử.
Không tự nghiệm thu, stage, commit hoặc push; file local `tatus` có sẵn được giữ.
Tất cả host kiểm tra Chrome do lượt này tạo đã dừng; không giữ website thử chạy.

<!-- source-organization-20261127:end -->

<!-- usability-audit-20261126:start -->
## Điều kiện khóa luận: GPA ≥ 2.0 và xác minh không nợ môn — 27/11/2026

**Quy định đã chốt:** GPA từ2.0 đến4.0 và không nợ bất kỳ môn học nào. Không
yêu cầu tín chỉ tối thiểu cho khóa luận, không áp dụng quy định này cho thực tập.

| Phần | Trạng thái hiện hành |
| --- | --- |
| GPA khóa luận | DONE:1.99 không đạt;2.00/2.01 đạt GPA; null/ngoài0–4 chưa hợp lệ; cấu hình GPA/tín chỉ Thesis cũ không ghi đè quy định này |
| Thông tin Admin/Student | DONE trong kiểm thử: Admin có số đếm/danh sách lọc/phân trang; Student thấy GPA, kết quả GPA, xác minh nợ môn, kết luận và lý do |
| Đăng ký/chốt chính thức | PARTIAL: GET/POST và chốt mới thủ công/tự động kiểm từng thành viên; nguồn Production luôn chưa xác minh nên không cho qua chỉ nhờ GPA |
| Nguồn dữ liệu và schema xác minh | WAITING_APPROVAL: căn cứ học vụ, người được xác nhận, hiệu lực/thu hồi, lịch sử và hai bảng DRAFT; chưa tích hợp bảng mới |
| Thực tập | Giữ quy định/cấu hình riêng; không chuyển sang GPA2.0 hoặc bỏ ngưỡng tín chỉ thực tập |

SELECT metadata/lịch đợt (không lấy bản ghi sinh viên) xác nhận30 bảng nghiệp vụ
và sysdiagrams; chưa có nguồn học phần nợ. Đợt hiện ở trạng thái Open, có ngày bảo
vệ nhưng0 đề tài Approved. Không mở lại hoặc sửa đợt thật. Bản nháp chỉ mở khi
đúng lịch và có đề tài/giảng viên/quota hợp lệ. Mở đợt không xác nhận học vụ Student.

Chi tiết điều kiện, thiết kế và nguồn kiểm chứng:
[xác minh học vụ khóa luận](docs/thesis-academic-verification.md),
[SQL DRAFT chưa áp dụng](database/proposals/20261127_ThesisAcademicVerifications_DRAFT.sql),
[kết quả kiểm tra mới](docs/completion-20261127.md).

Mã sửa: ThesisEligibilityPolicy, ThesisRegistrationService, ThesisAssignmentService,
ThesisMatchingService, RoundReadinessService và controller/view/model liên quan,
DeadlineReminderService, Program DI, trang Student/Thesis và Guide; bổ sung
ThesisAcademicChecks, cập nhật fixture/check cũ theo quy định mới. Student.cs và
DoAnDbContext.cs giữ nguyên, không thêm entity/DbSet hoặc migration.

Kết quả build/tests của thay đổi GPA được ghi riêng trong báo cáo hoàn thiện;
các số kiểm tra bàn giao trước bên dưới là lịch sử, không dùng thay lượt mới.
Không sửa GPA/tín chỉ/318 tài khoản K63, database hoặc trạng thái đợt thật;
không chạy SQL DRAFT, bật worker, gửi thư thật hoặc stage/commit/push.

## Tiếp tục hoàn thiện sau rà soát — 27/11/2026

Đã đối chiếu phần còn dở và thay đổi local của chủ dự án trên nền `ff1d729`.
Không ghi database chính, không đổi GPA/tín chỉ/318 tài khoản K63 hoặc trạng thái
thật, không chạy SQL nháp, không gửi thư thật, không bật worker và không stage/commit/push.

| Phân biệt | Kết quả và điều kiện |
| --- | --- |
| Đã có code | CV mặc định có UI/Controller/Service/private storage, chọn CV khi ứng tuyển; Admin xem readiness/học vụ chỉ đọc; thông báo mở sớm; SMTP cấu hình; trang lỗi đúng HTTP |
| Đã qua kiểm thử | Các số mới ngày27 và từng suite được ghi tại [báo cáo](docs/completion-20261127.md); không dùng kết quả ngày26 thay cho lần chạy mới |
| Có thể sử dụng theo điều kiện | CV cần Student hợp lệ và quyền storage; readiness cần Admin. Ứng tuyển/nguyện vọng vẫn cần cấu hình học vụ chính thức, dữ liệu hợp lệ, lịch/đề tài/quota; chưa thao tác ghi lên môi trường thật để chứng minh native |
| Chưa triển khai | Workflow thực tập ngoài trường, giấy tiếp nhận/kế hoạch có phiên bản, đính chính phiếu, chuyển riêng Interview/Offered/Completed/Dropped/DefenseAllowed, Student đề xuất đề tài và Lecturer xếp hạng nhóm |
| Chờ quyết định | Ngưỡng/nguồn học vụ; phục hồi/gia hạn/hủy đợt; quyền duyệt giấy tờ và người chấm ngoài trường; schema đính chính; kênh trả kết quả Employer Rejected |
| Chờ kiểm chứng native SQL Server | Decimal/FK/unique/locking/deadlock/concurrency/rollback/backup-restore trên DB thử riêng được phép ghi; SMTP thật và Production chưa xác nhận |

Đã sửa lỗi reexecute trang lỗi làm POST SignalR401 thành400; có ca hồi quy.
Đã chặn mở khóa luận thiếu đề tài được duyệt và thiếu cấu hình, giữ bản nháp sửa
được. Mở thực tập sớm gửi lịch dự kiến ngay, không mở ứng tuyển trước giờ.
Thay CV mặc định giữ nguyên CV của đơn đã gửi; cleanup chỉ bỏ tệp quản lý không
còn tham chiếu. PDF chỉ kiểm đuôi/kích thước/signature, chưa có quét malware.

`tests`, `docs`, `database`, `scripts`, solution và npm lock đã nằm trong Git root;
không copy `.qa`, App_Data, node_modules, bin/obj, file bàn giao hoặc backup vào gói
nguồn. Kết nối local giữ trong `appsettings.Development.json` được ignore;
`appsettings.json` bàn giao để trống kết nối và không có ngưỡng học vụ tự chọn.
Đã loại cấu hình local/Production riêng và package metadata khỏi publish web.

- [Trạng thái DONE/PARTIAL/WAITING_APPROVAL cho 12 mục và P0/P1/P2](docs/completion-20261127.md).
- [Ma trận chức năng bốn vai trò hiện hành](docs/feature-matrix.md).
- [Các quyết định/schema chờ duyệt](docs/proposals-20261127.md), [SQL sạch và SQL nháp](database/README.md).
- [Restore/build/console/Chrome từ repository riêng](docs/testing.md), [native SQL](docs/native-sql-validation.md), [triển khai](docs/deployment.md).

Chạy từ Git root: `dotnet restore DoAnTotNghiep.slnx --artifacts-path artifacts`,
build Debug/Release cùng artifacts path, `npm ci`, `npm run checks`,
`npm run checks:chrome`, `node scripts/verify-handoff.cjs`.
Runner SQL cũ StudentAccounts chỉ build, không chạy mặc định. Chưa có môi trường
SQL thử được duyệt; không tính phần này là Skipped của các kiểm tra RAM.

Các mục ngày26 trở về trước dưới đây giữ làm lịch sử. Mô tả cũ về CV chưa có,
thông báo mở sớm và vị trí tests ngoài Git được thay thế bởi phần ngày27 này.
Các tài liệu lịch sử ngoài gói Git được ghi rõ phạm vi, không chép file riêng tư
chỉ để làm đường dẫn cũ hoạt động. Không tự đánh dấu nghiệm thu toàn bộ đồ án.

### Xác minh nguồn sạch sau tiếp nhận c72f111 — 27/11/2026

Đã sửa launcher console/Chrome để TestServer lấy đúng content root khi artifacts
nằm ngoài cây nguồn; bổ sung sáu ca rate limit và kiểm nội dung publish.
Nguồn sạch được sao riêng từ working tree, loại cấu hình/file riêng; không phải
lượt Git clone remote và thay đổi mới chưa được commit/push.

| Kiểm tra mới trên bản sao độc lập | Kết quả |
| --- | --- |
| Restore / npm ci | Thành công |
| Build Debug / Release | Cả hai: 0 warning, 0 error |
| Console Debug 17 suite | 3.244 Passed, 0 Failed, 0 Skipped; gồm Completion 74 chạy lại sau bổ sung |
| Console Release 17 suite | 3.244 Passed, 0 Failed, 0 Skipped |
| Chrome 12 suite | 1.704 Passed, 0 Failed, 0 Skipped; 176 trang HTML ở 320/390/768/1440 px |
| Publish Release | Thành công; 633 tệp được kiểm inventory/config, không chứa config riêng, tests hoặc thư mục/file riêng tư bị cấm |

Đã xác nhận 12 host Chrome dừng và cổng được giải phóng. Các bước đều dùng dữ liệu
tổng hợp SQLite RAM/TestServer/SMTP giả; không SQL chính, SMTP thật hoặc deploy.
Phần đóng gói đã hoàn tất trong phạm vi kiểm tra nguồn; native SQL, học vụ, phục
hồi đợt, thực tập ngoài trường và đính chính vẫn giữ trạng thái chờ duyệt theo
[báo cáo hiện hành](docs/completion-20261127.md). Chưa nghiệm thu toàn bộ hệ thống.

File mới trong lượt tiếp nhận: `scripts/verify-publish.cjs`,
`tests/Completion.Checks/RateLimitChecks.cs`. File sửa: launcher console/browser,
verify-handoff, Completion Program, docs/testing, báo cáo và hai README. Mã nghiệp
vụ được kế thừa; không đổi schema, công thức điểm hoặc dependency ứng dụng.

## Rà soát khả năng sử dụng thực tế toàn đồ án — 26/11/2026

**Kết luận hiện hành: đã có và đã kiểm thử nhiều luồng đầy đủ trên SQLite RAM/TestServer/Chrome, nhưng chưa đủ điều kiện tuyên bố website sẵn sàng sử dụng cho toàn bộ sinh viên trên dữ liệu chính.** Các chặn cần giải quyết là chính sách học lực/dữ liệu tín chỉ, đợt khóa luận mở khi chưa có đề tài, đợt thực tập đã chuyển trạng thái, phần giấy tờ/đơn vị ngoài và đính chính còn thiếu, cùng kiểm chứng native SQL Server. **Không tự nghiệm thu, stage, commit hoặc push.** Mục này phân biệt hiện trạng mới nhất với ghi chú/checklist lịch sử bên dưới; dấu `[X]` cũ về chốt ngưỡng không phải bằng chứng đã có cấu hình thật.

### Phân biệt trạng thái và phạm vi bằng chứng

| Nhãn | Ý nghĩa tại lượt rà soát này |
| --- | --- |
| Đã có code | Có đường đi trong Controller/Service/View/mapping; không tự suy ra đã dùng được. |
| Đã qua kiểm thử | Đã chạy lại runner console hoặc Chrome trên dữ liệu tổng hợp, kết quả cụ thể dưới đây. Assertion không phải số use case độc lập. |
| Có thể sử dụng thực tế | Các thao tác có thể hoàn tất khi đủ điều kiện dữ liệu/cấu hình/phân công được liệt kê; chưa xác nhận vận hành toàn bộ trên SQL chính. Public/help/profile cũng chỉ được thao tác trên host thử. |
| Chưa triển khai | Chưa có đầy đủ đường đi UI→Controller→Service, kể cả khi đã có cột database. Xem bảng cột chưa có giao diện. |
| Chờ quyết định | Ngưỡng học lực thật, nguồn học vụ, xử lý đợt đã mở, giấy tờ/đơn vị ngoài, kênh báo từ chối và chính sách đính chính. Không tự áp dụng đề xuất. |
| Chờ kiểm chứng native SQL Server | Ghi/cạnh tranh/lock/deadlock/decimal/transaction, khôi phục và triển khai thực tế. Không lấy kiểm thử SQLite hoặc dịch SQL làm bằng chứng thay thế. |

Đã kiểm kê **35 file controller/base, 47 service, 120 Razor View/partial/layout, 30 entity, 16 file view model**; thống kê nguồn không phải số chức năng đã hoàn thành. Đã đọc hướng dẫn chung/MVC, hai README, các nguồn nghiệp vụ và các đường đi liên quan; không tạo lại module đã có. Điểm cuối giữ chính sách tạm của đồ án: thực tập 60% doanh nghiệp + 40% Lecturer, khóa luận 50% hướng dẫn + 50% phản biện; chưa xác nhận là quy định chính thức nhà trường.

### Dữ liệu chính: chỉ SELECT, không thao tác website thật

Đã chạy helper SELECT-only được kiểm tra nguồn usability-main-readonly.ps1:1 (tham chiếu lịch sử ngoài gói Git): 14 SELECT aggregate/metadata/lịch đợt, không lấy tên, mã, email sinh viên, mật khẩu hoặc connection string vào báo cáo. Không đăng nhập tài khoản thật, không chạy worker/bootstrap/seed/migration/DDL, không thử ghi rồi rollback trên database chính.

| Nội dung | Kết quả đọc trên DO_AN_TOT_NGHIEP |
| --- | --- |
| Vai trò | Đúng Admin/Student/Lecturer/Employer; 2 Admin, 320 Student, 3 Lecturer, 3 Employer hoạt động. Không dùng số tài khoản để suy ra đã kiểm thử đăng nhập thật. |
| Học vụ | 320 Student có GPA; riêng K63 là 318/318, tín chỉ min=max=0; hai hồ sơ TEST có 90 tín chỉ. Không sửa GPA/tín chỉ/mật khẩu/quyền/trạng thái của bất kỳ tài khoản nào. GPA minh họa lịch sử chưa phải xác nhận học vụ. |
| Điều kiện cấu hình | appsettings.json và Development không có Internship:Eligibility/Thesis:Eligibility; không thấy biến môi trường tương ứng trong phiên kiểm tra. Chưa xác minh cấu hình của một host triển khai bên ngoài phiên này. |
| Thực tập | 1 đợt InProgress, 1 tin Approved, 2 đơn, 1 placement có Lecturer, 2 nhật ký, 4 báo cáo; không có giấy tiếp nhận/kế hoạch/đơn vị ngoài/điểm cuối. Còn thời gian trên lịch đăng ký không thay điều kiện Status=Open. |
| Khóa luận | 1 đợt Open, đã qua hạn đề xuất và bắt đầu đăng ký; 0 đề tài, 1 nhóm, 0 nguyện vọng, 0 mốc, 0 bài nộp. Nhóm tồn tại không chứng minh đăng ký/chốt/báo cáo đã dùng được. |
| Đánh giá/thông báo | 4 rubric, 0 phiếu, 0 sự kiện công bố, 0 ledger nhắc hạn; không có bảng Correction/Revision/Publication riêng; nhắc hạn chưa bật. |

### Lỗi và giới hạn theo P0/P1/P2

**P0:** chưa có lỗi P0 được tái hiện trong phạm vi đã chạy. Không suy ra không còn lỗi P0 ngoài phạm vi; chưa có kiểm chứng ghi/cạnh tranh native SQL hoặc đánh giá tải/triển khai Production đầy đủ.

| Mức / mã / trạng thái | Vấn đề | Bằng chứng / nguyên nhân | Cách xử lý / phần chờ | File và dòng |
| --- | --- | --- | --- | --- |
| P1 — US-01, **đã sửa** | Lưu lại phân công thực tập/khóa luận không đổi làm Student mất kết quả đã công bố. | Đã tái hiện POST thật trả 302 nhưng kết quả biến mất trong RAM ở cả hai học phần. Audit phân công luôn được ghi, làm đổi AssignmentRevision trong snapshot. | Chỉ ghi audit phân công khi người được phân công thay đổi; giữ nguyên mọi kiểm tra quyền/thời gian/quota. U kiểm tra giữ kết quả, không thêm audit/thông báo; F/TW/S2 hồi quy. | [InternshipPlacementService.cs:77](Features/Internship/Services/InternshipPlacementService.cs#L77); [ThesisAssignmentService.cs:68](Features/Thesis/Services/ThesisAssignmentService.cs#L68) |
| P1 — US-02, **chờ quyết định/học vụ** | Thiếu ngưỡng GPA/tín chỉ thật cho cả hai học phần; K63 có 0 tín chỉ. | JSON chính và Development không có hai section Eligibility; không thấy biến môi trường Eligibility trong phiên kiểm tra. SELECT: 318/318 K63 có tín chỉ 0. GPA có sẵn là số minh họa lịch sử, chưa xác nhận học vụ. | Chốt riêng ngưỡng thực tập/khóa luận và nguồn học vụ; nhập/xác minh dữ liệu theo tác vụ được cho phép; chọn cấu hình theo đợt hoặc đề xuất schema riêng. Không tự đặt 2.0/60 hay 2.5/90 từ fixture lên hệ thống thật. | [InternshipSupport.cs:21](Features/Internship/Services/InternshipSupport.cs#L21); [ThesisEligibilityPolicy.cs:22](Features/Thesis/Services/ThesisEligibilityPolicy.cs#L22) |
| P1 — US-03, **chờ chính sách phục hồi đợt** | Đợt khóa luận Open nhưng không có đề tài, đã hết hạn đề xuất/duyệt; UI không sửa được lịch đợt Open. | SELECT: đợt 1 Open, 0 Topics/Preferences/Milestones. U tái hiện mở đợt trống; Edit trả 409; Lecturer không có lựa chọn đề xuất. Open chưa kiểm tra sẵn sàng đề tài/học lực; chỉ sửa Draft. | Chọn quy trình được duyệt cho sửa lịch/mở lại/hủy/thay đợt và cách bảo toàn nhóm hiện có; bổ sung bước kiểm tra trước mở. Không tự lùi trạng thái hoặc gia hạn trên SQL. | [ThesisRoundService.cs:76](Features/Thesis/Services/ThesisRoundService.cs#L76); [ThesisTopicService.cs:39](Features/Thesis/Services/ThesisTopicService.cs#L39) |
| P1 — US-04, **giới hạn dữ liệu/trạng thái, không sửa guard** | Tin Approved không đủ để Student ứng tuyển khi đợt thực tập đã InProgress. | SELECT: đợt 1 InProgress dù RegistrationEnd còn ở tương lai. RegistrationOpen bắt buộc Status=Open. Đây là chặn hiện hành, không phải thiếu Controller. | Nhà trường chọn lịch và trạng thái phù hợp hoặc tổ chức đợt tuyển mới theo nghiệp vụ đã chốt; không tự mở lại đợt hoặc nới quyền ứng tuyển. | [InternshipSupport.cs:79](Features/Internship/Services/InternshipSupport.cs#L79) |
| P1/P2 — US-05, **chưa triển khai/chờ phạm vi** | Giấy tiếp nhận, kế hoạch thực tập, đăng ký đơn vị bên ngoài, CV mặc định chưa có luồng hoàn chỉnh. | Schema có cột; U xác nhận không có form/endpoint giấy tờ (404), CV vẫn bắt tải mỗi đơn. Chỉ đọc được tên ExternalCompanyName; FinalResult cần CompanyId hợp lệ nên đơn vị ngoài chưa đi xuyên tới điểm cuối. | Chốt người tải/duyệt/tải lại giấy tờ, quyền người hướng dẫn ngoài hệ thống và ai chấm 60% doanh nghiệp. CV mặc định là P2; nếu giấy tờ/đơn vị ngoài bắt buộc thì là P1. Không tự thêm tài khoản hoặc đường đi chấm ngoài. | [InternshipPlacement.cs:30](Models/Entities/InternshipPlacement.cs#L30); [Student.cs:20](Models/Entities/Student.cs#L20); [FinalResultService.cs:36](Features/Evaluation/Services/FinalResultService.cs#L36) |
| P1 — US-06, **chưa triển khai/chờ schema** | Phiếu đánh giá đã lưu không có yêu cầu/phê duyệt/áp dụng đính chính. | G chặn phiếu trùng; F kiểm tra thu hồi không mở sửa phiếu. Metadata SELECT không có bảng Correction/Revision/Publication riêng. Audit công bố không thay thế phiên bản phiếu. | Xem đề xuất riêng bên dưới: phiếu nguồn và snapshot trước/sau, phê duyệt một lần, thu hồi mọi kết quả dùng phiếu trước khi sửa; không UPDATE/xóa phiếu trực tiếp. | [EvaluationService.cs:137](Features/Evaluation/Services/EvaluationService.cs#L137); [FinalResultService.cs:229](Features/Evaluation/Services/FinalResultService.cs#L229) |
| P1 — US-07, **chờ kiểm chứng native SQL Server** | RAM không chứng minh khóa/cạnh tranh/decimal/rollback, backup tệp hoặc khôi phục sau sự cố trên SQL Server. | F kiểm tra dịch truy vấn/provider; không mở connection native để ghi. SQL chính trong lượt này chỉ SELECT. Công bố còn phụ thuộc tính toàn vẹn/lưu giữ AuditLogs. | Cấp database thử riêng cùng schema và quyền ghi cụ thể; kiểm tra hai Admin đồng thời, quota, precision, failure injection và khôi phục DB+tệp. Không dùng database chính kể cả rollback. | [FinalResultService.cs:180](Features/Evaluation/Services/FinalResultService.cs#L180); [ThesisWorkflowSupport.cs:71](Features/Thesis/Services/ThesisWorkflowSupport.cs#L71) |
| P1 — US-08, **chưa đóng gói đầy đủ** | Bản clone Git chưa có tests/docs/database, solution workspace và phần hướng dẫn chung. | git ls-files tests docs database không có file. 17 csproj kiểm tra ở workspace, một bộ HTTP SQL không chạy trong rà soát này. Chrome phụ thuộc Playwright cục bộ .qa/node_modules. | Chuẩn bị cây bàn giao theo đề xuất bên dưới, sửa project references/content root/browser launcher và xác minh từ clone sạch; không tự move Git root hoặc chép cả workspace. | [AGENTS.md:5](AGENTS.md#L5); DO_AN_TOT_NGHIEP.slnx:1 (tham chiếu lịch sử ngoài gói Git) |
| P2 — US-09, **chờ quyết định thông báo** | Mở đợt thực tập sớm không gửi Student; đến giờ bắt đầu không có sự kiện bù. | U: mở trước 2 ngày, thông báo Student=0; tiến đồng hồ đến giờ đăng ký thì tin dùng được nhưng vẫn 0; chạy reminder cũng không bù sự kiện Open. Lecturer/Employer vẫn nhận khi mở. | Chọn gửi thông báo lịch tương lai ngay khi mở hoặc lập lịch phát lúc bắt đầu; cần kiểm tra một lần/người/đợt và thay lịch. Không tự bật worker hay tự gửi thông báo trên SQL chính. | [NotificationEvents.cs:21](Features/Notifications/Services/NotificationEvents.cs#L21); [NotificationRecipientResolver.cs:51](Features/Notifications/Services/NotificationRecipientResolver.cs#L51) |
| P2 — US-10, **chờ kênh trả kết quả** | Employer Rejected không đọc được thông báo từ chối đã lưu trong hộp thư. | U/EA: thông báo tồn tại nhưng đăng nhập không cấp cookie; /Notifications yêu cầu xác thực. Không phải lỗi thiếu bản ghi. | Chốt kênh trả kết quả phù hợp như email được cấu hình hoặc cơ chế tra cứu riêng đã duyệt; giữ nguyên chặn quyền Employer; không kích hoạt tài khoản để đọc thông báo. | [AccountService.cs:27](Features/Account/Services/AccountService.cs#L27); [NotificationsController.cs:8](Features/Notifications/Controllers/NotificationsController.cs#L8) |
| P2 — US-11, **đã sửa** | About/Guide phủ nhận rubric/công bố đã tồn tại. | Đã đọc HTML trước sửa và tái hiện qua U/H; hai trang ghi chấm/công bố chưa triển khai. | Đã mô tả đủ người chấm→Admin công bố→Student xem/tải, phân biệt phản hồi với điểm; đính chính vẫn ghi chưa triển khai. | [About.cshtml:47](Features/Shared/Views/Home/About.cshtml#L47); [Guide.cshtml:25](Features/Shared/Views/Home/Guide.cshtml#L25) |
| P2 — US-12, **đã sửa bộ kiểm tra** | StudentProvisioning.UnitChecks không build do constructor AccountController đã thêm AccountProfileService. | Build tái hiện CS7036; sửa fixture truyền đúng service, không sửa chức năng ứng dụng. H cập nhật assertion mô tả công bố; U sửa tên filter Kind và chờ chuyển tab/selector sidebar. | Build lại toàn solution kiểm tra thành công; SP chạy lại trong RAM. Các lỗi chuẩn bị harness không được tính là lỗi nghiệp vụ còn mở. | ProvisioningInMemoryChecks.cs:126 (tham chiếu lịch sử ngoài gói Git) |
| P2 — US-13, **đã sửa đường dẫn; còn giới hạn clone** | README tại Git root có 63 liên kết không tìm thấy đích trong bản cũ. | Đường dẫn source/DoAnTotNghiep/... hoặc tests/docs/database được tính nhầm từ Git root. | Đã sửa các href có đích thực xác định được; giữ văn bản/dấu checklist và lịch sử riêng hai README. Liên kết ../../ vẫn cần workspace đầy đủ; xử lý US-08 trước bàn giao clone. | [AGENTS.md:9](AGENTS.md#L9) |
| P2 — US-14, **giới hạn trang lỗi** | URL lạ trả 404 rỗng; một số lỗi quyền/nghiệp vụ trả text thuần, thiếu lối quay lại. | U tái hiện status 404 và body rỗng. AccessDenied trả 403 có trang; RegisterStudent 410 có giải thích; Home/Error có view chung. Chưa fault-inject toàn bộ lỗi 500/reverse proxy. | Đề xuất trang trạng thái chung giữ nguyên mã HTTP và không lộ dữ liệu; chưa thay middleware rộng trong lượt này. | [Program.cs:128](Program.cs#L128); [InternshipControllerBase.cs:40](Features/Internship/Controllers/InternshipControllerBase.cs#L40) |
| P2 — US-15, **chờ vận hành** | Nhắc hạn có code nhưng không tự chạy trên cấu hình hiện tại. | JSON không bật Notifications:Reminders:Enabled; worker thoát khi thiếu/false. SELECT không có ledger Reminder. N chứng minh cơ chế opt-in/checkpoint trong RAM. | Chốt môi trường, lịch và phạm vi dữ liệu trước khi bật; không coi có worker là đã gửi nhắc hạn thật. | [DeadlineReminderService.cs:104](Features/Notifications/Services/DeadlineReminderService.cs#L104) |

### Ma trận chức năng theo vai trò

`S1`=Stage1, `S2`=Stage2, `S4`=Stage4, `TR`=ThesisRounds, `TT`=ThesisTopics, `TG`=ThesisGroups, `TW`=ThesisWorkflow, `G`=Grading, `R`=Reporting, `N`=Notifications, `F`=FinalResults, `H`=HomePortal, `P`=Profile, `EA`=EmployerAccess, `SP`=StudentProvisioning.UnitChecks, `U`=Usability.Checks. Tất cả là dữ liệu tổng hợp RAM; trạng thái main chỉ dựa SELECT phía trên. Mỗi hàng ghi Giao diện/Controller/Service và bảng dữ liệu cụ thể; dấu `—` ở ưu tiên nghĩa là chưa có lỗi cần sửa được tái hiện cho chức năng đó, không phải nghiệm thu. URL có tiền tố rút gọn đã được ghi rõ; `{id}`/`{roundId}`/`{module}` lấy từ bản ghi, không nhập ID fixture lên database thật.

#### Dùng chung bốn vai trò và trang công khai

| Chức năng | URL | Điều kiện / nguyên nhân bị khóa | Giao diện/Controller/Service; database | Kiểm thử thực tế / khả năng dùng | Ưu tiên | File và dòng |
| --- | --- | --- | --- | --- | --- | --- |
| Đăng nhập, điều hướng, đăng xuất | `/Account/Login; /Account/Dashboard; POST /Account/Logout` | Tài khoản hoạt động, role có hồ sơ; Employer phải Approved. Logout cần CSRF. | Có/Có/Có; Users/UserRoles/Roles và hồ sơ | S1, EA, U; cookie thật/redirect/thu hồi phiên đạt RAM. | — | [AccountController.cs:100](Features/Account/Controllers/AccountController.cs#L100); [AccountService.cs:27](Features/Account/Services/AccountService.cs#L27) |
| Đổi mật khẩu tự nguyện | `/Account/ChangePassword` | Đăng nhập, đúng mật khẩu cũ; không ép đổi lần đầu. | Có/Có/Có; Users/AuditLogs | S1 và SP; thay mật khẩu chỉ trên fixture, phiên cũ bị thu hồi. | — | [AccountController.cs:157](Features/Account/Controllers/AccountController.cs#L157); [AccountService.cs:57](Features/Account/Services/AccountService.cs#L57) |
| Hồ sơ, sửa liên hệ/kỹ năng, avatar | `/Account/Profile; /Account/EditProfile; /Account/UploadAvatar` | Đúng chủ; Student không tự sửa học vụ. Ảnh JPG/PNG/WebP tối đa 2 MiB; lưu ngoài wwwroot. | Có/Có/Có; Users/Students/Lecturers/Companies | P và S1; sửa/tải ảnh, trường giả, file sai, rollback đạt RAM/Chrome. | — | [AccountController.cs:242](Features/Account/Controllers/AccountController.cs#L242); [AccountProfileService.cs:61](Features/Account/Services/AccountProfileService.cs#L61) |
| Quên/đặt lại mật khẩu | `/Account/ForgotPassword; /Account/ResetPassword` | Development tạo thư cục bộ; Production chưa có nhà cung cấp email, POST trả 503 có giải thích. | Có/Có/Có; Users; tệp thư tạm Development | S1: token/reset đạt RAM. U: tái hiện POST Production 503; chưa sử dụng email thật. | P1 khi vận hành email | [AccountController.cs:181](Features/Account/Controllers/AccountController.cs#L181); [PasswordRecoveryService.cs:29](Features/Account/Services/PasswordRecoveryService.cs#L29) |
| Hộp thư, chuông, đọc/chưa đọc/đọc tất cả, realtime | `/Notifications; /Notifications/Summary; /hubs/notifications` | Đăng nhập hợp lệ, chỉ người nhận; thao tác ghi cần CSRF. Rejected không đăng nhập để đọc được. | Có/Có/Có; Notifications; AuditLogs cho ledger | N/R/U và Chrome: quyền, phân trang, stale, reconnect, rollback đạt RAM; giới hạn US-10. | P2 US-10 | [NotificationsController.cs:9](Features/Notifications/Controllers/NotificationsController.cs#L9); [NotificationService.cs:31](Features/Notifications/Services/NotificationService.cs#L31) |
| Trang chủ, About, Guide, thông báo lỗi | `/; /Home/About; /Home/Guide; /Home/Error; /Account/AccessDenied` | Công khai; lối vào công việc theo role; RegisterStudent cố ý trả 410. URL lạ trả 404 rỗng. | Có/Có/Không cần service; Không cần DB cho nội dung tĩnh; cookie vẫn kiểm tra phiên | H/U và Chrome: About/Guide đã sửa mô tả; 403/410 có trang, 404 thiếu lối quay về. | P2 US-11/14 | [HomeController.cs:17](Features/Shared/Controllers/HomeController.cs#L17); [Guide.cshtml:25](Features/Shared/Views/Home/Guide.cshtml#L25) |

#### Admin

| Chức năng | URL | Điều kiện / nguyên nhân bị khóa | Giao diện/Controller/Service; database | Kiểm thử thực tế / khả năng dùng | Ưu tiên | File và dòng |
| --- | --- | --- | --- | --- | --- | --- |
| Tổng quan nhà trường | `/Admin` | Admin hoạt động; số liệu phụ thuộc dữ liệu hiện có, gồm cả TEST. | Có/Có/Có; Các bảng tài khoản/thực tập/khóa luận | S1/H/U/R; truy cập và phân quyền đạt RAM. | — | [DashboardController.cs:13](Areas/Admin/Controllers/DashboardController.cs#L13); [DashboardService.cs:22](Features/Shared/Services/DashboardService.cs#L22) |
| Thêm Student, danh sách/tìm/lọc lớp | `/Admin/Students; /Admin/Students/Create` | Lớp/ngành/khoa tồn tại; mã/email không trùng; role Student cố định phía server. | Có/Có/Có; Users/Students/UserRoles/AuditLogs | S1/SP; tạo/bảo toàn tài khoản khác/CSRF đạt RAM/Chrome. | — | [StudentsController.cs:20](Areas/Admin/Controllers/StudentsController.cs#L20); [StudentAccountService.cs:80](Areas/Admin/Services/StudentAccountService.cs#L80) |
| Import Excel, xem trước, xác nhận, bàn giao riêng | `/Admin/Students/Import; /Template; POST /Preview; /ConfirmImport; /DownloadHandover` | URL ngắn sau dấu ; cùng tiền tố /Admin/Students. Excel hợp lệ; xác nhận đúng Admin, một lần, chưa hết hạn. | Có/Có/Có; Users/Students/UserRoles/AuditLogs; cache bàn giao tạm | S1/SP: 10.000 dòng, lỗi từng dòng, replay/rollback và Excel đạt RAM; không mở Excel thật. | — | [StudentsController.cs:52](Areas/Admin/Controllers/StudentsController.cs#L52); [StudentAccountService.cs:86](Areas/Admin/Services/StudentAccountService.cs#L86) |
| Cấp lại mật khẩu Student | `/Admin/Students/ReissuePassword/{id}` | POST/CSRF, đúng phiên bản, chỉ theo yêu cầu Admin; không tự reset khi rà soát. | Có/Có/Có; Users/AuditLogs | S1/SP: mật khẩu cũ hết hiệu lực, không ảnh hưởng người khác trong RAM. | — | [StudentsController.cs:104](Areas/Admin/Controllers/StudentsController.cs#L104); [StudentAccountService.cs:135](Areas/Admin/Services/StudentAccountService.cs#L135) |
| Cấp Lecturer, sửa hồ sơ/học vụ/quota | `/Admin/Accounts/CreateLecturer; /Admin/Accounts/Edit/{id}` | Admin đối chiếu danh sách/học vụ; mã/email/khoa hợp lệ; chống form cũ. | Có/Có/Có; Users/Lecturers/Students/Companies/UserRoles | S1: CRUD và trường giả đạt RAM. SQL: 318 K63 tín chỉ 0; 1 Lecturer quota khóa luận 0. | P1 US-02 khi dùng học vụ | [AccountsController.cs:15](Areas/Admin/Controllers/AccountsController.cs#L15); [AdminAccountService.cs:98](Areas/Admin/Services/AdminAccountService.cs#L98) |
| Khóa/mở tài khoản | `/Admin/Accounts/SetStatus/{id}` | POST/CSRF; không khóa chính mình hoặc Admin hoạt động cuối cùng; không đổi role tùy tiện. | Có/Có/Có; Users/AuditLogs | S1/EA/N: bảo vệ Admin cuối, phiên và quyền thu hồi đạt RAM. | — | [AccountsController.cs:38](Areas/Admin/Controllers/AccountsController.cs#L38); [AdminAccountService.cs:148](Areas/Admin/Services/AdminAccountService.cs#L148) |
| Danh mục khoa/ngành/lớp/học kỳ | `/Admin/Catalogs?kind=Departments\|Majors\|Classes\|Terms` | Đúng quan hệ cha, mã/tên hợp lệ; xóa có trang xác nhận và bị chặn nếu đang được tham chiếu. | Có/Có/Có; Departments/Majors/Classes/AcademicTerms | S1/U: CRUD, FK, học kỳ hiện hành, phân trang đạt RAM/Chrome. | — | [CatalogsController.cs:15](Areas/Admin/Controllers/CatalogsController.cs#L15); [AdminCatalogService.cs:51](Areas/Admin/Services/AdminCatalogService.cs#L51) |
| Duyệt/từ chối Employer | `/Admin/Registrations; /Review/{id}; POST /Approve/{id}, /Reject/{id}` | Tiền tố /Admin/Registrations; chỉ yêu cầu Employer chưa xử lý; từ chối cần lý do. | Có/Có/Có; Users/Companies/UserRoles/AuditLogs/Notifications | S1/EA/N/R: duyệt/khóa/rollback đạt RAM; thông báo từ chối lưu nhưng không đọc được. | P2 US-10 | [RegistrationsController.cs:30](Areas/Admin/Controllers/RegistrationsController.cs#L30); [RegistrationService.cs:61](Features/Account/Services/RegistrationService.cs#L61) |
| Tạo/sửa/mở/chuyển/đóng đợt thực tập | `/Admin/InternshipRounds; /Create; /Edit/{id}; POST /SetStatus/{id}` | Tiền tố /Admin/InternshipRounds. Chỉ sửa Draft; mở cần ngưỡng hợp lệ. Open khác InProgress. | Có/Có/Có; InternshipRounds/Departments/AcademicTerms | S2/U: form và trạng thái đạt RAM; main InProgress không nhận đơn mới; ngưỡng thật thiếu. | P1 US-02/04 | [InternshipRoundsController.cs:25](Areas/Admin/Controllers/InternshipRoundsController.cs#L25); [InternshipRoundService.cs:63](Features/Internship/Services/InternshipRoundService.cs#L63) |
| Xét duyệt/đóng tin tuyển | `/Admin/InternshipRounds/Positions; POST /ReviewPosition/{id}` | Pending để duyệt/từ chối; tin/đợt/công ty hợp lệ; form cũ bị chặn. | Có/Có/Có; InternshipPositions/AuditLogs/Notifications | S2/N: gửi→duyệt/từ chối→đóng đạt RAM/Chrome. | — | [InternshipRoundsController.cs:28](Areas/Admin/Controllers/InternshipRoundsController.cs#L28); [InternshipRecruitmentService.cs:100](Features/Internship/Services/InternshipRecruitmentService.cs#L100) |
| Xem hồ sơ và phân công thực tập | `/Admin/InternshipRounds/Applications; /Placements; /Placement/{id}; POST /Assign/{id}` | Giảng viên hoạt động cùng khoa, còn quota của đợt; placement Active và đợt làm việc. | Có/Có/Có; InternshipPlacements/Lecturers/AuditLogs | S2/U/F: đổi thật vẫn đổi nguồn chấm; lưu không đổi đã sửa để giữ công bố. | P1 US-01 đã sửa | [InternshipRoundsController.cs:32](Areas/Admin/Controllers/InternshipRoundsController.cs#L32); [InternshipPlacementService.cs:63](Features/Internship/Services/InternshipPlacementService.cs#L63) |
| Đợt khóa luận | `/Admin/ThesisRounds; /Create; /Edit/{id}; POST /SetStatus/{id}` | Tiền tố /Admin/ThesisRounds. Draft→Open→InProgress→Defense→Closed; lịch/đại diện hợp lệ. Open chỉ trong cửa sổ đăng ký. | Có/Có/Có; ThesisRounds/AcademicTerms/Departments | TR/U: chuyển bước, stale, rollback đạt RAM; main Open, 0 đề tài, quá hạn đề xuất; không có sửa lịch sau mở. | P1 US-03 | [ThesisRoundsController.cs:64](Areas/Admin/Controllers/ThesisRoundsController.cs#L64); [ThesisRoundService.cs:136](Features/Thesis/Services/ThesisRoundService.cs#L136) |
| Duyệt/từ chối đề tài khóa luận | `/Admin/ThesisTopics; /Details/{id}; POST /Review/{id}` | Tiền tố /Admin/ThesisTopics; Pending, trước RegistrationStart, tác giả cùng khoa; không tự tạo đề tài thay Lecturer. | Có/Có/Có; ThesisTopics/AuditLogs/Notifications | TT/N/R: đạt RAM; đợt chính đã qua RegistrationStart nên không còn duyệt bổ sung qua luồng hiện tại. | P1 US-03 | [ThesisTopicsController.cs:21](Areas/Admin/Controllers/ThesisTopicsController.cs#L21); [ThesisTopicService.cs:40](Features/Thesis/Services/ThesisTopicService.cs#L40) |
| Chốt nguyện vọng thủ công | `/Admin/ThesisWorkflow/Assignment/{id}; POST /Approve/{id}` | Sau hạn đăng ký; nhóm sẵn sàng, có nguyện vọng Pending; topic còn chỉ tiêu, GV còn quota; không ghi đè nhóm đã chốt. | Có/Có/Có; ThesisGroups/Registrations/Topics/Lecturers | TW: chốt/đồng thời/chỉ tiêu/quota đạt RAM/Chrome; main 0 nguyện vọng nên chưa thao tác xuyên suốt. | P1 US-02/03 | [ThesisWorkflowController.cs:23](Areas/Admin/Controllers/ThesisWorkflowController.cs#L23); [ThesisAssignmentService.cs:36](Features/Thesis/Services/ThesisAssignmentService.cs#L36) |
| Xem trước/xác nhận ghép tự động | `/Admin/ThesisWorkflow/Matching/{roundId}; POST /Matching/{roundId}/Confirm` | Sau hạn; đợt Open/InProgress; GPA trung bình giảm dần, GroupId tăng dần, ưu tiên 1→3; quota/chỉ tiêu; giữ nhóm đã chốt. | Có/Có/Có; ThesisGroups/Registrations/Topics/Lecturers/AuditLogs | TW: preview→confirm/replay/quota/thiếu GPA đạt RAM; chưa có dữ liệu chính đủ để chạy. | P1 US-02/03 | [ThesisWorkflowController.cs:18](Areas/Admin/Controllers/ThesisWorkflowController.cs#L18); [ThesisMatchingService.cs:24](Features/Thesis/Services/ThesisMatchingService.cs#L24) |
| Thay hướng dẫn/phản biện | `/Admin/ThesisWorkflow/Assignment/{id}; POST /Assign/{id}` | Đã có đúng một đề tài chính thức; hai giảng viên khác nhau, đúng khoa/quota; form hiện hành. | Có/Có/Có; ThesisGroups/Lecturers/AuditLogs | TW/F/U: đổi thật giữ phiếu cũ, chọn đúng người mới; lưu không đổi đã sửa để giữ công bố. | P1 US-01 đã sửa | [ThesisWorkflowController.cs:21](Areas/Admin/Controllers/ThesisWorkflowController.cs#L21); [ThesisAssignmentService.cs:58](Features/Thesis/Services/ThesisAssignmentService.cs#L58) |
| Mốc báo cáo và bảng tiến độ chung theo nhóm | `/Admin/ThesisWorkflow/Milestones/{roundId}; /Progress/{roundId}` | Admin; thứ tự/hạn hợp lệ; mốc đã có bài không được xóa; không tạo nghĩa vụ từng thành viên nộp bài nhóm. | Có/Có/Có; ThesisMilestones/Submissions/Groups/SubmissionFeedbacks | TW/R: CRUD, bài hiện hành, đúng hạn/trễ, phân trang đạt RAM/Chrome; main 0 mốc. | P1 US-03 về chuẩn bị đợt | [ThesisWorkflowController.cs:29](Areas/Admin/Controllers/ThesisWorkflowController.cs#L29); [ThesisMilestoneService.cs:37](Features/Thesis/Services/ThesisMilestoneService.cs#L37) |
| Rubric và tiêu chí | `/Admin/Rubrics; /Create; /Edit/{id}; /Details/{id}` | Tiền tố /Admin/Rubrics; trọng số hợp lệ, điểm tối đa hợp lệ; mẫu đã chấm bị khóa nội dung. | Có/Có/Có; RubricTemplates/RubricCriteria/Evaluations | G/N: tạo/sửa/bật/tắt/khóa mẫu đạt RAM/Chrome; main 4 mẫu, 0 phiếu. | — | [RubricsController.cs:26](Areas/Admin/Controllers/RubricsController.cs#L26); [RubricService.cs:36](Features/Evaluation/Services/RubricService.cs#L36) |
| Xem phiếu thành phần | `/Admin/Evaluations; /Details/{id}` | Tiền tố /Admin/Evaluations; Admin chỉ đọc phiếu đã lưu; chưa có màn hình phê duyệt đính chính. | Có/Có/Có; Evaluations/EvaluationScores | G/R: đúng phiếu, tiêu chí, quyền và phân trang đạt RAM/Chrome. | P1 US-06 nếu cần sửa phiếu | [EvaluationsController.cs:14](Areas/Admin/Controllers/EvaluationsController.cs#L14); [EvaluationService.cs:173](Features/Evaluation/Services/EvaluationService.cs#L173) |
| Tổng hợp, xem trước, công bố, thu hồi/công bố lại | `/Admin/FinalResults; /Preview/{module}/{id}; POST /Publish/{module}/{id}, /Withdraw/{module}/{id}` | Tiền tố /Admin/FinalResults; đủ đúng 2 phiếu hiện hành; token đúng Admin/phiên bản/hạn; thu hồi cần lý do; không mở sửa phiếu. | Có/Có/Có; InternshipPlacements.FinalScore / ThesisGroupMembers.FinalIndividualScore; AuditLogs/Notifications | F/S4/U và Chrome: 60/40, 50/50, snapshot, quyền, replay/rollback đạt RAM; main chưa có phiếu/công bố. | P1 US-06/07 về vận hành | [FinalResultsController.cs:23](Areas/Admin/Controllers/FinalResultsController.cs#L23); [FinalResultService.cs:180](Features/Evaluation/Services/FinalResultService.cs#L180) |
| Thống kê, lọc và bốn Excel | `/Admin/Reports; /Admin/Reports/Export` | Admin; Kind/Module và khoa/ngành/đợt/doanh nghiệp phù hợp; xuất toàn bộ kết quả lọc, giới hạn 100.000 dòng. | Có/Có/Có; Các bảng tài khoản/thực tập/khóa luận/đánh giá | R/S4: phân trang, đối chiếu Excel, ô công thức dạng text đạt RAM/Chrome; dữ liệu main có TEST, chưa xác nhận số liệu chính thức. | — | [ReportsController.cs:18](Areas/Admin/Controllers/ReportsController.cs#L18); [AdminReportingService.cs:11](Areas/Admin/Services/AdminReportingService.cs#L11) |
| Thông báo Admin gửi theo phạm vi | `/Admin/Notifications; /Create; POST /Preview, /Send` | Tiền tố /Admin/Notifications; Admin xem trước/xác nhận, token một lần; kiểm tra nội dung và người nhận ở server. | Có/Có/Có; Notifications/AuditLogs | N: preview/send/replay/scope/rollback đạt RAM/Chrome; không gửi thật khi rà soát. | — | [NotificationsController.cs:20](Areas/Admin/Controllers/NotificationsController.cs#L20); [NotificationBroadcastService.cs:38](Features/Notifications/Services/NotificationBroadcastService.cs#L38) |

#### Student

| Chức năng | URL | Điều kiện / nguyên nhân bị khóa | Giao diện/Controller/Service; database | Kiểm thử thực tế / khả năng dùng | Ưu tiên | File và dòng |
| --- | --- | --- | --- | --- | --- | --- |
| Tổng quan Student | `/Student` | Đúng Student hoạt động, có hồ sơ. | Có/Có/Có; Hồ sơ và dữ liệu thuộc Student | S1/H/U: dashboard và menu đạt RAM/Chrome. | — | [StudentController.cs:12](Features/Student/Controllers/StudentController.cs#L12); [DashboardService.cs:22](Features/Shared/Services/DashboardService.cs#L22) |
| Tìm/xem vị trí thực tập | `/Student/Internships; /Position/{id}` | Tiền tố /Student/Internships; đúng khoa, tin/công ty Approved, đợt Open đúng giờ và tin còn hạn. Danh sách vẫn có thể hiện tin đủ chỉ tiêu hoặc Student chưa đạt học lực; bước ứng tuyển kiểm tra lại. | Có/Có/Có; InternshipPositions/Rounds/Companies/Students | S2/U: tìm/lọc/phân trang/điều kiện đạt RAM. Main InProgress nên danh sách tuyển mới bị khóa đúng logic. | P1 US-02/04 | [StudentInternshipsController.cs:14](Features/Student/Controllers/StudentInternshipsController.cs#L14); [InternshipRecruitmentService.cs:29](Features/Internship/Services/InternshipRecruitmentService.cs#L29) |
| Ứng tuyển, tải CV, thư ứng tuyển | `/Student/Internships/Apply/{id}` | GPA/tín chỉ đạt ngưỡng, không có placement cùng đợt/trùng tin; tải CV PDF mới ≤5 MiB. DefaultCvUrl chưa được dùng. | Có/Có/Có; InternshipApplications/Students; tệp riêng tư | S2/U: POST/upload/giả định dạng/thiếu CV đạt RAM/Chrome; main thiếu ngưỡng. | P1 US-02; P2 US-05 | [StudentInternshipsController.cs:16](Features/Student/Controllers/StudentInternshipsController.cs#L16); [InternshipRecruitmentService.cs:125](Features/Internship/Services/InternshipRecruitmentService.cs#L125) |
| Theo dõi/rút đơn ứng tuyển | `/Student/Internships/Applications; POST /Decide/{id}` | Tiền tố /Student/Internships; chính chủ; chỉ rút Pending/Interview/Offered, không rút sau Confirmed. | Có/Có/Có; InternshipApplications/AuditLogs | S2: quyết định và stale đạt RAM/Chrome; không có UI chuyển Interview/Offered. | — | [StudentInternshipsController.cs:21](Features/Student/Controllers/StudentInternshipsController.cs#L21); [InternshipRecruitmentService.cs:169](Features/Internship/Services/InternshipRecruitmentService.cs#L169) |
| Xem hồ sơ thực tập, ghi nhật ký tuần | `/Student/Internships/Placements; /Placement/{id}; /Diary/{id}` | Tiền tố /Student/Internships; đã được tiếp nhận; diary cần Active, đợt Open/InProgress và trong ngày thực tập; tuần không trùng, không ở tương lai. | Có/Có/Có; InternshipPlacements/Diaries | S2: tạo/xem và chặn sai ngày/trùng đạt RAM/Chrome. | — | [StudentInternshipsController.cs:30](Features/Student/Controllers/StudentInternshipsController.cs#L30); [InternshipPlacementService.cs:91](Features/Internship/Services/InternshipPlacementService.cs#L91) |
| Nộp/nộp lại, tải báo cáo thực tập | `/Student/Internships/Report/{id}; /InternshipFiles/report/{id}` | Đúng placement, đợt đang làm việc, PDF ≤10 MiB; mỗi lần một phiên bản; file chỉ đúng chủ/phân công. | Có/Có/Có; InternshipReports/SubmissionFeedbacks; tệp riêng tư | S2: báo cáo/phiên bản/quyền/file/rollback đạt RAM/Chrome; giấy tiếp nhận/kế hoạch là phần khác còn thiếu. | P1 US-05 nếu yêu cầu giấy tờ | [StudentInternshipsController.cs:34](Features/Student/Controllers/StudentInternshipsController.cs#L34); [InternshipPlacementService.cs:120](Features/Internship/Services/InternshipPlacementService.cs#L120) |
| Nhóm/cá nhân, lời mời, tham gia/rời/chuyển đại diện | `/Student/ThesisGroups; /Details/{id}; POST /Create, /Invite/{id}, /Accept/{id}, /Decline/{id}, /Leave/{id}, /Transfer/{id}` | Cùng khoa, đúng lịch đăng ký, đúng một nhóm Active/đợt, giới hạn sĩ số; lập nhóm không xét GPA; đúng một đại diện khi sẵn sàng. | Có/Có/Có; ThesisGroups/ThesisGroupMembers | TG/TR: luồng nhóm, khóa sau hạn, đại diện/quyền/replay đạt RAM; main có 1 nhóm chưa nguyện vọng. | — | [StudentThesisGroupsController.cs:35](Features/Student/Controllers/StudentThesisGroupsController.cs#L35); [ThesisGroupService.cs:146](Features/Thesis/Services/ThesisGroupService.cs#L146) |
| Gửi/sửa 1–3 nguyện vọng | `/Student/Thesis; /Student/Thesis/Preferences/{id}` | Chỉ đại diện, mọi thành viên Active đạt GPA/tín chỉ, topic Approved cùng đợt đủ sĩ số, trước hạn, chưa chốt/phân công. | Có/Có/Có; ThesisRegistrations/Topics/GroupMembers | TW: lưu/đổi thứ tự/stale/thiếu GPA đạt RAM/Chrome. Main thiếu ngưỡng, K63 tín chỉ 0 và 0 topic nên chưa dùng được. | P1 US-02/03 | [StudentThesisController.cs:14](Features/Student/Controllers/StudentThesisController.cs#L14); [ThesisRegistrationService.cs:45](Features/Thesis/Services/ThesisRegistrationService.cs#L45) |
| Báo cáo chung theo mốc, xem phản hồi/tải tệp | `/Student/Thesis/Reports/{groupId}; /Student/Thesis/Files/{kind}/{submissionId}` | Nhóm đã chốt/phân công, đợt InProgress/Defense; chỉ đại diện nộp; thành viên cùng nhóm đọc. PDF ≤20 MiB; mốc cuối thêm ZIP ≤25 MiB. | Có/Có/Có; ThesisSubmissions/Milestones/SubmissionFeedbacks; bundle nội dung tệp riêng tư | TW: đủ ba nội dung, bản mới/duyệt/yêu cầu sửa/trễ/quyền/tệp đạt RAM/Chrome; main chưa có đề tài/mốc. | P1 US-03 | [StudentThesisController.cs:20](Features/Student/Controllers/StudentThesisController.cs#L20); [ThesisReportService.cs:45](Features/Thesis/Services/ThesisReportService.cs#L45) |
| Xem/tải kết quả cá nhân đã công bố | `/Student/Results; /{module}/{id}; /{module}/{id}/Download` | Tiền tố /Student/Results; đúng chủ, biên nhận hiện hành khớp nguồn/điểm; chưa công bố/thu hồi/hỏng bị chặn, không xem phiếu riêng thành viên khác. | Có/Có/Có; Điểm cuối/AuditLogs/Evaluations/EvaluationScores | F/S4/U: xem/tải hai thành phần, thu hồi/công bố lại, bảo mật Excel đạt RAM/Chrome; main chưa có công bố. | P1 US-07 về native SQL | [StudentResultsController.cs:19](Features/Student/Controllers/StudentResultsController.cs#L19); [FinalResultService.cs:246](Features/Evaluation/Services/FinalResultService.cs#L246) |

#### Lecturer

| Chức năng | URL | Điều kiện / nguyên nhân bị khóa | Giao diện/Controller/Service; database | Kiểm thử thực tế / khả năng dùng | Ưu tiên | File và dòng |
| --- | --- | --- | --- | --- | --- | --- |
| Tổng quan Lecturer | `/Lecturer` | Admin đã cấp tài khoản, đang hoạt động, có hồ sơ. | Có/Có/Có; Lecturers và phân công | S1/H/U: dashboard/menu đạt RAM/Chrome. | — | [LecturerController.cs:12](Features/Lecturer/Controllers/LecturerController.cs#L12); [DashboardService.cs:22](Features/Shared/Services/DashboardService.cs#L22) |
| Đề xuất, sửa/gửi lại đề tài | `/Lecturer/ThesisTopics; /Create; /Edit/{id}; /Details/{id}` | Tiền tố /Lecturer/ThesisTopics; Draft trước TopicProposalEnd, cùng khoa; chỉ sửa Pending/Rejected/RevisionRequired chưa có đăng ký; Approved khóa. | Có/Có/Có; ThesisTopics/ThesisRounds | TT: tạo/sửa/gửi lại/review đạt RAM/Chrome; đợt chính Open quá hạn nên không có lựa chọn tạo. | P1 US-03 | [LecturerThesisTopicsController.cs:17](Features/Lecturer/Controllers/LecturerThesisTopicsController.cs#L17); [ThesisTopicService.cs:39](Features/Thesis/Services/ThesisTopicService.cs#L39) |
| Hướng dẫn thực tập, phản hồi nhật ký/báo cáo | `/Lecturer/Internships; /Placement/{id}; POST /ReviewDiary/{id}, /ReviewReport/{id}` | Tiền tố /Lecturer/Internships; đúng giảng viên hiện được phân công; ghi phản hồi cần placement Active và đúng thời gian; form cũ bị chặn. | Có/Có/Có; InternshipPlacements/Diaries/Reports/SubmissionFeedbacks | S2/N/R: xem/tải/nhận xét/duyệt/yêu cầu sửa đạt RAM/Chrome. | — | [LecturerInternshipsController.cs:18](Features/Lecturer/Controllers/LecturerInternshipsController.cs#L18); [InternshipPlacementService.cs:142](Features/Internship/Services/InternshipPlacementService.cs#L142) |
| Nhóm khóa luận được phân công và phản hồi báo cáo | `/Lecturer/Thesis; /Reports/{id}; POST /Reports/{groupId}/Feedback/{id}` | Tiền tố /Lecturer/Thesis; đúng hướng dẫn/phản biện, đợt InProgress/Defense; chỉ phản hồi phiên bản hiện hành. | Có/Có/Có; ThesisGroups/Submissions/SubmissionFeedbacks | TW/N/R: đúng nhóm/phiên bản, yêu cầu sửa/nộp lại đạt RAM/Chrome; main chưa phân công đề tài. | P1 US-03 về dữ liệu đợt | [LecturerThesisController.cs:14](Features/Lecturer/Controllers/LecturerThesisController.cs#L14); [ThesisReportService.cs:80](Features/Thesis/Services/ThesisReportService.cs#L80) |
| Chấm thực tập, khóa luận nhóm/cá nhân; xem phiếu | `/Lecturer/Evaluations; /Select; /Grade; /Details/{id}` | Tiền tố /Lecturer/Evaluations; phân công hiện tại, đúng loại rubric Active; không tự chấm; khóa phiếu đã lưu, không cộng trùng nhóm/cá nhân. | Có/Có/Có; Evaluations/EvaluationScores/RubricTemplates/RubricCriteria | G/F/N: lưu/điểm tổng/quyền/stale/đổi phân công đạt RAM/Chrome; chưa có luồng sửa phiếu đã chấm. | P1 US-06 | [LecturerEvaluationsController.cs:9](Features/Lecturer/Controllers/LecturerEvaluationsController.cs#L9); [EvaluationService.cs:137](Features/Evaluation/Services/EvaluationService.cs#L137) |

#### Employer

| Chức năng | URL | Điều kiện / nguyên nhân bị khóa | Giao diện/Controller/Service; database | Kiểm thử thực tế / khả năng dùng | Ưu tiên | File và dòng |
| --- | --- | --- | --- | --- | --- | --- |
| Tự đăng ký/chờ Admin duyệt | `/Account/RegisterEmployer; /Account/RegistrationSubmitted` | Đủ thông tin/email không trùng; Pending/Rejected không có quyền đăng nhập Employer. | Có/Có/Có; Users/Companies/UserRoles/AuditLogs | S1/EA: đăng ký→duyệt→đăng nhập đạt RAM/Chrome; từ chối không đọc được thông báo nội bộ. | P2 US-10 | [AccountController.cs:43](Features/Account/Controllers/AccountController.cs#L43); [RegistrationService.cs:22](Features/Account/Services/RegistrationService.cs#L22) |
| Tổng quan Employer | `/Employer` | Active + Approved + hồ sơ/role hiện hành. | Có/Có/Có; Companies và dữ liệu đơn vị | EA/S1/H/U: dashboard/menu/thu hồi quyền đạt RAM/Chrome. | — | [EmployerController.cs:12](Features/Employer/Controllers/EmployerController.cs#L12); [DashboardService.cs:22](Features/Shared/Services/DashboardService.cs#L22) |
| Đăng/sửa/gửi lại tin tuyển | `/Employer/Internships; /Create; /Edit/{id}; /Position/{id}` | Tiền tố /Employer/Internships; công ty đã duyệt, đợt Open còn hạn, deadline/quota hợp lệ. Lưu tin kể cả đã Approved đều về Pending để duyệt lại; có hồ sơ không được đổi đợt, quota không thấp hơn số đã tiếp nhận. | Có/Có/Có; InternshipPositions/InternshipRounds | S2/N: tạo→Pending→Admin xét→sửa/gửi lại đạt RAM/Chrome; main InProgress nên không tạo/lưu tin cho đợt đó. | P1 US-04 về đợt đang tuyển | [EmployerInternshipsController.cs:16](Features/Employer/Controllers/EmployerInternshipsController.cs#L16); [InternshipRecruitmentService.cs:75](Features/Internship/Services/InternshipRecruitmentService.cs#L75) |
| Xem/tải CV, tiếp nhận/từ chối ứng viên | `/Employer/Internships/Applications; POST /Decide/{id}; /InternshipFiles/cv/{id}` | Tiền tố /Employer/Internships cho Decide; chỉ tin của đơn vị; còn chỉ tiêu, học lực hợp lệ và chưa placement khi Confirmed; từ chối cần lý do. | Có/Có/Có; InternshipApplications/Placements/Notifications | S2: tiếp nhận tạo đúng placement, rút hồ sơ khác cùng đợt, stale/đồng thời đạt RAM/Chrome. | P1 US-02 nếu học lực thiếu | [EmployerInternshipsController.cs:22](Features/Employer/Controllers/EmployerInternshipsController.cs#L22); [InternshipRecruitmentService.cs:169](Features/Internship/Services/InternshipRecruitmentService.cs#L169) |
| Xác nhận/nhận xét nhật ký tuần | `/Employer/Internships/Placements; /Placement/{id}; POST /ReviewDiary/{id}` | Tiền tố /Employer/Internships; đúng đơn vị tiếp nhận, Active và đợt còn làm việc. | Có/Có/Có; InternshipDiaries/Placements | S2/N: xác nhận/nhận xét/quyền đạt RAM/Chrome. | — | [EmployerInternshipsController.cs:25](Features/Employer/Controllers/EmployerInternshipsController.cs#L25); [InternshipPlacementService.cs:106](Features/Internship/Services/InternshipPlacementService.cs#L106) |
| Nhận xét/yêu cầu sửa báo cáo | `/Employer/Internships/Placement/{id}; POST /ReviewReport/{id}` | Tiền tố /Employer/Internships; đúng đơn vị, phiên bản hiện hành, còn thời gian; không thay điểm cuối bằng nhận xét. | Có/Có/Có; InternshipReports/SubmissionFeedbacks | S2/R/N: nhận xét và thông báo/phiên bản đạt RAM/Chrome. | — | [EmployerInternshipsController.cs:26](Features/Employer/Controllers/EmployerInternshipsController.cs#L26); [InternshipPlacementService.cs:142](Features/Internship/Services/InternshipPlacementService.cs#L142) |
| Chấm phiếu doanh nghiệp, xem lịch sử | `/Employer/Evaluations; /Select; /Grade; /Details/{id}` | Tiền tố /Employer/Evaluations; đúng placement của đơn vị, rubric Enterprise Active; chỉ một phiếu cho cùng người chấm/đối tượng/thành phần. | Có/Có/Có; Evaluations/EvaluationScores/RubricTemplates | G/F/N: lưu/chặn trùng/quyền/điểm tổng đạt RAM/Chrome; không có đính chính phiếu. | P1 US-06 | [EmployerEvaluationsController.cs:9](Features/Employer/Controllers/EmployerEvaluationsController.cs#L9); [EvaluationService.cs:137](Features/Evaluation/Services/EvaluationService.cs#L137) |

### Cột/trạng thái database chưa có giao diện hoàn chỉnh

Đã đối chiếu entity, mapping và tham chiếu trong Controller/Service/View/ViewModel; SELECT xác nhận các cột giấy tờ/CV/đơn vị ngoài thực sự tồn tại. Cột không được nhập trực tiếp có thể do server quản lý; không mặc định mọi cột cần CRUD.

| Cột / trạng thái | Bảng | Giao diện/Controller/Service/DB | Kết luận | Nguồn |
| --- | --- | --- | --- | --- |
| AcceptanceLetterUrl, InternshipPlanUrl | InternshipPlacements | Không/Không/Không/Có | Chưa có upload/duyệt/download giấy tiếp nhận hoặc kế hoạch; URL thử trả 404. P1 nếu bắt buộc giấy tờ. | [InternshipPlacement.cs:30](Models/Entities/InternshipPlacement.cs#L30) |
| ExternalCompanyName/Address, EnterpriseSupervisorName/Email/Phone | InternshipPlacements | Một phần/Không tạo/Chỉ fallback tên/Có | Không có luồng Student đề xuất ngoài, Admin duyệt, cấp quyền người hướng dẫn và chấm doanh nghiệp ngoài. Chờ phạm vi/chính sách. | [InternshipPlacement.cs:18](Models/Entities/InternshipPlacement.cs#L18) |
| DefaultCvUrl | Students | Không/Không/Không/Có | Không quản lý CV mặc định; mỗi đơn ứng tuyển bắt buộc tải CV. P2, chưa tự thêm. | [Student.cs:20](Models/Entities/Student.cs#L20) |
| LecturerPreferenceRank | ThesisRegistrations | Không/Không/Không/Có | Không có xếp hạng nhóm từ Lecturer. Thuật toán hiện đã chốt GPA/nguyện vọng/chỉ tiêu; không tự áp dụng cột này. P2/chờ quyết định nếu muốn dùng. | [ThesisRegistration.cs:18](Models/Entities/ThesisRegistration.cs#L18) |
| ProposedByStudentId | ThesisTopics | Không cho Student/Không/Chủ động loại/Có | Đề xuất hiện chỉ Lecturer, query loại ProposedByStudentId != null. Không coi cột là chức năng Student đã hoàn thành. | [ThesisTopicService.cs:53](Features/Thesis/Services/ThesisTopicService.cs#L53) |
| Status: Interview/Offered; Completed/Dropped; DefenseAllowed | Applications/Placements/ThesisGroups | Đọc một phần/Không có chuyển riêng/Guard đọc/Có | Một số trạng thái được schema/guard hỗ trợ nhưng chưa có thao tác UI để chuyển riêng. Không tự tạo nút hoặc áp đặt vòng đời; Active vẫn được đánh giá. | [InternshipRecruitmentService.cs:185](Features/Internship/Services/InternshipRecruitmentService.cs#L185) |
| ScoreId, RoleName, khóa/FK/thời điểm/audit | EvaluationScores/Roles và các bảng | Do server quản lý | Không có form riêng không đồng nghĩa lỗi: khóa chính, FK, thời điểm/audit không phải dữ liệu cho người dùng tùy ý nhập. | [EvaluationScore.cs:8](Models/Entities/EvaluationScore.cs#L8) |

### Kết quả kiểm thử chạy lại và giới hạn giao diện

| Bộ chạy lại trong lượt này | Assertion console | Assertion Chrome |
| --- | ---: | ---: |
| Usability.Checks | 716 | — |
| FinalResults.Checks | 141 | 34 |
| Stage1.Checks | 241 | 16 |
| Stage2.Checks | 109 | 30 |
| ThesisRounds.Checks | 97 | — |
| ThesisTopics.Checks | 129 | 43 |
| ThesisGroups.Checks | 97 | — |
| ThesisWorkflow.Checks | 169 | 33 |
| Grading.Checks | 146 | 52 |
| Reporting.Checks | 205 | 67 |
| Notifications.Checks | 183 | 64 |
| Stage4.Checks | 85 | — |
| HomePortal.Checks | 573 | 151 |
| Profile.Checks | 155 | 96 |
| EmployerAccess.Checks | 55 | — |
| StudentProvisioning.UnitChecks | 46 (đếm dòng PASS; runner không có summary) | — |
| Chrome Usability.Checks — 171 trang HTML theo vai trò | — | 1040 |

Tổng **3,101 assertion có summary console**, **46 dòng PASS của SP**, **1,626 assertion Chrome**, tất cả runner kết thúc exit 0 ở lượt cuối. Các assertion có giao nhau, gồm thiết lập đăng nhập; không cộng thành số chức năng độc lập. Build Debug solution 17 project (web + 16 runner RAM) và Release ứng dụng đạt 0 warning/0 error. Không chạy StudentAccounts.Checks mặc định vì dùng SQL, không dùng `dotnet test` để suy ra các console checks đã chạy.

U HTTP đã yêu cầu 101 đích Admin, 24 Student, 27 Lecturer, 25 Employer (tính riêng từng vai trò), kiểm tra liên kết được render thêm một cấp, CSRF trên form POST, redirect, lọc sai, bản ghi không tồn tại và page=-1/int.MaxValue. Bộ Chrome U kiểm tra **171 đích HTML theo vai trò tại 320/390/768/1440 px**, nội dung main có thể nhìn thấy, không tràn ngang toàn trang, menu mobile và tab hướng dẫn bằng bàn phím, không lỗi JavaScript/tài nguyên hình/CSS/JS/font trong tập trang đã chạy. Bảng rộng cuộn trong vùng riêng vẫn được chấp nhận. Chrome các module chạy thao tác nút/form/upload/download/phân trang theo kịch bản của từng bộ. Không coi kiểm tra kích thước DOM là chứng nhận toàn bộ accessibility hoặc đánh giá thẩm mỹ bằng người dùng; chưa kiểm tra mọi kết hợp dữ liệu dài, mọi nút trong mọi trạng thái và mọi trình duyệt.

U còn chạy hai hành trình nối liền, không chèn sẵn bản ghi nghiệp vụ đã hoàn thành: **thực tập** tạo/mở đợt → Employer đăng tin Pending → Admin duyệt → Student ứng tuyển có tệp → Employer tiếp nhận → Admin phân công → nhật ký/xác nhận → báo cáo cuối/phản hồi → hai phiếu → công bố → Student đọc/tải 7,20; **khóa luận** tạo Draft → Lecturer đề xuất → Admin duyệt → mở đúng lịch → tạo nhóm/mời/chấp nhận → đại diện gửi nguyện vọng → chốt/phân công sau hạn → mốc cuối → một báo cáo PDF+ZIP chung/giảng viên duyệt → hai phiếu nhóm → công bố → Student đọc/tải 7,00, thành viên khác không đọc được kết quả cá nhân này. Các bước tạo/đổi nghiệp vụ gọi service thật; tiếp nhận, gửi nguyện vọng, chấm và công bố đi qua POST HTTP thật cùng cookie/CSRF. Đây là kiểm chứng tích hợp Service + HTTP, không phải tất cả bước đã click liên tục trong cùng trình duyệt. Thay đổi đồng hồ và ngưỡng chỉ nằm ở fixture RAM.

Các lỗi chuẩn bị đã xử lý: fixture SP cũ gây CS7036; U dùng sai tên filter Type thay vì Kind; browser U ban đầu chưa chờ chuyển tab và selector sidebar trùng hai node; RegisterStudent 410 là trạng thái cố ý đúng nghiệp vụ. Chrome H có một lượt đạt assertion nhưng exit 1 khi proxy không hủy request đúng lúc dừng; đã truyền RequestAborted qua SendAsync/CopyToAsync của BrowserHost và chạy lại. Đã sửa harness/chạy lại, không che lỗi bằng cách bỏ kiểm tra nghiệp vụ. Host/browser do lượt này tạo đều được dừng và các launcher xác nhận cổng loopback giải phóng; không dừng website có sẵn của chủ dự án.

### Đề xuất riêng: chính sách/schema chưa áp dụng

1. **Điều kiện học vụ và sẵn sàng mở đợt:** quyết định ngưỡng riêng mỗi học phần, nguồn xác minh tín chỉ/GPA, quy trình sửa lịch/hủy/mở lại đợt, và kiểm tra đề tài/quota trước mở. Có thể dùng cấu hình theo đợt hiện có sau khi chốt; nếu cần Admin sửa qua giao diện và lưu lâu dài thì lập SQL đề xuất riêng. Không dùng GPA fixture hay sửa 318 hồ sơ để vượt guard.
2. **Đính chính phiếu:** giữ đề xuất EvaluationCorrectionRequests trong mục Giai đoạn 4; tối thiểu FK phiếu/người yêu cầu/người duyệt/người áp dụng, trạng thái Pending/Approved/Rejected/Applied, lý do/thời điểm, snapshot trước/sau, phiên bản/hash nguồn và kiểm soát cạnh tranh. Người chấm yêu cầu → Admin duyệt → thu hồi mọi công bố phụ thuộc (kể cả tất cả thành viên nếu là phiếu nhóm) → mở đúng phiếu một lần → lưu phiên bản/lịch sử cùng transaction → tổng hợp/xem trước/công bố lại. Chốt thời hạn và quyền khi đổi phân công; chưa viết/chạy DDL, không nới khóa phiếu.
3. **Giấy tờ và đơn vị ngoài:** chốt danh sách tài liệu bắt buộc, người upload/duyệt, quyền tải và lưu giữ, xử lý thiếu tệp, cách người ngoài hệ thống xác nhận/chấm. Cột đã có không tự cấp quyền ghi hoặc tạo tài khoản doanh nghiệp thay đơn vị.
4. **Native SQL/triển khai:** cần database thử riêng được cho phép ghi, schema được duyệt và cấu hình độc lập; kiểm tra concurrency thật/precision/backup DB+tệp, DataProtection keys, HTTPS/proxy/SMTP và hoạt động worker. Không chạy lệnh thiết lập chỉ vì được ghi trong báo cáo.

### Repository và phương án bàn giao đầy đủ

**Đề xuất, chưa di chuyển/copy/stage:** giữ Git root hiện tại, chuẩn bị cây `tests/`, `docs/`, `database/` và solution tại repo trong một tác vụ bàn giao riêng; mang theo AGENTS nghiệp vụ dùng được khi clone độc lập. Cập nhật ProjectReference, đường content root trong TestApp và launcher Chrome theo cây mới; tham chiếu chéo Stage1/Stage4/Grading phải cùng được bàn giao. Chọn/ghi rõ package Playwright, phiên bản Node/Chrome và lệnh cài cho máy nhận; không chép node_modules hoặc toàn bộ .qa. Sau đóng gói phải restore/build/chạy các console runner và Chrome từ một clone sạch; kiểm tra lại liên kết không ra ngoài repo.

Chỉ bàn giao tài liệu nghiệp vụ/kiểm thử và SQL **schema sạch đã được rà soát** cho môi trường mới; tách archive/reference/proposals, gắn trạng thái không được tự chạy. Không đưa Excel thật, bảng kê tài khoản, mật khẩu/hash, file bàn giao, appsettings chứa bí mật, DataProtection keys, App_Data/CV/báo cáo thật, backup/seed dữ liệu chính hoặc log nhạy cảm lên Git. appsettings.json hiện đã được track; cần rà soát/thay giá trị môi trường bằng cấu hình mẫu trước bàn giao, không chép thêm connection string của máy chủ dự án. README workspace vẫn là tài liệu ngoài Git; hai bản được cập nhật riêng và giữ lịch sử/chỉnh sửa riêng.

### File sửa và chạy lại

- Ứng dụng: [InternshipPlacementService.cs:63](Features/Internship/Services/InternshipPlacementService.cs#L63), [ThesisAssignmentService.cs:58](Features/Thesis/Services/ThesisAssignmentService.cs#L58), [About.cshtml:47](Features/Shared/Views/Home/About.cshtml#L47), [Guide.cshtml:25](Features/Shared/Views/Home/Guide.cshtml#L25). Không đổi schema/entity/DbContext, package, màu template hoặc guard phía server.
- Kiểm tra ngoài Git: Program.cs:1 (tham chiếu lịch sử ngoài gói Git), Navigation/Conditions/ErrorStates/Journeys/browser-checks cùng thư mục; cập nhật assertion Program.cs:82 (tham chiếu lịch sử ngoài gói Git), hủy request khi dừng BrowserHost.cs:24 (tham chiếu lịch sử ngoài gói Git) và fixture ProvisioningInMemoryChecks.cs:126 (tham chiếu lịch sử ngoài gói Git). Helper solution/launcher/source-link audit nằm trong `.qa`, không phải thành phần đã có trong clone Git.
- Hai README sửa độc lập; đã chỉnh href sai có đích xác định, không thay checklist nghiệm thu của chủ dự án. Kết quả runner tổng hợp nằm cục bộ `.qa/usability-artifacts/*.console.log` và `*.browser.log`, chỉ chứa fixture tổng hợp; không đưa log SQL/tài khoản thật vào bàn giao.

Các lệnh sau chạy từ **F:\DO_AN_TOT_NGHIEP**; chỉ dùng các runner RAM đã kiểm tra nguồn, không dùng SQL flags:

```powershell
dotnet restore .qa/usability-regression.slnx --artifacts-path .qa/usability-artifacts --ignore-failed-sources -v minimal
dotnet build .qa/usability-regression.slnx --no-restore --artifacts-path .qa/usability-artifacts -c Debug -v minimal
dotnet .qa/usability-artifacts/bin/Usability.Checks/debug/Usability.Checks.dll
node tests/Usability.Checks/browser-checks.cjs
node .qa/usability-browser-regression.cjs FinalResults.Checks
```

Các runner còn lại chạy DLL tương ứng trong `bin/<TênProject>/debug/`; launcher nhận mười bộ Chrome được liệt kê ở bảng trên. Chờ host dùng output dừng trước khi build lại. **Phần còn chờ:** các quyết định US-02/03/05/06/09/10, đóng gói clone US-08, kiểm chứng SQL/Production US-07 và chủ dự án tự đánh giá/nghiệm thu. Không tuyên bố toàn bộ chức năng đã dùng được chỉ dựa build hoặc tổng assertion.
<!-- usability-audit-20261126:end -->

## Giai đoạn 4 — Tổng hợp, công bố và rà soát kỹ thuật — 26/11/2026

**Trạng thái hiện hành:** đã hoàn thiện luồng tổng hợp → xem trước → công bố → thu hồi → công bố lại → Student xem/tải trong phạm vi kỹ thuật RAM/TestServer/Chrome. Còn chờ luồng đính chính có phê duyệt, kiểm thử ghi/cạnh tranh native SQL Server và chủ dự án nghiệm thu. Các ghi chú “chưa tổng hợp/công bố” trong những lượt trước bên dưới được giữ làm lịch sử, không phải trạng thái hiện tại.

### Chức năng kế thừa và phần vừa sửa

- Kế thừa rubric, chấm thành phần, FinalResultPolicy, controller Admin/Student, Excel, thông báo realtime, nhắc hạn và thống kê đã có ở commit local `2ce59a4`. Git sạch khi tiếp nhận; không pull/ghi đè code từ GitHub.
- Giữ thực tập doanh nghiệp **60% + giảng viên 40%**; khóa luận hướng dẫn **50% + phản biện 50%**. Mỗi người chấm ưu tiên phiếu cá nhân hợp lệ của đúng Student, nếu thiếu thì dùng phiếu nhóm hợp lệ; đủ đúng hai thành phần, không cộng trùng. Điểm thang 10, làm tròn cuối hai chữ số theo AwayFromZero. Tỷ lệ tạm cho đồ án, không phải quy định chính thức nhà trường; vẫn cấu hình qua `FinalResults:{Internship|Thesis}:{FirstWeight|SecondWeight}`. Cấu hình ghi đè thiếu thành phần, sai tỷ lệ hoặc quá lớn bị chặn, không tràn decimal; không có section ghi đè thì dùng tỷ lệ tạm đã chốt.
- **Sửa công bố đè:** đang có công bố thì không cấp token mới hoặc hiển thị nút công bố. Server vẫn chặn kể cả token được ký với phiên bản hiện tại; phải thu hồi rồi mở bản xem trước mới. Token gắn Admin/học phần/đối tượng/phiên bản, hết hạn 30 phút; cùng token đã xử lý không tạo thêm biên nhận/thông báo. Token cũ không khôi phục kết quả đã thu hồi.
- **Sửa kiểm tra biên nhận:** payload `Format=2` gắn Student, đợt, nhóm, đăng ký được duyệt, phân công và phiên bản audit phân công với hai phiếu được chọn. So sánh snapshot với điểm hiện hành và nguồn chấm hiện tại khi Student đọc danh sách/chi tiết/tải. Biên nhận cũ `Format=1`, thiếu/hỏng, sự kiện mới nhất chưa biết hoặc dữ liệu không khớp đều bị chặn; không lùi về biên nhận hợp lệ cũ. Các trường điểm cuối/thành phần/tiêu chí bắt buộc hiện diện trong JSON, không biến trường bị thiếu thành điểm 0; điểm 0 ghi rõ vẫn hợp lệ. Admin vẫn thu hồi được trạng thái cần đối chiếu. Tên sự kiện `Result.Published.v1`/`Result.Withdrawn.v1` được giữ; phiên bản payload được kiểm tra riêng.
- **Sửa thu hồi:** điểm hiện hành về `NULL`, biên nhận thu hồi lưu `Previous`, `PreviousScore`, Student, đợt và lý do trong cùng transaction với thông báo. Phiếu chấm và các lần công bố cũ được giữ nguyên. Mất riêng audit thu hồi không làm biên nhận cũ hiện lại do không còn điểm hiện hành khớp. Thay đổi trên source không tự chạy thu hồi/công bố trên database chính.
- **Sửa sau đổi phân công:** kiểm tra chấm trùng theo đúng người chấm + vai trò/thành phần + đối tượng. Giảng viên mới được phân công có thể tạo phiếu mới; phiếu giảng viên cũ vẫn còn và không được chọn để tổng hợp. Không mở quyền sửa hoặc ghi đè phiếu đã chấm.
- Giữ giao dịch Serializable, khóa chung trên role Admin và khóa phân công/nhóm; đọc lại dữ liệu/quyền sau khóa. Điểm, audit và thông báo commit hoặc rollback cùng nhau. Filter phát SignalR sau commit; lỗi SignalR không đổi điểm/thu hồi và không mất thông báo trong hộp thư.
- Controller tiếp tục kiểm tra cookie/role/CSRF, phạm vi Student từ phiên đăng nhập và NoStore. Excel của Student chỉ có snapshot của chính mình; đã thử các chuỗi bắt đầu bằng `=`, `+`, `-`, `@`, tab và công thức HYPERLINK: giữ văn bản, không tạo formula.

| Module Giai đoạn 4 | Trạng thái hiện tại |
| --- | --- |
| Rubric/chấm điểm thành phần | Đã có, giữ khóa mẫu đã dùng và kiểm tra server |
| Tổng hợp điểm cá nhân | Đã có, đủ hai bên/đúng phân công và tỷ lệ cấu hình |
| Công bố/thu hồi/công bố lại | Đã có, xác nhận riêng, snapshot và lý do/lịch sử |
| Student xem/tải | Chỉ chủ sở hữu và biên nhận hiện hành hợp lệ |
| Realtime | Đã có; lưu thông báo trong transaction, phát tín hiệu sau commit |
| Nhắc hạn | Đã có 7/3/1 ngày, chống trùng/checkpoint; worker mặc định tắt, không bật trên database chính |
| Thống kê/Excel | Đã có lọc đợt/khoa/ngành/doanh nghiệp và bốn Excel Admin; phân trang đăng ký đã bỏ giới hạn 200 |
| Đính chính phiếu được duyệt | Còn thiếu yêu cầu/phê duyệt/mở đúng phiếu/lịch sử phiên bản; đề xuất dưới đây |
| Native SQL Server/Production/nghiệm thu | Mới đối chiếu metadata và dịch truy vấn; chưa kiểm thử ghi/cạnh tranh hay nghiệm thu thay chủ dự án |

### Kết quả build và kiểm tra cuối cùng

Tất cả runner là executable console, chạy từ **workspace root**; không dùng `dotnet test` để suy ra console checks đã chạy. Dữ liệu nghiệp vụ kiểm thử chỉ ở SQLite RAM/TestServer, file tạm của fixture và Chrome.

| Kiểm tra | Passed | Failed | Skipped |
| --- | ---: | ---: | ---: |
| FinalResults.Checks — Debug | 141 | 0 | 0 |
| FinalResults.Checks — Release | 141 | 0 | 0 |
| Stage1.Checks | 241 | 0 | 0 |
| Stage2.Checks | 109 | 0 | 0 |
| ThesisRounds.Checks | 97 | 0 | 0 |
| ThesisTopics.Checks | 129 | 0 | 0 |
| ThesisGroups.Checks | 97 | 0 | 0 |
| ThesisWorkflow.Checks | 169 | 0 | 0 |
| Grading.Checks | 146 | 0 | 0 |
| Reporting.Checks | 205 | 0 | 0 |
| Notifications.Checks | 183 | 0 | 0 |
| Stage4.Checks — tổng hợp, phân trang đăng ký, bộ lọc báo cáo | 85 | 0 | 0 |
| Chrome FinalResults.Checks | 34 | 0 | 0 |
| Chrome Stage1.Checks | 16 | 0 | 0 |
| Chrome Stage2.Checks | 30 | 0 | 0 |
| Chrome ThesisTopics.Checks | 43 | 0 | 0 |
| Chrome ThesisWorkflow.Checks | 33 | 0 | 0 |
| Chrome Grading.Checks | 52 | 0 | 0 |
| Chrome Reporting.Checks | 67 | 0 | 0 |
| Chrome Notifications.Checks | 64 | 0 | 0 |

**1.602 assertion Debug, 141 assertion lặp ở Release và 339 assertion Chrome**, tất cả exit code 0 ở lượt cuối. Các runner có phần giao nhau; số assertion không phải số use case độc lập. Build Debug của solution kiểm tra và Release của ứng dụng/FinalResults.Checks đều thành công, **0 warnings, 0 errors** ở lần cuối. Chrome tổng hợp kiểm tra 320/390/768/1440 px, hai Admin, thiếu phiếu, công bố/thu hồi/lịch sử và quyền tải; hồi quy Chrome Giai đoạn 1–3/chấm điểm/báo cáo/thông báo đều đạt, không có lỗi JavaScript/tài nguyên.

Đã đóng các browser/host do lượt kiểm tra tạo và xác nhận cổng lượt cuối được giải phóng: FinalResults **50380**, Stage1 **64406**, Stage2 **64408**, ThesisTopics **54226**, ThesisWorkflow **56449**, Grading **59076**, Reporting **59075**, Notifications **56166**. Không giữ website kiểm thử chạy hoặc dừng tiến trình có sẵn của chủ dự án.

Bộ mới bao phủ tính 60/40 và 50/50, cá nhân trong cùng nhóm, phiếu nhóm/cá nhân đồng thời, phiếu sai tổng/thiếu/trùng, đổi phân công và giữ phiếu cũ, tài khoản khóa/sai role, stale form/double-submit/hai Admin, token sai người/học phần/hết hạn, rollback lỗi biên nhận/thông báo, thu hồi/công bố lại, biên nhận hỏng/cũ/mất audit thu hồi, Excel literal text, đúng người nhận và lỗi SignalR. Thao tác cố ý làm hỏng/xóa dữ liệu trong kiểm tra chỉ áp dụng fixture RAM để kiểm tra khả năng từ chối; không phải endpoint nghiệp vụ.

Trong chuẩn bị harness có lỗi thiếu assets ở output mới, khóa DLL khi host đang chạy và so sánh chuỗi tên kiểu decimal; đã restore, dừng host và sửa assertion rồi chạy lại. Một lượt Chrome khóa luận đạt 33 assertion nhưng exit 1 do host không thoát trong hạn dọn dẹp; đã truyền RequestAborted qua proxy trong tests/ThesisWorkflow.Checks/BrowserHost.cs, chạy lại đạt 33/0/0 và exit 0, cổng đóng. Bảng trên ghi kết quả cuối, không coi các lỗi chuẩn bị đó là lỗi nghiệp vụ còn mở.

### Đối chiếu SQL Server và giới hạn

Đã chạy **năm SELECT chỉ đọc metadata** trên database chính sau khi được cấp quyền vượt sandbox; không truy vấn hồ sơ, mật khẩu, GPA/tín chỉ hoặc dữ liệu bàn giao.

- `FinalScore`, `FinalIndividualScore`, `TotalScore`, `Score` thực tế đều `decimal(4,2)`; hai điểm cuối cho phép NULL, check ràng buộc 0–10.
- FK phiếu/người chấm/phân công, FK kép điểm–phiếu–template/tiêu chí–template và FK thành viên–nhóm cùng đợt đang bật, tin cậy. Unique điểm/tiêu chí và các unique phiếu theo người chấm/template đang bật; server còn kiểm tra chống cùng người chấm dùng mẫu khác.
- `AuditLogs.EntityId` là varchar(50), ActionType/EntityName varchar(100), DetailDescription là **nvarchar(max)**. Khóa đối tượng và tên sự kiện hiện tại vừa giới hạn; snapshot không bị giới hạn 4.000 ký tự. Cần quản trị dung lượng/lưu giữ vì mỗi lần công bố giữ hai phiếu đầy đủ.
- `AuditLogs` thực tế chỉ có PK LogId, chưa có index hỗ trợ EntityName/EntityId/LogId. **Đề xuất để duyệt riêng:** index `(EntityName, EntityId, LogId DESC)`, cân nhắc include ActionType/CreatedAt/ActorUserId; không include toàn bộ JSON lớn theo mặc định. Chưa tạo index, chưa đo execution plan/độ trễ SQL Server; phân trang SQL và gom truy vấn theo trang/batch đã được kiểm tra.
- Đã dịch truy vấn danh sách Internship/Thesis qua provider SQL Server với lọc, OFFSET/FETCH và các điều kiện phân công; bước này không mở connection hay thực thi ghi.
- **Chưa chứng minh lock/deadlock/rollback/commit đồng thời bằng native SQL Server.** Đề xuất database thử riêng `DO_AN_STAGE4_TEST_20261126`, schema được duyệt và tài khoản riêng; chờ chủ dự án cho phép trước khi tạo, nạp fixture hoặc ghi. Không dùng database chính kể cả dự định rollback.
- Thiết kế hiện tại vẫn phụ thuộc tính toàn vẹn/lưu giữ AuditLogs; không thể chứng minh lịch sử còn đầy đủ sau khi đồng thời sửa điểm và xóa nhiều phiên bản audit. Muốn trạng thái độc lập chính sách dọn audit, đề xuất con trỏ biên nhận công bố hiện hành có FK cùng kiểm soát phiên bản trên hai bảng kết quả; đây là kiến nghị schema riêng, chưa sửa entity/DbContext.

### Đính chính: phần chưa triển khai và phương án tối thiểu

Schema hiện có lưu phiếu/điểm nhưng chưa có bảng yêu cầu đính chính, phê duyệt và phiên bản phiếu. Thu hồi công bố **không tự cấp quyền sửa phiếu**; giữ khóa phiếu đã chấm, không xóa phiếu hoặc ghi đè không có lịch sử.

Đề xuất tối thiểu để chủ dự án duyệt: thêm một bảng `EvaluationCorrectionRequests` gồm FK phiếu/người yêu cầu/người duyệt/người áp dụng, trạng thái Pending/Approved/Rejected/Applied, lý do/thời điểm, hash phiên bản gốc, snapshot đầy đủ trước/sau và rowversion. Mỗi lần đính chính là một bản ghi riêng, bảo toàn bản Applied; khóa phiếu và kiểm tra chỉ một yêu cầu còn mở, đúng người chấm/phân công hiện tại, đúng phiên bản và phê duyệt chỉ dùng một lần. AuditLogs tiếp tục ghi sự kiện trong cùng transaction. Chưa viết/chạy DDL hoặc scaffold/migration.

Luồng sau khi được duyệt schema: người chấm gửi yêu cầu/lý do → Admin kiểm tra → thu hồi **mọi kết quả đang dùng phiếu** (đặc biệt phiếu nhóm) trước khi cho sửa → mở đúng phiếu được duyệt → lưu trước/sau/người sửa/người duyệt/lý do atomically → tính lại riêng từng Student → Admin xem trước và xác nhận công bố lại → thông báo sau commit. Cần chốt thời hạn mở sửa, cách xử lý đổi phân công và các bên được nhận thông báo đính chính; không tự đặt các chính sách này.

### File và cách chạy lại

- Source sửa: `Features/Evaluation/Services/FinalResultService.cs`, `Features/Evaluation/Services/EvaluationService.cs`, `Features/Evaluation/ViewModels/FinalResultViewModels.cs`, `Areas/Admin/Views/FinalResults/{Index,Preview}.cshtml`. FinalResultPolicy và hai controller được rà soát/kiểm tra, không viết lại.
- Bộ mới ngoài Git root: FinalResults.Checks (tham chiếu lịch sử ngoài gói Git), gồm runner, kiểm tra nguồn/biên nhận/giao dịch và Chrome; tái sử dụng fixture/kiểm tra nền từ Stage4.Checks và TestApp của Stage1.Checks.
- Helper cục bộ ngoài Git: `.qa/final-results-regression.slnx`, `.qa/final-results-browser-regression.cjs`, `.qa/final-results-schema-readonly.ps1`; sửa hủy request khi dừng proxy tại `tests/ThesisWorkflow.Checks/BrowserHost.cs`. Hai README được cập nhật riêng, giữ khác biệt đường dẫn và phần chỉnh riêng có sẵn.

```powershell
# Từ F:\DO_AN_TOT_NGHIEP
dotnet restore .qa/final-results-regression.slnx --artifacts-path .qa/final-results-artifacts --ignore-failed-sources -v minimal
dotnet build .qa/final-results-regression.slnx --no-restore --artifacts-path .qa/final-results-artifacts -c Debug -v minimal
dotnet build tests/FinalResults.Checks/FinalResults.Checks.csproj --no-restore --artifacts-path .qa/final-results-artifacts -c Release -v minimal
dotnet .qa/final-results-artifacts/bin/FinalResults.Checks/debug/FinalResults.Checks.dll
dotnet .qa/final-results-artifacts/bin/FinalResults.Checks/release/FinalResults.Checks.dll
node tests/FinalResults.Checks/browser-checks.cjs
node .qa/final-results-browser-regression.cjs Stage1.Checks
```

Các runner hồi quy khác chạy DLL tại cùng `bin/<TênProject>/debug/<TênProject>.dll`; launcher Chrome nhận Stage1.Checks, Stage2.Checks, ThesisTopics.Checks, ThesisWorkflow.Checks, Grading.Checks, Reporting.Checks hoặc Notifications.Checks, chỉ đổi đường dẫn DLL của host RAM, giữ nguyên script gốc. Build xong và dừng host dùng cùng output trước khi build lại.

**Bảo toàn:** không ghi nghiệp vụ/seed/migration/DDL, không gửi thông báo hay công bố thật trên database chính; không thay dữ liệu 318 sinh viên K63, mật khẩu, GPA hoặc tín chỉ. Không thay dependency, entity/DbContext hoặc lịch sử Git; không stage/commit/push. Không tự nghiệm thu thay chủ dự án.

## Tiếp tục hoàn thiện thông báo bốn vai trò — 26/11/2026

**Kế thừa hệ thống đã có; bổ sung phần còn thiếu và kiểm tra lại trên dữ liệu tổng hợp trong SQLite RAM/TestServer. Chưa nghiệm thu thay chủ dự án, chưa xác minh native SQL Server.** Mục này là trạng thái hiện hành của thông báo; các ghi chú ngày trước giữ nguyên làm lịch sử.

### Phần kế thừa và thay đổi mới

- Kế thừa `NotificationHub`, `NotificationEvents`, resolver, writer, dispatcher/filter sau commit, ledger trong `AuditLogs`, broadcast Admin, worker nhắc hạn, hộp thư/chuông/dropdown/toast và các điểm tích hợp nghiệp vụ. Git local sạch khi tiếp nhận; không tải hay ghi đè source từ GitHub.
- Bổ sung thông báo khi đại diện lưu/thay đổi nguyện vọng cho đúng thành viên Active của nhóm. Lưu lại cùng thứ tự không tạo thêm thông báo; form cũ vẫn bị từ chối tại server.
- Bổ sung thông báo tình trạng phiếu đánh giá mới cho Admin tại `/Admin/Evaluations`; nội dung không có điểm/nhận xét. Sửa trường hợp bật rubric qua biểu mẫu sửa: nay phát cùng sự kiện như nút bật riêng, chỉ tới người đang có phân công còn thiếu phiếu.
- Hub dùng chung kiểm tra thu hồi phiên với cookie: tài khoản hoạt động, hồ sơ/quyền hiện tại, phiên bản mật khẩu và audit khóa/đổi tài khoản. `CheckSession` hủy kết nối đã cũ; endpoint giữ `CloseOnAuthenticationExpiration=true`. Client ngừng thử kết nối lại và xóa danh sách thông báo đang hiển thị khi API trả phiên không hợp lệ.
- Truy vấn xác nhận thông báo đã commit nay chia tối đa 500 ID/lần; tín hiệu SignalR cũng chia tối đa 500 người/lần. Bổ sung kiểm tra nội dung nhạy cảm dạng nhãn ở cả tiêu đề và thân broadcast. Nội dung nhập tay vẫn cần Admin đối chiếu trước khi gửi; bộ lọc mẫu chữ không thể xác nhận mọi dữ liệu cá nhân.
- Không sửa thuật toán ghép, quyền nộp báo cáo chung của đại diện, công thức chấm điểm, entity/DbContext, package hoặc schema.

### Ma trận sự kiện đã đối chiếu Giai đoạn 1–4

Đường dẫn dưới đây viết gọn bằng `{id}`/`{round}`; ID thực lấy từ nghiệp vụ phía server. Các service gọi writer/event bên trong transaction hiện có. Đích đọc tiếp tục kiểm tra quyền từng bản ghi. `N` = `Notifications.Checks`; `R` = `Reporting.Checks`; `S2` = `Stage2.Checks`; `TW` = `ThesisWorkflow.Checks`; `G` = `Grading.Checks`. “Có” là đã có code và chạy luồng kiểm tra trong lượt này; không phải nghiệm thu SQL Server.

| Sự kiện | Service | Người nhận | Điều kiện gửi | Đường dẫn | Trạng thái | Kiểm tra tương ứng |
| --- | --- | --- | --- | --- | --- | --- |
| Employer đăng ký | RegistrationService | Admin hoạt động | Lưu hồ sơ Pending thành công | /Admin/Registrations/Review/{id} | Có | N.Business |
| Duyệt/từ chối Employer | RegistrationService | Chính Employer | Quyết định hợp lệ, chưa xử lý | /Account/Profile | Có; từ chối vẫn chặn đăng nhập | N.MoreEvents, R.Events |
| Mở đợt thực tập | InternshipRoundService | Student đủ điều kiện cùng khoa; Lecturer cùng khoa; Employer được duyệt | Chuyển Draft → Open; Student trong thời gian đăng ký | /Student/Internships?roundId={round}; /Lecturer/Internships; /Employer/Internships | Có | N.MoreEvents, S2 |
| Tin tuyển gửi/gửi lại chờ duyệt | InternshipRecruitmentService | Admin và chủ tin | Tin đã lưu Pending | /Admin/InternshipRounds/Position/{id}; /Employer/Internships/Position/{id} | Có | N.Business, Chrome, S2 |
| Tin tuyển duyệt/từ chối/đóng | InternshipRecruitmentService | Chủ tin còn quyền Employer | Chuyển trạng thái hợp lệ | /Employer/Internships/Position/{id} | Có | N.Business, S2 |
| Tin tuyển mới phù hợp | InternshipRecruitmentService | Student hoạt động, đủ GPA/tín chỉ, cùng khoa, chưa có placement/chưa ứng tuyển tin | Approved, đợt mở đúng lịch, tin còn hạn/chỉ tiêu | /Student/Internships/Position/{id} | Có | N.Business, Chrome |
| Student ứng tuyển | InternshipRecruitmentService | Employer sở hữu tin | Lưu hồ sơ/CV thành công | /Employer/Internships/Applications | Có | N.Business, S2 |
| Tiếp nhận/từ chối ứng tuyển | InternshipRecruitmentService | Chính Student; Employer có xác nhận tiếp nhận | Quyết định hợp lệ, không phát lại form cũ | /Student/Internships/Applications; /Employer/Internships/Placements | Có | N.Business, R.Events, S2 |
| Phân công/thay hướng dẫn thực tập | InternshipPlacementService | Student, doanh nghiệp, giảng viên mới; người cũ nhận liên kết danh sách | Giảng viên thực sự thay đổi | /{role}/Internships/Placement/{id}; /Lecturer/Internships | Có | N.Business, S2 |
| Nộp nhật ký | InternshipPlacementService | Employer/giảng viên hiện được phân công | Nhật ký tuần hợp lệ lưu thành công | /{role}/Internships/Placement/{id} | Có | N.Business, S2 |
| Phản hồi/xác nhận nhật ký | InternshipPlacementService | Chính Student | Nội dung/trạng thái thực sự thay đổi | /Student/Internships/Placement/{id} | Có | S2 |
| Nộp/nộp lại báo cáo thực tập | InternshipPlacementService | Employer/giảng viên hiện được phân công | Lưu phiên bản mới thành công | /{role}/Internships/Placement/{id} | Có | N.Business, S2 |
| Phản hồi/yêu cầu sửa báo cáo thực tập | InternshipPlacementService | Chính Student | Phản hồi đúng phiên bản thuộc quyền | /Student/Internships/Placement/{id} | Có | N.Business, S2 |
| Mở đợt khóa luận và danh sách đề tài đã duyệt | ThesisRoundService | Student/Lecturer hoạt động cùng khoa | Draft → Open trong lịch được phép | /Student/ThesisGroups?roundId={round}; /Lecturer/ThesisTopics | Có | N.MoreEvents, ThesisRounds.Checks |
| Đề xuất/gửi lại đề tài | ThesisTopicService | Admin hoạt động | Đề xuất Pending trước hạn | /Admin/ThesisTopics/Details/{id} | Có | N.MoreEvents, ThesisTopics.Checks |
| Duyệt/từ chối đề tài | ThesisTopicService | Giảng viên tác giả | Quyết định Pending hợp lệ trước RegistrationStart | /Lecturer/ThesisTopics/Details/{id} | Có | N.MoreEvents, R.Events |
| Quảng bá từng đề tài ngay lúc duyệt | ThesisTopicService | Student | Nghiệp vụ hiện chỉ duyệt trước lúc mở đăng ký | Gộp vào thông báo mở đợt nêu trên | Không tạo sự kiện riêng trước thời gian đăng ký | N.MoreEvents; đối chiếu ReviewOpen |
| Lời mời nhóm | ThesisGroupService | Student được mời | Lời mời hợp lệ | /Student/ThesisGroups?roundId={round} | Có | N.MoreEvents, R.Events |
| Chấp nhận/từ chối lời mời | ThesisGroupService | Đại diện hiện tại | Phản hồi lời mời còn hiệu lực | /Student/ThesisGroups/Details/{id} | Có | N.MoreEvents, R.Events |
| Lưu/thay đổi nguyện vọng | ThesisRegistrationService | Thành viên Active đúng nhóm | Thứ tự đề tài thay đổi, đại diện gửi hợp lệ | /Student/Thesis/Preferences/{id} | Có; bổ sung lượt này | N.MoreEvents, TW |
| Ghép/chốt thủ công hoặc tự động | ThesisAssignmentService / ThesisMatchingService | Thành viên nhóm được ghép; giảng viên mới | Chốt mới, không ghi đè kết quả cũ | /Student/Thesis/Preferences/{id}; /Lecturer/Thesis hoặc /Lecturer/Thesis/Reports/{id} | Có | N.Business, R.Events, TW |
| Phân công/thay hướng dẫn/phản biện | ThesisAssignmentService | Giảng viên hiện tại, thành viên nhóm; người cũ nhận danh sách | Thay đổi phân công hợp lệ | /Lecturer/Thesis/Reports/{id}; /Student/Thesis/Reports/{id}; /Lecturer/Thesis | Có | N.Business, N.MoreEvents, TW |
| Tạo mốc/thay tên, thứ tự hoặc hạn mốc | ThesisMilestoneService | Thành viên nhóm đã chốt và giảng viên được phân công | Mốc mới/thay đổi có ý nghĩa; không thông báo khi chỉ sửa mô tả | /Student/Thesis/Reports/{id}; /Lecturer/Thesis?roundId={round} | Có | N.Business (gia hạn), N.MoreEvents (tạo mốc), TW (CRUD) |
| Nộp/nộp lại báo cáo khóa luận | ThesisReportService | Hướng dẫn/phản biện hiện tại đúng khoa | Đại diện lưu phiên bản mới hợp lệ | /Lecturer/Thesis/Reports/{id} | Có | N.Business, TW |
| Nhận xét/yêu cầu sửa/duyệt báo cáo | ThesisReportService | Thành viên Active đúng nhóm | Giảng viên phản hồi phiên bản hiện hành | /Student/Thesis/Reports/{id} | Có | N.Business, R.Events, TW |
| Rubric mới được bật / có đánh giá cần làm | RubricService | Employer/Lecturer có phân công còn thiếu phiếu cùng loại | Mẫu active hợp lệ; không gửi cho Student hoặc người đã chấm đủ | /Employer/Evaluations; /Lecturer/Evaluations | Có | N.MoreEvents, G |
| Phiếu đánh giá đã lưu | EvaluationService | Admin hoạt động | Phiếu mới và audit lưu cùng transaction | /Admin/Evaluations | Có; bổ sung lượt này | N.MoreEvents, G |
| Công bố điểm cho Student | Chưa có cơ chế công bố được duyệt | Không gửi | Không suy diễn phiếu đã tồn tại thành đã công bố | Không mở đường dẫn điểm cho Student | Chưa triển khai theo quy tắc đã chốt | N, R, G, Chrome |

### Nhắc hạn tự động và cấu hình

Kế thừa `DeadlineReminderService`/`DeadlineReminderWorker`; mặc định thiếu cấu hình hoặc `false` thì worker thoát, không ghi dữ liệu. **Không bật trên database chính trong lượt này.** Cấu hình tương ứng trong JSON:

```json
"Notifications": {
  "Reminders": {
    "Enabled": false
  }
}
```

Khóa môi trường tương ứng là `Notifications__Reminders__Enabled`; đổi sang `true` trong môi trường được phép rồi khởi động lại host mới bật worker. Không cần schema/migration. Worker dùng scope riêng, quét lần đầu rồi mỗi 15 phút; hủy timer theo vòng đời host.

| Nhắc hạn | Thời điểm / người nhận | Bỏ qua khi | Đường dẫn |
| --- | --- | --- | --- |
| Đăng ký thực tập | Trước hạn thật 7/3/1 ngày → Student đủ điều kiện cùng khoa; Admin theo dõi đợt | Đã có placement/đơn Pending, Interview, Offered, Confirmed; đợt ngoài lịch | /Student/Internships?roundId={round}; /Admin/InternshipRounds |
| Ứng tuyển tin tuyển | Trước Deadline thật 7/3/1 ngày → Student đủ điều kiện chưa ứng tuyển | Tin/đợt đóng, hết chỉ tiêu, Employer chưa được duyệt/không hoạt động | /Student/Internships/Position/{id} |
| Nguyện vọng khóa luận | Trước RegistrationEnd thật 7/3/1 ngày → đại diện đủ điều kiện; Admin theo dõi đợt | Nhóm đã có nguyện vọng Pending/Approved, đã chốt/phân công, tài khoản/khoa/điều kiện không phù hợp | /Student/Thesis/Preferences/{id}; /Admin/ThesisWorkflow |
| Báo cáo khóa luận | Trước DueDate thật 7/3/1 ngày → đại diện cần nộp/sửa và giảng viên hiện tại | Bản mới nhất Approved; Student đã nộp và đang chờ phản hồi thì không nhắc nộp tiếp | /Student/Thesis/Reports/{id}; /Lecturer/Thesis/Reports/{id} |
| Nhóm chưa ghép/phân công | Khi vừa qua hạn đăng ký → Admin | Không còn nhóm đã đăng ký cần xử lý; không ép nhóm Forming chưa có nguyện vọng vào ghép | /Admin/ThesisWorkflow |
| Tiến độ quá hạn | Khi vừa qua hạn mốc còn nhóm chưa nộp/nộp trễ → Admin | Đợt không thực hiện/bảo vệ hoặc không còn việc cần theo dõi | /Admin/ThesisWorkflow/Progress/{round} |
| Hạn nhật ký/báo cáo thực tập | Không tạo nhắc hạn | Schema/nghiệp vụ hiện chưa có hạn riêng cho Outline/Midterm/Final hoặc tuần nhật ký | Chờ nghiệp vụ hạn thật nếu có yêu cầu mới |

Lần quét đầu chỉ lưu checkpoint, không gửi thông báo lịch sử. Nếu ngắt quá 30 phút, chỉ xét cửa sổ 15 phút gần nhất; các mốc cũ bị bỏ qua có chủ ý để tránh gửi dồn. Checkpoint, receipt từng loại/đối tượng/hạn UTC/7–3–1/người nhận và thông báo lưu cùng transaction Serializable, dùng khóa chung hiện có trên role Admin. Receipt tồn tại trong `AuditLogs` giúp kiểm tra gửi lại qua scope mới; không xóa receipt còn hiệu lực. Mỗi lần quét truy vấn lại hạn/trạng thái/người nhận hiện tại; không dùng danh sách hạn cũ đã cache. Lưu UTC, hộp thư và dropdown hiển thị giờ Việt Nam UTC+7.

### File thay đổi và kiểm tra thực tế

Ứng dụng: `Features/Notifications/Hubs/NotificationHub.cs`, `Security/AccountCookieEvents.cs`, `Features/Notifications/Services/NotificationRealtimeDispatcher.cs`, `Services/{NotificationBroadcast,Rubric,Evaluation,ThesisRegistration}Service.cs`, `wwwroot/js/notifications.js`, `Properties/AssemblyInfo.cs` (cho bộ kiểm tra truy cập writer nội bộ; không thêm endpoint). Giữ nguyên các thành phần nhắc hạn/ledger đã có.

Bộ kiểm tra **ngoài Git root**, tại workspace `tests/Notifications.Checks`: sửa `Program.cs`, `browser-checks.cjs`; bổ sung `MoreEvents.cs`, `Reliability.cs`, `ReminderFailures.cs`, kế thừa `Business.cs`, `Reminders.cs`, project và fixtures. `tests/Stage1.Checks/TestApp.cs` đặt worker mặc định false để fixture không bị ảnh hưởng bởi cấu hình máy. Các file ngoài Git root không tự nằm trong commit ứng dụng. Áp dụng skill `aspnet-core`, `run-tests` và overlay console runner của dự án.

| Kiểm tra chạy lại trong lượt này | Passed | Failed | Skipped |
| --- | ---: | ---: | ---: |
| Notifications.Checks — RAM/HTTP/WebSocket/TimeProvider | 183 | 0 | 0 |
| Stage1.Checks | 241 | 0 | 0 |
| Stage2.Checks | 109 | 0 | 0 |
| ThesisWorkflow.Checks | 169 | 0 | 0 |
| ThesisGroups.Checks | 97 | 0 | 0 |
| ThesisTopics.Checks | 129 | 0 | 0 |
| ThesisRounds.Checks | 97 | 0 | 0 |
| Grading.Checks | 146 | 0 | 0 |
| Reporting.Checks | 205 | 0 | 0 |
| Chrome Notifications.Checks | 64 | 0 | 0 |

Tổng **1.376 assertion RAM/HTTP/WebSocket + 64 assertion Chrome**, exit 0. Đây là số assertion của runner console. Debug và Release build thành công, **0 warnings / 0 errors**; `git diff --check` và `node --check` đạt.

- Realtime: Chrome thật với hai tiến trình trình duyệt, cùng tài khoản ở hai browser và nhiều tab; badge/dropdown/toast, read/unread/read-all đồng bộ, nhận đúng khoa, offline rồi reconnect lấy lại từ database, reload không nhân đôi. HTTP bridge Chrome dùng SignalR Long Polling; WebSocket được kiểm tra riêng bằng giao thức SignalR thật trên TestServer, gồm handshake và hủy kết nối khi tài khoản bị khóa.
- Transaction: trước commit không có signal; rollback không có thông báo/signal; lỗi transport vẫn đọc lại được hộp thư. Broadcast kiểm tra mọi vai trò/All, nhiều role không trùng, preview không ghi, double-send, danh sách người nhận thay đổi, lịch sử, URL/CSRF/XSS; **2.207 Student/5 lô**, cố tình lỗi giữa batch rồi kiểm tra rollback toàn bộ và retry.
- Nhắc hạn: TimeProvider giả lập 7/3/1 ngày; quét lặp, scope mới, hai yêu cầu cùng lúc, đổi hạn không nhắc theo hạn cũ, nhóm đã nộp/được duyệt, đã ứng tuyển/có placement, khác khoa, doanh nghiệp không hợp lệ, rollback cả cursor/receipt/thông báo, gián đoạn dài, clock lùi và worker true/false.
- Bảo mật: cookie/CSRF/IDOR hiện có; WebSocket/cookie bị thu hồi khi khóa tài khoản, audit khóa rồi mở lại, đổi phiên bản mật khẩu; cookie hết hạn không đọc Summary hoặc negotiate lại. Không gửi nội dung riêng qua SignalR; payload chỉ là tín hiệu yêu cầu tải lại Summary theo cookie.
- Chrome đủ bốn vai trò, responsive **320/390/768/1440 px**, không lỗi JavaScript hoặc tài nguyên. Không lưu ảnh/báo cáo riêng, không thay chủ dự án nghiệm thu trực quan. Host Chrome đã dừng, cổng **56986** được kiểm tra giải phóng; các runner còn lại dùng TestServer/RAM, không mở website TCP.
- Lượt đầu có phép kiểm tra Chrome đọc danh sách trước khi lần tải bất đồng bộ kết thúc; đã sửa chờ điều kiện thực. Hai assertion bổ sung ban đầu đếm cả phân công/loại nhắc khác; đã thu hẹp đúng fixture/phạm vi rồi chạy lại toàn bộ N. Một lượt build gặp DLL của chính runner đang chạy; đã kết thúc runner và build lại tuần tự. Project ThesisRounds thiếu assets trong output riêng; restore từ cache có sẵn, không đổi dependency.

Lệnh từ workspace root `F:\DO_AN_TOT_NGHIEP` (các console checks cần build trước khi chạy DLL):

```powershell
dotnet build tests/Notifications.Checks/Notifications.Checks.csproj --no-restore --nologo -v:minimal -p:ArtifactsPath=F:\DO_AN_TOT_NGHIEP\.qa\grading-artifacts -p:UseSharedCompilation=false
dotnet .qa/grading-artifacts/bin/Notifications.Checks/debug/Notifications.Checks.dll
node tests/Notifications.Checks/browser-checks.cjs
dotnet build DO_AN_TOT_NGHIEP.slnx -c Release --no-restore --nologo -v:minimal -p:ArtifactsPath=F:\DO_AN_TOT_NGHIEP\.qa\grading-artifacts -p:UseSharedCompilation=false
```

Các project hồi quy đã được build riêng cùng ArtifactsPath trước khi chạy DLL. Không dùng `dotnet test`. Restore bổ sung chỉ cho ThesisRounds dùng `--packages .qa/stage3-20261122/packages --configfile .qa/stage3-20261122/NuGet.offline.config -p:NuGetAudit=false` và scratch riêng `.qa/notifications-nuget-scratch`.

### Giới hạn và phần chờ chủ dự án

- **Chưa kiểm tra native SQL Server**, giới hạn tham số thực tế, tải lớn, deadlock và hai tiến trình hệ điều hành dùng chung database sau restart. Kiểm tra đồng thời/scope mới trong SQLite không chứng minh các hành vi đó. Đề xuất bước duyệt riêng: database thử `DO_AN_NOTIFICATIONS_TEST_*`, schema hiện hành và dữ liệu tổng hợp, hai worker/hai host; chưa tạo database/schema hoặc chạy thử SQL.
- SignalR hiện phục vụ kết nối trong một host, chưa cấu hình backplane/outbox cho nhiều máy chủ. Tín hiệu mất khi host dừng hoặc lỗi truyền được bù bằng Summary khi reconnect và khi trang hoạt động (đồng bộ khoảng 60 giây). Chưa xác minh việc tự đóng WebSocket đúng thời điểm cookie hết hạn bằng timer thực; đã kiểm tra cookie hết hạn tại HTTP và bật cấu hình đóng khi hết hạn.
- Thông báo đề tài cho Student đi cùng mở đợt vì xét duyệt chỉ diễn ra trước RegistrationStart; không tạo luồng quảng bá Draft hoặc quyền xem đề tài riêng mới. Chưa có hạn thực tập riêng và chưa có cơ chế công bố điểm hợp lệ nên không triển khai nhắc hạn giả/công bố điểm.
- Chờ chủ dự án nghiệm thu giao diện/nội dung, cho phép môi trường SQL thử nếu muốn xác minh native, và quyết định bật worker khi triển khai. **Không cần thay đổi cấu trúc database cho phần đã làm.**
- Không kết nối/ghi thử database chính, không broadcast thật, không sửa dữ liệu K63/mật khẩu/GPA/tín chỉ, không migration/seed/DDL. Không dừng website có sẵn của chủ dự án; không stage/commit/push. Hai README được bổ sung độc lập, giữ phần cũ của từng bản.

## Giai đoạn 4 — Thông báo, thống kê và xuất Excel — 25/11/2026

**Đã hoàn thiện phần thông báo và báo cáo trong phạm vi yêu cầu; giữ nguyên module chấm điểm thành phần. Chưa triển khai tổng hợp/công bố điểm và chưa thay chủ dự án nghiệm thu.** Mục này cập nhật trạng thái mới nhất; các ghi chú cũ bên dưới giữ lại lịch sử.

### Chức năng đã lập trình và kiểm tra

- [x] `/Notifications` cho tài khoản đăng nhập: chỉ đọc thông báo của chính mình, số chưa đọc trên chuông dashboard, lọc chưa đọc, đánh dấu từng thông báo bằng POST có CSRF, phân trang 20 dòng, thứ tự CreatedAt/NotificationId giảm dần. Không nhận danh tính người nhận từ form/URL; nội dung được Razor mã hóa.
- [x] Tích hợp vào transaction nghiệp vụ hiện có: duyệt/từ chối doanh nghiệp; tiếp nhận/từ chối ứng tuyển; lời mời nhóm và phản hồi lời mời; duyệt/từ chối đề tài; ghép đề tài thủ công/tự động; phản hồi báo cáo khóa luận/thực tập. Dùng bảng `Notifications`, không thêm bảng/cột. Kiểm tra trạng thái/phiên bản và khóa hiện có ngăn yêu cầu cũ tạo thêm thông báo; lỗi lưu rollback cùng nghiệp vụ.
- [x] Liên kết chỉ cho phép các đích đọc đã biết, phù hợp vai trò. Lời mời dẫn tới `/Student/ThesisGroups?roundId=...` để sinh viên chưa là thành viên hoạt động vẫn mở được danh sách lời mời; các trang nghiệp vụ tiếp tục kiểm tra quyền từng bản ghi. URL ngoài hệ thống, URL lạ hoặc sai vai trò không được render.
- [x] `/Admin/Reports`: tổng sinh viên/giảng viên theo khoa; doanh nghiệp toàn hệ thống và số Pending/Approved; số đợt, tin tuyển, đơn ứng tuyển, phân công; đề tài Approved/Pending; nhóm đã/chưa ghép; tiến độ đúng hạn/trễ/chưa nộp; phiếu thành phần đã/chưa chấm theo phân công hiện tại. Phiếu cá nhân khóa luận đã ghi nhận được đếm riêng, không tự đặt nghĩa vụ phải có phiếu cá nhân.
- [x] Lọc khoa, đợt thực tập, đợt khóa luận; chọn loại báo cáo/trạng thái danh sách, học phần cho phiếu đánh giá. Hai đợt lọc độc lập từng học phần. Thẻ tổng hợp áp dụng khoa/hai đợt; trạng thái/loại báo cáo/học phần chỉ áp dụng danh sách và Excel, có giải thích trên màn hình. Doanh nghiệp không có quan hệ khoa/đợt nên đếm toàn hệ thống.
- [x] Tiến độ khóa luận tính một dòng/nhóm đã ghép/mốc, dùng phiên bản nộp mới nhất, đúng hạn khi SubmittedAt ≤ DueDate; tách chưa nộp còn hạn/quá hạn, không đếm từng thành viên như một bài nhóm. Phạm vi này dùng `ThesisMilestones` hiện có; không tự đặt thêm mốc/hạn cho Outline/Midterm/Final thực tập.
- [x] Bốn Excel dành riêng Admin: phân công thực tập; nhóm/đề tài; tình trạng tiến độ khóa luận; kết quả chấm điểm thành phần. Màn hình và Excel dùng chung query/bộ lọc/thứ tự. Xuất toàn bộ dòng phù hợp thay vì chỉ trang hiện tại; quá 100.000 dòng trả lỗi yêu cầu thu hẹp bộ lọc, không cắt file âm thầm.
- [x] Excel dùng ClosedXML đã có; tên/nội dung bắt đầu bằng ký tự công thức được ghi như văn bản, không tạo formula. Không xuất mật khẩu, token, email riêng, nội dung nhận xét, khóa/đường dẫn tệp CV/báo cáo. File và HTTP đều không cache.
- [x] Giao diện theo Gentelella/navy–mint, nhãn và focus rõ ràng, thẻ thích ứng màn hình; bảng rộng cuộn trong vùng riêng. Menu/chuông dùng được với bốn vai trò. Không thay font, vendor, dependency hoặc thiết kế chung.
- [ ] Chủ dự án nghiệm thu; xác nhận dữ liệu chính thức và kiểm chứng trên SQL Server thật.
- [ ] Công thức điểm cuối, chính sách công bố và đính chính: chỉ mới đề xuất dưới đây.

**Phạm vi dữ liệu:** dashboard và sheet `Pham vi` luôn ghi rõ dữ liệu hiện có có thể gồm bản ghi kiểm thử, chưa được xác nhận là số liệu chính thức của nhà trường. Không tự phân loại/xóa bản ghi theo chuỗi TEST hoặc tạo số liệu giả. Bộ kiểm tra dùng dữ liệu tổng hợp trong SQLite RAM riêng, không lấy số đếm RAM làm số liệu nhà trường.

**Tài khoản doanh nghiệp bị từ chối:** thông báo được lưu cho đúng người nhận, tài khoản vẫn không được đăng nhập theo quy tắc hiện hành. Không tự kích hoạt tài khoản để đọc thông báo, không gửi email/SMTP. Không phát thông báo công bố điểm, không đổi cơ chế Student xem điểm.

### File liên quan

Đường dẫn ứng dụng tính từ Git root `source/DoAnTotNghiep`. Phần thông báo/reporting đã có một số file dang dở khi bắt đầu; lượt này hoàn thiện và kiểm tra chúng, giữ các thay đổi trang công khai và chấm điểm chưa commit.

| Nhóm | File |
| --- | --- |
| Thông báo | `Services/Notification{Service,Writer}.cs`, `Features/Notifications/Controllers/NotificationsController.cs`, `Features/Notifications/ViewModels/NotificationViewModels.cs`, `Features/Notifications/ViewComponents/NotificationBadgeViewComponent.cs`, `Features/Notifications/Views/Notifications/Index.cshtml`, `Views/Shared/Components/NotificationBadge/Default.cshtml` |
| Điểm tích hợp nghiệp vụ | `Services/{Registration,InternshipRecruitment,InternshipPlacement,ThesisGroup,ThesisTopic,ThesisAssignment,ThesisMatching,ThesisReport}Service.cs` |
| Thống kê/Excel | `Areas/Admin/Services/AdminReportingService.cs`, `Areas/Admin/ViewModels/ReportingViewModels.cs`, `Areas/Admin/Controllers/ReportsController.cs`, `Areas/Admin/Views/Reports/Index.cshtml` |
| Tích hợp/giao diện | `Program.cs`, `Views/Shared/_Dashboard{Layout,Header,Sidebar}.cshtml`, `Areas/Admin/Views/Dashboard/Index.cshtml`, `wwwroot/css/reporting.css`, `wwwroot/js/reporting.js` |
| Kiểm tra mới, ngoài Git root | `tests/Reporting.Checks/{Reporting.Checks.csproj,Program.cs,Fixtures.cs,Events.cs,BrowserHost.cs,browser-checks.cjs}` tại workspace |
| Tài liệu | Cập nhật riêng README workspace và README Git root; giữ nguyên nội dung riêng có sẵn của mỗi bản |

Skills áp dụng: `aspnet-core` (MVC), `optimizing-ef-core-queries`, `run-tests` và overlay của project, `ui-ux-pro-max` (responsive, bảng, trạng thái rỗng, accessibility). Truy vấn đọc dùng projection/AsNoTracking, lọc/đếm/phân trang tại SQL, không truy vấn từng dòng. Chưa đo query plan/hiệu năng SQL Server.

### Kết quả kiểm tra thực tế trong lượt này

| Kiểm tra | Passed | Failed | Skipped |
| --- | ---: | ---: | ---: |
| Reporting.Checks — SQLite RAM/TestServer | 205 | 0 | 0 |
| Grading.Checks — hồi quy chấm điểm | 146 | 0 | 0 |
| Stage1.Checks — tài khoản/quyền/duyệt | 241 | 0 | 0 |
| Stage2.Checks — thực tập | 109 | 0 | 0 |
| ThesisWorkflow.Checks — ghép thủ công/tự động/báo cáo | 169 | 0 | 0 |
| ThesisGroups.Checks — nhóm/lời mời | 97 | 0 | 0 |
| ThesisTopics.Checks — đề xuất/xét duyệt | 129 | 0 | 0 |
| Chrome Reporting.Checks | 67 | 0 | 0 |
| Chrome Grading.Checks — hồi quy giao diện | 52 | 0 | 0 |

Tổng **1.096 kiểm tra RAM/HTTP + 119 kiểm tra Chrome**, đều Failed 0/Skipped 0, exit 0. Đây là số assertion của các runner console, không phải số quy trình độc lập. Debug và Release đều **build thành công, 0 warnings, 0 errors**.

- Bộ mới kiểm tra cookie/quyền Admin/CSRF/IDOR, chống URL không an toàn/XSS, phân trang, bộ lọc không hợp lệ và khác khoa, dữ liệu rỗng, so sánh từng dòng Excel với toàn bộ các trang cùng bộ lọc, văn bản giống công thức Excel, mốc đúng hạn chính xác và phiên bản nộp lại.
- Kiểm tra các sự kiện, yêu cầu gửi lại, rollback cả lời mời/thông báo khi trigger RAM cố tình từ chối lưu, cùng việc giữ nguyên tài khoản/điểm/audit khi chỉ xem/xuất. Hồi quy hiện có tiếp tục kiểm tra đồng thời duyệt tài khoản, chấm điểm và ghép/nộp báo cáo.
- Chrome kiểm tra thao tác đánh dấu đọc, chuông chưa đọc, lọc/phân trang, tải đủ bốn Excel, quyền bốn vai trò, dữ liệu rỗng, không lộ điểm cho Student; responsive **1440/768/390/320 px**, không lỗi JavaScript/tài nguyên. Chưa nghiệm thu trực quan thủ công thay chủ dự án.
- `git diff --check` và `node --check` cho JavaScript mới đều đạt. Bộ kiểm tra đã đóng browser/host do mình tạo; cổng reporting **62557** và grading **59171** đã được xác nhận giải phóng. Website có sẵn của chủ dự án (PID **26716**) được giữ nguyên; cần chủ dự án khởi động lại để nạp code mới.
- Không kết nối/ghi thử SQL Server chính, không sửa K63, không chạy SQL ALTER/migration/seed, không stage/commit/push. Chưa xác minh schema thực tế, query plan hoặc khóa cạnh tranh native SQL Server; SQLite không thay thế các kiểm tra đó.

Lệnh từ **workspace root** `F:\DO_AN_TOT_NGHIEP`:

```powershell
$env:NUGET_SCRATCH = 'F:\DO_AN_TOT_NGHIEP\.qa\reporting-nuget-scratch'
dotnet restore tests/Reporting.Checks/Reporting.Checks.csproj -p:ArtifactsPath=F:\DO_AN_TOT_NGHIEP\.qa\grading-artifacts --packages .qa/stage3-20261122/packages --configfile .qa/stage3-20261122/NuGet.offline.config -p:NuGetAudit=false --nologo
dotnet build DO_AN_TOT_NGHIEP.slnx --no-restore --nologo -v:minimal -p:ArtifactsPath=F:\DO_AN_TOT_NGHIEP\.qa\grading-artifacts -p:UseSharedCompilation=false
dotnet build DO_AN_TOT_NGHIEP.slnx -c Release --no-restore --nologo -v:minimal -p:ArtifactsPath=F:\DO_AN_TOT_NGHIEP\.qa\grading-artifacts -p:UseSharedCompilation=false
dotnet run --project tests/Reporting.Checks/Reporting.Checks.csproj --no-restore -p:ArtifactsPath=F:\DO_AN_TOT_NGHIEP\.qa\grading-artifacts -p:UseSharedCompilation=false
node tests/Reporting.Checks/browser-checks.cjs
node tests/Grading.Checks/browser-checks.cjs
```

Các project hồi quy đã được build `--no-restore` với cùng ArtifactsPath/UseSharedCompilation=false, rồi chạy DLL tương ứng tại `.qa/grading-artifacts/bin/<TênProject>/debug/<TênProject>.dll`. Hai project ThesisGroups/ThesisTopics được restore từ cùng cache offline trước khi build. Không dùng `dotnet test` cho các runner console. Tách output để không khóa/chạy lại website của chủ dự án.

### Đề xuất công bố điểm — chỉ để chủ dự án phê duyệt

1. **Công thức cuối:** giữ điểm thành phần thang 10 theo rubric đã có. Đề xuất điểm cuối = làm tròn cuối cùng của `Σ(wᵢ × Sᵢ)`, với tổng trọng số bằng 1 và đủ các phiếu bắt buộc. Cần duyệt danh sách thành phần, trọng số từng bên, điều kiện thiếu phiếu/đạt và cách làm tròn; **chưa đặt tỷ lệ doanh nghiệp/hướng dẫn/phản biện**.
2. **Đơn vị kết quả:** dùng `InternshipPlacements.FinalScore` cho thực tập và `ThesisGroupMembers.FinalIndividualScore` cho từng cá nhân khóa luận. Không dùng một điểm nhóm để tự ghi cho mọi thành viên. Cần chốt khi một giảng viên có cả phiếu nhóm và phiếu cá nhân thì dùng phiếu nào, hay phối hợp theo quy tắc được duyệt; không cộng trùng hoặc ngầm sao chép điểm.
3. **Trạng thái:** đề xuất công bố điểm cuối theo từng phân công/thành viên. Thay đổi schema tối thiểu để duyệt riêng: thêm `IsPublished bit NOT NULL DEFAULT 0` ở hai bảng lưu điểm cuối nêu trên. Người/thời điểm công bố, bộ phiếu đầu vào, phiên bản công thức, điểm và lý do thu hồi ghi snapshot vào `AuditLogs` hiện có trong cùng transaction. Nếu chủ dự án muốn công bố điểm thành phần riêng thì cần chốt thêm phạm vi và trạng thái cho `Evaluations`; đề xuất `Evaluations.IsPublished` sơ bộ trong ghi chú chấm điểm bên dưới chưa phải quyết định đã duyệt.
4. **Quy trình:** Admin xem trước kết quả đủ điều kiện → đối chiếu từng cá nhân → xác nhận công bố. Student chỉ đọc/tải đúng kết quả của mình khi cờ công bố hợp lệ và điểm cuối đã được lưu; việc tồn tại phiếu hoặc đợt Closed không có nghĩa đã công bố. Bản hiện tại tiếp tục chặn Student tại server.
5. **Đính chính/lịch sử:** đề xuất người chấm yêu cầu mở lại có lý do, Admin phê duyệt phạm vi; thu hồi công bố khi sửa, lưu đầy đủ trước/sau, phiếu/tiêu chí/điểm đầu vào, người chấm/người duyệt/lý do vào AuditLogs, tính lại rồi công bố bằng bước xác nhận riêng. Cần duyệt quyền mở lại, thời hạn, người duyệt và thông báo cho sinh viên. Chưa mở endpoint sửa phiếu hoặc triển khai luồng này.

**Chưa tạo/chạy DDL, migration hoặc thay đổi entity/DbContext cho đề xuất trên.** Chưa ghi FinalScore/FinalIndividualScore, chưa phát thông báo công bố điểm, chưa cho Student xem điểm. Việc xác nhận trọng số, cách dùng điểm cá nhân, phạm vi công bố/thu hồi và schema thuộc chủ dự án.

## Giai đoạn 4 — Chấm điểm theo rubric đã triển khai — 25/11/2026

**Đã có giao diện/service chấm điểm thành phần cho thực tập và khóa luận; chưa tổng hợp điểm cuối hoặc công bố điểm.** Ghi chú này cập nhật trạng thái hiện tại; các mục ngày trước bên dưới giữ lại lịch sử. Chỉ đánh dấu phần đã lập trình và kiểm tra, chưa thay chủ dự án nghiệm thu.

### Chức năng và quyền truy cập

| Vai trò | Chức năng đã chạy và kiểm tra |
| --- | --- |
| Admin | `/Admin/Rubrics`: tìm kiếm/phân trang mẫu, xem tiêu chí/trọng số, tạo/sửa mẫu chưa dùng, bật/tắt. `/Admin/Evaluations`: xem phiếu và điểm thành phần; không chấm thay giảng viên/doanh nghiệp. |
| Employer | `/Employer/Evaluations`: doanh nghiệp được duyệt chấm sinh viên thực tập thuộc chính đơn vị mình, xem lại phiếu do mình chấm khi còn đúng phân công. |
| Lecturer | `/Lecturer/Evaluations`: chấm thực tập theo phân công hướng dẫn; chấm nhóm/cá nhân khóa luận theo phân công hướng dẫn hoặc phản biện. Hai giảng viên phải khác nhau; cá nhân phải là thành viên hoạt động. |
| Student | `/Student/Results` hiển thị thông báo chưa có kết quả được phép xem; không truy vấn/trả điểm. Truy cập trực tiếp URL phiếu của vai trò khác bị chặn tại server. Chưa có xem/tải điểm đã công bố. |

- Dùng đúng bốn bảng `RubricTemplates`, `RubricCriteria`, `Evaluations`, `EvaluationScores` và quan hệ hiện có. Đối chiếu entity/DbContext với SQL trong repository; không thêm cột, scaffold hoặc chạy script SQL.
- Mỗi tiêu chí có điểm tối đa lớn hơn 0 và không quá 10, trọng số lớn hơn 0, tổng trọng số đúng 100%, thứ tự không trùng. Tối đa 50 tiêu chí/mẫu; số nhập có tối đa hai chữ số thập phân.
- Công thức theo chú thích SQL hiện có: **Σ (Score / MaxScore × WeightPercent / 100 × 10)**. Tính bằng phân số chính xác, chỉ làm tròn tổng cuối tới hai chữ số theo quy tắc nửa lên; kiểm tra trường hợp 1,665 → 1,67 ở server và JavaScript. Điểm phiếu nằm trên thang 10.
- Phiếu đã lưu chỉ xem lại. Không cho sửa nội dung/tiêu chí/trọng số của rubric đã có phiếu; bật/tắt chỉ điều khiển lần chấm mới và giữ nguyên lịch sử. Điểm cá nhân trong cùng nhóm có thể khác nhau qua `ThesisIndividual`; không tự suy ra điểm cá nhân từ điểm nhóm.
- Kiểm tra tài khoản/vai trò đang hoạt động, doanh nghiệp đã duyệt, phân công và từng bản ghi ở service. Không tự chấm chính mình; không nhận người chấm hoặc tổng điểm từ trình duyệt. Phiếu thực tập chỉ cho placement Active/Completed; khóa luận phải có phân công, thành viên hoạt động và không còn Forming.
- CSRF theo bộ lọc MVC hiện có; validation client/server; Razor mã hóa nhận xét. Kiểm tra đủ đúng tập tiêu chí, điểm không vượt mức và mẫu phù hợp học phần/người chấm.
- Transaction Serializable lưu đồng thời phiếu, điểm từng tiêu chí và audit; rollback khi lỗi. Phiên bản biểu mẫu bao gồm rubric/phân công/thành viên để từ chối dữ liệu cũ. SQL Server dùng khóa rubric và placement/nhóm; kiểm tra trùng theo đối tượng và loại người chấm, kể cả đổi mẫu hoặc đổi người được phân công.
- Danh sách chính lọc/phân trang tại SQL bằng projection/`AsNoTracking`, không truy vấn từng dòng. Menu dashboard đủ bốn vai trò; CSS riêng navy–mint/Gentelella, biểu mẫu có điểm tối đa/trọng số/tổng xem trước và thông báo tiếng Việt. Đã sửa kiểm tra khoảng số và binding decimal để chạy ổn với Windows `vi-VN`.

### File đã tạo/sửa trong lượt này

Đường dẫn ứng dụng dưới đây tính từ Git root `source/DoAnTotNghiep`; giữ nguyên những chỉnh sửa trang công khai chưa commit đã có trước lượt này.

| Nhóm | File |
| --- | --- |
| ViewModel/binding — mới | `Features/Evaluation/ViewModels/GradingViewModels.cs`, `GradingDecimalBinder.cs` |
| Service — mới | `Features/Evaluation/Services/GradingRules.cs`, `RubricService.cs`, `EvaluationService.cs` |
| Controller — mới | `Areas/Admin/Controllers/RubricsController.cs`, `EvaluationsController.cs`; `Features/Evaluation/Controllers/EvaluationControllerBase.cs`, `LecturerEvaluationsController.cs`, `EmployerEvaluationsController.cs`, `StudentResultsController.cs` |
| View — mới | `Views/Rubrics/{Index,Details,Form}.cshtml`; `Views/Evaluations/{Index,Select,Grade,Details,Student,_Feedback}.cshtml` |
| Giao diện — mới | `wwwroot/css/grading.css`, `wwwroot/js/grading.js` |
| Tích hợp — sửa | `Program.cs`, `Views/Shared/_DashboardSidebar.cshtml` |
| Kiểm tra — mới, ngoài Git root | `tests/Grading.Checks/{Grading.Checks.csproj,Program.cs,BrowserHost.cs,browser-checks.cjs}` tại workspace |
| Tài liệu — sửa riêng từng bản | `F:\DO_AN_TOT_NGHIEP\README.md`, `F:\DO_AN_TOT_NGHIEP\source\DoAnTotNghiep\README.md` |

Skills đã áp dụng: `aspnet-core` (MVC/bảo mật), `optimizing-ef-core-queries`, `run-tests` cùng overlay của project, `ui-ux-pro-max`. Giữ nguyên dependency/schema/thiết kế sẵn có.

### Kết quả kiểm tra thực tế

Tất cả lệnh chạy từ **workspace root**. Dùng `-p:ArtifactsPath=F:\DO_AN_TOT_NGHIEP\.qa\grading-artifacts` cho các lệnh .NET bên dưới để tách output khỏi website của chủ dự án đang chạy và khóa apphost Debug. Không dừng website có sẵn.

| Kiểm tra | Kết quả cuối |
| --- | --- |
| `dotnet build .\DO_AN_TOT_NGHIEP.slnx --no-restore --nologo -v:q` + ArtifactsPath | Debug: thành công, 0 warnings, 0 errors |
| Cùng lệnh build thêm `-c Release` + ArtifactsPath | Release: thành công, 0 warnings, 0 errors |
| `dotnet run --project .\tests\Grading.Checks\Grading.Checks.csproj --no-restore` + ArtifactsPath | **146 Passed / 0 Failed / 0 Skipped**, cố định culture vi-VN |
| `dotnet run --project .\tests\Stage1.Checks\Stage1.Checks.csproj --no-restore` + ArtifactsPath | **241 Passed / 0 Failed / 0 Skipped** |
| `dotnet run --project .\tests\Stage2.Checks\Stage2.Checks.csproj --no-restore` + ArtifactsPath | **109 Passed / 0 Failed / 0 Skipped** |
| `dotnet run --project .\tests\ThesisWorkflow.Checks\ThesisWorkflow.Checks.csproj --no-restore` + ArtifactsPath | **169 Passed / 0 Failed / 0 Skipped** |
| `node .\tests\Grading.Checks\browser-checks.cjs` | **52 Passed / 0 Failed / 0 Skipped**, Chrome headless với SQLite RAM/TestServer riêng |

- Bộ chấm điểm kiểm tra bốn vai trò/khách, CSRF, chấm sai phân công, người ngoài nhóm, tự chấm, rubric/tiêu chí sai, điểm thiếu/vượt/thừa số lẻ, giả người chấm/tổng điểm, phiếu trùng qua mẫu khác, khóa rubric đã dùng, biểu mẫu cũ và đổi phân công.
- Đã kiểm tra rollback cả phiếu/điểm/audit và rubric/tiêu chí/audit khi trigger RAM cố tình báo lỗi; hai POST chấm đồng thời; sửa rubric đồng thời với lần chấm đầu; điểm cá nhân khác nhau; không thay điểm cuối/tài khoản/dữ liệu nhà trường của fixture.
- Chrome kiểm tra thao tác tạo mẫu, thêm/xóa tiêu chí, tổng trọng số, chấm doanh nghiệp/hướng dẫn/phản biện/cá nhân, kết quả lưu, khóa mẫu đã dùng, chặn Student và responsive **1440/768/390/320 px**; không lỗi JavaScript/tài nguyên giao diện. Lỗi culture phát hiện trong lượt Chrome đầu đã sửa và chạy lại đạt.
- Chỉ SQLite RAM/TestServer, không kết nối/ghi thử SQL Server chính hoặc dữ liệu TEST/K63 hiện có. Đã đóng host/browser do bộ kiểm tra tạo; cổng kiểm tra cuối **63485** được giải phóng. Website có sẵn của chủ dự án được giữ nguyên; cần khởi động lại website đó để nạp module mới.

### Chưa hoàn thành / cần chủ dự án duyệt riêng

- **Công bố điểm:** schema hiện có chưa có trạng thái công bố hợp lệ; không suy ra từ việc có phiếu, audit hoặc đợt Closed. Đề xuất tối thiểu để duyệt riêng: `Evaluations.IsPublished bit NOT NULL DEFAULT 0`, dùng AuditLogs hiện có ghi người/thời điểm công bố. Cần chốt công bố điểm thành phần hay điểm cuối và quyền thu hồi; chưa tạo/chạy SQL hoặc mô phỏng cờ công bố. Xem/tải điểm của Student còn để trống.
- **Tổng hợp điểm cuối:** chưa có tỷ lệ doanh nghiệp/giảng viên thực tập, hướng dẫn/phản biện hoặc cách kết hợp nhóm/cá nhân. Không tự đặt tỷ lệ và không ghi `InternshipPlacements.FinalScore`/`ThesisGroupMembers.FinalIndividualScore`.
- **Sửa phiếu đã nộp:** chưa có quy định mở lại/đính chính điểm; hiện chỉ xem lại, không cho sửa/xóa phiếu đã lưu.
- Chưa kiểm chứng trực tiếp schema/dữ liệu, khóa cạnh tranh hoặc query plan trên SQL Server; kết quả SQLite không thay thế kiểm tra SQL Server. Chưa nghiệm thu toàn luồng bằng dữ liệu thật.
- Không triển khai thông báo, thống kê, xuất báo cáo hoặc các mục Giai đoạn 4 ngoài chấm điểm trong lượt này. Không migration/seed/thay dữ liệu 318 sinh viên K63, không stage/commit/push.


## Trang chủ, giới thiệu và hướng dẫn nối nghiệp vụ — 22/11/2026

**Đã hoàn thiện cổng vào các chức năng hiện có, giữ bố cục Boldo và màu navy–mint.** Phạm vi chỉ gồm nội dung công khai, điều hướng và cách trình bày; không triển khai Giai đoạn 4 hoặc thay nghiệp vụ/phân quyền.

### Hành vi hiện tại

- Khách có nút **Đăng nhập** và **Đăng ký doanh nghiệp** trong phần mở đầu, menu, CTA và footer. Giải thích sinh viên/giảng viên do nhà trường cấp tài khoản; không có liên kết tự đăng ký sinh viên.
- Sau đăng nhập, vùng **Công việc của bạn** hiển thị lối vào theo claims được cơ chế cookie hiện có xác minh. Tài khoản nhiều vai trò thấy các nhóm chức năng tương ứng. Không dùng tham số role/user từ URL để chọn quyền.
- Hướng dẫn tách thực tập và khóa luận, ghi đúng việc đã có: CV/ứng tuyển/tiếp nhận/phân công/nhật ký/báo cáo; đề xuất/duyệt đề tài, nhóm/nguyện vọng, chốt thủ công hoặc xem trước/xác nhận tự động, mốc, báo cáo chung, phản hồi/nộp lại và nộp cuối PDF + ZIP. Các nhóm chức năng dẫn tới màn hình thật khi người xem có role tương ứng.
- Giữ một đại diện nộp báo cáo chung của nhóm. Ghi rõ rubric/chấm/công bố điểm chưa triển khai, nhận xét chưa phải điểm cuối. Bỏ cách mô tả đề xuất nơi thực tập hoặc chấm điểm như chức năng đang hoạt động.
- Trang chủ không thêm truy vấn hoặc số liệu nghiệp vụ, không đưa tên/email/GPA/nhóm/báo cáo ra công khai. Danh sách trống được giải thích ở màn hình hiện có; hướng dẫn chỉ cách kiểm tra bộ lọc, đợt, điều kiện và phân công.
- HomeController chỉ bổ sung ResponseCache(NoStore) cho nội dung điều hướng thay đổi theo phiên; không thêm action, đổi role, mở quyền service hoặc public endpoint.
- Sửa gutter của hàng Boldo tại 576–991 px để hết tràn ngang ở 768 px, giới hạn tại #main-content. Giữ tài nguyên vendor, layout đăng nhập và dashboard. Menu điện thoại, skip link, tab/fragment hướng dẫn và các accordion tiếp tục hoạt động.

### Liên kết đã đối chiếu và kiểm tra HTTP/Chrome

| Vai trò | Lối vào hiện có |
| --- | --- |
| Khách | /, /Home/About, /Home/Guide, /Account/Login, /Account/RegisterEmployer; fragment quy trình và bốn vai trò |
| Student | /Student, /Student/Internships, /Student/Internships/Applications, /Student/Internships/Placements, /Student/ThesisGroups, /Student/Thesis, /Account/Profile |
| Lecturer | /Lecturer, /Lecturer/ThesisTopics, /Lecturer/Thesis, /Lecturer/Internships, /Account/Profile |
| Employer | /Employer, /Employer/Internships, /Employer/Internships/Create, /Employer/Internships/Applications, /Employer/Internships/Placements, /Account/Profile |
| Admin | /Admin, /Admin/Accounts, /Admin/Students, /Admin/Registrations, /Admin/InternshipRounds, /Admin/InternshipRounds/Positions, /Admin/ThesisRounds, /Admin/ThesisTopics, /Admin/ThesisWorkflow, /Account/Profile |

/Account/Dashboard được kiểm tra qua redirect tới dashboard phù hợp. Mỗi role được thử truy cập trực tiếp màn hình role khác; ẩn liên kết không thay thế kiểm tra quyền server.

**Chính sách công khai đã đối chiếu:** controller nghiệp vụ đang yêu cầu đăng nhập/role. Tin thực tập cho Student còn lọc khoa, doanh nghiệp Approved/hoạt động, tin Approved, đợt Open và thời gian đăng ký/hạn tin. Chưa có chính sách cho khách xem dữ liệu này; lượt này giữ các giới hạn đó, không chuyển query dành cho Student thành dữ liệu public. Nếu công khai đợt/tin tuyển sau này, cần chủ dự án chốt phạm vi đối tượng, tiêu chí, trường được phép và việc thu hồi trước khi triển khai. Không công khai hồ sơ học tập, ứng viên, thông tin liên hệ riêng hoặc báo cáo.

### File và kiểm tra thực tế

Giao diện: [Index.cshtml](Features/Shared/Views/Home/Index.cshtml), [About.cshtml](Features/Shared/Views/Home/About.cshtml), [Guide.cshtml](Features/Shared/Views/Home/Guide.cshtml), [vùng truy cập](Features/Shared/Views/Home/_PortalAccess.cshtml), ba partial Header/Footer/CallToAction và [_PortalActions.cshtml](Views/Shared/_PortalActions.cshtml), [site.css](wwwroot/css/site.css). Cấu hình trình bày: [PortalNavigation.cs](Features/Shared/ViewModels/PortalNavigation.cs), [HomeController.cs](Features/Shared/Controllers/HomeController.cs). Kiểm tra: HomePortal.Checks (tham chiếu lịch sử ngoài gói Git), project console, BrowserHost.cs và browser-checks.cjs; dùng lại TestApp/Checks của Stage1, không thêm package. Cập nhật riêng cả hai README; không sửa site.js hoặc backend nghiệp vụ.

| Kiểm tra ngày 22/11 | Kết quả |
| --- | --- |
| Build ứng dụng/Razor và HomePortal.Checks | Exit 0; 0 warning, 0 error |
| HomePortal.Checks — HTTP/RAM | **Passed: 573, Failed: 0, Skipped: 0**, exit 0 |
| Chrome — khách và đủ bốn vai trò | **Passed: 151, Failed: 0, Skipped: 0**, exit 0 |
| Hồi quy Stage1.Checks | **Passed: 241, Failed: 0, Skipped: 0**, exit 0 |
| git diff --check; node --check | Đạt |

Các số là assertion, gồm kiểm tra link/fragment và chuẩn bị phiên; không phải số quy trình độc lập. Bộ mới kiểm tra ba trang công khai, mọi href được render, ma trận quyền trực tiếp, no-store, thiếu dữ liệu, bảo toàn hồ sơ học tập, không phát sinh bản ghi nghiệp vụ, Employer chờ/thu hồi phê duyệt và tài khoản nhiều role. Chrome kiểm tra trang chủ, About, Guide với khách + bốn role ở **320/390/768/1440 px**, menu điện thoại, mở nghiệp vụ từ trang chủ, dashboard 320 px, đăng nhập bốn kích thước, đăng ký doanh nghiệp, skip link, tab/fragment và màu template. Không có lỗi JavaScript hoặc static asset; chưa đánh giá trực quan thủ công thay chủ dự án. Chrome đầu phát hiện gutter tablet; đã sửa và chạy lại đạt. Bộ kiểm tra tab được sửa để chờ chuyển tab/đổi fragment hoàn tất.

Lệnh chạy từ workspace F:\DO_AN_TOT_NGHIEP:

```powershell
$env:NUGET_SCRATCH = Join-Path (Get-Location) '.qa/home-portal-20261122/nuget-scratch'
dotnet restore tests/HomePortal.Checks/HomePortal.Checks.csproj --artifacts-path .qa/home-portal-20261122/artifacts --packages .qa/stage3-20261122/packages --configfile .qa/stage3-20261122/NuGet.offline.config -p:NuGetAudit=false --nologo
dotnet build tests/HomePortal.Checks/HomePortal.Checks.csproj --artifacts-path .qa/home-portal-20261122/artifacts --no-restore --nologo -v minimal
dotnet .qa/home-portal-20261122/artifacts/bin/HomePortal.Checks/debug/HomePortal.Checks.dll
dotnet .qa/home-portal-20261122/artifacts/bin/Stage1.Checks/debug/Stage1.Checks.dll
$env:HOME_PORTAL_CHECKS_DLL = (Resolve-Path .qa/home-portal-20261122/artifacts/bin/HomePortal.Checks/debug/HomePortal.Checks.dll).Path
node tests/HomePortal.Checks/browser-checks.cjs
```

Restore dùng lại cache/config offline từ lượt trước, giữ dependency; output riêng, không build đè phiên ứng dụng khác. Ban đầu Git sạch; không ghi đè thay đổi của người dùng. Đã dùng hướng dẫn MVC, run-tests và nguyên tắc accessibility/responsive của ui-ux-pro-max; tra cứu riêng điều hướng theo role không có mục phù hợp, dùng cấu trúc Boldo hiện có và kiểm tra hành vi thực tế.

**Còn chờ:** chủ dự án duyệt giao diện/nội dung; môi trường SQL Server/Production chưa kiểm chứng trong lượt này. Chính sách public đợt/tin tuyển và Giai đoạn 4 ngoài phạm vi. Không kết nối SQL Server chính, không sửa schema/Entity/DbContext, không chạy SQL seed/migration và không đọc/sửa dữ liệu 318 sinh viên K63. Không stage/commit/push. Host Chrome đã dừng, cổng loopback **60630** được xác nhận đã đóng; không để website kiểm tra chạy.

## Giai đoạn 3 — Hoàn thiện ghép tự động — 22/11/2026

**Đã triển khai phần chức năng còn thiếu: Admin xem trước và xác nhận ghép đề tài tự động, nối với luồng thủ công/nhóm/nguyện vọng/phân công/mốc/báo cáo/nộp cuối đã có.** Yêu cầu ngày 22/11 “làm hết các chức năng ở giai đoạn 3” cho phép tiếp tục triển khai; thay điểm dừng chờ triển khai ở các mục ngày 21/11 bên dưới. Chưa tự xác nhận nghiệm thu thay chủ dự án. Chấm điểm/rubric/công bố điểm tiếp tục thuộc Giai đoạn 4.

### Cách sử dụng và quy tắc ghép

- Vào **Admin → Điều phối khóa luận → chọn đợt → Lọc → Ghép tự động**. Endpoint xem trước: `GET /Admin/ThesisWorkflow/Matching/{roundId}`; xác nhận: `POST /Admin/ThesisWorkflow/Matching/{roundId}/Confirm`.
- GPA nhóm là trung bình đầy đủ của mọi thành viên Active, xếp giảm dần rồi GroupId tăng dần khi bằng GPA. Không làm tròn trước khi xếp; giao diện hiển thị bốn số thập phân. Thiếu GPA hợp lệ ở bất kỳ thành viên Active thì để nhóm chưa ghép và giải thích lý do.
- Lần lượt thử nguyện vọng Pending 1→3; kiểm tra nhóm/đại diện/tài khoản Student cùng khoa, đề tài Approved cùng đợt, sĩ số, chỉ tiêu và quota hướng dẫn theo đợt. **Giảng viên đề xuất đề tài làm hướng dẫn**, phải có tài khoản Lecturer hoạt động cùng khoa; thiếu/không hợp lệ thì thử nguyện vọng kế tiếp. Phản biện được Admin phân công sau bằng chức năng hiện có.
- Giữ nguyên mọi nhóm đã có đề tài Approved hoặc phân công; các nhóm này vẫn chiếm chỉ tiêu/quota hiện tại. Hết chỗ thì giữ nguyện vọng Pending, không tự chuyển đề tài hoặc giảng viên. Lần chạy tiếp chỉ ghép nhóm còn trống khi có thêm chỗ hợp lệ.
- Chỉ xác nhận sau `now > RegistrationEnd`, đợt Open/InProgress. Xem trước không ghi database hoặc audit. Xác nhận tính lại trên server trong transaction Serializable, dùng cùng khóa quản trị/đợt với ghép thủ công; token bao phủ GPA/roster/đại diện/nguyện vọng/đề tài/giảng viên/quota/trạng thái đợt. Dữ liệu đổi thì HTTP 409 kèm bản xem trước mới để đối chiếu lại. Client không được gửi danh sách kết quả để áp đặt lên server.
- Một batch chốt toàn bộ kết quả mới và audit cùng transaction; lỗi thì rollback toàn bộ. Nguyện vọng được chọn thành Approved, các nguyện vọng khác của nhóm thành Cancelled, lưu hướng dẫn và thời điểm server; không ghi đè các nhóm đã chốt. Đợt đang InProgress chỉ chuyển nhóm vừa ghép sang InProgress.
- Học lực tối thiểu vẫn chỉ kiểm tra khi gửi/sửa nguyện vọng. **Ngưỡng GPA/tín chỉ thật chưa được chủ dự án chốt**, không tự thêm ngưỡng vào cấu hình thật hoặc sửa dữ liệu sinh viên. Các ngưỡng trong kiểm thử chỉ là fixture RAM.

### File và kiểm tra thực tế

File mới: [ThesisMatchingService.cs](Features/Thesis/Services/ThesisMatchingService.cs), [ThesisMatchingViewModels.cs](Features/Thesis/ViewModels/ThesisMatchingViewModels.cs), [Matching.cshtml](Features/Thesis/Views/ThesisWorkflow/Matching.cshtml), AutomaticMatching.cs (tham chiếu lịch sử ngoài gói Git), Chrome workflow (tham chiếu lịch sử ngoài gói Git). Tích hợp hẹp tại `Program.cs`, `Areas/Admin/Controllers/ThesisWorkflowController.cs`, `Features/Thesis/Views/ThesisWorkflow/Index.cshtml`, `tests/ThesisWorkflow.Checks/Program.cs`; sửa nhãn phiên bản ở `Features/Thesis/Views/ThesisWorkflow/Reports.cshtml` và `Progress.cshtml`; cập nhật riêng cả hai README, giữ các thay đổi có sẵn.

| Kiểm tra chạy lại ngày 22/11 | Kết quả |
| --- | --- |
| Build ứng dụng/Razor và các runner khóa luận | Exit 0; 0 warning, 0 error |
| ThesisWorkflow.Checks — thủ công + tự động | **Passed: 169, Failed: 0, Skipped: 0**, exit 0 |
| ThesisGroups.Checks | **Passed: 97, Failed: 0, Skipped: 0**, exit 0 |
| ThesisRounds.Checks | **Passed: 97, Failed: 0, Skipped: 0**, exit 0 |
| ThesisTopics.Checks | **Passed: 129, Failed: 0, Skipped: 0**, exit 0 |
| Chrome — tự động → phân công → báo cáo | **Passed: 33, Failed: 0, Skipped: 0**, exit 0; host kiểm tra dừng và cổng loopback 59578 đã đóng |

Các số là assertion (gồm đăng nhập chuẩn bị), không phải số quy trình độc lập. Ca tự động bao phủ trung bình/bằng/thiếu GPA, nhóm một người, chuyển đại diện, nguyện vọng 1/2/3, hết chỉ tiêu/quota, topic/lecturer thay đổi, CSRF/phân quyền/ID route, form cũ, hai Admin đồng thời, rollback batch/audit và giữ kết quả đã chốt. Bộ thủ công tiếp tục bao phủ hết hạn, nộp lại/version/feedback, sai nhóm và tệp riêng tư.

Chrome đi qua đại diện gửi nguyện vọng → xem trước/chưa hết hạn → hủy/xác nhận ghép → phản biện → tạo mốc → bắt đầu đợt → PDF/ba nội dung → thành viên xem/tải → giảng viên yêu cầu sửa → nộp lại giữ lịch sử → nộp cuối PDF + ZIP → tổng hợp. Đã kiểm tra preview tại 320/390/768/1440 px và báo cáo/tổng hợp tại 320 px; không có lỗi JavaScript hoặc static asset. Browser phát hiện nhãn `v@report.Version`/`v@cell.Version` bị Razor coi là văn bản; đã đổi sang biểu thức tường minh `v@(…)`, kiểm tra lại nhãn tải PDF và tải bằng Chrome đạt. Không lưu ảnh/preview riêng. Dùng các quy tắc lỗi/focus của Skill `ui-ux-pro-max`, giữ nguyên template navy–mint.

Lệnh từ workspace `F:\DO_AN_TOT_NGHIEP`, output riêng `.qa/stage3-20261122/artifacts`:

```powershell
dotnet build tests/ThesisWorkflow.Checks/ThesisWorkflow.Checks.csproj --artifacts-path .qa/stage3-20261122/artifacts --no-restore --nologo -v minimal
dotnet .qa/stage3-20261122/artifacts/bin/ThesisWorkflow.Checks/debug/ThesisWorkflow.Checks.dll
$env:THESIS_WORKFLOW_CHECKS_DLL = (Resolve-Path .qa/stage3-20261122/artifacts/bin/ThesisWorkflow.Checks/debug/ThesisWorkflow.Checks.dll).Path
node tests/ThesisWorkflow.Checks/browser-checks.cjs
```

Restore thông thường ban đầu gặp khóa NuGetScratch/quyền mạng; đã restore thành công bằng cache gói có sẵn trên máy, config/source/package/scratch riêng trong `.qa/stage3-20261122`, giữ nguyên phiên bản dependency. Lượt kiểm tra workflow đầu dùng binary cũ có assertion chưa cập nhật; build lại rồi cả 169 assertion đạt. Không đổi package, schema/Entity/DbContext hoặc cấu hình thật; không kết nối SQL Server chính và không chạy seed/migration/script SQL. Native SQL Server, dữ liệu thật/ngưỡng trường và nghiệm thu của chủ dự án còn chờ; SQLite không chứng minh khóa/cạnh tranh SQL Server. Không stage/commit/push. Phiên website có sẵn PID 24676 được giữ nguyên; cần build/khởi động lại phiên đó để nạp code mới, không có host kiểm tra còn chạy.

## Giai đoạn 3 — Luồng khóa luận thủ công — 21/11/2026

**Đã triển khai và kiểm thử kỹ thuật luồng nguyện vọng → Admin chốt đề tài/phân công → mốc → báo cáo chung/nộp lại/phản hồi → nộp cuối PDF + ZIP. Chưa thay chủ dự án nghiệm thu; chưa triển khai ghép tự động.** Mục này cập nhật các ghi chú “chưa có endpoint nguyện vọng/báo cáo” trong các mục lịch sử bên dưới.

### Các quyết định của chủ dự án trong phiên

- Ba nội dung tiến độ được lưu bằng **JSON riêng theo từng phiên bản**, cùng kho tệp riêng tư với PDF/ZIP; giữ nguyên schema và các Entity Database First. Không dùng `ChangeLogNote` để nhét ba nội dung hoặc dùng audit làm nơi lưu báo cáo.
- `MaxThesisQuota` là **số nhóm hướng dẫn tối đa trong từng đợt**. Không tự đặt hạn mức phản biện; hướng dẫn và phản biện phải khác người, cùng khoa, tài khoản Lecturer còn hoạt động.
- Quy tắc ghép tự động đã chốt: GPA nhóm là trung bình tất cả thành viên hoạt động; thiếu GPA thì không ghép; GPA giảm dần, bằng điểm thì GroupId tăng dần; thử nguyện vọng 1→3 theo chỉ tiêu đề tài và hạn mức hướng dẫn; hết chỗ để chưa ghép; xem trước rồi Admin xác nhận, không ghi đè kết quả đã chốt. **Chỉ triển khai sau khi chủ dự án nghiệm thu luồng thủ công. Chưa có code/endpoint ghép tự động hoặc xem trước tự động trong lượt này.**
- Ngưỡng GPA/tín chỉ thật vẫn chưa được chốt. Giữ chính sách server đã có, không thêm ngưỡng vào cấu hình thật và không sửa GPA/tín chỉ của sinh viên để vượt điều kiện. Chỉ kiểm tra học lực lúc gửi/sửa nguyện vọng, không kiểm tra khi thao tác nhóm, phân công hoặc nộp báo cáo.

### Hành vi đã triển khai

- **Student `/Student/Thesis`:** đại diện gửi và sắp xếp 1–3 nguyện vọng khác nhau, không bỏ trống thứ tự giữa; kiểm tra server cho mọi thành viên, Student hoạt động/cùng khoa, GPA/tín chỉ theo cấu hình hợp lệ, đề tài Approved/cùng đợt và nhận đủ sĩ số. Thiếu cấu hình hoặc học lực thì hiển thị lý do, từ chối POST. Khoảng đăng ký là `RegistrationStart <= now < RegistrationEnd`, đợt Open. Không giới hạn thêm ngành/khóa/lớp.
- Đổi thứ tự chỉ thay các hàng nguyện vọng chưa Approved trong cùng transaction, lưu audit thứ tự trước/sau; dùng hai bước xóa/thêm để tuân thủ cả unique priority/topic và CHECK priority 1..3. Không xóa hoặc đổi đề tài chính thức. Khi đã gửi nguyện vọng, nhóm Registered và không đổi roster.
- **Admin `/Admin/ThesisWorkflow`:** sau `now > RegistrationEnd`, chọn một nguyện vọng Pending của nhóm để chốt; kiểm tra lại đề tài, sĩ số, một đề tài chính thức, chỉ tiêu nhóm và hạn mức hướng dẫn theo đợt. Các nguyện vọng còn lại thành Cancelled. Có thể phân công phản biện sau; đổi phân công giữ nguyên đề tài. Đợt/nhóm kết thúc không sửa phân công.
- Các ghi SQL và audit dùng transaction Serializable, khóa bản ghi đợt; duyệt/phân công còn dùng điểm khóa quản trị chung khi kiểm tra quota. Role và phạm vi được đọc lại từ database; các ID trên URL của controller mới dùng `FromRoute`, form không thay được đợt/nhóm/bài đích. Có CSRF và token chống form cũ gồm dữ liệu, roster, nguyện vọng, bài nộp/feedback và revision audit phù hợp từng thao tác.
- Khi Admin bắt đầu thực hiện đợt, chỉ nhóm Registered đã có đề tài Approved và giảng viên hướng dẫn được chuyển sang InProgress; không tự đưa nhóm chưa ghép vào làm. Giữ kiểm tra đại diện/sĩ số/tài khoản và quy tắc mở/chuyển trạng thái trước đó.
- **Mốc:** Admin tạo/sửa/xóa tên, mô tả, hạn (nhập UTC+7) và thứ tự. Hạn tăng theo thứ tự, sau đăng ký và không sau ngày bảo vệ. Mốc lớn nhất là mốc nộp cuối. Khi đợt đã có bất kỳ bài nộp, không thêm/xóa/đổi thứ tự để tránh đổi ý nghĩa bài cũ; còn sửa tên/mô tả hoặc gia hạn, không rút ngắn hạn. Khi sang bảo vệ/đóng thì khóa sửa mốc.
- **Báo cáo:** chỉ đại diện hoạt động nộp một báo cáo chung khi nhóm đã chốt đề tài/có hướng dẫn và đợt InProgress/Defense; kiểm tra đúng nhóm/đợt/mốc. Mỗi lần tạo một hàng/version và bundle mới; không ghi đè tệp, nội dung hoặc feedback phiên bản cũ. Bản Submitted/NeedsRevision được nộp lại; bản Approved cần giảng viên yêu cầu sửa trước. Sau hạn vẫn nhận và ghi trễ theo timestamp server, đợt Closed khóa nộp.
- **Lecturer `/Lecturer/Thesis`:** hướng dẫn/phản biện chỉ xem/tải và phản hồi nhóm đang được phân công. Chỉ phản hồi/xác nhận/yêu cầu sửa phiên bản hiện hành; mỗi phản hồi là hàng mới gắn đúng version. Admin không dùng quyền quản trị để nộp thay hoặc phản hồi thay Lecturer. Thành viên Active cùng nhóm xem mọi phiên bản và feedback. Người hướng dẫn cũ mất quyền ngay khi đổi phân công.
- **Tổng hợp Admin:** đúng hạn/trễ/chưa nộp và chưa nộp đã quá hạn được suy từ mốc và phiên bản mới nhất của từng nhóm đã chốt đề tài; không thêm cột trạng thái tiến độ. Danh sách nhóm, lịch sử báo cáo và bảng tổng hợp phân trang server 20 nhóm/phiên bản.

### Kho tệp và ba nội dung báo cáo

`Thesis:FileDirectory` mặc định là `App_Data/ThesisFiles` ngoài `wwwroot`. Mỗi bundle GUID chứa `report.pdf`, `progress.json` và `source.zip` nếu có. Database chỉ giữ khóa tệp trong `ReportFileUrl`/`SourceCodeUrl` có sẵn. JSON giữ WorkCompleted/Difficulties/NextPlan, schema version, GroupId/MilestoneId/version/người nộp/thời gian và SHA-256 của các tệp. `App_Data` đã nằm trong `.gitignore`.

PDF tối đa 20 MiB, ZIP tối đa 25 MiB; mốc cuối bắt buộc cả hai. Kiểm tra extension/header, dung lượng/độ đầy đủ và cấu trúc ZIP; ZIP tối đa 5000 mục, tổng dung lượng khai báo sau giải nén tối đa 200 MiB, chặn tên đường dẫn thoát thư mục; server không giải nén. Endpoint tải kiểm tra phạm vi hiện tại, metadata/version và hash, trả attachment + nosniff/no-store; không phát đường dẫn kho tệp công khai.

**Phải sao lưu/khôi phục database cùng toàn bộ kho tệp, gồm JSON**, để không mất ba nội dung theo version. Tệp được ghi trước khi commit SQL; khi rollback đã xác minh không có hàng tham chiếu thì dọn riêng bundle mới. Nếu không xác định được kết quả commit/kết nối lỗi thì giữ bundle thay vì mạo hiểm xóa tệp đã được tham chiếu; chưa có tác vụ tự quét bundle mồ côi. Không sửa hoặc chuyển đổi bài lịch sử không có JSON; giao diện ghi rõ phần nội dung chưa có trong kho.

### File liên quan

- Service: [ThesisWorkflowSupport.cs](Features/Thesis/Services/ThesisWorkflowSupport.cs), [ThesisRegistrationService.cs](Features/Thesis/Services/ThesisRegistrationService.cs), [ThesisAssignmentService.cs](Features/Thesis/Services/ThesisAssignmentService.cs), [ThesisMilestoneService.cs](Features/Thesis/Services/ThesisMilestoneService.cs), [ThesisReportService.cs](Features/Thesis/Services/ThesisReportService.cs), [PrivateThesisFiles.cs](Features/Thesis/Services/PrivateThesisFiles.cs).
- MVC: `Features/Thesis/Controllers/ThesisWorkflowControllerBase.cs`, `Features/Student/Controllers/StudentThesisController.cs`, `Features/Lecturer/Controllers/LecturerThesisController.cs`, `Areas/Admin/Controllers/ThesisWorkflowController.cs`, `Features/Thesis/ViewModels/ThesisWorkflowViewModels.cs`, `Views/ThesisWorkflow/`, `wwwroot/css/thesis-workflow.css`, `wwwroot/js/thesis-workflow.js`.
- Tích hợp hẹp: `Program.cs`, `Features/Thesis/Services/ThesisRoundService.cs`, `Views/Shared/_DashboardSidebar.cshtml`, `Features/Thesis/Views/ThesisGroups/Details.cshtml`. Giữ các thay đổi có sẵn; không sửa Entity/DbContext scaffold, dependency, account hoặc SQL.
- Kiểm thử: ThesisWorkflow.Checks/Program.cs (tham chiếu lịch sử ngoài gói Git), project console tương ứng và BrowserHost.cs (tham chiếu lịch sử ngoài gói Git); dùng lại harness/dependency hiện có của Stage1.Checks, không thêm test SDK/package.

### Kết quả thực tế và cách xem bản RAM

Build và các runner chạy từ workspace root, output riêng `.qa/thesis-workflow-20261121/artifacts`, không dừng hoặc build đè phiên website có sẵn:

| Kiểm tra | Kết quả |
| --- | --- |
| Build ứng dụng/Razor và ThesisWorkflow.Checks | Exit 0; 0 warning, 0 error |
| ThesisWorkflow.Checks — luồng thủ công | Exit 0; Passed: 106, Failed: 0, Skipped: 0 |
| Hồi quy ThesisGroups.Checks | Exit 0; Passed: 97, Failed: 0, Skipped: 0 |
| Hồi quy ThesisRounds.Checks | Exit 0; Passed: 97, Failed: 0, Skipped: 0 |
| Hồi quy ThesisTopics.Checks | Exit 0; Passed: 129, Failed: 0, Skipped: 0 |
| Smoke HTTP của demo loopback | 7 kiểm tra đạt: trang điều khiển/login/CSS, yêu cầu đăng nhập, clock RAM, dừng sạch và cổng đã đóng |

Số trên là assertion, gồm cả đăng nhập chuẩn bị phiên, không phải số quy trình độc lập. Bộ mới kiểm tra học lực từng thành viên, sai role/nhóm/khoa/đợt, đề tài chưa duyệt/thiếu chỗ, quota 0/hết quota, trường giả/FromRoute, CSRF/form cũ, đổi thứ tự nguyện vọng, hai Admin tranh chỉ tiêu, hai upload tranh version, nộp lại/feedback/bài cũ, PDF/ZIP giả hoặc quá giới hạn, ZIP traversal, JSON đủ ba nội dung, rollback SQL/audit và dọn file mới, hash hỏng, quyền sau đổi phân công, tiến độ đúng/trễ/chưa nộp, đóng đợt và bảo toàn hồ sơ học tập fixture. Ca sửa mốc qua HTTP đã phát hiện lỗi binding form lấn route; đã sửa bằng FromRoute và xác nhận lại.

```powershell
$thesisArtifacts = '.qa/thesis-workflow-20261121/artifacts'
dotnet restore tests/ThesisWorkflow.Checks/ThesisWorkflow.Checks.csproj --artifacts-path $thesisArtifacts --ignore-failed-sources -p:NuGetAudit=false --nologo
dotnet build tests/ThesisWorkflow.Checks/ThesisWorkflow.Checks.csproj --artifacts-path $thesisArtifacts --no-restore --nologo -v minimal
dotnet "$thesisArtifacts/bin/ThesisWorkflow.Checks/debug/ThesisWorkflow.Checks.dll"
```

Để tự nghiệm thu giao diện trên dữ liệu RAM, sau build chạy tại terminal riêng:

```powershell
dotnet .qa/thesis-workflow-20261121/artifacts/bin/ThesisWorkflow.Checks/debug/ThesisWorkflow.Checks.dll --browser-host
```

Mở URL loopback sau `THESIS_WORKFLOW_BROWSER_READY`, thêm `/__checks` để vào trang điều khiển. Tài khoản fixture được định nghĩa trong TestApp.cs (tham chiếu lịch sử ngoài gói Git) và runner mới; dùng phiên trình duyệt riêng cho Student/Admin/Lecturer, không dùng tài khoản thật. Chọn nguyện vọng bằng Student; Admin tạo mốc, dùng nút clock RAM qua hạn đăng ký, chốt/phân công rồi chuyển đợt sang InProgress; Student nộp, Lecturer yêu cầu sửa/xác nhận, thành viên xem/tải, Admin xem tổng hợp. **Ngưỡng 2.5/90 chỉ có trong fixture RAM**, không phải quy định trường.

Nhấn Enter tại terminal để dừng; TestServer/RAM và tệp TEMP được dispose/dọn. Lần smoke đã kiểm tra host dừng exit 0 và cổng loopback đóng. Hiện không để host kiểm thử chạy. Chưa chạy Chrome/kiểm tra trực quan hoặc native SQL Server; SQLite không chứng minh khóa/giao dịch SQL Server. Không tự tạo database thử hoặc dùng database chính để kiểm tra ghi.

**Điểm dừng:** chờ chủ dự án nghiệm thu luồng thủ công. Chưa triển khai ghép tự động; chấm điểm/rubric/công bố điểm vẫn ở Giai đoạn 4. Không tự đánh dấu nghiệm thu, stage, commit hoặc push. Không đọc/ghi SQL Server chính, sửa dữ liệu K63, chạy seed/migration/script SQL; hai README cập nhật riêng và giữ nội dung lịch sử.

## Giai đoạn 3 — Nhóm khóa luận của sinh viên — 21/11/2026

**Đã triển khai luồng nhóm tại `/Student/ThesisGroups`: tạo nhóm hoặc nhóm cá nhân → đại diện mời bằng mã sinh viên → người nhận chấp nhận/từ chối → rời nhóm → chuyển đại diện. Chưa triển khai đăng ký nguyện vọng; chưa nghiệm thu toàn bộ Giai đoạn 3.**

### Quy tắc mới nhất đã chốt

- Chỉ tài khoản đang hoạt động, còn vai trò Student và thuộc khoa của đợt được thao tác. Không giới hạn thêm ngành, khóa hoặc lớp; sinh viên từ các ngành/lớp/khóa khác nhau trong cùng khoa được lập nhóm.
- **Không kiểm tra GPA/tín chỉ khi tạo nhóm, mời, nhận/từ chối lời mời, rời nhóm hoặc chuyển đại diện.** GPA của 318 sinh viên K63 là minh họa, tín chỉ hiện bằng 0; lượt này không đọc hoặc sửa dữ liệu SQL Server chính, không tự điền điểm/tín chỉ.
- Ngưỡng GPA/tín chỉ thật vẫn chưa có quy định chính thức. `ThesisEligibilityPolicy` đọc `Thesis:Eligibility:Default:MinimumGpa`/`MinimumCredits`, cho phép bộ giá trị riêng tại `Thesis:Eligibility:Rounds:{id}`. Thiếu, sai hoặc chỉ có một giá trị trong override thì không đủ cấu hình để đăng ký nguyện vọng; không kế thừa ngầm phần còn thiếu. Chưa đặt ngưỡng cho hệ thống thật. Chính sách được chuẩn bị và kiểm tra riêng, **chưa có endpoint gửi nguyện vọng để tích hợp trong nhiệm vụ này**; trang nhóm giải thích rõ việc thiếu cấu hình không cản lập nhóm.

### Hành vi nhóm và bảo vệ phía server

- Người tạo là đại diện đầu tiên. Nhóm `Individual` luôn có một thành viên; nhóm `Group` có thể làm một mình hoặc mời thêm trong giới hạn `MaxGroupSize`. Mỗi Student chỉ có một tư cách thành viên `Active` trong cùng đợt.
- Đại diện gửi lời mời cho Student hoạt động cùng khoa, chưa có nhóm trong đợt; không ép người được mời vào nhóm. Chỉ người nhận được chấp nhận/từ chối lời mời của mình. Lời mời không giữ chỗ; chấp nhận kiểm tra lại sĩ số, thời gian và tư cách thành viên hiện tại. Mời lại dùng bản ghi thành viên đã `Left`, giữ đúng khóa duy nhất có sẵn.
- Tạo nhóm, mời, nhận lời và rời nhóm chỉ trong khoảng `RegistrationStart <= now < RegistrationEnd`, đợt `Open`; thay thành viên còn yêu cầu nhóm `Forming`, chưa có đăng ký đề tài/bài nộp/phân công. Từ chối lời mời vẫn được phép khi hết hạn. Chuyển đại diện được phép trong các trạng thái đang hoạt động, kể cả đang thực hiện/bảo vệ; nhóm/đợt kết thúc thì khóa.
- Đại diện rời nhóm còn người phải chọn thành viên hoạt động khác làm người thay. Người cuối cùng rời thì giữ lịch sử nhóm rỗng và hủy lời mời đang chờ bằng `Left`; không xóa bản ghi hoặc thêm trạng thái SQL.
- Thao tác ghi và audit cùng transaction Serializable. SQL Server khóa chung bản ghi đợt bằng `UPDLOCK, HOLDLOCK`; đổi đại diện lưu bước bỏ Leader cũ rồi gán Leader mới trong cùng transaction để tuân thủ unique filtered index. Lỗi ghi rollback toàn bộ và xóa dữ liệu tracking đã rollback trước khi dựng lại form.
- Có CSRF, kiểm tra tài khoản/quyền tại database, StudentId từ claim, phiên bản dữ liệu/roster/revision audit và lỗi form cũ. Người ngoài nhóm và người mới được mời chưa được xem roster riêng. Razor encode nội dung; giao diện giữ layout Gentelella, navy–mint, biểu mẫu có nhãn/lỗi và bố cục responsive.
- Khi Admin chuyển đợt sang `InProgress`, kiểm tra nhóm có sĩ số hợp lệ và đúng một đại diện đang hoạt động, cùng khoa; nhóm rỗng chỉ còn lịch sử được bỏ qua. Không xét học lực trong bước này. `RequireRepresentativeAsync` là guard dùng lại cho phần nộp báo cáo sau này, chưa tạo chức năng nộp bài.

### File liên quan

- Service: [ThesisGroupService.cs](Features/Thesis/Services/ThesisGroupService.cs), [ThesisGroupRules.cs](Features/Thesis/Services/ThesisGroupRules.cs), [ThesisEligibilityPolicy.cs](Features/Thesis/Services/ThesisEligibilityPolicy.cs).
- MVC: [StudentThesisGroupsController.cs](Features/Student/Controllers/StudentThesisGroupsController.cs), [ThesisGroupViewModels.cs](Features/Thesis/ViewModels/ThesisGroupViewModels.cs), `Views/ThesisGroups/`, `wwwroot/css/thesis-groups.css`, `wwwroot/js/thesis-groups.js`.
- Tích hợp: [Program.cs](Program.cs), [sidebar](Views/Shared/_DashboardSidebar.cshtml), [ThesisRoundService.cs](Features/Thesis/Services/ThesisRoundService.cs). Giữ nguyên các chỉnh sửa có sẵn ngoài phạm vi; không đổi entity, DbContext scaffold, schema hoặc dependency ứng dụng.
- Bộ kiểm tra: ThesisGroups.Checks (tham chiếu lịch sử ngoài gói Git) và project console tương ứng; tái sử dụng TestApp/Checks và dependency kiểm tra hiện có từ Stage1.Checks.

### Kết quả kiểm tra thực tế

Chạy từ workspace `F:\DO_AN_TOT_NGHIEP`, dùng output riêng để không dừng phiên website có sẵn:

```powershell
dotnet restore tests/ThesisGroups.Checks/ThesisGroups.Checks.csproj --artifacts-path .qa/thesis-groups-20261121/artifacts --ignore-failed-sources -p:NuGetAudit=false --nologo
dotnet build tests/ThesisGroups.Checks/ThesisGroups.Checks.csproj --artifacts-path .qa/thesis-groups-20261121/artifacts --no-restore --nologo -v minimal
dotnet .qa/thesis-groups-20261121/artifacts/bin/ThesisGroups.Checks/debug/ThesisGroups.Checks.dll
```

| Kiểm tra | Kết quả cuối |
| --- | --- |
| Build ứng dụng/Razor và runner nhóm tại output riêng | Exit 0; 0 warning, 0 error |
| ThesisGroups.Checks, SQLite RAM/TestServer | Exit 0; Passed: 97, Failed: 0, Skipped: 0 |
| Hồi quy ThesisRounds.Checks trên code hiện tại | Build exit 0, 0 warning/error; runner exit 0; Passed: 97, Failed: 0, Skipped: 0 |

Đây là số assertion, gồm cả đăng nhập chuẩn bị phiên, không phải số quy trình độc lập. Bộ nhóm đã kiểm tra quyền/CSRF, khác khoa/khác nhóm, trường giả, nhóm một người, mời/nhận/từ chối/mời lại, thiếu GPA và tín chỉ 0 vẫn lập nhóm, khác ngành/lớp/khóa trong cùng khoa, sĩ số khi nhận lời, form cũ, chuyển/rời đại diện, rollback khi audit lỗi, hai yêu cầu tạo nhóm cạnh tranh, biên hết hạn, guard khi bắt đầu thực hiện và giữ nguyên toàn bộ hồ sơ sinh viên/role fixture. Ngưỡng học lực minh họa chỉ xuất hiện trong kiểm tra RAM của policy, không phải quy định của trường.

Restore ban đầu trong sandbox bị chặn khóa NuGet ngoài workspace; restore với quyền đã cấp thành công. Build output mặc định gặp apphost đang được phiên ứng dụng có sẵn sử dụng; chuyển sang output riêng và không dừng tiến trình đó. Hai lỗi thiết lập scope/options trong runner mới đã được sửa trước kết quả cuối ở trên.

**Còn chờ:** kiểm chứng khóa/transaction trên SQL Server thử được cho phép và kiểm tra trực quan bằng trình duyệt; SQLite không chứng minh hành vi khóa native SQL Server. Đăng ký nguyện vọng, kiểm tra học lực tại endpoint đó và tích hợp guard khi nộp báo cáo là nhiệm vụ sau; không mở rộng trong lượt này. Không tự đánh dấu nghiệm thu thay chủ dự án.

Hai runner đã kết thúc và dispose TestServer; không mở TCP website kiểm thử. Không truy cập/ghi SQL Server chính, sửa dữ liệu K63, chạy seed/migration hoặc stage/commit/push. Hai README được cập nhật riêng, không chép đè toàn bộ bản còn lại.

## Giai đoạn 3 — Đề xuất và xét duyệt đề tài — 21/11/2026

**Đã triển khai và kiểm thử kỹ thuật luồng Giảng viên đề xuất → Admin từ chối → Giảng viên chỉnh sửa/gửi lại → Admin duyệt.** Chưa hoàn thành toàn bộ Giai đoạn 3; các mục đã làm được tách riêng và tích trong checklist phía dưới theo yêu cầu chủ dự án.

### Quy tắc đã chốt trong phiên này

- Giảng viên tạo/sửa/gửi lại đề xuất của mình khi đợt thuộc cùng khoa còn Draft và now < TopicProposalEnd. Đề tài gửi lên luôn là Pending; không nhận người đề xuất, trạng thái, ghi chú hoặc thời gian tạo do form tự quyết định.
- Admin phải xét duyệt xong **trước RegistrationStart**: đúng giờ bắt đầu đăng ký và sau đó đều bị chặn tại server, kể cả đợt chưa được chuyển sang Open. Admin được duyệt sau hạn đề xuất nếu vẫn trước giờ bắt đầu đăng ký.
- Chỉ xét duyệt đề tài Pending. Từ chối bắt buộc có lý do (tối đa 500 ký tự); giảng viên được sửa đề tài Rejected và gửi lại Pending trước hạn đề xuất. Giữ ghi chú gần nhất và lịch sử quyết định trong audit.
- Dùng cột có sẵn ThesisTopics.DepartmentHeadNote làm ghi chú xét duyệt của Admin; không tạo vai trò thứ năm hoặc sửa schema.
- Chỉ tiêu đề tài: MaxGroupCount >= 1; 1 <= MaxStudentsPerGroup <= MaxGroupSize của đợt. Duyệt kiểm tra lại giảng viên hoạt động/có quyền/cùng khoa. Đề tài Approved không được giảng viên sửa hoặc gửi lại quyết định duyệt qua POST.
- Có CSRF, kiểm tra quyền/sở hữu ở server, chống gửi trùng tên trong cùng giảng viên/đợt, phiên bản gồm dữ liệu đề tài/đợt và revision audit. Transaction giữ đề tài và audit cùng thành công/rollback; SQL Server có khóa đợt UPDLOCK/HOLDLOCK.
- Bảo vệ liên kết khi sửa Draft: đợt đã có đề tài không được chuyển khoa; không giảm sĩ số nhóm xuống dưới mức của đề tài Approved. Khóa cùng bản ghi đợt với luồng đề xuất/xét duyệt.
- Thời gian xử lý bằng clock UTC hiện có, giao diện hiển thị UTC+7. Không tự thêm điều kiện lịch phải nằm trọn trong học kỳ.

### Giao diện và file

- Giảng viên: /Lecturer/ThesisTopics — danh sách đề xuất của mình, tìm/lọc/phân trang 20 bản ghi, chi tiết, tạo/sửa/gửi lại và đọc phản hồi.
- Admin: /Admin/ThesisTopics — xem đề xuất giảng viên, tìm/lọc/phân trang, chi tiết và duyệt/từ chối kèm ghi chú. Đường dẫn cũ /Admin/Dashboard/Theses chuyển sang luồng mới.
- Giữ Gentelella, navy/mint, thẻ trắng, bố cục responsive và trạng thái rỗng thật. Menu P3 đã sửa: chỉ đánh dấu đúng Tổng quan/Đợt khóa luận/Đề tài theo trang đang mở.
- Mới: Features/Thesis/Services/ThesisTopicService.cs; Models/ViewModels/ThesisTopicViewModels.cs.
- Mới: Controllers/{ThesisTopicControllerBase,LecturerThesisTopicsController}.cs; Areas/Admin/Controllers/ThesisTopicsController.cs.
- Mới: Views/ThesisTopics/{Index,Form,Details,_Feedback}.cshtml; wwwroot/css/thesis-topics.css; wwwroot/js/thesis-topics.js.
- Sửa bổ sung: Features/Thesis/Services/ThesisRoundService.cs; Program.cs; Views/Shared/_DashboardSidebar.cshtml; Areas/Admin/Controllers/DashboardController.cs.
- Mới: ../../tests/ThesisTopics.Checks/{ThesisTopics.Checks.csproj,Program.cs,BrowserHost.cs,browser-checks.cjs}. Tests vẫn nằm ngoài Git root ứng dụng theo cấu trúc workspace hiện có.
- Cập nhật riêng README workspace và README Git root; giữ các nội dung riêng và thay đổi có sẵn. Không đổi entity/DbContext, SQL script hoặc dependency trong tác vụ đề tài.

### Kiểm tra thực tế

Chạy từ workspace F:/DO_AN_TOT_NGHIEP:

| Lệnh | Kết quả |
| --- | --- |
| dotnet run --project ./tests/ThesisTopics.Checks/ThesisTopics.Checks.csproj --no-restore | Exit 0; Passed: 129, Failed: 0, Skipped: 0. |
| dotnet run --project ./tests/ThesisRounds.Checks/ThesisRounds.Checks.csproj --no-restore | Exit 0; Passed: 97, Failed: 0, Skipped: 0; hồi quy đợt khóa luận sau bổ sung liên kết đề tài. |
| node ./tests/ThesisTopics.Checks/browser-checks.cjs | Exit 0; Passed: 43, Failed: 0, Skipped: 0. |
| dotnet build ./DO_AN_TOT_NGHIEP.slnx --no-restore --nologo -v:q | Exit 0; 0 cảnh báo, 0 lỗi. |
| dotnet build ./DO_AN_TOT_NGHIEP.slnx --no-restore --nologo -v:q -c Release | Exit 0; 0 cảnh báo, 0 lỗi. |

129 assertion kiểm tra quyền bốn vai trò/khách và service, CSRF, sửa sai chủ sở hữu/cross-faculty, form giả trạng thái/người đề xuất, validation/chỉ tiêu, tạo trùng, stale form sau chỉnh sửa cùng giá trị, lý do từ chối, gửi lại, Approved chỉ đọc, audit/rollback tạo và duyệt, hai Admin xét đồng thời chỉ một kết quả/audit, biên hạn đề xuất và trước/đúng/sau RegistrationStart, bảo vệ khoa/sĩ số đợt, tìm/lọc/phân trang và bảo toàn dữ liệu tài khoản/học tập fixture.

43 assertion Chrome kiểm tra toàn luồng đề xuất → từ chối → gửi lại → duyệt, ghi chú bắt buộc, giới hạn sĩ số, đúng menu, bố cục 1440/768/390/320 px và không có lỗi JavaScript/tài nguyên. Cầu nối chỉ tới SQLite RAM/TestServer đã dừng, cổng kiểm thử 64698 được giải phóng; không lưu ảnh chụp hoặc báo cáo riêng.

Skills áp dụng: aspnet-core (MVC/security), ui-ux-pro-max (giao diện/accessibility/responsive) và run-tests cùng overlay dự án.

**Còn chờ:** điều kiện tham gia GPA/tín chỉ, nhóm/đại diện, nguyện vọng, ghép, phân công/hạn mức giảng viên thực tế, tiến độ và bài nộp. Chỉ tiêu đề tài hiện không tự phân công nhóm hoặc thay hạn mức do Admin cấp. Chưa kiểm chứng native SQL Server/concurrency SQL hoặc nghiệm thu tổng thể thay chủ dự án. Không truy cập database chính/318 K63, chạy migration/seed, sửa dữ liệu tài khoản đang có hoặc stage/commit/push.


## Hoàn thiện Profile bốn vai trò và upload ảnh đại diện — 21/11/2026

Đã triển khai giao diện và thao tác hồ sơ cho Admin, Student, Lecturer, Employer. Giữ bố cục Sinh viên làm mẫu: ảnh bìa navy/mint, avatar tròn, thẻ trắng, liên hệ và bảo mật; ba vai trò còn lại hiển thị dữ liệu từ entity hiện có. Không thêm cột SQL, không thay nghiệp vụ khóa luận hoặc luồng xét duyệt doanh nghiệp.

| Vai trò | Thông tin tự chỉnh sửa |
| --- | --- |
| Admin | Số điện thoại và ảnh đại diện. |
| Student | Số điện thoại, kỹ năng và ảnh đại diện; giữ thẻ thông tin học tập hiện có. |
| Lecturer | Số điện thoại và ảnh đại diện; xem mã, khoa, học vị, chuyên môn, cả hai hạn mức (kể cả 0). |
| Employer | Điện thoại, người/chức vụ liên hệ, website HTTP/HTTPS, mô tả và ảnh đại diện. |

Họ tên/email đăng nhập, vai trò, mã sinh viên/giảng viên, thông tin học tập, hạn mức, định danh và trạng thái xác minh doanh nghiệp chỉ đọc tại Profile. Server lấy tài khoản từ phiên đăng nhập, áp dụng whitelist theo quyền thực tế, không tin UserId/AvatarUrl hoặc trường quản trị gửi thêm từ form. Các nút chỉnh sửa/đổi mật khẩu có ở cả bốn vai trò; đổi mật khẩu vẫn theo luồng hiện có.

### Ảnh đại diện

- Nhận JPG/JPEG, PNG, WebP từ 1 byte đến 2 MB; kiểm tra tên, MIME, định dạng giải mã, giới hạn đọc stream và kích thước tối đa 4096 × 4096 pixel ở server. Không nhận SVG, tên chứa đường dẫn, ảnh hỏng hoặc định dạng giả.
- Dùng [SkiaSharp 4.155.0](https://www.nuget.org/packages/SkiaSharp/4.155.0) để giải mã pixel thực tế, áp dụng hướng EXIF của ảnh điện thoại, chuẩn hóa PNG tối đa 512 × 512 và loại bỏ metadata/payload gốc. Đây là dependency mới phục vụ upload; các package ứng dụng khác giữ nguyên khai báo.
- Chọn ảnh, xem trước, Lưu ảnh/Hủy; thông báo lỗi và trạng thái rõ ràng, có hỗ trợ bàn phím. Đã bỏ thông báo Student chưa hỗ trợ thay ảnh.
- Mặc định lưu tại App_Data/Avatars ngoài wwwroot; có thể cấu hình Account:AvatarDirectory, từ chối thư mục nằm trong wwwroot. Users.AvatarUrl lưu khóa riêng dạng avatars/{userId}/{guid}.png, không dùng tên file người dùng gửi.
- GET /Account/Avatar chỉ phục vụ ảnh của phiên hiện tại, no-store và nosniff; có ảnh mặc định/fallback. POST upload có CSRF và giới hạn multipart. Ảnh cũ chỉ được dọn sau commit; lỗi transaction dọn file mới và giữ ảnh cũ. Không xóa các ảnh tĩnh cũ ngoài vùng file do chức năng này sở hữu.

### File liên quan

Đường dẫn dưới đây tính từ Git root ứng dụng:

- Features/Account/Controllers/AccountController.cs; Features/Account/ViewModels/AccountViewModels.cs; Program.cs; DoAnTotNghiep.csproj.
- Mới: Features/Account/Services/AccountProfileService.cs; Services/PrivateAvatarFiles.cs.
- Features/Account/Views/Account/Profile.cshtml, EditProfile.cshtml, _StudentProfile.cshtml; mới: _RoleProfile.cshtml, _ProfileAvatar.cshtml, _AvatarUpload.cshtml, _ProfileFeedback.cshtml trong cùng thư mục.
- wwwroot/css/student-profile.css; wwwroot/js/student-profile.js.
- Mới: ../../tests/Profile.Checks/{Profile.Checks.csproj,Program.cs,BrowserHost.cs,browser-checks.cjs}. Bộ kiểm tra nằm ngoài Git root ứng dụng, theo cấu trúc tests hiện có của workspace.
- Cập nhật riêng README workspace và README Git root, giữ nội dung/lịch sử riêng; không sửa các thay đổi chưa commit có sẵn của chủ dự án.

### Kết quả thực tế

Các lệnh chạy từ workspace F:\DO_AN_TOT_NGHIEP:

| Lệnh | Kết quả |
| --- | --- |
| dotnet run --project .\tests\Profile.Checks\Profile.Checks.csproj --no-restore | Exit 0; Passed: 155, Failed: 0, Skipped: 0. |
| node .\tests\Profile.Checks\browser-checks.cjs | Exit 0; Passed: 96, Failed: 0, Skipped: 0; Chrome headless. |
| dotnet run --project .\tests\Stage1.Checks\Stage1.Checks.csproj --no-restore | Exit 0; Passed: 241, Failed: 0, Skipped: 0; hồi quy tài khoản/phân quyền/xét duyệt. |
| dotnet build .\DO_AN_TOT_NGHIEP.slnx --no-restore --nologo -v:q | Exit 0; 0 cảnh báo, 0 lỗi. |
| dotnet build .\DO_AN_TOT_NGHIEP.slnx --no-restore --nologo -v:q -c Release | Exit 0; 0 cảnh báo, 0 lỗi. |
| git diff --check tại Git root | Exit 0; không có lỗi whitespace. |

155 assertion kiểm tra cả bốn Profile/edit, ba định dạng ảnh cho từng vai trò, CSRF/khách chưa đăng nhập, overposting/nhắm tài khoản khác, trường chỉ đọc, URL website không an toàn, SVG/ảnh giả/hỏng/tên traversal/quá 2 MB/quá kích thước, loại payload, EXIF và rollback hồ sơ/ảnh khi ghi database thất bại. So sánh dữ liệu được bảo vệ trong fixture trước/sau; doanh nghiệp mất quyền khi chuyển về Pending và không thể tự duyệt qua Profile.

96 assertion Chrome kiểm tra màu mẫu, avatar tròn, vị trí thẻ/không tràn ngang tại 1440/768/390/320 px, preview/Hủy, báo lỗi SVG/quá dung lượng, upload thực tế, lưu chỉnh sửa và không có lỗi JavaScript/tài nguyên. Cầu nối loopback chỉ tới SQLite RAM/TestServer đã dừng; cổng cuối 59968 đã giải phóng. Không lưu ảnh chụp hay báo cáo riêng.

Skills áp dụng: aspnet-core (MVC và security-and-identity), ui-ux-pro-max (UX/accessibility/responsive, tìm kiếm cục bộ về lỗi form/upload), run-tests và overlay dự án.

**Giới hạn:** chưa kiểm thử với dữ liệu SQL Server thực tế hoặc thao tác người dùng thủ công trên thiết bị thật; các phép thử ghi chỉ dùng SQLite RAM và thư mục tạm riêng đã dọn. Không truy cập database chính/318 sinh viên K63, chạy seed/migration, đổi schema hoặc tài khoản đang có. Chưa đánh dấu nghiệm thu tổng thể thay chủ dự án. Không stage/commit/push.


## Tiếp nhận bàn giao và sửa điều kiện mở đợt khóa luận — 21/11/2026

Đã kiểm tra nhanh theo bản bàn giao và hoàn thành phần còn thiếu của `Draft → Open`: server chỉ cho mở khi `RegistrationStart <= now < RegistrationEnd`, có ngày bảo vệ và lịch hợp lệ. Dùng clock UTC hiện có và quy đổi giờ Việt Nam UTC+7; không bổ sung ràng buộc toàn bộ lịch trong học kỳ.

- File sửa: `Features/Thesis/Services/ThesisRoundService.cs`, `../../tests/ThesisRounds.Checks/Program.cs` và mục ghi nhận này trong hai README. Giữ nguyên các thay đổi chưa commit đã có.
- Sửa assertion từng chấp nhận mở sớm; bổ sung ca trước giờ bắt đầu, trước 1 giây, đúng giờ bắt đầu, đúng/sau hạn kết thúc, thiếu ngày bảo vệ trong thời gian đăng ký và bảo toàn trạng thái/audit khi bị từ chối.
- Kiểm tra thực tế từ workspace: `dotnet run --project .\tests\ThesisRounds.Checks\ThesisRounds.Checks.csproj --no-restore` exit **0**, **Passed: 97, Failed: 0, Skipped: 0** bằng SQLite RAM/TestServer. Chưa kiểm thử browser/native SQL Server; chưa nghiệm thu toàn bộ Giai đoạn 3.
- Build sau sửa: `dotnet build .\DO_AN_TOT_NGHIEP.slnx --no-restore --nologo -v:q` exit **0**, **0 cảnh báo, 0 lỗi**; `git diff --check` không phát hiện lỗi whitespace.
- Khi tiếp nhận: nhánh `main`, HEAD `92539de`; Git có 4 file tracked đã sửa (`AGENTS.md`, `Program.cs`, `README.md`, sidebar) và 7 file mới của ThesisRounds chưa tracked; index trống. Các file kiểm tra và README workspace nằm ngoài Git root ứng dụng.
- Còn chờ: P3 sidebar đánh dấu đồng thời Tổng quan/Đợt khóa luận; Profile ba vai trò ngoài Student còn đơn giản, upload avatar chưa triển khai. Profile chờ tác vụ riêng theo bản bàn giao.
- Skills áp dụng: `aspnet-core` (MVC), `run-tests` và overlay dự án. Không truy cập database chính, seed, migration, đổi dependency, stage/commit/push hoặc khởi chạy website qua TCP.

## Sửa phiên đăng nhập khi clock kiểm thử khóa luận nhảy nhiều ngày — 21/11/2026

**Bộ ThesisRounds.Checks gốc đã chạy hết: Passed: 88, Failed: 0, Skipped: 0, exit 0.** Chỉ khắc phục phiên trong harness; chưa nghiệm thu Giai đoạn 3 vì vẫn còn kỳ vọng mở đợt sớm trái nghiệp vụ đã chốt.

- **Nguyên nhân:** TestApp dùng ChecksClock chung cho nghiệp vụ và xác thực. Cookie thật của ứng dụng có hạn 2 giờ, SlidingExpiration=false; hai lần nhảy đến hạn đăng ký và ngày bảo vệ khiến phiên Admin cũ hết hạn. Lượt P2 trước dừng ở 71/1/0 khi GET danh sách bị chuyển về Login, trước khi gửi POST kiểm tra mốc thời gian.
- **Sửa tối thiểu:** chỉ thêm hai dòng tại `tests/ThesisRounds.Checks/Program.cs:108` và `:114`. Sau mỗi lần tăng clock dài, gọi `Checks.LoginInto(admin, "admin")` rồi kiểm tra đăng nhập thành công. Dùng lại chính HttpClient của Admin và luồng đăng nhập cookie/CSRF bằng mật khẩu fixture hiện hành; không giả claims hoặc bỏ qua authentication.
- Clock vẫn ở đúng mốc đã tăng: giữ kiểm tra tại **đúng hạn đăng ký**, sau hạn **1 giây**, trước ngày bảo vệ và **00:00 giờ Việt Nam của ngày bảo vệ**. Không lùi clock để đăng nhập, không tăng thời hạn cookie trong test hoặc ứng dụng thật.
- Giữ nguyên toàn bộ assertion/fixture trước đó, helper FormUrlEncodedContent và test kiểm tra quyền. Số 88 gồm 86 assertion hiện có và 2 assertion đăng nhập lại được thêm trong lượt này. Không thay TestApp/Checks dùng chung, Controller, Service, giao diện, csproj/package hoặc cấu hình bảo mật.

### Kết quả kiểm tra thực tế

Chạy từ workspace `F:\DO_AN_TOT_NGHIEP`:

| Lệnh | Kết quả |
| --- | --- |
| `dotnet run --project .\tests\ThesisRounds.Checks\ThesisRounds.Checks.csproj --no-restore` | Exit **0**; **Passed: 88, Failed: 0, Skipped: 0**; chạy hết bộ gốc bằng SQLite RAM/TestServer. |
| `dotnet build .\DO_AN_TOT_NGHIEP.slnx --no-restore --nologo` | Exit **0**, **0 cảnh báo, 0 lỗi**. |

Lần này bộ gốc đã đi qua toàn bộ các bước trước đây chưa chạy hết: biên hạn đăng ký, chuyển InProgress/Defense/Closed, không mở lại Closed, tìm/lọc/phân trang, kiểm tra Admin tại Service và rollback khi ghi audit lỗi, bảo toàn hồ sơ sinh viên fixture, không tạo đề tài/nhóm/nguyện vọng/mốc. Trigger mô phỏng lỗi chỉ nằm trong SQLite RAM; không thực thi SQL trên database chính. Không chạy lại các bộ không liên quan sau khi các kiểm tra trên đạt.

### Lỗi nghiệp vụ và giới hạn còn giữ nguyên

**Assertion tại dòng 100 vẫn mong Open thành công trước RegistrationStart** (fixture đặt ngày bắt đầu đăng ký sau hiện tại hai ngày), trái quy tắc đã chốt: **Admin không được mở đợt trước thời điểm bắt đầu đăng ký**. Nhánh Open của `source/DoAnTotNghiep/Features/Thesis/Services/ThesisRoundService.cs:139–143` hiện kiểm tra ngày bảo vệ tồn tại và chưa hết hạn đăng ký, chưa kiểm tra now >= RegistrationStart. Assertion này thực tế vẫn đạt theo code hiện tại; không tự đổi kỳ vọng, fixture hoặc sửa nghiệp vụ trong lượt khắc phục phiên.

Quy tắc **phải có ngày bảo vệ hợp lệ trước khi mở đợt** tiếp tục được ghi nhận; các ca hiện có về thiếu ngày bảo vệ/ngày bảo vệ cùng ngày kết thúc đăng ký đều đạt. Kết quả bộ hiện hành không thay thế việc cập nhật các ca theo quy tắc Open mới. P3 menu, vấn đề lịch/học kỳ và kiểm thử native SQL Server/browser vẫn chưa xử lý.

Đã đọc AGENTS và áp dụng **aspnet-core** (TestServer/xác thực) cùng **run-tests** và overlay dự án. Không cài Skill hoặc đổi dependency. Phạm vi đối chiếu cục bộ 300 file và bản test trước sửa nằm tại `.qa/thesis-rounds-session-20261121/`; chỉ thêm hai dòng harness và cập nhật riêng hai README, giữ lịch sử/nội dung riêng có sẵn và không thay dấu nghiệm thu/checklist. Không truy cập SQL Server, chạy seed/backup/migration hoặc thay đổi dữ liệu K63. Runner đã kết thúc, TestServer dispose, không mở cổng website. Không stage/commit/push; dừng để chủ dự án kiểm tra.

## Sửa P2: helper POST của bộ ThesisRounds.Checks gốc — 21/11/2026

**Đã sửa sáu lỗi biên dịch CS1503; bộ kiểm thử gốc chạy được nhưng chưa đạt toàn bộ: Passed: 71, Failed: 1, Skipped: 0. Chưa nghiệm thu Giai đoạn 3.** Lượt này chỉ sửa helper kiểm thử; không sửa Controller, Service, nghiệp vụ, database hoặc giao diện.

- File code hiện có duy nhất sửa: `tests/ThesisRounds.Checks/Program.cs:151`. Helper `WithToken` giữ dictionary và CSRF đầu vào, đổi kiểu trả về thành `FormUrlEncodedContent` và trả `new(values)`, đúng `HttpContent` mà HttpClient.PostAsync yêu cầu. Giữ nguyên sáu caller và toàn bộ kỳ vọng/assertion.
- Trước sửa đã chạy `dotnet build .\tests\ThesisRounds.Checks\ThesisRounds.Checks.csproj --no-restore --nologo`: exit **1**, đúng **6 CS1503** tại dòng 88/90/92/101/104/148; đây là lỗi build, không phải sáu test assertion thất bại.
- Sau sửa chạy bộ **gốc**, không dùng bản sao audit: `dotnet run --project .\tests\ThesisRounds.Checks\ThesisRounds.Checks.csproj --no-restore`: exit **1**, **Passed: 71, Failed: 1, Skipped: 0**. Các lỗi CS1503 đã hết. Runner dừng sớm, nên con số Skipped=0 do runner in không chứng minh các assertion sau điểm dừng đã được chạy.

### Lỗi còn lại sau khi bộ gốc biên dịch được

1. **Runner dùng phiên đã hết hạn sau khi tăng clock.** Tại `Program.cs:107`, clock nhảy tới hết hạn đăng ký (hơn ba ngày sau thời điểm đăng nhập). Lời gọi ở dòng 108 đi vào `Status` dòng 147, nhưng GET danh sách nhận **302**; GetStringAsync ném HttpRequestException trước khi gửi POST kiểm tra biên thời gian. Ứng dụng hiện đặt cookie **2 giờ**, SlidingExpiration=false (`source/DoAnTotNghiep/Program.cs:59–60`); TestApp dùng cùng ChecksClock cho TimeProvider của ứng dụng/xác thực. Probe riêng `SessionProbe` tái hiện GET trước tăng clock = **200**, sau tăng khoảng **72 giờ** = **302 → /Account/Login**, exit **0**. Đây là lỗi tổ chức phiên trong bộ kiểm thử, chưa phải bằng chứng điều kiện InProgress tại đúng hạn bị xử lý sai. Chưa tự sửa đăng nhập lại hoặc thời hạn cookie; các bước từ kiểm tra biên hết hạn trở đi của bộ gốc chưa hoàn tất.

2. **Kỳ vọng mở trước lịch không còn đúng với nghiệp vụ đã chốt.** Fixture đặt RegistrationStart ở hai ngày sau hiện tại (dòng 60), nhưng dòng 100 vẫn mong Open thành công ngay và assertion này thực tế **đạt**. Nhánh Open trong `ThesisRoundService.cs:139–143` chỉ yêu cầu có ngày bảo vệ và chưa hết RegistrationEnd, chưa kiểm tra now >= RegistrationStart. Vì vậy bộ gốc đang chấp nhận hành vi trái quy tắc mới “Admin không được mở đợt trước thời điểm bắt đầu đăng ký”. Không thay assertion, fixture hoặc Service trong nhiệm vụ P2; phải xử lý riêng theo nghiệp vụ đã chốt.

Các ca từ chối lịch nhập sai/ngày bảo vệ cùng ngày kết thúc đăng ký, mở thiếu ngày bảo vệ, bỏ bước và InProgress quá sớm đã đạt trước điểm dừng. Chưa kết luận bộ gốc đã kiểm chứng đầy đủ các mốc Defense/Closed hoặc rollback/phân trang phía sau điểm dừng. P3 menu, vấn đề lịch/học kỳ và các giới hạn native SQL Server vẫn giữ nguyên, chưa sửa.

### Build và hồi quy thực tế

Các lệnh từ workspace `F:\DO_AN_TOT_NGHIEP`; mọi runner dưới đây chỉ dùng SQLite RAM/TestServer, không truyền cờ SQL hoặc chạy browser-host:

| Lệnh | Kết quả |
| --- | --- |
| `dotnet build .\DO_AN_TOT_NGHIEP.slnx --no-restore --nologo` | Exit **0**, **0 cảnh báo, 0 lỗi**. |
| `dotnet run --project .\tests\ThesisRounds.Checks\ThesisRounds.Checks.csproj --no-restore` | **Passed: 71, Failed: 1, Skipped: 0**, exit **1**; bộ gốc dừng vì phiên hết hạn như trên. |
| `dotnet run --project .\tests\Stage1.Checks\Stage1.Checks.csproj --no-restore` | **Passed: 241, Failed: 0, Skipped: 0**, exit **0**. |
| `dotnet run --project .\tests\Stage2.Checks\Stage2.Checks.csproj --no-restore` | **Passed: 109, Failed: 0, Skipped: 0**, exit **0**. |
| `dotnet run --project .\tests\EmployerAccess.Checks\EmployerAccess.Checks.csproj --no-restore` | **Passed: 55, Failed: 0, Skipped: 0**, exit **0**. |
| `dotnet run --project .\.qa\thesis-rounds-p1-20261121\ThesisRoundsP1.Checks.csproj --no-restore` | **Passed: 111, Failed: 0, Skipped: 0**, exit **0**; bộ P1 riêng, không cộng vào số bộ gốc. |
| `dotnet run --project .\.qa\thesis-rounds-p2-20261121\SessionProbe.csproj --no-restore` | Exit **0**; xác minh riêng chuyển về Login sau tăng clock, không thay hoặc làm cho bộ gốc vượt qua điểm lỗi. |

Đã dùng **aspnet-core** (MVC/TestServer) và **run-tests** cùng overlay dự án; không thêm framework/adapter kiểm thử, không đổi dependency ứng dụng hoặc cài Skill. Restore chỉ phục hồi dependency đã có cho probe riêng. Không chạy StudentAccounts.Checks chế độ SQL, browser hoặc native SQL Server trong lượt này. Chỉ xác nhận hồi quy đúng các bộ liệt kê.

Bằng chứng cục bộ ở `.qa/thesis-rounds-p2-20261121/`: bản Program trước sửa, fingerprint phạm vi 300 file, SessionProbe và kết quả xác minh. Các README được bổ sung riêng, giữ nội dung cũ và khác biệt có sẵn; không đổi dấu nghiệm thu/checklist. Không truy cập SQL Server, không sửa SQL/script/schema, không chạy seed/backup/migration hoặc tác động dữ liệu K63. Các runner kết thúc và TestServer đã dispose; không mở cổng website. Không stage, commit hoặc push. Dừng để chủ dự án kiểm tra.

## Sửa P1: trả lỗi chuyển trạng thái đợt khóa luận — 21/11/2026

**Đã sửa riêng nhánh render lỗi POST SetStatus; chờ chủ dự án kiểm tra.** File ứng dụng duy nhất sửa trong lượt này: `source/DoAnTotNghiep/Areas/Admin/Controllers/ThesisRoundsController.cs:81–82`. Không thay các dấu nghiệm thu hoặc kết quả lịch sử bên dưới.

- **Nguyên nhân:** gọi trực tiếp `Index(search, status, page)` không thay action hiện tại của MVC. `Index` trả `View(model)` không chỉ tên nên khi thực thi từ POST SetStatus, MVC tìm View SetStatus không tồn tại và trả 500.
- **Bản sửa:** cuối nhánh thất bại gọi lại `rounds.ListAsync(Actor, search, status, page)` rồi trả `View(nameof(Index), model)`; giữ cách xử lý ThesisRoundRuleException khi tải danh sách. Không sửa GET Index, nhánh thành công, View/ViewModel, Service, validation, transaction, quyền hoặc CSRF. Không clear ModelState hoặc redirect nhánh lỗi, nên giữ thông báo và mã 409/422; danh sách, khoa/học kỳ, bộ lọc/trang, phiên bản hiện tại và biểu mẫu CSRF được nạp đầy đủ.
- **Tái hiện trước sửa:** bộ độc lập `ThesisRoundsP1.Checks` trong `.qa/thesis-rounds-p1-20261121/` dừng với **Passed: 2, Failed: 1, Skipped: 0**, exit 1: bỏ bước trạng thái mong đợi HTTP 409 nhưng thực tế 500.
- **Build sau sửa:** từ workspace chạy `dotnet build .\DO_AN_TOT_NGHIEP.slnx --no-restore --nologo`: exit **0**, **0 cảnh báo, 0 lỗi**.
- **Kiểm thử sau sửa:** `dotnet run --project .\.qa\thesis-rounds-p1-20261121\ThesisRoundsP1.Checks.csproj --no-restore`: exit **0**, **Passed: 111, Failed: 0, Skipped: 0**. Đây là bộ P1 riêng, liên kết TestApp/Checks hiện có, dùng SQLite RAM/TestServer và cookie/CSRF fixture thật; không phải bộ ThesisRounds.Checks gốc.
- **Phạm vi 111 assertion:** bỏ bước/trạng thái không hợp lệ/lặp trạng thái/mở lại Closed; thiếu ngày bảo vệ, InProgress/Defense quá sớm; thiếu Version/Decision/cả hai; gửi lại form đã cũ sau một lần đổi trạng thái thành công; lỗi ghi audit giả lập để xác minh rollback; Student/Lecturer/Employer có CSRF hợp lệ vẫn bị từ chối, khách bị từ chối và thiếu CSRF trả 400. Mỗi ca lỗi nghiệp vụ xác nhận đúng HTTP 409/422, ModelState hiện trên Index, các dòng/khoa/học kỳ cùng bộ lọc P1/Draft/trang 2 còn đầy đủ, token hiện tại và no-store được giữ; fingerprint **toàn bộ dữ liệu bảng SQLite và sqlite_sequence không đổi** sau thất bại. Có ca thành công đối chứng để xác nhận PRG vẫn hoạt động.
- Trigger lỗi chỉ tồn tại trong SQLite RAM của runner và được dọn tại đó; không kết nối SQL Server, không sửa SQL script/schema hoặc dữ liệu chính, không chạy seed/backup/migration, không tác động 318 tài khoản K63. TestServer đã dispose, runner kết thúc; không mở cổng website.
- **Skills đã áp dụng:** aspnet-core (MVC và TestServer), run-tests cùng overlay dự án. Restore đúng dependency có sẵn của bộ kiểm tra riêng; không đổi csproj/package ứng dụng hoặc cài Skill.
- **Phần còn lại giữ nguyên:** P2 gồm 6 CS1503 trong bộ `tests/ThesisRounds.Checks`, P3 menu đánh dấu hai mục và quan sát về lịch/học kỳ. Không sửa hoặc tuyên bố bộ gốc đã đạt; chưa kiểm thử native SQL Server hoặc browser trong lượt này.
- **Ghi nhận chính thức cho nhiệm vụ tiếp theo:** Admin **không được mở đợt trước thời điểm bắt đầu đăng ký**; **ngày bảo vệ hợp lệ phải được thiết lập trước khi mở đợt**. Chưa mở rộng sửa hai quy tắc trong lượt P1 này; nhánh Service hiện có được giữ nguyên. Quy tắc Open trước RegistrationStart còn chờ triển khai; kiểm tra thiếu ngày bảo vệ hiện có vẫn trả 422 và đã được kiểm thử.
- Cập nhật riêng mục này vào cả hai README, giữ nguyên khác biệt/nội dung cũ. Bộ chẩn đoán và bản Controller trước sửa lưu cục bộ tại `.qa/thesis-rounds-p1-20261121/`, nằm ngoài Git root ứng dụng. Không stage, commit hoặc push; dừng để chủ dự án kiểm tra.

## Audit tiếp nhận công việc Codex khác — 21/11/2026

**Kết luận lúc 16:31 (UTC+7): Giai đoạn 2 đã có batch TEST thực tế; phần quản lý đợt khóa luận đã được viết nhưng chưa đủ điều kiện nghiệm thu.** Ứng dụng build đạt; bộ kiểm thử khóa luận gốc không biên dịch, và công cụ chẩn đoán riêng tái hiện HTTP 500 khi chuyển trạng thái bị từ chối. Đây là audit, chưa sửa lỗi ứng dụng hoặc triển khai nghiệp vụ mới. Không thay các dấu nghiệm thu/checklist bên dưới.

### A. Thay đổi thực tế và phạm vi quy thuộc

Git root là `source/DoAnTotNghiep`. HEAD, nhánh main trên máy và main đọc trực tiếp từ GitHub đều là `92539dea879655fa5ab06e6bbbd37af69143abef` (20/11/2026 23:41:53 +07). Không có commit mới ngày 21/11 trong lịch sử nhánh này. Index trống; không có file tracked bị xóa. Chưa có chức năng khóa luận mới trên remote main này.

Trạng thái **đã có trước audit**, so với HEAD:

| Loại | File trong Git root | Nội dung |
| --- | --- | --- |
| Modified | `Program.cs` | Đăng ký scoped ThesisRoundService. |
| Modified | `Views/Shared/_DashboardSidebar.cshtml` | Thêm menu Đợt khóa luận. |
| Modified | `AGENTS.md` | Đổi quy ước bàn giao sang chủ dự án tự commit/push; không quy thuộc thay đổi hướng dẫn này cho một tài khoản Codex cụ thể. |
| Modified | `README.md` | Các ghi nhận kiểm tra/backup/seed Giai đoạn 2; trước audit chưa ghi nhận phần khóa luận mới. |
| Untracked | `Areas/Admin/Controllers/ThesisRoundsController.cs` | GET/POST danh sách, tạo, sửa, chuyển trạng thái. |
| Untracked | `Areas/Admin/Views/ThesisRounds/Index.cshtml` | Danh sách, tìm/lọc, phân trang và thao tác. |
| Untracked | `Areas/Admin/Views/ThesisRounds/Form.cshtml` | Biểu mẫu bản nháp và lịch. |
| Untracked | `Features/Thesis/ViewModels/ThesisRoundViewModels.cs` | Form, validation, danh sách và nhãn trạng thái. |
| Untracked | `Features/Thesis/Services/ThesisRoundService.cs` | Quyền, lịch, trạng thái, phiên bản biểu mẫu, transaction và audit. |
| Untracked | `wwwroot/css/thesis-rounds.css` | CSS có phạm vi, navy/mint, responsive. |
| Untracked | `wwwroot/js/thesis-rounds.js` | Focus lỗi, chặn bấm submit lặp và khôi phục nút khi quay lại trang. |

Ngoài Git root còn có `tests/ThesisRounds.Checks/{ThesisRounds.Checks.csproj,Program.cs}`, `.qa/thesis-rounds-20261121/inspect-readonly.ps1` và metadata; các công cụ/kết quả trong `.qa/stage2-main-preflight-20261121`, `.qa/stage2-handover-review-20261121`, `.qa/stage2-approved-apply-20261121`; hai SQL nháp `database/proposals/20261121_stage2_{backup,test_data}_DRAFT.sql`; README workspace và các artifact TEST riêng dưới App_Data. Những đường dẫn ngoài Git root không thể được đưa vào commit chỉ bằng Git tại project; chúng không được chứng minh bằng git diff của ứng dụng. Không có baseline Git toàn workspace để xác định mọi file ngoài Git đã sửa/xóa kể từ bàn giao.

Chưa đủ bằng chứng quy thuộc từng file cho một **tài khoản Codex**: Git không lưu danh tính phiên Codex và các file mới chưa commit. Nội dung, timestamp, manifest và nhật ký cục bộ phù hợp với công việc đã mô tả, nhưng không thay thế lịch sử phiên/phê duyệt. Không coi author Git của các commit cũ là bằng chứng nhận diện tài khoản Codex.

### B. SQL, backup, 31 dòng TEST và sáu PDF

- Đọc đúng `DESKTOP-MBJNK14 / DO_AN_TOT_NGHIEP`; chỉ SELECT/metadata. Không chạy lại các script backup/seed, RESTORE VERIFYONLY, RESTORE DATABASE, migration, DML hoặc DDL.
- msdb có các backup trước TEST số 3, 4, 5. Bản số **5** hoàn tất **21/11/2026 01:04:20**, cùng database GUID, COPY_ONLY/CHECKSUM, không đánh dấu damaged. File hiện tồn tại, **1.593.344 byte**, khớp kích thước lưu trong bằng chứng.
- Đường dẫn bản số 5: `C:\Program Files\Microsoft SQL Server\MSSQL16.MSSQLSERVER\MSSQL\Backup\DO_AN_TOT_NGHIEP_before_TEST_S2_20261121_20261120T1804203000291_4CD02824-831D-45E7-B3AC-26A4F0FF372C.bak`.
- `backup-result.json` ghi VERIFYONLY thành công; công cụ chỉ đặt cờ này sau khi SQL backup/VERIFYONLY trả thành công. Seed đã ghim nội dung còn yêu cầu VERIFYONLY trước transaction. Đây là bằng chứng lịch sử đã đối chiếu, **không phải VERIFYONLY mới trong audit**. Chưa có bằng chứng restore database thực tế; không đồng nhất VERIFYONLY với restore drill.
- Có đúng **1 marker TEST_S2_20261121**. Marker mang thời gian khởi tạo batch 01:18:48; kết quả sau commit được lưu lúc **01:18:53**. Tổng tăng đúng **31 dòng/16 bảng** so với baseline trước seed. Hai SQL nháp hiện vẫn khớp hash được ghim trong helper đã áp dụng; chữ DRAFT/NOT EXECUTED trong đầu file là trạng thái lịch sử của file đề xuất, không chứng minh seed chưa chạy.
- Quan hệ TEST phù hợp kế hoạch: 5 tài khoản (1 Admin, 2 Student, 1 Lecturer, 1 Employer), khoa/ngành/lớp TEST tách K63; 1 Confirmed + 1 Rejected; 1 phân công Active, đúng sinh viên/công ty/đợt/giảng viên cùng khoa, FinalScore NULL; 2 nhật ký (1 đã xác nhận, 1 chưa); Outline v1 Approved, Midterm v1 Submitted, Final v1 RevisionRequired, Final v2 Submitted; 2 feedback đúng phiên bản.
- Sáu PDF Cv01/Cv02/Outline/Midterm/Final01/Final02 đều tồn tại, đọc bằng PyMuPDF được, không cần repair, mỗi file 1 trang, có nhãn TEST/SYNTHETIC DATA ONLY. SHA-256 và sáu khóa file trong SQL khớp manifest; tổng **12.172 byte**, ngoài wwwroot. Audit không đọc hoặc xuất Excel/mật khẩu bàn giao.
- Fingerprint COUNT/khóa/SHA-256 của **toàn bộ dòng cũ trong 31/31 bảng** khớp baseline DPAPI trước seed tại lượt 01:18. Do đó Users/UserRoles/Students cũ, gồm mật khẩu, quyền, trạng thái, hồ sơ, GPA/tín chỉ K63, không đổi so với **baseline này**. Hiện có 318 K63, đủ 318 tài khoản hoạt động, GPA 2,00–4,00 và cả 318 có 0 tín chỉ. Không có snapshot đáng tin tại mọi thời điểm trước baseline để khẳng định bao trùm toàn bộ lịch sử trước bàn giao tài khoản.
- Chín nhóm metadata Tables/Columns/Keys/ForeignKeys/Indexes/IndexColumns/Checks/Triggers/DatabaseTriggers khớp bản trước seed; **52 FK, 50 CHECK, 62 UNIQUE/PK: 0 vi phạm**, không FK/CHECK disabled hoặc untrusted. DbContext, entity, csproj và appsettings không có diff so với HEAD; các appsettings, kể cả bản local đã có, còn khớp snapshot trước seed. Không thấy thay đổi schema trong phạm vi metadata đã đối chiếu; không có lịch sử DDL đầy đủ để chứng minh chưa từng thay đổi rồi hoàn tác.
- Đối chiếu cuối lúc **16:31:44**: toàn bộ dữ liệu của 31 bảng và identity **không đổi trong lượt audit**, kể cả sau HTTP dùng SQL Server. Không xóa/sửa TEST.

Số dòng thực tế của tất cả bảng người dùng (30 bảng nghiệp vụ và sysdiagrams):

| Bảng | Hiện tại | Tăng từ baseline trước seed |
| --- | ---: | ---: |
| AcademicTerms | 1 | 0 |
| AuditLogs | 652 | 1 |
| Classes | 8 | 1 |
| Companies | 2 | 1 |
| Departments | 2 | 1 |
| Evaluations | 0 | 0 |
| EvaluationScores | 0 | 0 |
| InternshipApplications | 2 | 2 |
| InternshipDiaries | 2 | 2 |
| InternshipPlacements | 1 | 1 |
| InternshipPositions | 1 | 1 |
| InternshipReports | 4 | 4 |
| InternshipRounds | 1 | 1 |
| Lecturers | 2 | 1 |
| Majors | 2 | 1 |
| Notifications | 0 | 0 |
| Roles | 4 | 0 |
| RubricCriteria | 12 | 0 |
| RubricTemplates | 4 | 0 |
| Students | 320 | 2 |
| SubmissionFeedbacks | 2 | 2 |
| sysdiagrams | 1 | 0 |
| ThesisGroupMembers | 0 | 0 |
| ThesisGroups | 0 | 0 |
| ThesisMilestones | 0 | 0 |
| ThesisRegistrations | 0 | 0 |
| ThesisRounds | 0 | 0 |
| ThesisSubmissions | 0 | 0 |
| ThesisTopics | 0 | 0 |
| UserRoles | 326 | 5 |
| Users | 326 | 5 |

Bảng hệ thống được đếm riêng: sys.trace_xe_action_map=22, sys.trace_xe_event_map=139. Đây không phải dữ liệu seed/nghiệp vụ.

### C. Quản lý đợt khóa luận: đã có, thiếu gì và lỗi

**Đã lập trình:** danh sách/search theo tên-khoa-học kỳ, lọc trạng thái hợp lệ, 20 dòng/trang và chặn page vượt giới hạn; tạo Draft, sửa chỉ Draft; chuỗi Draft → Open → InProgress → Defense → Closed, không mở lại Closed. Có kiểm tra quyền Admin ở Controller và database trong Service; antiforgery toàn cục; ngày giờ nhập VN/lưu UTC, ngày bảo vệ dạng date; kiểm tra tên, khoa/học kỳ tồn tại, số thành viên nguyên >=1, thứ tự lịch, defense bắt buộc trước Open, không mở đợt hết hạn. InProgress chỉ sau hạn đăng ký, Defense từ ngày bảo vệ theo VN. Không có chuyển trạng thái tự động. Có transaction Serializable, khóa Admin chung trên SQL Server, kiểm tra token gồm dữ liệu và revision audit; không sửa schema.

**Đã xác minh trong RAM:** danh sách rỗng, layout Gentelella, quyền khách/Student/Lecturer/Employer, CSRF tạo mới, validation nhập liệu, create/edit Draft, chống trường giả và form sửa cũ (62 assertion đầu của bản chẩn đoán). Probe riêng kiểm tra từ chối lịch hết hạn, thiếu CSRF đổi trạng thái, chặn InProgress sớm/bỏ bước/Defense sớm/mở lại Closed; đi hết chuỗi ở Service khi clock tiến đến đúng mốc, không tự chuyển theo clock. Không coi các probe này là toàn bộ bộ kiểm thử khóa luận gốc đã đạt.

Các lỗi đã tái hiện, đường dẫn tính từ workspace:

| Mức độ | Vị trí | Nguyên nhân / tác động / sửa tối thiểu đề xuất |
| --- | --- | --- |
| **P1 — cao** | `source/DoAnTotNghiep/Areas/Admin/Controllers/ThesisRoundsController.cs:81`, liên quan dòng 20 | Khi SetStatus bị từ chối (422/409 hoặc form sai), gọi Index nhưng Index dùng View không chỉ tên. Action hiện tại vẫn là SetStatus, MVC tìm View SetStatus không tồn tại và trả **500**. Probe chuyển Open → InProgress trước hạn nhận 500, chứa “The view 'SetStatus' was not found”; trạng thái vẫn Open. Dùng View("Index", model) rõ ràng khi render lại danh sách, giữ ModelState và status code. |
| **P2 — chặn kiểm thử** | `tests/ThesisRounds.Checks/Program.cs:151` và các caller 88/90/92/101/104/148 | WithToken trả Dictionary nhưng PostAsync cần HttpContent: **6 lỗi CS1503**. Bộ gốc chưa chạy được. Đổi adapter sang FormUrlEncodedContent, giữ nội dung/CSRF; chỉ bản sao chẩn đoán trong .qa đã dùng adapter này để tìm lỗi HTTP, không sửa file gốc. |
| **P3 — giao diện** | `source/DoAnTotNghiep/Views/Shared/_DashboardSidebar.cshtml:5` | Điều kiện Tổng quan chưa loại ThesisRounds. HTML thực tế tại /Admin/ThesisRounds đánh dấu đồng thời /Admin và /Admin/ThesisRounds. Bổ sung controller này vào điều kiện hoặc chỉ nhận Dashboard/Index là Tổng quan. |

**Hai hành vi lịch cần xác nhận thêm về nghiệp vụ, không tự đổi quy tắc:** Service chỉ kiểm tra TermId tồn tại, không so lịch với StartDate/EndDate học kỳ (`ThesisRoundService.cs:110`); probe đã tạo và mở được đợt bắt đầu sau ngày kết thúc học kỳ 30 ngày. Open cũng được phép trước TopicProposalEnd/RegistrationStart miễn chưa hết RegistrationEnd (`ThesisRoundService.cs:139`); bộ kiểm thử gốc chủ động mong đợi hành vi mở trước lịch ở dòng 100. Yêu cầu hiện tại không nêu rõ biên dưới của Open hoặc phạm vi học kỳ; chưa kết luận hai hành vi này là vi phạm đã chốt. Nếu học kỳ phải bao trùm lịch đợt thì còn thiếu validator tương ứng, cần chốt trước khi sửa.

**Chưa hoàn thành/chưa kiểm chứng:** toàn bộ suite khóa luận gốc; các nhánh HTTP sau lỗi đầu tiên; native SQL Server về ghi/khóa/cạnh tranh/rollback, cuộc đua hai Admin của khóa luận; browser/responsive thực tế cho màn hình mới. Bộ gốc chỉ thử form cũ tuần tự, không có ca cạnh tranh khóa luận đồng thời. Chưa có database SQL Server thử được cấp quyền ghi. ThesisRounds trên database chính vẫn 0, không tạo fixture để làm đầy. Các nghiệp vụ đề tài, nhóm/đại diện, nguyện vọng, ghép, mốc/nộp báo cáo và phân công khóa luận chưa được triển khai trong phần mới này; chúng ngoài nhiệm vụ đầu tiên của Giai đoạn 3.

Launcher TEST cũ vẫn trỏ bản DLL trong `.qa/stage2-approved-apply-20261121/out`; bản này chưa chứa ThesisRoundService, trong khi DLL build hiện tại đã chứa. Không dùng launcher cũ làm bằng chứng màn hình khóa luận mới đã được nạp. README/checklist cũ “Giai đoạn 3 chưa triển khai quy trình” được giữ làm lịch sử, mục audit này ghi nhận phần đợt đã có nhưng chưa đạt.

### D. Build, kiểm thử và giới hạn thực tế

Các lệnh chạy từ workspace `F:\DO_AN_TOT_NGHIEP`, SDK **10.0.100**. Các bộ dưới tests là executable console, không dùng dotnet test để suy ra kết quả.

| Lệnh / bộ kiểm tra | Kết quả lần audit |
| --- | --- |
| `dotnet build .\DO_AN_TOT_NGHIEP.slnx --no-restore --nologo` | Exit 0; 0 warning, 0 error. Solution chỉ chứa ứng dụng, không chứa các console checks. |
| `dotnet run --project .\tests\Stage1.Checks\Stage1.Checks.csproj --no-restore` | Exit 0; Passed: 241, Failed: 0, Skipped: 0; SQLite RAM/TestServer. |
| `dotnet run --project .\tests\Stage2.Checks\Stage2.Checks.csproj --no-restore` | Exit 0; Passed: 109, Failed: 0, Skipped: 0; SQLite RAM/TestServer. |
| `dotnet run --project .\tests\EmployerAccess.Checks\EmployerAccess.Checks.csproj --no-restore` | Exit 0; Passed: 55, Failed: 0, Skipped: 0; SQLite RAM/TestServer. |
| `dotnet run --project .\tests\StudentProvisioning.UnitChecks\StudentProvisioning.UnitChecks.csproj --no-restore` | Exit 0; runner báo “All provisioning checks passed”; chỉ RAM, không tự gán summary Passed/Failed/Skipped mà runner không in. |
| `dotnet run --project .\tests\ThesisRounds.Checks\ThesisRounds.Checks.csproj --no-restore` | Exit 1; **build thất bại 6 CS1503**, chưa phải kết quả test assertion của bộ gốc. Lần đầu thiếu project.assets.json; đã restore đúng dependency khai báo, sau đó mới xác định lỗi source kiểm thử. |
| `dotnet run --project .\.qa\takeover-audit-20261121\ThesisAudit.csproj --no-restore` | Bản sao chỉ sửa adapter gửi form; exit 1; **Passed: 62, Failed: 1, Skipped: 0**, dừng ở mở thiếu ngày bảo vệ. Không tính là bộ gốc đã đạt. |
| Cùng project chẩn đoán, thêm `-- --audit-probes` | Exit 0; 10 assertion probe đạt và ghi 4 quan sát (gồm HTTP 500 và menu sai). Exit 0 của công cụ quan sát không có nghĩa lỗi đã được sửa. |
| Wrapper `dotnet .\.qa\takeover-audit-20261121\sql-http\bin\Debug\net10.0\SqlHttpAudit.dll` | Exit 0; **140 đạt, 0 lỗi**, 341 SELECT, 0 write bị thử/chặn; đăng nhập cookie/CSRF TEST thật, tệp/quyền/danh sách/dashboard Giai đoạn 2. Không ghi SQL, không giả claims; không biên dịch/gọi Apply.cs hoặc seed/backup. |
| `python -B .\.qa\takeover-audit-20261121\check-pdfs.py` | Exit 0; 6/6 PDF tồn tại/đọc được/hash khớp/1 trang. |
| `git diff --check` | Đạt; chỉ có nhắc LF/CRLF từ Git, không phải lỗi build. |

Restore chỉ phục hồi package đã khai báo; không đổi csproj/package hoặc cài Skill. Sandbox từng chặn NuGet lock và xác thực Windows SQL; các lệnh cần thiết được chạy lại sau cấp quyền. Wrapper SQL HTTP tự tạo trong audit có **2 cảnh báo CA1416** vì DPAPI chỉ hỗ trợ Windows; máy hiện tại là Windows, không phải cảnh báo ứng dụng. Không chạy kiểm thử SQL có ghi, migration/seed/restore; không chạy browser, SMTP/HTTPS production hoặc load test. Các kiểm thử RAM đạt không chứng minh khóa native SQL Server đã đạt.

Đã rà soát catalog Skill trong project, overlay và các Skill được môi trường cung cấp; áp dụng thực tế **aspnet-core** (MVC/pipeline/security/data/testing), **optimizing-ef-core-queries** (truy vấn, phiên bản, transaction và giới hạn bằng chứng), **run-tests** cùng overlay `.agents/skill-overlays/dotnet-test/run-tests.md`. Không có Skill SQL Server/bảo mật/code review riêng trong catalog project; phần SQL dựa trên đọc script, metadata và truy vấn đã rà soát, không giả nhận dùng Skill không có. Không cài Skill mới.

Công cụ/bằng chứng audit ở `.qa/takeover-audit-20261121/`: inspector/integrity chỉ SELECT được sao sang thư mục mới để giữ bằng chứng cũ; `finish-readonly.ps1`; `sql-audit-result.json`, `metadata.json`, `integrity.json`, `pdf-audit-result.json`, `current-sql-http-result.json`, `probe-observations.json`, `audit-final.json`; project chẩn đoán RAM và wrapper SQL HTTP riêng. Fingerprint database mới chỉ lưu DPAPI cục bộ. Không đưa mật khẩu, Excel bàn giao hoặc bản sao lưu vào tài liệu.

**Thay đổi của chính lượt audit:** thêm công cụ/kết quả trong thư mục .qa nêu trên và bổ sung độc lập mục audit vào hai README theo AGENTS. Trước khi ghi README, hash 358 file ứng dụng/tài liệu được theo dõi trong lượt này đều không đổi; không sửa source ứng dụng, test gốc, SQL, AGENTS, cấu hình hoặc checklist. Hai README có 38 dòng khác nhau từ trước, chủ yếu đường dẫn, được giữ nguyên. Không stage/commit/push. Tất cả TestServer đã dispose; không mở cổng website. Kiểm tra PID cuối không còn runner audit/các suite đã chạy; giữ nguyên tiến trình khác và dịch vụ build.

### E. Một nhiệm vụ tiếp theo đề xuất, chưa thực hiện

**Sửa riêng nhánh render lỗi SetStatus để trả View Index với thông báo và mã 409/422 đúng, rồi xác minh lại các ca chuyển trạng thái bị từ chối bằng SQLite/TestServer.** Đây là lỗi trực tiếp ở luồng Admin, nên xử lý trước khi tiếp tục nghiệp vụ khóa luận mới. Lỗi biên dịch bộ kiểm thử và các quan sát khác vẫn được giữ công khai ở trên, chưa tự sửa hoặc đánh dấu nghiệm thu. Dừng tại báo cáo để chủ dự án xem xét.

## Đã áp dụng dữ liệu TEST Giai đoạn 2 — 21/11/2026

**Đã thực hiện sau khi chủ dự án phê duyệt “phê duyệt nhé làm tiếp đi ạ”.** Batch `TEST_S2_20261121` commit lúc **21/11/2026 01:18:53 (UTC+7)**: đúng **31 dòng mới/16 bảng**, gồm 5 tài khoản TEST, khoa/ngành/lớp TEST riêng, 13 dòng thực tập và 1 audit batch. Không thêm role, không sửa schema, không đổi kết nối hoặc appsettings. Các mục “chưa seed” phía dưới giữ làm lịch sử trước lần phê duyệt này; trạng thái mới nhất nằm ở mục này. Không đánh dấu nghiệm thu Giai đoạn 2 thay chủ dự án.

- **Backup:** dùng lại bản **số 5** tạo lúc 01:04:20, còn mới khoảng 14 phút khi seed, COPY_ONLY/CHECKSUM; seed chạy lại `RESTORE VERIFYONLY WITH CHECKSUM, STOP_ON_ERROR` thành công trước transaction. Không tạo backup trùng, không ghi đè các bản cũ. Tên/đường dẫn đầy đủ của bản số 5 ở mục kiểm tra trước seed bên dưới. Chưa thử restore database thực tế.
- **Bảo toàn:** fingerprint các dòng cũ của **31/31 bảng nghiệp vụ/phụ không đổi** sau commit; số dòng tăng đúng kế hoạch trong từng bảng. Giữ nguyên 318 hồ sơ K63, toàn bộ GPA/tín chỉ, tài khoản/mật khẩu/quyền/trạng thái và lịch sử đã có. Identity chỉ được SQL Server cấp cho dòng mới, không reseed/reset. Source ứng dụng và cấu hình không đổi.
- **SQL sau seed:** Users=326, UserRoles=326, Students=320 (318 K63 + 2 TEST), Lecturers=2, Companies=2, Departments=2, Majors=2, Classes=8, AuditLogs=652; Roles vẫn đúng 4, AcademicTerms/rubric/khóa luận/điểm giữ nguyên. Bảy bảng thực tập lần lượt: InternshipRounds=1, InternshipPositions=1, InternshipApplications=2, InternshipPlacements=1, InternshipDiaries=2, InternshipReports=4, SubmissionFeedbacks=2. `TestRoundId=1`, `TestPlacementId=1`; GPA 3,25/3,10 và 90 tín chỉ chỉ thuộc hai sinh viên TEST; FinalScore vẫn NULL.
- **Tài khoản và PDF:** 5 mật khẩu ngẫu nhiên riêng được sinh bằng TemporaryStudentPassword, băm/xác minh bằng PasswordHasher hiện hành; không ghi mật khẩu/hash vào log hoặc README. Sáu PDF đã chuẩn bị được giữ nguyên, kiểm tra lại manifest/hash trước seed, tham chiếu bằng khóa GUID và nằm ngoài wwwroot. Một marker `TestData.Stage2.Applied` ghi đúng batch; không dựng lịch sử thao tác người thật.
- **Kiểm tra sau seed:** hoàn tất lúc **21/11/2026 01:20:36 (UTC+7)**, **140/140 kiểm tra HTTP đạt**, sử dụng SQL Server thật và đăng nhập cookie/CSRF bằng cả năm tài khoản TEST, không giả claims hoặc thay authentication. Kiểm tra dashboard/số đếm, danh sách và chi tiết thực tập, nhật ký/4 phiên bản báo cáo/2 feedback; quyền tải 6 PDF cho từng tài khoản, hash và header private/no-store/attachment/nosniff; Student02 không đọc phân công/báo cáo của Student01; các role khác không vào quản trị Admin; POST thiếu CSRF bị từ chối; file bàn giao không truy cập được qua URL App_Data. Có **341 lệnh SELECT, 0 lệnh ghi** trong lượt HTTP thành công; snapshot toàn bộ bảng trước/sau HTTP khớp.
- **Công cụ kiểm tra:** lần HTTP đầu dừng vì guard từ khóa nhận nhầm `Account.Update` bên trong chuỗi của một SELECT. Đã sửa riêng guard bằng TSql160Parser của SSMS, kiểm tra offline rằng SELECT có chuỗi đó được chấp nhận còn DML/DDL/SELECT INTO/batch trộn bị chặn. Lượt sau dùng `--verify-existing-batch`, không chạy lại seed hoặc đổi mật khẩu; 140 kiểm tra đều đạt. Build helper/app đạt, có 4 cảnh báo CA1416 do DPAPI chỉ hỗ trợ Windows; không đổi package/dependency của ứng dụng.
- **Giới hạn:** đây là dữ liệu TEST tổng hợp, không phải kết quả thực tập/học vụ thật. Chưa kiểm tra browser trực quan, POST nghiệp vụ ghi thành công, restore drill hoặc cạnh tranh native SQL Server; không suy diễn các bước này đã đạt. Bộ tối thiểu có 1 Confirmed + 1 Rejected và đầy chỉ tiêu 1, chưa có đơn Pending để thử tiếp nhận mới. Không mở cổng hoặc để tiến trình website chạy: toàn bộ HTTP dùng TestServer trong tiến trình và đã dispose khi kết thúc.

### Mở phiên TEST để xem giao diện

- File bàn giao riêng ngoài wwwroot/Git: Excel 5 tài khoản TEST (tệp riêng tư tại máy, không thuộc gói bàn giao). Không chia sẻ file tổng; tài khoản Admin TEST có quyền quản trị đầy đủ, chỉ thao tác các bản ghi có nhãn TEST.
- Launcher phiên TEST (tệp riêng tư tại máy, không thuộc gói bàn giao) dùng bản ứng dụng đã build/kiểm tra, giữ kết nối từ project, chỉ đặt ngưỡng **2,00/60 cho RoundId=1 trong môi trường tiến trình tạm**, không đặt Default. Khi kết thúc sẽ khôi phục biến môi trường của shell. Launcher kiểm tra cổng trước và không dừng tiến trình khác; chưa khởi chạy launcher trong lượt bàn giao.

Từ Git root `F:\DO_AN_TOT_NGHIEP\source\DoAnTotNghiep`:

```powershell
& .\App_Data\TestData\TEST_S2_20261121\Start-TestSession.ps1
```

Mở `http://localhost:5107`, dùng tài khoản trong Excel, xem Thực tập theo từng vai trò; nhấn Ctrl+C để dừng. Nếu cổng đang có người sử dụng, thêm `-Port 5108` và mở cổng tương ứng. Website được khởi chạy theo cách khác vẫn cần cấu hình ngưỡng riêng đợt TEST trong đúng tiến trình đó; appsettings chính chưa được thêm ngưỡng.

**File liên quan:** hai README; helper cục bộ `.qa/stage2-approved-apply-20261121/{ApprovedApply.csproj,Apply.cs,HttpChecks.cs}` của workspace và kết quả từng lượt; thư mục riêng `App_Data/TestData/TEST_S2_20261121/` chứa Excel, manifest, dữ liệu bàn giao mã hóa DPAPI và launcher. Hai SQL nháp được thực thi nguyên nội dung đã duyệt với cờ phiên trong bộ nhớ, giữ nguyên file gốc và các cờ mặc định an toàn. Không stage/commit/push, giữ nguyên các thay đổi AGENTS/checklist và chỉnh sửa riêng có sẵn của chủ dự án.

## Tiếp nhận bàn giao: xác minh Inspect và SQL trước seed — 21/11/2026

**Đã hoàn tất kiểm tra; chưa chạy seed TEST_S2_20261121.** Chỉ sửa công cụ rà soát, đọc SQL, tạo backup được phép và cập nhật tài liệu. Không sửa ứng dụng, schema, dữ liệu nghiệp vụ hoặc cấu hình kết nối; không stage/commit/push, không chạy website. Kết quả dưới đây cập nhật lượt trước, không thay các dấu nghiệm thu/checklist của chủ dự án.

- Đã đọc toàn bộ `.qa/stage2-handover-review-20261121/review.ps1` và hai dependency được Inspect gọi: `.qa/stage2-main-preflight-20261121/readonly-tools.ps1`, `.qa/stage2-handover-review-20261121/inspect-readonly.ps1` (đường dẫn tính từ workspace). Nhánh **Inspect chỉ gửi SELECT/metadata**, không gọi seed/backup, không DML/DDL, không sửa appsettings. Số liệu xuất là metadata/tổng hợp; fingerprint dữ liệu được mã hóa DPAPI cục bộ, không ghi mật khẩu, connection string hoặc từng hồ sơ cá nhân vào báo cáo. ApplicationIntent=ReadOnly không tự hạn chế quyền SQL; kết luận dựa trên nội dung lệnh thực tế đã rà soát.
- Lượt Inspect theo yêu cầu mới nhất đã gửi yêu cầu quyền ngoài sandbox **Allow once**, không đề xuất quy tắc lâu dài trong lượt xin quyền đó. Xác thực Windows trong sandbox gặp lỗi SSPI. Công cụ rà soát ban đầu lỗi đường dẫn `$PSScriptRoot` khi chạy qua Invoke-Expression; đã chuyển sang gọi file helper trực tiếp tại thư mục kiểm tra mới. Bổ sung TermId cho dữ liệu tham chiếu và guard server/database ở helper. Đã sửa riêng phần in kết quả DryRun bị null do Select-Object nhận OrderedDictionary; file kết quả 99 kiểm tra vẫn đầy đủ.
- **Inspect thành công lúc 21/11/2026 01:01:56 (UTC+7)** trên đúng `DESKTOP-MBJNK14 / DO_AN_TOT_NGHIEP`: 30 bảng nghiệp vụ/236 cột, thêm bảng phụ sysdiagrams; 321 Users, 321 UserRoles, đúng bốn role, 318 Students K63 đang hoạt động, 1 Lecturer, 1 Company Approved, 4 rubric/12 tiêu chí và 651 audit. GPA K63 vẫn 2,00–4,00, cả 318 người vẫn có 0 tín chỉ. Bảy bảng thực tập đều trống, mã/email/marker TEST chưa có. Kiểm tra lại **52 FK, 50 CHECK, 62 index UNIQUE/PK: 0 vi phạm**, không constraint disabled/untrusted hoặc trigger đang bật.
- **Backup mới số 5**, hoàn tất **21/11/2026 01:04:20 (UTC+7)**, COPY_ONLY/CHECKSUM/COMPRESSION, file **1.593.344 byte**; `RESTORE VERIFYONLY WITH CHECKSUM, STOP_ON_ERROR` **đạt**. Đã xác minh đúng database, thư mục mặc định tồn tại và ổ C còn 72.911.020.032 byte trước backup; tên UTC/GUID mới, không ghi đè các bản số 3/4. **Chưa thử restore database**, VERIFYONLY không chứng minh đã phục hồi thành công.

  File backup cục bộ: `C:\Program Files\Microsoft SQL Server\MSSQL16.MSSQLSERVER\MSSQL\Backup\DO_AN_TOT_NGHIEP_before_TEST_S2_20261121_20261120T1804203000291_4CD02824-831D-45E7-B3AC-26A4F0FF372C.bak`. Không đưa file backup lên Git hoặc dịch vụ ngoài.

- Đối chiếu lại cả hai SQL nháp với schema/source hiện hành: **0 lỗi cú pháp qua TSql160Parser offline**, không sửa hai file SQL và không nạp/chạy seed, kể cả Apply=0. Dry-run riêng dùng SELECT/CTE, ID ảo và placeholder không dùng đăng nhập: **31 dòng/16 bảng, 99/99 kiểm tra đạt** (27 FK, 20 CHECK, 27 UNIQUE/PK, 12 IDENTITY, 13 nghiệp vụ), không lỗi NOT NULL/độ dài. Không thử INSERT rồi rollback hoặc tiêu thụ identity.
- **Sáu PDF có sẵn** được kiểm tra lại, không tạo bản trùng: tổng 12.172 byte, mỗi file 1 trang, mở/đọc được, không cần sửa cấu trúc khi mở, nhãn TEST/SYNTHETIC DATA ONLY, SHA-256 khớp manifest, nằm ngoài wwwroot. Đã đối chiếu khóa với PrivateInternshipFiles; chưa kiểm tra tải HTTP bằng tài khoản TEST vì chưa có bản ghi TEST.
- **Đối chiếu cuối lúc 21/11/2026 01:05:20 (UTC+7): 31/31 bảng nghiệp vụ/phụ cùng toàn bộ identity không đổi** so với baseline đầu lượt. Fingerprint bao phủ toàn bộ giá trị hiện có, gồm mật khẩu/hash, quyền, hồ sơ, GPA/tín chỉ và lịch sử; chỉ so sánh và lưu mã hóa cục bộ. Source ứng dụng và các appsettings cũng không đổi. Lịch sử backup trong msdb được SQL Server bổ sung theo thao tác backup đã cho phép.

**Rủi ro/điều kiện trước khi xin chạy seed:** chưa thấy lỗi cần sửa hai SQL nháp trong phạm vi kiểm tra, nhưng parse/SELECT không chứng minh nhánh ghi đã chạy thành công. Apply=0 chỉ liệt kê kế hoạch, không tự kiểm tra nhánh Apply=1. Caller còn phải sinh và xác minh đủ năm PasswordHasher hash, kiểm tra lại sáu file/manifest, truyền đầu vào riêng trong bộ nhớ và dọn SESSION_CONTEXT/đóng kết nối. SQL chỉ kiểm tra độ dài hash và cờ FilesVerified, không thay thế xác minh ở caller. Backup phải còn mới **không quá 30 phút** khi seed được duyệt; nếu hết hạn phải tạo/kiểm tra bản mới. File .bak không bao gồm PDF. Nếu lỗi trước COMMIT thì rollback batch; không tự reset identity. Nếu đã COMMIT thì dừng và xin quyết định xử lý theo manifest; không tự xóa TEST hoặc restore đè database chính.

**Ảnh hưởng dự kiến, chưa áp dụng:** Admin sẽ thấy Students 320, Lecturers 2, Companies 2; các tổng Users/UserRoles thành 326, audit thành 652. Dashboard Student01 TEST: 1 đơn/1 phân công/4 báo cáo; Student02 TEST: 1 đơn/0 phân công/0 báo cáo. Lecturer TEST: 1 phân công/2 báo cáo Submitted; Employer TEST: 1 tin/2 đơn/1 người đang tiếp nhận/1 nhật ký chưa xác nhận. Dữ liệu cá nhân của tài khoản cũ không đổi; tin TEST bị loại khỏi truy vấn Student K63 theo khoa. Danh mục Admin và bộ chọn đợt Open của Employer vẫn có thể hiển thị TEST vì chưa có bộ lọc TEST toàn cục. Bộ tối thiểu có 1 Confirmed + 1 Rejected và đã đủ chỉ tiêu 1, phục vụ xem trạng thái/nộp bài/nhận xét; chưa có đơn Pending để thao tác tiếp nhận hoặc chỗ trống cho ứng tuyển thành công mới.

**Còn chờ chủ dự án phê duyệt:** thực thi seed 31 dòng; chuẩn bị thông tin đăng nhập TEST riêng; nạp cấu hình tạm ngưỡng **2,00/60 chỉ cho TestRoundId trả về**, sau đó kiểm tra giao diện/tải HTTP và thao tác có ghi trên dữ liệu TEST. Cấu hình ứng dụng hiện vẫn chưa có ngưỡng thực tập; không đặt Default và không áp dụng ngưỡng TEST cho K63. Chưa có bằng chứng restore thực tế, cạnh tranh native SQL Server hoặc nghiệm thu Giai đoạn 2; không chuyển Giai đoạn 3.

File liên quan: hai README được bổ sung độc lập, giữ khác biệt checklist và đường dẫn có sẵn; công cụ/kết quả kiểm tra chỉ nằm tại `.qa/stage2-handover-review-20261121/` của workspace. Hai AGENTS, hai SQL nháp và toàn bộ source ứng dụng giữ nguyên. Đã đối chiếu hướng dẫn nghiệp vụ, các báo cáo SQL 20–21/11 trong README, schema SQL, InternshipSupport/Recruitment/Placement/PrivateInternshipFiles và DashboardService.

## Backup và dry-run trước seed TEST Giai đoạn 2 — 21/11/2026

**Phương án 31 bản ghi TEST, 6 PDF và ngưỡng 2,00/60 riêng đợt TEST_S2_20261121 đã được chủ dự án duyệt về phạm vi. Lượt này chỉ được phép backup và kiểm tra chỉ đọc; script seed vẫn chưa được phép chạy trước khi chủ dự án duyệt nội dung.** Không chuyển sang Giai đoạn 3, không tạo database, sửa schema hoặc đổi cấu hình ứng dụng.

### Kết quả backup đã được phép thực hiện

- Backup mới hoàn tất lúc **21/11/2026 00:17:08 (UTC+7)**, BackupSetId **3**, COPY_ONLY=true, CHECKSUM=true, COMPRESSION; RESTORE VERIFYONLY WITH CHECKSUM/STOP_ON_ERROR **đạt**. File mới có tên UTC/GUID riêng, không ghi đè backup cũ.
- File: `C:\Program Files\Microsoft SQL Server\MSSQL16.MSSQLSERVER\MSSQL\Backup\DO_AN_TOT_NGHIEP_before_TEST_S2_20261121_20261120T1717084033664_25FC6E05-A525-4F0B-98AC-EC1AD03438A3.bak`; tồn tại, kích thước **1,551,872 byte**. File chứa dữ liệu thật, chỉ lưu cục bộ và không đưa vào Git hoặc báo cáo công khai.
- Chỉ bật ExecuteBackup=1 trong bản SQL ở bộ nhớ cho đúng thao tác đã được duyệt. File SQL để chủ dự án xem vẫn giữ ExecuteBackup=0. Không nạp hoặc thực thi script seed, kể cả nhánh Apply=0; dry-run dùng truy vấn SELECT riêng.
- VERIFYONLY đạt là bằng chứng backup đầy đủ/đọc được/checksum hợp lệ; **chưa thử restore database thật**, không coi là đã chứng minh phục hồi hoàn chỉnh. Không chạy RESTORE DATABASE hoặc tạo đích restore. Script seed vẫn yêu cầu backup không quá 30 phút; phải kiểm tra lại độ mới khi được duyệt thực hiện.

### Dry-run chỉ đọc cho toàn bộ 31 dòng

Đạt **99 kiểm tra SELECT/CTE, 0 kiểm tra lỗi** trên đúng DESKTOP-MBJNK14 / DO_AN_TOT_NGHIEP: **27 FK, 20 CHECK áp dụng cho dữ liệu mới, 27 UNIQUE/PK, 12 bộ sinh IDENTITY, 13 quy tắc nghiệp vụ**. Kiểm tra NOT NULL/độ dài theo metadata không có vi phạm. Dữ liệu dự kiến gồm đúng 31 dòng/16 bảng; dùng ID ảo trong CTE, không giữ chỗ hoặc tiêu thụ identity, không INSERT vào bảng thật/tạm, không UPDATE/DELETE và không chạy thử rollback.

Kiểm tra gồm role/profile, khoa TEST tách K63, học kỳ bao phủ lịch, thời gian mở đợt/hạn tin, công ty Approved/hoạt động, GPA/tín chỉ riêng TEST, hai hồ sơ đúng chủ, Confirmed khớp phân công, chỉ tiêu/hạn mức 1, nhật ký đúng tuần, báo cáo/feedback đúng phiên bản và FinalScore=NULL. Chưa sinh mật khẩu/hash thật hoặc tài khoản TEST; placeholder cột hash của projection chỉ dùng kiểm tra kiểu/độ dài, tuyệt đối không dùng đăng nhập hoặc làm đầu vào seed.

Hai file SQL qua **TSql160Parser của SSMS ở chế độ offline: 0 lỗi cú pháp**. Đây không phải thực thi seed hay chứng minh mọi lỗi runtime đã được loại trừ.

### Bảo toàn dữ liệu và cấu hình

Đối chiếu cuối lúc **21/11/2026 00:25:18 (UTC+7)** bằng số dòng, fingerprint dữ liệu trong SQL và trạng thái identity: **31/31 bảng nghiệp vụ/phụ cùng toàn bộ identity không đổi** so với trước backup. Vẫn có **321 Users, 318 Students K63/318 tài khoản K63 hoạt động, 651 audit**, marker TEST=0; cả bảy bảng thực tập vẫn trống. Phép so sánh bao gồm mật khẩu/hash, quyền, trạng thái và học vụ hiện có, không xuất hàng dữ liệu hoặc digest ra báo cáo. Fingerprint chỉ lưu cục bộ dưới dạng DPAPI để đối chiếu, không đưa lên Git.

Source ứng dụng và các appsettings được đối chiếu trước/sau và **không đổi**. Không sửa connection string, không đặt ngưỡng mặc định và không áp dụng 2,00/60 cho sinh viên thật. Policy riêng đợt TEST chỉ được thử trong IConfiguration bộ nhớ của helper, chưa nạp vào website đang chạy.

### Sáu PDF đã chuẩn bị và giới hạn kiểm tra HTTP

Đã tạo **6 PDF một trang thật**, tổng 12.172 byte, nhãn TEST/SYNTHETIC DATA ONLY, không có thông tin cá nhân thật. PyMuPDF mở/đọc được cả sáu. Dùng trực tiếp source PrivateInternshipFiles hiện tại để SaveAsync/Open, kiểm tra byte/hash trùng và đường dẫn ngoài wwwroot. Không ghi đè file có sẵn; các file mới có GUID và manifest riêng.

| Tệp | Khóa lưu riêng tư | Dung lượng | Kiểm tra |
| --- | --- | --- | --- |
| Cv01 (tệp riêng tư tại máy, không thuộc gói bàn giao) | `internship/cv/1e5779843400416183749472b804cbe9.pdf` | 2027 byte | Tồn tại, 1 trang, đọc được, hash khớp, Save/Open đạt |
| Cv02 (tệp riêng tư tại máy, không thuộc gói bàn giao) | `internship/cv/c00cccce762d44019483ab5b049a4784.pdf` | 2028 byte | Tồn tại, 1 trang, đọc được, hash khớp, Save/Open đạt |
| Outline (tệp riêng tư tại máy, không thuộc gói bàn giao) | `internship/reports/a86ebc22345843c1850c9f2555b5e04e.pdf` | 2024 byte | Tồn tại, 1 trang, đọc được, hash khớp, Save/Open đạt |
| Midterm (tệp riêng tư tại máy, không thuộc gói bàn giao) | `internship/reports/59b8c907d57a401cabed11434b24a692.pdf` | 2028 byte | Tồn tại, 1 trang, đọc được, hash khớp, Save/Open đạt |
| Final01 (tệp riêng tư tại máy, không thuộc gói bàn giao) | `internship/reports/87be6faa45d7402b9f1b9d7456b96f4b.pdf` | 2027 byte | Tồn tại, 1 trang, đọc được, hash khớp, Save/Open đạt |
| Final02 (tệp riêng tư tại máy, không thuộc gói bàn giao) | `internship/reports/b1afa80240bb49d79b33dade6a84f79c.pdf` | 2038 byte | Tồn tại, 1 trang, đọc được, hash khớp, Save/Open đạt |

Đã chạy các hàm policy/thời gian/phạm vi hiện tại: cấu hình TEST riêng không làm đợt khác có ngưỡng; cả bốn vai trò hợp lệ đọc được phân công dự kiến theo CanRead; Student02 bị từ chối. Helper không mở kết nối SQL và không sửa source để vượt quyền.

**Chưa thể xác nhận lượt tải HTTP có xác thực/ownership trên database chính trước seed:** hiện chưa có User/Role/profile/Application/Report TEST để endpoint InternshipFiles/{cv|report}/{id} cấp quyền. Không giả claim, bypass quyền hoặc tạo bản ghi tạm để biến bước này thành PASS. Sáu file có thật và tương thích kho hiện tại; việc tải qua endpoint, hiển thị UI và POST trên bản ghi TEST phải được xác minh sau khi script seed được duyệt và áp dụng. Không mô tả dữ liệu mô phỏng là kết quả học tập/thực tập thật.

### Nguyên văn hai file SQL để chủ dự án duyệt

Hai khối dưới đây được chép nguyên văn từ file, không rút gọn; không có mật khẩu, hash người dùng hoặc connection string. Backup đã chạy bằng bản sao trong bộ nhớ được phép; seed chưa chạy. Các SHA-256 sau là hash file SQL, không phải PasswordHash hoặc digest dữ liệu người dùng.

<details>
<summary>20261121_stage2_backup_DRAFT.sql — toàn bộ nội dung</summary>

File SQL (tham chiếu lịch sử ngoài gói Git)

SHA-256 file: `E848EEA18D8B5467871DE50AB921ECADDEAD7FA9803EC7376BCECB031F8C68A1`

```sql
-- DRAFT for review. The stored execution flag remains 0.
-- An explicitly approved in-memory copy ran on 21/11/2026: BACKUP and VERIFYONLY passed.
-- No seed was run. See README for the result and the exact new backup file.
-- Run only after the owner explicitly approves backup and the Stage 2 TEST plan.
-- Does not restore, create, drop, alter or reseed any database.
-- Keep the resulting .bak private: it contains the real database and credentials.
-- The owner/caller must run this in the intended DO_AN_TOT_NGHIEP connection.
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @ExecuteBackup bit = 0; -- Must remain 0 until explicit approval.

IF DB_NAME() <> N'DO_AN_TOT_NGHIEP'
   OR CONVERT(nvarchar(128), SERVERPROPERTY('ServerName')) <> N'DESKTOP-MBJNK14'
    THROW 51000, 'Unexpected server/database. Nothing executed.', 1;

DECLARE @Directory nvarchar(4000) = CONVERT(nvarchar(4000), SERVERPROPERTY('InstanceDefaultBackupPath'));
IF NULLIF(@Directory, N'') IS NULL
    THROW 51001, 'Default backup directory is unavailable.', 1;

IF @ExecuteBackup = 0
BEGIN
    SELECT N'REVIEW_ONLY: no backup or restore executed' AS Status,
           @Directory AS ProposedBackupDirectory,
           HAS_PERMS_BY_NAME(DB_NAME(), 'DATABASE', 'BACKUP DATABASE') AS CanBackupDatabase;
    RETURN;
END;

IF @@TRANCOUNT <> 0
    THROW 51002, 'Backup must run outside a user transaction.', 1;
IF COALESCE(HAS_PERMS_BY_NAME(DB_NAME(), 'DATABASE', 'BACKUP DATABASE'), 0) <> 1
    THROW 51003, 'BACKUP DATABASE permission is required.', 1;
IF NOT EXISTS (SELECT 1 FROM sys.dm_os_file_exists(@Directory) WHERE file_is_a_directory = 1)
    THROW 51004, 'Backup directory does not exist.', 1;

DECLARE @File nvarchar(4000) = @Directory
    + CASE WHEN RIGHT(@Directory, 1) IN (N'\', N'/') THEN N'' ELSE N'\' END
    + N'DO_AN_TOT_NGHIEP_before_TEST_S2_20261121_'
    + REPLACE(REPLACE(REPLACE(CONVERT(nvarchar(33), SYSUTCDATETIME(), 126), N':', N''), N'-', N''), N'.', N'')
    + N'_' + CONVERT(nvarchar(36), NEWID()) + N'.bak';

IF EXISTS (SELECT 1 FROM sys.dm_os_file_exists(@File) WHERE file_exists = 1)
    THROW 51005, 'Backup file already exists. Never overwrite a previous backup.', 1;

BACKUP DATABASE [DO_AN_TOT_NGHIEP]
TO DISK = @File
WITH COPY_ONLY, CHECKSUM, COMPRESSION, NOFORMAT, NOINIT, STOP_ON_ERROR;

-- Readability/completeness/checksum validation; this is NOT a restore drill.
RESTORE VERIFYONLY FROM DISK = @File WITH CHECKSUM, STOP_ON_ERROR;

SELECT TOP (1) bs.backup_set_id AS BackupSetId, bs.backup_finish_date AS FinishedAt,
       bs.has_backup_checksums AS HasChecksums, bs.is_copy_only AS IsCopyOnly,
       @File AS BackupFile,
       N'VERIFYONLY passed; actual restoration has NOT been tested' AS VerificationScope
FROM msdb.dbo.backupset AS bs
JOIN msdb.dbo.backupmediafamily AS mf ON mf.media_set_id = bs.media_set_id
WHERE bs.database_name = DB_NAME() AND bs.type = 'D'
  AND mf.physical_device_name = @File
ORDER BY bs.backup_finish_date DESC;
```

</details>

<details>
<summary>20261121_stage2_test_data_DRAFT.sql — toàn bộ nội dung</summary>

File SQL (tham chiếu lịch sử ngoài gói Git)

SHA-256 file: `946A40390A24034B48DE8562E8F10DD401436DA638FA31193E7E727D0CD7D86B`

```sql
-- DRAFT: review only. NOT EXECUTED. Do not run before the owner's final approval.
-- Target: DESKTOP-MBJNK14 / DO_AN_TOT_NGHIEP. Stage 2 only. INSERT-only payload.
-- Default is read-only. This file contains no passwords, hashes, live IDs or file data.
-- The approved caller supplies SESSION_CONTEXT via parameterized commands, in memory:
--   TestData.Stage2.Apply = bit 1
--   TestData.Stage2.Input = nvarchar JSON (<=4000 chars):
--   {"Approved":true,"PolicyApproved":true,"MinimumGpa":2.0,"MinimumCredits":60,
--    "FilesVerified":true,"BackupPath":"<new private verified .bak>",
--    "Passwords":{"AdminHash":"<PasswordHasher>","Student01Hash":"<PasswordHasher>",
--      "Student02Hash":"<PasswordHasher>","LecturerHash":"<PasswordHasher>","EmployerHash":"<PasswordHasher>"},
--    "Files":{"Cv01":"internship/cv/<guid>.pdf","Cv02":"internship/cv/<guid>.pdf",
--      "Outline":"internship/reports/<guid>.pdf","Midterm":"internship/reports/<guid>.pdf",
--      "Final01":"internship/reports/<guid>.pdf","Final02":"internship/reports/<guid>.pdf"}}
-- The caller must verify the six actual PDFs/hashes and preserve their private manifest.
-- No SELECT ever outputs password hashes or pre-existing user data.
-- No global eligibility default is permitted: configure ONLY the returned TEST round ID.
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET LOCK_TIMEOUT 10000;

DECLARE @Batch varchar(50) = 'TEST_S2_20261121';
DECLARE @Tag nvarchar(60) = N'[TEST_S2_20261121]';
DECLARE @Apply bit = COALESCE(TRY_CONVERT(bit, SESSION_CONTEXT(N'TestData.Stage2.Apply')), 0);
DECLARE @Input nvarchar(4000) = TRY_CONVERT(nvarchar(4000), SESSION_CONTEXT(N'TestData.Stage2.Input'));

IF DB_NAME() <> N'DO_AN_TOT_NGHIEP'
   OR CONVERT(nvarchar(128), SERVERPROPERTY('ServerName')) <> N'DESKTOP-MBJNK14'
    THROW 51100, 'Unexpected server/database. No changes permitted.', 1;
IF @@TRANCOUNT <> 0
    THROW 51101, 'An outer transaction is not permitted.', 1;

IF @Apply = 0
BEGIN
    SELECT N'REVIEW_ONLY: no backup, INSERT or other database write executed' AS Status,
           @Batch AS ProposedBatch;
    SELECT TableName, ProposedNewRows FROM (VALUES
      ('Departments',1),('Majors',1),('Classes',1),('Users',5),('UserRoles',5),
      ('Students',2),('Lecturers',1),('Companies',1),('InternshipRounds',1),
      ('InternshipPositions',1),('InternshipApplications',2),('InternshipPlacements',1),
      ('InternshipDiaries',2),('InternshipReports',4),('SubmissionFeedbacks',2),('AuditLogs',1)
    ) p(TableName, ProposedNewRows);
    RETURN;
END;

IF ISJSON(@Input) <> 1 OR @Input IS NULL
    THROW 51102, 'The approved caller must supply the private input in memory.', 1;
IF COALESCE(JSON_VALUE(@Input,'$.Approved'),'false') <> 'true'
   OR COALESCE(JSON_VALUE(@Input,'$.PolicyApproved'),'false') <> 'true'
   OR COALESCE(JSON_VALUE(@Input,'$.FilesVerified'),'false') <> 'true'
   OR TRY_CONVERT(decimal(3,2),JSON_VALUE(@Input,'$.MinimumGpa')) IS NULL
   OR TRY_CONVERT(decimal(3,2),JSON_VALUE(@Input,'$.MinimumGpa')) <> 2.00
   OR TRY_CONVERT(int,JSON_VALUE(@Input,'$.MinimumCredits')) IS NULL
   OR TRY_CONVERT(int,JSON_VALUE(@Input,'$.MinimumCredits')) <> 60
    THROW 51103, 'Owner approval, TEST-only academic policy and verified PDFs are required.', 1;

DECLARE @Backup nvarchar(4000) = JSON_VALUE(@Input,'$.BackupPath');
IF NOT EXISTS (
    SELECT 1 FROM msdb.dbo.backupset b
    JOIN msdb.dbo.backupmediafamily m ON m.media_set_id=b.media_set_id
    WHERE b.database_name=DB_NAME() AND b.type='D'
      AND b.database_guid=(SELECT database_guid FROM sys.database_recovery_status WHERE database_id=DB_ID())
      AND b.is_copy_only=1 AND b.has_backup_checksums=1
      AND b.backup_finish_date >= DATEADD(minute,-30,GETDATE())
      AND m.physical_device_name=@Backup
)
    THROW 51104, 'A fresh full COPY_ONLY/CHECKSUM backup of this database is required.', 1;
-- Verify again before the transaction. This does not restore the database.
RESTORE VERIFYONLY FROM DISK=@Backup WITH CHECKSUM, STOP_ON_ERROR;

DECLARE @Accounts TABLE (Code varchar(20) PRIMARY KEY,Email varchar(150) UNIQUE,
    FullName nvarchar(100),RoleCode varchar(50),PasswordHash varchar(255));
INSERT @Accounts VALUES
 ('Admin','test.s2.20261121.admin@example.invalid',N'[TEST] Admin Giai doan 2','Admin',JSON_VALUE(@Input,'$.Passwords.AdminHash')),
 ('Student01','test.s2.20261121.student01@example.invalid',N'[TEST] Sinh vien 01 Giai doan 2','Student',JSON_VALUE(@Input,'$.Passwords.Student01Hash')),
 ('Student02','test.s2.20261121.student02@example.invalid',N'[TEST] Sinh vien 02 Giai doan 2','Student',JSON_VALUE(@Input,'$.Passwords.Student02Hash')),
 ('Lecturer','test.s2.20261121.lecturer@example.invalid',N'[TEST] Giang vien Giai doan 2','Lecturer',JSON_VALUE(@Input,'$.Passwords.LecturerHash')),
 ('Employer','test.s2.20261121.employer@example.invalid',N'[TEST] Doanh nghiep Giai doan 2','Employer',JSON_VALUE(@Input,'$.Passwords.EmployerHash'));
IF EXISTS (SELECT 1 FROM @Accounts WHERE PasswordHash IS NULL OR LEN(PasswordHash)<60)
    THROW 51105, 'Five hashes generated and verified by the existing PasswordHasher are required.', 1;

DECLARE @Files TABLE (Code varchar(20) PRIMARY KEY,FileKey varchar(500) UNIQUE,Prefix varchar(30));
INSERT @Files VALUES
 ('Cv01',JSON_VALUE(@Input,'$.Files.Cv01'),'internship/cv/'),
 ('Cv02',JSON_VALUE(@Input,'$.Files.Cv02'),'internship/cv/'),
 ('Outline',JSON_VALUE(@Input,'$.Files.Outline'),'internship/reports/'),
 ('Midterm',JSON_VALUE(@Input,'$.Files.Midterm'),'internship/reports/'),
 ('Final01',JSON_VALUE(@Input,'$.Files.Final01'),'internship/reports/'),
 ('Final02',JSON_VALUE(@Input,'$.Files.Final02'),'internship/reports/');
IF EXISTS (SELECT 1 FROM @Files WHERE FileKey IS NULL OR LEN(FileKey)<>LEN(Prefix)+36
    OR LEFT(FileKey,LEN(Prefix)) COLLATE Latin1_General_100_BIN2 <> Prefix COLLATE Latin1_General_100_BIN2
    OR RIGHT(FileKey,4) COLLATE Latin1_General_100_BIN2 <> '.pdf'
    OR SUBSTRING(FileKey,LEN(Prefix)+1,32) COLLATE Latin1_General_100_BIN2 LIKE '%[^0-9a-f]%')
    THROW 51106, 'Invalid or duplicate private PDF keys. Caller must also verify actual files.', 1;

DECLARE @Now datetime2(7)=SYSUTCDATETIME();
DECLARE @Today date=CONVERT(date,DATEADD(hour,7,@Now));
DECLARE @Start date=DATEADD(day,-21,@Today),@End date=DATEADD(day,21,@Today);
DECLARE @RegistrationStart datetime2(7)=DATEADD(hour,-7,CONVERT(datetime2(7),DATEADD(day,-28,@Today)));
DECLARE @RegistrationEnd datetime2(7)=DATEADD(second,-1,DATEADD(hour,-7,CONVERT(datetime2(7),DATEADD(day,15,@Today))));
DECLARE @Deadline datetime2(7)=DATEADD(second,-1,DATEADD(hour,-7,CONVERT(datetime2(7),DATEADD(day,8,@Today))));
DECLARE @Department int,@Major int,@Class int,@Term int,@Round int,@Position int;
DECLARE @Admin int,@Student01 int,@Student02 int,@Lecturer int,@Employer int,@App01 int,@Placement int;

BEGIN TRY
    SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
    BEGIN TRANSACTION;
    DECLARE @LockResult int;
    EXEC @LockResult=sys.sp_getapplock @Resource=N'TestData.Stage2.TEST_S2_20261121',
      @LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
    IF @LockResult<0 THROW 51107, 'Cannot acquire the batch lock.', 1;
    -- Use the application's shared administrative lock without modifying the role.
    SELECT RoleId FROM dbo.Roles WITH (UPDLOCK,HOLDLOCK) WHERE RoleCode='Admin';

    IF EXISTS (SELECT 1 FROM dbo.AuditLogs WHERE ActionType='TestData.Stage2.Applied'
        AND EntityName='TestDataBatch' AND EntityId=@Batch)
    BEGIN
        COMMIT;
        SELECT N'ALREADY_APPLIED: no inserts, no password reset, no reseed' AS Status,@Batch AS Batch;
        RETURN;
    END;
    IF EXISTS(SELECT 1 FROM dbo.Departments WHERE DepartmentCode=@Batch)
       OR EXISTS(SELECT 1 FROM dbo.Majors WHERE MajorCode=@Batch)
       OR EXISTS(SELECT 1 FROM dbo.Classes WHERE ClassName=@Batch)
       OR EXISTS(SELECT 1 FROM dbo.Users u JOIN @Accounts a ON a.Email=u.Email)
       OR EXISTS(SELECT 1 FROM dbo.Students WHERE StudentCode IN (@Batch+'_S1',@Batch+'_S2'))
       OR EXISTS(SELECT 1 FROM dbo.Lecturers WHERE LecturerCode=@Batch+'_L1')
       OR EXISTS(SELECT 1 FROM dbo.InternshipRounds WHERE LEFT(RoundName,LEN(@Tag))=@Tag)
       OR EXISTS(SELECT 1 FROM dbo.InternshipPositions WHERE LEFT(Title,LEN(@Tag))=@Tag)
        THROW 51108, 'Namespace collision or partial batch. No overwrite or repair is permitted.', 1;

    IF (SELECT COUNT(*) FROM dbo.Roles)<>4
       OR (SELECT COUNT(*) FROM dbo.Roles WHERE RoleCode IN ('Admin','Student','Lecturer','Employer'))<>4
        THROW 51109, 'Expected exactly the four existing roles.', 1;
    IF (SELECT COUNT(*) FROM dbo.Students s JOIN dbo.Classes c ON c.ClassId=s.ClassId WHERE c.CohortYear='K63')<>318
        THROW 51110, 'K63 baseline changed. Stop for a new read-only review.', 1;
    IF EXISTS(SELECT 1 FROM sys.foreign_keys WHERE is_disabled=1 OR is_not_trusted=1)
       OR EXISTS(SELECT 1 FROM sys.check_constraints WHERE is_disabled=1 OR is_not_trusted=1)
       OR EXISTS(SELECT 1 FROM sys.triggers WHERE parent_class IN (0,1) AND is_disabled=0)
        THROW 51111, 'Unexpected constraint/trigger state. Review again before applying.', 1;
    IF (SELECT COUNT(*) FROM dbo.AcademicTerms WHERE IsCurrent=1 AND StartDate<=@Start AND EndDate>=@End)<>1
        THROW 51112, 'One existing current term must cover the entire TEST period. Do not change real terms.', 1;
    SELECT @Term=TermId FROM dbo.AcademicTerms WHERE IsCurrent=1 AND StartDate<=@Start AND EndDate>=@End;

    -- All seven target tables were empty during planning. Re-review if this changes.
    IF EXISTS(SELECT 1 FROM dbo.InternshipRounds) OR EXISTS(SELECT 1 FROM dbo.InternshipPositions)
       OR EXISTS(SELECT 1 FROM dbo.InternshipApplications) OR EXISTS(SELECT 1 FROM dbo.InternshipPlacements)
       OR EXISTS(SELECT 1 FROM dbo.InternshipDiaries) OR EXISTS(SELECT 1 FROM dbo.InternshipReports)
       OR EXISTS(SELECT 1 FROM dbo.SubmissionFeedbacks)
        THROW 51113, 'Internship baseline changed. Do not mix the planned batch into new real records.', 1;

    -- Digests stay inside SQL Server; no real rows or hashes are exported.
    DECLARE @Protected TABLE(TableName sysname PRIMARY KEY,KeyColumn sysname,UpperId bigint,Digest varbinary(32));
    INSERT @Protected(TableName,KeyColumn) VALUES
      ('Users','UserId'),('UserRoles','UserId'),('Students','StudentId'),('Lecturers','LecturerId'),
      ('Companies','CompanyId'),('Departments','DepartmentId'),('Majors','MajorId'),('Classes','ClassId'),
      ('AcademicTerms','TermId'),('Roles','RoleId'),('RubricTemplates','TemplateId'),
      ('RubricCriteria','CriteriaId'),('AuditLogs','LogId');
    DECLARE @Table sysname,@Key sysname,@Upper bigint,@Digest varbinary(32),@Sql nvarchar(max),@Order nvarchar(200);
    DECLARE preserve_before CURSOR LOCAL FAST_FORWARD FOR SELECT TableName,KeyColumn FROM @Protected ORDER BY TableName;
    OPEN preserve_before;
    FETCH NEXT FROM preserve_before INTO @Table,@Key;
    WHILE @@FETCH_STATUS=0
    BEGIN
      SET @Order=QUOTENAME(@Key)+CASE WHEN @Table='UserRoles' THEN N',[RoleId]' ELSE N'' END;
      SET @Sql=N'SELECT @n=COALESCE(MAX(CONVERT(bigint,'+QUOTENAME(@Key)+N')),0) FROM dbo.'+QUOTENAME(@Table)
        +N'; SELECT @h=HASHBYTES(''SHA2_256'',CONVERT(nvarchar(max),(SELECT * FROM dbo.'+QUOTENAME(@Table)
        +N' WHERE '+QUOTENAME(@Key)+N'<=@n ORDER BY '+@Order+N' FOR JSON PATH,INCLUDE_NULL_VALUES)));';
      EXEC sys.sp_executesql @Sql,N'@n bigint OUTPUT,@h varbinary(32) OUTPUT',@n=@Upper OUTPUT,@h=@Digest OUTPUT;
      UPDATE @Protected SET UpperId=@Upper,Digest=@Digest WHERE TableName=@Table;
      FETCH NEXT FROM preserve_before INTO @Table,@Key;
    END;
    CLOSE preserve_before; DEALLOCATE preserve_before;

    INSERT dbo.Departments(DepartmentCode,DepartmentName,Description)
      VALUES(@Batch,@Tag+N' Khoa kiem tra',N'TEST: du lieu minh hoa, khong phai ho so dao tao thuc te.');
    SET @Department=CONVERT(int,SCOPE_IDENTITY());
    INSERT dbo.Majors(DepartmentId,MajorCode,MajorName) VALUES(@Department,@Batch,@Tag+N' Nganh kiem tra');
    SET @Major=CONVERT(int,SCOPE_IDENTITY());
    INSERT dbo.Classes(MajorId,ClassName,CohortYear) VALUES(@Major,@Batch,'TEST');
    SET @Class=CONVERT(int,SCOPE_IDENTITY());

    DECLARE @Created TABLE(UserId int PRIMARY KEY,Email varchar(150) UNIQUE);
    INSERT dbo.Users(Email,PasswordHash,FullName,IsActive,CreatedAt)
      OUTPUT inserted.UserId,inserted.Email INTO @Created
      SELECT Email,PasswordHash,FullName,1,@Now FROM @Accounts;
    INSERT dbo.UserRoles(UserId,RoleId,AssignedAt)
      SELECT c.UserId,r.RoleId,@Now FROM @Created c JOIN @Accounts a ON a.Email=c.Email
      JOIN dbo.Roles r ON r.RoleCode=a.RoleCode;
    SELECT @Admin=c.UserId FROM @Created c JOIN @Accounts a ON a.Email=c.Email WHERE a.Code='Admin';
    SELECT @Student01=c.UserId FROM @Created c JOIN @Accounts a ON a.Email=c.Email WHERE a.Code='Student01';
    SELECT @Student02=c.UserId FROM @Created c JOIN @Accounts a ON a.Email=c.Email WHERE a.Code='Student02';
    SELECT @Lecturer=c.UserId FROM @Created c JOIN @Accounts a ON a.Email=c.Email WHERE a.Code='Lecturer';
    SELECT @Employer=c.UserId FROM @Created c JOIN @Accounts a ON a.Email=c.Email WHERE a.Code='Employer';
    INSERT dbo.Students(StudentId,StudentCode,ClassId,GPA,AccumulatedCredits,Skills) VALUES
      (@Student01,@Batch+'_S1',@Class,3.25,90,N'TEST - du lieu hoc vu minh hoa'),
      (@Student02,@Batch+'_S2',@Class,3.10,90,N'TEST - du lieu hoc vu minh hoa');
    INSERT dbo.Lecturers(LecturerId,LecturerCode,DepartmentId,MaxInternshipQuota,MaxThesisQuota)
      VALUES(@Lecturer,@Batch+'_L1',@Department,1,0);
    INSERT dbo.Companies(CompanyId,CompanyName,Description,VerificationStatus,VerifiedByUserId)
      VALUES(@Employer,@Tag+N' Don vi minh hoa',N'TEST: khong phai ket qua thuc tap da dien ra.','Approved',@Admin);

    INSERT dbo.InternshipRounds(TermId,DepartmentId,RoundName,RegistrationStart,RegistrationEnd,InternshipStart,InternshipEnd,Status)
      VALUES(@Term,@Department,@Tag+N' Dot thuc tap minh hoa - KHONG PHAI HO SO THUC',@RegistrationStart,@RegistrationEnd,@Start,@End,'Open');
    SET @Round=CONVERT(int,SCOPE_IDENTITY());
    INSERT dbo.InternshipPositions(InternshipRoundId,CompanyId,Title,Description,Requirements,Quota,Deadline,ApprovalStatus,CreatedAt)
      VALUES(@Round,@Employer,@Tag+N' Vi tri thuc tap minh hoa',N'TEST: vi tri de kiem tra giao dien, khong tuyen dung thuc.',N'TEST: chi tai khoan kiem tra cung khoa.',1,@Deadline,'Approved',@Now);
    SET @Position=CONVERT(int,SCOPE_IDENTITY());
    INSERT dbo.InternshipApplications(PositionId,StudentId,CvFileUrl,CoverLetter,AppliedAt,Status,EmployerNote)
      SELECT @Position,@Student01,FileKey,N'TEST: ho so minh hoa.',@Now,'Confirmed',N'TEST: trang thai tiep nhan minh hoa.' FROM @Files WHERE Code='Cv01';
    SET @App01=CONVERT(int,SCOPE_IDENTITY());
    INSERT dbo.InternshipApplications(PositionId,StudentId,CvFileUrl,CoverLetter,AppliedAt,Status,EmployerNote)
      SELECT @Position,@Student02,FileKey,N'TEST: ho so minh hoa thu hai.',@Now,'Rejected',N'TEST: tinh huong tu choi minh hoa.' FROM @Files WHERE Code='Cv02';
    INSERT dbo.InternshipPlacements(InternshipRoundId,StudentId,CompanyId,ApplicationId,SupervisorLecturerId,Status,FinalScore)
      VALUES(@Round,@Student01,@Employer,@App01,@Lecturer,'Active',NULL);
    SET @Placement=CONVERT(int,SCOPE_IDENTITY());
    INSERT dbo.InternshipDiaries(PlacementId,WeekNumber,StartDate,EndDate,TasksPerformed,ResultsAchieved,SubmittedAt,EnterpriseComment,IsConfirmedByEnterprise,LecturerFeedback)
      VALUES(@Placement,1,@Start,DATEADD(day,6,@Start),N'TEST: cong viec minh hoa tuan 1.',N'TEST: ket qua minh hoa.',@Now,N'TEST: nhan xet doanh nghiep minh hoa.',1,N'TEST: nhan xet giang vien minh hoa.'),
            (@Placement,2,DATEADD(day,7,@Start),DATEADD(day,13,@Start),N'TEST: cong viec minh hoa tuan 2.',N'TEST: ket qua minh hoa.',@Now,NULL,0,NULL);
    DECLARE @Reports TABLE(ReportId int PRIMARY KEY,ReportType varchar(30),VersionNumber int);
    INSERT dbo.InternshipReports(PlacementId,ReportType,VersionNumber,FileUrl,StudentNote,SubmittedAt,Status)
      OUTPUT inserted.ReportId,inserted.ReportType,inserted.VersionNumber INTO @Reports
      SELECT @Placement,v.ReportType,v.VersionNumber,f.FileKey,N'TEST: PDF minh hoa, khong phai bai nop thuc.',@Now,v.Status
      FROM (VALUES('Outline',1,'Outline','Approved'),('Midterm',1,'Midterm','Submitted'),
                  ('Final',1,'Final01','RevisionRequired'),('Final',2,'Final02','Submitted'))
           v(ReportType,VersionNumber,FileCode,Status) JOIN @Files f ON f.Code=v.FileCode;
    INSERT dbo.SubmissionFeedbacks(AuthorUserId,InternshipReportId,ThesisSubmissionId,FeedbackContent,RequireRevision,CreatedAt)
      SELECT @Lecturer,ReportId,NULL,N'TEST: nhan xet chap thuan de cuong minh hoa.',0,@Now FROM @Reports WHERE ReportType='Outline'
      UNION ALL
      SELECT @Lecturer,ReportId,NULL,N'TEST: yeu cau sua ban cuoi v1 minh hoa.',1,@Now FROM @Reports WHERE ReportType='Final' AND VersionNumber=1;

    -- Validate the new graph, scope, business limits and actual snapshot counts.
    IF (SELECT COUNT(*) FROM @Created)<>5 OR (SELECT COUNT(*) FROM @Reports)<>4
       OR (SELECT COUNT(*) FROM dbo.UserRoles ur JOIN @Created c ON c.UserId=ur.UserId)<>5
       OR (SELECT COUNT(*) FROM dbo.Students WHERE ClassId=@Class)<>2
       OR (SELECT COUNT(*) FROM dbo.InternshipApplications WHERE PositionId=@Position)<>2
       OR (SELECT COUNT(*) FROM dbo.InternshipPlacements WHERE InternshipRoundId=@Round)<>1
       OR (SELECT COUNT(*) FROM dbo.InternshipDiaries WHERE PlacementId=@Placement)<>2
       OR (SELECT COUNT(*) FROM dbo.SubmissionFeedbacks f JOIN @Reports r ON r.ReportId=f.InternshipReportId)<>2
        THROW 51114, 'TEST row counts do not match the approved plan.', 1;
    IF EXISTS(SELECT 1 FROM dbo.InternshipPlacements p JOIN dbo.InternshipApplications a ON a.ApplicationId=p.ApplicationId
       JOIN dbo.InternshipPositions pos ON pos.PositionId=a.PositionId
       WHERE p.PlacementId=@Placement AND (a.Status<>'Confirmed' OR a.StudentId<>p.StudentId
       OR p.CompanyId<>pos.CompanyId OR p.InternshipRoundId<>pos.InternshipRoundId OR p.FinalScore IS NOT NULL))
        THROW 51115, 'Placement/application ownership or score mismatch.', 1;
    IF (SELECT COUNT(*) FROM dbo.InternshipPlacements WHERE SupervisorLecturerId=@Lecturer AND InternshipRoundId=@Round AND Status IN ('Active','PendingApproval'))>1
       OR (SELECT COUNT(*) FROM dbo.InternshipApplications a JOIN dbo.InternshipPlacements p ON p.ApplicationId=a.ApplicationId WHERE a.PositionId=@Position AND p.Status<>'Dropped')>1
        THROW 51116, 'TEST quota or lecturer limit exceeded.', 1;

    -- One truthful maintenance event, not a fabricated history of user actions.
    INSERT dbo.AuditLogs(ActorUserId,ActionType,EntityName,EntityId,DetailDescription,CreatedAt)
      VALUES(NULL,'TestData.Stage2.Applied','TestDataBatch',@Batch,
      N'TEST snapshot: 5 accounts; separate TEST department/major/class; 13 internship rows; no K63 data or final scores changed.',@Now);

    DECLARE preserve_after CURSOR LOCAL FAST_FORWARD FOR SELECT TableName,KeyColumn,UpperId,Digest FROM @Protected ORDER BY TableName;
    DECLARE @Before varbinary(32);
    OPEN preserve_after;
    FETCH NEXT FROM preserve_after INTO @Table,@Key,@Upper,@Before;
    WHILE @@FETCH_STATUS=0
    BEGIN
      SET @Order=QUOTENAME(@Key)+CASE WHEN @Table='UserRoles' THEN N',[RoleId]' ELSE N'' END;
      SET @Sql=N'SELECT @h=HASHBYTES(''SHA2_256'',CONVERT(nvarchar(max),(SELECT * FROM dbo.'+QUOTENAME(@Table)
        +N' WHERE '+QUOTENAME(@Key)+N'<=@n ORDER BY '+@Order+N' FOR JSON PATH,INCLUDE_NULL_VALUES)));';
      EXEC sys.sp_executesql @Sql,N'@n bigint,@h varbinary(32) OUTPUT',@n=@Upper,@h=@Digest OUTPUT;
      IF @Digest IS NULL OR @Before IS NULL OR @Digest<>@Before
        THROW 51117, 'Pre-existing data changed. Rolling back the entire TEST batch.', 1;
      FETCH NEXT FROM preserve_after INTO @Table,@Key,@Upper,@Before;
    END;
    CLOSE preserve_after; DEALLOCATE preserve_after;
    COMMIT;
    SELECT N'APPLIED_TEST_DATA' AS Status,@Batch AS Batch,@Round AS TestRoundId,
      @Department AS TestDepartmentId,@Class AS TestClassId,@Position AS TestPositionId,@Placement AS TestPlacementId;
    SELECT a.Code,c.UserId FROM @Created c JOIN @Accounts a ON a.Email=c.Email ORDER BY a.Code;
    SELECT Code,FileKey FROM @Files ORDER BY Code;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK;
    THROW;
END CATCH;
```

</details>

**Dừng chờ duyệt nội dung script seed theo yêu cầu trực tiếp của chủ dự án.** Chưa có 31 dòng TEST trong SQL, chưa chỉnh cấu hình thật, chưa xác minh UI/HTTP sau seed; không commit/push hoặc triển khai tiếp.

## Chuẩn bị dữ liệu TEST Giai đoạn 2 trên database hiện tại — 21/11/2026

**Chỉ chuẩn bị, chờ phê duyệt cuối.** Theo thay đổi kế hoạch của chủ dự án, không tạo database DEMO riêng, chỉ đề xuất bộ TEST tối thiểu trên **DESKTOP-MBJNK14 / DO_AN_TOT_NGHIEP**. Phương án DEMO database riêng trong báo cáo 20/11 bên dưới trở thành lịch sử. Không chuyển sang khóa luận, không đánh dấu nghiệm thu Giai đoạn 2.

Đã đọc báo cáo 20/11 và đối chiếu SELECT lần cuối lúc **21/11/2026 00:05:40 (UTC+7)**: số dòng 31 bảng nghiệp vụ/phụ không đổi so với lượt đọc đầu; bảy bảng thực tập nêu trong nhiệm vụ vẫn đều 0. Vẫn có 321 Users, 321 UserRoles, 318 Students K63/7 lớp đang hoạt động, 1 Lecturer, 1 Company Approved, 651 audit. Không có orphan ở 52 FK, vi phạm ở 50 CHECK hoặc trùng ở 62 index UNIQUE gồm PK/sysdiagrams; không thấy FK/CHECK bị tắt hoặc untrusted. Mã TEST dự kiến chưa tồn tại.

### Phạm vi để chủ dự án duyệt

Batch **TEST_S2_20261121**, mọi tài khoản/mã/tên đợt/tin/nội dung/PDF đều nhận diện TEST và ghi rõ không phải hồ sơ thực tập thực tế. Tạo khoa/ngành/lớp TEST riêng giúp sinh viên K63 không thấy tin TEST trong truy vấn Student theo khoa. Admin sẽ thấy các số đếm tổng tăng; dashboard không có bộ lọc toàn cục ẩn TEST. Muốn ẩn TEST khỏi tất cả thống kê cần tác vụ source riêng, chưa thực hiện.

| Bảng | Hiện có | Bổ sung | Sau seed dự kiến | Mục đích |
| --- | --- | --- | --- | --- |
| Departments | 1 | +1 | 2 | Khoa TEST riêng, không sửa khoa CNTT. |
| Majors | 1 | +1 | 2 | Ngành thuộc khoa TEST. |
| Classes | 7 | +1 | 8 | Lớp TEST, CohortYear=TEST, không thêm người vào lớp K63. |
| Users | 321 | +5 | 326 | 1 Admin TEST, 2 Student TEST, 1 Lecturer TEST, 1 Employer TEST. |
| UserRoles | 321 | +5 | 326 | Dùng bốn RoleCode hiện có; không thêm role hoặc thay quyền cũ. |
| Students | 318 | +2 | 320 | GPA 3,25/3,10 và 90 tín chỉ chỉ cho người TEST mới. |
| Lecturers | 1 | +1 | 2 | Lecturer TEST cùng khoa TEST, hạn mức thực tập 1. |
| Companies | 1 | +1 | 2 | Employer TEST Approved/hoạt động; người duyệt là Admin TEST. |
| InternshipRounds | 0 | +1 | 1 | Open, khoa TEST, dùng học kỳ hiện hành có sẵn. |
| InternshipPositions | 0 | +1 | 1 | Approved, chỉ tiêu 1; tiêu đề/nội dung ghi TEST, không tuyển dụng thực. |
| InternshipApplications | 0 | +2 | 2 | 1 Confirmed, 1 Rejected; hai Student TEST, hai CV thật riêng. |
| InternshipPlacements | 0 | +1 | 1 | Active, liên kết đúng hồ sơ Confirmed; giao Lecturer TEST; FinalScore=NULL. |
| InternshipDiaries | 0 | +2 | 2 | Tuần 1 đã xác nhận/có nhận xét, tuần 2 chưa xác nhận; ngày trong quá khứ. |
| InternshipReports | 0 | +4 | 4 | Outline v1 Approved; Midterm v1 Submitted; Final v1 RevisionRequired và v2 Submitted. |
| SubmissionFeedbacks | 0 | +2 | 2 | Lecturer TEST duyệt Outline và yêu cầu sửa Final v1; đúng phiên bản, không có ThesisSubmissionId. |
| AuditLogs | 651 | +1 | 652 | TestData.Stage2.Applied, actor NULL, ghi việc tạo batch có thực; không giả lịch sử thao tác của ai. |

Tổng **31 bản ghi mới / 16 bảng**: 17 bản ghi tài khoản/hồ sơ/danh mục TEST, 13 bản ghi ở bảy bảng thực tập, 1 audit batch. Đây là số sau seed, chưa gồm audit hoặc bài nộp mới nếu sau đó chủ dự án yêu cầu thao tác UI có ghi. Các bảng khác không bổ sung: Roles, AcademicTerms, rubric, đánh giá/điểm, thông báo, khóa luận, sysdiagrams.

318 sinh viên K63 vẫn là **318**, thuộc đúng bảy lớp cũ. Tổng Students sẽ là 320 vì thêm hai người thuộc CohortYear=TEST. Không sửa mật khẩu, quyền, trạng thái, học vụ, GPA/tín chỉ, hồ sơ hoặc dữ liệu lịch sử của tài khoản hiện có. Không đăng nhập bằng mật khẩu thật để kiểm thử; cả bốn vai trò dùng tài khoản TEST riêng. Email TEST dùng miền example.invalid; mật khẩu sinh riêng bằng cơ chế hiện hành và bàn giao riêng, không lưu vào source/README/script hoặc log.

### Điều kiện, thời gian và tệp

- Cấu hình thật vẫn thiếu Internship:Eligibility và 318 K63 vẫn có tín chỉ 0; chưa thay đổi các giá trị này. **Đề xuất chờ duyệt: GPA tối thiểu 2,00 và tín chỉ tối thiểu 60 chỉ cho đúng đợt TEST mới**, không đặt Default toàn hệ thống. Hai Student TEST có GPA 3,25/3,10, tín chỉ 90 khi tạo mới; không dùng điểm/tín chỉ để chỉnh hoặc mở quyền cho K63.
- Sau khi nhận TestRoundId từ seed, nạp hai khóa Internship__Eligibility__Rounds__<id>__MinimumGpa và MinimumCredits vào môi trường tạm của phiên website kiểm tra. Không sửa connection string, service hoặc logic kiểm tra; không tự sửa appsettings hiện tại. Nếu cần thao tác trên chính phiên website đang mở, phải nạp cấu hình tương ứng đúng phiên trước khi thử ghi, không coi việc cấu hình một tiến trình khác là đã cấu hình website đó.
- T0 là ngày Việt Nam khi áp dụng: thực tập T0-21 đến T0+21, đăng ký T0-28 đến hết T0+14, hạn tin hết T0+7; datetime2 lưu UTC. Học kỳ đang có phải bao phủ toàn bộ giai đoạn, nếu không thì dừng, không sửa lịch học kỳ thật. Tuần nhật ký 1/2 nằm trong đợt và trước hôm nay. Trạng thái/lịch này là snapshot minh họa, không phải khẳng định thực tập đã diễn ra.
- Chuẩn bị **6 PDF thật** sau khi có phép: 2 CV + 4 báo cáo, có chữ TEST và nội dung tổng hợp, xem được trong trình đọc PDF. Dùng kho PrivateInternshipFiles đang cấu hình (mặc định App_Data/InternshipFiles, ngoài wwwroot), tên GUID mới; CV <=5 MB, báo cáo <=10 MB. Lập manifest khóa/hash/tệp sở hữu batch, kiểm tra tồn tại/đọc được trước khi tham chiếu SQL. Chưa tạo file PDF trong lượt này.

### Backup và khả năng khôi phục

Đã kiểm tra bằng SELECT: có quyền BACKUP DATABASE, thư mục backup mặc định của SQL Server tồn tại; ổ C còn khoảng 69.399 MB. ROWS đang cấp phát 72 MB, LOG 8 MB; đây không phải kích thước .bak dự kiến. msdb có một full backup ngày 13/11/2026 (file còn tồn tại, khoảng 6,45 MB), không có backup checksum. Chưa chạy VERIFYONLY hoặc thử phục hồi bản đó, không coi là backup đủ mới cho lần bổ sung này.

Sau phê duyệt mới tạo file mới, không ghi đè:

`C:\Program Files\Microsoft SQL Server\MSSQL16.MSSQLSERVER\MSSQL\Backup\DO_AN_TOT_NGHIEP_before_TEST_S2_20261121_<UTC>_<GUID>.bak`

Thiết kế backup dùng COPY_ONLY, CHECKSUM, COMPRESSION, STOP_ON_ERROR; rồi RESTORE VERIFYONLY WITH CHECKSUM, STOP_ON_ERROR. COPY_ONLY không thay differential base của quy trình backup hiện có. Bản .bak chứa dữ liệu thật nên chỉ giữ cục bộ trong thư mục kiểm soát quyền, không upload/Git. Xem [Microsoft về COPY_ONLY](https://learn.microsoft.com/en-us/sql/relational-databases/backup-restore/copy-only-backups-sql-server?view=sql-server-ver16).

**Giới hạn cần duyệt rõ:** VERIFYONLY kiểm tra tính đầy đủ/đọc được/checksum, không thay một lần restore và kiểm tra dữ liệu thực. Hiện chưa chứng minh khôi phục thật. Nếu cần restore drill, chủ dự án phải chỉ định và cho phép đích phục hồi cách ly; không tự tạo database mới hoặc restore đè database chính. Xem [Microsoft về VERIFYONLY](https://learn.microsoft.com/en-us/sql/t-sql/statements/restore-statements-verifyonly-transact-sql?view=sql-server-ver16).

Chưa tạo .bak hoặc chạy bất kỳ lệnh BACKUP/RESTORE nào trong lượt chuẩn bị. Quyền SQL, thư mục tồn tại và dung lượng trống không chứng minh tài khoản dịch vụ chắc chắn ghi được file; phải kiểm tra kết quả backup sau khi được phép.

### Thiết kế script và chống chạy trùng

Hai bản nháp đã viết để xem xét, **chưa chạy**, chưa xác minh cú pháp bằng thực thi SQL:

- Backup DRAFT (tham chiếu lịch sử ngoài gói Git): mặc định ExecuteBackup=0, kiểm tra đúng server/database và tên file mới; khi được phép mới backup và VERIFYONLY. Không có RESTORE DATABASE/DROP/CREATE DATABASE.
- Seed DRAFT (tham chiếu lịch sử ngoài gói Git): mặc định Apply=0 qua SESSION_CONTEXT; bí mật đầu vào chỉ truyền tham số trong bộ nhớ, không sửa file để điền mật khẩu/hash. Không thực thi bản nháp này trong lượt chuẩn bị.

Thiết kế khi áp dụng:

1. Kiểm tra đúng DESKTOP-MBJNK14/DO_AN_TOT_NGHIEP; xác nhận phê duyệt, policy chỉ TEST và sáu PDF đã kiểm tra. Caller kiểm tra marker trước khi tạo lại mật khẩu/PDF/backup để tránh phát sinh file thừa.
2. Yêu cầu full COPY_ONLY backup mới của đúng database GUID, có checksum và không quá 30 phút, rồi VERIFYONLY lại ngoài transaction. Bố trí khoảng thao tác không có người khác ghi nghiệp vụ; backup có trước các ghi mới phát sinh không bao phủ được chúng.
3. SET XACT_ABORT ON, transaction Serializable, khóa batch bằng sp_getapplock và khóa role Admin giống service. Marker đã có thì no-op, không reset; mã/email/danh mục TEST đã có mà chưa có marker thì dừng, không sửa bản ghi xung đột.
4. Kiểm tra baseline K63=318, đúng bốn role, học kỳ bao phủ lịch TEST, không trigger/constraint bất thường; nếu bảy bảng thực tập không còn trống thì dừng để rà soát lại. Không disable FK/CHECK hoặc reseed identity.
5. Lấy fingerprint các dòng có sẵn của 13 bảng tài khoản/danh mục/rubric/audit ngay trong SQL Server; không xuất hàng dữ liệu hoặc hash. Chỉ tạo dòng mới theo thứ tự FK: khoa/ngành/lớp -> Users/UserRoles/hồ sơ -> đợt/tin -> đơn/phân công -> nhật ký/báo cáo -> phản hồi.
6. Kiểm tra số lượng/quan hệ mới, Company Approved/role hoạt động, cùng khoa, hồ sơ Confirmed khớp Student/Company/Round, chỉ tiêu 1, Lecturer TEST hạn mức 1, UNIQUE tuần/phiên bản, feedback đúng bài, không điểm cuối. SQL tiếp tục thực thi đầy đủ FK/UNIQUE/CHECK đang bật. So sánh fingerprint trước/sau cho các dòng cũ; có lệch thì rollback.
7. Chỉ ghi một audit thật TestData.Stage2.Applied (ActorUserId=NULL), batch TEST_S2_20261121; không dựng audit Account.Update/duyệt/nộp bài của người thật. COMMIT toàn bộ 31 dòng rồi trả ID TEST và file keys để lập manifest; không trả hash/mật khẩu. Caller dọn SESSION_CONTEXT và đóng kết nối trong finally.

Nếu SQL thất bại, rollback toàn bộ batch; chỉ dọn đúng file GUID mới do batch tạo và không còn tham chiếu. Identity có thể để lại khoảng trống sau rollback, không reset identity để lấp số. Nếu đã commit, không tự xóa dữ liệu TEST hoặc phục hồi toàn bộ database chính: dừng, rà soát manifest/tham chiếu và xin quyết định khôi phục. Full restore có thể làm mất ghi hợp lệ sau thời điểm backup; không dùng WITH REPLACE hoặc tự restore đè. Bản .bak không sao lưu PDF, vì vậy phải giữ manifest và bảo toàn thư mục tệp riêng tư.

### Kiểm tra giao diện sau khi được phê duyệt và thực hiện

Chỉ dùng tài khoản TEST trong các browser context riêng: Admin thấy đợt/tin/phân công TEST; Employer thấy tin, cả hai hồ sơ và thực tập sinh của mình; Student01 thấy phân công/nhật ký/bốn bản báo cáo/phản hồi; Student02 thấy hồ sơ bị từ chối và bị chặn tải bài/CV không thuộc mình; Lecturer TEST thấy đúng phân công và nội dung được giao. Không thu thập ảnh/HTML chứa danh sách cá nhân thật. Đối chiếu tải sáu PDF qua endpoint có quyền, trạng thái và phản hồi theo đúng phiên bản.

Kiểm tra mặc định là xem/tải/phân quyền. Nếu cần POST để minh họa thêm, chỉ thao tác trên ID TEST đã ghi manifest, báo rõ số dòng/audit phát sinh thêm; không tự ghi thêm dữ liệu để chạy trọn runner vốn được thiết kế cho RAM. Không coi lượt này là bằng chứng native concurrency hoặc nghiệm thu thay chủ dự án. Dừng đúng tiến trình/cổng kiểm tra do mình mở, giữ nguyên website có sẵn.

**Phê duyệt còn chờ:** 31 bản ghi + 6 PDF; 5 tài khoản TEST có Admin TEST được quyền quản trị toàn ứng dụng; ngưỡng 2.0/60 riêng đợt TEST và cấu hình tạm; tạo backup mới + VERIFYONLY với giới hạn chưa thử restore. Không có thay đổi database, cấu hình hay source ứng dụng trong lượt này. Chỉ cập nhật hai README và thêm hai bản nháp SQL; không commit/push.

## Kiểm tra SQL Server và phương án DEMO — 20/11/2026

**Ghi chú kế hoạch mới ngày 21/11/2026:** phương án tạo database DEMO riêng bên dưới chỉ giữ làm lịch sử, đã được thay bằng phương án TEST Giai đoạn 2 trên database hiện tại ở mục phía trên. Chưa có dữ liệu nào được bổ sung theo hai phương án.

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

Bằng chứng code chính: [DbContext](Data/DoAnDbContext.cs), [partial model](Data/DoAnDbContext.Management.cs), [điều kiện thực tập](Features/Internship/Services/InternshipSupport.cs), [tuyển thực tập](Features/Internship/Services/InternshipRecruitmentService.cs), [phân công/báo cáo](Features/Internship/Services/InternshipPlacementService.cs), [tệp riêng tư](Features/Internship/Services/PrivateInternshipFiles.cs), [dashboard](Features/Shared/Services/DashboardService.cs).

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

**Đã áp dụng lên SQL Server chính:** xóa đúng **1** liên kết Student thừa trên Admin, giữ Admin và thêm **1** audit `Account.Update` để cookie cũ của tài khoản đó phải đăng nhập lại. Actor của tác vụ bảo trì để NULL, không giả danh tài khoản Admin. Script sửa quyền có điều kiện (tham chiếu lịch sử ngoài gói Git) mặc định `@Apply = 0` chỉ xem số ứng viên; lượt sửa được yêu cầu này bật áp dụng trong bộ nhớ. Có transaction Serializable, khóa chung role Admin, chặn nếu có hơn một ứng viên hoặc số dòng ảnh hưởng khác dự kiến. Không chạy lại script khởi tạo/seed, không đổi schema và không dùng database chính cho fixture hay thử rollback.

| Vai trò trong SQL sau sửa | RoleId thực tế | Số tài khoản | Hồ sơ khớp vai trò |
| --- | --- | --- | --- |
| Student | 1 | 318 | 318/318 |
| Lecturer | 2 | 1 | 1/1 |
| Employer | 4 | 1 | 1/1, Approved |
| Admin | 5 | 1 | Không yêu cầu hồ sơ tác nghiệp |

Khoảng trống RoleId là hợp lệ; ứng dụng cấp/kiểm tra theo `RoleCode`, không suy diễn quyền từ thứ tự seed hoặc đánh lại số ID. Đọc lại SQL sau commit: không còn role tác nghiệp thiếu hồ sơ và không còn Admin kiêm Student không có hồ sơ. Trong cùng transaction áp dụng, đã đối chiếu dấu SHA-256 của bảng trước/sau, chỉ xuất kết quả đúng/sai, không xuất dữ liệu hoặc dấu băm: **Users, Roles, Students, Lecturers, Companies và mọi liên kết quyền khác đều không đổi**. Bảo toàn mật khẩu, trạng thái tài khoản, dữ liệu sinh viên và thông tin doanh nghiệp.

**Sửa phòng ngừa trong ứng dụng:** `AccessRoles` giờ yêu cầu có hồ sơ Student/Lecturer tương ứng; Employer tiếp tục cần Company Approved. Tải đủ hồ sơ khi đăng nhập, kiểm tra cookie và cấp cookie mới sau đổi mật khẩu. Quyền được gán vẫn hiện đầy đủ cho Admin quản lý; tài khoản nhiều vai trò chỉ nhận quyền đủ điều kiện, không bị lặp đăng nhập vì một role thừa thiếu hồ sơ. Cookie Student/Lecturer mất hiệu lực khi hồ sơ tương ứng không còn. Không thay cơ chế cookie, PasswordHasher hoặc quyền Admin.

- File ứng dụng: [AccountService.cs](Features/Account/Services/AccountService.cs), [AccountCookieEvents.cs](Security/AccountCookieEvents.cs), [AccountController.cs](Features/Account/Controllers/AccountController.cs). Giữ nguyên các thay đổi chưa commit có sẵn.
- Kiểm thử mới: RoleProfiles.cs (tham chiếu lịch sử ngoài gói Git), nối vào runner Giai đoạn 1 (tham chiếu lịch sử ngoài gói Git). Thêm **34 assertion** gồm ma trận 4×4 với RoleId 1/2/4/5, role thiếu hồ sơ, tài khoản nhiều role có một hồ sơ thiếu, cookie cũ và đăng nhập mới sau mất hồ sơ. Tất cả dữ liệu giả chỉ ở SQLite RAM.
- Build ba project `Stage1.Checks`, `EmployerAccess.Checks`, `Stage2.Checks` từ workspace root bằng `dotnet build <project> --no-restore -p:UseSharedCompilation=false -p:UseAppHost=false -nodeReuse:false -p:OutDir=F:/DO_AN_TOT_NGHIEP/.qa/role-sql-review-20261119/`: cả ba exit code **0**, **0 cảnh báo, 0 lỗi**. `git diff --check` cho ba file ứng dụng đạt.
- Chạy từng DLL bằng `dotnet F:/DO_AN_TOT_NGHIEP/.qa/role-sql-review-20261119/<suite>.dll`: **Stage1.Checks 241/0/0**, **EmployerAccess.Checks 55/0/0**, **Stage2.Checks 109/0/0** theo Passed/Failed/Skipped, cả ba exit code **0**. Tổng **405 assertion đạt** bằng SQLite RAM/TestServer; không truy cập SQL Server trong các bộ kiểm tra. Kiểm tra đổi/khôi phục mật khẩu bốn vai trò và quyền theo hồ sơ/phân công vẫn đạt.
- Các runner đã kết thúc; không mở cổng HTTP kiểm thử. Output build giữ tại `.qa/role-sql-review-20261119/`. Website có sẵn PID **10288** được giữ nguyên, chưa khởi động lại để nạp code phòng ngừa mới; phần sửa liên kết quyền SQL đã commit. Cần chạy lại website để nạp code mới và đăng nhập lại tài khoản bị sửa quyền. Chưa kiểm chứng giao diện trên phiên website thật hoặc kiểm thử tải/cạnh tranh SQL Server cho thay đổi này.

## Làm rõ lối vào đăng tin doanh nghiệp — 19/11/2026

Chủ dự án chưa thấy chức năng đăng tin. Controller và biểu mẫu đăng tin thực tập đã có; trước lượt này, nút đăng tin chỉ nằm trong danh sách của mục “Thực tập”. Đã thêm mục **Đăng tin thực tập** vào menu doanh nghiệp, đổi nhãn danh sách thành **Tin tuyển thực tập**, đồng thời thêm nút **Đăng tin thực tập** và **Quản lý tin đã đăng** ngay trên Tổng quan doanh nghiệp. Menu đánh dấu đúng mục đang mở. Chỉ sửa giao diện; giữ nguyên quyền Employer đã duyệt, đợt đang mở và quy trình gửi Admin duyệt.

- File sửa: [sidebar dashboard](Views/Shared/_DashboardSidebar.cshtml), [Tổng quan dashboard](Views/Shared/_DashboardOverview.cshtml) và README này. Giữ các thay đổi chưa commit có sẵn.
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
| Stage2.Checks (tham chiếu lịch sử ngoài gói Git) | **Passed: 109, Failed: 0, Skipped: 0**, exit code 0; SQLite RAM/TestServer, form/cookie/CSRF thật |
| Chrome Giai đoạn 2 (tham chiếu lịch sử ngoài gói Git) | **Passed: 30, Failed: 0, Skipped: 0**, exit code 0; luồng bốn vai trò từ mở đợt tới nhận xét báo cáo, hai phiên bản và responsive |
| Hồi quy `Stage1.Checks` trên code ứng dụng mới | **Passed: 207, Failed: 0, Skipped: 0**, exit code 0 |
| Hồi quy Chrome Giai đoạn 1 | **Passed: 16, Failed: 0, Skipped: 0**, exit code 0; thêm/import/Excel bàn giao và giao diện Admin |
| Build ứng dụng và hai project Stage1/Stage2 | **0 cảnh báo, 0 lỗi**, exit code 0; output tách biệt để không ghi đè DLL website đang chạy |

Các con số là số assertion có PASS, gồm cả đăng nhập chuẩn bị phiên, không phải số quy trình độc lập. Các ca từ chối gồm sai role/chủ sở hữu, thiếu CSRF, trường giả, thiếu/thấp GPA hoặc tín chỉ, CV giả định dạng/quá dung lượng, nộp trùng, hết hạn, form cũ, vượt chỉ tiêu/hạn mức, giảng viên khác khoa và tải/ghi tệp sai phân công. Đã sửa lỗi bind phiên bản trống trên form tạo mới, xác nhận lại bằng cả HTTP và Chrome; thiếu hạn ứng tuyển trả lỗi validation thay vì lỗi server. Phản hồi báo cáo được tính vào phiên bản chống form cũ ngay cả khi trạng thái báo cáo không đổi.

**Dọn sau test:** RAM và các thư mục fixture/DevMail/CV/báo cáo trong TEMP đã được dọn khi runner kết thúc; không lưu screenshot hoặc báo cáo riêng. Không còn tiến trình Stage1/Stage2/Chrome thử; các cổng loopback **64496, 57757, 63107, 62471** đã giải phóng. Đã xóa thư mục build tạm `.qa/stage2-review-mwmekotr` sau khi xác minh đúng đường dẫn và tiến trình. Website có sẵn PID **16680** được giữ nguyên; chưa khởi động lại website thật để nạp code mới. Khi xem trên website thật, cần dừng phiên cũ đúng terminal rồi chạy lại; chưa mở đợt hoặc tạo dữ liệu minh họa trên database chính.

### File liên quan và cách chạy lại/demo

- Controller mới: `Areas/Admin/Controllers/InternshipRoundsController.cs`, `Controllers/{Employer,Student,Lecturer}InternshipsController.cs`, `InternshipControllerBase.cs`, `InternshipFilesController.cs`. `DashboardController.Internships` chuyển tới màn hình mới.
- Service mới: `InternshipRoundService.cs`, `InternshipRecruitmentService.cs`, `InternshipPlacementService.cs`, `InternshipSupport.cs`/`InternshipPolicy`, `PrivateInternshipFiles.cs`; đăng ký DI trong `Program.cs`.
- View model: [InternshipViewModels.cs](Features/Internship/ViewModels/InternshipViewModels.cs). Giao diện: [Views/Internships](Features/Internship/Views/Internships), [internships.css](wwwroot/css/internships.css); sửa `_DashboardLayout.cshtml` và `_DashboardSidebar.cshtml` để nạp CSS có phạm vi và thêm menu, không sửa bundle vendor.
- Kiểm tra: tests/Stage2.Checks (tham chiếu lịch sử ngoài gói Git) gồm `Program.cs`, `Workflow.cs`, `FailureChecks.cs`, `BrowserHost.cs`, `browser-checks.cjs`, project console `net10.0`. Dùng các phiên bản MVC.Testing/SQLite đã có; không đổi dependency ứng dụng. `tests/Stage1.Checks/TestApp.cs` thêm cấu hình tùy chọn cho fixture RAM; bộ Stage1 vẫn đạt 207/16 như trên. Các thay đổi chưa commit từ trước được giữ nguyên.

Các lệnh dưới đây chạy từ `F:\DO_AN_TOT_NGHIEP`, dùng output riêng như lượt đã kiểm tra. Thư mục output của lượt này đã được xóa; build sẽ tạo lại khi chủ dự án chạy lệnh:

```powershell
$reviewOut = 'F:/DO_AN_TOT_NGHIEP/.qa/stage2-review-mwmekotr'
dotnet restore tests/Stage2.Checks/Stage2.Checks.csproj --no-dependencies --ignore-failed-sources
dotnet build tests/Stage2.Checks/Stage2.Checks.csproj --no-restore -p:UseSharedCompilation=false -p:UseAppHost=false -nodeReuse:false ("-p:OutDir=$reviewOut/")
dotnet "$reviewOut/Stage2.Checks.dll"
$env:STAGE2_CHECKS_DLL = "$reviewOut/Stage2.Checks.dll"
node tests/Stage2.Checks/browser-checks.cjs
```

Để tự xem giao diện và sửa dữ liệu GPA giả trong RAM, sau build có thể mở terminal riêng chạy `dotnet "$reviewOut/Stage2.Checks.dll" --browser-host`, mở URL loopback được in sau `STAGE2_BROWSER_READY`. Các tài khoản fixture được định nghĩa trong TestApp.cs (tham chiếu lịch sử ngoài gói Git) và `Stage2.Checks/Program.cs`; không dùng tài khoản thật cho demo RAM. Ngưỡng demo đã có 2.0/60; khoa/học kỳ và GPA giả được chuẩn bị, đợt/tin vẫn do Admin/Employer tạo qua giao diện. Nhấn Enter tại terminal để dừng; dữ liệu và tệp demo được dọn. Demo không thay cấu hình kết nối của website thật.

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
- File sửa: [StudentAccountViewModels.cs](Areas/Admin/ViewModels/StudentAccountViewModels.cs), [StudentAccountService.cs](Areas/Admin/Services/StudentAccountService.cs), [Students/Index.cshtml](Areas/Admin/Views/Students/Index.cshtml).
- [AdminBootstrap.cs](Security/AdminBootstrap.cs) nhận thêm `TextReader` tùy chọn để kiểm tra nhập CLI độc lập và hai lần gọi đồng thời. Cách gọi `--create-admin`, đọc stdin, che mật khẩu trên terminal và điều kiện tạo Admin ngoài thực tế giữ nguyên.
- Giữ phần kiểm tra quyền Employer đã làm trước đó; không sửa Entity scaffold, migration, cấu trúc/dữ liệu database chính hoặc dependency ứng dụng. Không triển khai controller/service nghiệp vụ thực tập hay khóa luận.

### Kết quả đã thực hiện

| Bộ kiểm tra | Kết quả và bằng chứng |
| --- | --- |
| Stage1.Checks (tham chiếu lịch sử ngoài gói Git) | **Passed: 207, Failed: 0, Skipped: 0**, exit code 0; SQLite RAM, TestServer, cookie và antiforgery thật |
| Chrome browser checks (tham chiếu lịch sử ngoài gói Git) | **Passed: 16, Failed: 0, Skipped: 0**, exit code 0; Chrome headless với tài khoản giả và bridge loopback tới TestServer |
| StudentProvisioning.UnitChecks (tham chiếu lịch sử ngoài gói Git) | Chạy lại thành công, 46 dòng PASS; xuất/đọc tới 10.000 dòng và tạo 1.000 tài khoản trong RAM, không ghi SQL Server |
| EmployerAccess.Checks (tham chiếu lịch sử ngoài gói Git) | Chạy lại sau build: **Passed: 55, Failed: 0, Skipped: 0**, exit code 0 |
| Bảo vệ cấu hình SQL test | Đã xác nhận từ chối `DO_AN_TOT_NGHIEP` trước khi kết nối và từ chối chế độ ghi thiếu cờ xác nhận; đây là kiểm tra cấu hình, không phải kiểm thử native SQL Server |
| Build | Ứng dụng và các project kiểm tra đã build 0 cảnh báo, 0 lỗi |

Các số trên là số phép kiểm tra/assertion có kết quả PASS, không phải số luồng nghiệp vụ độc lập. Bộ mới ở tests/Stage1.Checks (tham chiếu lịch sử ngoài gói Git) gồm `TestApp.cs`, `Checks.cs`, `Program.cs`, `Students.cs`, `Management.cs`, `Registrations.cs`, `DataScopes.cs`, `Authentication.cs`, `Bootstrap.cs`, `Concurrency.cs`, `BrowserHost.cs`, `browser-checks.cjs` và file project. Không thay thế các bộ kiểm tra hiện có.

File hướng dẫn được cập nhật: [ngữ cảnh run-tests](.agents/skill-overlays/dotnet-test/run-tests.md), bổ sung runner RAM/browser và giới hạn chế độ SQL. File ghi kết quả được cập nhật là `README.md` này; hai file `AGENTS.md` và nội dung các Skill gốc giữ nguyên trong lượt hoàn thiện Giai đoạn 1.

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
- File ứng dụng đã sửa: [AccountService.cs](Features/Account/Services/AccountService.cs), [AccountController.cs](Features/Account/Controllers/AccountController.cs), [AccountCookieEvents.cs](Security/AccountCookieEvents.cs). Không sửa View, Entity scaffold, schema, migration, dependency ứng dụng hoặc luồng duyệt đăng ký.
- Thêm bộ console checks riêng: EmployerAccess.Checks.csproj (tham chiếu lịch sử ngoài gói Git), Program.cs (tham chiếu lịch sử ngoài gói Git). Tận dụng MVC.Testing và EF SQLite phiên bản 10.0.15 đã có trong workspace; không đổi hoặc xóa hai bộ kiểm tra Student hiện có.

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
- File sửa: `source/DoAnTotNghiep/Features/Account/Controllers/AccountController.cs` (phần đọc hồ sơ), `Features/Account/ViewModels/AccountViewModels.cs`, `Features/Account/Views/Account/Profile.cshtml`, `Features/Account/Views/Account/EditProfile.cshtml`. File thêm: `Features/Account/Views/Account/_StudentProfile.cshtml`, `wwwroot/css/student-profile.css`, `wwwroot/js/student-profile.js`, `wwwroot/images/default-student-avatar.svg`. Các đường dẫn sau file đầu tiên đều tính từ `source/DoAnTotNghiep/`.
- Đã kiểm tra bản mới tại `http://localhost:5107`; sinh viên đăng nhập và mở `/Account/Profile`. Hiện website đã được dừng sau kiểm tra để chủ dự án chủ động chạy bằng `dotnet run`, tránh trùng cổng. Thư mục `design-preview` trước đó đã được xóa theo yêu cầu.

**Quyết định chính thức về mật khẩu sinh viên — 14/11/2026:** Admin cấp tài khoản và mật khẩu ban đầu riêng bằng thêm thủ công/import Excel; sinh viên đăng nhập sử dụng ngay, **đổi mật khẩu hoàn toàn tự nguyện** tại Hồ sơ cá nhân → Đổi mật khẩu. Không thêm `Users.MustChangePassword`, không chạy script đề xuất cũ và không xây logic ép đổi. Chỉ cập nhật mật khẩu tài khoản đang có khi chủ dự án xác nhận hoặc Admin chủ động cấp lại. Xem quy trình hàng loạt và checklist mới (tham chiếu lịch sử ngoài gói Git).

## Kết quả rà soát — cập nhật 19/11/2026

Đã đối chiếu với yêu cầu đã chốt, code hiện có, biên bản ngày 13–15/11 và các bộ kiểm tra RAM/HTTP/Chrome ngày 18–19/11. **Giai đoạn 1 đã được chủ dự án xác nhận nghiệm thu phạm vi RAM/HTTP/Chrome ngày 19/11; native SQL Server/CLI trực tiếp còn chờ xác minh riêng.** Báo cáo rà soát ngày 14/11 (tham chiếu lịch sử ngoài gói Git) giữ bối cảnh và đề xuất ban đầu; trạng thái mới nhất nằm ở mục rà soát ngày 19/11 phía trên.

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

**Sinh viên không tự đăng ký; Admin cấp thủ công hoặc import .xlsx.** Chỉ doanh nghiệp được đăng ký công khai; giảng viên do Admin cấp, Admin cấp riêng. Xem hướng dẫn quản lý sinh viên (tham chiếu lịch sử ngoài gói Git).

**Quy định xuyên suốt về cấp tài khoản:** nhà trường được đại diện bởi Admin. Admin chủ động sử dụng danh sách sinh viên chính thức gồm mã, họ tên, email, lớp, ngành, khoa để thêm thủ công hoặc import Excel; tạo `Users` + `Students`, gán Student trong `UserRoles`. Lớp liên kết ngành/khoa qua `Students → Classes → Majors → Departments`, không lưu lặp hoặc để sinh viên tự khai lại dữ liệu học tập.

Admin chủ động cấp email đăng nhập và mật khẩu ban đầu ngẫu nhiên riêng, tải Excel bàn giao một lần; SQL Server chỉ lưu PasswordHasher. File tổng chỉ dành cho Admin, có sheet trộn thư để phân phối riêng qua kênh nhà trường. Sinh viên đăng nhập sử dụng ngay và xem hồ sơ đã có mã/lớp/ngành/khoa; tự nguyện đổi mật khẩu bất cứ lúc nào. **Không có Student tự tạo tài khoản hoặc gửi yêu cầu đăng ký chờ duyệt.** Admin quản lý/sửa, khóa/mở và hỗ trợ cấp lại mật khẩu; chỉ doanh nghiệp có quy trình đăng ký và xét duyệt. Audit Student cũ giữ nguyên làm lịch sử, không tự kích hoạt hoặc đổi mật khẩu tài khoản cũ.

Đã kiểm tra schema: năm bảng nhóm/mốc/bài nộp/phản hồi có nền tảng Leader, phiên bản và phản hồi cho báo cáo chung. Chưa có ba trường nội dung tiến độ riêng; có script SQL đề xuất chưa duyệt, chưa chạy (tham chiếu lịch sử ngoài gói Git). **Quy định cho toàn bộ các giai đoạn: giữ database chính `DO_AN_TOT_NGHIEP`; không tự tạo/xóa/sửa bảng, đổi cột, chạy migration hoặc sửa dữ liệu khi chưa được chủ dự án xác nhận. Mọi thay đổi cấu trúc phải trình bày lý do và script trước, chờ xác nhận rồi mới thực hiện.** Bản SQL đề xuất không phải sự cho phép chạy.

**Không tạo dữ liệu kiểm thử tổng hợp trên database chính nếu chưa được cho phép, kể cả có rollback.** Bộ kiểm tra hiện chặn mặc định khi trỏ tới `DO_AN_TOT_NGHIEP`; không tự tạo database test. Các lần kiểm tra Student trước khi đọc xong quy định mới đã rollback và xác nhận không còn dữ liệu thử; xem giới hạn trong báo cáo rà soát.

**Cấp tài khoản chính thức K63 — 14/11/2026:** đã import 318 sinh viên theo file chủ dự án cung cấp và các xác nhận về lớp/ngành/khoa. Giữ riêng 7 lớp, đổi tên `63K3` thành `63K3 CNTT` (giữ ClassId), thêm 6 lớp còn thiếu. Đã đối chiếu 318 Users/Students, mỗi tài khoản đúng một role Student, email `{mã sinh viên}@vinhuni.edu.vn`, 318 hash mật khẩu riêng và 318 audit cấp tài khoản. Không sửa cấu trúc SQL hoặc dữ liệu các tài khoản có sẵn.

File bàn giao và biên nhận của lần cấp K63 trước nằm riêng trong `source/DoAnTotNghiep/App_Data/StudentImports/K63_20261114/`, ngoài wwwroot và bị loại khỏi Git. Lần nhập ban đầu dùng liên kết thiết lập 24 giờ. **Theo xác nhận tiếp theo ngày 14/11/2026, đã áp dụng đúng 318 mật khẩu trong file Excel bàn giao do chủ dự án gửi**, kiểm tra khớp đủ 318/318 và thêm 318 audit cập nhật mật khẩu. Giữ nguyên hồ sơ, trạng thái, quyền, cấu trúc SQL và ba tài khoản ngoài danh sách. Liên kết thiết lập cũ của 318 tài khoản này mất hiệu lực theo phiên bản hash mới. Bản Excel riêng cho Admin có hậu tố `DA_AP_DUNG.xlsx`, ghi đúng trạng thái và đổi mật khẩu tự nguyện. Luồng cấp mới dùng mật khẩu ban đầu và Excel tải một lần, không bắt buộc gửi link. Không đưa dữ liệu cá nhân, token hoặc mật khẩu vào README. Địa chỉ hiện tại là `http://localhost:5107`; cần địa chỉ truy cập chung cho sinh viên ở máy khác.

Chi tiết cập nhật và kiểm tra đăng nhập bằng mật khẩu Excel: biên bản áp dụng mật khẩu K63 (tham chiếu lịch sử ngoài gói Git).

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

Đăng ký doanh nghiệp dùng Users, UserRoles, Companies và AuditLogs sẵn có, **không thêm bảng hoặc yêu cầu chạy lại SQL**. Quy tắc Student hiện hành nằm ở hướng dẫn cấp tài khoản sinh viên (tham chiếu lịch sử ngoài gói Git); biên bản đăng ký cũ (tham chiếu lịch sử ngoài gói Git) chỉ giữ làm lịch sử.

## Admin quản lý tài khoản và danh mục

1. Đăng nhập Admin, chọn **Quản lý tài khoản → Tạo giảng viên**. Nhập mã, khoa, thông tin liên hệ, hạn mức và mật khẩu cấp riêng. Bàn giao mật khẩu cho giảng viên, hướng dẫn tự đổi sau khi đăng nhập.
2. Chọn **Quản lý hồ sơ** để sửa thông tin chung, hồ sơ sinh viên/giảng viên/doanh nghiệp và các role. Role tác nghiệp cần hồ sơ tương ứng; bỏ role vẫn giữ hồ sơ và liên kết học tập. Không có xóa tài khoản.
3. Dùng nút **Khóa/Mở tài khoản** riêng phía dưới. Không tự khóa hoặc tự bỏ quyền Admin, không làm mất Admin cuối cùng, không mở doanh nghiệp còn chờ/bị từ chối để vượt bước duyệt. Student do Admin cấp không có bước xét duyệt đăng ký. Thay đổi quản trị yêu cầu phiên cũ đăng nhập lại.
4. Chọn **Danh mục đào tạo** để quản lý khoa → ngành → lớp và học kỳ. Chỉ xóa bản ghi chưa được sử dụng; không chuyển khoa của ngành đã có lớp hoặc chuyển ngành của lớp đã có sinh viên. Chọn học kỳ hiện hành sẽ bỏ cờ học kỳ cũ trong cùng transaction.

Biểu mẫu cũ bị từ chối nếu dữ liệu đã thay đổi; cần tải lại để đối chiếu trước khi lưu. GPA/tín chỉ do Admin nhập sau khi đối chiếu với nhà trường; hạn mức giảng viên chấp nhận 0 và chưa kiểm tra tải phân công theo đợt. Cấu hình EF bổ sung nằm trong `DoAnDbContext.Management.cs`, giữ nguyên file scaffold và SQL.

Hướng dẫn đọc code, quy tắc và giới hạn: quản trị tài khoản và danh mục (tham chiếu lịch sử ngoài gói Git).

Ảnh minh họa bằng dữ liệu thử: tạo giảng viên (tham chiếu lịch sử ngoài gói Git), quản lý tài khoản (tham chiếu lịch sử ngoài gói Git), hồ sơ và phân quyền (tham chiếu lịch sử ngoài gói Git), danh mục học kỳ (tham chiếu lịch sử ngoài gói Git).

## Thử khôi phục mật khẩu tại máy

1. Mở `/Account/ForgotPassword`, nhập email tài khoản đang hoạt động.
2. Mở thư HTML mới nhất trong `source/DoAnTotNghiep/App_Data/DevMail/` bằng VS Code hoặc trình duyệt.
3. Dùng link trong thư, đặt mật khẩu mới và đăng nhập lại.

Link có hạn **30 phút** và không thể dùng lại sau khi mật khẩu được cập nhật. Đổi/reset mật khẩu làm các cookie cũ mất hiệu lực ở yêu cầu tiếp theo; khi đổi mật khẩu, phiên hiện tại được cấp cookie mới. Email không tồn tại nhận cùng lời xác nhận như email tồn tại.

`Account:PublicBaseUrl` mặc định là `http://localhost:5107`; chỉnh cấu hình này nếu chạy ở địa chỉ khác để link trong thư đúng máy. Hộp thư local chỉ dùng trong Development, ngoài wwwroot và đã bị loại khỏi Git. Chưa có SMTP/email thật.

## Đọc code theo từng phần

Xem hướng dẫn từng bước tài khoản (tham chiếu lịch sử ngoài gói Git). Thứ tự dễ theo dõi:

| File | Vai trò |
| --- | --- |
| `Features/Account/Views/Account/Login.cshtml`, `Views/Shared/_AuthLayout.cshtml` | Giao diện đăng nhập, cùng tông Boldo |
| `Features/Account/ViewModels/AccountViewModels.cs` | Kiểm tra dữ liệu nhập |
| `Features/Account/Controllers/AccountController.cs` | Nhận form đăng nhập/đăng xuất/đổi và khôi phục mật khẩu |
| `Features/Account/Services/AccountService.cs` | Tìm tài khoản, kiểm tra hash, tạo claims, cập nhật password |
| `Security/AppRoles.cs` | Bốn role, đường dẫn và thứ tự dashboard |
| `Security/AccountCookieEvents.cs` | Kiểm tra lại phiên, tài khoản hoạt động, role và phiên bản mật khẩu |
| `Security/AdminBootstrap.cs` | Lệnh tạo Admin đầu tiên qua terminal |
| `Features/Account/ViewModels/RegistrationViewModels.cs`, `Features/Account/Views/Account/RegisterEmployer.cshtml` | Biểu mẫu đăng ký doanh nghiệp và kiểm tra dữ liệu khai báo |
| `Areas/Admin/Controllers/StudentsController.cs`, `Areas/Admin/Services/StudentAccountService.cs` | Quản lý/cấp tài khoản sinh viên, xem trước và xác nhận import |
| `Areas/Admin/Services/StudentExcelService.cs`, `StudentImportStore.cs`, `TemporaryStudentPassword.cs` | Đọc Excel/bản xem trước và sinh mật khẩu ban đầu riêng |
| `Areas/Admin/Services/StudentHandoverExcel.cs`, `StudentHandoverStore.cs` | Excel và dữ liệu trộn thư, mã hóa bộ nhớ, đúng Admin tải một lần |
| `Features/Account/Services/RegistrationService.cs` | Lưu yêu cầu trong transaction, tài khoản chờ duyệt, đối chiếu và lưu lịch sử quyết định |
| `Areas/Admin/Controllers/RegistrationsController.cs`, `Areas/Admin/Views/Registrations/` | Xét duyệt chỉ dành cho Admin, chống CSRF và xử lý trùng |
| `Areas/Admin/Controllers/AccountsController.cs`, `Areas/Admin/Services/AdminAccountService.cs` | Cấp giảng viên, sửa hồ sơ/role, khóa/mở và chống ghi đè |
| `Areas/Admin/Controllers/CatalogsController.cs`, `Areas/Admin/Services/AdminCatalogService.cs` | Bốn danh mục, kiểm tra liên kết và tìm/phân trang máy chủ |
| `Features/Account/Services/PasswordRecoveryService.cs` | Token 30 phút và hộp thư thử nghiệm |
| `Features/Shared/Services/DashboardService.cs` | Truy vấn thật và lọc dữ liệu theo vai trò/người sở hữu |
| `Features/Student/Controllers/StudentController.cs`, `LecturerController.cs`, `EmployerController.cs` | Bảo vệ dashboard tương ứng bằng Authorize |
| `Areas/Admin/Controllers/DashboardController.cs` | Dashboard và các danh sách chỉ dành cho Admin |
| `Views/Shared/_DashboardLayout.cshtml` và các partial Dashboard | Khung Gentelella chung; menu và nội dung theo vai trò |
| `Program.cs` | Đăng ký EF, xác thực, quyền, chống CSRF, rate limiter và thứ tự middleware |

Các đường dẫn trong bảng tính từ `source/DoAnTotNghiep/`. Không nạp Bootstrap 5 của Boldo lẫn với Bootstrap 3 của Gentelella trong cùng trang.

Ảnh đã xem: đăng nhập (tham chiếu lịch sử ngoài gói Git), dashboard sinh viên (tham chiếu lịch sử ngoài gói Git). Ảnh dashboard dùng dữ liệu thử tổng hợp, không phải dữ liệu thật của Bằng.

Ảnh lịch sử của giai đoạn trước: đăng ký sinh viên cũ — đã đóng (tham chiếu lịch sử ngoài gói Git), đăng ký doanh nghiệp (tham chiếu lịch sử ngoài gói Git), danh sách yêu cầu (tham chiếu lịch sử ngoài gói Git), Admin xác minh (tham chiếu lịch sử ngoài gói Git). Các hồ sơ trong ảnh Admin đều là dữ liệu thử.

## Kết quả kiểm tra và lịch sử

Quy trình mật khẩu ban đầu/đổi tự nguyện mới đã chạy đạt **46 kiểm tra trong bộ nhớ/SQLite RAM** (gồm tạo 1.000 tài khoản, login trực tiếp và đổi mật khẩu qua controller thật) và **22 kiểm tra HTTP chỉ đọc**. Build 0 cảnh báo, 0 lỗi. Đã so sánh hash trước/sau của toàn bộ **321 tài khoản thật**, không thay đổi; vẫn 318 Students/7 Classes và không có MustChangePassword. Chi tiết/giới hạn tại quy trình hàng loạt (tham chiếu lịch sử ngoài gói Git).

Lượt bổ sung quy định Admin chủ động cấp Student: build **0 cảnh báo, 0 lỗi**, chạy đạt **15 kiểm tra chỉ đọc** bằng TestServer/EF. Chỉ có SELECT; không ghi/sửa dữ liệu thật, không tạo fixture hoặc sửa SQL. Nhánh duyệt Student lịch sử đã bị loại khỏi service/UI; hồ sơ đọc thêm ngành/khoa qua lớp. Việc hiển thị hồ sơ thật còn thiếu ở thời điểm đó đã được kiểm tra tiếp ngày 15/11: đối chiếu hai Student thật, đạt 36 kiểm tra và kiểm tra trình duyệt; xem [kết quả hồ sơ sinh viên](#hồ-sơ-cá-nhân-sinh-viên--hoàn-thành-15112026). Xem ngữ cảnh kiểm tra chỉ đọc tại hướng dẫn sinh viên (tham chiếu lịch sử ngoài gói Git).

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

Các lần kiểm tra cũ dùng database riêng: biên bản kiểm thử tài khoản (tham chiếu lịch sử ngoài gói Git). Kiểm tra Student đã có INSERT tổng hợp trong transaction rollback trên database chính trước khi đọc xong quy định mới; không còn dữ liệu thử sau kiểm tra. **Không tiếp tục cách kiểm tra này nếu chưa được phép.** Xem giới hạn và cách chặn kiểm tra ghi trên database chính (tham chiếu lịch sử ngoài gói Git). Không publish hoặc tạo bộ cài.

## Checklist bốn giai đoạn

**Đối chiếu ngày 19/11/2026.** `[x]` chỉ xác nhận đúng phạm vi mô tả và bằng chứng được dẫn; `[ ]` là việc chưa triển khai hoặc chưa đủ kiểm thử để nghiệm thu. Có Entity, dữ liệu mẫu hoặc dashboard đếm số liệu không đồng nghĩa đã hoàn thành nghiệp vụ. Không chạy kiểm thử có ghi hoặc thay đổi database chỉ để tích checklist.

Tiến độ hiện hành ngày 26/11/2026: Giai đoạn 1 đã được chủ dự án nghiệm thu phạm vi RAM/HTTP/Chrome; Giai đoạn 2–3 đã triển khai và kiểm tra kỹ thuật, còn chờ nghiệm thu. Giai đoạn 4 đã có rubric/chấm thành phần, tổng hợp/công bố/thu hồi, Student xem/tải, thông báo realtime, nhắc hạn và báo cáo Excel. Luồng đính chính có phê duyệt, kiểm thử ghi/cạnh tranh native SQL Server và nghiệm thu cuối vẫn còn chờ. Tệp khóa luận PDF/mã nguồn ZIP đã có quyền và phiên bản. Các mục lịch sử phía trên phản ánh thời điểm thực hiện; trạng thái và kết quả mới nhất ở mục Giai đoạn 4 đầu README.

### Giai đoạn 1 — Tài khoản và phân quyền: đã nghiệm thu phạm vi RAM/HTTP/Chrome; chờ xác minh SQL Server

- [x] Chốt đổi mật khẩu sinh viên hoàn toàn tự nguyện; không thêm cờ/cột ép đổi, hủy script đề xuất cũ mà không chạy.
- [x] Nối cấp mật khẩu ban đầu riêng và Excel tải một lần vào thêm/import/cấp lại riêng lẻ; giữ nguyên tài khoản/mật khẩu hiện có.
- [x] Hỗ trợ đến 10.000 dòng/đợt và dữ liệu trộn thư riêng theo người nhận, không gửi file tổng cho sinh viên.
- [x] Thống nhất nhà trường = Admin: Admin chủ động cấp Student từ danh sách chính thức, bàn giao thông tin truy cập an toàn; Student không gửi yêu cầu và không chờ xét duyệt.
- [x] Đóng tự đăng ký Student, thêm/import sinh viên, đổi mật khẩu tự nguyện và sửa thông tin cá nhân cho phép.
- [x] Loại nhánh xét duyệt Student cũ khỏi service/UI; xét duyệt chỉ dành cho Employer, giữ nguyên dữ liệu lịch sử.
- [x] Hiển thị lớp/ngành/khoa/khóa học trong hồ sơ Student qua liên kết lớp, không lưu trùng hoặc cho sinh viên tự khai học vụ; đã đối chiếu hai hồ sơ thật ngày 15/11.
- [x] Hoàn thiện giao diện hồ sơ Student navy–mint, giữ layout chung, chỉ sửa điện thoại/kỹ năng; đã kiểm tra 36 ca và trình duyệt 320–1440 px ngày 15/11. Bằng chứng: [kết quả hồ sơ](#hồ-sơ-cá-nhân-sinh-viên--hoàn-thành-15112026).
- [x] Có kiểm tra service cấp lại mật khẩu trong bộ SQLite RAM: mật khẩu mới dùng được, mật khẩu cũ thất bại, form cấp lại cũ bị từ chối. Bằng chứng: bộ 46 kiểm tra đã ghi nhận (tham chiếu lịch sử ngoài gói Git); chưa thay thế kiểm thử SQL Server.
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
- [x] Student ghi nhật ký tuần, nộp báo cáo PDF có phiên bản; Employer xác nhận/đánh giá bằng nhận xét, Lecturer phản hồi/duyệt/yêu cầu sửa đúng phân công. Điểm thành phần, tổng hợp và công bố đã có trong module Giai đoạn 4.
- [x] Có màn hình bốn vai trò trên layout navy–mint, trạng thái rỗng/lỗi, tìm/lọc/phân trang server; Chrome 320/390/1440 px không tràn toàn trang.
- [x] Kiểm thử kỹ thuật luồng mở đợt → duyệt tin → ứng tuyển → tiếp nhận → phân công → nhật ký/báo cáo → nhận xét: **109 HTTP/RAM, 30 Chrome**, gồm sai chủ sở hữu, quá hạn, hết chỉ tiêu và tệp riêng tư. Xem mục triển khai Giai đoạn 2 đầu README.
- [ ] Xác minh native SQL Server cho tiếp nhận/chỉ tiêu, phân công/hạn mức và cấp số phiên bản báo cáo trên môi trường thử cụ thể được phép; không tự tạo/xóa database hoặc dùng database chính.
- [ ] Chủ dự án đối chiếu giao diện/kịch bản, chốt các giới hạn và nghiệm thu Giai đoạn 2; chưa tự đánh dấu thay chủ dự án.

### Giai đoạn 3 — Quản lý khóa luận: đã triển khai thủ công và ghép tự động; chờ nghiệm thu

Các bản sửa đã kiểm tra được tích riêng; các mục nghiệp vụ và nghiệm thu còn thiếu tiếp tục để `[ ]`.

- [x] Sửa P1: nhánh lỗi SetStatus trả đúng View Index, giữ ModelState và HTTP 409/422; bộ P1 riêng đạt 111/0/0.
- [x] Sửa P2: helper POST dùng FormUrlEncodedContent, hết sáu lỗi biên dịch CS1503.
- [x] Khắc phục mất phiên khi clock kiểm thử nhảy nhiều ngày; đăng nhập lại bằng luồng thật, giữ nguyên cookie 2 giờ; bộ ThesisRounds.Checks gốc đạt 88/0/0 bằng SQLite RAM/TestServer.
- [x] Chặn mở đợt trước RegistrationStart, tại/sau RegistrationEnd và yêu cầu ngày bảo vệ hợp lệ; cập nhật assertion mở sớm; bộ ThesisRounds.Checks đạt 97/0/0 bằng SQLite RAM/TestServer.
- [x] Sửa P3: menu chỉ đánh dấu đúng mục đang mở; đã kiểm tra HTTP và Chrome cho đợt/đề tài.

- [x] Admin tạo/sửa Draft, quản lý khoa/học kỳ/sĩ số/lịch và chuyển trạng thái đợt khóa luận; đã kiểm thử kỹ thuật bằng SQLite RAM/TestServer, chưa nghiệm thu native SQL Server.
- [x] Lecturer đề xuất/sửa/gửi lại đề tài bị từ chối; Admin duyệt/từ chối kèm ghi chú trước RegistrationStart; kiểm tra cùng khoa, chỉ tiêu, hạn, quyền/sở hữu, stale form, audit/rollback và xét đồng thời; 129 HTTP/RAM, 43 Chrome.
- [x] Kiểm tra học lực phía server khi gửi/sửa nguyện vọng: GPA/tín chỉ theo cấu hình hợp lệ, thiếu cấu hình thì từ chối; Student hoạt động cùng khoa, không thêm giới hạn ngành/khóa/lớp, không xét học lực khi lập nhóm. Ngưỡng thật vẫn chưa chốt; không sửa SQL hoặc dữ liệu sinh viên.
- [x] Student tạo nhóm/nhóm cá nhân, mời và chấp nhận/từ chối, rời nhóm, chuyển đại diện trong transaction; kiểm tra đại diện khi bắt đầu/nộp. Đã kiểm thử kỹ thuật SQLite RAM/TestServer, còn nghiệm thu SQL Server thử và trình duyệt.
- [x] Đại diện đăng ký/sắp xếp 1–3 nguyện vọng trong đợt; kiểm tra đề tài Approved, điều kiện mọi thành viên, sĩ số, thời gian, trùng/gap và form cũ tại server.
- [x] Admin duyệt/ghép thủ công từ nguyện vọng Pending sau hạn đăng ký, giữ một đề tài chính thức, kiểm tra chỉ tiêu và cạnh tranh; không ghi đè phân công đã chốt.
- [x] Phân công hướng dẫn/phản biện khác người, cùng khoa/hoạt động; quota hướng dẫn theo đợt, quyền xem/tải/nhận xét theo phân công hiện tại. Chấm điểm khóa luận đã có trong module Giai đoạn 4.
- [x] Admin CRUD mốc tên/mô tả/hạn/thứ tự theo đợt, bảo toàn mốc cuối khi đã có bài; tổng hợp đúng hạn/trễ/chưa nộp theo phiên bản hiện hành.
- [x] Chủ dự án chốt lưu WorkCompleted/Difficulties/NextPlan bằng JSON riêng theo phiên bản, cùng kho PDF/ZIP ngoài wwwroot; không sửa schema, yêu cầu sao lưu kho tệp cùng database.
- [x] Chỉ đại diện nộp/nộp lại báo cáo chung; thành viên cùng nhóm xem, Lecturer hướng dẫn/phản biện phản hồi/xác nhận/yêu cầu sửa đúng phiên bản hiện hành và phân công.
- [x] Mỗi lần nộp tạo version/bundle mới, giữ bài và feedback cũ; kiểm tra cùng đợt, transaction/chống form cũ và thử hai yêu cầu nộp đồng thời trong SQLite RAM.
- [x] Đại diện nộp cuối tại mốc có thứ tự lớn nhất, bắt buộc PDF + ZIP; endpoint xem/tải kiểm tra thành viên/giảng viên hiện tại và hash tệp.
- [ ] Chủ dự án nghiệm thu toàn bộ Giai đoạn 3 (thủ công và tự động); yêu cầu ngày 22/11 cho triển khai tiếp, không thay xác nhận nghiệm thu. Các dấu [x] là kết quả code/kiểm thử kỹ thuật.
- [x] Chủ dự án chốt thuật toán tự động: GPA trung bình mọi thành viên Active, thiếu GPA không ghép, GPA giảm dần/GroupId tăng dần, ưu tiên 1→3 và chỉ tiêu/quota, hết chỗ để chưa ghép, giữ kết quả đã chốt.
- [x] Triển khai xem trước/xác nhận ghép tự động; bộ workflow thủ công + tự động đạt 169/0/0, hồi quy nhóm/đợt/đề tài đạt 97/97/129 assertion, bao phủ thiếu/bằng GPA, hết chỉ tiêu/quota, nhóm một người, đổi đại diện, hết hạn, nộp lại, đồng thời và sai nhóm bằng SQLite RAM/TestServer. Chưa xác minh native SQL Server.

### Giai đoạn 4 — Đánh giá, hoàn thiện và bàn giao

- [x] Quản lý rubric/tiêu chí/thang điểm thực tập và khóa luận bằng giao diện/service; tạo/sửa mẫu chưa dùng, khóa nội dung mẫu đã có phiếu, bật/tắt; đã kiểm tra RAM và Chrome ngày 25/11/2026.
- [x] Employer/Lecturer chấm điểm thành phần đúng đối tượng/phân công; rubric chuẩn hóa thang 10, giới hạn điểm, chống trùng, transaction/rollback/biểu mẫu cũ và cá nhân cùng nhóm có điểm khác nhau; 146 checks chấm điểm Passed, 52 checks Chrome Passed ngày 25/11/2026.
- [x] Student chỉ xem/tải kết quả của mình có biên nhận mới nhất hợp lệ và khớp điểm/đợt/phân công/phiếu hiện tại; chặn URL trực tiếp khi chưa công bố, thu hồi hoặc biên nhận hỏng/cũ.
- [x] Tỷ lệ tạm đã được chủ dự án chốt cho đồ án: thực tập doanh nghiệp 60% + giảng viên 40%; khóa luận hướng dẫn 50% + phản biện 50%; cấu hình được, thang 10/làm tròn cuối 2 số. Mỗi người chấm ưu tiên phiếu cá nhân hợp lệ, không cộng trùng phiếu nhóm.
- [x] Admin xem trước/xác nhận công bố, lưu điểm và snapshot vào AuditLogs; thu hồi có lý do, giữ điểm trước trong lịch sử và đưa điểm hiện hành về NULL cùng transaction; công bố lại cần bản xem trước mới. Đã kiểm tra form cũ, double-submit, hai Admin và rollback bằng RAM/TestServer.
- [ ] Đính chính phiếu đã chấm theo yêu cầu/phê duyệt có phạm vi và lịch sử trước/sau; cần duyệt schema tối thiểu và chính sách mở lại. Chưa có endpoint sửa phiếu hoặc tự ghi đè phiếu gốc.
- [x] Tệp khóa luận PDF tối đa 20 MiB và mã nguồn ZIP tối đa 25 MiB, ngoài wwwroot, quyền từng bản ghi, phiên bản và kiểm tra đường dẫn ZIP; mốc cuối cần PDF+ZIP. CV/báo cáo thực tập PDF tiếp tục dùng dịch vụ đã có; định dạng khác chưa được duyệt.
- [x] Thông báo bốn vai trò và công bố/thu hồi cho đúng Student, lưu cùng transaction; SignalR chỉ phát sau commit, lỗi vận chuyển không đổi trạng thái nghiệp vụ. Nhắc hạn 7/3/1 ngày có chống trùng và worker mặc định tắt; chưa bật trên database chính.
- [x] Tìm/lọc/phân trang server cho các module hiện có; danh sách đăng ký doanh nghiệp đã bỏ giới hạn 200 và dùng phân trang 20 dòng, có kiểm tra tìm ngoài 200 bản ghi mới nhất.
- [x] Thống kê/lọc đợt, khoa, ngành, doanh nghiệp và bốn Excel dành Admin; cùng điều kiện lọc với màn hình. File kết quả Student chỉ chứa snapshot của chính mình; chuỗi giống công thức vẫn là văn bản.
- [ ] Chốt cách gửi email: giữ DevMail cho môi trường phát triển; chỉ cấu hình/gửi SMTP thật khi có cấu hình và yêu cầu rõ, không coi dữ liệu trộn thư là đã gửi email.
- [ ] Kiểm thử xuyên suốt thực tập và khóa luận với đủ bốn vai trò: dữ liệu, quyền từng bản ghi/file, cạnh tranh, hạn nộp, lỗi và giao diện responsive; ghi bằng chứng và giới hạn vào README.
- [ ] Chuẩn bị dữ liệu demo được phép, có đủ tình huống thành công/bị từ chối; không dùng mật khẩu hoặc dữ liệu sinh viên thật trong ảnh/báo cáo công khai.
- [ ] Hoàn thiện báo cáo đồ án: yêu cầu/phân quyền bốn vai trò, use case, ERD, kiến trúc MVC/Database First, sơ đồ luồng chính, giao diện, kết quả kiểm thử và giới hạn còn lại.
- [ ] Viết hướng dẫn cài/chạy/bàn giao cấu hình, quy trình cấp tài khoản và kịch bản bảo vệ từ đầu đến cuối; chỉ rõ database phải được chuẩn bị đúng cách, không chạy lại SQL khởi tạo lên database đang dùng.
- [ ] Nghiệm thu cuối: đối chiếu từng yêu cầu với chức năng và bằng chứng kiểm thử; ghi rõ phần hoàn tất/phần giới hạn, dừng đúng các tiến trình kiểm thử do mình khởi chạy trước khi bàn giao.

Phân quyền của bốn dashboard đã có; các thao tác nghiệp vụ thêm sau vẫn phải kiểm tra quyền theo từng bản ghi, không chỉ kiểm tra menu.

## Database và tài liệu

- File chính: database/DO_AN_TOT_NGHIEP_30_BANG.sql (tham chiếu lịch sử ngoài gói Git), 30 bảng, bốn role và VerifiedByUserId. Đây là script khởi tạo, không phải migration.
- Hướng dẫn các file SQL (tham chiếu lịch sử ngoài gói Git); `archive/` giữ bản cũ, `reference/` giữ đầu vào/bản xuất cấu trúc. Không chạy lại file khởi tạo trên database đang có bảng.
- Đối chiếu giáo trình (tham chiếu lịch sử ngoài gói Git), kiểm tra tiến độ trước phần tài khoản (tham chiếu lịch sử ngoài gói Git), cập nhật SQL (tham chiếu lịch sử ngoài gói Git).
- Lịch sử README trước khi chốt phần tài khoản (tham chiếu lịch sử ngoài gói Git) giữ nguyên các công việc/ghi chú cũ; trạng thái hiện tại nằm ở README này.
- Ghép Boldo (tham chiếu lịch sử ngoài gói Git), ghép Gentelella ban đầu (tham chiếu lịch sử ngoài gói Git), kiểm tra tích hợp ban đầu (tham chiếu lịch sử ngoài gói Git).

## Nguồn giao diện

Boldo v1.0.0 và Gentelella 1.4.0 do Bằng cung cấp; bản gốc trong `template-original/`. Giữ giấy phép và dòng ghi nguồn. Gentelella dùng MIT của Aigars Silkalns & Colorlib; Boldo giữ metadata nguồn/giấy phép trong bản gốc. CSS/JS/ảnh phục vụ tại máy; không cần chạy npm/Gulp để dùng website.
