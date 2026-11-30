namespace MyWebSite.Classes
{
    // Public site identity, taken from the About record (AboutWebSite) instead of being hardcoded.
    // Used for canonical / Open Graph / sitemap / mail links. Never derived from the Host header.
    public static class SiteInfo
    {
        // e.g. "https://dogukankosan.com" (no trailing slash). Empty until About has been loaded once.
        public static string BaseUrl { get; private set; } = string.Empty;

        // e.g. "dogukankosan.com"
        public static string Host { get; private set; } = string.Empty;

        internal static void Update(string? webSite)
        {
            string site = (webSite ?? string.Empty).Trim();
            if (site.Length == 0) return;
            if (!site.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !site.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                site = "https://" + site;
            if (!Uri.TryCreate(site, UriKind.Absolute, out Uri? uri)) return;
            Host = uri.Host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? uri.Host[4..] : uri.Host;
            BaseUrl = $"https://{uri.Host}";
        }
    }
}
