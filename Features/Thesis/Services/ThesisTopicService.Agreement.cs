using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using static DoAnTotNghiep.Features.Thesis.Services.ThesisWorkflowSupport;

namespace DoAnTotNghiep.Features.Thesis.Services;
public sealed partial class ThesisTopicService
{
    public async Task<int> ProposeForGroupAsync(int groupId,ThesisAgreementForm form,ThesisActor actor) =>
        await WriteAsync(db,await RoundIdAsync(db,groupId),actor,[AppRoles.Student],async()=>
        {
            ThesisWorkflowSupport.Validate(form);
            var group=await agreement.GroupAsync(groupId,actor);
            Representative(group,actor);
            Current(await agreement.VersionAsync(group),form.Version);
            var page=await agreement.DetailsAsync(groupId,actor);
            ThesisWorkflowSupport.Require(page.CanPropose,
                page.BlockReason??"Chỉ đề xuất trong hạn đăng ký, trước khi GVHD ghi nhận nội dung.",409);

            var registration=group.ThesisRegistrations.SingleOrDefault();
            var topic=registration?.ThesisTopic;
            if(topic!=null)
                ThesisWorkflowSupport.Require(ThesisAgreementService.IsStudentProposal(topic)&&
                    !await db.ThesisRegistrations.AnyAsync(r=>r.TopicId==topic.TopicId&&r.GroupId!=groupId),
                    "Đề xuất đã chuyển sang xét duyệt hoặc thuộc nhóm khác.",409);
            else
            {
                topic=new ThesisTopic
                {
                    ThesisRoundId=group.ThesisRoundId,ProposedByStudentId=actor.UserId,MaxGroupCount=1,
                    MaxStudentsPerGroup=group.ThesisGroupMembers.Count(m=>m.MemberStatus=="Active"),CreatedAt=Now
                };
                db.ThesisRegistrations.Add(new ThesisRegistration
                {
                    ThesisRoundId=group.ThesisRoundId,GroupId=groupId,ThesisTopic=topic,PriorityOrder=1,
                    Status="Pending",RegisteredAt=Now
                });
            }
            SetAgreementContent(topic,form);
            await db.SaveChangesAsync();
            Log(new(actor.UserId,actor.Role),"Thesis.StudentTopicProposed",topic,"Đại diện nhóm #"+groupId+" gửi nội dung cho GVHD xem xét.");
            if(registration==null)
                NotificationWriter.Add(db,Now,[page.SupervisorId!.Value],"Nhóm gửi đề xuất đề tài",
                    "Đại diện nhóm đã nhập đề xuất đề tài khóa luận. Mở chi tiết nhóm để trao đổi và ghi nhận nội dung đã thống nhất.",
                    "/Lecturer/ThesisAgreement/Group/"+groupId);
            return groupId;
        });

    public async Task<int> SaveForGroupAsync(int groupId,ThesisAgreementForm form,ThesisActor actor)=>await WriteAsync(db,await ThesisWorkflowSupport.RoundIdAsync(db,groupId),actor,[AppRoles.Lecturer],async()=>{
        ThesisWorkflowSupport.Validate(form);var group=await agreement.GroupAsync(groupId,actor);ThesisWorkflowSupport.Current(await agreement.VersionAsync(group),form.Version);
        ThesisWorkflowSupport.Require(agreement.RecordingOpen(group.ThesisRound),"Chỉ ghi nhận trong thời gian đăng ký của đợt Open.",409);
        var page=await agreement.DetailsAsync(groupId,actor);ThesisWorkflowSupport.Require(page.CanRecord,page.BlockReason??"Đề tài đã duyệt hoặc không đủ điều kiện ghi nhận.",409);
        var title=form.Title.Trim();var description=form.Description.Trim();ThesisWorkflowSupport.Require(title.Length>0&&description.Length>0,"Tên và mô tả không được chỉ chứa khoảng trắng.");
        var registration=group.ThesisRegistrations.SingleOrDefault();var topic=registration?.ThesisTopic;
        if(topic!=null)ThesisWorkflowSupport.Require(
            (ThesisAgreementService.IsStudentProposal(topic)||topic.LecturerId==actor.UserId&&topic.ProposedByStudentId==null&&Editable(topic.ApprovalStatus))&&
            !await db.ThesisRegistrations.AnyAsync(r=>r.TopicId==topic.TopicId&&r.GroupId!=groupId),
            "Đề tài đã dùng ở phạm vi khác hoặc không còn được sửa.",409);
        var topicId=topic?.TopicId??0;ThesisWorkflowSupport.Require(!await db.ThesisTopics.AnyAsync(t=>t.TopicId!=topicId&&t.ThesisRoundId==group.ThesisRoundId&&t.LecturerId==actor.UserId&&t.Title==title),"Bạn đã có đề tài cùng tên trong đợt. Giữ đề tài cũ và chọn tên phân biệt.",409);
        if(topic==null){topic=new(){ThesisRoundId=group.ThesisRoundId,LecturerId=actor.UserId,MaxGroupCount=1,MaxStudentsPerGroup=group.ThesisGroupMembers.Count(m=>m.MemberStatus=="Active"),CreatedAt=Now};db.ThesisTopics.Add(topic);}
        topic.LecturerId=actor.UserId;
        topic.ProposedByStudentId=null;
        SetAgreementContent(topic,form);
        if(registration==null)db.ThesisRegistrations.Add(new(){ThesisRoundId=group.ThesisRoundId,GroupId=groupId,ThesisTopic=topic,PriorityOrder=1,Status="Pending",RegisteredAt=Now});
        group.Status="Registered";await db.SaveChangesAsync();
        Log(new(actor.UserId,actor.Role),topicId==0?"Thesis.TopicCreated":"Thesis.TopicUpdated",topic,"GVHD ghi nhận nội dung đã trao đổi với nhóm #"+groupId+"; chờ Admin duyệt nội dung, chưa chốt đề tài.");
        await NotificationEvents.AdminsAsync(db,Now,"Nội dung khóa luận chờ duyệt","GVHD đã ghi nhận đề tài gắn với nhóm sau phân công chính thức.","/Admin/ThesisTopics/Details/"+topic.TopicId);
        NotificationWriter.Add(db,Now,group.ThesisGroupMembers.Where(m=>m.MemberStatus=="Active").Select(m=>m.StudentId),"Đề tài khóa luận được ghi nhận","GVHD đã ghi nhận nội dung đã trao đổi. Theo dõi kết quả duyệt và chốt tại Khóa luận của tôi.","/Student/ThesisAgreement/Group/"+groupId);
        return groupId;
    });

    private static void SetAgreementContent(ThesisTopic topic,ThesisAgreementForm form)
    {
        topic.Title=form.Title.Trim();
        topic.Description=form.Description.Trim();
        topic.Requirements=ManagementSupport.Clean(form.Requirements);
        topic.Technologies=ManagementSupport.Clean(form.Technologies);
        topic.ApprovalStatus="Pending";
    }
}
