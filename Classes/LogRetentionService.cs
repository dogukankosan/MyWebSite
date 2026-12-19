namespace MyWebSite.Classes
{
    // KVKK: visit/download/admin logs older than 365 days are deleted once a day (dbo.LogRetentionCleanup).
    // Contact messages are not touched. The privacy policy states this 1-year retention.
    public sealed class LogRetentionService : BackgroundService
    {
        private const int RetentionDays = 365;

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                // Let the app finish starting before the first run.
                await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken);
                while (!stoppingToken.IsCancellationRequested)
                {
                    try
                    {
                        await SQLCrud.ExecuteOrThrowAsync("LogRetentionCleanup",
                            new List<System.Data.SqlClient.SqlParameter> { new("@Days", RetentionDays) });
                    }
                    catch (Exception ex)
                    {
                        Logging.WriteToFile("Log saklama temizliği başarısız", ex.ToString());
                    }
                    // Blog uploads never attached to a saved post (editor closed without saving).
                    try
                    {
                        await SQLCrud.ExecuteOrThrowAsync("BlogMediaCleanup",
                            new List<System.Data.SqlClient.SqlParameter> { new("@Hours", 48) });
                    }
                    catch (Exception ex)
                    {
                        Logging.WriteToFile("Blog medya temizliği başarısız", ex.ToString());
                    }
                    await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
                }
            }
            catch (OperationCanceledException) { /* app shutting down */ }
        }
    }
}
