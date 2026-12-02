# Kiểm hiện trạng và chuẩn bị nghiệm thu hệ thống — 02/12/2026

Đây là checkpoint của yêu cầu kiểm toàn bộ hệ thống, không phải biên bản nghiệm
thu hoàn thành. Main là dữ liệu đang vận hành đã được chủ dự án xác nhận. Các
lịch mới dưới đây là đề xuất kiểm thử của chủ dự án, chưa phải lịch nhà trường.

## Hiện trạng và kết quả đã thực hiện

**Cập nhật mới nhất theo câu trả lời tiếp theo của chủ dự án:** đã lưu thêm
gia hạn thực tập #5 đến **05/12/2026 23:59 (UTC+7)** bằng biểu mẫu Admin, sau
snapshot/bản sao mã hóa. Kiểm sau ghi đạt: đúng một audit mới; chỉ hạn #5 đổi,
mọi mốc khác/trạng thái, sinh viên/GPA, khóa/chương trình/scope, danh sách học
phần, tin tuyển/ứng tuyển/phân công/nhật ký/báo cáo/phiếu giữ nguyên. Bằng
chứng `extension-before.json`, `extension-after.json`, `extension-browser.json`.

Căn cứ do chủ dự án cung cấp sau đó được giới hạn rõ **kiểm thử và trình
diễn trên môi trường kiểm thử**, không phải nguồn đăng ký chính thức của nhà
trường. Vì vậy **không tiếp nhận hai danh sách 321 K63 trên main**; giữ
CourseEnrollments/Batches=0. Không chuyển hồ sơ sinh viên thật sang fixture.
Các phần “hạn #5 chưa lưu” bên dưới là checkpoint trước phê duyệt gia hạn.

Đã soạn đầy đủ [22 đề tài minh họa](demo-thesis-topics-20261202.md), kèm
[JSON nguồn có kiểm giới hạn trường](demo-thesis-topics-20261202.json). Có
đề tài xây dựng website quản lý thực tập và khóa luận; đủ mô tả/mục tiêu/yêu
cầu/công nghệ. Chưa gán giảng viên, chưa nhập đề tài hoặc quota trên main.
Định mức đề xuất: 20 sinh viên/giảng viên/học phần; tối đa năm nhóm có tối
đa bốn sinh viên, phân biệt StudentLimit, MaxThesisQuota và MaxGroupCount.

Kiểm chỉ đọc DB tổng hợp dùng chung: **14 giảng viên, 235 sinh viên**, rải
nhiều khoa, tối đa hai giảng viên/khoa; hai đợt Draft hiện có không cùng khoa
với giảng viên để bắt đầu đề xuất. Không đủ mô hình 22/321, không tự tạo tài
khoản hoặc sao chép dữ liệu main. Đã hỏi chủ dự án chọn giữ mẫu sẵn có hay
cho phép bổ sung tài khoản/đợt tổng hợp; chưa thực hiện khi chưa có trả lời.

**GV-08 trên fixture cũ chưa đạt luồng Chrome mới:** dừng ở kiểm đầu tiên vì
kết quả hai sinh viên tổng hợp đang `Cần đối chiếu`, chưa phải công bố hiện
hành. Chẩn đoán Chrome chỉ đọc mở được hai trang, thấy hai điểm học phần có
biên nhận nhưng phiên bản tổng hợp không khớp nguồn hiện tại. Chưa kết luận
lỗi mã hay dữ liệu; không reset, tự sửa/thu hồi/công bố lại để làm kiểm đạt.
Đã thêm `Gv08.Checks --source-diff` để so từng trường giữa nguồn/biên nhận,
chỉ đọc và in đường dẫn trường khác biệt. Build công cụ đầu báo sai phạm vi
hằng private Published; đã sửa về action chính xác `GV08.Published.v1`.
**Chưa build/chạy bản công cụ sửa** vì RAM còn **0,76–0,79 GiB**, dưới ngưỡng
1,2; đây là bước kiểm bị chặn còn lại. Không ảnh hưởng binary web đã kiểm.
C/F cuối **93,00/45,27 GiB**. Các host kiểm tạm đã đóng, giữ web main chạy.

**Cập nhật sau xác nhận chủ dự án:** đã áp dụng qua Chrome biểu mẫu Admin
lịch khóa luận #2 và hai phạm vi chương trình #1: **thực tập #5 → scope #9**,
**khóa luận #2 → scope #10**. Phạm vi #8 vẫn nguyên. Sau ghi đã kiểm hash:
Students, TrainingCohorts, TrainingProgramVersions, CourseEnrollments,
CourseEnrollmentBatches, InternshipRounds, các phạm vi cũ và khóa luận #1
không thay đổi. CourseEnrollments/Batches vẫn 0. Có snapshot và bản sao mã hóa
bản ghi liên quan trước ghi ở workspace `.qa/system-acceptance-20261202`.

Đã xuất và kiểm hai Excel xem trước: mỗi học phần **321 mã riêng biệt, 321
dòng không lỗi ánh xạ, 318 đạt GPA, ba thiếu GPA**. Không phải ba trường hợp
GPA dưới 2; không tự điền GPA. K62/TEST không thuộc hai tập lựa chọn. Hai
file `K63_321_XEM_TRUOC_Internship_CHUA_TIEP_NHAN.xlsx` và
`K63_321_XEM_TRUOC_Thesis_CHUA_TIEP_NHAN.xlsx` lưu cục bộ tại workspace
`.qa/system-acceptance-20261202`, ngoài Git. Chờ chủ dự án xem và xác nhận
căn cứ danh sách trước khi tiếp nhận. Preview gắn Admin và hết hạn sau 15
phút/thay bằng preview mới; không dùng link preview cũ làm tài liệu lâu dài.

Đã hoàn thiện chức năng `/Admin/InternshipRounds/AdjustSchedule/5`, build
0 lỗi/cảnh báo, **35/35 kiểm TestServer SQLite RAM đạt**: quyền/CSRF, lịch
không hợp lệ, audit JSON trước/sau, phiên bản cũ kể cả đổi rồi khôi phục lịch,
rollback khi audit thất bại, đợt đóng, giữ hạn tin tuyển/quota. List/Edit và
SetStatus dùng phiên bản có revision audit để vô hiệu hóa biểu mẫu trạng thái
cũ. Không đổi schema. Main #5 **vẫn hạn 02/12/2026 11:42**; biểu mẫu đề xuất
05/12/2026 23:59 đã chụp nhưng chưa lưu, chờ xác nhận áp dụng riêng.

Kiểm Chrome mới: **30/30** picker/scope trên fixture tổng hợp cũ; **87** mục
đăng nhập/menu/quyền/mobile trên web thật; **19** kiểm chỉ đọc/preview hai
danh sách và lịch mới đạt, không lỗi JS. Lượt áp dụng ban đầu báo 12 lỗi vì
runner chặn nhầm POST thương lượng SignalR; không phải lỗi JS ứng dụng. Đã
đổi sang runner đọc/preview riêng, cho endpoint SignalR và chặn tuyệt đối ghi
lịch/scope/tiếp nhận; không chạy lặp script ghi. Kiểm CV còn dang dở đã xong:
**33/33**, SQLite RAM/TestServer, không ghi SQL main. Chưa nghiệm thu toàn bộ
luồng có ghi qua bốn vai trò, chưa đủ dữ liệu đề tài/quota/phiếu/hội đồng.

Kiểm Chrome thao tác lịch trên host RAM đã đạt **15/15**: lưu có xác nhận,
giữ Open, thời gian đúng, biểu mẫu cũ 409, lịch sai 422/giữ dữ liệu, mobile và
bốn vai trò. Host/cổng đã đóng. Ảnh có tiền tố `TEST_`, không phải thao tác
lưu lịch trên main. MainReadOnly sau triển khai đạt **22/22**: fingerprint
schema đầy đủ, trang/quyền bốn vai trò, biểu mẫu lịch mới; interceptor chỉ cho
SELECT, không thêm audit. Baseline 366 users/22 lecturers phản ánh đúng việc
xóa giảng viên trùng đã được chủ dự án duyệt, không nới schema verifier.

Website 5107 từng chưa hoạt động sau thông báo restart; đã khởi chạy từ DLL
artifacts đúng content root khi cổng trống, không dừng tiến trình người dùng.
PID do lượt này tạo được lưu workspace `website-process.json`; Login GET 200,
giao diện lịch mới xác nhận đúng bản đã nạp. C/F cuối **93,21/45,28 GiB**, RAM
**1,99 GiB** trước chuẩn bị MainReadOnly, **1,32 GiB** khi bắt đầu chạy;
không sửa SQL/đồng hồ hoặc tạo/reset DB.

Các phần “dự kiến/chưa ghi” bên dưới giữ làm đối chiếu trước/sau; trạng thái
cập nhật ở đầu mục này được ưu tiên.

Snapshot main lúc 15:04 giờ Việt Nam: 40 bảng nghiệp vụ, 369 cột nghiệp vụ,
22 trigger, một sequence và sysdiagrams. 339 sinh viên: 321 K63 đã ánh xạ vào
chương trình #1 (0001/K63), 16 K62 chưa ánh xạ và hai hồ sơ TEST giữ nguyên.
318/321 K63 đạt GPA 2,0–4,0; ba trường hợp còn lại được giữ trong danh sách
đối chiếu, không cấp quyền tham gia. Không tự sửa GPA hoặc tín chỉ.

Tài khoản theo vai trò: Admin 2/2 hoạt động, Student 339/338, Lecturer 22/22,
Employer 3/3. Ba doanh nghiệp đã Approved. Có 15 lớp, bốn ngành, ba khoa,
hai học kỳ, ba khóa đào tạo, hai phiên bản chương trình đã Approved.
Chương trình #1 đã kiểm lại: 4 tín chỉ thực tập, 8 tín chỉ khóa luận, có
SourceReference hiện hữu; không tạo/thay thế căn cứ hoặc tín chỉ.

Main chưa có CourseEnrollmentBatch/CourseEnrollment, đề tài khóa luận,
mốc/báo cáo khóa luận, hội đồng/lịch bảo vệ, phiếu hoặc điểm công bố. Có hai
nhóm Forming, hai thành viên Active. Thực tập đã có hai vị trí Approved, hai
hồ sơ ứng tuyển, một phân bổ Active, hai nhật ký, bốn báo cáo và hai phản hồi.
Không suy ra những bản ghi này thuộc đợt #5 hoặc phù hợp quy trình mới chỉ từ
tổng số; phải kiểm liên kết trước khi tái sử dụng.

Phạm vi #8 của thực tập #5 dùng chương trình #2 (KDT001), khớp 0 K63. Phạm vi
#2/#3 khớp 321 K63 nhưng thuộc đợt khác đã đóng; không thể dùng thay. Chưa có
phạm vi khóa luận. Bằng chứng tổng hợp chỉ đọc lưu ngoài Git tại
`F:\DO_AN_TOT_NGHIEP\.qa\system-acceptance-20261202\main-inventory.json`.

## Nội dung dự kiến để chủ dự án duyệt trước khi ghi main

### Khóa luận #2

Tên: **Báo Cáo Đồ Án Tốt Nghiệp Năm 2026-2**, trạng thái Bản nháp, tối đa bốn
thành viên/nhóm. Dùng chức năng `/Admin/ThesisRounds/AdjustSchedule/2`, kiểm
phiên bản hiện hành, lý do, xác nhận và ghi lịch trước/sau vào AuditLogs.

| Mốc (UTC+7) | Hiện tại | Đề xuất của chủ dự án |
|---|---|---|
| Hạn đề xuất | 01/12/2026 16:25 | 03/12/2026 12:00 |
| Bắt đầu đăng ký | 01/12/2026 16:26 | 03/12/2026 14:00 |
| Kết thúc đăng ký | 02/12/2026 17:27 | 05/12/2026 23:59 |
| Ngày bảo vệ | 17/12/2026 | 17/12/2026, giữ nguyên |

Giá trị UTC dự kiến lưu lần lượt: 03/12 05:00, 03/12 07:00, 05/12 16:59.
Ngày bảo vệ là DateOnly. Lý do theo chủ dự án: “thời hạn đề xuất cũ đã hết,
cần thiết lập lại lịch để kiểm thử đầy đủ quy trình nghiệp vụ”. Lịch đề xuất
đạt thứ tự hạn đề xuất ≤ bắt đầu < kết thúc; bảo vệ sau ngày kết thúc đăng ký.
Chưa ghi lịch, không tự mở đợt hoặc thay đợt #1.

### Thực tập #5

Tên: **Báo Cáo Đồ Án Tốt Nghiệp Năm 2026**, trạng thái Mở đăng ký. Lịch hiện
tại: đăng ký 01/12/2026 23:42–02/12/2026 11:42 (UTC+7), thực tập
03/12/2026–14/02/2027. Đề xuất kết thúc đăng ký **05/12/2026 23:59**, tương
ứng UTC 05/12/2026 16:59; các mốc khác giữ nguyên nếu được duyệt.

**Chức năng hiện có chưa cho sửa lịch đợt thực tập Open.** EditAsync và
SaveAsync đều chỉ cho Draft. Không dùng SQL trực tiếp hoặc quay ngược trạng
thái để vượt ràng buộc. Quy tắc lịch hiện hành cho phép đăng ký chồng một
phần thời gian thực tập, miễn không sau ngày kết thúc thực tập; đề xuất này
không buộc đổi ngày 03/12. Cách xử lý an toàn được đề nghị là chức năng riêng
Admin điều chỉnh/gia hạn đợt chưa đóng, có xác nhận, lý do, kiểm phiên bản và
lịch sử append-only; cần chủ dự án chấp thuận mở rộng nghiệp vụ này trước khi
triển khai, kiểm trên DB tổng hợp rồi mới trình duyệt thay đổi main.

### Phạm vi và danh sách

Chuẩn bị thêm phạm vi chương trình **#1 / khóa 0001/K63** cho thực tập #5 và
khóa luận #2; không xóa/ghi đè phạm vi #8, không tạo chương trình trùng. Chưa
ghi hai phạm vi trong checkpoint này. Cần kiểm căn cứ hiện có và trình rõ
SourceReference trước khi phê duyệt, không diễn giải lịch kiểm thử thành văn
bản chính thức của trường.

Danh sách dự kiến cho mỗi học phần: **321 K63 / chương trình #1**, trong đó
318 đạt GPA và ba cần kiểm GPA; loại khỏi lựa chọn 16 K62 và hai TEST nhưng
giữ hồ sơ. Đây là tập sinh viên chuẩn bị, chưa là danh sách đăng ký được tiếp
nhận. Sau khi có phạm vi đúng sẽ dùng chức năng xem trước thật, chủ dự án kiểm
danh sách/căn cứ và xác nhận riêng trước POST tiếp nhận.

## Bảng theo dõi từng giai đoạn

Kết quả dưới đây phân biệt kiểm dữ liệu/mã với kiểm browser. Chưa ghi nhận
đạt luồng thực tế khi chưa thao tác được. Các URL dùng tiền tố
`http://localhost:5107`.

| STT | Chức năng | Vai trò | Đường dẫn | Dữ liệu đã thiết lập | Kết quả kiểm thử lượt này | Lỗi còn tồn tại / chờ |
|---|---|---|---|---|---|---|
| 1 | Đăng nhập, dashboard, hồ sơ, cấp tài khoản, Excel, duyệt doanh nghiệp, mật khẩu/quyền | Cả bốn | `/Account/Login`, `/Account/Profile`, `/Admin/Accounts`, `/Admin/Students/Import` | Dùng lại tài khoản đã được phép; không cấp/reset thử trên main | Chrome menu/đăng nhập/quyền/mobile nằm trong **87 mục đạt**; MainReadOnly 22/22; không lỗi JS | Chưa kiểm lại thao tác cấp/đổi/khôi phục có ghi, không chạy lại toàn bộ hồi quy |
| 2 | Khoa/ngành/lớp/học kỳ, khóa/chương trình/tín chỉ, đối chiếu hàng loạt | Admin | `/Admin/Catalogs`, `/Admin/Training`, `/Admin/Training/BulkMapping` | 321 K63 thuộc chương trình #1; 18 hồ sơ khác giữ nguyên | Đã kiểm thống kê main/ID; đối chiếu có bằng chứng lượt trước | Kiểm lại browser chưa chạy; K62 thiếu căn cứ |
| 3 | Phạm vi, chọn toàn bộ theo bộ lọc, xem trước/tiếp nhận, điều kiện học vụ | Admin/Student | `/Admin/CourseEnrollments?module=Internship&roundId=5`, `/Admin/CourseEnrollments?module=Thesis&roundId=2` | Đã thêm scope #9/#10, mỗi preview đúng 321 K63, 318 đạt GPA, ba thiếu; 0 lỗi ánh xạ | Native picker 13/13 + scope 13/13; Chrome fixture 30/30, đọc/preview main 19/19 đạt | Căn cứ mới chỉ cho kiểm thử; không tiếp nhận main. DB test chưa đủ 321 hồ sơ tổng hợp |
| 4 | Định mức, phân công thủ công/tự động, xem danh sách hướng dẫn | Admin/Lecturer/Student | `/Admin/Supervision`, `/Lecturer/Supervision`, `/Student/Supervision` | Main 22 giảng viên giữ nguyên; phương án demo 20 sinh viên/học phần đã có | Menu live đọc được, chưa xác nhận phân công | DB test 14 giảng viên nhiều khoa; chờ quyết định quy mô, không tự tạo tài khoản |
| 5 | Tuyển dụng → CV/ứng tuyển → tiếp nhận/phân bổ → nhật ký/báo cáo/thẩm định | Cả bốn | `/Admin/InternshipRounds`, `/Admin/InternshipRounds/AdjustSchedule/5`, `/Student/Internships`, `/Student/Cv`, `/Employer/Internships`, `/Lecturer/Internships` | Đã gia hạn #5 đến 05/12 23:59 sau phê duyệt, giữ mốc khác; chức năng Open đã triển khai | Lịch 35 TestServer + 15 Chrome; áp dụng main năm kiểm và hash bảo toàn đạt; CV 33 TestServer | Chưa UI toàn luồng; danh sách/căn cứ mới chỉ kiểm thử, DB tổng hợp cần quyết định quy mô |
| 6 | Đề tài → nhóm/nguyện vọng → phân bổ → báo cáo nhóm → thẩm định | Admin/Lecturer/Student | `/Admin/ThesisRounds`, `/Lecturer/ThesisTopics`, `/Student/ThesisGroups`, `/Student/Thesis`, `/Admin/ThesisWorkflow` | Đã lưu lịch #2 theo duyệt, giữ Draft/4 thành viên; scope #10 đã có | Kiểm UI thời gian lưu đúng và bảo toàn #1/dữ liệu cũ đạt | Chờ đề tài, quota, danh sách học phần và các mốc/nội dung; chưa UI toàn luồng |
| 7 | GV-06: phiếu độc lập, chính sách 50/50, công bố/thu hồi | Cả bốn | `/Admin/InternshipGrading`, `/Student/Results` | Mẫu/tiêu chí hiện có; chưa có phiếu/điểm main | Chưa kiểm lượt này | Cần nguồn chính sách/phiếu/đánh giá thật hoặc kiểm trên fixture cũ |
| 8 | GV-07: hội đồng, lịch, doanh nghiệp, ba phiếu, biên nhận/công bố | Cả bốn | `/Admin/ThesisDefense`, `/Admin/ThesisDefense/Grading`, `/Student/Defense` | Chưa có hội đồng, lịch hoặc phiếu main | Chưa kiểm lượt này | Cần thành viên/lịch/trọng số/biên bản; không tự đặt |
| 9 | GV-08: tổng hợp theo tín chỉ, công bố/thu hồi/lịch sử/Excel | Admin/Student | `/Admin/CombinedResults`, `/Student/CombinedResults` | Không tạo điểm main; dùng fixture cũ | Chrome dừng ở kiểm đầu vì nguồn tổng hợp cần đối chiếu; hai trang chẩn đoán chỉ đọc mở được, MainReadOnly 22/22 | Chưa đạt luồng dương; source-diff đã sửa lỗi build công cụ nhưng RAM chặn build/chạy lại |
| 10 | Thông báo, realtime, lọc/phân trang, thống kê, tệp, audit, mobile | Cả bốn | `/Notifications`, các trang nghiệp vụ trong bảng | 1.673 thông báo tại snapshot; tệp/keys giữ nguyên | Chưa kiểm browser lượt này | Cần đo UI/quyền/thời gian thực, không suy từ số lượng bản ghi |

Các đường dẫn nghiệp vụ sẽ tiếp tục được đối chiếu với route/controller khi
kiểm browser; không coi URL trong bảng là một kết quả HTTP đã đạt.

## Bản sửa picker và bước tiếp tục

- Course candidates và AllMatching được ràng buộc server vào ProgramVersionId
  lấy từ ScopeId đúng học phần/đợt, Approved, khóa hoạt động, cùng khoa. Không
  tin ProgramVersionId từ client. Giữ lọc học vụ ở validator, không loại GPA
  thấp khỏi danh sách nguồn. Mapping hàng loạt dùng chung helper vẫn giữ phạm
  vi cũ, không bị ép theo một scope học phần.
- Không chọn scope thì danh sách rỗng; đổi round/scope xóa lựa chọn, hủy request
  cũ và tải lại. Excel/Manual vẫn hiển thị lỗi phạm vi để người dùng xử lý.
- Đã kiểm cú pháp hai JS và diff whitespace. `Gv08.Checks --course-picker`
  chỉ đọc/preview dùng fixture sẵn có: **13/13 đạt**; kiểm scope trực tiếp liên
  quan **13/13 đạt**. Không chạy lại 456 hồi quy.
- RAM đầu 0,64–1,14 GiB từng chặn build/Chrome; sau tăng 2,16 GiB đã build
  web/Gv08 đạt **0 lỗi, 0 cảnh báo**. C/F khoảng 93,22/45,28 GiB. Chrome live
  chạy sau khi đo RAM 1,92 GiB, C/F 93,21/45,28 GiB.
- Dùng lại runner/fixture `.qa/test-results/gv07-20261130/fixture.json` trong
  DB tổng hợp, không reset hoặc tạo DB. Runner mới chuẩn bị ở workspace
  `.qa/system-acceptance-20261202`; thông tin đăng nhập chỉ đi qua stdin bộ
  nhớ từ kho DPAPI được phép, không ghi log/file. Ảnh thực tế sau khi kiểm sẽ
  ở `ANH_BAO_CAO/Nghiem_Thu_20261202`: đã có 12 ảnh (desktop live 1920×1080,
  mobile và một ảnh thao tác RAM có tiền tố TEST); đã xem trực tiếp bốn
  dashboard, hai preview, lịch thực tập desktop/mobile. Dùng các tài khoản
  cục bộ đã được phép mang nhãn
  TEST hiện hữu; không tạo tài khoản hoặc fixture main mới. Không dùng các
  ảnh/tài khoản này làm bằng chứng 321 K63 đã đăng ký chính thức.
- Đã ghi đúng lịch #2 và scope #9/#10 sau duyệt; kiểm bảo toàn đã đạt. Chưa
  tiếp nhận học phần hoặc lưu hạn #5. Website đã khởi chạy bản artifacts khi
  không có phiên/cổng đang chạy. Không SQL DDL, không đổi đồng hồ, không stage/
  commit/push. Chờ các câu hỏi nghiệp vụ giai đoạn 3–6 đã gửi; tiếp tục từ
  snapshot/fixture/log hiện có, không lặp thao tác main đã hoàn tất.
