using System.Data;
using System.Text.Json;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Areas.Admin.Services;

public sealed partial class SupervisionService
{
    public WorkflowReadiness WorkflowReadiness=>deployment.Check(db.Database.GetDbConnection());
    public bool WorkflowEnabled=>WorkflowReadiness.Enabled;
    public async Task<WorkflowReadiness> ReadinessAsync(int actor){await AdminAsync(actor);return WorkflowReadiness;}
    private void RequireWorkflow()=>Require(WorkflowEnabled,WorkflowReadiness.Message,409);
    private SupervisionPlan FindPlan(Guid id)=>workflow.List().SingleOrDefault(p=>p.Id==id)??throw new InternshipRuleException("Không tìm thấy phương án trong phạm vi được phép.",404);
    private static void Mutable(SupervisionPlan p)=>Require(p.Status is "Draft" or "Sent","Phương án đã chốt hoặc cần đối chiếu khôi phục; không thể sửa/gửi/chốt lại.",409);
    private static void Sequence(SupervisionPlan p,int sequence)=>Require(p.Sequence==sequence,"Phương án hoặc phản hồi đã thay đổi. Tải lại để xem nội dung mới trước khi thao tác.",409);
    private static IReadOnlyList<SupervisionReply> Effective(SupervisionPlanVersion v)=>v.Replies.GroupBy(r=>r.LecturerId).Select(g=>g.Last()).ToArray();
    private static bool AllAgree(SupervisionPlanVersion v)=>v.Preview.Rows.Where(r=>r.Error==null).Select(r=>r.LecturerId).Distinct()
        .All(id=>Effective(v).Any(r=>r.LecturerId==id&&r.Decision=="Agree"));
    private SupervisionPlan Reload(SupervisionPlan p)=>workflow.Read(p.Module,p.RoundId,p.Id)??throw new InternshipRuleException("Phương án không còn trong kho; cần đối chiếu bản sao lưu.",409);
    public async Task<IReadOnlyList<SupervisionPlan>> PlansAsync(int actor)
    {RequireWorkflow();await AdminAsync(actor);return await NamedPlansAsync();}
    private async Task<SupervisionPlan[]> NamedPlansAsync()
    {
        var plans=workflow.List();var ids=plans.Select(p=>p.RoundId).Distinct().ToArray();
        var internships=await db.InternshipRounds.AsNoTracking().Where(r=>ids.Contains(r.InternshipRoundId)).ToDictionaryAsync(r=>r.InternshipRoundId,r=>r.RoundName);
        var theses=await db.ThesisRounds.AsNoTracking().Where(r=>ids.Contains(r.ThesisRoundId)).ToDictionaryAsync(r=>r.ThesisRoundId,r=>r.RoundName);
        return plans.Select(p=>p with{RoundName=(p.Module=="Internship"?internships:theses).GetValueOrDefault(p.RoundId,"Đợt không còn trong SQL")}).ToArray();
    }
    public async Task<Guid> CreatePlanAsync(Guid token,int actor,bool confirmExcelMapping=false)
    {
        RequireWorkflow();var preview=await GetPreviewAsync(token,actor);
        Require(preview.CanSaveForFeedback,preview.IsThesisExcel
            ?"Tất cả dòng Excel khóa luận phải hợp lệ và sinh viên chưa có phân công trước khi lưu phương án."
            :"Chỉ lưu phương án tự động có sinh viên đủ điều kiện hoặc danh sách Excel phân công khóa luận.");
        Require(!preview.IsThesisExcel||confirmExcelMapping,"Admin cần xác nhận đã đối chiếu từng cặp sinh viên – giảng viên trong Excel và đúng đợt khóa luận.");
        await using var fileLock=await workflow.LockAsync(preview.Module,preview.RoundId);
        await using var transaction=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);await LockAsync();
        preview=await GetPreviewAsync(token,actor);var source=await ReadAsync(preview.Module,preview.RoundId);
        Require(source.Fingerprint==preview.Fingerprint,"Nguồn đã thay đổi. Tạo lại xem trước trước khi lưu.",409);
        Require(!workflow.List().Any(p=>p.Module==preview.Module&&p.RoundId==preview.RoundId&&p.Status!="Committed"),"Đợt đã có phương án chưa chốt. Mở phương án hiện có để điều chỉnh hoặc đối chiếu.",409);
        var now=clock.GetUtcNow();var plan=new SupervisionPlan(Guid.NewGuid(),preview.Module,preview.RoundId,actor,now,"Draft",[new(1,preview with{Token=Guid.NewGuid()},now,actor,null,null,[])]);
        plan=workflow.Append(null,plan,"Created");await transaction.CommitAsync();previews.Remove(token);return plan.Id;
    }
    public async Task<SupervisionPlanPage> PlanAsync(Guid id,int actor)
    {
        RequireWorkflow();await AdminAsync(actor);var plan=FindPlan(id);
        plan=plan with{RoundName=plan.Module=="Internship"?await db.InternshipRounds.Where(r=>r.InternshipRoundId==plan.RoundId).Select(r=>r.RoundName).SingleAsync():await db.ThesisRounds.Where(r=>r.ThesisRoundId==plan.RoundId).Select(r=>r.RoundName).SingleAsync()};
        var source=await ReadAsync(plan.Module,plan.RoundId);var current=source.Fingerprint==plan.Current.Preview.Fingerprint;
        var warning=plan.Status is "Committing" or "RecoveryRequired"?"Cần đối chiếu tệp và SQL trước khi tiếp tục. Dùng Kiểm tra/khôi phục; không chốt lại.":
            plan.Status!="Committed"&&!current?"Dữ liệu hoặc định mức đã đổi. Tạo lại phiên bản từ dữ liệu hiện tại và gửi lại để lấy phản hồi mới.":null;
        return new(plan,current,plan.Status=="Sent"&&current&&plan.Current.Preview.CanSaveForFeedback&&AllAgree(plan.Current),warning);
    }
    public async Task SendPlanAsync(Guid id,int sequence,int actor)
    {
        RequireWorkflow();await AdminAsync(actor);var found=FindPlan(id);
        await using var fileLock=await workflow.LockAsync(found.Module,found.RoundId);
        await using var transaction=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);await LockAsync();var plan=Reload(found);
        Mutable(plan);Sequence(plan,sequence);Require(plan.Status=="Draft","Phiên bản đã gửi; điều chỉnh thành phiên bản mới trước khi gửi lại.",409);
        var source=await ReadAsync(plan.Module,plan.RoundId);Require(source.Fingerprint==plan.Current.Preview.Fingerprint,"Nguồn đã thay đổi. Tạo lại phiên bản từ dữ liệu hiện tại.",409);
        Require(plan.Current.Preview.CanSaveForFeedback,"Phương án không đủ điều kiện để gửi. Kiểm tra dữ liệu và phiên bản hiện tại.");
        var version=plan.Current with{Sent=clock.GetUtcNow(),SentBy=actor};
        workflow.Append(plan,plan with{Status="Sent",Versions=plan.Versions.Take(plan.Versions.Count-1).Append(version).ToArray()},"Sent");
        await transaction.CommitAsync();
    }
    public async Task EditPlanAsync(Guid id,SupervisionPlanEditForm form,int actor)
    {
        RequireWorkflow();await AdminAsync(actor);var found=FindPlan(id);
        await using var fileLock=await workflow.LockAsync(found.Module,found.RoundId);
        await using var transaction=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);await LockAsync();var plan=Reload(found);Mutable(plan);Sequence(plan,form.Sequence);
        Require(plan.Current.Preview.Mode=="Auto","Danh sách Excel đã đối chiếu giữ nguyên từng cặp sinh viên – giảng viên.");
        var reason=form.Reason?.Trim()??"";Require(reason.Length is >=3 and <=500,"Nhập lý do điều chỉnh từ 3 đến 500 ký tự.");
        var source=await ReadAsync(plan.Module,plan.RoundId);Require(source.Fingerprint==plan.Current.Preview.Fingerprint,"Nguồn đã đổi; dùng Tạo lại từ dữ liệu hiện tại.",409);
        var rows=plan.Current.Preview.Rows;var changes=form.Changes??[];
        Require(changes.Length>0&&changes.Length<=10000&&changes.Select(c=>c.StudentId).Distinct().Count()==changes.Length,"Danh sách điều chuyển trống, trùng hoặc quá lớn.");
        Require(changes.All(c=>rows.Any(r=>r.StudentId==c.StudentId&&r.CanAdjust&&r.PreviousLecturerId==null)),"Không được sửa phân công chính thức hoặc sinh viên bị chặn.");
        var selected=rows.ToDictionary(r=>r.StudentId,r=>r.LecturerId>0?(int?)r.LecturerId:null);foreach(var change in changes)selected[change.StudentId]=change.LecturerId;
        foreach(var row in rows.Where(r=>r.CanAdjust)){
            var student=source.Students.Single(s=>s.StudentId==row.StudentId);var assessment=Assess(student,plan.Module,plan.RoundId,source.Department);
            Require(assessment.CanRegister,"Điều kiện học vụ đã thay đổi: "+assessment.Reason,409);
            Require(selected[row.StudentId]==null||source.Lecturers.Any(l=>l.Id==selected[row.StudentId]&&l.Limit.HasValue),"Giảng viên phải hoạt động, đúng khoa và có định mức.");
        }
        foreach(var teacher in source.Lecturers){var extra=rows.Count(r=>r.CanAdjust&&selected[r.StudentId]==teacher.Id);if(extra>0)Require(teacher.Limit.HasValue&&teacher.Load+extra<=teacher.Limit.Value,$"Vượt định mức {teacher.Code}: {teacher.Load+extra}/{teacher.Limit}. Phương án đã lưu vẫn giữ nguyên.");}
        var choices=rows.Select(row=>{
            if(!row.CanAdjust)return row;var teacher=source.Lecturers.SingleOrDefault(l=>l.Id==selected[row.StudentId]);var manual=teacher?.Id!=row.OriginalLecturerId;
            return row with{LecturerId=teacher?.Id??0,LecturerName=teacher?.Name??"Chưa chọn giảng viên",ManuallyAdjusted=manual,
                Error=teacher==null?"Admin để lại chưa phân công.":null,Explanation=manual?"Admin điều chỉnh trước khi gửi lại: "+reason:row.Explanation};
        }).ToArray();
        var preview=plan.Current.Preview with{Token=Guid.NewGuid(),Owner=actor,Reason=reason,Rows=choices,Balance=SupervisionBalancer.Summarize(source.Lecturers,OfficialRows(source),choices)};
        var next=new SupervisionPlanVersion(plan.Current.Number+1,preview,clock.GetUtcNow(),actor,null,null,[]);
        workflow.Append(plan,plan with{Status="Draft",Versions=plan.Versions.Append(next).ToArray(),Intent=null,RecoveryNote=null},"Revised");await transaction.CommitAsync();
    }
    public async Task RebasePlanAsync(Guid id,int sequence,int actor)
    {
        RequireWorkflow();await AdminAsync(actor);var found=FindPlan(id);
        await using var fileLock=await workflow.LockAsync(found.Module,found.RoundId);
        await using var transaction=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);await LockAsync();var plan=Reload(found);Mutable(plan);Sequence(plan,sequence);
        var current=plan.Current.Preview;
        var form=new SupervisionPreviewForm{Module=plan.Module,RoundId=plan.RoundId,Mode=current.Mode,Reference=current.Reference,Reason=current.Reason};
        SupervisionPreview preview;
        if(current.IsThesisExcel)
        {
            var source=await ReadAsync(plan.Module,plan.RoundId);
            Require(source.Status is "Open" or "InProgress" or "Defense","Đợt đã đóng.",409);
            var pairs=current.Rows.Select(row=>(row.StudentId,row.LecturerId,(string?)null)).ToArray();
            preview=BuildPreview(source,form,pairs,actor);
            Require(preview.CanSaveForFeedback&&preview.Rows.Zip(current.Rows).All(pair=>
                pair.First.EnrollmentId==pair.Second.EnrollmentId&&pair.First.StudentCode==pair.Second.StudentCode),
                "Danh sách Excel không còn khớp hồ sơ học phần hoặc định mức. Không chuyển sinh viên cho giảng viên khác.",409);
        }
        else
        {
            var token=await PreviewAsync(form,actor);
            preview=await GetPreviewAsync(token,actor);
            Require(preview.CanSaveForFeedback,"Không còn sinh viên đủ điều kiện chưa phân công. Đối chiếu SQL/khôi phục trước khi tiếp tục.",409);
            previews.Remove(token);
        }
        var next=new SupervisionPlanVersion(plan.Current.Number+1,preview with{Token=Guid.NewGuid()},clock.GetUtcNow(),actor,null,null,[]);
        workflow.Append(plan,plan with{Status="Draft",Versions=plan.Versions.Append(next).ToArray(),Intent=null,RecoveryNote=null},"Rebased");await transaction.CommitAsync();
    }
    private async Task LecturerAsync(int actor)
    {RequireWorkflow();await InternshipSupport.AuthorizeAsync(db,new(actor,AppRoles.Lecturer),AppRoles.Lecturer);}
    public async Task<IReadOnlyList<LecturerPlanRow>> LecturerPlansAsync(int actor)
    {
        await LecturerAsync(actor);return (await NamedPlansAsync()).Select(plan=>{
            var version=plan.Versions.LastOrDefault(v=>v.Sent!=null&&v.Preview.Rows.Any(r=>r.Error==null&&r.LecturerId==actor));
            var reply=version==null?null:Effective(version).SingleOrDefault(r=>r.LecturerId==actor);
            return version==null?null:new LecturerPlanRow(plan.Id,plan.Module,plan.RoundId,version.Number,version.Preview.Rows.Count(r=>r.Error==null&&r.LecturerId==actor),version.Number==plan.Current.Number?plan.Status:"Historical",reply?.Decision){RoundName=plan.RoundName,NeedsReply=plan.Status=="Sent"&&plan.Current.Number==version.Number&&reply==null};
        }).Where(r=>r!=null).Cast<LecturerPlanRow>().ToArray();
    }
    public async Task<int?> PendingWorkflowCountAsync(int actor)
    {
        if(!WorkflowEnabled)return 0;
        try{return (await LecturerPlansAsync(actor)).Count(p=>p.NeedsReply);}
        catch(Exception e)when(e is IOException or InvalidDataException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException or JsonException){return null;}
    }
    public async Task<LecturerPlanPage> LecturerPlanAsync(Guid id,int actor)
    {
        await LecturerAsync(actor);var plan=FindPlan(id);var version=plan.Versions.LastOrDefault(v=>v.Sent!=null&&v.Preview.Rows.Any(r=>r.Error==null&&r.LecturerId==actor));
        Require(version!=null,"Bạn không thuộc phạm vi giảng viên đã nhận phương án này.",404);
        return new(id,plan.Module,plan.RoundId,version!.Number,version.Preview.Token,version.Number==plan.Current.Number?plan.Status:"Historical",
            plan.Status=="Sent"&&plan.Current.Number==version.Number,version.Preview.Rows.Where(r=>r.Error==null&&r.LecturerId==actor).ToArray(),
            version.Replies.Where(r=>r.LecturerId==actor).ToArray()){RoundName=plan.Module=="Internship"?await db.InternshipRounds.Where(r=>r.InternshipRoundId==plan.RoundId).Select(r=>r.RoundName).SingleAsync():await db.ThesisRounds.Where(r=>r.ThesisRoundId==plan.RoundId).Select(r=>r.RoundName).SingleAsync()};
    }
    public async Task ReplyPlanAsync(Guid id,SupervisionReplyForm form,int actor)
    {
        await LecturerAsync(actor);var found=FindPlan(id);await using var fileLock=await workflow.LockAsync(found.Module,found.RoundId);
        await using var transaction=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);await LockAsync();var plan=Reload(found);var version=plan.Current;
        Require(plan.Status=="Sent"&&version.Sent!=null&&version.Preview.Token==form.VersionToken,"Phương án đã được sửa/gửi lại/chốt. Tải lại đúng phiên bản để phản hồi.",409);
        Require(version.Preview.Rows.Any(r=>r.Error==null&&r.LecturerId==actor),"Không có sinh viên dự kiến thuộc phạm vi của bạn.",403);
        Require(form.Decision is "Agree" or "RequestChanges","Chọn đồng ý hoặc đề nghị điều chỉnh.");var reason=form.Reason?.Trim()??"";
        Require(reason.Length<=1000&&(form.Decision!="RequestChanges"||reason.Length>=3),"Đề nghị điều chỉnh cần lý do từ 3 đến 1000 ký tự.");Require(form.RequestId!=Guid.Empty,"Thiếu mã thao tác phản hồi.");
        var replay=version.Replies.SingleOrDefault(r=>r.Id==form.RequestId);
        if(replay!=null){Require(replay.LecturerId==actor&&replay.Decision==form.Decision&&replay.Reason==reason,"Mã phản hồi đã được dùng cho nội dung khác.",409);await transaction.CommitAsync();return;}
        Require(Effective(version).SingleOrDefault(r=>r.LecturerId==actor)?.Id==form.PreviousReply,"Phản hồi của bạn đã thay đổi ở một phiên khác. Tải lại trước khi sửa.",409);
        var updated=version with{Replies=version.Replies.Append(new(form.RequestId,actor,form.Decision,reason,clock.GetUtcNow())).ToArray()};
        workflow.Append(plan,plan with{Versions=plan.Versions.Take(plan.Versions.Count-1).Append(updated).ToArray()},"Responded");await transaction.CommitAsync();
    }
    public async Task CommitPlanAsync(Guid id,int sequence,int actor)
    {
        RequireWorkflow();await AdminAsync(actor);var found=FindPlan(id);await using var fileLock=await workflow.LockAsync(found.Module,found.RoundId);
        await using var transaction=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);await LockAsync();var plan=Reload(found);
        Mutable(plan);Sequence(plan,sequence);Require(plan.Status=="Sent"&&plan.Current.Preview.CanSaveForFeedback&&AllAgree(plan.Current),"Cần phương án hợp lệ và phản hồi đồng ý của đủ giảng viên trên đúng phiên bản đang gửi trước khi Admin chốt.",409);
        var source=await ReadAsync(plan.Module,plan.RoundId);Require(source.Fingerprint==plan.Current.Preview.Fingerprint,"Nguồn đã đổi; không chốt phương án cũ.",409);
        var intent=new SupervisionCommitIntent(Guid.NewGuid(),plan.Current.Preview.Token,actor,clock.GetUtcNow());
        var pending=workflow.Append(plan,plan with{Status="Committing",Intent=intent},"PreparingCommit");
        try{
            workflowFaults.Hit("IntentSaved");await ApplyConfirmationAsync(plan.Current.Preview,actor,plan.Current.Preview.IsThesisExcel,true);
            workflowFaults.Hit("BeforeSqlCommit");await transaction.CommitAsync();workflowFaults.Hit("SqlCommitted");
            workflow.Append(pending,pending with{Status="Committed",CommittedAt=clock.GetUtcNow(),RecoveryNote=null},"Committed");workflowFaults.Hit("ReceiptSaved");
        }catch{db.ChangeTracker.Clear();throw;}
    }
    public async Task RecoverPlanAsync(Guid id,int actor)
    {
        RequireWorkflow();await AdminAsync(actor);var found=FindPlan(id);await using var fileLock=await workflow.LockAsync(found.Module,found.RoundId);
        await using var transaction=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);await LockAsync();var plan=Reload(found);
        var choices=plan.Current.Preview.Rows.Where(r=>r.Error==null).ToArray();var ids=choices.Select(r=>r.EnrollmentId.ToString()).ToArray();
        var token=plan.Current.Preview.Token.ToString();var receipts=await db.AuditLogs.AsNoTracking().Where(l=>l.EntityName=="CourseEnrollment"&&l.ActionType=="GV03.SupervisorAssigned"&&ids.Contains(l.EntityId!)&&l.DetailDescription!=null&&l.DetailDescription.Contains(token)).ToArrayAsync();
        var matched=new HashSet<int>();var valid=true;
        foreach(var receipt in receipts){
            try{using var json=JsonDocument.Parse(receipt.DetailDescription!);var data=json.RootElement;var row=choices.SingleOrDefault(r=>r.EnrollmentId.ToString()==receipt.EntityId);
                if(row==null||data.GetProperty("Preview").GetGuid()!=plan.Current.Preview.Token||data.GetProperty("Module").GetString()!=plan.Module||data.GetProperty("RoundId").GetInt32()!=plan.RoundId||
                    data.GetProperty("New").GetInt32()!=row.LecturerId||data.GetProperty("Source").GetString()!=AssignmentSource(plan.Current.Preview,row,true)||receipt.ActorUserId==null||
                    (plan.Intent!=null&&receipt.ActorUserId!=plan.Intent.Actor)||!matched.Add(row.EnrollmentId))valid=false;
            }catch(Exception e)when(e is JsonException or KeyNotFoundException or InvalidOperationException or FormatException){valid=false;}
        }
        SupervisionPlan next;
        if(valid&&choices.Length>0&&matched.Count==choices.Length)next=plan with{Status="Committed",CommittedAt=plan.CommittedAt??clock.GetUtcNow(),RecoveryNote="Đã đối chiếu đủ biên nhận GV03 trong SQL; không ghi phân công lần nữa."};
        else{
            var enrollmentIds=choices.Select(r=>r.EnrollmentId).ToArray();var current=await db.CourseEnrollments.AsNoTracking().Where(e=>enrollmentIds.Contains(e.EnrollmentId)).Select(e=>new{e.EnrollmentId,e.RowVersion,e.SupervisorLecturerId}).ToArrayAsync();
            var unchanged=choices.All(r=>current.Any(e=>e.EnrollmentId==r.EnrollmentId&&Convert.ToHexString(e.RowVersion)==r.Version&&e.SupervisorLecturerId==r.PreviousLecturerId));
            if(receipts.Length==0&&unchanged&&plan.Status!="Committed")next=plan with{Status=plan.Current.Sent==null?"Draft":"Sent",Intent=null,RecoveryNote="SQL chưa ghi lần chốt này; dữ liệu nguồn giữ nguyên. Có thể xem xét và xác nhận lại."};
            else next=plan with{Status="RecoveryRequired",RecoveryNote="SQL và kho tệp không đồng bộ hoặc thiếu biên nhận. Dừng chốt; cần khôi phục đồng bộ database, tệp và keys, không tự ghi đè phân công."};
        }
        workflow.Append(plan,next,"Reconciled");await transaction.CommitAsync();
    }
}
