namespace MyWebSite.Models
{
    public class AdminDashboardViewModel
    {
        public int ContactCount { get; set; }
        public int WebLogCount { get; set; }
        public int AdminLoginErrorCount { get; set; }
        public int ProjectCount { get; set; }
        public int SkillsCount { get; set; }
        public int AdminLogsCount { get; set; }
        public int EducationCount { get; set; }
        public int FileDownloadCount { get; set; }
        public int CvDownloadCount { get; set; }
        public int CertificatesCount { get; set; }
        public int CertificateDownloadCount { get; set; }
        public int JobsCount { get; set; }
        public int[] ContactMonthlyCounts { get; set; } = new int[12];
        public int[] WebLogMonthlyCounts { get; set; } = new int[12];
        public BlogDashboardTotals Blog { get; set; } = new();
        public List<BlogDashboardPost> BlogTopPosts { get; set; } = new();
    }

    public class BlogDashboardTotals
    {
        public int PostCount { get; set; }
        public int VisiblePostCount { get; set; }
        public int DraftPostCount { get; set; }
        public long ViewCount { get; set; }
        public long LikeCount { get; set; }
        public int ApprovedCommentCount { get; set; }
        public int PendingCommentCount { get; set; }
        public long FileDownloadCount { get; set; }
        public int ActiveCategoryCount { get; set; }
    }

    public class BlogDashboardPost
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public int ViewCount { get; set; }
        public int LikeCount { get; set; }
        public int CommentCount { get; set; }
        public int DownloadCount { get; set; }
        public DateTime? PublishedUtc { get; set; }
        public string? CategoryName { get; set; }
        public bool IsVisible { get; set; }
    }
}