namespace MyWebSite.Models
{
    public class DownloadLogItem
    {
        public int Id { get; set; }
        public int FileId { get; set; }
        public string PackageKey { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public string FileNameStored { get; set; } = string.Empty;
        public DateTime DownloadUtc { get; set; }
        public string ClientIp { get; set; } = string.Empty;
        public string? UserAgent { get; set; }
        public int DownloadIndex { get; set; }
        public string? City { get; set; }  
    }
}