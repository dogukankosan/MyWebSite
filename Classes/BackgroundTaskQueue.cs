using System.Threading.Channels;

namespace MyWebSite.Classes
{
    // Fire-and-forget work (geo lookup + log inserts, notification mails) that must not delay the response.
    // Work items must not touch HttpContext: capture IP / user agent etc. before enqueueing.
    public sealed class BackgroundTaskQueue : BackgroundService
    {
        private readonly Channel<(string Name, Func<CancellationToken, Task> Work)> _channel =
            Channel.CreateBounded<(string, Func<CancellationToken, Task>)>(new BoundedChannelOptions(2000)
            {
                FullMode = BoundedChannelFullMode.DropWrite, // under a flood, drop work instead of growing memory
                SingleReader = true
            });

        public bool Enqueue(string name, Func<CancellationToken, Task> work)
        {
            bool queued = _channel.Writer.TryWrite((name, work));
            if (!queued) Logging.WriteToFile("Arka plan kuyruğu dolu, iş atlandı", name);
            return queued;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                await foreach ((string name, Func<CancellationToken, Task> work) in _channel.Reader.ReadAllAsync(stoppingToken))
                {
                    try
                    {
                        await work(stoppingToken);
                    }
                    catch (Exception ex)
                    {
                        Logging.WriteToFile($"Arka plan işi başarısız: {name}", ex.ToString());
                    }
                }
            }
            catch (OperationCanceledException) { /* app shutting down */ }
        }
    }
}
