using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using Stage1Checks;

namespace Gv08Checks;
internal static partial class Entry
{
    private static void DemoCacheContracts(){
        var clock=new ChecksClock();clock.Advance(TimeSpan.FromDays(-100));
        using var supervisors=new SupervisionPreviewStore(clock);using var allocations=new InternshipAllocationStore(clock);
        var one=new SupervisionPreview(Guid.NewGuid(),7,"Internship",1,"Auto","Synthetic","Synthetic",clock.GetUtcNow().AddMinutes(15),"v",false,[]);
        var two=new AllocationPreview(Guid.NewGuid(),7,1,false,"Auto","Synthetic","Synthetic","v",clock.GetUtcNow().AddMinutes(15),[],[]);
        supervisors.Save(one);allocations.Save(two);
        Check(supervisors.Read(one.Token,7)!=null,"Historical business clock does not prematurely expire supervisor preview");
        Check(allocations.Read(two.Token,7)!=null,"Historical business clock does not prematurely expire allocation preview");
        Check(supervisors.Read(one.Token,8)==null&&allocations.Read(two.Token,8)==null,"Preview owner isolation is preserved");
        clock.Advance(TimeSpan.FromMinutes(15));
        Check(supervisors.Read(one.Token,7)==null,"Supervisor preview expires at exact15-minute business deadline");
        Check(allocations.Read(two.Token,7)==null,"Allocation preview expires at exact15-minute business deadline");
        clock.Advance(TimeSpan.FromMinutes(-1));
        Check(supervisors.Read(one.Token,7)==null&&allocations.Read(two.Token,7)==null,"Observed expired tokens cannot revive after clock restoration");
        var expired=one with{Token=Guid.NewGuid(),Expires=clock.GetUtcNow()};supervisors.Save(expired);
        Check(supervisors.Read(expired.Token,7)==null,"Already-expired preview is never stored");
        var future=one with{Token=Guid.NewGuid(),Expires=clock.GetUtcNow().AddMinutes(15)};supervisors.Save(future);supervisors.Remove(future.Token);
        Check(supervisors.Read(future.Token,7)==null,"Explicitly removed token cannot replay");
        Console.WriteLine($"Passed: {passed}, Failed: 0, Skipped: 0; no database or host involved");
    }
}
