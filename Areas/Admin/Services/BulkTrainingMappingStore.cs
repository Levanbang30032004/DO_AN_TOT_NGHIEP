using DoAnTotNghiep.Areas.Admin.ViewModels;
using Microsoft.Extensions.Caching.Memory;

namespace DoAnTotNghiep.Areas.Admin.Services;
public sealed class BulkTrainingMappingStore(IMemoryCache cache,TimeProvider clock)
{
    public void Save(BulkMappingPreview preview)=>cache.Set(("BulkTrainingMapping",preview.Actor),preview,clock.GetUtcNow().AddMinutes(15));
    public BulkMappingPreview? Read(int actor,Guid token)
    {
        var p=cache.Get<BulkMappingPreview>(("BulkTrainingMapping",actor));return p?.Token==token?p:null;
    }
    public void Remove(int actor)=>cache.Remove(("BulkTrainingMapping",actor));
}
