using DoAnTotNghiep.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Data;

public partial class DoAnDbContext
{
    private void ConfigureGv05(ModelBuilder model)
    {
        var diary=model.Entity<InternshipDiary>();
        if(!Stage3Enabled){
            diary.Ignore(d=>d.EvidenceFileUrl).Ignore(d=>d.EnterpriseRevisionRequired)
                .Ignore(d=>d.LecturerRevisionRequired).Ignore(d=>d.RowVersion);
            return;
        }
        diary.Property(d=>d.EvidenceFileUrl).HasMaxLength(500);
        diary.Property(d=>d.EnterpriseRevisionRequired).HasDefaultValue(false);
        diary.Property(d=>d.LecturerRevisionRequired).HasDefaultValue(false);
        diary.Property(d=>d.RowVersion).IsRowVersion();
    }
}
