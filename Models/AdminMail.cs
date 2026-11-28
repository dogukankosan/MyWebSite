namespace MyWebSite.Models
{
    public class AdminMail
    {
        public byte ID { get; set; }
        public string MailAdress { get; set; } = string.Empty;
        public string MailPassword { get; set; } = string.Empty;
        public string ServerName { get; set; } = string.Empty;
        public int MailPort { get; set; }
        public bool IsSSL { get; set; }

    }
}