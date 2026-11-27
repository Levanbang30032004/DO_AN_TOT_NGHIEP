using DoAnTotNghiep.Areas.Admin.ViewModels;
using System.Globalization;
using System.IO.Compression;
using ClosedXML.Excel;
namespace DoAnTotNghiep.Areas.Admin.Services;

public sealed class StudentExcelService
{
    public const int MaxRows = 10_000;
    public const long MaxFileBytes = 10 * 1024 * 1024;
    private static readonly string[] Headers = ["MaSinhVien", "HoTen", "Email", "Lop", "SoDienThoai"];

    public async Task<IReadOnlyList<StudentImportInput>> ReadAsync(IFormFile file)
    {
        if (!Path.GetExtension(file.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase) ||
            file.Length is <= 0 or > MaxFileBytes)
            throw new InvalidDataException("Chọn file .xlsx không quá 10 MB.");
        using var stream = new MemoryStream();
        await file.CopyToAsync(stream);
        stream.Position = 0;
        // Giới hạn dữ liệu giải nén trước khi thư viện nạp workbook vào bộ nhớ.
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true))
        {
            if (archive.Entries.Count > 1000 || archive.Entries.Sum(e => e.Length) > 64 * 1024 * 1024 ||
                archive.Entries.Any(e => e.FullName.EndsWith("vbaProject.bin", StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException("File quá lớn sau giải nén hoặc chứa macro. Hãy dùng file mẫu .xlsx.");
        }
        stream.Position = 0;
        using var book = new XLWorkbook(stream);
        var sheet = book.Worksheets.FirstOrDefault() ?? throw new InvalidDataException("File chưa có worksheet.");
        for (var column = 1; column <= Headers.Length; column++)
            if (sheet.Cell(1, column).HasFormula || sheet.Cell(1, column).GetString().Trim() != Headers[column - 1])
                throw new InvalidDataException("Dòng tiêu đề phải theo mẫu: MaSinhVien, HoTen, Email, Lop, SoDienThoai.");
        var lastRow = sheet.LastRowUsed(XLCellsUsedOptions.Contents)?.RowNumber() ?? 1;
        if (lastRow > MaxRows + 1) throw new InvalidDataException($"Mỗi file tối đa {MaxRows} dòng dữ liệu, từ dòng 2 đến {MaxRows + 1}.");
        if ((sheet.LastColumnUsed(XLCellsUsedOptions.Contents)?.ColumnNumber() ?? 0) > Headers.Length)
            throw new InvalidDataException("Worksheet sinh viên chỉ được có 5 cột theo file mẫu.");
        var rows = new List<StudentImportInput>();
        for (var row = 2; row <= lastRow; row++)
        {
            var cells = Enumerable.Range(1, 5).Select(col => sheet.Cell(row, col)).ToArray();
            var hasFormula = cells.Any(c => c.HasFormula);
            // Không tính công thức từ file tải lên; cột mã/điện thoại nên có định dạng Text.
            var values = cells.Select(c => c.HasFormula ? "" : c.GetFormattedString(CultureInfo.InvariantCulture).Trim()).ToArray();
            if (!hasFormula && values.All(string.IsNullOrEmpty)) continue;
            rows.Add(new(row, values[0], values[1], values[2], values[3], values[4], hasFormula));
        }
        if (rows.Count == 0) throw new InvalidDataException("File chưa có dòng dữ liệu sinh viên.");
        return rows;
    }

    public byte[] Template(IReadOnlyList<string> classNames)
    {
        using var book = new XLWorkbook();
        var sheet = book.AddWorksheet("SinhVien");
        for (var i = 0; i < Headers.Length; i++) sheet.Cell(1, i + 1).Value = Headers[i];
        sheet.Range(1, 1, 1, 5).Style.Font.Bold = true;
        sheet.Columns(1, 5).Style.NumberFormat.Format = "@";
        sheet.Columns(1, 5).Width = 26;
        sheet.SheetView.FreezeRows(1);
        var classes = book.AddWorksheet("DanhSachLop");
        classes.Cell(1, 1).Value = "Lớp hiện có (điền đúng tên vào cột Lop)";
        for (var i = 0; i < classNames.Count; i++) classes.Cell(i + 2, 1).Value = classNames[i];
        classes.Column(1).Width = 55;
        using var output = new MemoryStream();
        book.SaveAs(output);
        return output.ToArray();
    }
}
