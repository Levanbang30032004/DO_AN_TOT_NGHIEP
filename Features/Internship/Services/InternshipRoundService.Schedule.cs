using System.Text.Json;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Internship.Services;

public sealed partial class InternshipRoundService
{
    // Audit revision also invalidates forms when dates change and then return to earlier values.
    private static string RoundVersion(InternshipRound r,long revision)=>ManagementSupport.Version(new{Round=InternshipSupport.Version(r),Revision=revision});
    private async Task<long> RoundRevisionAsync(int id) {
        var key=id.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return await db.AuditLogs.Where(l=>l.EntityName=="InternshipRound"&&l.EntityId==key).MaxAsync(l=>(long?)l.LogId)??0;
    }
    private static InternshipRoundScheduleSnapshot ScheduleSnapshot(InternshipRound r)=>new(r.InternshipRoundId,r.RoundName,r.Status,
        InternshipSupport.Local(r.RegistrationStart),InternshipSupport.Local(r.RegistrationEnd),r.InternshipStart,r.InternshipEnd);
    public async Task<InternshipRoundScheduleForm> ScheduleAsync(int id,InternshipActor actor) {
        await InternshipSupport.AuthorizeAsync(db,actor,AppRoles.Admin);
        var r=await db.InternshipRounds.AsNoTracking().SingleOrDefaultAsync(r=>r.InternshipRoundId==id);
        InternshipSupport.Require(r!=null,"Không tìm thấy đợt thực tập.",404);
        InternshipSupport.Require(r!.Status!="Closed","Đợt đã đóng, không được điều chỉnh lịch.",409);
        return new(){Version=RoundVersion(r,await RoundRevisionAsync(id)),RegistrationStart=InternshipSupport.Local(r.RegistrationStart),
            RegistrationEnd=InternshipSupport.Local(r.RegistrationEnd),Start=r.InternshipStart,End=r.InternshipEnd,Current=ScheduleSnapshot(r)};
    }
    public Task<int> AdjustScheduleAsync(int id,InternshipRoundScheduleForm form,InternshipActor actor)=>InternshipSupport.WriteAsync(db,actor,[AppRoles.Admin],async()=>{
        InternshipSupport.Validate(form);
        if(db.Database.IsSqlServer())await db.Database.ExecuteSqlInterpolatedAsync($"SELECT InternshipRoundId FROM dbo.InternshipRounds WITH (UPDLOCK,HOLDLOCK) WHERE InternshipRoundId={id}");
        var r=await db.InternshipRounds.SingleOrDefaultAsync(r=>r.InternshipRoundId==id);
        InternshipSupport.Require(r!=null,"Không tìm thấy đợt thực tập.",404);
        InternshipSupport.Require(r!.Status!="Closed","Đợt đã đóng, không được điều chỉnh lịch.",409);
        InternshipSupport.Current(RoundVersion(r,await RoundRevisionAsync(id)),form.Version);
        var start=form.RegistrationStart!.Value;var end=form.RegistrationEnd!.Value;
        InternshipSupport.Require(start>=DateTime.MinValue.AddHours(7)&&end>=DateTime.MinValue.AddHours(7)&&end>=start&&
            form.Start> DateOnly.MinValue&&form.End>=form.Start&&DateOnly.FromDateTime(end)<=form.End,"Lịch đăng ký/thực tập chưa hợp lệ. Hạn đăng ký không được sau ngày kết thúc thực tập.");
        var utcStart=InternshipSupport.Utc(start);var utcEnd=InternshipSupport.Utc(end);
        InternshipSupport.Require(r.RegistrationStart!=utcStart||r.RegistrationEnd!=utcEnd||r.InternshipStart!=form.Start||r.InternshipEnd!=form.End,"Lịch mới chưa có thay đổi so với lịch hiện tại.");
        var before=ScheduleSnapshot(r);
        r.RegistrationStart=utcStart;r.RegistrationEnd=utcEnd;r.InternshipStart=form.Start!.Value;r.InternshipEnd=form.End!.Value;
        ManagementSupport.Log(db,actor.UserId,"Internship.RoundScheduleAdjusted","InternshipRound",id,
            JsonSerializer.Serialize(new{Reason=form.Reason.Trim(),TimeZone="UTC+7",Before=before,After=ScheduleSnapshot(r)}));
        return id;
    });
}
