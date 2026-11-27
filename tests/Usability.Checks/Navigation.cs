using System.Net;
using System.Text.RegularExpressions;
using DoAnTotNghiep.Security;
using Stage1Checks;

namespace Stage4Checks;

internal static partial class Entry
{
    private static readonly Dictionary<string,string[]> UsableRoutes=new() {
        ["admin"]=["/Admin","/Admin/Accounts","/Admin/Accounts/CreateLecturer","/Admin/Students","/Admin/Students/Create","/Admin/Students/Import","/Admin/Catalogs?kind=Departments","/Admin/Catalogs?kind=Majors","/Admin/Catalogs?kind=Classes","/Admin/Catalogs?kind=Terms","/Admin/Registrations","/Admin/InternshipRounds","/Admin/InternshipRounds/Create","/Admin/InternshipRounds/Positions","/Admin/InternshipRounds/Applications","/Admin/InternshipRounds/Placements","/Admin/ThesisRounds","/Admin/ThesisRounds/Create","/Admin/ThesisTopics","/Admin/ThesisWorkflow","/Admin/Rubrics","/Admin/Rubrics/Create","/Admin/Evaluations","/Admin/FinalResults","/Admin/FinalResults?Module=Thesis","/Admin/Reports","/Admin/Notifications"],
        ["student"]=["/Student","/Student/Internships","/Student/Internships/Applications","/Student/Internships/Placements","/Student/ThesisGroups","/Student/Thesis","/Student/Results"],
        ["lecturer"]=["/Lecturer","/Lecturer/Internships","/Lecturer/ThesisTopics","/Lecturer/ThesisTopics/Create","/Lecturer/Thesis","/Lecturer/Evaluations"],
        ["employer"]=["/Employer","/Employer/Internships","/Employer/Internships/Create","/Employer/Internships/Applications","/Employer/Internships/Placements","/Employer/Evaluations"]
    };
    private static async Task Navigate(TestApp app,Checks c,Fixture f)
    {
        foreach(var (name,entries) in UsableRoutes) {
            using var client=await c.Login(name);var seen=new HashSet<string>();var queue=new Queue<(string,int)>(entries.Concat(new[] {"/Account/Profile","/Account/EditProfile","/Account/ChangePassword","/Notifications","/Home/About","/Home/Guide"}).Select(url=>(url,0)));
            while(queue.TryDequeue(out var next)) {
                var url=next.Item1;if(!seen.Add(url))continue;
                using var response=await FollowLocal(client,url);c.That(response.StatusCode==HttpStatusCode.OK,"Rendered destination opens for "+name+": "+url);
                if(response.Content.Headers.ContentType?.MediaType!="text/html")continue;
                var html=await response.Content.ReadAsStringAsync();
                foreach(Match form in Regex.Matches(html,@"<form\b[^>]*>.*?</form>",RegexOptions.Singleline|RegexOptions.IgnoreCase)) {
                    if(Regex.IsMatch(form.Value,@"method\s*=\s*""post""",RegexOptions.IgnoreCase))
                        c.That(form.Value.Contains("__RequestVerificationToken"),"Rendered POST form includes CSRF: "+name+" "+url);
                }
                if(next.Item2>=1)continue;
                foreach(Match link in Regex.Matches(html,"<a\\b[^>]*href=\"([^\"]+)\"",RegexOptions.IgnoreCase)) {
                    var href=Checks.Decode(link.Groups[1].Value);if(!href.StartsWith('/') || href.StartsWith("//") || href.StartsWith("/Account/Logout"))continue;
                    var parsed=new Uri(new Uri("http://localhost"+url),href);queue.Enqueue((parsed.PathAndQuery,1));
                }
            }
            Console.WriteLine("NAVIGATION: "+name+" "+seen.Count+" distinct destinations requested");
            foreach(var suffix in new[] {"?page=-1","?page=2147483647"})
                c.That((await client.GetAsync(entries[1]+suffix)).StatusCode==HttpStatusCode.OK,"List safely clamps requested page: "+name+suffix);
        }
        using var admin=await c.Login("admin");using var student=await c.Login("student");
        foreach(var url in new[] {"/Admin/FinalResults?Module=Wrong","/Admin/Reports?Kind=Wrong","/Admin/Registrations?status=Wrong"}) {
            var response=await admin.GetAsync(url);c.That((int)response.StatusCode is >=400 and <500,"Invalid filter returns controlled client error: "+url);
        }
        c.That((await student.GetAsync("/Student/Internships/Placement/2147483647")).StatusCode==HttpStatusCode.NotFound,"Unknown record is a controlled 404");
        c.That((await student.GetAsync("/Student/Results/Internship/"+f.MissingPlacement)).StatusCode==HttpStatusCode.NotFound,"Student cannot view another person's unpublished result");
        using var guest=app.Client();c.That(Checks.Denied(await guest.GetAsync("/Admin/FinalResults")),"Anonymous protected link redirects to login");
    }
    private static async Task<HttpResponseMessage> FollowLocal(HttpClient client,string url)
    {
        for(var attempt=0;attempt<7;attempt++) {
            var response=await client.GetAsync(url);
            if(response.StatusCode is not (HttpStatusCode.Redirect or HttpStatusCode.MovedPermanently or HttpStatusCode.SeeOther or HttpStatusCode.TemporaryRedirect or HttpStatusCode.PermanentRedirect))return response;
            var destination=response.Headers.Location ?? throw new InvalidOperationException("Redirect lacks Location");
            if(destination.IsAbsoluteUri && destination.Host!="localhost")throw new InvalidOperationException("Unexpected external redirect");
            url=destination.IsAbsoluteUri?destination.PathAndQuery:destination.ToString();response.Dispose();
        }
        throw new InvalidOperationException("Local navigation redirect loop");
    }
}
