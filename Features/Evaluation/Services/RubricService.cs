using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using System.Data;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Evaluation.Services;

public sealed partial class RubricService(DoAnDbContext db, TimeProvider clock)
{
    private Task Authorize(GradingActor actor) => GradingRules.AuthorizeAsync(db, actor, AppRoles.Admin);
    public async Task<RubricPage> ListAsync(GradingActor actor, string? search, int page)
    {
        await Authorize(actor); search = ManagementSupport.Clean(search); if (search?.Length > 150) search = search[..150];
        var query = db.RubricTemplates.AsNoTracking();
        if (search is not null) query = query.Where(t => t.TemplateName.Contains(search));
        var total = await query.CountAsync(); page = Math.Clamp(page, 1, Math.Max(1, total == 0 ? 1 : (total - 1) / 20 + 1));
        var rows = await query.OrderByDescending(t => t.TemplateId).Skip((page - 1) * 20).Take(20).Select(t =>
            new RubricRow(t.TemplateId, t.TemplateName, t.ModuleType, t.EvaluatorType, t.IsActive, t.RubricCriteria.Count, t.Evaluations.Any())).ToListAsync();
        return new(rows, total, page, search);
    }
    public async Task<RubricDetails> DetailsAsync(int id, GradingActor actor)
    {
        await Authorize(actor); var template = await GradingRules.TemplateAsync(db, id);
        return await DetailsAsyncForEvaluation(template);
    }
    public async Task<RubricTemplateForm> EditAsync(int id, GradingActor actor)
    {
        var detail = await DetailsAsync(id, actor);
        GradingRules.Require(!detail.Used, "Mẫu đã có phiếu đánh giá, chỉ được xem hoặc bật/tắt; không sửa nội dung/tiêu chí.", 409);
        return new() { Id = id, Version = detail.Version, TemplateName = detail.Name, ModuleType = detail.Module, EvaluatorType = detail.EvaluatorType,
            IsActive = detail.Active, SourceReference=detail.SourceReference,Guidance=detail.Guidance,IsReference=detail.IsReference,
            Criteria = detail.Criteria.Select(c => new RubricCriterionForm { CriteriaId = c.Id, CriteriaName = c.Name, MaxScore = c.MaxScore, WeightPercent = c.Weight, OrderIndex = c.Order }).ToList() };
    }
    public async Task<int> SaveAsync(int id, RubricTemplateForm form, GradingActor actor)
    {
        await Authorize(actor); GradingRules.Validate(form);
        GradingRules.Require(GradingRules.Pair(form.ModuleType, form.EvaluatorType), "Loại người đánh giá không phù hợp với học phần.");
        GradingRules.Require(!string.IsNullOrWhiteSpace(form.TemplateName), "Nhập tên mẫu đánh giá.");
        foreach (var criterion in form.Criteria) GradingRules.Validate(criterion);
        GradingRules.ValidateCriteria(form.Criteria.Select(c => new RubricCriterionRow(c.CriteriaId, c.CriteriaName, c.MaxScore, c.WeightPercent, c.OrderIndex)));
        GradingRules.Require(form.Criteria.Where(c => c.CriteriaId != 0).Select(c => c.CriteriaId).Distinct().Count() == form.Criteria.Count(c => c.CriteriaId != 0), "Tiêu chí bị trùng ID.");
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (db.Database.IsSqlServer()) await ManagementSupport.LockAsync(db);
        await GradingRules.LockTemplateAsync(db, id); await Authorize(actor);
        var template = id == 0 ? new RubricTemplate() : await GradingRules.TemplateAsync(db, id, tracking: true);
        var wasActive = template.IsActive;
        if (id != 0)
        {
            GradingRules.Current(form.Version, await GradingRules.VersionAsync(db, template));
            GradingRules.Require(!await db.Evaluations.AnyAsync(e => e.TemplateId == id), "Mẫu đã được sử dụng, không được sửa tiêu chí hoặc trọng số.", 409);
        }
        var existingIds = template.RubricCriteria.Select(c => c.CriteriaId).ToHashSet();
        if(form.PreviousTemplateId.HasValue)GradingRules.Require(id==0&&await db.RubricTemplates.AnyAsync(t=>t.TemplateId==form.PreviousTemplateId&&t.ModuleType==form.ModuleType&&t.EvaluatorType==form.EvaluatorType),"Mẫu phiên bản trước không khớp học phần/người đánh giá.");
        GradingRules.Require(form.Criteria.All(c => c.CriteriaId == 0 || existingIds.Contains(c.CriteriaId)), "Tiêu chí không thuộc mẫu đánh giá này.");
        var name = form.TemplateName.Trim();
        GradingRules.Require(!await db.RubricTemplates.AnyAsync(t => t.TemplateId != id && t.TemplateName == name && t.ModuleType == form.ModuleType && t.EvaluatorType == form.EvaluatorType), "Đã có mẫu cùng tên và loại đánh giá.", 409);
        foreach (var removed in template.RubricCriteria.Where(c => !form.Criteria.Any(f => f.CriteriaId == c.CriteriaId)).ToArray()) db.RubricCriteria.Remove(removed);
        foreach (var item in form.Criteria)
        {
            var criterion = item.CriteriaId == 0 ? new RubricCriterion() : template.RubricCriteria.Single(c => c.CriteriaId == item.CriteriaId);
            criterion.CriteriaName = item.CriteriaName.Trim(); criterion.MaxScore = item.MaxScore; criterion.WeightPercent = item.WeightPercent; criterion.OrderIndex = item.OrderIndex;
            if (item.CriteriaId == 0) template.RubricCriteria.Add(criterion);
        }
        template.TemplateName = name; template.ModuleType = form.ModuleType; template.EvaluatorType = form.EvaluatorType; template.IsActive = form.IsActive;
        if (id == 0) db.RubricTemplates.Add(template);
        await db.SaveChangesAsync();
        if(template.IsActive && (id==0 || !wasActive)) await NotificationEvents.RubricAvailableAsync(db,template,clock.GetUtcNow().UtcDateTime);
        GradingRules.Log(db, clock, actor, id == 0 ? "Rubric.Created" : "Rubric.Updated", "RubricTemplate", template.TemplateId, "Lưu mẫu/tiêu chí; tổng trọng số 100%.");
        var prior=form.PreviousTemplateId.HasValue?await DetailsAsync(form.PreviousTemplateId.Value,actor):null;
        var current=id==0?null:await DetailsAsync(template.TemplateId,actor);
        GradingRules.Log(db,clock,actor,"GV06.RubricMetadata","RubricTemplate",template.TemplateId,System.Text.Json.JsonSerializer.Serialize(
            new RubricMetadata(form.SourceReference?.Trim(),form.Guidance?.Trim(),form.IsReference,form.PreviousTemplateId,(prior?.Revision??current?.Revision??0)+1)));
        await db.SaveChangesAsync(); await transaction.CommitAsync(); return template.TemplateId;
    }
    public async Task SetActiveAsync(int id, RubricActivationForm form, GradingActor actor)
    {
        await Authorize(actor); GradingRules.Validate(form);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await GradingRules.LockTemplateAsync(db, id); await Authorize(actor);
        var template = await GradingRules.TemplateAsync(db, id, tracking: true);
        GradingRules.Current(form.Version, await GradingRules.VersionAsync(db, template));
        GradingRules.Require(template.IsActive != form.IsActive, "Trạng thái mẫu đã được thay đổi. Vui lòng tải lại.", 409);
        if (form.IsActive) { GradingRules.Require(GradingRules.Pair(template.ModuleType, template.EvaluatorType), "Mẫu có loại đánh giá không phù hợp."); GradingRules.ValidateCriteria(GradingRules.Rows(template)); }
        template.IsActive = form.IsActive;
        if(form.IsActive) await NotificationEvents.RubricAvailableAsync(db,template,clock.GetUtcNow().UtcDateTime);
        GradingRules.Log(db, clock, actor, "Rubric.ActivationChanged", "RubricTemplate", id, form.IsActive ? "Bật mẫu đánh giá." : "Tắt mẫu đánh giá; giữ nguyên phiếu đã lưu.");
        await db.SaveChangesAsync(); await transaction.CommitAsync();
    }
}
