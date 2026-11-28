using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.ActionConstraints;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Razor.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;

namespace Stage4Checks;

internal static partial class Entry
{
    private static void SourceOrganizationChecks(TestApp app, Checks checks)
    {
        // Public MVC contract captured before the folder/namespace refactor.
        // Namespace and physical view paths deliberately are not URL contracts.
        var actions = app.Services.GetRequiredService<IActionDescriptorCollectionProvider>()
            .ActionDescriptors.Items.OfType<ControllerActionDescriptor>()
            .Select(action => new
            {
                Area = action.RouteValues.TryGetValue("area", out var area) ? area ?? "" : "",
                Controller = action.ControllerName,
                Action = action.ActionName,
                Route = action.AttributeRouteInfo?.Template,
                Methods = action.ActionConstraints?.OfType<HttpMethodActionConstraint>()
                    .SelectMany(constraint => constraint.HttpMethods).Order().ToArray() ?? [],
                Authorization = action.EndpointMetadata.OfType<IAuthorizeData>()
                    .Select(data => new { data.Policy, data.Roles, data.AuthenticationSchemes }).ToArray(),
                Anonymous = action.EndpointMetadata.OfType<IAllowAnonymous>().Any(),
                Filters = action.FilterDescriptors.Select(filter => filter.Filter.GetType().Name).ToArray(),
                Parameters = action.Parameters.Select(parameter => new
                {
                    parameter.Name,
                    Type = parameter.ParameterType.Name,
                    Source = parameter.BindingInfo?.BindingSource?.Id
                }).ToArray()
            })
            .OrderBy(action => action.Area).ThenBy(action => action.Controller)
            .ThenBy(action => action.Action).ThenBy(action => string.Join(",", action.Methods)).ToArray();
        var actual = JsonSerializer.Serialize(actions, new JsonSerializerOptions { WriteIndented = true });
        var contract = Path.Combine(Directory.GetCurrentDirectory(), "tests", "Completion.Checks", "mvc-contract.json");
        if (actual.ReplaceLineEndings("\n") != File.ReadAllText(contract).ReplaceLineEndings("\n"))
        {
            var expected = JsonSerializer.Deserialize<JsonElement[]>(File.ReadAllText(contract))!;
            var observed = JsonSerializer.Deserialize<JsonElement[]>(actual)!;
            for (var i = 0; i < Math.Min(expected.Length, observed.Length); i++)
                if (!JsonElement.DeepEquals(expected[i], observed[i]))
                { Console.Error.WriteLine($"MVC contract difference at {i}: expected {expected[i]}, actual {observed[i]}"); break; }
            Console.Error.WriteLine($"MVC action count: expected {expected.Length}, actual {observed.Length}");
        }
        // Git may convert the snapshot's line endings when checking out on Windows.
        checks.That(actual.ReplaceLineEndings("\n") == File.ReadAllText(contract).ReplaceLineEndings("\n"),
            "All MVC actions preserve routes, HTTP verbs, authorization, filters and binding contracts");

        var engine = app.Services.GetRequiredService<IRazorViewEngine>();
        var views = new RazorCompiledItemLoader().LoadItems(typeof(global::Program).Assembly)
            .Where(item => item.Kind == "mvc.1.0.view" &&
                !item.Identifier.EndsWith("/_ViewImports.cshtml") && !item.Identifier.EndsWith("/_ViewStart.cshtml"));
        foreach (var view in views)
            checks.That(engine.GetView(null, view.Identifier, isMainPage: true).Success,
                "Compiled MVC view is discoverable: " + view.Identifier);
    }
}
