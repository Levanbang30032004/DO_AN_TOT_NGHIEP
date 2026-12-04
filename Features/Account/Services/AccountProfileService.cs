using DoAnTotNghiep.Features.Account.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using System.ComponentModel.DataAnnotations;
using System.Data;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using System.Text.Json;

namespace DoAnTotNghiep.Features.Account.Services;

using Student = global::DoAnTotNghiep.Models.Entities.Student;
using Lecturer = global::DoAnTotNghiep.Models.Entities.Lecturer;

public sealed record ProfileSaveResult(bool EmailChanged, string FullName);

public sealed class AccountProfileService(DoAnDbContext db, PrivateAvatarFiles files, AccountService accounts)
{
    private static object LecturerSnapshot(User user) => new {
        user.FullName, user.Email, user.PhoneNumber, user.IsActive,
        Roles = AccountService.AccessRoles(user),
        user.Lecturer!.LecturerCode, user.Lecturer.DepartmentId,
        user.Lecturer.AcademicDegree, user.Lecturer.Specialization,
        user.Lecturer.MaxInternshipQuota, user.Lecturer.MaxThesisQuota
    };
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
            EditVersion = lecturer is null ? null : ManagementSupport.Version(LecturerSnapshot(user)),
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

    public async Task<ProfileSaveResult> SaveAsync(int id, ProfileEditForm form)
    {
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(form, new ValidationContext(form), errors, true))
            throw new ProfileRuleException(errors[0].ErrorMessage ?? "Thông tin chưa hợp lệ.");
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await LockAsync(id);
        var user = await UserAsync(id, tracking: true);
        var roles = AccountService.AccessRoles(user);
        var emailChanged = false;
        object? before = null;
        if (roles.Contains(AppRoles.Lecturer))
        {
            before = LecturerSnapshot(user);
            if (form.EditVersion != ManagementSupport.Version(before))
                throw new ProfileRuleException("Hồ sơ vừa thay đổi. Hãy tải lại trang chỉnh sửa trước khi lưu.", 409);
            var fullName = ManagementSupport.Clean(form.FullName);
            var email = ManagementSupport.Clean(form.Email);
            if (fullName is null)
                throw new ProfileRuleException("Bạn hãy nhập họ tên.", field: nameof(form.FullName));
            if (email is null || !new EmailAddressAttribute().IsValid(email) || email.Any(c => c > 127 || char.IsControl(c)))
                throw new ProfileRuleException("Bạn hãy nhập email hợp lệ, không có dấu tiếng Việt.", field: nameof(form.Email));
            emailChanged = !string.Equals(email, user.Email, StringComparison.OrdinalIgnoreCase);
            if (emailChanged)
            {
                if (string.IsNullOrEmpty(form.CurrentPassword) || accounts.Verify(user, form.CurrentPassword) == PasswordVerificationResult.Failed)
                    throw new ProfileRuleException("Để đổi email đăng nhập, hãy nhập đúng mật khẩu hiện tại.", field: nameof(form.CurrentPassword));
                var normalizedEmail = email.ToUpperInvariant();
                if (await db.Users.AnyAsync(u => u.UserId != id && u.Email.ToUpper() == normalizedEmail))
                    throw new ProfileRuleException("Email này đã được sử dụng. Hãy chọn email khác.", field: nameof(form.Email));
                user.Email = email;
            }
            user.FullName = fullName;
            user.Lecturer!.AcademicDegree = ManagementSupport.Clean(form.AcademicDegree);
            user.Lecturer.Specialization = ManagementSupport.Clean(form.Specialization);
        }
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
        // School identifiers, department, roles, quotas and verification are never bound.
        if (before is not null)
        {
            var after = LecturerSnapshot(user);
            if (ManagementSupport.Version(before) != ManagementSupport.Version(after))
                ManagementSupport.Log(db, id, emailChanged ? "Account.Update" : "Profile.Update", "Users", id,
                    JsonSerializer.Serialize(new { Source = "SelfProfile", Before = before, After = after }));
        }
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return new(emailChanged, user.FullName);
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
