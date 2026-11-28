namespace MyWebSite.Models
{
    public class SocialMedia
    {
        public byte ID { get; set; }
        public string FacebookLink { get; set; } = string.Empty;
        public string GithubLink { get; set; } = string.Empty;
        public string InstagramLink { get; set; } = string.Empty;
        public string LinkedinLink { get; set; } = string.Empty;
    }
}