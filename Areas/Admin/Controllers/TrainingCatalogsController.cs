using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Internship.Controllers;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnTotNghiep.Areas.Admin.Controllers;

[Area("Admin"),Authorize(Roles=AppRoles.Admin),Route("Admin/Training")]
public sealed class TrainingCatalogsController(TrainingCatalogService catalog,CourseEnrollmentPreparationService preparation):InternshipControllerBase
{
    [HttpGet("")] public async Task<IActionResult> Index(string category="Cohorts",string? search=null,int page=1)=>View(await catalog.ListAsync(category,search,page,User.UserId()));
    [HttpGet("Cohort/{id:int?}")] public async Task<IActionResult> Cohort(int id=0)=>View(await catalog.CohortAsync(id,User.UserId()));
    [HttpPost("Cohort")] public Task<IActionResult> SaveCohort(CohortForm form)=>Commit(()=>catalog.SaveCohortAsync(form,User.UserId()),()=>Task.FromResult<IActionResult>(View("Cohort",form)),_=>"/Admin/Training?category=Cohorts");
    [HttpGet("Program/{id:int?}")] public async Task<IActionResult> Program(int id=0)=>await ProgramForm(await catalog.ProgramAsync(id,User.UserId()));
    private async Task<IActionResult> ProgramForm(TrainingProgramForm form) {await catalog.PopulateProgramAsync(form,User.UserId());return View("Program",form);}
    [HttpPost("Program")] public Task<IActionResult> SaveProgram(TrainingProgramForm form)=>Commit(()=>catalog.SaveProgramAsync(form,User.UserId()),()=>ProgramForm(form),_=>"/Admin/Training?category=Programs");
    [HttpPost("Program/{id:int}/Status")] public Task<IActionResult> ProgramStatus(int id,string decision,string version)=>Commit(()=>catalog.SetProgramStatusAsync(id,decision,version,User.UserId()),async()=>View("Index",await catalog.ListAsync("Programs",null,1,User.UserId())),_=>"/Admin/Training?category=Programs");
    [HttpGet("Scope")] public Task<IActionResult> Scope(string module="Internship")=>ScopeForm(new(){Module=module});
    private async Task<IActionResult> ScopeForm(TrainingScopeForm form) {
        await catalog.AuthorizeAsync(User.UserId());var choices=new CourseEnrollmentPreparationForm{Module=form.Module};await preparation.PopulateAsync(choices,User.UserId());
        form.Rounds=choices.Rounds;form.Programs=await catalog.ApprovedProgramsAsync(User.UserId());return View("Scope",form);
    }
    [HttpPost("Scope")] public Task<IActionResult> SaveScope(TrainingScopeForm form)=>Commit(()=>catalog.SaveScopeAsync(form,User.UserId()),()=>ScopeForm(form),_=>"/Admin/Training?category=Scopes");
    [HttpGet("Mapping")] public async Task<IActionResult> Mapping(string? code=null)=>View(await catalog.MappingAsync(code,User.UserId()));
    [HttpPost("Mapping")] public Task<IActionResult> SaveMapping(TrainingMappingForm form)=>Commit(()=>catalog.SaveMappingAsync(form,User.UserId()),async()=> {
        var reference=await catalog.MappingAsync(form.StudentCode,User.UserId());form.StudentName=reference.StudentName;form.CurrentProgram=reference.CurrentProgram;form.Programs=reference.Programs;
        return View("Mapping",form);
    },_=>"/Admin/Training?category=Mappings");
}
