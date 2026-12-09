# Phạm vi thử nghiệm FIXLAB-07

Yêu cầu riêng từ `2ec89d6`: hoàn thiện tuyển dụng hiện có, kiểm ghi thật trên
DO_AN_STAGE1_TEST_STAGE3_20261128 qua service/biểu mẫu, không sửa kết quả216.
Quyền bổ sung nội dung/đợt tổng hợp cần thiết đã được cấp ngày02/12/2026 trong
AGENTS, không cấp quyền tạo/reset DB, đổi schema, GPA hoặc ghi main.

Tái sử dụng hồ sơ/tài khoản tổng hợp của fixture211/216. Thêm riêng đợt có
nhãn TEST FIXLAB-07, tiếp nhận27 học phần (24 GPA hợp lệ,3 thiếu GPA), quota
và GVHD qua service. Dùng2 doanh nghiệp đã có để kiểm đúng/sai chủ sở hữu;
thêm1 doanh nghiệp/tài khoản tổng hợp riêng trạng thái None để kiểm chính
sách đã được chủ dự án duyệt: tuyển dụng cho None/Active, chặn Suspended;
nguyện vọng/phân bổ vẫn yêu cầu Active. Chỉ tạm dừng doanh nghiệp mới này.

Thêm tin và hồ sơ vào đợt mới qua InternshipRecruitmentService để kiểm lọc,
phân trang, CV, phiên bản, nhận/từ chối/rút, chỉ tiêu chung và đồng thời. Chỉ
tạo placement kiểm thử ở đợt mới; bảo toàn7 mới+1 cũ của216. Một hồ sơ được
đăng ký nguyện vọng ở đợt mới để kiểm không giữ chỗ hoặc tự tạo ứng tuyển.
CV riêng tư dùng cơ chế InternshipFiles hiện có, không mở kho nghiệp vụ mới.
Nếu cập nhật CV mặc định của tài khoản tổng hợp để kiểm, khoanh đúng sinh viên
và chỉ cho phép thay đổi cột DefaultCvUrl đó; mọi trường khác
và mọi hồ sơ khác vẫn được đối chiếu hash. Không sửa GPA/tài khoản/mật khẩu.

Kiểm main chỉ SELECT. Snapshot bản ghi cũ, event, keys và binding03/05 được
giữ trước/sau. Không chạy migration/DDL, initialize/seed/reset, tạo database
hoặc đưa dữ liệu tổng hợp lên main. Dùng artifacts chung; guard build/kiểm
RAM1.2 GiB, mở host1.8 GiB, C/F mỗi ổ21 GiB. Host nghiệm thu có whitelist riêng
chỉ ghi đợt07, main5107 chỉ đọc; dừng đúng PID/cổng theo manifest khi bàn giao.

Thực tế đã dùng đợt217. Bổ sung ca quota2 dùng1 placement School đang chờ
và1 Application đã nhận, chặn nhận thêm/giảm quota; không chạy lại suite06.
CV mặc định705 được cập nhật qua UI, mọi trường khác của705 và mọi hồ sơ
khác vẫn được đối chiếu. Tin59/hồ sơ32–33 chạy Chrome thực tế; không reset
để lặp. Kết quả và giới hạn ở [bàn giao](fixlab07-handover.md).
