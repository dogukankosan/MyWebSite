using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyWebSite.Classes;
using MyWebSite.Models;
using System.Data.SqlClient;

namespace MyWebSite.Controllers
{
    [Route("AdminWebLog")]
    [Authorize(Roles = "Admin")]
    public class AdminLog : Controller
    {
        // The page renders only the table shell; rows come from /AdminWebLog/Veri as JSON and DataTables
        // creates DOM rows only for the visible page (deferRender). Export/search still cover all rows.
        [HttpGet("Liste")]
        public IActionResult List() => View();

        [HttpGet("Veri")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Data()
        {
            try
            {
                List<AdminLogs> logList = await SQLCrud.ExecuteModelListAsync<AdminLogs>(
                    "WebLogGet",
                    null,
                    reader => new AdminLogs
                    {
                        ID = Convert.ToInt32(reader["ID"]), // was Int16: overflowed after 32,767 visits
                        IPAdress = reader["IPAdress"].Str(),
                        UserGeo = reader["UserGeo"].Str(),
                        UserInfo = reader["UserInfo"].Str(),
                        CreateDate = Convert.ToDateTime(reader["CreateDate"])
                    },
                    System.Data.CommandType.StoredProcedure
                );
                // Compact array rows: [id, ip, geo, userAgent, displayDate, sortKey].
                var rows = logList.Select(l => new object[]
                {
                    l.ID, l.IPAdress, l.UserGeo, l.UserInfo,
                    l.CreateDate.ToString("dd MMMM yyyy HH:mm:ss"), l.CreateDate.ToString("yyyyMMddHHmmss")
                });
                return Json(new { data = rows });
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Admin Siteye Giren Kullanıcı Panelde Listeleme Hatası", ex.Message);
                return StatusCode(StatusCodes.Status500InternalServerError, new { data = Array.Empty<object>() });
            }
        }
        [HttpPost("Sil/{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                List<SqlParameter> parameters = new List<SqlParameter>
                {
                    new SqlParameter("@ID", id)
                };
                await SQLCrud.ExecuteOrThrowAsync("WebLogDelete", parameters);
                TempData["Type"] = "success";
                TempData["Message"] = "Kayıt silme işlemi başarılı.";
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Admin Siteye Giren Kullanıcı Panelde Silme Hatası", ex.Message);
                TempData["Type"] = "error";
                TempData["Message"] = "Silme işlemi sırasında bir hata oluştu.";
            }
            return RedirectToAction("Liste", "AdminWebLog");
        }
    }
}