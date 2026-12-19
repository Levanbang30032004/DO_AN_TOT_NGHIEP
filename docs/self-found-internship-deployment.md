# Triển khai chức năng thực tập tự tìm

`Internship:SelfFound:Enabled` điều khiển chức năng. Schema mở rộng chỉ được chấp nhận khi fingerprint khớp chính xác với bản đã diễn tập trên SQL cục bộ. Development chạy bằng `KHOI_DONG_DEV.ps1`. Production chạy bằng `KHOI_DONG_WEBSITE.ps1`. Dùng tham số `-DisableSelfFound` để chạy với chức năng tạm tắt trên schema đã mở rộng.

## Điều kiện trước khi chuyển phiên

1. Kiểm Chrome trên bản sao biệt lập cho luồng nguyện vọng, ứng tuyển và Employer đánh giá. Xác minh nơi tự tìm không bị bố trí thêm, quyền tải minh chứng, bằng chứng học vụ và kết quả giữ được sau restart.
2. Tạm dừng đúng phiên của database sẽ nâng cấp. Tạo backup `COPY_ONLY` với `CHECKSUM`, xác minh bằng `RESTORE VERIFYONLY`. Giữ phiên bản ứng dụng, launcher, cấu hình và kho dữ liệu của môi trường tại thời điểm backup.
3. Phục hồi backup vào database biệt lập, hạn chế truy cập và giữ website tắt trên bản phục hồi. Đối chiếu toàn bộ bảng, chạy `DBCC CHECKDB`, diễn tập đúng script sẽ áp dụng và kiểm khả năng chạy lại. Chế độ `Rehearse` rollback giao dịch sau khi đối chiếu.
4. Chỉ áp dụng bằng `deploy-self-found-internship.ps1 -Mode Apply` với biên nhận backup, restore và rehearsal khớp cùng môi trường, người vận hành và SHA-256 script. Theo dõi cửa sổ bảo trì để phát hiện kết nối ghi còn tồn tại.

## Trình tự theo môi trường

- **Development.** Dùng `backup-self-found-dev.ps1 -MaintenanceConfirmed` khi phiên 7176 đã dừng. Phục hồi qua `restore-self-found-rehearsal.ps1 -Source Dev -CreateIsolatedRestore`. Diễn tập và áp dụng với `-Environment Dev`. Mở lại trên 7176 bằng `KHOI_DONG_DEV.ps1 -Offline -RecordSession`. Schema cũ tự giữ chức năng tắt và schema mới được launcher xác minh trước khi bật.
- **Production.** Sau khi Development đạt và commit đã đồng bộ, tạo Release mới bằng `publish-self-found.ps1`. Giữ thư mục Release đang dùng. Dùng `backup-self-found-main.ps1 -MaintenanceConfirmed` trong cửa sổ bảo trì để sao lưu SQL, kho, khóa, cấu hình và bản ứng dụng đã duyệt. Phục hồi checkpoint mới qua `restore-self-found-rehearsal.ps1 -Source Main -CreateIsolatedRestore -FinalMainCheckpoint`. Diễn tập rồi áp dụng với `-Environment Main`. Đăng ký bản Release bằng `register-self-found-release.ps1` khi có đủ biên nhận. Mở lại qua launcher chính và smoke bằng thao tác đọc.

## Ranh giới dữ liệu và rollback

DDL chính thức bổ sung `SelfFoundInternshipRequests` và `SelfFoundInternshipEvents`. Script kiểm đích, yêu cầu giao dịch của runner và từ chối schema chỉ có một trong hai bảng. Runner kiểm hash toàn schema, hai bảng trống ở lần đầu, số dòng và nội dung các bảng cũ, rồi thử chạy lại trước khi commit. Không sửa hàng lịch sử hoặc tự chạy DDL từ ứng dụng.

Giữ kho tệp và key ring cùng database gốc khi tạm tắt chức năng. Nếu lỗi nằm trong chức năng mới, khởi động gói Release có hỗ trợ schema mở rộng với `-DisableSelfFound`. Binary cũ trong gói FIXLAB-10 sẽ từ chối schema mở rộng theo thiết kế. Không trỏ lại binary cũ hoặc phục hồi đè bản backup khi có dữ liệu mới. Nếu schema đã áp dụng nhưng chưa đăng ký được bản Release, cần kiểm chứng gói tương thích và khởi động với chức năng tắt trước.

Các bước và kết quả bản thử trước đây nằm trong [hồ sơ nghiệm thu 7187](self-found-internship-trial.md).

## Hồi quy trước khi chuyển phiên

Ca 16 và 33 chạy với kho nguyện vọng mới hoàn toàn trên host 7187 và đợt giả #223. Hệ thống khóa phân bổ trước hạn đăng ký. Sau hạn, phương án giữ nơi thực tập tự tìm và nguyện vọng của sinh viên đã được duyệt. Sinh viên còn lại được phân bổ theo NV1 và được Employer tiếp nhận.

Ca 32 và 34 chạy trên đợt giả #224. Sinh viên nộp CV, Employer tiếp nhận, và sinh viên thấy nơi thực tập đã tạo. Hệ thống chặn đăng ký tự tìm trùng đợt. Sau khi nhật ký được doanh nghiệp xác nhận, ba báo cáo được duyệt và GVHD thẩm định, Employer nộp phiếu trực tuyến. Hệ thống giữ một phiếu hiện hành cho vai trò này.

## Biên nhận Development

Database `DO_AN_STAGE1_TEST_STAGE3_20261128` chuyển từ 40 lên 42 bảng nghiệp vụ. Hai bảng mới rỗng sau nâng cấp. Checkpoint, biên nhận phục hồi và đối chiếu SHA-256 của 40 bảng cũ nằm trong `.qa/self-found-dev-backup-20261219T075727Z`.

Chrome kiểm tra Admin, Student, Lecturer và Employer bằng các tài khoản tổng hợp có sẵn. Admin mở được màn hình xét duyệt và tải Excel. Student mở được biểu mẫu, Lecturer mở được danh sách thuộc quyền, Employer vẫn mở được tuyển dụng và bị chặn vào màn hình Admin. Ảnh nằm trong `.qa/self-found-internship/evidence`.
