using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace DoAnTotNghiep.Areas.Admin.Services;

public sealed class StudentAccountMailWorker(StudentAccountMailStore store, IServiceScopeFactory scopes,
    IConfiguration configuration, ILogger<StudentAccountMailWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!store.Configured) return;
        var interval = TimeSpan.FromMilliseconds(Math.Clamp(
            configuration.GetValue<int?>("StudentAccountEmail:SendIntervalMs") ?? 3000, 250, 3600000));
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var lease = store.TryBecomeSender();
                if (lease is null) continue;
                foreach (var id in store.BatchIds())
                    await ProcessBatchAsync(id, interval, stoppingToken);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or CryptographicException)
            {
                logger.LogWarning("Student email spool temporarily unavailable ({ErrorType}).", e.GetType().Name);
            }
        }
    }

    private async Task ProcessBatchAsync(Guid id, TimeSpan interval, CancellationToken cancellation)
    {
        try
        {
            if (store.ReadBatch(id) is not { QueuedAt: not null } batch) return;
            foreach (var recipient in batch.Recipients)
            {
                cancellation.ThrowIfCancellationRequested();
                if (store.ReadDelivery(batch, recipient.UserId).Status is not (StudentMailStatus.Pending or StudentMailStatus.Sending)) continue;
                using var scope = scopes.CreateScope();
                var mail = scope.ServiceProvider.GetRequiredService<StudentAccountMailService>();
                if (await mail.DeliverAsync(batch, recipient, cancellation))
                    await Task.Delay(interval, cancellation);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or CryptographicException or JsonException or SqlException)
        {
            logger.LogWarning("Student email batch temporarily unavailable ({ErrorType}).", e.GetType().Name);
        }
    }
}
