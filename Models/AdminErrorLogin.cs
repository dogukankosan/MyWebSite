namespace MyWebSite.Models
{
    public class AdminErrorLogin
    {
        public int ID { get; set; }
        public string IPAdress { get; set; } = string.Empty;
        public string Geo { get; set; } = string.Empty;
        public string UserInfo { get; set; } = string.Empty;
        public DateTime CreateDate { get; set; }
    }
}