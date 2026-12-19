using DoAnTotNghiep.Features.Internship.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Data;

public partial class DoAnDbContext
{
    public DbSet<SelfFoundRequest> SelfFoundInternshipRequests => Set<SelfFoundRequest>();
    public DbSet<SelfFoundEvent> SelfFoundInternshipEvents => Set<SelfFoundEvent>();

    private void ConfigureSelfFoundInternship(ModelBuilder model)
    {
        if (!SelfFoundTrialEnabled)
        {
            model.Ignore<SelfFoundRequest>();
            model.Ignore<SelfFoundEvent>();
            return;
        }
        model.Entity<SelfFoundRequest>(request =>
        {
            request.ToTable("SelfFoundInternshipRequests", "dbo");
            request.Property(r => r.Version).IsRowVersion();
            request.Property(r => r.Status).IsUnicode(false).HasMaxLength(20);
            request.Property(r => r.MentorPhone).IsUnicode(false);
        });
        model.Entity<SelfFoundEvent>(entry =>
        {
            entry.ToTable("SelfFoundInternshipEvents", "dbo");
            entry.Property(e => e.Kind).IsUnicode(false).HasMaxLength(24);
        });
    }
}
