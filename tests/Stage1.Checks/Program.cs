namespace Stage1Checks;

internal static class Entry
{
    public static async Task Main(string[] args)
    {
        Checks? checks = null;
        try
        {
            string? sqlConnection = null;
            if (args.Contains("--sql-server"))
            {
                if (!args.Contains("--allow-test-database-writes")) throw new InvalidOperationException("SQL fixture writes require explicit approval and --allow-test-database-writes.");
                sqlConnection = Environment.GetEnvironmentVariable("STAGE1_SQL_TEST_CONNECTION");
                if (string.IsNullOrWhiteSpace(sqlConnection)) throw new InvalidOperationException("STAGE1_SQL_TEST_CONNECTION is required; never use the main connection.");
            }
            using var app = new TestApp(sqlConnection);
            await app.SeedAsync();
            if (args.Contains("--browser-host"))
            {
                await BrowserHost.Run(app);
                return;
            }
            checks = new Checks(app);
            await Students.Run(checks);
            await Management.Run(checks);
            await Registrations.Run(checks);
            await DataScopes.Run(checks);
            await Authentication.Run(checks);
            await RoleProfiles.Run(checks);
            await Bootstrap.Run(checks);
            await Concurrency.Run(checks, useExistingApp: app.IsSqlServer);
            Console.WriteLine($"Passed: {checks.Passed}, Failed: 0, Skipped: 0");
            Console.WriteLine(app.IsSqlServer
                ? "Approved isolated SQL Server suite complete; CLI core and role-password subsets use separate SQLite memory. No main database accessed."
                : "Stage 1 memory/HTTP checks complete. No SQL Server or production data accessed.");
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"Passed: {checks?.Passed ?? 0}, Failed: 1, Skipped: 0");
            Console.Error.WriteLine(error);
            Environment.ExitCode = 1;
        }
    }
}
