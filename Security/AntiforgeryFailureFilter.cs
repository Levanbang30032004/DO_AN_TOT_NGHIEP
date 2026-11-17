using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Core.Infrastructure;
using Microsoft.AspNetCore.Mvc.Filters;

namespace DoAnTotNghiep.Security;

// Lỗi CSRF xảy ra trước action; bộ lọc kết quả thông thường không chạy ở đây.
public sealed class AntiforgeryFailureFilter : IAlwaysRunResultFilter
{
    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is not IAntiforgeryValidationFailedResult) return;

        // Vẫn từ chối thao tác, không gửi lại dữ liệu hoặc mật khẩu của form cũ.
        context.HttpContext.Response.Headers.CacheControl = "no-store";
        context.HttpContext.Response.Headers.Pragma = "no-cache";
        var route = context.ActionDescriptor.RouteValues;
        if (HttpMethods.IsPost(context.HttpContext.Request.Method) &&
            route.TryGetValue("controller", out var controller) &&
            string.Equals(controller, "Account", StringComparison.OrdinalIgnoreCase) &&
            route.TryGetValue("action", out var action) &&
            string.Equals(action, "Login", StringComparison.OrdinalIgnoreCase))
        {
            // Chuyển sang GET để lấy token mới; không tự thử lại thông tin đăng nhập.
            context.Result = new RedirectToActionResult("Login", "Account", new { area = "", formExpired = true });
            return;
        }
        context.Result = new ViewResult
        {
            ViewName = "~/Views/Shared/FormExpired.cshtml",
            StatusCode = StatusCodes.Status400BadRequest
        };
    }

    public void OnResultExecuted(ResultExecutedContext context) { }
}
