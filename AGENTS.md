# Hướng dẫn kỹ thuật ASP.NET Core MVC

## Phạm vi GV-08 theo yêu cầu mới nhất — 30/11/2026

Chủ dự án xác nhận nghiệm thu kỹ thuật GV-07, yêu cầu tiếp tục từ commit
`2b8a96a75f44b79ecbfab4750c4e6693e7074221` để hoàn thiện GV-08. Các phạm vi
“chỉ GV-06”, “GV-08 chưa triển khai” bên dưới là lịch sử. Không chạy lại
MainApply GV-07. Main hiện có 40 bảng nghiệp vụ + sysdiagrams, 22 trigger,
một sequence; GV-08 không đổi schema và chỉ kiểm main bằng thao tác đọc.

- Tổng hợp đúng sinh viên, hai đăng ký chính thức thuộc cùng phiên bản chương
  trình GV-01 được xác nhận; dùng tín chỉ của phiên bản gắn với đăng ký lịch sử.
  Không thay bằng ánh xạ mới, không hardcode/fallback tín chỉ. Phiên bản Retired
  có xác nhận gốc vẫn là căn cứ lịch sử; Draft không được dùng.
- Hai điểm nguồn phải có biên nhận công bố còn hiệu lực qua FinalResultService;
  điểm lưu khác NULL không đủ. Không kiểm lại GPA hiện tại/nợ môn/tín chỉ tích
  lũy để phủ nhận điểm đã công bố. Giữ kiểm chứng phiếu, chính sách, thẩm định,
  hội đồng và phân công nguồn; không tính lại điểm học phần.
- Decimal: (thực tập × tín chỉ thực tập + đồ án × tín chỉ đồ án) / tổng tín chỉ;
  chỉ làm tròn cuối hai chữ số, AwayFromZero. 0 hợp lệ, thiếu không thành 0.
  Không quy đổi GPA toàn khóa, điểm chữ/hệ 4 hoặc xếp loại tốt nghiệp.
- Nếu có nhiều lần học, Admin chọn rõ hai đăng ký/kết quả và ghi căn cứ. Không
  tự lấy điểm cao nhất hoặc lần mới nhất. Lựa chọn đã công bố được giữ khi thu
  hồi để đối chiếu và xác nhận lại; batch cần căn cứ mới, không tự chọn lần học.
- Biên nhận riêng `GV08.CombinedResult` trong AuditLogs, append-only. Preview
  có hạn và gắn Admin/nguồn/phiên bản; công bố đơn/danh sách kiểm lại trong
  transaction Serializable. Thu hồi có lý do; nguồn đổi/thu hồi phải ẩn điểm
  tổng hợp hiện hành và yêu cầu đối chiếu, thu hồi, xem trước, xác nhận lại.
- Chỉ Admin quản lý/xuất danh sách; Student chỉ xem/tải kết quả của chính mình.
  Không mở thêm quyền tổng hợp cho Lecturer/Employer. Giữ đúng bốn vai trò.
- Kiểm GV-08 có phạm vi, tái sử dụng DB tổng hợp và fixture; không reset GV-07,
  không tạo DB, không đưa dữ liệu giả vào main, không chạy lại 456 hồi quy.
  Chạy tuần tự, kiểm RAM/C/F, giữ ít nhất 20 GiB cộng dự trù; không sửa SQL
  Server hoặc đóng ứng dụng người dùng. Không stage/commit/push.


## Phạm vi GV-07 được yêu cầu riêng — 30/11/2026

Tiếp tục từ commit `4534859` để triển khai GV-07: hội đồng, lịch, phân công
doanh nghiệp đồ án và ba thành phần GVHD/ThesisEnterprise/DefenseCouncil.
Các mô tả “lượt hiện tại chỉ GV-06”, “chưa triển khai GV-07” và phạm vi GV-03
ở phần lịch sử bên dưới không thay thế yêu cầu GV-07 riêng đang thực hiện.
Không tự đặt trọng số; chỉ Admin nhập đủ ba trọng số dương, tổng 100%, nguồn
và xác nhận theo đợt. Điểm mới theo từng sinh viên, không tự dùng phiếu nhóm
hoặc điểm phản biện; kết quả hội đồng do người được chỉ định xác nhận theo
biên bản và phiếu thành viên, không tự lấy trung bình. GV-06 giữ nguyên,
GV-08 chưa triển khai. Không tạo lịch/điểm/biên bản giả trên main.
Mã và SQL dùng chung/rehearsal đã có; trạng thái triển khai cuối cùng ở hai
README và docs/stage3-deployment.md. Giữ toàn bộ quy tắc bảo toàn/guard bên dưới.

## Chính sách điểm đã thống nhất — 30/11/2026

- Hai học phần có phiếu độc lập; không lấy điểm doanh nghiệp/GVHD của học phần
  này để dùng cho học phần khác. Bảo toàn phiếu, chính sách và biên nhận lịch sử.
  Mỗi học phần có riêng phiếu doanh nghiệp và riêng phiếu GVHD; không tự sao
  chép, kế thừa hoặc chuyển điểm giữa thực tập chuyên ngành và đồ án tốt nghiệp.
- GV-06: thực tập chuyên ngành = (điểm doanh nghiệp + điểm GVHD) / 2, tỷ lệ 50/50.
  Chỉ áp dụng cho đợt mới được Admin xác nhận; không tính lại kết quả 60/40 đã
  công bố. Đây là chính sách triển khai theo yêu cầu, chưa khẳng định là văn bản
  chính thức của trường khi chưa có nguồn đối chiếu. Decimal, làm tròn hai chữ số.
- GV-07 mới sẽ gồm đúng ba thành phần: GVHD, doanh nghiệp và hội đồng bảo vệ.
  Không dùng phản biện như một thành phần điểm độc lập trong công thức mới.
  Trọng số cấu hình phải tổng 100%, không tự đặt khi chưa được xác nhận.
- GV-08 mới sẽ tổng hợp theo tín chỉ của đúng chương trình GV-01:
  (điểm thực tập × tín chỉ thực tập + điểm đồ án × tín chỉ đồ án) / tổng tín chỉ.
  Không hardcode tín chỉ hoặc tự điền dữ liệu còn thiếu.
- Lượt hiện tại chỉ triển khai GV-06; chưa bật chính sách/công thức GV-07/GV-08.
  Đợt mới cần Admin xác nhận 50/50 trước khi chấm; không tự dùng 60/40 mặc định.
  Các công thức đồ án hai thành phần trong lịch sử vẫn được giữ để bảo toàn
  dữ liệu cũ. Phần chính sách mới dùng danh sách thành phần hỗ trợ hai hoặc ba
  điểm, nhưng không tự gán trọng số đồ án.


Phạm vi: ứng dụng trong thư mục này và cấu hình Skills của ứng dụng.
Git root nằm tại đây, bên trong workspace đồ án. Khi bắt đầu công việc,
**đọc và tuân thủ [quy tắc nghiệp vụ bàn giao](docs/business-rules.md)** nếu chưa đọc
trong phiên. Khi làm trong workspace đầy đủ, đọc thêm `AGENTS.md` ở workspace
(hai cấp phía trên); không dựa vào việc Codex tự nạp file ngoài Git root.
Bản nghiệp vụ bàn giao giữ các quyết định hiện hành; file này bổ sung hướng dẫn kỹ thuật.

## Phát triển trên main và kiểm thử có phạm vi — quyết định mới nhất 29/11/2026

- Giai đoạn 3 đã được chủ dự án cho phép xử lý tương thích và triển khai trên
  `DO_AN_TOT_NGHIEP`. Từ nay tập trung hoàn thiện chức năng trên môi trường main;
  chỉ kiểm phần thay đổi hoặc có lý do thực tế cần xác nhận. Không mặc định chạy
  lại toàn bộ 17 console/12 Chrome, không giảm chất lượng kiểm thử liên quan.
- Hai khác biệt được duyệt là giữ `dbo.sysdiagrams` và column_id=12 của
  `Companies.VerifiedByUserId`. SQL và startup verifier tiếp tục so sánh toàn bộ
  metadata bằng hai fingerprint chính xác cho schema sạch/schema main thực tế.
  Mọi biến thể khác phải bị chặn; không bỏ qua bảng/cột/constraints hoặc tắt guard.
- Main hiện có 35 bảng nghiệp vụ, bảng phụ sysdiagrams và 10 trigger. Stage3 bật
  trong cấu hình Development cục bộ đang kết nối main; appsettings.json bàn giao
  vẫn tắt mặc định cho môi trường chưa kiểm chứng. Không chép cấu hình bí mật.
- Dữ liệu thử có ghi vẫn dùng DB tổng hợp chung khi phù hợp. Main chỉ dùng dữ
  liệu nghiệp vụ thật được cung cấp/phê duyệt; không nhập fixture, tự tạo/reset
  tài khoản, GPA, chương trình, tín chỉ, mapping hoặc danh sách học phần.
- Tái sử dụng backup và bản phục hồi hiện có khi còn phù hợp. Nếu sửa script,
  kết quả rehearsal mới phải ràng buộc đúng hash script mới, hash backup, schema
  trước/sau và đối chiếu dữ liệu; giữ manifest cũ làm lịch sử. Không tạo DB mới
  theo chức năng/lần chạy hoặc bộ artifacts mới 10–20 GiB; giữ dự trù 20 GiB.
- Nếu có lỗi thực sự ảnh hưởng an toàn dữ liệu, dừng thao tác ghi và báo nguyên
  nhân. Ngoài trường hợp đó, thực hiện hết tác vụ đã được cấp phép; không xin
  duyệt lại thiết kế/quyền triển khai Giai đoạn 3 đã thống nhất.
- GV-01/GV-02 đã mở trên main, chờ nguồn đào tạo/học phần chính thức để nhập qua
  chức năng đã có. GV-03 là bước tiếp theo sau nghiệm thu; chưa tự triển khai
  nghiệp vụ phân công mới trong lượt triển khai này. Không stage/commit/push.

## Database kiểm thử và triển khai — 29/11/2026

- Tái sử dụng `DO_AN_STAGE1_TEST_STAGE3_20261128` làm database kiểm thử tổng hợp
  dùng chung khi phù hợp. Không tạo database mới theo chức năng hoặc theo mỗi
  lần chạy; không chạy lại Initialize/reset/seed để làm sạch database đang có.
- Chỉ tạo bản phục hồi riêng khi cần kiểm chứng backup/triển khai và được chủ
  dự án cho phép. Bản phục hồi main chứa dữ liệu thật: bảo vệ như main, không
  đưa fixture giả vào, không nối vào môi trường thử tổng hợp, không chạy host,
  worker, email/thông báo hoặc đưa dữ liệu ra dịch vụ ngoài.
- Database kiểm thử tạm chỉ được dọn sau khi xác minh đúng tên, chỉ có dữ liệu
  tổng hợp, không còn cần dùng và đã được cho phép. Dùng SQL Server để DROP đúng
  tên; không xóa MDF/LDF trực tiếp hoặc cưỡng chế ngắt session chưa xác định.
  Giữ database dùng chung, DoAn, aaa, database hệ thống và mọi backup hiện có.
- Chủ dự án đã phê duyệt triển khai Giai đoạn 3 vào main có điều kiện: đủ dung
  lượng; đúng server/database; schema tương thích với SQL đã kiểm chứng; writer
  dừng; backup/CHECKSUM/VERIFYONLY và phục hồi thực tế đạt; dữ liệu/tệp/keys được
  đối chiếu. Không cần duyệt lại thiết kế 5 bảng đã thống nhất. Khi một điều kiện
  chưa đạt, dừng trước DDL main và báo kết quả, không bỏ guard hoặc sửa baseline
  để tiếp tục. Chỉ bật Stage3 sau khi schema và startup verifier đã đạt.
- Các kết quả và lệnh cũ trong tài liệu là lịch sử, không tự cấp quyền tạo thêm
  tài nguyên hoặc chạy lại toàn bộ kiểm thử. Chỉ kiểm phần đổi/cần xác nhận;
  tuân thủ dự trù dung lượng và artifacts dùng chung. Runner deployment-tool
  mặc định chỉ đọc database dùng chung; harness tạo database tổng hợp riêng là
  đường chạy lịch sử, cần phê duyệt riêng và opt-in rõ ràng, không dùng mặc định.
- Phê duyệt triển khai không cấp quyền tự gán chương trình/tín chỉ/học phần,
  sửa tài khoản/GPA/điểm hoặc tự stage/commit/push. Trạng thái triển khai và phần
  còn thiếu được ghi ở đầu hai README và docs/stage3-deployment.md tại Git root.

## Bàn giao cuối ngày và README

Theo yêu cầu mới nhất của chủ dự án ngày 20/11/2026, khi hoàn tất công việc trong ngày,
cập nhật kết quả thực tế vào `README.md` tại Git root và README workspace khi có
workspace đầy đủ (hai cấp phía trên),
để chủ dự án tự commit và push. Mặc định không tự stage, commit hoặc push; chỉ thực hiện
nếu được yêu cầu rõ lại cho tác vụ cụ thể. Quy ước tự commit/push mỗi ngày trước đó
không còn áp dụng. Đối chiếu và giữ các chỉnh sửa riêng của chủ dự án trong hai README;
không đưa dữ liệu sinh viên hoặc thông tin bí mật vào tài liệu bàn giao.
Quy trình đầy đủ nằm ở mục "Kết thúc công việc và cập nhật README" trong quy tắc chung.

## Quản lý dung lượng và output — 29/11/2026

- Trước mỗi lần build, restore hoặc kiểm thử, kiểm tra dung lượng ổ hệ thống và
  tất cả ổ chứa output. Duy trì **ít nhất 20 GiB trống trên mỗi ổ**, đồng thời
  dự trù thêm đủ dung lượng cho mức sử dụng cao nhất của tác vụ sắp chạy.
  Nếu dự kiến không đủ, dừng trước khi chạy và báo dung lượng còn thiếu.
- Tái sử dụng **một thư mục `artifacts` tại Git root** cho các project và lần
  kiểm thử; trong workspace đầy đủ là `source/DoAnTotNghiep/artifacts`.
  Không tạo một bộ output 10–20 GiB mới theo ngày hoặc theo mỗi lần kiểm thử.
  Chỉ giữ output đang cần sử dụng; không giữ đồng thời nhiều bản Debug/Release
  cũ không cần thiết.
- Đặt log và kết quả kiểm thử riêng ngoài output có thể dọn, ví dụ
  `.qa/test-results` tại Git root. Dữ liệu nghiệp vụ tiếp tục dùng kho riêng;
  không trộn App_Data, StudentImports, file bàn giao hoặc keys với artifacts.
- Không sao chép App_Data, StudentImports, cấu hình bí mật hoặc DataProtection
  keys không cần thiết vào output build. Việc sửa cấu hình build để ngăn sao
  chép phải được rà soát riêng; quy định này không tự cấp quyền sửa csproj,
  dependency hoặc cơ chế vận hành trong tác vụ chỉ dọn dung lượng.
- Khi output tăng bất thường, rà soát việc PDB, DLL và runtime bị sao chép lặp
  giữa các project kiểm thử và các configuration. Không giảm số ca, phạm vi
  hoặc chất lượng kiểm thử để tiết kiệm dung lượng.
- Sau kiểm thử, dọn output tạm do chính tác vụ tạo sau khi xác minh có thể tái
  tạo và không chứa dữ liệu cần giữ. Xóa theo danh sách tệp và đường dẫn tuyệt
  đối đã kiểm chứng; không đi theo reparse point, không xóa cả thư mục cha
  chỉ dựa vào tên, không dùng `git clean -fdx` hay dọn TEMP toàn hệ thống.
- Luôn loại tệp tracked, source và thay đổi chưa commit, toàn bộ .git, SQL,
  MDF/LDF/BAK, mọi App_Data/StudentImports kể cả bản sao trong output, cấu hình,
  keys, cache package offline, clone/source tạm cần giữ, fixtures nguồn, log,
  kết quả kiểm thử, tài liệu và backup khỏi danh sách xóa. Chưa chắc thì giữ.
- Ghi dung lượng trước/sau các lượt kiểm thử lớn, output còn giữ và kết quả kiểm
  tra thực tế vào hai README theo quy ước bàn giao. Không tự stage/commit/push.

## Kiến trúc và dữ liệu

- Giữ ASP.NET Core MVC .NET 10, C#, Razor Views, HTML, CSS, JavaScript và
  EF Core 10 Database First. Không chuyển sang SPA, Blazor hoặc Code First.
- Theo cấu trúc hiện có: controller điều phối HTTP, service xử lý nghiệp vụ,
  view model phục vụ biểu mẫu/hiển thị, Razor chỉ trình bày.
- DbContext ở `Data/DoAnDbContext.cs`; entity ở `Models/Entities`.
  Không tự scaffold lại, ghi đè entity hoặc sinh migration.
  Đề xuất schema/index phải dừng ở mức kiến nghị để duyệt riêng.
- Giữ cơ chế cookie/claims, PasswordHasher và phân quyền hiện có.
  Ví dụ Identity hoặc migration trong Skill không phải yêu cầu thay cơ chế ứng dụng.
- Giữ nguyên package/dependency, target framework và tài nguyên template khi
  tác vụ không yêu cầu thay chúng; không tự cài thư viện frontend hoặc API ngoài.

## Tổ chức source theo chức năng

Từ 27/11/2026, mở [PROJECT_MAP](PROJECT_MAP.md) và
[hướng dẫn bảo trì](docs/MAINTENANCE_GUIDE.md) để tìm code. Controller theo vai trò
và nghiệp vụ dùng chung nằm trong `Features/<nhóm>/{Controllers,Services,ViewModels,Views}`
khi có thành phần tương ứng; Admin giữ `Areas/Admin/{Controllers,Services,ViewModels,Views}`.
Namespace theo đường dẫn. Không tạo lại các thư mục Services/Controllers phẳng ở root.
Các view Internship/Thesis/Evaluation dùng chung theo nghiệp vụ; layout, sidebar,
dashboard và ViewComponent view vẫn theo convention `Views/Shared`.
`_ViewImports.cshtml` và `_ViewStart.cshtml` ở project root áp dụng cho Features,
Views và Areas; Admin/module có override riêng. `Program.cs` bổ sung vị trí tìm view
Features, giữ URL/route và lifetime DI cũ. Giữ DbContext, entity và URL static asset
ở các vị trí được nêu dưới đây. Xem `docs/source-moves.csv` khi tra đường dẫn cũ.

## Đọc giao diện trước khi thiết kế

- Đọc view, view model liên quan, layout, partial, CSS và JavaScript đang được nạp.
- Dashboard dùng Gentelella/Bootstrap 3: đọc
  [layout dashboard](Views/Shared/_DashboardLayout.cshtml),
  [layout Admin](Areas/Admin/Views/Shared/_AdminLayout.cshtml), các partial liên quan,
  [admin.css](wwwroot/css/admin.css) và [account.css](wwwroot/css/account.css).
- Trang công khai/tài khoản dùng Boldo: đọc
  [layout công khai](Views/Shared/_Layout.cshtml),
  [layout tài khoản](Views/Shared/_AuthLayout.cshtml),
  [site.css](wwwroot/css/site.css) và CSS của trang.
- Giữ các giá trị thực tế theo từng phạm vi: dashboard navy `#2a3f54`,
  điểm nhấn `#1abb9c`/`#71dfc4`, nền `#f4f6f9`; trang công khai/tài khoản
  navy `#0a2640`, mint `#65e4a3`, nền `#f3f7f5`; thẻ trắng.
  Đối chiếu CSS trước khi dùng, không đồng nhất cưỡng ép hai template.
- Ưu tiên CSS tùy chỉnh có phạm vi; giữ tài nguyên Gentelella và Boldo riêng,
  không nạp chéo hoặc sửa trực tiếp bundle của vendor để chỉnh một trang.
- Tham khảo layout/CSS thực tế phía trên. Tài liệu tích hợp lịch sử ở thư mục
  docs của workspace đầy đủ không phải phụ thuộc để clone/build repository riêng.

## Sử dụng Skills

Skills của project nằm tại `.agents/skills`; dùng project này làm thư mục làm việc
khi cần Codex tự nhận diện chúng. Không cài vào phạm vi toàn máy.

- `ui-ux-pro-max`: ưu tiên cho UI/UX, accessibility và responsive.
  Đọc tài nguyên giao diện phía trên trước khi dùng. Skill chưa có stack MVC/Razor:
  dùng hướng dẫn UX phù hợp, không thay bằng `--stack html-tailwind`.
  Giữ font/icon đang có; đề xuất palette/package trong dữ liệu không thay thế template.
  Script dùng Python standard library; trên Windows dùng `python -B` nếu cần.
  Không tự cài Python/package, persist design system hoặc dùng `--force`.
- `aspnet-core`: chọn `references/ui-mvc.md` cho mô hình ứng dụng này;
  chỉ đọc thêm tài liệu phù hợp với tác vụ, không tạo lại ứng dụng từ template mới.
- `optimizing-ef-core-queries`: dùng khi rà soát/tối ưu truy vấn EF;
  giữ nguyên kết quả nghiệp vụ, quyền truy cập và Database First.
  Phân biệt nhận định từ source với kết quả đo; không tự áp dụng đề xuất index/schema.
- `run-tests`: đọc
  [ngữ cảnh kiểm tra của project](.agents/skill-overlays/dotnet-test/run-tests.md)
  trước khi chọn lệnh. Không coi chương trình kiểm tra console là xUnit/MSTest/NUnit.
  Skill phụ được tham chiếu nhưng chưa có không được tự động cài thêm.
- Không dùng `design` hoặc `ui-styling` để phát triển giao diện MVC;
  không chạy luồng cài React, shadcn/ui, Tailwind, TypeScript hoặc Gemini của chúng.
  `brand`, `design-system`, `slides`, `banner-design` không thuộc quy trình phát triển
  MVC mặc định; chỉ xem xét trong tác vụ riêng phù hợp. Giữ nguyên các Skill cũ.

## Nguồn cài đặt đã ghim

Mã commit đầy đủ dưới đây được xác minh với GitHub và ghi lại ngày 18/11/2026
trước khi cài. Đây là phiên bản snapshot theo commit; nguồn không khai báo SemVer
riêng cho ba Skill này. Không tự cập nhật sang commit mới hơn hoặc ghi đè Skill đã có.

| Skill | Nguồn tại đúng commit | Commit GitHub đầy đủ |
| --- | --- | --- |
| aspnet-core | [openai/skills](https://github.com/openai/skills/tree/49f948faa9258a0c61caceaf225e179651397431/skills/.curated/aspnet-core) | `49f948faa9258a0c61caceaf225e179651397431` |
| optimizing-ef-core-queries | [dotnet/skills](https://github.com/dotnet/skills/tree/2877c712edc20643b72f64e2983b168e6661d607/plugins/dotnet-data/skills/optimizing-ef-core-queries) | `2877c712edc20643b72f64e2983b168e6661d607` |
| run-tests | [dotnet/skills](https://github.com/dotnet/skills/tree/2877c712edc20643b72f64e2983b168e6661d607/plugins/dotnet-test/skills/run-tests) | `2877c712edc20643b72f64e2983b168e6661d607` |

`ui-ux-pro-max` là bản cục bộ đã có và được giữ nguyên; không gán commit nguồn
hoặc phiên bản upstream khi chưa có bằng chứng.
