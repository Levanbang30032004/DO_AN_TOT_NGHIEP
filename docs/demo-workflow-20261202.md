# Bộ trình diễn bốn vai trò — 02/12/2026

> **Trạng thái mới nhất: đã gỡ host demo 5117 theo yêu cầu chủ dự án.**
> Đã dọn binary AcceptanceDemo, giữ mã nguồn chức năng, DB kiểm thử dùng chung
> và bằng chứng lịch sử. Các bước/URL bên dưới ghi lại kiểm thử đã hoàn tất,
> không phải hướng dẫn mở lại demo. Website chính tiếp tục ở cổng 5107.

Chủ dự án đã chọn phương án bổ sung tài khoản/hồ sơ/đợt tổng hợp trong
`DO_AN_STAGE1_TEST_STAGE3_20261128`. Xác nhận này thay trạng thái chờ quyết định
ở các checkpoint trước. Tái sử dụng hồ sơ phù hợp; không sao chép 321 K63 thật,
không sửa GPA/khoa/ánh xạ của fixture cũ, không tạo/reset/initialize database.
Quy mô dưới đây là tập trình diễn cùng khoa, không phải tổng số bản ghi database.

## Trải nghiệm tại máy

- Địa chỉ host riêng: `http://localhost:5117/_demo`, chỉ loopback. Đã mở từ
  binary AcceptanceDemo mới; kết quả Chrome cuối xem ở đầu hai README.
- Tài khoản bốn vai trò: workbook cục bộ ngoài Git,
  `.qa/test-results/acceptance-demo-20261202/TAI_KHOAN_KIEM_THU_RIENG.xlsx`
  tại Git root. Không chép mật khẩu vào README, source hoặc dịch vụ ngoài.
- Giữ website main ở cổng 5107. Bản sửa mới dùng trong host demo; không tự dừng
  hoặc khởi động lại main để nạp binary mới.
- Cookie Session/Antiforgery, keys, avatar, CV/báo cáo, DevMail và draft store
  tách khỏi main. Đường dẫn email kiểm thử trỏ về 5117; không gửi SMTP thật.
- Trang `/_demo` có các mốc TimeProvider. Chỉ Admin đã đăng nhập và có CSRF hợp lệ
  mới đổi mốc; đổi mốc không tự tạo hồ sơ hoặc chuyển trạng thái nghiệp vụ.
  Không đổi đồng hồ Windows/SQL Server. Mốc 20/12 dùng xem kết quả mẫu hoàn tất.
- Kiểm quyền mốc dùng endpoint 204 trong riêng assembly test host, qua cookie
  middleware và vai trò Admin hiện hành; không phụ thuộc tải thống kê dashboard.
- [Hướng dẫn tài khoản mẫu và đường dẫn từng giai đoạn](demo-user-guide-20261202.md).

## Dữ liệu và các bước đã thực hiện

| Phần | Kết quả trong DB tổng hợp |
| --- | --- |
| Quy mô | 22 Lecturer, 321 Student cùng khoa/chương trình; 318 GPA đạt, ba thiếu GPA giữ nguyên |
| Tiếp nhận | 321 đăng ký thực tập và 321 đăng ký khóa luận qua preview/confirm service |
| Định mức | Tối đa 20 sinh viên/GV/học phần; hạn mức nhóm cũ giữ nguyên, GV mới tối đa năm nhóm |
| Phân công | 318 sinh viên mỗi học phần có GVHD; ba thiếu GPA không được phân công |
| Đề tài | 22 đề xuất Lecturer đã được Admin duyệt, tối đa năm nhóm/đề tài, bốn thành viên/nhóm |
| Nhóm | 84 nhóm, 318 thành viên; tạo nhóm → mời → thành viên chấp nhận → đại diện lưu nguyện vọng |
| Ghép | 84 nhóm chốt đúng một đề tài; giữ GVHD học phần, bỏ nguyện vọng không khớp; preview lặp giữ kết quả |
| Thực tập | Một tiếp nhận qua tuyển dụng, 317 phân bổ nhà trường được Employer tiếp nhận; 318 placement Active |
| Hồ sơ ứng tuyển | Có CV mặc định PDF, ứng tuyển, tiếp nhận và ví dụ từ chối có lý do; không reset mật khẩu cũ |
| Báo cáo mẫu | Một nhóm bốn SV, ba mốc; một đại diện nộp báo cáo chung, mốc cuối có source ZIP, GVHD duyệt và thẩm định |
| Thực tập mẫu | Bốn hồ sơ độc lập đủ các tuần nhật ký xác nhận, đề cương/giữa kỳ/cuối kỳ được duyệt, có thẩm định |
| Điểm | Bốn SV có hai điểm học phần độc lập và biên nhận tổng hợp theo tín chỉ đúng chương trình |
| Lịch sử | Minh họa thu hồi tổng hợp; thu hồi/thay biên nhận nguồn làm ẩn tổng hợp; đối chiếu, preview và xác nhận lại; giữ archive |

Đợt tổng hợp: thực tập **#207**, khóa luận **#108**, scope **#220/#221**,
chương trình fixture đã duyệt **#92**. Đây không phải đợt main #5/#2 hoặc chương
trình main #1. Hạn mức nhóm của một GV fixture nhỏ hơn 20/4: đã cân bằng riêng
phân công mới trước khi lập nhóm, không nâng quota/hồ sơ hoặc thay phân công cũ.

Chỉ nhóm mẫu có đủ báo cáo/phiếu/kết quả. Các nhóm khác vẫn là ví dụ đang thực
hiện/còn thiếu nội dung; không mô tả 318 sinh viên đều đã hoàn tất hoặc đã tốt nghiệp.
Các báo cáo khóa luận mẫu ghi nhận nộp muộn theo mốc kiểm thử, không xóa dấu muộn.

Thực tập dùng chính sách 50/50 xác nhận riêng cho đợt mới. Khóa luận dùng
**30% GVHD + 20% doanh nghiệp + 50% hội đồng**, mang nhãn **KIỂM THỬ**, không phải
quy định nhà trường. Mỗi sinh viên có phiếu riêng; phiếu hội đồng của hai người
chấm độc lập, người được chỉ định nhập kết quả theo biên bản minh họa, không tự
lấy trung bình. Có thành phần điểm 0 hợp lệ. Không kế thừa điểm giữa học phần.

## Lỗi đã xử lý và guard giữ lại

1. Preview cache phân công/phân bổ từng hết hạn ngay khi TimeProvider khác giờ
   hệ thống. Cache lưu thời hạn tương đối, kiểm hết hạn bằng TimeProvider và xóa
   token đã hết hạn; giữ kiểm chủ sở hữu/replay.
2. Trigger SQL chặn AssignedAt/AllocatedAt trong tương lai. Giữ trigger và schema;
   chỉnh riêng lịch đăng ký của hai đợt tổng hợp qua service Admin với lý do,
   version và audit. Phân công/tiếp nhận dùng mốc hiện tại, bước tương lai khác
   dùng TimeProvider. Không áp dụng lịch này lên main.
3. Nhóm tự nhận GVHD từ GV-03 từng bị chặn lưu nguyện vọng và bị bỏ qua khi ghép.
   Cho phép phân công ban đầu khớp toàn bộ enrollment, giữ điều kiện nhóm chưa
   chốt/chưa có phản biện; ghép chỉ nhận đề tài đúng GVHD và không đếm tải nhóm
   hiện hữu hai lần. Phân công đã chốt vẫn được giữ.
4. Hai biên nhận GV08 cũ bị Review chỉ vì mô tả trọng số `17,5%` khác `17.5%`.
   Giữ nhãn lịch sử khi đúng ReceiptId và Version của điểm nguồn vẫn được xác
   minh, đồng thời kiểm snapshot gốc. Các ID, điểm, chương trình, enrollment,
   biên nhận và version khác vẫn được đối chiếu đầy đủ. Hai fixture cũ trở lại
   Published bằng đọc, không sửa/thu hồi/công bố lại chúng.
5. Danh sách chấm thực tập gọi tính đơn/thẩm định cho từng hồ sơ trước phân
   trang, khiến Chrome timeout 120 giây với 318 placement. Đã đọc chung
   slot, phiếu, chính sách và snapshot thẩm định qua các service hiện có;
   vẫn đối chiếu fingerprint, phiếu và biên nhận, giữ toàn bộ bộ lọc/thống kê.
   Dashboard tiếp tục timeout ở truy vấn biên nhận GV05 theo từng hồ sơ;
   đã đọc chung biên nhận mới nhất cho danh sách, giữ fingerprint/thứ tự.
   Kiểm đọc native 18/18: bốn hồ sơ công bố và một chưa hoàn tất khớp đầy đủ
   kết quả đơn, trang hai và lọc Published đúng; bốn điểm khóa luận và tổng
   hợp vẫn được công bố hợp lệ. Lượt đo danh sách 4,68 giây;
   không thay schema, timeout SQL hoặc dữ liệu để làm nhanh.

Một lần SELECT bị timeout trong bước tổng hợp mẫu; không chỉnh SQL Server,
timeout hoặc reset dữ liệu. Tiếp tục từ trạng thái đã lưu đạt. Factory SQLite
con của hồi quy ghép nhóm đã được tách cấu hình Stage3 khỏi main cục bộ; lỗi
khởi tạo trước đó không được tính là ca nghiệp vụ đạt.

## Kiểm tra và bằng chứng

- Build web/Gv08/ThesisWorkflow: 0 lỗi, 0 cảnh báo ở lượt cuối đã chạy.
- Cache: **8/8**; hồi quy ghép tự động SQLite RAM/TestServer: **63/63**.
- Bất biến SQL tổng hợp: **12/12**, bao gồm 321/318/3, quota, nhóm, placement
  và bốn nguồn công bố. Full schema verifier đạt; hash 40 bảng fixture cũ giữ
  nguyên sau mỗi giai đoạn. Không DDL, stage, commit hoặc push.
- Source-diff chỉ đọc hai biên nhận GV08 cũ: Published, không còn ChangedPaths.
  Kiểm thay biên nhận nguồn trên mẫu mới xác nhận điểm tổng hợp vẫn bị ẩn đúng.
- Chrome bàn giao: **76/76** trên host thật, bốn vai trò, cookie tách biệt,
  CSRF/quyền, export, kết quả riêng từng sinh viên, mobile 390px; không lỗi JS.
  Riêng danh sách điểm khóa luận **5/5**, 318 thành viên, 20 dòng/trang;
  lượt đo **44,55 giây**, còn chậm khi đối chiếu toàn danh sách. Chín PNG thật
  đã mở kiểm nội dung/nhãn TEST, không có mật khẩu.
  Kiểm browser đọc/kết quả/quyền không thay cho việc bấm toàn bộ biểu mẫu có ghi.
- MainReadOnly sau sửa luồng đọc: **22/22**, full fingerprint giữ nguyên,
  không thêm audit/đăng ký học phần; SQL interceptor chỉ cho SELECT.
- Checkpoint, verification, tài khoản và file mẫu ở Git root
  `.qa/test-results/acceptance-demo-20261202`; log runner ở workspace
  `.qa/system-acceptance-20261202`; ảnh có tiền tố `TEST_DEMO_` trong
  `ANH_BAO_CAO/Nghiem_Thu_20261202`. Không đưa các tài khoản/tệp vào Git.

Mỗi build/kiểm đều đo RAM/C/F, RAM tối thiểu 1,2 GiB và ổ đĩa ít nhất 20 GiB
cộng dự trù. Chạy tuần tự, dùng artifacts chung. Dung lượng và kết quả Chrome
cuối cùng được ghi trong hai README; không chạy lại toàn bộ 456 hồi quy.

## File mã liên quan và tiếp tục

- `tests/Gv08.Checks/Demo/`: runner có checkpoint cho từng giai đoạn, host riêng,
  clock, bảo toàn, báo cáo, điểm, thu hồi và kiểm bất biến.
- `Areas/Admin/Services/SupervisionPreviewStore.cs`,
  `Features/Internship/Services/InternshipAllocationStore.cs`: cache có TimeProvider.
- `Features/Thesis/Services/{ThesisWorkflowSupport,ThesisRegistrationService,ThesisMatchingService}.cs`:
  nối phân công học phần với nguyện vọng/ghép.
- `Features/Evaluation/Services/CombinedResultService.Source.cs`: nhãn lịch sử
  không làm thay căn cứ của đúng biên nhận điểm nguồn.
- `Features/Evaluation/Services/{FinalResultService,InternshipGradingService}.cs`:
  đọc chung các nguồn tính danh sách thực tập, giữ cách tính đơn khi xác nhận.
- `Features/Shared/Services/ExecutionProgressService*.cs`: đọc biên nhận thẩm
  định theo danh sách, không thay fingerprint/nội dung thẩm định.
- `tests/Gv08.Checks/Demo/{DemoGradingRead,DemoAccessController}.cs`: so sánh
  kết quả đọc với tính đơn và kiểm quyền điều khiển thời gian riêng test host.
- `tests/ThesisWorkflow.Checks/AutomaticMatching.cs`: Stage3 tắt rõ cho factory SQLite con.

Runner workspace `run-demo.ps1 -Mode Stage -Stage <tên>` dùng các bước
`enrollments`, `supervision`, `topics`, `registration`, `groups`, `internships`,
`matching`, `reports`, `grades`, `history`, `source-revalidation`, `verify`.
`grading-read` chỉ so sánh danh sách với tính đơn và ghi kết quả cục bộ;
không cập nhật dữ liệu nghiệp vụ.
Không chạy lại `Prepare`, reset/seed hoặc sửa fixture để làm kiểm đạt. Bước đã
xong được giữ bằng checkpoint; `verify` chỉ đối chiếu trạng thái và ghi log cục bộ.
Chủ dự án tự trải nghiệm/nghiệm thu; kết quả này không thay căn cứ học vụ hoặc
quy định chính thức và không cho tiếp nhận danh sách minh họa trên main.
