> **ĐÃ ĐƯỢC THAY THẾ — 28/11/2026.** Toàn bộ quy định, provider và schema xác minh trong tài liệu dưới đây chỉ còn là lịch sử. Quyết định mới bỏ xác minh nợ môn cho cả hai học phần, dùng GPA từ 2.0/4 và danh sách học phần chính thức. Xem [quy định và thiết kế hiện hành](course-enrollment-policy.md). Không triển khai các lựa chọn hoặc SQL DRAFT cũ. Không có dữ liệu/hồ sơ thật nào bị xóa hoặc chuyển.

# Điều kiện và nguồn xác minh học vụ thực tập — 28/11/2026

**Thiết kế tổng thể mới từ d04e8c7:** [README](../README.md#teacher-requirements)
đề xuất một sổ xác minh học vụ và lịch sử có FK tách riêng hai loại đợt, tiếp nhận
căn cứ chính thức qua Admin. Đây là phương án duy nhất trình duyệt trong lượt
Giai đoạn1–2 mới; các lựa chọn A/B bên dưới giữ làm lịch sử, không triển khai
song song. Chưa có bảng xác minh thực tế để gộp/chuyển dữ liệu. Hai interface
provider hiện có vẫn tách học phần và vẫn trả chưa xác minh; chưa duyệt nguồn,
schema hoặc thao tác ghi chỉ vì chủ dự án đã cho bắt đầu yêu cầu giảng viên.

Quy định đăng ký đã được chủ dự án chốt trong yêu cầu ngày 28/11/2026. Phần tích
hợp nguồn xác minh và schema bên dưới có trạng thái **WAITING_APPROVAL**. Tài liệu
này không cấp quyền chạy SQL, migration hoặc cập nhật học vụ thật.

## Hiện trạng được rà soát từ commit 131c14c

- `InternshipPolicy` cũ đọc GPA và tín chỉ tối thiểu từ cấu hình Default/theo đợt;
  `Allows` chỉ so sánh hai số, chưa có chứng cứ xác minh nợ môn.
- Mở đợt trước đây phụ thuộc cấu hình ngưỡng. Readiness thực tập chỉ thống kê
  GPA thiếu, tín chỉ 0 và số đạt ngưỡng, chưa có danh sách học vụ từng sinh viên.
- `Students.Gpa`, `AccumulatedCredits` và các bảng hiện hành không có nguồn xác
  minh nợ môn có thẩm quyền, thời hạn, lịch sử riêng theo đợt thực tập.
- Khóa luận đã có hợp đồng xác minh chỉ đọc và adapter trả chưa xác minh. Có thể
  dùng cùng cách kiểm tra chứng cứ, không dùng lại kết quả khóa luận cho thực tập.
- `InternshipPlacementService` xử lý phân công hướng dẫn, nhật ký và báo cáo của
  placement đã tồn tại; không có luồng tạo xác minh nợ môn tại đây. Lượt này không
  thay nghiệp vụ của các placement đã có hoặc hồi tố hủy tiếp nhận.

Đây là kết luận từ source và schema mapping; không SELECT database chính trong
lượt này và không suy ra tình trạng học vụ của bất kỳ sinh viên thật nào.

## Quy định hiện hành và phần đã triển khai không đổi schema

Điều kiện học vụ: GPA hợp lệ trên thang 0–4 và từ **2.0** trở lên; được xác minh
**không nợ bất kỳ môn học nào**; tài khoản đang hoạt động có vai trò Student và
hồ sơ thuộc khoa của đợt. Không có điều kiện tín chỉ tích lũy tối thiểu. GPA null,
âm, trên 4, minh chứng thiếu/hết hạn/sai sinh viên/sai đợt/sai học phần đều chặn.
Cấu hình GPA/tín chỉ thực tập cũ không thể nới hoặc siết quy định này.

`IInternshipAcademicVerificationSource` chỉ đọc; DI production dùng
`UnverifiedInternshipAcademicSource`, luôn trả null. Chưa có endpoint xác minh,
import học vụ hoặc ghi bằng chứng. **Vì chưa tích hợp nguồn thật, đăng ký và tiếp
nhận mới sẽ bị chặn ở trạng thái chưa xác minh, kể cả GPA đạt.** Không mặc định
không nợ môn, không suy luận từ số tín chỉ, điểm tổng kết, hồ sơ đã nộp hay thông báo.

Mỗi chứng cứ phải có đúng StudentId, InternshipRoundId, Module=`Internship`, kết
quả nợ môn, tham chiếu nguồn, người xác minh, thời điểm xác minh, hạn hiệu lực,
HistoryId và Version. Chỉ nhận `VerifiedAt <= now < ValidUntil`. Đây là hợp đồng
trong bộ nhớ, không phải entity hoặc bảng mới. Provider được duyệt sau này phải
đảm bảo nguồn tin cậy, quyền xác minh, thu hồi và tính nhất quán của lịch sử;
chỉ có chuỗi tham chiếu/ID hợp lệ về hình thức chưa chứng minh nguồn có thẩm quyền.
Adapter tương lai chỉ trả record khi kết quả đang được xác minh hợp lệ; Pending,
Revoked, không ánh xạ được người xác minh/lịch sử hoặc nguồn lỗi đều trả null.
Không tự tạo tài khoản để ánh xạ định danh của hệ thống học vụ.

| Thao tác | Kiểm tra tại server |
| --- | --- |
| Admin mở đợt | Admin hoạt động; Draft → Open; version hiện tại; khoa/học kỳ tồn tại; lịch hợp lệ; chưa hết hạn đăng ký. Có thể công bố trước giờ bắt đầu. Không yêu cầu toàn bộ sinh viên đã xác minh. |
| Student ứng tuyển | Điều kiện học vụ hiện tại; đợt Open và đúng cửa sổ đăng ký; vị trí Approved, chưa hết deadline, doanh nghiệp hoạt động đã duyệt; còn chỉ tiêu, chưa có placement hoặc đơn trùng; CV hợp lệ; CSRF và quyền chính chủ. |
| Employer tiếp nhận | Đúng doanh nghiệp, trạng thái/version hồ sơ và thời gian làm việc hiện có; kiểm tra lại GPA, tài khoản, khoa và chứng cứ hiện tại; còn chỉ tiêu, chưa placement; transaction giữ nguyên. |
| Admin xem học vụ | Chỉ Admin; dữ liệu trong khoa đợt; tìm mã/họ tên tối đa 150 ký tự; lọc và phân trang 20 dòng. Hồ sơ inactive vẫn hiện kèm lý do. Không có quyền sửa dữ liệu tại trang này. |

Danh sách tách: đạt GPA, GPA dưới 2.0, GPA thiếu/không hợp lệ, chưa xác minh, đã
xác minh còn nợ/không nợ môn, đủ điều kiện học vụ, không đủ hoặc chưa được xác
nhận. Bộ lọc cuối bao gồm cả hồ sơ chưa xác minh; mỗi hàng ghi kết luận và lý do.
Số đếm là toàn bộ khoa, tìm kiếm/lọc ảnh hưởng danh sách và số dòng phân trang.
“Đủ điều kiện học vụ” chưa thay thế kiểm tra lịch đăng ký, tin tuyển và quota.

Thông báo mở đợt là thông báo lịch: gửi cho Student đang hoạt động, đúng khoa,
đạt GPA, chưa có placement, đã xác minh không nợ hoặc còn chờ xác minh. Nội dung
nêu rõ chưa phải xác nhận đủ điều kiện; không gửi cho người đã xác minh còn nợ.
Thông báo vị trí và nhắc hạn dành cho người đủ điều kiện phải có chứng cứ hợp lệ.
Mở sớm chỉ gửi lịch dự kiến, chưa cho phép ứng tuyển sớm. Không gửi SMTP thật
hoặc tạo thông báo trên dữ liệu thật trong lượt phát triển.

Giữ lịch tiếp nhận hiện có: hồ sơ đã nộp có thể được Employer xử lý sau hạn đăng
ký khi đợt vẫn Open/InProgress và chưa hết ngày thực tập. Điều kiện học vụ được
kiểm tra lại lúc tiếp nhận. Việc buộc thao tác tiếp nhận cũng nằm trong cửa sổ
đăng ký là quyết định riêng đang chờ chủ dự án xác nhận; chưa áp dụng.

## Phương án nguồn dữ liệu cần phê duyệt

**A. Nguồn học vụ chính thức chỉ đọc (ưu tiên nếu nhà trường đã có).** Cấp API
hoặc view quyền SELECT riêng, ánh xạ định danh sinh viên, học phần thực tập và
đợt; trả kết quả nợ môn cùng metadata nêu trên. Nguồn phải hỗ trợ lịch sử/phiên
bản, hạn hiệu lực, thu hồi và người/cơ quan xác nhận. Thiếu bất kỳ metadata hoặc
nguồn lỗi thì trả chưa xác minh, không dùng cache vô thời hạn hay kết quả cũ từ
học phần khác. Cần duyệt tài liệu dữ liệu, xác thực, quyền đọc tối thiểu, độ mới,
khối lượng/batch, lỗi/timeout và kiểm thử độc lập. Không cần bảng mới trong ứng
dụng nếu nguồn ngoài đã bảo đảm toàn bộ hợp đồng; chưa có nguồn nào được tích hợp.

**B. Bảng xác minh riêng và lịch sử (chỉ là đề xuất).** Dùng khi nhà trường chọn
Admin quản lý xác minh qua chứng cứ chính thức. Không sửa Students/DbContext
hiện tại trước khi được duyệt. Hai bảng dự kiến:

| Bảng/nhóm trường | Đề xuất và ràng buộc |
| --- | --- |
| InternshipAcademicVerifications | Khóa chính riêng; StudentId FK Students; InternshipRoundId FK InternshipRounds; unique(StudentId, InternshipRoundId). Không dùng chung FK với ThesisRounds. |
| Kết quả | Status Pending/Verified/Revoked; HasOutstandingCourses nullable. Null là chưa xác minh; Verified bắt buộc bool và đủ metadata. Không có default false. |
| Căn cứ | EvidenceReference có giới hạn độ dài, định danh nguồn/phiên bản, người xác minh FK Users, VerifiedAt/ValidUntil UTC, lý do thu hồi. Không lưu mật khẩu hoặc tài liệu riêng tư trong Git/log. |
| Tính nhất quán | rowversion để chống ghi đè; FK HistoryId đến bản lịch sử tương ứng hoặc cơ chế tham chiếu lịch sử tương đương được duyệt; thời hạn phải sau ngày xác minh. |
| InternshipAcademicVerificationHistory | Bản ghi append-only theo xác minh, Student/InternshipRound, phiên bản trước/sau, trạng thái/kết quả, tham chiếu nguồn, người thực hiện, UTC và lý do. Mỗi thao tác ghi snapshot + history trong cùng transaction; không sửa/xóa lịch sử qua UI. |

Database First sau phê duyệt: script có version, bản sao lưu và kế hoạch rollback
được duyệt; thử native SQL Server riêng trước; scaffold có kiểm soát đúng bảng
đã duyệt, rà diff entity/mapping. Không sửa hoặc gộp bảng xác minh khóa luận; ID
đợt trùng số giữa hai học phần không được liên kết nhầm.

Quy trình dự kiến: Admin chọn đợt → đọc/import nguồn chính thức vào preview → đối
chiếu mã sinh viên/khoa/trùng/thiếu, thời điểm và căn cứ → người được duyệt xác
nhận rõ còn nợ/không nợ theo từng sinh viên → lưu với CSRF, kiểm tra quyền, version
và audit → Student chỉ xem kết quả của mình. Employer/Lecturer chỉ được thấy kết
luận cần thiết trong phạm vi hồ sơ, không được ghi xác minh. Không tạo vai trò thứ
năm, không cho Student tự khai làm căn cứ. Import không tự sửa GPA/tín chỉ, cấp
tài khoản, kích hoạt tài khoản hoặc thay đổi placement đã có.

Hết hạn/thu hồi phải làm lần kiểm tra tiếp theo trả chưa xác minh; GPA/khoa/tài
khoản được đọc lại mỗi thao tác. Không tự hủy placement cũ khi chứng cứ thay đổi;
quy trình xử lý hồ sơ đã tiếp nhận phải được duyệt riêng. Nếu nguồn ngoài được
dùng, cần chốt cách chống thay đổi chứng cứ giữa kiểm tra và ghi hồ sơ trước khi
tích hợp (phiên bản bất biến hoặc kiểm tra phiên bản tại commit).

## Những quyết định cần chủ dự án phê duyệt trước triển khai tiếp

1. Chọn A hay B và nguồn nào là chính thức; định nghĩa nợ môn, phạm vi toàn bộ
   chương trình học, thời điểm chốt và xử lý môn đang học/chờ điểm/học lại.
2. Người có quyền xác minh trong vai trò Admin, căn cứ tối thiểu, có cần hai bước
   kiểm tra/duyệt hay không; khả năng thu hồi, lịch sử và phạm vi được xem.
3. Thời hạn hiệu lực, tần suất đối chiếu, điều chỉnh sau khi nộp/tiếp nhận và cách
   bảo đảm phiên bản nguồn khi đồng thời ghi hồ sơ.
4. Nếu chọn B: schema chi tiết, ràng buộc/index, quy trình import/xác minh và kế
   hoạch thử trên SQL Server riêng trước khi xin áp dụng database chính.
5. Có giữ lịch xử lý tiếp nhận sau hạn đăng ký như hiện tại hay giới hạn lại.

Kết quả chạy kiểm thử và phần chưa kiểm chứng được ghi tại mục công việc
28/11/2026 trong [README](../README.md). Fixture chỉ nằm trong bộ kiểm tra SQLite
RAM; production không đăng ký provider giả. Không coi kiểm thử RAM là kiểm chứng
nguồn học vụ chính thức, SQL Server hoặc nghiệm thu của chủ dự án.
