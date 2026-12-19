using System.Data.Common;
using System.Text.Json;
using DoAnTotNghiep.Data;

namespace DoAnTotNghiep.Features.Internship.Services;

public sealed record PreferenceReadiness(bool Enabled,string Message);
public sealed class InternshipPreferenceDeployment(IConfiguration config,IWebHostEnvironment env, Stage3SchemaState? schema = null)
{
    public string Get(string key)=>config["Internship:Preferences:"+key]?.Trim()??"";
    public string Root=>Path.Combine(Path.GetFullPath(config["Internship:FileDirectory"]??Path.Combine(env.ContentRootPath,"App_Data","InternshipFiles")),"preferences");
    public string Keys=>Get("KeyDirectory");
    public string Application=>"DoAnTotNghiep.InternshipPreferences."+Get("DeploymentId");
    public string Identity=>JsonSerializer.Serialize(new{Version=1,Application,Root,Keys,Mode=Get("Mode"),Server=Get("ExpectedServer").ToUpperInvariant(),Database=Get("ExpectedDatabase").ToUpperInvariant(),Environment=Get("ExpectedEnvironment")});
    public static void SafePath(string path)
    {
        for(var p=Path.GetFullPath(path);!string.IsNullOrEmpty(p);p=Path.GetDirectoryName(p)??"")
            if((Directory.Exists(p)||File.Exists(p))&&(File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)throw new IOException("Không cho phép reparse point trong kho nguyện vọng.");
    }
    public PreferenceReadiness Check(DbConnection connection)
    {
        PreferenceReadiness Off(string reason)=>new(false,reason);
        if(!bool.TryParse(Get("Enabled"),out var enabled)||!enabled)return Off("Nhà trường chưa mở tiếp nhận nguyện vọng trên môi trường này.");
        if(Get("Mode") is not("Trial" or "Production")||Get("DeploymentId").Length<8)return Off("Thiếu định danh triển khai nguyện vọng.");
        if(!connection.GetType().Name.Contains("SqlConnection",StringComparison.Ordinal)||Get("ExpectedServer")==""||Get("ExpectedDatabase")==""||
            !connection.DataSource.Equals(Get("ExpectedServer"),StringComparison.OrdinalIgnoreCase)||!connection.Database.Equals(Get("ExpectedDatabase"),StringComparison.OrdinalIgnoreCase)||env.EnvironmentName!=Get("ExpectedEnvironment"))return Off("SQL hoặc môi trường không khớp cấu hình nguyện vọng đã duyệt.");
        var isolatedRegression = connection.Database == Stage3SchemaVerifier.SelfFoundTrialDatabase &&
            env.IsDevelopment() && schema is { Enabled: true, SelfFoundEnabled: true } &&
            Get("DeploymentId") == "self-found-regression-v1";
        if(Get("Mode")=="Trial"&&(!connection.Database.Equals(Stage3SchemaVerifier.DevelopmentDatabase,StringComparison.Ordinal)&&!isolatedRegression||env.IsProduction()))return Off("Trial chỉ được dùng database tổng hợp đã duyệt.");
        if(Get("Mode")=="Production"&&(connection.Database!="DO_AN_TOT_NGHIEP"||!env.IsProduction()||!bool.TryParse(Get("ProductionActivation:Approved"),out var approved)||!approved||Get("ProductionActivation:Reference").Length<10))return Off("Chưa có phê duyệt kích hoạt nguyện vọng trên main.");
        try{
            if(!Path.IsPathFullyQualified(config["Internship:FileDirectory"]??"")||!Path.IsPathFullyQualified(Keys))return Off("Kho và keys phải có đường dẫn tuyệt đối, lưu bền vững.");
            bool Within(string a,string b)=>a.Equals(b,StringComparison.OrdinalIgnoreCase)||a.StartsWith(b.TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase);
            var web=Path.GetFullPath(env.WebRootPath??Path.Combine(env.ContentRootPath,"wwwroot"));
            foreach(var p in new[]{Root,Path.GetFullPath(Keys)}){
                SafePath(p);
                if(Within(p,web)||p.Split(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar).Any(s=>s is "artifacts" or "bin" or "obj"))return Off("Kho và keys không được nằm trong vùng công khai hoặc output build.");
                if(Get("Mode")=="Production"&&Within(p,env.ContentRootPath))return Off("Kho và keys chính thức phải ở ngoài thư mục triển khai website.");
            }
            if(Within(Root,Keys)||Within(Keys,Root))return Off("Kho và key ring phải tách biệt.");
            if(config["Supervision:DraftDirectory"] is string workflowRoot&&(Within(Root,Path.GetFullPath(workflowRoot))||Within(Path.GetFullPath(workflowRoot),Root)))return Off("Kho nguyện vọng phải tách biệt kho phương án FIXLAB-03.");
            if(config["Account:DataProtectionKeyDirectory"] is string workflowKeys&&Path.GetFullPath(workflowKeys).Equals(Path.GetFullPath(Keys),StringComparison.OrdinalIgnoreCase))return Off("Key ring nguyện vọng phải tách biệt key ring của workflow khác.");
            if(!Directory.Exists(Keys)||!Directory.EnumerateFiles(Keys,"key-*.xml").Any())return Off("Cần chuẩn bị hoặc khôi phục key ring bền vững trước khi bật nguyện vọng.");
        }catch(Exception e)when(e is IOException or ArgumentException or UnauthorizedAccessException or NotSupportedException){return Off("Không kiểm chứng được đường dẫn hoặc keys an toàn.");}
        return new(true,Get("Mode")=="Trial"?"Đang tiếp nhận trên môi trường tổng hợp.":"Đang tiếp nhận nguyện vọng.");
    }
}
