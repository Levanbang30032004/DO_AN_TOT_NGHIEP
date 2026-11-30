using System.Data;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Evaluation.Services;
public sealed record GradeBatch(Guid Token,int Owner,DateTimeOffset Expires,IReadOnlyList<ResultPreview> Rows)
{public string Module {get;init;}="Internship";}
public sealed class GradeBatchStore:IDisposable
{
    private readonly MemoryCache cache=new(new MemoryCacheOptions{SizeLimit=10000});
    public void Save(GradeBatch b)=>cache.Set(b.Token,b,new MemoryCacheEntryOptions{AbsoluteExpiration=b.Expires,Size=Math.Max(1,b.Rows.Count)});
    public GradeBatch? Read(Guid token,int owner)=>cache.TryGetValue(token,out GradeBatch? b)&&b?.Owner==owner?b:null;
    public void Remove(Guid token)=>cache.Remove(token);
    public void Dispose()=>cache.Dispose();
}
public sealed partial class FinalResultService
{
    public Task<GradeBatch> PrepareBatch(int admin,int[] ids,GradeBatchStore store)=>PrepareBatchFor(admin,"Internship",ids,store);
    public Task<GradeBatch> PrepareThesisBatch(int admin,int[] ids,GradeBatchStore store)=>PrepareBatchFor(admin,"Thesis",ids,store);
    private async Task<GradeBatch> PrepareBatchFor(int admin,string module,int[] ids,GradeBatchStore store)
    {
        await Admin(admin);GradingRules.Require(ids.Length is >0 and <=100&&ids.Distinct().Count()==ids.Length,"Chọn 1–100 hồ sơ thực tập duy nhất.");
        var rows=new List<ResultPreview>();foreach(var id in ids)rows.Add(await PreviewAsync(admin,module,id));
        var batch=new GradeBatch(Guid.NewGuid(),admin,clock.GetUtcNow().AddMinutes(15),rows){Module=module};store.Save(batch);return batch;
    }
    public async Task<int> ConfirmBatch(int admin,Guid token,GradeBatchStore store)
    {
        await Admin(admin);var batch=store.Read(token,admin);GradingRules.Require(batch!=null&&batch.Expires>=clock.GetUtcNow(),"Xem trước không thuộc bạn/đã hết hạn/đã được xử lý.",409);
        var valid=batch!.Rows.Where(r=>r.Token.Length>0).ToArray();GradingRules.Require(valid.Length>0,"Chưa có hồ sơ đủ điều kiện công bố.");
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);await ManagementSupport.LockAsync(db);
        try{var count=0;foreach(var r in valid.OrderBy(r=>r.Result.Slot.Id))if(await PublishInternal(admin,batch.Module,r.Result.Slot.Id,r.Token,false))count++;
            await tx.CommitAsync();store.Remove(token);return count;
        }catch{db.ChangeTracker.Clear();throw;}
    }
}
