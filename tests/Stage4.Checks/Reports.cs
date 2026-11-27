using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using System.Net;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Stage1Checks;

namespace Stage4Checks;

internal static partial class Entry
{
    private static async Task Reports(TestApp app,Checks c,Fixture f)
    {
        var majors=await app.ReadAsync(async db=> {
            var original=await db.Students.Where(s=>s.StudentId==f.Student).Select(s=>s.Class.MajorId).SingleAsync();
            var other=new DoAnTotNghiep.Models.Entities.Major {MajorCode="ST4",MajorName="Memory alternate major",DepartmentId=f.Department};
            var classroom=new DoAnTotNghiep.Models.Entities.Class {ClassName="Memory alternate class",Major=other};db.Classes.Add(classroom);await db.SaveChangesAsync();
            (await db.Students.FindAsync(f.Peer))!.ClassId=classroom.ClassId;await db.SaveChangesAsync();return (Original:original,Other:other.MajorId);
        });
        using var admin=await c.Login("admin");
        foreach(var filter in new[] {
            new ReportFilter {MajorId=majors.Original,Kind="Groups"},new ReportFilter {MajorId=majors.Other,Kind="Groups"},
            new ReportFilter {MajorId=majors.Original,Kind="Evaluations",Module="Thesis"},new ReportFilter {MajorId=majors.Other,Kind="Evaluations",Module="Thesis"},
            new ReportFilter {MajorId=majors.Original,CompanyId=f.Employer,Kind="Placements"},new ReportFilter {CompanyId=f.Employer,Kind="Evaluations"}}) {
            var page=await Use<AdminReportingService,ReportPage>(app,s=>s.PageAsync(f.Admin,filter));
            c.That((await admin.GetAsync(filter.Url("/Admin/Reports"))).IsSuccessStatusCode,"Major/company filter renders for "+filter.Kind);
            if(filter.Kind=="Groups") c.That(page.Total==1,"Mixed-major group appears once for each relevant major");
            if(filter.Kind=="Evaluations" && filter.CompanyId==null) c.That(page.Total==3,"Major evaluation filter includes two group sheets and only its own personal sheet");
            if(filter.CompanyId!=null && filter.Kind=="Evaluations") c.That(filter.Module=="Internship" && page.Total==2,"Company scope excludes thesis evaluations and declares internship module");
            var excel=await admin.GetAsync(filter.Url("/Admin/Reports/Export"));
            using var book=new XLWorkbook(new MemoryStream(await excel.Content.ReadAsByteArrayAsync()));
            c.That(book.Worksheet("Du lieu").LastRowUsed()!.RowNumber()-1==page.Total && book.Worksheet("Pham vi").Cell(3,2).GetString().Contains("Ngành="),"Filtered Excel agrees with screen and records major/company scope");
        }
        foreach(var query in new[] {"MajorId=-1","MajorId=999999","CompanyId=999999",$"Kind=Groups&CompanyId={f.Employer}",$"Kind=Evaluations&Module=Thesis&CompanyId={f.Employer}"})
            foreach(var path in new[] {"/Admin/Reports?","/Admin/Reports/Export?"}) c.That((await admin.GetAsync(path+query)).StatusCode==HttpStatusCode.UnprocessableEntity,"Invalid major/company scope rejected equally by view/export");
    }
}
