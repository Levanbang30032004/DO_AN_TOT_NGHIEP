using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Security;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = AppRoles.Admin), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class StudentsController(StudentAccountService service, StudentExcelService excel,
    StudentImportStore previews, StudentHandoverStore handovers, StudentAccountMailService mail,
    StudentAccountMailStore mailStore, ILogger<StudentsController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? search, int? classId, int page = 1)
    {
        ViewData["StudentEmailHistory"] = mailStore.Configured;
        return View(await service.ListAsync(search, classId, page));
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var form = new CreateStudentForm { Classes = await service.ClassesAsync() };
        return View(form);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateStudentForm form)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var result = await service.CreateAsync(form, User.UserId());
                var row = result.Rows.Single();
                if (row.UserId is int id && result.HandoverId is not null)
                    return CreatedView(new(id, row.Input.FullName, row.Input.Email, result.HandoverId, OfferMail(result)));
                foreach (var error in row.Errors) ModelState.AddModelError("", error);
            }
            catch (Exception ex) when (IsExpected(ex)) { AddError(ex); }
        }
        form.Classes = await service.ClassesAsync();
        return View(form);
    }

    [HttpGet]
    public IActionResult Import() => View(new StudentImportModel([]));

    [HttpGet]
    public async Task<IActionResult> Template() => File(excel.Template((await service.ClassesAsync()).Select(c => c.Label).ToArray()),
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "MauImportSinhVien.xlsx");

    [HttpPost, RequestSizeLimit(StudentExcelService.MaxFileBytes + 1024 * 1024)]
    public async Task<IActionResult> Preview(IFormFile? file)
    {
        if (file is null) ModelState.AddModelError("", "Chọn file Excel cần kiểm tra.");
        else
        {
            try
            {
                var inputs = await excel.ReadAsync(file);
                var rows = await service.ValidateAsync(inputs);
                return View("Import", new StudentImportModel(rows, previews.Save(User.UserId(), inputs)));
            }
            catch (Exception ex) when (ex is not OutOfMemoryException and not OperationCanceledException)
            {
                logger.LogWarning("Không đọc/kiểm tra được file import sinh viên. Loại lỗi: {ErrorType}", ex.GetType().Name);
                ModelState.AddModelError("", ex is InvalidDataException ? ex.Message : "Không đọc được file Excel. Kiểm tra file mẫu hoặc thử lại khi hệ thống dữ liệu sẵn sàng.");
            }
        }
        return View("Import", new StudentImportModel([]));
    }

    [HttpPost]
    public async Task<IActionResult> ConfirmImport(string? previewId)
    {
        var inputs = previews.Take(User.UserId(), previewId);
        if (inputs is null) ModelState.AddModelError("", "Bản xem trước đã hết hạn, đã xử lý hoặc thuộc phiên khác. Hãy tải lại file để kiểm tra.");
        else
        {
            try
            {
                var result = await service.SaveAsync(inputs, User.UserId());
                Response.Headers["Referrer-Policy"] = "no-referrer";
                return View("Import", new StudentImportModel(result.Rows, Saved: true, HandoverId: result.HandoverId,
                    MailBatchId: OfferMail(result)));
            }
            catch (Exception ex) when (IsExpected(ex)) { AddError(ex); }
        }
        return View("Import", new StudentImportModel([]));
    }

    [HttpPost]
    public IActionResult DownloadHandover([FromForm] string? token)
    {
        var file = handovers.Take(User.UserId(), token);
        Response.Headers["Referrer-Policy"] = "no-referrer";
        if (file is null)
        {
            Response.StatusCode = StatusCodes.Status410Gone;
            return View("HandoverUnavailable");
        }
        return File(file, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "BanGiaoTaiKhoanSinhVien.xlsx");
    }

    [HttpPost]
    public async Task<IActionResult> ReissuePassword(int id, string? passwordVersion)
    {
        try
        {
            var result = await service.ReissueAsync(id, passwordVersion, User.UserId());
            if (result is not null) return CreatedView(result);
            TempData["ManagementError"] = "Không thể cấp lại: tài khoản đã thay đổi, đang khóa, thiếu hồ sơ hoặc không có quyền Student. Hãy tải lại danh sách.";
        }
        catch (Exception ex) when (IsExpected(ex))
        {
            logger.LogWarning("Cấp lại mật khẩu sinh viên thất bại: {ErrorType}", ex.GetType().Name);
            TempData["ManagementError"] = ManagementSupport.DatabaseError(ex);
        }
        return RedirectToAction(nameof(Index));
    }

    private IActionResult CreatedView(StudentCreatedModel result)
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";
        return View("Created", result);
    }

    private Guid? OfferMail(StudentProvisionResult result)
    {
        try { return mail.Offer(User.UserId(), result.NewAccounts); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or CryptographicException or InvalidOperationException)
        {
            logger.LogWarning("Không tạo được lượt gửi email sau khi cấp tài khoản ({ErrorType}).", e.GetType().Name);
            ViewData["StudentEmailNotice"] = "Tài khoản đã được tạo. Chưa mở được lượt gửi email. Bạn vẫn có thể tải Excel bàn giao.";
            return null;
        }
    }
    private static bool IsExpected(Exception ex) => ex is SqlException or DbUpdateException or InvalidOperationException;
    private void AddError(Exception ex)
    {
        logger.LogWarning("Chưa lưu được tài khoản sinh viên: {ErrorType}", ex.GetType().Name);
        ModelState.AddModelError("", ex is InvalidOperationException ? ex.Message : ManagementSupport.DatabaseError(ex));
    }
}
