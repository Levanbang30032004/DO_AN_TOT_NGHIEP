using DoAnTotNghiep.Features.Evaluation.ViewModels;
using System.Globalization;
namespace DoAnTotNghiep.Features.Evaluation.Services;

// Temporary project policy approved by the owner on 26/11/2026; not an official school regulation.
public sealed class FinalResultPolicy(IConfiguration configuration)
{
    public ResultWeights For(string module)
    {
        var section = configuration.GetSection("FinalResults:" + module);
        if (!section.Exists()) return module == "Internship" ? new(60, 40) : new(50, 50);
        decimal Read(string key) => decimal.TryParse(section[key], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var weight) ? weight : -1;
        return new(Read("FirstWeight"), Read("SecondWeight"));
    }
    public static decimal Total(ResultWeights weights, decimal first, decimal second) =>
        decimal.Round((weights.First * first + weights.Second * second) / 100m, 2, MidpointRounding.AwayFromZero);
}
