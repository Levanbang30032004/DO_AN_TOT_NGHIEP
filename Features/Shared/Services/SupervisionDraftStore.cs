using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;

namespace DoAnTotNghiep.Features.Shared.Services;

// Private local school evidence; never an official course enrollment or a public asset.
public sealed record SchoolSupervisionRow(int StudentId,int? LecturerId,string LecturerSourceName,string RegistrationStatus,string? Issue,string Source="School");
public sealed record SchoolSupervisionPlan(string SourceHash,DateTime PreparedUtc,SchoolSupervisionRow[] Rows,
    string CourseReference="",int DemoStudentLimit=0,string[]? Modules=null);
public sealed class SupervisionDraftStore(IWebHostEnvironment environment,IDataProtectionProvider protection,IConfiguration configuration)
{
    private readonly IDataProtector protector=protection.CreateProtector("DoAnTotNghiep.Supervision.SchoolPlan.v1");
    private string PathName=>Path.Combine(configuration["Supervision:DraftDirectory"]??Path.Combine(environment.ContentRootPath,"App_Data","Supervision"),"school-plan.dat");
    public SchoolSupervisionPlan? Read()
    {
        if(!File.Exists(PathName)) return null;
        return JsonSerializer.Deserialize<SchoolSupervisionPlan>(protector.Unprotect(File.ReadAllBytes(PathName)));
    }
    public void Save(SchoolSupervisionPlan plan)
    {
        if(plan.Rows.Length is 0 or >10000 || plan.Rows.Select(r=>r.StudentId).Distinct().Count()!=plan.Rows.Length)
            throw new InvalidDataException("School plan must contain unique students.");
        if(string.IsNullOrWhiteSpace(plan.CourseReference)||plan.Modules is not {Length:>0}||plan.Modules.Any(m=>m is not ("Internship" or "Thesis")))
            throw new InvalidDataException("An explicit course and module scope is required.");
        Directory.CreateDirectory(Path.GetDirectoryName(PathName)!);
        if(File.Exists(PathName)) throw new IOException("Existing school plan must be reconciled, never overwritten.");
        using var stream=new FileStream(PathName,FileMode.CreateNew,FileAccess.Write,FileShare.None);
        stream.Write(protector.Protect(JsonSerializer.SerializeToUtf8Bytes(plan)));
    }
}
