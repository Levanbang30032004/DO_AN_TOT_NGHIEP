using System.Data.Common;
using System.Net;
using System.Text.Json;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Account.Services;
using DoAnTotNghiep.Models.Entities;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Stage1Checks;

namespace Gv03Checks;

internal static partial class Entry
{
    private static async Task VerifyMainLogins(string privateDirectory)
    {
        var root=Directory.GetCurrentDirectory();
        if(Path.GetFullPath(privateDirectory)!=@"F:\DO_AN_TOT_NGHIEP\.qa\gv03-private-20261129")throw new InvalidOperationException("Protected handover path required.");
        using var factory=new MainLoginFactory(root);
        Credential[] credentials;
        using(var scope=factory.Services.CreateScope()){
            var protector=scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>().CreateProtector("DoAnTotNghiep.GV03.PrivateCredentials.v1");
            credentials=JsonSerializer.Deserialize<Credential[]>(protector.Unprotect(await File.ReadAllBytesAsync(Path.Combine(privateDirectory,"credentials.protected"))))!;
            var account=scope.ServiceProvider.GetRequiredService<AccountService>();
            foreach(var credential in credentials){
                var user=await account.FindByEmailAsync(credential.Email);
                if(user?.UserId!=credential.UserId||account.Verify(user,credential.Password)==Microsoft.AspNetCore.Identity.PasswordVerificationResult.Failed||!AccountService.AccessRoles(user).Contains(credential.Role))throw new InvalidOperationException("New account credentials or linked role/profile failed; no secret is logged.");
            }
        }
        var readOnlyBefore=await CaptureExistingAsync(factory.Connection);
        var signedIn=0;
        foreach(var role in new[]{"Student","Lecturer"}){
            var credential=credentials.First(c=>c.Role==role);
            using var client=factory.CreateClient(new WebApplicationFactoryClientOptions{AllowAutoRedirect=false,HandleCookies=true});
            var response=await Checks.LoginInto(client,credential.Email,credential.Password);
            if(response.StatusCode!=HttpStatusCode.Redirect||!response.Headers.Location!.ToString().StartsWith('/'+role,StringComparison.Ordinal))throw new InvalidOperationException("Main login did not grant the expected role.");
            if((await client.GetAsync('/'+role+"/Supervision")).StatusCode!=HttpStatusCode.OK)throw new InvalidOperationException("Main supervision view failed after login.");
            signedIn++;
        }
        await VerifyExistingAsync(factory.Connection,readOnlyBefore);
        var result=new{VerifiedPasswordsAndLinkedProfiles=credentials.Length,StudentHttpLogin=true,LecturerHttpLogin=true,HttpLogins=signedIn,ReadOnlySqlEnforced=true,MainTablesUnchanged=readOnlyBefore.Length};
        await File.WriteAllTextAsync(Path.Combine(privateDirectory,"login-verification.json"),JsonSerializer.Serialize(result,new JsonSerializerOptions{WriteIndented=true}));
        Console.WriteLine(JsonSerializer.Serialize(result));
    }
}

// Uses the real login pipeline and real newly provisioned accounts. This host has
// no public listener, no fixtures, disabled reminders, and an EF write interceptor.
internal sealed class MainLoginFactory(string root):WebApplicationFactory<global::Program>
{
    public string Connection {get;}=ReadConnection(root);
    private static string ReadConnection(string root){
        var config=new ConfigurationBuilder().SetBasePath(root).AddJsonFile("appsettings.json").AddJsonFile("appsettings.Development.json").Build();
        var connection=config.GetConnectionString("DefaultConnection")!;
        var target=new SqlConnectionStringBuilder(connection);
        if(target.InitialCatalog!="DO_AN_TOT_NGHIEP"||!target.IntegratedSecurity)throw new InvalidOperationException("Expected authorized main target.");
        return connection;
    }
    protected override void ConfigureWebHost(IWebHostBuilder builder){
        builder.UseEnvironment("Development").UseContentRoot(root);
        builder.ConfigureAppConfiguration((_,c)=>c.AddInMemoryCollection(new Dictionary<string,string?>{
            ["ConnectionStrings:DefaultConnection"]=Connection,["Stage3:Enabled"]="true",
            ["Notifications:Reminders:Enabled"]="false",["Email:Provider"]="DevMail",
            ["Account:DevMailDirectory"]=Path.Combine(root,".qa","unused-main-login-mail")
        }));
        builder.ConfigureLogging(l=>l.ClearProviders());
        builder.ConfigureTestServices(services=>{
            services.RemoveAll<DoAnDbContext>();services.RemoveAll<DbContextOptions<DoAnDbContext>>();services.RemoveAll<IDbContextOptionsConfiguration<DoAnDbContext>>();
            services.AddDbContext<DoAnDbContext>(o=>o.UseSqlServer(Connection).AddInterceptors(new MainReadOnlySql()));
        });
    }
}
internal sealed class MainReadOnlySql:DbCommandInterceptor
{
    private static void RequireRead(DbCommand command){if(!command.CommandText.TrimStart().StartsWith("SELECT",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Main login verification is read-only; SQL write blocked.");}
    public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command,CommandEventData data,InterceptionResult<DbDataReader> result){RequireRead(command);return result;}
    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,CommandEventData data,InterceptionResult<DbDataReader> result,CancellationToken ct=default){RequireRead(command);return ValueTask.FromResult(result);}
    public override InterceptionResult<int> NonQueryExecuting(DbCommand command,CommandEventData data,InterceptionResult<int> result){RequireRead(command);return result;}
    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command,CommandEventData data,InterceptionResult<int> result,CancellationToken ct=default){RequireRead(command);return ValueTask.FromResult(result);}
    public override InterceptionResult<object> ScalarExecuting(DbCommand command,CommandEventData data,InterceptionResult<object> result){RequireRead(command);return result;}
    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(DbCommand command,CommandEventData data,InterceptionResult<object> result,CancellationToken ct=default){RequireRead(command);return ValueTask.FromResult(result);}
}
