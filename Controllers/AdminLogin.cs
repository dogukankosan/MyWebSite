using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using MyWebSite.Classes;
using MyWebSite.Models;
using System.Data.SqlClient;
using System.Net;
using System.Security.Claims;

namespace MyWebSite.Controllers
{
    [Route("AdminGiris")]
    public class AdminLogin : Controller
    {
        private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

        // Failed-login mail throttle: at most one non-lock mail per IP per hour.
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, DateTime> LastMailByIp = new();

        private static bool ShouldSendFailedLoginMail(string? ip)
        {
            string key = ip ?? "unknown";
            DateTime now = DateTime.UtcNow;
            foreach (var kv in LastMailByIp)
                if (now - kv.Value > TimeSpan.FromHours(1))
                    LastMailByIp.TryRemove(kv.Key, out _);
            return LastMailByIp.TryAdd(key, now);
        }

        // AdminLoginErrorGet raises an error when the IP has >= 3 failed attempts.
        private async Task<bool> IsIpLockedAsync()
        {
            List<SqlParameter> parameters = new() { new SqlParameter("@IPAdress", ClientIp) };
            return !await SQLCrud.InsertUpdateDeleteAsync("AdminLoginErrorGet", parameters);
        }

        [Route("Panel")]
        [HttpGet]
        public async Task<IActionResult> Panel()
        {
            // Locked IPs get 404 silently; the block notification mail is sent once, on the attempt that triggers the lock.
            if (await IsIpLockedAsync())
                return NotFound();
            return View();
        }

        [Route("Panel")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Panel(Login model)
        {
            if (await IsIpLockedAsync())
            {
                return Json(new
                {
                    success = false,
                    locked = true,
                    alertMessage = "Çok fazla hatalı deneme yapıldı. Erişim engellendi."
                });
            }
            if (!ModelState.IsValid)
            {
                Dictionary<string, string> errors = ModelState
                    .Where(x => x.Value!.Errors.Any())
                    .ToDictionary(x => x.Key, x => string.Join(", ", x.Value!.Errors.Select(e => e.ErrorMessage)));
                return Json(new { success = false, errors });
            }
            try
            {
                List<SqlParameter> parameters = new()
                {
                    new SqlParameter("@AdminUserName", model.UserName)
                };
                string storedHash = await SQLCrud.ExecuteScalarAsync("AdminLoginSignUp", parameters, string.Empty);
                if (HashingControl.VerifyPassword(model.Password, storedHash))
                {
                    // Transparently upgrade legacy SHA256 hash to PBKDF2.
                    if (HashingControl.NeedsRehash(storedHash))
                    {
                        await SQLCrud.InsertUpdateDeleteAsync("AdminLoginUpdate", new List<SqlParameter>
                        {
                            new("@AdminUserName", model.UserName),
                            new("@Password_", HashingControl.HashPassword(model.Password))
                        });
                    }
                    List<Claim> claims = new()
                    {
                        new Claim(ClaimTypes.Name, model.UserName),
                        new Claim(ClaimTypes.Role, "Admin")
                    };
                    ClaimsIdentity identity = new(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                    AuthenticationProperties props = new()
                    {
                        IsPersistent = false,
                        ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(30),
                        AllowRefresh = true
                    };
                    await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity), props);
                    return Json(new { success = true, redirectUrl = Url.Action("Anasayfa", "Admin") });
                }

                string geo = await GeoLookup.GetCityAsync(ClientIp);
                List<SqlParameter> insertParams = new()
                {
                    new SqlParameter("@IPAdress", ClientIp),
                    new SqlParameter("@Geo", geo),
                    new SqlParameter("@UserInfo", Request.Headers["User-Agent"].ToString())
                };
                await SQLCrud.InsertUpdateDeleteAsync("AdminLoginInsert", insertParams);

                bool nowLocked = await IsIpLockedAsync();
                if (nowLocked || ShouldSendFailedLoginMail(ClientIp))
                    await SendFailedLoginMailAsync(model.UserName, geo, nowLocked);
                await Logging.LogAdd("Admin Giriş Panelde Hatalı Giriş",
                    nowLocked
                        ? "Kullanıcı 3 defa üst üste hatalı giriş yaptı ve sistem erişimi kilitlendi."
                        : "Hatalı kullanıcı bilgileriyle giriş denemesi yapıldı.");
                return Json(new
                {
                    success = false,
                    locked = true,
                    alertMessage = nowLocked
                        ? "Çok fazla hatalı deneme yapıldı. Erişim engellendi."
                        : "Hatalı kullanıcı adı veya şifre girildi."
                });
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Admin Giriş Panelde Hata", ex.Message);
                return Json(new { success = false, alertMessage = "Beklenmedik bir hata oluştu." });
            }
        }

        private async Task SendFailedLoginMailAsync(string? userName, string geo, bool locked)
        {
            string safeUser = WebUtility.HtmlEncode(userName ?? string.Empty);
            string safeGeo = WebUtility.HtmlEncode(geo);
            string safeIp = WebUtility.HtmlEncode(ClientIp ?? "Bilinmiyor");
            string safeHost = WebUtility.HtmlEncode(SiteInfo.BaseUrl);
            string color = locked ? "#d6336c" : "#e03131";
            string title = locked ? "🚫 Yönetici Girişi Engellendi" : "🚨 Hatalı Yönetici Girişi Tespit Edildi";
            string subject = locked
                ? "🚫 Yönetici Girişi Engellendi - 3 Defa Hatalı Deneme"
                : "🚨 Web Sitenizde Hatalı Yönetici Girişi Tespit Edildi!";
            string intro = locked
                ? "Bir kullanıcı <b>3 defa hatalı giriş denemesi</b> yaptığı için IP engellendi."
                : "Admin paneline hatalı bir giriş denemesi yapıldı.";
            string body = $@"
<html>
<body style='font-family:Segoe UI,Arial,sans-serif;background-color:#f7f9fc;padding:20px;'>
  <div style='max-width:650px;margin:auto;background:#fff;border-radius:8px;
              box-shadow:0 4px 12px rgba(0,0,0,0.1);overflow:hidden;'>
    <div style='background-color:{color};padding:16px 24px;color:#fff;font-size:18px;font-weight:600;'>
        {title}
    </div>
    <div style='padding:24px;color:#333;'>
      <p>{intro}</p>
      <hr style='border:none;border-top:1px solid #eee;margin:12px 0;'/>
      <table style='width:100%;font-size:15px;line-height:1.6;'>
        <tr><td style='width:180px;font-weight:bold;'>💻 Kullanıcı Adı:</td><td>{safeUser}</td></tr>
        <tr><td style='font-weight:bold;'>📍 Konum:</td><td>{safeGeo}</td></tr>
        <tr><td style='font-weight:bold;'>🌐 IP Adresi:</td><td>{safeIp}</td></tr>
        <tr><td style='font-weight:bold;'>🕓 Tarih:</td><td>{DateTime.Now:dd MMMM yyyy HH:mm:ss}</td></tr>
      </table>
      <hr style='border:none;border-top:1px solid #eee;margin:12px 0;'/>
      <p style='color:{color};font-weight:600;'>❗ Şüpheli bir hareketse IP’yi kontrol ediniz.</p>
      <p style='font-size:13px;color:#888;text-align:center;margin-top:15px;'>
        🔒 Bu uyarı <a href='{safeHost}' style='color:#4096FF;text-decoration:none;'>web siteniz</a> tarafından otomatik olarak gönderilmiştir.
      </p>
    </div>
  </div>
</body>
</html>";
            MailSender mailSender = new();
            await mailSender.SendMail(subject, body);
        }
    }
}
