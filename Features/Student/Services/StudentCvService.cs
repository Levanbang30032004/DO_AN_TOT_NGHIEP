using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Features.Student.ViewModels;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Student.Services;

public sealed class StudentCvService(DoAnDbContext db, PrivateInternshipFiles files, ILogger<StudentCvService> logger)
{
    public static string Version(string? key) => ManagementSupport.Version(new { DefaultCv = key });
    public async Task<StudentCvForm> LoadAsync(int userId)
    {
        await InternshipSupport.AuthorizeAsync(db, new(userId, AppRoles.Student), AppRoles.Student);
        var key = await db.Students.Where(s => s.StudentId == userId).Select(s => s.DefaultCvUrl).SingleAsync();
        var exists = false;
        if (PrivateInternshipFiles.IsOwnedCv(key)) { using var stream = files.Open(key!); exists = stream is not null; }
        return new() { HasCv = exists, Version = Version(key) };
    }
    public async Task<FileStream?> OpenAsync(int userId)
    {
        await InternshipSupport.AuthorizeAsync(db, new(userId, AppRoles.Student), AppRoles.Student);
        var key = await db.Students.Where(s => s.StudentId == userId).Select(s => s.DefaultCvUrl).SingleAsync();
        return PrivateInternshipFiles.IsOwnedCv(key) ? files.Open(key!) : null;
    }
    public async Task SaveAsync(int userId, StudentCvForm form)
    {
        string? saved = null;
        var committed = false;
        try
        {
            await InternshipSupport.WriteAsync(db, new(userId, AppRoles.Student), [AppRoles.Student], async () =>
            {
                var student = await db.Students.SingleAsync(s => s.StudentId == userId);
                InternshipSupport.Current(Version(student.DefaultCvUrl), form.Version);
                InternshipSupport.Require(form.Cv is not null, "Hãy chọn CV PDF, tối đa 5 MB.");
                saved = await files.SaveAsync(form.Cv!, "cv", 5 * 1024 * 1024);
                student.DefaultCvUrl = saved;
                ManagementSupport.Log(db, userId, "Student.DefaultCvUpdated", "Student", userId);
                return userId;
            });
            committed = true;
        }
        finally
        {
            if (!committed && saved is not null)
            {
                // A failed commit acknowledgement can still mean the transaction committed.
                try {
                    if (!await db.Students.AsNoTracking().AnyAsync(s => s.DefaultCvUrl == saved) &&
                        !await db.InternshipApplications.AsNoTracking().AnyAsync(a => a.CvFileUrl == saved)) TryDelete(saved);
                } catch (Exception e) when (e is System.Data.Common.DbException or InvalidOperationException) {
                    logger.LogWarning("CV cleanup deferred until database references can be verified.");
                }
            }
        }
        try { await CleanupAsync(userId); }
        catch (Exception e) when (e is System.Data.Common.DbException or IOException or UnauthorizedAccessException) {
            logger.LogWarning("CV was saved; managed-directory cleanup will be retried on a later upload.");
        }
    }
    // Explicit maintenance, under the same lock as application/default-CV writes.
    // The managed cv directory is the durable cleanup inventory, including files left by a crash.
    public async Task CleanupAsync(int userId)
    {
        await InternshipSupport.WriteAsync(db, new(userId, AppRoles.Student), [AppRoles.Student], async () =>
        {
            var references = (await db.Students.Where(s => s.DefaultCvUrl != null).Select(s => s.DefaultCvUrl!).ToArrayAsync())
                .Concat(await db.InternshipApplications.Select(a => a.CvFileUrl).ToArrayAsync()).ToHashSet(StringComparer.Ordinal);
            foreach (var key in files.CvKeys()) if (!references.Contains(key)) TryDelete(key);
            return 0;
        });
    }
    private void TryDelete(string key)
    {
        try { files.DeleteOwned(key); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        { logger.LogWarning("CV cleanup will be retried from the managed private directory."); }
    }
}
