using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using MyWebSite.Classes;
using MyWebSite.Models;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace MyWebSite.Controllers
{
    [Route("d")]
    public class DownloadController : Controller
    {
        private readonly IWebHostEnvironment _env;
        private readonly IHttpContextAccessor _http;
        private readonly BackgroundTaskQueue _background;
        private readonly IMemoryCache _cache;
        // Brute-force protection for download passwords: per file + IP.
        private const int MaxFailedAttempts = 10;
        private static readonly TimeSpan FailedAttemptWindow = TimeSpan.FromMinutes(15);
        private const string SP_ADMIN_LOGS_ADD = "dbo.AdminLogsAdd";
        private const string SP_PUBLIC_LIST = "dbo.FileStore_PublicList";
        private const string SP_GET_BY_KV = "dbo.FileStore_GetByKeyVersion";
        private const string SP_GET_BY_KVF = "dbo.FileStore_GetByKeyVersionFile";
        private const string SP_DWREG = "dbo.FileStore_RegisterDownload";
        private static readonly Regex VersionStrict = new(@"^\d+\.\d+\.\d+$", RegexOptions.CultureInvariant);
        private static readonly Regex FileNameAllowed = new(@"^[^\\/:*?""<>|]+\.(zip|rar)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex PackageKeyAllowed = new(@"^[A-Za-z0-9._-]{1,64}$", RegexOptions.CultureInvariant);

        public DownloadController(IWebHostEnvironment env, IHttpContextAccessor http, BackgroundTaskQueue background, IMemoryCache cache)
        {
            _cache = cache;
            _env = env;
            _http = http;
            _background = background;
        }
        private async Task SafeAdminLog(string logType, string message)
        {
            try
            {
                string? ip = GetClientIp(HttpContext) ?? "unknown";
                if (ip.Length > 45) ip = ip.Substring(0, 45); // AdminLogs.IPAdress is varchar(45)
                await SQLCrud.InsertUpdateDeleteAsync(SP_ADMIN_LOGS_ADD, new()
                {
                    new("@LogType", logType),
                    new("@ErrorMessage", message),
                    new("@IPAdress", ip)
                });
            }
            catch { }
        }
        [HttpGet("")]
        [HttpGet("Index")]
        public async Task<IActionResult> Index(string? packageKey = null, string? version = null, string? q = null)
        {
            SetCommonSecurityHeaders();
            List<SqlParameter> p = new List<SqlParameter>();

            if (!string.IsNullOrWhiteSpace(packageKey))
            {
                packageKey = packageKey.Trim();
                if (!PackageKeyAllowed.IsMatch(packageKey))
                {
                    TempData["Type"] = "error";
                    TempData["Message"] = "Geçersiz paket anahtarı.";
                    return RedirectToAction(nameof(Index));
                }
                p.Add(new("@PackageKey", packageKey));
            }
            if (!string.IsNullOrWhiteSpace(version))
            {
                version = version.Trim();
                if (!VersionStrict.IsMatch(version))
                {
                    TempData["Type"] = "error";
                    TempData["Message"] = "Versiyon biçimi 1.2.3 olmalı.";
                    return RedirectToAction(nameof(Index));
                }
                p.Add(new("@Version", version));
            }
            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.Trim();
                if (!FileNameAllowed.IsMatch(q))
                {
                    TempData["Type"] = "error";
                    TempData["Message"] = "Dosya adı .zip veya .rar ile bitmelidir.";
                    return RedirectToAction(nameof(Index));
                }
                p.Add(new("@Search", q));
            }
            var list = await SQLCrud.ExecuteModelListAsync<FileListItem>(
                SP_PUBLIC_LIST,
                p,
                r => new FileListItem
                {
                    Id = r.GetInt32(r.GetOrdinal("Id")),
                    PackageKey = r["PackageKey"].Str(),
                    Version = r["Version"].Str(),
                    ArchiveType = r["ArchiveType"].Str(),
                    FileNameOriginal = r["FileNameOriginal"].Str(),
                    FileNameStored = r["FileNameStored"].Str(),
                    RelativePath = r["RelativePath"].Str(),
                    FileSizeBytes = (long)r["FileSizeBytes"],
                    Sha256 = r["Sha256"].Str(),
                    UploadUtc = (DateTime)r["UploadUtc"],
                    LastModifiedUtc = (DateTime)r["LastModifiedUtc"],
                    IsActive = (bool)r["IsActive"],
                    DownloadCount = (int)r["DownloadCount"]
                });
            return View("Index", list);
        }

        [HttpGet("{packageKey}/{version:regex(^\\d+\\.\\d+\\.\\d+$)}")]
        public async Task<IActionResult> PromptKv(string packageKey, string version, [FromQuery] string? fileName)
        {
            SetCommonSecurityHeaders();
            if (!PackageKeyAllowed.IsMatch(packageKey))
                return BadRequest("Geçersiz paket anahtarı.");
            if (!string.IsNullOrWhiteSpace(fileName) && !FileNameAllowed.IsMatch(fileName))
                return BadRequest("Geçersiz dosya adı.");
            return await PromptInternal(packageKey, version, fileName);
        }
        private async Task<IActionResult> PromptInternal(string packageKey, string version, string? fileName)
        {
            FileDetails? file = await FindFile(packageKey, version, fileName);
            if (file is null || !file.IsActive) return NotFound();
            DownloadPromptVm vm = new()
            {
                Id = file.Id,
                PackageKey = file.PackageKey,
                Version = file.Version,
                FileNameStored = file.FileNameStored,
                ArchiveType = file.ArchiveType
            };
            return View("Prompt", vm);
        }

        [HttpPost("{packageKey}/{version:regex(^\\d+\\.\\d+\\.\\d+$)}")]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> DownloadKv(string packageKey, string version, string? fileName, string password)
            => DownloadInternal(packageKey, version, fileName, password);
        private async Task<IActionResult> DownloadInternal(string packageKey, string version, string? fileName, string password)
        {
            string dlToken = Request.Form["dlToken"].ToString();
            CookieOptions cookieOpts = new()
            {
                Expires = DateTimeOffset.UtcNow.AddMinutes(3),
                HttpOnly = false,
                SameSite = SameSiteMode.Strict,
                Secure = Request.IsHttps,
                Path = "/"
            };

            FileDetails? file = await FindFile(packageKey, version, fileName);
            if (file is null || !file.IsActive) return NotFound();

            string lockKey = $"dlfail:{file.Id}:{GetClientIp(HttpContext) ?? "unknown"}";
            if (_cache.TryGetValue(lockKey, out int failCount) && failCount >= MaxFailedAttempts)
            {
                if (!string.IsNullOrEmpty(dlToken)) Response.Cookies.Append($"dl_{dlToken}", "err", cookieOpts);
                return StatusCode(StatusCodes.Status429TooManyRequests, "Çok fazla hatalı deneme. 15 dakika sonra tekrar deneyin.");
            }

            if (string.IsNullOrWhiteSpace(password) ||
                !HashingControl.VerifyPassword(password, file.DownloadPasswordHash))
            {
                // The 15-minute window restarts on every failure.
                _cache.Set(lockKey, failCount + 1, FailedAttemptWindow);
                await SafeAdminLog("Hatalı İndirme Şifre Girişi",
                    $"pkg={packageKey}, ver={version}, file={file.FileNameStored}");
                if (!string.IsNullOrEmpty(dlToken)) Response.Cookies.Append($"dl_{dlToken}", "err", cookieOpts);
                return RedirectToAction(nameof(PromptKv), new { packageKey, version, fileName });
            }
            // Correct password: upgrade a legacy SHA256 hash to PBKDF2 in the background (same password).
            if (HashingControl.NeedsRehash(file.DownloadPasswordHash))
            {
                int upgradeId = file.Id; string oldHash = file.DownloadPasswordHash; string plain = password;
                _background.Enqueue("FileStore_UpgradePasswordHash",
                    _ => FileStorePasswordUpgrade.UpgradeIfLegacyAsync(upgradeId, oldHash, plain));
            }
            string root = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
            string fullPath = Path.Combine(root, file.RelativePath.Replace('/', Path.DirectorySeparatorChar));
            if (!System.IO.File.Exists(fullPath)) return NotFound();
            // Register the download (counter + log) in the background: the file starts immediately,
            // the geo lookup does not delay it.
            int fileId = file.Id;
            string clientIp = GetClientIp(HttpContext) ?? "unknown";
            string userAgent = Request.Headers.UserAgent.ToString();
            _background.Enqueue("FileStore_RegisterDownload", async ct =>
            {
                string city = await GeoLookup.GetCityAsync(clientIp);
                await SQLCrud.InsertUpdateDeleteAsync(SP_DWREG, new()
                {
                    new("@Id", fileId),
                    new("@ClientIp", clientIp),
                    new("@UserAgent", userAgent),
                    new("@City", city)
                });
            });

            if (!string.IsNullOrEmpty(dlToken))
                Response.Cookies.Append($"dl_{dlToken}", "ok", cookieOpts);
            string contentType = GetContentType(file.ArchiveType);
            Response.Headers["X-Content-Type-Options"] = "nosniff";
            Response.Headers["Referrer-Policy"] = "no-referrer";
            Response.Headers["Cache-Control"] = "no-store, private";
            string ascii = ToAsciiFilename(file.FileNameStored);
            Response.Headers["Content-Disposition"] =
                $"attachment; filename=\"{ascii}\"; filename*=UTF-8''{Uri.EscapeDataString(file.FileNameStored)}";
            return PhysicalFile(fullPath, contentType, file.FileNameStored, enableRangeProcessing: true);
        }
        // Real TCP peer address. The site is not behind a proxy/CDN, so client-supplied headers
        // (X-Forwarded-For, CF-Connecting-IP) are NOT trusted: they could be spoofed freely.
        private static string? GetClientIp(HttpContext ctx) => ctx.Connection.RemoteIpAddress?.ToString();
        private static string ToAsciiFilename(string name)
        {
            byte[] bytes = Encoding.ASCII.GetBytes(name);
            for (int i = 0; i < bytes.Length; i++)
                if (bytes[i] < 32 || bytes[i] > 126) bytes[i] = (byte)'_';
            return Encoding.ASCII.GetString(bytes);
        }
        private static string GetContentType(string archiveType)
            => archiveType?.ToLowerInvariant() switch
            {
                "zip" => "application/zip",
                "rar" => "application/x-rar-compressed",
                _ => "application/octet-stream"
            };
        private void SetCommonSecurityHeaders()
        {
            Response.Headers["X-Content-Type-Options"] = "nosniff";
            Response.Headers["Referrer-Policy"] = "same-origin";
            Response.Headers["Content-Security-Policy"] = "frame-ancestors 'self'";
        }
        private async Task<FileDetails?> FindFile(string packageKey, string version, string? fileName)
        {
            List<SqlParameter> p = new()
            {
                new("@PackageKey", packageKey),
                new("@Version", version)
            };
            string sp = string.IsNullOrWhiteSpace(fileName) ? SP_GET_BY_KV : SP_GET_BY_KVF;
            if (!string.IsNullOrWhiteSpace(fileName))
                p.Add(new("@FileNameStored", fileName));
            var list = await SQLCrud.ExecuteModelListAsync<FileDetails>(
                sp, p,
                r => new FileDetails
                {
                    Id = r.GetInt32(r.GetOrdinal("Id")),
                    PackageKey = r["PackageKey"].Str(),
                    Version = r["Version"].Str(),
                    ArchiveType = r["ArchiveType"].Str(),
                    FileNameOriginal = r["FileNameOriginal"].Str(),
                    FileNameStored = r["FileNameStored"].Str(),
                    RelativePath = r["RelativePath"].Str(),
                    FileSizeBytes = (long)r["FileSizeBytes"],
                    Sha256 = r["Sha256"].Str(),
                    UploadUtc = (DateTime)r["UploadUtc"],
                    LastModifiedUtc = (DateTime)r["LastModifiedUtc"],
                    DownloadPasswordHash = r["DownloadPasswordHash"].Str(),
                    IsActive = (bool)r["IsActive"],
                    DownloadCount = (int)r["DownloadCount"]
                });
            return list.FirstOrDefault();
        }
    }
}