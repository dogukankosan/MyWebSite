using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyWebSite.Classes;
using MyWebSite.Models;
using System.Data;
using System.Data.SqlClient;

namespace MyWebSite.Controllers
{
    [Route("AdminCv")]
    [Authorize(Roles = "Admin")]
    public class AdminCVController : Controller
    {
        private const long MaxCvBytes = 10 * 1024 * 1024; // 10 MB

        [Route("Yonetim")]
        [HttpGet]
        public async Task<IActionResult> Yonetim()
        {
            var logList = await SQLCrud.ExecuteModelListAsync<CvDownloadLog>(
                "CvDownloadLogGet",
                null,
                reader => new CvDownloadLog
                {
                    ID = Convert.ToInt32(reader["ID"]),
                    IPAdress = reader["IPAdress"].Str(),
                    UserGeo = reader["UserGeo"].Str(),
                    UserInfo = reader["UserInfo"].Str(),
                    DownloadDate = Convert.ToDateTime(reader["DownloadDate"])
                },
                CommandType.StoredProcedure
            );
            // CV is no longer copied to wwwroot; the preview is served from DB via MevcutCv.
            ViewBag.CvVar = await GetCvAsync() is { Length: > 0 };
            return View(logList);
        }

        [Route("Guncelle")]
        [HttpPost]
        [RequestSizeLimit(MaxCvBytes + 1024 * 1024)]
        public async Task<IActionResult> CvGuncelle(IFormFile? pdfFile)
        {
            if (pdfFile == null || pdfFile.Length == 0)
                return Json(new { success = false, message = "Lütfen bir dosya seçin." });
            if (pdfFile.Length > MaxCvBytes)
                return Json(new { success = false, message = "CV en fazla 10 MB olabilir." });
            if (Path.GetExtension(pdfFile.FileName).ToLowerInvariant() != ".pdf")
                return Json(new { success = false, message = "Sadece .pdf dosyalar yüklenebilir." });
            try
            {
                byte[] pdfBytes;
                using (MemoryStream ms = new())
                {
                    await pdfFile.CopyToAsync(ms);
                    pdfBytes = ms.ToArray();
                }
                if (!FileSignature.IsPdf(pdfBytes))
                    return Json(new { success = false, message = "Dosya geçerli bir PDF değil." });
                pdfBytes = MediaOptimizer.ShrinkPdf(pdfBytes);

                List<SqlParameter> parameters = new()
                {
                    new SqlParameter("@CV", SqlDbType.VarBinary) { Value = pdfBytes }
                };
                await SQLCrud.ExecuteOrThrowAsync("MyCVUpdate", parameters);
                return Json(new { success = true, message = "CV başarıyla güncellendi." });
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("CV Güncelleme Hatası", ex.ToString());
                return Json(new { success = false, message = "CV güncellenirken hata oluştu." });
            }
        }

        // inline=true is used by the admin preview (<embed>); otherwise it downloads.
        [Route("MevcutCv")]
        [HttpGet]
        public async Task<IActionResult> MevcutCv(bool inline = false)
        {
            byte[]? cv = await GetCvAsync();
            if (cv == null || cv.Length == 0)
                return NotFound("CV bulunamadı");
            Response.Headers["Cache-Control"] = "no-store";
            if (inline)
            {
                Response.Headers["Content-Disposition"] = "inline";
                return File(cv, "application/pdf");
            }
            string hostName = string.IsNullOrEmpty(SiteInfo.Host) ? "site" : SiteInfo.Host;
            string cleanName = hostName.Contains('.') ? hostName.Split('.')[0] : hostName;
            return File(cv, "application/pdf", $"{cleanName}CV.pdf");
        }

        [Route("LogSil/{id}")]
        [HttpPost]
        public async Task<IActionResult> LogSil(int id)
        {
            try
            {
                var parameters = new List<SqlParameter> { new SqlParameter("@ID", id) };
                await SQLCrud.ExecuteOrThrowAsync("CvDownloadLogDelete", parameters);
                TempData["Message"] = "Log başarıyla silindi.";
                TempData["Type"] = "success";
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("CV Log Silme Hatası", ex.ToString());
                TempData["Message"] = "Log silinemedi.";
                TempData["Type"] = "error";
            }
            return RedirectToAction("Yonetim");
        }

        private static async Task<byte[]?> GetCvAsync()
        {
            List<byte[]?> list = await SQLCrud.ExecuteModelListAsync<byte[]?>(
                "MyCVGet", null, reader => reader["CV"] as byte[], CommandType.StoredProcedure);
            return list.FirstOrDefault();
        }
    }
}
