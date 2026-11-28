namespace MyWebSite.Models
{
    public class Contacts
    {
        public int ID { get; set; }
        public string ContactName { get; set; } = string.Empty;
        public string ContactMail { get; set; } = string.Empty;
        public string ContactPhone { get; set; } = string.Empty;
        public string ContactSubject { get; set; } = string.Empty;
        public string ContactMessage { get; set; } = string.Empty;
        public DateTime CreateDate { get; set; }
        public string IPAdress { get; set; } = string.Empty;
        public string UserGeo { get; set; } = string.Empty;
        public string UserInfo { get; set; } = string.Empty;
    }
}