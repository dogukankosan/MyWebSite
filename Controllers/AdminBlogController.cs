using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyWebSite.Business;
using MyWebSite.Classes;
using MyWebSite.Models;
using System.Data;
using System.Data.SqlClient;
using System.Text.Json;

namespace MyWebSite.Controllers
{
    [Route("AdminBlog")]
    [Authorize(Roles = "Admin")]
    public class AdminBlogController : Controller
    {
        private readonly HomeDataService _images;
        public AdminBlogController(HomeDataService images) => _images = images;

        // ---------- Posts ----------

        [HttpGet("Liste")]
        public async Task<IActionResult> List()
        {
            try
            {
                List<BlogPostListItem> posts = await SQLCrud.ExecuteModelListAsync(
                    $@"SELECT {BlogDataService.ListColumns},
                             (SELECT COUNT(*) FROM dbo.BlogComment c WHERE c.PostId = p.Id) AS CommentCount,
                             (SELECT COUNT(*) FROM dbo.BlogComment c WHERE c.PostId = p.Id AND c.IsApproved = 0) AS PendingCommentCount,
                             (SELECT STRING_AGG(t.Name, N', ') FROM dbo.BlogPostTag pt JOIN dbo.BlogTag t ON t.Id = pt.TagId WHERE pt.PostId = p.Id) AS TagNames
                      FROM dbo.BlogPost p LEFT JOIN dbo.BlogCategory c ON c.Id = p.CategoryId
                      ORDER BY COALESCE(p.PublishedUtc, p.CreatedUtc) DESC, p.Id DESC",
                    null,
                    r =>
                    {
                        BlogPostListItem p = BlogDataService.MapListItem(r);
                        p.CommentCount = Convert.ToInt32(r["CommentCount"]);
                        p.PendingCommentCount = Convert.ToInt32(r["PendingCommentCount"]);
                        p.Tags = r["TagNames"].Str().Split(", ", StringSplitOptions.RemoveEmptyEntries)
                            .Select(n => new BlogTagItem { Name = n }).ToList();
                        return p;
                    },
                    CommandType.Text);
                return View(posts);
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Admin Blog Listeleme Hatası", ex.Message);
                TempData["Type"] = "error";
                TempData["Message"] = "Blog yazıları listelenemedi.";
                return View(new List<BlogPostListItem>());
            }
        }

        [HttpGet("Ekle")]
        public async Task<IActionResult> Add()
        {
            BlogPostEditViewModel vm = new() { AllTags = await AllTagNamesAsync(), Categories = await AllCategoriesAsync() };
            return View("Edit", vm);
        }

        [HttpGet("Duzenle/{id:int}")]
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                List<BlogPostEditViewModel> rows = await SQLCrud.ExecuteModelListAsync(
                    @"SELECT p.Id, p.Title, p.Slug, p.Summary, p.ContentMarkdown, p.CoverMediaId, p.CategoryId, p.IsActive,
                             p.ViewCount, p.LikeCount, p.PublishedUtc,
                             (SELECT STRING_AGG(t.Name, N', ') FROM dbo.BlogPostTag pt JOIN dbo.BlogTag t ON t.Id = pt.TagId WHERE pt.PostId = p.Id) AS TagNames
                      FROM dbo.BlogPost p WHERE p.Id = @Id",
                    new List<SqlParameter> { new("@Id", id) },
                    r => new BlogPostEditViewModel
                    {
                        Form = new BlogPostForm
                        {
                            Id = Convert.ToInt32(r["Id"]),
                            Title = r["Title"].Str(),
                            Slug = r["Slug"].Str(),
                            Summary = r["Summary"].Str(),
                            ContentMarkdown = r["ContentMarkdown"].Str(),
                            CoverMediaId = r["CoverMediaId"] == DBNull.Value ? null : Convert.ToInt32(r["CoverMediaId"]),
                            CategoryId = r["CategoryId"] == DBNull.Value ? null : Convert.ToInt32(r["CategoryId"]),
                            IsActive = Convert.ToBoolean(r["IsActive"]),
                            Tags = r["TagNames"].Str()
                        },
                        ViewCount = Convert.ToInt32(r["ViewCount"]),
                        LikeCount = Convert.ToInt32(r["LikeCount"]),
                        PublishedUtc = r["PublishedUtc"] == DBNull.Value ? null : Convert.ToDateTime(r["PublishedUtc"])
                    },
                    CommandType.Text);
                BlogPostEditViewModel? vm = rows.FirstOrDefault();
                if (vm == null)
                {
                    TempData["Type"] = "error";
                    TempData["Message"] = "Blog yazısı bulunamadı.";
                    return Redirect("/AdminBlog/Liste");
                }
                vm.Media = await SQLCrud.ExecuteModelListAsync(
                    @"SELECT Id, PostId, Kind, FileName, SizeBytes, DownloadCount, CreatedUtc
                      FROM dbo.BlogMedia WHERE PostId = @Id ORDER BY Kind, Id",
                    new List<SqlParameter> { new("@Id", id) }, BlogDataService.MapMedia, CommandType.Text);
                vm.AllTags = await AllTagNamesAsync();
                vm.Categories = await AllCategoriesAsync();
                return View("Edit", vm);
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Admin Blog Düzenleme Sayfası Hatası", ex.Message);
                TempData["Type"] = "error";
                TempData["Message"] = "Düzenleme sayfası yüklenemedi.";
                return Redirect("/AdminBlog/Liste");
            }
        }

        private static Task<List<BlogCategoryItem>> AllCategoriesAsync()
            => SQLCrud.ExecuteModelListAsync(
                @"SELECT c.Id, c.Name, c.Slug, c.Description, c.SortOrder, c.IsActive,
                         (SELECT COUNT(*) FROM dbo.BlogPost p WHERE p.CategoryId = c.Id) AS PostCount
                  FROM dbo.BlogCategory c ORDER BY c.SortOrder, c.Name",
                null,
                r =>
                {
                    BlogCategoryItem c = BlogDataService.MapCategory(r);
                    c.PostCount = Convert.ToInt32(r["PostCount"]);
                    return c;
                },
                CommandType.Text);

        private static async Task<List<string>> AllTagNamesAsync()
            => await SQLCrud.ExecuteModelListAsync("SELECT Name FROM dbo.BlogTag ORDER BY Name", null, r => r["Name"].Str(), CommandType.Text);

        // Add and update. Markdown is rendered + sanitized here once; page views use the stored HTML.
        [HttpPost("Kaydet")]
        public async Task<IActionResult> Save(BlogPostForm form, [FromForm] string? attachmentIds)
        {
            if (!ModelState.IsValid)
            {
                Dictionary<string, string> errors = ModelState.Where(x => x.Value!.Errors.Any())
                    .ToDictionary(k => k.Key, v => string.Join(", ", v.Value!.Errors.Select(e => e.ErrorMessage)));
                return Json(new { success = false, errors });
            }
            try
            {
                string slug = BlogMarkdown.Slugify(string.IsNullOrWhiteSpace(form.Slug) ? form.Title : form.Slug, BlogRules.SlugMax);
                if (slug.Length == 0)
                    return Json(new { success = false, errors = new { Slug = "Başlıktan geçerli bir adres (slug) üretilemedi; adresi elle yazın." } });

                BlogMarkdown.Result md = BlogMarkdown.Render(form.ContentMarkdown);
                List<(string Name, string Slug)> tags = BlogMarkdown.ParseTags(form.Tags);
                HashSet<int> mediaIds = BlogMarkdown.ReferencedMediaIds(form.ContentMarkdown).ToHashSet();
                if (form.CoverMediaId is int cover) mediaIds.Add(cover);
                foreach (string s in (attachmentIds ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    if (int.TryParse(s, out int mid) && mid > 0) mediaIds.Add(mid);

                List<SqlParameter> parameters = new()
                {
                    new("@Id", form.Id),
                    new("@Title", SqlDbType.NVarChar, BlogRules.TitleMax) { Value = form.Title.Trim() },
                    new("@Slug", SqlDbType.VarChar, BlogRules.SlugMax) { Value = slug },
                    new("@Summary", SqlDbType.NVarChar, BlogRules.SummaryMax) { Value = form.Summary.Trim() },
                    new("@ContentMarkdown", SqlDbType.NVarChar, -1) { Value = form.ContentMarkdown },
                    new("@ContentHtml", SqlDbType.NVarChar, -1) { Value = md.Html },
                    new("@CoverMediaId", (object?)form.CoverMediaId ?? DBNull.Value),
                    new("@ReadingMinutes", md.ReadingMinutes),
                    new("@IsActive", form.IsActive),
                    new("@TagsJson", SqlDbType.NVarChar, -1) { Value = JsonSerializer.Serialize(tags.Select(t => new { n = t.Name, s = t.Slug })) },
                    new("@MediaIdsJson", SqlDbType.NVarChar, -1) { Value = JsonSerializer.Serialize(mediaIds) },
                    new("@CategoryId", form.CategoryId is int cat && cat > 0 ? (object)cat : DBNull.Value)
                };
                int result = await SQLCrud.ExecuteScalarAsync("BlogPostSave", parameters, 0);
                if (result == -2)
                    return Json(new { success = false, errors = new { Slug = $"'{slug}' adresi başka bir yazıda kullanılıyor." } });
                if (result == -3)
                    return Json(new { success = false, errors = new { CategoryId = BlogRules.CategoryNotFound } });
                if (result == -1)
                    return Json(new { success = false, message = "Yazı bulunamadı (silinmiş olabilir)." });
                if (result <= 0)
                    return Json(new { success = false, message = "Yazı kaydedilemedi. Hata kayıtlarına bakın." });

                // New post: the editor reloads on its edit URL and shows this message. Updates stay on the page (toast only).
                if (form.Id == 0)
                {
                    TempData["Type"] = "success";
                    TempData["Message"] = "Blog yazısı eklendi.";
                }
                return Json(new { success = true, id = result, slug, readingMinutes = md.ReadingMinutes, redirectUrl = $"/AdminBlog/Duzenle/{result}" });
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Admin Blog Kaydetme Hatası", ex.ToString());
                return Json(new { success = false, message = "Beklenmedik bir hata oluştu." });
            }
        }

        [HttpPost("Sil/{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                await SQLCrud.ExecuteOrThrowAsync("BlogPostDelete", new List<SqlParameter> { new("@Id", id) });
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Admin Blog Silme Hatası", ex.Message);
                return Json(new { success = false });
            }
        }

        [HttpPost("DurumGuncelle")]
        public async Task<IActionResult> UpdateStatus([FromBody] JsonElement data)
        {
            try
            {
                await SQLCrud.ExecuteOrThrowAsync("BlogPostStatusUpdate", new List<SqlParameter>
                {
                    new("@Id", data.GetProperty("id").GetInt32()),
                    new("@IsActive", data.GetProperty("status").GetBoolean())
                });
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Admin Blog Durum Güncelleme Hatası", ex.Message);
                return Json(new { success = false });
            }
        }

        // Live preview in the editor: same renderer + sanitizer as the published page.
        [HttpPost("Onizleme")]
        [SkipSiteCacheInvalidation]
        [RequestSizeLimit(4 * 1024 * 1024)]
        public IActionResult Preview([FromForm] string? markdown)
        {
            BlogMarkdown.Result md = BlogMarkdown.Render(markdown);
            return Json(new { html = md.Html, words = md.WordCount, minutes = md.ReadingMinutes });
        }

        [HttpGet("Slug")]
        public IActionResult Slug(string? text) => Json(new { slug = BlogMarkdown.Slugify(text) });

        // ---------- Categories ----------

        [HttpGet("Kategoriler")]
        public async Task<IActionResult> Categories()
        {
            try
            {
                return View(await AllCategoriesAsync());
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Admin Blog Kategori Listeleme Hatası", ex.Message);
                TempData["Type"] = "error";
                TempData["Message"] = "Kategoriler listelenemedi.";
                return View(new List<BlogCategoryItem>());
            }
        }

        [HttpPost("KategoriKaydet")]
        public async Task<IActionResult> SaveCategory(BlogCategoryForm form)
        {
            if (!ModelState.IsValid)
            {
                Dictionary<string, string> errors = ModelState.Where(x => x.Value!.Errors.Any())
                    .ToDictionary(k => k.Key, v => string.Join(", ", v.Value!.Errors.Select(e => e.ErrorMessage)));
                return Json(new { success = false, errors });
            }
            try
            {
                string slug = BlogMarkdown.Slugify(string.IsNullOrWhiteSpace(form.Slug) ? form.Name : form.Slug, BlogRules.CategorySlugMax);
                if (slug.Length == 0)
                    return Json(new { success = false, errors = new { Slug = "İsimden geçerli bir adres üretilemedi; adresi elle yazın." } });
                int result = await SQLCrud.ExecuteScalarAsync("BlogCategorySave", new List<SqlParameter>
                {
                    new("@Id", form.Id),
                    new("@Name", SqlDbType.NVarChar, BlogRules.CategoryNameMax) { Value = form.Name.Trim() },
                    new("@Slug", SqlDbType.VarChar, BlogRules.CategorySlugMax) { Value = slug },
                    new("@Description", SqlDbType.NVarChar, BlogRules.CategoryDescriptionMax) { Value = (object?)form.Description?.Trim() ?? DBNull.Value },
                    new("@SortOrder", SqlDbType.SmallInt) { Value = (short)form.SortOrder }
                }, 0);
                if (result == -2)
                    return Json(new { success = false, errors = new { Slug = $"'{slug}' adresi başka bir kategoride kullanılıyor." } });
                if (result == -3)
                    return Json(new { success = false, errors = new { Name = BlogRules.CategoryNameTaken } });
                if (result <= 0)
                    return Json(new { success = false, message = "Kategori kaydedilemedi." });
                return Json(new { success = true, id = result, slug });
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Admin Blog Kategori Kaydetme Hatası", ex.Message);
                return Json(new { success = false, message = "Beklenmedik bir hata oluştu." });
            }
        }

        // Categories are never deleted. Deactivating hides the category and all of its posts on the site.
        [HttpPost("KategoriDurum")]
        public async Task<IActionResult> UpdateCategoryStatus([FromBody] JsonElement data)
        {
            try
            {
                int rows = await SQLCrud.ExecuteScalarAsync("BlogCategoryStatusUpdate", new List<SqlParameter>
                {
                    new("@Id", data.GetProperty("id").GetInt32()),
                    new("@IsActive", data.GetProperty("status").GetBoolean())
                }, 0);
                return Json(new { success = rows > 0 });
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Admin Blog Kategori Durum Güncelleme Hatası", ex.Message);
                return Json(new { success = false });
            }
        }

        // ---------- Media ----------

        // Uploads are stored unattached (PostId NULL) and linked to the post when it is saved.
        [HttpPost("MedyaYukle")]
        [SkipSiteCacheInvalidation]
        [RequestSizeLimit(BlogUpload.MaxBytes + 1024 * 1024)]
        [RequestFormLimits(MultipartBodyLengthLimit = BlogUpload.MaxBytes + 1024 * 1024)]
        public async Task<IActionResult> UploadMedia(IFormFile? file, [FromForm] string? kind)
        {
            byte mediaKind = kind == "file" ? BlogMediaKind.File : BlogMediaKind.Image;
            // Over the form limit the file is dropped during binding, so it arrives as null.
            if (file == null && Request.ContentLength > BlogUpload.MaxBytes)
                return Json(new { success = false, message = $"Dosya en fazla {BlogUpload.MaxBytes / 1024 / 1024} MB olabilir." });
            try
            {
                (BlogUpload.Prepared? prepared, string? error) = await BlogUpload.PrepareAsync(file, mediaKind);
                if (prepared == null) return Json(new { success = false, message = error });
                int id = await SQLCrud.ExecuteScalarAsync("BlogMediaAdd", new List<SqlParameter>
                {
                    new("@PostId", DBNull.Value),
                    new("@Kind", prepared.Kind),
                    new("@FileName", SqlDbType.NVarChar, 200) { Value = prepared.FileName },
                    new("@ContentType", SqlDbType.VarChar, 100) { Value = prepared.ContentType },
                    new("@Sha256", SqlDbType.Char, 64) { Value = prepared.Sha256 },
                    new("@Data", SqlDbType.VarBinary, -1) { Value = prepared.Data }
                }, 0);
                if (id <= 0) return Json(new { success = false, message = "Dosya kaydedilemedi." });
                string name = prepared.FileName;
                return Json(new
                {
                    success = true,
                    id,
                    kind = mediaKind == BlogMediaKind.Image ? "image" : "file",
                    name,
                    size = prepared.Data.Length,
                    url = mediaKind == BlogMediaKind.Image ? $"/img/blog/{id}" : $"/Blog/dosya/{id}",
                    previewUrl = mediaKind == BlogMediaKind.Image ? $"/AdminBlog/Medya/{id}" : null
                });
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Admin Blog Medya Yükleme Hatası", ex.Message);
                return Json(new { success = false, message = "Yükleme sırasında hata oluştu." });
            }
        }

        [HttpPost("MedyaSil/{id:int}")]
        public async Task<IActionResult> DeleteMedia(int id)
        {
            try
            {
                await SQLCrud.ExecuteOrThrowAsync(
                    @"UPDATE dbo.BlogPost SET CoverMediaId = NULL WHERE CoverMediaId = @Id;
                      DELETE FROM dbo.BlogMedia WHERE Id = @Id;",
                    new List<SqlParameter> { new("@Id", id) }, CommandType.Text);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Admin Blog Medya Silme Hatası", ex.Message);
                return Json(new { success = false });
            }
        }

        // Editor/preview image (also for drafts and unsaved uploads).
        [HttpGet("Medya/{id:int}")]
        public async Task<IActionResult> MediaImage(int id)
        {
            bool webp = Request.Headers.Accept.ToString().Contains("image/webp", StringComparison.OrdinalIgnoreCase);
            HomeDataService.ImageResult? image = await _images.GetImageAsync("blog-admin", id, webp);
            if (image == null) return NotFound();
            Response.Headers["Cache-Control"] = "private, max-age=86400";
            Response.Headers["Vary"] = "Accept";
            return File(image.Data, image.ContentType);
        }

        [HttpGet("Dosya/{id:int}")]
        public async Task<IActionResult> MediaFile(int id)
        {
            List<(string Name, byte[] Data)> rows = await SQLCrud.ExecuteModelListAsync(
                "SELECT FileName, Data FROM dbo.BlogMedia WHERE Id = @Id AND Kind = 2",
                new List<SqlParameter> { new("@Id", id) },
                r => (r["FileName"].Str(), (byte[])r["Data"]), CommandType.Text);
            if (rows.Count == 0) return NotFound();
            return File(rows[0].Data, "application/octet-stream", rows[0].Name);
        }

        // ---------- Comments ----------

        [HttpGet("Yorumlar")]
        public async Task<IActionResult> Comments()
        {
            try
            {
                List<BlogCommentItem> comments = await SQLCrud.ExecuteModelListAsync(
                    @"SELECT c.Id, c.PostId, c.Name, c.Body, c.IsApproved, c.CreatedUtc, c.IPAdress, c.UserGeo, c.UserInfo,
                             p.Title AS PostTitle, p.Slug AS PostSlug
                      FROM dbo.BlogComment c JOIN dbo.BlogPost p ON p.Id = c.PostId
                      ORDER BY c.IsApproved, c.CreatedUtc DESC",
                    null,
                    r => new BlogCommentItem
                    {
                        Id = Convert.ToInt32(r["Id"]),
                        PostId = Convert.ToInt32(r["PostId"]),
                        Name = r["Name"].Str(),
                        Body = r["Body"].Str(),
                        IsApproved = Convert.ToBoolean(r["IsApproved"]),
                        CreatedUtc = Convert.ToDateTime(r["CreatedUtc"]),
                        IPAdress = r["IPAdress"].Str(),
                        UserGeo = r["UserGeo"].Str(),
                        UserInfo = r["UserInfo"].Str(),
                        PostTitle = r["PostTitle"].Str(),
                        PostSlug = r["PostSlug"].Str()
                    },
                    CommandType.Text);
                return View(comments);
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Admin Blog Yorum Listeleme Hatası", ex.Message);
                TempData["Type"] = "error";
                TempData["Message"] = "Yorumlar listelenemedi.";
                return View(new List<BlogCommentItem>());
            }
        }

        [HttpPost("YorumOnay")]
        public async Task<IActionResult> ApproveComment([FromBody] JsonElement data)
        {
            try
            {
                await SQLCrud.ExecuteOrThrowAsync("BlogCommentApprove", new List<SqlParameter>
                {
                    new("@Id", data.GetProperty("id").GetInt32()),
                    new("@IsApproved", data.GetProperty("status").GetBoolean())
                });
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Admin Blog Yorum Onay Hatası", ex.Message);
                return Json(new { success = false });
            }
        }

        [HttpPost("YorumSil/{id:int}")]
        public async Task<IActionResult> DeleteComment(int id)
        {
            try
            {
                await SQLCrud.ExecuteOrThrowAsync("BlogCommentDelete", new List<SqlParameter> { new("@Id", id) });
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Admin Blog Yorum Silme Hatası", ex.Message);
                return Json(new { success = false });
            }
        }
    }
}
