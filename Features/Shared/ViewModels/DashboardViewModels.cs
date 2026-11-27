namespace DoAnTotNghiep.Features.Shared.ViewModels;

public sealed record DashboardMetric(string Label, int Value, string Icon, string Color = "");
public sealed record DashboardEntry(string Title, string Detail, string Status);
public sealed record DashboardViewModel(string RoleCode, string Description,
    IReadOnlyList<DashboardMetric> Metrics, string RecentHeading, IReadOnlyList<DashboardEntry> Recent);
