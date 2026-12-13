# Chuẩn bị kích hoạt trên laptop — 13/12/2026

Tiếp tục từ `811e58106d2f526dc60a409a2c33721608749332`. Đã hoàn tất phần
chuẩn bị an toàn được giao; **chưa kích hoạt, chưa nghiệm thu thay chủ dự án**.
Không sửa thuật toán hoặc mã nghiệp vụ, không chạy lại các suite FIXLAB đã đạt.
Thời gian trong tài liệu là UTC+7. Bằng chứng cuối lúc **21:49 ngày13/12**.

## Cấu hình đang dùng và nguyên nhân chưa sử dụng được

Trước khi chủ dự án tự dừng, website5107 chạy Debug bằng `dotnet run --no-build`,
profile `http`, môi trường Development, PID25104, Windows
`DESKTOP-MBJNK14\Le Van Bang`. Kết nối Windows authentication tới
`DESKTOP-MBJNK14 / DO_AN_TOT_NGHIEP`. Cấu hình nguồn được đối chiếu:

| Thành phần | Trạng thái | Ý nghĩa |
|---|---|---|
| Stage3 | Đã bật trong Development; schema hợp lệ | Không đồng nghĩa03/05/06 được kích hoạt |
| Supervision.Workflow (03) | Enabled=false, Mode=Disabled, Approved=false từ cấu hình mặc định | Chưa mở lưu phương án/phản hồi mới |
| Internship.Preferences (05) | Enabled=false, Mode=Disabled, Approved=false | Sinh ra thông báo “Nhà trường chưa mở tiếp nhận nguyện vọng trên môi trường này” |
| Internship.PreferenceAllocation (06) | Enabled=false | Phụ thuộc05 và cờ06, sau đó còn kiểm thời hạn/dữ liệu |

Không có override các cờ mới trong `appsettings.Development.json`. Không đọc
hoặc sao chép toàn bộ environment của tiến trình để tránh lộ bí mật; trạng
thái runtime trước dừng được đối chiếu bằng process/profile, cấu hình và hiện
tượng thực tế chủ dự án báo. Candidate Production được chạy **chỉ lệnh
`--check-readiness`**, không mở listener, xác nhận lại SQL/schema và các cờ tắt.

Không thể dùng Mode=Trial trên main. Guard03/05 yêu cầu Environment=Production,
Mode=Production, đúng server/database, đường dẫn, keys và căn cứ kích hoạt.
Đổi một cờ Enabled trong Development không đáp ứng các điều kiện này.

## Điều kiện thực tế của đợt #5

SQL chỉ đọc lúc21:23; 41 hash bảng cuối21:49 vẫn khớp checkpoint:

| Nội dung | Kết quả |
|---|---|
| Trạng thái đợt | Open, khoa1 |
| Đăng ký | 13/12/2026 **23:42** đến15/12/2026 **23:59** |
| Thực hiện thực tập | 16/12/2026–14/02/2027 |
| Học phần đã tiếp nhận | 321 Enrolled |
| GPA hợp lệ / phân công GVHD chính thức | 318 sinh viên / 318 phân công; GVHD của các phân công đúng khoa, tài khoản hoạt động, vai trò Lecturer |
| Thiếu GPA, chưa phân công | 3, giữ nguyên |
| Bố trí / hồ sơ ứng tuyển của đợt | 0 / 0 |
| Doanh nghiệp có PartnershipStatus=Active | 0; cả3 doanh nghiệp main đang None |
| Vị trí hợp lệ cho nguyện vọng/phân bổ | **0**, tổng chỉ tiêu sử dụng được **0** |

| Tin | Doanh nghiệp | Duyệt | Quota/tải | Hạn ứng tuyển | Partnership | AllocationEnabled |
|---|---|---|---|---|---|---|
| #2 Kĩ Sư | #14 HQC | Closed | 19/0 | 05/12 11:40 | None | false |
| #3 Kĩ Sư Máy Tính | #14 HQC | Approved | 10/0 | 15/12 16:38 | None | false |
| #4 Kĩ Sư Công Nghệ Thông Tin | #338 HUY KHÁNH | Approved | 15/0 | 15/12 17:02 | None | false |

Phân biệt ba lớp độc lập:

1. **Chưa kích hoạt:**03/05/06 đang tắt, dù lịch hoặc dữ liệu có hợp lệ.
2. **Chưa tới thời điểm:** trước23:42 ngày13/12 chưa nhận nguyện vọng;
   phân bổ06 chỉ sau hạn đăng ký23:59 ngày15/12, đợt Open/InProgress và chưa
   quá ngày kết thúc thực tập. Không lấy Deadline ứng tuyển chặn phân bổ
   sau hạn; Student vẫn phải lưu nguyện vọng khi vị trí còn hạn/chỗ.
3. **Thiếu dữ liệu tham gia:** tuyển dụng chủ động chấp nhận None/Active;
   nguyện vọng/phân bổ yêu cầu đối tác Active và AllocationEnabled=true.
   Hai tin mới đủ điều kiện tuyển dụng không tự trở thành vị trí phân bổ.

Nếu chủ dự án sau này cho cả hai doanh nghiệp và hai vị trí tham gia, tổng
quota hiện tại chỉ25 cho318 người đạt GPA, thiếu ít nhất293 chỗ nếu tất cả
đều cần được bố trí qua hai vị trí này. Đây là tính toán có điều kiện,
**không phải25 chỗ phân bổ đang sẵn có**. Không tăng quota hoặc tự chuyển
doanh nghiệp sang Active. Muốn sử dụng cần chủ dự án quyết định doanh nghiệp,
vị trí và chỉ tiêu thực tế qua giao diện Admin hiện có.

FIXLAB-03 khi bật cũng không tạo lại phân công cho318 người đã có GVHD.
Ba thiếu GPA vẫn không đủ điều kiện. Đợt khóa luận main #2 giữ Draft và guard
lịch/học vụ; không mở sớm để trình diễn.

## Những bước chuẩn bị đã thực hiện

### Publish và bằng chứng đã kiểm

Giữ kết quả FIXLAB-10 và bản sửa tuyển dụng ngày13/12. Gói publish10 cũ
ngày10/12 chưa chứa bản sửa mới nên đã được lưu rollback rồi refresh **đúng
output đang dùng** `artifacts/publish/fixlab10`. Không sửa binary Debug.

- Publish thành công, inventory riêng tư đạt, **722 tệp/457,27MiB**; không
  kèm QA, dữ liệu, keys, config local hoặc secret.
- DLL publish nhận commit811e581. SHA256:
  `6709DECD7230ED8DE6E09FA81178BF00F0518B24FF487CDF77645CE8517EC83C`.
- So sánh27230 method IL và4960 type với DLL Release đã kiểm ngày13/12:
  method IL khớp. Hash file khác do metadata build/commit. Không dùng phép
  so IL thay kiểm nghiệp vụ mới; lần này mã nghiệp vụ không thay đổi.
- Tái sử dụng kết quả tích hợp/Production/TestServer/Chrome/restore đã đạt;
  không chạy lại các suite02–10 hoặc chuỗi tuyển dụng.
- Build riêng công cụ chuẩn bị mới:0 lỗi/0 cảnh báo. Ba script PowerShell
  parse đạt. Start từ chối khi thiếu phê duyệt; lượt kiểm sau còn bị guard
  RAM1,8GiB chặn trước mở host. Không hạ guard để kiểm tiếp.

Bản publish cũ và receipt được bảo toàn tại
workspace `.qa/main-production-20261213/rollback`, gồm ZIP có hash và
`publish-receipt-20261210.json`. Không dùng gói cũ ngày10/12 để vận hành
tuyển dụng vì gói đó thiếu bản sửa ngày13/12.

### Cấu hình và kho Production chưa kích hoạt

Vùng chính thức dự kiến: **`F:\DO_AN_TOT_NGHIEP\RuntimeMain`**, nằm ngoài
source/publish, wwwroot, artifacts và QA. Đây là vùng chuẩn bị, chưa được
website hiện hành nạp. File `production.candidate.json` có kết nối riêng tư,
không đưa vào Git hoặc in ra chat. Tất cả03/05/06 Enabled=false, hai
ProductionActivation.Approved=false, Reference rỗng. Stage3 giữ mức đã được
duyệt và kiểm trên main. Không tạo `production.active.json` hoặc file phê duyệt.

| Phần | Chuẩn bị |
|---|---|
| Identity | Giữ `DESKTOP-MBJNK14\Le Van Bang` trên đúng laptop hiện tại |
| SQL | ONLINE/MULTI_USER, đúng server/database; identity hiện có sysadmin |
| Kho tài liệu | `RuntimeMain/storage/{Supervision,InternshipFiles,ThesisFiles,Avatars}`; chỉ sao chép dữ liệu main đã có, hash khớp; ThesisFiles mới là thư mục rỗng vì nguồn chưa có |
| Keys ứng dụng/03 | Giữ4 keys gốc tại profile Windows, application `DoAnTotNghiep`; không tạo khóa thay thế, không sửa school-plan.dat |
| Keys05 | Một key ring mới riêng `RuntimeMain/preference-keys`, DPAPI current-user; không lấy keys/tệp tổng hợp |
| DeploymentId03 | `fixlab-main-supervision-laptop-20261213-v1` |
| DeploymentId05 | `fixlab-main-preferences-laptop-20261213-v1` |
| Binding03/05 | Chưa có `plans/deployment.dat` hoặc `preferences/environment.dat`; không khởi tạo workflow để vượt yêu cầu phê duyệt |
| ACL | Root bảo vệ inheritance, chỉ identity hiện tại/SYSTEM/Administrators;5 thư mục ứng dụng/key05 đã thử tạo/ghi/đọc/xóa tệp thăm dò, không dùng dữ liệu nghiệp vụ |

Đã giải mã keys gốc, key05 mới và school-plan bằng identity thật. Bản sao keys
trong checkpoint giải mã được probe của05, mật khẩu TLS mã hóa và school-plan.
Không khẳng định đã có dữ liệu phương án/nguyện vọng main hoặc đã kiểm binding
main đang hoạt động. Binding chỉ được tạo theo đúng code hiện có sau phê duyệt,
gắn SQL/Environment/Root/Keys/Application; không đổi DeploymentId/đường dẫn
sau đó hoặc nhận binding Trial làm main.

Nguồn App_Data cũ có ACL kế thừa rộng. Không sửa quyền nguồn đang dùng;
bản sao RuntimeMain có ACL riêng để chuẩn bị vận hành. Trước lần chuyển
thật phải đối chiếu lại nguồn với bản sao, tránh bỏ sót tệp người dùng mới
thêm. Không gọi bản sao là dữ liệu hiệu lực khi website chưa chuyển cấu hình.

Quyền SQL hiện tại đủ dùng nhưng sysadmin **không phải mô hình tối thiểu
quyền cho máy chủ công khai**. Phương án lần này chỉ localhost, cùng Windows
identity trên laptop; không tạo login/user SQL, đổi role hoặc cấu hình SQL
Server. Nếu chuyển IIS, identity/máy hoặc mở mạng, phải có đối chiếu riêng.

### HTTPS localhost

Production dùng cookie Secure và HTTPS. Hai chứng chỉ localhost cũ được đọc
đều đã hết hạn. Đã chuẩn bị PFX riêng có SAN localhost/127.0.0.1/::1,
server-auth, private key đọc được, hạn13/12/2027; thumbprint:
`543B3EC324850E1E3C88D99C14D0CF42C723FC5C`.

PFX/CER tại `RuntimeMain/tls`; mật khẩu ngẫu nhiên chỉ lưu trong
`password.dat` được bảo vệ bằng4 keys ứng dụng hiện có. Launcher đưa mật
khẩu vào environment của tiến trình con, không đưa vào argv, JSON cấu hình
hoặc log. **Chưa import vào Trusted Root, chưa bind5107 hoặc thử trình duyệt
HTTPS**. Không đặt AllowInvalid hoặc bỏ xác minh chứng chỉ. Cấu hình PFX của
Kestrel theo [tài liệu Microsoft](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/servers/kestrel/endpoints?view=aspnetcore-10.0).

URL dự kiến sau khi được duyệt: **https://localhost:5107/Account/Login**.
Không dùng `http://localhost:5107` để đánh giá đăng nhập Production. Không
mở5117, không có reverse proxy hoặc IIS được tự cài/cấu hình.

## Backup đồng bộ và giới hạn phục hồi

Chủ dự án đã xác nhận **tự dừng5107 để lấy backup**. Sau khi cổng trống,
không còn writer hoặc session main khác, đã tạo checkpoint cho đúng cấu
hình RuntimeMain cuối cùng:

`F:\DO_AN_TOT_NGHIEP\.qa\main-activation-backup-20261213T143941Z\checkpoint.json`

Thời điểm21:39:41–21:39:43 (UTC+7). SQL COPY_ONLY/CHECKSUM23.160.320 byte,
VERIFYONLY đạt; snapshot đầy đủ41 bảng gồm sysdiagrams trước/sau khớp.
Tệp/keys/cấu hình được sao lưu cùng checkpoint và hash kiểm lại:

- App_Data gốc29 tệp, gồm StudentImports và các dữ liệu lịch sử được giữ.
- 4 application keys gốc,1 key05 riêng,3 tệpTLS.
- Kho Production dự kiến: Avatars2, Supervision1, InternshipFiles6,
  ThesisFiles0 tệp; cấu hình và probe khôi phục riêng tư.

`copied-key-recovery.json` chứng minh bản sao keys giải mã được, cùng máy và
identity. **Không RESTORE DATABASE trong lượt này**, không tạo database
mới hoặc restore đè main/shared. Phục hồi SQL thực tế/41 bảng của FIXLAB-10
trên bản phục hồi có sẵn được tái sử dụng; VERIFYONLY của checkpoint mới
không được mô tả là đã phục hồi thực tế checkpoint mới. Nếu trước kích hoạt
cần rehearsal chính xác checkpoint này, phải duyệt việc thay bản phục hồi
hiện có, không làm lại mặc định hoặc biến nó thành database tổng hợp.

Đã có checkpoint trung gian cho candidate trong QA lúc21:34 trước khi chốt
đường dẫn RuntimeMain ổn định; checkpoint đó và prototype được giữ làm lịch
sử, **không phải checkpoint vận hành cuối**. `RuntimeMain/latest-backup.json`
chỉ đúng checkpoint21:39 nêu trên; không ghi đè bản FIXLAB-10 ngày10/12.

Nếu main/tệp thay đổi trước lần kích hoạt thật, chặn dùng checkpoint này và
lấy mốc mới trong cửa sổ writer dừng. Không tự đồng bộ ghi đè bản sao hoặc
lấy backup cũ đè dữ liệu mới.

## Công cụ đã bàn giao và cách sử dụng

Mã mới chỉ phục vụ chuẩn bị/vận hành, không đổi controllers/services nghiệp
vụ: `scripts/prepare-main-production.ps1`, `backup-main-activation.ps1`,
`start-main-production.ps1`, `tests/MainPreparation/{Program.cs,MainPreparation.csproj}`.
Output tại artifacts dùng chung; không thêm package hoặc mapping/schema.

`prepare-main-production.ps1` tạo candidate tắt và kiểm Production chỉ đọc.
Không tự tạo candidate thay thế khi candidate đã tồn tại. Trước kích hoạt
lại, đối chiếu storage nguồn, SQL và identity. Lệnh backup mặc định chỉ xem:

```powershell
# Tại F:\DO_AN_TOT_NGHIEP\source\DoAnTotNghiep
.\scripts\backup-main-activation.ps1
```

Chỉ khi main thực sự phát sinh thay đổi, chủ dự án dừng writer và cho phép
checkpoint mới mới dùng `-MaintenanceConfirmed -NewCheckpoint`. Tool không
dừng host, không reset database hoặc overwrite checkpoint cũ. Không cần chạy
lại backup đã đạt chỉ để xác nhận một lần nữa.

`start-main-production.ps1 -ApprovalReference <căn-cứ-được-duyệt>` chưa chạy
host được trong trạng thái hiện tại. Nó đòi hỏi:

1. RAM≥1,8GiB, C/F≥21GiB, cổng5107 trống, đúng Windows identity.
2. File `production.active.json` và `owner-activation-approval.json` do bước
   kích hoạt riêng sau phê duyệt chuẩn bị, khớp reference/hash cấu hình.
3. Chứng chỉ localhost đúng thumbprint đã được chủ dự án tin cậy.
4. Backup đã kiểm/hash binary khớp; lần khởi động đầu SQL+tệp còn khớp
   checkpoint. Nếu thay đổi phải đối chiếu/backup lại.
5. Tool không đổi flag; app vẫn kiểm schema, Production binding và quyền.
   Khởi động HTTPS thành công mới ghi receipt vận hành; những lần chạy lại
   sau đó giữ đúng approval/config, không bắt dữ liệu mới quay về checkpoint
   đầu tiên. Lệnh chạy foreground để chủ dự án quản lý terminal/Ctrl+C.

Chưa có file phê duyệt, active config hoặc receipt vận hành. Không viết file
này với Approved=true chỉ để chứng minh start được. Không dùng kết quả
Trial hoặc yêu cầu “chuẩn bị” làm quyền kích hoạt.

## Thứ tự kích hoạt đề nghị — chờ phê duyệt riêng

| Quyết định cần chủ dự án duyệt | Phạm vi cụ thể |
|---|---|
| Môi trường laptop | Chạy publish Production trên HTTPS localhost5107, cùng Windows identity; dùng RuntimeMain và giữ keys/application hiện có |
| Tin cậy chứng chỉ | Import đúng CER thumbprint đã nêu vào CurrentUser Trusted Root; không đổi trust toàn máy hoặc bỏ kiểm TLS |
| Bật03 | Ghi căn cứ vào ProductionActivation.Reference, duyệt/Enabled riêng; giữ318 phân công, không mở khóa luận2 Draft |
| Bật05 | Dùng key ring/binding main riêng, quy tắc1–N, mỗi doanh nghiệp một lần; không tạo Applications/Placements khi lưu nguyện vọng |
| Bật06 | Phụ thuộc05, xét từng lượt NV rồi GPA/mã/ID; giữ người đã có bố trí/bị từ chối, chỉ chạy sau hạn đăng ký |
| Tham gia điều phối | Chủ dự án quyết định #14/#338 có thành đối tác Active không, tin #3/#4 có AllocationEnabled không và quota thực tế; thực hiện bằng UI/service sau quyết định, không SQL trực tiếp |

Có thể phê duyệt triển khai có điều kiện03/05/06 nhưng **không coi là nghiệp
vụ đã sẵn sàng cho đợt5** khi còn0 vị trí tham gia hoặc chưa tới lịch. Không
tự đánh dấu nghiệm thu chính thức03–10. Sau phê duyệt chỉ cần kiểm smoke đúng
Production/laptop: đăng nhập, readiness03, nguyện vọng05, menu06 và binding
SQL/tệp; giữ nguyên kết quả chức năng đã đạt, không chạy lại toàn bộ suite.

Đường dẫn UI sau kích hoạt:

- Admin: `/Admin/Supervision/Plans/Readiness`;
  `/Admin/InternshipPreferences?roundId=5`;
  `/Admin/InternshipAllocation?workflow=Preferences&roundId=5`;
  `/Admin/Partners` để quản lý đối tác và vị trí theo quyết định riêng.
- Student: `/Student/InternshipPreferences?roundId=5`, nhận bước tiếp theo
  theo lịch/học vụ/GVHD thực tế; không nhậpID để vượt menu/phạm vi.
- Lecturer: menu phương án phân công, chỉ sinh viên dự kiến trong phạm vi;
  Student chỉ thấy phân công chính thức sau chốt.

## Rollback

1. Chủ dự án dừng đúng host vận hành mới, giữ manifest/receipt/log và tất
   cả SQL/event/binding/keys đã commit. Không tự đóng ứng dụng khác.
2. Tắt riêng workflow mới bằng cấu hình được duyệt, **giữ đường dẫn
   RuntimeMain, application name, DeploymentId và keys**. Không quay về kho
   App_Data cũ nếu đã có tệp mới được ghi vào RuntimeMain.
3. Khi cần rollback binary, dùng gói có hash đã đối chiếu. Gói10/12 được
   giữ để điều tra/rollback kỹ thuật nhưng thiếu sửa tuyển dụng; cần cân
   nhắc phạm vi, không tự mở ghi bằng bản cũ hoặc xóa dữ liệu để tương thích.
4. Nếu SQL/tệp không khớp, dừng riêng thao tác ghi liên quan và đối chiếu
   checkpoint đồng bộ. Restore dữ liệu là thao tác riêng cần duyệt, dùng
   đúng bộ SQL+tệp+keys+cấu hình; không restore đè main mặc định.
5. Sau khi có dữ liệu vận hành, backup mới từ `production.active.json`
   trong cửa sổ writer dừng; giữ checkpoint cũ. Không lấy snapshot chuẩn bị
   ban đầu làm lý do loại bỏ dữ liệu mới.

## Kết quả bảo toàn và trạng thái bàn giao

Đối chiếu cuối21:49:40 bảng nghiệp vụ/369 cột/22 trigger/1 sequence,
41 bảng tính cả sysdiagrams,318 phân công GVHD hợp lệ; GPA Student115=2,70;
ba thiếu GPA chưa phân công, khóa luận2 Draft và mọi hash hàng main/tệp cũ
khớp checkpoint. Không thay lịch, trạng thái doanh nghiệp, quota, GPA, điểm,
schema hoặc dữ liệu lịch sử; không chép fixture tổng hợp sang main.

5107 đã được **chủ dự án tự dừng**,5127 cũng trống; tác vụ không restart
website. RAM cuối1,13GiB nên chưa đủ mở host, C90,80GiB/F42,45GiB. Chưa bật
workflow, trust certificate hoặc đổi nghiệm thu FIXLAB-10; không stage/commit/push.

Bằng chứng metadata tại Git root `.qa/test-results/main-activation-20261213/`:
`main-business-readonly.json`, `publish-il-comparison.json`,
`preparation-final.json`. Cấu hình/bằng chứng riêng tư trong RuntimeMain:
`production.candidate.json`, `prepared.json`, `production-readiness.json`,
`main-storage-sources.json`, `acl-write-proof.json`, `latest-backup.json`.
Không đưa các tệp chứa kết nối, chứng chỉ, keys hoặc dữ liệu sinh viên vào Git.
