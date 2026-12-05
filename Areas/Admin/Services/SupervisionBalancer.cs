using System.Text.RegularExpressions;
using DoAnTotNghiep.Areas.Admin.ViewModels;

namespace DoAnTotNghiep.Areas.Admin.Services;

// Pure allocation policy: no database writes and no random tie breaking.
public static class SupervisionBalancer
{
    public const string Policy = "GPA-01";
    public sealed record Student(int Id,string Code,decimal? Gpa,string? Skills,int? ExistingLecturerId=null,string? BlockedReason=null);
    public sealed record Decision(int StudentId,int? LecturerId,string Explanation,string? Error);
    public static bool ValidGpa(decimal? gpa)=>gpa is >=2m and <=4m;
    public static int Expertise(string? skills,string? specialization)
    {
        if(string.IsNullOrWhiteSpace(skills)||string.IsNullOrWhiteSpace(specialization))return 0;
        var tokens=Regex.Split(skills.ToUpperInvariant(),@"[^\p{L}\p{N}+#.]+").Where(t=>t.Length>=2).ToHashSet(StringComparer.Ordinal);
        return Regex.Split(specialization.ToUpperInvariant(),@"[^\p{L}\p{N}+#.]+").Where(t=>t.Length>=2).Distinct(StringComparer.Ordinal).Count(tokens.Contains);
    }
    public static IReadOnlyList<Decision> Allocate(IReadOnlyList<SupervisorRow> lecturers,IReadOnlyList<Student> students)
    {
        if(lecturers.Select(l=>l.Id).Distinct().Count()!=lecturers.Count||students.Select(s=>s.Id).Distinct().Count()!=students.Count)
            throw new ArgumentException("Danh sách phân công phải có mã duy nhất.");
        var teachers=lecturers.OrderBy(l=>l.Code,StringComparer.Ordinal).ThenBy(l=>l.Id).ToArray();
        var loads=teachers.ToDictionary(l=>l.Id,l=>l.Load);
        var official=students.Where(s=>s.ExistingLecturerId.HasValue).ToArray();
        // The caller supplies the complete official roster so existing GPA is
        // part of the objective. Missing GPA contributes to load, never to zero GPA.
        var sums=teachers.ToDictionary(l=>l.Id,l=>official.Where(s=>s.ExistingLecturerId==l.Id&&ValidGpa(s.Gpa)).Sum(s=>s.Gpa!.Value));
        var counts=teachers.ToDictionary(l=>l.Id,l=>official.Count(s=>s.ExistingLecturerId==l.Id&&ValidGpa(s.Gpa)));
        var valid=students.Where(s=>ValidGpa(s.Gpa)&&(s.ExistingLecturerId.HasValue||s.BlockedReason==null)).ToArray();
        var target=valid.Length==0?0m:valid.Average(s=>s.Gpa!.Value);
        var result=new List<Decision>();
        foreach(var student in students.OrderByDescending(s=>s.Gpa).ThenBy(s=>s.Code,StringComparer.Ordinal).ThenBy(s=>s.Id))
        {
            if(student.ExistingLecturerId.HasValue){result.Add(new(student.Id,student.ExistingLecturerId,"Giữ nguyên phân công chính thức; không chạy phân công lại.",null));continue;}
            var error=student.BlockedReason??(!ValidGpa(student.Gpa)?"GPA phải có giá trị từ 2.0 đến 4.0; bổ sung hồ sơ học vụ trước khi phân công.":null);
            if(error!=null){result.Add(new(student.Id,null,"Không đưa vào lượt phân công.",error));continue;}
            var available=teachers.Where(l=>l.Limit.HasValue&&loads[l.Id]<l.Limit.Value).ToArray();
            if(available.Length==0){result.Add(new(student.Id,null,"Giữ sinh viên chưa phân công.","Chưa cấu hình hoặc đã hết định mức; kiểm tra số chỗ còn lại của giảng viên."));continue;}
            var min=available.Min(l=>loads[l.Id]);
            // First water-fill the remaining capacity. Then respect expertise
            // within that load tier and minimize the change in GPA dispersion.
            decimal Dispersion(int id,decimal addition,int n)=>n==0?0m:(sums[id]+addition-target*n)*(sums[id]+addition-target*n)/n;
            var chosen=available.Where(l=>loads[l.Id]==min)
                .OrderByDescending(l=>Expertise(student.Skills,l.Specialization))
                .ThenBy(l=>Dispersion(l.Id,student.Gpa!.Value,counts[l.Id]+1)-Dispersion(l.Id,0m,counts[l.Id]))
                .ThenBy(l=>l.Code,StringComparer.Ordinal).ThenBy(l=>l.Id).First();
            var match=Expertise(student.Skills,chosen.Specialization);
            var reason=$"{Policy}: GPA giảm dần; tải thấp nhất còn chỗ {loads[chosen.Id]}/{chosen.Limit}; "+
                (match>0?$"khớp {match} từ khóa chuyên môn; ":"chưa có từ khóa chuyên môn trùng; ")+
                "cân bằng GPA với phân công đã có; khi bằng nhau chọn theo mã giảng viên.";
            result.Add(new(student.Id,chosen.Id,reason,null));
            loads[chosen.Id]++;sums[chosen.Id]+=student.Gpa!.Value;counts[chosen.Id]++;
        }
        return result;
    }

    public static IReadOnlyList<SupervisorBalance> Summarize(IReadOnlyList<SupervisorRow> lecturers,IReadOnlyList<SupervisionStudent> official,IReadOnlyList<SupervisionChoice>? choices=null)
    {
        var changes=(choices??[]).Where(c=>c.Error==null).ToDictionary(c=>c.StudentId);
        return lecturers.Select(l=>{
            var members=official.Where(s=>s.Status=="Official"&&s.LecturerId==l.Id&&!changes.ContainsKey(s.Id))
                .Select(s=>new BalanceStudent(s.Id,s.Code,s.Name,s.ClassName,s.Gpa,false,(string?)null))
                .Concat(changes.Values.Where(c=>c.LecturerId==l.Id).Select(c=>new BalanceStudent(c.StudentId,c.StudentCode,c.StudentName,c.ClassName,c.Gpa,true,c.Explanation)))
                .OrderByDescending(s=>s.Gpa).ThenBy(s=>s.Code,StringComparer.Ordinal).ToArray();
            var gpas=members.Where(s=>ValidGpa(s.Gpa)).Select(s=>s.Gpa!.Value).ToArray();
            return new SupervisorBalance(l,members,gpas.Length==0?null:gpas.Average(),gpas.Length==0?null:gpas.Min(),gpas.Length==0?null:gpas.Max(),
                gpas.Count(g=>g<2.5m),gpas.Count(g=>g>=2.5m&&g<3m),gpas.Count(g=>g>=3m&&g<3.5m),gpas.Count(g=>g>=3.5m),members.Length-gpas.Length);
        }).ToArray();
    }
}
