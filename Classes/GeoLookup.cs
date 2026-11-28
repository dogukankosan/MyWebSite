using Newtonsoft.Json.Linq;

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
                JObject json = JObject.Parse(response);
                if (json["status"]?.ToString() != "success") return fallback;
                string result = $"{json["city"]}, {json["country"]}".Trim(',', ' ');
                return string.IsNullOrEmpty(result) ? fallback : result;
            }
            catch
            {
                return fallback;
            }
        }
    }
}
