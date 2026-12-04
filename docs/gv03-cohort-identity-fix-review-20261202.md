# Điều kiện khóa đào tạo đang chặn phân công chính thức

**03/12/2026: đã phê duyệt và triển khai có bảo vệ.** Native11/11, backup,
phục hồi thực tế/rehearsal và Main Apply/Verify đạt. Đã lưu 318 phân công
thực tập #5 (158 PDF +160 Auto); ba thiếu GPA giữ chưa phân công, khóa luận
#2 Draft giữ nguyên. MainReadOnly sau lưu17/17 và Chrome30/30 đạt; metadata,
tệp/keys, CHECKDB và bản ghi lịch sử được bảo toàn. Các phần bên dưới ghi
lại nguyên nhân và đề xuất lịch sử, không phải yêu cầu chạy lại DDL.

Ngày 02/12/2026, chủ dự án xác nhận tiếp nhận 321 K63 trên main cho thực tập
#5/phạm vi #9 và khóa luận #2/phạm vi #10, định mức 20 sinh viên/GV/học phần.
Hai danh sách đã tiếp nhận thành công, mỗi danh sách 318 GPA hợp lệ và ba
thiếu GPA. Đã đặt định mức 20 cho 21 giảng viên cùng khoa ở thực tập #5;
một giảng viên khác khoa được giữ nguyên. Khóa luận #2 giữ Draft/lịch cũ,
chưa cấu hình quota/phân công trái trạng thái.

## Nguyên nhân đã xác minh bằng SELECT

Trigger `dbo.TR_GV03_Assignments` có điều kiện:

```sql
c.CohortYear<>co.CohortCode
```

Cả 321 hồ sơ có nhãn khóa lớp `K63`; chương trình #1 đã duyệt thuộc khóa có
mã `0001`, tên `K63`. `Students.TrainingProgramVersionId` khớp chính xác
`RoundTrainingScopes.ProgramVersionId=1`. Vì so hai chuỗi khác mục đích,
trigger từ chối hồ sơ hợp lệ khi gán GVHD. Preview service đạt nhưng lần
Confirm rollback; chưa có phân công chính thức được ghi. Không sửa lớp,
mã khóa hoặc Student mapping để ép trùng chuỗi.

## Bản thay đổi cụ thể để duyệt

Chỉ thay phép so trên bằng đối chiếu khóa qua chương trình đã ánh xạ:

```sql
NOT EXISTS(
 SELECT 1 FROM dbo.TrainingProgramVersions studentProgram
 WHERE studentProgram.ProgramVersionId=s.TrainingProgramVersionId
   AND studentProgram.CohortId=pv.CohortId
)
```

Các điều kiện hiện hành về đúng phiên bản chương trình/scope, khoa/ngành,
GPA, tài khoản/role đang hoạt động, đợt, thời gian, quota, nhóm/placement cũ,
điểm và báo cáo vẫn giữ nguyên. Không đổi 40 bảng/22 trigger/một sequence,
không tắt trigger hoặc bỏ startup verifier. Nội dung trigger đổi nên full
schema fingerprint cũng đổi; phải kiểm và ghi nhận exact fingerprint mới
theo quy trình bảo vệ đã có, không thêm wildcard/fallback hay bỏ metadata.

[SQL đề xuất](../database/proposals/20261202_GV03_CohortIdentity_REVIEW_ONLY.sql)
được trích từ chính định nghĩa main, chỉ thay một predicate, có chặn thực
thi bằng SESSION_CONTEXT. Đây là bản để đọc, **chưa áp dụng**.

Trước khi triển khai: chủ dự án duyệt phạm vi sửa guard; kiểm có phạm vi
trên DB tổng hợp dùng chung (không tạo/reset DB); kiểm đúng/sai chương
trình, K63/0001, GPA, quota, lịch/trạng thái và lịch sử; cập nhật script và
fingerprint chính xác; backup/VERIFYONLY/rehearsal/bảo toàn theo cơ chế có
sẵn. Chỉ áp dụng main sau khi các điều kiện đạt. Không chạy lại MainApply
GV-07 hoặc thay schema baseline để cho qua schema chưa được duyệt.

## Trạng thái có thể tiếp tục

- 642 đăng ký đã lưu, không tiếp nhận lại. 41 bảng giữ nguyên toàn bộ bản
  ghi trước tác vụ; các đăng ký/batch/quota/audit mới là phần được phê duyệt.
- Năm hồ sơ khác cách ghi tên đã được chủ dự án xác nhận cùng sinh viên
  theo mã. Đã giải quyết Issue của nguồn dự kiến, giữ tên/GPA SQL và bản
  nguồn mã hóa trước thay đổi; audit #11120. Không lách kiểm tên khi chưa xác nhận.
- Sau sửa guard được kiểm chứng: phân công theo PDF cho 158 hồ sơ đủ điều
  kiện trước, rồi Auto cho 160 hồ sơ còn lại. Ba thiếu GPA vẫn chưa được gán.
  Phân công #2 chỉ thực hiện khi trạng thái/lịch cho phép, không mở sớm.
- Kết quả/backup/checkpoint ở workspace `.qa/official-k63-20261202`;
  chưa commit/push. Xem hai README để lấy trạng thái mới nhất.
