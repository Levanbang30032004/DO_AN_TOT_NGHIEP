using DoAnTotNghiep.Areas.Admin.ViewModels;
using Microsoft.Extensions.Caching.Memory;

namespace DoAnTotNghiep.Areas.Admin.Services;

public sealed class SupervisionPreviewStore : IDisposable
{
    private readonly MemoryCache cache=new(new MemoryCacheOptions{SizeLimit=100000});
    public void Save(SupervisionPreview preview)=>cache.Set(preview.Token,preview,new MemoryCacheEntryOptions{
        AbsoluteExpiration=preview.Expires,Size=Math.Max(1,preview.Rows.Count)});
    public SupervisionPreview? Read(Guid id,int owner)=>cache.TryGetValue(id,out SupervisionPreview? p)&&p?.Owner==owner?p:null;
    public void Remove(Guid id)=>cache.Remove(id);
    public void Dispose()=>cache.Dispose();
}
