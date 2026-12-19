# Quy tắc nghiệp vụ áp dụng khi bàn giao

## Nơi thực tập tự tìm — bản thử biệt lập

Admin chỉ xác nhận sau khi đối chiếu hồ sơ học phần, GPA, GVHD và giấy tiếp nhận. Hồ sơ chờ, nháp, từ chối hay thu hồi chưa phải nơi thực tập chính thức. Lịch sử xử lý được giữ theo phiên bản. Doanh nghiệp ngoài hệ thống dùng phiếu ký và Admin nhập hộ điểm theo tiêu chí sau khi GVHD thẩm định. Tỷ lệ điểm và công bố theo đợt sử dụng quy trình hiện có. Phạm vi bản thử và cấu trúc bổ sung được mô tả trong [hướng dẫn thử thực tập tự tìm](self-found-internship-trial.md).

## FIXLAB-10 — kiểm tích hợp và chuẩn bị vận hành — 10/12/2026

Yêu cầu riêng từa9300d7: thực hiện A kiểm tích hợp/phát hành và B chuẩn bị,
kiểm backup/restore an toàn; C kích hoạt main cần chủ dự án phê duyệt riêng.
FIXLAB-02 R2 đã nghiệm thu,03–10 chưa tự đánh dấu nghiệm thu. Giữ GPA-01,
nguyện vọng1–N, từng lượtNV/GPA/mã/ID, các quyền và chính sách điểm từng học
phần. Thực tập50/50; đồ án ba trọng số dương tổng100% do Admin xác nhận từng
đợt, không lấy tỷ lệ kiểm tổng hợp làm mặc định nhà trường. GV08 chỉ chuẩn
bị phương án cấu hình/guard, chưa tự vô hiệu hóa endpoint hoặc xóa lịch sử.
Giữ40/369/22/1,318 main, ba thiếu GPA, khóa luận2 Draft, dữ liệu216/217/08,
event/keys/binding/CV; không schema/mapping/migration/reset/tạoDB hoặc đưa
fixture lên main. [Bàn giao10](fixlab10-handover.md) phân biệt kiểm mới, kế
thừa, restore thực, identity/hạ tầng còn thiếu và phần C chưa được phép.

## FIXLAB-07 — tuyển dụng thực tập — 09/12/2026

Chủ dự án yêu cầu riêng từ2ec89d6. Tận dụng tin/ứng tuyển/CV/tiếp nhận hiện
có; tách rõ nguyện vọng và sinh viên nhà trường giới thiệu, dùng chung chỉ
tiêu và chống bố trí trùng. Đã xác nhận tuyển dụng cho doanh nghiệp đã duyệt,
tài khoản hoạt động, PartnershipStatus=None/Active; chặn Suspended. Điều kiện
đối tác Active của nguyện vọng/phân bổ giữ nguyên. Không tự hủy nguyện vọng,
hồ sơ khác hoặc bố trí để xử lý xung đột. Không sửa kết quả216, bật main,
đổi schema hoặc triển khai08 trước bàn giao07. Các câu “chưa07” trong lịch sử
FIXLAB-06 không thay thế yêu cầu riêng này.

## FIXLAB-06 — chính sách đã duyệt ngày 08/12/2026

Chủ dự án yêu cầu riêng từ `a9da3da`: xét từng lượt NV1→NVn; tranh chỗ trong
cùng vị trí theo GPA giảm dần, mã sinh viên Ordinal rồi ID. Không dùng Random
hoặc điểm khớp từ khóa kỹ năng tự khai, không khẳng định tối đa số người.
Đã duyệt phân bổ sau hạn đăng ký, đợt Open/InProgress và chưa quá ngày kết
thúc thực tập; không dùng Deadline ứng tuyển để chặn luồng này. Giữ học vụ,
GVHD, ngành, Employer và quota dùng chung; không bố trí ngoài nguyện vọng.
Tận dụng preview tạm và InternshipPlacements, không thêm kho nghiệp vụ.
Employer từ chối giải phóng chỗ, không tự phân bổ lại. Main chưa bật; chờ
nghiệm thu. [Bàn giao FIXLAB-06](fixlab06-handover.md).
Các câu “chưa triển khai FIXLAB-06” trong lịch sử05 bên dưới đã được thay
bằng yêu cầu riêng này, không phải chỉ dẫn dừng06 hiện hành.

## FIXLAB-05 R2 — thay quy tắc 1–3 bằng 1–N — 08/12/2026

Yêu cầu mới từ `eb903a346b6241ec46c38d2c468c8b1381dbb7c3`: Student chọn từ1 đến
số doanh nghiệp có vị trí hợp lệ theo phạm vi của mình, mỗi doanh nghiệp một lần,
thứ tự liên tục1–N; không bắt buộc chọn hết. Quy tắc tối đa3 cũ đã hết hiệu lực.
Không thay bằng giới hạn cứng5/10. Giữ điều kiện học vụ/GVHD/vị trí/thời hạn,
khóa/phiên bản/requestId/fingerprint, Trial/Production và toàn bộ event/keys/binding.
Không bật main, đổi schema, reset kho/DB hoặc triển khai phân bổ FIXLAB-06.
Bản chưa gửi chỉ giữ tạm theo Student/đợt trong sessionStorage của thẻ trình duyệt;
không thay kho mã hóa đã duyệt, không coi bản tạm là đăng ký nhà trường đã nhận.


## FIXLAB: giới hạn database và phạm vi tiếp tục — 05/12/2026

Quyết định mới nhất: giữ nguyên 40 bảng nghiệp vụ và cấu trúc database hiện
có; không tạo bảng, xóa bảng/cột, tự thêm cột/khóa ngoại/trigger hoặc sửa
schema. Giữ `sysdiagrams`, entity/mapping, ràng buộc và schema verifier hiện
hành. Quyết định này ưu tiên hơn đoạn dự kiến bổ sung bảng/cột trong tài
liệu góp ý ngày 04/12 và các quyền DDL lịch sử đã thực hiện xong.

Tận dụng các bảng/cơ chế lưu trữ đúng mục đích; ưu tiên thuật toán, service,
controller, view và đơn giản hóa quy trình. Không dùng AuditLogs thay bảng
nghiệp vụ mới. Giữ nguyên audit/biên nhận đã được duyệt và dữ liệu lịch sử.

Nghiệp vụ không thể làm đúng với cấu trúc hiện tại phải có báo cáo nguyên
nhân cụ thể và dừng riêng để chủ dự án xác nhận. Không tự sửa database;
tiếp tục các phần độc lập không cần đổi schema. Xem chín ràng buộc, ma trận
đối chiếu và cách xử lý vướng mắc tại [kế hoạch FIXLAB](fixlab-plan.md).

## Phân công chính thức và mã khóa — 03/12/2026

Chủ dự án đã phê duyệt và triển khai sửa ràng buộc GV-03: đối chiếu khóa
bằng khóa ngoại của phiên bản chương trình đã xác nhận, không so nhãn lớp
K63 với mã quản trị khóa 0001. Giữ nguyên GPA, đúng scope/chương trình,
khoa/ngành, trạng thái/thời gian, tài khoản, định mức và bảo toàn lịch sử.
Thực tập #5 đã xác nhận 318 sinh viên (158 PDF + 160 tự động), ba thiếu GPA
giữ đăng ký nhưng chưa phân công; khóa luận #2 còn Draft. Không xác nhận
lại các danh sách/phân công đã lưu. Nguồn đối chiếu roundId=0 vẫn là nguồn
dự kiến độc lập; trạng thái chính thức lấy từ đăng ký của đúng học phần/đợt.

## Chỉnh sửa hồ sơ giảng viên — 03/12/2026

Theo yêu cầu chủ dự án, giảng viên tự cập nhật họ tên, email đăng nhập, số
điện thoại, học vị và chuyên môn của chính mình. Mã giảng viên, khoa, vai trò
và hạn mức vẫn qua Admin; không nhận UserId đích hay các trường học vụ từ
biểu mẫu tự sửa. Những mô tả cũ khóa toàn bộ học vị/chuyên môn và chỉ sửa
điện thoại không còn áp dụng cho hồ sơ giảng viên. Vai trò khác giữ nguyên.

Email mới cần hợp lệ, duy nhất, có mật khẩu hiện tại; đổi thành công phải
đăng nhập lại. Không đổi mật khẩu, tự kích hoạt tài khoản hay đổi quyền.
Thu hồi phiên cũ và liên kết khôi phục đã cấp trước thay đổi email; kiểm
token và đổi mật khẩu qua liên kết khôi phục trong cùng transaction.
Kiểm phiên bản hồ sơ khi lưu để tránh ghi đè cập nhật mới; audit trước/sau
cho hồ sơ giảng viên, không lưu mật khẩu/hash trong nội dung audit.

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

Chủ dự án cho phép đối chiếu chương trình K63 hàng loạt với chương trình phù
hợp đã được phê duyệt, giữ ánh xạ đã có và kiểm lại dữ liệu trước khi lưu.
K62 chưa có nguồn chương trình thì giữ nguyên trạng thái chưa đối chiếu;
hai hồ sơ nhãn TEST không bị xóa/sửa, không đưa vào đăng ký học phần chính thức.
Không sửa GPA, mã, lớp, ngành hoặc tự tạo tín chỉ. Đối chiếu chương trình
không tự xác nhận danh sách học phần: thực tập/khóa luận vẫn cần chủ dự án
xác nhận riêng. Giữ điều kiện GPA từ 2,0/4, đăng ký chính thức và phân công
đúng phạm vi; không mở quyền cho mọi tài khoản tham gia mọi đợt/đề tài.

## Xác nhận dữ liệu chính đang vận hành — 01/12/2026

Chủ dự án xác nhận website đang hoạt động với dữ liệu chính trên
`DO_AN_TOT_NGHIEP`. Thông báo Dashboard/báo cáo/Excel mô tả nguồn dữ liệu và
phạm vi quyền truy cập, bỏ cảnh báo chung coi main có thể là dữ liệu kiểm thử.
Xác nhận môi trường này không thay thế xét duyệt học vụ, đăng ký chính thức
hoặc biên nhận công bố điểm. Không tự sửa bản ghi, seed fixture hoặc dùng main
để thử ghi; môi trường kiểm thử tổng hợp tiếp tục được giữ riêng.

## Điều chỉnh thời gian đợt khóa luận — 01/12/2026

Admin được điều chỉnh lịch khi kế hoạch thay đổi đột xuất cho đợt chưa đóng:
hạn đề xuất, bắt đầu/kết thúc đăng ký và ngày bảo vệ. Dùng biểu mẫu riêng,
bắt buộc lý do/căn cứ và xác nhận. Kiểm thứ tự các mốc, ngày bảo vệ và phiên
bản mới nhất trong transaction Serializable; lịch cũ/mới, lý do, người và
thời điểm được ghi append-only trong AuditLogs, cùng giao dịch với cập nhật.

Đổi lịch giữ nguyên trạng thái đợt, tên/khoa/sĩ số, nhóm, đăng ký, thẩm định,
phiếu, chính sách và kết quả. Lịch bảo vệ từng nhóm và hạn báo cáo quản lý
riêng; không tự dời theo lịch đợt. Không mở lại đợt đã đóng. Chức năng này
thay giới hạn chỉ sửa lịch ở bản nháp cho khóa luận; chưa mở rộng cho thực tập.
Nút chuyển bước hiển thị điều kiện thời gian để đối chiếu, server vẫn kiểm lại
mọi điều kiện, phiên bản và quyền khi xác nhận. Không tự chuyển bước sau lưu.

## GV-08 — lịch sử trước đính chính08/12/2026, không còn trong phạm vi đồ án

Chủ dự án đính chính: hai học phần độc lập, công bố riêng; thực tập50/50,
đồ án ba thành phần theo trọng số được xác nhận. Không tổng hợp theo tín
chỉ, tính GPA hoặc xét xếp loại tốt nghiệp. GV-08 dưới đây giữ để đối chiếu
lịch sử; không tiếp tục hoàn thiện hoặc đưa vào báo cáo đồ án. Mã/dữ liệu/
biên nhận cũ giữ nguyên; chưa tự xóa hay đổi quyền/schema trong FIXLAB-05.

Chủ dự án xác nhận nghiệm thu kỹ thuật GV-07 và yêu cầu GV-08 từ commit
`2b8a96a75f44b79ecbfab4750c4e6693e7074221`. Các dòng “GV-08 chưa triển khai”
phía dưới là lịch sử. GV-08 không thêm bảng/cột/DDL; main chỉ được đọc.

Hai điểm đầu vào là kết quả thực tập và đồ án cá nhân đã công bố, còn hiệu lực
qua `FinalResultService.PublishedForCombinationAsync`. Giữ nguyên chính sách
50/50 của GV-06, ba thành phần/trọng số đã xác nhận của GV-07 và biên nhận
lịch sử; không tính lại điểm nguồn. Chỉ có giá trị FinalScore hoặc
FinalIndividualScore khác NULL không đủ làm căn cứ công bố.

Admin chọn hai CourseEnrollments và PlacementId/GroupMemberId đúng sinh viên,
đúng đợt của mỗi đăng ký. Cả hai phải Enrolled, có batch và scope được xác
nhận, cùng TrainingProgramVersion đã Approved (hoặc Retired còn xác nhận gốc),
đúng khoa của đợt. Nguồn tín chỉ đi qua TrainingCohorts → TrainingProgramVersions
→ RoundTrainingScopes → CourseEnrollments; không dùng ánh xạ hồ sơ mới thay
phiên bản lịch sử. Khi chỉ có một cặp đăng ký/kết quả, hệ thống có thể trình
cặp đó để Admin đối chiếu; có nhiều lần học thì phải chọn rõ và ghi căn cứ.
Không tự lấy điểm cao nhất/lần mới nhất. Sau thu hồi, giữ lựa chọn đã xác nhận
để đối chiếu; công bố mới vẫn cần căn cứ, preview và xác nhận mới.

Công thức decimal:
`(điểm thực tập × tín chỉ thực tập + điểm đồ án × tín chỉ đồ án) / tổng tín chỉ`.
Mỗi tín chỉ phải dương, tối đa 999,99 và có tối đa hai chữ số như GV-01; không
hardcode/fallback. Chỉ làm tròn cuối đến hai chữ số với AwayFromZero. Điểm 0
hợp lệ; thiếu/chưa công bố/thu hồi không thành 0. Đây là tổng hợp hai học phần,
không phải GPA toàn khóa, điểm hệ 4, điểm chữ hoặc xếp loại tốt nghiệp.

GV-08 kiểm chứng biên nhận gốc, phiếu hiện hành, chính sách, thẩm định, phân
công và biên nhận hội đồng. Dấu thẩm định gốc phải còn là lần xác nhận mới nhất;
không dùng GPA hiện tại hoặc tín chỉ tích lũy để xét lại quyền của kết quả đã
công bố. Với đồ án, đối chiếu đầy đủ phiên bản lịch/hội đồng/phân công và phiếu,
sử dụng dấu thẩm định trong biên nhận gốc; không nới schema verifier hoặc sửa
biên nhận GV-07. Biên nhận cũ không đủ căn cứ kiểm chứng cần đối chiếu, không
được tự nâng cấp hoặc tính lại để phục vụ GV-08.

Biên nhận riêng `GV08.CombinedResult`, action `GV08.Published.v1` và
`GV08.Withdrawn.v1`, ghi append-only vào AuditLogs. Mỗi lần công bố giữ cặp
đăng ký/đợt, chương trình/khóa/ngành/phiên bản/nguồn, tín chỉ, hai biên nhận
nguồn, chính sách, điểm, công thức, kết quả, căn cứ, người và thời điểm công bố.
Token preview được DataProtection bảo vệ, gắn Admin/sinh viên/nguồn/phiên bản,
hết hạn 20 phút. Công bố đơn hoặc tối đa 100 sinh viên kiểm lại toàn bộ trong
transaction Serializable và khóa quản trị hiện có; một dòng sai thì batch
không ghi công bố nào. Revision ngăn replay kể cả sau thu hồi.

Nguồn đổi/thu hồi, enrollment thu hồi hoặc phạm vi thay đổi làm biên nhận tổng
hợp mất hiệu lực hiển thị/tải. Admin phải đối chiếu, thu hồi có lý do rồi xem
trước/xác nhận mới. Không cập nhật/xóa biên nhận cũ, không sửa phiếu/điểm nguồn.
Admin đọc lại snapshot lịch sử qua `Receipt/{id}`, phân biệt rõ với trạng thái
hiện tại. Excel lọc cùng phạm vi với danh sách, tách cột dự kiến/đã công bố.

Chỉ Admin quản lý, công bố và xuất danh sách. Student vào Student/Results hoặc
Student/CombinedResults để xem/tải đúng kết quả tổng hợp hiện hành của mình;
đổi ID bị chặn phía server. Khi chưa công bố/thu hồi/nguồn sai, không trả điểm
hoặc snapshot dự kiến cho Student. Không mở quyền tổng hợp mới cho Lecturer
hoặc Employer; giữ bốn vai trò và chức năng đánh giá cũ.


## GV-07 theo yêu cầu từ commit 4534859 — 30/11/2026

Triển khai ba thành phần đồ án: ThesisSupervisor, ThesisEnterprise,
DefenseCouncil. Admin nhập và xác nhận ba trọng số dương, tổng 100%, nguồn,
phiên bản theo đợt; không tự dùng 50/50 lịch sử cho đợt mới. Chính sách đã dùng
khóa; không tính lại biên nhận hai thành phần/phản biện cũ hoặc GV-06.
Phiếu mới theo từng sinh viên, không tự kế thừa điểm nhóm hay học phần khác.
Đại diện nhóm vẫn nộp báo cáo tiến độ chung. Council là tổ chức nghiệp vụ,
không phải vai trò tài khoản; Lecturer chỉ chấm theo phân công. Admin chọn
nhãn vai trò, phiếu bắt buộc, người có quyền xác nhận, quy tắc GVHD tham gia;
không coi số thành viên hay cách tổng hợp thành viên là quy chế trường.
Người được chỉ định xác nhận một điểm hội đồng cá nhân, có nguồn, diễn giải,
phiếu hiện hành và biên bản PDF; không tự trung bình và không coi mỗi thành
viên là một thành phần điểm cuối. Điều chỉnh cần thu hồi và phiên bản mới.
Doanh nghiệp được phân công riêng cho ThesisGroupMember và Employer đúng
liên kết đã duyệt, không lấy từ placement. Lịch có preview/confirm/publish,
lý do/historic, chống trùng phòng/nhóm/thành viên, đúng đợt và đủ GV-02/03/05;
không kiểm nợ môn hay tín chỉ tích lũy. Không tự tạo dữ liệu thật còn thiếu.
Trạng thái triển khai/kiểm chứng tại [README GV-07](../README.md#gv07-main);
những dòng “chỉ triển khai GV-06” dưới đây là lịch sử của lượt trước.
GV-08 tiếp tục hoãn, không hardcode tín chỉ.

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


GV-06 đã triển khai main ngày 30/11/2026: chỉ áp dụng 50/50 khi Admin xác nhận
cho đợt mới; không tự sửa điểm/phiếu/chính sách lịch sử. Phiếu thiếu chưa có
điểm tổng kết, điểm 0 hợp lệ. Công bố/thu hồi có biên nhận, phiếu điều chỉnh là
phiên bản mới, không ghi đè. DDL không áp dụng chính sách hoặc nhập dữ liệu thật.
Kết quả SQL/HTTP, Chrome và đối chiếu bảo toàn tại [README GV-06](../README.md#gv06-main).
GV-07/GV-08 chưa bật; không tự đặt trọng số đồ án hoặc tín chỉ.

GV-05 (30/11/2026): chỉ enrollment/GVHD chính thức và placement đã tiếp nhận
hợp lệ mới cấp quyền thực hiện. Nhật ký theo số tuần thực tế, minh chứng riêng,
sửa sau xác nhận cần yêu cầu hợp lệ; giữ nội dung cũ và chống stale bằng rowversion.
Đại diện nhóm nộp báo cáo chung. Trong Stage3, GVHD duyệt và thẩm định nội dung;
thẩm định ràng buộc snapshot nội dung, tách khỏi FinalScore/rowversion kỹ thuật;
công bố/thu hồi điểm không tự làm mất thẩm định. Biên nhận thẩm định cũ giữ trong
audit; nếu không khớp nội dung hiện hành thì GVHD đối chiếu và xác nhận lại.

Bản tóm tắt quy tắc đã được chủ dự án chốt, cập nhật 28/11/2026. Trong workspace
đầy đủ, đọc thêm `AGENTS.md` ở workspace; khi clone riêng repository, dùng tài liệu
này cùng `AGENTS.md` tại Git root. Không dùng tài liệu lịch sử để tự đổi quy tắc.

## Cập nhật tiếp: GV-04 đã triển khai — 29/11/2026

Theo yêu cầu GV-04, main giữ 36 bảng nghiệp vụ + sysdiagrams, tăng lên 17 trigger;
Companies có EmployerUserId nullable, tách hồ sơ đối tác khỏi tài khoản Employer.
Giữ ID/liên kết cũ; đối tác mới có thể chưa có tài khoản. Cấp/liên kết Employer
chỉ theo thao tác Admin và cơ chế bàn giao riêng, không tạo trùng/reset tài khoản.

Tuyển dụng và phân bổ nhà trường cùng tồn tại, dùng chung quota theo vị trí/đợt.
Pending giữ chỗ; từ chối/hủy hợp lệ trả chỗ; mỗi sinh viên chỉ có một placement
còn hiệu lực trong đợt. Phân bổ lại tạo bản mới, giữ lịch sử. Không hủy bản đã có
nhật ký/báo cáo/đánh giá. Phân bổ chính thức và Employer tiếp nhận phải kiểm lại
học vụ/GPA/phạm vi/GVHD chính thức GV-03, trạng thái tài khoản/đợt/đối tác/vị trí.
Phương án GV-03 dùng cho trình diễn chỉ preview/export; không xác nhận học vụ
hoặc tạo quyền thực hiện. Không tạo ứng tuyển giả cho phân bổ của nhà trường.

Không tự bật hợp tác/chỉ tiêu cho ba doanh nghiệp đã có khi chưa đối chiếu nguồn.
Giữ nguyên 339 Student, 23 Lecturer, 367 Users, dữ liệu GV-03 còn chờ và 0 enrollment
chính thức. Chưa thay công thức điểm, hội đồng hoặc tổng hợp tín chỉ. Các đoạn
“chưa phân bổ trường chủ động/15 trigger” bên dưới là lịch sử trước GV-04.
Kết quả, hướng dẫn sử dụng và dữ liệu còn thiếu ở [README GV-04](../README.md#gv04-main).

## Cập nhật tiếp: GV-03 và phạm vi trình diễn — 29/11/2026

GV-03 đã được chủ dự án yêu cầu triển khai và đã áp dụng main: 36 bảng nghiệp vụ
cùng sysdiagrams, 15 trigger. Nguồn PDF dùng đúng học phần kết hợp (126.1)_TT_01;
chủ dự án xác nhận cùng GVHD cho cả thực tập và đồ án trong phạm vi trình diễn,
định mức trình diễn 20 sinh viên/GV/đợt có thể chỉnh bởi Admin. Đây không phải định
mức chính thức nhà trường; quota trình diễn được lưu riêng, không đổi MaxThesisQuota
đang tính theo nhóm. Phương án mã hóa và hiển thị rõ PDF/bổ sung trình diễn, không
thay enrollment/GPA/chương trình/tín chỉ chính thức hoặc quyền thực hiện nghiệp vụ.

Đã bổ sung 19 Student và 20 Lecturer từ nguồn qua chức năng Admin, giữ nguyên toàn
bộ tài khoản cũ; còn 1 tên GVHD trùng User cần xác minh trước khi thêm hồ sơ/quyền.
Giữ 2 đăng ký giữ chỗ và 5 khác biệt họ tên, không tự kích hoạt tài khoản đang tắt.
GPA mới chưa biết để NULL. Chi tiết và kết quả kiểm tra ở [README](../README.md#gv03-main).
Các con số 35 bảng/10 trigger/320 Student phía dưới là lịch sử trước GV-03.

## Cập nhật triển khai chính ngày 29/11/2026

Giai đoạn 3 đã được cấp phép và áp dụng vào DO_AN_TOT_NGHIEP: 35 bảng nghiệp vụ,
giữ sysdiagrams, 10 trigger; Stage3 bật trong môi trường Development cục bộ dùng
main sau khi backup/rehearsal, full schema verifier và kiểm tra dữ liệu đạt.
GV-01/GV-02 đã mở; không tự nhập nguồn đào tạo hoặc danh sách học phần.
Các mô tả “main chưa truy cập/chưa áp dụng/chỉ chạy DB thử” bên dưới là lịch sử
trước cập nhật này. Các quy tắc bốn vai trò, GPA, danh sách chính thức, bảo toàn
điểm/tài khoản và một đại diện nộp chung vẫn giữ nguyên. Kết quả và phần còn lại
ở [README hiện hành](../README.md#stage3-main-live) và [quy trình](stage3-deployment.md).

## Hướng triển khai chính thức từ yêu cầu giảng viên — 28/11/2026

Chủ dự án đã cho phép bắt đầu yêu cầu mới từ commit `d04e8c7`. Trục nghiệp vụ:
**Đăng ký học phần → Phân công → Thực hiện → Đánh giá → Tổng hợp kết quả**.
Danh sách đăng ký do nhà trường cung cấp; Admin tiếp nhận bằng mã sinh viên hiện
có, tách khỏi cấp tài khoản, nguyện vọng và placement. Nhà trường xét học vụ trước khi cung cấp danh sách; website không xác minh nợ môn. Tuyển dụng
vẫn giữ như kênh hỗ trợ. Một giảng viên hướng dẫn nhiều sinh viên không đồng nghĩa
những sinh viên đó cùng làm một nhóm đề tài.

Giai đoạn 3 được phê duyệt từ 81fd48f: 35 bảng/10 trigger trên SQL thử riêng,
quản lý đào tạo và xác nhận học phần có audit/transaction; xem [thiết kế](stage3-design.md).
Main chưa truy cập/áp dụng. Stage3 tắt mặc định, chỉ bật sau kiểm metadata. Chưa
triển khai phân bổ trường chủ động, hội đồng hoặc công thức điểm mới. Số tín chỉ 4/8/12/15 và định
mức8 là ví dụ, không phải dữ liệu K63. Không suy khóa từ MSSV/tên lớp hoặc lấy
`Classes.CohortYear` chưa đối chiếu làm ánh xạ chính thức.

Ghi chú lịch sử ngày 28/11: khi đó các công thức mới còn chờ quy định. Quyết định
30/11 ở đầu tài liệu đã xác nhận triển khai GV-06 50/50 cho đợt mới; GV-07/GV-08
thực hiện giai đoạn sau. Giữ điểm/phiếu/biên nhận đã công bố và công thức cũ bên
dưới. `MaxThesisQuota` đang tính theo nhóm; không đổi ý nghĩa sang số sinh viên
cho đợt cũ. Thiết kế mới phải ghi đơn vị định mức và phiên bản áp dụng theo đợt.

Tiến độ tám nhóm yêu cầu, thiết kế schema duy nhất, quyết định cần duyệt và kết
quả thực chạy nằm tại [mục yêu cầu giảng viên trong README](../README.md#stage3-approved).
Không tạo `PROJECT_PROGRESS.md` hoặc hồ sơ tiến độ riêng. Các đề xuất học vụ cũ
vẫn chỉ là DRAFT; việc bắt đầu yêu cầu mới không phải phê duyệt chạy SQL hay
phê duyệt schema hoặc ghi dữ liệu thật. Quyết định học vụ cũ đã được thay bằng [GPA và danh sách học phần](course-enrollment-policy.md).

## Quy tắc đang vận hành và phải bảo toàn

- Đúng bốn vai trò: Admin, Student, Lecturer, Employer. Admin đại diện nhà trường.
- Admin cấp tài khoản Student từ danh sách chính thức, bằng Excel hoặc thủ công.
  Student không tự đăng ký, không chờ duyệt và không buộc đổi mật khẩu lần đầu.
- Admin cấp tài khoản Lecturer. Employer tự đăng ký và cần Admin duyệt trước khi
  có quyền sử dụng. Không kích hoạt tài khoản chỉ để đọc thông báo từ chối.
- Một đại diện hợp lệ nộp báo cáo tiến độ chung của nhóm theo từng mốc; thành viên
  được đọc báo cáo chung. Không buộc từng thành viên nộp báo cáo nhóm riêng.
- Giữ thuật toán ghép đang có: nguyện vọng, GPA, chỉ tiêu và quy tắc đã triển khai.
  Student đề xuất đề tài và Lecturer xếp hạng nhóm chưa được phê duyệt.
- Điểm thực tập: doanh nghiệp 60%, giảng viên 40%. Điểm khóa luận: hướng dẫn 50%,
  phản biện 50%. Ưu tiên phiếu cá nhân hợp lệ trước phiếu nhóm cùng người chấm;
  thang 10, làm tròn hai chữ số, thiếu thành phần thì không công bố.
- Quyết định thay thế ngày 28/11/2026: cả thực tập và khóa luận cần GPA hợp lệ
  từ 2.0/4, có tên trong danh sách đăng ký học phần chính thức đã được nhà trường
  xét duyệt và Admin tiếp nhận, Student hoạt động, đúng khoa, khóa đào tạo, chương trình, đợt
  và thời gian/ràng buộc nghiệp vụ. Không kiểm tra nợ môn hoặc tín chỉ tích lũy
  tối thiểu. Danh sách tài khoản và danh sách học phần là hai danh sách riêng;
  không mặc định toàn bộ 318 K63 đã được xét duyệt đăng ký học phần.
  Mở đợt/lập nhóm độc lập học vụ. Schema nguồn chưa triển khai thì chưa xác nhận
  tên trong danh sách; không bật fixture hoặc bỏ guard cho sinh viên đạt GPA.
  Xem [quy định và 13 bảng đề xuất](course-enrollment-policy.md). Hai bảng
  AcademicVerifications/AcademicVerificationEvents và SQL xác minh cũ đã bị
  thay thế. Quy định ngày 27/11 và quy định trước đó ngày 28/11 hết hiệu lực.
- Giữ Boldo/Gentelella, navy/mint và Database First. Model 30 bảng khi Stage3
  tắt; model 35 bảng chỉ khi schema đã được kiểm chứng và bật rõ ràng.
- Theo phê duyệt Giai đoạn 3, database chính `DO_AN_TOT_NGHIEP` không được truy
  cập trong lượt triển khai/kiểm tra này. Chỉ tạo và ghi dữ liệu tổng hợp vào
  DO_AN_STAGE1_TEST_STAGE3_20261128. Artifact main chỉ chuẩn bị, chưa được chạy.
- Không tự thay GPA, tín chỉ, mật khẩu, quyền, trạng thái nghiệp vụ, thông báo hoặc
  điểm thật. SQL Giai đoạn 3 đã được duyệt để kiểm trên DB thử; script cũ/archive
  không được tự chạy. Không có quyền tự triển khai main.
- Không đưa dữ liệu sinh viên thật, Excel bàn giao, mật khẩu/hash, cấu hình bí mật
  hoặc backup vào Git. Thư mục file riêng tư và khóa DataProtection lưu riêng.
- Giữ thay đổi chưa commit của chủ dự án. Cập nhật README theo kết quả thực chạy;
  không tự stage/commit/push, không tự đánh dấu nghiệm thu.

Đề xuất hiện hành: [các quyết định còn thiếu](proposals-20261127.md).
