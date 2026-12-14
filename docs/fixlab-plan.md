# Kế hoạch FIXLAB theo góp ý ngày 04/12/2026

## FIXLAB-10C — cập nhật thực tế22:57 ngày13/12

Active/approval đã tạo, chứng chỉ đã trust, publish Production mở thành
công22:46, Stage3/03/05/06/nhắc hạn bật. HTTPS/đăng nhập/tài nguyên công
khai đã trả200, dùng https://localhost:5107. Sau đó PID23892 dừng, cổng
trống và RAM0,86GiB dưới guard nên chưa mở lại; chưa kết luận nguyên nhân.
Chưa hoàn tất authenticated smoke bốn vai trò/Excel/tệp và đối chiếu sau
triển khai, không tự nghiệm thu. Xem [trạng thái10C](fixlab10c-deployment-approval.md).

## FIXLAB-10C — phê duyệt đã nhận, triển khai chờ guard

Đã nối bước kích hoạt đầu tiên vào lệnh khởi động: kiểm tài nguyên, bản
phát hành, checkpoint/SQL/tệp/keys trước khi trust và tạo active/approval
đúng xác nhận thật. Chưa áp dụng vì RAM mới nhất1,27GiB<1,8GiB; guard đã
kiểm và không hạ. Không coi việc sửa launcher là đã triển khai hoặc smoke.

Chủ dự án đã duyệt kích hoạt theo bảng tại0926ff89. Phạm vi Production/
RuntimeMain/HTTPS localhost5107, Stage3/03/05/06/nhắc hạn và giữ host sau
bàn giao đã có quyền, không xin lại. Lần đo trước chuyển RAM0,96GiB chưa
đạt1,8GiB, nên chưa bật/trust/mở; tiếp tục đúng điểm sau khi đủ tài nguyên.
Lúc22:17 còn1,07GiB và đối chiếu snapshot SQL timeout; chưa xác minh được
checkpoint ở thời điểm chuyển đổi, không dùng kết quả cũ để vượt điều kiện.
Giữ các giới hạn nghiệp vụ, Email Disabled và trạng thái bàn giao có điều
kiện, không tự nghiệm thu toàn bộ. Xem [bàn giao10C](fixlab10c-deployment-approval.md).

## FIXLAB-10C — chờ xác nhận chuyển sang vận hành có điều kiện

Yêu cầu13/12 cho phép hình thức bàn giao có điều kiện, không đòi nghiệm thu
lại toàn bộ trước khi trình triển khai. Đã hoàn tất kiểm phát sinh, publish,
keys/ACL/HTTPS candidate và một [bảng phê duyệt cuối](fixlab10c-deployment-approval.md).
Chưa nạp Production/đổi host/bật03/05/06 hoặc trust. Sau xác nhận mới chuyển
đổi, smoke bốn vai trò và cập nhật kết quả thật; không tự nhận đã nghiệm thu,
không mở FIXLAB-11. Cần đủ RAM, SMTP là giới hạn bàn giao; nghiệp vụ đợt5
vẫn phụ thuộc lịch/đối tác/vị trí/chỉ tiêu, không tự sửa dữ liệu.

## Chuẩn bị kích hoạt trên laptop — 13/12/2026

Từ811e581: chuẩn bị Production03/05/06, refresh publish và backup đồng bộ
đã đạt; **chưa kích hoạt, chưa đổi trạng thái nghiệm thu**. Candidate có
đường dẫn/keys riêng main, giữ4 application keys, binding chưa khởi tạo;
chứng chỉ localhost mới chưa trust. Chủ dự án đã tự dừng5107 để backup;
không tự restart hoặc ghi nghiệp vụ main.0 vị trí phân bổ hợp lệ và lịch
đợt5 là điều kiện độc lập với cờ cấu hình. Tái dùng kết quả FIXLAB-10 và
restore đã đạt; không chạy lại suite02–10. Đã cập nhật hai README.
Xem [bàn giao có điều kiện, quyết định cần duyệt và rollback](main-activation-preparation-20261213.md).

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
Xem [bàn giao10, checklist01–10, ảnh và kịch bản bảo vệ](fixlab10-handover.md) và
[hướng dẫn vận hành/backup/rollback](fixlab10-operations.md).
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
Xem [bàn giao09, menu, ảnh bốn vai trò và cách thao tác](fixlab09-handover.md).
<!-- fixlab09-20261210:end -->

<!-- fixlab08-20261210:start -->
## FIXLAB-08 — đã triển khai/kiểm thực tế, chờ nghiệm thu — 10/12/2026

Yêu cầu riêng từ65c9596 thay phạm vi “chưa08” của07. Tái sử dụng tiến độ,
nhật ký, báo cáo, mốc và GV-05 hiện có; không tạo hệ thống timeline/kho/bảng
mới. Chung lịch tuần từ ngày bắt đầu/kết thúc, tuần cuối ngắn, UTC+7 qua
TimeProvider. Tuần đã qua chưa nộp không tự là quá hạn. Phần trăm tính từ
nội dung xác nhận/duyệt, tách thẩm định/điểm/công bố. Khóa luận chỉ thực hiện
sau chốt đề tài; đại diện nộp chung, thành viên xem, ngoài nhóm bị chặn.
Employer chỉ đọc sau tiếp nhận; Admin theo dõi và xuất toàn bộ bộ lọc trước
phân trang, không xác nhận thay người có thẩm quyền. Desktop navy/mint đã
kiểm1440/1366/1024px; không mở phạm vi mobile.

Build0 lỗi/0 cảnh báo;11 ca đầu +21/21 lượt native tiếp checkpoint, bốn biên lịch và hai nhánh nghĩa vụ chỉ đọc, Chrome restart29/29 + menu3/3 + liên kết4/4. Đã lưu thật nhật ký/báo cáo/phản hồi,
nộp lại, duyệt, thẩm định và kiểm SQL/tải tệp. Worksheet UI27/1/1/0 dòng,
có sheet phạm vi; hash PDF/ZIP khớp. Giữ40/369/22/1,318 main, ba thiếu GPA,
main41/shared40 hash bảng gốc, dữ liệu216/217 và161 hash tệp lịch sử.

Giới hạn: ThesisRounds chưa có ngày bắt đầu/kết thúc thực hiện riêng;
ThesisMilestones chưa có ngày bắt đầu/cờ mốc tùy chọn. Không tự suy diễn,
đổi schema hoặc lưu thay vào ghi chú/audit/tệp03/05. Dùng các hạn thực tế và
nêu rõ giới hạn; phần ngày riêng cần căn cứ/quyết định phù hợp trước khi mở.

**Chờ nghiệm thu chính thức08; chưa09.** Không tự đổi trạng thái03–07;02 R2
đã nghiệm thu giữ nguyên. Không publish/bật main hoặc stage/commit/push.
Host5127 có guard và manifest riêng, không sở hữu5107; dừng sau bàn giao
theo AGENTS. Xem [bàn giao08, URL, ảnh và cách mở lại](fixlab08-handover.md).
<!-- fixlab08-20261210:end -->

<!-- fixlab07-20261209:start -->
## FIXLAB-07 — hoàn tất kỹ thuật, chờ nghiệm thu — 09/12/2026

Yêu cầu riêng từ2ec89d6. Đã hoàn thiện tuyển dụng trên route/service hiện có,
tách nguyện vọng và sinh viên nhà trường giới thiệu. Chủ dự án đã duyệt
Employer hợp lệ được tuyển khi None/Active, chặn Suspended; nguyện vọng/
phân bổ vẫn yêu cầu Active. Student có tìm/lọc/chi tiết/CV/hồ sơ/kết quả;
Employer đăng/sửa tin, xem/tải CV và nhận/từ chối; Admin duyệt/theo dõi, không
nhận thay doanh nghiệp. Chỉ tiêu chung gồm School Pending, không hủy hồ sơ
khác hoặc thay GVHD để xử lý xung đột. Không schema/kho/vai trò mới.

Build0 lỗi/0 cảnh báo. Native33/33, review6/6, kiểm School Pending+Application8/8;
Chrome29 bước đầu trước lỗi quota đã sửa, tiếp24/24, menu/quyền/phân trang16/16,
restart19/19 tại1440/1366/1024px, không lỗi JS/CSS. SQL217 có27 học phần/24 GVHD,
26 tin/28 hồ sơ/6 placements,0 vượt quota/sai liên kết; tin59 có1 nhận/1 từ chối,
CV tải thật đúng và thông báo không trùng. Không chạy lại bộ02–06 không ảnh hưởng.

Main/hash41 bảng/40/369/22/1/318 phân công/3 thiếu GPA/Draft và kết quả216 giữ
nguyên. Event/keys/binding03/05 khớp; CV mặc định705 cập nhật đúng phạm vi UI,
các cột/dữ liệu cũ khác giữ nguyên. Host07 đã dừng đúng manifest/cổng theo AGENTS.
Không stage/commit/push, bật03/05/06 trên main hoặc triển khai08.

**Chờ chủ dự án nghiệm thu chính thức FIXLAB-07.** FIXLAB-02 R2 đã nghiệm thu;
03/04/05 R2/06 giữ trạng thái hoàn tất kỹ thuật/chờ nghiệm thu. Các mô tả
“chưa07” bên dưới là lịch sử trước yêu cầu riêng. Xem
[bàn giao, URL, ảnh và hướng dẫn](fixlab07-handover.md).
<!-- fixlab07-20261209:end -->

<!-- fixlab06-20261209:start -->
## FIXLAB-06 — hoàn tất kiểm kỹ thuật, chờ nghiệm thu — 09/12/2026

Yêu cầu riêng từ `a9da3da`; chủ dự án đã phê duyệt xét từng lượtNV1→NVn,
GPA giảm dần rồi mã Ordinal/ID trong cùng vị trí; phân bổ sau hạn đăng ký
của đợt Open/InProgress đến hết thực tập, không bị Deadline ứng tuyển chặn.
Không dùng Random/kỹ năng tự khai hoặc khẳng định tối đa số người.

Đã nối nguồn05 R2 trực tiếp với preview/điều chỉnh/chốt SQL hiện có, kiểm
quota chung gồm Pending, nguồn SQL/nguyện vọng có phiên bản và quyền. Admin
có tìm/lọc/phân trang/Excel; Employer đồng ý hoặc từ chối có lý do; Student
chỉ thấy kết quả đã chốt và mở tiếp nhật ký/báo cáo sau tiếp nhận. Từ chối
giải phóng chỗ nhưng không tự phân bổ lại. Không mở kho nghiệp vụ mới.

Unit11/11, native18/18, Chrome25 bước trước lỗi locator đã sửa rồi19/19 tiếp
tục; SQL/worksheet/bảo toàn23/23 được tái sử dụng. Lượt còn thiếu tại709d96d
đã đạt: Chrome restart27/27, menu/liên kết/quyền14/14, desktop1440/1366/1024px,
không lỗi JS/CSS. Giữ7 mới+1 cũ sau restart; preview cũ404, preview mới không
ghi SQL và không xét lại người bị từ chối. Không build lại, không thay mã
thuật toán/giao diện hoặc chạy lại suite đã đạt. HostPID492 đã dừng đúng
manifest/hai cổng theo AGENTS. Đợt216:29 học phần/25 GVHD/22 đăng ký/20 đủ
nguồn, preview8 rồi điều chỉnh hoãn1, chốt7. Trong7 mới:1 đồng ý,1 từ chối,
5 chờ;1 bố trí có trước giữ nguyên. Excel toàn bộ29 dòng, NV5 đúng2 dòng.
Main/kho05/dữ liệu trước tác vụ giữ nguyên;40/369/22/1,318 phân công và3 thiếu
GPA, khóa luận#2 Draft. Không stage/commit/push hoặc triển khai07.

**FIXLAB-06 chưa nghiệm thu chính thức, mặc định tắt trên main.** FIXLAB-02 R2
đã nghiệm thu;03/04/05 R2 giữ kết quả kỹ thuật, chưa tự nghiệm thu. Các mô tả
“chưa06” bên dưới là lịch sử trước yêu cầu riêng, không chặn triển khai này.
[Bàn giao, URL/ảnh/Excel và cách chạy](fixlab06-handover.md),
[cấu hình bổ sung mặc định tắt](fixlab06.production.example.json).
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
Xem [bàn giao R2, ảnh và tệp Excel/JSON](fixlab05-handover.md).
Đã cập nhật phê duyệt/quy tắc trong AGENTS, business-rules và thiết kế kho.
Không đổi schema, reset DB/kho, đổi keys/binding, stage/commit/push.
Các mô tả1–3 trong R1 bên dưới là lịch sử đã bị quy tắc1–N thay thế.
<!-- fixlab05-r2-20261208:end -->


<!-- fixlab05-20261208:start -->
## FIXLAB-05 — bàn giao kỹ thuật, chờ nghiệm thu — 08/12/2026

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
Xem [hướng dẫn, ảnh thật, phạm vi kiểm và vận hành](fixlab05-handover.md),
[phê duyệt lưu trữ](fixlab05-storage-review.md).
Các PID/URL trạng thái host đang mở trong mục FIXLAB-03/04 phía dưới là lịch sử.

Đính chính điểm: thực tập50% doanh nghiệp+50% GVHD; đồ án ba thành phần theo
trọng số xác nhận, công bố riêng. GV-08 tổng hợp tín chỉ loại khỏi phạm vi
hoàn thiện/báo cáo; giữ code, dữ liệu và biên nhận cũ, chưa tự xóa/ẩn chức năng
hoặc thay schema. FIXLAB-02 R2 đã nghiệm thu; FIXLAB-03/04 giữ kết quả kỹ thuật,
chưa tự nghiệm thu hoặc bật workflow mới trên main. Không stage/commit/push.
<!-- fixlab05-20261208:end -->


## Trạng thái hiện hành — 08/12/2026

**FIXLAB-04 được chủ dự án yêu cầu riêng từ `2b89f63`, đã bàn giao kỹ thuật,
chờ nghiệm thu.** Lịch được duyệt: GVHD ghi nhận trong thời gian đăng ký
Open, Admin duyệt nội dung đến hạn và chốt sau hạn. Dùng bảng đề tài/nhóm/
đăng ký hiện có, giữ GVHD và dữ liệu đã khóa. Menu ba vai trò, học vụ/liên
hệ/trạng thái/bước tiếp theo, tìm/lọc/phân trang; không đăng ký lại nguyện
vọng sau ghi nhận. Native15/15; Chrome33/33, chốt/báo cáo14/14, restart13/13,
bàn giao8/8 và kiểm giao dịch cuối5/5 tại1440/1366/1024px;
SQL/topic/report thật đã đối chiếu. Main40
bảng nghiệp vụ/318 phân công/3 thiếu GPA/khóa luận#2 Draft giữ nguyên.
Đợt#110 là bằng chứng đã chốt và nộp báo cáo; #112/nhóm cá nhân còn trống
đề tài để chủ dự án thao tác; nhóm kỹ thuật#92 có1 đề tài chính thức kiểm
giao dịch. #111 giữ làm lịch sử guard chặn setup clock
tương lai. Chưa nghiệm thu FIXLAB-04; FIXLAB-05 được yêu cầu riêng và đã bàn giao kỹ thuật; FIXLAB-03 không mở
rộng/đánh dấu nghiệm thu hoặc bật main. Xem [bàn giao FIXLAB-04](fixlab04-handover.md).
Các ghi chú chưa tiếp tục FIXLAB-04 phía dưới là lịch sử trước yêu cầu mới.

Lịch sử mở nghiệm thu FIXLAB-04 (host đã dừng): HEAD `29b8a6f`,31 hash source/binary khớp. Host
PID26028 đang chạy đúng5107/5127 và command line; main chỉ đọc/workflow mới
tắt. Chrome bàn giao cuối8/8 đạt trên binary cuối, nhóm#91 còn trống đề tài.
RAM lúc mở1,92 GiB, cuối1,60 GiB; C/F103,58/44,12 GiB. Giữ guard/artifacts,
không chạy lại FIXLAB-02/03; chưa tự đánh dấu nghiệm thu FIXLAB-04.

**Lượt chuẩn bị vận hành từ `cca73e2`:** bổ sung menu/badge Lecturer,
danh mục phương án tìm/lọc/phân trang, tên đợt thực và thống kê phản hồi;
sửa URL thông báo kết quả. Thay giới hạn DB hardcode bằng cấu hình
Trial/Production có guard SQL/môi trường/kho/keys/DeploymentId và căn cứ
kích hoạt riêng. Mặc định main tắt. Build0 lỗi/0 cảnh báo, kiểm guard20/20,
Chrome hai học phần39/39, SQL/khôi phục47/47, restart Chrome34/34 và bàn
giao nháp mới9/9. Desktop1440/1366/1024px, không lỗi JS/CSS. #214 đã chốt24,
khóa luận#109 chốt6; giữ quota/phân công cố định/3 thiếu GPA mỗi đợt.
Student nhận đúng2 thông báo thật. #215 còn Draft để chủ dự án tự thao tác,
không reset các đợt đã chốt, tạo DB/GPA/schema. Main41 bảng giữ hash,
40 nghiệp vụ và318 phân công còn nguyên. Xem
[bàn giao mới nhất](fixlab03-handover.md) và
[điều kiện đưa vào main](fixlab03-production-readiness.md).
FIXLAB-03 vẫn chưa nghiệm thu; quyết định triển khai FIXLAB-04 riêng được
ghi tại mục hiện hành phía trên, không làm thay trạng thái nghiệm thu FIXLAB-03.

**FIXLAB-02 R2: đã nghiệm thu chính thức**, theo xác nhận trực tiếp của chủ
dự án tại commit `0e3c2625d6662670e5d71ff8aacc5e0d4c612f1c`. Giữ GPA-01;
không làm lại hoặc chạy lại bộ kiểm đã đạt khi không có lỗi mới.

**FIXLAB-03: đã triển khai bản thử nghiệm, chờ nghiệm thu riêng** gửi phương
án, phản hồi GV và chốt chính thức, backend/frontend desktop đồng bộ. Theo
đúng [phê duyệt thử nghiệm tệp mã hóa](fixlab03-storage-review.md) mới nhất:
DataProtection/kho riêng tư hiện có, phương án/phiên bản/phản hồi bền vững,
giữ school-plan.dat. Chỉ thử trên DB tổng hợp; chưa bật main trước kiểm đạt
và nghiệm thu riêng. Không đổi schema hoặc dùng sai AuditLogs/Notifications.
Native34/34, kiểm kho7/7, Chrome19/19 và kiểm hẹp sau restart14/14. Đợt tổng
hợp#213 là bằng chứng cũ; #214 và#109 đã kiểm xong, #215 để chủ dự án thao
tác thật theo biên nhận chuẩn bị vận hành phía trên.
Main318 và40 bảng nghiệp vụ giữ nguyên. Xem [URL và hướng dẫn](fixlab03-handover.md).
Không coi thử nghiệm đã được nghiệm thu hoặc bật main. Giữ dữ liệu chính
thức; không stage/commit/push. Các trạng thái chờ nghiệm thu/tạm dừng ở mục
ngày cũ bên dưới là lịch sử, không thay yêu cầu mới.

**Phạm vi mới nhất 07/12/2026:** ưu tiên desktop/laptop; không phát triển
hoặc kiểm riêng mobile, giữ responsive sẵn có. FIXLAB-02 R2 từ `973d329`
cần hoàn tất Chrome desktop, Excel tải thật và luồng điều chuyển nhiều
trang → lưu preview → xác nhận → đối chiếu SQL trên DB tổng hợp hiện có.
Không dùng trang mẫu hoặc kiểm payload riêng để thay kết quả end-to-end.
Giữ GPA-01 và 40 bảng; không tạo DB/schema mới, không đổi 318 phân công
main. Chỉ tiếp tục FIXLAB-03 sau khi chủ dự án nghiệm thu FIXLAB-02.

Đã kiểm desktop37/37, đọc worksheet tải qua giao diện8/8, lưu đổi chéo qua
nhiều trang và xác nhận SQL thật đạt. Đợt tổng hợp#211 được thêm đúng phạm
vi ghi chủ dự án xác nhận,100 phân công/3 GPA thiếu; dữ liệu có trước được
giữ. Main318 và40 bảng nghiệp vụ giữ nguyên. Xem [biên nhận mới nhất](fixlab02-acceptance-review-20261206.md).
**FIXLAB-02 đã nghiệm thu tại `0e3c262`; FIXLAB-03 tiếp tục theo mục hiện hành.**

Cập nhật ngày 05/12/2026 theo hai tài liệu chủ dự án cung cấp và yêu cầu
bổ sung giữ nguyên database. Mục tiêu: đơn giản hóa đồ án, làm rõ quy trình
thực tập/khóa luận và hoàn thiện trải nghiệm trên chức năng hiện có.

## Lịch sử: chờ nghiệm thu FIXLAB-02, tạm dừng FIXLAB-03 — 06/12/2026

**Quyết định phương pháp mới nhất:** chủ dự án giữ thuật toán tham lam
GPA-01 thực tế đã triển khai, không bắt buộc zíc zắc. Xem [đặc tả GPA-01](fixlab02-gpa01.md).
Đây là xác nhận phương pháp, chưa phải nghiệm thu chính thức FIXLAB-02.
Lượt hoàn thiện từ `455ba50` sửa Excel theo đầy đủ bộ lọc, hai biểu đồ riêng,
tìm/lọc/phân trang Review/roster và mobile. Không đổi allocator, database,
40 bảng nghiệp vụ hoặc tiếp tục FIXLAB-03. Kết quả bản đối chiếu trước sửa
bên dưới là lịch sử, được thay bằng biên nhận R2 khi kiểm thực tế hoàn tất.

### Lịch sử đối chiếu trước bản hoàn thiện R2

Chủ dự án yêu cầu đối chiếu chức năng tại `8e63777` và trực tiếp nghiệm thu
trước khi tiếp tục FIXLAB-03. Mã production vẫn khớp commit đó; HEAD
`01e8a64` chỉ bổ sung công cụ kiểm. Không sửa chức năng/database trong lượt
đối chiếu. Hai README cùng ghi **chưa nghiệm thu chính thức**; chỉ đổi trạng
thái sau khi chủ dự án trực tiếp kiểm tra và xác nhận rõ.

Đã mở main5107 và tổng hợp5127 ở chế độ chỉ đọc theo yêu cầu nghiệm thu.
Mẫu 100 SV/12 GV chạy allocator/Razor thật trong bộ nhớ, có nhãn, không xóa
phân công hoặc sửa GPA để tạo dữ liệu trống. Kiểm mới thuật toán 13/13 và
Chrome chỉ đọc 37/37; tận dụng kết quả SQL/luồng chốt đã có, không chạy lại
toàn bộ bộ kiểm. Cả 41 bảng main và 40 bảng shared giữ hash trước/sau; giữ
318 phân công #5, ba GPA thiếu chưa phân công và khóa luận #2 Draft.

**Các phát hiện của lượt đối chiếu trước sửa:** Excel thiếu search/filter
trạng thái; preview/roster dài, thiếu biểu đồ số lượng riêng và nhãn quota
chưa rõ. Đây là phạm vi hoàn thiện R2 theo yêu cầu mới. Cơ chế zíc zắc không
còn là điều kiện phải sửa sau xác nhận phương pháp của chủ dự án. Không coi
37/37 kiểm chỉ đọc cũ là bằng chứng bản R2 hoặc nghiệm thu chính thức.

Xem [báo cáo đối chiếu, thuật toán chi tiết, URL và hướng dẫn](fixlab02-acceptance-review-20261206.md).
FIXLAB-03 cùng phần lưu phản hồi bền vững tiếp tục tạm dừng; không phát triển
thêm hoặc yêu cầu chọn giải pháp lưu trữ trong lượt nghiệm thu này. Các kết
quả ngày05/12 bên dưới được giữ làm lịch sử, không thay yêu cầu dừng mới.

## Ghi nhận triển khai ngày 05/12/2026 — lịch sử

**Tiếp nối FIXLAB-03:** đã bổ sung điều chuyển trong preview tạm của Admin,
kiểm toàn bộ quota, đổi chéo, khóa chống chạy đua và nguồn Manual/Auto khi
chốt. SQL 32/32; biên nhận Chrome tách thao tác thật và kiểm lại client,
xem [bàn giao](fixlab03-handover.md). Gửi/phản hồi bền vững còn dừng riêng,
chờ quyết định theo [đối chiếu lưu trữ](fixlab03-storage-review.md). Không
đánh dấu hoàn tất toàn bộ FIXLAB-03 và không tự đổi schema/kho lưu.

Chủ dự án đã xác nhận kế hoạch sau commit `26edf1e` và yêu cầu triển khai
FIXLAB-02. Đã sửa mã thuật toán, service, view model, giao diện Admin và
Excel trên schema hiện có. Build 0 lỗi/0 cảnh báo, thuật toán 13/13,
SQL tổng hợp 10/10, Chrome desktop/mobile 29/29. Main SELECT-only trước/sau
giữ nguyên cả 40 bảng nghiệp vụ và dữ liệu, gồm 318 phân công thực tập #5.
Xem [biên nhận FIXLAB-02](fixlab02-handover.md) để đối chiếu file, ảnh,
giới hạn thuật toán và URL nghiệm thu. Chưa tự đánh dấu nghiệm thu thay
chủ dự án; FIXLAB-03 và các giai đoạn sau chưa triển khai trong lượt này.
Ma trận và mục cuối bên dưới ghi nhận trạng thái lịch sử khi bổ sung kế hoạch.

## Ràng buộc bắt buộc cho mọi giai đoạn

1. Giữ nguyên 40 bảng nghiệp vụ hiện tại.
2. Không tạo thêm bảng database.
3. Không xóa bảng hoặc cột hiện có.
4. Không tự ý bổ sung cột, khóa ngoại, trigger hoặc thay đổi schema.
5. Ưu tiên sửa thuật toán, service, controller, view và tổ chức lại quy trình nghiệp vụ.
6. Tận dụng tối đa các bảng và cơ chế lưu trữ hiện có.
7. Không sử dụng AuditLogs sai mục đích để thay thế bảng nghiệp vụ.
8. Nếu có nghiệp vụ không thể triển khai đúng với cấu trúc hiện tại, phải báo cáo cụ thể nguyên nhân và dừng riêng phần đó để chủ dự án xác nhận, không tự thay đổi database.
9. Tiếp tục triển khai những phần không cần thay đổi cấu trúc database.

Các ràng buộc trên ưu tiên hơn mục 10 của tài liệu góp ý cũ về khả năng bổ
sung bảng/cột. Không lập hạng mục DDL tự thực hiện, kể cả cho DB kiểm thử;
không đổi index, constraint, sequence, kiểu dữ liệu, mapping hoặc fingerprint
để lách giới hạn. Giữ bảng phụ `sysdiagrams` và các trigger hiện hành.
Không chạy lại những triển khai schema đã hoàn tất.

AuditLogs tiếp tục phục vụ audit và các biên nhận hiện hành đã được duyệt.
Không thêm một mô hình nghiệp vụ mới trong JSON của AuditLogs, cột ghi chú,
thông báo hoặc bảng không đúng chức năng chỉ để tránh tạo bảng. Một cache
xem trước không được coi là lưu trữ bền vững. Không tạo kho dữ liệu song
song để né việc đối chiếu và báo cáo giới hạn cấu trúc.

## Căn cứ và mức độ kiểm chứng

- Hai tài liệu đính kèm: yêu cầu nghiệp vụ theo góp ý 04/12 và yêu cầu bắt buộc
  về giao diện/UX. Yêu cầu bổ sung 05/12 là căn cứ quyết định giới hạn database.
- Đã đọc hai README, hướng dẫn workspace/MVC, bản đồ source và các mã nguồn
  liên quan liệt kê bên dưới. Các nhận định hiện trạng ở đây dựa trên mã nguồn;
  lượt cập nhật kế hoạch này không kết nối hoặc kiểm metadata database đang chạy.
- Con số 40 bảng là baseline được chủ dự án xác nhận và hồ sơ triển khai bàn
  giao; không phải kết quả đếm SQL mới trong lượt này.
- Chưa tìm thấy `PHIEN_AM/Fixlab/Fixlab.txt` tại đường dẫn workspace nêu trong
  README, cũng chưa tìm thấy tệp Fixlab trong danh sách source. Không suy diễn
  các đoạn nhận dạng chưa chắc chắn thành chính sách đã được giảng viên chốt.
- Bảo toàn kết quả đã bàn giao: thực tập #5 có 318 phân công chính thức;
  ba trường hợp thiếu GPA chưa phân công; khóa luận #2 giữ Draft. Không tự
  tiếp nhận lại, phân công lại hoặc mở đợt để thử thuật toán mới.

## Đối chiếu yêu cầu với chức năng hiện có

| Giai đoạn | Giữ và tận dụng | Phần cần sửa/bổ sung | Phạm vi có thể tiếp tục với schema hiện tại |
| --- | --- | --- | --- |
| FIXLAB-01: rà soát quy trình | Chương trình đào tạo, phạm vi đợt, tiếp nhận học phần, điều kiện GPA 2.0–4.0 | Làm rõ luồng chính, bước tiếp theo và lý do chưa đủ điều kiện | Rà soát source và cập nhật kế hoạch đã thực hiện; đối chiếu luồng chạy thực tế còn chờ triển khai/kiểm thử |
| FIXLAB-02: phân công cân bằng GPA | CourseEnrollments, RoundLecturerQuotas, SupervisionService và màn hình Admin | Tham lam GPA-01 đã được chủ dự án thống nhất; giữ tải cũ, chuyên môn và quota; thống kê GPA/tải theo GV, Excel theo bộ lọc và danh sách dễ dùng | R2 đã được chủ dự án nghiệm thu tại0e3c262; giữ nguyên kết quả, chỉ kiểm lại khi có ảnh hưởng thực tế |
| FIXLAB-03: phương án và phản hồi | Xem trước Admin, phân công chính thức, thông báo, kho nguồn mã hóa | Phương án bền vững theo học phần/đợt/phiên bản; phản hồi đúng GV và điều chuyển trước chốt | Đã bàn giao kỹ thuật kho mã hóa riêng được phê duyệt, kiểm hai học phần và Trial/Production; chưa nghiệm thu hoặc tự bật main |
| FIXLAB-04: đề tài sau phân công | ThesisTopics, ThesisGroups, ThesisGroupMembers, ThesisRegistrations; quy trình đề xuất/duyệt đang có | Liên kết GV–nhóm–đề tài, ghi nhận trong hạn đăng ký Open, Admin duyệt đến hạn rồi chốt sau hạn | Đã bàn giao kỹ thuật luồng ba vai trò theo lịch được duyệt, giữ dữ liệu/GVHD; chưa nghiệm thu, chưa mở sửa đề tài đã chốt |
| FIXLAB-05: nguyện vọng thực tập | Companies, InternshipPositions và thông tin sức chứa | Nguyện vọng theo thứ tự của từng SV/đợt, được sửa trong hạn; tách hồ sơ ứng tuyển | Đã được phê duyệt riêng kho DataProtection trong InternshipFiles; lưu/sửa/sắp xếp1–N nguyện vọng theo R2, Admin/Excel/đầu vào06 đã kiểm tổng hợp; chờ nghiệm thu, chưa bật main |
| FIXLAB-06: phân bổ theo nguyện vọng | InternshipAllocationService, InternshipPlacements, cơ chế dùng chung chỉ tiêu và tiếp nhận | Từng lượtNV1→NVn, GPA/mã/ID, giải thích thiếu chỗ, xem trước/điều chỉnh/chốt | Hoàn tất kỹ thuật: Chrome restart27/27, menu/liên kết/quyền14/14, SQL giữ7 mới+1 cũ; chờ chủ dự án nghiệm thu, chưa bật main; không kho mới |
| FIXLAB-07: khu vực tuyển dụng | Companies, InternshipPositions, InternshipApplications, CV riêng tư và xử lý Employer hiện có | Đã hoàn thiện danh sách/thống kê/bộ lọc/chi tiết/CV/nhận-từ chối/menu; None/Active được tuyển, Suspended bị chặn; dùng chung quota | Hoàn tất kỹ thuật trên đợt217, SQL/UI/restart đã kiểm và bảo toàn216/main; chờ nghiệm thu, không schema/kho/vai trò mới |
| FIXLAB-08: timeline/tiến độ | ExecutionProgressService, InternshipDiaries/Reports, ThesisMilestones/Submissions, SubmissionFeedbacks | Tuần theo lịch thực tế, trạng thái, tiến độ, liên kết nộp đúng mốc | Sửa service/view theo dữ liệu hiện có; không hardcode 10/15 tuần, không phát sinh nghĩa vụ báo cáo |
| FIXLAB-09: giao diện bốn vai trò | Layout/sidebar, Bootstrap 3/Gentelella và Boldo, các endpoint hiện có | Gom chức năng theo nhiệm vụ, thể hiện trạng thái và bước tiếp theo | Không cần đổi schema; giao diện của từng chức năng phải hoàn thiện ngay trong giai đoạn tương ứng |
| FIXLAB-10: kiểm thử/bàn giao | DB tổng hợp dùng chung, fixture, runner và artifacts hiện có | Kiểm phần thay đổi và luồng liên quan; Chrome desktop/laptop; ảnh và URL nghiệm thu | Kiểm tuần tự, không kiểm mobile riêng theo phạm vi mới; ghi rõ ca chưa kiểm, không đánh dấu đạt thay thế |

Các hàng “có thể” là đánh giá khả năng triển khai, không phải thông báo mã đã
được sửa hay chức năng đã nghiệm thu.

## Khoảng trống cần xử lý riêng

### Phương án phân công và phản hồi nhiều phiên bản

[SupervisionPreviewStore](../Areas/Admin/Services/SupervisionPreviewStore.cs)
giữ preview trong MemoryCache; [SupervisionService](../Areas/Admin/Services/SupervisionService.cs)
tạo hạn 15 phút và ràng buộc chủ sở hữu Admin. Đây chưa đáp ứng yêu cầu gửi
phương án bền vững cho nhiều GV, trả lời và gửi lại theo phiên bản.

[CourseEnrollment](../Models/Entities/CourseEnrollment.cs) giữ GVHD chính thức
và căn cứ phân công. Ghi một phương án chưa chốt vào các trường này có thể
cấp quyền chính thức quá sớm. [SubmissionFeedback](../Models/Entities/SubmissionFeedback.cs)
phản hồi báo cáo thực tập/bài nộp khóa luận, không phải phản hồi phương án.

[SupervisionDraftStore](../Features/Shared/Services/SupervisionDraftStore.cs)
có tệp mã hóa `school-plan.dat` nhưng là bằng chứng nguồn nhà trường bất biến,
không cho ghi đè. Không đổi ý nghĩa hoặc ghi đè nguồn PDF để dùng làm phương án
mới. Phải đánh giá khả năng tận dụng cơ chế lưu trữ hiện có về phạm vi, phiên
bản, quyền, đồng thời, khôi phục và tính nhất quán khi chốt SQL trước khi chọn
giải pháp. Chưa kết luận nghiệp vụ này bắt buộc thêm bảng.

Chưa triển khai thao tác gửi/phản hồi mới khi chưa có cách lưu đúng; thuật
toán, thống kê và giao diện xem trước trong FIXLAB-02 vẫn là phần độc lập.

### Nguyện vọng cơ sở thực tập theo thứ tự

[InternshipApplication](../Models/Entities/InternshipApplication.cs) là hồ sơ
ứng tuyển một vị trí có CV, thời điểm gửi, trạng thái và phản hồi Employer;
không có thứ tự nguyện vọng. Không đổi CoverLetter/EmployerNote thành kho
nguyện vọng hoặc tạo hồ sơ ứng tuyển khi SV chỉ đăng ký mong muốn.

[ThesisRegistration](../Models/Entities/ThesisRegistration.cs) có PriorityOrder
nhưng gắn nhóm/đề tài/đợt khóa luận; không tái sử dụng cho vị trí thực tập.
InternshipPlacements lưu bố trí có hiệu lực, không dùng làm nguyện vọng chưa chốt.

Chưa có cách lưu nguyện vọng đúng mục đích được kiểm chứng trong các cơ chế
đã rà soát. Chưa triển khai ghi/xếp hạng nguyện vọng và phần phân bổ phụ thuộc;
tiếp tục các cải tiến độc lập về thông tin doanh nghiệp, chỉ tiêu, tuyển dụng
và quy trình phân bổ hiện hành. Không tự chọn GPA làm tiêu chí duy nhất khi
tranh chỉ tiêu, không tự bố trí ngoài nguyện vọng.

### Thống nhất và đổi đề tài sau phân công

[ThesisTopicService](../Features/Thesis/Services/ThesisTopicService.cs) hiện
giới hạn đề xuất ở Draft/trước hạn và sửa theo trạng thái đề tài. Có thể tận
dụng nội dung, nhóm, thành viên, đăng ký và audit thay đổi thực tế; audit trước/
sau của đề tài không thay thế một yêu cầu đổi đề tài đang chờ xử lý.

Chưa tự mở luồng đề xuất đổi sau chốt hoặc bỏ guard khi chưa rõ quyền duyệt
cuối và thời hạn. Đối chiếu dữ liệu/trạng thái hiện có và nguồn góp ý trước;
nếu không thể biểu diễn đúng yêu cầu đang chờ và việc duyệt thì báo riêng.
Giữ luồng nguyện vọng/ghép cũ để bảo toàn lịch sử; không buộc nhóm đã thống nhất
đăng ký lại khi triển khai luồng mới đã được xác nhận.

## Cách báo cáo và dừng riêng một phần

Trước khi yêu cầu chủ dự án quyết định ngoại lệ hoặc giản lược nghiệp vụ, phải
hoàn tất phân tích phần đó và cung cấp cùng một báo cáo:

1. Tình huống người dùng, dữ liệu cần lưu, quan hệ, trạng thái và lịch sử bắt buộc.
2. Bảng/cột/cơ chế hiện có đã đối chiếu và giới hạn cụ thể của từng lựa chọn.
3. Vì sao cách tái sử dụng không bảo đảm đúng nghiệp vụ, quyền hoặc tính nhất quán.
4. Phương án đơn giản hơn trong schema hiện tại, kèm phần hành vi phải thay đổi;
   không tự coi đó là chính sách đã được duyệt.
5. Chức năng/thao tác dừng, phần phụ thuộc và các phần độc lập vẫn tiếp tục.
6. Quyết định cụ thể cần chủ dự án xác nhận. Không tự chuẩn bị/chạy DDL như bước tiếp theo.

Việc gặp giới hạn không phải quyền thay đổi database. Không bỏ guard, dùng dữ
liệu giả, kéo dài cache thành kho chính hoặc lạm dụng AuditLogs để báo hoàn tất.
Chỉ hỏi khi đã xác định quyết định cần thiết; gom các vấn đề nghiệp vụ chưa
rõ, không hỏi lại các quyền đã có hoặc từng chi tiết giao diện nhỏ.

## Thứ tự và tiêu chuẩn hoàn thành

Đi theo FIXLAB-01 → 02 → 03 → 04 → 05 → 06 → 07 → 08 → 09 → 10. Khi một
phần bị dừng có căn cứ, ghi rõ phụ thuộc và chuyển sang phần độc lập tiếp theo.
Không chờ nghiệp vụ lưu trữ mới để sửa các màn hình/thuật toán hiện có.

Mỗi chức năng phải có xử lý nghiệp vụ, phân quyền, biểu mẫu và giao diện đồng
bộ. Giữ navy/mint, nền sáng, thẻ trắng, font/icon và template đang dùng. Có
trạng thái trống/đang tải/thành công/lỗi, lỗi tiếng Việt có hướng xử lý và xác
nhận thao tác quan trọng. Danh sách lớn có tìm/lọc/phân trang/xuất Excel.
Phân công có so sánh tải/GPA và chỗ còn lại; timeline dùng lịch/dữ liệu thực tế.
Không hiển thị chức năng chưa làm như đã sử dụng được.

Trước khi kết thúc mỗi giai đoạn có chức năng mới: kiểm Chrome đúng vai trò,
luồng từ đầu đến cuối, desktop/mobile, JavaScript/CSS/tràn nội dung/đường dẫn;
chụp ảnh thực tế và cung cấp URL. Không đánh dấu hoàn thành chỉ vì build hoặc
kiểm thuật toán đạt. Ghi riêng kết quả đạt, chưa kiểm và bị dừng.

Kiểm thuật toán gồm 100 SV/12 GV, quota khác nhau/thiếu chỗ, GPA thiếu, tải
chính thức đã có và khả năng tái lập. Các ca gửi/phản hồi phiên bản, nguyện vọng,
tranh chỉ tiêu, tiếp nhận, đề tài, timeline, đồng thời/chống trùng và bảo toàn
đánh giá phải chạy khi phần tương ứng được triển khai; không thay bằng ca giả.

Giữ bốn vai trò; không đổi trọng số hay tính lại điểm đã công bố. Một đại
diện nhóm nộp báo cáo tiến độ chung. Kiểm có ghi chỉ dùng DB tổng hợp hiện có,
không tạo/reset/seed DB, không đưa fixture vào main. Kiểm RAM/C/F trước build/
restore/test, giữ 20 GiB cộng dự trù trên mỗi ổ; dùng một artifacts, chạy tuần
tự. Dừng riêng host tác vụ sau kiểm bằng PID/command line/cổng đã đối chiếu.
Cập nhật hai README sau từng giai đoạn; không tự stage/commit/push.

## Trạng thái của lượt cập nhật này

Đã bổ sung chín ràng buộc, đối chiếu source ban đầu và phân tách những phần
có thể tiếp tục với các khoảng trống cần phân tích. Đã đồng bộ quy tắc vào
AGENTS workspace, AGENTS MVC và tài liệu nghiệp vụ bàn giao.

Chưa sửa thuật toán/controller/view, chưa build/chạy bộ kiểm hoặc website,
chưa thay đổi dữ liệu hay schema. Các giai đoạn chức năng FIXLAB-02–10 chưa
được triển khai/nghiệm thu trong lượt bổ sung kế hoạch này.
