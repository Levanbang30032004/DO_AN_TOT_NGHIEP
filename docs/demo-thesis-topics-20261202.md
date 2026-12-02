# Danh sách 22 đề tài minh họa — 02/12/2026

<!-- demo-topics-applied:start -->
**Cập nhật sau xác nhận bổ sung:** cả 22 nội dung đã được Lecturer đề xuất và
Admin duyệt trong đợt tổng hợp #108 của DB kiểm thử dùng chung. Đã ghép 84
nhóm/318 sinh viên, giữ ba thiếu GPA ngoài luồng tham gia. Không ghi đề tài
hoặc quota main. JSON bên cạnh vẫn là template nội dung không cố định ID;
ánh xạ thực tế và tài khoản nằm trong checkpoint cục bộ ngoài Git.
Xem [bộ demo và kết quả kiểm](demo-workflow-20261202.md). Các đoạn “chưa gán/
chờ bổ sung” phía dưới ghi lại thời điểm soạn bản thảo, không còn là trạng
thái triển khai mới nhất.
<!-- demo-topics-applied:end -->

Nội dung minh họa được chủ dự án cho phép soạn ngày 02/12/2026; chưa ghi main; chưa gán giảng viên hoặc đợt.

Các mã DEMO chỉ để tra cứu tài liệu, không phải mã đề tài chính thức. Không tạo tài khoản, đợt hoặc đề tài main khi tạo tài liệu này. Chỉ gán LecturerId/ThesisRoundId sau khi kiểm khoa, chuyên môn, tài khoản hoạt động và thời gian đề xuất.

## Định mức và phạm vi kiểm thử

Đề xuất 20 sinh viên/giảng viên/học phần theo yêu cầu chủ dự án. `RoundLecturerQuotas.StudentLimit` đếm sinh viên; `Lecturers.MaxThesisQuota` đếm nhóm trong từng đợt; `ThesisTopics.MaxGroupCount` đếm nhóm nhận đề tài, không phải sinh viên. Không đặt MaxThesisQuota=20 chỉ vì giới hạn sinh viên là 20.

Với nhóm tối đa bốn sinh viên, đề xuất kiểm thử tối đa năm nhóm/giảng viên và năm nhóm/đề tài. Đây là giới hạn minh họa để 5 × 4 không vượt 20, chưa ghi cấu hình. Kiểm thêm tải nhóm đã có, tải sinh viên, khoa và nguyện vọng. Chia nhóm nhỏ hơn bốn không mặc nhiên được nhận thêm nhóm ngoài giới hạn. Không nâng/ghi đè hạn mức đang dùng mà chưa kiểm ảnh hưởng.

DB tổng hợp hiện có 14 giảng viên, 235 sinh viên nhiều khoa, tối đa hai giảng viên/khoa; không có đợt Draft phù hợp với hồ sơ giảng viên. Main có 22 giảng viên và 321 K63 nhưng không chuyển dữ liệu thật sang fixture. Chờ quyết định về quy mô kiểm thử/tài khoản tổng hợp còn thiếu; không bịa rằng đã đề xuất 22 đề tài qua website.

Luồng dự kiến: Lecturer tạo đề xuất → Admin duyệt trước lúc đăng ký → mở đợt đúng thời điểm → nhóm tối đa bốn thành viên có học vụ hợp lệ → đại diện đăng ký nguyện vọng → Admin xem trước ghép → xác nhận. Dùng TimeProvider của host kiểm thử cho thời điểm tương lai; giữ nguyên đồng hồ hệ điều hành và guard nghiệp vụ.

## 1. Xây dựng website quản lý thực tập và khóa luận tốt nghiệp

Mã minh họa: DEMO-01. Nhóm chuyên môn dự kiến: Phát triển web, phân tích nghiệp vụ, cơ sở dữ liệu.

Quản lý hai học phần độc lập từ học vụ, phân công đến báo cáo và kết quả theo tín chỉ. Mục tiêu: Xây dựng quy trình thống nhất cho Admin, sinh viên, giảng viên và doanh nghiệp; truy vết được căn cứ học vụ và lịch sử điểm.

Yêu cầu: Tài khoản; chương trình và danh sách học phần; tuyển dụng/CV; nhóm/nguyện vọng; tiến độ; phiếu độc lập; công bố/thu hồi. Điểm thiếu không thành 0; dùng tín chỉ đúng phiên bản.

Công nghệ dự kiến: ASP.NET Core MVC; C#; SQL Server; Entity Framework Core; Bootstrap; SignalR.

Giảng viên/đợt: chưa gán; tối đa bốn sinh viên/nhóm; đề xuất tối đa năm nhóm/đề tài, kiểm đồng thời định mức nhóm và sinh viên của giảng viên.

## 2. Xây dựng hệ thống quản lý học liệu và bài tập trực tuyến

Mã minh họa: DEMO-02. Nhóm chuyên môn dự kiến: Web, công nghệ giáo dục, cơ sở dữ liệu.

Cung cấp kho học liệu theo lớp và quy trình giao, nộp, phản hồi bài tập. Mục tiêu: Giảm thất lạc học liệu và bảo toàn phiên bản bài nộp; giúp giảng viên theo dõi đúng lớp mình phụ trách.

Yêu cầu: Phân quyền giảng viên/sinh viên/quản trị; học phần/lớp; hạn nộp; phiên bản bài làm; nhận xét; tìm kiếm; báo cáo và kiểm soát tải tệp.

Công nghệ dự kiến: ASP.NET Core MVC; SQL Server; Bootstrap; thư viện xuất Excel hiện có.

Giảng viên/đợt: chưa gán; tối đa bốn sinh viên/nhóm; đề xuất tối đa năm nhóm/đề tài, kiểm đồng thời định mức nhóm và sinh viên của giảng viên.

## 3. Xây dựng website đặt lịch khám cho phòng khám

Mã minh họa: DEMO-03. Nhóm chuyên môn dự kiến: Web, quy trình nghiệp vụ, bảo mật.

Mô phỏng tiếp nhận lịch hẹn và điều phối khung giờ tại phòng khám. Mục tiêu: Tránh đặt trùng giờ và hỗ trợ thay đổi lịch có thông báo; không triển khai chẩn đoán hoặc tư vấn điều trị.

Yêu cầu: Danh mục chuyên khoa và bác sĩ minh họa; lịch làm việc; đặt/hủy/đổi hẹn; chống vượt số chỗ; thông báo; nhật ký thao tác. Chỉ dùng dữ liệu giả.

Công nghệ dự kiến: ASP.NET Core MVC; SQL Server; giao dịch cơ sở dữ liệu; SignalR.

Giảng viên/đợt: chưa gán; tối đa bốn sinh viên/nhóm; đề xuất tối đa năm nhóm/đề tài, kiểm đồng thời định mức nhóm và sinh viên của giảng viên.

## 4. Xây dựng hệ thống quản lý mượn trả thư viện

Mã minh họa: DEMO-04. Nhóm chuyên môn dự kiến: Cơ sở dữ liệu, web, tìm kiếm.

Theo dõi đầu sách, bản sách, đặt trước, mượn và trả trong thư viện. Mục tiêu: Kiểm soát số bản sẵn có và lịch sử lưu thông, cung cấp tra cứu nhanh cho bạn đọc.

Yêu cầu: Danh mục/ấn bản/bản sách; thẻ bạn đọc; đặt trước; duyệt mượn; trả/gia hạn; quá hạn; kiểm kê; báo cáo và phân quyền thủ thư.

Công nghệ dự kiến: ASP.NET Core MVC; SQL Server; tìm kiếm theo chỉ mục; Bootstrap.

Giảng viên/đợt: chưa gán; tối đa bốn sinh viên/nhóm; đề xuất tối đa năm nhóm/đề tài, kiểm đồng thời định mức nhóm và sinh viên của giảng viên.

## 5. Xây dựng website quản lý thiết bị và phòng thí nghiệm

Mã minh họa: DEMO-05. Nhóm chuyên môn dự kiến: Web, quản trị tài sản, cơ sở dữ liệu.

Quản lý vòng đời thiết bị và lịch sử dụng phòng thí nghiệm. Mục tiêu: Giảm trùng lịch và theo dõi trách nhiệm bàn giao, hỏng hóc, bảo trì theo từng thiết bị.

Yêu cầu: Mã tài sản; đặt phòng/thiết bị; phê duyệt; bàn giao; báo hỏng; bảo trì; kiểm kê; minh chứng và lịch sử không ghi đè.

Công nghệ dự kiến: ASP.NET Core MVC; SQL Server; Bootstrap; biểu đồ thống kê.

Giảng viên/đợt: chưa gán; tối đa bốn sinh viên/nhóm; đề xuất tối đa năm nhóm/đề tài, kiểm đồng thời định mức nhóm và sinh viên của giảng viên.

## 6. Xây dựng hệ thống quản lý đăng ký ký túc xá

Mã minh họa: DEMO-06. Nhóm chuyên môn dự kiến: Web, quản lý quy trình, giao dịch.

Mô phỏng đăng ký chỗ ở, xét duyệt và quản lý phòng tại ký túc xá. Mục tiêu: Bảo đảm không cấp chỗ trùng hoặc vượt sức chứa, lưu được lịch sử chuyển phòng.

Yêu cầu: Khu/tầng/phòng; hồ sơ đăng ký minh họa; xét duyệt; nhận/trả/chuyển phòng; kiểm tra chỗ trống trong transaction; thông báo và báo cáo.

Công nghệ dự kiến: ASP.NET Core MVC; SQL Server; Entity Framework Core; Bootstrap.

Giảng viên/đợt: chưa gán; tối đa bốn sinh viên/nhóm; đề xuất tối đa năm nhóm/đề tài, kiểm đồng thời định mức nhóm và sinh viên của giảng viên.

## 7. Xây dựng website tiếp nhận và xét duyệt hồ sơ tuyển sinh

Mã minh họa: DEMO-07. Nhóm chuyên môn dự kiến: Web, xử lý hồ sơ, bảo mật tệp.

Mô phỏng tiếp nhận hồ sơ theo đợt và luồng yêu cầu bổ sung, xét duyệt. Mục tiêu: Truy vết phiên bản hồ sơ và lý do xử lý, tách hồ sơ nhận được khỏi kết quả được công bố.

Yêu cầu: Cấu hình đợt/tiêu chí minh họa; hồ sơ; tệp riêng tư; bổ sung; trạng thái; người xử lý; xuất danh sách; phân quyền và audit. Không dùng thông tin thí sinh thật.

Công nghệ dự kiến: ASP.NET Core MVC; SQL Server; kho tệp riêng; Bootstrap.

Giảng viên/đợt: chưa gán; tối đa bốn sinh viên/nhóm; đề xuất tối đa năm nhóm/đề tài, kiểm đồng thời định mức nhóm và sinh viên của giảng viên.

## 8. Xây dựng hệ thống tiếp nhận và xử lý yêu cầu hỗ trợ CNTT

Mã minh họa: DEMO-08. Nhóm chuyên môn dự kiến: Web, quản lý dịch vụ, thời gian thực.

Theo dõi yêu cầu hỗ trợ từ lúc tiếp nhận đến khi xác nhận hoàn thành. Mục tiêu: Phân loại và phân công có kiểm soát, đo thời gian xử lý từ dữ liệu minh họa.

Yêu cầu: Phiếu yêu cầu; mức ưu tiên; người xử lý; bình luận/tệp; chuyển trạng thái; mở lại có lý do; thông báo; chỉ số thời gian và quyền theo đơn vị.

Công nghệ dự kiến: ASP.NET Core MVC; SQL Server; SignalR; Bootstrap.

Giảng viên/đợt: chưa gán; tối đa bốn sinh viên/nhóm; đề xuất tối đa năm nhóm/đề tài, kiểm đồng thời định mức nhóm và sinh viên của giảng viên.

## 9. Xây dựng website bán hàng và quản lý tồn kho

Mã minh họa: DEMO-09. Nhóm chuyên môn dự kiến: Web, thương mại điện tử, giao dịch.

Mô phỏng đặt hàng, duyệt đơn và biến động tồn kho. Mục tiêu: Đảm bảo tính nhất quán giữa trạng thái đơn và số lượng hàng, tránh bán vượt tồn khi đồng thời.

Yêu cầu: Sản phẩm/biến thể; giỏ hàng; đơn; giữ/trừ/hoàn tồn; hủy đơn; lịch sử kho; tra cứu và báo cáo. Thanh toán sandbox hoặc mô phỏng có nhãn rõ.

Công nghệ dự kiến: ASP.NET Core MVC; SQL Server; giao dịch và kiểm đồng thời; Bootstrap.

Giảng viên/đợt: chưa gán; tối đa bốn sinh viên/nhóm; đề xuất tối đa năm nhóm/đề tài, kiểm đồng thời định mức nhóm và sinh viên của giảng viên.

## 10. Xây dựng hệ thống quản lý kho và điều phối giao hàng

Mã minh họa: DEMO-10. Nhóm chuyên môn dự kiến: Cơ sở dữ liệu, tối ưu quy trình, web.

Theo dõi nhập/xuất/chuyển kho và hành trình giao các đơn minh họa. Mục tiêu: Đối chiếu được lượng hàng và trách nhiệm bàn giao qua từng bước.

Yêu cầu: Kho/vị trí; phiếu nhập/xuất; lô hàng; chuyến giao; bàn giao có minh chứng; hoàn hàng; chống xử lý phiếu hai lần; lịch sử và báo cáo.

Công nghệ dự kiến: ASP.NET Core MVC; SQL Server; Bootstrap; thư viện bản đồ tùy phạm vi.

Giảng viên/đợt: chưa gán; tối đa bốn sinh viên/nhóm; đề xuất tối đa năm nhóm/đề tài, kiểm đồng thời định mức nhóm và sinh viên của giảng viên.

## 11. Xây dựng hệ thống quản lý và phê duyệt văn bản nội bộ

Mã minh họa: DEMO-11. Nhóm chuyên môn dự kiến: Web, quản lý quy trình, kiểm soát phiên bản.

Số hóa luồng soạn thảo, góp ý, phê duyệt và lưu trữ văn bản minh họa. Mục tiêu: Quản lý đúng phiên bản và thẩm quyền, tìm lại được quá trình phê duyệt.

Yêu cầu: Hồ sơ/tệp; phiên bản; luồng duyệt cấu hình; trả lại có lý do; phân quyền đọc/tải; lịch sử; tìm kiếm; công bố/thu hồi. Không giả mạo chữ ký số.

Công nghệ dự kiến: ASP.NET Core MVC; SQL Server; kho tệp riêng; Bootstrap.

Giảng viên/đợt: chưa gán; tối đa bốn sinh viên/nhóm; đề xuất tối đa năm nhóm/đề tài, kiểm đồng thời định mức nhóm và sinh viên của giảng viên.

## 12. Xây dựng website quản lý dự án và công việc nhóm

Mã minh họa: DEMO-12. Nhóm chuyên môn dự kiến: Kỹ nghệ phần mềm, web, cộng tác.

Quản lý dự án, thành viên, công việc, mốc và các phiên bản tài liệu. Mục tiêu: Làm rõ trách nhiệm, phụ thuộc và tiến độ từ hoạt động của nhóm.

Yêu cầu: Dự án; vai trò thành viên; bảng công việc; hạn; bình luận; tệp; lịch sử trạng thái; nhắc việc và báo cáo. Kiểm quyền truy cập chéo nhóm.

Công nghệ dự kiến: ASP.NET Core MVC; SQL Server; SignalR; Bootstrap.

Giảng viên/đợt: chưa gán; tối đa bốn sinh viên/nhóm; đề xuất tối đa năm nhóm/đề tài, kiểm đồng thời định mức nhóm và sinh viên của giảng viên.

## 13. Xây dựng cổng tuyển dụng và quản lý ứng viên

Mã minh họa: DEMO-13. Nhóm chuyên môn dự kiến: Web, tìm kiếm, quyền riêng tư.

Mô phỏng doanh nghiệp đăng tin, ứng viên nộp hồ sơ và theo dõi tuyển dụng. Mục tiêu: Quản lý CV theo phiên bản và giới hạn quyền xem hồ sơ theo tin tuyển.

Yêu cầu: Đăng/duyệt tin; hạn và chỉ tiêu; CV PDF; nộp/rút hồ sơ; trạng thái xét tuyển; thông báo; lịch phỏng vấn và thống kê. Không dùng CV thật.

Công nghệ dự kiến: ASP.NET Core MVC; SQL Server; lưu tệp riêng; SignalR.

Giảng viên/đợt: chưa gán; tối đa bốn sinh viên/nhóm; đề xuất tối đa năm nhóm/đề tài, kiểm đồng thời định mức nhóm và sinh viên của giảng viên.

## 14. Xây dựng hệ thống quản lý câu lạc bộ và hoạt động sinh viên

Mã minh họa: DEMO-14. Nhóm chuyên môn dự kiến: Web, tổ chức sự kiện, báo cáo.

Quản lý thành viên câu lạc bộ, hoạt động và đăng ký tham dự. Mục tiêu: Tránh vượt số chỗ, hỗ trợ kiểm tra danh sách và lịch sử tham gia.

Yêu cầu: Câu lạc bộ; duyệt thành viên; sự kiện; đăng ký/hủy; điểm danh; mã xác nhận hết hạn; thông báo và báo cáo. Dữ liệu thành viên tổng hợp.

Công nghệ dự kiến: ASP.NET Core MVC; SQL Server; Bootstrap; mã QR xác nhận.

Giảng viên/đợt: chưa gán; tối đa bốn sinh viên/nhóm; đề xuất tối đa năm nhóm/đề tài, kiểm đồng thời định mức nhóm và sinh viên của giảng viên.

## 15. Xây dựng website đặt và quản lý phòng học

Mã minh họa: DEMO-15. Nhóm chuyên môn dự kiến: Web, thuật toán kiểm lịch, cơ sở dữ liệu.

Quản lý phòng học và yêu cầu sử dụng theo khung giờ. Mục tiêu: Phát hiện giao lịch và bảo toàn lịch cũ khi kế hoạch thay đổi.

Yêu cầu: Phòng/sức chứa/thiết bị; đề nghị sử dụng; xét duyệt; xung đột giờ; hủy/đổi có lý do; lịch hiển thị; xuất danh sách và audit.

Công nghệ dự kiến: ASP.NET Core MVC; SQL Server; thuật toán khoảng thời gian; Bootstrap.

Giảng viên/đợt: chưa gán; tối đa bốn sinh viên/nhóm; đề xuất tối đa năm nhóm/đề tài, kiểm đồng thời định mức nhóm và sinh viên của giảng viên.

## 16. Xây dựng hệ thống quản lý đào tạo và kiểm tra kỹ năng nội bộ

Mã minh họa: DEMO-16. Nhóm chuyên môn dự kiến: Web, công nghệ giáo dục, đánh giá.

Mô phỏng khóa đào tạo, học viên và kiểm tra kỹ năng trong doanh nghiệp. Mục tiêu: Theo dõi kết quả theo từng lần học, tránh tự ghi đè điểm đã công bố.

Yêu cầu: Khóa/nhóm học; đăng ký; câu hỏi; phiên kiểm tra; chấm; công bố/thu hồi; lịch sử và phân quyền. Không suy diễn kết quả thành chứng chỉ thật.

Công nghệ dự kiến: ASP.NET Core MVC; SQL Server; Bootstrap; xuất báo cáo.

Giảng viên/đợt: chưa gán; tối đa bốn sinh viên/nhóm; đề xuất tối đa năm nhóm/đề tài, kiểm đồng thời định mức nhóm và sinh viên của giảng viên.

## 17. Xây dựng dashboard phân tích hoạt động kinh doanh

Mã minh họa: DEMO-17. Nhóm chuyên môn dự kiến: Phân tích dữ liệu, cơ sở dữ liệu, trực quan hóa.

Tổng hợp và trực quan hóa doanh thu, đơn hàng và tồn kho từ bộ dữ liệu tổng hợp. Mục tiêu: Cung cấp chỉ số có nguồn và bộ lọc rõ ràng, đối chiếu được về dữ liệu gốc.

Yêu cầu: Chuẩn hóa dữ liệu; định nghĩa KPI; lọc thời gian/đơn vị; biểu đồ; so sánh kỳ; xuất báo cáo; kiểm truy cập và kiểm chứng phép tổng hợp.

Công nghệ dự kiến: SQL Server; C#; ASP.NET Core MVC; thư viện biểu đồ.

Giảng viên/đợt: chưa gán; tối đa bốn sinh viên/nhóm; đề xuất tối đa năm nhóm/đề tài, kiểm đồng thời định mức nhóm và sinh viên của giảng viên.

## 18. Xây dựng ứng dụng tra cứu địa điểm và tuyến xe trong khuôn viên

Mã minh họa: DEMO-18. Nhóm chuyên môn dự kiến: Web, GIS, tìm kiếm đường đi.

Mô phỏng bản đồ điểm đến và gợi ý lộ trình trong khuôn viên. Mục tiêu: Giúp người dùng tra cứu địa điểm và so sánh tuyến theo dữ liệu tuyến minh họa.

Yêu cầu: Điểm/đoạn đường; nhập tuyến; tìm kiếm; mô phỏng thuật toán đường đi; lịch xe mẫu; quản trị dữ liệu; không thu vị trí thật hoặc khẳng định dữ liệu giao thông trực tiếp.

Công nghệ dự kiến: ASP.NET Core MVC; SQL Server; JavaScript; thư viện bản đồ.

Giảng viên/đợt: chưa gán; tối đa bốn sinh viên/nhóm; đề xuất tối đa năm nhóm/đề tài, kiểm đồng thời định mức nhóm và sinh viên của giảng viên.

## 19. Xây dựng hệ thống theo dõi môi trường phòng học bằng dữ liệu cảm biến mô phỏng

Mã minh họa: DEMO-19. Nhóm chuyên môn dự kiến: IoT, xử lý dữ liệu, thời gian thực.

Tiếp nhận và hiển thị chuỗi dữ liệu nhiệt độ, độ ẩm, chất lượng không khí giả lập. Mục tiêu: Kiểm chứng xử lý dòng dữ liệu và cảnh báo theo ngưỡng cấu hình minh họa.

Yêu cầu: Mã thiết bị; tiếp nhận; kiểm dữ liệu lỗi/trùng; lịch sử; biểu đồ; ngưỡng; cảnh báo; phân quyền. Không đưa ra kết luận sức khỏe từ dữ liệu mô phỏng.

Công nghệ dự kiến: ASP.NET Core; SQL Server; SignalR; bộ sinh dữ liệu mô phỏng.

Giảng viên/đợt: chưa gán; tối đa bốn sinh viên/nhóm; đề xuất tối đa năm nhóm/đề tài, kiểm đồng thời định mức nhóm và sinh viên của giảng viên.

## 20. Xây dựng công cụ rà soát cấu hình bảo mật của ứng dụng web trong phòng lab

Mã minh họa: DEMO-20. Nhóm chuyên môn dự kiến: An toàn thông tin, kiểm thử phần mềm.

Kiểm tra thụ động các cấu hình bảo mật trên ứng dụng lab được cho phép. Mục tiêu: Hỗ trợ nhận diện thiếu sót cấu hình và trình bày bằng chứng có thể đối chiếu.

Yêu cầu: Danh sách mục tiêu localhost được phép; kiểm header/cookie/quyền trang; phân loại phát hiện; báo cáo trước/sau. Không dò quét mạng ngoài, khai thác hay lấy thông tin đăng nhập.

Công nghệ dự kiến: C#; ASP.NET Core MVC; HTTP client; SQLite cho dữ liệu lab.

Giảng viên/đợt: chưa gán; tối đa bốn sinh viên/nhóm; đề xuất tối đa năm nhóm/đề tài, kiểm đồng thời định mức nhóm và sinh viên của giảng viên.

## 21. Xây dựng hệ thống tìm kiếm và hỏi đáp trên tài liệu nội bộ minh họa

Mã minh họa: DEMO-21. Nhóm chuyên môn dự kiến: Xử lý văn bản, tìm kiếm thông tin, web.

Tìm kiếm câu trả lời trong bộ tài liệu giả lập có trích dẫn đoạn nguồn. Mục tiêu: Đo độ phù hợp của kết quả và từ chối trả lời khi tài liệu không chứa căn cứ.

Yêu cầu: Nhập/tách đoạn; chỉ mục; tìm kiếm; hiển thị nguồn; bộ câu hỏi đánh giá; quyền tài liệu; lịch sử truy vấn. Không tải tài liệu thật lên dịch vụ ngoài.

Công nghệ dự kiến: C#; ASP.NET Core MVC; SQL Server; bộ tìm kiếm chạy cục bộ.

Giảng viên/đợt: chưa gán; tối đa bốn sinh viên/nhóm; đề xuất tối đa năm nhóm/đề tài, kiểm đồng thời định mức nhóm và sinh viên của giảng viên.

## 22. Xây dựng website tiếp nhận phản ánh và quản lý bảo trì cơ sở vật chất

Mã minh họa: DEMO-22. Nhóm chuyên môn dự kiến: Web, quy trình xử lý, thống kê.

Mô phỏng tiếp nhận phản ánh hỏng hóc và kế hoạch bảo trì theo khu vực. Mục tiêu: Theo dõi trách nhiệm xử lý và đối chiếu minh chứng hoàn thành từng yêu cầu.

Yêu cầu: Khu vực/tài sản; phản ánh và tệp; phân công; tiến độ; yêu cầu bổ sung; nghiệm thu; tái mở có lý do; lịch bảo trì; báo cáo và audit.

Công nghệ dự kiến: ASP.NET Core MVC; SQL Server; Bootstrap; SignalR.

Giảng viên/đợt: chưa gán; tối đa bốn sinh viên/nhóm; đề xuất tối đa năm nhóm/đề tài, kiểm đồng thời định mức nhóm và sinh viên của giảng viên.
