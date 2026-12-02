using ClosedXML.Excel;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Areas.Admin.Services;

public sealed partial class CourseEnrollmentPreparationService(DoAnDbContext db, CourseEnrollmentExcelReader reader,
    CourseEnrollmentPreviewValidator validator, CourseEnrollmentPreparationStore store, TimeProvider clock)
{
    private static readonly CourseEnrollmentColumns TechnicalColumns = new("DanhSach", "MaSinhVien", "HocPhan", "MaDot", "KhoaDaoTao");
    private Task Authorize(int actorId) => InternshipSupport.AuthorizeAsync(db, new(actorId, AppRoles.Admin), AppRoles.Admin);
    private static void Module(string value) => InternshipSupport.Require(value is "Internship" or "Thesis", "Học phần không hợp lệ.", 404);
    public async Task PopulateAsync(CourseEnrollmentPreparationForm form, int actorId)
    {
        await Authorize(actorId); Module(form.Module);
        form.OfficialMode=db.Stage3Enabled;
        form.Scopes=db.Stage3Enabled&&form.RoundId>0?await ScopesAsync(form.Module,form.RoundId,actorId):[];
        if(db.Stage3Enabled) {
            var programId=form.Scopes.Any(s=>s.Id==form.ScopeId)?await CandidateProgramAsync(form.Module,form.RoundId,form.ScopeId):0;
            form.Candidates=(await ExistingStudentQuery.PageAsync(db,form.Selection.Filter,1,"/Admin/CourseEnrollments/Candidates",programId)) with {SelectionState=form.Selection};
        }
        form.Rounds = form.Module == "Internship"
            ? await db.InternshipRounds.AsNoTracking().OrderByDescending(r => r.InternshipRoundId)
                .Select(r => new CoursePreparationRound(r.InternshipRoundId, r.RoundName, r.Department.DepartmentName, r.Status)).ToArrayAsync()
            : await db.ThesisRounds.AsNoTracking().OrderByDescending(r => r.ThesisRoundId)
                .Select(r => new CoursePreparationRound(r.ThesisRoundId, r.RoundName, r.Department.DepartmentName, r.Status)).ToArrayAsync();
    }
    public async Task<IReadOnlyList<TrainingChoice>> ScopesAsync(string module,int roundId,int actorId)
    {
        await Authorize(actorId);Module(module);
        InternshipSupport.Require(db.Stage3Enabled,"Chức năng học phần chính thức chưa được bật.",503);
        await RoundAsync(module,roundId);
        return await db.RoundTrainingScopes.AsNoTracking()
            .Where(s=>(module=="Internship"?s.InternshipRoundId==roundId:s.ThesisRoundId==roundId)&&s.ProgramVersion.Status=="Approved"&&s.ProgramVersion.Cohort.IsActive)
            .OrderBy(s=>s.ScopeId).Select(s=>new TrainingChoice(s.ScopeId,"#"+s.ScopeId+" · "+s.ProgramVersion.Cohort.CohortName+" ("+s.ProgramVersion.Cohort.CohortCode+") · "+s.ProgramVersion.Major.MajorName+" · "+s.ProgramVersion.ProgramCode+" v"+s.ProgramVersion.VersionNumber)).ToArrayAsync();
    }
    private async Task<(string Name, int DepartmentId, string Department)> RoundAsync(string module, int id)
    {
        Module(module);
        var round = module == "Internship"
            ? await db.InternshipRounds.AsNoTracking().Where(r => r.InternshipRoundId == id)
                .Select(r => new { Name = r.RoundName, r.DepartmentId, Department = r.Department.DepartmentName }).SingleOrDefaultAsync()
            : await db.ThesisRounds.AsNoTracking().Where(r => r.ThesisRoundId == id)
                .Select(r => new { Name = r.RoundName, r.DepartmentId, Department = r.Department.DepartmentName }).SingleOrDefaultAsync();
        InternshipSupport.Require(round is not null, "Không tìm thấy đợt đã chọn.", 404);
        return (round!.Name, round.DepartmentId, round.Department);
    }
    public async Task<Guid> PreviewAsync(CourseEnrollmentPreparationForm form, int actorId)
    {
        await Authorize(actorId); InternshipSupport.Validate(form);
        var round = await RoundAsync(form.Module, form.RoundId);
        InternshipSupport.Require(form.InputKind is "Excel" or "Manual" or "Existing", "Cách cung cấp danh sách không hợp lệ.");
        IReadOnlyList<CourseEnrollmentInput> input;
        ExistingStudentRow[] selected=[];
        if (form.InputKind == "Excel")
        {
            InternshipSupport.Require(form.File is not null && string.IsNullOrWhiteSpace(form.ManualCodes), "Chọn tệp Excel và để trống danh sách thủ công.");
            input = await reader.ReadAsync(form.File!, TechnicalColumns);
        }
        else if(form.InputKind=="Manual")
        {
            InternshipSupport.Require(form.File is null && !string.IsNullOrWhiteSpace(form.ManualCodes), "Nhập mã sinh viên, mỗi dòng một mã; không gửi kèm tệp Excel.");
            input = form.ManualCodes!.ReplaceLineEndings("\n").Split('\n').Select((code, index) => new CourseEnrollmentInput(index + 1, code.Trim()))
                .Where(r => !string.IsNullOrWhiteSpace(r.StudentCode)).ToArray();
        }
        else {
            InternshipSupport.Require(db.Stage3Enabled&&form.File is null&&string.IsNullOrWhiteSpace(form.ManualCodes),"Chọn sinh viên có trên hệ thống không dùng kèm Excel hoặc mã nhập tay; cần môi trường học phần chính thức.");
            var programId=await CandidateProgramAsync(form.Module,form.RoundId,form.ScopeId);
            selected=await ExistingStudentQuery.ResolveAsync(db,form.Selection,programId);
            input=selected.Select((s,i)=>new CourseEnrollmentInput(i+1,s.Code,form.Module,form.RoundId)).ToArray();
        }
        InternshipSupport.Require(input.Count is > 0 and <= StudentExcelService.MaxRows, "Danh sách cần có từ 1 đến 10.000 dòng.");
        var evaluated=await EvaluateAsync(form.Module,form.RoundId,form.ScopeId,input,round);
        var token=Guid.NewGuid();
        var hash=System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(System.Text.Json.JsonSerializer.Serialize(new {form.Module,form.RoundId,form.ScopeId,Input=input,Source=form.SourceReference.Trim()})));
        store.Save(actorId,new CoursePreparationSnapshot(token,form.Module,form.RoundId,round.Name,round.Department,form.SourceReference.Trim(),form.InputKind,
            clock.GetUtcNow(),evaluated.Rows,evaluated.Errors) {ScopeId=db.Stage3Enabled?form.ScopeId:0,ReferenceFingerprint=evaluated.Fingerprint,SourceHash=hash,InputRows=input.ToArray(),
                SelectedStudentIds=selected.Select(s=>s.Id).ToArray(),SelectionFingerprint=selected.Length==0?null:DoAnTotNghiep.Features.Shared.Services.ManagementSupport.Version(selected.OrderBy(s=>s.Id))});
        return token;
    }
    public async Task<ExistingStudentPage> CandidatesAsync(ExistingStudentFilter filter,int page,int actor,string module,int roundId,int scopeId) {
        await Authorize(actor);InternshipSupport.Require(db.Stage3Enabled,"Chức năng học phần chính thức chưa được bật.",503);
        var programId=await CandidateProgramAsync(module,roundId,scopeId);
        return await ExistingStudentQuery.PageAsync(db,filter,page,"/Admin/CourseEnrollments/Candidates",programId);
    }
    private async Task<int> CandidateProgramAsync(string module,int roundId,int scopeId) {
        var round=await RoundAsync(module,roundId);
        var selected=await db.RoundTrainingScopes.AsNoTracking().Where(s=>s.ScopeId==scopeId)
            .Select(s=>new{s.ProgramVersionId,s.InternshipRoundId,s.ThesisRoundId,s.ProgramVersion.Status,s.ProgramVersion.Cohort.IsActive,s.ProgramVersion.Major.DepartmentId}).SingleOrDefaultAsync();
        InternshipSupport.Require(selected!=null,"Chọn phạm vi chương trình đã duyệt đúng học phần và đợt.");
        InternshipSupport.Require((module=="Internship"?selected!.InternshipRoundId:selected!.ThesisRoundId)==roundId,$"Phạm vi #{scopeId} không thuộc đợt #{roundId} của học phần đang chọn. Hãy chọn lại phạm vi đúng đợt.");
        InternshipSupport.Require(selected.IsActive&&selected.Status=="Approved"&&selected.DepartmentId==round.DepartmentId,"Phạm vi cần có chương trình đã duyệt còn hoạt động và cùng khoa với đợt.");
        return selected.ProgramVersionId;
    }
    private sealed record PreparationReference(CourseEnrollmentStudentReference Student, string Name, string ClassName);
    private async Task<CoursePreparationSnapshot> SnapshotAsync(Guid token, int actorId)
    {
        await Authorize(actorId);
        var snapshot = store.Read(actorId, token);
        InternshipSupport.Require(snapshot is not null, "Kết quả xem trước không tồn tại, đã hết hạn hoặc được thay bằng lần xem trước mới. Hãy cung cấp lại danh sách.", 404);
        return snapshot!;
    }
    public async Task<CoursePreparationPage> PageAsync(Guid token, int actorId, string? search, string? filter, int page)
    {
        var snapshot = await SnapshotAsync(token, actorId);
        InternshipSupport.Require(filter is null or "" or "Known" or "Unknown" or "GpaPassed" or "GpaFailed" or "Duplicate", "Bộ lọc xem trước không hợp lệ.", 400);
        search = InternshipSupport.Search(search);
        var rows = snapshot.Rows.Where(r => (search is null || r.Validation.StudentCode.Contains(search, StringComparison.OrdinalIgnoreCase) ||
            (r.Name?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) || (r.ClassName?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false)) && (filter switch {
                "Known" => r.Validation.StudentId.HasValue, "Unknown" => !r.Validation.StudentId.HasValue,
                "GpaPassed" => r.Validation.GpaPassed, "GpaFailed" => !r.Validation.GpaPassed,
                "Duplicate" => r.Validation.Errors.Any(e => e.Code == "DuplicateInSource"), _ => true })).ToArray();
        page = InternshipSupport.Page(page, rows.Length);
        return new(snapshot, rows.Skip((page - 1) * 20).Take(20).ToArray(), search, filter, page, rows.Length);
    }
    public async Task<byte[]> TemplateAsync(string module, int roundId, int actorId)
    {
        await Authorize(actorId); var round = await RoundAsync(module, roundId);
        using var book = new XLWorkbook(); var sheet = book.AddWorksheet("DanhSach");
        var headers = new[] { "MaSinhVien", "HocPhan", "MaDot", "KhoaDaoTao" };
        for (var i = 0; i < headers.Length; i++) Text(sheet.Cell(1, i + 1), headers[i]);
        sheet.Range(1, 1, 1, 4).Style.Font.Bold = true; sheet.Columns(1, 4).Style.NumberFormat.Format = "@"; sheet.Columns(1, 4).Width = 26;
        var help = book.AddWorksheet("HuongDan");
        var notes = new[] { "MẪU KỸ THUẬT CỦA HỆ THỐNG — KHÔNG PHẢI BIỂU MẪU CHÍNH THỨC CỦA NHÀ TRƯỜNG",
            "Mỗi dòng một sinh viên; MaSinhVien là Text, không nhập công thức hoặc số làm mất số 0 đầu.",
            "Học phần đang chọn: " + module, "Mã đợt đang chọn: " + roundId, "Tên đợt: " + round.Name,
            "KhoaDaoTao là thông tin nguồn để đối chiếu, không tự xác nhận mapping chương trình.",
            db.Stage3Enabled?"Không nhập GPA, tín chỉ, mật khẩu hoặc thông tin tài khoản. Xem trước và xác nhận tiếp nhận theo phạm vi chương trình đã duyệt.":"Không nhập GPA, tín chỉ, mật khẩu hoặc thông tin tài khoản. Chưa có chức năng xác nhận nhập chính thức." };
        for (var i = 0; i < notes.Length; i++) Text(help.Cell(i + 1, 1), notes[i]);
        help.Column(1).Width = 95; help.Column(1).Style.Alignment.WrapText = true;
        using var bytes = new MemoryStream(); book.SaveAs(bytes); return bytes.ToArray();
    }
    public async Task<byte[]> ExportAsync(Guid token, int actorId)
    {
        var snapshot = await SnapshotAsync(token, actorId);
        using var book = new XLWorkbook(); var sheet = book.AddWorksheet("XemTruoc");
        var headers = new[] { "DongNguon", "MaSinhVien", "HoTen", "Lop", "GPA", "DieuKienGPA", "LoiDoiChieu", "CanhBao" };
        for (var i = 0; i < headers.Length; i++) Text(sheet.Cell(1, i + 1), headers[i]);
        var line = 2;
        foreach (var row in snapshot.Rows)
        {
            var v = row.Validation; sheet.Cell(line, 1).Value = v.RowNumber; Text(sheet.Cell(line, 2), v.StudentCode);
            Text(sheet.Cell(line, 3), row.Name ?? "Không tìm thấy"); Text(sheet.Cell(line, 4), row.ClassName ?? "");
            if (v.Gpa.HasValue) sheet.Cell(line, 5).Value = v.Gpa.Value;
            Text(sheet.Cell(line, 6), v.GpaPassed ? "Đạt GPA, chưa xác nhận danh sách" : "Chưa đạt GPA");
            Text(sheet.Cell(line, 7), string.Join(" ", v.Errors.Select(e => e.Message))); Text(sheet.Cell(line, 8), string.Join(" ", v.Warnings)); line++;
        }
        sheet.Row(1).Style.Font.Bold = true; sheet.Columns(1, 8).Width = 25; sheet.Columns(7, 8).Width = 55; sheet.Columns(7, 8).Style.Alignment.WrapText = true;
        var note = book.AddWorksheet("LuuY"); Text(note.Cell(1, 1), "CHỈ XEM TRƯỚC — CHƯA TIẾP NHẬN DANH SÁCH CHÍNH THỨC");
        Text(note.Cell(2, 1), snapshot.SourceReference);
        Text(note.Cell(3, 1), $"{snapshot.Module} · đợt {snapshot.RoundId} · {snapshot.RoundName} · {snapshot.Department}");
        Text(note.Cell(4, 1), "Thời điểm xem trước (giờ Việt Nam): " + snapshot.PreparedAt.ToOffset(TimeSpan.FromHours(7)).ToString("dd/MM/yyyy HH:mm:ss"));
        Text(note.Cell(5, 1), "Cần xem lại nếu nguồn hoặc hồ sơ thay đổi. Chưa xác nhận khóa/chương trình hoặc tiếp nhận danh sách chính thức."); note.Column(1).Width = 95;
        using var bytes = new MemoryStream(); book.SaveAs(bytes); return bytes.ToArray();
    }
    private static void Text(IXLCell cell, string value) { cell.Value = value; cell.Style.IncludeQuotePrefix = true; }
}
