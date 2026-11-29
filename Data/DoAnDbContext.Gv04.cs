using DoAnTotNghiep.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Data;

public partial class DoAnDbContext
{
    private void ConfigureGv04(ModelBuilder model)
    {
        if(!Stage3Enabled){
            model.Entity<Company>().Ignore(c=>c.EmployerUserId).Ignore(c=>c.PartnershipStatus).Ignore(c=>c.ContactEmail).Ignore(c=>c.ContactPhone);
            model.Entity<InternshipPosition>().Ignore(p=>p.AllocationEnabled).Ignore(p=>p.TargetMajorId).Ignore(p=>p.RowVersion);
            model.Entity<InternshipPlacement>().Ignore(p=>p.PositionId).Ignore(p=>p.CourseEnrollmentId).Ignore(p=>p.PlacementSource)
                .Ignore(p=>p.AllocatedByUserId).Ignore(p=>p.AllocatedAt).Ignore(p=>p.AllocationReason).Ignore(p=>p.EmployerDecision)
                .Ignore(p=>p.EmployerDecisionByUserId).Ignore(p=>p.EmployerDecisionAt).Ignore(p=>p.EmployerDecisionReason).Ignore(p=>p.RowVersion)
                .Ignore(p=>p.AllocationPosition).Ignore(p=>p.CourseEnrollment);
            return;
        }
        model.HasSequence<int>("GV04_CompanyKey").StartsAt(-1).IncrementsBy(-1).HasMin(-2147483648).HasMax(-1);
        model.Entity<Company>(e=>{
            e.Property(c=>c.CompanyId).HasDefaultValueSql("NEXT VALUE FOR dbo.GV04_CompanyKey").ValueGeneratedOnAdd();
            e.Property(c=>c.PartnershipStatus).HasMaxLength(12).IsUnicode(false).HasDefaultValue("None");
            e.Property(c=>c.ContactEmail).HasMaxLength(150);e.Property(c=>c.ContactPhone).HasMaxLength(20).IsUnicode(false);
            e.HasOne(c=>c.CompanyNavigation).WithOne(u=>u.CompanyCompanyNavigation).HasForeignKey<Company>(c=>c.EmployerUserId).IsRequired(false).HasConstraintName("FK_GV04_Company_Employer");
            e.HasIndex(c=>c.EmployerUserId).IsUnique().HasFilter("[EmployerUserId] IS NOT NULL").HasDatabaseName("UX_GV04_Company_Employer");
        });
        model.Entity<InternshipPosition>(e=>{
            e.ToTable(t=>t.UseSqlOutputClause(false));e.Property(p=>p.AllocationEnabled).HasDefaultValue(false);
            e.Property(p=>p.RowVersion).IsRowVersion();e.HasOne<Major>().WithMany().HasForeignKey(p=>p.TargetMajorId).OnDelete(DeleteBehavior.NoAction);
        });
        model.Entity<InternshipPlacement>(e=>{
            e.ToTable(t=>t.UseSqlOutputClause(false));e.Property(p=>p.RowVersion).IsRowVersion();
            e.Property(p=>p.PlacementSource).HasMaxLength(16).IsUnicode(false);e.Property(p=>p.EmployerDecision).HasMaxLength(12).IsUnicode(false);
            e.Property(p=>p.AllocationReason).HasMaxLength(500);e.Property(p=>p.EmployerDecisionReason).HasMaxLength(500);
            e.Property(p=>p.AllocatedAt).HasColumnType("datetime2(7)");e.Property(p=>p.EmployerDecisionAt).HasColumnType("datetime2(7)");
            e.HasOne(p=>p.AllocationPosition).WithMany().HasForeignKey(p=>p.PositionId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(p=>p.CourseEnrollment).WithMany().HasForeignKey(p=>p.CourseEnrollmentId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<User>().WithMany().HasForeignKey(p=>p.AllocatedByUserId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<User>().WithMany().HasForeignKey(p=>p.EmployerDecisionByUserId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(p=>new{p.InternshipRoundId,p.StudentId},"UQ_Student_InternshipRound").IsUnique().HasFilter("[Status]<>'Dropped'").HasDatabaseName("UX_GV04_Placement_Effective");
            e.HasIndex(p=>new{p.PositionId,p.Status}).HasDatabaseName("IX_GV04_Placement_Position");
        });
    }
}
