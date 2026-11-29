using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Account.Services;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static DoAnTotNghiep.Features.Shared.Services.ManagementSupport;

namespace DoAnTotNghiep.Areas.Admin.Services;

public sealed class AdminAccountService(DoAnDbContext db, IPasswordHasher<User> hasher)
{
    private IQueryable<User> Accounts() => db.Users.Include(u => u.UserRoles).ThenInclude(r => r.Role)
        .Include(u => u.Student).Include(u => u.Lecturer).Include(u => u.CompanyCompanyNavigation);
    private static string Stamp(User u) => Version(new { u.UserId, u.FullName, u.Email, u.PhoneNumber, u.IsActive, u.PasswordHash,
        Roles = u.UserRoles.Select(r => r.Role.RoleCode).Order().ToArray(),
        Student = u.Student is { } s ? new { s.StudentCode, s.ClassId, s.Gpa, s.AccumulatedCredits, s.Skills } : null,
        Lecturer = u.Lecturer is { } l ? new { l.LecturerCode, l.DepartmentId, l.AcademicDegree, l.Specialization, l.MaxInternshipQuota, l.MaxThesisQuota } : null,
        Company = u.CompanyCompanyNavigation is { } c ? new { c.CompanyName, c.TaxCode, c.Address, c.Industry, c.ContactPerson, c.VerificationStatus, c.VerifiedByUserId } : null });

    public async Task<AccountListModel> ListAsync(string? search, int page)
    {
        search = Clean(search); var query = db.Users.AsNoTracking();
        if (search is not null) query = query.Where(u => u.FullName.Contains(search) || u.Email.Contains(search) ||
            (u.Student != null && u.Student.StudentCode.Contains(search)) || (u.Lecturer != null && u.Lecturer.LecturerCode.Contains(search)));
        var count = await query.CountAsync(); page = Math.Clamp(page, 1, Math.Max(1, (count + 19) / 20));
        var users = await query.Include(u => u.UserRoles).ThenInclude(r => r.Role).OrderByDescending(u => u.UserId).Skip((page - 1) * 20).Take(20).ToListAsync();
        return new(users.Select(u => new AccountListRow(u.UserId, u.FullName, u.Email, u.IsActive, AccountService.Roles(u))).ToArray(), search, page, count);
    }
    public async Task PopulateAsync(CreateLecturerForm m) => m.Departments = await DepartmentsAsync();
    private async Task<IReadOnlyList<ManagementOption>> DepartmentsAsync() => await db.Departments.AsNoTracking().OrderBy(d => d.DepartmentName).Select(d => new ManagementOption(d.DepartmentId, d.DepartmentName)).ToListAsync();
    private async Task<bool> UnapprovedAsync(int id)
    {
        var key = id.ToString();
        // Student/Lecturer do Admin chủ động cấp, không có bước chờ duyệt đăng ký.
        if (!await db.AuditLogs.AnyAsync(l => l.EntityName == "AccountRegistration" && l.EntityId == key &&
            l.ActionType == "Registration.Submitted" && l.DetailDescription == AppRoles.Employer)) return false;
        var decision = await db.AuditLogs.Where(l => l.EntityName == "AccountRegistration" && l.EntityId == key &&
            (l.ActionType == "Registration.Approved" || l.ActionType == "Registration.Rejected")).OrderByDescending(l => l.LogId).Select(l => l.ActionType).FirstOrDefaultAsync();
        return decision != "Registration.Approved";
    }
    public async Task<AccountEditForm?> EditAsync(int id)
    {
        var u = await Accounts().AsNoTracking().SingleOrDefaultAsync(u => u.UserId == id); if (u is null) return null;
        var s = u.Student; var l = u.Lecturer; var c = u.CompanyCompanyNavigation;
        var m = new AccountEditForm { Id = id, FullName = u.FullName, Email = u.Email, PhoneNumber = u.PhoneNumber, Version = Stamp(u), Roles = AccountService.Roles(u),
            StudentCode = s?.StudentCode, ClassId = s?.ClassId, Gpa = s?.Gpa, AccumulatedCredits = s?.AccumulatedCredits ?? 0, Skills = s?.Skills,
            LecturerCode = l?.LecturerCode, DepartmentId = l?.DepartmentId, AcademicDegree = l?.AcademicDegree, Specialization = l?.Specialization,
            MaxInternshipQuota = l?.MaxInternshipQuota ?? 15, MaxThesisQuota = l?.MaxThesisQuota ?? 8,
            CompanyName = c?.CompanyName, TaxCode = c?.TaxCode, Address = c?.Address, Industry = c?.Industry, ContactPerson = c?.ContactPerson };
        await PopulateAsync(m, u); return m;
    }
    public async Task<bool> PopulateAsync(AccountEditForm m, int id)
    {
        // POST chỉ cần trạng thái/hồ sơ nào đã tồn tại để dựng lại form; không tải
        // lại toàn bộ đồ thị Users + Roles + ba hồ sơ trước transaction cập nhật.
        var row = await db.Users.AsNoTracking().Where(u => u.UserId == id).Select(u => new {
            u.UserId, u.IsActive, HasStudent = u.Student != null, HasLecturer = u.Lecturer != null,
            HasEmployer = u.CompanyCompanyNavigation != null }).SingleOrDefaultAsync();
        if (row is null) return false;
        m.Id = row.UserId; m.Active = row.IsActive; m.HasStudent = row.HasStudent;
        m.HasLecturer = row.HasLecturer; m.HasEmployer = row.HasEmployer;
        await PopulateChoicesAsync(m); return true;
    }
    private async Task PopulateAsync(AccountEditForm m, User u)
    {
        m.Id = u.UserId; m.Active = u.IsActive; m.HasStudent = u.Student is not null; m.HasLecturer = u.Lecturer is not null;
        m.HasEmployer = u.CompanyCompanyNavigation is not null;
        await PopulateChoicesAsync(m);
    }
    private async Task PopulateChoicesAsync(AccountEditForm m)
    {
        m.RegistrationUnapproved = await UnapprovedAsync(m.Id);
        m.Departments = await DepartmentsAsync();
        m.Classes = await db.Classes.AsNoTracking().OrderBy(c => c.ClassName).Select(c => new ManagementOption(c.ClassId, c.ClassName + " — " + c.Major.MajorName)).ToListAsync();
    }
    public async Task<ManagementResult> CreateAsync(CreateLecturerForm m, int actor)
    {
        await using var tx = await db.Database.BeginTransactionAsync(); await LockAsync(db);
        if (!await IsAdminAsync(db, actor)) return new(false, "Tài khoản quản trị không còn hợp lệ.");
        if (!await db.Departments.AnyAsync(d => d.DepartmentId == m.DepartmentId)) return new(false, "Khoa không tồn tại.");
        if (await db.Users.AnyAsync(u => u.Email == m.Email.Trim()) || await db.Lecturers.AnyAsync(l => l.LecturerCode == m.LecturerCode.Trim()))
            return new(false, "Email hoặc mã giảng viên đã tồn tại.");
        var role = await db.Roles.SingleOrDefaultAsync(r => r.RoleCode == AppRoles.Lecturer); if (role is null) return new(false, "Chưa cấu hình role Lecturer.");
        var u = new User { FullName = m.FullName.Trim(), Email = m.Email.Trim(), PhoneNumber = Clean(m.PhoneNumber), IsActive = true, CreatedAt = DateTime.UtcNow };
        u.PasswordHash = hasher.HashPassword(u, m.Password); u.UserRoles.Add(new UserRole { RoleId = role.RoleId, AssignedAt = DateTime.UtcNow });
        u.Lecturer = new Lecturer { LecturerCode = m.LecturerCode.Trim(), DepartmentId = m.DepartmentId, AcademicDegree = Clean(m.AcademicDegree),
            Specialization = Clean(m.Specialization), MaxInternshipQuota = m.MaxInternshipQuota, MaxThesisQuota = m.MaxThesisQuota };
        db.Users.Add(u); await db.SaveChangesAsync(); Log(db, actor, "Account.CreateLecturer", "Users", u.UserId, AppRoles.Lecturer);
        await db.SaveChangesAsync(); await tx.CommitAsync(); return new(true, Id: u.UserId);
    }
    private async Task<User?> LockAccountAsync(int id)
    {
        await LockAsync(db);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT UserId FROM dbo.Users WITH (UPDLOCK, HOLDLOCK) WHERE UserId={id}");
        return await Accounts().SingleOrDefaultAsync(u => u.UserId == id);
    }
    public async Task<ManagementResult> SaveAsync(int id, AccountEditForm m, int actor)
    {
        await using var tx = await db.Database.BeginTransactionAsync(); var u = await LockAccountAsync(id);
        if (u is null || !await IsAdminAsync(db, actor)) return new(false, "Không tìm thấy tài khoản hoặc quyền quản trị không hợp lệ.");
        if (m.Version != Stamp(u)) return new(false, "Dữ liệu đã thay đổi. Tải lại trang trước khi sửa tiếp.");
        var roles = (m.Roles ?? []).Distinct().Order().ToArray(); var oldRoles = u.UserRoles.Select(r => r.Role.RoleCode).Order().ToArray();
        if (roles.Length == 0 || roles.Any(r => !AppRoles.All.Contains(r)) || oldRoles.Any(r => !AppRoles.All.Contains(r))) return new(false, "Chọn ít nhất một trong bốn vai trò hợp lệ.");
        if (actor == id && !roles.Contains(AppRoles.Admin)) return new(false, "Bạn không thể tự bỏ quyền Admin của mình.");
        if (u.IsActive && oldRoles.Contains(AppRoles.Admin) && !roles.Contains(AppRoles.Admin) && !await OtherAdminAsync(id)) return new(false, "Cần giữ ít nhất một Admin đang hoạt động.");
        if (await UnapprovedAsync(id) && !roles.SequenceEqual(oldRoles)) return new(false, "Hồ sơ doanh nghiệp chưa được duyệt. Hãy xử lý tại Duyệt doanh nghiệp trước khi đổi quyền.");
        if (await db.Users.AnyAsync(x => x.UserId != id && x.Email == m.Email.Trim())) return new(false, "Email đã được sử dụng.");
        var student = u.Student is not null || roles.Contains(AppRoles.Student); var lecturer = u.Lecturer is not null || roles.Contains(AppRoles.Lecturer);
        var employer = u.CompanyCompanyNavigation is not null || roles.Contains(AppRoles.Employer);
        if (student)
        {
            if (string.IsNullOrWhiteSpace(m.StudentCode) || !await db.Classes.AnyAsync(c => c.ClassId == m.ClassId)) return new(false, "Hồ sơ sinh viên cần mã sinh viên và lớp hợp lệ.");
            if (await db.Students.AnyAsync(s => s.StudentId != id && s.StudentCode == m.StudentCode.Trim())) return new(false, "Mã sinh viên đã được sử dụng.");
        }
        if (lecturer)
        {
            if (string.IsNullOrWhiteSpace(m.LecturerCode) || !await db.Departments.AnyAsync(d => d.DepartmentId == m.DepartmentId)) return new(false, "Hồ sơ giảng viên cần mã giảng viên và khoa hợp lệ.");
            if (await db.Lecturers.AnyAsync(l => l.LecturerId != id && l.LecturerCode == m.LecturerCode.Trim())) return new(false, "Mã giảng viên đã được sử dụng.");
        }
        if (employer && (string.IsNullOrWhiteSpace(m.CompanyName) || string.IsNullOrWhiteSpace(m.TaxCode) || string.IsNullOrWhiteSpace(m.Address))) return new(false, "Hồ sơ doanh nghiệp cần tên, mã tổ chức và địa chỉ.");
        if (employer && u.CompanyCompanyNavigation is null && !m.ConfirmNewEmployerVerified) return new(false, "Cần xác nhận đã đối chiếu hồ sơ doanh nghiệp mới trước khi cấp role Employer.");
        if (roles.Contains(AppRoles.Employer) && !oldRoles.Contains(AppRoles.Employer) && u.CompanyCompanyNavigation is { VerificationStatus: not "Approved" }) return new(false, "Hồ sơ doanh nghiệp chưa được phê duyệt.");
        var roleRows = await db.Roles.Where(r => roles.Contains(r.RoleCode)).ToListAsync(); if (roleRows.Count != roles.Length) return new(false, "Cấu hình vai trò chưa đầy đủ.");
        u.FullName = m.FullName.Trim(); u.Email = m.Email.Trim(); u.PhoneNumber = Clean(m.PhoneNumber);
        foreach (var removed in u.UserRoles.Where(r => !roles.Contains(r.Role.RoleCode)).ToArray()) db.UserRoles.Remove(removed);
        foreach (var added in roleRows.Where(r => !oldRoles.Contains(r.RoleCode))) u.UserRoles.Add(new UserRole { RoleId = added.RoleId, AssignedAt = DateTime.UtcNow });
        if (student)
        {
            u.Student ??= new Student { StudentId = id }; var s = u.Student;
            s.StudentCode = m.StudentCode!.Trim(); s.ClassId = m.ClassId!.Value; s.Gpa = m.Gpa; s.AccumulatedCredits = m.AccumulatedCredits; s.Skills = Clean(m.Skills);
        }
        if (lecturer)
        {
            u.Lecturer ??= new Lecturer { LecturerId = id }; var l = u.Lecturer;
            l.LecturerCode = m.LecturerCode!.Trim(); l.DepartmentId = m.DepartmentId!.Value; l.AcademicDegree = Clean(m.AcademicDegree);
            l.Specialization = Clean(m.Specialization); l.MaxInternshipQuota = m.MaxInternshipQuota; l.MaxThesisQuota = m.MaxThesisQuota;
        }
        if (employer)
        {
            u.CompanyCompanyNavigation ??= new Company { CompanyId = id, EmployerUserId = db.Stage3Enabled ? id : null, VerificationStatus = "Approved", VerifiedByUserId = actor }; var c = u.CompanyCompanyNavigation;
            c.CompanyName = m.CompanyName!.Trim(); c.TaxCode = m.TaxCode!.Trim(); c.Address = m.Address!.Trim(); c.Industry = Clean(m.Industry); c.ContactPerson = Clean(m.ContactPerson);
        }
        Log(db, actor, "Account.Update", "Users", id, "Vai trò: " + string.Join(", ", oldRoles) + " → " + string.Join(", ", roles));
        await db.SaveChangesAsync(); await tx.CommitAsync(); return new(true, Id: id);
    }
    private Task<bool> OtherAdminAsync(int id) => db.Users.AnyAsync(u => u.UserId != id && u.IsActive && u.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Admin));
    public async Task<ManagementResult> StatusAsync(int id, AccountStatusForm m, int actor)
    {
        await using var tx = await db.Database.BeginTransactionAsync(); var u = await LockAccountAsync(id);
        if (u is null || !await IsAdminAsync(db, actor)) return new(false, "Không tìm thấy tài khoản hoặc quyền quản trị không hợp lệ.");
        if (m.Version != Stamp(u)) return new(false, "Dữ liệu đã thay đổi. Tải lại trang trước khi thao tác.");
        if (!m.Activate && id == actor) return new(false, "Bạn không thể tự khóa tài khoản đang sử dụng.");
        if (!m.Activate && u.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Admin) && !await OtherAdminAsync(id)) return new(false, "Cần giữ ít nhất một Admin đang hoạt động.");
        if (m.Activate && (await UnapprovedAsync(id) || (u.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Employer) && u.CompanyCompanyNavigation is not { VerificationStatus: "Approved" })))
            return new(false, "Hồ sơ chưa được phê duyệt. Không thể mở tài khoản qua chức năng này.");
        if (m.Activate && u.UserRoles.Count == 0) return new(false, "Tài khoản cần có vai trò trước khi mở.");
        u.IsActive = m.Activate; Log(db, actor, m.Activate ? "Account.Unlock" : "Account.Lock", "Users", id);
        await db.SaveChangesAsync(); await tx.CommitAsync(); return new(true, Id: id);
    }
}
