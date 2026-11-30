using System.Text.Json;

namespace MyWebSite.Classes
{
    // Shared, non-throwing IP -> "City, Country" lookup. Never blocks the request for long.
    internal static class GeoLookup
    {
        private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(3) };

        internal static async Task<string> GetCityAsync(string? ip, string fallback = "Bilinmiyor")
        {
            if (string.IsNullOrWhiteSpace(ip)) return fallback;
            try
            {
                string response = await Client.GetStringAsync($"http://ip-api.com/json/{Uri.EscapeDataString(ip)}?fields=status,country,city");
                using JsonDocument doc = JsonDocument.Parse(response);
                JsonElement json = doc.RootElement;
                string? Get(string name) => json.TryGetProperty(name, out JsonElement v) ? v.GetString() : null;
                if (Get("status") != "success") return fallback;
                string result = $"{Get("city")}, {Get("country")}".Trim(',', ' ');
                return string.IsNullOrEmpty(result) ? fallback : result;
            }
            catch
            {
                return fallback;
            }
        }
    }
}
