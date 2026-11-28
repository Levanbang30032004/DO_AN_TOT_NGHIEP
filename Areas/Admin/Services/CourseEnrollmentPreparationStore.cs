using DoAnTotNghiep.Areas.Admin.ViewModels;
using Microsoft.Extensions.Caching.Memory;

namespace DoAnTotNghiep.Areas.Admin.Services;

public sealed class CourseEnrollmentPreparationStore(IMemoryCache cache, TimeProvider clock)
{
    public void Save(int actorId, CoursePreparationSnapshot snapshot) => cache.Set("CoursePreparation:" + actorId,
        snapshot, clock.GetUtcNow().AddMinutes(15));
    public CoursePreparationSnapshot? Read(int actorId, Guid token)
    {
        var snapshot = cache.Get<CoursePreparationSnapshot>("CoursePreparation:" + actorId);
        return snapshot?.Token == token ? snapshot : null;
    }
    public void Remove(int actorId,Guid token) { if(Read(actorId,token)!=null)cache.Remove("CoursePreparation:"+actorId); }
}
