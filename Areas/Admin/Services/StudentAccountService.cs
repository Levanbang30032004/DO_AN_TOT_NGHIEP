using DoAnTotNghiep.Areas.Admin.ViewModels;
using System.ComponentModel.DataAnnotations;
using System.Data;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static DoAnTotNghiep.Features.Shared.Services.ManagementSupport;

namespace DoAnTotNghiep.Areas.Admin.Services;

public sealed class StudentAccountService(DoAnDbContext db, IPasswordHasher<User> hasher, StudentHandoverStore handovers)
{
    public Task<List<ManagementOption>> ClassesAsync() => db.Classes.AsNoTracking().OrderBy(c => c.ClassName)
        .Select(c => new ManagementOption(c.ClassId, c.ClassName)).ToListAsync();

    public async Task<StudentAccountListModel> ListAsync(string? search, int? classId, int page)
    {
        search = Clean(search);
        var query = db.Students.AsNoTracking();
        if (search is not null) query = query.Where(s => s.StudentCode.Contains(search) ||
            s.StudentNavigation.FullName.Contains(search) || s.StudentNavigation.Email.Contains(search));
        if (classId is not null) query = query.Where(s => s.ClassId == classId);
        var count = await query.CountAsync();
        page = Math.Clamp(page, 1, Math.Max(1, (count + 19) / 20));
        var students = await query.OrderBy(s => s.StudentCode).Skip((page - 1) * 20).Take(20)
            .Select(s => new { s.StudentId, s.StudentCode, s.Class.ClassName,
                s.Class.Major.MajorName, s.Class.Major.Department.DepartmentName, s.StudentNavigation.FullName,
                s.StudentNavigation.Email, s.StudentNavigation.IsActive, s.StudentNavigation.PasswordHash, s.Gpa, s.AccumulatedCredits,
                HasRole = s.StudentNavigation.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Student) }).ToListAsync();
        return new(students.Select(s => new StudentAccountRow(s.StudentId, s.StudentCode, s.FullName, s.Email,
            s.ClassName, s.MajorName, s.DepartmentName, s.IsActive, s.HasRole, AccountClaims.Version(s.PasswordHash),
            s.Gpa, s.AccumulatedCredits)).ToArray(), search, classId,
            await ClassesAsync(), page, count);
    }

    public async Task<IReadOnlyList<StudentImportRow>> ValidateAsync(IReadOnlyList<StudentImportInput> inputs)
    {
        if (inputs.Count is 0 or > StudentExcelService.MaxRows)
            throw new InvalidOperationException($"Danh sách sinh viên phải có từ 1 đến {StudentExcelService.MaxRows} dòng.");
        var rows = inputs.Select(r => r with { StudentCode = r.StudentCode.Trim(), FullName = r.FullName.Trim(),
            Email = r.Email.Trim(), ClassName = r.ClassName.Trim(), PhoneNumber = Clean(r.PhoneNumber) }).ToArray();
        var classes = (await ClassesAsync()).ToDictionary(c => c.Label, c => c.Id, StringComparer.OrdinalIgnoreCase);
        var emails = rows.Select(r => r.Email).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var codes = rows.Select(r => r.StudentCode).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var usedEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var usedCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        // Giữ mỗi truy vấn dưới giới hạn tham số SQL Server, kể cả file nhiều nghìn dòng.
        foreach (var batch in emails.Chunk(1000))
            foreach (var email in await db.Users.Where(u => batch.Contains(u.Email)).Select(u => u.Email).ToListAsync()) usedEmails.Add(email.Trim());
        foreach (var batch in codes.Chunk(1000))
            foreach (var code in await db.Students.Where(s => batch.Contains(s.StudentCode)).Select(s => s.StudentCode).ToListAsync()) usedCodes.Add(code.Trim());
        var duplicateEmails = rows.GroupBy(r => r.Email, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1)
            .Select(g => g.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var duplicateCodes = rows.GroupBy(r => r.StudentCode, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1)
            .Select(g => g.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var result = new List<StudentImportRow>();
        foreach (var row in rows)
        {
            var classId = classes.GetValueOrDefault(row.ClassName);
            var form = new CreateStudentForm { StudentCode = row.StudentCode, FullName = row.FullName,
                Email = row.Email, PhoneNumber = row.PhoneNumber, ClassId = classId };
            var validation = new List<ValidationResult>();
            Validator.TryValidateObject(form, new ValidationContext(form), validation, validateAllProperties: true);
            var errors = validation.Select(v => v.ErrorMessage!).ToList();
            if (row.HasFormula) errors.Add("Không chấp nhận công thức Excel. Hãy chuyển ô thành giá trị văn bản.");
            if (row.Email.Any(c => c > 127 || char.IsWhiteSpace(c))) errors.Add("Email phải dùng ký tự không dấu và không chứa khoảng trắng.");
            if (row.PhoneNumber?.Any(c => !char.IsAsciiDigit(c) && !"+(). -".Contains(c)) == true)
                errors.Add("Số điện thoại chỉ gồm số và các dấu + ( ) . - hoặc khoảng trắng.");
            if (classId == 0) errors.Add("Lớp không tồn tại trong danh mục.");
            if (usedEmails.Contains(row.Email)) errors.Add("Email đã tồn tại trong hệ thống.");
            if (usedCodes.Contains(row.StudentCode)) errors.Add("Mã sinh viên đã tồn tại trong hệ thống.");
            if (duplicateEmails.Contains(row.Email)) errors.Add("Email trùng với dòng khác trong file.");
            if (duplicateCodes.Contains(row.StudentCode)) errors.Add("Mã sinh viên trùng với dòng khác trong file.");
            var (gpa, credits) = StudentAcademicInput.Validate(row, errors);
            result.Add(new(row, classId > 0 ? classId : null, errors.Distinct().ToArray(), Gpa: gpa, AccumulatedCredits: credits));
        }
        return result;
    }

    public async Task<StudentProvisionResult> CreateAsync(CreateStudentForm form, int actor)
    {
        var className = await db.Classes.Where(c => c.ClassId == form.ClassId).Select(c => c.ClassName).SingleOrDefaultAsync();
        return await SaveAsync([new(1, form.StudentCode, form.FullName, form.Email, className ?? "", form.PhoneNumber,
            GpaText: form.GpaText, AccumulatedCreditsText: form.AccumulatedCreditsText)], actor);
    }

    public async Task<StudentProvisionResult> SaveAsync(IReadOnlyList<StudentImportInput> inputs, int actor)
    {
        string? handoverId = null;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            await LockAsync(db);
            if (!await IsAdminAsync(db, actor)) throw new InvalidOperationException("Tài khoản quản trị không còn hợp lệ.");
            var role = await db.Roles.SingleOrDefaultAsync(r => r.RoleCode == AppRoles.Student)
                ?? throw new InvalidOperationException("Chưa cấu hình vai trò Student.");
            // Kiểm tra lại sau xem trước để bắt email/mã trùng hoặc lớp đã thay đổi.
            // Ràng buộc UNIQUE và transaction bảo vệ cả khi có yêu cầu đồng thời.
            var rows = (await ValidateAsync(inputs)).ToArray();
            var users = new Dictionary<int, User>();
            var credentials = new List<StudentHandoverCredential>();
            for (var i = 0; i < rows.Length; i++)
            {
                if (!rows[i].Valid) continue;
                var row = rows[i];
                var user = new User { FullName = row.Input.FullName, Email = row.Input.Email,
                    PhoneNumber = row.Input.PhoneNumber, IsActive = true, CreatedAt = DateTime.UtcNow };
                var password = TemporaryStudentPassword.Generate();
                user.PasswordHash = hasher.HashPassword(user, password);
                credentials.Add(new(row.Input.StudentCode, user.FullName, user.Email, row.Input.ClassName, password));
                user.UserRoles.Add(new UserRole { RoleId = role.RoleId, AssignedAt = DateTime.UtcNow });
                user.Student = new Student { StudentCode = row.Input.StudentCode, ClassId = row.ClassId!.Value,
                    Gpa = row.Gpa, AccumulatedCredits = row.AccumulatedCredits!.Value };
                db.Users.Add(user);
                users.Add(i, user);
            }
            await db.SaveChangesAsync();
            foreach (var (index, user) in users)
            {
                rows[index] = rows[index] with { UserId = user.UserId };
                Log(db, actor, "Account.CreateStudent", "Users", user.UserId, "Cấp tài khoản và mật khẩu ban đầu riêng; đổi mật khẩu tự nguyện.");
            }
            // Chuẩn bị và mã hóa file trước COMMIT để không để lại tài khoản thiếu thông tin bàn giao.
            if (credentials.Count > 0) handoverId = handovers.Save(actor, StudentHandoverExcel.Create(credentials));
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(rows, handoverId, users.Select(pair => {
                var input = rows[pair.Key].Input;
                return new StudentMailRecipient(pair.Value.UserId, input.StudentCode, input.FullName, input.ClassName,
                    input.Email, AccountClaims.Version(pair.Value.PasswordHash));
            }).ToArray());
        }
        catch
        {
            handovers.Discard(actor, handoverId);
            throw;
        }
    }

    public async Task<StudentCreatedModel?> ReissueAsync(int id, string? passwordVersion, int actor)
    {
        string? handoverId = null;
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            await LockAsync(db);
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT UserId FROM dbo.Users WITH (UPDLOCK, HOLDLOCK) WHERE UserId={id}");
            if (!await IsAdminAsync(db, actor)) throw new InvalidOperationException("Tài khoản quản trị không còn hợp lệ.");
            var user = await db.Users.Include(u => u.Student).ThenInclude(s => s!.Class).SingleOrDefaultAsync(u => u.UserId == id && u.IsActive && u.Student != null &&
                u.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Student));
            if (user is null || AccountClaims.Version(user.PasswordHash) != passwordVersion) return null;
            // Student do Admin cấp; không kiểm tra yêu cầu đăng ký hoặc phê duyệt.
            var password = TemporaryStudentPassword.Generate();
            user.PasswordHash = hasher.HashPassword(user, password);
            handoverId = handovers.Save(actor, StudentHandoverExcel.Create([
                new(user.Student!.StudentCode, user.FullName, user.Email, user.Student.Class.ClassName, password)]));
            Log(db, actor, "Account.InitialPasswordReissued", "Users", id, "Cấp lại mật khẩu riêng; thu hồi mật khẩu, liên kết và phiên đăng nhập cũ. Đổi mật khẩu tự nguyện.");
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(id, user.FullName, user.Email, handoverId);
        }
        catch
        {
            handovers.Discard(actor, handoverId);
            throw;
        }
    }
}
