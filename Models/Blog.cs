namespace MyWebSite.Models
{
    public class BlogTagItem
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public int PostCount { get; set; }
    }

    public class BlogCategoryItem
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
        public int PostCount { get; set; }
    }

    // Admin category form.
    public class BlogCategoryForm
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Slug { get; set; }
        public string? Description { get; set; }
        public int SortOrder { get; set; }
    }

    // List/card data: no Markdown/HTML content.
    public class BlogPostListItem
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public string Summary { get; set; } = string.Empty;
        public int? CoverMediaId { get; set; }
        public short ReadingMinutes { get; set; }
        public bool IsActive { get; set; }
        public int ViewCount { get; set; }
        public int LikeCount { get; set; }
        public DateTime CreatedUtc { get; set; }
        public DateTime UpdatedUtc { get; set; }
        public DateTime? PublishedUtc { get; set; }
        public List<BlogTagItem> Tags { get; set; } = new();
        public int? CategoryId { get; set; }
        public string? CategoryName { get; set; }
        public string? CategorySlug { get; set; }
        public bool CategoryIsActive { get; set; } = true;

        // Shown on the site: the post is active and its category (if any) is active.
        public bool IsVisible => IsActive && CategoryIsActive;

        // Admin list only.
        public int CommentCount { get; set; }
        public int PendingCommentCount { get; set; }

        public DateTime DisplayDateUtc => PublishedUtc ?? CreatedUtc;
    }

    public class BlogTocItem
    {
        public int Level { get; set; }
        public string Id { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
    }

    public class BlogMediaItem
    {
        public int Id { get; set; }
        public int? PostId { get; set; }
        public byte Kind { get; set; }
        public string FileName { get; set; } = string.Empty;
        public int SizeBytes { get; set; }
        public int DownloadCount { get; set; }
        public DateTime CreatedUtc { get; set; }

        public bool IsImage => Kind == BlogMediaKind.Image;
        public string Url => IsImage ? $"/img/blog/{Id}" : $"/Blog/dosya/{Id}";
    }

    public static class BlogMediaKind
    {
        public const byte Image = 1;
        public const byte File = 2;
    }

    public class BlogCommentItem
    {
        public int Id { get; set; }
        public int PostId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public bool IsApproved { get; set; }
        public DateTime CreatedUtc { get; set; }

        // Admin list only.
        public string PostTitle { get; set; } = string.Empty;
        public string PostSlug { get; set; } = string.Empty;
        public string IPAdress { get; set; } = string.Empty;
        public string UserGeo { get; set; } = string.Empty;
        public string UserInfo { get; set; } = string.Empty;
    }

    // Cached post page data (counts are read live, see BlogDataService.GetStatsAsync).
    public class BlogPostDetail : BlogPostListItem
    {
        public string ContentHtml { get; set; } = string.Empty;
        public int WordCount { get; set; }
        public List<BlogTocItem> Toc { get; set; } = new();
        public List<BlogMediaItem> Files { get; set; } = new();
        public List<BlogCommentItem> Comments { get; set; } = new();
        public BlogPostListItem? Previous { get; set; }
        public BlogPostListItem? Next { get; set; }
        public List<BlogPostListItem> Related { get; set; } = new();
    }

    public class BlogPostStats
    {
        public int ViewCount { get; set; }
        public int LikeCount { get; set; }
        public bool LikedByMe { get; set; }
    }

    // Admin add/edit form.
    public class BlogPostForm
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Slug { get; set; }
        public string Summary { get; set; } = string.Empty;
        public string ContentMarkdown { get; set; } = string.Empty;
        public string? Tags { get; set; }
        public int? CoverMediaId { get; set; }
        public int? CategoryId { get; set; }
        public bool IsActive { get; set; }
    }

    // Admin edit page.
    public class BlogPostEditViewModel
    {
        public BlogPostForm Form { get; set; } = new();
        public List<BlogMediaItem> Media { get; set; } = new();
        public List<string> AllTags { get; set; } = new();
        public List<BlogCategoryItem> Categories { get; set; } = new();
        public int ViewCount { get; set; }
        public int LikeCount { get; set; }
        public DateTime? PublishedUtc { get; set; }
    }

    // Public comment form.
    public class BlogCommentForm
    {
        public string Name { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
    }

    // Public list page.
    public class BlogListViewModel
    {
        public List<BlogPostListItem> Posts { get; set; } = new();
        public List<BlogTagItem> Tags { get; set; } = new();
        public BlogTagItem? CurrentTag { get; set; }
        public List<BlogCategoryItem> Categories { get; set; } = new();
        public BlogCategoryItem? CurrentCategory { get; set; }
        public string? Query { get; set; }
        public int Page { get; set; } = 1;
        public int TotalPages { get; set; } = 1;
        public int TotalCount { get; set; }
        public bool HasAnyPost { get; set; }
    }

    public class BlogPostViewModel
    {
        public BlogPostDetail Post { get; set; } = new();
        public BlogPostStats Stats { get; set; } = new();
    }
}
