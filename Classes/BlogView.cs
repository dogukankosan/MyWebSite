using System.Net;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;

namespace MyWebSite.Classes
{
    // Small helpers for the blog views.
    public static class BlogView
    {
        // JSON-LD: Turkish letters readable, but <, >, &, ' and " are always escaped (no way to close the <script> tag).
        private static readonly JsonSerializerOptions JsonLdOptions = new()
        {
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        public static string JsonLd(object data) => JsonSerializer.Serialize(data, JsonLdOptions);

        // Comment text: HTML-encoded, line breaks kept.
        public static string CommentHtml(string? text)
            => WebUtility.HtmlEncode(text ?? string.Empty).Replace("\r\n", "\n").Replace("\n", "<br />");

        public static string FileSize(long bytes)
            => bytes >= 1024 * 1024 ? $"{bytes / 1024d / 1024d:0.#} MB" : $"{Math.Max(1, bytes / 1024d):0.#} KB";

        public static string FileIcon(string fileName) => Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".zip" or ".rar" or ".7z" or ".gz" or ".tgz" or ".nupkg" => "bi-file-earmark-zip",
            ".pdf" => "bi-file-earmark-pdf",
            ".sql" or ".bak" => "bi-database",
            ".cs" or ".js" or ".ts" or ".ps1" or ".psm1" or ".py" or ".vb" or ".sh" or ".bat" or ".cmd" or ".cshtml" or ".html" or ".css" => "bi-file-earmark-code",
            ".xlsx" or ".csv" => "bi-file-earmark-spreadsheet",
            ".docx" or ".md" or ".txt" or ".log" => "bi-file-earmark-text",
            _ => "bi-file-earmark"
        };
    }
}
