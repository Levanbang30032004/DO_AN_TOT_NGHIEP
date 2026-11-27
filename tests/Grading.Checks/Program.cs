using DoAnTotNghiep.Features.Evaluation.Services;
using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Stage1Checks;

namespace GradingChecks;

internal sealed record Fixture(int Placement, int OutsidePlacement, int[] Extra, int Group, int OtherGroup, int SelfPlacement,
    int SelfGroup, int Member, int OutsideStudent, Dictionary<string,int> Templates);
internal static class Entry
{
    public static async Task Main(string[] args)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("vi-VN");
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("vi-VN");
        Checks? c = null;
        try
        {
            if (args.Length > 0 && !args.SequenceEqual(new[] { "--browser-host" })) throw new InvalidOperationException("Only SQLite RAM/TestServer is supported.");
            using var app = new TestApp();
            await app.ReadAsync(db => db.Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite" ? Task.FromResult(0) : throw new InvalidOperationException("Refusing fixture creation outside SQLite RAM."));
            await app.SeedAsync(); var fixture = await Fixtures(app);
            if (args.Length > 0) { await BrowserHost.Run(app); return; }
            c = new Checks(app); await Run(app, c, fixture);
            Console.WriteLine($"Passed: {c.Passed}, Failed: 0, Skipped: 0");
            Console.WriteLine("SQLite RAM/TestServer only. No main SQL Server, K63 data, migration, publication or final-score changes.");
        }
        catch (Exception e) { Console.Error.WriteLine($"Passed: {c?.Passed ?? 0}, Failed: 1, Skipped: 0\n{e}"); Environment.ExitCode = 1; }
    }
    private static async Task<Fixture> Fixtures(TestApp app) => await app.ReadAsync(async db => {
        var roles = await db.Roles.ToDictionaryAsync(r => r.RoleCode);
        var classId = await db.Students.Where(s => s.StudentCode == "STUDENT").Select(s => s.ClassId).SingleAsync();
        var department = await db.Lecturers.Select(l => l.DepartmentId).SingleAsync();
        var people = new Dictionary<string,User>();
        void Add(string name, params string[] assigned)
        {
            var u = new User { Email = name + "@example.invalid", FullName = "Fixture " + name, IsActive = true, CreatedAt = app.Clock.GetUtcNow().UtcDateTime };
            u.PasswordHash = new PasswordHasher<User>().HashPassword(u, TestApp.Password);
            foreach (var role in assigned) u.UserRoles.Add(new UserRole { Role = roles[role], AssignedAt = u.CreatedAt });
            if (assigned.Contains(AppRoles.Student)) u.Student = new Student { StudentCode = name.ToUpperInvariant(), ClassId = classId };
            if (assigned.Contains(AppRoles.Lecturer)) u.Lecturer = new Lecturer { LecturerCode = name.ToUpperInvariant(), DepartmentId = department, MaxInternshipQuota = 10, MaxThesisQuota = 10 };
            if (assigned.Contains(AppRoles.Employer)) u.CompanyCompanyNavigation = new Company { CompanyName = "Fixture " + name, VerificationStatus = "Approved" };
            people[name] = u; db.Users.Add(u);
        }
        Add("reviewer", AppRoles.Lecturer); Add("otherteacher", AppRoles.Lecturer); Add("othercompany", AppRoles.Employer);
        Add("member", AppRoles.Student); Add("alternate", AppRoles.Student); Add("self", AppRoles.Student, AppRoles.Lecturer);
        for (int i = 0; i < 7; i++) Add("grade" + i, AppRoles.Student);
        await db.SaveChangesAsync();
        var original = await db.Users.ToDictionaryAsync(u => u.Email.Split('@', StringSplitOptions.None)[0]);
        var now = app.Clock.GetUtcNow().UtcDateTime;
        var term = new AcademicTerm { TermName = "Grading memory term", AcademicYear = "2026-2027", Semester = 1, StartDate = DateOnly.FromDateTime(now.AddDays(-60)), EndDate = DateOnly.FromDateTime(now.AddDays(60)) };
        var ir = new InternshipRound { Term = term, DepartmentId = department, RoundName = "Grading internship", RegistrationStart = now.AddDays(-30), RegistrationEnd = now.AddDays(-15), InternshipStart = DateOnly.FromDateTime(now.AddDays(-10)), InternshipEnd = DateOnly.FromDateTime(now.AddDays(20)), Status = "InProgress" };
        InternshipPlacement Placement(int student, int company, int teacher, string status = "Active") => new() { InternshipRound = ir, StudentId = student, CompanyId = company, SupervisorLecturerId = teacher, Status = status, FinalScore = 8.88m };
        var own = Placement(original["student"].UserId, original["employer"].UserId, original["lecturer"].UserId);
        var outside = Placement(original["student2"].UserId, people["othercompany"].UserId, people["otherteacher"].UserId);
        var extra = Enumerable.Range(0,7).Select(i => Placement(people["grade" + i].UserId, original["employer"].UserId, original["lecturer"].UserId, i == 6 ? "PendingApproval" : "Active")).ToArray();
        var self = Placement(people["self"].UserId, original["employer"].UserId, people["self"].UserId);
        db.InternshipPlacements.AddRange(extra); db.InternshipPlacements.AddRange(own, outside, self);
        var tr = new ThesisRound { Term = term, DepartmentId = department, RoundName = "Grading thesis", MaxGroupSize = 3, TopicProposalEnd = now.AddDays(-30), RegistrationStart = now.AddDays(-25), RegistrationEnd = now.AddDays(-20), DefenseDate = DateOnly.FromDateTime(now.AddDays(-1)), Status = "Defense" };
        ThesisGroup Group(string name, int supervisor) => new() { GroupName = name, ThesisRound = tr, GroupType = "Group", SupervisorLecturerId = supervisor, ReviewerLecturerId = people["reviewer"].UserId, Status = "DefenseAllowed", CreatedAt = now };
        var g = Group("Grading group", original["lecturer"].UserId); var g2 = Group("Grading alternate", original["lecturer"].UserId); var sg = Group("Self group", people["self"].UserId);
        g.ThesisGroupMembers.Add(new ThesisGroupMember { StudentId = original["student"].UserId, MemberRole = "Leader", MemberStatus = "Active", JoinedAt = now, FinalIndividualScore = 6.66m });
        g.ThesisGroupMembers.Add(new ThesisGroupMember { StudentId = people["member"].UserId, MemberRole = "Member", MemberStatus = "Active", JoinedAt = now, FinalIndividualScore = 7.77m });
        g2.ThesisGroupMembers.Add(new ThesisGroupMember { StudentId = people["alternate"].UserId, MemberRole = "Leader", MemberStatus = "Active", JoinedAt = now });
        sg.ThesisGroupMembers.Add(new ThesisGroupMember { StudentId = people["self"].UserId, MemberRole = "Leader", MemberStatus = "Active", JoinedAt = now });
        db.ThesisGroups.AddRange(g, g2, sg);
        var templates = new Dictionary<string,RubricTemplate>();
        foreach (var type in new[] { "Enterprise", "InternshipLecturer", "ThesisSupervisor", "ThesisReviewer", "Race", "Round" })
        {
            var t = new RubricTemplate { TemplateName = "Fixture rubric " + type, ModuleType = type.StartsWith("Thesis") ? "Thesis" : "Internship", EvaluatorType = type is "Race" or "Round" ? "Enterprise" : type, IsActive = true };
            t.RubricCriteria.Add(new RubricCriterion { CriteriaName = "Tiêu chí chuyên môn", MaxScore = type == "Round" ? 3 : 5, WeightPercent = type == "Round" ? 49.95m : 40m, OrderIndex = 1 });
            t.RubricCriteria.Add(new RubricCriterion { CriteriaName = "Tiêu chí kết quả", MaxScore = 10m, WeightPercent = type == "Round" ? 50.05m : 60m, OrderIndex = 2 });
            templates[type] = t; db.RubricTemplates.Add(t);
        }
        await db.SaveChangesAsync();
        return new Fixture(own.PlacementId, outside.PlacementId, extra.Select(p => p.PlacementId).ToArray(), g.GroupId, g2.GroupId, self.PlacementId, sg.GroupId,
            people["member"].UserId, original["student2"].UserId, templates.ToDictionary(k => k.Key, k => k.Value.TemplateId));
    });

    private static async Task Run(TestApp app, Checks c, Fixture f)
    {
        using var admin = await c.Login("admin"); using var employer = await c.Login("employer"); using var lecturer = await c.Login("lecturer");
        using var reviewer = await c.Login("reviewer"); using var otherTeacher = await c.Login("otherteacher"); using var otherCompany = await c.Login("othercompany"); using var student = await c.Login("student");
        var employerId = await c.Id("employer"); var lecturerId = await c.Id("lecturer"); var adminId = await c.Id("admin");
        async Task<string> Protected() => await app.ReadAsync(async db => JsonSerializer.Serialize(new {
            Users = await db.Users.AsNoTracking().OrderBy(u => u.UserId).ToListAsync(), Roles = await db.UserRoles.AsNoTracking().OrderBy(r => r.UserId).ThenBy(r => r.RoleId).ToListAsync(),
            Students = await db.Students.AsNoTracking().OrderBy(s => s.StudentId).ToListAsync(), Lecturers = await db.Lecturers.AsNoTracking().OrderBy(l => l.LecturerId).ToListAsync(),
            Placements = await db.InternshipPlacements.AsNoTracking().OrderBy(p => p.PlacementId).ToListAsync(), Groups = await db.ThesisGroups.AsNoTracking().OrderBy(g => g.GroupId).ToListAsync(),
            Members = await db.ThesisGroupMembers.AsNoTracking().OrderBy(m => m.GroupMemberId).ToListAsync() }));
        async Task<string> Grades() => await app.ReadAsync(async db => JsonSerializer.Serialize(new { Evaluations = await db.Evaluations.AsNoTracking().OrderBy(e => e.EvaluationId).ToListAsync(), Scores = await db.EvaluationScores.AsNoTracking().OrderBy(s => s.ScoreId).ToListAsync() }));
        async Task<string> Fingerprint() => await app.ReadAsync(async db => JsonSerializer.Serialize(new { Templates = await db.RubricTemplates.AsNoTracking().OrderBy(t => t.TemplateId).ToListAsync(), Criteria = await db.RubricCriteria.AsNoTracking().OrderBy(c => c.CriteriaId).ToListAsync(), Evals = await db.Evaluations.AsNoTracking().OrderBy(e => e.EvaluationId).ToListAsync(), Scores = await db.EvaluationScores.AsNoTracking().OrderBy(s => s.ScoreId).ToListAsync(), Audit = await db.AuditLogs.AsNoTracking().OrderBy(l => l.LogId).ToListAsync() }));
        var protectedData = await Protected();
        async Task Reject(Func<Task<HttpResponseMessage>> action, int code, string label) {
            var before = await Fingerprint(); var response = await action(); c.That((int)response.StatusCode == code, label);
            c.That(await Fingerprint() == before, label + " leaves rubric/evaluation/score/audit data unchanged");
        }
        Task<HttpResponseMessage> Post(HttpClient client, string route, Dictionary<string,string> data) => Checks.Post(client, "/Account/ChangePassword", route, data);
        async Task<Dictionary<string,string>> Form(HttpClient client, string role, int template, string target, int targetId, int? member = null, decimal first = 2.5m, decimal second = 7.5m) {
            var page = await client.GetAsync($"/{role}/Evaluations/Grade?templateId={template}&target={target}&targetId={targetId}&studentId={member}");
            var html = await page.Content.ReadAsStringAsync();
            if (!page.IsSuccessStatusCode) throw new InvalidOperationException("Grade GET failed: " + (int)page.StatusCode + " " + Regex.Match(Checks.Decode(html), @"(?:System\.|Microsoft\.)[^\r\n<]*Exception[^\r\n<]*").Value);
            var criteria = await app.ReadAsync(db => db.RubricCriteria.Where(x => x.TemplateId == template).OrderBy(x => x.OrderIndex).Select(x => x.CriteriaId).ToArrayAsync());
            return new() { ["TemplateId"] = template.ToString(), ["Target"] = target, ["TargetId"] = targetId.ToString(), ["StudentId"] = member?.ToString() ?? "", ["Version"] = Checks.Field(html,"Version"),
                ["Scores[0].CriteriaId"] = criteria[0].ToString(), ["Scores[0].Score"] = first.ToString(CultureInfo.InvariantCulture), ["Scores[0].Note"] = "Ghi chú kiểm thử",
                ["Scores[1].CriteriaId"] = criteria[1].ToString(), ["Scores[1].Score"] = second.ToString(CultureInfo.InvariantCulture), ["GeneralComment"] = "<script>not-executed</script>" };
        }
        Dictionary<string,string> Rubric(string name) => new() { ["TemplateName"] = name, ["ModuleType"] = "Internship", ["EvaluatorType"] = "Enterprise", ["IsActive"] = "true",
            ["Criteria[0].CriteriaId"] = "0", ["Criteria[0].CriteriaName"] = "Tiêu chí A", ["Criteria[0].MaxScore"] = "5", ["Criteria[0].WeightPercent"] = "40", ["Criteria[0].OrderIndex"] = "1",
            ["Criteria[1].CriteriaId"] = "0", ["Criteria[1].CriteriaName"] = "Tiêu chí B", ["Criteria[1].MaxScore"] = "10", ["Criteria[1].WeightPercent"] = "60", ["Criteria[1].OrderIndex"] = "2" };
        async Task<Dictionary<string,string>> EditRubric(int id) {
            var form = await app.ReadAsync(db => new RubricService(db, app.Clock).EditAsync(id, new(adminId, AppRoles.Admin)));
            var values = Rubric(form.TemplateName); values["ModuleType"] = form.ModuleType; values["EvaluatorType"] = form.EvaluatorType; values["IsActive"] = form.IsActive.ToString(); values["Version"] = form.Version!;
            for (int i=0;i<form.Criteria.Count;i++) { var row=form.Criteria[i]; values[$"Criteria[{i}].CriteriaId"]=row.CriteriaId.ToString(); values[$"Criteria[{i}].CriteriaName"]=row.CriteriaName; values[$"Criteria[{i}].MaxScore"]=row.MaxScore.ToString(CultureInfo.InvariantCulture); values[$"Criteria[{i}].WeightPercent"]=row.WeightPercent.ToString(CultureInfo.InvariantCulture); values[$"Criteria[{i}].OrderIndex"]=row.OrderIndex.ToString(); }
            return values;
        }
        using (var anonymous = app.Client()) foreach (var url in new[] { "/Admin/Rubrics", "/Admin/Evaluations", "/Lecturer/Evaluations", "/Employer/Evaluations", "/Student/Results" }) c.That(Checks.Denied(await anonymous.GetAsync(url)), "Anonymous denied " + url);
        foreach (var client in new[] { employer, lecturer, student }) {
            c.That(Checks.Denied(await client.GetAsync("/Admin/Rubrics")), "Non-Admin cannot read rubric management");
            c.That(Checks.Denied(await Post(client, "/Admin/Rubrics/Create", Rubric("Forbidden"))), "Non-Admin cannot create rubric with valid CSRF");
        }
        c.That(Checks.Denied(await student.GetAsync("/Lecturer/Evaluations")) && Checks.Denied(await student.GetAsync("/Employer/Evaluations")), "Student cannot enter staff scoring routes");
        await Reject(() => admin.PostAsync("/Admin/Rubrics/Create", Checks.Form(Rubric("No CSRF"))), 400, "Rubric save needs CSRF");
        foreach (var (key, value) in new[] { ("TemplateName"," "), ("Criteria[0].MaxScore","0"), ("Criteria[0].MaxScore","10.01"), ("Criteria[0].WeightPercent","39.99"),
            ("Criteria[0].WeightPercent","40.001"), ("Criteria[1].OrderIndex","1"), ("Criteria[0].CriteriaName"," "), ("EvaluatorType","ThesisReviewer"), ("Criteria[0].CriteriaId","99999") }) {
            var invalid=Rubric("Invalid"); invalid[key]=value;
            await Reject(() => Post(admin,"/Admin/Rubrics/Create",invalid),422,"Invalid rubric " + key);
        }
        c.That(Checks.Redirect(await Post(admin,"/Admin/Rubrics/Create",Rubric("Admin created rubric"))), "Admin creates complete weighted rubric");
        var createdId = await app.ReadAsync(db => db.RubricTemplates.Where(t=>t.TemplateName=="Admin created rubric").Select(t=>t.TemplateId).SingleAsync());
        await Reject(()=>Post(admin,"/Admin/Rubrics/Create",Rubric("Admin created rubric")),409,"Duplicate rubric create is rejected");
        var oldEdit=await EditRubric(createdId); var updated=new Dictionary<string,string>(oldEdit) { ["TemplateName"]="Admin updated rubric" };
        c.That(Checks.Redirect(await Post(admin,"/Admin/Rubrics/Edit/"+createdId,updated)),"Admin edits unused rubric");
        await Reject(()=>Post(admin,"/Admin/Rubrics/Edit/"+createdId,oldEdit),409,"Stale rubric edit rejected");
        var activeDetail = await app.ReadAsync(db=>new RubricService(db,app.Clock).DetailsAsync(createdId,new(adminId,AppRoles.Admin)));
        c.That(Checks.Redirect(await Post(admin,"/Admin/Rubrics/SetActive/"+createdId,new() { ["Version"]=activeDetail.Version,["IsActive"]="false" })),"Admin disables unused template");
        await Reject(()=>employer.GetAsync($"/Employer/Evaluations/Grade?templateId={createdId}&target=InternshipStudent&targetId={f.Placement}"),422,"Disabled rubric cannot grade");
        activeDetail=await app.ReadAsync(db=>new RubricService(db,app.Clock).DetailsAsync(createdId,new(adminId,AppRoles.Admin)));
        c.That(Checks.Redirect(await Post(admin,"/Admin/Rubrics/SetActive/"+createdId,new() { ["Version"]=activeDetail.Version,["IsActive"]="true" })),"Admin enables valid template");
        foreach (var (client,url) in new[] { (otherCompany,$"/Employer/Evaluations/Select?target=InternshipStudent&targetId={f.Placement}"), (otherTeacher,$"/Lecturer/Evaluations/Select?target=InternshipStudent&targetId={f.Placement}"),
            (otherTeacher,$"/Lecturer/Evaluations/Select?target=ThesisGroup&targetId={f.Group}") }) await Reject(()=>client.GetAsync(url),404,"Unassigned actor cannot open grading subject");
        await Reject(()=>employer.GetAsync($"/Employer/Evaluations/Select?target=InternshipStudent&targetId={f.Extra[6]}"),422,"Pending placement cannot be graded");
        await Reject(()=>lecturer.GetAsync($"/Lecturer/Evaluations/Grade?templateId={f.Templates["Enterprise"]}&target=ThesisGroup&targetId={f.Group}"),422,"Wrong module/evaluator rubric rejected");
        await Reject(()=>lecturer.GetAsync($"/Lecturer/Evaluations/Select?target=ThesisIndividual&targetId={f.Group}&studentId={f.OutsideStudent}"),404,"Student outside the group cannot receive individual score");
        using (var self=await c.Login("self")) {
            await Reject(()=>self.GetAsync($"/Lecturer/Evaluations/Select?target=InternshipStudent&targetId={f.SelfPlacement}"),403,"Lecturer cannot grade own internship");
            await Reject(()=>self.GetAsync($"/Lecturer/Evaluations/Select?target=ThesisGroup&targetId={f.SelfGroup}"),403,"Lecturer cannot grade own thesis group");
        }
        foreach (var (client,url) in new[] { (employer,"/Employer/Evaluations"),(lecturer,"/Lecturer/Evaluations"),(admin,"/Admin/Evaluations") }) c.That((await client.GetAsync(url)).StatusCode==HttpStatusCode.OK,"Evaluation index renders " + url);
        var basic=await Form(employer,"Employer",f.Templates["Enterprise"],"InternshipStudent",f.Placement);
        await Reject(()=>employer.PostAsync("/Employer/Evaluations/Grade",Checks.Form(basic)),400,"Evaluation requires CSRF");
        foreach (var (key,value) in new[] { ("Scores[0].Score","-0.01"),("Scores[0].Score","5.01"),("Scores[0].Score","1.001"),("Scores[0].Score",""),
            ("Scores[0].Score","2,5"),("Scores[0].Note",new string('x',301)),("Scores[0].CriteriaId",basic["Scores[1].CriteriaId"]),("Version","forged"),("StudentId",f.OutsideStudent.ToString()) }) {
            var invalid=new Dictionary<string,string>(basic); invalid[key]=value;
            await Reject(()=>Post(employer,"/Employer/Evaluations/Grade",invalid),key=="Version"?409:422,"Invalid score/context " + key);
        }
        var missing=new Dictionary<string,string>(basic); foreach(var key in missing.Keys.Where(k=>k.StartsWith("Scores[1]",StringComparison.Ordinal)).ToArray()) missing.Remove(key);
        await Reject(()=>Post(employer,"/Employer/Evaluations/Grade",missing),422,"Missing criterion rejected");
        var extra=new Dictionary<string,string>(basic) { ["Scores[2].CriteriaId"]="9999",["Scores[2].Score"]="1" };
        await Reject(()=>Post(employer,"/Employer/Evaluations/Grade",extra),422,"Extra criterion rejected");
        var foreign=new Dictionary<string,string>(basic) { ["Scores[0].CriteriaId"]=(await app.ReadAsync(db=>db.RubricCriteria.Where(r=>r.TemplateId==f.Templates["ThesisReviewer"]).Select(r=>r.CriteriaId).FirstAsync())).ToString() };
        await Reject(()=>Post(employer,"/Employer/Evaluations/Grade",foreign),422,"Criterion from another template rejected");
        var unusedBeforeGrade=await EditRubric(f.Templates["Enterprise"]);
        basic["EvaluatorUserId"]=(await c.Id("othercompany")).ToString(); basic["TotalScore"]="10"; basic["EvaluationId"]="99999";
        var result=await Post(employer,"/Employer/Evaluations/Grade",basic); c.That(Checks.Redirect(result),"Employer submits its placement evaluation");
        var evalId=int.Parse(result.Headers.Location!.ToString().Split('/').Last(),CultureInfo.InvariantCulture);
        c.That(await app.ReadAsync(db=>db.Evaluations.AnyAsync(e=>e.EvaluationId==evalId && e.EvaluatorUserId==employerId && e.TotalScore==6.50m && e.StudentId==null && e.ThesisGroupId==null)),"Server computes normalized 6.50 and ignores forged owner/total/ID");
        c.That(await app.ReadAsync(db=>db.EvaluationScores.CountAsync(s=>s.EvaluationId==evalId))==2,"All criterion scores saved with evaluation");
        var savedHtml=await employer.GetStringAsync("/Employer/Evaluations/Details/"+evalId);
        c.That((savedHtml.Contains("6.50") || savedHtml.Contains("6,50")) && !savedHtml.Contains("<script>not-executed</script>") && savedHtml.Contains("&lt;script&gt;"),"Saved detail escapes comments and displays computed total");
        await Reject(()=>Post(employer,"/Employer/Evaluations/Grade",basic),409,"Repeated grade POST cannot create duplicate");
        var altContext=await app.ReadAsync(db=>new EvaluationService(db,app.Clock).ContextAsync(f.Templates["Race"],"InternshipStudent",f.Placement,null,new(employerId,AppRoles.Employer)));
        var cross=new Dictionary<string,string>(basic) { ["TemplateId"]=f.Templates["Race"].ToString(),["Version"]=altContext.Version };
        for(int i=0;i<2;i++) cross[$"Scores[{i}].CriteriaId"]=altContext.Rubric.Criteria[i].Id.ToString();
        await Reject(()=>Post(employer,"/Employer/Evaluations/Grade",cross),409,"Another rubric cannot bypass duplicate grading");
        await Reject(()=>otherCompany.GetAsync("/Employer/Evaluations/Details/"+evalId),404,"Other company cannot read evaluation");
        await Reject(()=>lecturer.GetAsync("/Lecturer/Evaluations/Details/"+evalId),404,"Lecturer cannot read employer private evaluation");
        c.That((await admin.GetAsync("/Admin/Evaluations/Details/"+evalId)).StatusCode==HttpStatusCode.OK,"Admin can read component evaluation");
        await Reject(()=>admin.GetAsync("/Admin/Rubrics/Edit/"+f.Templates["Enterprise"]),409,"Used rubric edit GET locked");
        await Reject(()=>Post(admin,"/Admin/Rubrics/Edit/"+f.Templates["Enterprise"],unusedBeforeGrade),409,"Used rubric cannot mutate via POST");
        var gradesBeforeToggle=await Grades(); var usedDetail=await app.ReadAsync(db=>new RubricService(db,app.Clock).DetailsAsync(f.Templates["Enterprise"],new(adminId,AppRoles.Admin)));
        var toggle=new Dictionary<string,string> { ["Version"]=usedDetail.Version,["IsActive"]="false" };
        c.That(Checks.Redirect(await Post(admin,"/Admin/Rubrics/SetActive/"+usedDetail.Id,toggle)),"Used rubric can be disabled independently");
        c.That(await Grades()==gradesBeforeToggle && (await employer.GetAsync("/Employer/Evaluations/Details/"+evalId)).StatusCode==HttpStatusCode.OK,"Activation changes preserve historical scores/read access");
        await Reject(()=>Post(admin,"/Admin/Rubrics/SetActive/"+usedDetail.Id,toggle),409,"Stale activation POST rejected");
        usedDetail=await app.ReadAsync(db=>new RubricService(db,app.Clock).DetailsAsync(usedDetail.Id,new(adminId,AppRoles.Admin)));
        c.That(Checks.Redirect(await Post(admin,"/Admin/Rubrics/SetActive/"+usedDetail.Id,new() { ["Version"]=usedDetail.Version,["IsActive"]="true" })),"Used valid rubric can be enabled again");
        foreach (var (client,template,target,id,member,a,b) in new[] {
            (lecturer,f.Templates["InternshipLecturer"],"InternshipStudent",f.Placement,(int?)null,5m,10m),
            (lecturer,f.Templates["ThesisSupervisor"],"ThesisGroup",f.Group,(int?)null,2.5m,7.5m),
            (reviewer,f.Templates["ThesisReviewer"],"ThesisGroup",f.Group,(int?)null,5m,10m),
            (lecturer,f.Templates["ThesisSupervisor"],"ThesisIndividual",f.Group,(int?)(await c.Id("student")),2.5m,7.5m),
            (lecturer,f.Templates["ThesisSupervisor"],"ThesisIndividual",f.Group,(int?)f.Member,4m,8m) }) {
            var form=await Form(client,"Lecturer",template,target,id,member,a,b);
            c.That(Checks.Redirect(await Post(client,"/Lecturer/Evaluations/Grade",form)),"Assigned lecturer saves " + target + " " + member);
        }
        c.That(await app.ReadAsync(db=>db.Evaluations.Where(e=>e.EvaluationTarget=="ThesisIndividual").Select(e=>e.TotalScore).Distinct().CountAsync())==2,"Individuals may have different component scores");
        var rounded=await Form(employer,"Employer",f.Templates["Round"],"InternshipStudent",f.Extra[0],null,1m,0m);
        c.That(Checks.Redirect(await Post(employer,"/Employer/Evaluations/Grade",rounded)),"Rounding-boundary evaluation saved");
        c.That(await app.ReadAsync(db=>db.Evaluations.AnyAsync(e=>e.InternshipPlacementId==f.Extra[0] && e.TotalScore==1.67m)),"Exact 1.665 rounds to 1.67 despite repeating intermediate fractions");
        var rollback=await Form(employer,"Employer",f.Templates["Enterprise"],"InternshipStudent",f.Extra[1]);
        await app.ReadAsync(async db=>{ await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER refuse_grade_audit BEFORE INSERT ON AuditLogs WHEN NEW.ActionType='Evaluation.Submitted' BEGIN SELECT RAISE(ABORT,'fixture evaluation audit failure'); END;"); return 0; });
        await Reject(()=>Post(employer,"/Employer/Evaluations/Grade",rollback),409,"Audit failure rolls back evaluation and criterion scores");
        await app.ReadAsync(async db=>{ await db.Database.ExecuteSqlRawAsync("DROP TRIGGER refuse_grade_audit;"); return 0; });
        await app.ReadAsync(async db=>{ await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER refuse_rubric_audit BEFORE INSERT ON AuditLogs WHEN NEW.EntityName='RubricTemplate' BEGIN SELECT RAISE(ABORT,'fixture rubric audit failure'); END;"); return 0; });
        await Reject(()=>Post(admin,"/Admin/Rubrics/Create",Rubric("Rollback rubric")),409,"Audit failure rolls back rubric and criteria");
        await app.ReadAsync(async db=>{ await db.Database.ExecuteSqlRawAsync("DROP TRIGGER refuse_rubric_audit;"); return 0; });
        var stale=await Form(employer,"Employer",createdId,"InternshipStudent",f.Extra[2]); var editForStale=await EditRubric(createdId); editForStale["Criteria[0].CriteriaName"]="Đã đổi tiêu chí";
        c.That(Checks.Redirect(await Post(admin,"/Admin/Rubrics/Edit/"+createdId,editForStale)),"Unused rubric can change before grading");
        await Reject(()=>Post(employer,"/Employer/Evaluations/Grade",stale),409,"Grading form stale after rubric revision rejected");
        var pair=await Form(lecturer,"Lecturer",f.Templates["ThesisSupervisor"],"ThesisGroup",f.OtherGroup);
        var previousReviewer=await app.ReadAsync(db=>db.ThesisGroups.Where(g=>g.GroupId==f.OtherGroup).Select(g=>g.ReviewerLecturerId).SingleAsync());
        await app.ReadAsync(async db=>{ (await db.ThesisGroups.FindAsync(f.OtherGroup))!.ReviewerLecturerId=lecturerId; await db.SaveChangesAsync(); return 0; });
        await Reject(()=>Post(lecturer,"/Lecturer/Evaluations/Grade",pair),422,"Same supervisor/reviewer cannot grade");
        await app.ReadAsync(async db=>{ (await db.ThesisGroups.FindAsync(f.OtherGroup))!.ReviewerLecturerId=previousReviewer; await db.SaveChangesAsync(); return 0; });
        var beforeReassign=await Form(lecturer,"Lecturer",f.Templates["InternshipLecturer"],"InternshipStudent",f.Extra[3]);
        await app.ReadAsync(async db=>{ (await db.InternshipPlacements.FindAsync(f.Extra[3]))!.SupervisorLecturerId=await db.Lecturers.Where(l=>l.LecturerNavigation.Email=="otherteacher@example.invalid").Select(l=>l.LecturerId).SingleAsync(); await db.SaveChangesAsync(); return 0; });
        await Reject(()=>Post(lecturer,"/Lecturer/Evaluations/Grade",beforeReassign),404,"Revoked assignment cannot submit old form");
        await app.ReadAsync(async db=>{ (await db.InternshipPlacements.FindAsync(f.Extra[3]))!.SupervisorLecturerId=lecturerId; await db.SaveChangesAsync(); return 0; });
        using (var same=await c.Login("employer")) {
            var a=await Form(employer,"Employer",f.Templates["Enterprise"],"InternshipStudent",f.Extra[4]); var b=await Form(same,"Employer",f.Templates["Race"],"InternshipStudent",f.Extra[4]);
            var responses=await Task.WhenAll(Post(employer,"/Employer/Evaluations/Grade",a),Post(same,"/Employer/Evaluations/Grade",b));
            c.That(responses.Count(Checks.Redirect)==1 && responses.Count(r=>(int)r.StatusCode==409)==1,"Concurrent cross-template scoring yields one result and one conflict");
            c.That(await app.ReadAsync(db=>db.Evaluations.CountAsync(e=>e.InternshipPlacementId==f.Extra[4]))==1,"Concurrent grading cannot double-create component result");
        }
        var raceGrade=await Form(employer,"Employer",createdId,"InternshipStudent",f.Extra[5]); var raceEdit=await EditRubric(createdId); raceEdit["TemplateName"]="Race edited rubric";
        var race=await Task.WhenAll(Post(employer,"/Employer/Evaluations/Grade",raceGrade),Post(admin,"/Admin/Rubrics/Edit/"+createdId,raceEdit));
        c.That(race.Count(Checks.Redirect)==1 && race.Count(r=>(int)r.StatusCode==409)==1,"Rubric edit versus first evaluation cannot corrupt used rubric");
        await app.ReadAsync(async db=>{ var service=new EvaluationService(db,app.Clock); try { await service.SaveAsync(new(),new(adminId,AppRoles.Admin)); c.That(false,"Admin must not grade on behalf of staff"); } catch(GradingRuleException e) { c.That(e.Status==403,"Service rejects Admin grading on behalf of staff"); } return 0; });
        var studentPage=await student.GetStringAsync("/Student/Results?evaluationId="+evalId);
        c.That(studentPage.Contains("Chưa có kết quả") && !studentPage.Contains("data-saved-total") && !studentPage.Contains("6.50") && !studentPage.Contains("8.88"),"Student portal exposes no unpublished component/final scores");
        c.That(Checks.Denied(await student.GetAsync("/Admin/Evaluations/Details/"+evalId)) && Checks.Denied(await student.GetAsync("/Employer/Evaluations/Details/"+evalId)),"Direct evaluation IDs do not bypass Student publication boundary");
        c.That(await Protected()==protectedData,"All account, school, assignment and final-score fixture fields preserved");
        c.That(await app.ReadAsync(db=>db.Evaluations.AllAsync(e=>e.TotalScore>=0m && e.TotalScore<=10m)),"All stored totals remain within 0 to 10");
        var adminList=await admin.GetStringAsync("/Admin/Evaluations"); c.That(adminList.Contains("Fixture rubric") && adminList.Contains("gr-saved-score"),"Admin sees saved component results");
    }
}
