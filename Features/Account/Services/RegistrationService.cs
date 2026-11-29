using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Account.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using System.Data;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Account.Services;

using Student = global::DoAnTotNghiep.Models.Entities.Student;

public sealed class RegistrationService(DoAnDbContext db, IPasswordHasher<User> hasher)
{
    private const string Entity = "AccountRegistration";
    private const string Submitted = "Registration.Submitted";
    private const string Approved = "Registration.Approved";
    private const string Rejected = "Registration.Rejected";

    // Admin đầu tiên phải được cấp riêng trước; không để đăng ký công khai chặn bootstrap.
    public Task<bool> IsOpenAsync() => db.Users.AnyAsync(u => u.IsActive && u.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Admin));

    public Task<RegistrationResult> EmployerAsync(RegisterEmployerViewModel model) => CreateAsync(model);

    private async Task<RegistrationResult> CreateAsync(RegisterEmployerViewModel model)
    {
        if (!await IsOpenAsync()) return new(false, "", "Nhà trường chưa mở tiếp nhận đăng ký. Bạn hãy liên hệ để được hỗ trợ.");
        var email = model.Email.Trim();
        if (await db.Users.AnyAsync(u => u.Email == email))
            return new(false, nameof(model.Email), "Email đã được sử dụng. Bạn hãy đăng nhập, khôi phục mật khẩu hoặc liên hệ nhà trường.");
        var role = await db.Roles.SingleOrDefaultAsync(r => r.RoleCode == AppRoles.Employer);
        if (role is null) return new(false, "", "Chưa có cấu hình loại tài khoản này. Bạn hãy liên hệ nhà trường.");

        await using var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            // Đăng ký công khai chỉ dành cho Employer; không nhận Role/IsActive/UserId từ form.
            var user = new User { FullName = model.FullName.Trim(), Email = email, PhoneNumber = model.PhoneNumber.Trim(),
                IsActive = false, CreatedAt = DateTime.UtcNow };
            user.PasswordHash = hasher.HashPassword(user, model.Password);
            user.UserRoles.Add(new UserRole { RoleId = role.RoleId, AssignedAt = DateTime.UtcNow });
            db.Users.Add(user);
            await db.SaveChangesAsync();
            db.Companies.Add(new Company { CompanyId = user.UserId, EmployerUserId = db.Stage3Enabled ? user.UserId : null, CompanyName = model.CompanyName.Trim(), TaxCode = model.TaxCode.Trim(),
                Address = model.Address.Trim(), Industry = model.Industry?.Trim(), ContactPerson = user.FullName,
                VerificationStatus = "Pending", VerifiedByUserId = null });

            db.AuditLogs.Add(new AuditLog { ActionType = Submitted, EntityName = Entity, EntityId = user.UserId.ToString(),
                DetailDescription = AppRoles.Employer, CreatedAt = DateTime.UtcNow });
            await NotificationEvents.AdminsAsync(db,DateTime.UtcNow,"Doanh nghiệp đăng ký chờ duyệt","Có hồ sơ đăng ký doanh nghiệp mới cần được đối chiếu và xét duyệt.","/Admin/Registrations/Review/"+user.UserId);
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return new(true);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            await transaction.RollbackAsync();
            return new(false, "", "Email vừa được đăng ký. Bạn hãy kiểm tra lại hoặc liên hệ nhà trường.");
        }
    }

    public async Task<RegistrationPage> PageAsync(int adminId, string? search, string? status, int page)
    {
        GradingRules.Require(await ManagementSupport.IsAdminAsync(db, adminId), "Bạn không có quyền xem yêu cầu đăng ký.", 403);
        search = ManagementSupport.Clean(search);
        if (search?.Length > 150) search = search[..150];
        status = ManagementSupport.Clean(status);
        GradingRules.Require(status is null or "Pending" or "Approved" or "Rejected", "Trạng thái yêu cầu không hợp lệ.", 400);
        var submissions = db.AuditLogs.AsNoTracking().Where(l => l.EntityName == Entity && l.ActionType == Submitted && l.DetailDescription == AppRoles.Employer &&
            !db.AuditLogs.Any(n => n.EntityName == Entity && n.ActionType == Submitted && n.DetailDescription == AppRoles.Employer && n.EntityId == l.EntityId && n.LogId > l.LogId));
        var query = from submitted in submissions
                    join user in db.Users.AsNoTracking() on submitted.EntityId equals user.UserId.ToString()
                    let reviewed = db.AuditLogs.Where(r => r.EntityName == Entity && r.EntityId == submitted.EntityId && (r.ActionType == Approved || r.ActionType == Rejected))
                        .OrderByDescending(r => r.LogId).Select(r => r.ActionType).FirstOrDefault()
                    select new { user.UserId, user.FullName, user.Email,
                        Company = user.CompanyCompanyNavigation == null ? "Chưa có hồ sơ doanh nghiệp" : user.CompanyCompanyNavigation.CompanyName,
                        TaxCode = user.CompanyCompanyNavigation == null ? null : user.CompanyCompanyNavigation.TaxCode,
                        Status = reviewed == Approved ? "Approved" : reviewed == Rejected ? "Rejected" : "Pending", SubmittedAt = submitted.CreatedAt };
        var pending = await query.CountAsync(r => r.Status == "Pending");
        if (search is not null) query = query.Where(r => r.FullName.Contains(search) || r.Email.Contains(search) || r.Company.Contains(search) || r.TaxCode != null && r.TaxCode.Contains(search));
        if (status is not null) query = query.Where(r => r.Status == status);
        var total = await query.CountAsync();
        page = Math.Clamp(page, 1, Math.Max(1, total == 0 ? 1 : (total - 1) / 20 + 1));
        var rows = await query.OrderByDescending(r => r.SubmittedAt).ThenByDescending(r => r.UserId).Skip((page - 1) * 20).Take(20).ToArrayAsync();
        return new(rows.Select(r => new RegistrationListRow(r.UserId, r.FullName, r.Email, r.Company, r.TaxCode, r.Status, r.SubmittedAt)).ToArray(), total, pending, page, search, status);
    }

    // Compatibility for the existing read-only CLI; the administration UI uses the paged query above.
    public async Task<IReadOnlyList<RegistrationRequestDetail>> RequestsAsync()
    {
        // Chỉ Employer có yêu cầu đăng ký/xét duyệt. Audit Student cũ giữ nguyên trong DB.
        var submitted = await db.AuditLogs.AsNoTracking().Where(l => l.EntityName == Entity && l.ActionType == Submitted && l.DetailDescription == AppRoles.Employer)
            .OrderByDescending(l => l.LogId).Take(200).ToListAsync();
        var ids = submitted.Select(l => int.TryParse(l.EntityId, out var id) ? id : 0).Where(id => id > 0).Distinct().ToArray();
        var users = await db.Users.AsNoTracking().Where(u => ids.Contains(u.UserId))
            .Include(u => u.CompanyCompanyNavigation).ToDictionaryAsync(u => u.UserId);
        var idStrings = ids.Select(id => id.ToString()).ToArray();
        var reviewed = await db.AuditLogs.AsNoTracking().Where(l => l.EntityName == Entity && idStrings.Contains(l.EntityId!) &&
            (l.ActionType == Approved || l.ActionType == Rejected)).OrderByDescending(l => l.LogId).ToListAsync();
        return submitted.GroupBy(l => l.EntityId).Select(g => g.First()).Where(l =>
                int.TryParse(l.EntityId, out var id) && users.ContainsKey(id))
            .Select(l => Describe(users[int.Parse(l.EntityId!)], l, reviewed.FirstOrDefault(r => r.EntityId == l.EntityId))).ToArray();
    }

    public async Task<RegistrationRequestDetail?> RequestAsync(int userId)
    {
        var id = userId.ToString();
        var submitted = await db.AuditLogs.AsNoTracking().Where(l => l.EntityName == Entity && l.ActionType == Submitted && l.EntityId == id && l.DetailDescription == AppRoles.Employer)
            .OrderByDescending(l => l.LogId).FirstOrDefaultAsync();
        if (submitted is null) return null;
        var user = await db.Users.AsNoTracking().Include(u => u.CompanyCompanyNavigation)
            .SingleOrDefaultAsync(u => u.UserId == userId);
        if (user is null) return null;
        var reviewed = await db.AuditLogs.AsNoTracking().Where(l => l.EntityName == Entity && l.EntityId == id &&
            (l.ActionType == Approved || l.ActionType == Rejected)).OrderByDescending(l => l.LogId).FirstOrDefaultAsync();
        return Describe(user, submitted, reviewed);
    }

    private static RegistrationRequestDetail Describe(User user, AuditLog submitted, AuditLog? reviewed)
    {
        var fields = new List<ProfileField>();
        if (user.CompanyCompanyNavigation is { } company)
        {
            fields.Add(new("Doanh nghiệp", company.CompanyName)); fields.Add(new("Mã số thuế / tổ chức", company.TaxCode ?? "Chưa cung cấp"));
            fields.Add(new("Địa chỉ", company.Address ?? "Chưa cung cấp")); fields.Add(new("Lĩnh vực", company.Industry ?? "Chưa cung cấp"));
        }
        return new(user.UserId, user.FullName, user.Email, user.PhoneNumber, submitted.DetailDescription!,
            reviewed?.ActionType == Approved ? "Approved" : reviewed?.ActionType == Rejected ? "Rejected" : "Pending",
            submitted.CreatedAt, user.IsActive, fields, reviewed?.DetailDescription);
    }

    public async Task<bool> ReviewAsync(int userId, int adminId, bool approve, bool verified, string? note)
    {
        if (userId == adminId || (approve && !verified)) return false;
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        // Khóa theo tài khoản trước khi đọc trạng thái để hai Admin không duyệt trùng.
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT UserId FROM dbo.Users WITH (UPDLOCK, HOLDLOCK) WHERE UserId = {userId}");
        if (!await db.Users.AnyAsync(u => u.UserId == adminId && u.IsActive && u.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Admin))) return false;
        var id = userId.ToString();
        var submitted = await db.AuditLogs.Where(l => l.EntityName == Entity && l.ActionType == Submitted && l.EntityId == id && l.DetailDescription == AppRoles.Employer)
            .OrderByDescending(l => l.LogId).FirstOrDefaultAsync();
        if (submitted is null ||
            await db.AuditLogs.AnyAsync(l => l.EntityName == Entity && l.EntityId == id && (l.ActionType == Approved || l.ActionType == Rejected))) return false;
        var user = await db.Users.Include(u => u.UserRoles).ThenInclude(r => r.Role)
            .Include(u => u.CompanyCompanyNavigation).SingleOrDefaultAsync(u => u.UserId == userId);
        if (user is null || user.IsActive || user.UserRoles.Count != 1 || user.UserRoles.Single().Role.RoleCode != submitted.DetailDescription) return false;
        if (user.CompanyCompanyNavigation is not { VerificationStatus: "Pending" }) return false;
        user.IsActive = approve;
        NotificationWriter.Add(db, DateTime.UtcNow, [userId], approve ? "Doanh nghiệp đã được duyệt" : "Hồ sơ doanh nghiệp bị từ chối",
            approve ? "Nhà trường đã duyệt hồ sơ doanh nghiệp của bạn." : "Nhà trường đã từ chối hồ sơ doanh nghiệp của bạn. Vui lòng liên hệ nhà trường để được hỗ trợ.", "/Account/Profile");
        if (user.CompanyCompanyNavigation is { } company)
        {
            company.VerificationStatus = approve ? "Approved" : "Rejected";
            company.VerifiedByUserId = adminId;
        }
        db.AuditLogs.Add(new AuditLog { ActorUserId = adminId, ActionType = approve ? Approved : Rejected, EntityName = Entity,
            EntityId = id, DetailDescription = note?.Trim(), CreatedAt = DateTime.UtcNow });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return true;
    }
}
