using System.Text.Json;
using DoAnTotNghiep.Data;
using Microsoft.EntityFrameworkCore;

namespace Gv08Checks;
internal static partial class AcceptanceDemo
{
    internal const string Prefix="DEMO261202";
    // Credentials belong to the local, ignored handover workbook, never source control.
    internal static string Password {
        get {
            var supplied=Environment.GetEnvironmentVariable("ACCEPTANCE_DEMO_PASSWORD");
            if(!string.IsNullOrWhiteSpace(supplied))return supplied;
            using var workbook=new ClosedXML.Excel.XLWorkbook(".qa/test-results/acceptance-demo-20261202/TAI_KHOAN_KIEM_THU_RIENG.xlsx");
            return workbook.Worksheet("TaiKhoanDemo").RowsUsed().Skip(1).First(r=>r.Cell(3).GetString().StartsWith(Prefix.ToLowerInvariant()+".",StringComparison.Ordinal)).Cell(4).GetString();
        }
    }
    internal const string Reference="Dữ liệu tổng hợp được chủ dự án cho phép ngày 02/12/2026 để kiểm thử và trình diễn; không phải văn bản chính thức nhà trường.";
    internal sealed class State
    {
        public int Admin{get;set;}public int Department{get;set;}public int Program{get;set;}public int Class{get;set;}public int Term{get;set;}
        public int InternshipRound{get;set;}public int ThesisRound{get;set;}public int InternshipScope{get;set;}public int ThesisScope{get;set;}
        public int[] Students{get;set;}=[];public int[] Lecturers{get;set;}=[];
        public int[] AddedStudents{get;set;}=[];public int[] AddedLecturers{get;set;}=[];
        public int[] TopicIds{get;set;}=[];public int Employer{get;set;}public int Company{get;set;}
        public int[] PositionIds{get;set;}=[];public int[] GroupIds{get;set;}=[];public int[] PlacementIds{get;set;}=[];
        public int SampleGroup{get;set;}public int[] SampleStudents{get;set;}=[];
        public Dictionary<string,string> Completed{get;set;}=[];
    }
    internal static string StateFile(DemoFactory app)=>Path.Combine(app.Folder,"checkpoint.json");
    internal static void Save(DemoFactory app,State state)=>File.WriteAllText(StateFile(app),JsonSerializer.Serialize(state,new JsonSerializerOptions{WriteIndented=true}));
    internal static State Load(DemoFactory app)=>JsonSerializer.Deserialize<State>(File.ReadAllText(StateFile(app)))!;
    public static async Task Run(string mode){
        using var app=new DemoFactory();await Stage3SchemaVerifier.VerifyAsync(app.Connection);
        if(mode=="--demo-prepare"){await Prepare(app);return;}
        if(mode=="--demo-host"){await Host(app);return;}
        await Stage(app,Load(app));
    }
    private static partial Task Prepare(DemoFactory app);
    private static partial Task Host(DemoFactory app);
    private static partial Task Stage(DemoFactory app,State state);
}
