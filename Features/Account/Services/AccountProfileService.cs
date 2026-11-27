using DoAnTotNghiep.Features.Account.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using System.ComponentModel.DataAnnotations;
using System.Data;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Account.Services;

using Student = global::DoAnTotNghiep.Models.Entities.Student;
using Lecturer = global::DoAnTotNghiep.Models.Entities.Lecturer;

public sealed class AccountProfileService(DoAnDbContext db, PrivateAvatarFiles files)
{
    private async Task<User> UserAsync(int id, bool tracking = false)
    {
        var query = db.Users.Include(u => u.UserRoles).ThenInclude(r => r.Role)
            .Include(u => u.Student).ThenInclude(s => s!.Class).ThenInclude(c => c.Major).ThenInclude(m => m.Department)
            .Include(u => u.Lecturer).ThenInclude(l => l!.Department).Include(u => u.CompanyCompanyNavigation).AsQueryable();
        var user = await (tracking ? query : query.AsNoTracking()).SingleOrDefaultAsync(u => u.UserId == id);
        if (user is null || AccountService.AccessRoles(user).Length == 0)
            throw new ProfileRuleException("Tài khoản không có quyền cập nhật hồ sơ.", 403);
        return user;
    }

    public async Task<ProfileViewModel> LoadAsync(int id)
    {
        var user = await UserAsync(id);
        var roles = AccountService.AccessRoles(user);
        var student = roles.Contains(AppRoles.Student) ? user.Student : null;
        var lecturer = roles.Contains(AppRoles.Lecturer) ? user.Lecturer : null;
        var company = roles.Contains(AppRoles.Employer) ? user.CompanyCompanyNavigation : null;
        return new(user.FullName, user.Email, user.PhoneNumber, roles, [])
        {
            AvatarUrl = user.AvatarUrl, AvatarSource = AvatarSource(id, user.AvatarUrl),
            Student = student is null ? null : new(student.StudentCode, student.Class.ClassName, student.Class.Major.MajorName,
                student.Class.Major.Department.DepartmentName, student.Class.CohortYear, student.Skills),
            Lecturer = lecturer is null ? null : new(lecturer.LecturerCode, lecturer.Department.DepartmentName,
                lecturer.AcademicDegree, lecturer.Specialization, lecturer.MaxInternshipQuota, lecturer.MaxThesisQuota),
            Company = company is null ? null : new(company.CompanyName, company.TaxCode, company.Industry, company.Address,
                company.Website, company.ContactPerson, company.ContactPosition, company.Description, company.VerificationStatus)
        };
    }

    private static string AvatarSource(int id, string? key)
    {
        if (PrivateAvatarFiles.Owns(id, key)) return "/Account/Avatar?v=" + Path.GetFileNameWithoutExtension(key);
        // Preserve existing local static images; never accept remote URLs or traversal.
        if (key is not null && (key.StartsWith("/", StringComparison.Ordinal) || key.StartsWith("~/", StringComparison.Ordinal)) &&
            !key.StartsWith("//", StringComparison.Ordinal) && !key.Contains("..") && !key.Contains('\\') &&
            !key.Contains('?') && !key.Contains('#') && !key.Contains(':') && !key.Contains('%') &&
            new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" }.Contains(Path.GetExtension(key), StringComparer.OrdinalIgnoreCase))
            return key.StartsWith("~/", StringComparison.Ordinal) ? key[1..] : key;
        return "/images/default-student-avatar.svg";
    }

    private async Task LockAsync(int id)
    {
        if (db.Database.IsSqlServer())
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT UserId FROM dbo.Users WITH (UPDLOCK, HOLDLOCK) WHERE UserId={id}");
    }

    public async Task SaveAsync(int id, ProfileEditForm form)
    {
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(form, new ValidationContext(form), errors, true))
            throw new ProfileRuleException(errors[0].ErrorMessage ?? "Thông tin chưa hợp lệ.");
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await LockAsync(id);
        var user = await UserAsync(id, tracking: true);
        var roles = AccountService.AccessRoles(user);
        user.PhoneNumber = ManagementSupport.Clean(form.PhoneNumber);
        if (roles.Contains(AppRoles.Student)) user.Student!.Skills = ManagementSupport.Clean(form.Skills);
        if (roles.Contains(AppRoles.Employer))
        {
            var website = ManagementSupport.Clean(form.Website);
            if (website is not null && (!Uri.TryCreate(website, UriKind.Absolute, out var uri) ||
                uri.Scheme is not ("http" or "https") || string.IsNullOrWhiteSpace(uri.Host) || !string.IsNullOrEmpty(uri.UserInfo)))
                throw new ProfileRuleException("Website phải là địa chỉ http:// hoặc https:// hợp lệ.", field: nameof(form.Website));
            var company = user.CompanyCompanyNavigation!;
            company.ContactPerson = ManagementSupport.Clean(form.ContactPerson);
            company.ContactPosition = ManagementSupport.Clean(form.ContactPosition);
            company.Website = website;
            company.Description = ManagementSupport.Clean(form.Description);
        }
        // No posted identity, role, email, school data, quotas or verification fields are bound.
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task UploadAsync(int id, IFormFile? file, CancellationToken cancellationToken)
    {
        await UserAsync(id);
        var key = await files.SaveAsync(id, file, cancellationToken);
        string? previous = null;
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            await LockAsync(id);
            var user = await UserAsync(id, tracking: true);
            previous = user.AvatarUrl;
            user.AvatarUrl = key;
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch { files.Delete(id, key); throw; }
        files.Delete(id, previous);
    }

    public async Task<FileStream?> OpenAvatarAsync(int id)
    {
        var user = await UserAsync(id);
        return files.Open(id, user.AvatarUrl);
    }
}
