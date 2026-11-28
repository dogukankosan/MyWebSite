namespace MyWebSite.Classes
{
    // Magic-number checks; never trust the client-supplied Content-Type or extension alone.
    internal static class FileSignature
    {
        internal static bool IsPdf(ReadOnlySpan<byte> b)
            => b.Length >= 5 && b[0] == 0x25 && b[1] == 0x50 && b[2] == 0x44 && b[3] == 0x46 && b[4] == 0x2D; // "%PDF-"

        private static byte[] ReadHeader(IFormFile file, int count = 16)
        {
            byte[] header = new byte[count];
            using Stream s = file.OpenReadStream();
            int read = 0, n;
            while (read < count && (n = s.Read(header, read, count - read)) > 0) read += n;
            return header[..read];
        }
        internal static bool IsImage(IFormFile? file) => file != null && IsImage(ReadHeader(file));
        internal static bool IsPdf(IFormFile? file) => file != null && IsPdf(ReadHeader(file));

        internal static bool IsImage(ReadOnlySpan<byte> b)
        {
            if (b.Length < 12) return false;
            bool jpeg = b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF;
            bool png = b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47 && b[4] == 0x0D && b[5] == 0x0A && b[6] == 0x1A && b[7] == 0x0A;
            bool gif = b[0] == 0x47 && b[1] == 0x49 && b[2] == 0x46 && b[3] == 0x38;                       // "GIF8"
            bool webp = b[0] == 0x52 && b[1] == 0x49 && b[2] == 0x46 && b[3] == 0x46                         // "RIFF"
                     && b[8] == 0x57 && b[9] == 0x45 && b[10] == 0x42 && b[11] == 0x50;                     // "WEBP"
            return jpeg || png || gif || webp;
        }
    }
}
