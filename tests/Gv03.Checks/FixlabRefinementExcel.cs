using System.Text.Json;
using ClosedXML.Excel;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Gv03Checks;
internal static partial class Entry
{
    private sealed record ExcelCase(string Name,string? Search,string? Filter,int? LecturerId,int Expected,int Page=1);
    private static async Task FixlabRefinementExcel()
    {
        using var config=new MainLoginFactory(Directory.GetCurrentDirectory());
        var connection=new SqlConnectionStringBuilder(config.Connection){InitialCatalog="DO_AN_STAGE1_TEST_STAGE3_20261128"}.ConnectionString;
        await Stage3SchemaVerifier.VerifyAsync(connection);
        using var app=new AcceptanceFactory(connection,true);using var scope=app.Services.CreateScope();
        var service=scope.ServiceProvider.GetRequiredService<SupervisionService>();var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
        var actor=await db.Users.Where(u=>u.IsActive&&u.UserRoles.Any(r=>r.Role.RoleCode=="Admin")).Select(u=>u.UserId).FirstAsync();
        var first=await service.ListAsync("Internship",209,null,null,null,1,actor);
        var chosen=first.Rows.First(r=>r.Status=="Official");var teacher=first.Balance.Single(l=>l.Lecturer.Id==chosen.LecturerId);
        var cases=new[]{new ExcelCase("all",null,null,null,103),new("exact",chosen.Code,null,null,1),new("unassigned",null,"Unassigned",null,3),
            new("lecturer",null,null,chosen.LecturerId,teacher.Count),new("combined",chosen.Code,"Official",chosen.LecturerId,1),
            new("empty","NO_MATCH_FIXLAB_R2",null,null,0),new("all-page-2",null,null,null,103,2),new("conflicting",chosen.Code,"Unassigned",chosen.LecturerId,0)};
        Directory.CreateDirectory(Fixlab02Acceptance.Folder);var checkedNames=new List<string>();
        foreach(var item in cases){
            var rows=new List<SupervisionStudent>();var page=await service.ListAsync("Internship",209,item.Search,item.Filter,item.LecturerId,1,actor);rows.AddRange(page.Rows);
            for(var p=2;p<=page.Pages;p++)rows.AddRange((await service.ListAsync("Internship",209,item.Search,item.Filter,item.LecturerId,p,actor)).Rows);
            if(rows.Count!=item.Expected)throw new InvalidOperationException("Unexpected fixture/filter count: "+item.Name);
            var bytes=await service.ExportAsync("Internship",209,item.LecturerId,actor,item.Search,item.Filter);
            using var stream=new MemoryStream(bytes);using var book=new XLWorkbook(stream);
            VerifyExcel(book,item.Expected,rows.Select(r=>r.Code).ToArray(),first.Balance.Sum(b=>b.Count));
            checkedNames.Add(item.Name);Console.WriteLine($"PASS EXCEL service {item.Name}: worksheet rows={item.Expected}, matching codes, whole-round stats preserved");
        }
        File.WriteAllText(Path.Combine(Fixlab02Acceptance.Folder,"excel-cases.json"),JsonSerializer.Serialize(cases,new JsonSerializerOptions{WriteIndented=true}));
        File.WriteAllText(Path.Combine(Fixlab02Acceptance.Folder,"excel-service.json"),JsonSerializer.Serialize(new{Passed=checkedNames.Count,Failed=0,Cases=checkedNames,DatabaseWrites=0}));
    }
    private static void VerifyExcel(XLWorkbook book,int expected,string[]? codes=null,int total=100)
    {
        var sheet=book.Worksheet("PhanCong");var actual=sheet.LastRowUsed()!.RowNumber()-1;
        if(actual!=expected||sheet.Cell(1,8).GetString()!="GPA")throw new InvalidOperationException($"Excel worksheet has {actual} rows, expected {expected}");
        if(codes!=null&&!codes.SequenceEqual(Enumerable.Range(2,actual).Select(r=>sheet.Cell(r,1).GetString())))throw new InvalidOperationException("Export student identities differ from filtered list");
        foreach(var row in sheet.RowsUsed().Skip(1))if(!row.Cell(8).IsEmpty()&&row.Cell(8).DataType!=XLDataType.Number)throw new InvalidOperationException("GPA must remain numeric or empty");
        var summary=book.Worksheet("TaiVaGPA_ToanDot");
        var count=summary.RowsUsed().Skip(1).Where(r=>!r.Cell(4).IsEmpty()).Sum(r=>r.Cell(4).GetValue<int>());
        if(count!=total||!summary.CellsUsed().Any(c=>c.GetString().Contains("Phạm vi thống kê: toàn đợt")))throw new InvalidOperationException("Whole-round scope/statistics missing");
    }
    private static void FixlabRefinementExcelFiles()
    {
        var cases=JsonSerializer.Deserialize<ExcelCase[]>(File.ReadAllText(Path.Combine(Fixlab02Acceptance.Folder,"excel-cases.json")))!;
        var results=new List<object>();
        foreach(var item in cases){var file=Path.Combine(Fixlab02Acceptance.Folder,"browser-export-"+item.Name+".xlsx");using var book=new XLWorkbook(file);VerifyExcel(book,item.Expected);
            results.Add(new{item.Name,WorksheetRows=item.Expected,Passed=true});Console.WriteLine($"PASS EXCEL downloaded via View/Controller: {item.Name}={item.Expected} rows; numeric GPA and whole-round scope");}
        File.WriteAllText(Path.Combine(Fixlab02Acceptance.Folder,"excel-browser-worksheets.json"),JsonSerializer.Serialize(new{Passed=results.Count,Failed=0,Results=results},new JsonSerializerOptions{WriteIndented=true}));
    }
}
