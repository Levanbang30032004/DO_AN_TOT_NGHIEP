# Hướng dẫn kỹ thuật ASP.NET Core MVC

Phạm vi: ứng dụng trong thư mục này và cấu hình Skills của ứng dụng.
Git root nằm tại đây, bên trong workspace đồ án. Khi bắt đầu công việc,
**đọc và tuân thủ [quy tắc nghiệp vụ bàn giao](docs/business-rules.md)** nếu chưa đọc
trong phiên. Khi làm trong workspace đầy đủ, đọc thêm `AGENTS.md` ở workspace
(hai cấp phía trên); không dựa vào việc Codex tự nạp file ngoài Git root.
Bản nghiệp vụ bàn giao giữ các quyết định hiện hành; file này bổ sung hướng dẫn kỹ thuật.

## Bàn giao cuối ngày và README

Theo yêu cầu mới nhất của chủ dự án ngày 20/11/2026, khi hoàn tất công việc trong ngày,
cập nhật kết quả thực tế vào `README.md` tại Git root và README workspace khi có
workspace đầy đủ (hai cấp phía trên),
để chủ dự án tự commit và push. Mặc định không tự stage, commit hoặc push; chỉ thực hiện
nếu được yêu cầu rõ lại cho tác vụ cụ thể. Quy ước tự commit/push mỗi ngày trước đó
không còn áp dụng. Đối chiếu và giữ các chỉnh sửa riêng của chủ dự án trong hai README;
không đưa dữ liệu sinh viên hoặc thông tin bí mật vào tài liệu bàn giao.
Quy trình đầy đủ nằm ở mục "Kết thúc công việc và cập nhật README" trong quy tắc chung.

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
