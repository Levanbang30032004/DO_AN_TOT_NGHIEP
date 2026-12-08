# FIXLAB-05 — bàn giao kỹ thuật ngày 08/12/2026

Từ `6b7cff22438798aab90f6a2cfa891b49f5123e54`. Đã lưu và sửa nguyện vọng thực tế
trên database tổng hợp hiện có. **Chờ chủ dự án nghiệm thu; chưa kích hoạt main,
chưa triển khai FIXLAB-06.** FIXLAB-02 R2 đã nghiệm thu; kết quả FIXLAB-03/04 giữ nguyên.

## Quyết định và chức năng

Chủ dự án đã phê duyệt riêng [kho nguyện vọng](fixlab05-storage-review.md) và quy tắc
**1–3 nguyện vọng, mỗi doanh nghiệp một lần**, thứ tự liên tục 1–N. Không hỏi lại
quyền thử nghiệm. Dùng DataProtection với key ring/purpose/binding riêng trong
vùng InternshipFiles hiện có; không dùng kho phương án FIXLAB-03 hoặc school-plan.dat.

- Student: xem đợt/học vụ/GPA/GVHD và liên hệ; tìm, lọc, phân trang, xem cơ sở/vị trí;
  chọn, bỏ chọn, tăng/giảm ưu tiên và lưu toàn bộ danh sách; xem phiên bản/lịch sử,
  trạng thái và bước tiếp theo. Có cảnh báo rời trang khi chưa lưu.
- Admin: xem học phần/GVHD và danh sách nguyện vọng; thống kê người đã/chưa đăng ký,
  nhu cầu NV1/NV2/NV3, chỉ tiêu và chỗ còn lại; tìm/lọc/phân trang, chi tiết và lịch sử;
  tải Excel theo bộ lọc và JSON đầu vào có phiên bản cho FIXLAB-06.
- Employer: giữ chức năng quản lý vị trí hiện có, không được xem toàn bộ nguyện vọng.
  Lecturer cũng không được cấp quyền này. Admin không sửa thay lựa chọn Student.

Lưu không tạo Applications, Placements, giữ chỗ, thông báo hoặc phân công. Các
nghiệp vụ ứng tuyển, phân bổ, tiếp nhận và kết quả chính thức vẫn độc lập.
Không ghi nguyện vọng vào AuditLogs, Notifications, CoverLetter hoặc EmployerNote.

## Kiểm tra nghiệp vụ và nhất quán

Server kiểm lại tài khoản/quyền, học phần chính thức đúng phạm vi/chương trình,
GPA 2.0–4.0, GVHD chính thức hợp lệ, đợt Open và thời hạn, ngành/vị trí/doanh nghiệp
đã duyệt và hoạt động, Deadline và sức chứa dùng chung `InternshipCapacity`.
Không yêu cầu tín chỉ tích lũy tối thiểu hoặc kiểm nợ môn. Không đổi GVHD/GPA.
Người đã có bố trí còn hiệu lực không được đăng ký mới.

Một lần lưu thay toàn bộ danh sách bằng một event mã hóa, giữ các phiên bản cũ.
Khóa tệp theo đợt/sinh viên có hiệu lực liên tiến trình; kiểm expected version,
requestId và fingerprint nguồn SQL dưới transaction Serializable/khóa quản trị
hiện có. Gửi lại cùng requestId/nội dung không tạo thêm phiên bản. Admin lấy
snapshot cùng khóa đợt để thống kê và xuất không bị trộn hai lần lưu.

Event ghi temp/write-through/flush/move, nối hash và checkpoint đầu chuỗi. Thiếu
phiên bản, mất đuôi đã xác nhận, sai key/binding hoặc sửa ciphertext bị chặn.
Lỗi ghi được báo tiếng Việt, yêu cầu tải lại đối chiếu phiên bản; không báo lưu
thành công khi chưa xác nhận. Một event bền vững đi trước head do crash được đọc
đối chiếu, không tự xóa hoặc áp dụng lại.

SQL không lưu nguyện vọng, nên không có dual-write assignment. SQL có thể thay
đổi sau khi lưu; mỗi lần xem kiểm lại nguồn/điều kiện/vị trí. Dữ liệu cũ được giữ
và gắn cảnh báo cần đối chiếu; không tự thay cơ sở hoặc bỏ lịch sử khi rút học phần.
FIXLAB-06 bắt buộc đọc lại SQL và phiên bản nguyện vọng trước phân bổ; JSON ghi rõ
`MustRevalidateSqlAndPreferences=true`, không phải kết quả hay cam kết còn chỗ.

## Cách nghiệm thu

Theo AGENTS.md, host của tác vụ được dừng sau kiểm thử. Mở lại từ Git root:

```powershell
Set-Location F:\DO_AN_TOT_NGHIEP\source\DoAnTotNghiep
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/start-fixlab05-trial.ps1
```

Script kiểm RAM tối thiểu 1.8 GiB, C/F ít nhất 20 GiB + dự trù 1 GiB, hash mã/binary,
cả hai cổng trống và ACL tệp bàn giao. Không build/reset/seed hoặc thay host đang có.
5127 chỉ cho POST nguyện vọng và đăng nhập; các ghi nghiệp vụ khác bị chặn.
5107 chỉ đọc, nguyện vọng và workflow mới trên main vẫn tắt.

Tài khoản được xác minh từ bàn giao hiện có, không reset mật khẩu. Tệp riêng ngoài Git:
`F:\DO_AN_TOT_NGHIEP\.qa\fixlab05\logins.json` (Admin, Student, MissingStudent,
Lecturer, Employer). Không đưa nội dung tệp này vào Git hoặc báo cáo công khai.

1. Student vào http://localhost:5127/Student/InternshipPreferences?roundId=211.
   Đây là fixture cũ `[TEST FIXLAB-02 R2 DESKTOP] 100 SV / 12 GV`, được tái sử dụng.
   Dùng menu **Nguyện vọng cơ sở thực tập** và chọn đợt tương ứng nếu đi từ dashboard.
2. Tìm/lọc cơ sở, sang trang tiếp, mở chi tiết và bấm **Thêm vào nguyện vọng của tôi**.
3. Ở http://localhost:5127/Student/InternshipPreferences/Mine?roundId=211,
   chọn 1–3 doanh nghiệp khác nhau, dùng ↑/↓ và **Lưu toàn bộ nguyện vọng**.
   Kiểm danh sách đã lưu và lịch sử. Fixture Student đang giữ phiên bản 5 với 3 lựa chọn;
   có thể chỉnh tiếp, không cần xóa dữ liệu hoặc đổi GPA.
4. Đăng nhập Admin, vào
   http://localhost:5127/Admin/InternshipPreferences/Registrations?roundId=211.
   Kiểm 103 học phần, 1 người đăng ký/102 chưa đăng ký tại thời điểm bàn giao;
   lọc trạng thái/cơ sở/ưu tiên, mở chi tiết, xuất Excel và JSON.
5. Excel chọn **sinh viên thỏa bộ lọc**, giữ toàn bộ lựa chọn của từng sinh viên;
   mỗi nguyện vọng một dòng, chưa đăng ký một dòng trống. Sheet `NhuCauToanDot`
   luôn thống kê toàn đợt; `PhamVi` giải thích phạm vi. Bộ lọc không giới hạn theo trang.
6. MissingStudent không có form lưu vì thiếu GPA/GVHD; Lecturer/Employer không có
   menu nguyện vọng và không truy cập danh sách Admin được.

Phiên kiểm thử dùng TimeProvider riêng trong cửa sổ hợp lệ sau tiếp nhận học phần;
không đổi đồng hồ máy hoặc bỏ guard. Website vận hành thông thường dùng thời gian thật.
Khi xong, dừng đúng phiên qua `scripts/stop-fixlab05-trial.ps1`; script đối chiếu
PID, command line, cổng và stop marker, không đóng ứng dụng khác.

## Bằng chứng

Kết quả cục bộ ở `.qa/test-results/fixlab05` (ngoài Git):

| Phần kiểm | Kết quả |
| --- | --- |
| Build bản cuối | 0 lỗi, 0 cảnh báo |
| Tra cứu/học vụ/phạm vi/sức chứa/worksheet học phần | 30/30; tái sử dụng phần còn phù hợp |
| Kho nguyện vọng/phiên bản/gửi lặp/đồng thời/quyền/restart/tamper/khôi phục | 37/37 |
| Guard cấu hình và main SELECT-only | 15/15; đối chiếu lại sau kiểm thử |
| Chrome thao tác lưu/đổi thứ tự/lọc/phân trang/Excel | Đã lưu phiên bản 4 và 5 qua giao diện; `browser-saved.json`, ảnh và workbook thật |
| Chrome quyền/token/dữ liệu đầu vào | 12/12, `chrome-continuation.json` |
| Chrome sau khởi động lại | 23/23, `chrome-restart.json`; 1440/1366/1024 px, không lỗi JS/CSS |
| Workbook tải từ Chrome, checkpoint, lỗi I/O và khôi phục | 16/16, `ui-storage-verification.json` |

Các lượt Chrome đầu phát hiện lỗi đường dẫn Razor partial (đã sửa); hai selector
bộ kiểm tính cả form layout và tên trường JSON sai (đã sửa công cụ, kiểm tiếp phần
còn lại, không lặp các lượt lưu đã đạt). Không coi lượt dừng trước đó là suite đạt.
Không chạy lại FIXLAB-02/03/04 hoặc bộ hồi quy toàn hệ thống.

Ảnh thực tế:

- [Student tìm cơ sở 1440](../.qa/test-results/fixlab05/student-catalog-1440.png).
- [Student biểu mẫu và danh sách đã lưu](../.qa/test-results/fixlab05/student-editor-1440.png).
- [Student sau restart 1366](../.qa/test-results/fixlab05/student-restart-1366.png).
- [Admin danh sách 1440](../.qa/test-results/fixlab05/admin-registrations-1440.png).
- [Admin danh sách 1024](../.qa/test-results/fixlab05/admin-registrations-1024.png).

Main giữ hash toàn bộ 41 bảng (40 nghiệp vụ + sysdiagrams), 369 cột nghiệp vụ,
22 trigger và 1 sequence. Thực tập #5 giữ 318 phân công, 3 thiếu GPA chưa phân công;
khóa luận #2 Draft, dữ liệu lịch sử/điểm giữ nguyên. Shared chỉ bổ sung vị trí
tổng hợp và một đối tác/tài khoản Employer tổng hợp qua service có sẵn, giữ các
bản ghi trước đó và 100 phân công fixture #211. Sau chuẩn bị fixture, toàn bộ
luồng nguyện vọng/Chrome/checkpoint không ghi bản ghi nghiệp vụ SQL.

## Vận hành và giới hạn

Mẫu [Trial](fixlab05.trial.example.json) và [Production](fixlab05.production.example.json)
đều mặc định tắt. Production yêu cầu đúng SQL/main, environment Production,
DeploymentId cố định, phê duyệt kích hoạt có nguồn, kho/keys riêng tư ngoài thư mục
publish/wwwroot/artifacts/bin/obj; từ chối reparse point và chồng kho/keys FIXLAB-03.
Main **chưa được phép bật**. Không chép nguyện vọng/tài khoản tổng hợp sang main.
Giữ `Internship:FileDirectory` đang phục vụ CV/báo cáo; đường dẫn trong mẫu cấu
hình chỉ là ví dụ, không tự đổi vùng lưu hoặc di chuyển các tệp hiện có.

Kho dùng key ring riêng `Internship:Preferences:KeyDirectory`, application name
gắn DeploymentId, Windows DPAPI theo tài khoản/máy chạy. Chuẩn bị key ring được
bảo vệ và ACL trước khi bật; ứng dụng không tự thay key ring bị mất. Dừng writer
trước khi đổi cấu hình/kho/keys hoặc publish. Kiểm đang dùng đúng dữ liệu, không
thay DeploymentId/path tùy ý vì binding sẽ chặn đọc kho cũ.

Checkpoint đã kiểm gồm tệp mã hóa, head/binding, keys và manifest hash nguồn SQL;
đã phục hồi event bị sửa từ bản sao, đọc lại đúng phiên bản. Đây là kiểm phục hồi
kho tệp; **chưa phục hồi toàn bộ SQL Server từ backup trong FIXLAB-05** và không
tạo database phục hồi mới. Trước kích hoạt chính thức cần checkpoint SQL + vùng
InternshipFiles + keys + cấu hình/manifest cùng mốc với writer dừng, backup
VERIFYONLY theo quy trình hiện hành. Thử phục hồi ở phạm vi được duyệt trước main.

Giới hạn hiện tại: kho tệp cục bộ, tối đa 1000 phiên bản/sinh viên/đợt; chưa kiểm
multi-node/network share. Khôi phục toàn bộ một checkpoint cũ hợp lệ phải đối chiếu
manifest và nguồn SQL; kho không có neo SQL mới để chống rollback do người có toàn
quyền hệ thống tệp. Không tự xóa/cắt lịch sử khi lỗi. Phần phân bổ, tranh chỉ tiêu,
tiếp nhận hoặc lịch sử thay đổi chính sách thuộc giai đoạn sau, chưa triển khai.

Đính chính điểm: hai học phần độc lập, thực tập 50/50, đồ án ba thành phần theo
trọng số xác nhận, công bố riêng. GV-08 tổng hợp theo tín chỉ loại khỏi phạm vi
hoàn thiện/báo cáo. Giữ code/dữ liệu/biên nhận cũ; đề xuất xử lý menu/đường dẫn cũ
ở tác vụ riêng được duyệt, không xóa dữ liệu hay mở rộng sửa trong FIXLAB-05.

## Mã nguồn và tài liệu

- `Features/Internship/Services/InternshipPreferenceService*.cs`: học vụ, danh mục,
  đăng ký, lịch sử, thống kê/Excel/đầu vào FIXLAB-06.
- `InternshipPreferenceDeployment.cs`, `InternshipPreferenceStore.cs`: guard,
  kho mã hóa, khóa, event/checkpoint và lỗi khôi phục.
- `Features/Internship/Controllers/InternshipPreferencesController.cs`,
  `ViewModels/InternshipPreferenceModels.cs`, `Views/Preferences/*.cshtml`.
- `wwwroot/css/internship-preferences.css`, `wwwroot/js/internship-preferences.js`,
  `Views/Shared/_DashboardSidebar.cshtml`, đăng ký DI trong `Program.cs` và cờ tắt
  trong `appsettings.json`.
- `tests/Gv03.Checks/Preference*.cs`, `fixlab05-*.cjs`, flags trong `Program.cs`;
  hook cookie tùy chọn trong `tests/Stage1.Checks/TestApp.cs`, mặc định không đổi
  hành vi bộ kiểm cũ. `scripts/start-fixlab05-trial.ps1`, `stop-fixlab05-trial.ps1`.
- Hai README, kế hoạch FIXLAB, tài liệu lưu trữ/cấu hình, business-rules và AGENTS
  ghi quyết định/phạm vi điểm. Không sửa entity/mapping/verifier/schema.

Không tự stage, commit hoặc push Git. Chưa đánh dấu nghiệm thu chính thức.
