namespace FinalResultsChecks
{
    internal static class Runner
    {
        public static Task Main(string[] args) => Stage4Checks.Entry.FinalResults(args);
    }
}

namespace Stage4Checks
{
    internal static partial class Entry
    {
        public static async Task FinalResults(string[] args)
        {
            Stage1Checks.Checks? checks = null;
            try
            {
                if (args.Length > 0 && !args.SequenceEqual(new[] { "--browser-host" }))
                    throw new InvalidOperationException("Only SQLite RAM/TestServer is allowed. SQL arguments are forbidden.");
                System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("vi-VN");
                using var app = new Stage1Checks.TestApp();
                await app.ReadAsync(db => db.Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite"
                    ? Task.FromResult(0) : throw new InvalidOperationException("Refusing writes outside SQLite RAM."));
                await app.SeedAsync(); var f = await Fixtures(app);
                if (args.Length > 0) { await GradingChecks.BrowserHost.Run(app); return; }
                checks = new Stage1Checks.Checks(app);
                await Results(app, checks, f);
                await PublicationSafety(app, checks, f);
                await ReceiptSafety(app, checks, f);
                await EvidenceSafety(app, checks, f);
                await FailureSafety(app, checks, f);
                await SqlTranslation(app, checks);
                Console.WriteLine($"Passed: {checks.Passed}, Failed: 0, Skipped: 0");
                Console.WriteLine("SQLite RAM/TestServer; SQL Server translation only, no SQL connection. Main data/schema/notifications untouched.");
            }
            catch (Exception e)
            {
                Console.Error.WriteLine($"Passed: {checks?.Passed ?? 0}, Failed: 1, Skipped: 0\n{e}");
                Environment.ExitCode = 1;
            }
        }
    }
}
