using System.Net;
using System.Text.RegularExpressions;
using DoAnTotNghiep.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Stage1Checks;

internal sealed class Checks(TestApp app, Checks? parent = null)
{
    public TestApp App => app;
    private int passed;
    public int Passed => parent?.Passed ?? passed;
    public void That(bool condition, string message)
    {
        if (parent is not null) { parent.That(condition, message); return; }
        if (!condition) throw new InvalidOperationException("FAIL: " + message);
        passed++;
        Console.WriteLine("PASS: " + message);
    }
    public async Task<int> Id(string name) => await app.ReadAsync(db => db.Users.Where(u => u.Email == name + "@example.invalid").Select(u => u.UserId).SingleAsync());
    public static string Decode(string html) => WebUtility.HtmlDecode(html);
    public static string Field(string html, string name) => Decode(Regex.Match(html,
        "<input[^>]*name=\"" + Regex.Escape(name) + "\"[^>]*value=\"([^\"]*)\"", RegexOptions.IgnoreCase).Groups[1].Value);
    public static string Token(string html) => Field(html, "__RequestVerificationToken");
    public static bool Redirect(HttpResponseMessage response) => response.StatusCode == HttpStatusCode.Redirect;
    public static bool Denied(HttpResponseMessage response) => response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized ||
        Redirect(response) && (response.Headers.Location?.ToString().Contains("/Account/Login") == true || response.Headers.Location?.ToString().Contains("/Account/AccessDenied") == true);
    public static FormUrlEncodedContent Form(params (string Key, string Value)[] fields) => new(fields.Select(item => new KeyValuePair<string,string>(item.Key, item.Value)));
    public static FormUrlEncodedContent Form(IDictionary<string,string> fields) => new(fields);
    public async Task<HttpClient> Login(string name, string? password = null)
    {
        var client = app.Client();
        var response = await LoginInto(client, name, password);
        That(Redirect(response), name + " signs in with real cookies");
        return client;
    }
    public static async Task<HttpResponseMessage> LoginInto(HttpClient client, string name, string? password = null, string? returnUrl = null)
    {
        var page = await client.GetStringAsync("/Account/Login");
        return await client.PostAsync("/Account/Login", Form(("__RequestVerificationToken", Token(page)),
            ("Email", name.Contains('@') ? name : name + "@example.invalid"), ("Password", password ?? TestApp.Password), ("ReturnUrl", returnUrl ?? "")));
    }
    public static async Task<HttpResponseMessage> Post(HttpClient client, string page, string action, Dictionary<string,string> fields)
    {
        fields["__RequestVerificationToken"] = Token(await client.GetStringAsync(page));
        return await client.PostAsync(action, Form(fields));
    }
    public static string SessionCookie(HttpResponseMessage response) => response.Headers.TryGetValues("Set-Cookie", out var cookies)
        ? string.Join("; ", cookies.Where(value => value.StartsWith("DoAnTotNghiep.Session=", StringComparison.Ordinal)).Select(value => value.Split(';')[0])) : "";
}
