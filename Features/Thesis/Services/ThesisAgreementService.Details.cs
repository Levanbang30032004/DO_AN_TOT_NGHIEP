using DoAnTotNghiep.Features.Thesis.ViewModels;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using static DoAnTotNghiep.Features.Thesis.Services.ThesisWorkflowSupport;

namespace DoAnTotNghiep.Features.Thesis.Services;
public sealed partial class ThesisAgreementService
{
    // Owner approved on 08/12: recording/review during Open registration;
    // final assignment still follows the existing post-registration deadline.
    internal bool RecordingOpen(ThesisRound round)=>ThesisGroupRules.RegistrationOpen(round,clock.GetUtcNow().UtcDateTime);
    internal async Task<bool> LinkedRecordingAsync(ThesisTopic topic)
    {
        if(!db.Stage3Enabled)return false;
        var groups=await ThesisGroupRules.Query(db).Include(g=>g.ThesisRegistrations).ThenInclude(r=>r.ThesisTopic)
            .Where(g=>g.ThesisRegistrations.Any(r=>r.TopicId==topic.TopicId)).ToArrayAsync();
        return groups.Length==1&&groups[0].SupervisorLecturerId==topic.LecturerId&&
            groups[0].ThesisRegistrations.Count==1&&groups[0].ThesisRegistrations.Single().Status=="Pending"&&
            groups[0].Status=="Registered"&&await AlignmentAsync(groups[0])==null&&
            !await db.ThesisSubmissions.AnyAsync(s=>s.GroupId==groups[0].GroupId);
    }
    public async Task<ThesisAgreementDetails> DetailsAsync(int id,ThesisActor actor)
    {
        var group=await GroupAsync(id,actor);var ids=group.ThesisGroupMembers.Where(m=>m.MemberStatus=="Active").Select(m=>m.StudentId).ToArray();
        var enrollments=await WithPeople(db.CourseEnrollments.AsNoTracking().Where(e=>e.ThesisRoundId==group.ThesisRoundId&&e.RegistrationStatus=="Enrolled"&&ids.Contains(e.StudentId))).ToArrayAsync();
        var official=group.ThesisRegistrations.SingleOrDefault(r=>r.Status=="Approved");
        var pending=group.ThesisRegistrations.Where(r=>r.Status=="Pending").ToArray();var registration=official??(pending.Length==1?pending[0]:null);var topic=registration?.ThesisTopic;
        var studentProposal=IsStudentProposal(topic);
        var block=await AlignmentAsync(group);var officialTopic=official!=null;
        if(officialTopic)block="Đề tài đã chốt chính thức. Không mở chỉnh sửa hoặc thay đề tài ngoài quy trình được duyệt.";
        else if(pending.Length>1||group.ThesisRegistrations.Any(r=>r.Status!="Pending"))block="Nhóm có đăng ký/lịch sử theo luồng hiện có. Giữ nguyên và xử lý tại Điều phối khóa luận.";
        else if(group.Status is not("Forming" or "Registered")||group.ReviewerLecturerId!=null||await db.ThesisSubmissions.AnyAsync(s=>s.GroupId==id))block="Nhóm đã bước sang giai đoạn thực hiện hoặc có dữ liệu cần bảo toàn.";
        else if(topic!=null&&(topic.ThesisRoundId!=group.ThesisRoundId||!studentProposal&&topic.LecturerId!=group.SupervisorLecturerId))block="Đề tài không khớp GVHD hoặc đợt khóa luận của nhóm.";
        var sourceReady=block==null;var canRecord=sourceReady&&RecordingOpen(group.ThesisRound)&&actor.Role==AppRoles.Lecturer&&(topic==null||topic.ApprovalStatus is "Pending" or "Rejected" or "RevisionRequired");
        var canReview=sourceReady&&RecordingOpen(group.ThesisRound)&&actor.Role==AppRoles.Admin&&!studentProposal&&topic?.ApprovalStatus=="Pending";
        var canFinalize=sourceReady&&actor.Role==AppRoles.Admin&&topic?.ApprovalStatus=="Approved"&&group.ThesisRound.Status is "Open" or "InProgress"&&clock.GetUtcNow().UtcDateTime>group.ThesisRound.RegistrationEnd;
        var canPropose=db.Stage3Enabled&&sourceReady&&RecordingOpen(group.ThesisRound)&&actor.Role==AppRoles.Student&&
            (topic==null||studentProposal)&&group.ThesisGroupMembers.Any(m=>m.StudentId==actor.UserId&&m.MemberStatus=="Active"&&m.MemberRole=="Leader");
        var state=officialTopic?"Official":studentProposal?"AwaitingSupervisorReview":topic?.ApprovalStatus??"NoTopic";var person=group.SupervisorLecturer?.LecturerNavigation;
        var next=block??(actor.Role==AppRoles.Student?Next(state):state=="NoTopic"?"GVHD trao đổi với nhóm và ghi nhận nội dung đã thống nhất trong thời gian đăng ký.":Next(state));
        if(!officialTopic&&sourceReady&&!RecordingOpen(group.ThesisRound)&&!canFinalize)next=clock.GetUtcNow().UtcDateTime<group.ThesisRound.RegistrationStart?"Chưa đến thời gian ghi nhận đề tài.":"Đã hết hạn ghi nhận/duyệt nội dung. Admin kiểm tra lịch và đăng ký hiện có; không tự mở lại đề tài.";
        return new(actor.Role,id,group.ThesisRoundId,group.ThesisRound.RoundName,group.ThesisRound.Status,group.GroupName,group.GroupType,await VersionAsync(group),group.SupervisorLecturerId,person?.FullName,person?.Email,person?.PhoneNumber,
            enrollments.Select(e=>Row(e,group)).ToArray(),topic?.TopicId,topic?.Title,topic?.Description,topic?.Requirements,topic?.Technologies,topic?.ApprovalStatus,topic?.DepartmentHeadNote,officialTopic,canRecord,canReview,canFinalize,block,next,registration?.RegistrationId,null,await GroupVersionAsync(db,group),group.ThesisRound.RegistrationStart,group.ThesisRound.RegistrationEnd)
            {CanPropose=canPropose,AwaitingSupervisorReview=studentProposal};
    }
    public async Task<int> FinalizeAsync(int id,ThesisVersionForm form,ThesisActor actor,ThesisAssignmentService assignments)
    {
        Validate(form);var page=await DetailsAsync(id,actor);Current(page.Version,form.Version);Require(page.CanFinalize,page.BlockReason??"Chưa đủ điều kiện chốt đề tài sau hạn đăng ký.",409);
        // Details may have populated the request-scoped identity map/enrollment
        // snapshot. The existing assignment service must reread under its locks.
        RefreshForWrite();
        return await assignments.ApproveAsync(id,new(){Version=page.GroupVersion!,RegistrationId=page.RegistrationId,SupervisorId=page.SupervisorId!.Value},actor);
    }
}
