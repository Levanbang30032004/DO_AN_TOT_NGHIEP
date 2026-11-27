namespace DoAnTotNghiep.Areas.Admin.ViewModels;

public sealed record AdminTableRow(IReadOnlyList<string> Cells, string Status, string StatusLabel, string StatusCss);
public sealed record AdminStatusOption(string Value, string Label);
public sealed record AdminTableViewModel(string Heading, string Description, IReadOnlyList<string> Columns,
    IReadOnlyList<AdminTableRow> Rows, IReadOnlyList<AdminStatusOption> StatusOptions);
