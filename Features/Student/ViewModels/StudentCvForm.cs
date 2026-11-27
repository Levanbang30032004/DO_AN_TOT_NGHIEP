using System.ComponentModel.DataAnnotations;

namespace DoAnTotNghiep.Features.Student.ViewModels;

public sealed class StudentCvForm
{
    [Required] public string Version { get; set; } = "";
    [Display(Name = "CV PDF, tối đa 5 MB")] public IFormFile? Cv { get; set; }
    public bool HasCv { get; set; }
}
