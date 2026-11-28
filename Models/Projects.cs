namespace MyWebSite.Models
{
    public class Projects
    {
        public byte ID { get; set; }
        public string ProjectName { get; set; } = string.Empty;
        public string ProjectDescription { get; set; } = string.Empty;
        public IFormFile? ProjectImg { get; set; }
        public string Base64Pictures { get; set; } = string.Empty;
        public string ProjectGithubLink { get; set; } = string.Empty;
        public string ProjectLink { get; set; } = string.Empty;
        public bool Status { get; set; } = true;
        // Public site only: cached, resized image URL (/img/project/{id}).
        public string ImageUrl { get; set; } = string.Empty;
    }
}