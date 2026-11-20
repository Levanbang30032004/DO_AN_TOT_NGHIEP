using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.ViewModels;
using DoAnTotNghiep.Security;
using DoAnTotNghiep.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Controllers;

[Authorize]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class AccountController(AccountService accounts, PasswordRecoveryService recovery, DoAnDbContext db,
    RegistrationService registration, InitialPasswordService initialPasswords, ILogger<AccountController> logger) : Controller
{
    [AllowAnonymous, HttpGet]
    public IActionResult Register() => User.Identity?.IsAuthenticated == true ? RedirectToAction(nameof(Dashboard)) : RedirectToAction(nameof(RegisterEmployer));

    // Giữ URL cũ để giải thích rõ; không còn nhánh tạo Student công khai.
    [AllowAnonymous, AcceptVerbs("GET", "POST")]
    public IActionResult RegisterStudent()
    {
        Response.StatusCode = StatusCodes.Status410Gone;
        return View("StudentRegistrationClosed");
    }

    [AllowAnonymous, HttpGet]
    public async Task<IActionResult> RegisterEmployer()
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction(nameof(Dashboard));
        var model = new RegisterEmployerViewModel();
        await PopulateRegistrationAsync(model);
        return View(model);
    }

    [AllowAnonymous, HttpPost, EnableRateLimiting("account-registration")]
    public async Task<IActionResult> RegisterEmployer(RegisterEmployerViewModel model)
    {
        await PopulateRegistrationAsync(model);
        if (!ModelState.IsValid) return View(model);
        try
        {
            var result = await registration.EmployerAsync(model);
            if (result.Success) return RedirectToAction(nameof(RegistrationSubmitted));
            ModelState.AddModelError(result.Field ?? "", result.Error!);
        }
        catch (SqlException ex) { RegistrationUnavailable(model, ex, "Hệ thống tạm thời chưa xử lý được đăng ký. Bạn hãy tải lại và thử sau ít phút."); }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException sql)
        { RegistrationUnavailable(model, sql, "Hệ thống tạm thời chưa xử lý được đăng ký. Bạn hãy tải lại và thử sau ít phút."); }
        return View(model);
    }

    [AllowAnonymous, HttpGet]
    public IActionResult RegistrationSubmitted() => View();

    private async Task PopulateRegistrationAsync(RegisterAccountViewModel model)
    {
        model.RegistrationOpen = false;
        model.RegistrationLoadFailed = false;
        var previousTimeout = db.Database.GetCommandTimeout();
        try
        {
            // Các truy vấn dựng form nhỏ; báo gián đoạn sớm nếu bị giao dịch khác giữ khóa.
            // Khôi phục timeout trước khi thực hiện transaction ghi đăng ký.
            db.Database.SetCommandTimeout(5);
            model.RegistrationOpen = await registration.IsOpenAsync();
        }
        catch (SqlException ex)
        {
            RegistrationUnavailable(model, ex, "Hệ thống tạm thời chưa tải được dữ liệu đăng ký. Bạn hãy thử tải lại sau ít phút.");
        }
        finally { db.Database.SetCommandTimeout(previousTimeout); }
    }

    private void RegistrationUnavailable(RegisterAccountViewModel model, SqlException ex, string message)
    {
        model.RegistrationOpen = false;
        model.RegistrationLoadFailed = true;
        Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        Response.Headers.RetryAfter = "10";
        logger.LogWarning("Chức năng đăng ký tạm thời gián đoạn. Mã lỗi SQL: {SqlErrorNumber}", ex.Number);
        ModelState.AddModelError("", message);
    }

    [AllowAnonymous, HttpGet]
    public IActionResult Login(string? returnUrl = null, bool formExpired = false)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction(nameof(Dashboard));
        ViewData["FormExpired"] = formExpired;
        return View(new LoginViewModel { ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null });
    }

    [AllowAnonymous, HttpPost, EnableRateLimiting("account-login")]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            var user = await accounts.FindByEmailAsync(model.Email);
            var verification = accounts.Verify(user, model.Password);
            var accessRoles = user is null ? [] : AccountService.AccessRoles(user);
            if (user is null || verification == PasswordVerificationResult.Failed || accessRoles.Length == 0)
            {
                ModelState.AddModelError("", "Email hoặc mật khẩu chưa đúng, hoặc tài khoản chưa được phép đăng nhập.");
                return View(model);
            }
            if (verification == PasswordVerificationResult.SuccessRehashNeeded &&
                !await accounts.ReplacePasswordAsync(user, model.Password))
            {
                ModelState.AddModelError("", "Thông tin tài khoản vừa thay đổi. Bạn hãy đăng nhập lại.");
                return View(model);
            }
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, accounts.Principal(user),
                new AuthenticationProperties { IsPersistent = false });
            if (Url.IsLocalUrl(model.ReturnUrl)) return LocalRedirect(model.ReturnUrl!);
            return LocalRedirect(AppRoles.Dashboard(accessRoles[0]));
        }
        catch (SqlException)
        {
            ModelState.AddModelError("", "Chưa kết nối được hệ thống dữ liệu. Bạn hãy thử lại sau.");
            return View(model);
        }
    }

    [HttpGet]
    public IActionResult Dashboard()
    {
        var role = AppRoles.DefaultRole(User);
        return role is null ? RedirectToAction(nameof(AccessDenied)) : LocalRedirect(AppRoles.Dashboard(role));
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Success"] = "Bạn đã đăng xuất.";
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous, HttpGet]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    [HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [HttpPost, EnableRateLimiting("account-login")]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await db.Users.Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .Include(u => u.Student).Include(u => u.Lecturer)
            .Include(u => u.CompanyCompanyNavigation).SingleAsync(u => u.UserId == User.UserId());
        if (accounts.Verify(user, model.CurrentPassword) == PasswordVerificationResult.Failed)
            ModelState.AddModelError(nameof(model.CurrentPassword), "Mật khẩu hiện tại chưa đúng.");
        else if (accounts.Verify(user, model.NewPassword) != PasswordVerificationResult.Failed)
            ModelState.AddModelError(nameof(model.NewPassword), "Bạn hãy chọn mật khẩu mới khác mật khẩu hiện tại.");
        else if (await accounts.ReplacePasswordAsync(user, model.NewPassword))
        {
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, accounts.Principal(user));
            TempData["Success"] = "Đã đổi mật khẩu. Các phiên đăng nhập cũ sẽ được kết thúc.";
            return RedirectToAction(nameof(ChangePassword));
        }
        else ModelState.AddModelError("", "Tài khoản vừa thay đổi. Bạn hãy thử lại.");
        return View(model);
    }

    [AllowAnonymous, HttpGet]
    public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

    [AllowAnonymous, HttpPost, EnableRateLimiting("account-recovery")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        if (!recovery.DeliveryAvailable)
        {
            Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            ModelState.AddModelError("", "Dịch vụ email chưa được cấu hình. Bạn hãy liên hệ quản trị để được hỗ trợ.");
            return View(model);
        }
        try
        {
            var user = await accounts.FindByEmailAsync(model.Email);
            if (user is { IsActive: true } && AccountService.Roles(user).Length > 0)
                await recovery.SendDevelopmentEmailAsync(user);
            return RedirectToAction(nameof(ForgotPasswordConfirmation));
        }
        catch (SqlException)
        {
            ModelState.AddModelError("", "Chưa kết nối được hệ thống dữ liệu. Bạn hãy thử lại sau.");
            return View(model);
        }
    }

    [AllowAnonymous, HttpGet]
    public IActionResult ForgotPasswordConfirmation() => View();

    [AllowAnonymous, HttpGet]
    public async Task<IActionResult> ResetPassword(string? token)
    {
        if (token is null || await recovery.ValidateAsync(token) is null) return View("ResetPasswordInvalid");
        return View(new ResetPasswordViewModel { Token = token });
    }

    [AllowAnonymous, HttpPost, EnableRateLimiting("account-login")]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        if (!await recovery.ResetAsync(model.Token, model.NewPassword)) return View("ResetPasswordInvalid");
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Success"] = "Đã đặt lại mật khẩu. Bạn hãy đăng nhập bằng mật khẩu mới.";
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous, HttpGet]
    public async Task<IActionResult> SetInitialPassword(string? token)
    {
        if (await initialPasswords.ValidateAsync(token) is null) return View("InitialPasswordInvalid");
        return View(new ResetPasswordViewModel { Token = token! });
    }

    [AllowAnonymous, HttpPost, EnableRateLimiting("account-login")]
    public async Task<IActionResult> SetInitialPassword(ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        if (!await initialPasswords.SetAsync(model.Token, model.NewPassword)) return View("InitialPasswordInvalid");
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Success"] = "Đã thiết lập mật khẩu. Bạn có thể đăng nhập bằng email được cấp.";
        return RedirectToAction(nameof(Login));
    }

    [Authorize(Roles = AppRoles.Student), HttpGet]
    public async Task<IActionResult> EditProfile()
    {
        var id = User.UserId();
        var student = await db.Students.AsNoTracking().Include(s => s.StudentNavigation).SingleOrDefaultAsync(s => s.StudentId == id);
        return student is null ? NotFound() : View(new StudentProfileEditForm {
            PhoneNumber = student.StudentNavigation.PhoneNumber, Skills = student.Skills });
    }

    [Authorize(Roles = AppRoles.Student), HttpPost]
    public async Task<IActionResult> EditProfile(StudentProfileEditForm model)
    {
        if (!ModelState.IsValid) return View(model);
        var id = User.UserId();
        var student = await db.Students.Include(s => s.StudentNavigation).SingleOrDefaultAsync(s => s.StudentId == id);
        if (student is null) return NotFound();
        // Chỉ nhận hai trường được phép; không nhận UserId, mã, lớp, email, GPA hay tín chỉ.
        student.StudentNavigation.PhoneNumber = ManagementSupport.Clean(model.PhoneNumber);
        student.Skills = ManagementSupport.Clean(model.Skills);
        await db.SaveChangesAsync();
        TempData["Success"] = "Đã cập nhật điện thoại và kỹ năng cá nhân.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var userId = User.UserId();
        var user = await db.Users.AsNoTracking().SingleAsync(u => u.UserId == userId);
        var fields = new List<ProfileField>();
        StudentProfileDetails? studentProfile = null;
        if (User.IsInRole(AppRoles.Student))
        {
            var profile = await db.Students.AsNoTracking().Include(s => s.Class).ThenInclude(c => c.Major).ThenInclude(m => m.Department)
                .SingleOrDefaultAsync(s => s.StudentId == userId);
            if (profile is not null)
            {
                studentProfile = new StudentProfileDetails(profile.StudentCode, profile.Class.ClassName,
                    profile.Class.Major.MajorName, profile.Class.Major.Department.DepartmentName,
                    profile.Class.CohortYear, profile.Skills);
                fields.Add(new("Mã sinh viên", profile.StudentCode));
                fields.Add(new("Lớp", profile.Class.ClassName));
                fields.Add(new("Ngành", profile.Class.Major.MajorName));
                fields.Add(new("Khoa", profile.Class.Major.Department.DepartmentName));
                fields.Add(new("Kỹ năng", profile.Skills ?? "Chưa cập nhật"));
            }
        }
        if (User.IsInRole(AppRoles.Lecturer))
        {
            var profile = await db.Lecturers.AsNoTracking().SingleOrDefaultAsync(l => l.LecturerId == userId);
            if (profile is not null) fields.Add(new("Mã giảng viên", profile.LecturerCode));
        }
        if (User.IsInRole(AppRoles.Employer))
        {
            var profile = await db.Companies.AsNoTracking().SingleOrDefaultAsync(c => c.CompanyId == userId);
            if (profile is not null) fields.Add(new("Doanh nghiệp", profile.CompanyName));
        }
        return View(new ProfileViewModel(user.FullName, user.Email, user.PhoneNumber,
            AppRoles.All.Where(User.IsInRole).ToArray(), fields) {
                AvatarUrl = user.AvatarUrl, Student = studentProfile });
    }
}
