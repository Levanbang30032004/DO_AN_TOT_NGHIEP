using ClosedXML.Excel;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using Microsoft.EntityFrameworkCore;
namespace DoAnTotNghiep.Features.Evaluation.Services;
public sealed class ThesisGradingService(DoAnDbContext db,FinalResultService results)
{
    public async Task<ThesisGradePage> PageAsync(int admin,int round,string? search,string? status,int page,bool all=false)
    {
        await GradingRules.AuthorizeAsync(db,new(admin,"Admin"),"Admin");GradingRules.Require(db.Stage3Enabled,"Cần schema GV-07.",409);search=search?.Trim();if(search?.Length>150)search=search[..150];
        GradingRules.Require(status is null or "" or "MissingSupervisor" or "MissingEnterprise" or "MissingCouncil" or "Ready" or "Published" or "Pending","Bộ lọc điểm đồ án không hợp lệ.");
        var q=db.ThesisGroupMembers.AsNoTracking().Where(m=>m.MemberStatus=="Active");if(round>0)q=q.Where(m=>m.ThesisRoundId==round);if(!string.IsNullOrWhiteSpace(search))q=q.Where(m=>m.Student.StudentCode.Contains(search)||m.Student.StudentNavigation.FullName.Contains(search)||m.ThesisGroup.GroupName.Contains(search));
        var ids=await q.OrderBy(m=>m.Student.StudentCode).Select(m=>m.GroupMemberId).Take(5001).ToArrayAsync();GradingRules.Require(ids.Length<=5000,"Chọn đợt/bộ lọc hẹp hơn, tối đa 5.000 hồ sơ.");
        var rows=new List<FinalResultCalculation>();foreach(var id in ids)rows.Add(await results.CalculateAsync(admin,"Thesis",id));
        var data=rows.Where(r=>status switch{"MissingSupervisor"=>!r.Components.Any(c=>c.Type=="ThesisSupervisor"),"MissingEnterprise"=>!r.Components.Any(c=>c.Type=="ThesisEnterprise"),"MissingCouncil"=>!r.Components.Any(c=>c.Type=="DefenseCouncil"),"Ready"=>r.Ready&&!r.RequiresWithdrawal,"Published"=>r.Published,"Pending"=>!r.Ready,_=>true}).ToArray();page=Math.Clamp(page,1,Math.Max(1,(data.Length+19)/20));
        return new(round,search,status,page,data.Length,all?data:data.Skip((page-1)*20).Take(20).ToArray(),await db.ThesisRounds.OrderByDescending(r=>r.ThesisRoundId).Select(r=>new DefenseChoice(r.ThesisRoundId,r.RoundName)).ToArrayAsync());
    }
    public async Task<byte[]> ExportAsync(int admin,int round,string? search,string? status)
    {
        var data=await PageAsync(admin,round,search,status,1,true);using var book=new XLWorkbook();var sh=book.AddWorksheet("DiemDoAn");var heads=new[]{"Mã SV","Họ tên","Đợt","Nhóm/đề tài","GVHD","Doanh nghiệp chấm","Hội đồng xác nhận","Điểm GVHD","Điểm DN","Điểm hội đồng","Điểm cuối","Chính sách","Trạng thái"};for(var c=0;c<heads.Length;c++)sh.Cell(1,c+1).Value=heads[c];
        for(var i=0;i<data.Rows.Count;i++){var r=data.Rows[i];var row=i+2;void Text(int col,string? val){sh.Cell(row,col).Value=val??"";sh.Cell(row,col).Style.IncludeQuotePrefix=true;}Text(1,r.Slot.Code);Text(2,r.Slot.Name);Text(3,r.Slot.Round);Text(4,r.Slot.Subject);var types=new[]{"ThesisSupervisor","ThesisEnterprise","DefenseCouncil"};for(var j=0;j<3;j++){var p=r.Components.SingleOrDefault(c=>c.Type==types[j]);Text(j+5,p?.Evaluator);if(p!=null)sh.Cell(row,j+8).Value=(double)p.Total;}if(r.Final.HasValue)sh.Cell(row,11).Value=(double)r.Final.Value;Text(12,r.PolicyLabel);Text(13,r.Published?"Đã công bố":r.Reason??"Chờ Admin công bố");}
        sh.Columns().Width=26;sh.Columns(8,11).Style.NumberFormat.Format="0.00";sh.SheetView.FreezeRows(1);using var bytes=new MemoryStream();book.SaveAs(bytes);return bytes.ToArray();
    }
}
