using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using DoAnTotNghiep.Security;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Features.Student.Controllers;

[Authorize(Roles = AppRoles.Student), Route("Student/Results")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class StudentResultsController(FinalResultService results) : Controller
{
    [HttpGet("")] public async Task<IActionResult> Index()
    {
        ViewData["DashboardRole"] = AppRoles.Student;
        return View("~/Features/Evaluation/Views/Evaluations/Student.cshtml",await results.StudentListAsync(User.UserId()));
    }
    [HttpGet("{module}/{id:int}")] public async Task<IActionResult> Details(string module,int id)
    {
        if(module is not ("Internship" or "Thesis")) return BadRequest("Học phần không hợp lệ.");
        var result=await results.StudentAsync(User.UserId(),module,id);
        if(result is null) return NotFound();
        ViewData["DashboardRole"]=AppRoles.Student;
        return View("~/Features/Evaluation/Views/Evaluations/Published.cshtml",result);
    }
    [HttpGet("{module}/{id:int}/Download")] public async Task<IActionResult> Download(string module,int id)
    {
        if(module is not ("Internship" or "Thesis")) return BadRequest("Học phần không hợp lệ.");
        var result=await results.StudentAsync(User.UserId(),module,id);
        if(result is null) return NotFound();
        using var book=new XLWorkbook(); var sheet=book.Worksheets.Add("Ket qua");
        sheet.Cell(1,1).Value="Mã sinh viên";sheet.Cell(1,2).Value=result.Code;
        sheet.Cell(2,1).Value="Sinh viên";sheet.Cell(2,2).Value=result.Name;
        sheet.Cell(3,1).Value="Đợt";sheet.Cell(3,2).Value=result.Round;
        sheet.Cell(4,1).Value="Điểm cuối đã công bố";sheet.Cell(4,2).Value=(double)result.Final;
        sheet.Cell(4,2).Style.NumberFormat.Format="0.00";
        sheet.Cell(5,1).Value="Công bố lúc (UTC+7)";sheet.Cell(5,2).Value=ThesisRoundText.Local(result.PublishedAt);
        sheet.Cell(6,1).Value=result.Policy==null?"Tỷ lệ tạm phục vụ đồ án; không phải quy định chính thức của nhà trường.":"Chính sách v"+result.Policy.Version+": "+string.Join(" + ",result.Policy.Parts.Select(p=>GradingText.Evaluator(p.Type)+" × "+p.Weight+"%"))+"; nguồn: "+result.Policy.Reference;
        var row=8;
        foreach(var component in result.Components) {
            sheet.Cell(row,1).Value=GradingText.Evaluator(component.Type);sheet.Cell(row,2).Value=component.Evaluator;
            sheet.Cell(row++,3).Value=(double)component.Total;
            sheet.Cell(row,1).Value="Tiêu chí";sheet.Cell(row,2).Value="Điểm";sheet.Cell(row,3).Value="Tối đa";sheet.Cell(row,4).Value="Trọng số";sheet.Cell(row++,5).Value="Ghi chú";
            foreach(var criterion in component.Criteria) {
                sheet.Cell(row,1).Value=criterion.Name;sheet.Cell(row,2).Value=(double)criterion.Score;sheet.Cell(row,3).Value=(double)criterion.Max;
                sheet.Cell(row,4).Value=(double)criterion.Weight;sheet.Cell(row++,5).Value=criterion.Note??"";
            }
            sheet.Cell(row,1).Value="Nhận xét chung";sheet.Cell(row++,2).Value=component.Comment??"";row++;
        }
        sheet.Columns(1,5).Width=28;
        using var stream=new MemoryStream();book.SaveAs(stream);
        return File(stream.ToArray(),"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",$"Ket-qua-{module}-{id}.xlsx");
    }
}
