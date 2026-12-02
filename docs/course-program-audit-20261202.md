# Đối chiếu chương trình sinh viên với phạm vi đợt — 02/12/2026

Kiểm trực tiếp database chính `DO_AN_TOT_NGHIEP` lúc **14:49 ngày 02/12/2026,
giờ Việt Nam**. Phạm vi lượt này chỉ kiểm tra và báo cáo theo yêu cầu chủ dự
án; không sửa ứng dụng, dữ liệu hoặc xác nhận đăng ký học phần.

## Kết luận

**321/321 K63 đã ánh xạ vào TrainingProgramVersionId = 1**, khóa `0001/K63`.
**Phạm vi #8 của đợt thực tập #5 đang mở dùng ProgramVersionId = 2**, khóa
`KDT001`. Đối chiếu từng K63 với phạm vi #8 cho thấy cả 321 đều lệch ID phiên
bản và mã khóa. Đây là căn cứ gây đúng hai lỗi WrongProgram và WrongCohort.

Cả hai chương trình cùng mã `CT001`, version hiển thị `v1`, cùng tên, ngành
và tín chỉ, nhưng **khác ProgramVersionId và CohortId**. Không thể coi hai bản
ghi là một hoặc thay bằng so sánh tên/mã CT001. Chưa có căn cứ kết luận phải
xóa chương trình nào; lượt kiểm này không xóa hoặc thay dữ liệu.

Trạng thái mới đã có phạm vi #8; kết quả “đợt #5 chưa có phạm vi” ở các lượt
trước là số liệu trước khi phạm vi này xuất hiện, không phải số liệu hiện tại.

## 1. Students và TrainingProgramVersions

| Nhóm hồ sơ | TrainingProgramVersionId | Chương trình | CohortId / mã khóa | Số sinh viên |
| --- | ---: | --- | --- | ---: |
| K63 | 1 | CT001 v1 | 2 / 0001 (K63) | 321 |
| K62 | NULL | Chưa ánh xạ | Chưa có chương trình gắn hồ sơ | 16 |
| TEST | NULL | Chưa ánh xạ | Chưa có chương trình gắn hồ sơ | 2 |
| **Tổng** | | | | **339** |

- Chương trình ID **1**: Approved, có người/thời điểm phê duyệt, khóa hoạt
  động, ngành 1/khoa 1, thực tập 4 tín chỉ, đồ án 8 tín chỉ; có 321 sinh viên.
- Chương trình ID **2**: Approved, có người/thời điểm phê duyệt, khóa hoạt
  động, ngành 1/khoa 1, cũng thực tập 4/đồ án 8 tín chỉ; có **0 sinh viên**.
  Chương trình này thuộc CohortId 3 / KDT001, tên khóa “Báo Cáo Đồ Án Tốt
  Nghiệp Năm 2026”, không phải bản ghi khóa K63.
- K63 chưa ánh xạ: **0**. Chưa ánh xạ toàn hệ thống: **18**. Không đọc hoặc
  thay GPA để biến các trường hợp lệch chương trình thành hợp lệ.

## 2. TrainingCohorts

| CohortId | CohortCode | CohortName | Hoạt động | Số chương trình | Sinh viên đã ánh xạ |
| ---: | --- | --- | --- | ---: | ---: |
| 1 | 0002 | K62 | Có | 0 | 0 |
| 2 | 0001 | K63 | Có | 1 | 321 |
| 3 | KDT001 | Báo Cáo Đồ Án Tốt Nghiệp Năm 2026 | Có | 1 | 0 |

Lớp ghi CohortYear K63 được dùng khi lọc hồ sơ. Validator đăng ký học phần
đọc mã khóa đã xác nhận từ chương trình mà sinh viên đang ánh xạ, rồi đối
chiếu với khóa chương trình của phạm vi. Hai nguồn này có mục đích khác nhau;
lọc theo CohortYear không tự sửa hoặc xác nhận mã khóa của scope.

## 3. RoundTrainingScopes

| ScopeId | Học phần | RoundId | Trạng thái đợt | ProgramVersionId | Mã khóa | Khớp chương trình + khóa | Khớp cả ngành/khoa |
| ---: | --- | ---: | --- | ---: | --- | ---: | ---: |
| 1 | Thực tập | 3 | Closed | 2 | KDT001 | 0 | 0 |
| 2 | Thực tập | 4 | Closed | 1 | 0001 | 321 | 321 |
| 3 | Thực tập | 2 | Closed | 1 | 0001 | 321 | 321 |
| 8 | Thực tập | 5 | Open | 2 | KDT001 | 0 | 0 |

Đã đối chiếu **339 sinh viên × 4 phạm vi = 1.356 cặp**, gồm **1.284 cặp K63**.
Kết quả kiểm từng sinh viên K63: chỉ có một giá trị StudentProgramVersionId
là 1; đối với phạm vi #8, 321/321 có ProgramMatches=0 và CohortMatches=0.
18 chưa ánh xạ có lỗi thiếu căn cứ chương trình/khóa, không nhập chung vào
số 321 lỗi lệch ID của K63.

Cả bốn phạm vi hiện có đều thuộc thực tập, chương trình Approved/khóa hoạt
động và có xác nhận phạm vi. Chưa có scope khóa luận. Đợt #2 và #3 có cùng
tên với #5; #4 có hậu tố -3. Số lượng khớp ở hai đợt đã đóng **không phải**
khuyến nghị chuyển sang đợt cũ hoặc xác nhận đăng ký. “Khớp” trong bảng chỉ
là khớp phạm vi dữ liệu, chưa kiểm/khẳng định đủ GPA, thời gian hoặc phân công.

Tổng CourseEnrollments lúc kiểm: **0**; mỗi scope có 0 đăng ký đã lưu.

## 4. Nguồn phát sinh hai lỗi

`CourseEnrollmentPreparationService.Official.cs` lấy chương trình/khóa của
scope theo ScopeId, và chương trình/khóa của từng Students theo ánh xạ hiện
có. `CourseEnrollmentPreviewValidator.cs` kiểm:

```text
Student.ProgramVersionId != Scope.ProgramVersionId -> WrongProgram
Student.ConfirmedCohortCode không thuộc Scope.CohortCodes -> WrongCohort
```

Với phạm vi #8:

```text
K63: Students.TrainingProgramVersionId = 1
     TrainingProgramVersions[1].CohortId = 2
     TrainingCohorts[2].CohortCode = 0001

Scope #8: RoundTrainingScopes.ProgramVersionId = 2
          TrainingProgramVersions[2].CohortId = 3
          TrainingCohorts[3].CohortCode = KDT001

1 != 2, và 0001 != KDT001 -> đồng thời hai lỗi cho toàn bộ 321 K63.
```

Điều kiện hiện tại phát hiện đúng sự lệch dữ liệu. Không có bằng chứng lỗi
ánh xạ K63 bị mất hoặc cần bỏ qua điều kiện để tiếp nhận. Lọc K63 chỉ loại
18 hồ sơ ngoài khóa, **không giải quyết** sai ProgramVersionId của scope #8.

## 5. Kiểm chức năng lọc/chọn tất cả

Đã đọc và đối chiếu mã nguồn hiện hành, lưu hash tệp đã đọc. Kết luận này
dựa trên mã và tập dữ liệu SELECT, không phải lượt Chrome mới hoặc thao tác
xác nhận thử trên main.

| Thành phần | Hiện trạng |
| --- | --- |
| `ExistingStudentFilter` | Có từ khóa, khóa hồ sơ lớp, khoa, ngành, lớp, trạng thái đã/chưa ánh xạ. **Không có ScopeId hoặc bộ lọc ProgramVersionId.** |
| `ExistingStudentQuery.Query` | Áp dụng sáu bộ lọc trên Students/Class; **không ràng buộc chương trình sinh viên bằng chương trình scope**. Mapped chỉ kiểm khác NULL. |
| `Candidates` endpoint | Chỉ nhận `Selection.Filter` và page, không nhận học phần/đợt/phạm vi. |
| `ResolveAsync` / AllMatching | Đọc toàn bộ Query, không Skip/Take 20, trừ ExcludedIds; cơ chế chọn qua mọi trang đúng với bộ lọc sinh viên đã nhập. |
| Chưa lọc sinh viên | Chọn tất cả bao gồm 339 hồ sơ, kể cả 18 chưa ánh xạ. |
| Lọc K63 hoặc Mapped | Chọn tất cả trả 321 sinh viên chương trình ID 1; khi scope #8/ID 2 được chọn vẫn đưa 321 người này sang đối chiếu và báo lỗi. |
| `course-enrollments.js` | Đổi đợt tải lại danh sách scope; không lọc lại bộ chọn sinh viên theo chương trình scope, không xóa lựa chọn sinh viên khi scope đổi. |
| `student-selection.js` | Đổi sáu bộ lọc sinh viên xóa lựa chọn và buộc tải lại; không đăng ký sự kiện đổi ScopeId/RoundId nên không xử lý việc đổi phạm vi. |
| Bước Preview | Resolve danh sách trước, Evaluate với scope sau; validator chặn sai dữ liệu, không âm thầm loại sinh viên không phù hợp. |

Vì vậy: **“chọn tất cả theo bộ lọc sinh viên” có trong mã; “chọn tất cả sinh
viên phù hợp với phạm vi chương trình đang chọn” chưa được tích hợp.** Việc
sửa dropdown chỉ hiện phạm vi đúng đợt ở lượt trước giải quyết nhầm đợt,
chưa giải quyết sự phù hợp chương trình của danh sách sinh viên.

Tham chiếu: `Areas/Admin/Services/ExistingStudentQuery.cs`,
`ViewModels/ExistingStudentModels.cs`, `Controllers/CourseEnrollmentsController.cs`,
`Services/CourseEnrollmentPreparationService*.cs`,
`Services/CourseEnrollmentPreviewValidator.cs`,
`Views/Shared/_ExistingStudentPicker.cshtml`,
`wwwroot/js/student-selection.js`, `wwwroot/js/course-enrollments.js`.

## 6. Giới hạn và bảo toàn

Lượt này chỉ SELECT vào bốn bảng được yêu cầu và các bảng tham chiếu lớp,
ngành, đợt/CourseEnrollments để thống kê. Connection ApplicationIntent ReadOnly,
script từ chối command không bắt đầu SELECT. Đọc trong RepeatableRead, giải
phóng giao dịch đọc trước khi tổng hợp trong bộ nhớ; không DML/DDL, không
ngắt session hoặc sửa cấu hình SQL. Hash trước/sau đồng nhất trên các trường
Students cần đối chiếu (gồm GPA/mã/lớp/ánh xạ/tín chỉ tích lũy) và toàn bộ ba
bảng TrainingCohorts, TrainingProgramVersions, RoundTrainingScopes. Số bản ghi
giữ 339 / 3 / 2 / 4 tương ứng.

Các lần đọc trước có lỗi định dạng kết quả script hoặc timeout; không dùng
số liệu chưa hoàn tất để kết luận. Đã chuyển từ truy vấn ghép tất cả cặp SQL
sang đọc hai tập tham chiếu rồi so sánh ID từng cặp trong bộ nhớ. Lượt cuối
hoàn tất và đã kiểm CSV 1.356 cặp, đủ từng K63; không tăng timeout hoặc nới guard.

Bằng chứng riêng: workspace `.qa/course-program-audit-20261202/summary.json`,
`source-manifest.json` và `private/student-scope-comparison.csv` (hạn chế quyền,
chỉ có ID nội bộ/khóa/lớp/chương trình và các cờ khớp; không có họ tên, email,
mật khẩu hoặc điểm). Không đưa file riêng vào Git. Không build hoặc chạy lại
kiểm có ghi/main login. RAM đo 0,74 rồi 0,66 GiB, C/F 93,23/45,28 GiB.

Không sửa dữ liệu hoặc mã ứng dụng, không xóa chương trình, thay GPA, bỏ điều
kiện hoặc xác nhận học phần; không stage/commit/push. Hướng xử lý cần được
duyệt ở lượt sau: đối chiếu phạm vi đợt #5 với chương trình #1 của K63 và bổ
sung bộ lọc/chọn sinh viên có nhận biết chương trình scope, giữ kiểm tra phía
server và lịch sử. Chưa thực hiện các thay đổi đó.
