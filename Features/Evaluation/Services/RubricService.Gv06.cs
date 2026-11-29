using System.Text.Json;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Evaluation.Services;
public sealed partial class RubricService
{
    private sealed record RubricMetadata(string? Source,string? Guidance,bool Reference,int? Previous,int Revision);
    internal async Task<RubricDetails> DetailsAsyncForEvaluation(RubricTemplate template)
    {
        var key=template.TemplateId.ToString();
        var json=await db.AuditLogs.AsNoTracking().Where(l=>l.EntityName=="RubricTemplate"&&l.EntityId==key&&l.ActionType=="GV06.RubricMetadata").OrderByDescending(l=>l.LogId).Select(l=>l.DetailDescription).FirstOrDefaultAsync();
        var metadata=json==null?null:JsonSerializer.Deserialize<RubricMetadata>(json);
        return new(template.TemplateId,template.TemplateName,template.ModuleType,template.EvaluatorType,template.IsActive,await db.Evaluations.AnyAsync(e=>e.TemplateId==template.TemplateId),
            await GradingRules.VersionAsync(db,template),GradingRules.Rows(template)){SourceReference=metadata?.Source,Guidance=metadata?.Guidance,IsReference=metadata?.Reference??false,Revision=metadata?.Revision??1};
    }
    public async Task<RubricTemplateForm> CopyAsync(int id,GradingActor actor)
    {
        var d=await DetailsAsync(id,actor);
        return new(){TemplateName=d.Name+" · v"+(d.Revision+1),ModuleType=d.Module,EvaluatorType=d.EvaluatorType,PreviousTemplateId=id,
            IsActive=false,SourceReference=d.SourceReference,Guidance=d.Guidance,IsReference=d.IsReference,
            Criteria=d.Criteria.Select(c=>new RubricCriterionForm{CriteriaName=c.Name,MaxScore=c.MaxScore,WeightPercent=c.Weight,OrderIndex=c.Order}).ToList()};
    }
}
