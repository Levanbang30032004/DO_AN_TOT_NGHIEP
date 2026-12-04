using System.Net;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using Stage1Checks;

namespace Gv03Checks;
internal static partial class Entry
{
    private static async Task AuthResourceChecks()
    {
        using var app=new TestApp();app.AdditionalConfiguration["Stage3:Enabled"]="false";
        await app.ReadAsync(db=>db.Database.IsSqlite()?Task.FromResult(0):throw new InvalidOperationException("RAM provider required before synthetic fixtures."));
        await app.SeedAsync();var checks=new Checks(app);
        foreach(var (name,role) in new[]{("admin",AppRoles.Admin),("student",AppRoles.Student),("lecturer",AppRoles.Lecturer),("employer",AppRoles.Employer)}){
            using var client=await checks.Login(name);
            app.Commands.Reset();
            var asset=await client.GetAsync("/images/default-student-avatar.svg");
            checks.That(asset.StatusCode==HttpStatusCode.OK&&app.Commands.Reads==0&&app.Commands.Writes==0,role+" public image uses no account/audit SQL");
            app.Commands.Reset();
            var css=await client.GetAsync("/css/student-profile.css");
            checks.That(css.StatusCode==HttpStatusCode.OK&&app.Commands.Reads==0&&app.Commands.Writes==0,role+" public CSS uses no account/audit SQL");
            app.Commands.Reset();
            checks.That((await client.GetAsync('/'+role)).StatusCode==HttpStatusCode.OK&&app.Commands.Reads>0,role+" business dashboard still validates its account");
            checks.That(Checks.Denied(await client.GetAsync(role==AppRoles.Admin?"/Lecturer":"/Admin")),role+" cross-role dashboard remains denied");
            app.Commands.Reset();await client.GetAsync("/Account/Avatar");
            checks.That(app.Commands.Reads>0,role+" private avatar still performs authorization reads");
        }
        var student=await checks.Id("student");
        using(var client=await checks.Login("student")){
            await app.ReadAsync(async db=>{await db.Users.Where(u=>u.UserId==student).ExecuteUpdateAsync(s=>s.SetProperty(u=>u.IsActive,false));return 0;});
            app.Commands.Reset();checks.That((await client.GetAsync("/images/default-student-avatar.svg")).StatusCode==HttpStatusCode.OK&&app.Commands.Reads==0,"Revoked account may read a public static file without gaining private access");
            checks.That(Checks.Denied(await client.GetAsync("/Account/Profile")),"Locked account cannot retain its private profile");
            await app.ReadAsync(async db=>{await db.Users.Where(u=>u.UserId==student).ExecuteUpdateAsync(s=>s.SetProperty(u=>u.IsActive,true));return 0;});
        }
        using(var client=await checks.Login("student")){
            await app.ReadAsync(async db=>{db.AuditLogs.Add(new AuditLog{ActorUserId=student,EntityName="Users",EntityId=student.ToString(),ActionType="Account.Update",CreatedAt=DateTime.UtcNow});await db.SaveChangesAsync();return 0;});
            checks.That(Checks.Denied(await client.GetAsync("/Student")),"Account.Update audit still revokes an existing cookie");
        }
        using(var client=await checks.Login("employer")){
            var employer=await checks.Id("employer");
            await app.ReadAsync(async db=>{var company=await db.Users.Where(u=>u.UserId==employer).Select(u=>u.CompanyCompanyNavigation).SingleAsync();company!.VerificationStatus="Pending";await db.SaveChangesAsync();return 0;});
            app.Commands.Reset();
            checks.That(Checks.Denied(await client.GetAsync("/Employer")),"Unapproved Employer cannot retain operational access");
        }
        checks.That(app.Commands.Writes==0,"Final permission checks perform no implicit database writes");
        Console.WriteLine($"Passed: {checks.Passed}, Failed: 0; synthetic RAM auth/static-asset checks only");
    }
}
