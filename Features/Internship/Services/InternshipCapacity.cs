using DoAnTotNghiep.Data;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Internship.Services;

public sealed class InternshipSeat
{
    public int PlacementId {get;init;}
    public int? PositionId {get;init;}
    public int? CompanyId {get;init;}
    public int RoundId {get;init;}
    public int StudentId {get;init;}
    public string Status {get;init;}="";
}
public static class InternshipCapacity
{
    // One occupancy definition for both channels; an application alone does not
    // reserve a seat. Pending school placements do; dropped history does not.
    public static IQueryable<InternshipSeat> Seats(DoAnDbContext db)=>db.Stage3Enabled
        ?db.InternshipPlacements.Where(p=>p.Status!="Dropped").Select(p=>new InternshipSeat{PlacementId=p.PlacementId,PositionId=p.PositionId??(p.Application==null?null:(int?)p.Application.PositionId),CompanyId=p.CompanyId,RoundId=p.InternshipRoundId,StudentId=p.StudentId,Status=p.Status})
        :db.InternshipPlacements.Where(p=>p.Status!="Dropped").Select(p=>new InternshipSeat{PlacementId=p.PlacementId,PositionId=p.Application==null?null:(int?)p.Application.PositionId,CompanyId=p.CompanyId,RoundId=p.InternshipRoundId,StudentId=p.StudentId,Status=p.Status});
    public static Task<int> CompanyAsync(DoAnDbContext db,int userId)=>db.Companies.Where(c=>c.CompanyNavigation.UserId==userId).Select(c=>c.CompanyId).SingleAsync();
    public static Task<int[]> OwnersAsync(DoAnDbContext db,int companyId)=>db.Companies.Where(c=>c.CompanyId==companyId&&c.CompanyNavigation!=null).Select(c=>c.CompanyNavigation.UserId).ToArrayAsync();
    public static async Task<int> OwnerAsync(DoAnDbContext db,int companyId){var owners=await OwnersAsync(db,companyId);InternshipSupport.Require(owners.Length==1,"Doanh nghiệp cần tài khoản Employer đã được xác minh.",409);return owners[0];}
    public static async Task LockAsync(DoAnDbContext db){
        await DoAnTotNghiep.Features.Shared.Services.ManagementSupport.LockAsync(db);
        if(db.Database.IsSqlServer())await db.Database.ExecuteSqlRawAsync("DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource='GV04.Capacity',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000; IF @r<0 THROW 51301,'Capacity lock unavailable.',1;");
    }
}
