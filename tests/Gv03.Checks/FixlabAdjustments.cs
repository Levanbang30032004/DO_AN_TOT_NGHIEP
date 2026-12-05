using System.Text.Json;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Internship.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;

namespace Gv03Checks;
internal static partial class Entry
{
    private static async Task<int> FixlabAdjustments(TestApp app,int round,int admin,int otherAdmin,int[] teachers,int fixedStudent)
    {
        var passed=0;void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);passed++;Console.WriteLine("PASS FIXLAB03 adjustment "+label);}
        async Task<T> Use<T>(Func<SupervisionService,Task<T>> action){using var scope=app.Services.CreateScope();return await action(scope.ServiceProvider.GetRequiredService<SupervisionService>());}
        Task<SupervisionPreview> Read(Guid token)=>Use(s=>s.GetPreviewAsync(token,admin));
        async Task<SupervisionPreview> Preview(){var token=await Use(s=>s.PreviewAsync(new(){Module="Internship",RoundId=round,Mode="Auto",Reason="Synthetic adjustment verification",Reference="FIXLAB-03 scoped test"},admin));return await Read(token);}
        Task<Guid> Adjust(Guid token,SupervisionOverride[] changes,int? actor=null,string reason="Synthetic reasoned preview adjustment")=>Use(s=>s.AdjustAsync(token,new(){Reason=reason,Changes=changes},actor??admin));
        async Task Reject(Func<Task> action,int status,string label){try{await action();throw new InvalidOperationException(label);}catch(InternshipRuleException e)when(e.Status==status){Check(true,label);}}
        var first=await Preview();var mutable=first.Rows.Where(r=>r.CanAdjust).ToArray();
        if(mutable.Length==0){Check(first.Preserved==12,"completed scoped fixture retained; no reset for repeat run");return passed;}
        var connection=await app.ReadAsync(db=>Task.FromResult(db.Database.GetDbConnection().ConnectionString));
        var before=await CaptureExistingAsync(connection);
        var student=mutable[0];var target=teachers.Single(id=>id!=student.LecturerId);
        await Reject(()=>Adjust(first.Token,[new(student.StudentId,target)],otherAdmin),404,"another Admin cannot adjust owner's preview");
        await Reject(()=>Adjust(first.Token,[new(student.StudentId,target)],teachers[0]),403,"Lecturer cannot adjust Admin preview");
        await Reject(()=>Adjust(first.Token,[new(fixedStudent,target)]),422,"official assignments cannot enter preview overrides");
        var blocked=first.Rows.First(r=>!r.CanAdjust);
        await Reject(()=>Adjust(first.Token,[new(blocked.StudentId,target)]),422,"missing GPA cannot be forced through adjustment");
        await Reject(()=>Adjust(first.Token,[new(student.StudentId,target),new(student.StudentId,target)]),422,"duplicate override rows rejected");
        await Reject(()=>Adjust(first.Token,[new(student.StudentId,-1)]),422,"unknown Lecturer rejected");
        var noQuota=first.Balance.First(b=>b.Lecturer.Limit==null).Lecturer.Id;
        await Reject(()=>Adjust(first.Token,[new(student.StudentId,noQuota)]),422,"Lecturer without a configured quota rejected");
        await Reject(()=>Adjust(first.Token,[new(student.StudentId,target)],reason:"  "),422,"blank adjustment reason rejected");
        await Reject(()=>Adjust(first.Token,mutable.Select(r=>new SupervisionOverride(r.StudentId,teachers[0])).ToArray()),422,"over-capacity proposal rejected as a whole");
        Check(JsonSerializer.Serialize((await Read(first.Token)).Rows)==JsonSerializer.Serialize(first.Rows),"failed adjustment preserves original preview");
        var leaving=await Read(await Adjust(first.Token,[new(student.StudentId,null)]));
        Check(leaving.Rows.Single(r=>r.StudentId==student.StudentId) is {CanAdjust:true,LecturerId:0,Error:not null},"Admin may leave a student unassigned and edit that choice later");
        await Reject(()=>Read(first.Token),404,"successful adjustment retires old token");
        Check(leaving.Expires==first.Expires&&leaving.Preserved==first.Preserved,"adjustment neither extends expiry nor touches preserved assignments");
        var restored=await Read(await Adjust(leaving.Token,[new(student.StudentId,student.LecturerId)]));
        Check(!restored.Rows.Single(r=>r.StudentId==student.StudentId).ManuallyAdjusted,"restoring original suggestion restores Auto provenance");
        var moved=await Read(await Adjust(restored.Token,[new(student.StudentId,target)]));
        Check(moved.Rows.Single(r=>r.StudentId==student.StudentId) is {ManuallyAdjusted:true,Error:null}&&moved.AdjustmentCount==3,"valid transfer records manual provenance and revision count");
        Check(moved.Balance.Sum(b=>b.Proposed)==11&&moved.Balance.All(b=>b.Remaining==null||b.Remaining>=0),"adjusted GPA/load summaries recomputed without overrun");
        await VerifyExistingAsync(connection,before);Check(true,"adjustment chain performs no business database writes");
        var racing=await Preview();
        async Task<Guid?> Compete(){try{return await Adjust(racing.Token,[new(student.StudentId,target)]);}catch(InternshipRuleException e)when(e.Status==404){return null;}}
        var winners=await Task.WhenAll(Compete(),Compete());
        Check(winners.Count(t=>t.HasValue)==1,"concurrent edits serialize and only one can retire the original token");
        async Task Quota(int teacher,int limit){var page=await Use(s=>s.ListAsync("Internship",round,null,null,null,1,admin));var lecturer=page.Lecturers.Single(l=>l.Id==teacher);await Use(s=>s.SaveQuotaAsync(new(){Module="Internship",RoundId=round,LecturerId=teacher,StudentLimit=limit,Version=lecturer.Version},admin));}
        try{
            foreach(var teacher in teachers)await Quota(teacher,6);
            var full=await Preview();Check(full.Balance.Where(b=>b.Lecturer.Limit.HasValue).All(b=>b.Remaining==0),"full-capacity swap fixture uses no free seats");
            var a=full.Rows.First(r=>r.CanAdjust&&r.LecturerId==teachers[0]);var b=full.Rows.First(r=>r.CanAdjust&&r.LecturerId==teachers[1]);
            var swapped=await Read(await Adjust(full.Token,[new(a.StudentId,teachers[1]),new(b.StudentId,teachers[0])]));
            Check(swapped.Balance.Where(s=>s.Lecturer.Limit.HasValue).All(s=>s.Count==6)&&swapped.Rows.Count(r=>r.ManuallyAdjusted)==2,"simultaneous swap at full capacity accepted atomically");
        }finally{foreach(var teacher in teachers)await Quota(teacher,8);}
        await Reject(()=>Adjust(moved.Token,[new(student.StudentId,target)]),409,"changed-then-restored quota invalidates adjustment source");
        var expiring=await Preview();app.Clock.Advance(TimeSpan.FromMinutes(16));
        try{await Reject(()=>Adjust(expiring.Token,[new(student.StudentId,target)]),404,"expired preview cannot be revived by editing");}finally{app.Clock.Advance(TimeSpan.FromMinutes(-16));}
        return passed;
    }
}
