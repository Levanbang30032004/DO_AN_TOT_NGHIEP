# Chuẩn bị đưa FIXLAB-03 vào vận hành

Cập nhật FIXLAB-10: đã có checkpoint main/shared và phục hồi main thực tế
trên bản phục hồi sẵn có; kiểm giải mã bản sao cùng Windows identity. Xem
[bằng chứng10 và điều kiện còn thiếu](fixlab10-handover.md). Kết quả này không
thay nghiệm thu03 hoặc phê duyệt kích hoạt main.

Chưa có phê duyệt bật main. `appsettings.json` mặc định `Enabled=false`,
`Mode=Disabled`, `ProductionActivation.Approved=false`. Không áp dụng mẫu
cấu hình vào main trong lượt chuẩn bị. Các phân công SQL hiện có không phụ
thuộc việc bật/tắt workflow mới.

## Điều kiện kích hoạt riêng sau nghiệm thu

1. Chủ dự án nghiệm thu FIXLAB-03 và xác nhận riêng phạm vi bật main. Ghi
   đúng căn cứ đó vào `ProductionActivation.Reference`; không dùng xác nhận
   thử nghiệm làm căn cứ kích hoạt chính thức.
2. Dừng writer/host theo manifest, đối chiếu đúng PID/cổng. Sao lưu và kiểm
   chứng SQL, toàn bộ kho Supervision và key ring theo
   [hướng dẫn khôi phục](fixlab03-workflow-operations.md). Chuẩn bị checkpoint
   có thời điểm/hash, giữ nguyên `school-plan.dat` và keys đang sử dụng.
3. Dùng đường dẫn tuyệt đối riêng cho main, ngoài wwwroot, artifacts/bin/obj
   và ngoài thư mục publish có thể thay khi cập nhật. Kho và key ring tách
   nhau, tài khoản chạy website có quyền phù hợp; không dùng symlink/junction.
   Không sao chép phương án/keys tổng hợp sang main. Nếu chuyển vị trí kho
   cũ, đối chiếu tệp và DPAPI/keys trước; không tự tạo khóa thay thế.
4. Cấu hình môi trường website `Production`, mode workflow `Production`,
   `ExpectedServer`/`ExpectedDatabase` khớp kết nối SQL thực tế, một
   `DeploymentId` ổn định riêng cho main. `ProtectionApplication` phải khớp
   `Account:DataProtectionApplicationName`; key ring phải đã tồn tại bền vững.
5. Sau phê duyệt riêng mới đặt đồng thời `ProductionActivation.Approved=true`,
   căn cứ có nội dung và `Enabled=true`. Không chỉ xóa điều kiện tên DB.
   Mở `/Admin/Supervision/Plans/Readiness` bằng Admin để kiểm cấu hình; nếu
   sai SQL/môi trường/keys/đường dẫn, workflow tiếp tục bị chặn.
6. Chỉ mở thao tác cho dữ liệu nghiệp vụ thật đã được tiếp nhận. Không xóa
   318 phân công #5 hoặc sửa GPA để tạo một lượt phân công mới. Đợt chưa có
   sinh viên đủ điều kiện chưa phân công sẽ không tạo được phương án mới.

[Mẫu cấu hình](fixlab03.production.example.json) chỉ để đối chiếu, không
được tự động nạp, không có connection string và vẫn tắt chức năng. Đường
dẫn trong mẫu cần được quản trị viên thay bằng kho thực đã kiểm chứng.

## Các lớp bảo vệ

- Không cấu hình đủ hoặc `Enabled=false`: các endpoint workflow từ chối,
  danh sách chính thức của Student/Lecturer vẫn đọc SQL bình thường.
- Trial chỉ chấp nhận SQL tổng hợp và không chạy trong Production.
- Production yêu cầu đúng main, môi trường Production và cờ/căn cứ kích
  hoạt riêng; sai một điều kiện sẽ không kích hoạt.
- `deployment.dat` được mã hóa dưới thư mục `plans` gắn kho với định danh
  triển khai, SQL, môi trường, ứng dụng bảo vệ và đường dẫn kho/keys. Chép
  kho sang định danh khác bị từ chối dù có cùng key ring.
- Kho thử cũ được tiếp nhận một lần bằng công cụ cục bộ sau khi xác minh
  toàn bộ chuỗi và hash. Không có nút trên website nhận kho bất kỳ hoặc
  ghi lại bằng chứng để ép khớp. Kho main mới không tiếp nhận dữ liệu thử.

Phải giữ cùng đường dẫn/DeploymentId khi cập nhật website; không lưu dữ
liệu nghiệp vụ trong binary. Thay vị trí hoặc định danh là một tác vụ di
chuyển có backup/đối chiếu riêng, không được tự xóa `deployment.dat` để bỏ guard.

## Vô hiệu hóa và khôi phục

Khi có sự cố, dừng writer và đặt `Supervision:Workflow:Enabled=false`.
Không xóa tệp/keys, rollback phân công hoặc xóa biên nhận SQL. Cơ chế này
chặn thao tác workflow mới, không thu hồi phân công chính thức đã commit.

Khôi phục đúng bộ SQL + Supervision (cả `school-plan.dat`, `plans`, binding)
+ key ring, trong ngữ cảnh DPAPI có thể giải mã. Giữ writer tắt trong khi
đối chiếu. Sau khi bảo đảm đúng bộ checkpoint, cho Admin dùng **Kiểm tra /
khôi phục trạng thái**; intent chưa commit có thể thử lại nếu SQL không
đổi, SQL đã commit phải được nhận diện từ biên nhận và không chạy chốt lặp.
Lệch checkpoint/thiếu keys/thiếu event phải giữ chặn và báo đối chiếu.

Các bài kiểm khôi phục đang thực hiện trên cùng máy và DB tổng hợp. Trước
vận hành thật còn cần checkpoint backup/restore SQL+tệp+keys và quyền tài
khoản chạy trong môi trường triển khai thực; chưa có bằng chứng chuyển keys
DPAPI sang máy khác. Không thay một kiểm cấu hình bằng xác nhận đã triển khai main.
