# Đăng nhập và trải nghiệm bộ trình diễn

> **Đã gỡ demo theo yêu cầu chủ dự án ngày 02/12/2026.** Cổng 5117 đã đóng;
> tài liệu và tài khoản dưới đây chỉ giữ làm lịch sử kiểm thử. Tiếp tục dùng
> website chính tại `http://localhost:5107` với tài khoản/hồ sơ thật.

Mở [trang điều phối kiểm thử](http://localhost:5117/_demo). Đây là website
dùng database tổng hợp `DO_AN_STAGE1_TEST_STAGE3_20261128`, tách với website
main tại cổng 5107. Trang có nhãn **KIỂM THỬ · DỮ LIỆU TỔNG HỢP**. Trạng thái
host/kiểm Chrome mới nhất xem phần đầu hai README; không dùng cổng 5107 để
thực hiện các thao tác trình diễn này.

Tệp tài khoản riêng ở máy:
`F:\DO_AN_TOT_NGHIEP\source\DoAnTotNghiep\.qa\test-results\acceptance-demo-20261202\TAI_KHOAN_KIEM_THU_RIENG.xlsx`.
Tệp gồm email/mật khẩu của các vai trò; không đưa tệp vào Git. Không reset mật
khẩu tài khoản fixture đã có. Dùng cửa sổ riêng tư hoặc hồ sơ trình duyệt khác
nhau để đăng nhập đồng thời nhiều vai trò; trong cùng hồ sơ trình duyệt, các
tab dùng chung phiên đăng nhập của một website.

## Tài khoản mẫu nên dùng

| Vai trò | Email kiểm thử | Dữ liệu để quan sát |
|---|---|---|
| Admin | `G44a613727admin@example.invalid` | Quản lý bộ trình diễn, xem 321 đăng ký từng học phần, 22 đề tài, 84 nhóm, phân bổ, báo cáo và kết quả |
| Sinh viên có kết quả | `demo261202.sv001@example.invalid` | Thành viên nhóm mẫu #5, có thực tập, phiếu và kết quả tổng hợp của chính mình |
| Giảng viên hướng dẫn mẫu | `demo261202.gv01@example.invalid` | Nhóm #5, báo cáo đã duyệt, sinh viên được phân công và các phiếu thuộc quyền |
| Doanh nghiệp | Xem dòng Employer trong workbook | Các hồ sơ ứng tuyển, sinh viên thực tập và phiếu đồ án đã được phân công |

Đại diện nhóm mẫu có ID sinh viên **179**. Email/mật khẩu của đại diện và
các tài khoản khác có trong workbook; tra tab `HuongDan`/`MauTrinhDien` khi
có. Sinh viên `sv001` là thành viên, không mặc định là đại diện. Chỉ đại diện
nộp báo cáo chung của nhóm; đây là phân quyền có chủ đích, không phải nút hỏng.
Ba sinh viên cuối trong tập mới thiếu GPA vẫn có đăng ký nhưng không được
phân công hoặc tham gia các bước cần đủ học vụ.

## Các giai đoạn và đường dẫn

Các đường dẫn dưới đây cùng dùng cổng **5117**. Các ID là của database tổng
hợp; chúng khác đợt/phạm vi trên main. Tập trình diễn dùng thực tập **#207**,
khóa luận **#108**, chương trình **#92**, phạm vi **#220/#221**.

| STT | Chức năng / vai trò | Đường dẫn | Trạng thái dữ liệu sẵn có |
|---|---|---|---|
| 1 | Tiếp nhận học phần · Admin | [Thực tập](http://localhost:5117/Admin/CourseEnrollments/List?module=Internship&roundId=207), [Khóa luận](http://localhost:5117/Admin/CourseEnrollments/List?module=Thesis&roundId=108) | Mỗi học phần 321 đăng ký; batch #131/#132; 318 GPA đạt, ba thiếu GPA vẫn được lưu |
| 2 | Phân công hướng dẫn · Admin | [Thực tập](http://localhost:5117/Admin/Supervision?module=Internship&roundId=207), [Khóa luận](http://localhost:5117/Admin/Supervision?module=Thesis&roundId=108) | 318 phân công/học phần; giữ phân công thủ công khi chạy tự động; tải sinh viên không quá 20/GV |
| 3 | Tuyển dụng và ứng tuyển · Employer/Student/Admin | [Tin tuyển](http://localhost:5117/Employer/Internships), [Tìm vị trí](http://localhost:5117/Student/Internships), [Duyệt tin](http://localhost:5117/Admin/InternshipRounds/Positions?roundId=207) | Có hồ sơ CV, ứng tuyển, tiếp nhận và ví dụ từ chối có lý do; dữ liệu lịch sử giữ nguyên |
| 4 | Phân bổ thực tập · Admin/Employer | [Phân bổ](http://localhost:5117/Admin/InternshipAllocation?roundId=207), [Tiếp nhận](http://localhost:5117/Employer/Allocations) | Một placement qua tuyển dụng, 317 placement qua phân bổ nhà trường, tổng 318 Active |
| 5 | Nhật ký, báo cáo, thẩm định thực tập · Student/Lecturer/Employer | [Thực tập của tôi](http://localhost:5117/Student/Internships/Placements), [Theo dõi tiến độ](http://localhost:5117/Admin/Progress) | Bốn sinh viên mẫu có nhật ký và ba loại báo cáo được duyệt/thẩm định; hồ sơ khác chưa hoàn tất |
| 6 | Đề xuất/xét duyệt đề tài · Lecturer/Admin | [Đề tài giảng viên](http://localhost:5117/Lecturer/ThesisTopics?roundId=108), [Admin xét duyệt](http://localhost:5117/Admin/ThesisTopics?roundId=108) | 22 đề tài minh họa, từng giảng viên đề xuất và Admin duyệt; tối đa năm nhóm/đề tài, bốn thành viên/nhóm |
| 7 | Nhóm, nguyện vọng, ghép · Student/Admin | [Nhóm](http://localhost:5117/Student/ThesisGroups), [Nguyện vọng](http://localhost:5117/Student/Thesis), [Điều phối](http://localhost:5117/Admin/ThesisWorkflow?roundId=108) | 84 nhóm/318 thành viên đã ghép, đúng GVHD học phần và chỉ tiêu; nhóm mẫu #5 |
| 8 | Tiến độ/báo cáo/thẩm định khóa luận · Student/Lecturer/Admin | [Báo cáo nhóm mẫu](http://localhost:5117/Student/Thesis/Reports/5), [GVHD duyệt](http://localhost:5117/Lecturer/Thesis/Reports/5), [Thẩm định](http://localhost:5117/Admin/Progress) | Ba mốc, báo cáo chung do đại diện nộp, cuối kỳ kèm ZIP; ghi nhận nộp muộn theo dữ liệu mẫu |
| 9 | Hội đồng, lịch và phiếu · Admin/Lecturer/Employer/Student | [Hội đồng](http://localhost:5117/Admin/ThesisDefense?roundId=108), [Nhóm mẫu](http://localhost:5117/Admin/Defense/Group/5) | Có thành viên, lịch, phân công doanh nghiệp và biên bản; phiếu cá nhân độc lập |
| 10 | Chấm/công bố/tổng hợp · Admin/Student | [Điểm thực tập](http://localhost:5117/Admin/InternshipGrading?roundId=207), [Điểm khóa luận](http://localhost:5117/Admin/ThesisDefense/Grading), [Tổng hợp](http://localhost:5117/Admin/CombinedResults/683), [Kết quả của sinh viên](http://localhost:5117/Student/CombinedResults) | Bốn sinh viên mẫu có điểm học phần và tổng hợp theo tín chỉ của chương trình #92; có lịch sử thu hồi/công bố lại |

Nút xem/sửa xuất hiện theo đúng vai trò, trạng thái và thời gian. Khi chưa
đủ quyền hoặc hồ sơ đã được công bố/khóa, một số thao tác không còn cho lưu;
không hạ điều kiện để thao tác trên hồ sơ đã hoàn tất. Có thể dùng các nhóm
chưa hoàn tất để nộp thêm báo cáo theo đúng đại diện và thời hạn, hoặc tạo
một đợt trình diễn mới qua Admin nếu muốn thực hành lại từ đầu; không reset
bộ dữ liệu đã có.

## Chọn mốc thời gian

Admin mở `/_demo`, chọn mốc nghiệp vụ phù hợp. Việc chọn mốc chỉ thay
`TimeProvider` của host kiểm thử, không đổi giờ Windows/SQL và không đổi trạng
thái đợt. Đợt đang thực hiện không tự trở lại đăng ký khi chọn mốc cũ.

- **Đề xuất:** thời gian nhận đề xuất trong quy trình của một đợt còn Draft.
- **Đăng ký / ứng tuyển:** dùng giờ hiện tại, phù hợp guard SQL không cho ghi
  thời điểm phân công/tiếp nhận ở tương lai.
- **Thực hiện:** dùng để trải nghiệm nhật ký, báo cáo trong kỳ.
- **Bảo vệ:** lịch và chức năng thuộc giai đoạn bảo vệ.
- **Báo cáo và kết quả mẫu:** mốc 20/12 để xem dữ liệu hoàn tất đã chuẩn bị.
- **Hoàn tất:** mốc sau kỳ; không tự đóng đợt hoặc tính thêm kết quả.

Giữ mốc **Báo cáo và kết quả mẫu** khi xem nhóm #5. Chính sách thực tập là
50/50; khóa luận **30/20/50 chỉ là trọng số kiểm thử được gắn nhãn**. Không
sử dụng làm tỷ lệ chính thức của nhà trường hoặc áp dụng lên main.

## Bằng chứng và giới hạn nghiệm thu

Kết quả và phạm vi đã kiểm nằm tại [bàn giao kỹ thuật](demo-workflow-20261202.md).
Ảnh thật có tiền tố `TEST_DEMO_` ở
`F:\DO_AN_TOT_NGHIEP\ANH_BAO_CAO\Nghiem_Thu_20261202`.
Không mô tả 318 sinh viên đều đã hoàn thành: bốn sinh viên mẫu đi hết đến điểm,
các hồ sơ còn lại giữ trạng thái để theo dõi và trải nghiệm thêm. Chủ dự án
trực tiếp kiểm tra/nghiệm thu; mọi dữ liệu trong bộ này là tổng hợp.
