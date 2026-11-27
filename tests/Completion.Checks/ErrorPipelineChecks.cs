using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;

namespace CompletionChecks
{
    // Discovered only by the isolated factory below, never by the web project.
    [AllowAnonymous, Route("/__completion/fault")]
    public sealed class SyntheticFaultController : Controller
    {
        [HttpGet, HttpPost]
        public IActionResult Fail() => throw new InvalidOperationException("synthetic-private-internal-detail");
    }
}
namespace Stage4Checks
{
    internal static partial class Entry
    {
        private static async Task ProductionErrorPipeline(TestApp app, Checks c)
        {
            using var production = app.WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Production");
                builder.ConfigureTestServices(services => services.AddControllersWithViews()
                    .AddApplicationPart(typeof(CompletionChecks.SyntheticFaultController).Assembly));
            });
            using var client = production.CreateClient(new WebApplicationFactoryClientOptions
                { AllowAutoRedirect = false, BaseAddress = new("https://localhost") });
            foreach (var post in new[] { false, true })
            {
                var response = post
                    ? await Checks.Post(client, "/Account/Login", "/__completion/fault", new())
                    : await client.GetAsync("/__completion/fault");
                var html = Checks.Decode(await response.Content.ReadAsStringAsync());
                c.That((int)response.StatusCode == 500 && html.Contains("Về trang") &&
                    !html.Contains("synthetic-private-internal-detail") && !html.Contains("InvalidOperationException"),
                    "Production exception handler returns a private friendly 500 after a real " + (post ? "POST" : "GET") + " exception");
            }
        }
    }
}
