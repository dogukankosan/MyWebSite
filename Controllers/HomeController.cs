using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using MyWebSite.Classes;
using MyWebSite.Models;
using System.Data;
using System.Data.SqlClient;
using System.Net;

namespace MyWebSite.Controllers
{
    [AllowAnonymous]
    public class HomeController : Controller
    {
        private readonly HomeDataService _data;
        private readonly BackgroundTaskQueue _background;
        private readonly ITimeLimitedDataProtector _captchaProtector;
        private readonly IMemoryCache _cache;
        private static readonly TimeSpan CaptchaLifetime = TimeSpan.FromMinutes(10);
        public HomeController(HomeDataService data, BackgroundTaskQueue background, IDataProtectionProvider dp, IMemoryCache cache)
        {
            _data = data;
            _background = background;
            _captchaProtector = dp.CreateProtector("ContactCaptcha").ToTimeLimitedDataProtector();
            _cache = cache;
        }

        // Math captcha: the answer travels only inside an encrypted, time-limited token, so it is checked server-side.
        [HttpGet("Home/Captcha")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult Captcha()
        {
            int a, b, answer; string op;
            switch (Random.Shared.Next(3))
            {
                case 0: a = Random.Shared.Next(1, 21); b = Random.Shared.Next(1, 11); answer = a + b; op = "+"; break;
                case 1: a = Random.Shared.Next(1, 21); b = Random.Shared.Next(1, 11); if (a < b) (a, b) = (b, a); answer = a - b; op = "-"; break;
                default: a = Random.Shared.Next(1, 11); b = Random.Shared.Next(1, 11); answer = a * b; op = "×"; break;
            }
            string token = _captchaProtector.Protect($"{answer}|{Guid.NewGuid():N}", CaptchaLifetime);
            return Json(new { question = $"{a} {op} {b}", token });
        }

        // Valid once: a solved token cannot be replayed.
        private bool VerifyCaptcha(string? token, int? answer)
        {
            if (string.IsNullOrEmpty(token) || answer is null) return false;
            string payload;
            try { payload = _captchaProtector.Unprotect(token); }
            catch { return false; } // tampered or expired
            if (!_cache.TryGetValue("captcha:" + token, out _))
            {
                _cache.Set("captcha:" + token, true, CaptchaLifetime);
                return int.TryParse(payload.Split('|')[0], out int expected) && expected == answer;
            }
            return false;
        }

        private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();
        private string UserAgent
        {
            get { string ua = Request.Headers.UserAgent.ToString(); return ua.Length > 250 ? ua[..250] : ua; }
        }

        public async Task<IActionResult> Index()
        {
            await LoadBasicAboutDataAsync();
            // Logged in the background: the page does not wait for geo lookup / DB insert.
            string? ip = ClientIp; string ua = UserAgent;
            _background.Enqueue("WebLogAdd", async ct =>
            {
                string geo = await GeoLookup.GetCityAsync(ip);
                await SQLCrud.InsertUpdateDeleteAsync("WebLogAdd", new List<SqlParameter>
                {
                    new("@IPAdress", (object?)ip ?? DBNull.Value),
                    new("@UserGeo", geo),
                    new("@UserInfo", ua)
                });
            });
            return View();
        }
        [HttpPost]
        public async Task<JsonResult> ContactAdd(Contacts c, string website, int? MathCaptcha, string? CaptchaToken)
        {
            if (!string.IsNullOrEmpty(website))
            {
                await Logging.LogAdd("Spam Tespit Edildi", $"IP: {HttpContext.Connection.RemoteIpAddress}, Website field: {website}");
                return Json(new { success = false, message = "Spam tespit edildi." });
            }
            if (!VerifyCaptcha(CaptchaToken, MathCaptcha))
                return Json(new { success = false, captchaError = true, message = "Matematik işlemi yanlış veya süresi doldu. Tekrar deneyin." });
            if (!ModelState.IsValid)
            {
                Dictionary<string, string> errors = new();
                foreach (var key in ModelState.Keys)
                {
                    if (ModelState[key]!.Errors.Any())
                        errors[key] = string.Join(", ", ModelState[key]!.Errors.Select(e => e.ErrorMessage));
                }
                return Json(new { success = false, errors });
            }
            try
            {
                string geo = await GeoLookup.GetCityAsync(HttpContext.Connection.RemoteIpAddress?.ToString());
                string sql = "ContactAdd";
                List<SqlParameter> parameters = new()
        {
            new SqlParameter("@ContactName", c.ContactName),
            new SqlParameter("@ContactMail", c.ContactMail),
            new SqlParameter("@ContactPhone", c.ContactPhone),
            new SqlParameter("@ContactSubject", c.ContactSubject),
            new SqlParameter("@ContactMessage", c.ContactMessage),
            new SqlParameter("@IPAdress", HttpContext.Connection.RemoteIpAddress?.ToString()),
            new SqlParameter("@UserGeo", geo),
            new SqlParameter("@UserInfo", Request.Headers["User-Agent"].ToString())
        };
                // ContactAdd returns 0 = inserted, 1 = rate limited, 2 = invalid; -1 = DB error.
                int result = await SQLCrud.ExecuteScalarAsync(sql, parameters, -1);
                if (result == 1)
                    return Json(new { success = false, message = "Kısa sürede çok fazla mesaj gönderdiniz. Lütfen birkaç dakika sonra tekrar deneyin." });
                if (result != 0)
                    return Json(new { success = false, message = "Mesajınız gönderilemedi. Lütfen tekrar deneyin." });
                string cleanedPhone = c.ContactPhone?
                    .Replace("(", "")
                    .Replace(")", "")
                    .Replace(" ", "")
                    .Replace("-", "")
                    .Replace("+90", "")
                    .Trim() ?? "";
                string whatsappLink = $"https://wa.me/90{Uri.EscapeDataString(cleanedPhone)}?text=Merhaba%2C%20web%20siteniz%20üzerinden%20size%20ulaşıyorum.";
                string mailSubject = $"📩 Yeni İletişim Mesajı — {c.ContactName}";
                // Encode user input before embedding into the HTML mail body.
                Contacts e = new()
                {
                    ContactName = WebUtility.HtmlEncode(c.ContactName) ?? string.Empty,
                    ContactMail = WebUtility.HtmlEncode(c.ContactMail) ?? string.Empty,
                    ContactPhone = WebUtility.HtmlEncode(c.ContactPhone) ?? string.Empty,
                    ContactSubject = WebUtility.HtmlEncode(c.ContactSubject) ?? string.Empty,
                    ContactMessage = WebUtility.HtmlEncode(c.ContactMessage)?.Replace("\n", "<br/>") ?? string.Empty
                };
                geo = WebUtility.HtmlEncode(geo);
                string mailBody = $@"
<html>
<body style='font-family:Segoe UI,Arial,sans-serif;background-color:#f7f9fc;padding:20px;'>
    <div style='max-width:650px;margin:auto;background:#fff;border-radius:8px;box-shadow:0 4px 12px rgba(0,0,0,0.1);overflow:hidden;'>
        <div style='background-color:#4096FF;padding:16px 24px;color:#fff;font-size:18px;font-weight:600;'>
            📩 Yeni İletişim Mesajı — {e.ContactName}
        </div>
        <div style='padding:24px;color:#333;'>
            <p style='margin-bottom:10px;'>Yeni bir iletişim formu gönderildi:</p>
            <hr style='border:none;border-top:1px solid #eee;margin:12px 0;'/>
            <table style='width:100%;font-size:15px;line-height:1.6;'>
                <tr><td style='width:160px;font-weight:bold;'>👤 Ad Soyad:</td><td>{e.ContactName}</td></tr>
                <tr><td style='font-weight:bold;'>📧 E-Posta:</td><td><a href='mailto:{e.ContactMail}' style='color:#4096FF;text-decoration:none;'>{e.ContactMail}</a></td></tr>
                <tr><td style='font-weight:bold;'>📞 Telefon:</td><td><a href='{whatsappLink}' target='_blank' style='color:#25D366;text-decoration:none;'>📱 {e.ContactPhone}</a></td></tr>
                <tr><td style='font-weight:bold;'>📝 Konu:</td><td>{e.ContactSubject}</td></tr>
                <tr><td style='font-weight:bold;vertical-align:top;'>💬 Mesaj:</td><td>{e.ContactMessage}</td></tr>
            </table>
            <hr style='border:none;border-top:1px solid #eee;margin:12px 0;'/>
            <table style='width:100%;font-size:14px;color:#555;'>
                <tr><td style='width:160px;font-weight:bold;'>🌍 IP:</td><td>{HttpContext.Connection.RemoteIpAddress}</td></tr>
                <tr><td style='font-weight:bold;'>📍 Konum:</td><td>{geo}</td></tr>
                <tr><td style='font-weight:bold;'>🕓 Tarih:</td><td>{DateTime.Now.ToString("dd MMMM yyyy HH:mm:ss")}</td></tr>
            </table>
            <hr style='border:none;border-top:1px solid #eee;margin:12px 0;'/>
            <p style='font-size:13px;color:#888;text-align:center;margin-top:15px;'>
                🌐 Bu mesaj <a href='{SiteInfo.BaseUrl}' style='color:#4096FF;text-decoration:none;'>web siteniz</a> üzerinden gönderilmiştir.
            </p>
        </div>
    </div>
</body>
</html>";
                // Message is already saved; the notification mail is sent in the background so the
                // visitor does not wait for SMTP. MailSender logs its own failures.
                _background.Enqueue("ContactMail", _ => new MailSender().SendMail(mailSubject, mailBody));
                return Json(new { success = true, message = "Mesajınız başarıyla gönderildi." });
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("İletişim Gönderme İşlemi Hatalı", ex.Message);
                TempData["Type"] = "error";
                TempData["Message"] = "İletişim Gönderme İşlemi Hatalı";
                return Json(new { success = false, message = "İletişim Gönderme İşlemi Hatalı" });
            }
        }
        // Re-executed for status codes and unhandled exceptions (also for POST requests),
        // so it must not require an antiforgery token.
        [IgnoreAntiforgeryToken]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public async Task<IActionResult> Error()
        {
            var feature = HttpContext.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerPathFeature>();
            if (feature?.Error != null)
                await Logging.LogAdd("[YAKALANMAMIŞ HATA] " + feature.Path, feature.Error.ToString());
            return View();
        }
        // POST + antiforgery (global filter): only the CV button on the site can trigger a download.
        [HttpPost]
        public async Task<IActionResult> DownloadCV()
        {
            try
            {
                string sql = "MyCVGet";
                var cvList = await SQLCrud.ExecuteModelListAsync<MyCV>(
                    sql,
                    null,
                    reader => new MyCV
                    {
                        ID = Convert.ToInt32(reader["ID"]),
                        CV = reader["CV"] as byte[]
                    },
                    CommandType.StoredProcedure
                );
                MyCV? cv = cvList.FirstOrDefault();
                if (cv == null || cv.CV == null)
                    return NotFound("CV bulunamadı");
                // Log only real downloads, in the background (geo lookup + insert do not delay the file).
                string? ip = ClientIp; string ua = UserAgent;
                _background.Enqueue("CvDownloadLogAdd", async ct =>
                {
                    string geo = await GeoLookup.GetCityAsync(ip);
                    await SQLCrud.InsertUpdateDeleteAsync("CvDownloadLogAdd", new List<SqlParameter>
                    {
                        new("@IPAdress", (object?)ip ?? DBNull.Value),
                        new("@UserGeo", geo),
                        new("@UserInfo", ua)
                    });
                });
                string domain = string.IsNullOrEmpty(SiteInfo.Host) ? "CV" : SiteInfo.Host;
                string downloadFileName = $"{domain}-CV.pdf";
                return File(cv.CV, "application/pdf", downloadFileName);
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("CV indirme hatası", ex.ToString());
                return NotFound("CV indirilemedi");
            }
        }
        [AllowAnonymous]
        [HttpGet]
        [Route("Cerez-Politikasi")]
        public async Task<IActionResult> CerezPolitikasi()
        {
            await LoadBasicAboutDataAsync();
            return View();
        }
        [AllowAnonymous]
        [HttpGet]
        [Route("Gizlilik-Politikasi")]
        public async Task<IActionResult> GizlilikPolitikasi()
        {
            await LoadBasicAboutDataAsync();
            return View();
        }
        [AllowAnonymous]
        [HttpGet]
        [Route("Blog")]
        public async Task<IActionResult> Blog()
        {
            await LoadBasicAboutDataAsync();
            return View();
        }
        // Shared by Index / Blog / policy pages. Cached in HomeDataService (no image blobs loaded).
        private async Task LoadBasicAboutDataAsync()
        {
            try
            {
                About about = await _data.GetAboutAsync();
                ViewBag.AboutTitle = about.AboutTitle;
                ViewBag.AboutDetails1 = about.AboutDetails1;
                ViewBag.AboutAdress = about.AboutAdress;
                ViewBag.AboutMail = about.AboutMail;
                ViewBag.AboutPhone = about.AboutPhone;
                ViewBag.AboutWebSite = about.AboutWebSite;
                ViewBag.AboutName = about.AboutName;
                ViewBag.AboutDetails2 = about.AboutDetails2;
                ViewBag.IFrameAdress = about.IFrameAdress;
                ViewBag.Picture1 = _data.AboutPictureUrl(about, 1);
                ViewBag.Picture2 = _data.AboutPictureUrl(about, 2);

                SocialMedia social = await _data.GetSocialAsync();
                ViewBag.FacebookLink = social.FacebookLink;
                ViewBag.GithubLink = social.GithubLink;
                ViewBag.InstagramLink = social.InstagramLink;
                ViewBag.LinkedinLink = social.LinkedinLink;
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Anasayfa bilgi yükleme hatası", ex.Message);
            }
        }
    }
}