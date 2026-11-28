namespace MyWebSite.Models
{
    public class AdminErrorLog
    {
        public int ID { get; set; }
        public string LogType { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
        public string IPAdress { get; set; } = string.Empty;
        public DateTime CreateDate { get; set; }
    }
}