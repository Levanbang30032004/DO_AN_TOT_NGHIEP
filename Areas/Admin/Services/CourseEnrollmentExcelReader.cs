using System.Globalization;
using System.IO.Compression;
using ClosedXML.Excel;
using DoAnTotNghiep.Areas.Admin.ViewModels;

namespace DoAnTotNghiep.Areas.Admin.Services;

// Preparation only. The school-approved column mapping must be supplied by the server.
// This reader never accepts enrollment, provisions accounts or changes academic fields.
public sealed class CourseEnrollmentExcelReader
{
    public async Task<IReadOnlyList<CourseEnrollmentInput>> ReadAsync(IFormFile file, CourseEnrollmentColumns columns)
    {
        var headers = new[] { columns.StudentCode, columns.Module, columns.Round, columns.Cohort }.Where(s => s is not null).ToArray();
        if (string.IsNullOrWhiteSpace(columns.SheetName) || string.IsNullOrWhiteSpace(columns.StudentCode) ||
            headers.Any(string.IsNullOrWhiteSpace) || headers.Distinct(StringComparer.OrdinalIgnoreCase).Count() != headers.Length)
            throw new InvalidDataException("Cần ánh xạ cột và worksheet đã được đối chiếu với nguồn chính thức.");
        if (!Path.GetExtension(file.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase) || file.Length is <= 0 or > StudentExcelService.MaxFileBytes)
            throw new InvalidDataException("Chọn file .xlsx không quá 10 MB.");
        using var bytes = new MemoryStream();
        await using (var input = file.OpenReadStream())
        {
            var buffer = new byte[81920]; int count;
            while ((count = await input.ReadAsync(buffer)) > 0)
            {
                if (bytes.Length + count > StudentExcelService.MaxFileBytes || bytes.Length + count > file.Length)
                    throw new InvalidDataException("File vượt giới hạn dung lượng khai báo.");
                await bytes.WriteAsync(buffer.AsMemory(0, count));
            }
            if (bytes.Length != file.Length) throw new InvalidDataException("File tải lên chưa đầy đủ.");
        }
        bytes.Position = 0;
        using (var archive = new ZipArchive(bytes, ZipArchiveMode.Read, leaveOpen: true))
            if (archive.Entries.Count > 1000 || archive.Entries.Sum(e => e.Length) > 64L * 1024 * 1024 ||
                archive.Entries.Any(e => e.FullName.EndsWith("vbaProject.bin", StringComparison.OrdinalIgnoreCase) || e.FullName.Contains("externalLinks/", StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException("File chứa macro, liên kết ngoài hoặc vượt giới hạn giải nén.");
        bytes.Position = 0;
        using var book = new XLWorkbook(bytes);
        if (!book.TryGetWorksheet(columns.SheetName, out var sheet)) throw new InvalidDataException("Không tìm thấy worksheet theo ánh xạ nguồn.");
        var lastColumn = sheet.LastColumnUsed(XLCellsUsedOptions.Contents)?.ColumnNumber() ?? 0;
        if (lastColumn > 100) throw new InvalidDataException("Worksheet vượt giới hạn 100 cột xem trước.");
        var mapping = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var col = 1; col <= lastColumn; col++)
        {
            var cell = sheet.Cell(1, col);
            if (cell.HasFormula) throw new InvalidDataException("Tiêu đề không được chứa công thức.");
            var name = cell.GetString().Trim();
            if (headers.Contains(name, StringComparer.OrdinalIgnoreCase) && !mapping.TryAdd(name, col))
                throw new InvalidDataException("Cột được ánh xạ bị trùng trong nguồn.");
        }
        if (headers.Any(h => !mapping.ContainsKey(h!))) throw new InvalidDataException("Thiếu cột theo ánh xạ nguồn đã chọn.");
        var lastRow = sheet.LastRowUsed(XLCellsUsedOptions.Contents)?.RowNumber() ?? 1;
        if (lastRow > StudentExcelService.MaxRows + 1) throw new InvalidDataException("Danh sách vượt giới hạn 10.000 dòng dữ liệu.");
        var rows = new List<CourseEnrollmentInput>();
        for (var row = 2; row <= lastRow; row++)
        {
            string? Read(string? header)
            {
                if (header is null) return null;
                var cell = sheet.Cell(row, mapping[header]);
                if (cell.HasFormula) throw new InvalidDataException($"Dòng {row} chứa công thức; không tính công thức trong danh sách học phần.");
                // Number formats must not turn a fractional round ID into an integer.
                return cell.DataType == XLDataType.Number
                    ? cell.GetDouble().ToString("R", CultureInfo.InvariantCulture)
                    : cell.GetFormattedString(CultureInfo.InvariantCulture).Trim();
            }
            var code = Read(columns.StudentCode)!; var module = Read(columns.Module); var round = Read(columns.Round); var cohort = Read(columns.Cohort);
            if (new[] { code, module, round, cohort }.All(string.IsNullOrWhiteSpace)) continue;
            if (sheet.Cell(row, mapping[columns.StudentCode]).DataType == XLDataType.Number)
                throw new InvalidDataException($"Dòng {row}: mã sinh viên phải là Text để tránh mất số 0 đầu; cần đối chiếu nguồn.");
            int? roundId = null;
            if (!string.IsNullOrWhiteSpace(round))
            {
                if (!int.TryParse(round, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) || parsed <= 0)
                    throw new InvalidDataException($"Dòng {row}: mã đợt chưa hợp lệ.");
                roundId = parsed;
            }
            rows.Add(new(row, code, module, roundId, cohort));
        }
        if (rows.Count == 0) throw new InvalidDataException("Danh sách chưa có dòng dữ liệu.");
        return rows;
    }
}
