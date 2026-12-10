namespace DoAnTotNghiep.Features.Shared.ViewModels;

public sealed record DashboardMetric(string Label, int Value, string Icon, string Color = "")
{public string? Url {get;init;} public string Scope {get;init;}="Trong phạm vi tài khoản";}
public sealed record DashboardEntry(string Title, string Detail, string Status)
{public string? Url {get;init;}}
public sealed record DashboardTask(string Title,string Detail,string Url,string Action);
public sealed record DashboardCourse(string Module,string Round,string Status,string? Supervisor,string? Company,string? Position,string? Topic,string Next,string Url)
{public string? Schedule {get;init;}}
public sealed record DashboardNotice(string Title,DateTime At,string Url);
public sealed record DashboardViewModel(string RoleCode, string Description,
    IReadOnlyList<DashboardMetric> Metrics, string RecentHeading, IReadOnlyList<DashboardEntry> Recent)
{
    public IReadOnlyList<DashboardTask> Tasks {get;init;}=[];
    public IReadOnlyList<DashboardCourse> Courses {get;init;}=[];
    public IReadOnlyList<DashboardNotice> Notices {get;init;}=[];
    public string Scope {get;init;}="Số liệu từ hồ sơ chính thức; thống kê từng học phần độc lập.";
    public IReadOnlyList<string> Messages {get;init;}=[];
}
