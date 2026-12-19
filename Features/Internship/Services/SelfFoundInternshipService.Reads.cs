using System.Text.Json;
using ClosedXML.Excel;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using static DoAnTotNghiep.Features.Internship.Services.InternshipSupport;

namespace DoAnTotNghiep.Features.Internship.Services;

public sealed partial class SelfFoundInternshipService
{
    private IQueryable<SelfFoundRequest> Filtered(InternshipActor actor, SelfFoundFilter filter)
    {
        var scope = Scoped(actor).AsNoTracking();
        if (filter.RoundId is int round) scope = scope.Where(r => r.RoundId == round);
        if (Search(filter.Search) is string search)
            scope = scope.Where(r => r.CompanyName.Contains(search) || r.Position.Contains(search) ||
                db.Students.Any(s => s.StudentId == r.StudentId && (s.StudentCode.Contains(search) || s.StudentNavigation.FullName.Contains(search))));
        if (filter.DepartmentId is int department)
            scope = scope.Where(r => db.Students.Any(s => s.StudentId == r.StudentId && s.Class.Major.DepartmentId == department));
        if (filter.MajorId is int major)
            scope = scope.Where(r => db.Students.Any(s => s.StudentId == r.StudentId && s.Class.MajorId == major));
        if (filter.ClassId is int cls)
            scope = scope.Where(r => db.Students.Any(s => s.StudentId == r.StudentId && s.ClassId == cls));
        return scope;
    }

    private IQueryable<SelfFoundRow> Rows(IQueryable<SelfFoundRequest> query) =>
        from r in query
        join e in db.CourseEnrollments.AsNoTracking()
            on new { r.StudentId, Round = (int?)r.RoundId } equals new { e.StudentId, Round = e.InternshipRoundId }
        orderby r.Id descending
        select new SelfFoundRow(r.Id, new SelfFoundStudent(e.StudentId, r.RoundId, e.Student.StudentCode,
            e.Student.StudentNavigation.FullName, e.Student.Class.ClassName, e.Student.Class.Major.MajorName,
            e.Student.Class.Major.Department.DepartmentName, e.Scope.InternshipRound!.RoundName,
            e.SupervisorLecturer == null ? null : e.SupervisorLecturer.LecturerNavigation.FullName,
            e.Scope.InternshipRound.InternshipStart, e.Scope.InternshipRound.InternshipEnd),
            r.CompanyName, r.Position, r.Status, r.SubmittedAt, r.PlacementId);

    public async Task<SelfFoundPage> ListAsync(InternshipActor actor, SelfFoundFilter filter, int page)
    {
        await Authorize(actor, AppRoles.Admin, AppRoles.Student, AppRoles.Lecturer);
        var baseQuery = Filtered(actor, filter);
        var counts = await baseQuery.GroupBy(r => r.Status).Select(g => new { Status = g.Key, Total = g.Count() })
            .ToDictionaryAsync(r => r.Status, r => r.Total);
        var selected = filter.Status != null && SelfFoundText.States.ContainsKey(filter.Status)
            ? baseQuery.Where(r => r.Status == filter.Status) : baseQuery;
        var matched = await selected.CountAsync();
        page = Page(page, matched);
        var visible = await Rows(selected).Skip((page - 1) * 20).Take(20).ToArrayAsync();
        var rounds = db.InternshipRounds.AsNoTracking();
        if (actor.Role != AppRoles.Admin)
            rounds = rounds.Where(r => Scoped(actor).Any(q => q.RoundId == r.InternshipRoundId));
        return new(visible, filter, page, counts.Values.Sum(), matched, counts,
            await rounds.OrderByDescending(r => r.InternshipRoundId).Select(r => new InternshipChoice(r.InternshipRoundId, r.RoundName)).ToArrayAsync(),
            actor.Role == AppRoles.Admin ? await db.Departments.OrderBy(d => d.DepartmentName).Select(d => new InternshipChoice(d.DepartmentId, d.DepartmentName)).ToArrayAsync() : [],
            actor.Role == AppRoles.Admin ? await db.Majors.OrderBy(m => m.MajorName).Select(m => new InternshipChoice(m.MajorId, m.MajorName)).ToArrayAsync() : [],
            actor.Role == AppRoles.Admin ? await db.Classes.OrderBy(c => c.ClassName).Select(c => new InternshipChoice(c.ClassId, c.ClassName)).ToArrayAsync() : []);
    }

    public async Task<byte[]> ExportAsync(InternshipActor actor, SelfFoundFilter filter)
    {
        await Authorize(actor, AppRoles.Admin);
        var query = Filtered(actor, filter);
        if (filter.Status != null && SelfFoundText.States.ContainsKey(filter.Status)) query = query.Where(r => r.Status == filter.Status);
        var rows = await Rows(query).ToArrayAsync();
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Tự tìm thực tập");
        string[] headers = ["STT", "Mã sinh viên", "Họ tên", "Lớp", "Ngành", "Khoa", "Đợt", "Doanh nghiệp", "Vị trí", "Giảng viên", "Ngày gửi (VN)", "Trạng thái"];
        for (var col = 0; col < headers.Length; col++) sheet.Cell(1, col + 1).Value = headers[col];
        sheet.Row(1).Style.Font.Bold = true;
        sheet.SheetView.FreezeRows(1);
        for (var i = 0; i < rows.Length; i++)
        {
            var row = rows[i];
            sheet.Cell(i + 2, 1).Value = i + 1;
            string?[] values = [row.Student.Code, row.Student.Name, row.Student.ClassName, row.Student.Major, row.Student.Department,
                row.Student.Round, row.Company, row.Position, row.Student.Lecturer,
                row.SubmittedAt is DateTime time ? Local(time).ToString("dd/MM/yyyy HH:mm") : null, SelfFoundText.Label(row.Status)];
            for (var col = 0; col < values.Length; col++) sheet.Cell(i + 2, col + 2).Value = values[col] ?? "";
        }
        sheet.Columns(2, headers.Length).Width = 22;
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public async Task<SelfFoundRequest> RevisionAsync(InternshipActor actor, int id, int eventId)
    {
        await Authorize(actor, AppRoles.Admin, AppRoles.Student, AppRoles.Lecturer);
        await Find(id, actor);
        var source = await db.SelfFoundInternshipEvents.AsNoTracking().Where(e => e.RequestId == id && e.Id == eventId)
            .Where(e => e.Kind == "Saved" || e.Kind == "PendingApproval" || e.Kind == "Approved" || e.Kind == "NeedRevision" || e.Kind == "Rejected")
            .Select(e => e.Snapshot).SingleOrDefaultAsync();
        Require(source != null, "Không tìm thấy phiên bản.", 404);
        return JsonSerializer.Deserialize<SelfFoundRequest>(source!) ?? throw new InternshipRuleException("Không đọc được phiên bản.", 409);
    }

    public async Task<(Stream Stream, string Name)> DownloadAsync(InternshipActor actor, int id, string document, int? eventId)
    {
        await Authorize(actor, AppRoles.Admin, AppRoles.Student, AppRoles.Lecturer);
        var request = await Find(id, actor);
        string? key;
        if (document == "assessment")
        {
            Require(actor.Role != AppRoles.Lecturer, "Không tìm thấy minh chứng.", 404);
            key = await db.SelfFoundInternshipEvents.AsNoTracking()
                .Where(e => e.RequestId == id && e.Id == eventId && e.Kind == "AssessmentSubmitted").Select(e => e.EvidenceKey).SingleOrDefaultAsync();
        }
        else
        {
            if (eventId is int revision) request = await RevisionAsync(actor, id, revision);
            key = document switch { "acceptance" => request.AcceptanceKey, "plan" => request.PlanKey, "extra" => request.ExtraKey, _ => null };
        }
        Require(key != null, "Không tìm thấy minh chứng.", 404);
        var stream = files.Open(key!) ?? throw new InternshipRuleException("Không tìm thấy minh chứng.", 404);
        return (stream, document + Path.GetExtension(key));
    }
}
