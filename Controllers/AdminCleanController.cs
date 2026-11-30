using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyWebSite.Classes;
namespace MyWebSite.Controllers
{
    [Route("AdminTemizlik")]
    [Authorize(Roles = "Admin")]
    public class AdminCleanController : Controller
    {
        [Route("Temizlik")]
        [HttpGet]
        public IActionResult Clean()
        {
            return View();
        }
        // "Tümünü Temizle" buttons on admin list pages. Whitelist: target -> display name.
        private static readonly Dictionary<string, string> ClearTargets = new(StringComparer.Ordinal)
        {
            ["Contact"] = "İletişim mesajları",
            ["WebLog"] = "Siteye giren kişiler",
            ["AdminLogs"] = "Admin hatalı işlemler",
            ["AdminLoginError"] = "Admin hatalı girişler",
            ["CvDownloadLog"] = "CV indirme logları",
            ["FileDownloadLog"] = "Dosya indirme logları",
            ["CertificateDownloadLog"] = "Sertifika indirme logları"
        };

        [HttpPost("TumunuSil")]
        public async Task<IActionResult> ClearAll(string target, string? returnUrl)
        {
            string back = !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : "/AdminHome/Index";
            if (!ClearTargets.TryGetValue(target ?? string.Empty, out string? name))
            {
                TempData["Type"] = "error";
                TempData["Message"] = "Geçersiz temizleme hedefi.";
                return LocalRedirect(back);
            }
            try
            {
                int deleted = await SQLCrud.ExecuteScalarAsync<int>("AdminClearLog",
                    new List<System.Data.SqlClient.SqlParameter> { new("@Target", target) }, -1, System.Data.CommandType.StoredProcedure);
                if (deleted >= 0)
                {
                    await Logging.LogAdd("Toplu Silme", $"{name}: {deleted} kayıt silindi.");
                    TempData["Type"] = "success";
                    TempData["Message"] = $"{name} temizlendi ({deleted} kayıt silindi).";
                }
                else
                {
                    TempData["Type"] = "error";
                    TempData["Message"] = "Temizleme sırasında bir hata oluştu.";
                }
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Toplu Silme Hatası", ex.Message);
                TempData["Type"] = "error";
                TempData["Message"] = "Temizleme sırasında bir hata oluştu.";
            }
            return LocalRedirect(back);
        }

        // One-off / repeatable: re-compress stored images and PDFs. Only rows that actually got smaller are written.
        [HttpPost("MedyaKucult")]
        public async Task<IActionResult> ShrinkMedia()
        {
            // (AdminMediaUpdate target, SELECT key + blob, shrink function)
            (string Target, string Sql, Func<byte[], byte[]> Shrink)[] jobs =
            {
                ("About.Picture1", "SELECT ID, Picture1 FROM dbo.About WHERE Picture1 IS NOT NULL", b => MediaOptimizer.ShrinkImage(b, MediaOptimizer.AboutImageMaxWidth).Data),
                ("About.Picture2", "SELECT ID, Picture2 FROM dbo.About WHERE Picture2 IS NOT NULL", b => MediaOptimizer.ShrinkImage(b, MediaOptimizer.AboutImageMaxWidth).Data),
                ("Projects.ProjectImg", "SELECT ID, ProjectImg FROM dbo.Projects WHERE ProjectImg IS NOT NULL", b => MediaOptimizer.ShrinkImage(b, MediaOptimizer.ProjectImageMaxWidth).Data),
                ("Certificates.Thumb", "SELECT Id, CertificateThumbnail FROM dbo.Certificates WHERE CertificateThumbnail IS NOT NULL", b => MediaOptimizer.ShrinkImage(b, MediaOptimizer.CertificateThumbMaxWidth).Data),
                ("Certificates.Pdf", "SELECT Id, CertificatePdf FROM dbo.Certificates WHERE CertificatePdf IS NOT NULL", MediaOptimizer.ShrinkPdf),
                ("MyCV.CV", "SELECT ID, CV FROM dbo.MyCV WHERE CV IS NOT NULL", MediaOptimizer.ShrinkPdf)
            };
            long before = 0, after = 0; int changed = 0;
            try
            {
                foreach (var job in jobs)
                {
                    // Ids first, then one blob at a time: never holds all blobs in memory.
                    string keyColumn = job.Sql.Split(' ', ',')[1]; // "ID" or "Id"
                    string idSql = System.Text.RegularExpressions.Regex.Replace(job.Sql, @"^SELECT (\w+), \w+", "SELECT $1");
                    List<int> ids = await SQLCrud.ExecuteModelListAsync(idSql, null, r => Convert.ToInt32(r[0]), System.Data.CommandType.Text);
                    foreach (int id in ids)
                    {
                        string oneSql = $"{job.Sql} AND {keyColumn} = @Id";
                        List<byte[]?> rows = await SQLCrud.ExecuteModelListAsync<byte[]?>(oneSql,
                            new List<System.Data.SqlClient.SqlParameter> { new("@Id", id) }, r => r[1] as byte[], System.Data.CommandType.Text);
                        byte[]? original = rows.FirstOrDefault();
                        if (original == null || original.Length == 0) continue;
                        byte[] shrunk = await Task.Run(() => job.Shrink(original));
                        before += original.Length;
                        if (shrunk.Length > 0 && shrunk.Length < original.Length)
                        {
                            await SQLCrud.ExecuteOrThrowAsync("AdminMediaUpdate", new List<System.Data.SqlClient.SqlParameter>
                            {
                                new("@Target", job.Target), new("@Id", id),
                                new("@Data", System.Data.SqlDbType.VarBinary, -1) { Value = shrunk }
                            });
                            after += shrunk.Length; changed++;
                        }
                        else after += original.Length;
                    }
                }
                SiteCache.Invalidate();
                string msg = $"{changed} dosya küçültüldü: {before / 1024:N0} KB → {after / 1024:N0} KB ({(before == 0 ? 0 : 100 - after * 100 / before)}% tasarruf).";
                await Logging.LogAdd("Medya Küçültme", msg);
                TempData["Type"] = "success";
                TempData["Message"] = msg;
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Medya Küçültme Hatası", ex.ToString());
                TempData["Type"] = "error";
                TempData["Message"] = $"Küçültme yarıda kaldı ({changed} dosya küçültülmüştü). Hata loglara yazıldı.";
            }
            TempData["FromCleanup"] = "Media";
            return Redirect("/AdminTemizlik/Temizlik");
        }

        [Route("TemizlikYap")]
        [HttpPost]
        public async Task<IActionResult> CleanUp()
        {
            try
            {
                // AdminCleanupLogs (DELETE, one transaction) instead of inline TRUNCATE: needs only EXECUTE permission.
                bool tablolarSilindi = await SQLCrud.InsertUpdateDeleteAsync("AdminCleanupLogs");
                if ( tablolarSilindi)
                {
                    TempData["FromCleanup"] = "True";
                    TempData["Type"] = "success";
                    TempData["Message"] = "Veritabanı temizleme işlemi başarıyla tamamlandı.";
                }
                else
                {
                    TempData["FromCleanup"] = "True";
                    TempData["Type"] = "error";
                    TempData["Message"] = "Temizlik sırasında bir hata oluştu. Lütfen tekrar deneyin.";
                }
            }
            catch (Exception ex)
            {
                TempData["FromCleanup"] = "True";
                TempData["Type"] = "error";
                TempData["Message"] = "Hata oluştu: " + ex.Message;
            }
            return RedirectToAction("Temizlik","AdminTemizlik");
        }
    }
}