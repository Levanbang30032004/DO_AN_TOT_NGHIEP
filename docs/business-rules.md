# Quy tắc nghiệp vụ áp dụng khi bàn giao

## GV-08 — tổng hợp theo tín chỉ, yêu cầu hiện hành 30/11/2026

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
