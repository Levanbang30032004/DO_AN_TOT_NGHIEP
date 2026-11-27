using System.Text.Json.Serialization;
using ClosedXML.Excel;

namespace DoAnTotNghiep.Areas.Admin.Services;

// Chỉ dùng trong bộ nhớ để tạo file Admin. Không dùng làm model nhận/trả JSON hoặc HTML.
public sealed record StudentHandoverCredential(string StudentCode, string FullName, string Email,
    string ClassName, [property: JsonIgnore] string TemporaryPassword)
{
    public override string ToString() => $"Student handover {StudentCode}: [credential redacted]";
}

public static class StudentHandoverExcel
{
    public static byte[] Create(IReadOnlyList<StudentHandoverCredential> rows)
    {
        if (rows.Count is 0 or > StudentExcelService.MaxRows) throw new ArgumentOutOfRangeException(nameof(rows));
        using var book = new XLWorkbook();
        var accounts = book.AddWorksheet("TaiKhoan");
        string[] headers = ["MaSinhVien", "HoTen", "EmailDangNhap", "Lop", "MatKhauBanDau", "DoiMatKhau"];
        for (var col = 0; col < headers.Length; col++) accounts.Cell(1, col + 1).Value = headers[col];
        var mail = book.AddWorksheet("TronThuRieng");
        mail.Cell(1, 1).Value = "NguoiNhan";
        mail.Cell(1, 2).Value = "TieuDe";
        mail.Cell(1, 3).Value = "NoiDungRieng";
        for (var i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            accounts.Cell(i + 2, 1).Value = r.StudentCode;
            accounts.Cell(i + 2, 2).Value = r.FullName;
            accounts.Cell(i + 2, 3).Value = r.Email;
            accounts.Cell(i + 2, 4).Value = r.ClassName;
            accounts.Cell(i + 2, 5).Value = r.TemporaryPassword;
            accounts.Cell(i + 2, 6).Value = "Tự nguyện";
            mail.Cell(i + 2, 1).Value = r.Email;
            mail.Cell(i + 2, 2).Value = "Nhà trường cấp tài khoản sinh viên";
            mail.Cell(i + 2, 3).Value = $"Chào {r.FullName}, nhà trường cấp tài khoản cho mã sinh viên {r.StudentCode}, lớp {r.ClassName}. " +
                $"Email đăng nhập: {r.Email}. Mật khẩu ban đầu: {r.TemporaryPassword}. " +
                "Bạn có thể đăng nhập và sử dụng ngay các chức năng được phân quyền. Khi muốn đổi mật khẩu, vào Hồ sơ cá nhân → Đổi mật khẩu. Không chia sẻ thông tin này.";
        }
        accounts.Columns(1, 6).Style.NumberFormat.Format = "@";
        accounts.Columns(1, 6).Width = 26;
        accounts.Column(2).Width = 34;
        accounts.Column(3).Width = 45;
        mail.Column(1).Width = 45;
        mail.Column(2).Width = 38;
        mail.Column(3).Width = 100;
        mail.Column(3).Style.Alignment.WrapText = true;
        foreach (var sheet in new[] { accounts, mail })
        {
            sheet.Row(1).Style.Font.Bold = true;
            sheet.SheetView.FreezeRows(1);
            sheet.RangeUsed()!.SetAutoFilter();
        }
        var guide = book.AddWorksheet("HuongDanAdmin");
        guide.Cell(1, 1).Value = "FILE RIÊNG CHO ADMIN — KHÔNG GỬI FILE TỔNG CHO SINH VIÊN";
        guide.Cell(2, 1).Value = "Mỗi sinh viên chỉ nhận dòng của mình qua kênh riêng của nhà trường.";
        guide.Cell(3, 1).Value = "Sheet TronThuRieng dùng để trộn thư tự động: mỗi dòng là một người nhận và chỉ có thông tin của người đó.";
        guide.Cell(4, 1).Value = "Dùng địa chỉ website do nhà trường thông báo. Localhost chỉ truy cập từ máy chạy website.";
        guide.Cell(5, 1).Value = "Đổi mật khẩu hoàn toàn tự nguyện. Sinh viên sử dụng tài khoản ngay sau khi đăng nhập. Database chỉ lưu mật khẩu đã băm.";
        guide.Cell(6, 1).Value = "Hệ thống chỉ phát file một lần. Giữ bản tải ở nơi kiểm soát quyền truy cập; cấp lại mật khẩu nếu mất/lộ.";
        guide.Cell(7, 1).Value = "Chuẩn bị dữ liệu trộn thư không có nghĩa đã gửi email. Chỉ gửi bằng hộp thư/kênh chính thức được nhà trường cho phép.";
        guide.Column(1).Width = 120;
        guide.Column(1).Style.Alignment.WrapText = true;
        using var stream = new MemoryStream();
        book.SaveAs(stream);
        return stream.ToArray();
    }
}
