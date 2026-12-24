namespace PrintFlow.Services.Backup;

/// <summary>
/// Makes an automatic backup when the newest one is a day old. It checks at start and then
/// every hour, so a workshop computer that runs for weeks still gets a copy every day.
/// </summary>
public class DailyBackupService(BackupService backups, ILogger<DailyBackupService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromDays(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        do
        {
            try
            {
                var latest = backups.List().FirstOrDefault(b => b.IsAutomatic);
                if (latest is null || DateTime.UtcNow - latest.CreatedAtUtc >= Interval)
                {
                    await backups.CreateAsync(automatic: true, stoppingToken);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Automatic backup failed");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
