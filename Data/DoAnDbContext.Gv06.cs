using DoAnTotNghiep.Models.Entities;
using Microsoft.EntityFrameworkCore;
namespace DoAnTotNghiep.Data;
public partial class DoAnDbContext
{
    private void ConfigureGv06(ModelBuilder model)
    {
        var e=model.Entity<Evaluation>();
        if(!Stage3Enabled){e.Ignore(x=>x.EvidenceFileUrl).Ignore(x=>x.SupersedesEvaluationId);return;}
        e.Property(x=>x.EvidenceFileUrl).HasMaxLength(500);
        var old=e.Metadata.GetIndexes().SingleOrDefault(i=>i.GetDatabaseName()=="UQ_Eval_Internship_ByEvaluator");
        if(old!=null)e.Metadata.RemoveIndex(old);
        e.HasIndex(x=>new{x.InternshipPlacementId,x.EvaluatorUserId,x.TemplateId,x.SupersedesEvaluationId},"UQ_Eval_Internship_ByEvaluator").IsUnique().HasFilter("([EvaluationTarget]='InternshipStudent')");
        e.HasOne<Evaluation>().WithMany().HasForeignKey(x=>x.SupersedesEvaluationId).OnDelete(DeleteBehavior.NoAction);
        e.HasIndex(x=>x.SupersedesEvaluationId).IsUnique().HasFilter("[SupersedesEvaluationId] IS NOT NULL").HasDatabaseName("UX_GV06_Evaluation_Previous");
    }
}
