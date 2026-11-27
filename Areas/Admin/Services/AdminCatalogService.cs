using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using Microsoft.EntityFrameworkCore;
using static DoAnTotNghiep.Features.Shared.Services.ManagementSupport;

namespace DoAnTotNghiep.Areas.Admin.Services;

public sealed class AdminCatalogService(DoAnDbContext db)
{
    public static readonly IReadOnlyDictionary<string, string> Kinds = new Dictionary<string, string> {
        ["Departments"] = "Khoa", ["Majors"] = "Ngành", ["Classes"] = "Lớp", ["Terms"] = "Học kỳ" };
    private IQueryable<CatalogRow> Rows(string kind) => kind switch {
        "Departments" => db.Departments.Select(d => new CatalogRow { Id = d.DepartmentId, Code = d.DepartmentCode, Name = d.DepartmentName, Detail = d.Description ?? "" }),
        "Majors" => db.Majors.Select(m => new CatalogRow { Id = m.MajorId, Code = m.MajorCode, Name = m.MajorName, Detail = m.Department.DepartmentName }),
        "Classes" => db.Classes.Select(c => new CatalogRow { Id = c.ClassId, Code = c.ClassName, Name = c.ClassName, Detail = c.Major.MajorName + " · " + (c.CohortYear ?? "") }),
        "Terms" => db.AcademicTerms.Select(t => new CatalogRow { Id = t.TermId, Code = t.AcademicYear + " / " + t.Semester, Name = t.TermName, Detail = t.IsCurrent ? "Hiện hành" : "" }),
        _ => throw new ArgumentException("Danh mục không hợp lệ.") };
    public async Task<CatalogListModel> ListAsync(string kind, string? search, int page)
    {
        var q = Rows(kind); search = Clean(search); if (search is not null) q = q.Where(r => r.Name.Contains(search) || r.Code.Contains(search));
        var total = await q.CountAsync(); page = Math.Clamp(page, 1, Math.Max(1, (total + 19) / 20));
        return new(kind, Kinds[kind], await q.OrderByDescending(r => r.Id).Skip((page - 1) * 20).Take(20).ToListAsync(), search, page, total);
    }
    private static string Stamp(object e) => Version(e switch {
        Department d => new object?[] { d.DepartmentId, d.DepartmentCode, d.DepartmentName, d.Description },
        Major m => new object?[] { m.MajorId, m.MajorCode, m.MajorName, m.DepartmentId },
        Class c => new object?[] { c.ClassId, c.ClassName, c.MajorId, c.CohortYear },
        AcademicTerm t => new object?[] { t.TermId, t.AcademicYear, t.Semester, t.TermName, t.StartDate, t.EndDate, t.IsCurrent },
        _ => throw new ArgumentException("Danh mục không hợp lệ.") });
    private async Task<object?> FindAsync(string kind, int id) => kind switch {
        "Departments" => await db.Departments.FindAsync(id), "Majors" => await db.Majors.FindAsync(id),
        "Classes" => await db.Classes.FindAsync(id), "Terms" => await db.AcademicTerms.FindAsync(id), _ => null };
    public async Task PopulateAsync(CatalogForm m, string kind, int id)
    {
        m.Kind = kind; m.Id = id; m.Title = Kinds[kind];
        if (kind == "Majors") m.Parents = await db.Departments.AsNoTracking().OrderBy(d => d.DepartmentName).Select(d => new ManagementOption(d.DepartmentId, d.DepartmentName)).ToListAsync();
        if (kind == "Classes") m.Parents = await db.Majors.AsNoTracking().OrderBy(d => d.MajorName).Select(d => new ManagementOption(d.MajorId, d.MajorName + " — " + d.Department.DepartmentName)).ToListAsync();
    }
    public async Task<CatalogForm?> EditAsync(string kind, int id)
    {
        var e = await FindAsync(kind, id); if (e is null) return null;
        var m = e switch {
            Department d => new CatalogForm { Name = d.DepartmentName, Code = d.DepartmentCode, Description = d.Description },
            Major a => new CatalogForm { Name = a.MajorName, Code = a.MajorCode, ParentId = a.DepartmentId },
            Class c => new CatalogForm { Name = c.ClassName, ParentId = c.MajorId, CohortYear = c.CohortYear },
            AcademicTerm t => new CatalogForm { Name = t.TermName, AcademicYear = t.AcademicYear, Semester = t.Semester, StartDate = t.StartDate, EndDate = t.EndDate, IsCurrent = t.IsCurrent },
            _ => throw new ArgumentException() };
        m.Version = Stamp(e); await PopulateAsync(m, kind, id); return m;
    }
    public async Task<ManagementResult> SaveAsync(string kind, int id, CatalogForm m, int actor)
    {
        await using var tx = await db.Database.BeginTransactionAsync(); await LockAsync(db);
        if (!await IsAdminAsync(db, actor)) return new(false, "Quyền quản trị không hợp lệ.");
        var e = id == 0 ? null : await FindAsync(kind, id);
        if (id != 0 && (e is null || m.Version != Stamp(e))) return new(false, "Danh mục đã thay đổi hoặc không còn tồn tại. Hãy tải lại trang.");
        if (kind is "Departments" or "Majors" && string.IsNullOrWhiteSpace(m.Code)) return new(false, "Nhập mã danh mục.");
        if (kind == "Majors" && !await db.Departments.AnyAsync(d => d.DepartmentId == m.ParentId)) return new(false, "Chọn khoa hợp lệ.");
        if (kind == "Classes" && (!await db.Majors.AnyAsync(d => d.MajorId == m.ParentId) || m.Name.Length > 50)) return new(false, "Chọn ngành hợp lệ; tên lớp tối đa 50 ký tự.");
        if (e is Major major && major.DepartmentId != m.ParentId && await db.Classes.AnyAsync(c => c.MajorId == id)) return new(false, "Ngành đã có lớp, không thể chuyển khoa. Hãy đối chiếu các liên kết trước.");
        if (e is Class oldClass && oldClass.MajorId != m.ParentId && await db.Students.AnyAsync(s => s.ClassId == id)) return new(false, "Lớp đã có sinh viên, không thể chuyển ngành.");
        if (kind == "Terms")
        {
            if (string.IsNullOrWhiteSpace(m.AcademicYear) || m.Semester is < 1 or > 3 || m.StartDate is null || m.EndDate is null || m.EndDate < m.StartDate || m.Name.Length > 100)
                return new(false, "Học kỳ cần năm học, kỳ 1–3, tên tối đa 100 ký tự và ngày kết thúc không trước ngày bắt đầu.");
            if (await db.AcademicTerms.AnyAsync(t => t.TermId != id && t.AcademicYear == m.AcademicYear.Trim() && t.Semester == m.Semester)) return new(false, "Năm học và học kỳ đã tồn tại.");
            // Chuyển cờ trong cùng transaction, tránh vi phạm unique index một học kỳ hiện hành.
            if (m.IsCurrent) await db.AcademicTerms.Where(t => t.IsCurrent && t.TermId != id).ExecuteUpdateAsync(s => s.SetProperty(t => t.IsCurrent, false));
        }
        e ??= kind switch { "Departments" => new Department(), "Majors" => new Major(), "Classes" => new Class(), "Terms" => new AcademicTerm(), _ => throw new ArgumentException() };
        switch (e)
        {
            case Department d: d.DepartmentCode = m.Code!.Trim(); d.DepartmentName = m.Name.Trim(); d.Description = Clean(m.Description); break;
            case Major a: a.MajorCode = m.Code!.Trim(); a.MajorName = m.Name.Trim(); a.DepartmentId = m.ParentId!.Value; break;
            case Class c: c.ClassName = m.Name.Trim(); c.MajorId = m.ParentId!.Value; c.CohortYear = Clean(m.CohortYear); break;
            case AcademicTerm t: t.TermName = m.Name.Trim(); t.AcademicYear = m.AcademicYear!.Trim(); t.Semester = m.Semester;
                t.StartDate = m.StartDate!.Value; t.EndDate = m.EndDate!.Value; t.IsCurrent = m.IsCurrent; break;
        }
        if (id == 0) db.Add(e); await db.SaveChangesAsync();
        var savedId = e switch { Department d => d.DepartmentId, Major a => a.MajorId, Class c => c.ClassId, AcademicTerm t => t.TermId, _ => 0 };
        Log(db, actor, id == 0 ? "Catalog.Create" : "Catalog.Update", kind, savedId); await db.SaveChangesAsync(); await tx.CommitAsync(); return new(true, Id: savedId);
    }
    public async Task<ManagementResult> RemoveAsync(string kind, int id, string version, int actor)
    {
        await using var tx = await db.Database.BeginTransactionAsync(); await LockAsync(db);
        if (!await IsAdminAsync(db, actor)) return new(false, "Quyền quản trị không hợp lệ.");
        var e = await FindAsync(kind, id); if (e is null || Stamp(e) != version) return new(false, "Danh mục đã thay đổi. Hãy tải lại trang trước khi xóa.");
        db.Remove(e); await db.SaveChangesAsync(); // FK của SQL Server chặn xóa dữ liệu đã được tham chiếu.
        Log(db, actor, "Catalog.Delete", kind, id); await db.SaveChangesAsync(); await tx.CommitAsync(); return new(true);
    }
}
