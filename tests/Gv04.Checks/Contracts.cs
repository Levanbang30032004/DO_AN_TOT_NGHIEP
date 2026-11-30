using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.ActionConstraints;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Razor.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;

namespace Gv04Checks;

internal static partial class Entry
{
    private static void Contracts()
    {
        using var app=new TestApp();app.AdditionalConfiguration["Stage3:Enabled"]="false";
        var actions=app.Services.GetRequiredService<IActionDescriptorCollectionProvider>().ActionDescriptors.Items.OfType<ControllerActionDescriptor>()
            .Select(a=>new{
                Area=a.RouteValues.TryGetValue("area",out var area)?area??"":"",Controller=a.ControllerName,Action=a.ActionName,Route=a.AttributeRouteInfo?.Template,
                Methods=a.ActionConstraints?.OfType<HttpMethodActionConstraint>().SelectMany(c=>c.HttpMethods).Order().ToArray()??[],
                Authorization=a.EndpointMetadata.OfType<IAuthorizeData>().Select(d=>new{d.Policy,d.Roles,d.AuthenticationSchemes}).ToArray(),
                Anonymous=a.EndpointMetadata.OfType<IAllowAnonymous>().Any(),Filters=a.FilterDescriptors.Select(f=>f.Filter.GetType().Name).ToArray(),
                Parameters=a.Parameters.Select(p=>new{p.Name,Type=p.ParameterType.Name,Source=p.BindingInfo?.BindingSource?.Id}).ToArray()
            }).OrderBy(a=>a.Area).ThenBy(a=>a.Controller).ThenBy(a=>a.Action).ThenBy(a=>string.Join(',',a.Methods)).ToArray();
        var json=JsonSerializer.Serialize(actions,new JsonSerializerOptions{WriteIndented=true});
        var file=Path.Combine(Directory.GetCurrentDirectory(),"tests","Completion.Checks","mvc-contract.json");
        var before=JsonSerializer.Deserialize<JsonElement[]>(File.ReadAllText(file))!;var after=JsonSerializer.Deserialize<JsonElement[]>(json)!;
        static string Key(JsonElement e)=>e.GetProperty("Area").GetString()+"/"+e.GetProperty("Controller").GetString()+"/"+e.GetProperty("Action").GetString()+"/"+string.Join(',',e.GetProperty("Methods").EnumerateArray().Select(m=>m.GetString()));
        var observed=after.ToDictionary(Key);
        foreach(var item in before)if(!observed.TryGetValue(Key(item),out var match)||!JsonElement.DeepEquals(item,match))throw new InvalidOperationException("An existing MVC contract changed; do not regenerate it.");
        var oldKeys=before.Select(Key).ToHashSet();var added=after.Where(a=>!oldKeys.Contains(Key(a))).ToArray();
        if(before.Length==222){
            if(added.Length!=20||added.Any(a=>a.GetProperty("Controller").GetString() is not ("Partners" or "InternshipAllocation" or "EmployerAllocations" or "StudentAllocations" or "LecturerAllocations")))throw new InvalidOperationException("Unexpected MVC additions.");
            File.WriteAllText(file,json);
        }else if(before.Length==242){
            if(added.Length!=9||added.Any(a=>a.GetProperty("Controller").GetString() is not ("ExecutionProgress" or "StudentInternships" or "InternshipFiles")))throw new InvalidOperationException("Unexpected GV05 MVC additions.");
            File.WriteAllText(file,json);
        }else if(before.Length==251){
            if(added.Length!=11||added.Any(a=>a.GetProperty("Controller").GetString() is not ("InternshipGrading" or "EvaluationFiles" or "LecturerEvaluations" or "EmployerEvaluations" or "Rubrics")))throw new InvalidOperationException("Unexpected GV06 MVC additions.");
            File.WriteAllText(file,json);
        }else if(before.Length==262){
            if(added.Length!=27||added.Any(a=>a.GetProperty("Controller").GetString() is not ("ThesisDefense" or "Defense")))throw new InvalidOperationException("Unexpected GV07 MVC additions.");
            File.WriteAllText(file,json);
        }else if(before.Length is not (289 or 302)||added.Length!=0)throw new InvalidOperationException("Unexpected reviewed MVC baseline.");
        var views=new RazorCompiledItemLoader().LoadItems(typeof(global::Program).Assembly).Where(v=>v.Kind=="mvc.1.0.view"&&!v.Identifier.EndsWith("/_ViewImports.cshtml")&&!v.Identifier.EndsWith("/_ViewStart.cshtml")).ToArray();
        var engine=app.Services.GetRequiredService<IRazorViewEngine>();
        if(views.Any(v=>!engine.GetView(null,v.Identifier,true).Success))throw new InvalidOperationException("A compiled Razor view cannot be resolved.");
        Console.WriteLine($"PASS MVC contract: existing actions preserved; {after.Length} total; {views.Length} compiled Razor views discoverable.");
    }
}
