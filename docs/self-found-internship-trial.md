# Thực tập tự tìm trên môi trường thử

Sinh viên tự tìm đơn vị thực tập ngoài hệ thống, khai hồ sơ và gửi nhà trường xét duyệt. Sau phê duyệt, hệ thống tạo nơi thực tập chính thức, giữ GVHD của học phần và mở luồng nhật ký, báo cáo, thẩm định và điểm thực tập hiện có. Doanh nghiệp nhận mẫu phiếu, ký xác nhận và chuyển lại sinh viên để nộp.

## Mở website thử

- URL cục bộ [Đăng nhập](http://localhost:7187/Account/Login).
- Từ workspace, chạy `.\source\DoAnTotNghiep\scripts\start-self-found-internship-trial.ps1`.
- Phiên thử dùng Debug, ASP.NET Core Development, `DO_AN_STAGE1_TEST_SELF_FOUND_20261219` và kho `.qa/self-found-internship/runtime`. Launcher yêu cầu RAM trống từ 1,8 GiB, dung lượng và dấu vân tay SQL đúng.
- Tài khoản giả có địa chỉ `self-found-*@example.invalid`. Thông tin đăng nhập cục bộ nằm trong `.qa/self-found-internship/evidence/fixture-private.json`, ngoài Git.
- Để build từ workspace, chạy `dotnet restore .\source\DoAnTotNghiep\DoAnTotNghiep.csproj --artifacts-path .\.qa\self-found-internship\build` rồi `dotnet build .\source\DoAnTotNghiep\DoAnTotNghiep.csproj --no-restore -c Debug --artifacts-path .\.qa\self-found-internship\build`.

## Thao tác theo vai trò

1. **Student.** Vào **Thực tập chuyên ngành → Đăng ký nơi thực tập tự tìm**, chọn đợt, khai nơi thực tập và người hướng dẫn tại doanh nghiệp. Có thể xem trước, lưu nháp hoặc gửi duyệt với giấy tiếp nhận và cam kết. Hồ sơ cần bổ sung cho phép thay tệp và gửi lại. Sau phê duyệt, mở nơi thực tập chính thức để nộp nhật ký và báo cáo. Tải mẫu phiếu doanh nghiệp đang hoạt động, gửi doanh nghiệp ký rồi nộp lại bản PDF hoặc ảnh.
2. **Admin.** Vào **Xét duyệt nơi thực tập tự tìm**, lọc hồ sơ và tải minh chứng. Khi cần bổ sung hoặc từ chối, ghi lý do. Khi phê duyệt, xác nhận tạo nơi thực tập chính thức. Mở **Phiếu đánh giá doanh nghiệp** để đối chiếu bản ký, yêu cầu nộp lại hoặc nhập điểm từng tiêu chí sau thẩm định GV-05. Công bố trong quy trình điểm thực tập hiện có.
3. **Lecturer.** Vào **Sinh viên thực tập tự tìm**, mở hồ sơ của sinh viên được phân công. Đối chiếu nhật ký có minh chứng được doanh nghiệp xác nhận, duyệt báo cáo và thẩm định trên trang tiến độ. Chấm phiếu GVHD theo quy trình hiện hành.

Trong bản thử, sinh viên được gửi hồ sơ khi đợt đã đến thời điểm nhận đăng ký, còn trạng thái Open/InProgress và chưa hết ngày thực tập. Ngày khai báo phải nằm trong lịch đợt. Cách áp dụng cửa sổ này cần được chốt khi duyệt triển khai chính thức.

## Lưu trữ và phạm vi triển khai

- `SelfFoundInternshipRequests` lưu hồ sơ hiện hành, khóa phiên bản `rowversion` và liên kết nơi thực tập đã tạo. `SelfFoundInternshipEvents` lưu phiên bản, trạng thái, người xử lý, thời gian và căn cứ đối chiếu. Hai bảng chỉ có trong bản sao SQL biệt lập.
- `InternshipPlacements` dùng các trường doanh nghiệp ngoài sẵn có. Hồ sơ đã duyệt được nhận diện qua liên kết duy nhất từ hồ sơ tự tìm. `CompanyId`, `ApplicationId` và `PositionId` để trống. Giao dịch duyệt dùng khóa phân bổ chung, kiểm lại học phần/GPA/GVHD, xung đột và phiên bản trước khi tạo nơi thực tập.
- Tệp đặt ngoài `wwwroot`, được kiểm tra định dạng, dung lượng và quyền đọc. Lịch sử giữ khóa tệp của từng phiên bản. Phiếu điểm dùng `Evaluations` và `EvaluationScores` hiện có, liên kết tới sự kiện nhập hộ. Admin là người nhập, phiếu ký là nguồn doanh nghiệp.
- Nguyện vọng và ứng tuyển đang xử lý được báo riêng. Ứng tuyển chưa kết thúc chặn phê duyệt. Nếu một phương án phân bổ xem trước đã có sinh viên đó, giao diện cảnh báo phải lập lại phương án sau khi nơi tự tìm được duyệt. Kiểm tra vị trí chính thức hiện có và chỉ mục SQL tiếp tục chặn chốt trùng từ các luồng khác.
- Dùng thông báo trong ứng dụng và cơ chế phát thông báo sau giao dịch. Email và nhắc hạn của host thử được tắt. Các cổng 5107 và 7176 dùng cấu hình và schema riêng đang có.

## Bằng chứng

Ảnh Chrome, tệp Excel đã đọc lại và biên nhận đối chiếu SQL nằm trong `.qa/self-found-internship/evidence`. Bộ kiểm tại [tests/SelfFoundInternship.Checks](../tests/SelfFoundInternship.Checks). DDL thử tại [self-found-internship-trial.sql](../database/deployment/self-found-internship-trial.sql).

### Kết quả từng ca trên đợt giả #220

| # | Trường hợp | Kết quả |
|---|---|---|
| 1 | Sinh viên lưu bản nháp | PASS. SQL có hồ sơ và sự kiện lưu, chưa có nơi thực tập. |
| 2 | Gửi hồ sơ hợp lệ | PASS qua Chrome. |
| 3 | Thiếu trường bắt buộc | PASS. Server trả 422. |
| 4 | Thiếu giấy xác nhận | PASS. Server trả 422 và nêu lý do. |
| 5 | Tệp giả dạng PDF | PASS. Server từ chối theo nội dung tệp. |
| 6 | Ngày ngoài lịch hoặc sai thứ tự | PASS cho trường hợp ngày ngoài lịch. Logic thứ tự dùng cùng validation. |
| 7 | Sinh viên chưa đăng ký học phần | PASS. Không mở được biểu mẫu cho đợt. |
| 8 | Sinh viên đã có nơi thực tập | PASS cho hồ sơ tự tìm đã duyệt. |
| 9 | Hồ sơ đang xử lý trùng đợt | PASS. Server trả 409. |
| 10 | Admin xem và tải minh chứng | PASS. Bytes PDF tải lại khớp tệp nộp. |
| 11 | Admin yêu cầu bổ sung | PASS. Sinh viên đọc được lý do. |
| 12 | Sinh viên bổ sung và gửi lại | PASS. Các sự kiện và tệp cũ còn liên kết. |
| 13 | Admin từ chối | PASS. SQL giữ hồ sơ #2 ở Rejected và không có nơi thực tập. |
| 14 | Admin phê duyệt | PASS. Hồ sơ #1 tạo nơi thực tập #359 với CompanyId và ApplicationId để trống. |
| 15 | Hai phê duyệt đồng thời | PASS. Một yêu cầu thành công, một trả 409. |
| 16 | Xung đột với phân bổ theo nguyện vọng 1–N | PASS cho phương án phân bổ thủ công loại sinh viên đã có nơi tự tìm. CHƯA KIỂM THỬ qua FIXLAB-06 vì guard của workflow chỉ nhận DB tổng hợp được duyệt trước. |
| 17 | Xung đột với ứng tuyển trực tiếp | PASS. Admin nhận cảnh báo và phê duyệt bị chặn khi hồ sơ ứng tuyển vẫn Pending. |
| 18 | Giữ nguyên GVHD | PASS. Nơi thực tập #359 lưu GVHD #994 từ học phần. |
| 19 | Nộp nhật ký sau phê duyệt | PASS qua Chrome và xuất hiện trong tiến độ. |
| 20 | Nộp báo cáo | PASS cả đề cương, giữa kỳ và cuối kỳ. |
| 21 | GVHD xem tiến độ | PASS, bao gồm đối chiếu nhật ký và thẩm định. |
| 22 | Giảng viên ngoài phạm vi | PASS. Trả 404. |
| 23 | Sinh viên khác xem hồ sơ | PASS. Trả 404. |
| 24 | Sinh viên nộp phiếu doanh nghiệp | PASS. Đọc nội dung mẫu XLSX, nộp PDF và Admin đọc được. |
| 25 | Admin nhập điểm theo phiếu | PASS. Phiếu ký và người nhập hộ được liên kết. |
| 26 | Student truy cập thao tác nhập điểm | PASS. Tuyến chỉ cho Admin. |
| 27 | Tổng kết 50/50 | PASS. Điểm doanh nghiệp 8 và GVHD 9 cho 8,50; sinh viên thấy sau công bố và sau restart. |
| 28 | Dashboard và báo cáo | PASS. Thống kê tự tìm xuất hiện từ SQL trên cả hai trang. |
| 29 | Xuất Excel | PASS. Đọc worksheet lọc một hồ sơ được một dòng dữ liệu, đúng mã sinh viên và không có ô công thức. |
| 30 | Thông báo | PASS. Sinh viên thấy thông báo xét duyệt qua Chrome sau restart. |
| 31 | Bảo toàn dữ liệu | PASS. Đối chiếu mã băm bản ghi trước/sau trên bản sao; main 40 bảng, 369 cột, 22 trigger, 1 sequence, 318 phân công. |
| 32 | Hồi quy ứng tuyển | PASS cho xem hồ sơ ứng tuyển đang chờ. CHƯA KIỂM THỬ một lượt tuyển mới từ gửi đến Employer tiếp nhận. |
| 33 | Hồi quy phân bổ theo nguyện vọng | CHƯA KIỂM THỬ qua FIXLAB-06 trên host này. |
| 34 | Hồi quy chấm điểm Employer có tài khoản | CHƯA KIỂM THỬ luồng chấm mới của Employer. Luồng tự tìm đã kiểm riêng. |
| 35 | Chrome desktop và điện thoại | PASS tại 1440, 1366 và 390 px. Kiểm chiều rộng trang ở 390 px. |

Các ca 16, 32, 33 và 34 được bổ sung trong lượt chuẩn hóa chính thức, trên đợt giả #223 và #224. Xem [kết quả hồi quy trước khi chuyển phiên](self-found-internship-deployment.md#hồi-quy-trước-khi-chuyển-phiên).

Thu hồi bản nháp cũng đã kiểm trên hồ sơ #3. SQL lưu trạng thái Withdrawn và giữ hai sự kiện.

### Tệp triển khai

- Hồ sơ, xét duyệt, nhật ký ngoại tuyến và phiếu ký nằm trong các lớp `SelfFoundInternshipService*`, `SelfFoundInternshipsController*`, `SelfFoundInternshipModels.cs` và thư mục Razor `Features/Internship/Views/SelfFound`. CSS nằm tại `wwwroot/css/self-found-internship.css`.
- Tích hợp gồm `InternshipPlacementService.cs`, `InternshipViewModels.cs`, `Placement.cshtml`, `PrivateInternshipFiles.cs`, `InternshipAllocationStore.cs`, `InternshipPreferenceStore.cs`, `ExecutionProgressService.Rows.cs`, `FinalResultService.cs`, `FinalResultViewModels.cs`, `EvaluationFilesController.cs`.
- Thống kê và điều hướng gồm `InternshipPlacementSummary.cs`, `AdminReportingService.cs`, `DashboardService.Workspace.cs`, `WorkspaceNavigation.cs`, `_DashboardSidebar.cshtml` và `_WorkspaceBreadcrumb.cshtml`.
- Phạm vi thử và dữ liệu gồm `Program.cs`, các phần `DoAnDbContext.cs`, `DoAnDbContext.Management.cs`, `DoAnDbContext.Stage3.cs`, `DoAnDbContext.SelfFoundInternship.cs`, `Stage3SchemaVerifier.cs`, script SQL bổ sung, launcher và bộ kiểm nêu trên.
