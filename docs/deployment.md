# Chuẩn bị vận hành — chưa triển khai Production

Trạng thái: **PARTIAL** ở mức mã/cấu hình mẫu và hướng dẫn; **WAITING_APPROVAL**
cho máy chủ, dữ liệu, domain, SMTP và triển khai. Không mở Internet, không gửi thư
thật, không bật worker hay thay cấu hình Production đang chạy trong nhiệm vụ này.

## Cấu hình theo môi trường

`appsettings.json` bàn giao không chứa connection string thực tế hoặc ngưỡng học
vụ được tự chọn. Kết nối local được giữ ở `appsettings.Development.json` đã ignore.
Máy mới phải tự cấp kết nối riêng; không chép tệp local/Production/secrets lên Git.
Biến môi trường ASP.NET Core dùng `__` thay dấu `:`; ví dụ tên biến cần cấp:

| Khóa | Giá trị/nguồn cần có |
| --- | --- |
| ASPNETCORE_ENVIRONMENT | Production trên máy vận hành; Development chỉ ở máy phát triển |
| ConnectionStrings__DefaultConnection | Secret kết nối do quản trị cấp, tài khoản tối thiểu quyền, không ghi vào README/log |
| Account__PublicBaseUrl | HTTPS origin chính thức, không chứa userinfo/query/fragment; dùng để tạo link reset, không lấy Host header |
| Account__DataProtectionKeyDirectory | Đường dẫn bền vững ngoài wwwroot, ACL cho đúng service identity |
| Internship__FileDirectory / Thesis__FileDirectory / Account__AvatarDirectory | Thư mục riêng ngoài wwwroot, bền vững qua publish/restart; kiểm lại tên khóa trong từng Private*Files |
| Internship:Eligibility:* / Thesis:Eligibility:* (cấu hình cũ) | Không còn dùng để quyết định GPA/tín chỉ cho cả hai học phần. Quyết định mới: GPA hợp lệ từ 2.0/4 và danh sách học phần chính thức đúng phạm vi. |
| Notifications__Reminders__Enabled | Giữ false cho đến khi được duyệt bật trên môi trường đích |

Không thêm biến môi trường để bỏ kiểm tra danh sách học phần. Nguồn hiện hành
`UnavailableCourseEnrollmentSource` chưa xác nhận enrollment khi schema chưa
triển khai; đạt GPA hoặc có tài khoản không tự cấp quyền đăng ký. Website không
xác minh nợ môn. Mở đợt độc lập điều kiện từng sinh viên, vẫn theo lịch/đề tài/quota.
Sau khi duyệt [thiết kế Giai đoạn 3](stage3-design.md) và kiểm native, mới bổ sung
adapter đọc danh sách đã tiếp nhận cùng scope/khóa/chương trình trên server.

Luồng `/Admin/CourseEnrollments` hiện chỉ chuẩn bị danh sách, cache DTO riêng
theo Admin trong 15 phút; restart hoặc tạo preview mới làm mất snapshot cũ.
Không có confirm/adapter ghi. SQL bổ sung chưa chạy. Kế hoạch release phải gồm
tương thích EF OUTPUT cho 10 bảng có guard trigger và kiểm ghi trên 5 bảng cũ
liên quan; không mở writer với bản app chưa tương thích sau áp dụng DDL.
Không dùng việc duyệt thiết kế làm quyền triển khai database chính.

## HTTPS, cookie, reverse proxy và DataProtection

Program đã bật HSTS/HTTPS redirect ngoài Development; cookie HttpOnly,
SameSite=Lax, Secure=Always ngoài Development, hạn hai giờ không sliding. Phải có
chứng chỉ hợp lệ và binding HTTPS. Nếu qua proxy, hiện **chưa cấu hình forwarded
headers/trusted proxies**: cần cung cấp topology/IP proxy và cấu hình giới hạn tin
cậy trước khi deploy, tránh vòng lặp redirect và rate limit gom toàn bộ người dùng
vào cùng IP. Không bật tin mọi proxy hoặc dùng header IP tùy ý từ khách.

DataProtection hiện hỗ trợ directory bền vững; Windows dùng DPAPI. ACL chỉ service
identity và quản trị backup. Đổi account máy/DPAPI scope hoặc mất keys có thể làm
cookie, link reset và bí mật tạm không đọc được; kiểm thử restore trên host riêng.
Chạy nhiều instance hoặc Linux cần thiết kế key encryption dùng chung được duyệt,
không tự sao chép keys plaintext. Import/Excel bàn giao tạm dùng memory cache; restart
làm mất phiên preview/tải tạm, phải import lại từ nguồn, không đưa mật khẩu vào DB/log.

## SMTP và khôi phục mật khẩu

Email mặc định là DevMail ở Development và Disabled ở môi trường khác. Để dùng
SMTP: `Email__Provider=Smtp`, cấp `Email__Smtp__Host`, `Port`, `From`, `Username`,
`Password`, `StartTls=true`. Dùng STARTTLS và xác minh chứng chỉ mặc định; transport
hiện không hỗ trợ implicit TLS port465, cấu hình đó bị từ chối. Username/password
cần đủ cặp; không ghi credentials vào Git, form, error page hoặc log. SMTP relay
không dùng mật khẩu vẫn cần STARTTLS và ACL relay phía server. Thời gian chờ15giây.

Token reset có hạn30phút, gắn password version; đặt lại thành công làm token cũ
hết hiệu lực. Nội dung email tiếng Việt, link từ PublicBaseUrl. Trả lời chung cho
email tồn tại/không tồn tại; giới hạn reset5 yêu cầu/10phút/IP, login15/phút/IP,
register10/10phút/IP. Giới hạn hiện trong từng process, restart sẽ reset và nhiều
instance chưa có rate limit dùng chung. Cần quyết định hạ tầng nếu chạy nhiều máy.

DevMail chứa link reset nhạy cảm, chỉ dùng Development và ngoài wwwroot. Không
public thư mục này. Không tự nối SMTP vào thông báo Employer Rejected khi chưa có
chính sách xác minh người nhận và cơ chế gửi bền vững; xem [proposal](proposals-20261127.md).
Test mới chỉ chứng minh fake transport và SMTP loopback, chưa xác nhận STARTTLS,
credentials, SPF/DKIM/DMARC hay khả năng phát thư của nhà cung cấp thật.

## File riêng tư, backup và restart

CV/báo cáo/ảnh riêng tư tải qua controller kiểm quyền, không đặt vào wwwroot hoặc
đường dẫn static của IIS. Không publish App_Data từ máy dev. Service identity cần
quyền đọc/ghi thư mục riêng và dung lượng đủ; storage keys ngẫu nhiên, file cũ của
đơn ứng tuyển giữ nguyên. Cleanup CV quét tham chiếu Students/Applications trước
xóa, chạy khi thay CV; không tự bật job dọn file toàn hệ thống.

Backup nhất quán cần database + tất cả thư mục storage + DataProtection keys.
Quy trình dự kiến: bảo trì/chặn ghi → backup DB và snapshot storage/keys cùng mốc →
manifest hash/quyền/thời gian → kiểm bản sao trên máy riêng → mở ghi. Quyền giải
mã keys phải khôi phục cùng identity/chứng chỉ tương ứng. RPO/RTO, lịch, retention,
mã hóa và nơi lưu cần chủ dự án duyệt. Chưa thực hiện backup/restore thật.

Worker nhắc hạn có cấu hình tắt mặc định, dùng khóa sự kiện chống trùng; chưa bật
trên database chính. SignalR phát sau commit, không dùng làm nguồn dữ liệu duy nhất;
thông báo lưu vẫn là nguồn xem lại. Không bật EF sensitive-data logging/HTTP body
logging trên Production; không log token, mật khẩu, CV, Excel hoặc connection string.

Trước truy cập từ máy khác: cần hostname/domain đúng HTTPS và PublicBaseUrl,
firewall tối thiểu, ACL storage, SQL permission và kiểm tra bốn vai trò trên máy
thử. Không dùng việc build/localhost chạy được làm bằng chứng deploy thành công.
