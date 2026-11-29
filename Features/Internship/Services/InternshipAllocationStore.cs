using DoAnTotNghiep.Features.Internship.ViewModels;
using Microsoft.Extensions.Caching.Memory;

namespace DoAnTotNghiep.Features.Internship.Services;

public sealed class InternshipAllocationStore:IDisposable
{
    private readonly MemoryCache cache=new(new MemoryCacheOptions{SizeLimit=100000});
    public void Save(AllocationPreview preview)=>cache.Set(preview.Token,preview,new MemoryCacheEntryOptions{AbsoluteExpiration=preview.Expires,Size=Math.Max(1,preview.Rows.Count)});
    public AllocationPreview? Read(Guid token,int actor)=>cache.TryGetValue(token,out AllocationPreview? p)&&p?.Actor==actor?p:null;
    public void Remove(Guid token)=>cache.Remove(token);
    public void Dispose()=>cache.Dispose();
}
