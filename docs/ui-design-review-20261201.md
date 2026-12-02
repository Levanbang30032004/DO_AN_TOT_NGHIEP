# Đề nghị hoàn thiện giao diện bốn vai trò — 01/12/2026

**Cập nhật sau lượt đánh giá:** chủ dự án yêu cầu triển khai riêng giao diện
đợt khóa luận/trang sẵn sàng và bổ sung điều chỉnh thời gian đột xuất. Đã làm
phần này; xem [kết quả và giới hạn kiểm tra](thesis-round-schedule-20261201.md).
Các nhận xét/ảnh phía dưới là hiện trạng của lượt rà trước khi chỉnh hai trang,
không phải tuyên bố đã hoàn thiện toàn bộ đề nghị bốn vai trò.

Phạm vi là rà hiện trạng và đề nghị chỉnh thiết kế theo yêu cầu chủ dự án.
Lượt này chưa sửa view/CSS, nghiệp vụ, phân quyền hoặc schema. Các thay đổi
chưa commit từ lượt sửa tiếng Việt được giữ nguyên. Đây là báo cáo đánh giá,
không phải xác nhận nghiệm thu thay chủ dự án.

## Bằng chứng và giới hạn

- Mở Chrome thật với bốn tài khoản fixture có sẵn trên
  `DO_AN_STAGE1_TEST_STAGE3_20261128`; không tạo DB, reset hoặc seed fixture.
- Tái sử dụng binary `Gv08.Checks --browser` làm host giao diện; không chạy
  Native GV-08 hoặc bộ 456 hồi quy. Chỉ đăng nhập và GET trang, không gửi form
  nghiệp vụ, nhập điểm, duyệt hồ sơ, tải lên hoặc công bố dữ liệu.
- 33 cặp vai trò/URL: Admin 13, Student 8, Lecturer 6, Employer 6.
  Mỗi trang chụp desktop 1440 × 1000 và mobile 390 × 844: **66 PNG, 6,52 MiB**.
  Desktop chụp toàn trang; mobile chụp khung nhìn đầu, kết hợp đo DOM toàn trang.
- 33/33 HTTP 200; không lỗi JavaScript; 66/66 khung không tràn ngang document.
  Đây là kiểm tra hiển thị có phạm vi, không chứng minh mọi thao tác đã đạt.
- Các bảng vẫn có cuộn ngang nội bộ. Không quy kết cuộn ngang là lỗi chức năng;
  đề nghị dưới đây nhằm giúp đọc và thao tác thuận tiện hơn trên màn hình hẹp.
- Đã đối chiếu ảnh tiêu biểu với layout, sidebar, CSS và view liên quan.
  Không coi 92 cặp vai trò/URL đã kiểm nội dung ở lượt trước là 92 trang đã
  nghiệm thu thiết kế. Chưa kiểm toàn bộ trạng thái sửa/lỗi/preview của từng form,
  trình đọc màn hình hoặc mọi thiết bị; không tuyên bố đạt accessibility toàn bộ.
- Không kết nối database chính trong runner rà giao diện này. Website5107,
  dữ liệu chính, cấu hình SQL, tệp nghiệp vụ và khóa bảo vệ không được can thiệp.

Bằng chứng cục bộ ở workspace `.qa/ui-design-review-20261201`:
`index.html` để xem/lọc 66 ảnh theo vai trò; `review.json` chứa URL, kích thước,
bảng/control; `summary.json`, `review.log`, `review.cjs`, `run.ps1` và
`gallery.cjs`. Không đưa ảnh fixture hoặc bí mật cấu hình vào Git.

## Cách ưu tiên

- **P1:** chỉnh trước vì nội dung quan trọng khó tìm/khó đọc, biểu mẫu quá dài
  hoặc đã quan sát thấy lỗi trình bày cụ thể.
- **P2:** làm đồng bộ sau nhóm P1: bộ lọc, thẻ dữ liệu, trạng thái và phân trang.
- **P3:** giữ cấu trúc đang tốt, tinh chỉnh chữ, khoảng cách và thông báo.

Ưu tiên chung: navigation/typography → đào tạo và danh sách học phần →
phân công/phân bổ/tiếp nhận → hồ sơ bảo vệ và bảng điểm → phần còn lại.
Giữ Gentelella/Bootstrap 3, navy `#2a3f54`, mint `#1abb9c`/`#71dfc4`, nền sáng,
thẻ trắng và icon/font hiện có. Không thay framework hoặc hệ màu.

## Vấn đề dùng chung

| Mức | Hiện trạng, bằng chứng | Đề nghị cụ thể |
| --- | --- | --- |
| P1 | Menu Admin trải dài; trang đào tạo chỉ dùng phần đầu nhưng document cao 2.196 px ở desktop. Footer sidebar cố định nằm giữa danh sách khi chụp toàn trang. `Admin-02-desktop.png`. | Nhóm menu theo Đào tạo, Thực tập, Đồ án, Điểm và Tài khoản; nhóm đang dùng mở sẵn, giữ mọi URL/quyền; sidebar cuộn riêng và footer không che nội dung. |
| P1 | Cỡ chữ không đồng đều: `admin.css` có nhãn/phụ đề 9–12 px, menu 13 px; một số trang dùng h1 mặc định lớn hơn heading chuẩn. | Chuẩn hóa heading 28–32 px, nội dung chính 14–16 px, phụ đề 12–14 px, dòng 1,5–1,7; tăng độ rõ chữ phụ và đo tương phản trước khi nghiệm thu. |
| P1 | Thống kê chiếm nhiều màn hình đầu trên mobile: phân bổ có 9 ô, tiến độ có 7 ô. `Admin-08-mobile.png`, `Lecturer-05-mobile.png`. | Giữ 3–4 chỉ số phục vụ việc cần làm; thống kê còn lại mở rộng khi cần; đưa bộ lọc/tác vụ thường dùng lên sớm. Không bỏ số liệu hoặc đổi cách tính. |
| P1 | Nhiều nút/input của nhóm đào tạo, phân công, phân bổ thấp dưới 40 px theo DOM. Số đo bao gồm checkbox, không đồng nghĩa mọi control đều vi phạm. | Chuẩn hóa nút và input chính khoảng 44 px; tăng vùng bấm nhãn checkbox; kiểm riêng menu, link, bàn phím/focus và zoom 200%. |
| P1 | Bảng hội đồng, điểm, tiến độ và lịch sử dài; trạng thái, nguyên nhân và liên kết trộn trong cùng ô. | Giữ cột nhận diện và tác vụ quan trọng dễ nhìn; badge có chữ, chi tiết mở riêng; trên mobile dùng thẻ/tóm tắt hoặc vùng bảng cuộn có nhãn và gợi ý. Không ẩn dữ liệu nguồn cần đối chiếu. |
| P2 | Dashboard bốn vai trò đặt khối tiến độ trước lời chào; số liệu và mô tả có mật độ khác các trang thao tác. Ảnh `*-01-mobile.png`. | Một header thống nhất, khối “Cần xử lý” theo quyền, shortcut chính và thống kê gọn bên dưới; ghi rõ đơn vị hồ sơ/sinh viên/nhóm. Giữ cảnh báo dữ liệu đúng môi trường. |
| P2 | Thông tin chưa có thường là một dòng văn bản, thiếu bước đi tiếp rõ ràng. | Empty state có tiêu đề, nguyên nhân và link tới bước chuẩn bị nếu người dùng có quyền; phân biệt chưa có dữ liệu, bộ lọc không khớp và chưa đủ điều kiện. |

## Admin — các trang đã mở trực tiếp

Mã ảnh là số thứ tự theo vai trò, có hai hậu tố `-desktop.png` và `-mobile.png`.

| Ảnh | Chức năng / URL | Nhận xét hiện trạng | Đề nghị | Mức |
| --- | --- | --- | --- | --- |
| Admin-01 | Tổng quan `/Admin` | Nhiều khối trước khu vực công việc; sidebar dài; số liệu quan trọng và mô tả phụ chênh lệch cỡ chữ. | Header gọn, hàng công việc cần xử lý, 4 chỉ số chính và shortcut theo nhóm nghiệp vụ. | P2 |
| Admin-02 | Khóa đào tạo `/Admin/Training` | Tab là dãy nút, tìm kiếm trải hết chiều ngang; tiêu đề cột dùng chung “Khóa / chương trình / sinh viên”, cột đối chiếu trống ở danh sách khóa. | Tab có trạng thái đang chọn; toolbar tìm kiếm + thêm mới; cột riêng “Mã khóa / Tên khóa / Trạng thái / Thao tác”. | P1 |
| Admin-03 | Chương trình/tín chỉ `/Admin/Training?category=Programs` | Văn bản và các hành động duyệt/ngừng dùng dồn vào bảng dùng chung; mobile bảng khoảng 1.275 px trong khung 328 px. | Cột mã, phiên bản, khóa/ngành, hai tín chỉ, trạng thái; chi tiết căn cứ riêng; hành động duyệt tách khỏi sửa, có bước xác nhận như hiện hành. | P1 |
| Admin-04 | Phiên bản chương trình `/Admin/Training/Program` | Form dài một cột, hai tín chỉ tách xa; phần nguồn và trạng thái bản nháp chưa có phân cấp thị giác. | Hai nhóm “Thông tin chương trình” và “Tín chỉ, căn cứ”; desktop hai cột, mobile một cột; khối tổng tín chỉ đọc rõ; hành động lưu ở cuối nhóm. | P1 |
| Admin-05 | Chuẩn bị danh sách học phần `/Admin/CourseEnrollments` | Chọn học phần/đợt, phạm vi, nguồn, cách nhập và tải mẫu kéo dài; chọn đợt xuất hiện ở nhiều phần. | Trình bày 3 bước: phạm vi đã duyệt → nguồn/dữ liệu → đối chiếu; hiện tóm tắt phạm vi được chọn; gom tải mẫu với vùng upload; chỉ đưa tới xác nhận sau preview hợp lệ. | P1 |
| Admin-06 | Nhập tài khoản Excel `/Admin/Students/Import` | Cấu trúc gọn hơn danh sách học phần nhưng chooser hệ thống và các hướng dẫn chưa thành một quy trình trực quan. | Chỉ báo Chọn tệp → Kiểm tra → Kết quả; vùng chọn tệp rõ tên/dung lượng, link tải mẫu; giữ nguyên preview, xác nhận và bàn giao tài khoản riêng. Không gộp với đăng ký học phần. | P2 |
| Admin-07 | Phân công GVHD `/Admin/Supervision?roundId=205` | Document khoảng 3.048 px desktop, 3.687 px mobile; form chuẩn bị phương án nằm dưới danh sách; nhãn trạng thái nhỏ và nhiều câu điều kiện lặp theo dòng. | Giữ phạm vi trên cùng; thanh số dòng đã chọn và hành động chuẩn bị; phần định mức mở khi cần; nguyên nhân ngắn có xem chi tiết; giữ phân biệt dự kiến/chính thức. | P1 |
| Admin-08 | Phân bổ thực tập `/Admin/InternshipAllocation?roundId=205` | 9 ô thống kê, nhiều bộ lọc và danh sách; mobile dài khoảng 4.468 px; lần nhìn đầu chưa tới phần công việc. | Rút gọn thống kê mặc định, chia khu vực Sinh viên / Chỉ tiêu / Phương án; toolbar dòng đã chọn; chọn doanh nghiệp gắn số chỗ còn lại; giữ preview và xác nhận nguyên trạng. | P1 |
| Admin-09 | Đối tác `/Admin/Partners` | Bảng 6 cột khoảng 776 px trên khung mobile 328 px; địa chỉ và liên hệ dài, trạng thái ít nổi bật. | Hàng doanh nghiệp có tên, trạng thái, chỉ tiêu ngắn; liên hệ/địa chỉ ở chi tiết; thẻ trên mobile; thao tác “Quản lý chỉ tiêu” rõ ràng. | P2 |
| Admin-10 | Lập hội đồng `/Admin/ThesisDefense/Council/0` | Liệt kê toàn bộ giảng viên với ô vai trò và 3 nhóm checkbox; 63 control trong fixture, form cần cuộn dài. | Tìm giảng viên để chọn, tách danh sách đã chọn; huy hiệu vai trò, nhãn “Phải có phiếu/Được xác nhận” rõ; tóm tắt thành phần trước nút lưu. Không tự gán thành viên/thẩm quyền. | P1 |
| Admin-11 | Điểm đồ án `/Admin/ThesisDefense/Grading?roundId=107` | 9 cột; tiêu đề “GVHD” bị xuống dòng; chính sách và phân công lặp; mobile bảng rộng khoảng 1.686 px/khung 340 px. | Bảng có cột điểm cố định độ rộng, số thẳng hàng; tóm tắt chính sách theo đợt; chi tiết phân công/nguồn mở riêng; giữ rõ đủ 3 thành phần và trạng thái công bố. | P1 |
| Admin-12 | Hồ sơ bảo vệ `/Admin/Defense/Group/3` | Lịch, phân công, phiếu từng người, báo cáo và lịch sử trên cùng trang. Bảng lịch sử có nội dung kỹ thuật dài, DOM mobile đo khoảng 2.871 px trong khung 340 px. | Thanh tóm tắt nhóm/lịch; các mục Tổng quan / Sinh viên & phiếu / Báo cáo / Lịch sử; lịch sử diễn giải bằng nhãn nghiệp vụ, có phần xem chi tiết khi cần; giữ nguyên audit gốc. | P1 |
| Admin-13 | Tổng hợp tín chỉ `/Admin/CombinedResults` | Bộ lọc 8 trường và thống kê chiếm gần một màn hình desktop; bảng 9 cột min-width 1.250 px, tác vụ batch dưới danh sách; mobile toàn trang khoảng 4.849 px. | Bộ lọc thường dùng gọn + nâng cao; điểm nguồn/tín chỉ đọc theo nhóm; badge “Cần đối chiếu”; thanh chọn hồ sơ; giữ tách dự kiến/đã công bố và lựa chọn lần học có căn cứ. | P1 |

Đối với màn hình người dùng gửi: dòng “Chưa có phạm vi được duyệt” là trạng
thái dữ liệu/điều kiện hiện hành, chưa đủ cơ sở kết luận chức năng chưa lập trình.
Đề nghị UI là thêm hướng dẫn tới bước tạo/duyệt phạm vi đúng quyền; không tự
tạo phạm vi hoặc tự bỏ điều kiện để làm trang trông đầy đủ hơn.

Các form cùng nhóm `TrainingCatalogs/Scope.cshtml`, `Mapping.cshtml` được đọc
ở mức source: nên dùng lại bố cục phạm vi → nguồn/căn cứ → xác nhận; đây là đề
nghị kế thừa, chưa chụp riêng các trạng thái điền/lỗi của hai form trong lượt này.

## Sinh viên — các trang đã mở trực tiếp

| Ảnh | Chức năng / URL | Nhận xét hiện trạng | Đề nghị | Mức |
| --- | --- | --- | --- | --- |
| Student-01 | Tổng quan `/Student` | Khối tiến độ rồi lời chào và các ô số; mobile cần cuộn trước khi tới các liên kết chính. | Khối “Việc tiếp theo” và deadline được phép xem; hai lối Thực tập/Đồ án; thống kê gọn, đơn vị rõ. | P2 |
| Student-02 | GVHD `/Student/Supervision` | Bảng 4 cột lặp lại thông tin chính sinh viên và GVHD; mobile rộng khoảng 784 px/khung 328 px. | Thẻ GVHD theo học phần/đợt, email/điện thoại rõ; badge chính thức/dự kiến; giữ lịch sử các đợt, có chuyển/xem đợt. | P1 |
| Student-03 | Nhóm khóa luận `/Student/ThesisGroups` | Có thẻ, nhóm tạo/lời mời và nút rõ; cấu trúc riêng đã nhất quán hơn các bảng quản trị. | Giữ bố cục; làm trạng thái đợt/nhóm hiện tại dễ thấy, tinh chỉnh khoảng cách và thông báo chưa có lời mời. | P3 |
| Student-04 | Tìm thực tập `/Student/Internships` | Bảng tuyển 7 cột; thông tin vị trí/đơn vị/địa điểm/hạn tách xa nhau; mobile cần kéo ngang khoảng 791 px. | Thẻ vị trí có doanh nghiệp, địa điểm, hạn và chỗ còn lại; bộ lọc đợt rõ; nút ứng tuyển đúng điều kiện phía server. | P2 |
| Student-05 | Nhật ký/báo cáo `/Student/Internships/Placement/21` | Kế hoạch, thông tin phân công, nhật ký và báo cáo thành nhiều khối liên tiếp; mobile nhìn rõ nhưng dài khoảng 1.948 px ngay cả fixture ít tuần. | Tóm tắt tiến độ tuần và deadline trên đầu; mục Nhật ký / Báo cáo / Lịch sử; đánh dấu tuần thiếu/cần sửa bằng chữ; giữ mọi phiên bản và phản hồi. | P2 |
| Student-06 | Hồ sơ bảo vệ `/Student/Defense/Group/3` | Lịch và điều kiện là các dòng chữ; trạng thái ba phiếu nối thành câu, báo cáo nằm cuối. | Thẻ lịch với ngày/giờ/phòng; checklist điều kiện và trạng thái được phép xem; nút xem kết quả sau công bố. Sửa lỗi phiên bản báo cáo nêu riêng dưới đây. | P1 |
| Student-07 | Kết quả tín chỉ `/Student/CombinedResults` | Fixture hiện không có công bố hiện hành nên hiển thị cảnh báo hợp lệ; thẻ còn nhiều khoảng trống. | Empty state có lý do/bước liên hệ rõ; khi đã công bố có thẻ điểm, hai điểm nguồn và tín chỉ theo bản gốc. Không đưa điểm dự kiến thành điểm công bố. | P2 |
| Student-08 | Hồ sơ `/Account/Profile` | Có avatar, thẻ học vụ, liên hệ, kỹ năng, nút hành động và nhãn quyền sửa rõ. Đây là mẫu tốt để tham khảo cách chia nội dung. | Giữ cấu trúc; tăng chữ phụ/nhãn quyền nhỏ, thống nhất khoảng cách với dashboard; kiểm form sửa/đổi avatar riêng khi triển khai. | P3 |

## Giảng viên — các trang đã mở trực tiếp

| Ảnh | Chức năng / URL | Nhận xét hiện trạng | Đề nghị | Mức |
| --- | --- | --- | --- | --- |
| Lecturer-01 | Tổng quan `/Lecturer` | Thẻ thống kê dài trên mobile; việc chờ duyệt/nhận xét chưa thành danh sách ưu tiên. | Khối Báo cáo chờ duyệt / Cần phản hồi / Lịch gần nhất theo đúng quyền; giữ thống kê dưới khối công việc. | P2 |
| Lecturer-02 | SV được phân công `/Lecturer/Supervision` | Dùng cùng bảng với sinh viên nên cột liên hệ GVHD lặp; chưa có toolbar riêng ngay trên danh sách. | Bảng/thẻ sinh viên theo đợt/học phần, badge trạng thái; tìm kiếm/lọc trong phạm vi đã được server cấp; link mở hồ sơ thực hiện hợp lệ. | P1 |
| Lecturer-03 | Hồ sơ thực tập `/Lecturer/Internships` | Bảng 6 cột khoảng 801 px trên mobile; nhiều nội dung liên hệ và trạng thái cùng hàng. | Bảng quản lý có cột việc chờ xử lý/tiến độ; mobile thẻ ngắn có mở chi tiết; giữ liên hệ trong phần mở rộng. | P2 |
| Lecturer-04 | Hồ sơ bảo vệ `/Lecturer/Defense/Group/3` | Thông tin phiếu của tôi, phiên bản điều chỉnh và ba thành phần nối dòng; khó quét khi nhiều thành viên/phiếu. | Thẻ sinh viên với từng thành phần thành hàng riêng; hành động “Phiếu của tôi”/“Điều chỉnh” rõ nhưng giữ trạng thái/quyền hiện có; lịch bảo vệ tách khỏi chấm phiếu. | P1 |
| Lecturer-05 | Tiến độ `/Lecturer/Progress` | 7 ô thống kê và nhiều bộ lọc trước bảng; mobile khoảng 3.068 px, bảng 1.563 px trong khung 328 px. | Ưu tiên “Chờ duyệt/Cần sửa/Quá hạn”; bộ lọc nâng cao thu gọn; cột việc cần làm và link chi tiết nổi bật; không thay quy tắc thẩm định. | P1 |
| Lecturer-06 | Đánh giá `/Lecturer/Evaluations` | Tab và thẻ đã rõ; cùng sinh viên nhiều đợt tạo nhiều thẻ giống nhau, khó phân biệt nhanh. | Giữ bộ thẻ; làm nhãn học phần/đợt/loại phiếu rõ hơn; bộ lọc và trạng thái phiếu nhất quán, không gộp phiếu độc lập. | P2 |

## Doanh nghiệp — các trang đã mở trực tiếp

| Ảnh | Chức năng / URL | Nhận xét hiện trạng | Đề nghị | Mức |
| --- | --- | --- | --- | --- |
| Employer-01 | Tổng quan `/Employer` | Khối tiến độ, lời chào, tuyển dụng và thống kê dài; mobile khoảng 2.268 px. | Đặt “Chờ tiếp nhận / Chờ xác nhận nhật ký / Chờ đánh giá” theo dữ liệu có quyền xem trước; tin tuyển/chỉ tiêu và thống kê bên dưới. | P2 |
| Employer-02 | SV trường giới thiệu `/Employer/Allocations` | 8 kết quả tạo trang khoảng 3.848 px desktop, 5.451 px mobile; mỗi thẻ lặp nhiều thông tin và contact trống có dấu phân cách đơn lẻ. | Danh sách gọn tên/lớp/vị trí/trạng thái, mở chi tiết từng người; nhóm bộ lọc chờ/đã tiếp nhận/đã hủy; mở form phản hồi trong thẻ được chọn; giữ đầy đủ lịch sử và lý do từ chối/hủy. | P1 |
| Employer-03 | Tin tuyển `/Employer/Internships` | Cùng bảng 7 cột với sinh viên; mobile khoảng 828 px/khung 328 px; trạng thái và sửa/gửi duyệt chưa thành vùng tác vụ rõ. | Thẻ hoặc bảng tin theo trạng thái; làm rõ hạn/chỉ tiêu và nút sửa/gửi duyệt; giữ quy trình Admin duyệt lại. | P2 |
| Employer-04 | Đăng tin `/Employer/Internships/Create` | Form ba textarea dài, nhiều trường một cột; hình thức khác form hội đồng/đánh giá. | Nhóm Thông tin vị trí / Nội dung tuyển / Chỉ tiêu & thời hạn; dấu bắt buộc, gợi ý ngắn; căn hàng hành động và độ rộng đọc hợp lý; giữ kiểm tra server. | P2 |
| Employer-05 | Hồ sơ bảo vệ `/Employer/Defense/Group/3` | Thẻ sinh viên có nhiều dòng trạng thái và link phiếu nối câu; báo cáo cuối trang có lỗi phiên bản. | Đặt phiếu doanh nghiệp đồ án của từng sinh viên thành vùng tác vụ riêng; nhãn phân biệt với phiếu thực tập; lịch và báo cáo ở khu vực tham chiếu. | P1 |
| Employer-06 | Đánh giá `/Employer/Evaluations` | Tab/thẻ đã tương đối đồng bộ với giảng viên; dễ nhầm khi nhiều lần học/đợt giống nhau. | Giữ bố cục; nhấn học phần/đợt/phiếu và trạng thái; tránh dùng cùng nhãn chung cho doanh nghiệp thực tập và doanh nghiệp đồ án. | P2 |

## Lỗi hiển thị cụ thể cần sửa trước

Ở mục báo cáo của hồ sơ bảo vệ, ảnh Lecturer-04 cho thấy nguyên văn
`v@r.Version`. Source tương ứng:
[Defense/Group.cshtml](../Features/Evaluation/Views/Defense/Group.cshtml), dòng 13.
Đây là lỗi render nhãn phiên bản trong view dùng chung bốn vai trò. Đề nghị
viết tách rõ nhãn và Razor expression, rồi kiểm đúng số phiên bản từ model;
không thay dữ liệu báo cáo hoặc lịch sử. Lượt rà này ghi nhận, chưa sửa mã.

Các chuỗi tiếng Anh dạng `Synthetic`, mã fixture, tên đợt kiểm thử trong ảnh
là dữ liệu môi trường thử, không phải căn cứ tự sửa tên người/đợt trên main.

## Phạm vi triển khai đề nghị và tiêu chí kiểm

1. Chuẩn hóa thành phần dùng chung: heading, toolbar, badge, empty state,
   nút/input, navigation. Thử trước trên Training và Supervision.
2. Hoàn thiện nhóm P1 Admin, inbox doanh nghiệp và trang GVHD/tiến độ.
   Đo lại độ dài trang, vị trí tác vụ chính và khả năng đọc bảng bằng fixture cũ.
3. Hoàn thiện hồ sơ bảo vệ dùng chung và bảng điểm: giữ nguyên ba thành phần,
   phiếu độc lập, quyền, xác nhận, version/token, biên nhận và lịch sử.
4. Đồng bộ nhóm P2; giữ cấu trúc hồ sơ cá nhân, nhóm khóa luận và thẻ chấm điểm,
   tinh chỉnh nhóm P3 sau cùng.

Mỗi đợt chỉ sửa view/CSS/JS trình bày cần thiết; không đổi route, model binding,
anti-forgery, authorization, công thức, nguồn tín chỉ hoặc trạng thái phía server.
Nếu thêm bộ lọc/tương tác cần controller/service thì tách rõ phần đó để rà riêng;
không âm thầm mở rộng tác vụ làm đẹp thành thay đổi nghiệp vụ.

Kiểm các trang đã đổi ở desktop/mobile, zoom 200%, bàn phím/focus, thông báo
lỗi/success/empty; action chính khoảng 44 px; bảng cuộn nội bộ có chỉ dẫn và
không mất cột quan trọng. Không che cảnh báo, không rút gọn mất căn cứ/quyền
và không làm giả dữ liệu để chụp ảnh. Chỉ kiểm ghi trên DB tổng hợp, không ghi main.

## Tài nguyên và bàn giao

Lượt đầu RAM 1,10 GiB nên runner tự dừng trước khi mở host/Chrome; sau đó
1,37 GiB mới chạy. C/F trước lượt chạy 89,08/47,38 GiB; sau khi đóng Chrome
RAM 1,34 GiB, C/F 89,09/47,37 GiB. Output mới chỉ là script, JSON/log/gallery
và 66 ảnh 6,52 MiB ở `.qa`, không tạo build output hoặc backup/database mới.
Host thử đã dừng và xác nhận cổng đóng; không còn bước chụp nào bị chặn vì RAM.

66 PNG đã kiểm tồn tại, chữ ký PNG và chiều rộng đúng desktop/mobile. Đã xem
ảnh tiêu biểu cho các nhận xét nêu trên. Không chạy build vì không sửa mã
ứng dụng ở lượt này; không lặp hồi quy. Hai README được cập nhật độc lập.
Không stage, commit hoặc push; chưa áp dụng các đề nghị làm đẹp.
