namespace MyWebSite.Models
{
    public class About
    {
        public byte ID { get; set; }
        public IFormFile? Picture1 { get; set; }
        public string AboutTitle { get; set; } = string.Empty;
        public string AboutDetails1 { get; set; } = string.Empty;
        public string AboutAdress { get; set; } = string.Empty;
        public string AboutMail { get; set; } = string.Empty;
        public string AboutPhone { get; set; } = string.Empty;
        public string AboutWebSite { get; set; } = string.Empty;
        public IFormFile? Picture2 { get; set; } 
        public string AboutName { get; set; } = string.Empty;
        public string AboutDetails2 { get; set; } = string.Empty;
        public string IFrameAdress { get; set; } = string.Empty;
        public string? ExistingPicture1 { get; set; }
        public string? ExistingPicture2 { get; set; }
        // Public site only: whether pictures exist (served via /img/about/{n}).
        public bool HasPicture1 { get; set; }
        public bool HasPicture2 { get; set; }
    }
}