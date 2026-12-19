using DoAnTotNghiep.Features.Notifications.Hubs;
using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Features.Account.Services;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Features.Student.Services;

using Microsoft.EntityFrameworkCore;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
var selfFound = builder.Configuration.GetValue<bool>("Internship:SelfFound:Enabled");
var selfFoundTrial = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(
    builder.Configuration.GetConnectionString("DefaultConnection") ?? "").InitialCatalog == Stage3SchemaVerifier.SelfFoundTrialDatabase;

// 1. Đăng ký ASP.NET Core MVC
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    options.Filters.Add<AntiforgeryFailureFilter>();
    options.Filters.Add<NotificationCommitFilter>();
}).AddRazorOptions(options =>
{
    // Feature folders change source locations; controller names and URLs stay stable.
    foreach (var feature in new[] { "Account", "Student", "Lecturer", "Employer", "Internship", "Thesis", "Evaluation", "Notifications", "Shared" })
        options.ViewLocationFormats.Insert(0, $"/Features/{feature}/Views/{{1}}/{{0}}.cshtml");
});
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<AccountProfileService>();
builder.Services.AddScoped<PrivateAvatarFiles>();
builder.Services.AddScoped<PasswordRecoveryService>();
builder.Services.AddSingleton<ISmtpTransport, SystemSmtpTransport>();
builder.Services.AddScoped<IEmailSender, ConfiguredEmailSender>();
builder.Services.AddScoped<AccountCookieEvents>();
builder.Services.AddScoped<DashboardService>();
builder.Services.AddScoped<RegistrationService>();
builder.Services.AddScoped<AdminAccountService>();
builder.Services.AddScoped<AdminCatalogService>();
builder.Services.AddScoped<AdminAuditService>();
builder.Services.AddScoped<StudentAccountService>();
builder.Services.AddScoped<InternshipPolicy>();
builder.Services.AddSingleton<Stage3SchemaState>();
builder.Services.AddScoped<SqlCourseEnrollmentSource>();
builder.Services.AddScoped<ICourseEnrollmentSource>(sp => sp.GetRequiredService<DoAnDbContext>().Stage3Enabled
    ? sp.GetRequiredService<SqlCourseEnrollmentSource>() : new UnavailableCourseEnrollmentSource());
builder.Services.AddScoped<PrivateInternshipFiles>();
builder.Services.AddScoped<StudentCvService>();
builder.Services.AddScoped<AcademicEligibilityService>();
builder.Services.AddScoped<InternshipRoundService>();
builder.Services.AddScoped<ThesisRoundService>();
builder.Services.AddScoped<RoundReadinessService>();
builder.Services.AddScoped<CourseEnrollmentExcelReader>();
builder.Services.AddSingleton<CourseEnrollmentPreviewValidator>();
builder.Services.AddSingleton<CourseEnrollmentPreparationStore>();
builder.Services.AddScoped<CourseEnrollmentPreparationService>();
builder.Services.AddScoped<TrainingCatalogService>();
builder.Services.AddSingleton<BulkTrainingMappingStore>();
builder.Services.AddScoped<CourseEnrollmentService>();
builder.Services.AddScoped<SupervisionService>();
builder.Services.AddSingleton<SupervisionPreviewStore>();
builder.Services.AddScoped<SupervisionDraftStore>();
builder.Services.AddSingleton<SupervisionWorkflowStore>();
builder.Services.AddSingleton<SupervisionWorkflowDeployment>();
builder.Services.AddSingleton<ISupervisionWorkflowFaults,NoSupervisionWorkflowFaults>();
builder.Services.AddScoped<ThesisTopicService>();
builder.Services.AddScoped<ThesisAgreementService>();
builder.Services.AddScoped<ThesisEligibilityPolicy>();
builder.Services.AddScoped<ThesisGroupService>();
builder.Services.AddScoped<ThesisRegistrationService>();
builder.Services.AddScoped<ThesisAssignmentService>();
builder.Services.AddScoped<ThesisMatchingService>();
builder.Services.AddScoped<ThesisMilestoneService>();
builder.Services.AddScoped<PrivateThesisFiles>();
builder.Services.AddScoped<ThesisReportService>();
builder.Services.AddScoped<RubricService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<NotificationRecipientResolver>();
builder.Services.AddScoped<NotificationBroadcastService>();
builder.Services.AddScoped<RecruitmentAnnouncementService>();
builder.Services.AddScoped<DeadlineReminderService>();
builder.Services.AddHostedService<DeadlineReminderWorker>();
builder.Services.AddScoped<NotificationCommitFilter>();
builder.Services.AddScoped<NotificationRealtimeDispatcher>();
builder.Services.AddSignalR(options => { options.EnableDetailedErrors = false; options.MaximumReceiveMessageSize = 4096; });
builder.Services.AddScoped<AdminReportingService>();
builder.Services.AddScoped<EvaluationService>();
builder.Services.AddSingleton<FinalResultPolicy>();
builder.Services.AddScoped<FinalResultService>();
builder.Services.AddScoped<CombinedResultService>();
builder.Services.AddScoped<RoundGradingPolicyService>();
builder.Services.AddScoped<InternshipGradingService>();
builder.Services.AddScoped<ThesisDefenseService>();
builder.Services.AddScoped<ThesisGradingService>();
builder.Services.AddSingleton<GradeBatchStore>();
builder.Services.AddScoped<InternshipRecruitmentService>();
builder.Services.AddScoped<InternshipPlacementService>();
builder.Services.AddScoped<SelfFoundInternshipService>();
builder.Services.AddScoped<ExecutionProgressService>();
builder.Services.AddScoped<InternshipPartnerService>();
builder.Services.AddScoped<InternshipAllocationService>();
builder.Services.AddScoped<InternshipPreferenceService>();
builder.Services.AddSingleton<InternshipPreferenceDeployment>();
builder.Services.AddSingleton<InternshipPreferenceStore>();
builder.Services.AddSingleton<InternshipAllocationStore>();
builder.Services.AddScoped<InitialPasswordService>();
builder.Services.AddSingleton<StudentExcelService>();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<StudentImportStore>();
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
builder.Services.AddSingleton<StudentHandoverStore>();
builder.Services.AddSingleton<StudentAccountMailStore>();
builder.Services.AddScoped<StudentAccountMailService>();
builder.Services.AddHostedService<StudentAccountMailWorker>();
var protection = builder.Services.AddDataProtection().SetApplicationName(builder.Configuration["Account:DataProtectionApplicationName"]??"DoAnTotNghiep");
if (builder.Configuration["Account:DataProtectionKeyDirectory"] is string keyDirectory)
{
    protection.PersistKeysToFileSystem(new DirectoryInfo(keyDirectory));
    if (OperatingSystem.IsWindows()) protection.ProtectKeysWithDpapi();
}
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.Name = selfFoundTrial ? "DoAnTotNghiep.SelfFoundTrial.Session" : "DoAnTotNghiep.Session";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromHours(2);
        options.SlidingExpiration = false;
        options.EventsType = typeof(AccountCookieEvents);
    });
builder.Services.AddAuthorization(options =>
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("account-login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 15, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    options.AddPolicy("account-recovery", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(10), QueueLimit = 0 }));
    options.AddPolicy("account-registration", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(10), QueueLimit = 0 }));
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
        await context.HttpContext.Response.WriteAsync("Bạn thao tác quá nhiều lần. Hãy đợi một lát rồi thử lại.", cancellationToken);
    };
});

// 2. Kết nối SQL Server
builder.Services.AddDbContext<DoAnDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")
    )
);

var app = builder.Build();
// Explicit local operations command: inspect only, never start a listener,
// generate replacement keys, provision accounts or activate a workflow.
if (args.SequenceEqual(new[] { "--check-readiness" }))
{
    var readiness = await ReleaseReadiness.InspectAsync(app.Services, app.Environment, builder.Configuration);
    Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(readiness, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
    Environment.ExitCode = readiness.SqlConnected && readiness.SchemaVerified ? 0 : 2;
    return;
}
if (app.Environment.IsDevelopment())
{
    // Safe local diagnostics: no account details, connection strings or keys.
    app.Logger.LogInformation("Local runtime GC: {GcMode}; logical processors: {ProcessorCount}",
        System.Runtime.GCSettings.IsServerGC ? "Server" : "Workstation", Environment.ProcessorCount);
}
if (selfFound && !builder.Configuration.GetValue<bool>("Stage3:Enabled"))
    throw new InvalidOperationException("Self-found internships require verified Stage3.");
if (builder.Configuration.GetValue<bool>("Stage3:Enabled"))
{
    var connection = builder.Configuration.GetConnectionString("DefaultConnection") ?? "";
    var state = app.Services.GetRequiredService<Stage3SchemaState>();
    await Stage3SchemaVerifier.VerifyAsync(connection, selfFound, app.Environment.EnvironmentName);
    state.Enabled = true;
    state.SelfFoundEnabled = selfFound;
}

// Lệnh nội bộ, không mở một URL tạo Admin cho khách truy cập.
if (args.Contains("--create-admin"))
{
    await AdminBootstrap.RunAsync(app.Services);
    return;
}

// 3. Cấu hình xử lý lỗi
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

// 4. Cấu hình định tuyến
// Render browser errors on safe reads only. Re-executing a failed POST would
// invoke MVC antiforgery validation again and could replace a 401/403 with 400.
app.UseWhen(context => (HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method)) &&
    !context.Request.Path.StartsWithSegments("/hubs"), branch =>
    branch.UseStatusCodePagesWithReExecute("/Home/StatusPage", "?code={0}"));
app.UseRouting();

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/hubs/notifications"))
    {
        var origin = context.Request.Headers.Origin.ToString();
        if (origin.Length > 0 && (!Uri.TryCreate(origin, UriKind.Absolute, out var uri) ||
            !string.Equals(uri.Scheme + "://" + uri.Authority, context.Request.Scheme + "://" + context.Request.Host, StringComparison.OrdinalIgnoreCase)))
        { context.Response.StatusCode = 403; return; }
        if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method))
        {
            try { await context.RequestServices.GetRequiredService<Microsoft.AspNetCore.Antiforgery.IAntiforgery>().ValidateRequestAsync(context); }
            catch (Microsoft.AspNetCore.Antiforgery.AntiforgeryValidationException) { context.Response.StatusCode = 400; return; }
        }
    }
    await next(context);
});
app.MapHub<DoAnTotNghiep.Features.Notifications.Hubs.NotificationHub>("/hubs/notifications", options => options.CloseOnAuthenticationExpiration = true);

// 5. Phục vụ CSS, JS, hình ảnh của template
app.MapStaticAssets().AllowAnonymous().WithMetadata(new PublicStaticAssetEndpoint());

// 6. Cấu hình MVC
// Area Admin dùng layout Gentelella riêng với các trang công khai Boldo.
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// 7. Chạy ứng dụng
app.Run();

// Cho phép bộ kiểm tra HTTP khởi động ứng dụng trong TestServer.
public partial class Program { }
