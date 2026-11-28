namespace MyWebSite.Models
{
    public class Education
    {
        public byte ID { get; set; }
        public string SchoolName { get; set; } = string.Empty;
        public string SectionName { get; set; } = string.Empty;
        public string Years { get; set; } = string.Empty;
        public bool Status { get; set; } 
    }
}