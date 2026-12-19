using Ghostscript.NET;
using Ghostscript.NET.Processor;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace MyWebSite.Classes
{
    // Image resize/re-encode and PDF compression, used on upload and when serving images.
    public static class MediaOptimizer
    {
        // Max stored widths (served sizes are smaller; 2x headroom for high-DPI screens).
        public const int ProjectImageMaxWidth = 1600;
        public const int AboutImageMaxWidth = 1200;
        public const int CertificateThumbMaxWidth = 1000;

        // WebP copy for browsers that accept it (SkiaSharp). Returns null when encoding fails or the
        // result is not smaller, so the caller keeps serving the original JPEG/PNG.
        public static byte[]? ToWebp(byte[] src, int quality = 78)
        {
            // GIF: SKBitmap decodes only the first frame, so an animated GIF would turn into a still image.
            if (src.Length >= 4 && src[0] == 'G' && src[1] == 'I' && src[2] == 'F' && src[3] == '8') return null;
            try
            {
                using SkiaSharp.SKBitmap? bitmap = SkiaSharp.SKBitmap.Decode(src);
                if (bitmap == null) return null;
                using SkiaSharp.SKData? data = bitmap.Encode(SkiaSharp.SKEncodedImageFormat.Webp, quality);
                if (data == null) return null;
                byte[] webp = data.ToArray();
                return webp.Length > 0 && webp.Length < src.Length ? webp : null;
            }
            catch (Exception ex)
            {
                Logging.WriteToFile("WebP dönüştürülemedi", ex.ToString());
                return null;
            }
        }

        // Ghostscript DLL is not thread-safe in-process.
        private static readonly object GhostscriptLock = new();

        // Re-writes a PDF with Ghostscript (/printer: 300 dpi images, fonts subset).
        // Returns the original when Ghostscript is unavailable, fails, or saves less than 5%.
        public static byte[] ShrinkPdf(byte[] pdf)
        {
            if (!OperatingSystem.IsWindows() || pdf.Length == 0) return pdf;
            string dll = Path.Combine(AppContext.BaseDirectory, "Native", "ghostscript", "gsdll64.dll");
            if (!File.Exists(dll)) return pdf;
            string input = Path.Combine(Path.GetTempPath(), $"shrink_{Guid.NewGuid():N}.pdf");
            string output = Path.Combine(Path.GetTempPath(), $"shrink_{Guid.NewGuid():N}_out.pdf");
            try
            {
                File.WriteAllBytes(input, pdf);
                string[] args =
                {
                    "-empty", "-dSAFER", "-dBATCH", "-dNOPAUSE", "-dQUIET",
                    "-sDEVICE=pdfwrite", "-dCompatibilityLevel=1.5", "-dPDFSETTINGS=/printer",
                    "-dDetectDuplicateImages=true", "-dCompressFonts=true",
                    $"-sOutputFile={output}", input
                };
                lock (GhostscriptLock)
                {
                    using GhostscriptProcessor gs = new(new GhostscriptVersionInfo(dll), true);
                    gs.Process(args);
                }
                byte[] shrunk = File.Exists(output) ? File.ReadAllBytes(output) : Array.Empty<byte>();
                return shrunk.Length > 0 && FileSignature.IsPdf(shrunk) && shrunk.Length < pdf.Length * 0.95 ? shrunk : pdf;
            }
            catch (Exception ex)
            {
                Logging.WriteToFile("PDF küçültülemedi", ex.ToString());
                return pdf;
            }
            finally
            {
                try { File.Delete(input); } catch { }
                try { File.Delete(output); } catch { }
            }
        }

        // Downscale to maxWidth and re-encode (JPEG, or PNG if it has transparency or PNG is smaller).
        // An image that is not too wide keeps its original bytes when re-encoding does not make it smaller.
        // Falls back to the original bytes on non-Windows hosts or when decoding fails.
        public static (byte[] Data, string ContentType) ShrinkImage(byte[] src, int maxWidth, long quality = 80)
        {
            string originalType = FileSignature.IsImage(src) && src[0] == 0x89 ? "image/png"
                                : src[0] == 0x47 ? "image/gif"
                                : src[0] == 0x52 ? "image/webp" : "image/jpeg";
            if (!OperatingSystem.IsWindowsVersionAtLeast(6, 1) || originalType is "image/gif" or "image/webp")
                return (src, originalType);
            try
            {
                using MemoryStream input = new(src);
                using Image img = Image.FromStream(input);
                ApplyExifOrientation(img);
                // Screenshots are often 32-bit PNGs without a single transparent pixel: treat those as opaque (JPEG).
                bool hasAlpha = Image.IsAlphaPixelFormat(img.PixelFormat) && img is Bitmap b && HasTransparentPixel(b);
                int width = Math.Min(maxWidth, img.Width);
                int height = (int)Math.Round(img.Height * (width / (double)img.Width));
                using Bitmap bmp = new(width, height, hasAlpha ? PixelFormat.Format32bppArgb : PixelFormat.Format24bppRgb);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.CompositingQuality = CompositingQuality.HighQuality;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    if (!hasAlpha) g.Clear(Color.White);
                    g.DrawImage(img, 0, 0, width, height);
                }
                using MemoryStream output = new();
                if (hasAlpha)
                {
                    bmp.Save(output, ImageFormat.Png);
                }
                else
                {
                    ImageCodecInfo jpeg = GetJpegEncoder();
                    using EncoderParameters ep = new(1);
                    ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, quality);
                    bmp.Save(output, jpeg, ep);
                }
                byte[] resized = output.ToArray();
                string resizedType = hasAlpha ? "image/png" : "image/jpeg";
                bool downscaled = width < img.Width;
                // Flat images (screenshots, diagrams) are often smaller as PNG than as JPEG.
                if (downscaled && !hasAlpha)
                {
                    using MemoryStream pngOut = new();
                    bmp.Save(pngOut, ImageFormat.Png);
                    if (pngOut.Length < resized.Length) { resized = pngOut.ToArray(); resizedType = "image/png"; }
                }
                // Too wide: always use the downscaled image. Otherwise keep the original if re-encoding did not make it smaller.
                return downscaled || resized.Length < src.Length
                    ? (resized, resizedType)
                    : (src, originalType);
            }
            catch (Exception ex)
            {
                Logging.WriteToFile("Resim küçültülemedi", ex.ToString());
                return (src, originalType);
            }
        }

        [System.Runtime.Versioning.SupportedOSPlatform("windows6.1")]
        private static bool HasTransparentPixel(Bitmap source)
        {
            Rectangle rect = new(0, 0, source.Width, source.Height);
            BitmapData data = source.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                int stride = Math.Abs(data.Stride);
                byte[] row = new byte[stride];
                for (int y = 0; y < data.Height; y++)
                {
                    System.Runtime.InteropServices.Marshal.Copy(data.Scan0 + y * data.Stride, row, 0, stride);
                    for (int x = 3; x < data.Width * 4; x += 4) // BGRA: alpha is every 4th byte
                        if (row[x] < 250) return true;
                }
                return false;
            }
            finally
            {
                source.UnlockBits(data);
            }
        }

        [System.Runtime.Versioning.SupportedOSPlatform("windows6.1")]
        private static ImageCodecInfo GetJpegEncoder()
        {
            Guid jpegId = ImageFormat.Jpeg.Guid;
            foreach (ImageCodecInfo codec in ImageCodecInfo.GetImageEncoders())
                if (codec.FormatID == jpegId) return codec;
            throw new InvalidOperationException("JPEG encoder bulunamadı.");
        }

        // Phone photos store rotation in EXIF; System.Drawing ignores it, browsers don't.
        private static void ApplyExifOrientation(Image img)
        {
            if (!OperatingSystem.IsWindowsVersionAtLeast(6, 1)) return;
            const int OrientationId = 0x0112;
            if (!img.PropertyIdList.Contains(OrientationId)) return;
            PropertyItem? prop = img.GetPropertyItem(OrientationId);
            if (prop?.Value == null || prop.Value.Length == 0) return;
            RotateFlipType flip = prop.Value[0] switch
            {
                2 => RotateFlipType.RotateNoneFlipX,
                3 => RotateFlipType.Rotate180FlipNone,
                4 => RotateFlipType.Rotate180FlipX,
                5 => RotateFlipType.Rotate90FlipX,
                6 => RotateFlipType.Rotate90FlipNone,
                7 => RotateFlipType.Rotate270FlipX,
                8 => RotateFlipType.Rotate270FlipNone,
                _ => RotateFlipType.RotateNoneFlipNone
            };
            if (flip != RotateFlipType.RotateNoneFlipNone) img.RotateFlip(flip);
        }
    }
}
