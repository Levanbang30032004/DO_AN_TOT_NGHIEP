using DoAnTotNghiep.Features.Notifications.ViewModels;
using DoAnTotNghiep.Features.Evaluation.Services;
using System.Text.RegularExpressions;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Notifications.Services;

public sealed class NotificationService(DoAnDbContext db)
{
    private async Task ActiveAsync(int userId) => GradingRules.Require(await db.Users.AnyAsync(u => u.UserId == userId && u.IsActive), "Tài khoản không còn hợp lệ.", 403);
    public async Task<int> UnreadAsync(int userId)
    {
        await ActiveAsync(userId);
        return await db.Notifications.CountAsync(n => n.RecipientUserId == userId && !n.IsRead);
    }
    public static string? SafeUrl(string? url, IReadOnlyCollection<string> roles)
    {
        if (url is "/Account/Profile" or "/Notifications" or "/Home/Guide" or "/Home/About") return url;
        if (url is null) return null;
        if (roles.Contains(AppRoles.Student) && url == "/Student/Results") return url;
        if (roles.Contains(AppRoles.Student) && url == "/Student/Supervision") return url;
        if (roles.Contains(AppRoles.Lecturer) && url == "/Lecturer/Supervision") return url;
        var agreement=Regex.Match(url,@"\A/(Admin|Student|Lecturer)/ThesisAgreement(?:/Group/[1-9][0-9]*)?\z");
        if(agreement.Success&&roles.Contains(agreement.Groups[1].Value))return url;
        if (roles.Contains(AppRoles.Student) && Regex.IsMatch(url, @"\A/Student/ThesisGroups\?roundId=[1-9][0-9]*\z")) return url;
        var listing = Regex.Match(url, @"\A/(Admin|Student|Lecturer|Employer)/(Internships|Thesis|ThesisGroups|ThesisTopics|InternshipRounds|ThesisRounds|ThesisWorkflow|Registrations|Rubrics|Reports|Evaluations)(\?roundId=[1-9][0-9]*)?\z");
        if (listing.Success && roles.Contains(listing.Groups[1].Value)) return url;
        var admin = Regex.Match(url, @"\A/Admin/(Registrations/Review/[1-9][0-9]*|InternshipRounds/Position/[1-9][0-9]*|ThesisTopics/Details/[1-9][0-9]*|ThesisWorkflow/(Assignment|Progress|Milestones)/[1-9][0-9]*)\z");
        if (admin.Success && roles.Contains(AppRoles.Admin)) return url;
        // Historical/imported URLs are untrusted. Only known read-only destinations are allowed.
        var match = Regex.Match(url, @"\A/(Student|Lecturer|Employer)/(ThesisGroups/Details/[1-9][0-9]*|Thesis/Reports/[1-9][0-9]*|Thesis/Preferences/[1-9][0-9]*|ThesisTopics/Details/[1-9][0-9]*|Internships/(Applications|Placements|Placement/[1-9][0-9]*|Position/[1-9][0-9]*))\z");
        return match.Success && roles.Contains(match.Groups[1].Value) ? url : null;
    }
    public async Task<NotificationPage> ListAsync(int userId, IReadOnlyCollection<string> roles, int page, bool unreadOnly)
    {
        await ActiveAsync(userId);
        var query = db.Notifications.AsNoTracking().Where(n => n.RecipientUserId == userId);
        var unread = await query.CountAsync(n => !n.IsRead);
        if (unreadOnly) query = query.Where(n => !n.IsRead);
        var total = await query.CountAsync(); page = Math.Clamp(page, 1, Math.Max(1, (total + 19) / 20));
        var rows = await query.OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.NotificationId).Skip((page - 1) * 20).Take(20)
            .Select(n => new { n.NotificationId, n.Title, n.Message, n.TargetUrl, n.IsRead, n.CreatedAt }).ToListAsync();
        return new(rows.Select(n => new NotificationRow(n.NotificationId, n.Title, n.Message, SafeUrl(n.TargetUrl, roles), n.IsRead, n.CreatedAt)).ToArray(), total, unread, page, unreadOnly);
    }
    public async Task<bool> ReadAsync(int id, int userId)
    {
        await ActiveAsync(userId);
        // Idempotent and atomic; recipient is always obtained from the authenticated cookie.
        var query = db.Notifications.Where(n => n.NotificationId == id && n.RecipientUserId == userId);
        if (!await query.AnyAsync()) return false;
        await query.Where(n => !n.IsRead).ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
        NotificationWriter.Changed(db, userId);
        return true;
    }
    public async Task<bool> UnreadAsync(int id, int userId)
    {
        await ActiveAsync(userId);
        var query = db.Notifications.Where(n => n.NotificationId == id && n.RecipientUserId == userId);
        if (!await query.AnyAsync()) return false;
        await query.Where(n => n.IsRead).ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, false));
        NotificationWriter.Changed(db, userId); return true;
    }
    public async Task ReadAllAsync(int userId)
    {
        await ActiveAsync(userId);
        var maximum = await db.Notifications.Where(n => n.RecipientUserId == userId).MaxAsync(n => (int?)n.NotificationId) ?? 0;
        await db.Notifications.Where(n => n.RecipientUserId == userId && n.NotificationId <= maximum && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
        NotificationWriter.Changed(db, userId);
    }
    public async Task<NotificationSummary> SummaryAsync(int userId, IReadOnlyCollection<string> roles)
    {
        await ActiveAsync(userId);
        var query = db.Notifications.AsNoTracking().Where(n => n.RecipientUserId == userId);
        var unread = await query.CountAsync(n => !n.IsRead);
        var latest = await query.OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.NotificationId).Take(6)
            .Select(n => new { n.NotificationId, n.Title, n.Message, n.TargetUrl, n.IsRead, n.CreatedAt }).ToArrayAsync();
        return new(unread, latest.Select(n => new NotificationRow(n.NotificationId,n.Title,n.Message,SafeUrl(n.TargetUrl,roles),n.IsRead,n.CreatedAt)).ToArray(),
            await query.MaxAsync(n => (int?)n.NotificationId) ?? 0);
    }
}
