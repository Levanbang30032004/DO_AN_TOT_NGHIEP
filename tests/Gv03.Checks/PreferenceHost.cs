using System.Text.Json;
using ClosedXML.Excel;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Account.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Gv03Checks;
internal static partial class Entry
{
    private static async Task PreferenceHost()
    {
        var fixture=JsonSerializer.Deserialize<PreferenceFixture>(File.ReadAllText(Path.Combine(PreferenceFolder,"fixture.json")))!;var connection=AgreementConnection();await Stage3SchemaVerifier.VerifyAsync(connection);var before=await CaptureExistingAsync(connection);
        using var app=PreferenceApp(connection,fixture.BusinessUtc);using var client=app.CreateClient(new(){AllowAutoRedirect=false,HandleCookies=false});using var main=new MainLoginFactory(Directory.GetCurrentDirectory());using var mainApp=new AcceptanceFactory(main.Connection,false);var mainClient=new Lazy<HttpClient>(()=>mainApp.CreateClient(new(){AllowAutoRedirect=false,HandleCookies=false}));
        using(var scope=app.Services.CreateScope()){var ready=scope.ServiceProvider.GetRequiredService<DoAnTotNghiep.Features.Internship.Services.InternshipPreferenceService>().Readiness;if(!ready.Enabled)throw new InvalidOperationException(ready.Message);}
        using(var scope=app.Services.CreateScope()){
            var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();var accounts=scope.ServiceProvider.GetRequiredService<AccountService>();using var book=new XLWorkbook(".qa/test-results/acceptance-demo-20261202/TAI_KHOAN_KIEM_THU_RIENG.xlsx");var rows=book.Worksheet("TaiKhoanDemo").RowsUsed().Skip(1).ToArray();var logins=new List<object>();
            var ownEmployer=await db.Companies.Where(c=>c.CompanyName=="[TEST FIXLAB-05] Cơ sở phát triển phần mềm số 3").Select(c=>(int?)c.EmployerUserId).SingleOrDefaultAsync();
            var actors=new List<(int,string)>{(fixture.Admin,"Admin"),(fixture.Student,"Student"),(ownEmployer??fixture.Employer,"Employer"),(fixture.Lecturer,"Lecturer")};if(fixture.MissingStudent>0)actors.Add((fixture.MissingStudent,"MissingStudent"));
            foreach(var item in actors){var email=await db.Users.Where(u=>u.UserId==item.Item1).Select(u=>u.Email).SingleAsync();var candidates=new List<string>{Stage1Checks.TestApp.Password};var fromBook=rows.SingleOrDefault(r=>r.Cell(3).GetString().Equals(email,StringComparison.OrdinalIgnoreCase))?.Cell(4).GetString();if(fromBook!=null)candidates.Add(fromBook);
                foreach(var name in new[]{"fixlab04","fixlab03-workflow-20261208","fixlab02-acceptance-20261206"}){var path=Path.GetFullPath("../../.qa/"+name+"/logins.json");if(!File.Exists(path))continue;using var saved=JsonDocument.Parse(File.ReadAllText(path));foreach(var account in saved.RootElement.EnumerateArray())if(account.TryGetProperty("Email",out var savedEmail)&&string.Equals(savedEmail.GetString(),email,StringComparison.OrdinalIgnoreCase)&&account.TryGetProperty("Password",out var savedPassword)&&savedPassword.GetString() is string value)candidates.Add(value);}
                var own=Path.GetFullPath("../../.qa/fixlab05/partner3-account.xlsx");if(File.Exists(own)){using var privateBook=new XLWorkbook(own);foreach(var r in privateBook.Worksheet("TaiKhoanEmployer").RowsUsed().Skip(1))if(r.Cell(2).GetString().Equals(email,StringComparison.OrdinalIgnoreCase))candidates.Add(r.Cell(3).GetString());}
                var user=await accounts.FindByEmailAsync(email);var password=candidates.Distinct().FirstOrDefault(p=>accounts.Verify(user,p)==Microsoft.AspNetCore.Identity.PasswordVerificationResult.Success);if(password==null)throw new InvalidOperationException("Existing "+item.Item2+" password unavailable; no reset or hash rewrite permitted");logins.Add(new{Role=item.Item2,Email=email,Password=password});}
            var privateFolder=Path.GetFullPath("../../.qa/fixlab05");Directory.CreateDirectory(privateFolder);await File.WriteAllTextAsync(Path.Combine(privateFolder,"logins.json"),JsonSerializer.Serialize(logins,new JsonSerializerOptions{WriteIndented=true}));
        }
        var builder=WebApplication.CreateBuilder();builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://localhost:5107","http://localhost:5127");await using var bridge=builder.Build();
        bridge.Run(async context=>{
            if(context.Request.Path=="/_acceptance/status"){await context.Response.WriteAsJsonAsync(new{Stage="FIXLAB-05",MainReadOnly=true,SharedPreferenceWritesOnly=true,PreferenceStorageEnabled=context.Connection.LocalPort==5127,MainWorkflowEnabled=false,Round=fixture.Round});return;}
            var path=context.Request.Path.Value??"/";var auth=path is "/Account/Login" or "/Account/Logout" or "/Account/SwitchRole"||path.StartsWith("/hubs/",StringComparison.Ordinal);
            var preference=context.Connection.LocalPort==5127&&path=="/Student/InternshipPreferences/Mine"&&context.Request.Method=="POST";
            if(context.Request.Method is not("GET" or "HEAD")&&!auth&&!preference){context.Response.StatusCode=409;await context.Response.WriteAsync("Phiên nghiệm thu chỉ cho phép lưu nguyện vọng trên SQL tổng hợp; không mở ghi nghiệp vụ khác hoặc database chính.");return;}
            using var request=new HttpRequestMessage(new HttpMethod(context.Request.Method),context.Request.Path+context.Request.QueryString);if(context.Request.ContentLength>0||context.Request.Headers.ContainsKey("Transfer-Encoding"))request.Content=new StreamContent(context.Request.Body);
            foreach(var header in context.Request.Headers){if(header.Key.Equals("Content-Length",StringComparison.OrdinalIgnoreCase))continue;if(!request.Headers.TryAddWithoutValidation(header.Key,header.Value.ToArray())&&request.Content!=null)request.Content.Headers.TryAddWithoutValidation(header.Key,header.Value.ToArray());}
            // Preserve the actual request size for MVC request-limit filters in
            // TestServer, rather than hiding it behind a chunked bridge stream.
            if(request.Content!=null&&context.Request.ContentLength is long length)request.Content.Headers.ContentLength=length;
            using var response=await (context.Connection.LocalPort==5127?client:mainClient.Value).SendAsync(request,HttpCompletionOption.ResponseHeadersRead,context.RequestAborted);context.Response.StatusCode=(int)response.StatusCode;foreach(var header in response.Headers.Concat(response.Content.Headers))if(!header.Key.Equals("Transfer-Encoding",StringComparison.OrdinalIgnoreCase)&&!header.Key.Equals("Connection",StringComparison.OrdinalIgnoreCase))context.Response.Headers[header.Key]=header.Value.ToArray();await response.Content.CopyToAsync(context.Response.Body,context.RequestAborted);
        });
        var stop=Path.Combine(PreferenceFolder,Guid.NewGuid().ToString("N")+".stop");await bridge.StartAsync();await File.WriteAllTextAsync(Path.Combine(PreferenceFolder,"host-manifest.json"),JsonSerializer.Serialize(new{Pid=Environment.ProcessId,CommandLine=Environment.CommandLine,Ports=new[]{5107,5127},StopFile=stop,MainWorkflowEnabled=false,SharedPreferenceWritesOnly=true,PreferenceStorageEnabled=true,Round=fixture.Round,StartedUtc=DateTimeOffset.UtcNow},new JsonSerializerOptions{WriteIndented=true}));Console.WriteLine("FIXLAB05_READY approved preference trial http://localhost:5127/Student/InternshipPreferences");
        try{while(!File.Exists(stop))await Task.Delay(500);}finally{await bridge.StopAsync();if(mainClient.IsValueCreated)mainClient.Value.Dispose();}await VerifyExistingAsync(connection,before);await File.WriteAllTextAsync(Path.Combine(PreferenceFolder,"host-stopped.json"),"{\"OldRowsPreserved\":true,\"Stopped\":true}");
    }
}
