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
        cache.Set(preview.Token,preview,new MemoryCacheEntryOptions{AbsoluteExpirationRelativeToNow=lifetime,Size=Math.Max(1,preview.Rows.Count)});
    }
    public SupervisionPreview? Read(Guid id,int owner){
        if(!cache.TryGetValue(id,out SupervisionPreview? p)||p==null)return null;
        if(p.Expires<=time.GetUtcNow()){cache.Remove(id);return null;}
        return p.Owner==owner?p:null;
    }
    public void Remove(Guid id)=>cache.Remove(id);
    public void Dispose()=>cache.Dispose();
}
