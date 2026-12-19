using Microsoft.Extensions.Caching.Memory;
using MyWebSite.Models;
using System.Data;
using System.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace MyWebSite.Classes
{
    // Public blog data. Lists and post pages are cached (dropped by SiteCache on any admin write);
    // view/like counts are read live per request (one small indexed query).
    public sealed class BlogDataService
    {
        private static readonly TimeSpan ListTtl = TimeSpan.FromMinutes(2);
        private static readonly TimeSpan PostTtl = TimeSpan.FromMinutes(10);
        private static readonly TimeSpan ViewDedupe = TimeSpan.FromHours(24);
        // Max counted views per IP per hour, all posts together (a bot rotating its User-Agent can't inflate counts).
        private const int MaxViewsPerIpPerHour = 30;
        public const int PageSize = 9;

        // Search text without case and Turkish letter differences: "isik", "IŞIK" and "ışık" match each other,
        // so do "ISTANBUL" / "İstanbul" and "sorgulari" / "sorguları" (visitors often type without Turkish letters).
        internal static string FoldForSearch(string text)
        {
            System.Text.StringBuilder sb = new(text.Length);
            foreach (char c in text.Normalize(System.Text.NormalizationForm.FormD))
            {
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.NonSpacingMark) continue;
                sb.Append(c switch { 'ı' or 'I' => 'i', _ => char.ToLowerInvariant(c) });
            }
            return sb.ToString();
        }
        // Tag pages with fewer posts are thin content: noindex and left out of the sitemap (still reachable by links).
        public const int TagIndexMinPosts = 2;

        private readonly IMemoryCache _cache;
        private readonly byte[] _visitorKey;

        public BlogDataService(IMemoryCache cache, IConfiguration configuration)
        {
            _cache = cache;
            // Key for visitor hashes (likes / view dedupe). Derived from the server's secret so hashes cannot be
            // reversed by trying every IP; falls back to the machine name when the secret is not configured.
            string secret = configuration["Encryption:Key"] ?? Environment.MachineName;
            _visitorKey = SHA256.HashData(Encoding.UTF8.GetBytes("MyWebSite.BlogVisitor|" + secret));
        }

        private Task<T> Cached<T>(string key, TimeSpan ttl, Func<Task<T>> factory)
            => _cache.GetOrCreateAsync(key, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = ttl;
                entry.AddExpirationToken(SiteCache.CreateToken());
                return factory();
            })!;

        // ---------- Visitors ----------

        public byte[] VisitorHash(string? ip, string? userAgent)
            => HMACSHA256.HashData(_visitorKey, Encoding.UTF8.GetBytes($"{ip}|{userAgent}"));

        private static readonly Regex BotRegex = new(
            @"bot|crawl|spider|slurp|fetch|preview|scan|monitor|headless|lighthouse|pagespeed|curl|wget|python|java/|go-http|okhttp|axios|httpclient|facebookexternalhit|whatsapp|telegram|discord|semrush|ahrefs|mj12|dotbot|petalbot|bytespider|gptbot|claudebot|ccbot",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static bool IsBot(string? userAgent) => string.IsNullOrWhiteSpace(userAgent) || BotRegex.IsMatch(userAgent);

        private sealed class Counter { public int Value; }

        // True when this view should be counted: a real browser page load (not a bot, not a prefetch),
        // not seen from this visitor in the last 24 hours, and the IP is under its hourly limit.
        public bool ShouldCountView(int postId, byte[] visitorHash, string? userAgent, string? ip, bool browserRequest)
        {
            if (!browserRequest || IsBot(userAgent)) return false;
            string key = $"blogview:{postId}:{Convert.ToHexString(visitorHash)}";
            if (_cache.TryGetValue(key, out _)) return false;

            // Keyed by the IP's HMAC, so raw IPs are not kept in memory either.
            string ipKey = "blogviewip:" + Convert.ToHexString(VisitorHash(ip, null));
            Counter counter = _cache.GetOrCreate(ipKey, e => { e.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1); return new Counter(); })!;
            if (Interlocked.Increment(ref counter.Value) > MaxViewsPerIpPerHour) return false;

            _cache.Set(key, true, ViewDedupe);
            return true;
        }

        // ---------- Lists ----------

        // All published posts (newest first), with tags. Small enough to filter/page in memory.
        public Task<List<BlogPostListItem>> GetPublishedAsync() => Cached("blog:published", ListTtl, async () =>
        {
            List<BlogPostListItem> posts = await SQLCrud.ExecuteModelListAsync(
                $@"SELECT {ListColumns}
                  FROM dbo.BlogPost p LEFT JOIN dbo.BlogCategory c ON c.Id = p.CategoryId
                  WHERE {VisibleFilter}
                  ORDER BY p.PublishedUtc DESC, p.Id DESC",
                null, MapListItem, CommandType.Text);
            if (posts.Count == 0) return posts;

            List<(int PostId, BlogTagItem Tag)> tags = await SQLCrud.ExecuteModelListAsync(
                $@"SELECT pt.PostId, t.Id, t.Name, t.Slug
                  FROM dbo.BlogPostTag pt
                  JOIN dbo.BlogTag t ON t.Id = pt.TagId
                  JOIN dbo.BlogPost p ON p.Id = pt.PostId AND {VisibleFilter}
                  ORDER BY t.Name",
                null,
                r => (Convert.ToInt32(r["PostId"]), new BlogTagItem { Id = Convert.ToInt32(r["Id"]), Name = r["Name"].Str(), Slug = r["Slug"].Str() }),
                CommandType.Text);
            ILookup<int, BlogTagItem> byPost = tags.ToLookup(t => t.PostId, t => t.Tag);
            foreach (BlogPostListItem p in posts) p.Tags = byPost[p.Id].ToList();
            return posts;
        });

        // Columns read by FillListItem (BlogPost p LEFT JOIN BlogCategory c).
        internal const string ListColumns =
            @"p.Id, p.Title, p.Slug, p.Summary, p.CoverMediaId, p.ReadingMinutes, p.IsActive, p.ViewCount, p.LikeCount,
              p.CreatedUtc, p.UpdatedUtc, p.PublishedUtc, p.CategoryId, c.Name AS CategoryName, c.Slug AS CategorySlug,
              CAST(ISNULL(c.IsActive, 1) AS bit) AS CategoryIsActive";

        // A post is on the site when it is active and its category (if any) is active. Same rule in the
        // BlogViewAdd / BlogLikeToggle / BlogCommentAdd procedures. Needs the post aliased as p.
        internal const string VisibleFilter =
            "p.IsActive = 1 AND NOT EXISTS (SELECT 1 FROM dbo.BlogCategory vc WHERE vc.Id = p.CategoryId AND vc.IsActive = 0)";

        // All categories in admin order (also the empty ones; the public pages show only those with posts).
        public Task<List<BlogCategoryItem>> GetAllCategoriesAsync() => Cached("blog:categories", ListTtl, () =>
            SQLCrud.ExecuteModelListAsync(
                "SELECT Id, Name, Slug, Description, SortOrder, IsActive FROM dbo.BlogCategory ORDER BY SortOrder, Name",
                null, MapCategory, CommandType.Text));

        // Active categories with their published post counts (inactive ones don't exist for the public site).
        public async Task<List<BlogCategoryItem>> GetCategoriesAsync()
        {
            List<BlogPostListItem> posts = await GetPublishedAsync();
            Dictionary<int, int> counts = posts.Where(p => p.CategoryId != null).GroupBy(p => p.CategoryId!.Value).ToDictionary(g => g.Key, g => g.Count());
            return (await GetAllCategoriesAsync())
                .Where(c => c.IsActive)
                .Select(c => new BlogCategoryItem { Id = c.Id, Name = c.Name, Slug = c.Slug, Description = c.Description, SortOrder = c.SortOrder, PostCount = counts.GetValueOrDefault(c.Id) })
                .ToList();
        }

        internal static BlogCategoryItem MapCategory(SqlDataReader r) => new()
        {
            Id = Convert.ToInt32(r["Id"]),
            Name = r["Name"].Str(),
            Slug = r["Slug"].Str(),
            Description = r["Description"] == DBNull.Value ? null : r["Description"].Str(),
            SortOrder = Convert.ToInt32(r["SortOrder"]),
            IsActive = Convert.ToBoolean(r["IsActive"])
        };

        // Tags used by published posts, most used first.
        public async Task<List<BlogTagItem>> GetTagsAsync()
        {
            List<BlogPostListItem> posts = await GetPublishedAsync();
            return posts.SelectMany(p => p.Tags)
                .GroupBy(t => t.Slug)
                .Select(g => new BlogTagItem { Id = g.First().Id, Name = g.First().Name, Slug = g.Key, PostCount = g.Count() })
                .OrderByDescending(t => t.PostCount).ThenBy(t => t.Name, StringComparer.Create(new System.Globalization.CultureInfo("tr-TR"), true))
                .ToList();
        }

        public async Task<BlogListViewModel> GetListAsync(string? tagSlug, string? categorySlug, string? query, int page)
        {
            List<BlogPostListItem> all = await GetPublishedAsync();
            List<BlogCategoryItem> categories = await GetCategoriesAsync();
            BlogListViewModel vm = new()
            {
                HasAnyPost = all.Count > 0,
                Tags = await GetTagsAsync(),
                Categories = categories.Where(c => c.PostCount > 0).ToList()
            };
            IEnumerable<BlogPostListItem> filtered = all;
            if (!string.IsNullOrEmpty(categorySlug))
            {
                vm.CurrentCategory = categories.FirstOrDefault(c => c.Slug == categorySlug);
                filtered = filtered.Where(p => p.CategorySlug == categorySlug);
            }
            if (!string.IsNullOrEmpty(tagSlug))
            {
                vm.CurrentTag = vm.Tags.FirstOrDefault(t => t.Slug == tagSlug);
                filtered = filtered.Where(p => p.Tags.Any(t => t.Slug == tagSlug));
            }
            query = query?.Trim();
            if (!string.IsNullOrEmpty(query))
            {
                if (query.Length > 100) query = query[..100];
                vm.Query = query;
                string[] terms = FoldForSearch(query).Split(' ', StringSplitOptions.RemoveEmptyEntries);
                filtered = filtered.Where(p =>
                {
                    string hay = FoldForSearch($"{p.Title} {p.Summary} {p.CategoryName} {string.Join(' ', p.Tags.Select(t => t.Name))}");
                    return terms.All(term => hay.Contains(term, StringComparison.Ordinal));
                });
            }
            List<BlogPostListItem> list = filtered.ToList();
            vm.TotalCount = list.Count;
            vm.TotalPages = Math.Max(1, (int)Math.Ceiling(list.Count / (double)PageSize));
            vm.Page = Math.Clamp(page, 1, vm.TotalPages);
            vm.Posts = list.Skip((vm.Page - 1) * PageSize).Take(PageSize).ToList();
            return vm;
        }

        // ---------- Post page ----------

        // Only found posts are cached: caching "not found" would let anyone fill memory with random slugs.
        public async Task<BlogPostDetail?> GetPostAsync(string slug)
        {
            string key = $"blog:post:{slug}";
            if (_cache.TryGetValue(key, out BlogPostDetail? cached) && cached != null) return cached;
            BlogPostDetail? post = await LoadPostAsync(slug);
            if (post != null)
            {
                MemoryCacheEntryOptions options = new() { AbsoluteExpirationRelativeToNow = PostTtl };
                options.AddExpirationToken(SiteCache.CreateToken());
                _cache.Set(key, post, options);
            }
            return post;
        }

        private async Task<BlogPostDetail?> LoadPostAsync(string slug)
        {
            List<BlogPostDetail> rows = await SQLCrud.ExecuteModelListAsync(
                $@"SELECT {ListColumns}, p.ContentHtml, p.ContentMarkdown
                  FROM dbo.BlogPost p LEFT JOIN dbo.BlogCategory c ON c.Id = p.CategoryId
                  WHERE p.Slug = @Slug AND {VisibleFilter}",
                new List<SqlParameter> { new("@Slug", SqlDbType.VarChar, Business.BlogRules.SlugMax) { Value = slug } },
                r =>
                {
                    BlogPostDetail d = new();
                    FillListItem(d, r);
                    d.ContentHtml = r["ContentHtml"].Str();
                    // TOC and word count come from the Markdown (cheap; the page itself is cached).
                    BlogMarkdown.Result md = BlogMarkdown.Render(r["ContentMarkdown"].Str());
                    d.Toc = md.Toc;
                    d.WordCount = md.WordCount;
                    return d;
                },
                CommandType.Text);
            BlogPostDetail? post = rows.FirstOrDefault();
            if (post == null) return null;

            List<BlogPostListItem> published = await GetPublishedAsync();
            int index = published.FindIndex(p => p.Id == post.Id);
            BlogPostListItem? fromList = index >= 0 ? published[index] : null;
            post.Tags = fromList?.Tags ?? new List<BlogTagItem>();
            // Newer = previous in a newest-first list.
            post.Next = index > 0 ? published[index - 1] : null;
            post.Previous = index >= 0 && index < published.Count - 1 ? published[index + 1] : null;
            HashSet<string> tagSlugs = post.Tags.Select(t => t.Slug).ToHashSet();
            post.Related = published
                .Where(p => p.Id != post.Id)
                // Shared tags count double; the same category adds one.
                .Select(p => (Post: p, Score: p.Tags.Count(t => tagSlugs.Contains(t.Slug)) * 2 + (post.CategoryId != null && p.CategoryId == post.CategoryId ? 1 : 0)))
                .Where(x => x.Score > 0)
                .OrderByDescending(x => x.Score).ThenByDescending(x => x.Post.DisplayDateUtc)
                .Take(3).Select(x => x.Post).ToList();

            post.Files = await SQLCrud.ExecuteModelListAsync(
                @"SELECT Id, PostId, Kind, FileName, SizeBytes, DownloadCount, CreatedUtc
                  FROM dbo.BlogMedia WHERE PostId = @Id AND Kind = 2 ORDER BY FileName",
                new List<SqlParameter> { new("@Id", post.Id) }, MapMedia, CommandType.Text);

            post.Comments = await SQLCrud.ExecuteModelListAsync(
                @"SELECT Id, PostId, Name, Body, IsApproved, CreatedUtc
                  FROM dbo.BlogComment WHERE PostId = @Id AND IsApproved = 1 ORDER BY CreatedUtc",
                new List<SqlParameter> { new("@Id", post.Id) },
                r => new BlogCommentItem
                {
                    Id = Convert.ToInt32(r["Id"]),
                    PostId = Convert.ToInt32(r["PostId"]),
                    Name = r["Name"].Str(),
                    Body = r["Body"].Str(),
                    IsApproved = true,
                    CreatedUtc = Convert.ToDateTime(r["CreatedUtc"])
                },
                CommandType.Text);
            return post;
        }

        public async Task<BlogPostStats> GetStatsAsync(int postId, byte[] visitorHash)
        {
            List<BlogPostStats> rows = await SQLCrud.ExecuteModelListAsync(
                @"SELECT ViewCount, LikeCount,
                         CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.BlogLike WHERE PostId = @Id AND VisitorHash = @Hash) THEN 1 ELSE 0 END AS bit) AS Liked
                  FROM dbo.BlogPost WHERE Id = @Id",
                new List<SqlParameter>
                {
                    new("@Id", postId),
                    new("@Hash", SqlDbType.Binary, 32) { Value = visitorHash }
                },
                r => new BlogPostStats
                {
                    ViewCount = Convert.ToInt32(r["ViewCount"]),
                    LikeCount = Convert.ToInt32(r["LikeCount"]),
                    LikedByMe = Convert.ToBoolean(r["Liked"])
                },
                CommandType.Text);
            return rows.FirstOrDefault() ?? new BlogPostStats();
        }

        // ---------- Mapping ----------

        internal static BlogPostListItem MapListItem(SqlDataReader r)
        {
            BlogPostListItem p = new();
            FillListItem(p, r);
            return p;
        }

        internal static void FillListItem(BlogPostListItem p, SqlDataReader r)
        {
            p.Id = Convert.ToInt32(r["Id"]);
            p.Title = r["Title"].Str();
            p.Slug = r["Slug"].Str();
            p.Summary = r["Summary"].Str();
            p.CoverMediaId = r["CoverMediaId"] == DBNull.Value ? null : Convert.ToInt32(r["CoverMediaId"]);
            p.ReadingMinutes = Convert.ToInt16(r["ReadingMinutes"]);
            p.IsActive = Convert.ToBoolean(r["IsActive"]);
            p.ViewCount = Convert.ToInt32(r["ViewCount"]);
            p.LikeCount = Convert.ToInt32(r["LikeCount"]);
            p.CreatedUtc = DateTime.SpecifyKind(Convert.ToDateTime(r["CreatedUtc"]), DateTimeKind.Utc);
            p.UpdatedUtc = DateTime.SpecifyKind(Convert.ToDateTime(r["UpdatedUtc"]), DateTimeKind.Utc);
            p.PublishedUtc = r["PublishedUtc"] == DBNull.Value ? null : DateTime.SpecifyKind(Convert.ToDateTime(r["PublishedUtc"]), DateTimeKind.Utc);
            p.CategoryId = r["CategoryId"] == DBNull.Value ? null : Convert.ToInt32(r["CategoryId"]);
            p.CategoryName = r["CategoryName"] == DBNull.Value ? null : r["CategoryName"].Str();
            p.CategorySlug = r["CategorySlug"] == DBNull.Value ? null : r["CategorySlug"].Str();
            p.CategoryIsActive = Convert.ToBoolean(r["CategoryIsActive"]);
        }

        internal static BlogMediaItem MapMedia(SqlDataReader r) => new()
        {
            Id = Convert.ToInt32(r["Id"]),
            PostId = r["PostId"] == DBNull.Value ? null : Convert.ToInt32(r["PostId"]),
            Kind = Convert.ToByte(r["Kind"]),
            FileName = r["FileName"].Str(),
            SizeBytes = Convert.ToInt32(r["SizeBytes"]),
            DownloadCount = Convert.ToInt32(r["DownloadCount"]),
            CreatedUtc = DateTime.SpecifyKind(Convert.ToDateTime(r["CreatedUtc"]), DateTimeKind.Utc)
        };

        // Turkish local time for display (server culture is tr-TR; DB stores UTC).
        private static readonly TimeZoneInfo TurkeyTz = FindTurkeyTz();
        private static TimeZoneInfo FindTurkeyTz()
        {
            foreach (string id in new[] { "Turkey Standard Time", "Europe/Istanbul" })
                try { return TimeZoneInfo.FindSystemTimeZoneById(id); } catch { }
            return TimeZoneInfo.CreateCustomTimeZone("TRT", TimeSpan.FromHours(3), "TRT", "TRT");
        }
        public static DateTime ToLocal(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), TurkeyTz);
    }
}
