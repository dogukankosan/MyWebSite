namespace MyWebSite.Models
{
    public class Jobs
    {
        public byte ID { get; set; }            
        public string JobName { get; set; } = string.Empty;
        public string JobTitle { get; set; } = string.Empty;
        public string JobYears { get; set; } = string.Empty;
        public string JobAbout { get; set; } = string.Empty;
        public bool Status { get; set; }       
    }
}