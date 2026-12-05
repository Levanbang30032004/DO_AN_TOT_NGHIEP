using DoAnTotNghiep.Areas.Admin.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Areas.Admin.Services;

public sealed partial class SupervisionService
{
    private static SupervisionStudent[] OfficialRows(Snapshot snapshot)=>snapshot.Enrollments
        .Where(e=>e.RegistrationStatus=="Enrolled"&&e.SupervisorLecturerId!=null).Select(e=>{
            var s=snapshot.Students.Single(s=>s.StudentId==e.StudentId);
            return new SupervisionStudent(s.StudentId,e.EnrollmentId,s.StudentCode,s.StudentNavigation.FullName,s.Class.ClassName,s.Gpa,e.SupervisorLecturerId,
                e.SupervisorLecturer?.LecturerNavigation.FullName,"Official","Giữ phân công chính thức",Convert.ToHexString(e.RowVersion),e.AssignmentSource);
        }).ToArray();

    public async Task<Guid> AdjustAsync(Guid token,SupervisionAdjustmentForm form,int actor)
    {
        var preview=await GetPreviewAsync(token,actor);
        Require(preview.Mode=="Auto","Chỉ điều chỉnh phương án tự động chưa chốt.");
        var reason=form.Reason?.Trim()??"";
        Require(reason.Length is >=3 and <=500,"Nhập lý do điều chỉnh từ 3 đến 500 ký tự.");
        var changes=form.Changes??[];
        Require(changes.Length is >0 and <=10000&&changes.Select(c=>c.StudentId).Distinct().Count()==changes.Length,"Danh sách điều chỉnh trống, quá lớn hoặc trùng sinh viên.");
        Require(changes.All(c=>preview.Rows.Any(r=>r.StudentId==c.StudentId&&r.CanAdjust&&r.PreviousLecturerId==null)),
            "Chỉ điều chuyển sinh viên đủ điều kiện trong phương án này; không sửa phân công chính thức hoặc dòng bị chặn.");
        // Serialize adjustments with official confirmation and quota changes.
        // Re-read the token after taking the lock so a concurrent edit cannot
        // publish from an already-retired preview.
        await using var transaction=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        await LockAsync();preview=await GetPreviewAsync(token,actor);
        var snapshot=await ReadAsync(preview.Module,preview.RoundId);
        Require(snapshot.Fingerprint==preview.Fingerprint,"Dữ liệu hoặc định mức đã thay đổi. Tạo lại phương án trước khi điều chỉnh.",409);
        Require(snapshot.Status is "Open" or "InProgress" or "Defense","Đợt chưa ở trạng thái cho phép phân công.",409);
        var selected=preview.Rows.ToDictionary(r=>r.StudentId,r=>r.LecturerId>0?(int?)r.LecturerId:null);
        foreach(var change in changes)selected[change.StudentId]=change.LecturerId;
        foreach(var row in preview.Rows.Where(r=>r.CanAdjust)){
            var student=snapshot.Students.Single(s=>s.StudentId==row.StudentId);
            var enrollment=snapshot.Enrollments.Single(e=>e.StudentId==student.StudentId);
            var assessment=Assess(student,preview.Module,preview.RoundId,snapshot.Department);
            Require(enrollment.SupervisorLecturerId==null&&assessment.CanRegister,"Điều kiện học vụ hoặc phân công đã thay đổi: "+assessment.Reason,409);
            Require(selected[row.StudentId]==null||snapshot.Lecturers.Any(l=>l.Id==selected[row.StudentId]&&l.Limit.HasValue),
                "Chọn giảng viên hoạt động, cùng khoa và đã cấu hình định mức; hoặc chọn để lại chưa phân công.");
        }
        // Validate the whole proposal together, allowing swaps at full capacity.
        // Do not accept a partial move or silently drop overflowing rows.
        foreach(var teacher in snapshot.Lecturers){
            var count=preview.Rows.Count(r=>r.CanAdjust&&selected[r.StudentId]==teacher.Id);
            if(count>0)Require(teacher.Limit.HasValue&&teacher.Load+count<=teacher.Limit.Value,
                $"Phương án vượt định mức của {teacher.Code}: {teacher.Load+count}/{teacher.Limit}. Chuyển bớt sinh viên hoặc để lại chưa phân công; phương án cũ vẫn được giữ.");
        }
        var choices=preview.Rows.Select(row=>{
            if(!row.CanAdjust)return row;
            var teacher=snapshot.Lecturers.SingleOrDefault(l=>l.Id==selected[row.StudentId]);
            var manual=selected[row.StudentId]!=row.OriginalLecturerId;
            return row with{LecturerId=teacher?.Id??0,LecturerName=teacher?.Name??"Chưa chọn giảng viên",ManuallyAdjusted=manual,
                Error=teacher==null?"Admin để lại chưa phân công trong phương án; chọn giảng viên rồi kiểm tra lại nếu cần.":null,
                Explanation=manual?"Admin điều chỉnh phương án trước khi chốt. Lý do: "+reason:
                    row.ManuallyAdjusted?"Admin khôi phục giảng viên theo gợi ý GPA-01; đã kiểm lại điều kiện và định mức.":row.Explanation};
        }).ToArray();
        var next=Guid.NewGuid();var official=OfficialRows(snapshot);
        try{
            previews.Save(preview with{Token=next,Reason=reason,Rows=choices,AdjustmentCount=preview.AdjustmentCount+1,
                Balance=SupervisionBalancer.Summarize(snapshot.Lecturers,official,choices)});
            Require(previews.Read(next,actor)!=null,"Bộ nhớ xem trước đang đầy. Hãy tạo lại phương án sau.",409);
            // Keep the original deadline; this remains temporary Admin storage.
            previews.Remove(token);await transaction.CommitAsync();return next;
        }catch{
            previews.Remove(next);previews.Save(preview);throw;
        }
    }
}
