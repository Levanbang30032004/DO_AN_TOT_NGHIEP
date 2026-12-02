using DoAnTotNghiep.Features.Student.Services;
using DoAnTotNghiep.Features.Student.ViewModels;
using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Stage1Checks;

namespace Stage4Checks;
internal static partial class Entry
{
    private static byte[] Pdf(string text)=>Encoding.ASCII.GetBytes("%PDF-1.7\nSynthetic "+text+"\n%%EOF");
    private static async Task<HttpResponseMessage> Upload(HttpClient client,string url,Dictionary<string,string> fields,byte[]? bytes,string field="Cv",string name="cv.pdf",bool csrf=true)
    {
        using var body=new MultipartFormDataContent();
        if(csrf)body.Add(new StringContent(Checks.Token(await client.GetStringAsync(url))),"__RequestVerificationToken");
        foreach(var item in fields)body.Add(new StringContent(item.Value),item.Key);
        if(bytes is not null){var part=new ByteArrayContent(bytes);part.Headers.ContentType=new("application/pdf");body.Add(part,field,name);}
        return await client.PostAsync(url,body);
    }
    private static async Task CvWorkflow(TestApp app,Checks c,Fixture f)
    {
        using var student=await c.Login("student");using var peer=await c.Login("peer");using var employer=await c.Login("employer");using var admin=await c.Login("admin");
        const string url="/Student/Cv";
        var form=await Use<StudentCvService,StudentCvForm>(app,s=>s.LoadAsync(f.Student));
        c.That(!form.HasCv && (await student.GetAsync(url+"/Download")).StatusCode==HttpStatusCode.NotFound,"Missing default CV has a controlled empty state/download 404");
        c.That((await Upload(student,url,new(){["Version"]=form.Version},Pdf("A"),csrf:false)).StatusCode==HttpStatusCode.BadRequest,"Default-CV upload requires CSRF");
        foreach(var name in new[]{"cv.exe","cv.txt"})c.That((await Upload(student,url,new(){["Version"]=form.Version},Pdf("A"),name:name)).StatusCode==HttpStatusCode.UnprocessableEntity,"CV rejects non-PDF extension: "+name);
        c.That((await Upload(student,url,new(){["Version"]=form.Version},Encoding.ASCII.GetBytes("not a PDF document"))).StatusCode==HttpStatusCode.UnprocessableEntity,"CV rejects false PDF content");
        c.That((await Upload(student,url,new(){["Version"]=form.Version},new byte[5*1024*1024+1])).StatusCode==HttpStatusCode.UnprocessableEntity,"CV rejects bytes above 5 MiB");
        var positionsBeforeCv=await app.ReadAsync(db=>db.InternshipPositions.Where(p=>p.Title.StartsWith("Completion position")).OrderBy(p=>p.PositionId).Select(p=>p.PositionId).ToArrayAsync());
        app.UseAcceptedInternshipEnrollments=false;
        try {
            var blocked="/Student/Internships/Apply/"+positionsBeforeCv[0];
            var blockedHtml=await student.GetStringAsync(blocked);
            c.That(blockedHtml.Contains("<fieldset disabled") && Checks.Decode(blockedHtml).Contains("Lưu CV cá nhân"),"Missing enrollment blocks the application while linking to personal CV preparation");
            c.That((await Upload(student,blocked,new(),Pdf("blocked"))).StatusCode==HttpStatusCode.UnprocessableEntity,"Direct application POST remains blocked without official enrollment");
            var aBefore=await app.ReadAsync(db=>db.InternshipApplications.CountAsync());
            c.That(Checks.Redirect(await Upload(student,url,new(){["Version"]=form.Version},Pdf("A"))),"Student saves a personal CV even without official course enrollment");
            c.That(await app.ReadAsync(db=>db.InternshipApplications.CountAsync())==aBefore,"Saving a personal CV creates no application for an employer");
        } finally {app.UseAcceptedInternshipEnrollments=true;}
        var a=Pdf("A");
        var oldKey=await app.ReadAsync(db=>db.Students.Where(s=>s.StudentId==f.Student).Select(s=>s.DefaultCvUrl).SingleAsync());
        var downloaded=await student.GetAsync(url+"/Download?studentId="+f.Peer);
        c.That((await downloaded.Content.ReadAsByteArrayAsync()).SequenceEqual(a) && downloaded.Headers.CacheControl?.NoStore==true,"CV download always uses cookie identity, returns exact private bytes and NoStore");
        c.That((await peer.GetAsync(url+"/Download?studentId="+f.Student)).StatusCode==HttpStatusCode.NotFound,"Other Student cannot request owner's default CV by query ID");
        foreach(var client in new[]{admin,employer})c.That(Checks.Denied(await client.GetAsync(url+"/Download")),"Non-Student cannot read a default CV directly");
        var positions=await app.ReadAsync(db=>db.InternshipPositions.Where(p=>p.Title.StartsWith("Completion position")).OrderBy(p=>p.PositionId).Select(p=>p.PositionId).ToArrayAsync());
        var apply="/Student/Internships/Apply/"+positions[0];
        var applyHtml=await student.GetStringAsync(apply);var version=Checks.Field(applyHtml,"DefaultCvVersion");
        c.That(applyHtml.Contains("name=\"UseDefaultCv\""),"Application form offers saved default CV");
        c.That(Checks.Redirect(await Upload(student,apply,new(){["UseDefaultCv"]="true",["DefaultCvVersion"]=version},null)),"Application submits immutable default CV without a new upload");
        var application=await app.ReadAsync(db=>db.InternshipApplications.Where(x=>x.PositionId==positions[0]).Select(x=>new{x.ApplicationId,x.CvFileUrl}).SingleAsync());
        c.That(application.CvFileUrl==oldKey,"Application retains the exact selected CV version");
        form=await Use<StudentCvService,StudentCvForm>(app,s=>s.LoadAsync(f.Student));
        var b=Pdf("B");c.That(Checks.Redirect(await Upload(student,url,new(){["Version"]=form.Version},b)),"Student safely replaces default CV");
        c.That((await (await employer.GetAsync("/InternshipFiles/cv/"+application.ApplicationId)).Content.ReadAsByteArrayAsync()).SequenceEqual(a),"Replacing CV preserves old bytes in an existing application");
        c.That((await (await student.GetAsync(url+"/Download")).Content.ReadAsByteArrayAsync()).SequenceEqual(b),"Default download now serves replacement bytes");
        c.That((await Upload(student,url,new(){["Version"]=form.Version},Pdf("STALE"))).StatusCode==HttpStatusCode.Conflict,"Stale upload cannot replace a newer CV");
        var second="/Student/Internships/Apply/"+positions[1];
        c.That((await Upload(student,second,new(){["UseDefaultCv"]="true",["DefaultCvVersion"]=version},null)).StatusCode==HttpStatusCode.Conflict,"Application form detects a changed default CV");
        var current=await Use<StudentCvService,StudentCvForm>(app,s=>s.LoadAsync(f.Student));
        c.That((await Upload(student,second,new(){["UseDefaultCv"]="true",["DefaultCvVersion"]=current.Version},b)).StatusCode==HttpStatusCode.UnprocessableEntity,"Server rejects conflicting new-file and default-CV selections");
        var managed=Path.Combine(app.TempRoot,"internship","cv");var originalFiles=Directory.GetFiles(managed).Order().ToArray();
        await app.ReadAsync(async db=>{await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER reject_default_cv BEFORE UPDATE OF DefaultCvUrl ON Students BEGIN SELECT RAISE(ABORT,'isolated CV failure'); END;");return 0;});
        c.That((await Upload(student,url,new(){["Version"]=current.Version},Pdf("ROLLBACK"))).StatusCode==HttpStatusCode.Conflict,"Database failure returns controlled CV error");
        c.That(Directory.GetFiles(managed).Order().SequenceEqual(originalFiles),"Failed CV transaction removes only its unreferenced new file");
        await app.ReadAsync(async db=>{await db.Database.ExecuteSqlRawAsync("DROP TRIGGER reject_default_cv;");return 0;});
        var orphan=Path.Combine(managed,Guid.NewGuid().ToString("N")+".pdf");await File.WriteAllBytesAsync(orphan,Pdf("ORPHAN"));
        c.That(Checks.Redirect(await Upload(student,url,new(){["Version"]=current.Version},Pdf("C"))),"Later upload succeeds after rollback");
        c.That(!File.Exists(orphan) && Directory.GetFiles(managed).Length==2,"Cleanup retains referenced application/current CV and removes abandoned replacements");
        c.That(Checks.Redirect(await Upload(student,second,new(),Pdf("DIRECT"))),"Separate application can still upload a new CV");
        c.That((await peer.GetAsync("/InternshipFiles/cv/"+application.ApplicationId)).StatusCode==HttpStatusCode.NotFound,"Application CV also enforces record ownership");
    }
}
