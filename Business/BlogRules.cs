namespace MyWebSite.Business
{
    // Single source for blog form rules: the FluentValidation validators, the HTML attributes
    // (required/minlength/maxlength/min/max/data-*) and form-rules.js all read these values,
    // and they match the column sizes in Database/2026-12-19_Blog.sql.
    public static class BlogRules
    {
        // ---------- Post (dbo.BlogPost / dbo.BlogTag) ----------
        public const int TitleMin = 3, TitleMax = 150;            // nvarchar(150)
        public const int SlugMax = 120;                           // varchar(120)
        public const int SummaryMin = 20, SummaryMax = 300;       // nvarchar(300)
        public const int ContentMax = 1_000_000;
        public const int TagMax = 50, TagCountMax = 10;           // BlogTag.Name nvarchar(50)
        public const int TagsFieldMax = 600;

        public static readonly string TitleRequired = "Başlık boş bırakılamaz.";
        public static readonly string TitleLength = $"Başlık {TitleMin} ile {TitleMax} karakter arasında olmalıdır.";
        public static readonly string SlugLength = $"Adres (slug) en fazla {SlugMax} karakter olabilir.";
        public static readonly string SummaryRequired = "Özet boş bırakılamaz (arama sonuçlarında açıklama olarak görünür).";
        public static readonly string SummaryLength = $"Özet {SummaryMin} ile {SummaryMax} karakter arasında olmalıdır (ideal: 120-160).";
        public static readonly string ContentRequired = "Yazı içeriği boş bırakılamaz.";
        public static readonly string ContentLength = "Yazı içeriği çok uzun.";
        public static readonly string TagsLength = "Etiket alanı çok uzun.";
        public static readonly string TagCount = $"En fazla {TagCountMax} etiket eklenebilir.";
        public static readonly string TagLength = $"Her etiket en fazla {TagMax} karakter olabilir.";
        public static readonly string CategoryInvalid = "Geçerli bir kategori seçin.";
        public static readonly string CategoryNotFound = "Seçilen kategori bulunamadı. Sayfayı yenileyip tekrar seçin.";

        // ---------- Category (dbo.BlogCategory) ----------
        public const int CategoryNameMin = 2, CategoryNameMax = 60;   // nvarchar(60)
        public const int CategorySlugMax = 70;                        // varchar(70)
        public const int CategoryDescriptionMax = 300;                // nvarchar(300)
        public const int CategorySortMin = 0, CategorySortMax = 9999; // smallint + CHECK

        public static readonly string CategoryNameRequired = "Kategori adı boş bırakılamaz.";
        public static readonly string CategoryNameLength = $"Kategori adı {CategoryNameMin} ile {CategoryNameMax} karakter arasında olmalıdır.";
        public static readonly string CategoryNameTaken = "Bu isimde bir kategori zaten var.";
        public static readonly string CategorySlugLength = $"Adres en fazla {CategorySlugMax} karakter olabilir.";
        public static readonly string CategoryDescriptionLength = $"Açıklama en fazla {CategoryDescriptionMax} karakter olabilir.";
        public static readonly string CategorySortRange = $"Sıra {CategorySortMin} ile {CategorySortMax} arasında bir tam sayı olmalıdır.";

        // ---------- Comment (dbo.BlogComment) ----------
        public const int CommentNameMin = 2, CommentNameMax = 75;     // nvarchar(75)
        public const int CommentBodyMin = 3, CommentBodyMax = 2000;   // nvarchar(2000)
        // Same rule as the contact form: any Unicode letter plus space, hyphen, apostrophe and dot (JS: RegExp with the 'u' flag).
        public const string CommentNamePattern = @"^\p{L}[\p{L}\s'’.\-]*$";

        public static readonly string CommentNameRequired = "İsminiz boş geçilemez.";
        public static readonly string CommentNameLength = $"İsim {CommentNameMin} ile {CommentNameMax} karakter arasında olmalıdır.";
        public static readonly string CommentNamePatternMessage = "İsim yalnızca harf, boşluk, tire, kesme işareti ve noktadan oluşabilir.";
        public static readonly string CommentBodyRequired = "Yorum boş geçilemez.";
        public static readonly string CommentBodyLength = $"Yorum {CommentBodyMin} ile {CommentBodyMax} karakter arasında olmalıdır.";

        // Tags field: comma/semicolon separated, trimmed, empty items ignored (same split as form-rules.js and BlogMarkdown.ParseTags).
        public static string[] SplitTags(string? tags)
            => (tags ?? string.Empty).Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}
