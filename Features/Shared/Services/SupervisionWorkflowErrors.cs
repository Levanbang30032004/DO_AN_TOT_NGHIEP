using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace DoAnTotNghiep.Features.Shared.Services;

public sealed class SupervisionWorkflowErrors:IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if(context.Exception is not (IOException or InvalidDataException or CryptographicException or JsonException))return;
        context.ExceptionHandled=true;context.Result=new ContentResult{StatusCode=409,ContentType="text/plain; charset=utf-8",
            Content="Chưa đọc/ghi được kho phương án an toàn. Không chốt lại hoặc tạo phương án thay thế. Admin cần đối chiếu bản sao lưu đồng bộ database, thư mục Supervision và DataProtection keys trước khi thử lại."};
    }
}
