using AspNetCoreRateLimit;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using MyWebSite.Business;
using MyWebSite.Classes;
// ── Çökme loglaması: süreç ölmeden önce sebebini logs/ klasörüne yazar ──
AppDomain.CurrentDomain.UnhandledException += (_, e) =>
    Logging.WriteToFile("[ÇÖKME] Yakalanmamış hata", e.ExceptionObject?.ToString() ?? "Bilinmeyen hata");
TaskScheduler.UnobservedTaskException += (_, e) =>
{
    Logging.WriteToFile("[UYARI] Gözlemlenmemiş Task hatası", e.Exception.ToString());
    e.SetObserved();
};
// Turkish dates/numbers everywhere (mails, views), independent of the server's OS language.
System.Globalization.CultureInfo trCulture = new("tr-TR");
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = trCulture;
System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = trCulture;
WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpContextAccessor();
// Write Turkish characters as-is in HTML instead of &#x11F; entities (<, >, &, quotes are still encoded).
builder.Services.Configure<Microsoft.Extensions.WebEncoders.WebEncoderOptions>(o =>
    o.TextEncoderSettings = new System.Text.Encodings.Web.TextEncoderSettings(System.Text.Unicode.UnicodeRanges.All));
// Persist Data Protection keys so auth cookies and antiforgery tokens survive app pool recycles / restarts.
// The IIS app pool identity needs write permission on App_Data\keys.
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, "App_Data", "keys")))
    .SetApplicationName("MyWebSite");
builder.Services.AddControllersWithViews(options =>
    {
        // CSRF: validate antiforgery token on every POST/PUT/PATCH/DELETE.
        options.Filters.Add(new Microsoft.AspNetCore.Mvc.AutoValidateAntiforgeryTokenAttribute());
        // Drop cached public-site data after any admin write.
        options.Filters.Add<InvalidateSiteCacheFilter>();
    });
// TempData cookie (and its deletion header) must carry Secure like the other cookies.
builder.Services.Configure<Microsoft.AspNetCore.Mvc.CookieTempDataProviderOptions>(o =>
{
    o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.Cookie.HttpOnly = true;
});
builder.Services.AddFluentValidationAutoValidation(fv => fv.DisableDataAnnotationsValidation = true);
builder.Services.AddFluentValidationClientsideAdapters();
builder.Services.AddValidatorsFromAssemblyContaining<ContactValidator>();
builder.Services.AddAntiforgery(options =>
{
    options.Cookie.Name = "__Host-AF";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
});
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "__Host-Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax; 
        options.LoginPath = "/AdminGiris/Panel";
        options.AccessDeniedPath = "/AdminGiris/Panel";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        options.SlidingExpiration = true;
    });
builder.Services.AddHttpClient();
builder.Services.AddAuthorization();
builder.Services.AddMemoryCache();
// Public site: cached data + resized images, and background visit logging.
builder.Services.AddSingleton<HomeDataService>();
builder.Services.AddSingleton<BlogDataService>();
builder.Services.AddSingleton<MathCaptcha>();
builder.Services.AddSingleton<BackgroundTaskQueue>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<BackgroundTaskQueue>());
builder.Services.AddHostedService<LogRetentionService>();
builder.Services.Configure<IpRateLimitOptions>(options =>
{
    options.EnableEndpointRateLimiting = true;
    options.StackBlockedRequests = false;
    options.HttpStatusCode = StatusCodes.Status429TooManyRequests;
    options.GeneralRules = new List<RateLimitRule>
    {
        new RateLimitRule
        {
            Endpoint = "GET:/d/*",
            Period = "1m",
            Limit = 300 
        },
        new RateLimitRule
        {
            Endpoint = "POST:/d/*",
            Period = "1m",
            Limit = 40 
        },
        // Blog likes and comments (comments are also limited to 3 per 10 minutes in dbo.BlogCommentAdd).
        new RateLimitRule
        {
            Endpoint = "POST:/Blog/*",
            Period = "1m",
            Limit = 30
        },
        new RateLimitRule
        {
            Endpoint = "GET:/Blog/dosya/*",
            Period = "1m",
            Limit = 60
        },
        new RateLimitRule
        {
            Endpoint = "*",
            Period = "1m",
            Limit = 1000
        }
    };
});
builder.Services.AddInMemoryRateLimiting();
builder.Services.AddSingleton<IRateLimitCounterStore, MemoryCacheRateLimitCounterStore>();
builder.Services.AddSingleton<IIpPolicyStore, MemoryCacheIpPolicyStore>();
builder.Services.AddSingleton<IRateLimitConfiguration, ConnectionIpRateLimitConfiguration>();
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.MimeTypes = new[]
    {
        "text/plain", "text/css", "text/html", "text/xml",
        "application/json", "application/xml", "application/rss+xml",
        "application/javascript", "text/javascript",
        "image/svg+xml"
    };
});
WebApplication app = builder.Build();
if (!app.Environment.IsDevelopment())
{
    // Unhandled exceptions: show the friendly error page instead of a blank 500.
    app.UseExceptionHandler("/Home/Error");
    // HSTS is sent by Plesk/IIS (max-age=63072000; includeSubDomains); app.UseHsts() would add a second, conflicting value.
}
// No UseForwardedHeaders: the site runs in-process on IIS (no reverse proxy/CDN), so the TCP peer is the real client.
// Trusting X-Forwarded-For would let clients choose their own IP (rate limit, admin lockout, logs).
app.UseHttpsRedirection();
app.Use(async (ctx, next) =>
{
    ctx.Response.OnStarting(() =>
    {
        IHeaderDictionary? h = ctx.Response.Headers;
        if (!h.ContainsKey("X-Content-Type-Options")) h["X-Content-Type-Options"] = "nosniff";
        if (!h.ContainsKey("Referrer-Policy")) h["Referrer-Policy"] = "same-origin"; // referrer only to own site (Plesk hotlink protection needs it for .jpg/.gif), never to other sites
        if (!h.ContainsKey("Content-Security-Policy")) h["Content-Security-Policy"] = "frame-ancestors 'self'";
        if (!h.ContainsKey("Permissions-Policy")) h["Permissions-Policy"] = "geolocation=(), camera=(), microphone=()";
        return Task.CompletedTask;
    });
    await next();
});
app.Use(async (ctx, next) =>
{
    // File center and all admin pages (incl. the login page) must not be indexed.
    // Done via header instead of robots.txt, so the admin URL is not advertised publicly.
    if (ctx.Request.Path.StartsWithSegments("/d") ||
        (ctx.Request.Path.Value ?? string.Empty).StartsWith("/Admin", StringComparison.OrdinalIgnoreCase))
    {
        ctx.Response.Headers["X-Robots-Tag"] = "noindex, nofollow, noarchive";
    }
    await next();
});
// Block direct static access to private folders under wwwroot:
// filestore = password-protected files (served only via DownloadController / AdminFileStoreController),
// ghostscript = server-side binaries used for PDF thumbnails,
// cv = legacy public CV copy (CV is now served only via the logged download button).
string[] blockedStaticRoots = { "filestore", "ghostscript", "cv" };
app.Use(async (ctx, next) =>
{
    // First path segment, also when the separator is encoded (%2F / %5C).
    string path = (ctx.Request.Path.Value ?? string.Empty).TrimStart('/', '\\');
    string firstSegment = path.Replace("%2F", "/", StringComparison.OrdinalIgnoreCase)
                              .Replace("%5C", "/", StringComparison.OrdinalIgnoreCase)
                              .Replace('\\', '/')
                              .Split('/')[0];
    if (blockedStaticRoots.Any(root => firstSegment.Equals(root, StringComparison.OrdinalIgnoreCase)))
    {
        ctx.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }
    await next();
});
// HEAD = GET without a body. Attribute-routed [HttpGet] actions reject HEAD with 405, and SEO tools/crawlers
// often probe robots.txt, sitemap.xml and pages with HEAD first.
app.Use(async (ctx, next) =>
{
    if (!HttpMethods.IsHead(ctx.Request.Method)) { await next(); return; }
    ctx.Request.Method = HttpMethods.Get;
    ctx.Items["HeadRequest"] = true; // e.g. blog view/download counters skip these (link checkers, previews)
    Stream originalBody = ctx.Response.Body;
    ctx.Response.Body = Stream.Null;
    try { await next(); }
    finally { ctx.Response.Body = originalBody; ctx.Request.Method = HttpMethods.Head; }
});
app.UseResponseCompression();
app.UseStaticFiles(new StaticFileOptions
{
    // Versioned assets (asp-append-version adds ?v=hash) never change: cache for a year.
    // Others: 7 days, so theme/lib files are not re-downloaded on every visit.
    OnPrepareResponse = ctx =>
    {
        bool versioned = ctx.Context.Request.Query.ContainsKey("v");
        ctx.Context.Response.Headers["Cache-Control"] = versioned
            ? "public, max-age=31536000, immutable"
            : "public, max-age=604800";
    }
});
app.UseRouting();
app.UseIpRateLimiting();
app.UseStatusCodePagesWithReExecute("/Home/Error");
app.UseAuthentication();
app.UseAuthorization();
IHttpContextAccessor httpContextAccessor = app.Services.GetRequiredService<IHttpContextAccessor>();
SQLCrud.Configure(builder.Configuration, httpContextAccessor);
Logging.Configure(builder.Configuration, httpContextAccessor);
// Load the About record once at startup so SiteInfo (site address for mails, sitemap, canonical) is ready immediately.
_ = app.Services.GetRequiredService<HomeDataService>().GetAboutAsync();
// SMTP password encryption key (appsettings: Encryption:Key). Without it, existing legacy values
// can still be read, but new mail passwords cannot be saved.
if (!HashingControl.Configure(builder.Configuration))
    Logging.WriteToFile("[UYARI] Encryption:Key eksik veya geçersiz",
        "Mail şifresi kaydedilemez. 32 baytlık Base64 anahtarı sunucudaki appsettings.json dosyasına \"Encryption\": { \"Key\": \"...\" } olarak ekleyin.");
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
try
{
    app.Run();
}
catch (Exception ex)
{
    Logging.WriteToFile("[ÇÖKME] Uygulama durdu", ex.ToString());
    throw;
}