using System.Security.Cryptography;
using System.Text;
namespace MyWebSite.Classes
{
    internal class HashingControl
    {
        // PBKDF2-SHA256, stored as Base64(salt[16] + hash[32]) = 64 chars,
        // so it fits the existing varchar(64) DownloadPasswordHash column.
        private const int SaltSize = 16;
        private const int HashSize = 32;
        private const int Iterations = 100_000;
        private static readonly System.Text.RegularExpressions.Regex LegacySha256 =
            new("^[0-9a-f]{64}$", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

        internal static string HashPassword(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);
            return Convert.ToBase64String(salt.Concat(hash).ToArray());
        }

        internal static bool VerifyPassword(string? enteredPassword, string? storedHashedPassword)
        {
            if (string.IsNullOrEmpty(enteredPassword) || string.IsNullOrEmpty(storedHashedPassword))
                return false;
            if (LegacySha256.IsMatch(storedHashedPassword))
                return CryptographicOperations.FixedTimeEquals(
                    Encoding.ASCII.GetBytes(LegacyHash(enteredPassword)),
                    Encoding.ASCII.GetBytes(storedHashedPassword));
            try
            {
                byte[] data = Convert.FromBase64String(storedHashedPassword);
                if (data.Length != SaltSize + HashSize) return false;
                byte[] salt = data[..SaltSize];
                byte[] expected = data[SaltSize..];
                byte[] actual = Rfc2898DeriveBytes.Pbkdf2(enteredPassword, salt, Iterations, HashAlgorithmName.SHA256, HashSize);
                return CryptographicOperations.FixedTimeEquals(actual, expected);
            }
            catch (FormatException)
            {
                return false;
            }
        }

        // True for old unsalted SHA256 hashes that should be upgraded after a successful login.
        internal static bool NeedsRehash(string? storedHashedPassword)
            => !string.IsNullOrEmpty(storedHashedPassword) && LegacySha256.IsMatch(storedHashedPassword);

        private static string LegacyHash(string password)
        {
            byte[] hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
            return Convert.ToHexString(hashBytes).ToLowerInvariant();
        }

        // ---------- Reversible encryption (SMTP password) ----------
        // New format: "v2:" + Base64(nonce[12] + tag[16] + cipher), AES-256-GCM with a key from configuration
        // ("Encryption:Key" in appsettings = Base64 of 32 random bytes). The key is never in source control.
        // Old values (no prefix) were AES-CBC with the fixed key/IV below; they are still readable and get
        // re-encrypted with the new scheme the next time the mail settings are saved.
        private const string V2Prefix = "v2:";
        private const int NonceSize = 12;
        private const int TagSize = 16;
        private static byte[]? _key;

        private static readonly byte[] LegacyKey = Encoding.UTF8.GetBytes("12345678901234567890123456789012");
        private static readonly byte[] LegacyIv = Encoding.UTF8.GetBytes("1234567890123456");

        internal static bool HasKey => _key != null;

        // Called once at startup. Returns false (and leaves encryption disabled) when the key is missing or invalid.
        internal static bool Configure(IConfiguration configuration)
        {
            string? raw = configuration["Encryption:Key"];
            if (string.IsNullOrWhiteSpace(raw)) return false;
            try
            {
                byte[] key = Convert.FromBase64String(raw.Trim());
                if (key.Length != 32) return false;
                _key = key;
                return true;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        internal static bool IsLegacyCipher(string? cipherText)
            => !string.IsNullOrEmpty(cipherText) && !cipherText.StartsWith(V2Prefix, StringComparison.Ordinal);

        internal async static Task<string?> Encrypt(string plainText)
        {
            try
            {
                if (_key == null)
                    throw new InvalidOperationException("Encryption:Key appsettings içinde tanımlı değil.");
                byte[] nonce = RandomNumberGenerator.GetBytes(NonceSize);
                byte[] plain = Encoding.UTF8.GetBytes(plainText);
                byte[] cipher = new byte[plain.Length];
                byte[] tag = new byte[TagSize];
                using (AesGcm aes = new(_key))
                    aes.Encrypt(nonce, plain, cipher, tag);
                byte[] payload = new byte[NonceSize + TagSize + cipher.Length];
                nonce.CopyTo(payload, 0);
                tag.CopyTo(payload, NonceSize);
                cipher.CopyTo(payload, NonceSize + TagSize);
                return V2Prefix + Convert.ToBase64String(payload);
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Şifreleme Hatası: ", ex.Message);
                return null;
            }
        }

        internal async static Task<string?> Decrypt(string cipherText)
        {
            try
            {
                if (IsLegacyCipher(cipherText))
                    return DecryptLegacy(cipherText);
                if (_key == null)
                    throw new InvalidOperationException("Encryption:Key appsettings içinde tanımlı değil.");
                byte[] payload = Convert.FromBase64String(cipherText[V2Prefix.Length..]);
                if (payload.Length < NonceSize + TagSize)
                    throw new CryptographicException("Şifreli veri geçersiz.");
                byte[] nonce = payload[..NonceSize];
                byte[] tag = payload[NonceSize..(NonceSize + TagSize)];
                byte[] cipher = payload[(NonceSize + TagSize)..];
                byte[] plain = new byte[cipher.Length];
                using (AesGcm aes = new(_key))
                    aes.Decrypt(nonce, cipher, tag, plain);
                return Encoding.UTF8.GetString(plain);
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Şifre Çözme Hatası: ", ex.Message);
                return null;
            }
        }

        private static string DecryptLegacy(string cipherText)
        {
            using Aes aes = Aes.Create();
            aes.Key = LegacyKey;
            aes.IV = LegacyIv;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            using ICryptoTransform decryptor = aes.CreateDecryptor();
            byte[] cipherBytes = Convert.FromBase64String(cipherText);
            byte[] plain = decryptor.TransformFinalBlock(cipherBytes, 0, cipherBytes.Length);
            return Encoding.UTF8.GetString(plain);
        }
    }
}
