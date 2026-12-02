using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Hosting;

namespace Gv08Checks;
internal static partial class AcceptanceDemo
{
    private static partial async Task Host(DemoFactory app){
        var state=Load(app);
        using var client=app.CreateClient(new(){AllowAutoRedirect=false,HandleCookies=false});client.Timeout=TimeSpan.FromMinutes(2);
        var builder=WebApplication.CreateBuilder();builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://localhost:5117");
        builder.Services.AddDataProtection().SetApplicationName("DoAnAcceptanceControl").PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(app.Folder,"control-keys")));
        builder.Services.AddAntiforgery(o=>o.Cookie.Name="DoAnAcceptance.Control");
        await using var proxy=builder.Build();
        async Task<bool> IsAdmin(HttpContext c){
            using var request=new HttpRequestMessage(HttpMethod.Get,"/_demo/admin-access");if(c.Request.Headers.TryGetValue("Cookie",out var cookie))request.Headers.TryAddWithoutValidation("Cookie",cookie.ToArray());
            using var response=await client.SendAsync(request);return response.StatusCode==HttpStatusCode.NoContent;
        }
        proxy.Run(async context=>{
            if(context.Connection.RemoteIpAddress is{} remote&&!IPAddress.IsLoopback(remote)){context.Response.StatusCode=403;return;}
            if(context.Request.Path=="/_demo"||context.Request.Path=="/_demo/phase"){
                if(HttpMethods.IsPost(context.Request.Method)){
                    if(!await IsAdmin(context)){context.Response.StatusCode=403;await context.Response.WriteAsync("Cần đăng nhập Admin của môi trường kiểm thử.");return;}
                    try{await context.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(context);}catch(AntiforgeryValidationException){context.Response.StatusCode=400;return;}
                    var form=await context.Request.ReadFormAsync();var phase=form["phase"].ToString();
                    if(phase is not ("proposal" or "registration" or "execution" or "defense" or "reporting" or "completion")){context.Response.StatusCode=400;return;}
                    app.Clock.Set(phase);context.Response.Redirect("/_demo");return;
                }
                var token=context.RequestServices.GetRequiredService<IAntiforgery>().GetAndStoreTokens(context);
                var html="<!doctype html><html lang='vi'><meta charset='utf-8'><meta name='viewport' content='width=device-width'><title>Môi trường kiểm thử đồ án</title><body style='font:16px system-ui;background:#f4f6f9;color:#2a3f54;max-width:1000px;margin:40px auto;padding:24px'><h1>Môi trường kiểm thử · 22 giảng viên / 321 sinh viên</h1><p>Dữ liệu tổng hợp trong database kiểm thử dùng chung. Website chính ở cổng 5107 được giữ riêng.</p>"+
                    $"<p>Mốc nghiệp vụ hiện tại: <strong>{app.Clock.GetUtcNow().ToOffset(TimeSpan.FromHours(7)):dd/MM/yyyy HH:mm} UTC+7</strong> · {app.Clock.Phase}. Không đổi đồng hồ máy tính.</p><p><a href='/Account/Login'>Đăng nhập</a> · <a href='/Account/Dashboard'>Tổng quan theo vai trò</a></p>"+
                    $"<p>Thực tập #{state.InternshipRound} · khóa luận #{state.ThesisRound} · chương trình tổng hợp #{state.Program}. Hồ sơ cũ được giữ nguyên.</p>"+
                    $"<p><a href='/Admin/CourseEnrollments?module=Internship&roundId={state.InternshipRound}'>Danh sách thực tập</a> · <a href='/Admin/CourseEnrollments?module=Thesis&roundId={state.ThesisRound}'>Danh sách khóa luận</a> · <a href='/Admin/Supervision?module=Internship&roundId={state.InternshipRound}'>Phân công giảng viên</a></p>"+
                    $"<p><a href='/Admin/ThesisTopics?roundId={state.ThesisRound}'>22 đề tài</a> · <a href='/Admin/ThesisWorkflow?roundId={state.ThesisRound}'>Nhóm và nguyện vọng</a> · <a href='/Admin/InternshipAllocation?roundId={state.InternshipRound}'>Phân bổ thực tập</a> · <a href='/Admin/Progress'>Tiến độ và thẩm định</a></p>"+
                    $"<p><a href='/Admin/ThesisDefense?roundId={state.ThesisRound}'>Hội đồng và lịch bảo vệ</a> · <a href='/Admin/InternshipGrading?roundId={state.InternshipRound}'>Điểm thực tập</a> · <a href='/Admin/CombinedResults/{state.AddedStudents.First()}'>Kết quả tổng hợp mẫu</a></p>"+
                    "<p>Các trọng số, phiếu và biên bản mang nhãn kiểm thử. Nhóm mẫu có kết quả xuyên suốt; các hồ sơ khác giữ trạng thái đang thực hiện để trải nghiệm thêm.</p>"+
                    "<h2>Mốc thời gian trình diễn</h2><p>Admin chọn mốc phù hợp với bước nghiệp vụ. Điều kiện thời gian vẫn được kiểm tra bởi ứng dụng; không tự đổi trạng thái hoặc tạo hồ sơ khi chọn mốc.</p>";
                foreach(var (phase,label) in new[]{("proposal","1. Đề xuất đề tài · 02/12"),("registration","2. Đăng ký / ứng tuyển · hiện tại"),("execution","3. Thực hiện · 06/12"),("defense","4. Bảo vệ · 17/12"),("reporting","5. Báo cáo và kết quả mẫu · 20/12"),("completion","6. Hoàn tất · 21/12")})
                    html+=$"<form method='post' action='/_demo/phase' style='display:inline-block;margin:8px'><input type='hidden' name='{token.FormFieldName}' value='{WebUtility.HtmlEncode(token.RequestToken)}'><button name='phase' value='{phase}' style='padding:12px'>{label}</button></form>";
                html+="<p>Tài khoản kiểm thử được bàn giao trong tệp Excel riêng tại máy; không công khai mật khẩu trên trang này. Thay mốc là thao tác kiểm thử, không phải thay lịch chính thức nhà trường.</p></body></html>";
                context.Response.ContentType="text/html; charset=utf-8";await context.Response.WriteAsync(html);return;
            }
            try{
                using var request=new HttpRequestMessage(new HttpMethod(context.Request.Method),context.Request.Path+context.Request.QueryString);
                if(context.Request.ContentLength>0||context.Request.Headers.ContainsKey("Transfer-Encoding"))request.Content=new StreamContent(context.Request.Body);
                foreach(var header in context.Request.Headers){if(header.Key.Equals("Content-Length",StringComparison.OrdinalIgnoreCase))continue;if(!request.Headers.TryAddWithoutValidation(header.Key,header.Value.ToArray())&&request.Content!=null)request.Content.Headers.TryAddWithoutValidation(header.Key,header.Value.ToArray());}
                using var response=await client.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,context.RequestAborted);
                context.Response.StatusCode=(int)response.StatusCode;
                var isHtml=response.Content.Headers.ContentType?.MediaType=="text/html";
                var negotiate=context.Request.Path=="/hubs/notifications/negotiate"&&response.IsSuccessStatusCode;
                foreach(var header in response.Headers.Concat(response.Content.Headers))if(!new[]{"Transfer-Encoding","Connection","Content-Length"}.Contains(header.Key,StringComparer.OrdinalIgnoreCase))context.Response.Headers[header.Key]=header.Value.ToArray();
                if(isHtml){
                    var html=await response.Content.ReadAsStringAsync(context.RequestAborted);
                    var banner=$"<div style='position:fixed;bottom:0;left:0;right:0;z-index:20000;background:#2a3f54;color:white;padding:6px;text-align:center;font:13px system-ui'>KIỂM THỬ · DỮ LIỆU TỔNG HỢP · {app.Clock.GetUtcNow().ToOffset(TimeSpan.FromHours(7)):dd/MM/yyyy HH:mm} UTC+7 · <a style='color:#71dfc4' href='/_demo'>Mốc và đường dẫn trình diễn</a></div>";
                    html=html.Replace("</body>",banner+"</body>",StringComparison.OrdinalIgnoreCase);await context.Response.WriteAsync(html,Encoding.UTF8,context.RequestAborted);
                }else if(negotiate){
                    // The local HTTP bridge supports SignalR long polling, retaining authenticated realtime updates.
                    var json=JsonNode.Parse(await response.Content.ReadAsStringAsync(context.RequestAborted))!;
                    json["availableTransports"]=JsonNode.Parse("[{\"transport\":\"LongPolling\",\"transferFormats\":[\"Text\",\"Binary\"]}]");
                    await context.Response.WriteAsync(json.ToJsonString(),context.RequestAborted);
                }else await response.Content.CopyToAsync(context.Response.Body,context.RequestAborted);
            }catch(OperationCanceledException)when(context.RequestAborted.IsCancellationRequested){}
        });
        await proxy.StartAsync();Console.WriteLine("ACCEPTANCE_DEMO_READY http://localhost:5117");await proxy.WaitForShutdownAsync();
    }
}
