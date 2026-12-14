# FIXLAB-10C — xác nhận chuyển sang vận hành có điều kiện

## Trạng thái thực tế sau khi chủ dự án chạy launcher

Đã xác minh active config/owner approval tồn tại và hash khớp. Receipt ghi
host Production PID23892 sẵn sàng lúc22:46 ngày13/12, đúng publish722 tệp
(DLL6709DECD…17EC83C), Mode03/05 Production, Stage3/03/05/06/nhắc hạn bật,
Email Disabled. Chứng chỉ đúng thumbprint đã được trust ở CurrentUser.
Không còn ở trạng thái chưa tạo active config; các mục bị chặn RAM trước
đây bên dưới là lịch sử trước lần chủ dự án chạy thành công này.

Lúc22:54–22:55, HTTPS trang chủ/đăng nhập/CSS/JS trả200, chứng chỉ được kiểm
bình thường, không bypassTLS. URL khu vực bốn vai trò khi chưa đăng nhập
chuyển về Login đúng quyền. HTTP trên cùng5107 không được phục vụ nên lỗi
empty response khi người dùng mở bookmarkHTTP cũ; phải dùng
`https://localhost:5107/Account/Login`.

Lần kiểm22:57 phát hiện **PID23892 đã dừng**, cả5107/5127 trống, HTTPS từ
chối kết nối. Chưa xác định nguyên nhân dừng, chưa có bằng chứng crash từ
event ứng dụng đã đọc; không kết luận là OOM hay người dùng đóng terminal.
RAM lúc đó0,86GiB, dưới1,8GiB trước mở host. Không tự restart khi thiếu guard.
Receipt22:46 là lịch sử khởi động, không được dùng thay kiểm cổng/process
hiện tại. Launcher đã in rõ URLHTTPS và yêu cầu giữ terminal mở khi dùng.

**Chưa hoàn tất smoke đăng nhập bốn vai trò thật, kiểm Excel/tệp qua phiên
Production hoặc đối chiếu toàn bộ SQL sau triển khai.** Các GET công khai
đạt không thay kết quả authenticated smoke. Giữ cấu hình/keys/binding và dữ
liệu mới; không quay về kho cũ hoặc tự đánh dấu nghiệm thu/bàn giao hoàn tất.

## Căn cứ phê duyệt đã nhận

Chủ dự án đã xác nhận trực tiếp **phê duyệt kích hoạt FIXLAB-10C theo bảng
tại commit0926ff89b709511d0e90d6e96a425c8d30d3dc39**. Căn cứ lưu riêng tại
`RuntimeMain/owner-authorization-received.json`, reference
`FIXLAB-10C-OWNER-APPROVAL-0926ff89-20261213`; không cần hỏi lại quyền kích hoạt.
Được chuyển Production/RuntimeMain, trust đúng certificate ở CurrentUser,
bật Stage3/03/05/06 và nhắc hạn, smoke bốn vai trò, giữ host sau bàn giao.
Giữ nguyên mọi giới hạn nghiệp vụ, Email Disabled và bàn giao có điều kiện.

**Trạng thái triển khai đang chờ đủ tài nguyên:** HEAD đúng0926ff89, cổng
5107/5127 trống, C90,36GiB/F42,45GiB, identity đúng; RAM hai lần đo đầu
chỉ0,96GiB nên chưa đạt guard1,8GiB. Đã yêu cầu chủ dự án giải phóng và
chưa tạo active config, đổi flag, trust hoặc mở listener. Quyền đã có không
thay điều kiện an toàn; không đánh dấu triển khai thành công khi chưa chạy.

Các mô tả “chưa phê duyệt” dưới đây là lịch sử lúc trình bảng trước xác nhận
trên; bằng chứng kiểm trước kích hoạt/khởi động sẽ được bổ sung theo thực tế.

### Lệnh khởi động đã nối bước kích hoạt đầu tiên

Sau khi chủ dự án báo lỗi `No separately approved active configuration`,
đã bổ sung `scripts/activate-main-production.ps1` vào luồng gọi của
`start-main-production.ps1`. `KHOI_DONG_WEBSITE.ps1` vẫn là lệnh duy nhất.
Nếu hai tệp active/approval chưa có, launcher dùng **căn cứ đã lưu từ xác
nhận thật** để thực hiện bước chuyển đổi; không tạo một phê duyệt mới hoặc
yêu cầu chủ dự án duyệt lại.

Trước khi tạo tệp, script kiểm RAM1,8GiB/đĩa/cổng/identity/ACL,722 hash,
checksum/hash checkpoint, SQL41 bảng, tệp và Production preflight/schema/
keys/school-plan/chứng chỉ. Nếu SQL đã phát sinh và kho còn khớp, tạo backup
đồng bộ mới trong maintenance đã được chủ dự án cho phép. Nếu kho lệch hoặc
SQL timeout thì dừng với lỗi đó, không ghi đè kho chuẩn bị hoặc dùng snapshot
cũ để cho qua. Kiểm đạt mới trust đúng CER, tạo active/approval với hash
cấu hình và căn cứ chủ dự án; giữ Email Disabled và chỉ bật các cờ được duyệt.
Lock kích hoạt chống chạy đồng thời; không ghi đè tệp active khác nội dung.

Đã kiểm cú pháp ba script và thử nhánh chặn RAM mới: đo1,27GiB, script
chặn ở1,26GiB trước mọi thao tác. Tệp active/approval vẫn chưa tồn tại,
certificate chưa trust,5107/5127 trống. **Chưa có lần kích hoạt thành công
hoặc smoke test bốn vai trò**; không đổi trạng thái bàn giao thành đã chạy.
Khi RAM đủ, lệnh một bước sẽ đi tiếp đầy đủ luồng trên, không còn dừng ở
thông báo thiếu active config dù đã có phê duyệt.

### Điểm dừng an toàn lúc22:17 ngày13/12

RAM mới nhất1,07GiB, chưa đạt1,8GiB. Cổng5107/5127 vẫn trống. Lượt SELECT
đối chiếu41 bảng trước chuyển đổi đã timeout; chưa có snapshot đầy đủ mới
để xác nhận checkpoint21:39 còn đồng bộ ở thời điểm kích hoạt. Các SELECT
nhỏ vẫn hoàn tất; chưa kết luận nguyên nhân timeout là do RAM hoặc SQL Server.
Không dừng/reconfigure SQL Server hoặc kill session để ép kiểm đạt.

Đã giữ chặn: chưa tạo `production.active.json`/biên nhận active-config,
chưa đổi Enabled/Approved hiệu lực, trust chứng chỉ hoặc mở website. Chưa
backup mới, smoke test, gửi nhắc hạn hoặc ghi nghiệp vụ main. Không báo
triển khai hoàn tất. Bằng chứng `activation-blocked.json` tại thư mục kiểm.

Sau khi RAM đạt guard, chỉ tiếp tục đối chiếu cần thiết; nếu SQL còn timeout
thì chẩn đoán riêng trước kích hoạt. Nếu có phát sinh SQL/tệp phải backup mới
trong maintenance đã được xác nhận. Phê duyệt của chủ dự án vẫn còn hiệu lực,
không yêu cầu duyệt lại. Các credential lịch sử TEST_S2 vừa đối chiếu mang
nhãn TEST/không thuộc đợt5 nên không dùng để giả kết quả smoke bốn vai trò
thật; giữ tài khoản và mật khẩu cũ, không reset hoặc tạo thêm để kiểm main.

Ngày13/12/2026, giờ Việt Nam. Từ commit
`811e58106d2f526dc60a409a2c33721608749332` cùng công cụ chuẩn bị đang ở
working tree. **Đã chuẩn bị; chưa phê duyệt kích hoạt, chưa nạp Production,
chưa mở host và không tự nghiệm thu toàn bộ.** Chủ dự án đã chấp nhận hình
thức bàn giao có điều kiện; không cần nghiệm thu lại mọi chức năng trước
khi trình duyệt bước chuyển đổi này.

## Bằng chứng cập nhật

- Lúc22:02, so toàn bộ41 bảng với checkpoint21:39: không thay đổi bảng,
  số hàng hoặc digest.40 bảng nghiệp vụ/369 cột/22 trigger/1 sequence,
  318 phân công chính thức giữ nguyên; sysdiagrams vẫn được giữ.
- Hash backup, nguồn và bản sao mọi tệp trong checkpoint khớp. Chưa cần
  backup trùng. Nếu dữ liệu thay đổi trước lúc chuyển thật, kiểm lại và
  chụp checkpoint mới trong cửa sổ writer dừng; không dùng mốc cũ đè dữ liệu.
- Lúc22:03, kiểm722 tệp publish: tất cả hash khớp receipt; DLL
  `6709DECD7230ED8DE6E09FA81178BF00F0518B24FF487CDF77645CE8517EC83C`.
  ProductVersion gắn commit811e581, có sửa tuyển dụng/thông báo mới.
- Dùng lại kết quả FIXLAB-01–10 và kiểm tuyển dụng đã đạt; không chạy lại
  suite. Publish refresh trước đó có method IL khớp Release đã kiểm. Mã
  nghiệp vụ, thuật toán, controllers và schema không đổi trong lượt10C.
- SQL ONLINE trên `DESKTOP-MBJNK14`, Windows
  `DESKTOP-MBJNK14\Le Van Bang`; dùng đúng laptop hiện tại, không IIS hoặc
  Internet. Quyền SQL hiện có là sysadmin; chưa tạo/thay role hoặc login.
- RuntimeMain có ACL riêng cho user/SYSTEM/Administrators, nằm ngoài
  source/publish/wwwroot. Bản sao kho main đã thử ghi/đọc/xóa tệp thăm dò
  và so hash; không dùng tệp nghiệp vụ làm thăm dò. Không lấy dữ liệu QA.
- 4 application keys gốc và1 preference key riêng có encryptedSecret trong
  XML, không có master-key value rõ. Kiểm namespace đúng, không xuất giá
  trị khóa. Keys/bản sao keys và school-plan giải mã được bằng identity
  hiện tại; keys cũ hết hạn được giữ để đọc lịch sử, không thay/xóa.
- Certificate localhost mới còn hạn đến13/12/2027, private key đọc được,
  thumbprint `543B3EC324850E1E3C88D99C14D0CF42C723FC5C`; **chưa trust**.
- Candidate và Approved03/05 đều false, Enabled03/05/06 false. Chưa có
  active config, owner approval hoặc binding workflow main. Không kiểm
  startup ghi trên main trước quyền kích hoạt.
- 5107/5127 trống,5117 không dùng. RAM gần nhất1,30GiB: đủ cho phần kiểm
  chuẩn bị đã làm, **chưa đủ guard1,8GiB để chạy website/Chrome**.
  C90,80GiB/F42,45GiB đủ dự trữ.

Bằng chứng trong `.qa/test-results/main-activation-20261213/` tại Git root:
`fixlab10c-checkpoint-comparison.json`, `fixlab10c-preapproval.json`,
`fixlab10c-key-metadata.json`. Chứng cứ chuẩn bị/khôi phục và cấu hình riêng
tư được dẫn tại [bàn giao chuẩn bị13/12](main-activation-preparation-20261213.md).

## Bảng xác nhận triển khai duy nhất — chờ chủ dự án phê duyệt

Các giá trị “sau duyệt” bên dưới là đề nghị, **chưa áp dụng vào bất kỳ cấu
hình hiệu lực nào**. Không dùng bảng này làm biên nhận người dùng đã duyệt.

| Hạng mục | Phương án xin xác nhận | Trạng thái an toàn/điều kiện |
|---|---|---|
| Host và bản phát hành | Thay cách chạy Debug/Development bằng publish Production tại **https://localhost:5107**, chỉ loopback; SQL `DESKTOP-MBJNK14/DO_AN_TOT_NGHIEP`, cùng Windows identity;722 tệp, DLL hash6709DECD…17EC83C | Host hiện dừng do chủ dự án tự dừng trước đó; không tự mở5117/5127 hoặc Internet |
| Stage3 và nghiệp vụ đã hoàn thành | Giữ Stage3=true; học vụ/tài khoản, GPA-01, đề tài/nhóm, tuyển dụng/tiếp nhận, timeline/nhật ký/báo cáo, thẩm định, hội đồng và đánh giá/công bố riêng từng học phần hoạt động theo quyền/lịch hiện có | Không có feature flag bổ sung cần mở cho các phần này; giữ thực tập50/50 và ba thành phần đồ án theo trọng số được Admin xác nhận; không tự công bố/chốt/thay điểm |
| FIXLAB-03 | Sau duyệt đặt Enabled=true, Mode=Production, Approved=true và Reference là xác nhận10C; đúng DeploymentId main đã chuẩn bị | Dùng kho Supervision/keys ứng dụng main, không ghi đè school-plan; giữ318 phân công, sinh viên chỉ nhận kết quả chính thức sau chốt |
| FIXLAB-05/06 | Sau duyệt bật Preferences và PreferenceAllocation, Mode=Production; Approved05=true/căn cứ10C; nguyện vọng1–N, mỗi doanh nghiệp một lần; phân bổ từng lượt NV rồi GPA giảm dần/mã/ID | Key05 tách biệt; binding chỉ khởi tạo main sau duyệt, không nhận Trial; không tự lưu nguyện vọng hoặc phân bổ sinh viên trong chuyển đổi |
| Thông báo | Giữ SQL/SignalR theo giao dịch hiện có; đề nghị bật `Notifications:Reminders:Enabled` sau duyệt để nhắc hạn theo lịch/chống trùng | Chưa bật worker. Worker lưu cursor/biên nhận, không tự gửi bù hai lời mời tuyển dụng #3/#4; gửi bổ sung hai tin vẫn do Admin thực hiện qua preview riêng |
| Cấu hình/kho/HTTPS | Nạp bản active được tạo từ candidate RuntimeMain sau duyệt; dùng kho chính thức riêng,4 application keys gốc/1 key05; trust đúng CER ở CurrentUser và dùng PFX có mật khẩu mã hóa | Không thay trust toàn máy, không bỏ kiểm TLS/cookie Secure. Candidate chưa được nạp; URL đổi từ HTTP sang HTTPS trên cùng cổng5107 |
| Backup/rollback | Dùng checkpoint đồng bộ21:39 ngày13/12 nếu vẫn khớp: `.qa/main-activation-backup-20261213T143941Z`; SQL COPY_ONLY/CHECKSUM/VERIFYONLY,41 bảng/tệp, kiểm giải mã bản sao; giữ gói cũ rollback | Restore SQL thực tế FIXLAB-10 đã đạt được tái sử dụng, chưa restore chính checkpoint mới. Rollback tắt workflow hoặc đổi binary tương thích, giữ RuntimeMain/keys/SQL/event đã commit; restore dữ liệu cần quyết định riêng |
| Điều kiện nghiệp vụ đợt5 | Mở đăng ký23:42 ngày13/12–23:59 ngày15/12; phân bổ chỉ sau hạn.321 học phần,318 GPA/GVHD hợp lệ,3 thiếu GPA giữ nguyên | Hiện0 vị trí tham gia: doanh nghiệp None, AllocationEnabled=false. Không tự đổi đối tác, quota hoặc lịch; bật chức năng không thay điều kiện này |
| Điều kiện còn thiếu | Trước mở host cần RAM≥1,8GiB; trust chứng chỉ và tạo active config/approval sau xác nhận. SMTP chưa có host/thông tin gửi | Email/khôi phục mật khẩu qua email chưa vận hành được; không dùng DevMail giả Production. Giữ Email=Disabled tới khi có SMTP thật. Không chặn các phân hệ độc lập vì thiếu SMTP |
| Phạm vi bàn giao | Bàn giao có điều kiện; sau duyệt kiểm khởi động và smoke bốn vai trò trên bản vận hành cuối | Không ghi nhận nghiệm thu toàn bộ. GV-08 ngoài menu/luồng thường, giữ mã/dữ liệu và endpoint; lỗi sau bàn giao sửa riêng, không mở FIXLAB-11 |

Phê duyệt cần thể hiện rõ **“Phê duyệt kích hoạt FIXLAB-10C theo bảng này”**
hoặc nêu điều chỉnh. Chưa ghi `owner-activation-approval.json`, chưa đổi
Enabled/Approved hoặc cài chứng chỉ khi chưa có phản hồi này.

## Các phân hệ và smoke test sau phê duyệt

Tái sử dụng kết quả chức năng đã có. Chỉ kiểm các ranh giới thay đổi do vận
hành thật: TLS, cookie Secure, nguồn config, DB, ACL, đọc tệp/keys/binding,
menu/quyền và tài nguyên tĩnh. Không thao tác chốt/công bố/gửi bổ sung hoặc
ghi dữ liệu mẫu chỉ để gọi là smoke test thành công.

1. Kiểm lại RAM/cổng, identity,722 hash, checkpoint SQL+tệp và keys. Nếu
   checkpoint lệch, xác định dữ liệu mới rồi backup mới, không reset.
2. Tạo active config và căn cứ từ xác nhận thật; chỉ thay đúng cờ/endpoint/
   đường dẫn đã duyệt. Import đúng certificate CurrentUser. Không nạp Trial.
3. Khởi động bằng tool đã chuẩn bị, kiểm URL HTTPS, SQL/schema verifier,
   trạng thái03/05/06 và binding đúng main. Mọi binding/event đầu tiên được
   giữ và đưa vào backup vận hành tiếp theo. Thông báo nhắc hạn phát sinh
   hợp lệ phải được đối chiếu riêng với cursor, không xóa để so mốc cũ.
4. Admin đăng nhập tài khoản thật: Dashboard, tài khoản/học vụ, phân công
   chính thức318, readiness03, nguyện vọng05, phân bổ06, quản lý thực tập,
   đề tài/nhóm, hội đồng và kết quả; đọc/Excel đúng phạm vi. Không mở đợt,
   sửa dữ liệu hoặc chốt hộ chủ dự án.
5. Lecturer đăng nhập tài khoản thật: Dashboard, phạm vi sinh viên, inbox
   phương án03, tiến độ/thẩm định, đánh giá; trạng thái trống trên main
   được giữ đúng, không thêm phương án/phiếu giả để trình diễn.
6. Student Lê Văn Bằng: Dashboard,318 phân công vẫn nguyên, tuyển dụng/
   thông báo, nguyện vọng và điều kiện thời gian/vị trí, hồ sơ thực tập,
   khóa luận/kết quả đúng tài khoản. Tin cũ vẫn HTML404/lịch sử theo quyền.
7. Employer thật: tin tuyển/hồ sơ, sinh viên nhà trường giới thiệu/đang
   thực tập, nhật ký/báo cáo/đánh giá đúng công ty; không nhận/từ chối hộ.
8. Kiểm desktop, JS/CSS, URL riêng và đăng xuất/CSRF theo đúng phạm vi
   smoke; đối chiếu SQL/tệp sau khởi động và bốn phiên. Không dùng tài
   khoản QA/giả principal, tạo tài khoản hoặc reset mật khẩu main để kiểm.
   Nếu cần, chủ dự án tự đăng nhập bốn vai trò hiện có; mật khẩu không đưa
   vào tài liệu/Git.

Khởi động TLS/khả năng dùng workflow trên main **chưa được báo đạt** trước
phê duyệt. Kết quả sẽ được bổ sung vào chính tài liệu này sau chuyển đổi;
không lấy20/20 Production/TestServer trước đây làm bằng chứng TLS laptop.

## Khởi động đơn giản sau khi chuyển đổi được duyệt

Tại workspace `F:\DO_AN_TOT_NGHIEP`:

```powershell
.\KHOI_DONG_WEBSITE.ps1
```

Hoặc từ thư mục ứng dụng chạy `scripts/start-main-production.ps1`. Script
tự lấy reference từ file phê duyệt đã đối chiếu, không yêu cầu nhập lại mỗi
lần. Nó không tự tạo quyền kích hoạt, không thay process đang chiếm5107,
không build ngầm hoặc chọn DLL Debug cũ. Trạng thái hiện tại chưa có active
config nên lệnh chưa được dùng để mở website. Dừng bằng Ctrl+C trong
terminal của phiên vận hành do chủ dự án quản lý.

Trước kích hoạt có thể tiếp tục dùng cách mở Development cũ nếu chủ dự án
tự chọn, nhưng đó chưa phải bản Production của10C. Nếu phát sinh dữ liệu
thì cần kiểm đồng bộ/backup lại trước chuyển đổi, không quay về snapshot cũ.

## Trạng thái cuối lượt chuẩn bị10C

Hai README, kế hoạch FIXLAB và AGENTS đã ghi hình thức bàn giao có điều kiện
và điểm phê duyệt cuối. Không thay flag hiệu lực, Production trust hoặc
host; không tự gửi email/thông báo, ghi nghiệp vụ main, thay lịch/GPA/schema,
đối tác,318 phân công hay lịch sử. Không stage/commit/push. Không tự nhận
chủ dự án đã duyệt10C hoặc nghiệm thu03–10. Tiếp theo là xác nhận bảng trên,
rồi mới thực hiện chuyển đổi đúng phạm vi được duyệt.
