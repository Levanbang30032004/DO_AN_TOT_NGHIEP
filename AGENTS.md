# Chỉ dẫn đọc hiện hành — CLEANUP-01, ngày15/12/2026

Phần dưới giữ nguyên toàn bộ hướng dẫn và quyết định gốc. Khi gặp trạng thái
lịch sử mâu thuẫn, áp dụng xác nhận mới hơn của chủ dự án trong cùng phạm vi;
không dùng phê duyệt DDL hoặc câu chờ phê duyệt cũ để mở rộng quyền hiện tại.

- Đọc [README](README.md), [mục lục](docs/INDEX.md),
  [nghiệp vụ](docs/business-rules.md) và [PROJECT_MAP](PROJECT_MAP.md).
- FIXLAB-10C đã được phê duyệt Production/RuntimeMain/HTTPS5107,
  Stage3/03/05/06/nhắc hạn, Email Disabled; không hỏi lại quyền này.
  Bàn giao có điều kiện, không tự ghi nghiệm thu toàn bộ. Khởi động vẫn phải
  đạt guard RAM1,8GiB/đĩa/identity/SQL/keys/checkpoint/receipt.
- Giữ40 bảng/369 cột/22 trigger/1 sequence, sysdiagrams,318 phân công và dữ
  liệu mới phát sinh. Không schema/migration/reset DB hoặc fixture trên main.
- Giữ GPA-01, nguyện vọng1–N và phân bổ từng lượt NV/GPA/mã/ID. Hai học phần
  công bố riêng; GV-08 ngoài luồng thường, giữ mã/endpoint/dữ liệu lịch sử.
- Với CLEANUP-01: chỉ sửa tài liệu đã đối chiếu an toàn; không thay mã website,
  giao diện, route/API, quyền, dependency, script, binary, cấu hình, tệp hoặc
  dữ liệu nghiệp vụ. Chưa rõ phụ thuộc thì giữ. Không tự restart5107.
- Chỉ kiểm phần ảnh hưởng; không sửa receipt/hash/guard hoặc chạy lại toàn bộ
  FIXLAB đã đạt. Không tự stage/commit/push. Xem
  [phạm vi và kết quả CLEANUP](docs/cleanup01-handover.md).

---

# Hướng dẫn kỹ thuật ASP.NET Core MVC

## FIXLAB-10C — bàn giao có điều kiện ngày13/12/2026

Đã có phê duyệt kích hoạt từ chủ dự án theo commit0926ff89, không xin lại:
Production/RuntimeMain/HTTPS localhost5107, main và identity hiện tại,
Stage3/03/05/06/nhắc hạn; trust đúng certificate CurrentUser sau đủ guard.
Giữ Email Disabled, không chốt nghiệp vụ/gửi bù tin3/4/đổi dữ liệu hoặc
nghiệm thu toàn bộ. Sau chuyển đổi kiểm bốn vai trò và giữ host hoạt động.
Nếu RAM<1,8GiB hoặc điều kiện an toàn khác chưa đạt phải dừng trước bật.
Các mục chờ duyệt phía dưới là lịch sử trước xác nhận mới này.

Được chuẩn bị triển khai Production trên laptop hiện tại với RuntimeMain,
keys/identity/main hiện có; không tự đánh dấu nghiệm thu toàn bộ. Chủ dự án
yêu cầu một bảng phê duyệt cuối, chờ xác nhận trước đổi host5107 hoặc bật
workflow03/05/06. Chỉ sau xác nhận mới chuyển đổi và smoke test bốn vai trò;
không tạo/resetDB, ghi fixture main, đổi chính sách/schema, mở11 hoặc Git
stage/commit/push. Tiếp tục bảo toàn318 và40/369/22/1. Xem
docs/fixlab10c-deployment-approval.md; điều kiện nghiệm thu toàn bộ trong
ghi chú10 cũ không được dùng để phủ nhận hình thức bàn giao có điều kiện mới.

## FIXLAB-10 — bản phát hành và kiểm tích hợp 10/12/2026

Từ a9300d7, chỉ A+B an toàn, chưa kích hoạt main hoặc nghiệm thu thay chủ dự
án. Giữ thuật toán/chính sách/schema/mapping, fixture216/217/08 và keys cũ;
chỉ kiểm ghi scope tổng hợp mới khi cần nối chuỗi đã kiểm riêng. Giữ nguyên
reader09. Publish Release framework-dependent vào một output artifacts dùng
chung, không kèm App_Data/QA/secrets/keys. Lệnh `--check-readiness` chỉ đọc,
không mở HTTP hoặc tạo keys/DB. Cấu hình Production/identity/backup phải kiểm
thực, không sao chép Trial để vượt guard. Không restore đè main/shared, tạo
DB, chuyển bản phục hồi main thành tổng hợp, tự tắt GV-08, stage/commit/push.
Host nghiệm thu có ghi phải exact shared và allowlist scope riêng; không mở
trùng cổng, hạ RAM guard hoặc để host nền sau bàn giao nếu không được yêu cầu.
Mô tả “chưa10” của09 dưới đây là lịch sử. Xem docs/fixlab10-handover.md.

## FIXLAB-09 — giao diện desktop ngày 10/12/2026

Yêu cầu riêng từ a93f66d thay phạm vi “chưa09” của08. Tận dụng layout/view/
service hiện có, WorkspaceNavigation chung sidebar/breadcrumb, projection
Dashboard theo quyền và metadata AuditLogs chỉ đọc. Không đổi schema/index,
thuật toán, trạng thái hay nghiệp vụ02–08. Chỉ ẩn liên kết GV-08 ngoài phạm vi,
giữ controller/service/dữ liệu; chưa tự khóa endpoint lịch sử. Không mobile,
bật main, nghiệm thu03–09 hoặc tiếp10. Host09 chỉ đọc trên DB tổng hợp có
SQL interceptor và HTTP guard, chỉ sở hữu5127, không thay phiên5107; phải
đúng RAM1.8GiB/C-F21GiB và source/binary receipt. Dừng theo manifest sau
bàn giao. Hướng dẫn, ảnh và kết quả: docs/fixlab09-handover.md.

## FIXLAB-08 — phạm vi riêng ngày 10/12/2026

Từ65c9596, hoàn thiện tiến độ hiện có, không tạo timeline song song. Chung
InternshipCalendar cho validation/tuần cuối/TimeProvider UTC+7; không tự đặt
deadline tuần, trạng thái hay trọng số mới. Giữ fingerprint và điều kiện
thẩm định GV-05; phần trăm nội dung khác điểm/công bố. Khóa luận chưa có
ngày thực hiện riêng trong schema, không tự lấy lịch đăng ký/bảo vệ thay.
Chỉ kiểm ghi các báo cáo/nhật ký mới trong DB tổng hợp, bảo vệ216/217/main,
tệp/keys; chưa09 hoặc tự nghiệm thu. Host08 chỉ sở hữu5127, không thay phiên
5107. Bàn giao và cách mở/dừng: docs/fixlab08-handover.md. Các câu “chưa08”
ở phần07 dưới đây là lịch sử, không thay yêu cầu riêng mới.

## FIXLAB-07 — chính sách đã duyệt ngày 09/12/2026

Yêu cầu riêng từ2ec89d6: hoàn thiện tuyển dụng hiện có, không tạo phân hệ/
vai trò/kho nghiệp vụ mới. Chủ dự án đã xác nhận tuyển dụng cho Employer
đã duyệt, tài khoản hoạt động và PartnershipStatus=None/Active; chặn Suspended.
Nguyện vọng/phân bổ vẫn yêu cầu Active. Không tự hủy hồ sơ/nguyện vọng/bố trí
để xử lý xung đột; giữ guard học phần/GPA/ngành/thời hạn/chỉ tiêu dùng chung.
Chỉ kiểm ghi trên DB tổng hợp qua service, không sửa kết quả216, bật workflow
mới trên main, đổi schema, stage/commit/push hoặc tiếp tục08 trước bàn giao07.
Các mô tả “chưa07” trong lịch sử FIXLAB-06 không chặn yêu cầu riêng này.

## FIXLAB-06 — chính sách đã duyệt ngày 08/12/2026

Chủ dự án yêu cầu riêng từ a9da3da: đã chọn xét từng lượtNV1→NVn; tranh chỗ
trong cùng vị trí theo GPA giảm dần, rồi mã sinh viên Ordinal và ID. Không dùng
Random hoặc điểm khớp từ khóa kỹ năng tự khai. Không khẳng định tối đa số người.
Đã duyệt phân bổ sau hạn đăng ký của đợt, khi Open/InProgress và chưa quá ngày
kết thúc thực tập; không lấy Deadline ứng tuyển để chặn luồng này. Giữ kiểm
học phần/GVHD/ngành/quota/Employer và chỉ bố trí trong nguyện vọng còn hợp lệ.
Tận dụng preview tạm và InternshipPlacements, không mở kho lưu trữ nghiệp vụ
mới; main chưa bật. Mô tả “chưa FIXLAB-06” ở phần R2 dưới đây là lịch sử.


## FIXLAB-05 R2 — thay quy tắc 1–3 bằng 1–N — 08/12/2026

Yêu cầu mới từ `eb903a346b6241ec46c38d2c468c8b1381dbb7c3`: Student chọn từ1 đến
số doanh nghiệp có vị trí hợp lệ theo phạm vi của mình, mỗi doanh nghiệp một lần,
thứ tự liên tục1–N; không bắt buộc chọn hết. Quy tắc tối đa3 cũ đã hết hiệu lực.
Không thay bằng giới hạn cứng5/10. Giữ điều kiện học vụ/GVHD/vị trí/thời hạn,
khóa/phiên bản/requestId/fingerprint, Trial/Production và toàn bộ event/keys/binding.
Không bật main, đổi schema, reset kho/DB hoặc triển khai phân bổ FIXLAB-06.
Bản chưa gửi chỉ giữ tạm theo Student/đợt trong sessionStorage của thẻ trình duyệt;
không thay kho mã hóa đã duyệt, không coi bản tạm là đăng ký nhà trường đã nhận.


## Phê duyệt lưu trữ FIXLAB-05 — 08/12/2026

Đã phê duyệt thử nghiệm kho nguyện vọng DataProtection riêng trong InternshipFiles,
tách FIXLAB-03; quy tắc1–3 lịch sử đã được R2 thay bằng1–N, mỗi doanh nghiệp một lần. Cho lưu/sửa/sắp xếp
trong hạn, Admin thống kê/Excel, đầu vào FIXLAB-06, kiểm đồng thời/restart/khôi phục
trên DO_AN_STAGE1_TEST_STAGE3_20261128. Không hỏi lại quyền này; main chưa bật.
Không tạo Applications/Placements khi lưu; giữ40 bảng,318 phân công và lịch sử.
Quy định “chờ phê duyệt lưu trữ” trước đây là lịch sử đã được thay bằng quyết định này.


## Đính chính điểm và phạm vi FIXLAB-05 — 08/12/2026

Thực tập50/50 doanh nghiệp/GVHD; đồ án ba thành phần theo trọng số đã xác
nhận, công bố riêng từng học phần. Không tổng hợp theo tín chỉ hoặc tính
GPA/xếp loại tốt nghiệp. GV-08 cũ loại khỏi phạm vi hoàn thiện/báo cáo; giữ
mã, dữ liệu và biên nhận, chưa tự xóa/ẩn chức năng hoặc sửa schema trong
FIXLAB-05. Quy định GV-08 lịch sử bên dưới không còn là yêu cầu hiện hành.
Nguyện vọng thực tập chỉ được lưu sau phê duyệt riêng; kho FIXLAB-03 chưa
được cấp quyền cho nghiệp vụ này. Tiếp tục các phần độc lập theo yêu cầu.

## FIXLAB: giữ nguyên cấu trúc database — 05/12/2026

Giữ nguyên 40 bảng nghiệp vụ hiện tại và `sysdiagrams` đã được duyệt.
Không tạo thêm bảng, không xóa bảng/cột, không tự thêm cột, khóa ngoại,
trigger hoặc thay đổi schema dưới bất kỳ hình thức nào, kể cả trên DB kiểm
thử. Không sinh/chạy migration, DDL, scaffold lại entity/DbContext hay nới
schema verifier để thực hiện FIXLAB. Các triển khai schema đã hoàn tất
trong phần lịch sử không cấp quyền DDL cho yêu cầu mới này.

Ưu tiên thuật toán, service, controller, Razor view và tổ chức quy trình;
tái sử dụng đúng mục đích các bảng/cơ chế lưu trữ hiện có. Không biến
AuditLogs thành kho nghiệp vụ mới để lưu phương án, phản hồi, nguyện vọng;
bảo toàn audit và biên nhận hiện hành đã được duyệt.

Nếu cấu trúc hiện tại không đáp ứng đúng nghiệp vụ, báo cáo cụ thể dữ liệu,
quan hệ, vòng đời còn thiếu và các cách tái sử dụng đã đối chiếu; dừng riêng
phần đó chờ chủ dự án xác nhận, không tự sửa database. Các phần độc lập
không cần đổi schema tiếp tục theo [kế hoạch FIXLAB](docs/fixlab-plan.md).
Giữ yêu cầu giao diện hoàn chỉnh và kiểm Chrome theo từng chức năng;
không coi build hoặc kiểm thuật toán đạt là đã hoàn tất giai đoạn.

## Bàn giao quyền chạy website — 03/12/2026

Chủ dự án làm rõ: được chạy website phục vụ công việc/kiểm thử đã được giao,
nhưng khi hoàn tất phải dừng riêng phiên do tác vụ mở để chủ dự án tự chạy.
Không để host nền tiếp tục chạy sau bàn giao trừ khi được yêu cầu rõ.
Trước khi dừng, đối chiếu PID, command line và cổng với manifest tác vụ;
không dừng phiên do người dùng mở hoặc ứng dụng khác. Nếu cổng đã có phiên
của người dùng, không khởi động trùng hoặc tự thay thế phiên đó.

## Phê duyệt sửa ràng buộc khóa khi phân công — 03/12/2026

Đã hoàn tất: trigger main đã sửa/Verify, thực tập #5 có 318 phân công chính
thức (158 PDF + 160 Auto); ba thiếu GPA chưa phân công. Khóa luận #2 Draft
giữ nguyên. Native 11/11, MainReadOnly sau lưu 17/17 và Chrome 30/30 đều đạt. Không
chạy lại DDL hoặc xác nhận lại; xem checkpoint `.qa/gv03-cohort-fix-20261203`.

Chủ dự án đã trả lời “phê duyệt” cho bản sửa riêng TR_GV03_Assignments trong
docs/gv03-cohort-identity-fix-review-20261202.md. Được thay phép so nhãn lớp
K63 với mã khóa 0001 bằng đối chiếu khóa qua phiên bản chương trình đã ánh
xạ. Không xin lại phê duyệt này. Kiểm DB tổng hợp hiện có, backup/VERIFYONLY,
rehearsal trên bản phục hồi hiện có và bảo toàn dữ liệu/tệp/keys trước main;
cập nhật đúng fingerprint được kiểm chứng, không nới verifier. Không chạy
lại MainApply GV-07, tạo/reset DB hay sửa GPA/mã lớp/chương trình để lách lỗi.
Sau triển khai đạt, xác nhận phân công thực tập #5 theo PDF trước rồi tự động
cho người đủ điều kiện trong 321 K63; giữ ba thiếu GPA chưa phân công, giữ
khóa luận #2 còn Draft. Các ghi chú “chờ duyệt sửa trigger” cũ là lịch sử.

## Xác nhận tiếp nhận học phần thật và định mức — 02/12/2026

Chủ dự án đã chọn “Toàn bộ 321 K63 theo quyết định của tôi” cho main:
thực tập #5/phạm vi #9 và khóa luận #2/phạm vi #10, chương trình #1; đồng
ý áp dụng 20 sinh viên/GV/học phần vào hồ sơ thật. Không cần xin lại xác
nhận phạm vi/định mức này. Căn cứ ghi đúng quyết định chủ dự án, không giả
danh văn bản nhà trường. Giữ 3 thiếu GPA trong đăng ký nhưng chưa phân công;
16 K62/2 TEST giữ ngoài đợt. Phân công PDF trước cho người đủ học vụ, không
chuyển DemoAuto thành nguồn PDF; phần còn lại tự động theo service/quota.
Giữ trạng thái/lịch khóa luận #2 còn Draft: chưa được tự mở sớm hoặc bỏ guard
để phân công. Xem checkpoint/readme trước khi tiếp tục, không tiếp nhận lặp.

## Đã sửa liên kết PDF Võ Đức Quang — 02/12/2026

Chủ dự án yêu cầu sửa 10 dòng PDF đang để LecturerId=NULL do hai tài khoản
trùng tên trước đây. Đã đối chiếu mã sinh viên/nguồn PDF, liên kết vào tài
khoản hoạt động #1333 và ghi audit #11096; backup mã hóa/bằng chứng trong
workspace `.qa/pdf-quang-reconciliation-20261202`. Không áp dụng lại thao
tác sửa; kiểm checkpoint trước khi tiếp tục. Giữ 329 dòng khác và mọi dữ
liệu nghiệp vụ SQL. Đây là đối chiếu nguồn dự kiến, chưa tiếp nhận học phần
hoặc phân công GV03 chính thức; không tự tăng quota/xóa15 dòng bổ sung cũ.

## Gỡ website demo riêng — yêu cầu mới nhất 02/12/2026

Chủ dự án yêu cầu xóa bản demo 5117 và muốn tiếp tục trên hồ sơ thật tại
main 5107. Đã dừng riêng host demo do tác vụ tạo; không tự mở lại 5117 hoặc
hướng chủ dự án sang tài khoản demo. Giữ mã nguồn chức năng đã hoàn thiện,
database kiểm thử dùng chung, fixture/biên nhận/tệp/keys và bằng chứng lịch sử.
Chỉ dọn binary tái tạo được của configuration AcceptanceDemo theo manifest.
Không xóa/reset DB, chuyển dữ liệu minh họa sang main hoặc coi yêu cầu gỡ demo
là căn cứ tiếp nhận học phần thật. Căn cứ tiếp nhận main vẫn chờ chủ dự án
cung cấp/xác nhận riêng. Các mục bên dưới về host demo đang chạy là lịch sử.

## Cho phép bổ sung bộ trình diễn tổng hợp — 02/12/2026

Chủ dự án xác nhận phương án 2: được bổ sung tài khoản/hồ sơ/đợt và nội
dung tổng hợp cần thiết trong DO_AN_STAGE1_TEST_STAGE3_20261128 để tạo bộ
trình diễn 22 giảng viên, 321 sinh viên. Tận dụng hồ sơ phù hợp đã có; giữ
nguyên fixture cũ, không chuyển khoa/sửa GPA/ghi đè ánh xạ để ép đủ quy mô.
Quy mô này là tập trình diễn cùng khoa, tổng số bản ghi DB có thể lớn hơn
do giữ các fixture khác. Không tạo DB, reset/initialize/seed lại dữ liệu,
sao chép thông tin cá nhân thật, ghi học phần main hoặc stage/commit/push.

Được chủ động soạn nội dung minh họa cho các giai đoạn học phần, phân công,
tuyển dụng/ứng tuyển/tiếp nhận/phân bổ, nhật ký/báo cáo/thẩm định, 22 đề tài,
nhóm/nguyện vọng/ghép, tiến độ, hội đồng, chấm/công bố/tổng hợp. Dùng các
service/biểu mẫu và guard hiện hành. Không phải xin từng nội dung nhỏ; chỉ
làm rõ quyết định nghiệp vụ/nguồn chính thức. Trọng số/chỉ tiêu minh họa
phải mang nhãn kiểm thử, không áp dụng main hoặc khẳng định quy định trường.

Cung cấp host kiểm thử loopback riêng để chủ dự án trải nghiệm bốn vai trò,
tài khoản bàn giao cục bộ riêng ngoài Git. Cookie/tệp/keys của test tách khỏi
main; clock nghiệp vụ kiểm thử qua TimeProvider, không đổi đồng hồ máy.
Không chạy đồng thời các bộ kiểm; dùng artifacts/checkpoint hiện có và kiểm
RAM/C/F theo guard. Các câu chờ cấp phép tạo dữ liệu tổng hợp trước đây đã
được thay bằng xác nhận này; không xin lại hoặc chạy lại các bước đã đạt.

## Dữ liệu trình diễn và căn cứ học phần — xác nhận bổ sung 02/12/2026

Chủ dự án đã xác nhận cho lưu hạn đăng ký thực tập #5 đến 05/12/2026
23:59 (UTC+7), giữ các mốc khác/trạng thái Open, ghi audit; không tự dời hạn
tin tuyển. Đã áp dụng qua giao diện và kiểm bảo toàn đạt, xem README/checkpoint.
Không xin duyệt lại hoặc chạy lặp thao tác gia hạn đã hoàn tất.

Căn cứ chủ dự án vừa cung cấp cho tập 321 K63 chỉ phục vụ kiểm thử/trình
diễn trên môi trường kiểm thử, không phải văn bản chính thức nhà trường.
Không dùng căn cứ này tiếp nhận đăng ký học phần chính thức trên main. Giữ
318 GPA đạt và ba thiếu GPA, không tự điền GPA; main vẫn chỉ xem trước.

Được soạn 22 nội dung đề tài minh họa và định mức trình diễn 20 sinh viên/
giảng viên/học phần. Định mức sinh viên khác định mức nhóm: MaxThesisQuota
đếm nhóm/đợt, MaxGroupCount đếm nhóm/đề tài, nhóm tối đa bốn thành viên.
Đề xuất kiểm thử năm nhóm tối đa để không vượt 20 sinh viên; chưa tự sửa
định mức/tài khoản/đề tài main. Giữ phân công cũ, chỉ người cùng khoa/đủ học vụ,
ưu tiên chuyên môn/cân bằng tải, không vượt chỉ tiêu. Nội dung minh họa được
chủ động soạn cho các bước cần kiểm; chỉ hỏi thêm quyết định/nguồn chính thức.

DB tổng hợp hiện chỉ có 14 giảng viên, 235 sinh viên nhiều khoa, không đủ
22/321 cùng khoa; không có đợt Draft phù hợp. Chưa được tạo tài khoản mới
hoặc sao chép hồ sơ thật để bù. Đã hỏi chủ dự án chọn kiểm theo mẫu sẵn có
hay cho phép bổ sung tài khoản/đợt tổng hợp riêng trong DB dùng chung; chờ
trả lời trước khi tạo. Không tạo DB mới hoặc reset fixture. Đề tài đang là
bản thảo trong docs/demo-thesis-topics-20261202, không khẳng định đã nhập UI.

## Điều chỉnh lịch thực tập và chuẩn bị K63 — xác nhận 02/12/2026

Chủ dự án cho phép bổ sung chức năng riêng cho Admin điều chỉnh thời gian
đợt thực tập chưa đóng, có lý do, xác nhận, kiểm phiên bản trong transaction
và audit append-only trước/sau. Không đổi tên/khoa/học kỳ/trạng thái, không
tự dời hạn tin tuyển dụng, hồ sơ, nhật ký, báo cáo, phân công hoặc điểm. Không
mở lại đợt Closed, không sửa SQL trực tiếp để vượt guard. Token điều chỉnh và
thao tác quản lý đợt phải hết hiệu lực cả khi lịch đổi rồi trở về giá trị cũ.

Đã được chủ dự án xác nhận cho lưu lịch khóa luận #2 (UTC+7): hạn đề xuất
03/12/2026 12:00; đăng ký 03/12/2026 14:00–05/12/2026 23:59; bảo vệ 17/12/2026;
giữ Draft và tối đa bốn thành viên. Được thêm scope chương trình #1 (0001/K63)
cho thực tập #5 và khóa luận #2 theo căn cứ chương trình đã lưu và xác nhận
phạm vi của chủ dự án, giữ scope #8. Đây là quyền thực hiện đã có, không xin
duyệt lại; trạng thái đã áp dụng hay còn chờ phải xem hai README/checkpoint.

Chỉ chuẩn bị xem trước 321 K63 chương trình #1, giữ cả ba trường hợp GPA chưa
đạt; loại 16 K62 và hai TEST khỏi lựa chọn nhưng giữ hồ sơ. Chưa cho tiếp nhận
đăng ký học phần chính thức. Gia hạn thực tập #5 đến 05/12/2026 23:59 mới là đề
xuất: triển khai/kiểm chức năng trước, trình biểu mẫu rồi chờ xác nhận áp dụng
main riêng. Các lịch đề xuất phục vụ kiểm thử, không khẳng định lịch chính thức
nhà trường. Các bước tương lai dùng TimeProvider trong môi trường kiểm thử
được phép; không đổi đồng hồ máy tính hoặc bỏ điều kiện nghiệp vụ.

## Đối chiếu K63 hàng loạt — xác nhận 02/12/2026

Chủ dự án cho phép hoàn tất ánh xạ chương trình của toàn bộ K63 có chương trình
đã phê duyệt phù hợp, theo căn cứ và hồ sơ hiện có; giữ ánh xạ cũ, không tự ghi
đè. K62 giữ nguyên, chưa đối chiếu khi thiếu nguồn; hai hồ sơ nhãn TEST giữ
nguyên nhưng không đưa vào danh sách đăng ký học phần chính thức. Không xóa
tài khoản/hồ sơ hoặc sửa GPA, mã sinh viên, lớp, ngành, tín chỉ. Quyền này chỉ
cho đối chiếu chương trình; chưa cho tự xác nhận đăng ký thực tập/khóa luận.
Giữ GPA ≥ 2,0/4 và đăng ký học phần chính thức, phân công đúng phạm vi.
Kiểm có ghi vẫn dùng DB tổng hợp; kiểm luồng mới trước khi dùng cập nhật main.

## Xác nhận dữ liệu đang vận hành — 01/12/2026

Chủ dự án xác nhận website đã đưa vào hoạt động với dữ liệu chính trên
`DO_AN_TOT_NGHIEP`. Không tiếp tục mô tả dữ liệu main là có thể chứa fixture
hoặc chưa được chủ dự án xác nhận. Dashboard/báo cáo nêu nguồn dữ liệu và
phạm vi quyền truy cập. Xác nhận này không thay kiểm chứng đăng ký học phần,
phiếu, biên nhận công bố hoặc căn cứ học vụ. Kiểm thử có ghi vẫn dùng môi
trường tổng hợp riêng đã được phép, không đưa fixture hoặc tự sửa dữ liệu main.

## Điều chỉnh thời gian đợt khóa luận — 01/12/2026

Chủ dự án yêu cầu cho Admin điều chỉnh thời gian khi kế hoạch thay đổi đột xuất.
Đợt khóa luận chưa đóng được sửa các mốc đề xuất, bắt đầu/kết thúc đăng ký và
ngày bảo vệ qua chức năng riêng; lịch phải hợp lệ, có lý do và xác nhận.
Ghi append-only lịch trước/sau, người thực hiện và thời điểm vào AuditLogs,
kiểm phiên bản trong transaction như quản lý đợt hiện hành. Không tự đổi trạng
thái, mở lại đợt đã đóng hoặc sửa tên/khoa/sĩ số qua biểu mẫu điều chỉnh lịch.
Không tự thay lịch bảo vệ từng nhóm, hạn báo cáo, đăng ký, phiếu hoặc điểm cũ.
Quy định “chỉ sửa lịch khi còn bản nháp” trong phần lịch sử không thay thế phạm
vi điều chỉnh thời gian khóa luận riêng này; chưa mở rộng cho đợt thực tập.

## Phạm vi GV-08 theo yêu cầu mới nhất — 30/11/2026

Chủ dự án xác nhận nghiệm thu kỹ thuật GV-07, yêu cầu tiếp tục từ commit
`2b8a96a75f44b79ecbfab4750c4e6693e7074221` để hoàn thiện GV-08. Các phạm vi
“chỉ GV-06”, “GV-08 chưa triển khai” bên dưới là lịch sử. Không chạy lại
MainApply GV-07. Main hiện có 40 bảng nghiệp vụ + sysdiagrams, 22 trigger,
một sequence; GV-08 không đổi schema và chỉ kiểm main bằng thao tác đọc.

- Tổng hợp đúng sinh viên, hai đăng ký chính thức thuộc cùng phiên bản chương
  trình GV-01 được xác nhận; dùng tín chỉ của phiên bản gắn với đăng ký lịch sử.
  Không thay bằng ánh xạ mới, không hardcode/fallback tín chỉ. Phiên bản Retired
  có xác nhận gốc vẫn là căn cứ lịch sử; Draft không được dùng.
- Hai điểm nguồn phải có biên nhận công bố còn hiệu lực qua FinalResultService;
  điểm lưu khác NULL không đủ. Không kiểm lại GPA hiện tại/nợ môn/tín chỉ tích
  lũy để phủ nhận điểm đã công bố. Giữ kiểm chứng phiếu, chính sách, thẩm định,
  hội đồng và phân công nguồn; không tính lại điểm học phần.
- Decimal: (thực tập × tín chỉ thực tập + đồ án × tín chỉ đồ án) / tổng tín chỉ;
  chỉ làm tròn cuối hai chữ số, AwayFromZero. 0 hợp lệ, thiếu không thành 0.
  Không quy đổi GPA toàn khóa, điểm chữ/hệ 4 hoặc xếp loại tốt nghiệp.
- Nếu có nhiều lần học, Admin chọn rõ hai đăng ký/kết quả và ghi căn cứ. Không
  tự lấy điểm cao nhất hoặc lần mới nhất. Lựa chọn đã công bố được giữ khi thu
  hồi để đối chiếu và xác nhận lại; batch cần căn cứ mới, không tự chọn lần học.
- Biên nhận riêng `GV08.CombinedResult` trong AuditLogs, append-only. Preview
  có hạn và gắn Admin/nguồn/phiên bản; công bố đơn/danh sách kiểm lại trong
  transaction Serializable. Thu hồi có lý do; nguồn đổi/thu hồi phải ẩn điểm
  tổng hợp hiện hành và yêu cầu đối chiếu, thu hồi, xem trước, xác nhận lại.
- Chỉ Admin quản lý/xuất danh sách; Student chỉ xem/tải kết quả của chính mình.
  Không mở thêm quyền tổng hợp cho Lecturer/Employer. Giữ đúng bốn vai trò.
- Kiểm GV-08 có phạm vi, tái sử dụng DB tổng hợp và fixture; không reset GV-07,
  không tạo DB, không đưa dữ liệu giả vào main, không chạy lại 456 hồi quy.
  Chạy tuần tự, kiểm RAM/C/F, giữ ít nhất 20 GiB cộng dự trù; không sửa SQL
  Server hoặc đóng ứng dụng người dùng. Không stage/commit/push.


## Phạm vi GV-07 được yêu cầu riêng — 30/11/2026

Tiếp tục từ commit `4534859` để triển khai GV-07: hội đồng, lịch, phân công
doanh nghiệp đồ án và ba thành phần GVHD/ThesisEnterprise/DefenseCouncil.
Các mô tả “lượt hiện tại chỉ GV-06”, “chưa triển khai GV-07” và phạm vi GV-03
ở phần lịch sử bên dưới không thay thế yêu cầu GV-07 riêng đang thực hiện.
Không tự đặt trọng số; chỉ Admin nhập đủ ba trọng số dương, tổng 100%, nguồn
và xác nhận theo đợt. Điểm mới theo từng sinh viên, không tự dùng phiếu nhóm
hoặc điểm phản biện; kết quả hội đồng do người được chỉ định xác nhận theo
biên bản và phiếu thành viên, không tự lấy trung bình. GV-06 giữ nguyên,
GV-08 chưa triển khai. Không tạo lịch/điểm/biên bản giả trên main.
Mã và SQL dùng chung/rehearsal đã có; trạng thái triển khai cuối cùng ở hai
README và docs/stage3-deployment.md. Giữ toàn bộ quy tắc bảo toàn/guard bên dưới.

## Chính sách điểm đã thống nhất — 30/11/2026

- Hai học phần có phiếu độc lập; không lấy điểm doanh nghiệp/GVHD của học phần
  này để dùng cho học phần khác. Bảo toàn phiếu, chính sách và biên nhận lịch sử.
  Mỗi học phần có riêng phiếu doanh nghiệp và riêng phiếu GVHD; không tự sao
  chép, kế thừa hoặc chuyển điểm giữa thực tập chuyên ngành và đồ án tốt nghiệp.
- GV-06: thực tập chuyên ngành = (điểm doanh nghiệp + điểm GVHD) / 2, tỷ lệ 50/50.
  Chỉ áp dụng cho đợt mới được Admin xác nhận; không tính lại kết quả 60/40 đã
  công bố. Đây là chính sách triển khai theo yêu cầu, chưa khẳng định là văn bản
  chính thức của trường khi chưa có nguồn đối chiếu. Decimal, làm tròn hai chữ số.
- GV-07 mới sẽ gồm đúng ba thành phần: GVHD, doanh nghiệp và hội đồng bảo vệ.
  Không dùng phản biện như một thành phần điểm độc lập trong công thức mới.
  Trọng số cấu hình phải tổng 100%, không tự đặt khi chưa được xác nhận.
- GV-08 mới sẽ tổng hợp theo tín chỉ của đúng chương trình GV-01:
  (điểm thực tập × tín chỉ thực tập + điểm đồ án × tín chỉ đồ án) / tổng tín chỉ.
  Không hardcode tín chỉ hoặc tự điền dữ liệu còn thiếu.
- Lượt hiện tại chỉ triển khai GV-06; chưa bật chính sách/công thức GV-07/GV-08.
  Đợt mới cần Admin xác nhận 50/50 trước khi chấm; không tự dùng 60/40 mặc định.
  Các công thức đồ án hai thành phần trong lịch sử vẫn được giữ để bảo toàn
  dữ liệu cũ. Phần chính sách mới dùng danh sách thành phần hỗ trợ hai hoặc ba
  điểm, nhưng không tự gán trọng số đồ án.


Phạm vi: ứng dụng trong thư mục này và cấu hình Skills của ứng dụng.
Git root nằm tại đây, bên trong workspace đồ án. Khi bắt đầu công việc,
**đọc và tuân thủ [quy tắc nghiệp vụ bàn giao](docs/business-rules.md)** nếu chưa đọc
trong phiên. Khi làm trong workspace đầy đủ, đọc thêm `AGENTS.md` ở workspace
(hai cấp phía trên); không dựa vào việc Codex tự nạp file ngoài Git root.
Bản nghiệp vụ bàn giao giữ các quyết định hiện hành; file này bổ sung hướng dẫn kỹ thuật.

## Phát triển trên main và kiểm thử có phạm vi — quyết định mới nhất 29/11/2026

- Giai đoạn 3 đã được chủ dự án cho phép xử lý tương thích và triển khai trên
  `DO_AN_TOT_NGHIEP`. Từ nay tập trung hoàn thiện chức năng trên môi trường main;
  chỉ kiểm phần thay đổi hoặc có lý do thực tế cần xác nhận. Không mặc định chạy
  lại toàn bộ 17 console/12 Chrome, không giảm chất lượng kiểm thử liên quan.
- Hai khác biệt được duyệt là giữ `dbo.sysdiagrams` và column_id=12 của
  `Companies.VerifiedByUserId`. SQL và startup verifier tiếp tục so sánh toàn bộ
  metadata bằng hai fingerprint chính xác cho schema sạch/schema main thực tế.
  Mọi biến thể khác phải bị chặn; không bỏ qua bảng/cột/constraints hoặc tắt guard.
- Main hiện có 35 bảng nghiệp vụ, bảng phụ sysdiagrams và 10 trigger. Stage3 bật
  trong cấu hình Development cục bộ đang kết nối main; appsettings.json bàn giao
  vẫn tắt mặc định cho môi trường chưa kiểm chứng. Không chép cấu hình bí mật.
- Dữ liệu thử có ghi vẫn dùng DB tổng hợp chung khi phù hợp. Main chỉ dùng dữ
  liệu nghiệp vụ thật được cung cấp/phê duyệt; không nhập fixture, tự tạo/reset
  tài khoản, GPA, chương trình, tín chỉ, mapping hoặc danh sách học phần.
- Tái sử dụng backup và bản phục hồi hiện có khi còn phù hợp. Nếu sửa script,
  kết quả rehearsal mới phải ràng buộc đúng hash script mới, hash backup, schema
  trước/sau và đối chiếu dữ liệu; giữ manifest cũ làm lịch sử. Không tạo DB mới
  theo chức năng/lần chạy hoặc bộ artifacts mới 10–20 GiB; giữ dự trù 20 GiB.
- Nếu có lỗi thực sự ảnh hưởng an toàn dữ liệu, dừng thao tác ghi và báo nguyên
  nhân. Ngoài trường hợp đó, thực hiện hết tác vụ đã được cấp phép; không xin
  duyệt lại thiết kế/quyền triển khai Giai đoạn 3 đã thống nhất.
- GV-01/GV-02 đã mở trên main, chờ nguồn đào tạo/học phần chính thức để nhập qua
  chức năng đã có. GV-03 là bước tiếp theo sau nghiệm thu; chưa tự triển khai
  nghiệp vụ phân công mới trong lượt triển khai này. Không stage/commit/push.

## Database kiểm thử và triển khai — 29/11/2026

- Tái sử dụng `DO_AN_STAGE1_TEST_STAGE3_20261128` làm database kiểm thử tổng hợp
  dùng chung khi phù hợp. Không tạo database mới theo chức năng hoặc theo mỗi
  lần chạy; không chạy lại Initialize/reset/seed để làm sạch database đang có.
- Chỉ tạo bản phục hồi riêng khi cần kiểm chứng backup/triển khai và được chủ
  dự án cho phép. Bản phục hồi main chứa dữ liệu thật: bảo vệ như main, không
  đưa fixture giả vào, không nối vào môi trường thử tổng hợp, không chạy host,
  worker, email/thông báo hoặc đưa dữ liệu ra dịch vụ ngoài.
- Database kiểm thử tạm chỉ được dọn sau khi xác minh đúng tên, chỉ có dữ liệu
  tổng hợp, không còn cần dùng và đã được cho phép. Dùng SQL Server để DROP đúng
  tên; không xóa MDF/LDF trực tiếp hoặc cưỡng chế ngắt session chưa xác định.
  Giữ database dùng chung, DoAn, aaa, database hệ thống và mọi backup hiện có.
- Chủ dự án đã phê duyệt triển khai Giai đoạn 3 vào main có điều kiện: đủ dung
  lượng; đúng server/database; schema tương thích với SQL đã kiểm chứng; writer
  dừng; backup/CHECKSUM/VERIFYONLY và phục hồi thực tế đạt; dữ liệu/tệp/keys được
  đối chiếu. Không cần duyệt lại thiết kế 5 bảng đã thống nhất. Khi một điều kiện
  chưa đạt, dừng trước DDL main và báo kết quả, không bỏ guard hoặc sửa baseline
  để tiếp tục. Chỉ bật Stage3 sau khi schema và startup verifier đã đạt.
- Các kết quả và lệnh cũ trong tài liệu là lịch sử, không tự cấp quyền tạo thêm
  tài nguyên hoặc chạy lại toàn bộ kiểm thử. Chỉ kiểm phần đổi/cần xác nhận;
  tuân thủ dự trù dung lượng và artifacts dùng chung. Runner deployment-tool
  mặc định chỉ đọc database dùng chung; harness tạo database tổng hợp riêng là
  đường chạy lịch sử, cần phê duyệt riêng và opt-in rõ ràng, không dùng mặc định.
- Phê duyệt triển khai không cấp quyền tự gán chương trình/tín chỉ/học phần,
  sửa tài khoản/GPA/điểm hoặc tự stage/commit/push. Trạng thái triển khai và phần
  còn thiếu được ghi ở đầu hai README và docs/stage3-deployment.md tại Git root.

## Bàn giao cuối ngày và README

Theo yêu cầu mới nhất của chủ dự án ngày 20/11/2026, khi hoàn tất công việc trong ngày,
cập nhật kết quả thực tế vào `README.md` tại Git root và README workspace khi có
workspace đầy đủ (hai cấp phía trên),
để chủ dự án tự commit và push. Mặc định không tự stage, commit hoặc push; chỉ thực hiện
nếu được yêu cầu rõ lại cho tác vụ cụ thể. Quy ước tự commit/push mỗi ngày trước đó
không còn áp dụng. Đối chiếu và giữ các chỉnh sửa riêng của chủ dự án trong hai README;
không đưa dữ liệu sinh viên hoặc thông tin bí mật vào tài liệu bàn giao.
Quy trình đầy đủ nằm ở mục "Kết thúc công việc và cập nhật README" trong quy tắc chung.

## Quản lý dung lượng và output — 29/11/2026

- Trước mỗi lần build, restore hoặc kiểm thử, kiểm tra dung lượng ổ hệ thống và
  tất cả ổ chứa output. Duy trì **ít nhất 20 GiB trống trên mỗi ổ**, đồng thời
  dự trù thêm đủ dung lượng cho mức sử dụng cao nhất của tác vụ sắp chạy.
  Nếu dự kiến không đủ, dừng trước khi chạy và báo dung lượng còn thiếu.
- Tái sử dụng **một thư mục `artifacts` tại Git root** cho các project và lần
  kiểm thử; trong workspace đầy đủ là `source/DoAnTotNghiep/artifacts`.
  Không tạo một bộ output 10–20 GiB mới theo ngày hoặc theo mỗi lần kiểm thử.
  Chỉ giữ output đang cần sử dụng; không giữ đồng thời nhiều bản Debug/Release
  cũ không cần thiết.
- Đặt log và kết quả kiểm thử riêng ngoài output có thể dọn, ví dụ
  `.qa/test-results` tại Git root. Dữ liệu nghiệp vụ tiếp tục dùng kho riêng;
  không trộn App_Data, StudentImports, file bàn giao hoặc keys với artifacts.
- Không sao chép App_Data, StudentImports, cấu hình bí mật hoặc DataProtection
  keys không cần thiết vào output build. Việc sửa cấu hình build để ngăn sao
  chép phải được rà soát riêng; quy định này không tự cấp quyền sửa csproj,
  dependency hoặc cơ chế vận hành trong tác vụ chỉ dọn dung lượng.
- Khi output tăng bất thường, rà soát việc PDB, DLL và runtime bị sao chép lặp
  giữa các project kiểm thử và các configuration. Không giảm số ca, phạm vi
  hoặc chất lượng kiểm thử để tiết kiệm dung lượng.
- Sau kiểm thử, dọn output tạm do chính tác vụ tạo sau khi xác minh có thể tái
  tạo và không chứa dữ liệu cần giữ. Xóa theo danh sách tệp và đường dẫn tuyệt
  đối đã kiểm chứng; không đi theo reparse point, không xóa cả thư mục cha
  chỉ dựa vào tên, không dùng `git clean -fdx` hay dọn TEMP toàn hệ thống.
- Luôn loại tệp tracked, source và thay đổi chưa commit, toàn bộ .git, SQL,
  MDF/LDF/BAK, mọi App_Data/StudentImports kể cả bản sao trong output, cấu hình,
  keys, cache package offline, clone/source tạm cần giữ, fixtures nguồn, log,
  kết quả kiểm thử, tài liệu và backup khỏi danh sách xóa. Chưa chắc thì giữ.
- Ghi dung lượng trước/sau các lượt kiểm thử lớn, output còn giữ và kết quả kiểm
  tra thực tế vào hai README theo quy ước bàn giao. Không tự stage/commit/push.

## Kiến trúc và dữ liệu

- Giữ ASP.NET Core MVC .NET 10, C#, Razor Views, HTML, CSS, JavaScript và
  EF Core 10 Database First. Không chuyển sang SPA, Blazor hoặc Code First.
- Theo cấu trúc hiện có: controller điều phối HTTP, service xử lý nghiệp vụ,
  view model phục vụ biểu mẫu/hiển thị, Razor chỉ trình bày.
- DbContext ở `Data/DoAnDbContext.cs`; entity ở `Models/Entities`.
  Không tự scaffold lại, ghi đè entity hoặc sinh migration.
  Đề xuất schema/index phải dừng ở mức kiến nghị để duyệt riêng.
- Giữ cơ chế cookie/claims, PasswordHasher và phân quyền hiện có.
  Ví dụ Identity hoặc migration trong Skill không phải yêu cầu thay cơ chế ứng dụng.
- Giữ nguyên package/dependency, target framework và tài nguyên template khi
  tác vụ không yêu cầu thay chúng; không tự cài thư viện frontend hoặc API ngoài.

## Tổ chức source theo chức năng

Từ 27/11/2026, mở [PROJECT_MAP](PROJECT_MAP.md) và
[hướng dẫn bảo trì](docs/MAINTENANCE_GUIDE.md) để tìm code. Controller theo vai trò
và nghiệp vụ dùng chung nằm trong `Features/<nhóm>/{Controllers,Services,ViewModels,Views}`
khi có thành phần tương ứng; Admin giữ `Areas/Admin/{Controllers,Services,ViewModels,Views}`.
Namespace theo đường dẫn. Không tạo lại các thư mục Services/Controllers phẳng ở root.
Các view Internship/Thesis/Evaluation dùng chung theo nghiệp vụ; layout, sidebar,
dashboard và ViewComponent view vẫn theo convention `Views/Shared`.
`_ViewImports.cshtml` và `_ViewStart.cshtml` ở project root áp dụng cho Features,
Views và Areas; Admin/module có override riêng. `Program.cs` bổ sung vị trí tìm view
Features, giữ URL/route và lifetime DI cũ. Giữ DbContext, entity và URL static asset
ở các vị trí được nêu dưới đây. Xem `docs/source-moves.csv` khi tra đường dẫn cũ.

## Đọc giao diện trước khi thiết kế

- Đọc view, view model liên quan, layout, partial, CSS và JavaScript đang được nạp.
- Dashboard dùng Gentelella/Bootstrap 3: đọc
  [layout dashboard](Views/Shared/_DashboardLayout.cshtml),
  [layout Admin](Areas/Admin/Views/Shared/_AdminLayout.cshtml), các partial liên quan,
  [admin.css](wwwroot/css/admin.css) và [account.css](wwwroot/css/account.css).
- Trang công khai/tài khoản dùng Boldo: đọc
  [layout công khai](Views/Shared/_Layout.cshtml),
  [layout tài khoản](Views/Shared/_AuthLayout.cshtml),
  [site.css](wwwroot/css/site.css) và CSS của trang.
- Giữ các giá trị thực tế theo từng phạm vi: dashboard navy `#2a3f54`,
  điểm nhấn `#1abb9c`/`#71dfc4`, nền `#f4f6f9`; trang công khai/tài khoản
  navy `#0a2640`, mint `#65e4a3`, nền `#f3f7f5`; thẻ trắng.
  Đối chiếu CSS trước khi dùng, không đồng nhất cưỡng ép hai template.
- Ưu tiên CSS tùy chỉnh có phạm vi; giữ tài nguyên Gentelella và Boldo riêng,
  không nạp chéo hoặc sửa trực tiếp bundle của vendor để chỉnh một trang.
- Tham khảo layout/CSS thực tế phía trên. Tài liệu tích hợp lịch sử ở thư mục
  docs của workspace đầy đủ không phải phụ thuộc để clone/build repository riêng.

## Sử dụng Skills

Skills của project nằm tại `.agents/skills`; dùng project này làm thư mục làm việc
khi cần Codex tự nhận diện chúng. Không cài vào phạm vi toàn máy.

- `ui-ux-pro-max`: ưu tiên cho UI/UX, accessibility và responsive.
  Đọc tài nguyên giao diện phía trên trước khi dùng. Skill chưa có stack MVC/Razor:
  dùng hướng dẫn UX phù hợp, không thay bằng `--stack html-tailwind`.
  Giữ font/icon đang có; đề xuất palette/package trong dữ liệu không thay thế template.
  Script dùng Python standard library; trên Windows dùng `python -B` nếu cần.
  Không tự cài Python/package, persist design system hoặc dùng `--force`.
- `aspnet-core`: chọn `references/ui-mvc.md` cho mô hình ứng dụng này;
  chỉ đọc thêm tài liệu phù hợp với tác vụ, không tạo lại ứng dụng từ template mới.
- `optimizing-ef-core-queries`: dùng khi rà soát/tối ưu truy vấn EF;
  giữ nguyên kết quả nghiệp vụ, quyền truy cập và Database First.
  Phân biệt nhận định từ source với kết quả đo; không tự áp dụng đề xuất index/schema.
- `run-tests`: đọc
  [ngữ cảnh kiểm tra của project](.agents/skill-overlays/dotnet-test/run-tests.md)
  trước khi chọn lệnh. Không coi chương trình kiểm tra console là xUnit/MSTest/NUnit.
  Skill phụ được tham chiếu nhưng chưa có không được tự động cài thêm.
- Không dùng `design` hoặc `ui-styling` để phát triển giao diện MVC;
  không chạy luồng cài React, shadcn/ui, Tailwind, TypeScript hoặc Gemini của chúng.
  `brand`, `design-system`, `slides`, `banner-design` không thuộc quy trình phát triển
  MVC mặc định; chỉ xem xét trong tác vụ riêng phù hợp. Giữ nguyên các Skill cũ.

## Nguồn cài đặt đã ghim

Mã commit đầy đủ dưới đây được xác minh với GitHub và ghi lại ngày 18/11/2026
trước khi cài. Đây là phiên bản snapshot theo commit; nguồn không khai báo SemVer
riêng cho ba Skill này. Không tự cập nhật sang commit mới hơn hoặc ghi đè Skill đã có.

| Skill | Nguồn tại đúng commit | Commit GitHub đầy đủ |
| --- | --- | --- |
| aspnet-core | [openai/skills](https://github.com/openai/skills/tree/49f948faa9258a0c61caceaf225e179651397431/skills/.curated/aspnet-core) | `49f948faa9258a0c61caceaf225e179651397431` |
| optimizing-ef-core-queries | [dotnet/skills](https://github.com/dotnet/skills/tree/2877c712edc20643b72f64e2983b168e6661d607/plugins/dotnet-data/skills/optimizing-ef-core-queries) | `2877c712edc20643b72f64e2983b168e6661d607` |
| run-tests | [dotnet/skills](https://github.com/dotnet/skills/tree/2877c712edc20643b72f64e2983b168e6661d607/plugins/dotnet-test/skills/run-tests) | `2877c712edc20643b72f64e2983b168e6661d607` |

`ui-ux-pro-max` là bản cục bộ đã có và được giữ nguyên; không gán commit nguồn
hoặc phiên bản upstream khi chưa có bằng chứng.
