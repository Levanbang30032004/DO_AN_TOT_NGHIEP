using System;
using System.Collections.Generic;
using DoAnTotNghiep.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Data;

public partial class DoAnDbContext : DbContext
{
    public DoAnDbContext(DbContextOptions<DoAnDbContext> options, Stage3SchemaState? stage3 = null)
        : base(options)
    {
        Stage3Enabled = stage3?.Enabled == true;
        SelfFoundTrialEnabled = stage3?.SelfFoundTrialEnabled == true;
    }

    public virtual DbSet<AcademicTerm> AcademicTerms { get; set; }

    public virtual DbSet<AuditLog> AuditLogs { get; set; }

    public virtual DbSet<Class> Classes { get; set; }

    public virtual DbSet<Company> Companies { get; set; }

    public virtual DbSet<Department> Departments { get; set; }

    public virtual DbSet<Evaluation> Evaluations { get; set; }

    public virtual DbSet<EvaluationScore> EvaluationScores { get; set; }

    public virtual DbSet<InternshipApplication> InternshipApplications { get; set; }

    public virtual DbSet<InternshipDiary> InternshipDiaries { get; set; }

    public virtual DbSet<InternshipPlacement> InternshipPlacements { get; set; }

    public virtual DbSet<InternshipPosition> InternshipPositions { get; set; }

    public virtual DbSet<InternshipReport> InternshipReports { get; set; }

    public virtual DbSet<InternshipRound> InternshipRounds { get; set; }

    public virtual DbSet<Lecturer> Lecturers { get; set; }

    public virtual DbSet<Major> Majors { get; set; }

    public virtual DbSet<Notification> Notifications { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<RubricCriterion> RubricCriteria { get; set; }

    public virtual DbSet<RubricTemplate> RubricTemplates { get; set; }

    public virtual DbSet<Student> Students { get; set; }

    public virtual DbSet<SubmissionFeedback> SubmissionFeedbacks { get; set; }

    public virtual DbSet<ThesisGroup> ThesisGroups { get; set; }

    public virtual DbSet<ThesisGroupMember> ThesisGroupMembers { get; set; }

    public virtual DbSet<ThesisMilestone> ThesisMilestones { get; set; }

    public virtual DbSet<ThesisRegistration> ThesisRegistrations { get; set; }

    public virtual DbSet<ThesisRound> ThesisRounds { get; set; }

    public virtual DbSet<ThesisSubmission> ThesisSubmissions { get; set; }

    public virtual DbSet<ThesisTopic> ThesisTopics { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<UserRole> UserRoles { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AcademicTerm>(entity =>
        {
            entity.HasKey(e => e.TermId).HasName("PK__Academic__410A21A5E209E49E");

            entity.HasIndex(e => e.IsCurrent, "UQ_AcademicTerms_OneCurrent")
                .IsUnique()
                .HasFilter("([IsCurrent]=(1))");

            entity.HasIndex(e => new { e.AcademicYear, e.Semester }, "UQ_AcademicYear_Semester").IsUnique();

            entity.Property(e => e.AcademicYear)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.TermName).HasMaxLength(100);
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(e => e.LogId).HasName("PK__AuditLog__5E54864898337FA4");

            entity.Property(e => e.ActionType)
                .HasMaxLength(100)
                .IsUnicode(false);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.EntityId)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.EntityName)
                .HasMaxLength(100)
                .IsUnicode(false);

            entity.HasOne(d => d.ActorUser).WithMany(p => p.AuditLogs)
                .HasForeignKey(d => d.ActorUserId)
                .HasConstraintName("FK__AuditLogs__Actor__10216507");
        });

        modelBuilder.Entity<Class>(entity =>
        {
            entity.HasKey(e => e.ClassId).HasName("PK__Classes__CB1927C0179AF0B3");

            entity.HasIndex(e => e.ClassName, "UQ__Classes__F8BF561B72C1999B").IsUnique();

            entity.Property(e => e.ClassName)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.CohortYear)
                .HasMaxLength(20)
                .IsUnicode(false);

            entity.HasOne(d => d.Major).WithMany(p => p.Classes)
                .HasForeignKey(d => d.MajorId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Classes__MajorId__3F466844");
        });

        modelBuilder.Entity<Company>(entity =>
        {
            entity.HasKey(e => e.CompanyId).HasName("PK__Companie__2D971CACF8A67B73");

            entity.Property(e => e.CompanyId).ValueGeneratedNever();
            entity.Property(e => e.Address).HasMaxLength(300);
            entity.Property(e => e.CompanyName).HasMaxLength(200);
            entity.Property(e => e.ContactPerson).HasMaxLength(100);
            entity.Property(e => e.ContactPosition).HasMaxLength(100);
            entity.Property(e => e.Industry).HasMaxLength(150);
            entity.Property(e => e.TaxCode)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.VerificationStatus)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasDefaultValue("Pending");
            entity.Property(e => e.Website)
                .HasMaxLength(200)
                .IsUnicode(false);

            entity.HasOne(d => d.CompanyNavigation).WithOne(p => p.CompanyCompanyNavigation)
                .HasForeignKey<Company>(d => d.CompanyId)
                .HasConstraintName("FK__Companies__Compa__6477ECF3");

            entity.HasOne(d => d.VerifiedByUser).WithMany(p => p.CompanyVerifiedByUsers)
                .HasForeignKey(d => d.VerifiedByUserId)
                .HasConstraintName("FK_Companies_VerifiedByUser");
        });

        modelBuilder.Entity<Department>(entity =>
        {
            entity.HasKey(e => e.DepartmentId).HasName("PK__Departme__B2079BEDD18F5A99");

            entity.HasIndex(e => e.DepartmentCode, "UQ__Departme__6EA8896D7742D6F9").IsUnique();

            entity.Property(e => e.DepartmentCode)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.DepartmentName).HasMaxLength(150);
            entity.Property(e => e.Description).HasMaxLength(500);
        });

        modelBuilder.Entity<Evaluation>(entity =>
        {
            entity.HasKey(e => e.EvaluationId).HasName("PK__Evaluati__36AE68F324029918");

            entity.HasIndex(e => new { e.InternshipPlacementId, e.EvaluatorUserId, e.TemplateId }, "UQ_Eval_Internship_ByEvaluator")
                .IsUnique()
                .HasFilter("([EvaluationTarget]='InternshipStudent')");

            entity.HasIndex(e => new { e.ThesisGroupId, e.EvaluatorUserId, e.TemplateId }, "UQ_Eval_ThesisGroup_ByEvaluator")
                .IsUnique()
                .HasFilter("([EvaluationTarget]='ThesisGroup')");

            entity.HasIndex(e => new { e.ThesisGroupId, e.StudentId, e.EvaluatorUserId, e.TemplateId }, "UQ_Eval_ThesisStudent_ByEvaluator")
                .IsUnique()
                .HasFilter("([EvaluationTarget]='ThesisIndividual')");

            entity.HasIndex(e => new { e.EvaluationId, e.TemplateId }, "UQ_Evaluation_Template").IsUnique();

            entity.Property(e => e.EvaluatedAt).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.EvaluationTarget)
                .HasMaxLength(30)
                .IsUnicode(false);
            entity.Property(e => e.TotalScore).HasColumnType("decimal(4, 2)");

            entity.HasOne(d => d.EvaluatorUser).WithMany(p => p.Evaluations)
                .HasForeignKey(d => d.EvaluatorUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Evaluatio__Evalu__7C1A6C5A");

            entity.HasOne(d => d.InternshipPlacement).WithMany(p => p.Evaluations)
                .HasForeignKey(d => d.InternshipPlacementId)
                .HasConstraintName("FK__Evaluatio__Inter__7E02B4CC");

            entity.HasOne(d => d.Student).WithMany(p => p.Evaluations)
                .HasForeignKey(d => d.StudentId)
                .HasConstraintName("FK__Evaluatio__Stude__7FEAFD3E");

            entity.HasOne(d => d.Template).WithMany(p => p.Evaluations)
                .HasForeignKey(d => d.TemplateId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Evaluatio__Templ__7B264821");

            entity.HasOne(d => d.ThesisGroup).WithMany(p => p.Evaluations)
                .HasForeignKey(d => d.ThesisGroupId)
                .HasConstraintName("FK__Evaluatio__Thesi__7EF6D905");
        });

        modelBuilder.Entity<EvaluationScore>(entity =>
        {
            entity.HasKey(e => e.ScoreId).HasName("PK__Evaluati__7DD229D1C5D6FFB7");

            entity.HasIndex(e => new { e.EvaluationId, e.CriteriaId }, "UQ_Evaluation_Criteria").IsUnique();

            entity.Property(e => e.Note).HasMaxLength(300);
            entity.Property(e => e.Score).HasColumnType("decimal(4, 2)");

            entity.HasOne(d => d.RubricCriterion).WithMany(p => p.EvaluationScores)
                .HasPrincipalKey(p => new { p.CriteriaId, p.TemplateId })
                .HasForeignKey(d => new { d.CriteriaId, d.TemplateId })
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Scores_Criteria_Template");

            entity.HasOne(d => d.Evaluation).WithMany(p => p.EvaluationScores)
                .HasPrincipalKey(p => new { p.EvaluationId, p.TemplateId })
                .HasForeignKey(d => new { d.EvaluationId, d.TemplateId })
                .HasConstraintName("FK_Scores_Evaluation_Template");
        });

        modelBuilder.Entity<InternshipApplication>(entity =>
        {
            entity.HasKey(e => e.ApplicationId).HasName("PK__Internsh__C93A4C992D5F5759");

            entity.HasIndex(e => new { e.PositionId, e.StudentId }, "UQ_InternshipApp").IsUnique();

            entity.Property(e => e.AppliedAt).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.CvFileUrl)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.EmployerNote).HasMaxLength(500);
            entity.Property(e => e.Status)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasDefaultValue("Pending");

            entity.HasOne(d => d.Position).WithMany(p => p.InternshipApplications)
                .HasForeignKey(d => d.PositionId)
                .HasConstraintName("FK__Internshi__Posit__7A672E12");

            entity.HasOne(d => d.Student).WithMany(p => p.InternshipApplications)
                .HasForeignKey(d => d.StudentId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Internshi__Stude__7B5B524B");
        });

        modelBuilder.Entity<InternshipDiary>(entity =>
        {
            entity.HasKey(e => e.DiaryId).HasName("PK__Internsh__267B56F494E2BFDE");

            entity.HasIndex(e => new { e.PlacementId, e.WeekNumber }, "IX_InternshipDiaries_Placement");

            entity.HasIndex(e => new { e.PlacementId, e.WeekNumber }, "UQ_InternshipDiary_Week").IsUnique();

            entity.Property(e => e.EnterpriseComment).HasMaxLength(500);
            entity.Property(e => e.LecturerFeedback).HasMaxLength(500);
            entity.Property(e => e.SubmittedAt).HasDefaultValueSql("(sysutcdatetime())");

            entity.HasOne(d => d.Placement).WithMany(p => p.InternshipDiaries)
                .HasForeignKey(d => d.PlacementId)
                .HasConstraintName("FK__Internshi__Place__0E6E26BF");
        });

        modelBuilder.Entity<InternshipPlacement>(entity =>
        {
            entity.HasKey(e => e.PlacementId).HasName("PK__Internsh__2E328C65131FF34F");

            entity.HasIndex(e => e.ApplicationId, "UQ_Placement_Application")
                .IsUnique()
                .HasFilter("([ApplicationId] IS NOT NULL)");

            entity.HasIndex(e => new { e.InternshipRoundId, e.StudentId }, "UQ_Student_InternshipRound").IsUnique();

            entity.Property(e => e.AcceptanceLetterUrl)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.EnterpriseSupervisorEmail)
                .HasMaxLength(150)
                .IsUnicode(false);
            entity.Property(e => e.EnterpriseSupervisorName).HasMaxLength(100);
            entity.Property(e => e.EnterpriseSupervisorPhone)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.ExternalCompanyAddress).HasMaxLength(300);
            entity.Property(e => e.ExternalCompanyName).HasMaxLength(200);
            entity.Property(e => e.FinalScore).HasColumnType("decimal(4, 2)");
            entity.Property(e => e.InternshipPlanUrl)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.Status)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasDefaultValue("PendingApproval");

            entity.HasOne(d => d.Application).WithOne(p => p.InternshipPlacement)
                .HasForeignKey<InternshipPlacement>(d => d.ApplicationId)
                .HasConstraintName("FK__Internshi__Appli__04E4BC85");

            entity.HasOne(d => d.Company).WithMany(p => p.InternshipPlacements)
                .HasForeignKey(d => d.CompanyId)
                .HasConstraintName("FK__Internshi__Compa__03F0984C");

            entity.HasOne(d => d.InternshipRound).WithMany(p => p.InternshipPlacements)
                .HasForeignKey(d => d.InternshipRoundId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Internshi__Inter__02084FDA");

            entity.HasOne(d => d.Student).WithMany(p => p.InternshipPlacements)
                .HasForeignKey(d => d.StudentId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Internshi__Stude__02FC7413");

            entity.HasOne(d => d.SupervisorLecturer).WithMany(p => p.InternshipPlacements)
                .HasForeignKey(d => d.SupervisorLecturerId)
                .HasConstraintName("FK__Internshi__Super__05D8E0BE");
        });

        modelBuilder.Entity<InternshipPosition>(entity =>
        {
            entity.HasKey(e => e.PositionId).HasName("PK__Internsh__60BB9A7974C2F1FF");

            entity.HasIndex(e => new { e.InternshipRoundId, e.ApprovalStatus }, "IX_InternshipPositions_Round_Status");

            entity.Property(e => e.ApprovalStatus)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasDefaultValue("Pending");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Quota).HasDefaultValue(1);
            entity.Property(e => e.Title).HasMaxLength(250);
            entity.Property(e => e.WorkLocation).HasMaxLength(250);

            entity.HasOne(d => d.Company).WithMany(p => p.InternshipPositions)
                .HasForeignKey(d => d.CompanyId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Internshi__Compa__71D1E811");

            entity.HasOne(d => d.InternshipRound).WithMany(p => p.InternshipPositions)
                .HasForeignKey(d => d.InternshipRoundId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Internshi__Inter__70DDC3D8");
        });

        modelBuilder.Entity<InternshipReport>(entity =>
        {
            entity.HasKey(e => e.ReportId).HasName("PK__Internsh__D5BD4805AAE6D082");

            entity.HasIndex(e => new { e.PlacementId, e.ReportType, e.VersionNumber }, "UQ_InternshipReport_Version").IsUnique();

            entity.Property(e => e.FileUrl)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.ReportType)
                .HasMaxLength(30)
                .IsUnicode(false);
            entity.Property(e => e.Status)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasDefaultValue("Submitted");
            entity.Property(e => e.StudentNote).HasMaxLength(500);
            entity.Property(e => e.SubmittedAt).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.VersionNumber).HasDefaultValue(1);

            entity.HasOne(d => d.Placement).WithMany(p => p.InternshipReports)
                .HasForeignKey(d => d.PlacementId)
                .HasConstraintName("FK__Internshi__Place__160F4887");
        });

        modelBuilder.Entity<InternshipRound>(entity =>
        {
            entity.HasKey(e => e.InternshipRoundId).HasName("PK__Internsh__86831D65C8056AD7");

            entity.Property(e => e.RoundName).HasMaxLength(150);
            entity.Property(e => e.Status)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasDefaultValue("Draft");

            entity.HasOne(d => d.Department).WithMany(p => p.InternshipRounds)
                .HasForeignKey(d => d.DepartmentId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Internshi__Depar__6B24EA82");

            entity.HasOne(d => d.Term).WithMany(p => p.InternshipRounds)
                .HasForeignKey(d => d.TermId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Internshi__TermI__6A30C649");
        });

        modelBuilder.Entity<Lecturer>(entity =>
        {
            entity.HasKey(e => e.LecturerId).HasName("PK__Lecturer__5A78B93DB3ED9AC1");

            entity.HasIndex(e => e.LecturerCode, "UQ__Lecturer__BB9CDAB35EE4656F").IsUnique();

            entity.Property(e => e.LecturerId).ValueGeneratedNever();
            entity.Property(e => e.AcademicDegree).HasMaxLength(50);
            entity.Property(e => e.LecturerCode)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.MaxInternshipQuota).HasDefaultValue(15);
            entity.Property(e => e.MaxThesisQuota).HasDefaultValue(8);
            entity.Property(e => e.Specialization).HasMaxLength(300);

            entity.HasOne(d => d.Department).WithMany(p => p.Lecturers)
                .HasForeignKey(d => d.DepartmentId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Lecturers__Depar__5DCAEF64");

            entity.HasOne(d => d.LecturerNavigation).WithOne(p => p.Lecturer)
                .HasForeignKey<Lecturer>(d => d.LecturerId)
                .HasConstraintName("FK__Lecturers__Lectu__5CD6CB2B");
        });

        modelBuilder.Entity<Major>(entity =>
        {
            entity.HasKey(e => e.MajorId).HasName("PK__Majors__D5B8BF91B391A1FE");

            entity.HasIndex(e => e.MajorCode, "UQ__Majors__64E58F94075B6710").IsUnique();

            entity.Property(e => e.MajorCode)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.MajorName).HasMaxLength(150);

            entity.HasOne(d => d.Department).WithMany(p => p.Majors)
                .HasForeignKey(d => d.DepartmentId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Majors__Departme__3B75D760");
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.HasKey(e => e.NotificationId).HasName("PK__Notifica__20CF2E1205010F49");

            entity.HasIndex(e => new { e.RecipientUserId, e.IsRead }, "IX_Notifications_Recipient_Unread");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.TargetUrl)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.Title).HasMaxLength(200);

            entity.HasOne(d => d.RecipientUser).WithMany(p => p.Notifications)
                .HasForeignKey(d => d.RecipientUserId)
                .HasConstraintName("FK__Notificat__Recip__0B5CAFEA");
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(e => e.RoleId).HasName("PK__Roles__8AFACE1AC7D2A423");

            entity.HasIndex(e => e.RoleCode, "UQ__Roles__D62CB59CD80AE62F").IsUnique();

            entity.Property(e => e.RoleCode)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.RoleName).HasMaxLength(100);
        });

        modelBuilder.Entity<RubricCriterion>(entity =>
        {
            entity.HasKey(e => e.CriteriaId).HasName("PK__RubricCr__FE6ADBCD4D19F7B8");

            entity.HasIndex(e => new { e.CriteriaId, e.TemplateId }, "UQ_RubricCriterion_Template").IsUnique();

            entity.Property(e => e.CriteriaName).HasMaxLength(250);
            entity.Property(e => e.MaxScore)
                .HasDefaultValue(10.00m)
                .HasColumnType("decimal(4, 2)");
            entity.Property(e => e.OrderIndex).HasDefaultValue(1);
            entity.Property(e => e.WeightPercent).HasColumnType("decimal(5, 2)");

            entity.HasOne(d => d.Template).WithMany(p => p.RubricCriteria)
                .HasForeignKey(d => d.TemplateId)
                .HasConstraintName("FK__RubricCri__Templ__72910220");
        });

        modelBuilder.Entity<RubricTemplate>(entity =>
        {
            entity.HasKey(e => e.TemplateId).HasName("PK__RubricTe__F87ADD272D4E4FF2");

            entity.Property(e => e.EvaluatorType)
                .HasMaxLength(30)
                .IsUnicode(false);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.ModuleType)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.TemplateName).HasMaxLength(200);
        });

        modelBuilder.Entity<Student>(entity =>
        {
            entity.HasKey(e => e.StudentId).HasName("PK__Students__32C52B991ED62C6D");

            entity.HasIndex(e => e.StudentCode, "UQ__Students__1FC886048C26C903").IsUnique();

            entity.Property(e => e.StudentId).ValueGeneratedNever();
            entity.Property(e => e.DefaultCvUrl)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.Gpa)
                .HasColumnType("decimal(3, 2)")
                .HasColumnName("GPA");
            entity.Property(e => e.Skills).HasMaxLength(500);
            entity.Property(e => e.StudentCode)
                .HasMaxLength(20)
                .IsUnicode(false);

            entity.HasOne(d => d.Class).WithMany(p => p.Students)
                .HasForeignKey(d => d.ClassId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Students__ClassI__5629CD9C");

            entity.HasOne(d => d.StudentNavigation).WithOne(p => p.Student)
                .HasForeignKey<Student>(d => d.StudentId)
                .HasConstraintName("FK__Students__Studen__5535A963");
        });

        modelBuilder.Entity<SubmissionFeedback>(entity =>
        {
            entity.HasKey(e => e.FeedbackId).HasName("PK__Submissi__6A4BEDD69C8A27D0");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

            entity.HasOne(d => d.AuthorUser).WithMany(p => p.SubmissionFeedbacks)
                .HasForeignKey(d => d.AuthorUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Submissio__Autho__65370702");

            entity.HasOne(d => d.InternshipReport).WithMany(p => p.SubmissionFeedbacks)
                .HasForeignKey(d => d.InternshipReportId)
                .HasConstraintName("FK__Submissio__Inter__662B2B3B");

            entity.HasOne(d => d.ThesisSubmission).WithMany(p => p.SubmissionFeedbacks)
                .HasForeignKey(d => d.ThesisSubmissionId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK__Submissio__Thesi__671F4F74");
        });

        modelBuilder.Entity<ThesisGroup>(entity =>
        {
            entity.HasKey(e => e.GroupId).HasName("PK__ThesisGr__149AF36A060BACF0");

            entity.HasIndex(e => new { e.GroupId, e.ThesisRoundId }, "UQ_Group_Round").IsUnique();

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.GroupName).HasMaxLength(150);
            entity.Property(e => e.GroupType)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.Status)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasDefaultValue("Forming");

            entity.HasOne(d => d.ReviewerLecturer).WithMany(p => p.ThesisGroupReviewerLecturers)
                .HasForeignKey(d => d.ReviewerLecturerId)
                .HasConstraintName("FK__ThesisGro__Revie__3864608B");

            entity.HasOne(d => d.SupervisorLecturer).WithMany(p => p.ThesisGroupSupervisorLecturers)
                .HasForeignKey(d => d.SupervisorLecturerId)
                .HasConstraintName("FK__ThesisGro__Super__37703C52");

            entity.HasOne(d => d.ThesisRound).WithMany(p => p.ThesisGroups)
                .HasForeignKey(d => d.ThesisRoundId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ThesisGro__Thesi__3587F3E0");
        });

        modelBuilder.Entity<ThesisGroupMember>(entity =>
        {
            entity.HasKey(e => e.GroupMemberId).HasName("PK__ThesisGr__34481292F75878C5");

            entity.HasIndex(e => new { e.ThesisRoundId, e.StudentId }, "UQ_ActiveStudent_Per_ThesisRound")
                .IsUnique()
                .HasFilter("([MemberStatus]='Active')");

            entity.HasIndex(e => new { e.GroupId, e.StudentId }, "UQ_GroupMembers_Student").IsUnique();

            entity.HasIndex(e => e.GroupId, "UQ_OneActiveLeader_Per_Group")
                .IsUnique()
                .HasFilter("([MemberRole]='Leader' AND [MemberStatus]='Active')");

            entity.Property(e => e.FinalIndividualScore).HasColumnType("decimal(4, 2)");
            entity.Property(e => e.JoinedAt).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.MemberRole)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasDefaultValue("Member");
            entity.Property(e => e.MemberStatus)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasDefaultValue("Active");

            entity.HasOne(d => d.Student).WithMany(p => p.ThesisGroupMembers)
                .HasForeignKey(d => d.StudentId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ThesisGro__Stude__3F115E1A");

            entity.HasOne(d => d.ThesisGroup).WithMany(p => p.ThesisGroupMembers)
                .HasPrincipalKey(p => new { p.GroupId, p.ThesisRoundId })
                .HasForeignKey(d => new { d.GroupId, d.ThesisRoundId })
                .HasConstraintName("FK_GroupMembers_Group_SameRound");
        });

        modelBuilder.Entity<ThesisMilestone>(entity =>
        {
            entity.HasKey(e => e.MilestoneId).HasName("PK__ThesisMi__09C480784E019ADE");

            entity.HasIndex(e => new { e.MilestoneId, e.ThesisRoundId }, "UQ_Milestone_Round").IsUnique();

            entity.Property(e => e.MilestoneName).HasMaxLength(150);
            entity.Property(e => e.OrderIndex).HasDefaultValue(1);

            entity.HasOne(d => d.ThesisRound).WithMany(p => p.ThesisMilestones)
                .HasForeignKey(d => d.ThesisRoundId)
                .HasConstraintName("FK__ThesisMil__Thesi__55F4C372");
        });

        modelBuilder.Entity<ThesisRegistration>(entity =>
        {
            entity.HasKey(e => e.RegistrationId).HasName("PK__ThesisRe__6EF58810DEB0C0F6");

            entity.HasIndex(e => e.GroupId, "UQ_OneApprovedTopic_Per_Group")
                .IsUnique()
                .HasFilter("([Status]='Approved')");

            entity.HasIndex(e => new { e.GroupId, e.PriorityOrder }, "UQ_Registration_Group_Priority").IsUnique();

            entity.HasIndex(e => new { e.GroupId, e.TopicId }, "UQ_Registration_Group_Topic").IsUnique();

            entity.Property(e => e.PriorityOrder).HasDefaultValue(1);
            entity.Property(e => e.RegisteredAt).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Status)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasDefaultValue("Pending");

            entity.HasOne(d => d.ThesisGroup).WithMany(p => p.ThesisRegistrations)
                .HasPrincipalKey(p => new { p.GroupId, p.ThesisRoundId })
                .HasForeignKey(d => new { d.GroupId, d.ThesisRoundId })
                .HasConstraintName("FK_Registrations_Group_SameRound");

            entity.HasOne(d => d.ThesisTopic).WithMany(p => p.ThesisRegistrations)
                .HasPrincipalKey(p => new { p.TopicId, p.ThesisRoundId })
                .HasForeignKey(d => new { d.TopicId, d.ThesisRoundId })
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Registrations_Topic_SameRound");
        });

        modelBuilder.Entity<ThesisRound>(entity =>
        {
            entity.HasKey(e => e.ThesisRoundId).HasName("PK__ThesisRo__6DF8CD783B8068C4");

            entity.Property(e => e.MaxGroupSize).HasDefaultValue(3);
            entity.Property(e => e.RoundName).HasMaxLength(150);
            entity.Property(e => e.Status)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasDefaultValue("Draft");

            entity.HasOne(d => d.Department).WithMany(p => p.ThesisRounds)
                .HasForeignKey(d => d.DepartmentId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ThesisRou__Depar__1F98B2C1");

            entity.HasOne(d => d.Term).WithMany(p => p.ThesisRounds)
                .HasForeignKey(d => d.TermId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ThesisRou__TermI__1EA48E88");
        });

        modelBuilder.Entity<ThesisSubmission>(entity =>
        {
            entity.HasKey(e => e.SubmissionId).HasName("PK__ThesisSu__449EE125628F2011");

            entity.HasIndex(e => new { e.GroupId, e.MilestoneId, e.SubmittedAt }, "IX_ThesisSubmissions_Group_Milestone");

            entity.HasIndex(e => new { e.GroupId, e.MilestoneId, e.VersionNumber }, "UQ_ThesisSubmission_Version").IsUnique();

            entity.Property(e => e.ChangeLogNote).HasMaxLength(500);
            entity.Property(e => e.ReportFileUrl)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.SourceCodeUrl)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.Status)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasDefaultValue("Submitted");
            entity.Property(e => e.SubmittedAt).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.VersionNumber).HasDefaultValue(1);

            entity.HasOne(d => d.SubmittedByStudent).WithMany(p => p.ThesisSubmissions)
                .HasForeignKey(d => d.SubmittedByStudentId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ThesisSub__Submi__5BAD9CC8");

            entity.HasOne(d => d.ThesisGroup).WithMany(p => p.ThesisSubmissions)
                .HasPrincipalKey(p => new { p.GroupId, p.ThesisRoundId })
                .HasForeignKey(d => new { d.GroupId, d.ThesisRoundId })
                .HasConstraintName("FK_Submissions_Group_SameRound");

            entity.HasOne(d => d.ThesisMilestone).WithMany(p => p.ThesisSubmissions)
                .HasPrincipalKey(p => new { p.MilestoneId, p.ThesisRoundId })
                .HasForeignKey(d => new { d.MilestoneId, d.ThesisRoundId })
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Submissions_Milestone_SameRound");
        });

        modelBuilder.Entity<ThesisTopic>(entity =>
        {
            entity.HasKey(e => e.TopicId).HasName("PK__ThesisTo__022E0F5D3AFEA3F9");

            entity.HasIndex(e => new { e.ThesisRoundId, e.ApprovalStatus }, "IX_ThesisTopics_Round_Status");

            entity.HasIndex(e => new { e.TopicId, e.ThesisRoundId }, "UQ_Topic_Round").IsUnique();

            entity.Property(e => e.ApprovalStatus)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasDefaultValue("Pending");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.DepartmentHeadNote).HasMaxLength(500);
            entity.Property(e => e.MaxGroupCount).HasDefaultValue(1);
            entity.Property(e => e.MaxStudentsPerGroup).HasDefaultValue(1);
            entity.Property(e => e.Technologies).HasMaxLength(300);
            entity.Property(e => e.Title).HasMaxLength(300);

            entity.HasOne(d => d.Lecturer).WithMany(p => p.ThesisTopics)
                .HasForeignKey(d => d.LecturerId)
                .HasConstraintName("FK__ThesisTop__Lectu__29221CFB");

            entity.HasOne(d => d.ProposedByStudent).WithMany(p => p.ThesisTopics)
                .HasForeignKey(d => d.ProposedByStudentId)
                .HasConstraintName("FK__ThesisTop__Propo__2A164134");

            entity.HasOne(d => d.ThesisRound).WithMany(p => p.ThesisTopics)
                .HasForeignKey(d => d.ThesisRoundId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ThesisTop__Thesi__282DF8C2");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.UserId).HasName("PK__Users__1788CC4CDA213C9E");

            entity.HasIndex(e => e.Email, "UQ__Users__A9D1053465D46ADB").IsUnique();

            entity.Property(e => e.AvatarUrl)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Email)
                .HasMaxLength(150)
                .IsUnicode(false);
            entity.Property(e => e.FullName).HasMaxLength(100);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.PasswordHash)
                .HasMaxLength(255)
                .IsUnicode(false);
            entity.Property(e => e.PhoneNumber)
                .HasMaxLength(20)
                .IsUnicode(false);
        });

        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.HasKey(e => new { e.UserId, e.RoleId }).HasName("PK__UserRole__AF2760AD80D4E76A");

            entity.Property(e => e.AssignedAt).HasDefaultValueSql("(sysutcdatetime())");

            entity.HasOne(d => d.Role).WithMany(p => p.UserRoles)
                .HasForeignKey(d => d.RoleId)
                .HasConstraintName("FK__UserRoles__RoleI__5070F446");

            entity.HasOne(d => d.User).WithMany(p => p.UserRoles)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK__UserRoles__UserI__4F7CD00D");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
