using ClosedXML.Excel;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Evaluation.Services;
public sealed record GradingRound(int Id,string Name);
public sealed record InternshipGradeRow(FinalResultCalculation Result,string Class);
public sealed record InternshipGradePage(int RoundId,string? Search,string? Status,int Page,int Total,int MissingEnterprise,int MissingLecturer,int Ready,int Published,
    IReadOnlyList<InternshipGradeRow> Rows,IReadOnlyList<GradingRound> Rounds)
{public int Pages=>Math.Max(1,(Total+19)/20);public int Eligible{get;init;}public int BothCards{get;init;}}
public sealed class InternshipGradingService(DoAnDbContext db,FinalResultService results)
{
    public async Task<InternshipGradePage> ListAsync(int admin,int round,string? search,string? status,int page,bool all=false)
    {
        await GradingRules.AuthorizeAsync(db,new(admin,"Admin"),"Admin");search=search?.Trim();if(search?.Length>150)search=search[..150];
        GradingRules.Require(status is null or "" or "MissingEnterprise" or "MissingLecturer" or "Ready" or "Published" or "Pending","Bộ lọc không hợp lệ.");
        var q=db.InternshipPlacements.AsNoTracking();if(round>0)q=q.Where(p=>p.InternshipRoundId==round);
        if(!string.IsNullOrWhiteSpace(search))q=q.Where(p=>p.Student.StudentCode.Contains(search)||p.Student.StudentNavigation.FullName.Contains(search)||p.Company!.CompanyName.Contains(search));
        var slots=await q.OrderBy(p=>p.Student.StudentCode).Select(p=>new{p.PlacementId,p.Student.Class.ClassName}).Take(5001).ToArrayAsync();
        GradingRules.Require(slots.Length<=5000,"Chọn đợt/bộ lọc hẹp hơn để đối chiếu tối đa 5.000 hồ sơ.");
        var calculations=await results.CalculateInternshipsAsync(admin,slots.Select(s=>s.PlacementId).ToArray());
        var rows=slots.Select(s=>new InternshipGradeRow(calculations[s.PlacementId],s.ClassName)).ToList();
        bool Has(InternshipGradeRow r,string type)=>r.Result.Components.Any(c=>c.Type==type);
        var missingEnterprise=rows.Count(r=>!Has(r,"Enterprise"));var missingLecturer=rows.Count(r=>!Has(r,"InternshipLecturer"));var ready=rows.Count(r=>r.Result.Ready&&!r.Result.RequiresWithdrawal);var published=rows.Count(r=>r.Result.Published);
        IEnumerable<InternshipGradeRow> filtered=rows;
        if(status=="MissingEnterprise")filtered=filtered.Where(r=>!Has(r,"Enterprise"));if(status=="MissingLecturer")filtered=filtered.Where(r=>!Has(r,"InternshipLecturer"));
        if(status=="Ready")filtered=filtered.Where(r=>r.Result.Ready&&!r.Result.RequiresWithdrawal);if(status=="Published")filtered=filtered.Where(r=>r.Result.Published);if(status=="Pending")filtered=filtered.Where(r=>!r.Result.Ready);
        var data=filtered.ToArray();page=Math.Clamp(page,1,Math.Max(1,(data.Length+19)/20));
        return new(round,search,status,page,data.Length,missingEnterprise,missingLecturer,ready,published,all?data:data.Skip((page-1)*20).Take(20).ToArray(),
            await db.InternshipRounds.AsNoTracking().OrderByDescending(r=>r.InternshipRoundId).Select(r=>new GradingRound(r.InternshipRoundId,r.RoundName)).ToArrayAsync())
            {Eligible=rows.Count(r=>r.Result.EligibleForGrading),BothCards=rows.Count(r=>Has(r,"Enterprise")&&Has(r,"InternshipLecturer"))};
    }
    public async Task<byte[]> ExportAsync(int admin,int round,string? search,string? status)
    {
        var page=await ListAsync(admin,round,search,status,1,true);using var book=new XLWorkbook();var sheet=book.AddWorksheet("DiemThucTap");
        var headers=new[]{"Mã sinh viên","Họ tên","Lớp","Đợt","Doanh nghiệp","Điểm DN","Điểm GVHD","Tổng kết","Chính sách","Trạng thái"};
        for(var i=0;i<headers.Length;i++)Text(sheet.Cell(1,i+1),headers[i]);
        for(var i=0;i<page.Rows.Count;i++){var row=page.Rows[i];var r=row.Result;var line=i+2;
            Text(sheet.Cell(line,1),r.Slot.Code);Text(sheet.Cell(line,2),r.Slot.Name);Text(sheet.Cell(line,3),row.Class);Text(sheet.Cell(line,4),r.Slot.Round);Text(sheet.Cell(line,5),r.Slot.Subject);
            var e=r.Components.SingleOrDefault(c=>c.Type=="Enterprise");var l=r.Components.SingleOrDefault(c=>c.Type=="InternshipLecturer");
            if(e!=null)sheet.Cell(line,6).Value=(double)e.Total;if(l!=null)sheet.Cell(line,7).Value=(double)l.Total;if(r.Final.HasValue)sheet.Cell(line,8).Value=(double)r.Final.Value;
            Text(sheet.Cell(line,9),r.PolicyLabel);Text(sheet.Cell(line,10),r.Published?"Đã công bố":r.Reason??"Đủ điều kiện; chưa công bố");}
        sheet.Columns().Width=28;sheet.SheetView.FreezeRows(1);using var bytes=new MemoryStream();book.SaveAs(bytes);return bytes.ToArray();
    }
    private static void Text(IXLCell c,string v){c.Value=v;c.Style.IncludeQuotePrefix=true;}
}
