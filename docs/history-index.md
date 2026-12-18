# Mục lục lịch sử và căn cứ bàn giao

Các tệp dưới đây được giữ nguyên, không di chuyển hoặc viết lại bằng chứng.
Mục lục tách hướng dẫn hiện tại khỏi diễn biến từng giai đoạn; một trạng
thái trong tài liệu cũ không thay quyết định mới hơn của chủ dự án.

## FIXLAB và các sửa lỗi gần nhất

| Phạm vi | Hồ sơ |
|---|---|
| Kế hoạch | [FIXLAB](fixlab-plan.md) |
|02 R2: GPA-01 | [Thuật toán](fixlab02-gpa01.md), [bàn giao](fixlab02-handover.md), [đối chiếu nghiệm thu](fixlab02-acceptance-review-20261206.md) |
|03: phương án và phản hồi | [Bàn giao](fixlab03-handover.md), [phê duyệt lưu trữ](fixlab03-storage-review.md), [vận hành kho](fixlab03-workflow-operations.md), [readiness](fixlab03-production-readiness.md) |
|04: thống nhất đề tài | [Bàn giao](fixlab04-handover.md) |
|05: nguyện vọng1–N | [Bàn giao](fixlab05-handover.md), [lưu trữ](fixlab05-storage-review.md) |
|06: phân bổ theo lượt nguyện vọng | [Bàn giao](fixlab06-handover.md), [phạm vi kiểm](fixlab06-test-scope.md) |
|07: tuyển dụng | [Bàn giao](fixlab07-handover.md), [phạm vi kiểm](fixlab07-test-scope.md) |
|08: timeline/tiến độ | [Bàn giao](fixlab08-handover.md) |
|09: giao diện desktop | [Bàn giao](fixlab09-handover.md) |
|10: tích hợp/phát hành | [Bàn giao](fixlab10-handover.md), [vận hành](fixlab10-operations.md) |
|10C: bàn giao có điều kiện | [Phê duyệt/chuyển đổi](fixlab10c-deployment-approval.md), [chuẩn bị main](main-activation-preparation-20261213.md) |
| Tuyển dụng/thông báo13/12 | [Nguyên nhân, mã sửa và bằng chứng](recruitment-availability-fix-20261213.md) |

## Học vụ, GV và triển khai trước FIXLAB

| Nội dung | Hồ sơ |
|---|---|
| Quy tắc/căn cứ học phần | [Nghiệp vụ](business-rules.md), [chính sách học phần](course-enrollment-policy.md), [phạm vi](course-scope-options-20261202.md) |
| Đối chiếu dữ liệu đào tạo | [Chương trình](course-program-audit-20261202.md), [tiếp nhận](bulk-existing-students-20261202.md), [preview](course-preview-ui-20261202.md) |
| Kiến trúc/triển khai schema lịch sử | [Thiết kế Stage3](stage3-design.md), [triển khai Stage3](stage3-deployment.md), [triển khai](deployment.md), [SQL native](native-sql-validation.md) |
| Sửa đối chiếu khóa GV-03 | [Quyết định và kiểm chứng](gv03-cohort-identity-fix-review-20261202.md) |
| GV-08 lịch sử, ngoài luồng sử dụng thường | [Hồ sơ](gv08-combined-results.md); giữ mã và dữ liệu, không tự vô hiệu hóa endpoint |
| Các thiết kế xét điều kiện cũ | [Thực tập](internship-academic-verification.md), [khóa luận](thesis-academic-verification.md) |
| Khóa luận trước FIXLAB-04 | [Lịch](thesis-round-schedule-20261201.md), [phạm vi](thesis-round-scope-fix-20261201.md), [UI nguyện vọng](thesis-preferences-ui-20261201.md) |
| Đợt nghiệm thu/đề xuất cũ | [Nghiệm thu02/12](system-acceptance-20261202.md), [hoàn thiện27/11](completion-20261127.md), [đề xuất](proposals-20261127.md) |
| Tuyển dụng03/12 và giao diện01/12 | [Tuyển dụng](internship-recruitment-review-20261203.md), [UI](ui-design-review-20261201.md), [nội dung](ui-text-review-20261201.md) |
| Dữ liệu trình diễn, không đưa lên main | [Hướng dẫn](demo-user-guide-20261202.md), [quy trình](demo-workflow-20261202.md), [đề tài minh họa](demo-thesis-topics-20261202.md) |
| Bản đồ nguồn và tính năng | [Di chuyển nguồn](source-moves.csv), [ma trận](feature-matrix.md), [kiểm thử](testing.md) |

## Nhật ký dài trước CLEANUP-01

Hai README trước dọn chứa hơn7.000 dòng mỗi tệp. Bản gốc nguyên byte của
hai README và hai AGENTS được giữ tại workspace
`CLEANUP_ARCHIVE_20261215/originals`, bên ngoài repository và RuntimeMain.
`manifest.json` ghi đường dẫn gốc, số byte và SHA256 để đối chiếu/khôi phục.
Không sao chép App_Data, secret, SQL, keys hoặc publish vào archive tài liệu.

Repository cũng giữ toàn bộ lịch sử README ở commit tham chiếu. Có thể xem
trực tiếp, không cần thay đổi working tree:

```powershell
git show 627f60f3b4664d9c4122df35f657811f3b5e95a5:README.md
git show 627f60f3b4664d9c4122df35f657811f3b5e95a5:AGENTS.md
```

README mới giữ các anchor cũ đang được các tài liệu trong workspace tham
chiếu. Chúng dẫn tới mục tra cứu này; nội dung quyết định gốc không bị xóa.
AGENTS giữ nguyên toàn bộ nội dung cũ sau phần chỉ dẫn đọc ở đầu tệp.

Các tệp/bằng chứng `.qa`, output và fixture còn lại giữ đúng đường dẫn,
kể cả trial receipt đã lệch hash. Xem lý do không dọn các nhóm chưa đủ
bằng chứng tại [bàn giao CLEANUP-01](cleanup01-handover.md).
