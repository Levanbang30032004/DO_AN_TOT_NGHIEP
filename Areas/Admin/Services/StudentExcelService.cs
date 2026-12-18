using DoAnTotNghiep.Areas.Admin.ViewModels;
using System.Globalization;
using System.IO.Compression;
using ClosedXML.Excel;
namespace DoAnTotNghiep.Areas.Admin.Services;

public sealed class StudentExcelService
{
    public const int MaxRows = 10_000;
    public const long MaxFileBytes = 10 * 1024 * 1024;
    private const int LegacyColumnCount = 5;
    private const int GpaColumn = 6;
    private const int CreditsColumn = 7;
    private static readonly string[] Headers = ["MaSinhVien", "HoTen", "Email", "Lop", "SoDienThoai", "GPA", "TinChiTichLuy"];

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
        var lastColumn = sheet.LastColumnUsed(XLCellsUsedOptions.Contents)?.ColumnNumber() ?? 0;
        if (lastColumn is not (LegacyColumnCount or CreditsColumn))
            throw new InvalidDataException("Dùng đúng 5 cột của mẫu cũ hoặc 7 cột của mẫu mới.");
        for (var column = 1; column <= lastColumn; column++)
        {
            var cell = sheet.Cell(1, column);
            // Chấp nhận tên cột đã phát hành ở mẫu 7 cột trước khi chuẩn hóa.
            var header = cell.HasFormula ? "" : cell.GetString().Trim();
            var previousCreditsHeader = column == CreditsColumn && header == "Tín chỉ tích lũy";
            if (header != Headers[column - 1] && !previousCreditsHeader)
                throw new InvalidDataException($"Sai tiêu đề ở cột {column}. Tên cột cần là {Headers[column - 1]}.");
        }
        var lastRow = sheet.LastRowUsed(XLCellsUsedOptions.Contents)?.RowNumber() ?? 1;
        if (lastRow > MaxRows + 1) throw new InvalidDataException($"Mỗi file tối đa {MaxRows} dòng dữ liệu, từ dòng 2 đến {MaxRows + 1}.");
        var rows = new List<StudentImportInput>();
        for (var row = 2; row <= lastRow; row++)
        {
            var cells = Enumerable.Range(1, LegacyColumnCount).Select(col => sheet.Cell(row, col)).ToArray();
            var hasFormula = cells.Any(c => c.HasFormula);
            // Không tính công thức từ file tải lên; cột mã/điện thoại nên có định dạng Text.
            var values = cells.Select(c => c.HasFormula ? "" : c.GetFormattedString(CultureInfo.InvariantCulture).Trim()).ToArray();
            var gpa = sheet.Cell(row, GpaColumn);
            var credits = sheet.Cell(row, CreditsColumn);
            var gpaText = ReadAcademicCell(gpa);
            var creditsText = ReadAcademicCell(credits);
            if (!hasFormula && !gpa.HasFormula && !credits.HasFormula && values.All(string.IsNullOrEmpty)
                && string.IsNullOrEmpty(gpaText) && string.IsNullOrEmpty(creditsText))
                continue;
            rows.Add(new(row, values[0], values[1], values[2], values[3], values[4], hasFormula,
                gpaText, creditsText, gpa.HasFormula, credits.HasFormula));
        }
        if (rows.Count == 0) throw new InvalidDataException("File chưa có dòng dữ liệu sinh viên.");
        return rows;
    }

    private static string? ReadAcademicCell(IXLCell cell)
    {
        if (cell.HasFormula) return null;
        // Đọc số gốc để định dạng hiển thị Excel không che mất chữ số thập phân.
        return cell.DataType switch
        {
            XLDataType.Blank => null,
            XLDataType.Number => cell.GetDouble().ToString("R", CultureInfo.InvariantCulture),
            XLDataType.Text => cell.GetString().Trim(),
            _ => "Kiểu ô không phải số"
        };
    }

    public byte[] Template(IReadOnlyList<string> classNames)
    {
        using var book = new XLWorkbook();
        var sheet = book.AddWorksheet("SinhVien");
        for (var i = 0; i < Headers.Length; i++) sheet.Cell(1, i + 1).Value = Headers[i];
        var header = sheet.Range(1, 1, 1, CreditsColumn);
        header.Style.Font.Bold = true;
        header.Style.Font.FontColor = XLColor.White;
        header.Style.Fill.BackgroundColor = XLColor.FromHtml("#233C54");
        sheet.Row(1).Height = 24;
        sheet.Columns(1, LegacyColumnCount).Style.NumberFormat.Format = "@";
        sheet.Columns(1, LegacyColumnCount).Width = 26;
        sheet.Column(3).Width = 34;
        sheet.Column(GpaColumn).Width = 14;
        sheet.Column(GpaColumn).Style.NumberFormat.Format = "0.00";
        sheet.Column(CreditsColumn).Width = 22;
        sheet.Column(CreditsColumn).Style.NumberFormat.Format = "0";
        sheet.Range(2, GpaColumn, MaxRows + 1, GpaColumn).CreateDataValidation().Decimal.Between(0, 4);
        sheet.Range(2, CreditsColumn, MaxRows + 1, CreditsColumn).CreateDataValidation().WholeNumber.Between(0, int.MaxValue);
        sheet.SheetView.FreezeRows(1);
        var classes = book.AddWorksheet("DanhSachLop");
        classes.Cell(1, 1).Value = "Lớp hiện có (điền đúng tên vào cột Lop)";
        for (var i = 0; i < classNames.Count; i++) classes.Cell(i + 2, 1).Value = classNames[i];
        classes.Column(1).Width = 55;
        var guide = book.AddWorksheet("HuongDan");
        string[] notes =
        [
            "HƯỚNG DẪN NHẬP DANH SÁCH SINH VIÊN",
            "Nhập ở trang SinhVien từ dòng 2. Giữ nguyên tiêu đề và thứ tự cột.",
            "Chọn đúng tên lớp trong DanhSachLop. Giữ mã sinh viên và số điện thoại ở dạng văn bản.",
            "GPA thang 4, từ 0 đến 4, tối đa hai chữ số thập phân. Ví dụ 3,25 hoặc 3.25.",
            "Bỏ trống GPA khi chưa có điểm. GPA dưới 2 vẫn được cấp tài khoản.",
            "Tín chỉ tích lũy là số nguyên không âm. Bỏ trống sẽ lưu mặc định 0.",
            "Dán giá trị thay cho công thức. Mã sinh viên hoặc email đã có sẽ bị bỏ qua.",
            "Tối đa 10.000 dòng dữ liệu và 10 MB mỗi tệp .xlsx."
        ];
        for (var i = 0; i < notes.Length; i++) guide.Cell(i + 1, 1).Value = notes[i];
        guide.Cell(1, 1).Style.Font.Bold = true;
        guide.Column(1).Width = 104;
        using var output = new MemoryStream();
        book.SaveAs(output);
        return output.ToArray();
    }
}
