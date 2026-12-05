using DoAnTotNghiep.Areas.Admin.ViewModels;
using Microsoft.Extensions.Caching.Memory;

namespace DoAnTotNghiep.Areas.Admin.Services;

public sealed class SupervisionPreviewStore(TimeProvider? clock=null) : IDisposable
{
    private readonly TimeProvider time=clock??TimeProvider.System;
    private readonly MemoryCache cache=new(new MemoryCacheOptions{SizeLimit=100000});
    public void Save(SupervisionPreview preview){
        var lifetime=preview.Expires-time.GetUtcNow();
        if(lifetime<=TimeSpan.Zero){cache.Remove(preview.Token);return;}
        // Include the preserved roster and lecturer summaries in the cache
        // budget as well as new candidates; a mostly assigned round can still
        // have a large preview payload.
        var size=preview.Rows.Count+preview.Balance.Count+preview.Balance.Sum(b=>b.Students.Count);
        cache.Set(preview.Token,preview,new MemoryCacheEntryOptions{AbsoluteExpirationRelativeToNow=lifetime,Size=Math.Max(1,size)});
    }
    public SupervisionPreview? Read(Guid id,int owner){
        if(!cache.TryGetValue(id,out SupervisionPreview? p)||p==null)return null;
        if(p.Expires<=time.GetUtcNow()){cache.Remove(id);return null;}
        return p.Owner==owner?p:null;
    }
    public void Remove(Guid id)=>cache.Remove(id);
    public void Dispose()=>cache.Dispose();
}
