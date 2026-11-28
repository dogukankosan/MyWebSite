using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyWebSite.Classes;
using MyWebSite.Models;
using System.Data.SqlClient;

namespace MyWebSite.Controllers
{
    [Route("AdminMail")]
    [Authorize(Roles = "Admin")]
    public class AdminMailController : Controller
    {
        [HttpGet]
        [Route("Liste")]
        public async Task<IActionResult> List()
        {
            try
            {
                List<AdminMail> mailList = await SQLCrud.ExecuteModelListAsync<AdminMail>(
                    "AdminMailGet",
                    null,
                    reader => new AdminMail
                    {
                        ID = Convert.ToByte(reader["ID"]),
                        MailAdress = reader["MailAdress"].Str(),
                        MailPassword = string.Empty, // never send the stored password to the view
                        ServerName = reader["ServerName"].Str(),
                        MailPort = Convert.ToInt32(reader["MailPort"]),
                        IsSSL = Convert.ToBoolean(reader["IsSSL"])
                    },
                    System.Data.CommandType.StoredProcedure
                );
                AdminMail model = mailList.FirstOrDefault() ?? new AdminMail();
                return View(model);
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Admin Mail Panelde Listeleme Hatası", ex.Message);
                TempData["Type"] = "error";
                TempData["Message"] = "Admin Mail Hatalı Listeleme İşlemi";
                return View(new AdminMail());
            }
        }
        [HttpGet]
        [Route("Guncelle/{id:int}")]
        public async Task<IActionResult> Update(int id)
        {
            return await List();
        }
        [HttpPost]
        [Route("Guncelle")]
        public async Task<IActionResult> Update(AdminMail adminMail)
        {
            if (!ModelState.IsValid)
            {
                Dictionary<string, string> errors = ModelState
                    .Where(e => e.Value!.Errors.Any())
                    .ToDictionary(k => k.Key, v => string.Join(", ", v.Value!.Errors.Select(e => e.ErrorMessage)));

                return Json(new { success = false, errors });
            }
            try
            {
                // Existing (encrypted) password is read from DB, never round-tripped through the form.
                bool keepExisting = string.IsNullOrWhiteSpace(adminMail.MailPassword);
                string finalPassword = keepExisting
                    ? await SQLCrud.ExecuteScalarAsync("SELECT TOP 1 MailPassword FROM AdminMail", null, string.Empty, System.Data.CommandType.Text)
                    : await HashingControl.Encrypt(adminMail.MailPassword) ?? string.Empty;
                if (string.IsNullOrEmpty(finalPassword))
                    throw new InvalidOperationException("Mail şifresi okunamadı veya şifrelenemedi.");
                // Upgrade a stored value from the old fixed-key format to the new configured-key format.
                if (keepExisting && HashingControl.IsLegacyCipher(finalPassword) && HashingControl.HasKey)
                {
                    string? plain = await HashingControl.Decrypt(finalPassword);
                    string? upgraded = plain == null ? null : await HashingControl.Encrypt(plain);
                    if (upgraded != null) finalPassword = upgraded;
                }
                MailSender testSender = new MailSender
                {
                    CustomSettings = new AdminMail
                    {
                        MailAdress = adminMail.MailAdress,
                        MailPassword = keepExisting
              ? await HashingControl.Decrypt(finalPassword) ?? string.Empty
              : adminMail.MailPassword,
                        ServerName = adminMail.ServerName,
                        MailPort = adminMail.MailPort,
                        IsSSL = adminMail.IsSSL
                    }
                };
                string htmlBody = @"
        <div style='font-family:Segoe UI,Arial,sans-serif; background-color:#f4f7fb; padding:30px;'>
            <div style='max-width:600px; margin:auto; background-color:#ffffff; border-radius:10px; 
                        box-shadow:0 2px 8px rgba(0,0,0,0.1); overflow:hidden;'>
                <div style='background:linear-gradient(90deg,#007bff,#00bfff); color:#fff; 
                            text-align:center; padding:15px 0; font-size:20px; font-weight:bold;'>
                    ✉️ Test Maili - SMTP Ayarları Doğrulama
                </div>
                <div style='padding:25px; color:#333;'>
                    <p>Merhaba,</p>
                    <p>Bu mail, SMTP ayarlarınızın doğruluğunu test etmek amacıyla gönderilmiştir.</p>
                    <p>Her şey başarıyla çalışıyor 🎉</p>
                    <hr style='border:none; border-top:1px solid #eee; margin:20px 0;' />
                    <p style='font-size:13px; color:#777;'>📅 Gönderim Zamanı: " + DateTime.Now.ToString("dd MMMM yyyy HH:mm", new System.Globalization.CultureInfo("tr-TR")) + @"</p>
                </div>
            </div>
        </div>";
                bool testResult = await testSender.SendMail(
                    subject: "✅ SMTP Test Maili - Ayarlar Başarılı",
                    body: htmlBody
                );
                if (!testResult)
                {
                    return Json(new
                    {
                        success = false,
                        errors = new
                        {
                            General = "❌ Test maili gönderilemedi. Lütfen SMTP ayarlarını kontrol edin."
                        }
                    });
                }
                List<SqlParameter> parameters = new()
        {
            new SqlParameter("@MailAdress", adminMail.MailAdress),
            new SqlParameter("@MailPassword", finalPassword),
            new SqlParameter("@ServerName", adminMail.ServerName),
            new SqlParameter("@MailPort", adminMail.MailPort),
            new SqlParameter("@IsSSL", adminMail.IsSSL)
        };
                await SQLCrud.ExecuteOrThrowAsync("AdminMailUpdate", parameters, System.Data.CommandType.StoredProcedure);
                TempData["Type"] = "success";
                TempData["Message"] = "Mail ayarları başarıyla güncellendi ve test maili gönderildi.";
                return Json(new { success = true, redirectUrl = Url.Action("Liste", "AdminMail") });
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Admin Mail Güncelleme Hatası", ex.Message);
                TempData["Type"] = "error";
                TempData["Message"] = "Mail ayarları güncellenemedi.";
                return Json(new
                {
                    success = false,
                    errors = new { General = "⚠️ Mail güncelleme işlemi sırasında hata oluştu. Detaylar loga kaydedildi." }
                });
            }
        }
        [HttpPost]
        [Route("TestMail")]
        public async Task<IActionResult> TestMail()
        {
            try
            {
                MailSender sender = new();
                string htmlBody = @"
        <div style='font-family:Segoe UI,Arial,sans-serif; background-color:#f4f7fb; padding:30px;'>
            <div style='max-width:600px; margin:auto; background-color:#ffffff; border-radius:10px; 
                        box-shadow:0 2px 8px rgba(0,0,0,0.1); overflow:hidden;'>
                <div style='background:linear-gradient(90deg,#007bff,#00bfff); color:#fff; 
                            text-align:center; padding:15px 0; font-size:20px; font-weight:bold;'>
                    🚀 Web Sitesi Test Maili
                </div>
                <div style='padding:25px; color:#333;'>
                    <p>Merhaba,</p>
                    <p>Bu mail <strong>web sitenizin mail gönderim sisteminin testi</strong> amacıyla gönderilmiştir.</p>
                    <p style='margin:15px 0;'>Her şey düzgün çalışıyor 🎉</p>
                    <hr style='border:none; border-top:1px solid #eee; margin:20px 0;' />
                    <p style='font-size:13px; color:#777;'>📅 Gönderim Zamanı: " + DateTime.Now.ToString("dd MMMM yyyy HH:mm", new System.Globalization.CultureInfo("tr-TR")) + @"</p>
                </div>
                <div style='background-color:#f8f9fa; text-align:center; padding:10px; font-size:12px; color:#666;'>
                    © " + DateTime.Now.Year + @" Web Siteniz | Bu mail otomatik olarak gönderilmiştir.
                </div>
            </div>
        </div>";
                bool status = await sender.SendMail(
                    subject: "✅ Test Maili - Web Sitesi Başarılı",
                    body: htmlBody
                );
                if (status)
                {
                    TempData["Type"] = "success";
                    TempData["Message"] = "Test maili gönderme işlemi başarılı.";
                }
                else
                    throw new Exception("Mail gönderimi başarısız döndü.");
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Admin Mail Panelde Test Mail Hatası", ex.Message);
                TempData["Type"] = "error";
                TempData["Message"] = "Test maili gönderilemedi.";
            }
            return RedirectToAction("Liste", "AdminMail");
        }
    }
}