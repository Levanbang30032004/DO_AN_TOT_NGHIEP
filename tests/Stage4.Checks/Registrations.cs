using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Account.Services;
using DoAnTotNghiep.Features.Account.ViewModels;
using System.Net;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using Stage1Checks;

namespace Stage4Checks;

internal static partial class Entry
{
    private static Task SeedRegistrations(TestApp app) => app.ReadAsync(async db=> {
            var role=await db.Roles.SingleAsync(r=>r.RoleCode==AppRoles.Employer);var now=app.Clock.GetUtcNow().UtcDateTime;
            for(var i=0;i<225;i++) {
                var user=new DoAnTotNghiep.Models.Entities.User {FullName="Memory applicant "+i,Email=$"corp{i:D3}@example.invalid",PasswordHash="Unused memory fixture",IsActive=false,CreatedAt=now,
                    CompanyCompanyNavigation=new() {CompanyName="Memory company "+i,TaxCode="MST"+i,VerificationStatus="Pending"},UserRoles=[new() {Role=role,AssignedAt=now}]};
                db.Users.Add(user);
            }
            await db.SaveChangesAsync();
            var ids=await db.Users.Where(u=>u.Email.StartsWith("corp")).OrderBy(u=>u.UserId).Select(u=>u.UserId).ToArrayAsync();
            foreach(var id in ids) db.AuditLogs.Add(new() {EntityName="AccountRegistration",EntityId=id.ToString(),ActionType="Registration.Submitted",DetailDescription=AppRoles.Employer,CreatedAt=now});
            db.AuditLogs.Add(new() {EntityName="AccountRegistration",EntityId=ids[0].ToString(),ActionType="Registration.Submitted",DetailDescription=AppRoles.Employer,CreatedAt=now});
            db.AuditLogs.Add(new() {EntityName="AccountRegistration",EntityId="bad-id",ActionType="Registration.Submitted",DetailDescription=AppRoles.Employer,CreatedAt=now});
            db.AuditLogs.Add(new() {EntityName="AccountRegistration",EntityId=ids[1].ToString(),ActionType="Registration.Rejected",DetailDescription="Memory rejection",CreatedAt=now});
            await db.SaveChangesAsync();return 0;
        });
    private static async Task Registrations(TestApp app,Checks c,Fixture f)
    {
        await SeedRegistrations(app);
        var first=await Use<RegistrationService,RegistrationPage>(app,s=>s.PageAsync(f.Admin,null,null,1));
        c.That(first.Total==225 && first.Pending==224 && first.Rows.Count==20 && first.Pages==12,"Registration list counts distinct requests beyond old 200-row cap");
        var ids=new List<int>();
        for(var page=1;page<=first.Pages;page++) ids.AddRange((await Use<RegistrationService,RegistrationPage>(app,s=>s.PageAsync(f.Admin,null,null,page))).Rows.Select(r=>r.UserId));
        c.That(ids.Count==225 && ids.Distinct().Count()==225,"Server pages include every applicant exactly once");
        var oldest=await Use<RegistrationService,RegistrationPage>(app,s=>s.PageAsync(f.Admin,"corp000",null,1));
        c.That(oldest.Total==1 && oldest.Rows.Single().Email=="corp000@example.invalid","Search finds applicant beyond the most recent 200 rows");
        var tax=await Use<RegistrationService,RegistrationPage>(app,s=>s.PageAsync(f.Admin,"MST224",null,1));
        c.That(tax.Total==1,"Server search includes organization tax code");
        var rejected=await Use<RegistrationService,RegistrationPage>(app,s=>s.PageAsync(f.Admin,null,"Rejected",1));
        c.That(rejected.Total==1 && rejected.Pending==224,"Status filtering uses latest decision and keeps global pending count explicit");
        var oversized=await Use<RegistrationService,RegistrationPage>(app,s=>s.PageAsync(f.Admin,null,null,int.MaxValue));
        c.That(oversized.Page==12 && oversized.Rows.Count==5,"Oversized registration page clamps without overflow");
        using var admin=await c.Login("admin");using var student=await c.Login("student");
        var html=await admin.GetStringAsync("/Admin/Registrations?search=corp000");
        c.That(html.Contains("corp000@example.invalid") && !html.Contains("data-table-search"),"HTTP registration search is backed by server query");
        c.That((await admin.GetAsync("/Admin/Registrations?status=Unknown")).StatusCode==HttpStatusCode.BadRequest,"Unknown registration state is rejected");
        c.That(Checks.Denied(await student.GetAsync("/Admin/Registrations")),"Student cannot enter registration administration");
        try {await Use<RegistrationService,RegistrationPage>(app,s=>s.PageAsync(f.Student,null,null,1));c.That(false,"Service must reject Student");}
        catch(GradingRuleException e) {c.That(e.Status==403,"Registration service also rechecks Admin role");}
    }
}
