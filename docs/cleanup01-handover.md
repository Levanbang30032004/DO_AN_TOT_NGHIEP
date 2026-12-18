# CLEANUP-01 — bàn giao rà soát và tổ chức tài liệu

Ngày15/12/2026. Commit ban đầu
`627f60f3b4664d9c4122df35f657811f3b5e95a5`, Git sạch. Mục tiêu là dễ quản lý
và bảo trì; không đặt chỉ tiêu số tệp/GB phải giảm.

## Phạm vi an toàn

Không sửa mã nguồn website, thuật toán, Razor, CSS/JavaScript, route, API,
phân quyền, dependency hoặc quy trình nghiệp vụ. Không thay bản publish,
RuntimeMain, cấu hình, chứng chỉ, keys, startup script, checkpoint hoặc
bất kỳ tệp nào của bộ kiểm thử. Không mở kết nối SQL hoặc chạy DDL/DML.

Không dừng/khởi động host, chạy reminder hoặc tạo dữ liệu để smoke. Lúc
bắt đầu cổng5107/5127 trống. Việc giữ nguyên tệp không được mô tả thành
kết quả đã kiểm thao tác bốn vai trò hoặc kiểm lại318 phân công trong SQL.

## Phân loại A–G và quyết định

| Nhóm | Thành phần | Xử lý |
|---|---|---|
| A. Bắt buộc | Features, Areas, Views, Data, Models, Security, Program, project/solution, toàn bộ wwwroot/vendor | Giữ nguyên; bảo toàn cả đường dẫn động và tài nguyên chưa thấy tham chiếu |
| B. Vận hành/khôi phục | Launcher, scripts triển khai/backup/readiness, publish722 tệp, MainPreparation, RuntimeMain, keys/checkpoint/rollback | Giữ nguyên đường dẫn và hash |
| C. Kiểm bảo trì | tests trong repo và workspace, scripts, node_modules/lockfile, fixtures và binary có receipt | Giữ nguyên; PASS trước đây không phải căn cứ xóa |
| D. Tài liệu/bằng chứng | Quyết định nghiệp vụ, FIXLAB/GV, ảnh báo cáo, log, event, QA | Giữ nguyên; bổ sung mục lục, không xóa lịch sử |
| E. Lịch sử có thể lưu trữ | Hai README dài và hai AGENTS nguyên bản | Lưu đúng4 bản gốc có SHA256, rút gọn README, giữ nguyên thân AGENTS |
| F. Cache/output tái tạo | bin/obj, fingerprint MSBuild, PDB/native duplicate | Chỉ thống kê; chưa đủ căn cứ thay đổi mọi phụ thuộc/khả năng chẩn đoán nên giữ |
| G. Chưa xác định | Output QA cũ, clone/source lịch sử, thư mục rỗng, ảnh gần giống | Giữ; không suy luận vô dụng từ tên hoặc không thấy tham chiếu văn bản |

Trùng SHA256 không đồng nghĩa hai đường dẫn có thể thay nhau. Trong11,16GiB
workspace có nhiều bản thư viện/symbol; một bản thuộc publish được duyệt,
bản khác có thể phục vụ debug/test/restore. Không dùng hardlink, symlink,
dedup, xóa PDB hoặc thay package để giảm dung lượng trong CLEANUP.

## Những thay đổi được phép

- Hai README được viết lại thành hướng dẫn hiện tại: môi trường, chạy
  Production, phát triển, kiểm có phạm vi, dữ liệu riêng tư và bảo trì.
- Hai AGENTS chỉ thêm chỉ dẫn đọc hiện hành; toàn bộ thân gốc giữ nguyên.
- Thêm `docs/INDEX.md`, `docs/history-index.md` và báo cáo này.
- Archive ngoài repository/RuntimeMain tại workspace
  `CLEANUP_ARCHIVE_20261215`, có bản gốc, manifest và công cụ khôi phục chỉ
  đụng đúng4 tài liệu. Không di chuyển hoặc xóa file nghiệp vụ/binary.

Không xóa vĩnh viễn tệp nào, không di chuyển tệp đang được tham chiếu.
Dung lượng **thực tế giải phóng:0 byte**. Bản lưu nguyên gốc bốn tài liệu
chiếm1.669.773 byte; đây là dữ liệu được giữ lại, không phải dung lượng đã
giải phóng. Tài liệu mới và bằng chứng kiểm kê làm tổng workspace tăng nhẹ.

## Cấu trúc trước và sau

```text
F:\DO_AN_TOT_NGHIEP\
  README.md                         7.361 dòng -> 67 dòng
  AGENTS.md                         553 -> 579, thân gốc nguyên byte
  KHOI_DONG_WEBSITE.ps1              giữ nguyên
  RuntimeMain\                      giữ nguyên mọi tệp/đường dẫn
  .qa\                              giữ nguyên backup/rollback/bằng chứng
  source\DoAnTotNghiep\
    README.md                       7.379 dòng -> 123 dòng
    AGENTS.md                       565 -> 590, thân gốc nguyên byte
    docs\                           58 -> 61 tệp; không đổi58 tệp cũ
      INDEX.md                      mới: mục lục hiện hành
      history-index.md              mới: căn cứ FIXLAB/GV và README gốc
      cleanup01-handover.md          mới: báo cáo này
    scripts\ tests\ artifacts\      giữ nguyên
    Features\ Areas\ Views\ ...     giữ nguyên
  CLEANUP_ARCHIVE_20261215\          mới, ngoài Git và RuntimeMain
    originals\                      đúng4 tài liệu nguyên bản
    manifest.json                   đường dẫn, số byte, SHA256 trước/sau
    RESTORE-DOCUMENTS.ps1            mặc định chỉ xem trước
    README.md                       hướng dẫn khôi phục
```

Đường dẫn chỉnh sửa chính xác chỉ gồm `README.md`, `AGENTS.md` tại workspace
và `source/DoAnTotNghiep/README.md`, `source/DoAnTotNghiep/AGENTS.md`.
Lưu bản gốc có khóa tệp/SHA256 trước khi viết; kiểm lại toàn bộ thân hai
AGENTS và các anchor README được tài liệu cũ tham chiếu. Ba tệp mới trong
`docs` được liệt kê trên. Không đổi `business-rules.md`, kế hoạch FIXLAB,
hồ sơ phê duyệt hoặc quy tắc kỹ thuật cũ.

Danh sách mọi tệp mới, số byte và trạng thái Git ở `inventory-after.csv/json`;
bản gốc bốn tài liệu và hash sau dọn ở manifest archive. Tệp công cụ/kiểm kê
do tác vụ tạo nằm riêng trong thư mục bằng chứng, không trở thành phụ thuộc
của website hoặc một kho nghiệp vụ mới.

## Số lượng và dung lượng

<!-- CLEANUP-METRICS-START -->
| Phạm vi | Tệp trước | Tệp sau | Byte trước | Byte sau |
|---|---:|---:|---:|---:|
| Workspace, cùng phạm vi không tính bằng chứng CLEANUP | 34.084 | 34.094 | 11.980.821.780 | 11.980.957.230 |
| Repository, cùng phạm vi, gồm metadata Git | 13.733 | 13.736 | 7.344.163.877 | 7.343.408.536 |
| Workspace thực tế, gồm bằng chứng CLEANUP | 34.084 | 34.125 | 11.980.821.780 | 12.006.053.465 |
| Repository thực tế, gồm bằng chứng CLEANUP | 13.733 | 13.767 | 7.344.163.877 | 7.368.504.771 |

Repository sau dọn:1.313 tracked,3 untracked mới;8.781 ignored cũ+31 tệp bằng chứng CLEANUP ignored;3.639 tệp metadata Git giữ nguyên.
Bộ bằng chứng CLEANUP có31 tệp/25.096.235 byte;
đã cộng vào hai dòng “thực tế” ở trên. Archive có7 tệp/1.677.631 byte, gồm1.669.773 byte tài liệu gốc.
Không có tệp cũ bị xóa/di chuyển. Dung lượng giải phóng thực tế vẫn là0 byte.

Đã đọc SHA256 đủ30.445 tệp ban đầu ngoài3.639 metadata Git;0 lỗi đọc.
Tìm thấy2.577 nhóm trùng nội dung/19.342 tệp;
9.877.231.945 byte trùng logic **không được coi là có thể xóa**.
`duplicates-before.json` chứa từng hash/đường dẫn; không có thao tác dedup.
<!-- CLEANUP-METRICS-END -->

Kích thước là byte logic, không phải block đĩa hoặc kết quả đo dung lượng
trống của Windows. Không tính số byte trùng SHA256 là số có thể xóa; không
dùng dao động dung lượng đĩa do ứng dụng khác làm số liệu giải phóng.

Các nhóm lớn ban đầu: repo `artifacts`6.660.125.906 byte; `bin`472.886.914;
workspace `.qa`4.441.120.426; source template gốc130.602.250. Đây là các nhóm
đường dẫn khác nhau, không cộng cả nhóm cha và nhóm con. Các số liệu chi tiết
ở `inventory-before.json` và `classification-before.csv`.

## Tệp chưa dọn và lý do

| Đường dẫn/nhóm | Bằng chứng và quyết định |
|---|---|
| `.qa/main-production-20261213/rollback/fixlab10-publish-20261210.zip` tại workspace |146.221.007 byte; gói rollback được duyệt, giữ nguyên |
| `artifacts/publish/fixlab10/runtimes/` và các bản DLL/PDB trong output khác | Có nội dung trùng nhưng khác vị trí nạp/receipt/chẩn đoán; không xóa symbol hoặc thay bằng hardlink |
| `artifacts/bin/MainPreparation/release/` |5 tệp helper vẫn được launcher gọi; giữ deps/runtimeconfig/DLL/EXE/PDB |
| `bin/`, `obj/` ở repo và các công cụ workspace | Cache/output có thể tái tạo về lý thuyết; chưa chứng minh toàn bộ đường dẫn không còn được dùng để debug/kiểm offline nên giữ |
| `node_modules`, package cache và template gốc | Có giá trị bảo trì/offline/đối chiếu; không xóa library, CSS, JavaScript, View hoặc Partial View từ việc không thấy tham chiếu |
| `.qa`, ảnh chụp, log, receipt, thư mục rỗng | Có thể là bằng chứng/fixture hoặc vị trí chờ ghi; giữ nguyên khi chưa xác định vòng đời |
|11 trial build receipt cũ | Hash drift có sẵn; giữ receipt, binary, fixture và script, không cập nhật hash để ép chạy |

Danh sách chính xác mọi tệp và quyết định A–G nằm trong
`classification-before.csv` (34.084 dòng dữ liệu), không chỉ liệt kê file
tracked. `scripts-and-tests-catalog.csv` có206 script/project bảo trì/kiểm;
không thực thi các SQL/script triển khai lịch sử. Danh sách thư mục rỗng,
file lớn, nhóm trùng SHA256 được giữ trong bộ kiểm kê. Phân loại F chỉ nhận
diện loại output/cache, không xác nhận một tệp đã đủ điều kiện xóa.

## Bằng chứng và giới hạn kiểm

Thư mục bằng chứng tại Git root:
`.qa/test-results/cleanup01-20261215/`. Kiểm kê toàn workspace có tracked,
untracked, ignored và metadata Git; không đi theo reparse point. Tệp do chính
lượt CLEANUP sinh trong thư mục bằng chứng này không tính vào phép so sánh
trước/sau của dữ liệu ban đầu, tránh tự đếm file kiểm kê đang được ghi.

Baseline:34.084 tệp,11.980.821.780 byte (kích thước logic),17.065 thư mục;
không có lỗi truy cập/reparse point. Trong repository:13.733 tệp tính cả
3.639 tệp metadata Git;1.313 tracked,0 untracked,8.781 ignored. `.git` được
giữ nguyên, không clean/reset/stage/commit/push.

Trước dọn:1.179 tệp bảo vệ được kiểm hash, gồm publish722 tệp (0 lệch),
MainPreparation, toàn RuntimeMain,4 keys ứng dụng ngoài workspace và các
nguồn/đích checkpoint. Hash backup và active config khớp receipt. Không
chạy script vận hành hoặc sửa receipt để vượt guard.

`node scripts/verify-handoff.cjs` đã thất bại ngay **trước khi chỉnh tài
liệu** với `Unexpected executable deployment SQL`.11 build receipt được
đối chiếu đều có hash drift có sẵn (1–40 mục mỗi receipt, không thiếu file).
Đây là giới hạn công cụ lịch sử, không phải lỗi do CLEANUP. Giữ nguyên
scripts/receipts; không tuyên bố bộ kiểm này đã PASS hoặc tái tạo trial.

Không cần build vì không thay nguồn/package/build config hoặc output.
Kiểm sau dọn tập trung hash toàn vẹn, chuỗi phụ thuộc startup, cú pháp và
liên kết tài liệu/tham chiếu tĩnh; không chạy lại suite FIXLAB.

Kết quả sau chỉnh tài liệu:

| Kiểm | Kết quả |
|---|---|
|722 tệp publish đối chiếu receipt | Đủ số lượng và tập đường dẫn,0 thiếu/0 thừa/0 lệch SHA256; `verify-publish.cjs` đạt kiểm không lẫn secret/test/data |
|1.179 tệp bảo vệ trước/sau |0 thiếu/0 đổi hash, gồm helper, launcher/scripts, active config, event/storage, keys, checkpoint và backup |
|1.311 tệp tracked ngoài README/AGENTS |0 đổi hash, bao gồm toàn bộ mã website, view, CSS/JS, project/package, scripts và tests |
| Mọi tệp có trước trong workspace |0 bị xóa; chỉ4 tài liệu cho phép thay đổi size/mtime,0 thay đổi metadata ngoài phạm vi lúc đối chiếu |
| Hai AGENTS và archive | Thân gốc nguyên byte;4 bản gốc và4 hash tài liệu sau dọn khớp manifest |
| Liên kết và tham chiếu | Liên kết cục bộ tài liệu mới và104 tham chiếu project/solution hợp lệ; giữ9 anchor lịch sử ở README app và anchor checklist workspace |
| Cú pháp |12 script PowerShell liên quan/helper/archive được parse,0 lỗi; `node --check scripts/verify-publish.cjs` đạt |
| Phụ thuộc runtime | Có ASP.NET Core10/.NET10; launcher, DLL, deps/runtimeconfig, cert/keys/binding/checkpoint và rollback không bị dọn |
| Git | Chỉ2 tệp tracked tài liệu sửa,3 tài liệu mới chưa stage; `git diff --check` đạt, không stage/commit/push |
| Khôi phục tài liệu | Đã chạy xem trước, xác nhận đúng4 đường dẫn và hash; không chạy `-Apply` trên tài liệu thật |

Không đo lại chức năng web hoặc SQL sau dọn vì không thay runtime và không
khởi động host. Không kết luận đã smoke bốn vai trò hoặc kiểm lại số hàng
database từ những kiểm hash này. Schema,318 phân công, GPA, tài khoản và
lịch sử được bảo vệ bằng việc không thực hiện bất kỳ thao tác SQL nào;
không tạo backup mới không cần thiết hoặc sao chép dữ liệu tổng hợp.

## Khôi phục và khởi động

Archive giữ SHA256 bản gốc và SHA256 tài liệu sau dọn. Công cụ restore phải
từ chối khi file đích đã bị chủ dự án chỉnh tiếp; không ghi đè thay đổi mới.
Chỉ khôi phục đúng4 tài liệu được liệt kê, giữ các tài liệu mới và tất cả
dữ liệu/binary hiện tại. Xem manifest tại archive để biết từng đường dẫn.

```powershell
# Chỉ xem trước, không ghi
& 'F:\DO_AN_TOT_NGHIEP\CLEANUP_ARCHIVE_20261215\RESTORE-DOCUMENTS.ps1'
# Chỉ dùng khi muốn trả bốn tài liệu về bản trước CLEANUP
& 'F:\DO_AN_TOT_NGHIEP\CLEANUP_ARCHIVE_20261215\RESTORE-DOCUMENTS.ps1' -Apply
```

Script kiểm reparse, mọi đường dẫn và hash trước ghi; khóa độc quyền và
kiểm lại từng đích lúc ghi. Nếu tài liệu đã được sửa tiếp thì dừng, so sánh
thủ công và chỉ hoàn tác phần CLEANUP. Khôi phục bốn tài liệu không phải
transaction toàn bộ: lỗi I/O giữa chừng phải đối chiếu từng dòng `Restored`
và manifest. Không ghi đè thay đổi của chủ dự án hay dùng `git reset --hard`.

Lệnh vận hành giữ nguyên tại workspace:

```powershell
.\KHOI_DONG_WEBSITE.ps1
```

URL: **https://localhost:5107/Account/Login**. Không dùng HTTP cùng cổng.
Giữ terminal mở khi sử dụng, dừng bằng Ctrl+C tại terminal của phiên đó.
Các kiểm RAM≥1,8GiB/C-F≥21GiB/identity/checkpoint/receipt vẫn giữ nguyên;
không được hạ guard hoặc đổi cấu hình để làm website chạy sau dọn.
