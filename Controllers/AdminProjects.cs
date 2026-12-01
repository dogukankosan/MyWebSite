using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyWebSite.Classes;
using MyWebSite.Models;
using System.Data;
using System.Data.SqlClient;

namespace MyWebSite.Controllers
{
    [Route("AdminProje")]
    [Authorize(Roles = "Admin")]
    public class AdminProjects : Controller
    {
        private readonly HomeDataService _data;
        public AdminProjects(HomeDataService data) => _data = data;

        [HttpGet("Liste")]
        public async Task<IActionResult> List()
        {
            try
            {
                // The image blob is not loaded here: each thumbnail is fetched separately via /AdminProje/Gorsel/{id}
                // (resized + cached), instead of embedding full-size base64 images into the HTML.
                string version = SiteCache.Version.ToString();
                List<Projects> projects = await SQLCrud.ExecuteModelListAsync(
                    @"SELECT ID, ProjectName, ProjectDescription, ProjectGithubLink, ProjectLink, Status,
                             CAST(CASE WHEN ProjectImg IS NULL THEN 0 ELSE 1 END AS bit) AS HasImg
                      FROM Projects ORDER BY ID",
                    null,
                    reader => new Projects
                    {
                        ID = Convert.ToByte(reader["ID"]),
                        ProjectName = reader["ProjectName"].Str(),
                        ProjectDescription = reader["ProjectDescription"].Str(),
                        ProjectGithubLink = reader["ProjectGithubLink"].Str(),
                        ProjectLink = reader["ProjectLink"].Str(),
                        Status = reader["Status"] != DBNull.Value && Convert.ToBoolean(reader["Status"]),
                        ImageUrl = Convert.ToBoolean(reader["HasImg"]) ? $"/AdminProje/Gorsel/{reader["ID"]}?v={version}" : string.Empty
                    },
                    CommandType.Text);
                return View(projects);
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Admin Projeler Panelde Listeleme Hatası", ex.Message);
                TempData["Type"] = "error";
                TempData["Message"] = "Proje listeleme sırasında hata oluştu.";
                return View(new List<Projects>());
            }
        }

        // Resized, memory-cached project image for the admin list (incl. inactive projects).
        // URL carries ?v=<SiteCache.Version>, which changes after every admin write.
        [HttpGet("Gorsel/{id:int}")]
        public async Task<IActionResult> Image(int id)
        {
            HomeDataService.ImageResult? image = await _data.GetImageAsync("project-admin", id);
            if (image == null) return NotFound();
            Response.Headers["Cache-Control"] = "private, max-age=2592000, immutable";
            return File(image.Data, image.ContentType);
        }

        [HttpGet("Guncelle/{id:int}")]
        public async Task<IActionResult> Update(int id)
        {
            try
            {
                List<SqlParameter> parameters = new List<SqlParameter> { new SqlParameter("@ID", id) };
                List<Projects> project = await SQLCrud.ExecuteModelListAsync("ProjectsGetByID", parameters, reader =>
                {
                    string base64Image = string.Empty;
                    if (!Convert.IsDBNull(reader["ProjectImg"]))
                    {
                        byte[] imageBytes = (byte[])reader["ProjectImg"];
                        base64Image = Convert.ToBase64String(imageBytes);
                    }
                    return new Projects
                    {
                        ID = Convert.ToByte(reader["ID"]),
                        ProjectName = reader["ProjectName"].Str(),
                        ProjectDescription = reader["ProjectDescription"].Str(),
                        ProjectGithubLink = reader["ProjectGithubLink"].Str(),
                        ProjectLink = reader["ProjectLink"].Str(),
                        Base64Pictures = base64Image,
                        Status = reader["Status"] != DBNull.Value && Convert.ToBoolean(reader["Status"])
                    };
                });
                Projects? result = project.FirstOrDefault();
                if (result == null)
                {
                    // Unknown ID: don't render an empty form that could be saved as ID 0.
                    TempData["Type"] = "error";
                    TempData["Message"] = "Proje bulunamadı.";
                    return Redirect("/AdminProje/Liste");
                }
                if (result.Base64Pictures != null)
                    ViewData["picture"] = "data:image/jpeg;base64," + result.Base64Pictures;
                return View(result);
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Admin Projeler Panelde Güncelleme Listeleme Hatası", ex.Message);
                TempData["Type"] = "error";
                TempData["Message"] = "Güncelleme sayfası yüklenemedi.";
                return View(new Projects());
            }
        }

        [HttpPost("Guncelle/{id:int}")]
        public async Task<IActionResult> Update(int id, Projects projects)
        {
            projects.ID = (byte)id;
            if (!ModelState.IsValid)
            {
                var errors = ModelState
                    .Where(x => x.Value!.Errors.Any())
                    .ToDictionary(k => k.Key, v => string.Join(", ", v.Value!.Errors.Select(e => e.ErrorMessage)));

                return Json(new { success = false, errors });
            }
            byte[]? imageBytes = null;
            if (projects.ProjectImg != null && projects.ProjectImg.Length > 0)
            {
                await using MemoryStream ms = new MemoryStream();
                await projects.ProjectImg.CopyToAsync(ms);
                imageBytes = MediaOptimizer.ShrinkImage(ms.ToArray(), MediaOptimizer.ProjectImageMaxWidth).Data;
            }
            else if (!string.IsNullOrEmpty(projects.Base64Pictures))
            {
                try
                {
                    imageBytes = MediaOptimizer.ShrinkImage(Convert.FromBase64String(projects.Base64Pictures), MediaOptimizer.ProjectImageMaxWidth).Data;
                }
                catch
                {
                    return Json(new { success = false, errors = new { ProjectImg = "Görsel çözümlemede hata oluştu." } });
                }
            }
            else
            {
                return Json(new { success = false, errors = new { ProjectImg = "En az bir görsel yüklenmelidir." } });
            }
            List<SqlParameter> parameters = new List<SqlParameter>
            {
                new SqlParameter("@ID", projects.ID),
                new SqlParameter("@ProjectName", projects.ProjectName),
                new SqlParameter("@ProjectDescription", projects.ProjectDescription),
                new SqlParameter("@ProjectImg", SqlDbType.VarBinary) { Value = (object?)imageBytes ?? DBNull.Value },
                new SqlParameter("@ProjectGithubLink", projects.ProjectGithubLink),
                new SqlParameter("@ProjectLink", projects.ProjectLink),
                new SqlParameter("@Status", projects.Status)
            };
            try
            {
                await SQLCrud.ExecuteOrThrowAsync("ProjectsUpdate", parameters);
                TempData["Type"] = "success";
                TempData["Message"] = "Proje başarıyla güncellendi.";
                return Json(new { success = true, redirectUrl = Url.Action("Liste", "AdminProje") });
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Admin Projeler Güncelleme Hatası", ex.Message);
                return Json(new { success = false });
            }
        }

        [HttpGet("Ekle")]
        public IActionResult Add() => View();

        [HttpPost("Ekle")]
        public async Task<IActionResult> Add(Projects projects)
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState
                    .Where(x => x.Value!.Errors.Any())
                    .ToDictionary(k => k.Key, v => string.Join(", ", v.Value!.Errors.Select(e => e.ErrorMessage)));

                return Json(new { success = false, errors });
            }

            byte[]? imageBytes = null;
            if (projects.ProjectImg != null && projects.ProjectImg.Length > 0)
            {
                await using MemoryStream ms = new MemoryStream();
                await projects.ProjectImg.CopyToAsync(ms);
                imageBytes = MediaOptimizer.ShrinkImage(ms.ToArray(), MediaOptimizer.ProjectImageMaxWidth).Data;
            }

            var parameters = new List<SqlParameter>
    {
        new SqlParameter("@ProjectName", projects.ProjectName),
        new SqlParameter("@ProjectDescription", projects.ProjectDescription),
        new SqlParameter("@ProjectImg", SqlDbType.VarBinary) { Value = (object?)imageBytes ?? DBNull.Value },
        new SqlParameter("@ProjectGithubLink", projects.ProjectGithubLink),
        new SqlParameter("@ProjectLink", projects.ProjectLink),
        new SqlParameter("@Status", projects.Status)
    };

            try
            {
                await SQLCrud.ExecuteOrThrowAsync("ProjectsInsert", parameters);
                return Json(new { success = true, redirectUrl = Url.Action("Liste", "AdminProje") });
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Admin Projeler Ekleme Hatası", ex.Message);
                return Json(new { success = false, errors = new { General = "Sunucuda hata: " + ex.Message } });
            }
        }

        [HttpPost("Sil/{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            List<SqlParameter> parameters = new List<SqlParameter> { new SqlParameter("@ID", id) };

            try
            {
                await SQLCrud.ExecuteOrThrowAsync("ProjectsDelete", parameters);
                TempData["Type"] = "success";
                TempData["Message"] = "Proje başarıyla silindi.";
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Admin Projeler Silme Hatası", ex.Message);
                TempData["Type"] = "error";
                TempData["Message"] = "Proje silinirken hata oluştu.";
            }
            return RedirectToAction("Liste", "AdminProje");
        }
        [HttpPost("DurumGuncelle")]
        public async Task<IActionResult> UpdateStatus([FromBody] System.Text.Json.JsonElement data)
        {
            try
            {
                int id = data.GetProperty("id").GetInt32();
                bool status = data.GetProperty("status").GetBoolean();
                List<SqlParameter> parameters = new List<SqlParameter>
                {
                    new SqlParameter("@ID", id),
                    new SqlParameter("@Status", status)
                };
                await SQLCrud.ExecuteOrThrowAsync("ProjectsStatusUpdate", parameters);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Admin Proje Durum Güncelleme Hatası", ex.Message);
                return Json(new { success = false });
            }
        }
    }
}