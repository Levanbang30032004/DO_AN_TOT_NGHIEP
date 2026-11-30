using DoAnTotNghiep.Models.Entities;
using Microsoft.EntityFrameworkCore;
namespace DoAnTotNghiep.Data;
public partial class DoAnDbContext
{
    public DbSet<DefenseCouncil> DefenseCouncils {get;set;}
    public DbSet<DefenseCouncilMember> DefenseCouncilMembers {get;set;}
    public DbSet<ThesisDefenseSchedule> ThesisDefenseSchedules {get;set;}
    public DbSet<ThesisEnterpriseAssignment> ThesisEnterpriseAssignments {get;set;}
    private void ConfigureGv07(ModelBuilder m)
    {
        m.Entity<Evaluation>().ToTable(t=>t.UseSqlOutputClause(false));
        if(!Stage3Enabled){m.Ignore<DefenseCouncil>();m.Ignore<DefenseCouncilMember>();m.Ignore<ThesisDefenseSchedule>();m.Ignore<ThesisEnterpriseAssignment>();m.Entity<Evaluation>().Ignore(e=>e.DefenseScheduleId).Ignore(e=>e.ThesisEnterpriseAssignmentId);return;}
        m.Entity<DefenseCouncil>(e=>{
            e.ToTable("DefenseCouncils",t=>t.UseSqlOutputClause(false));e.HasKey(x=>x.CouncilId);e.HasAlternateKey(x=>new{x.CouncilId,x.ThesisRoundId});
            e.Property(x=>x.CouncilName).HasMaxLength(150);e.Property(x=>x.Status).HasMaxLength(20).IsUnicode(false);e.Property(x=>x.ConflictRule).HasMaxLength(30).IsUnicode(false);
            e.Property(x=>x.SourceReference).HasMaxLength(300);e.Property(x=>x.CreatedAt).HasColumnType("datetime2(7)");e.Property(x=>x.RowVersion).IsRowVersion();
            e.HasOne(x=>x.Round).WithMany().HasForeignKey(x=>x.ThesisRoundId).OnDelete(DeleteBehavior.NoAction);e.HasOne<User>().WithMany().HasForeignKey(x=>x.CreatedByUserId).OnDelete(DeleteBehavior.NoAction);
        });
        m.Entity<DefenseCouncilMember>(e=>{
            e.ToTable("DefenseCouncilMembers",t=>t.UseSqlOutputClause(false));e.HasKey(x=>x.MemberId);e.Property(x=>x.RoleLabel).HasMaxLength(80);e.Property(x=>x.RowVersion).IsRowVersion();
            e.HasOne(x=>x.Council).WithMany(x=>x.Members).HasForeignKey(x=>x.CouncilId).OnDelete(DeleteBehavior.NoAction);e.HasOne(x=>x.Lecturer).WithMany().HasForeignKey(x=>x.LecturerId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x=>new{x.CouncilId,x.LecturerId}).IsUnique().HasFilter("[IsActive]=(1)");
        });
        m.Entity<ThesisDefenseSchedule>(e=>{
            e.ToTable("ThesisDefenseSchedules",t=>t.UseSqlOutputClause(false));e.HasKey(x=>x.ScheduleId);e.HasAlternateKey(x=>new{x.ScheduleId,x.GroupId});
            e.Property(x=>x.RoomCode).HasMaxLength(60);e.Property(x=>x.Location).HasMaxLength(300);e.Property(x=>x.Status).HasMaxLength(20).IsUnicode(false);e.Property(x=>x.RowVersion).IsRowVersion();
            e.Property(x=>x.StartUtc).HasColumnType("datetime2(7)");e.Property(x=>x.EndUtc).HasColumnType("datetime2(7)");e.Property(x=>x.ConfirmedAt).HasColumnType("datetime2(7)");e.Property(x=>x.PublishedAt).HasColumnType("datetime2(7)");
            e.HasOne(x=>x.Council).WithMany().HasForeignKey(x=>new{x.CouncilId,x.ThesisRoundId}).HasPrincipalKey(x=>new{x.CouncilId,x.ThesisRoundId}).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x=>x.Group).WithMany().HasForeignKey(x=>new{x.GroupId,x.ThesisRoundId}).HasPrincipalKey(x=>new{x.GroupId,x.ThesisRoundId}).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<User>().WithMany().HasForeignKey(x=>x.ConfirmedByUserId).OnDelete(DeleteBehavior.NoAction);e.HasIndex(x=>x.GroupId).IsUnique().HasFilter("[Status]<>'Cancelled'");
        });
        m.Entity<ThesisEnterpriseAssignment>(e=>{
            e.ToTable("ThesisEnterpriseAssignments",t=>t.UseSqlOutputClause(false));e.HasKey(x=>x.AssignmentId);e.Property(x=>x.SourceReference).HasMaxLength(300);e.Property(x=>x.Status).HasMaxLength(20).IsUnicode(false);e.Property(x=>x.RowVersion).IsRowVersion();e.Property(x=>x.ConfirmedAt).HasColumnType("datetime2(7)");
            e.HasOne(x=>x.StudentMember).WithMany().HasForeignKey(x=>x.GroupMemberId).OnDelete(DeleteBehavior.NoAction);e.HasOne(x=>x.Company).WithMany().HasForeignKey(x=>x.CompanyId).OnDelete(DeleteBehavior.NoAction);e.HasOne(x=>x.Employer).WithMany().HasForeignKey(x=>x.EmployerUserId).OnDelete(DeleteBehavior.NoAction);e.HasOne<User>().WithMany().HasForeignKey(x=>x.ConfirmedByUserId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x=>x.GroupMemberId).IsUnique().HasFilter("[Status]='Active'");
        });
        var ev=m.Entity<Evaluation>();ev.ToTable(t=>t.UseSqlOutputClause(false));
        ev.HasOne<ThesisDefenseSchedule>().WithMany().HasForeignKey(x=>new{x.DefenseScheduleId,x.ThesisGroupId}).HasPrincipalKey(x=>new{x.ScheduleId,x.GroupId}).OnDelete(DeleteBehavior.NoAction);
        ev.HasOne<ThesisEnterpriseAssignment>().WithMany().HasForeignKey(x=>x.ThesisEnterpriseAssignmentId).OnDelete(DeleteBehavior.NoAction);
        var index=ev.Metadata.GetIndexes().Single(i=>i.GetDatabaseName()=="UQ_Eval_ThesisStudent_ByEvaluator");ev.Metadata.RemoveIndex(index);
        ev.HasIndex(x=>new{x.ThesisGroupId,x.StudentId,x.EvaluatorUserId,x.TemplateId,x.DefenseScheduleId,x.ThesisEnterpriseAssignmentId,x.SupersedesEvaluationId},"UQ_Eval_ThesisStudent_ByEvaluator").IsUnique().HasFilter("([EvaluationTarget]='ThesisIndividual')");
    }
}
