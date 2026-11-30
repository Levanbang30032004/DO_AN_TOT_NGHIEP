using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.ActionConstraints;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Razor.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;
namespace Gv08Checks;
internal static partial class Entry
{
    private static void Contracts08()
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
        var file="tests/Completion.Checks/mvc-contract.json";
        var before=JsonSerializer.Deserialize<JsonElement[]>(File.ReadAllText(file))!;var after=JsonSerializer.Deserialize<JsonElement[]>(json)!;
        static string Key(JsonElement e)=>e.GetProperty("Area").GetString()+"/"+e.GetProperty("Controller").GetString()+"/"+e.GetProperty("Action").GetString()+"/"+string.Join(',',e.GetProperty("Methods").EnumerateArray().Select(m=>m.GetString()));
        var observed=after.ToDictionary(Key);
        Check(before.All(item=>observed.TryGetValue(Key(item),out var match)&&JsonElement.DeepEquals(item,match)),"all previously reviewed MVC contracts preserved exactly");
        var keys=before.Select(Key).ToHashSet();var added=after.Where(a=>!keys.Contains(Key(a))).ToArray();
        if(before.Length==289){
            Check(added.Length==13&&added.All(a=>a.GetProperty("Controller").GetString() is "CombinedResults" or "StudentCombinedResults"),"exactly thirteen authorized GV08 actions added");
            File.WriteAllText(file,json);
        }else Check(before.Length==302&&added.Length==0,"reviewed 302-action MVC baseline unchanged");
        var views=new RazorCompiledItemLoader().LoadItems(typeof(global::Program).Assembly).Where(v=>v.Kind=="mvc.1.0.view"&&!v.Identifier.EndsWith("/_ViewImports.cshtml")&&!v.Identifier.EndsWith("/_ViewStart.cshtml")).ToArray();
        var engine=app.Services.GetRequiredService<IRazorViewEngine>();
        Check(views.All(v=>engine.GetView(null,v.Identifier,true).Success),"every compiled Razor view resolves");
        Console.WriteLine($"MVC actions: {after.Length}; Razor views: {views.Length}. Passed: {passed}, Failed: 0, Skipped: 0");
    }
}
