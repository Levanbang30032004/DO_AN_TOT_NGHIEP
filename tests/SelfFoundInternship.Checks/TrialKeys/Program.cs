using Microsoft.AspNetCore.DataProtection;

if (!OperatingSystem.IsWindows() || args.Length != 1)
    throw new InvalidOperationException("The isolated Windows trial key directory is required.");

var keys = new DirectoryInfo(Path.GetFullPath(args[0]));
var runtime = keys.Parent;
if (!keys.Exists || keys.Name != "preference-keys" || runtime?.Name != "runtime" ||
    runtime.Parent?.Name != "self-found-internship" || runtime.Parent.Parent?.Name != ".qa")
    throw new InvalidOperationException("Wrong isolated trial path.");

for (var directory = keys; directory != null; directory = directory.Parent)
    if ((directory.Attributes & FileAttributes.ReparsePoint) != 0)
        throw new IOException("Key directory traverses a reparse point.");

if (!keys.EnumerateFiles("key-*.xml").Any() &&
    (keys.EnumerateFileSystemInfos().Any() || Directory.Exists(Path.Combine(runtime.FullName, "InternshipFiles", "preferences"))))
    throw new IOException("Existing trial data requires its original key ring.");

var provider = CreateProvider(keys);
var protector = provider.CreateProtector("SelfFound.RegressionKeyCheck.v1");
var probe = Guid.NewGuid().ToString("N");
if (protector.Unprotect(protector.Protect(probe)) != probe)
    throw new InvalidOperationException("Could not verify the dedicated trial key ring.");

[System.Runtime.Versioning.SupportedOSPlatform("windows")]
static IDataProtectionProvider CreateProvider(DirectoryInfo directory) =>
    DataProtectionProvider.Create(directory, options => options
        .SetApplicationName("DoAnTotNghiep.InternshipPreferences.self-found-regression-v1").ProtectKeysWithDpapi());
