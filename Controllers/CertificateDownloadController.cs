using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyWebSite.Classes;
using System.Data;
using System.Data.SqlClient;

namespace MyWebSite.Controllers
{
    [AllowAnonymous]
    [Route("Certificate")]
    public class CertificateDownloadController : Controller
    {
        private readonly BackgroundTaskQueue _background;
        public CertificateDownloadController(BackgroundTaskQueue background) => _background = background;

        [HttpGet("Download/{id:int}")]
        public async Task<IActionResult> Download(int id)
        {
            try
            {
                var result = await SQLCrud.ExecuteModelSingleAsync(
                    "dbo.CertificatesGetById",
                    new List<SqlParameter> { new("@Id", id) },
                    reader => new
                    {
                        Name = reader["CertificateName"].Str(),
                        Pdf = reader["CertificatePdf"] != DBNull.Value ? (byte[])reader["CertificatePdf"] : null,
                        Status = reader["IsActive"] != DBNull.Value && Convert.ToBoolean(reader["IsActive"])
                    },
                    CommandType.StoredProcedure
                );
                // Validate first: unknown / inactive ids are not logged (prevents log flooding).
                if (result == null || result.Pdf == null || !result.Status)
                    return NotFound("Bu sertifika aktif değil veya mevcut değil.");

                // Log in the background so the geo lookup does not delay the download.
                string? ip = HttpContext.Connection.RemoteIpAddress?.ToString();
                string userAgent = Request.Headers.UserAgent.ToString();
                if (userAgent.Length > 500) userAgent = userAgent[..500];
                _background.Enqueue("CertificateDownloadLogInsert", async ct =>
                {
                    string city = await GeoLookup.GetCityAsync(ip);
                    await SQLCrud.InsertUpdateDeleteAsync("CertificateDownloadLogInsert", new List<SqlParameter>
                    {
                        new("@CertificateId", id),
                        new("@ClientIp", (object?)ip ?? DBNull.Value),
                        new("@UserAgent", userAgent),
                        new("@City", city),
                        new("@DownloadIndex", 1)
                    });
                });

                string fileName = $"{(string.IsNullOrWhiteSpace(result.Name) ? "Sertifika" : result.Name.Replace(" ", "_"))}.pdf";
                return File(result.Pdf, "application/pdf", fileName);
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Sertifika İndirme Hatası", ex.ToString());
                return StatusCode(500, "Sertifika indirilemedi.");
            }
        }
    }
}
