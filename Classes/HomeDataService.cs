using Microsoft.Extensions.Caching.Memory;
using MyWebSite.Models;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace MyWebSite.Classes
{
    // Cached, blob-free data for the public site + resized image serving.
    // Lists never load image columns; images are fetched one by one through /img/... and cached resized.
    public class HomeDataService
    {
        private static readonly TimeSpan DataTtl = TimeSpan.FromMinutes(10);
        private static readonly TimeSpan ImageTtl = TimeSpan.FromHours(6);
        private readonly IMemoryCache _cache;

        public HomeDataService(IMemoryCache cache) => _cache = cache;

        private Task<T> Cached<T>(string key, TimeSpan ttl, Func<Task<T>> factory)
            => _cache.GetOrCreateAsync(key, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = ttl;
                entry.AddExpirationToken(SiteCache.CreateToken());
                return factory();
            })!;

        private static string V => SiteCache.Version.ToString();

        public Task<About> GetAboutAsync() => Cached("home:about", DataTtl, async () =>
        {
            List<About> list = await SQLCrud.ExecuteModelListAsync(
                @"SELECT TOP 1 ID, AboutTitle, AboutDetails1, AboutAdress, AboutMail, AboutPhone, AboutWebSite,
                         AboutName, AboutDetails2, IFrameAdress,
                         CAST(CASE WHEN Picture1 IS NULL THEN 0 ELSE 1 END AS bit) AS HasPicture1,
                         CAST(CASE WHEN Picture2 IS NULL THEN 0 ELSE 1 END AS bit) AS HasPicture2
                  FROM About WITH (NOLOCK) ORDER BY ID",
                null,
                r => new About
                {
                    ID = r["ID"] != DBNull.Value ? Convert.ToByte(r["ID"]) : default,
                    AboutTitle = r["AboutTitle"].Str(),
                    AboutDetails1 = r["AboutDetails1"].Str(),
                    AboutAdress = r["AboutAdress"].Str(),
                    AboutMail = r["AboutMail"].Str(),
                    AboutPhone = r["AboutPhone"].Str(),
                    AboutWebSite = r["AboutWebSite"].Str(),
                    AboutName = r["AboutName"].Str(),
                    AboutDetails2 = r["AboutDetails2"].Str(),
                    IFrameAdress = r["IFrameAdress"].Str(),
                    HasPicture1 = Convert.ToBoolean(r["HasPicture1"]),
                    HasPicture2 = Convert.ToBoolean(r["HasPicture2"])
                },
                CommandType.Text);
            return list.FirstOrDefault() ?? new About();
        });

        public string? AboutPictureUrl(About about, int n)
            => (n == 1 ? about.HasPicture1 : about.HasPicture2) ? $"/img/about/{n}?v={V}" : null;

        public Task<SocialMedia> GetSocialAsync() => Cached("home:social", DataTtl, async () =>
        {
            List<SocialMedia> list = await SQLCrud.ExecuteModelListAsync("SocialMediaGet", null, r => new SocialMedia
            {
                ID = Convert.ToByte(r["ID"]),
                FacebookLink = r["FacebookLink"].Str(),
                GithubLink = r["GithubLink"].Str(),
                InstagramLink = r["InstagramLink"].Str(),
                LinkedinLink = r["LinkedinLink"].Str()
            }, CommandType.StoredProcedure);
            return list.FirstOrDefault() ?? new SocialMedia();
        });

        public Task<List<Projects>> GetActiveProjectsAsync() => Cached("home:projects", DataTtl, async () =>
        {
            List<Projects> list = await SQLCrud.ExecuteModelListAsync(
                @"SELECT ID, ProjectName, ProjectDescription, ProjectGithubLink, ProjectLink, Status,
                         CAST(CASE WHEN ProjectImg IS NULL THEN 0 ELSE 1 END AS bit) AS HasImg
                  FROM Projects WITH (NOLOCK) WHERE Status = 1",
                null,
                r => new Projects
                {
                    ID = Convert.ToByte(r["ID"]),
                    ProjectName = r["ProjectName"].Str(),
                    ProjectDescription = r["ProjectDescription"].Str(),
                    ProjectGithubLink = r["ProjectGithubLink"].Str(),
                    ProjectLink = r["ProjectLink"].Str(),
                    Status = true,
                    ImageUrl = Convert.ToBoolean(r["HasImg"]) ? $"/img/project/{r["ID"]}?v={V}" : string.Empty
                },
                CommandType.Text);
            return list.OrderByDescending(x => x.ID).ToList();
        });

        public Task<List<CertificateModel>> GetActiveCertificatesAsync() => Cached("home:certs", DataTtl, async () =>
        {
            List<CertificateModel> list = await SQLCrud.ExecuteModelListAsync(
                @"SELECT Id, CertificateName, CertificateDescription, UploadDate, IsActive,
                         CAST(CASE WHEN CertificateThumbnail IS NULL THEN 0 ELSE 1 END AS bit) AS HasThumb
                  FROM dbo.Certificates WITH (NOLOCK) WHERE IsActive = 1",
                null,
                r => new CertificateModel
                {
                    Id = Convert.ToInt32(r["Id"]),
                    CertificateName = r["CertificateName"].Str(),
                    CertificateDescription = r["CertificateDescription"].Str(),
                    UploadDate = Convert.ToDateTime(r["UploadDate"]),
                    IsActive = true,
                    ThumbnailUrl = Convert.ToBoolean(r["HasThumb"]) ? $"/img/cert/{r["Id"]}?v={V}" : "/userThema/img/noimage.png"
                },
                CommandType.Text);
            return list.OrderByDescending(x => x.UploadDate).ToList();
        });

        public Task<List<Education>> GetActiveEducationAsync() => Cached("home:education", DataTtl, async () =>
        {
            List<Education> list = await SQLCrud.ExecuteModelListAsync("EducationGet", null, r => new Education
            {
                ID = Convert.ToByte(r["ID"]),
                SchoolName = r["SchoolName"].Str(),
                SectionName = r["SectionName"].Str(),
                Years = r["Years"].Str(),
                Status = r["Status"] != DBNull.Value && Convert.ToBoolean(r["Status"])
            }, CommandType.StoredProcedure);
            return list.Where(e => e.Status).OrderByDescending(e => e.ID).ToList();
        });

        public Task<List<Jobs>> GetActiveJobsAsync() => Cached("home:jobs", DataTtl, async () =>
        {
            List<Jobs> list = await SQLCrud.ExecuteModelListAsync("JobsGet", null, r => new Jobs
            {
                ID = Convert.ToByte(r["ID"]),
                JobName = r["JobName"].Str(),
                JobTitle = r["JobTitle"].Str(),
                JobYears = r["JobYears"].Str(),
                JobAbout = r["JobAbout"].Str(),
                Status = r["Status"] != DBNull.Value && Convert.ToBoolean(r["Status"])
            }, CommandType.StoredProcedure);
            return list.Where(x => x.Status).OrderByDescending(x => x.ID).ToList();
        });

        public Task<List<Skills>> GetActiveSkillsAsync() => Cached("home:skills", DataTtl, async () =>
        {
            List<Skills> list = await SQLCrud.ExecuteModelListAsync("SkillsGet", null, r => new Skills
            {
                ID = Convert.ToByte(r["ID"]),
                SkillName = r["SkillName"].Str(),
                SkillPercent = r["SkillPercent"] == DBNull.Value ? (byte)0 : Convert.ToByte(r["SkillPercent"]),
                Skillcon = r["Skillcon"].Str(),
                Status = r["Status"] != DBNull.Value && Convert.ToBoolean(r["Status"])
            }, CommandType.StoredProcedure);
            return list.Where(s => s.Status).OrderByDescending(s => s.SkillPercent).ThenBy(s => s.SkillName).ToList();
        });

        public Task<bool> HasCvAsync() => Cached("home:hascv", DataTtl, async () =>
            await SQLCrud.ExecuteScalarAsync(
                "SELECT CASE WHEN EXISTS (SELECT 1 FROM MyCV WHERE CV IS NOT NULL AND DATALENGTH(CV) > 0) THEN 1 ELSE 0 END",
                null, 0, CommandType.Text) == 1);

        // ---------- Images ----------

        public record ImageResult(byte[] Data, string ContentType);

        // kind: about (id = 1|2), project, cert. Returns null when not found / inactive.
        // Only found images are cached: caching "not found" would let anyone fill memory by
        // requesting millions of random ids. A miss is a cheap primary-key lookup.
        public async Task<ImageResult?> GetImageAsync(string kind, int id)
        {
            string key = $"img:{kind}:{id}";
            if (_cache.TryGetValue(key, out ImageResult? cached) && cached != null)
                return cached;
            ImageResult? image = await LoadImageAsync(kind, id);
            if (image != null)
            {
                MemoryCacheEntryOptions options = new() { AbsoluteExpirationRelativeToNow = ImageTtl };
                options.AddExpirationToken(SiteCache.CreateToken());
                _cache.Set(key, image, options);
            }
            return image;
        }

        private async Task<ImageResult?> LoadImageAsync(string kind, int id)
        {
            (string sql, int maxWidth) = kind switch
            {
                "about" when id == 1 => ("SELECT TOP 1 Picture1 FROM About WITH (NOLOCK) ORDER BY ID", 900),
                "about" when id == 2 => ("SELECT TOP 1 Picture2 FROM About WITH (NOLOCK) ORDER BY ID", 900),
                "project" => ("SELECT ProjectImg FROM Projects WITH (NOLOCK) WHERE ID = @Id AND Status = 1", 800),
                // Admin panel: inactive projects too. Only reachable through the [Authorize] AdminProjects controller.
                "project-admin" => ("SELECT ProjectImg FROM Projects WHERE ID = @Id", 800),
                "cert" => ("SELECT CertificateThumbnail FROM dbo.Certificates WITH (NOLOCK) WHERE Id = @Id AND IsActive = 1", 1000),
                _ => (string.Empty, 0)
            };
            if (sql.Length == 0) return null;
            List<SqlParameter>? p = sql.Contains("@Id") ? new() { new SqlParameter("@Id", id) } : null;
            List<byte[]?> rows = await SQLCrud.ExecuteModelListAsync<byte[]?>(sql, p, r => r[0] as byte[], CommandType.Text);
            byte[]? original = rows.FirstOrDefault();
            if (original == null || original.Length == 0) return null;
            return ResizeImage(original, maxWidth);
        }

        // Downscale to maxWidth and re-encode (JPEG q80, PNG if the image has transparency).
        // Falls back to the original bytes on non-Windows hosts or when decoding fails.
        private static ImageResult ResizeImage(byte[] src, int maxWidth)
        {
            string originalType = FileSignature.IsImage(src) && src[0] == 0x89 ? "image/png"
                                : src[0] == 0x47 ? "image/gif"
                                : src[0] == 0x52 ? "image/webp" : "image/jpeg";
            if (!OperatingSystem.IsWindowsVersionAtLeast(6, 1) || originalType is "image/gif" or "image/webp")
                return new ImageResult(src, originalType);
            try
            {
                using MemoryStream input = new(src);
                using Image img = Image.FromStream(input);
                ApplyExifOrientation(img);
                // Screenshots are often 32-bit PNGs without a single transparent pixel: treat those as opaque (JPEG).
                bool hasAlpha = Image.IsAlphaPixelFormat(img.PixelFormat) && img is Bitmap b && HasTransparentPixel(b);
                int width = Math.Min(maxWidth, img.Width);
                int height = (int)Math.Round(img.Height * (width / (double)img.Width));
                using Bitmap bmp = new(width, height, hasAlpha ? PixelFormat.Format32bppArgb : PixelFormat.Format24bppRgb);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.CompositingQuality = CompositingQuality.HighQuality;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    if (!hasAlpha) g.Clear(Color.White);
                    g.DrawImage(img, 0, 0, width, height);
                }
                using MemoryStream output = new();
                if (hasAlpha)
                {
                    bmp.Save(output, ImageFormat.Png);
                }
                else
                {
                    ImageCodecInfo jpeg = GetJpegEncoder();
                    using EncoderParameters ep = new(1);
                    ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 80L);
                    bmp.Save(output, jpeg, ep);
                }
                byte[] resized = output.ToArray();
                // Keep the original if re-encoding did not make it smaller.
                return resized.Length < src.Length
                    ? new ImageResult(resized, hasAlpha ? "image/png" : "image/jpeg")
                    : new ImageResult(src, originalType);
            }
            catch (Exception ex)
            {
                Logging.WriteToFile("Resim küçültülemedi", ex.ToString());
                return new ImageResult(src, originalType);
            }
        }

        [System.Runtime.Versioning.SupportedOSPlatform("windows6.1")]
        private static bool HasTransparentPixel(Bitmap source)
        {
            Rectangle rect = new(0, 0, source.Width, source.Height);
            BitmapData data = source.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                int stride = Math.Abs(data.Stride);
                byte[] row = new byte[stride];
                for (int y = 0; y < data.Height; y++)
                {
                    System.Runtime.InteropServices.Marshal.Copy(data.Scan0 + y * data.Stride, row, 0, stride);
                    for (int x = 3; x < data.Width * 4; x += 4) // BGRA: alpha is every 4th byte
                        if (row[x] < 250) return true;
                }
                return false;
            }
            finally
            {
                source.UnlockBits(data);
            }
        }

        [System.Runtime.Versioning.SupportedOSPlatform("windows6.1")]
        private static ImageCodecInfo GetJpegEncoder()
        {
            Guid jpegId = ImageFormat.Jpeg.Guid;
            foreach (ImageCodecInfo codec in ImageCodecInfo.GetImageEncoders())
                if (codec.FormatID == jpegId) return codec;
            throw new InvalidOperationException("JPEG encoder bulunamadı.");
        }

        // Phone photos store rotation in EXIF; System.Drawing ignores it, browsers don't.
        private static void ApplyExifOrientation(Image img)
        {
            if (!OperatingSystem.IsWindowsVersionAtLeast(6, 1)) return;
            const int OrientationId = 0x0112;
            if (!img.PropertyIdList.Contains(OrientationId)) return;
            PropertyItem? prop = img.GetPropertyItem(OrientationId);
            if (prop?.Value == null || prop.Value.Length == 0) return;
            RotateFlipType flip = prop.Value[0] switch
            {
                2 => RotateFlipType.RotateNoneFlipX,
                3 => RotateFlipType.Rotate180FlipNone,
                4 => RotateFlipType.Rotate180FlipX,
                5 => RotateFlipType.Rotate90FlipX,
                6 => RotateFlipType.Rotate90FlipNone,
                7 => RotateFlipType.Rotate270FlipX,
                8 => RotateFlipType.Rotate270FlipNone,
                _ => RotateFlipType.RotateNoneFlipNone
            };
            if (flip != RotateFlipType.RotateNoneFlipNone) img.RotateFlip(flip);
        }
    }
}
