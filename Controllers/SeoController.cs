using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyWebSite.Classes;
using System.Text;
using System.Text.Json;

namespace MyWebSite.Controllers
{
    // robots.txt, sitemap.xml, security.txt and the web manifest, built from the About record
    // (site address, name, mail) so nothing has to be edited by hand when those change.
    [AllowAnonymous]
    public class SeoController : Controller
    {
        private readonly HomeDataService _data;
        public SeoController(HomeDataService data) => _data = data;

        // Last deploy time: policy pages only change with a release.
        private static readonly DateTime BuildDate = System.IO.File.GetLastWriteTimeUtc(typeof(SeoController).Assembly.Location);

        [HttpGet("/robots.txt")]
        [ResponseCache(Duration = 86400)]
        public async Task<IActionResult> Robots()
        {
            await _data.GetAboutAsync();
            string body = "User-agent: *\nDisallow: /d/\nDisallow: /Certificate/\n\n" +
                          (SiteInfo.BaseUrl.Length > 0 ? $"Sitemap: {SiteInfo.BaseUrl}/sitemap.xml\n" : string.Empty);
            return Content(body, "text/plain", Encoding.UTF8);
        }

        [HttpGet("/sitemap.xml")]
        [ResponseCache(Duration = 3600)]
        public async Task<IActionResult> Sitemap()
        {
            await _data.GetAboutAsync();
            string root = SiteInfo.BaseUrl.Length > 0 ? SiteInfo.BaseUrl : $"{Request.Scheme}://{Request.Host}";
            // Home page changes whenever the admin edits content (SiteCache.Version = time of last change).
            DateTime homeChanged = new DateTime(SiteCache.Version, DateTimeKind.Utc);
            (string Path, DateTime Changed, string Freq, string Priority)[] urls =
            {
                ("/", homeChanged > BuildDate ? homeChanged : BuildDate, "weekly", "1.0"),
                ("/Cerez-Politikasi", BuildDate, "yearly", "0.2"),
                ("/Gizlilik-Politikasi", BuildDate, "yearly", "0.2")
                // Blog is left out while it is under construction (noindex).
            };
            StringBuilder sb = new("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">\n");
            foreach (var u in urls)
                sb.Append($"  <url>\n    <loc>{root}{u.Path}</loc>\n    <lastmod>{u.Changed:yyyy-MM-dd}</lastmod>\n    <changefreq>{u.Freq}</changefreq>\n    <priority>{u.Priority}</priority>\n  </url>\n");
            sb.Append("</urlset>\n");
            return Content(sb.ToString(), "application/xml", Encoding.UTF8);
        }

        [HttpGet("/.well-known/security.txt")]
        [ResponseCache(Duration = 86400)]
        public async Task<IActionResult> SecurityTxt()
        {
            var about = await _data.GetAboutAsync();
            StringBuilder sb = new();
            if (!string.IsNullOrWhiteSpace(about.AboutMail)) sb.Append($"Contact: mailto:{about.AboutMail}\n");
            // RFC 9116: must not be further than a year ahead; rolling value, never goes stale.
            sb.Append($"Expires: {DateTime.UtcNow.Date.AddDays(365):yyyy-MM-dd}T00:00:00Z\n");
            sb.Append("Preferred-Languages: tr, en\n");
            if (SiteInfo.BaseUrl.Length > 0) sb.Append($"Canonical: {SiteInfo.BaseUrl}/.well-known/security.txt\n");
            return Content(sb.ToString(), "text/plain", Encoding.UTF8);
        }

        [HttpGet("/site.webmanifest")]
        [ResponseCache(Duration = 86400)]
        public async Task<IActionResult> Manifest()
        {
            var about = await _data.GetAboutAsync();
            string name = string.IsNullOrWhiteSpace(about.AboutTitle) ? about.AboutName : $"{about.AboutName} | {about.AboutTitle}";
            var manifest = new
            {
                name,
                short_name = about.AboutName,
                start_url = "/",
                display = "browser",
                lang = "tr",
                background_color = "#ffffff",
                theme_color = "#212529",
                icons = new[]
                {
                    new { src = "/icon-192.png", sizes = "192x192", type = "image/png" },
                    new { src = "/icon-512.png", sizes = "512x512", type = "image/png" }
                }
            };
            return Content(JsonSerializer.Serialize(manifest), "application/manifest+json", Encoding.UTF8);
        }
    }
}
