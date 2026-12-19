using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;

namespace DoAnTotNghiep.Features.Internship.Services;

public sealed record PreferenceChoiceSnapshot(int Priority,int PositionId,int CompanyId,string Company,string Title,string PositionVersion);
public sealed record PreferenceRevision(int Version,int EnrollmentId,int RoundId,int StudentId,Guid RequestId,int ActorId,DateTimeOffset SavedAt,string SourceVersion,string PreviousHash,PreferenceChoiceSnapshot[] Choices,string EligibilityVersion);
public sealed record PreferenceHistory(PreferenceRevision[] Revisions,string Hash){public PreferenceRevision? Current=>Revisions.LastOrDefault();}

// A dedicated journal: no SQL business writes, no FIXLAB-03 files or purposes.
public sealed class InternshipPreferenceStore(InternshipPreferenceDeployment deployment)
{
    public const int MaximumEventBytes=1024*1024;
    private sealed record Head(int Version,string Hash);
    private readonly Lazy<IDataProtector> protector=new(()=>{
            var provider=DataProtectionProvider.Create(new DirectoryInfo(deployment.Keys),b=>{
                b.SetApplicationName(deployment.Application);if(OperatingSystem.IsWindows())b.ProtectKeysWithDpapi();
            });
            return provider.CreateProtector("Internship.PreferenceJournal.v1");
    });
    private IDataProtector Protector=>protector.Value;
    private string Folder(int round,int student){if(round<=0||student<=0)throw new IOException("Sai định danh kho.");var p=Path.Combine(deployment.Root,round.ToString(System.Globalization.CultureInfo.InvariantCulture),student.ToString(System.Globalization.CultureInfo.InvariantCulture));InternshipPreferenceDeployment.SafePath(p);return p;}
    public async Task<FileStream> LockAsync(int round,int student)
    {
        var folder=Folder(round,student);Directory.CreateDirectory(folder);var start=System.Diagnostics.Stopwatch.StartNew();
        while(true){try{return new FileStream(Path.Combine(folder,"writer.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);}catch(IOException)when(start.ElapsedMilliseconds<2000){await Task.Delay(40);}catch(IOException){throw new InternshipRuleException("Danh sách đang được xử lý ở phiên khác. Vui lòng thử lại.",409);}}
    }
    public async Task<FileStream> LockRoundAsync(int round)
    {
        if(round<=0)throw new InternshipRuleException("Không tìm thấy đợt.",404);var folder=Path.Combine(deployment.Root,round.ToString(System.Globalization.CultureInfo.InvariantCulture));InternshipPreferenceDeployment.SafePath(folder);Directory.CreateDirectory(folder);var start=System.Diagnostics.Stopwatch.StartNew();
        while(true){try{return new FileStream(Path.Combine(folder,"snapshot.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);}catch(IOException)when(start.ElapsedMilliseconds<5000){await Task.Delay(40);}catch(IOException){throw new InternshipRuleException("Đợt đang được xử lý. Vui lòng thử lại.",409);}}
    }
    internal async Task<bool> HasCurrentAsync(int round, int student)
    {
        var folder = Folder(round, student);
        if (!Directory.Exists(folder)) return false;
        await using var handle = await LockAsync(round, student);
        return Read(round, student).Current != null;
    }
    private static string Hash(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes));
    private void Binding(IDataProtector p)
    {
        Directory.CreateDirectory(deployment.Root);var file=Path.Combine(deployment.Root,"environment.dat");
        InternshipPreferenceDeployment.SafePath(file);
        if(!File.Exists(file)){
            if(Directory.EnumerateFiles(deployment.Root,"*.pref",SearchOption.AllDirectories).Any())throw new IOException("Thiếu định danh kho; cần khôi phục checkpoint.");
            try{Atomic(file,p.Protect(Encoding.UTF8.GetBytes(deployment.Identity)),false);}catch(IOException)when(File.Exists(file)){}
        }
        if(Encoding.UTF8.GetString(p.Unprotect(File.ReadAllBytes(file)))!=deployment.Identity)throw new IOException("Kho không thuộc môi trường đã cấu hình.");
    }
    private static void Atomic(string target,byte[] data,bool replace)
    {
        var temp=target+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None,8192,FileOptions.WriteThrough)){stream.Write(data);stream.Flush(true);}File.Move(temp,target,replace);}
        finally{if(File.Exists(temp))File.Delete(temp);}
    }
    private static byte[] Bounded(string path){var info=new FileInfo(path);if(info.Length<=0||info.Length>MaximumEventBytes)throw new IOException("Kích thước journal không hợp lệ.");return File.ReadAllBytes(path);}
    // Caller holds the per-student cross-process lock for reads and writes.
    public PreferenceHistory Read(int round,int student)
    {
        try{
            var p=Protector;Binding(p);var folder=Folder(round,student);var files=Directory.GetFiles(folder,"*.pref").Order(StringComparer.Ordinal).ToArray();
            if(files.Length>1000)throw new IOException("Journal vượt giới hạn vận hành; cần đối chiếu.");
            var headFile=Path.Combine(folder,"head.dat");InternshipPreferenceDeployment.SafePath(headFile);Head? head=File.Exists(headFile)?JsonSerializer.Deserialize<Head>(p.Unprotect(Bounded(headFile))):null;
            if(files.Length>0&&head==null)throw new IOException("Thiếu checkpoint journal.");
            var revisions=new List<PreferenceRevision>();var hash="";
            for(var i=0;i<files.Length;i++){
                if(Path.GetFileName(files[i])!=$"{i+1:D8}.pref")throw new IOException("Thiếu phiên bản journal.");
                InternshipPreferenceDeployment.SafePath(files[i]);var bytes=Bounded(files[i]);var row=JsonSerializer.Deserialize<PreferenceRevision>(p.Unprotect(bytes))??throw new IOException("Journal rỗng.");
                if(row.Version!=i+1||row.RoundId!=round||row.StudentId!=student||row.ActorId!=student||row.PreviousHash!=hash||row.RequestId==Guid.Empty||row.Choices is not{Length:>0}||row.Choices.Any(c=>c==null||c.PositionId<=0)||
                    !row.Choices.Select(c=>c.Priority).SequenceEqual(Enumerable.Range(1,row.Choices.Length))||row.Choices.Select(c=>c.CompanyId).Distinct().Count()!=row.Choices.Length||row.Choices.Select(c=>c.PositionId).Distinct().Count()!=row.Choices.Length||revisions.Any(x=>x.RequestId==row.RequestId))throw new IOException("Chuỗi journal không hợp lệ.");
                hash=Hash(bytes);revisions.Add(row);
                if(head?.Version==row.Version&&head.Hash!=hash)throw new IOException("Checkpoint không khớp journal.");
            }
            // One fully durable event can precede its head after a crash. The next
            // locked write repairs the head, never discards or replays that event.
            if(head!=null&&(head.Version<0||head.Version>files.Length||files.Length-head.Version>1||head.Version==0&&head.Hash!=""))throw new IOException("Mất đuôi journal hoặc checkpoint không hợp lệ.");
            return new(revisions.ToArray(),hash);
        }catch(Exception e)when(e is IOException or CryptographicException or JsonException or UnauthorizedAccessException){throw new InternshipRuleException("Kho nguyện vọng không kiểm chứng được. Đã chặn thao tác để bảo toàn dữ liệu; liên hệ quản trị để khôi phục checkpoint và keys.",409);}
    }
    public PreferenceRevision Append(PreferenceHistory history,PreferenceRevision row)
    {
        try{
        var folder=Folder(row.RoundId,row.StudentId);var p=Protector;var head=Path.Combine(folder,"head.dat");
        if(history.Revisions.Length>=1000||row.Version!=history.Revisions.Length+1||row.PreviousHash!=history.Hash)throw new InternshipRuleException("Phiên bản nguyện vọng không hợp lệ.",409);
        var plain=JsonSerializer.SerializeToUtf8Bytes(row);
        if(plain.Length>MaximumEventBytes)throw new InternshipRuleException("Danh sách vượt giới hạn kỹ thuật 1 MiB của một phiên bản lưu trữ. Không có lựa chọn nào bị cắt hoặc lưu một phần; vui lòng liên hệ quản trị.",413);
        var bytes=p.Protect(plain);
        if(bytes.Length>MaximumEventBytes)throw new InternshipRuleException("Phiên bản mã hóa vượt giới hạn kỹ thuật 1 MiB. Danh sách chưa được lưu và không bị cắt; vui lòng liên hệ quản trị.",413);
        Atomic(head,p.Protect(JsonSerializer.SerializeToUtf8Bytes(new Head(history.Revisions.Length,history.Hash))),true);
        Atomic(Path.Combine(folder,$"{row.Version:D8}.pref"),bytes,false);
        Atomic(head,p.Protect(JsonSerializer.SerializeToUtf8Bytes(new Head(row.Version,Hash(bytes)))),true);return row;
        }catch(Exception e)when(e is IOException or UnauthorizedAccessException or CryptographicException){throw new InternshipRuleException("Chưa xác nhận được việc lưu nguyện vọng. Hãy tải lại để đối chiếu phiên bản đã lưu trước khi thử lại; liên hệ quản trị nếu lỗi tiếp diễn.",409);}
    }
}
