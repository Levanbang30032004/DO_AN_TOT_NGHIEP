using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using Microsoft.AspNetCore.DataProtection;

namespace DoAnTotNghiep.Features.Shared.Services;

// Immutable encrypted events under the existing private supervision directory.
// No SQL schema, public files, mutable head pointer, or writes to school-plan.dat.
public sealed class SupervisionWorkflowStore
{
    private const int MaxBytes=32*1024*1024,MaxEvents=1024;
    private readonly IConfiguration configuration;
    private readonly IWebHostEnvironment environment;
    private readonly IDataProtector protector;
    private readonly ISupervisionWorkflowFaults faults;
    private readonly SupervisionWorkflowDeployment deployment;
    public bool Enabled=>bool.TryParse(configuration["Supervision:Workflow:Enabled"],out var enabled)&&enabled;
    public SupervisionWorkflowStore(IWebHostEnvironment environment,IDataProtectionProvider protection,IConfiguration configuration,ISupervisionWorkflowFaults faults,SupervisionWorkflowDeployment? deployment=null)
    {
        this.configuration=configuration;this.environment=environment;this.faults=faults;this.deployment=deployment??new(configuration,environment);
        protector=protection.CreateProtector("DoAnTotNghiep.Supervision.Workflow.Event.v1");
    }
    private string Root
    {
        get{
            var root=Path.GetFullPath(Path.Combine(configuration["Supervision:DraftDirectory"]??Path.Combine(environment.ContentRootPath,"App_Data","Supervision"),"plans"));
            var web=Path.GetFullPath(environment.WebRootPath??Path.Combine(environment.ContentRootPath,"wwwroot"));
            if(root.Equals(web,StringComparison.OrdinalIgnoreCase)||root.StartsWith(web+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Kho phương án không được đặt trong wwwroot.");
            Safe(root);return root;
        }
    }
    private static void Safe(string path)
    {
        for(var current=Path.GetFullPath(path);!string.IsNullOrEmpty(current);current=Path.GetDirectoryName(current)??"")
            if((File.Exists(current)||Directory.Exists(current))&&(File.GetAttributes(current)&FileAttributes.ReparsePoint)!=0)
                throw new InvalidDataException("Kho phương án chứa liên kết/reparse point; đã chặn truy cập.");
    }
    private string RoundPath(string module,int round)
    {
        if(module is not ("Internship" or "Thesis")||round<=0)throw new InvalidDataException("Phạm vi kho phương án không hợp lệ.");
        var path=Path.Combine(Root,module,round.ToString(CultureInfo.InvariantCulture));Safe(path);return path;
    }
    private string PlanPath(string module,int round,Guid id)
    {if(id==Guid.Empty)throw new InvalidDataException("Mã phương án không hợp lệ.");var path=Path.Combine(RoundPath(module,round),id.ToString("N"));Safe(path);return path;}
    public async Task<IAsyncDisposable> LockAsync(string module,int round,CancellationToken cancellationToken=default)
    {
        if(!Enabled)throw new InvalidOperationException("Workflow phân công chưa được bật.");
        EnsureBinding(false);var directory=RoundPath(module,round);Directory.CreateDirectory(directory);Safe(directory);
        var path=Path.Combine(directory,"writer.lock");var timer=Stopwatch.StartNew();
        while(true){
            cancellationToken.ThrowIfCancellationRequested();Safe(path);
            try{return new FileStream(path,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);}
            catch(IOException)when(timer.Elapsed<TimeSpan.FromSeconds(10)){await Task.Delay(40,cancellationToken);}
        }
    }
    public SupervisionPlan? Read(string module,int round,Guid id)
    {
        EnsureBinding(false);return ReadCore(module,round,id);
    }
    private SupervisionPlan? ReadCore(string module,int round,Guid id)
    {
        var directory=PlanPath(module,round,id);if(!Directory.Exists(directory))return null;
        var files=Directory.GetFiles(directory,"*.evt").Order(StringComparer.Ordinal).ToArray();
        if(files.Length>MaxEvents)throw new InvalidDataException("Phương án vượt giới hạn lịch sử an toàn.");
        SupervisionPlan? result=null;var previous="";var sequence=0;
        foreach(var file in files){
            Safe(file);if(Path.GetFileName(file)!=(sequence+1).ToString("D8",CultureInfo.InvariantCulture)+".evt"||new FileInfo(file).Length>MaxBytes)
                throw new InvalidDataException("Chuỗi phiên bản phương án thiếu hoặc không hợp lệ; cần khôi phục kho.");
            var bytes=File.ReadAllBytes(file);Safe(file);var plain=protector.Unprotect(bytes);
            var entry=JsonSerializer.Deserialize<StoredEvent>(plain)??throw new InvalidDataException("Không đọc được phương án.");
            if(entry.Format!=1||entry.Sequence!=++sequence||entry.PreviousHash!=previous||entry.State.Sequence!=sequence||entry.State.Id!=id||entry.State.Module!=module||entry.State.RoundId!=round)
                throw new InvalidDataException("Chuỗi phương án bị thay đổi hoặc khôi phục thiếu phiên bản.");
            previous=Convert.ToHexString(SHA256.HashData(bytes));result=entry.State with{ChainHash=previous};
        }
        return result;
    }
    public SupervisionPlan Append(SupervisionPlan? before,SupervisionPlan state,string action)
    {
        var sequence=(before?.Sequence??0)+1;
        if(sequence>MaxEvents||state.Versions.Count is <1 or >30||state.Versions.Sum(v=>v.Replies.Count)>5000)throw new InvalidDataException("Đã đạt giới hạn lịch sử của phương án; không ghi thêm để bảo vệ kho.");
        var directory=PlanPath(state.Module,state.RoundId,state.Id);Directory.CreateDirectory(directory);Safe(directory);
        var current=Read(state.Module,state.RoundId,state.Id);
        if(current?.Sequence!=before?.Sequence||current?.ChainHash!=before?.ChainHash)throw new IOException("Phương án đã thay đổi, hãy tải lại.");
        state=state with{Sequence=sequence};var record=new StoredEvent(1,sequence,before?.ChainHash??"",action,state);
        var bytes=protector.Protect(JsonSerializer.SerializeToUtf8Bytes(record));if(bytes.Length>MaxBytes)throw new InvalidDataException("Phương án quá lớn để ghi an toàn.");
        var target=Path.Combine(directory,sequence.ToString("D8",CultureInfo.InvariantCulture)+".evt");
        var temporary=Path.Combine(directory,"."+Guid.NewGuid().ToString("N")+".tmp");
        using(var stream=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None,4096,FileOptions.WriteThrough)){stream.Write(bytes);stream.Flush(true);}
        faults.Hit("BeforeFilePublish");Safe(directory);File.Move(temporary,target,false);Safe(target);faults.Hit("AfterFilePublish");
        return state with{ChainHash=Convert.ToHexString(SHA256.HashData(bytes))};
    }
    public IReadOnlyList<SupervisionPlan> List()
    {
        if(!Enabled||!Directory.Exists(Root))return [];
        EnsureBinding(false);return ListCore();
    }
    private IReadOnlyList<SupervisionPlan> ListCore()
    {
        var list=new List<SupervisionPlan>();
        foreach(var module in new[]{"Internship","Thesis"}){
            var modulePath=Path.Combine(Root,module);Safe(modulePath);if(!Directory.Exists(modulePath))continue;
            foreach(var roundPath in Directory.GetDirectories(modulePath)){
                Safe(roundPath);if(!int.TryParse(Path.GetFileName(roundPath),out var round)||round<=0)throw new InvalidDataException("Thư mục đợt không hợp lệ trong kho phương án.");
                foreach(var planPath in Directory.GetDirectories(roundPath)){
                    Safe(planPath);if(!Guid.TryParseExact(Path.GetFileName(planPath),"N",out var id))throw new InvalidDataException("Thư mục phương án không hợp lệ.");
                    var plan=ReadCore(module,round,id);if(plan!=null)list.Add(plan);
                }
            }
        }
        return list.OrderByDescending(p=>p.Created).ToArray();
    }
    // One-time, explicit offline adoption for the already approved trial store.
    // It verifies every encrypted chain first; no controller exposes adoption.
    public void AdoptExistingTrialBinding()
    {
        if(deployment.Mode!="Trial")throw new InvalidDataException("Không được tự tiếp nhận kho chưa gắn môi trường trên main.");
        _=ListCore();EnsureBinding(true);
    }
    private void EnsureBinding(bool adopt)
    {
        var root=Root;var file=Path.Combine(root,"deployment.dat");Safe(file);
        if(File.Exists(file)){
            var value=System.Text.Encoding.UTF8.GetString(protector.Unprotect(File.ReadAllBytes(file)));
            if(value!=deployment.Identity)throw new InvalidDataException("Kho phương án thuộc môi trường/SQL/keys khác. Không sao chép dữ liệu thử vào main.");return;
        }
        if(!adopt&&Directory.Exists(root)&&ListCore().Count>0)throw new InvalidDataException("Kho cũ chưa gắn định danh môi trường. Cần công cụ tiếp nhận thử nghiệm đã kiểm chứng trước khi ghi.");
        Directory.CreateDirectory(root);Safe(root);
        var bytes=protector.Protect(System.Text.Encoding.UTF8.GetBytes(deployment.Identity));var temporary=Path.Combine(root,"."+Guid.NewGuid().ToString("N")+".binding.tmp");
        using(var stream=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None,4096,FileOptions.WriteThrough)){stream.Write(bytes);stream.Flush(true);}
        try{File.Move(temporary,file,false);}catch(IOException)when(File.Exists(file)){} // Another initializer won; validate its binding.
        EnsureBinding(false);
    }
    private sealed record StoredEvent(int Format,int Sequence,string PreviousHash,string Action,SupervisionPlan State);
}
