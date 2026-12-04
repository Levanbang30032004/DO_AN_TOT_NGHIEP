using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Account.Services;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Stage1Checks;

namespace Gv08Checks;
internal static partial class Entry
{
    private static async Task AllocationNavigationReadOnly()
    {
        using var app=new Gv04Checks.Gv04MainFactory(Directory.GetCurrentDirectory());
        await Stage3SchemaVerifier.VerifyAsync(app.Connection);
        using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
        var originalPlacements=await db.InternshipPlacements.CountAsync();
        var checks=new List<string>();
        void Verify(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add(label);Console.WriteLine("PASS ALLOCATION NAV "+label);}
        async Task<HttpClient> Client(string role)
        {
            var user=await db.Users.AsNoTracking().Include(u=>u.UserRoles).ThenInclude(r=>r.Role).Include(u=>u.Student)
                .Where(u=>u.IsActive&&u.UserRoles.Any(r=>r.Role.RoleCode==role)).OrderBy(u=>u.UserId).FirstAsync();
            var principal=scope.ServiceProvider.GetRequiredService<AccountService>().Principal(user);
            var cookie=app.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(CookieAuthenticationDefaults.AuthenticationScheme);
            var ticket=new AuthenticationTicket(principal,new AuthenticationProperties{IssuedUtc=DateTimeOffset.UtcNow,ExpiresUtc=DateTimeOffset.UtcNow.AddMinutes(10)},CookieAuthenticationDefaults.AuthenticationScheme);
            var client=app.CreateClient(new(){AllowAutoRedirect=false,HandleCookies=false});
            client.DefaultRequestHeaders.Add("Cookie",cookie.Cookie.Name+"="+cookie.TicketDataFormat.Protect(ticket));return client;
        }
        static string FilterAction(string html)
        {
            foreach(Match form in Regex.Matches(html,"<form\\b[^>]*>",RegexOptions.IgnoreCase))
                if(form.Value.Contains("allocation-filters"))return WebUtility.HtmlDecode(Regex.Match(form.Value,"action=\"([^\"]+)\"").Groups[1].Value);
            return "";
        }
        using var admin=await Client(AppRoles.Admin);
        const string oldUrl="/Admin/InternshipAllocation/Preview?roundId=5&search=&filter=&companyId=&classId=&lecturerId=1333";
        var recovered=await admin.GetAsync(oldUrl);
        Verify(recovered.StatusCode==HttpStatusCode.Redirect,"Screenshot GET /Preview recovers via redirect instead of 404");
        var location=recovered.Headers.Location?.OriginalString??"";
        Verify(location.StartsWith("/Admin/InternshipAllocation?",StringComparison.Ordinal)&&location.Contains("roundId=5")&&location.Contains("lecturerId=1333"),"Recovery retains round and lecturer filters");
        var page=await admin.GetAsync(location);var html=await page.Content.ReadAsStringAsync();
        Verify(page.StatusCode==HttpStatusCode.OK&&html.Contains("Quản lý phân bổ thực tập"),"Recovered allocation page loads with real main data");
        Verify(FilterAction(html)=="/Admin/InternshipAllocation","Filter GET always targets Index explicitly");
        var withoutCsrf=await admin.PostAsync("/Admin/InternshipAllocation/Preview",new FormUrlEncodedContent(new Dictionary<string,string>()));
        Verify(withoutCsrf.StatusCode==HttpStatusCode.BadRequest,"Allocation preview POST still requires CSRF");
        var cookies=page.Headers.TryGetValues("Set-Cookie",out var values)?values.Select(v=>v.Split(';')[0]).ToArray():[];
        var session=admin.DefaultRequestHeaders.GetValues("Cookie").Single();
        admin.DefaultRequestHeaders.Remove("Cookie");admin.DefaultRequestHeaders.Add("Cookie",string.Join("; ",new[]{session}.Concat(cookies)));
        var invalid=await admin.PostAsync("/Admin/InternshipAllocation/Preview",Checks.Form(new Dictionary<string,string>{["RoundId"]="0",["Mode"]="Manual",["__RequestVerificationToken"]=Checks.Token(html)}));
        var invalidHtml=await invalid.Content.ReadAsStringAsync();
        Verify(invalid.StatusCode==HttpStatusCode.UnprocessableEntity,"Invalid preview form renders validation without writing an allocation");
        Verify(FilterAction(invalidHtml)=="/Admin/InternshipAllocation","Filter action stays correct after POST validation redisplay");
        using var student=await Client(AppRoles.Student);
        Verify((await student.GetAsync(oldUrl)).StatusCode is HttpStatusCode.Redirect or HttpStatusCode.Forbidden,"Student cannot use Admin recovery endpoint");
        Verify(await db.InternshipPlacements.CountAsync()==originalPlacements,"Navigation checks preserve the existing main allocation count");
        Verify(app.Guard.Blocked==0,"SELECT-only main interceptor reports no attempted SQL writes");
        Directory.CreateDirectory(".qa/test-results/allocation-navigation-20261203");
        File.WriteAllText(".qa/test-results/allocation-navigation-20261203/main-readonly.json",JsonSerializer.Serialize(new{Passed=checks.Count,Checks=checks,SqlWrites=0},new JsonSerializerOptions{WriteIndented=true}));
    }
}
