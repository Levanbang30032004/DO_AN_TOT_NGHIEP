# Chuẩn bị vận hành — chưa triển khai Production

## Hiện hành sau FIXLAB-10 — 10/12/2026

Đã có bản publish Release net10.0 sạch, kiểm pipeline Production trên SQL
tổng hợp và checkpoint SQL+tệp+keys. Main hiện có40 bảng nghiệp vụ +sysdiagrams,
369 cột,22 trigger,1 sequence; Stage3 đã bật trong cấu hình local hiện hành.
Workflow03/05/06 chưa bật main. Không tự nghiệm thu03–10 hoặc triển khai phần C.
Hướng dẫn chuẩn hiện tại: [vận hành](fixlab10-operations.md),
[bằng chứng tích hợp/restore và điều kiện go-live](fixlab10-handover.md).
Các số35 bảng/10 trigger hoặc nhận định “main chưa áp dụng” trong lịch sử
Stage3 không còn là trạng thái hiện hành. Không chạy lại script DDL triển khai.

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
Giai đoạn 3 đã được duyệt và kiểm trên SQL thử; main chưa áp dụng. Đọc
[quy trình Stage3](stage3-deployment.md) trước triển khai. `Stage3:Enabled=false`
mặc định; bật chỉ khi startup verifier khớp schema 35 bảng/10 trigger. Hai model
30/35 có cache key riêng; 5 bảng cũ luôn giữ OUTPUT compatibility trong binary mới.
Intake/CRUD/confirm chỉ mở khi mode đúng, source/policy scoped. Các host kiểm
thử riêng không dùng connection của website chính. Không coi duyệt thiết kế là
quyền triển khai main, không tự gán K63 hoặc tín chỉ chính thức.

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
