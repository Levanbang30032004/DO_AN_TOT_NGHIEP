using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Internship.Services;

public sealed partial class InternshipRoundService(DoAnDbContext db, InternshipPolicy policy, TimeProvider clock)
{
    public async Task<InternshipPage<InternshipRoundRow>> ListAsync(InternshipActor actor, string? search, int page)
    {
        await InternshipSupport.AuthorizeAsync(db, actor, AppRoles.Admin);
        search = InternshipSupport.Search(search);
        var query = db.InternshipRounds.AsNoTracking().Include(r => r.Department).Include(r => r.Term).AsQueryable();
        if (search is not null) query = query.Where(r => r.RoundName.Contains(search) || r.Department.DepartmentName.Contains(search));
        var total = await query.CountAsync(); page = InternshipSupport.Page(page, total);
        var rows = await query.OrderByDescending(r => r.InternshipRoundId).Skip((page - 1) * 20).Take(20).ToListAsync();
        var keys=rows.Select(r=>r.InternshipRoundId.ToString(System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        var revisions=await db.AuditLogs.Where(l=>l.EntityName=="InternshipRound"&&keys.Contains(l.EntityId!))
            .GroupBy(l=>l.EntityId!).Select(g=>new{Id=g.Key,Revision=g.Max(l=>l.LogId)}).ToDictionaryAsync(x=>x.Id,x=>x.Revision);
        return new(rows.Select(r => new InternshipRoundRow(r.InternshipRoundId, r.RoundName, r.Department.DepartmentName,
            r.Term.TermName, r.RegistrationStart, r.RegistrationEnd, r.InternshipStart, r.InternshipEnd, r.Status,
            RoundVersion(r,revisions.GetValueOrDefault(r.InternshipRoundId.ToString(System.Globalization.CultureInfo.InvariantCulture))), policy.ForRound(r.InternshipRoundId).Label, policy.ForRound(r.InternshipRoundId).Configured) {
                CanOpen = r.Status == "Draft" && InternshipSupport.ValidSchedule(r) && r.RegistrationEnd >= clock.GetUtcNow().UtcDateTime
            }).ToArray(), total, page, search);
    }
    public async Task PopulateAsync(InternshipRoundForm form)
    {
        form.Terms = await db.AcademicTerms.AsNoTracking().OrderByDescending(t => t.AcademicYear).ThenBy(t => t.Semester).Select(t => new InternshipChoice(t.TermId, t.TermName)).ToListAsync();
        form.Departments = await db.Departments.AsNoTracking().OrderBy(d => d.DepartmentName).Select(d => new InternshipChoice(d.DepartmentId, d.DepartmentName)).ToListAsync();
        form.Eligibility = policy.ForRound(form.Id).Label;
    }
    public async Task<InternshipRoundForm> EditAsync(int id, InternshipActor actor)
    {
        await InternshipSupport.AuthorizeAsync(db, actor, AppRoles.Admin);
        var r = await db.InternshipRounds.AsNoTracking().SingleOrDefaultAsync(r => r.InternshipRoundId == id);
        InternshipSupport.Require(r is not null, "Không tìm thấy đợt.", 404);
        InternshipSupport.Require(r!.Status == "Draft", "Chỉ sửa lịch và phạm vi khi đợt còn là bản nháp.", 409);
        var form = new InternshipRoundForm { Id = id, Name = r.RoundName, TermId = r.TermId, DepartmentId = r.DepartmentId,
            RegistrationStart = InternshipSupport.Local(r.RegistrationStart), RegistrationEnd = InternshipSupport.Local(r.RegistrationEnd),
            Start = r.InternshipStart, End = r.InternshipEnd, Version = RoundVersion(r,await RoundRevisionAsync(id)) };
        await PopulateAsync(form); return form;
    }
    public Task<int> SaveAsync(int id, InternshipRoundForm form, InternshipActor actor) => InternshipSupport.WriteAsync(db, actor, [AppRoles.Admin], async () =>
    {
        InternshipSupport.Validate(form);
        InternshipSupport.Require(form.RegistrationStart > DateTime.MinValue && form.RegistrationEnd >= form.RegistrationStart &&
            form.Start > DateOnly.MinValue && form.End >= form.Start && DateOnly.FromDateTime(form.RegistrationEnd) <= form.End,
            "Lịch đăng ký/thực tập chưa hợp lệ. Hạn đăng ký phải nằm trước khi kết thúc đợt.");
        InternshipSupport.Require(await db.AcademicTerms.AnyAsync(t => t.TermId == form.TermId) &&
            await db.Departments.AnyAsync(d => d.DepartmentId == form.DepartmentId), "Khoa hoặc học kỳ không tồn tại.");
        var round = id == 0 ? new InternshipRound { Status = "Draft" } : await db.InternshipRounds.SingleOrDefaultAsync(r => r.InternshipRoundId == id);
        InternshipSupport.Require(round is not null, "Không tìm thấy đợt.", 404);
        if (id != 0)
        {
            InternshipSupport.Current(RoundVersion(round!,await RoundRevisionAsync(id)), form.Version);
            InternshipSupport.Require(round!.Status == "Draft", "Chỉ sửa lịch và phạm vi khi đợt còn là bản nháp.", 409);
        }
        round!.RoundName = form.Name.Trim(); round.TermId = form.TermId; round.DepartmentId = form.DepartmentId;
        round.RegistrationStart = InternshipSupport.Utc(form.RegistrationStart); round.RegistrationEnd = InternshipSupport.Utc(form.RegistrationEnd);
        round.InternshipStart = form.Start; round.InternshipEnd = form.End;
        if (id == 0) db.InternshipRounds.Add(round);
        await db.SaveChangesAsync();
        ManagementSupport.Log(db, actor.UserId, id == 0 ? "Internship.RoundCreated" : "Internship.RoundUpdated", "InternshipRound", round.InternshipRoundId);
        return round.InternshipRoundId;
    });
    public Task<int> SetStatusAsync(int id, InternshipDecisionForm form, InternshipActor actor) => InternshipSupport.WriteAsync(db, actor, [AppRoles.Admin], async () =>
    {
        InternshipSupport.Validate(form);
        var round = await db.InternshipRounds.SingleOrDefaultAsync(r => r.InternshipRoundId == id);
        InternshipSupport.Require(round is not null, "Không tìm thấy đợt.", 404);
        InternshipSupport.Current(RoundVersion(round!,await RoundRevisionAsync(id)), form.Version);
        InternshipSupport.Require((round!.Status, form.Decision) is ("Draft", "Open") or ("Open", "InProgress") or ("Open", "Closed") or ("InProgress", "Closed"), "Chuyển trạng thái đợt không hợp lệ.", 409);
        if (form.Decision == "Open")
        {
            InternshipSupport.Require(InternshipSupport.ValidSchedule(round), "Lịch đăng ký và thực tập không hợp lệ; cần sửa bản nháp trước khi mở đợt.");
            InternshipSupport.Require(await db.AcademicTerms.AnyAsync(t => t.TermId == round.TermId) &&
                await db.Departments.AnyAsync(d => d.DepartmentId == round.DepartmentId), "Khoa hoặc học kỳ không tồn tại.");
            InternshipSupport.Require(round.RegistrationEnd >= clock.GetUtcNow().UtcDateTime, "Không thể mở đợt đã hết hạn đăng ký.");
        }
        round.Status = form.Decision;
        if(form.Decision=="Open") await NotificationEvents.InternshipOpenedAsync(db,round,policy,clock.GetUtcNow().UtcDateTime);
        ManagementSupport.Log(db, actor.UserId, "Internship.RoundStatus", "InternshipRound", id, form.Decision);
        return id;
    });
}
