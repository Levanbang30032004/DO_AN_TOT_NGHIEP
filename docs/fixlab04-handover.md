# FIXLAB-04 — Đề tài sau phân công GVHD

Triển khai từ `2b89f636649c08c09589f1acde3b8058467525b7`. FIXLAB-02 R2 giữ
trạng thái đã nghiệm thu; FIXLAB-03 giữ kết quả kỹ thuật, chưa nghiệm thu
hoặc kích hoạt main. Phê duyệt tệp FIXLAB-03 không được áp dụng cho đề tài.

## Quyết định nghiệp vụ của chủ dự án — 08/12/2026

Chủ dự án đã chọn **“Đồng ý lịch đề xuất trên (khuyến nghị)”** cho đề xuất:
GVHD ghi nhận nội dung đã trao đổi trong thời gian đăng ký của đợt **Open**;
Admin duyệt nội dung đến hạn kết thúc đăng ký; Admin vẫn chốt đề tài sau
hạn đó. Giữ Admin là người duyệt/chốt, không mở sửa đề tài đã chốt. Đây là
phê duyệt riêng cho lịch mới; không đổi lịch các đợt đang có hoặc sửa DB.

## Luồng và dữ liệu tái sử dụng

- CourseEnrollments giữ học phần và GVHD chính thức. Màn hình ba vai trò
  bắt đầu từ đăng ký học phần, kể cả sinh viên chưa có nhóm hoặc GVHD.
- ThesisGroups/ThesisGroupMembers giữ hình thức cá nhân/nhóm và đại diện.
  Chỉ xử lý nhóm có thành viên đủ điều kiện, cùng GVHD chính thức và đợt.
- GVHD ghi nhận tên, mô tả/mục tiêu/nội dung, yêu cầu và công nghệ trong
  ThesisTopics; tạo đúng một ThesisRegistration Pending của nhóm, priority1.
  Không dùng AuditLogs/Notifications/cột ghi chú hoặc tệp để lưu đề tài.
- Admin duyệt/từ chối nội dung qua ThesisTopicService; ghi chú sử dụng đúng
  DepartmentHeadNote. Từ chối cần lý do; GVHD có thể điều chỉnh trong hạn.
- Sau hạn đăng ký, Admin chốt bằng ThesisAssignmentService hiện có. Kiểm
  Serializable/khóa đợt, phiên bản, GPA/học phần/thành viên, GVHD, chỉ tiêu
  đề tài và MaxThesisQuota. Không thay CourseEnrollments hay chọn GVHD mới.
- ThesisRegistration Approved là đề tài chính thức; sau đó dùng nguyên
  ThesisMilestones, ThesisSubmissions, báo cáo chung theo đại diện, hội đồng
  và chấm điểm. Không đổi đề tài/điểm/báo cáo đã công bố.

Để thực hiện thứ tự học phần → GVHD → đề tài, đợt có danh sách học phần
chính thức đã tiếp nhận được mở trong lịch hợp lệ mà chưa cần đề tài đã
duyệt trước. Luồng cũ với đề tài được duyệt vẫn được hỗ trợ. Trang danh sách
đợt, readiness và service dùng cùng điều kiện; mở đợt không xác nhận GPA
hoặc đăng ký của từng sinh viên.

Luồng nguyện vọng cũ và dữ liệu lịch sử được giữ. Sau khi GVHD đã ghi nhận
đề tài sau phân công, màn hình nguyện vọng không ghi đè đăng ký đó và sinh
viên không phải nhập lại. Nhóm có nhiều đăng ký/lịch sử cũ được dẫn về điều
phối hiện có; không xóa hoặc thay nguyện vọng để ép vào luồng mới.

## Phạm vi giản lược

Trao đổi diễn ra qua thông tin liên hệ hiện có; GVHD ghi nhận nội dung đã
thống nhất. Chưa triển khai chat, vòng phản hồi/đồng thuận riêng của từng
thành viên, hoặc yêu cầu đổi đề tài sau chốt. ThesisTopics có
ProposedByStudentId nhưng chưa có quan hệ phiên trao đổi/phiếu chấp thuận
hai phía hoặc quy trình thay đổi sau chốt trong các bảng đã đối chiếu.
Không khẳng định cột này đủ cho toàn bộ vòng đời đó; chưa mở quyền sinh
viên tự xác nhận hoặc tạo luồng duyệt mới. Các phần này cần quyết định
riêng nếu muốn triển khai, không chặn luồng GVHD ghi nhận → Admin duyệt/chốt.

## Kiểm thử và trạng thái bàn giao

Build0 lỗi/0 cảnh báo; native cuối15/15 trên database tổng hợp hiện có.
Kiểm trường hợp chưa GVHD đã qua ở lượt trước khi fixture được phân công;
hai lượt đầu phát hiện lỗi dịch projection/collection trong EF, đã sửa và
tiếp tục cùng fixture, không reset hoặc tạo đợt trùng.

| Phạm vi kiểm mới | Kết quả |
| --- | --- |
| Native SQL/service | 15/15: quan hệ học phần/GVHD, nhóm cùng giảng viên, quyền, stale/ghi trùng, từ chối/sửa/duyệt/chốt đúng hạn, khóa đề tài chính thức |
| Kiểm hẹp giao dịch cuối | 5/5: xóa snapshot trước giao dịch duyệt/chốt để đọc lại dưới khóa, xác nhận sau Details cùng scope, không đổi24 phân công hoặc ghi vào nhóm nghiệm thu#91 |
| Chrome ghi nhận và duyệt | 33/33: Student lập cá nhân, Lecturer ghi nhận, Admin từ chối và duyệt lại, lý do thật, ngăn chốt sớm, tìm/lọc/phân trang20+7, ba vai trò ở1440/1366/1024px |
| Chrome chốt và báo cáo | 14/14: chốt thật sau hạn, chặn chốt trùng, chuyển đợt InProgress qua UI, nộp PDF và Lecturer xem báo cáo thực tế |
| Chrome sau restart | 13/13: trạng thái/tệp còn nguyên, sai nhóm/sai đợt, CSRF, main chặn ghi, không lỗi JS/CSS |
| Bàn giao đợt mới | 8/8: Student đủ điều kiện, nhóm nghiệm thu chưa có đề tài, Lecturer có form ghi nhận thật, Admin không thể duyệt/chốt nội dung chưa tồn tại; số liệu toàn đợt lấy từ SQL |
| SQL/tệp | Nhóm#90 chỉ có1 đăng ký Approved, đề tài#26, báo cáo#6 tải riêng tư được;24 GVHD chính thức giữ nguyên,3 thiếu GPA chưa phân công |
| Bảo toàn | Shared giữ hash mọi bản ghi trước FIXLAB-04; main41 bảng giữ hash,40 nghiệp vụ +sysdiagrams,318=158 School+160 Auto,3 thiếu GPA, khóa luận#2 Draft |

Đợt tổng hợp#110:27 hồ sơ sẵn có,24 phân công và3 thiếu GPA chưa phân
công. Nhóm native#89 và nhóm Chrome#90 đã đi qua ghi nhận/duyệt/chốt;
nhóm#90 nộp báo cáo thật. TimeProvider riêng được chuyển qua hạn để kiểm,
không đổi đồng hồ hệ thống, lịch hoặc GPA. Không chạy lại FIXLAB-02/03.

Lượt chuẩn bị đợt#111 bị SQL51205 chặn AssignedAt ở tương lai khi dùng
đồng hồ kiểm sau hạn. Transaction phân công rollback; giữ nguyên guard và
đợt này với27 đăng ký chưa phân công, không sửa timestamp/reset/xóa. Đợt
nghiệm thu#112 được chuẩn bị riêng bằng thời gian thực, qua cùng service
và đủ guard; không dùng#111 để nghiệm thu. Bằng chứng bị chặn được giữ trong
`setup-blocked-history.json`. Đây là giới hạn của harness khi tạo phân công
với clock tương lai, không nới trigger hoặc đưa dữ liệu thử lên main.

Nguồn chính: `ThesisAgreementService*.cs`, `ThesisTopicService.Agreement.cs`,
`ThesisAgreementController`, `ThesisAgreementModels`, hai view dùng chung,
`thesis-agreement.css/js`; mở rộng guard của ThesisRound/Registration/
Group/Assignment và readiness. Không sửa entity, mapping, schema/verifier.

## Nghiệm thu trực tiếp

**Trạng thái mở host ở lượt tiếp tục:** HEAD `29b8a6f`,31 tệp mã nguồn và
binary khớp biên nhận build, không cần build hoặc chạy lại các bộ đã đạt.
Website đang chạy phục vụ chủ dự án nghiệm thu; PID26028/command line và
cả hai cổng5107/5127 khớp manifest. Chrome bàn giao cuối trên đúng binary
đạt8/8: nhóm#91 chưa có nội dung, form Lecturer hoạt động, Student không
tự ghi nhận, Admin thấy đúng27/24/1/26 và không thể duyệt/chốt đề tài trống.
Ảnh `owner-*.png` và `chrome-handover.json` đã cập nhật từ lượt cuối.
Main5107 chỉ đọc, workflow mới tắt;5127 chỉ ghi đúng phạm vi tổng hợp.

RAM lúc mở host1,92 GiB, trước Chrome1,72 GiB, bàn giao1,60 GiB; C/F cuối
103,58/44,12 GiB. Giữ20 GiB dự trữ+dự trù1 GiB, artifacts chung. Những lượt
thiếu RAM trước đó dừng trước startup; không đóng ứng dụng người dùng hoặc
hạ guard. `handover-verdict.json` lưu đối chiếu cuối; `continuation-checkpoint.json`
cập nhật host đang chạy/Chrome cuối đạt. Chưa stage/commit/push.

Đợt mới **#112 — [TEST FIXLAB-04 OWNER REAL CLOCK]**,27 đăng ký,24 đã có
GVHD,3 thiếu GPA. Một nhóm kỹ thuật#92 có đề tài chính thức từ bài kiểm
giao dịch bổ sung; thống kê toàn đợt là27/24/1/26, không dùng số mẫu cố định.
Nhóm cá nhân#91 của Student đã được tạo qua
UI để mở ngay biểu mẫu GVHD; **chưa ghi nhận/duyệt/chốt đề tài cho nhóm này**.
Tài khoản sẵn có, không reset mật khẩu, bàn giao ngoài Git trong tệp ACL
riêng: `F:\DO_AN_TOT_NGHIEP\.qa\fixlab04\logins.json`.

- Student: http://localhost:5127/Student/ThesisAgreement?roundId=112
- Lecturer: http://localhost:5127/Lecturer/ThesisAgreement?roundId=112
- Admin: http://localhost:5127/Admin/ThesisAgreement?roundId=112
- Kết quả kiểm đã lưu: chọn đợt#110, nhóm#90; mốc/báo cáo thực tế vẫn còn.

1. Student vào **Khóa luận của tôi** từ menu, chọn#112. Xem học vụ, GVHD,
   thông tin liên hệ và nhóm; mở chi tiết đề tài. Trao đổi với GVHD ngoài hệ
   thống theo thông tin liên hệ, không tự xác nhận đề tài.
2. Đăng nhập Lecturer, vào **Sinh viên và đề tài**, chọn#112, tìm mã
   `D261202SV002`, mở chi tiết. Nhập tên/mô tả/mục tiêu/nội dung/yêu cầu/
   công nghệ rồi chọn **Ghi nhận và gửi Admin duyệt**.
3. Admin chọn cùng đợt/nhóm. Duyệt nội dung hoặc từ chối có lý do. Nếu từ
   chối, GVHD sửa và gửi lại trong hạn. Không chọn lại GVHD và không yêu cầu
   sinh viên đăng ký lại nguyện vọng.
4. Sau khi nội dung được duyệt, Admin chờ hết hạn rồi chốt. Để kiểm ngay
   trên môi trường tổng hợp, chạy một lần từ Git root:

   ```powershell
   .\scripts\advance-fixlab04-owner.ps1
   ```

   Công cụ yêu cầu nội dung đã được Admin duyệt, kiểm hash, dừng đúng host
   theo manifest, tăng riêng TimeProvider3 ngày và khởi động lại. Không đổi
   thời gian máy/SQL/lịch. Cần đủ RAM; nếu chưa mở lại thì dùng
   `scripts/start-fixlab04-trial.ps1` sau khi đủ tài nguyên. Đăng nhập lại
   sau restart; không chạy lại công cụ tăng giờ đã hoàn tất.
5. Admin tải lại chi tiết, **Chốt đề tài chính thức**, sau đó vào Quản lý
   đợt khóa luận chuyển đúng#112 sang **Đang thực hiện**. Student mở **Mốc
   và báo cáo**, nộp báo cáo chung qua đại diện. Mốc cuối yêu cầu PDF+ZIP;
   mốc tiến độ đầu nhận PDF. Lecturer mở cùng nhóm để theo dõi/phản hồi.

Host chỉ cho ghi nghiệp vụ đề tài/nhóm/báo cáo và chuyển trạng thái của
đúng#110/#112; các đợt cũ và main5107 chỉ đọc. FIXLAB-03 tắt trong host
FIXLAB-04, không sửa kết quả/kho/keys cũ. Các endpoint ngoài phạm vi ghi bị
chặn rõ, không bỏ phân quyền bên trong ứng dụng. Start/stop kiểm RAM/đĩa,
PID/command line/cổng/hash; không thay host của người dùng hoặc mở5117.

## Triển khai main và phần còn lại

Mã dùng đúng40 bảng hiện có, không cần migration/DDL, mapping hay kho tệp
đề tài mới. Có thể triển khai cùng ứng dụng sau khi chủ dự án nghiệm thu;
phiên nghiệm thu main vẫn chỉ đọc, chưa thử ghi đề tài main. Danh sách học
phần/GVHD/lịch hợp lệ phải có trước; khóa luận main#2 còn Draft được giữ
nguyên, không tự mở đợt hoặc sửa lịch để chạy nghiệp vụ.

Chưa có chat/đề xuất riêng của Student/đồng thuận từng thành viên/thay đề
tài sau chốt. Giữ cách GVHD ghi nhận nội dung đã trao đổi theo phạm vi đã
được duyệt. Không tự đánh dấu nghiệm thu FIXLAB-04; chưa sang FIXLAB-05.

Bằng chứng tại Git root `.qa/test-results/fixlab04`: `native.json`,
`chrome-record.json`, `chrome-finalize.json`, `chrome-restart.json`,
`chrome-handover.json`, `sql-after.json`, `main-read-only.json`,
`owner-ready.json`, `owner-group.json`, `build-receipt.json`, manifest và
ảnh `owner-student.png`, `owner-lecturer-form.png`, `owner-admin-roster.png`,
`admin-official-restart-1024.png`, `student-progress-restart.png`.
Kiểm bổ sung: `final-write-guard.json`; `guard-first-attempt.json` ghi lượt
đầu cần tải lại nhóm sau trigger SQL điền GVHD, đã sửa riêng mô phỏng redirect
của bài kiểm và tái dùng#92, không bỏ kiểm quyền hoặc xóa nhóm.

## Mã nguồn thay đổi

- `Features/Thesis/Services/ThesisAgreementService.cs` và `.Details.cs`: đọc
  CourseEnrollments → nhóm/đề tài, scope, thống kê/lọc/phân trang, phiên bản,
  liên kết GVHD và điều kiện chốt; điều phối chốt qua service hiện có.
- `ThesisTopicService.cs` và `.Agreement.cs`: ghi nhận trong hạn mới, liên
  kết đúng nhóm, tái sử dụng duyệt/từ chối và ghi chú hiện có.
- `ThesisAssignmentService`, `ThesisGroupService`, `ThesisRegistrationService`,
  `ThesisRoundService`, `RoundReadinessService`: giữ GVHD, chặn xung đột,
  bảo vệ đăng ký đã ghi nhận, mở đợt sau tiếp nhận học phần đúng thứ tự.
- `ThesisAgreementController`, `ThesisAgreementModels`, Views
  `ThesisAgreement/{Index,Details}`, liên kết nhóm/sidebar và
  `wwwroot/css/thesis-agreement.css`, `js/thesis-agreement.js`.
- `NotificationService`: whitelist đúng role cho liên kết xem đề tài;
  `Program.cs`: DI; kiểm Gv03 `Agreement*.cs`/`fixlab04*.cjs`, script host.
- Hai README và kế hoạch FIXLAB ghi trạng thái bàn giao, không tự nghiệm thu.

Không stage/commit/push; không thay entity/schema, GPA-01 hoặc nghiệp vụ
lưu trữ FIXLAB-03.
