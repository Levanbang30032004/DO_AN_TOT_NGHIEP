# Đối chiếu và chuẩn bị học phần từ sinh viên hiện có — 02/12/2026

## Kết quả hoàn tất theo xác nhận mới nhất

Đã thực hiện đối chiếu chương trình K63 trên database chính, sau khi Native và
Chrome đạt. Không xác nhận đăng ký học phần. Các mục chờ RAM và số liệu main
trước cập nhật phía dưới được giữ để đối chiếu lịch sử.

| Nhóm hồ sơ | Tổng | Đã đối chiếu chương trình | Chưa đối chiếu | Kết quả / nguyên nhân |
| --- | ---: | ---: | ---: | --- |
| K63 | 321 | 321 | 0 | Bổ sung 318 ánh xạ vào chương trình đã duyệt ID 1, giữ nguyên 3 ánh xạ cũ |
| K62 | 16 | 0 | 16 | Chưa có chương trình đã duyệt phù hợp; giữ hồ sơ và trạng thái chưa đối chiếu theo yêu cầu chủ dự án |
| TEST | 2 | 0 | 2 | Giữ nguyên dữ liệu, không đưa vào danh sách đăng ký học phần chính thức |
| **Tổng** | **339** | **321** | **18** | Không xóa hoặc tạo tài khoản/sinh viên |

K63 dùng chương trình CT001 v1 thuộc khóa 0001/K63, ngành ID 1. Giữ nguyên
tín chỉ đã duyệt 4 thực tập / 8 đồ án. 318 sinh viên K63 đạt GPA; ba người chưa
đạt GPA vẫn giữ hồ sơ/ánh xạ, chưa được xác nhận đủ điều kiện tham gia.

Tác vụ vận hành tại workspace `.qa/ProgramMapping` dùng trực tiếp
`TrainingCatalogService` và kho preview hiện hành; không có SQL UPDATE riêng,
không khởi chạy host hoặc worker main. Thực hiện theo ủy quyền chủ dự án qua
tài khoản Admin chủ dự án đang hoạt động; không tạo tài khoản/phiên đăng nhập
hoặc reset mật khẩu. Căn cứ ghi rõ phạm vi xác nhận của chủ dự án ngày
02/12/2026, không giả danh văn bản nhà trường. Preview xác định đúng 318 mới,
3 giữ nguyên, 0 lỗi. Khi áp dụng, kiểm lại fingerprint/IDs, quyền và dữ liệu
trong Serializable; chỉ sửa TrainingProgramVersionId của K63 chưa có ánh xạ.

Đối chiếu thành công toàn bộ 41 bảng (40 nghiệp vụ + sysdiagrams): ngoài cột
ánh xạ được phép và 319 audit mới (318 dòng sinh viên + một biên nhận lô),
mọi dữ liệu khác và toàn bộ audit lịch sử giữ nguyên. Kiểm riêng toàn bộ ánh
xạ trước/sau bảo đảm K62/TEST và ba ánh xạ K63 cũ không đổi. GPA, mã sinh viên,
lớp, ngành, tín chỉ, tài khoản, nhóm, đợt, phiếu và điểm không bị sửa. Schema
verifier nguyên bản đạt trước/sau; giữ 22 trigger và một sequence, không DDL.

Kiểm SELECT sau cập nhật xác nhận 339 sinh viên, 321 đã ánh xạ / 18 chưa ánh
xạ; **đăng ký thực tập = 0, đăng ký khóa luận = 0**. Không tạo/phê duyệt phạm vi
khóa luận hoặc tự tiếp nhận danh sách học phần. Vì chưa có đăng ký chính thức,
trang sinh viên vẫn có thể báo thiếu danh sách học phần theo đợt; đây khác
với việc đã hoàn tất ánh xạ chương trình ở hồ sơ cá nhân.

## Kiểm thử và cách dùng đã hoàn thành

- Build web/Gv08.Checks và tác vụ vận hành: 0 lỗi, 0 cảnh báo. Dùng artifacts
  chung; không đổi package/dependency ứng dụng hoặc schema verifier.
- Native SQL `Gv08.Checks --bulk-students`: **26 đạt, 0 lỗi, 0 bỏ qua**. Tái sử
  dụng DB tổng hợp `DO_AN_STAGE1_TEST_STAGE3_20261128` và fixture có sẵn, không
  reset/seed/tạo DB. Chỉ ghi hai ánh xạ và một đăng ký trên sinh viên tổng hợp
  đã có. Không chạy lại Native này để lấy thêm dữ liệu khi chỉ cần kiểm giao diện.
- Chrome: **35 đạt**, bốn vai trò, tám ảnh (bốn trang × desktop 1440 / mobile
  390). Chọn qua trang, chọn toàn bộ và bỏ chọn, sáu bộ lọc, đổi lọc xóa lựa
  chọn cũ, xác nhận/CSRF phía server, ba vai trò ngoài Admin bị chặn. Không có
  lỗi JavaScript hoặc tràn chiều ngang trang; bảng cuộn bên trong trên mobile.
  Đã sửa ngắt dòng nhãn chọn tất cả trên mobile, hủy kết quả tải cũ khi thay
  bộ lọc trong lúc phân trang và kiểm Chrome lại đạt. Chrome
  chỉ preview và thử POST bị từ chối, không xác nhận nghiệp vụ thành công.
- Đã kiểm ảnh thực tế và sự tồn tại của cả tám ảnh. Đóng riêng Chrome/host
  kiểm thử, xác nhận cổng đóng; giữ phiên website của chủ dự án.
- Không chạy 456 hồi quy/toàn bộ suite; không stage, commit hoặc push.

Admin mở **Khóa và chương trình → Đối chiếu chương trình hàng loạt** để lọc,
chọn và xem trước ánh xạ. Mở **Chuẩn bị danh sách học phần → Chọn sinh viên có
trên hệ thống**, chọn học phần/đợt/phạm vi đúng chương trình và lọc K63. Có thể
chọn tất cả kết quả trên mọi trang rồi xem trước; chỉ nhấn tiếp nhận khi chủ
dự án xác nhận nguồn danh sách cụ thể. Hai đợt khóa luận hiện chưa có phạm vi
chương trình, cần Admin thiết lập từ căn cứ phù hợp trước khi chuẩn bị hợp lệ.
Không dùng hai hồ sơ TEST trong nguồn được xác nhận.

Binary mới ở artifacts đã build/kiểm. Phiên localhost:5107 hiện chạy
`bin/Debug/net10.0` từ trước bản hàng loạt; chủ dự án đã chọn tự khởi động lại
website nên chưa tự thay phiên đó. Sau khi chủ dự án khởi động lại với mã mới,
bộ chọn sẽ có trên giao diện. Ánh xạ K63 đã lưu main, không cần chạy tác vụ
đối chiếu lại khi khởi động website.

RAM đầu lượt 0,39 GiB, đủ kiểm Native 1,36 / Chrome 1,45 GiB; cuối lượt
1,60 GiB. C/F đầu 97,54/45,70 GiB, cuối 97,26/45,28 GiB, giữ trên dự trù 21 GiB.
Không đổi cấu hình SQL hoặc đóng ứng dụng người dùng. Output tác vụ vận hành
và runner hiện giữ trong artifacts chung để đối chiếu; không chép dữ liệu/keys.

Kết quả cục bộ ở workspace `.qa/bulk-students-20261202`: `native.log`,
`browser.json`/`browser.log`, tám PNG, `verification-manifest.json` ràng buộc
hash trước áp dụng, `verification-ui-final.json` ràng buộc bản JS/CSS cuối,
`main-mapping-preview.json`,
`main-mapping-committed.json`, các digest trước/sau và `main-summary.json`.
Các file riêng này không đưa vào Git hoặc tài liệu công khai. Không chạy lại
`apply`: đã commit 318 ánh xạ; preview cũ không khớp trạng thái sau áp dụng.

## Phạm vi đã viết

`/Admin/Training/BulkMapping` dùng `TrainingCatalogService` để lọc sinh viên
theo từ khóa, khóa trong hồ sơ lớp, khoa, ngành, lớp và trạng thái ánh xạ.
Có chọn từng dòng, chọn trang, hoặc chọn tất cả kết quả theo bộ lọc trên mọi
trang và bỏ chọn riêng từng dòng. Đổi bộ lọc xóa lựa chọn cũ, cần tải lại kết quả.

Admin chọn một chương trình đã phê duyệt và nhập căn cứ, rồi xem trước toàn bộ
danh sách trước khi đánh dấu xác nhận. Hệ thống kiểm tài khoản Student hoạt
động, khoa/ngành và khóa của hồ sơ lớp khớp mã hoặc tên khóa chương trình.
Không suy khóa từ mã sinh viên, không tạo chương trình hoặc tín chỉ còn thiếu.
Ánh xạ cùng chương trình được giữ nguyên; ánh xạ khác chặn lưu cả danh sách.
Không có chế độ tự ghi đè. Khi hồ sơ lớp chưa đủ căn cứ phải đối chiếu nguồn
trước, không tự sửa dữ liệu để làm cho kết quả hợp lệ.

`/Admin/CourseEnrollments` có nguồn thứ ba **Chọn sinh viên có trên hệ thống**.
Admin chọn riêng học phần, đợt, phạm vi chương trình đã duyệt và nguồn danh sách.
Bộ chọn dùng cùng sáu bộ lọc và cơ chế chọn qua nhiều trang. Kết quả được đưa qua
`CourseEnrollmentPreparationService` và validator hiện hành; xác nhận tiếp nhận
đi qua `CourseEnrollmentService` và giao dịch Serializable hiện có.

Sinh viên thiếu hoặc thấp GPA vẫn có thể được tiếp nhận nếu dữ liệu đăng ký
hợp lệ và có tên trong nguồn Admin xác nhận; việc tham gia vẫn kiểm GPA hiện
hành. Không yêu cầu tín chỉ tích lũy tối thiểu hoặc xác minh nợ môn. Hai đăng ký
thực tập/khóa luận độc lập. Có tài khoản hoặc có ánh xạ chưa phải có đăng ký
học phần chính thức. Không tự điền căn cứ, GPA, tín chỉ hoặc tự xác nhận main.

## Bảo toàn và xác nhận

- Không thêm DDL, bảng, cột, index hoặc thay schema verifier. Giữ schema hiện
  hành 40 bảng nghiệp vụ + sysdiagrams, 22 trigger, một sequence.
- Xem trước có hạn 15 phút, gắn Admin, danh sách ID cố định và fingerprint hồ
  sơ/chương trình. Khi xác nhận, server kiểm lại quyền, căn cứ, dữ liệu và token
  trong transaction; không mở rộng bộ lọc ở bước lưu. Token đã dùng không lặp lại.
- Ánh xạ mới và căn cứ được ghi append-only vào AuditLogs cùng giao dịch. Không
  thay ánh xạ lịch sử trong CourseEnrollments hoặc kết quả/phiếu đã tồn tại.
- CHECK hiện có của CourseEnrollmentBatches chỉ cho Excel/Manual. Nguồn chọn
  sinh viên được lưu tương thích dưới Manual; audit Stage3.CourseListAccepted
  ghi InputOrigin=Existing và SelectedStudentIds. Không nới CHECK hay verifier.
- Chỉ Admin truy cập danh sách/preview/xác nhận, có anti-forgery. Các vai trò
  Student/Lecturer/Employer không có quyền mới.

## File chính

Service/model: `ExistingStudentQuery.cs`, `ExistingStudentModels.cs`,
`TrainingCatalogService.BulkMapping.cs`, `BulkTrainingMappingStore.cs` và các
service chuẩn bị/tiếp nhận học phần hiện hành tại `Areas/Admin`.
Controller/view tại `Areas/Admin/Controllers`, `Views/TrainingCatalogs`,
`Views/CourseEnrollments`, hai partial `Views/Shared/_ExistingStudent*.cshtml`.
CSS/JS có phạm vi tại `wwwroot/css/student-selection.css`,
`wwwroot/js/student-selection.js`, `wwwroot/js/course-enrollments.js`.

## Nhật ký kiểm trước khi hoàn tất — lịch sử

**Build mới đã đạt 0 lỗi, 0 cảnh báo**, gồm web và Gv08.Checks, chạy tuần tự qua
artifacts chung khi RAM đạt 1,42 GiB; thời gian 2 phút 30,68 giây. Lỗi Razor
`@page` đã sửa thành `@(page)`, GET mở form không còn yêu cầu các trường của
POST trước khi Admin nhập. Các lần bị guard chặn ở lượt trước là lịch sử.
Chưa đủ điều kiện bàn giao sử dụng vì Native SQL và Chrome còn chưa kiểm xong.

Cú pháp JavaScript của bộ chọn, script học phần và runner Chrome đã kiểm đạt;
`git diff --check` không có lỗi khoảng trắng. Đây là kiểm tĩnh, không thay build,
Native SQL hoặc Chrome thực tế. Chưa khởi động lại localhost:5107.

Còn chờ hai bước sau build:

1. Chạy duy nhất `Gv08.Checks --bulk-students` trên
   `DO_AN_STAGE1_TEST_STAGE3_20261128`, dùng fixture GV-07 đã có và sinh viên
   tổng hợp chưa ánh xạ đã có. Không Initialize/reset/seed/tạo DB. Kiểm chọn toàn
   bộ bộ lọc, bỏ chọn, Admin/token, không ghi đè, dữ liệu đổi sau preview, hạn
   token, tiếp nhận GPA thấp/thiếu và giữ GPA/tín chỉ/lớp/số bản ghi cũ.
2. Chrome hai luồng: giữ lựa chọn qua trang, tổng số/bỏ chọn, đổi bộ lọc, preview,
   server từ chối thiếu xác nhận/CSRF, ba vai trò còn lại bị chặn; ảnh 1440/390px.

Runner có guard tại workspace
`F:\DO_AN_TOT_NGHIEP\.qa\bulk-students-20261202\run.ps1`, lần lượt `-Mode build`,
`-Mode native`, `-Mode chrome`. Runner đọc cấu hình cục bộ trong tiến trình và
đổi đích sang database tổng hợp được phép, không in connection string. Bước native
chỉ ghi hai ánh xạ và một đăng ký trên sinh viên tổng hợp đã có; giữ lại để
đối chiếu, không dọn/reset. Nếu native dừng giữa chừng, kiểm log/trạng thái trước
khi chạy tiếp, không tự chạy lại để tạo thêm dữ liệu. Chrome chỉ preview và thử
POST bị từ chối, không xác nhận thành công. Giữ kết quả trong `.qa/test-results`
và ảnh tại thư mục runner; tự đóng riêng host/Chrome kiểm thử khi xong.

Ngưỡng chạy đang giữ RAM khả dụng 1,2 GiB; C/F cần tối thiểu 20 GiB cộng dự trù
1 GiB. Trước lượt build đầu C/F 91,15/45,71 GiB; lượt đo mới nhất 95,78/45,71 GiB,
RAM 0,92 GiB. Không đổi SQL Server, không đóng ứng dụng người dùng. Hai tiến trình
dotnet còn thấy thuộc build host của VS Code, không phải host kiểm thử được tạo
bởi lượt này nên giữ nguyên. Không chạy lại 456 kiểm tra hoặc bộ hồi quy toàn bộ.

Không có lệnh ghi hoặc DDL main trong lượt này, không tạo DB hoặc tài khoản/sinh
viên mới. Chưa chạy native/Chrome nên chưa có ghi fixture của chức năng mới.
Không stage, commit hoặc push. Phần kiểm CV có phạm vi từ lượt trước vẫn chưa
chạy; không dùng kết quả lịch sử của chức năng khác để thay bằng chứng mới.

## Đối chiếu dữ liệu chính theo yêu cầu tiếp — 02/12/2026

Chủ dự án xác nhận tiếp tục giữ GPA từ 2,0/4 và đăng ký học phần chính thức;
yêu cầu hoàn tất hàng loạt theo chương trình/đợt phù hợp. Không thay quy tắc
thành chỉ cần phân công giảng viên, không mở cho mọi sinh viên vào mọi đợt.
Phân công còn phải đúng khoa, đợt, đề tài và các quyền hiện hành.

Đã truy vấn SELECT trực tiếp main, không chạy host/worker hoặc ghi dữ liệu.
Kết quả tổng hợp (không xuất thông tin định danh):

| Khóa trong hồ sơ | Sinh viên | Đã ánh xạ | Đạt GPA | Tài khoản Student hoạt động | Khớp duy nhất chương trình đã duyệt |
| --- | ---: | ---: | ---: | ---: | ---: |
| K63 | 321 | 3 | 318 | 321 | 321 |
| K62 | 16 | 0 | 0 | 16 | 0 |
| TEST | 2 | 0 | 2 | 1 | 0 |

Tổng 339 sinh viên, 336 chưa ánh xạ, 320 đạt GPA. Hai chương trình đã duyệt,
ba phạm vi đều thuộc thực tập; **chưa có đăng ký học phần nào** cho thực tập
hoặc khóa luận. Hai đợt khóa luận (ID 1 đang thực hiện, ID 2 bản nháp) đều
chưa có phạm vi chương trình. Đợt 1 có hai thành viên hoạt động, không dùng
thông tin nhóm để tự khẳng định đăng ký học phần.

K63 khớp chương trình ID 1, mã CT001 v1, khóa 0001/K63, ngành ID 1; nguồn tín
chỉ hiện có là thực tập 4, đồ án 8. Đây là dữ liệu đã duyệt đang có, không phải
tín chỉ được đặt mới. Chương trình ID 2 cũng mã CT001 v1 nhưng khác khóa nên
không dùng thay thế chỉ vì mã/tín chỉ giống nhau.

Phần chuẩn bị xác định 318 ánh xạ K63 mới, giữ nguyên ba ánh xạ đã có. Sau đó
cần xác nhận phạm vi chương trình đúng đợt khóa luận và tiếp nhận danh sách
theo căn cứ hợp lệ qua dịch vụ hiện hành. Đăng ký có thể giữ cả ba K63 GPA
chưa đạt; ba người này vẫn chưa đủ điều kiện tham gia. Không sửa GPA, kích hoạt
tài khoản, mở lại đợt hoặc tự thay lịch để đạt điều kiện. Với K62 và hai hồ sơ
mang nhãn TEST, đang chờ chủ dự án xác định chương trình/khóa đúng và căn cứ;
không tự gán sang K63 hoặc xóa hồ sơ.

Chưa áp dụng bất kỳ thay đổi nào lên main: còn phải kiểm Native/Chrome của
luồng mới trước khi dùng để ghi dữ liệu thật. Các lần chạy Native sau build
bị guard chặn trước runner ở RAM 0,91, 0,49 rồi 0,37 GiB; không có giao dịch thử
nào chạy trên main hoặc database tổng hợp. C/F cuối 97,54/45,70 GiB.
Script đối chiếu chỉ đọc `F:\DO_AN_TOT_NGHIEP\.qa\bulk-students-20261202\inspect-main.ps1`
và `main-summary.json` giữ số tổng hợp để tiếp tục, không chứa mật khẩu hoặc
danh sách cá nhân. `native.log` ghi guard, không phải kết quả test đạt.
