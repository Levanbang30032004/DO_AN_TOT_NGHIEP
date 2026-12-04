-- REVIEW ONLY: not applied. Requires owner approval, existing test DB validation, deployment protections and exact new schema fingerprints.
-- Replace legacy class label versus cohort code comparison with the student's approved program cohort foreign key.
-- All GPA, active-role, scope/program, faculty, round, quota, history and timestamp guards remain unchanged.
IF ISNULL(TRY_CONVERT(int,SESSION_CONTEXT(N'GV03_CohortFixApproved')),0)<>1 THROW 51220,'Review-only proposal; deployment approval and verified runner required.',1;
GO
ALTER TRIGGER dbo.TR_GV03_Assignments ON dbo.CourseEnrollments AFTER INSERT,UPDATE AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM inserted i LEFT JOIN deleted d ON d.EnrollmentId=i.EnrollmentId
  WHERE ISNULL(i.SupervisorLecturerId,0)<>ISNULL(d.SupervisorLecturerId,0) OR
   ISNULL(i.AssignmentSource,'')<>ISNULL(d.AssignmentSource,'') OR ISNULL(i.AssignmentReason,'')<>ISNULL(d.AssignmentReason,'') OR
   ISNULL(i.AssignmentReference,'')<>ISNULL(d.AssignmentReference,'') OR ISNULL(i.AssignedByUserId,0)<>ISNULL(d.AssignedByUserId,0) OR
   ISNULL(i.AssignedAt,'19000101')<>ISNULL(d.AssignedAt,'19000101')) RETURN;
 DECLARE @lock int;
 EXEC @lock=sys.sp_getapplock @Resource='GV03.Supervision',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
 IF @lock<0 THROW 51201,'GV03 allocation lock unavailable.',1;
 IF EXISTS(SELECT 1 FROM inserted i JOIN deleted d ON d.EnrollmentId=i.EnrollmentId
  WHERE d.SupervisorLecturerId IS NOT NULL AND i.SupervisorLecturerId IS NULL)
  THROW 51204,'Official assignments require a reasoned replacement, not removal.',1;
 IF EXISTS(SELECT 1 FROM inserted i JOIN dbo.Students s ON s.StudentId=i.StudentId
  JOIN dbo.Users u ON u.UserId=s.StudentId JOIN dbo.Classes c ON c.ClassId=s.ClassId JOIN dbo.Majors m ON m.MajorId=c.MajorId
  JOIN dbo.RoundTrainingScopes sc ON sc.ScopeId=i.ScopeId JOIN dbo.TrainingProgramVersions pv ON pv.ProgramVersionId=sc.ProgramVersionId
  JOIN dbo.TrainingCohorts co ON co.CohortId=pv.CohortId
  JOIN dbo.Lecturers l ON l.LecturerId=i.SupervisorLecturerId JOIN dbo.Users lu ON lu.UserId=l.LecturerId
  LEFT JOIN dbo.InternshipRounds ir ON ir.InternshipRoundId=i.InternshipRoundId LEFT JOIN dbo.ThesisRounds tr ON tr.ThesisRoundId=i.ThesisRoundId
  WHERE i.SupervisorLecturerId IS NOT NULL AND
   (i.RegistrationStatus<>'Enrolled' OR s.Gpa IS NULL OR s.Gpa<2 OR s.Gpa>4 OR u.IsActive=0 OR lu.IsActive=0 OR
    s.TrainingProgramVersionId IS NULL OR s.TrainingProgramVersionId<>sc.ProgramVersionId OR NOT EXISTS(SELECT 1 FROM dbo.TrainingProgramVersions studentProgram WHERE studentProgram.ProgramVersionId=s.TrainingProgramVersionId AND studentProgram.CohortId=pv.CohortId) OR
    pv.Status<>'Approved' OR co.IsActive=0 OR pv.MajorId<>c.MajorId OR
    l.DepartmentId<>COALESCE(ir.DepartmentId,tr.DepartmentId) OR m.DepartmentId<>l.DepartmentId OR
    COALESCE(ir.Status,tr.Status) NOT IN ('Open','InProgress','Defense') OR i.AssignedAt>SYSUTCDATETIME() OR
    NOT EXISTS(SELECT 1 FROM dbo.UserRoles ur JOIN dbo.Roles r ON r.RoleId=ur.RoleId WHERE ur.UserId=s.StudentId AND r.RoleCode='Student') OR
    NOT EXISTS(SELECT 1 FROM dbo.UserRoles ur JOIN dbo.Roles r ON r.RoleId=ur.RoleId WHERE ur.UserId=l.LecturerId AND r.RoleCode='Lecturer') OR
    NOT EXISTS(SELECT 1 FROM dbo.Users a JOIN dbo.UserRoles ur ON ur.UserId=a.UserId JOIN dbo.Roles r ON r.RoleId=ur.RoleId WHERE a.UserId=i.AssignedByUserId AND a.IsActive=1 AND r.RoleCode='Admin') OR
    NOT EXISTS(SELECT 1 FROM dbo.RoundLecturerQuotas q WHERE q.LecturerId=i.SupervisorLecturerId AND (q.InternshipRoundId=i.InternshipRoundId OR q.ThesisRoundId=i.ThesisRoundId))))
  THROW 51205,'Assignment requires official enrollment, GPA, faculty, active roles, round and configured student quota.',1;
 IF EXISTS(SELECT 1 FROM dbo.RoundLecturerQuotas q JOIN (SELECT SupervisorLecturerId,InternshipRoundId,ThesisRoundId,COUNT_BIG(*) n
   FROM dbo.CourseEnrollments WHERE SupervisorLecturerId IS NOT NULL AND RegistrationStatus='Enrolled'
   GROUP BY SupervisorLecturerId,InternshipRoundId,ThesisRoundId) e
   ON e.SupervisorLecturerId=q.LecturerId AND (q.InternshipRoundId=e.InternshipRoundId OR q.ThesisRoundId=e.ThesisRoundId)
   WHERE e.n>q.StudentLimit) THROW 51206,'Student quota exceeded.',1;
 -- Preserve assessed/completed work. History is never silently reassigned.
 IF EXISTS(SELECT 1 FROM inserted i JOIN dbo.ThesisGroupMembers m ON m.StudentId=i.StudentId AND m.ThesisRoundId=i.ThesisRoundId AND m.MemberStatus='Active'
  JOIN dbo.ThesisGroups g ON g.GroupId=m.GroupId WHERE i.SupervisorLecturerId=g.ReviewerLecturerId)
  THROW 51207,'Supervisor and reviewer must remain different.',1;
 IF EXISTS(SELECT 1 FROM inserted i JOIN dbo.InternshipPlacements p ON p.StudentId=i.StudentId AND p.InternshipRoundId=i.InternshipRoundId
  WHERE i.SupervisorLecturerId IS NOT NULL AND ISNULL(p.SupervisorLecturerId,0)<>i.SupervisorLecturerId AND
   (p.Status NOT IN ('Active','PendingApproval') OR p.FinalScore IS NOT NULL OR EXISTS(SELECT 1 FROM dbo.Evaluations v WHERE v.InternshipPlacementId=p.PlacementId)))
  THROW 51207,'Internship history prevents supervisor replacement.',1;
 IF EXISTS(SELECT 1 FROM dbo.ThesisGroups g JOIN dbo.ThesisGroupMembers gm ON gm.GroupId=g.GroupId AND gm.MemberStatus='Active'
  JOIN inserted i ON i.StudentId=gm.StudentId AND i.ThesisRoundId=g.ThesisRoundId WHERE i.SupervisorLecturerId IS NOT NULL AND
  ISNULL(g.SupervisorLecturerId,0)<>i.SupervisorLecturerId AND
   (g.Status NOT IN ('Forming','Registered','InProgress') OR EXISTS(SELECT 1 FROM dbo.Evaluations v WHERE v.ThesisGroupId=g.GroupId) OR
    EXISTS(SELECT 1 FROM dbo.ThesisSubmissions s WHERE s.GroupId=g.GroupId)))
  THROW 51207,'Thesis history prevents supervisor replacement.',1;
 IF EXISTS(SELECT gm.GroupId FROM dbo.ThesisGroupMembers gm JOIN dbo.ThesisGroups g ON g.GroupId=gm.GroupId
  LEFT JOIN dbo.CourseEnrollments e ON e.StudentId=gm.StudentId AND e.ThesisRoundId=g.ThesisRoundId AND e.RegistrationStatus='Enrolled'
  WHERE gm.MemberStatus='Active' AND EXISTS(SELECT 1 FROM inserted i JOIN dbo.ThesisGroupMembers m2 ON m2.StudentId=i.StudentId AND m2.ThesisRoundId=i.ThesisRoundId WHERE m2.GroupId=gm.GroupId AND i.SupervisorLecturerId IS NOT NULL)
  GROUP BY gm.GroupId HAVING COUNT(DISTINCT e.SupervisorLecturerId)>1 OR COUNT(e.SupervisorLecturerId)<>COUNT(*))
  THROW 51208,'All active thesis group members must have the same official supervisor.',1;
 UPDATE p SET SupervisorLecturerId=i.SupervisorLecturerId FROM dbo.InternshipPlacements p JOIN inserted i ON i.StudentId=p.StudentId AND i.InternshipRoundId=p.InternshipRoundId
  WHERE i.SupervisorLecturerId IS NOT NULL AND ISNULL(p.SupervisorLecturerId,0)<>i.SupervisorLecturerId;
 UPDATE g SET SupervisorLecturerId=i.SupervisorLecturerId FROM dbo.ThesisGroups g JOIN dbo.ThesisGroupMembers m ON m.GroupId=g.GroupId AND m.MemberStatus='Active'
  JOIN inserted i ON i.StudentId=m.StudentId AND i.ThesisRoundId=g.ThesisRoundId
  WHERE i.SupervisorLecturerId IS NOT NULL AND ISNULL(g.SupervisorLecturerId,0)<>i.SupervisorLecturerId;
END;
