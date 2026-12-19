using MyWebSite.Models;
using System.Security.Cryptography;

namespace MyWebSite.Classes
{
    // Validation for blog uploads (admin only). Images are re-encoded / shrunk; files are kept as-is but must be on an
    // allow-list and their content must match the extension (magic number, or plain text for code/text files).
    public static class BlogUpload
    {
        public const int MaxBytes = 10 * 1024 * 1024;
        public const int ImageMaxWidth = 1600;

        private static readonly HashSet<string> TextExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".txt", ".sql", ".cs", ".json", ".xml", ".csv", ".ps1", ".psm1", ".md", ".log", ".config",
            ".yml", ".yaml", ".ini", ".bat", ".cmd", ".sh", ".js", ".ts", ".css", ".html", ".cshtml", ".vb", ".py"
        };

        private static readonly Dictionary<string, Func<byte[], bool>> BinaryExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            [".zip"] = IsZip, [".docx"] = IsZip, [".xlsx"] = IsZip, [".pptx"] = IsZip, [".nupkg"] = IsZip,
            [".rar"] = b => StartsWith(b, 0x52, 0x61, 0x72, 0x21, 0x1A, 0x07),
            [".7z"] = b => StartsWith(b, 0x37, 0x7A, 0xBC, 0xAF, 0x27, 0x1C),
            [".gz"] = b => StartsWith(b, 0x1F, 0x8B), [".tgz"] = b => StartsWith(b, 0x1F, 0x8B),
            [".pdf"] = b => FileSignature.IsPdf(b),
            [".bak"] = _ => true // SQL Server backups have no reliable magic number; served as an attachment only.
        };

        public static string AllowedFileExtensions => string.Join(", ", TextExtensions.Concat(BinaryExtensions.Keys).OrderBy(x => x));

        private static bool IsZip(byte[] b) => StartsWith(b, 0x50, 0x4B, 0x03, 0x04) || StartsWith(b, 0x50, 0x4B, 0x05, 0x06);

        private static bool StartsWith(byte[] b, params byte[] sig) => b.Length >= sig.Length && b.AsSpan(0, sig.Length).SequenceEqual(sig);

        // UTF-8/ANSI text: no NUL bytes in the first 8 KB (UTF-16 files are rejected; save them as UTF-8).
        private static bool LooksLikeText(byte[] b) => Array.IndexOf(b, (byte)0, 0, Math.Min(b.Length, 8192)) < 0;

        public sealed record Prepared(byte Kind, string FileName, string ContentType, byte[] Data, string Sha256);

        // Returns (prepared, null) or (null, error message).
        public static async Task<(Prepared? File, string? Error)> PrepareAsync(IFormFile? upload, byte kind)
        {
            if (upload == null || upload.Length == 0) return (null, "Dosya seçilmedi.");
            if (upload.Length > MaxBytes) return (null, $"Dosya en fazla {MaxBytes / 1024 / 1024} MB olabilir.");
            string fileName = SafeFileName(upload.FileName);
            byte[] data;
            await using (MemoryStream ms = new())
            {
                await upload.CopyToAsync(ms);
                data = ms.ToArray();
            }

            if (kind == BlogMediaKind.Image)
            {
                if (!FileSignature.IsImage(data)) return (null, "Yalnızca JPG, PNG, GIF veya WebP resim yüklenebilir.");
                (byte[] shrunk, string type) = MediaOptimizer.ShrinkImage(data, ImageMaxWidth);
                string ext = type switch { "image/png" => ".png", "image/gif" => ".gif", "image/webp" => ".webp", _ => ".jpg" };
                fileName = Path.ChangeExtension(fileName, ext);
                return (new Prepared(kind, fileName, type, shrunk, Hash(shrunk)), null);
            }

            string extension = Path.GetExtension(fileName);
            bool ok = TextExtensions.Contains(extension) ? LooksLikeText(data)
                    : BinaryExtensions.TryGetValue(extension, out Func<byte[], bool>? check) && check(data);
            if (!ok)
                return (null, BinaryExtensions.ContainsKey(extension) || TextExtensions.Contains(extension)
                    ? "Dosya içeriği uzantısıyla uyuşmuyor."
                    : $"Bu dosya türüne izin verilmiyor. İzin verilenler: {AllowedFileExtensions}");
            // Always served as an attachment with application/octet-stream (never rendered by the browser).
            return (new Prepared(kind, fileName, "application/octet-stream", data, Hash(data)), null);
        }

        private static string Hash(byte[] data) => Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();

        public static string SafeFileName(string? name)
        {
            string file = Path.GetFileName(name ?? string.Empty);
            foreach (char c in Path.GetInvalidFileNameChars()) file = file.Replace(c, '_');
            file = file.Replace('"', '_').Replace('\'', '_').Trim(' ', '.');
            if (file.Length == 0) file = "dosya";
            if (file.Length > 180)
            {
                string ext = Path.GetExtension(file);
                file = file[..(180 - ext.Length)] + ext;
            }
            return file;
        }
    }
}
