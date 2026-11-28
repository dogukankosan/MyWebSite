namespace MyWebSite.Models
{
    public sealed class FileListItem
    {
        public int Id { get; set; }
        public string PackageKey { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public string ArchiveType { get; set; } = string.Empty;
        public string FileNameOriginal { get; set; } = string.Empty;
        public string FileNameStored { get; set; } = string.Empty;
        public string RelativePath { get; set; } = string.Empty;
        public long FileSizeBytes { get; set; }
        public string Sha256 { get; set; } = string.Empty;
        public DateTime UploadUtc { get; set; }
        public DateTime LastModifiedUtc { get; set; }
        public bool IsActive { get; set; }
        public int DownloadCount { get; set; }
    }
    public sealed class FileDetails
    {
        public int Id { get; set; }
        public string PackageKey { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public string ArchiveType { get; set; } = string.Empty;
        public string FileNameOriginal { get; set; } = string.Empty;
        public string FileNameStored { get; set; } = string.Empty;
        public string RelativePath { get; set; } = string.Empty;
        public long FileSizeBytes { get; set; }
        public string Sha256 { get; set; } = string.Empty;
        public DateTime UploadUtc { get; set; }
        public DateTime LastModifiedUtc { get; set; }
        public bool IsActive { get; set; }
        public int DownloadCount { get; set; }
        public string DownloadPasswordHash { get; set; } = string.Empty;
    }
    public sealed class FileUploadVm
    {
        public string PackageKey { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public IFormFile? Archive { get; set; }
        public string DownloadPasswordPlain { get; set; } = string.Empty;
    }
    public sealed class DownloadPromptVm
    {
        public int Id { get; set; }
        public string PackageKey { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public string FileNameStored { get; set; } = string.Empty;
        public string ArchiveType { get; set; } = string.Empty;
    }
}