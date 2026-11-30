using System.Net;
using ClosedXML.Excel;
using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using Microsoft.EntityFrameworkCore;
using Stage1Checks;
namespace Gv08Checks;
internal static partial class Entry
{
    private static async Task HttpAndExport(TestApp app,Fixture f)
    {
        var emails=await app.ReadAsync(db=>db.Users.Where(u=>new[]{f.Admin,f.Teacher,f.Employer,f.First}.Contains(u.UserId)).ToDictionaryAsync(u=>u.UserId,u=>u.Email));
        var checks=new Checks(app);using var admin=await checks.Login(emails[f.Admin]);using var student=await checks.Login(emails[f.First]);using var lecturer=await checks.Login(emails[f.Teacher]);using var employer=await checks.Login(emails[f.Employer]);
        foreach(var url in new[]{"/Admin/CombinedResults?Search="+f.Tag,"/Admin/CombinedResults/"+f.First,"/Admin/CombinedResults/"+f.Second})Check((await admin.GetAsync(url)).StatusCode==HttpStatusCode.OK,"Admin Razor renders "+url);
        Check((await student.GetAsync("/Student/Results")).StatusCode==HttpStatusCode.OK,"Student Results integration renders");
        Check((await student.GetAsync("/Student/CombinedResults")).StatusCode==HttpStatusCode.OK,"Student own combined page renders");
        Check((await student.GetAsync("/Student/CombinedResults/"+f.Second)).StatusCode==HttpStatusCode.NotFound,"URL IDOR cannot read another student's aggregate");
        Check((await student.GetAsync("/Student/CombinedResults/"+f.Second+"/Download")).StatusCode==HttpStatusCode.NotFound,"URL IDOR cannot download another student's aggregate");
        foreach(var client in new[]{student,lecturer,employer})foreach(var url in new[]{"/Admin/CombinedResults","/Admin/CombinedResults/Export"})Check(Checks.Denied(await client.GetAsync(url)),"non-Admin cannot list/export combined results");
        foreach(var client in new[]{lecturer,employer})Check(Checks.Denied(await client.GetAsync("/Student/CombinedResults/"+f.First)),"Lecturer/Employer cannot use Student result routes");
        Check((await admin.PostAsync("/Admin/CombinedResults/Publish/"+f.First,Checks.Form(("confirm","true"),("token","invalid")))).StatusCode==HttpStatusCode.BadRequest,"publication requires CSRF");
        Check((await admin.GetAsync("/Admin/CombinedResults?Status=unexpected")).StatusCode==HttpStatusCode.BadRequest,"invalid status filter rejected");
        var row=(await Use(app,s=>s.DetailsAsync(f.Admin,f.First))).Result;
        var source=row.Source!;
        var filter=new CombinedFilter{Search=row.Code,ClassId=await app.ReadAsync(db=>db.Students.Where(s=>s.StudentId==f.First).Select(s=>s.ClassId).SingleAsync()),
            CohortId=source.Program.CohortId,MajorId=source.Program.MajorId,ProgramId=source.Program.Id,InternshipRoundId=source.Internship.RoundId,ThesisRoundId=source.Thesis.RoundId,Status="Published"};
        var page=await Use(app,s=>s.PageAsync(f.Admin,filter));Check(page.Total==1&&page.Rows.Single().StudentId==f.First&&page.Published==1,"all filters and statistics identify the selected historic program");
        var bytes=await Use(app,s=>s.ExportAsync(f.Admin,filter));using(var workbook=new XLWorkbook(new MemoryStream(bytes))){var sh=workbook.Worksheet(1);Check(sh.LastRowUsed()!.RowNumber()==2&&sh.Cell(2,1).GetString()==row.Code,"Excel exports exact filtered scope");Check((decimal)sh.Cell(2,15).GetDouble()==source.Final&&(decimal)sh.Cell(2,16).GetDouble()==row.PublishedScore,"Excel distinguishes projected and published numeric columns");Check(sh.Row(1).CellsUsed().All(c=>!c.GetString().Contains("Password")),"Excel contains no password columns");}
        Check((await student.GetAsync("/Student/CombinedResults/"+f.First+"/Download")).StatusCode==HttpStatusCode.OK,"Student downloads own currently published workbook");
        var empty=await Use(app,s=>s.PageAsync(f.Admin,new(){Search="GV08-no-such-student"}));Check(empty.Total==0&&empty.Pages==1,"empty result pagination is stable");
    }
}
