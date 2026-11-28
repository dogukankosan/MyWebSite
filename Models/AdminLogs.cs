namespace MyWebSite.Models
{
    public class AdminLogs
    {
        public int ID { get; set; }
        public string IPAdress { get; set; } = string.Empty;
        public string UserGeo { get; set; } = string.Empty;
        public string UserInfo { get; set; } = string.Empty;
        public DateTime CreateDate { get; set; }
    }
}