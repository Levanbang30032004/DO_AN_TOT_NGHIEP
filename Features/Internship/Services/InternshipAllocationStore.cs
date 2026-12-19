using DoAnTotNghiep.Features.Internship.ViewModels;
using Microsoft.Extensions.Caching.Memory;

namespace DoAnTotNghiep.Features.Internship.Services;

public sealed class InternshipAllocationStore(TimeProvider? clock=null):IDisposable
{
    private readonly TimeProvider time=clock??TimeProvider.System;
    private readonly MemoryCache cache=new(new MemoryCacheOptions{SizeLimit=100000});
    public void Save(AllocationPreview preview){
        var lifetime=preview.Expires-time.GetUtcNow();
        if(lifetime<=TimeSpan.Zero){cache.Remove(preview.Token);return;}
        cache.Set(preview.Token,preview,new MemoryCacheEntryOptions{AbsoluteExpirationRelativeToNow=lifetime,Size=Math.Max(1,preview.Rows.Count)});
    }
    public AllocationPreview? Read(Guid token,int actor){
        if(!cache.TryGetValue(token,out AllocationPreview? p)||p==null)return null;
        if(p.Expires<=time.GetUtcNow()){cache.Remove(token);return null;}
        return p.Actor==actor?p:null;
    }
    public void Remove(Guid token)=>cache.Remove(token);
    internal bool HasProposedPlacement(int round, int student) => cache.Keys.OfType<Guid>().Any(token =>
        cache.TryGetValue(token, out AllocationPreview? preview) && preview is { Demo: false } &&
        preview.RoundId == round && preview.Expires > time.GetUtcNow() &&
        preview.Rows.Any(row => row.StudentId == student && row.PositionId != null && row.Error == null));
    public void Dispose()=>cache.Dispose();
}
