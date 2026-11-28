namespace MyWebSite.Models
{
    public class Skills
    {
        public byte ID { get; set; }
        public string SkillName { get; set; } = string.Empty;
        public byte SkillPercent { get; set; }
        public string Skillcon { get; set; } = string.Empty;
        public bool Status { get; set; }
    }
}