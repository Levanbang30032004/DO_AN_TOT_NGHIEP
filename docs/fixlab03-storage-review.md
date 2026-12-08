# FIXLAB-03: đối chiếu lưu trữ và phạm vi triển khai — 05/12/2026

## Phê duyệt thử nghiệm chính thức — 07/12/2026

Chủ dự án chính thức phê duyệt phương án **tệp mã hóa** trong tài liệu này:
mở rộng kho riêng tư hiện có bằng DataProtection để lưu phương án, phiên
bản và phản hồi GV. Được triển khai luồng Admin gửi/điều chỉnh/gửi lại/chốt
và GV xem/đồng ý/đề nghị điều chỉnh; Student chỉ nhận kết quả sau chốt.
Không hỏi lại quyền thử nghiệm này. Không ghi đè school-plan.dat, không dùng
AuditLogs/Notifications làm kho nghiệp vụ; giữ40 bảng và318 phân công main.

Chỉ thử nghiệm trên DB tổng hợp hiện có; **chưa bật trên main** cho đến khi
kiểm thử đạt và chủ dự án nghiệm thu riêng. Phải kiểm quyền, đồng thời,
restart/khôi phục và ranh giới commit SQL/tệp; không bảo đảm an toàn thì
dừng riêng phần này và báo nguyên nhân. Giao diện desktop/laptop, không
phát triển riêng mobile, không stage/commit/push. Các mục chờ chọn phạm vi
phía dưới là lịch sử trước phê duyệt, không còn là yêu cầu xin phép lại.

FIXLAB-02 đã triển khai; lượt tiếp theo giữ nguyên 40 bảng nghiệp vụ theo
kế hoạch đã được chủ dự án xác nhận. Báo cáo này không cấp quyền sửa schema.

## Nhu cầu cần biểu diễn

Một phương án phải gắn học phần/đợt, người tạo, danh sách dự kiến, căn cứ và
phiên bản. Khi gửi, từng GV chỉ xem phần của mình; phản hồi phải gắn đúng
phiên bản, GV, thời điểm và nội dung đồng ý/đề nghị điều chỉnh. Gửi lại không
được coi phản hồi cũ là phản hồi phiên bản mới. Dự kiến không cấp quyền GVHD
chính thức. Chốt phải kiểm lại học vụ, quota và dữ liệu trong transaction;
khởi động lại/khôi phục không được làm mất phản hồi hoặc chốt lặp.

## Cơ chế hiện tại đã đối chiếu

| Nơi lưu | Chức năng hiện hành | Giới hạn đối với yêu cầu mới |
| --- | --- | --- |
| CourseEnrollments | Một GVHD chính thức và căn cứ phân công cho mỗi đăng ký | Không có tập phiên bản dự kiến và phản hồi; ghi vào SupervisorLecturerId sẽ cấp quyền chính thức quá sớm |
| RoundLecturerQuotas | Giới hạn SV theo GV/học phần/đợt | Không phải danh sách SV hay phản hồi; không đổi nghĩa cột để lưu workflow |
| SubmissionFeedbacks | Phản hồi báo cáo thực tập/bài nộp khóa luận theo FK | Không gắn phương án phân công; dùng được sẽ phải tạo báo cáo giả hoặc đổi quan hệ/schema |
| Notifications | Thông báo cho người nhận, liên kết và trạng thái đã đọc | Đã đọc không phải đồng ý; thiếu phiên bản/phản hồi/chốt, không dùng Message làm JSON nghiệp vụ |
| AuditLogs | Audit và biên nhận hiện hành đã được duyệt | Không dùng làm kho phương án/phản hồi mới |
| SupervisionPreviewStore | Cache Admin sở hữu, hết hạn 15 phút | Mất khi restart, không phải nơi gửi/nhận phản hồi bền vững |
| SupervisionDraftStore | Tệp mã hóa school-plan.dat, nguồn nhà trường bất biến, CreateNew và không ghi đè | Không có các đợt/phiên bản/phản hồi; không sửa tệp nguồn PDF thành workflow mới |

Nhận định dựa trên entity, mapping và các service hiện hành. Không chạy DDL,
không tự đổi fingerprint schema. Chưa có một nơi lưu đúng mục đích đã được
triển khai và kiểm chứng cho việc gửi/phản hồi. Không kết luận rằng chỉ thêm
bảng mới giải quyết được; cơ chế tệp cần được thiết kế/kiểm riêng.

## Phương án đơn giản trong phạm vi hiện có

Giữ trao đổi/đồng ý ngoài website; Admin điều chỉnh preview, hệ thống kiểm lại
quota/học vụ rồi Admin chốt chính thức theo căn cứ đã nhập. Không hiển thị
nút gửi/đồng ý hoặc giả lập rằng website đã ghi nhận phản hồi của GV.

Phần triển khai độc lập trong lượt này: điều chuyển SV trong preview tạm của
Admin, kiểm toàn bộ phương án sau điều chỉnh, giải thích lựa chọn thủ công,
phân biệt nguồn Auto/Manual khi chốt và giữ mọi phân công chính thức cũ.
Đây chưa phải quy trình phản hồi FIXLAB-03 hoàn chỉnh.

## Phương án tệp mã hóa để xem xét riêng

Nếu chủ dự án muốn website lưu/gửi/nhận phản hồi nhưng vẫn giữ schema, có
thể thử nghiệm một phần mở rộng cơ chế lưu trữ riêng tư hiện có, với phạm vi:

- Giữ nguyên school-plan.dat; dùng thư mục con plans dưới kho Supervision
  hiện có, tách main/test. Mỗi phương án/phiên bản/phản hồi là tệp bất biến
  được DataProtection bảo vệ, không nằm trong wwwroot hoặc Git.
- Nội dung gắn ID phương án, học phần/đợt, phiên bản trước, fingerprint nguồn,
  Admin và tập SV/GV. Phản hồi gắn chính xác ID phiên bản/GV, không tự chuyển
  sang phiên bản mới. Kiểm quyền phía server mỗi lần đọc/ghi.
- Khóa liên tiến trình theo đợt, ghi tệp tạm/flush/rename nguyên tử, từ chối
  reparse point và đường dẫn vượt kho được cấu hình. Không ghi đè bằng chứng.
- Chốt vẫn qua transaction Serializable/guard hiện hành. Cần giữ thứ tự khóa
  SQL/tệp cố định và kiểm phiên bản để tránh phản hồi/chốt chạy đua.
- Tệp và SQL không có một transaction chung. Phải chứng minh khôi phục được
  khi SQL đã commit nhưng tệp biên nhận chưa ghi; chỉ đối chiếu biên nhận xác
  nhận GV03 đã có, không lưu phương án/phản hồi vào AuditLogs để lấp chỗ thiếu.
- Kiểm crash ở các ranh giới ghi tệp/commit SQL, gửi lại phiên bản, ghi trùng,
  đồng thời, restart và khôi phục đồng bộ DB/tệp/keys. Chưa đạt thì không bật.

Đây là một kho nghiệp vụ mới trên nền tệp, làm tăng vận hành/backup/khôi phục.
Kế hoạch hiện tại yêu cầu không tạo kho song song để né giới hạn, nên không
tự triển khai phương án này như một thay đổi nhỏ. Chủ dự án cần chọn phạm vi
trước khi thử nghiệm; báo cáo này chưa khẳng định giải pháp đã đạt kiểm.

## Phần dừng và quyết định cần xác nhận

Dừng riêng gửi phương án, phản hồi GV nhiều phiên bản và khôi phục workflow
bền vững. Không dừng điều chỉnh preview tạm hoặc các phần độc lập khác.

Chủ dự án có thể chọn giữ trao đổi ngoài website trong phạm vi đơn giản hiện
tại, hoặc cho phép thử nghiệm thiết kế tệp mã hóa trên DB tổng hợp hiện có
trước khi quyết định có sử dụng. Cả hai lựa chọn đều không cấp quyền đổi
schema, ghi fixture main hoặc áp dụng workflow chưa kiểm chứng lên main.
