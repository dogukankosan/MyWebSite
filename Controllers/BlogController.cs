using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyWebSite.Classes;
using MyWebSite.Models;
using System.Data;
using System.Data.SqlClient;
using System.Net;
using System.Text;
using System.Xml;

namespace MyWebSite.Controllers
{
    [AllowAnonymous]
    [Route("Blog")]
    public class BlogController : Controller
    {
        private readonly BlogDataService _blog;
        private readonly HomeDataService _home;
        private readonly BackgroundTaskQueue _background;
        private readonly MathCaptcha _captcha;

        public BlogController(BlogDataService blog, HomeDataService home, BackgroundTaskQueue background, MathCaptcha captcha)
        {
            _blog = blog;
            _home = home;
            _background = background;
            _captcha = captcha;
        }

        private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();
        private string UserAgent
        {
            get { string ua = Request.Headers.UserAgent.ToString(); return ua.Length > 250 ? ua[..250] : ua; }
        }

        // HEAD requests are turned into GET by a middleware in Program.cs; they are never a real visit.
        private bool IsHeadRequest => HttpContext.Items.ContainsKey("HeadRequest");

        // Real browsers always send Accept-Language; HEAD and link prefetch/prerender are not visits.
        private bool IsBrowserPageLoad()
        {
            if (IsHeadRequest || Request.Headers.AcceptLanguage.Count == 0) return false;
            string purpose = $"{Request.Headers["Sec-Purpose"]} {Request.Headers["Purpose"]} {Request.Headers["X-Moz"]}";
            return !purpose.Contains("prefetch", StringComparison.OrdinalIgnoreCase)
                && !purpose.Contains("prerender", StringComparison.OrdinalIgnoreCase);
        }

        // Site owner info (name, photo, social links) for the blog layout.
        private async Task LoadSiteAsync()
        {
            About about = await _home.GetAboutAsync();
            SocialMedia social = await _home.GetSocialAsync();
            ViewBag.AboutName = about.AboutName;
            ViewBag.AboutTitle = about.AboutTitle;
            ViewBag.Picture1 = _home.AboutPictureUrl(about, 1);
            ViewBag.GithubLink = social.GithubLink;
            ViewBag.LinkedinLink = social.LinkedinLink;
            ViewBag.InstagramLink = social.InstagramLink;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index(string? q, int sayfa = 1)
        {
            await LoadSiteAsync();
            return View("Index", await _blog.GetListAsync(null, null, q, sayfa));
        }

        [HttpGet("kategori/{category:regex(^[[a-z0-9-]]+$):maxlength(70)}")]
        public async Task<IActionResult> Category(string category, string? q, int sayfa = 1)
        {
            BlogListViewModel vm = await _blog.GetListAsync(null, category, q, sayfa);
            // Unknown or empty (no published post) category: no thin pages for search engines.
            if (vm.CurrentCategory == null || vm.CurrentCategory.PostCount == 0) return NotFound();
            await LoadSiteAsync();
            return View("Index", vm);
        }

        [HttpGet("etiket/{tag:regex(^[[a-z0-9-]]+$):maxlength(60)}")]
        public async Task<IActionResult> Tag(string tag, string? q, int sayfa = 1)
        {
            BlogListViewModel vm = await _blog.GetListAsync(tag, null, q, sayfa);
            if (vm.CurrentTag == null) return NotFound();
            await LoadSiteAsync();
            return View("Index", vm);
        }

        [HttpGet("{slug:regex(^[[a-z0-9-]]+$):maxlength(120)}")]
        public async Task<IActionResult> Post(string slug)
        {
            BlogPostDetail? post = await _blog.GetPostAsync(slug);
            if (post == null) return NotFound();
            await LoadSiteAsync();

            byte[] visitor = _blog.VisitorHash(ClientIp, UserAgent);
            BlogPostStats stats = await _blog.GetStatsAsync(post.Id, visitor);
            if (_blog.ShouldCountView(post.Id, visitor, UserAgent, ClientIp, IsBrowserPageLoad()))
            {
                int postId = post.Id;
                _background.Enqueue("BlogViewAdd", _ => SQLCrud.InsertUpdateDeleteAsync("BlogViewAdd", new List<SqlParameter> { new("@PostId", postId) }));
                stats.ViewCount++;
            }
            return View("Post", new BlogPostViewModel { Post = post, Stats = stats });
        }

        [HttpPost("{id:int}/begen")]
        public async Task<IActionResult> Like(int id)
        {
            if (BlogDataService.IsBot(UserAgent)) return Json(new { success = false });
            byte[] visitor = _blog.VisitorHash(ClientIp, UserAgent);
            List<(int Liked, int Count)> rows = await SQLCrud.ExecuteModelListAsync(
                "BlogLikeToggle",
                new List<SqlParameter>
                {
                    new("@PostId", id),
                    new("@VisitorHash", SqlDbType.Binary, 32) { Value = visitor }
                },
                r => (Convert.ToInt32(r["Liked"]), Convert.ToInt32(r["LikeCount"])),
                CommandType.StoredProcedure);
            if (rows.Count == 0 || rows[0].Liked < 0) return Json(new { success = false });
            return Json(new { success = true, liked = rows[0].Liked == 1, count = rows[0].Count });
        }

        [HttpPost("{id:int}/yorum")]
        public async Task<IActionResult> Comment(int id, BlogCommentForm form, string? website, int? MathCaptcha, string? CaptchaToken)
        {
            // Honeypot: hidden field only bots fill in.
            if (!string.IsNullOrEmpty(website))
                return Json(new { success = false, message = "Yorum gönderilemedi." });
            if (!_captcha.Verify(CaptchaToken, MathCaptcha))
                return Json(new { success = false, captchaError = true, message = "Matematik işlemi yanlış veya süresi doldu. Tekrar deneyin." });
            if (!ModelState.IsValid)
            {
                Dictionary<string, string> errors = ModelState.Where(x => x.Value!.Errors.Any())
                    .ToDictionary(k => k.Key, v => string.Join(", ", v.Value!.Errors.Select(e => e.ErrorMessage)));
                return Json(new { success = false, errors });
            }
            try
            {
                string geo = await GeoLookup.GetCityAsync(ClientIp);
                int result = await SQLCrud.ExecuteScalarAsync("BlogCommentAdd", new List<SqlParameter>
                {
                    new("@PostId", id),
                    new("@Name", SqlDbType.NVarChar, 75) { Value = form.Name.Trim() },
                    new("@Body", SqlDbType.NVarChar, 2000) { Value = form.Body.Trim() },
                    new("@IPAdress", SqlDbType.VarChar, 45) { Value = (object?)ClientIp ?? DBNull.Value },
                    new("@UserGeo", SqlDbType.NVarChar, 75) { Value = geo.Length > 75 ? geo[..75] : geo },
                    new("@UserInfo", SqlDbType.NVarChar, 250) { Value = UserAgent }
                }, -1);
                if (result == 1)
                    return Json(new { success = false, message = "Kısa sürede çok fazla yorum gönderdiniz. Lütfen birkaç dakika sonra tekrar deneyin." });
                if (result != 0)
                    return Json(new { success = false, message = "Yorum gönderilemedi. Lütfen tekrar deneyin." });

                // Notify the site owner in the background (MailSender logs its own failures).
                string postTitle = await SQLCrud.ExecuteScalarAsync("SELECT Title FROM dbo.BlogPost WHERE Id = @Id",
                    new List<SqlParameter> { new("@Id", id) }, string.Empty, CommandType.Text);
                string subject = $"💬 Yeni Blog Yorumu — {postTitle}";
                string body = CommentMailBody(postTitle, form.Name, form.Body, geo);
                _background.Enqueue("BlogCommentMail", _ => new MailSender().SendMail(subject, body));
                return Json(new { success = true, message = "Yorumunuz alındı. Onaylandıktan sonra yayınlanacak." });
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Blog Yorum Gönderme Hatası", ex.Message);
                return Json(new { success = false, message = "Yorum gönderilemedi. Lütfen tekrar deneyin." });
            }
        }

        private string CommentMailBody(string postTitle, string name, string comment, string geo)
        {
            string e(string? s) => WebUtility.HtmlEncode(s ?? string.Empty);
            return $@"
<html>
<body style='font-family:Segoe UI,Arial,sans-serif;background-color:#f7f9fc;padding:20px;'>
  <div style='max-width:650px;margin:auto;background:#fff;border-radius:8px;box-shadow:0 4px 12px rgba(0,0,0,0.1);overflow:hidden;'>
    <div style='background-color:#0d6efd;padding:16px 24px;color:#fff;font-size:18px;font-weight:600;'>💬 Yeni Blog Yorumu</div>
    <div style='padding:24px;color:#333;'>
      <p><b>{e(postTitle)}</b> yazısına onay bekleyen yeni bir yorum geldi.</p>
      <table style='width:100%;font-size:15px;line-height:1.6;'>
        <tr><td style='width:140px;font-weight:bold;'>👤 İsim:</td><td>{e(name)}</td></tr>
        <tr><td style='font-weight:bold;vertical-align:top;'>💬 Yorum:</td><td>{e(comment).Replace("\n", "<br/>")}</td></tr>
        <tr><td style='font-weight:bold;'>🌍 IP:</td><td>{e(ClientIp)}</td></tr>
        <tr><td style='font-weight:bold;'>📍 Konum:</td><td>{e(geo)}</td></tr>
        <tr><td style='font-weight:bold;'>🕓 Tarih:</td><td>{DateTime.Now:dd MMMM yyyy HH:mm:ss}</td></tr>
      </table>
      <p style='margin-top:18px;'><a href='{e(SiteInfo.BaseUrl)}/AdminBlog/Yorumlar' style='background:#0d6efd;color:#fff;padding:10px 18px;border-radius:6px;text-decoration:none;'>Yorumları Yönet</a></p>
    </div>
  </div>
</body>
</html>";
        }

        // Attachments of published posts. Always an attachment with application/octet-stream (never rendered inline).
        [HttpGet("dosya/{id:int}")]
        public async Task<IActionResult> Download(int id)
        {
            List<(string Name, byte[] Data)> rows = await SQLCrud.ExecuteModelListAsync(
                $@"SELECT m.FileName, m.Data FROM dbo.BlogMedia m
                  JOIN dbo.BlogPost p ON p.Id = m.PostId
                  WHERE m.Id = @Id AND m.Kind = 2 AND {BlogDataService.VisibleFilter}",
                new List<SqlParameter> { new("@Id", id) },
                r => (r["FileName"].Str(), (byte[])r["Data"]), CommandType.Text);
            if (rows.Count == 0) return NotFound();
            if (!IsHeadRequest && !BlogDataService.IsBot(UserAgent))
                _background.Enqueue("BlogMediaDownload", _ => SQLCrud.InsertUpdateDeleteAsync(
                    "UPDATE dbo.BlogMedia SET DownloadCount = DownloadCount + 1 WHERE Id = @Id",
                    new List<SqlParameter> { new("@Id", id) }, CommandType.Text));
            Response.Headers["X-Robots-Tag"] = "noindex";
            return File(rows[0].Data, "application/octet-stream", rows[0].Name);
        }

        [HttpGet("rss.xml")]
        [ResponseCache(Duration = 900)]
        public async Task<IActionResult> Rss()
        {
            About about = await _home.GetAboutAsync();
            string root = SiteInfo.BaseUrl.Length > 0 ? SiteInfo.BaseUrl : $"{Request.Scheme}://{Request.Host}";
            List<BlogPostListItem> posts = (await _blog.GetPublishedAsync()).Take(30).ToList();
            StringBuilder sb = new();
            using (XmlWriter w = XmlWriter.Create(sb, new XmlWriterSettings { Indent = true, Encoding = Encoding.UTF8 }))
            {
                w.WriteStartDocument();
                w.WriteStartElement("rss");
                w.WriteAttributeString("version", "2.0");
                w.WriteAttributeString("xmlns", "atom", null, "http://www.w3.org/2005/Atom");
                w.WriteStartElement("channel");
                w.WriteElementString("title", $"Blog | {about.AboutName}");
                w.WriteElementString("link", $"{root}/Blog");
                w.WriteElementString("description", $"{about.AboutName} — yazılım, SQL, ERP ve otomasyon üzerine yazılar.");
                w.WriteElementString("language", "tr-TR");
                w.WriteStartElement("atom", "link", "http://www.w3.org/2005/Atom");
                w.WriteAttributeString("href", $"{root}/Blog/rss.xml");
                w.WriteAttributeString("rel", "self");
                w.WriteAttributeString("type", "application/rss+xml");
                w.WriteEndElement();
                if (posts.Count > 0) w.WriteElementString("lastBuildDate", posts.Max(p => p.UpdatedUtc).ToString("r"));
                foreach (BlogPostListItem p in posts)
                {
                    w.WriteStartElement("item");
                    w.WriteElementString("title", p.Title);
                    w.WriteElementString("link", $"{root}/Blog/{p.Slug}");
                    w.WriteStartElement("guid");
                    w.WriteAttributeString("isPermaLink", "true");
                    w.WriteString($"{root}/Blog/{p.Slug}");
                    w.WriteEndElement();
                    w.WriteElementString("description", p.Summary);
                    w.WriteElementString("pubDate", p.DisplayDateUtc.ToString("r"));
                    if (p.CategoryName != null) w.WriteElementString("category", p.CategoryName);
                    foreach (BlogTagItem t in p.Tags) w.WriteElementString("category", t.Name);
                    w.WriteEndElement();
                }
                w.WriteEndElement();
                w.WriteEndElement();
                w.WriteEndDocument();
            }
            // StringBuilder output declares utf-16; the response is UTF-8.
            string xml = sb.ToString().Replace("encoding=\"utf-16\"", "encoding=\"utf-8\"");
            return Content(xml, "application/rss+xml", Encoding.UTF8);
        }
    }
}
