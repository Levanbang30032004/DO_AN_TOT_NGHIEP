using DoAnTotNghiep.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace DoAnTotNghiep.Data;

public sealed class Stage3SchemaState(bool enabled = false)
{
    public bool Enabled { get; internal set; } = enabled;
    public bool SelfFoundTrialEnabled { get; internal set; }
}
public sealed class Stage3ModelCacheKeyFactory : IModelCacheKeyFactory
{
    public object Create(DbContext context, bool designTime) =>
        (context.GetType(), (context as DoAnDbContext)?.Stage3Enabled == true,
            (context as DoAnDbContext)?.SelfFoundTrialEnabled == true, designTime);
}
public partial class DoAnDbContext
{
    public bool Stage3Enabled { get; }
    public bool SelfFoundTrialEnabled { get; }
    public DbSet<TrainingCohort> TrainingCohorts {get;set;}
    public DbSet<TrainingProgramVersion> TrainingProgramVersions {get;set;}
    public DbSet<RoundTrainingScope> RoundTrainingScopes {get;set;}
    public DbSet<CourseEnrollmentBatch> CourseEnrollmentBatches {get;set;}
    public DbSet<CourseEnrollment> CourseEnrollments {get;set;}
    public DbSet<RoundLecturerQuota> RoundLecturerQuotas {get;set;}
    protected override void OnConfiguring(DbContextOptionsBuilder builder) => builder.ReplaceService<IModelCacheKeyFactory, Stage3ModelCacheKeyFactory>();
    private void ConfigureStage3(ModelBuilder model)
    {
        // Compatibility release also supports legacy writes while Stage 3 stays disabled.
        model.Entity<Student>().ToTable(t=>t.UseSqlOutputClause(false));
        model.Entity<Class>().ToTable(t=>t.UseSqlOutputClause(false));
        model.Entity<Major>().ToTable(t=>t.UseSqlOutputClause(false));
        model.Entity<InternshipRound>().ToTable(t=>t.UseSqlOutputClause(false));
        model.Entity<ThesisRound>().ToTable(t=>t.UseSqlOutputClause(false));
        model.Entity<InternshipPlacement>().ToTable(t=>t.UseSqlOutputClause(false));
        model.Entity<ThesisGroup>().ToTable(t=>t.UseSqlOutputClause(false));
        model.Entity<ThesisGroupMember>().ToTable(t=>t.UseSqlOutputClause(false));
        ConfigureGv04(model);
        ConfigureGv05(model);
        ConfigureGv06(model);
        ConfigureGv07(model);
        if (!Stage3Enabled)
        {
            model.Ignore<TrainingCohort>(); model.Ignore<TrainingProgramVersion>(); model.Ignore<RoundTrainingScope>();
            model.Ignore<CourseEnrollmentBatch>(); model.Ignore<CourseEnrollment>();
            model.Ignore<RoundLecturerQuota>();
            model.Entity<Student>().Ignore(s=>s.TrainingProgramVersionId).Ignore(s=>s.TrainingProgramVersion);
            return;
        }
        model.Entity<Student>().HasOne(s=>s.TrainingProgramVersion).WithMany().HasForeignKey(s=>s.TrainingProgramVersionId).OnDelete(DeleteBehavior.NoAction);
        model.Entity<RoundLecturerQuota>(e=>{
            e.ToTable("RoundLecturerQuotas",t=>t.UseSqlOutputClause(false)); e.HasKey(x=>x.QuotaId);
            e.Property(x=>x.RowVersion).IsRowVersion(); e.Property(x=>x.UpdatedAt).HasColumnType("datetime2(7)");
            e.Property(x=>x.DemoCourseReference).HasMaxLength(200);
            e.HasOne<Department>().WithMany().HasForeignKey(x=>x.DemoDepartmentId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x=>x.Lecturer).WithMany().HasForeignKey(x=>x.LecturerId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<InternshipRound>().WithMany().HasForeignKey(x=>x.InternshipRoundId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<ThesisRound>().WithMany().HasForeignKey(x=>x.ThesisRoundId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<User>().WithMany().HasForeignKey(x=>x.UpdatedByUserId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x=>new{x.InternshipRoundId,x.LecturerId}).IsUnique().HasFilter("[InternshipRoundId] IS NOT NULL");
            e.HasIndex(x=>new{x.ThesisRoundId,x.LecturerId}).IsUnique().HasFilter("[ThesisRoundId] IS NOT NULL");
            e.HasIndex(x=>new{x.DemoCourseReference,x.LecturerId}).IsUnique().HasFilter("[DemoCourseReference] IS NOT NULL");
        });
        model.Entity<Student>().HasIndex(s=>s.TrainingProgramVersionId).HasDatabaseName("IX_Students_TrainingProgram").HasFilter("[TrainingProgramVersionId] IS NOT NULL");
        model.Entity<TrainingCohort>(e=> {
            e.ToTable("TrainingCohorts",t=>t.UseSqlOutputClause(false)); e.HasKey(x=>x.CohortId);
            e.Property(x=>x.CohortCode).HasMaxLength(20).IsUnicode(false); e.HasIndex(x=>x.CohortCode).IsUnique();
            e.Property(x=>x.CohortName).HasMaxLength(100); e.Property(x=>x.RowVersion).IsRowVersion();
            e.Property(x=>x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()"); e.Property(x=>x.IsActive).ValueGeneratedNever();
            e.HasOne<User>().WithMany().HasForeignKey(x=>x.CreatedByUserId).OnDelete(DeleteBehavior.NoAction);
        });
        model.Entity<TrainingProgramVersion>(e=> {
            e.ToTable("TrainingProgramVersions",t=>t.UseSqlOutputClause(false)); e.HasKey(x=>x.ProgramVersionId);
            e.Property(x=>x.ProgramCode).HasMaxLength(30).IsUnicode(false); e.Property(x=>x.ProgramName).HasMaxLength(200);
            e.Property(x=>x.Status).HasMaxLength(12).IsUnicode(false); e.Property(x=>x.SourceReference).HasMaxLength(300);
            e.Property(x=>x.InternshipCredits).HasPrecision(5,2); e.Property(x=>x.ThesisCredits).HasPrecision(5,2);
            e.Property(x=>x.TotalCredits).HasPrecision(6,2).HasComputedColumnSql("CONVERT(decimal(6,2), InternshipCredits + ThesisCredits)",stored:true);
            e.Property(x=>x.RowVersion).IsRowVersion(); e.Property(x=>x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x=>new{x.CohortId,x.MajorId,x.ProgramCode,x.VersionNumber}).IsUnique();
            e.HasOne(x=>x.Cohort).WithMany().HasForeignKey(x=>x.CohortId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x=>x.Major).WithMany().HasForeignKey(x=>x.MajorId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<User>().WithMany().HasForeignKey(x=>x.CreatedByUserId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<User>().WithMany().HasForeignKey(x=>x.ApprovedByUserId).OnDelete(DeleteBehavior.NoAction);
        });
        model.Entity<RoundTrainingScope>(e=> {
            e.ToTable("RoundTrainingScopes",t=>t.UseSqlOutputClause(false)); e.HasKey(x=>x.ScopeId);
            e.Property(x=>x.SourceReference).HasMaxLength(300); e.Property(x=>x.RowVersion).IsRowVersion();
            e.HasOne(x=>x.ProgramVersion).WithMany().HasForeignKey(x=>x.ProgramVersionId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x=>x.InternshipRound).WithMany().HasForeignKey(x=>x.InternshipRoundId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x=>x.ThesisRound).WithMany().HasForeignKey(x=>x.ThesisRoundId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<User>().WithMany().HasForeignKey(x=>x.ApprovedByUserId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x=>new{x.InternshipRoundId,x.ProgramVersionId}).IsUnique().HasFilter("[InternshipRoundId] IS NOT NULL");
            e.HasIndex(x=>new{x.ThesisRoundId,x.ProgramVersionId}).IsUnique().HasFilter("[ThesisRoundId] IS NOT NULL");
            // SQL also enforces two nullable composite candidate keys. Do not make their nullable columns required EF alternate keys.
            e.HasIndex(x=>new{x.ScopeId,x.InternshipRoundId}).IsUnique().HasFilter(null);
            e.HasIndex(x=>new{x.ScopeId,x.ThesisRoundId}).IsUnique().HasFilter(null);
        });
        model.Entity<CourseEnrollmentBatch>(e=> {
            e.ToTable("CourseEnrollmentBatches",t=>t.UseSqlOutputClause(false)); e.HasKey(x=>x.BatchId);
            e.Property(x=>x.CreationTransactionId).HasDefaultValueSql("CURRENT_TRANSACTION_ID()").ValueGeneratedOnAdd();
            e.Property(x=>x.InputKind).HasMaxLength(10).IsUnicode(false); e.Property(x=>x.SourceReference).HasMaxLength(300);
            e.Property(x=>x.SourceHash).HasMaxLength(32); e.Property(x=>x.ReferenceFingerprint).HasMaxLength(32);
            e.HasIndex(x=>x.ConfirmationKey).IsUnique(); e.HasIndex(x=>new{x.ScopeId,x.SourceHash}).IsUnique();
            e.HasAlternateKey(x=>new{x.BatchId,x.ScopeId});
            e.HasOne(x=>x.Scope).WithMany().HasForeignKey(x=>x.ScopeId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<User>().WithMany().HasForeignKey(x=>x.ReceivedByUserId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<User>().WithMany().HasForeignKey(x=>x.ConfirmedByUserId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x=>new{x.ScopeId,x.ConfirmedAt,x.BatchId});
        });
        model.Entity<CourseEnrollment>(e=> {
            e.ToTable("CourseEnrollments",t=>t.UseSqlOutputClause(false)); e.HasKey(x=>x.EnrollmentId);
            e.Property(x=>x.RegistrationStatus).HasMaxLength(12).IsUnicode(false); e.Property(x=>x.RowVersion).IsRowVersion();
            e.Property(x=>x.AssignmentSource).HasMaxLength(12).IsUnicode(false);
            e.Property(x=>x.AssignmentReason).HasMaxLength(500); e.Property(x=>x.AssignmentReference).HasMaxLength(300);
            e.Property(x=>x.AssignedAt).HasColumnType("datetime2(7)");
            e.HasOne(x=>x.SupervisorLecturer).WithMany().HasForeignKey(x=>x.SupervisorLecturerId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<User>().WithMany().HasForeignKey(x=>x.AssignedByUserId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x=>x.Student).WithMany().HasForeignKey(x=>x.StudentId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x=>x.Batch).WithMany().HasForeignKey(x=>new{x.BatchId,x.ScopeId}).HasPrincipalKey(x=>new{x.BatchId,x.ScopeId}).OnDelete(DeleteBehavior.NoAction);
            // Navigation uses the non-null scope PK. Both stronger module+scope composite FKs remain enforced by the verified SQL schema.
            e.HasOne(x=>x.Scope).WithMany().HasForeignKey(x=>x.ScopeId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<InternshipRound>().WithMany().HasForeignKey(x=>x.InternshipRoundId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<ThesisRound>().WithMany().HasForeignKey(x=>x.ThesisRoundId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x=>new{x.StudentId,x.InternshipRoundId}).IsUnique().HasFilter("[InternshipRoundId] IS NOT NULL");
            e.HasIndex(x=>new{x.StudentId,x.ThesisRoundId}).IsUnique().HasFilter("[ThesisRoundId] IS NOT NULL");
            e.HasIndex(x=>new{x.ScopeId,x.RegistrationStatus,x.StudentId}); e.HasIndex(x=>new{x.BatchId,x.EnrollmentId});
        });
    }
}
