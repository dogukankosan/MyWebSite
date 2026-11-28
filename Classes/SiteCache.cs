using Microsoft.Extensions.Primitives;

namespace MyWebSite.Classes
{
    // Global invalidation for cached public-site data and image URLs.
    // Any admin write (see InvalidateSiteCacheFilter) calls Invalidate().
    public static class SiteCache
    {
        private static CancellationTokenSource _cts = new();

        // Appended to image URLs (?v=) so browsers fetch fresh images after an admin change.
        public static long Version { get; private set; } = DateTime.UtcNow.Ticks;

        public static IChangeToken CreateToken() => new CancellationChangeToken(_cts.Token);

        public static void Invalidate()
        {
            CancellationTokenSource old = Interlocked.Exchange(ref _cts, new CancellationTokenSource());
            Version = DateTime.UtcNow.Ticks;
            try { old.Cancel(); } finally { old.Dispose(); }
        }
    }
}
