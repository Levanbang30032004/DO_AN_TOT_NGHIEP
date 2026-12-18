using System.Security.Cryptography;
using System.Text.Json;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Features.Account.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Data.SqlClient;

namespace DoAnTotNghiep.Features.Account.Controllers;

[AllowAnonymous, Route("Account/SetStudentAccountPassword"),
    ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class StudentAccountSetupController(StudentAccountMailStore store, StudentAccountMailService mail,
    ILogger<StudentAccountSetupController> logger) : Controller
{
    private const string Form = "~/Features/Account/Views/Account/SetStudentAccountPassword.cshtml";
    private const string Invalid = "~/Features/Account/Views/Account/StudentAccountPasswordUnavailable.cshtml";

    [HttpGet]
    public IActionResult Set()
    {
        if (!store.Configured) return NotFound();
        Response.Headers["Referrer-Policy"] = "no-referrer";
        return View(Form, new ResetPasswordViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("account-login")]
    public async Task<IActionResult> Set(ResetPasswordViewModel model)
    {
        if (!store.Configured) return NotFound();
        Response.Headers["Referrer-Policy"] = "no-referrer";
        if (!ModelState.IsValid) return View(Form, model);
        try
        {
            if (!await mail.SetPasswordAsync(model.Token, model.NewPassword)) return View(Invalid);
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData["Success"] = "Đã thiết lập mật khẩu. Hãy đăng nhập bằng email được cấp.";
            return RedirectToAction("Login", "Account");
        }
        catch (Exception e) when (e is SqlException or IOException or UnauthorizedAccessException or CryptographicException or JsonException)
        {
            logger.LogWarning("Student account setup could not complete ({ErrorType}).", e.GetType().Name);
            Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            return View(Invalid);
        }
    }
}
