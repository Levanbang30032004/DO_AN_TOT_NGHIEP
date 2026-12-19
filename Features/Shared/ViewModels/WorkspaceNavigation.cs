using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Http;

namespace DoAnTotNghiep.Features.Shared.ViewModels;

public sealed record WorkspaceLink(string Label,string Url,string Icon,string[] Paths,string? Module=null,string? QueryKey=null,string? QueryValue=null);
public sealed record WorkspaceGroup(string Key,string Label,IReadOnlyList<WorkspaceLink> Links);
public sealed record WorkspaceMenu(IReadOnlyList<WorkspaceGroup> Groups,WorkspaceGroup? CurrentGroup,WorkspaceLink? Current);

// One route map for sidebar and breadcrumb. It controls presentation only;
// controller/service authorization remains responsible for every operation.
public static class WorkspaceNavigation
{
    public static WorkspaceMenu Build(string role,HttpRequest request,bool stage3,bool workflow,string? module=null,bool selfFound=false)
    {
        var groups=new List<WorkspaceGroup>();
        WorkspaceLink L(string label,string url,string icon,params string[] paths)=>new(label,url,icon,paths.Length==0?[url.Split('?')[0]]:paths);
        WorkspaceLink M(string label,string url,string icon,string m,params string[] paths)=>L(label,url,icon,paths) with{Module=m};
        void G(string key,string title,params WorkspaceLink[] links)=>groups.Add(new(key,title,links));
        var root="/"+role;
        G("overview","Tổng quan",L("Tổng quan",AppRoles.Dashboard(role),"dashboard"),L("Thông báo của tôi","/Notifications","bell-o"));
        if(role==AppRoles.Admin){
            G("training","Quản lý đào tạo",L("Sinh viên","/Admin/Students","users"),L("Giảng viên và tài khoản","/Admin/Accounts","user"),L("Khoa, ngành, lớp và học kỳ","/Admin/Catalogs","sitemap"),
                L("Chương trình đào tạo","/Admin/Training","graduation-cap"),L("Tiếp nhận học phần","/Admin/CourseEnrollments","list-alt"));
            var internship=new List<WorkspaceLink>{L("Đợt thực tập","/Admin/InternshipRounds","calendar","/Admin/InternshipRounds","/Admin/InternshipRounds/Create","/Admin/InternshipRounds/Edit","/Admin/InternshipRounds/Details","/Admin/InternshipRounds/Schedule","/Admin/InternshipRounds/Transition")};
            if(stage3){internship.Add(M("Phân công giảng viên","/Admin/Supervision?module=Internship","user-plus","Internship","/Admin/Supervision"));if(workflow)internship.Add(L("Phương án và phản hồi","/Admin/Supervision/Plans","comments-o"));internship.Add(L("Doanh nghiệp đối tác","/Admin/Partners","building-o"));internship.Add(L("Nguyện vọng cơ sở thực tập","/Admin/InternshipPreferences","list-ol"));internship.Add(L("Phân bổ thực tập","/Admin/InternshipAllocation","random"));}
            internship.Add(L("Kết quả tiếp nhận","/Admin/InternshipRounds/Placements","check-circle-o","/Admin/InternshipRounds/Placements","/Admin/InternshipRounds/Placement"));
            internship.Add(M("Tiến độ thực tập","/Admin/Progress?Module=Internship","tasks","Internship","/Admin/Progress"));G("internship","Thực tập chuyên ngành",internship.ToArray());
            G("recruitment","Tuyển dụng thực tập",L("Quản lý tin tuyển","/Admin/InternshipRounds/Positions","briefcase","/Admin/InternshipRounds/Positions","/Admin/InternshipRounds/Position","/Admin/InternshipRounds/ReviewPosition"),
                L("Tin chờ xét duyệt","/Admin/InternshipRounds/Positions?status=Pending","clock-o","/Admin/InternshipRounds/Positions") with{QueryKey="status",QueryValue="Pending"},L("Hồ sơ ứng tuyển","/Admin/InternshipRounds/Applications","file-text-o"));
            var thesis=new List<WorkspaceLink>{L("Đợt khóa luận","/Admin/ThesisRounds","calendar")};
            if(stage3)thesis.Add(M("Phân công giảng viên","/Admin/Supervision?module=Thesis","user-plus","Thesis","/Admin/Supervision"));
            if(stage3)thesis.Add(L("Sinh viên và đề tài","/Admin/ThesisAgreement","book"));
            thesis.Add(L("Danh mục đề tài","/Admin/ThesisTopics","lightbulb-o"));thesis.Add(L("Nhóm và mốc báo cáo","/Admin/ThesisWorkflow","users"));thesis.Add(M("Tiến độ khóa luận","/Admin/Progress?Module=Thesis","tasks","Thesis","/Admin/Progress"));
            if(stage3){thesis.Add(L("Hội đồng bảo vệ","/Admin/ThesisDefense","users","/Admin/ThesisDefense","/Admin/ThesisDefense/Council","/Admin/ThesisDefense/Schedule"));thesis.Add(L("Lịch và hồ sơ bảo vệ","/Admin/Defense","calendar-check-o"));}G("thesis","Đồ án tốt nghiệp",thesis.ToArray());
            var grading=new List<WorkspaceLink>{L("Phiếu đánh giá","/Admin/Evaluations","check-square-o"),L("Mẫu và tiêu chí đánh giá","/Admin/Rubrics","list-alt"),L("Đánh giá thực tập","/Admin/InternshipGrading","briefcase")};
            if(stage3)grading.Add(L("Đánh giá đồ án tốt nghiệp","/Admin/ThesisDefense/Grading","graduation-cap","/Admin/ThesisDefense/Grading","/Admin/ThesisDefense/Policy","/Admin/ThesisDefense/Batch"));
            grading.Add(L("Công bố kết quả học phần","/Admin/FinalResults","check-circle-o"));G("grading","Đánh giá và kết quả",grading.ToArray());
            G("management","Quản trị",L("Duyệt doanh nghiệp","/Admin/Registrations","building"),L("Quản lý thông báo","/Admin/Notifications","bullhorn"),L("Nhật ký hệ thống","/Admin/AuditLogs","history"),L("Thống kê và xuất báo cáo","/Admin/Reports","bar-chart"));
        }else if(role==AppRoles.Student){
            var internship=new List<WorkspaceLink>();if(stage3){internship.Add(M("Học phần và giảng viên hướng dẫn",root+"/Supervision","user","Internship"));internship.Add(L("Nguyện vọng cơ sở thực tập",root+"/InternshipPreferences","list-ol"));internship.Add(L("Nơi thực tập và tiếp nhận",root+"/Allocations","building"));}
            internship.Add(M("Tiến độ, nhật ký và báo cáo",root+"/Progress?Module=Internship","tasks","Internship",root+"/Progress"));internship.Add(L("Hồ sơ thực tập",root+"/Internships/Placements","folder-open-o",root+"/Internships/Placements",root+"/Internships/Placement",root+"/Internships/Diary",root+"/Internships/EditDiary",root+"/Internships/Report"));G("internship","Thực tập chuyên ngành",internship.ToArray());
            G("recruitment","Tuyển dụng thực tập",L("Tìm vị trí thực tập",root+"/Internships","briefcase",root+"/Internships",root+"/Internships/Position",root+"/Internships/Apply"),L("Hồ sơ ứng tuyển",root+"/Internships/Applications","file-text-o"),L("CV của tôi",root+"/Cv","file-pdf-o"));
            var thesis=new List<WorkspaceLink>();if(stage3)thesis.Add(L("Khóa luận của tôi",root+"/ThesisAgreement","book"));thesis.Add(L("Nhóm khóa luận",root+"/ThesisGroups","users"));thesis.Add(L("Đề tài và báo cáo nhóm",root+"/Thesis","folder-open-o"));thesis.Add(M("Tiến độ khóa luận",root+"/Progress?Module=Thesis","tasks","Thesis",root+"/Progress"));if(stage3)thesis.Add(L("Lịch và hồ sơ bảo vệ",root+"/Defense","calendar-check-o"));G("thesis","Đồ án tốt nghiệp",thesis.ToArray());
            G("results","Kết quả học tập",L("Kết quả từng học phần",root+"/Results","bar-chart"));
        }else if(role==AppRoles.Lecturer){
            if(stage3&&workflow)G("plans","Phân công hướng dẫn",L("Phương án cần phản hồi",root+"/Supervision/Plans","comments-o"));
            G("internship","Thực tập chuyên ngành",L("Sinh viên được hướng dẫn",root+"/Supervision","address-book"),L("Sinh viên thực tập",root+"/Internships/Placements","users",root+"/Internships"),L("Kết quả tiếp nhận",root+"/Allocations","building"),M("Tiến độ và thẩm định",root+"/Progress?Module=Internship","tasks","Internship",root+"/Progress"));
            G("thesis","Đồ án tốt nghiệp",L("Sinh viên và đề tài",root+"/ThesisAgreement","book"),L("Đề tài đề xuất",root+"/ThesisTopics","lightbulb-o"),L("Nhóm và báo cáo khóa luận",root+"/Thesis","users"),M("Tiến độ và thẩm định",root+"/Progress?Module=Thesis","tasks","Thesis",root+"/Progress"));
            G("grading","Đánh giá và hội đồng",L("Phiếu đánh giá được giao",root+"/Evaluations","check-square-o"),L("Nhiệm vụ và lịch bảo vệ",root+"/Defense","graduation-cap"));
        }else if(role==AppRoles.Employer){
            G("recruitment","Tuyển dụng thực tập",L("Tin tuyển thực tập",root+"/Internships","briefcase",root+"/Internships",root+"/Internships/Position",root+"/Internships/Edit"),L("Đăng tin thực tập",root+"/Internships/Create","plus-circle"),L("Hồ sơ ứng tuyển",root+"/Internships/Applications","file-text-o"));
            G("internship","Quản lý thực tập sinh",L("Sinh viên nhà trường giới thiệu",root+"/Allocations","building"),L("Sinh viên đang thực tập",root+"/Internships/Placements","users",root+"/Internships/Placements",root+"/Internships/Placement"),L("Tiến độ, nhật ký và báo cáo",root+"/Progress?Module=Internship","tasks",root+"/Progress"));
            G("grading","Đánh giá được giao",L("Đánh giá thực tập",root+"/Evaluations","check-square-o"),L("Hồ sơ đánh giá đồ án",root+"/Defense","graduation-cap"));
        }
        G("account","Tài khoản và hỗ trợ",L(role==AppRoles.Employer?"Hồ sơ doanh nghiệp":"Hồ sơ cá nhân","/Account/Profile","user-circle-o"),L("Đổi mật khẩu","/Account/ChangePassword","lock"),L("Hướng dẫn quy trình","/Home/Guide","question-circle"),L("Trang công khai","/","external-link"));
        if (selfFound && role is AppRoles.Student or AppRoles.Admin or AppRoles.Lecturer)
        {
            var index = groups.FindIndex(g => g.Key == "internship");
            if (index >= 0)
            {
                var group = groups[index];
                var label = role == AppRoles.Admin ? "Xét duyệt nơi thực tập tự tìm" :
                    role == AppRoles.Student ? "Đăng ký nơi thực tập tự tìm" : "Sinh viên thực tập tự tìm";
                groups[index] = group with { Links = [.. group.Links, L(label, root + "/SelfFoundInternships", "map-marker")] };
            }
        }
        if(!stage3){
            var disabled=new[]{"/Training","/Supervision","/ThesisAgreement","/InternshipPreferences","/InternshipAllocation","/Allocations","/Defense","/ThesisDefense"};
            for(var i=0;i<groups.Count;i++)groups[i]=groups[i] with{Links=groups[i].Links.Where(l=>!disabled.Any(p=>l.Url.Contains(p,StringComparison.OrdinalIgnoreCase))).ToArray()};
        }
        var path=request.Path.Value?.TrimEnd('/')??"";var selectedModule=request.Query["module"].FirstOrDefault()??module??"Internship";
        if(path.Contains("/Progress/Thesis/",StringComparison.OrdinalIgnoreCase))selectedModule="Thesis";
        if(path.Contains("/Progress/Internship/",StringComparison.OrdinalIgnoreCase))selectedModule="Internship";
        int Score(WorkspaceLink link){if(link.Module!=null&&!link.Module.Equals(selectedModule,StringComparison.OrdinalIgnoreCase))return -1;if(link.QueryKey!=null&&!string.Equals(request.Query[link.QueryKey],link.QueryValue,StringComparison.OrdinalIgnoreCase))return -1;
            var matches=link.Paths.Where(p=>path.Equals(p.TrimEnd('/'),StringComparison.OrdinalIgnoreCase)||p!="/"&&path.StartsWith(p.TrimEnd('/')+"/",StringComparison.OrdinalIgnoreCase));
            // A role root is its dashboard, never a fallback for every page.
            var score=matches.Select(p=>p.Length).DefaultIfEmpty(-1).Max();if(link.Url==AppRoles.Dashboard(role)&&path!=AppRoles.Dashboard(role))return -1;return score<0?-1:score+(link.QueryKey!=null?100:0);}
        var current=groups.SelectMany(g=>g.Links).Select(l=>new{Link=l,Score=Score(l)}).Where(x=>x.Score>=0).OrderByDescending(x=>x.Score).FirstOrDefault()?.Link;
        return new(groups,current==null?null:groups.Single(g=>g.Links.Contains(current)),current);
    }
}
