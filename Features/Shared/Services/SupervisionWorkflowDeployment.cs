using System.Data.Common;
using System.Text.Json;

namespace DoAnTotNghiep.Features.Shared.Services;

public sealed record WorkflowReadiness(bool Enabled,string Mode,string Message,string DeploymentId);

// Both a deliberate switch and an exact SQL/environment/storage binding are
// required. No configuration check changes SQL or invents an approval.
public sealed class SupervisionWorkflowDeployment(IConfiguration configuration,IWebHostEnvironment environment)
{
    private string Get(string key)=>configuration["Supervision:Workflow:"+key]?.Trim()??"";
    public string Root=>Path.GetFullPath(configuration["Supervision:DraftDirectory"]??Path.Combine(environment.ContentRootPath,"App_Data","Supervision"));
    public string KeyDirectory=>configuration["Account:DataProtectionKeyDirectory"]??"";
    public string Mode=>Get("Mode");
    public string Identity=>JsonSerializer.Serialize(new{Mode,DeploymentId=Get("DeploymentId"),Server=Get("ExpectedServer").ToUpperInvariant(),Database=Get("ExpectedDatabase").ToUpperInvariant(),Environment=Get("ExpectedEnvironment"),Root=Root.ToUpperInvariant(),Keys=Path.GetFullPath(KeyDirectory).ToUpperInvariant(),Application=Get("ProtectionApplication")});
    public WorkflowReadiness Check(DbConnection connection)
    {
        WorkflowReadiness Off(string reason)=>new(false,Mode,reason,Get("DeploymentId"));
        if(!bool.TryParse(configuration["Supervision:Workflow:Enabled"],out var enabled)||!enabled)return Off("Workflow mới đang tắt hoặc cờ kích hoạt không hợp lệ. Phân công chính thức hiện có vẫn được giữ.");
        if(Mode is not("Trial" or "Production"))return Off("Chưa chọn môi trường Trial hoặc Production hợp lệ.");
        if(Get("DeploymentId").Length<8||Get("ExpectedServer")==""||Get("ExpectedDatabase")==""||Get("ExpectedEnvironment")=="")return Off("Thiếu định danh triển khai hoặc phạm vi máy chủ/database/môi trường.");
        if(!connection.GetType().FullName!.Contains("SqlConnection",StringComparison.Ordinal))return Off("Workflow yêu cầu kết nối SQL Server đã kiểm chứng.");
        if(!string.Equals(connection.DataSource,Get("ExpectedServer"),StringComparison.OrdinalIgnoreCase)||!string.Equals(connection.Database,Get("ExpectedDatabase"),StringComparison.OrdinalIgnoreCase)||environment.EnvironmentName!=Get("ExpectedEnvironment"))return Off("Kết nối SQL hoặc môi trường website không khớp cấu hình triển khai; đã chặn kích hoạt.");
        if(Mode=="Trial"&&(!connection.Database.StartsWith("DO_AN_STAGE1_TEST_",StringComparison.Ordinal)||environment.IsProduction()))return Off("Cấu hình thử nghiệm không được chạy trên database chính hoặc môi trường Production.");
        if(Mode=="Production"&&(connection.Database!="DO_AN_TOT_NGHIEP"||!environment.IsProduction()||!bool.TryParse(Get("ProductionActivation:Approved"),out var approved)||!approved||Get("ProductionActivation:Reference").Length<10))return Off("Chưa có cấu hình kích hoạt chính thức được phê duyệt hoặc chưa đúng môi trường Production/main.");
        try{
            var configuredRoot=configuration["Supervision:DraftDirectory"]??"";
            if(!Path.IsPathFullyQualified(configuredRoot)||!Path.IsPathFullyQualified(KeyDirectory))return Off("Kho Supervision và DataProtection keys phải có đường dẫn tuyệt đối, riêng tư, lưu bền vững.");
            var keys=Path.GetFullPath(KeyDirectory);var web=Path.GetFullPath(environment.WebRootPath??Path.Combine(environment.ContentRootPath,"wwwroot"));var content=Path.GetFullPath(environment.ContentRootPath);
            bool Within(string path,string parent)=>path.Equals(parent,StringComparison.OrdinalIgnoreCase)||path.StartsWith(parent+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase);
            foreach(var path in new[]{Root,keys}){
                if(Within(path,web)||new[]{"artifacts","bin","obj"}.Any(segment=>path.Split(new[]{Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar},StringSplitOptions.RemoveEmptyEntries).Contains(segment,StringComparer.OrdinalIgnoreCase)))return Off("Không đặt kho hoặc keys trong wwwroot hay thư mục binary/build có thể bị thay thế.");
                for(var ancestor=path;!string.IsNullOrEmpty(ancestor);ancestor=Path.GetDirectoryName(ancestor)??"")if((Directory.Exists(ancestor)||File.Exists(ancestor))&&(File.GetAttributes(ancestor)&FileAttributes.ReparsePoint)!=0)return Off("Đường dẫn triển khai chứa reparse point; đã chặn kích hoạt.");
                if(Mode=="Production"&&Within(path,content))return Off("Kho và keys chính thức phải ở ngoài thư mục triển khai website để giữ dữ liệu khi cập nhật.");
            }
            if(Within(Root,keys)||Within(keys,Root))return Off("Kho phương án và key ring phải ở hai thư mục tách biệt.");
            if(!Directory.Exists(keys)||!Directory.EnumerateFiles(keys,"key-*.xml").Any())return Off("Chưa có key ring DataProtection bền vững; cần chuẩn bị/khôi phục keys trước khi kích hoạt.");
            if(Get("ProtectionApplication")==""||Get("ProtectionApplication")!=(configuration["Account:DataProtectionApplicationName"]??"DoAnTotNghiep"))return Off("Định danh DataProtection không khớp; không được tạo lại keys để lách lỗi.");
        }catch(Exception e)when(e is ArgumentException or IOException or UnauthorizedAccessException or NotSupportedException){return Off("Không kiểm chứng được đường dẫn/key ring an toàn; đã chặn kích hoạt.");}
        return new(true,Mode,Mode=="Trial"?"Đang bật thử nghiệm trên SQL tổng hợp đã cấu hình.":"Đã khớp cấu hình kích hoạt chính thức và định danh môi trường.",Get("DeploymentId"));
    }
}
