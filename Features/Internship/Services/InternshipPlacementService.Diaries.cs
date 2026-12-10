using System.Text.Json;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Internship.Services;

public sealed record DiaryHistoryRow(long Id,DateTime At,string Action,string? Tasks,string? Results,string? Difficulties,bool HasEvidence)
{
    public string? Feedback {get;init;}
}
public sealed partial class InternshipPlacementService
{
    private void AllowReview(InternshipPlacement p)=>InternshipSupport.Require(p.Status=="Active"&&p.InternshipRound.Status is "Open" or "InProgress"&&DateOnly.FromDateTime(InternshipSupport.Local(Now))>=p.InternshipRound.InternshipStart,"Phân công/đợt chưa thực hiện hoặc đã đóng.",409);
    private async Task OfficialAsync(InternshipPlacement p){
        if(!db.Stage3Enabled)return;
        var e=await db.CourseEnrollments.SingleOrDefaultAsync(e=>e.StudentId==p.StudentId&&e.InternshipRoundId==p.InternshipRoundId);
        InternshipSupport.Require(e is {RegistrationStatus:"Enrolled",SupervisorLecturerId:not null}&&e.SupervisorLecturerId==p.SupervisorLecturerId&&
            (p.PlacementSource!="School"||p.EmployerDecision=="Accepted"),"Cần tiếp nhận hợp lệ và phân công học phần chính thức GV-02/GV-03.",409);
        if(enrollments!=null){
            if(enrollments is SqlCourseEnrollmentSource source)source.Invalidate();
            var student=await db.Students.AsNoTracking().Include(s=>s.Class).ThenInclude(c=>c.Major).Include(s=>s.StudentNavigation).ThenInclude(u=>u.UserRoles).ThenInclude(r=>r.Role).SingleAsync(s=>s.StudentId==p.StudentId);
            var assessment=CourseEnrollmentEligibility.Assess(student,"Internship",p.InternshipRoundId,p.InternshipRound.DepartmentId,enrollments,clock);
            InternshipSupport.Require(assessment.CanRegister,assessment.Reason,409);
        }
    }
    public async Task<InternshipDiaryForm> EditDiaryFormAsync(int id,InternshipActor actor){
        var d=await db.InternshipDiaries.AsNoTracking().SingleOrDefaultAsync(d=>d.DiaryId==id);
        InternshipSupport.Require(d!=null,"Không tìm thấy nhật ký.",404);var p=await FindAsync(d!.PlacementId,actor);
        InternshipSupport.Require(actor.Role==AppRoles.Student,"Chỉ sinh viên được sửa nhật ký của mình.",403);await OfficialAsync(p);
        InternshipSupport.Require(!d.IsConfirmedByEnterprise||d.EnterpriseRevisionRequired||d.LecturerRevisionRequired,"Nhật ký đã xác nhận; cần yêu cầu sửa hợp lệ.",409);
        if(d.EnterpriseRevisionRequired||d.LecturerRevisionRequired)AllowReview(p);else AllowSubmission(p);
        return new(){DiaryId=id,Version=InternshipSupport.Version(d),Week=d.WeekNumber,Start=d.StartDate,End=d.EndDate,Tasks=d.TasksPerformed,Results=d.ResultsAchieved,Difficulties=d.Difficulties};
    }
    public async Task<InternshipDiaryForm> NewDiaryFormAsync(int id,int? week,InternshipActor actor){
        InternshipSupport.Require(actor.Role==AppRoles.Student,"Chỉ sinh viên được ghi nhật ký.",403);
        var p=await FindAsync(id,actor);await OfficialAsync(p);AllowSubmission(p);
        var today=InternshipCalendar.Today(clock);var calendar=InternshipCalendar.Weeks(p.InternshipRound.InternshipStart,p.InternshipRound.InternshipEnd);
        var existing=await db.InternshipDiaries.Where(d=>d.PlacementId==id).Select(d=>d.WeekNumber).ToArrayAsync();
        var period=week.HasValue?calendar.SingleOrDefault(w=>w.Number==week):calendar.FirstOrDefault(w=>w.Start<=today&&!existing.Contains(w.Number));
        InternshipSupport.Require(period!=null&&period.Start<=today,"Chưa có tuần hợp lệ để ghi hoặc toàn bộ tuần đã có nhật ký.",409);
        InternshipSupport.Require(!existing.Contains(period!.Number),"Tuần này đã có nhật ký; mở nhật ký hiện hành để bổ sung.",409);
        return new(){Week=period.Number,Start=period.Start,End=today<period.End?today:period.End};
    }
    public async Task<InternshipReportForm> NewReportFormAsync(int id,string? type,InternshipActor actor){
        InternshipSupport.Require(actor.Role==AppRoles.Student,"Chỉ sinh viên được nộp báo cáo.",403);
        var p=await FindAsync(id,actor);await OfficialAsync(p);
        var reports=await db.InternshipReports.AsNoTracking().Where(r=>r.PlacementId==id).ToArrayAsync();
        var available=new[]{"Outline","Midterm","Final"};
        type??=available.FirstOrDefault(t=>reports.Where(r=>r.ReportType==t).MaxBy(r=>r.VersionNumber)?.Status!="Approved");
        InternshipSupport.Require(type!=null&&available.Contains(type),"Không có loại báo cáo hợp lệ cần nộp.",409);
        var last=reports.Where(r=>r.ReportType==type).MaxBy(r=>r.VersionNumber);
        InternshipSupport.Require(last?.Status!="Approved","Báo cáo đã được duyệt; chỉ nộp lại sau yêu cầu sửa hợp lệ.",409);
        if(last?.Status=="RevisionRequired")AllowReview(p);else AllowSubmission(p);
        return new(){Type=type!};
    }
    public async Task<int> EditDiaryAsync(int id,InternshipDiaryForm form,InternshipActor actor){
        var placement=await db.InternshipDiaries.Where(d=>d.DiaryId==id).Select(d=>(int?)d.PlacementId).SingleOrDefaultAsync();
        InternshipSupport.Require(placement.HasValue,"Không tìm thấy nhật ký.",404);await SaveDiaryAsync(placement!.Value,id,form,actor);return placement.Value;
    }
    private async Task<int> SaveDiaryAsync(int placement,int id,InternshipDiaryForm form,InternshipActor actor){
        string? key=null;
        try{return await InternshipSupport.WriteAsync(db,actor,[AppRoles.Student],async()=>{
            InternshipSupport.Validate(form);var p=await FindAsync(placement,actor,true);await OfficialAsync(p);
            var d=id==0?null:await db.InternshipDiaries.SingleOrDefaultAsync(d=>d.DiaryId==id&&d.PlacementId==placement);
            if(id!=0){
                InternshipSupport.Require(db.Stage3Enabled&&d!=null,"Chưa hỗ trợ sửa nhật ký trên môi trường này.",409);
                InternshipSupport.Current(InternshipSupport.Version(d!),form.Version);
                InternshipSupport.Require(!d!.IsConfirmedByEnterprise||d.EnterpriseRevisionRequired||d.LecturerRevisionRequired,"Nhật ký đã được xác nhận; cần yêu cầu sửa hợp lệ trước khi thay đổi.",409);
                if(d.EnterpriseRevisionRequired||d.LecturerRevisionRequired)AllowReview(p);else AllowSubmission(p);
                InternshipSupport.Require(form.Week==d.WeekNumber,"Không đổi tuần của nhật ký đã có.",409);
                ManagementSupport.Log(db,actor.UserId,"GV05.DiaryBeforeEdit","InternshipDiary",id,JsonSerializer.Serialize(new{d.TasksPerformed,d.ResultsAchieved,d.Difficulties,d.EvidenceFileUrl}));
            }else AllowSubmission(p);
            var period=InternshipCalendar.Weeks(p.InternshipRound.InternshipStart,p.InternshipRound.InternshipEnd).SingleOrDefault(w=>w.Number==form.Week);
            InternshipSupport.Require(period!=null,"Tuần phải nằm trong lịch thực tập của đợt.");
            InternshipSupport.Require(form.Start>=period!.Start&&form.End>=form.Start&&form.End<=period.End&&form.End<=InternshipCalendar.Today(clock),"Ngày nhật ký phải thuộc tuần đã chọn, trong đợt và không ở tương lai.");
            if(id==0)InternshipSupport.Require(!await db.InternshipDiaries.AnyAsync(d=>d.PlacementId==placement&&d.WeekNumber==form.Week),"Tuần này đã có nhật ký; không ghi đè bản đã nộp.",409);
            if(form.Evidence!=null){InternshipSupport.Require(db.Stage3Enabled,"Minh chứng nhật ký chưa bật.",409);key=await files.SaveAsync(form.Evidence,"reports",10*1024*1024);}
            d??=new InternshipDiary{PlacementId=placement,WeekNumber=form.Week};
            d.StartDate=form.Start;d.EndDate=form.End;d.TasksPerformed=form.Tasks.Trim();d.ResultsAchieved=ManagementSupport.Clean(form.Results);d.Difficulties=ManagementSupport.Clean(form.Difficulties);d.SubmittedAt=Now;
            d.IsConfirmedByEnterprise=false;d.EnterpriseRevisionRequired=false;d.LecturerRevisionRequired=false;if(key!=null)d.EvidenceFileUrl=key;
            if(id==0)db.Add(d);await db.SaveChangesAsync();
            await NotificationEvents.PlacementWorkAsync(db,p,Now,id==0?"Có nhật ký thực tập mới":"Nhật ký thực tập được bổ sung","Sinh viên đã nộp nội dung tuần; vui lòng xem và phản hồi theo phân công.");
            ManagementSupport.Log(db,actor.UserId,id==0?"Internship.DiarySubmitted":"GV05.DiaryEdited","InternshipDiary",d.DiaryId);
            return d.DiaryId;
        });}catch{
            if(key!=null){try{if(!await db.InternshipDiaries.AsNoTracking().AnyAsync(d=>d.EvidenceFileUrl==key))files.DeleteOwned(key);}catch(System.Data.Common.DbException){}}
            throw;
        }
    }
    public async Task<IReadOnlyList<DiaryHistoryRow>> DiaryHistoryAsync(int id,InternshipActor actor){
        var d=await db.InternshipDiaries.AsNoTracking().SingleOrDefaultAsync(d=>d.DiaryId==id);InternshipSupport.Require(d!=null,"Không tìm thấy nhật ký.",404);await FindAsync(d!.PlacementId,actor);
        var logs=await db.AuditLogs.AsNoTracking().Where(l=>l.EntityName=="InternshipDiary"&&l.EntityId==id.ToString()).OrderByDescending(l=>l.LogId).Take(100).ToArrayAsync();
        return logs.Select(l=>{using var j=l.ActionType=="GV05.DiaryBeforeEdit"?JsonDocument.Parse(l.DetailDescription!):null;
            string? Value(string name)=>j?.RootElement.GetProperty(name).GetString();
            string? feedback=null;
            if(l.ActionType=="Internship.DiaryReviewed"&&l.DetailDescription is string detail){try{using var review=JsonDocument.Parse(detail);var root=review.RootElement;if(root.TryGetProperty("Note",out var note))feedback=(root.TryGetProperty("Role",out var who)&&who.GetString()==AppRoles.Employer?"Doanh nghiệp: ":"GVHD: ")+note.GetString()+(root.TryGetProperty("RequireRevision",out var revision)&&revision.GetBoolean()?" · Yêu cầu sửa":root.TryGetProperty("Confirm",out var confirm)&&confirm.GetBoolean()?" · Đã xác nhận":"");}catch(JsonException){}}
            return new DiaryHistoryRow(l.LogId,l.CreatedAt,l.ActionType=="GV05.DiaryBeforeEdit"?"Nội dung trước bổ sung":l.ActionType.Contains("Reviewed")?"Phản hồi nhật ký":l.ActionType.Contains("Edited")?"Bổ sung nhật ký":"Nộp nhật ký",Value("TasksPerformed"),Value("ResultsAchieved"),Value("Difficulties"),Value("EvidenceFileUrl")!=null){Feedback=feedback};
        }).ToArray();
    }
    public async Task<string> DiaryEvidenceAsync(int id,long? history,InternshipActor actor){
        var d=await db.InternshipDiaries.AsNoTracking().SingleOrDefaultAsync(d=>d.DiaryId==id);InternshipSupport.Require(d!=null,"Không tìm thấy nhật ký.",404);await FindAsync(d!.PlacementId,actor);
        var key=d.EvidenceFileUrl;
        if(history.HasValue){var json=await db.AuditLogs.Where(l=>l.LogId==history&&l.EntityName=="InternshipDiary"&&l.EntityId==id.ToString()&&l.ActionType=="GV05.DiaryBeforeEdit").Select(l=>l.DetailDescription).SingleOrDefaultAsync();
            InternshipSupport.Require(json!=null,"Không tìm thấy phiên bản minh chứng.",404);using var j=JsonDocument.Parse(json!);key=j.RootElement.GetProperty("EvidenceFileUrl").GetString();}
        InternshipSupport.Require(key!=null,"Nhật ký không có minh chứng.",404);return key!;
    }
}
