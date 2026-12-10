namespace DoAnTotNghiep.Areas.Admin.ViewModels;

public sealed record AuditEventRow(long Id,DateTime At,string Actor,string Action,string Entity,string? EntityId);
public sealed record AuditEventPage(string? Search,string? Action,int Page,int Total,IReadOnlyList<AuditEventRow> Rows,IReadOnlyList<string> Actions)
{public int Pages=>Math.Max(1,(Total+19)/20);}
