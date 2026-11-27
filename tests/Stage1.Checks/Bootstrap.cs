using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace Stage1Checks;

internal static class Bootstrap
{
    public static async Task Run(Checks c)
    {
        using var app = new TestApp();
        await app.SeedAsync(admins: false);
        var before = await app.ReadAsync(db => db.Users.CountAsync());
        async Task<string> Invoke(string email)
        {
            var previousOutput = Console.Out;
            using var input = new StringReader(email + "\nCLI fixture\n" + TestApp.Password + "\n" + TestApp.Password + "\n");
            using var output = new StringWriter();
            try
            {
                Console.SetOut(output);
                await AdminBootstrap.RunAsync(app.Services, input);
                return output.ToString();
            }
            finally { Console.SetOut(previousOutput); }
        }
        var duplicate = await Invoke("student@example.invalid");
        c.That(duplicate.Contains("Email đã có tài khoản") && await app.ReadAsync(db => db.Users.CountAsync()) == before,
            "CLI refuses an existing Student email without elevating it");
        var created = await Invoke("first-admin@example.invalid");
        c.That(created.Contains("Đã tạo Admin đầu tiên") && await app.ReadAsync(db => db.Users.CountAsync(u => u.IsActive &&
            u.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Admin))) == 1, "CLI can create the first Admin when other roles already exist");
        var repeated = await Invoke("second-admin@example.invalid");
        c.That(repeated.Contains("Đã có tài khoản mang vai trò Admin") && await app.ReadAsync(db => db.Users.CountAsync()) == before + 1,
            "CLI cannot create a second bootstrap Admin");
        await app.ReadAsync(async db => { var user = await db.Users.SingleAsync(u => u.Email == "first-admin@example.invalid"); user.IsActive = false; await db.SaveChangesAsync(); return 0; });
        var locked = await Invoke("replacement-admin@example.invalid");
        c.That(locked.Contains("Đã có tài khoản mang vai trò Admin") && await app.ReadAsync(db => db.Users.CountAsync()) == before + 1,
            "CLI cannot bypass an existing locked Admin");
        c.That(!created.Contains(TestApp.Password), "CLI prompts never echo the supplied password");
    }
}
