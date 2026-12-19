using DoAnTotNghiep.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Data;

public partial class DoAnDbContext
{
    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        ConfigureStage3(modelBuilder);
        ConfigureSelfFoundInternship(modelBuilder);
        // 0 là hạn mức hợp lệ do Admin đặt. Luôn gửi giá trị đã chọn, không để EF
        // bỏ qua số 0 khi INSERT rồi dùng default 15/8 của SQL Server.
        modelBuilder.Entity<Lecturer>().Property(l => l.MaxInternshipQuota).ValueGeneratedNever();
        modelBuilder.Entity<Lecturer>().Property(l => l.MaxThesisQuota).ValueGeneratedNever();
    }
}
