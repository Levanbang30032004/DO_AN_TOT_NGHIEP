using System.Diagnostics;
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Principal;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

// Offline preparation only: no listener, business store, SQL command or activation.
if (args.Length == 4 && args[0] == "--compare-app")
{
    using var left = new PEReader(File.OpenRead(args[1])); using var right = new PEReader(File.OpenRead(args[2]));
    var a = left.GetMetadataReader(); var b = right.GetMetadataReader();
    if (a.MethodDefinitions.Count != b.MethodDefinitions.Count || a.TypeDefinitions.Count != b.TypeDefinitions.Count) throw new InvalidOperationException("App metadata shape changed; do not reuse functional evidence blindly.");
    foreach (var pair in a.MethodDefinitions.Zip(b.MethodDefinitions))
    {
        var x = a.GetMethodDefinition(pair.First); var y = b.GetMethodDefinition(pair.Second);
        if (a.GetString(x.Name) != b.GetString(y.Name) || (x.RelativeVirtualAddress == 0) != (y.RelativeVirtualAddress == 0) ||
            x.RelativeVirtualAddress != 0 && !left.GetMethodBody(x.RelativeVirtualAddress).GetILBytes()!.SequenceEqual(right.GetMethodBody(y.RelativeVirtualAddress).GetILBytes()!))
            throw new InvalidOperationException("App method IL differs; investigate before reusing functional evidence.");
    }
    await File.WriteAllTextAsync(args[3], JsonSerializer.Serialize(new { Methods = a.MethodDefinitions.Count, Types = a.TypeDefinitions.Count, AllMethodIlEqual = true, TestedSha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(args[1]))), PublishedSha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(args[2]))), ReadOnly = true }, new JsonSerializerOptions { WriteIndented = true }));
    Console.WriteLine("Published app method IL matches the already tested app; no functional suite rerun."); return;
}
if (!OperatingSystem.IsWindows()) throw new InvalidOperationException("Reviewed Windows identity required.");
if (args.Length < 3 || args[0] is not ("--prepare" or "--inspect" or "--verify-backup" or "--run-approved"))
    throw new ArgumentException("--prepare candidate report | --inspect candidate publish report | --verify-backup candidate checkpoint report");
var candidate = Path.GetFullPath(args[1]);
var config = new ConfigurationBuilder().AddJsonFile(candidate).Build();
var runApproved = args[0] == "--run-approved";
if (runApproved)
{
    if (args.Length != 4) throw new ArgumentException("active config, publish and explicit approval reference required");
    using var approval = JsonDocument.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(candidate)!, "owner-activation-approval.json")));
    var value = approval.RootElement;
    if (!value.GetProperty("Approved").GetBoolean() || args[3].Length < 10 || value.GetProperty("Reference").GetString() != args[3] ||
        value.GetProperty("ConfigurationSha256").GetString() != Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(candidate))) ||
        value.GetProperty("WindowsIdentity").GetString() != WindowsIdentity.GetCurrent().Name)
        throw new InvalidOperationException("Missing exact owner activation approval for this config and Windows identity.");
    foreach (var prefix in new[] { "Supervision:Workflow", "Internship:Preferences" })
        if (config.GetValue<bool>(prefix + ":Enabled") && (!config.GetValue<bool>(prefix + ":ProductionActivation:Approved") || config[prefix + ":ProductionActivation:Reference"] != args[3]))
            throw new InvalidOperationException("Enabled workflow must carry the exact separately approved reference.");
    if (config.GetValue<bool>("Internship:PreferenceAllocation:Enabled") && !config.GetValue<bool>("Internship:Preferences:Enabled"))
        throw new InvalidOperationException("Allocation requires the approved preference workflow.");
}
foreach (var flag in new[] { "Supervision:Workflow:Enabled", "Supervision:Workflow:ProductionActivation:Approved", "Internship:Preferences:Enabled", "Internship:Preferences:ProductionActivation:Approved", "Internship:PreferenceAllocation:Enabled" })
    if (!runApproved && args[0] != "--verify-backup" && config.GetValue<bool>(flag)) throw new InvalidOperationException("Preparation requires every workflow/approval switch OFF.");
if (config["Supervision:Workflow:ExpectedDatabase"] != "DO_AN_TOT_NGHIEP" || config["Internship:Preferences:ExpectedDatabase"] != "DO_AN_TOT_NGHIEP" ||
    config["Supervision:Workflow:Mode"] != "Production" || config["Internship:Preferences:Mode"] != "Production")
    throw new InvalidOperationException("Exact main Production candidate required; Trial refused.");
var folder = Path.GetDirectoryName(candidate)!;
var appKeys = config["Account:DataProtectionKeyDirectory"]!;
var preferenceKeys = config["Internship:Preferences:KeyDirectory"]!;
var preferenceApplication = "DoAnTotNghiep.InternshipPreferences." + config["Internship:Preferences:DeploymentId"];
var pfx = config["Kestrel:Endpoints:Https:Certificate:Path"]!;
var passwordFile = Path.Combine(folder, "tls", "password.dat");
var probe = Path.Combine(folder, "preference-key-probe.dat");
foreach (var path in new[] { appKeys, preferenceKeys, pfx }) SafePath(path);
using var appProvider = Provider(appKeys, config["Account:DataProtectionApplicationName"]!, false);
var appManager = appProvider.GetRequiredService<IKeyManager>();
if (!appManager.GetAllKeys().Any() || appManager.GetAllKeys().Any(k => k.CreateEncryptor() is null)) throw new InvalidOperationException("Existing application keys must decrypt; never replace them.");
var passwordProtector = appProvider.GetRequiredService<IDataProtectionProvider>().CreateProtector("DoAnTotNghiep.Operations.MainTlsPassword.v1");

if (args[0] == "--prepare")
{
    if (!Path.GetFullPath(preferenceKeys).StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("New dedicated keys must stay inside the protected preparation root.");
    Directory.CreateDirectory(preferenceKeys);
    using var keys = Provider(preferenceKeys, preferenceApplication, false);
    var manager = keys.GetRequiredService<IKeyManager>();
    if (!manager.GetAllKeys().Any()) manager.CreateNewKey(DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddDays(90));
    var protector = keys.GetRequiredService<IDataProtectionProvider>().CreateProtector("Operations.KeyRecoveryProbe.v1");
    if (!File.Exists(probe)) WriteNew(probe, protector.Protect(Encoding.UTF8.GetBytes(Guid.NewGuid().ToString("N"))));
    _ = protector.Unprotect(File.ReadAllBytes(probe));
    if (File.Exists(pfx) != File.Exists(passwordFile)) throw new InvalidOperationException("Incomplete TLS preparation; keep existing files for investigation.");
    if (!File.Exists(pfx))
    {
        Directory.CreateDirectory(Path.GetDirectoryName(pfx)!);
        var password = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest("CN=localhost", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var san = new SubjectAlternativeNameBuilder(); san.AddDnsName("localhost"); san.AddIpAddress(IPAddress.Loopback); san.AddIpAddress(IPAddress.IPv6Loopback);
        request.CertificateExtensions.Add(san.Build());
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, true));
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(new OidCollection { new("1.3.6.1.5.5.7.3.1") }, true));
        using var cert = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddYears(1));
        WriteNew(passwordFile, passwordProtector.Protect(Encoding.UTF8.GetBytes(password)));
        WriteNew(pfx, cert.Export(X509ContentType.Pfx, password));
        WriteNew(Path.Combine(folder, "tls", "localhost.cer"), cert.Export(X509ContentType.Cert));
    }
}

var certificatePassword = Encoding.UTF8.GetString(passwordProtector.Unprotect(File.ReadAllBytes(passwordFile)));
using var certificate = X509CertificateLoader.LoadPkcs12FromFile(pfx, certificatePassword, X509KeyStorageFlags.EphemeralKeySet);
if (!certificate.HasPrivateKey || certificate.NotAfter.ToUniversalTime() <= DateTime.UtcNow || certificate.NotBefore.ToUniversalTime() > DateTime.UtcNow)
    throw new InvalidOperationException("Prepared certificate is not currently valid.");
if (runApproved)
{
    var publish = Path.GetFullPath(args[2]);
    // Foreground owner-operated console: Ctrl+C remains available to the host.
    var start = new ProcessStartInfo("dotnet") { WorkingDirectory = publish, UseShellExecute = false, CreateNoWindow = false };
    start.ArgumentList.Add(Path.Combine(publish, "DoAnTotNghiep.dll"));
    foreach (var key in start.Environment.Keys.Where(k => k.StartsWith("Kestrel__", StringComparison.OrdinalIgnoreCase) || k is "ASPNETCORE_URLS" or "DOTNET_URLS").ToArray()) start.Environment.Remove(key);
    foreach (var entry in config.AsEnumerable().Where(e => e.Value is not null)) start.Environment[entry.Key.Replace(":", "__")] = entry.Value;
    start.Environment["ASPNETCORE_ENVIRONMENT"] = "Production"; start.Environment["DOTNET_ENVIRONMENT"] = "Production";
    start.Environment["DOTNET_gcServer"] = "0"; start.Environment["DOTNET_GCHeapHardLimit"] = "0x30000000";
    start.Environment["Kestrel__Endpoints__Https__Certificate__Password"] = certificatePassword;
    using var process = Process.Start(start)!;
    try
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
        var ready = false; var until = DateTimeOffset.UtcNow.AddSeconds(40);
        while (DateTimeOffset.UtcNow < until && !process.HasExited)
        {
            try { using var response = await client.GetAsync("https://localhost:5107/Account/Login"); ready = response.IsSuccessStatusCode; if (ready) break; }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { }
            await Task.Delay(300);
        }
        if (!ready) throw new InvalidOperationException("Approved HTTPS host failed its health check; no activation receipt written.");
        var publishedHash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(publish, "DoAnTotNghiep.dll"))));
        await File.WriteAllTextAsync(Path.Combine(folder, "activation-completed.json"), JsonSerializer.Serialize(new {
            Reference = args[3], ConfigurationSha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(candidate))),
            WindowsIdentity = WindowsIdentity.GetCurrent().Name, Pid = process.Id, ReadyUtc = DateTimeOffset.UtcNow,
            PublishedAppHash = publishedHash
        }));
    }
    catch { if (!process.HasExited) process.Kill(); throw; }
    Console.WriteLine($"Owner-approved HTTPS host ready, PID{process.Id}; localhost:5107. No flag was changed by the launcher.");
    await process.WaitForExitAsync(); Environment.ExitCode = process.ExitCode; return;
}
using var preferenceProvider = Provider(preferenceKeys, preferenceApplication, false);
var preferenceManager = preferenceProvider.GetRequiredService<IKeyManager>();
if (!preferenceManager.GetAllKeys().Any() || preferenceManager.GetAllKeys().Any(k => k.CreateEncryptor() is null)) throw new InvalidOperationException("Preference keys are not decryptable.");
var probeValue = preferenceProvider.GetRequiredService<IDataProtectionProvider>().CreateProtector("Operations.KeyRecoveryProbe.v1").Unprotect(File.ReadAllBytes(probe));
var report = new Dictionary<string, object?> {
    ["ReadUtc"] = DateTimeOffset.UtcNow, ["Identity"] = WindowsIdentity.GetCurrent().Name,
    ["ApplicationKeys"] = appManager.GetAllKeys().Count, ["PreferenceKeys"] = preferenceManager.GetAllKeys().Count,
    ["ApplicationKeysDecryptable"] = true, ["PreferenceKeysDecryptable"] = true,
    ["PreferenceRecoveryProbeHash"] = Convert.ToHexString(SHA256.HashData(probeValue)),
    ["CertificateThumbprint"] = certificate.Thumbprint, ["CertificateExpiresUtc"] = certificate.NotAfter.ToUniversalTime(),
    ["CertificatePrivateKeyReadable"] = true, ["CertificateTrustInstalledByTool"] = false,
    ["WorkflowEnabled"] = config.GetValue<bool>("Supervision:Workflow:Enabled"), ["PreferencesEnabled"] = config.GetValue<bool>("Internship:Preferences:Enabled"), ["PreferenceAllocationEnabled"] = config.GetValue<bool>("Internship:PreferenceAllocation:Enabled"),
    ["MainWritten"] = false, ["ListenerStarted"] = false, ["ActivationApproved"] = false
};
if (args[0] == "--inspect")
{
    if (args.Length != 4) throw new ArgumentException("candidate publish report required");
    var publish = Path.GetFullPath(args[2]);
    var start = new ProcessStartInfo("dotnet") { WorkingDirectory = publish, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
    start.ArgumentList.Add(Path.Combine(publish, "DoAnTotNghiep.dll")); start.ArgumentList.Add("--check-readiness");
    foreach (var entry in config.AsEnumerable().Where(e => e.Value is not null)) start.Environment[entry.Key.Replace(":", "__")] = entry.Value;
    start.Environment["ASPNETCORE_ENVIRONMENT"] = "Production"; start.Environment["DOTNET_ENVIRONMENT"] = "Production";
    start.Environment["DOTNET_gcServer"] = "0"; start.Environment["DOTNET_GCHeapHardLimit"] = "0x30000000";
    start.Environment["Logging__LogLevel__Default"] = "None"; start.Environment["Kestrel__Endpoints__Https__Certificate__Password"] = certificatePassword;
    using var process = Process.Start(start)!;
    var stdout = process.StandardOutput.ReadToEndAsync(); var stderr = process.StandardError.ReadToEndAsync();
    using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(55)); await process.WaitForExitAsync(deadline.Token);
    if (process.ExitCode != 0) throw new InvalidOperationException("Readiness failed; no activation performed, no sensitive output printed.");
    var readiness = JsonSerializer.Deserialize<JsonElement>(await stdout);
    if (!readiness.GetProperty("ReadOnly").GetBoolean() || !readiness.GetProperty("SchemaVerified").GetBoolean() || readiness.GetProperty("WorkflowEnabled").GetBoolean() || readiness.GetProperty("PreferencesEnabled").GetBoolean()) throw new InvalidOperationException("Unexpected readiness state.");
    report["ProductionReadiness"] = readiness;
    report["PublishedAppSha256"] = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(publish, "DoAnTotNghiep.dll"))));
}
if (args[0] == "--verify-backup")
{
    if (args.Length != 4) throw new ArgumentException("candidate checkpoint report required");
    using var checkpoint = JsonDocument.Parse(File.ReadAllText(args[2]));
    string CopyOf(string source) => checkpoint.RootElement.GetProperty("Storage").EnumerateArray().Single(e => string.Equals(e.GetProperty("Source").GetString(), source, StringComparison.OrdinalIgnoreCase)).GetProperty("Target").GetString()!;
    using var recoveredApp = Provider(CopyOf(appKeys), config["Account:DataProtectionApplicationName"]!, false);
    using var recoveredPreferences = Provider(CopyOf(preferenceKeys), preferenceApplication, false);
    var recoveredProbe = recoveredPreferences.GetRequiredService<IDataProtectionProvider>().CreateProtector("Operations.KeyRecoveryProbe.v1").Unprotect(File.ReadAllBytes(probe));
    if (!recoveredProbe.SequenceEqual(probeValue)) throw new InvalidOperationException("Copied preference keys cannot recover the protected probe.");
    var recoveredPassword = recoveredApp.GetRequiredService<IDataProtectionProvider>().CreateProtector("DoAnTotNghiep.Operations.MainTlsPassword.v1").Unprotect(File.ReadAllBytes(Path.Combine(CopyOf(Path.Combine(folder,"tls")),"password.dat")));
    if (Encoding.UTF8.GetString(recoveredPassword) != certificatePassword) throw new InvalidOperationException("Copied application keys cannot recover the TLS password.");
    report["CopiedKeysRecoveryPassed"] = true; report["SameWindowsIdentityOnly"] = true;
    var schoolPlan = Path.Combine(CopyOf(config["Supervision:DraftDirectory"]!), "school-plan.dat");
    var schoolBytes = recoveredApp.GetRequiredService<IDataProtectionProvider>().CreateProtector("DoAnTotNghiep.Supervision.SchoolPlan.v1").Unprotect(File.ReadAllBytes(schoolPlan));
    using var schoolJson = JsonDocument.Parse(schoolBytes);
    report["CopiedSchoolPlanDecryptable"] = schoolJson.RootElement.ValueKind == JsonValueKind.Object;
}
await File.WriteAllTextAsync(Path.GetFullPath(args[^1]), JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
Console.WriteLine("Inactive main preparation verified; no SQL writes, listener, certificate trust or workflow activation.");

static ServiceProvider Provider(string path, string application, bool automatic)
{
    var services = new ServiceCollection(); services.AddLogging(b => b.SetMinimumLevel(LogLevel.None));
    var builder = services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(path)).SetApplicationName(application).ProtectKeysWithDpapi();
    if (!automatic) builder.DisableAutomaticKeyGeneration();
    return services.BuildServiceProvider();
}
static void WriteNew(string path, byte[] bytes)
{
    using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough); stream.Write(bytes); stream.Flush(true);
}
static void SafePath(string path)
{
    if (!Path.IsPathFullyQualified(path)) throw new InvalidOperationException("Absolute private paths required.");
    for (var p = Path.GetFullPath(path); !string.IsNullOrEmpty(p); p = Path.GetDirectoryName(p))
        if ((Directory.Exists(p) || File.Exists(p)) && (File.GetAttributes(p) & FileAttributes.ReparsePoint) != 0) throw new IOException("Reparse point refused.");
}
