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
        internal static string key = "12345678901234567890123456789012";
        internal static string iv = "1234567890123456";
        internal async static Task<string?> Encrypt(string plainText)
        {
            try
            {
                using (Aes aesAlg = Aes.Create())
                {
                    aesAlg.Key = Encoding.UTF8.GetBytes(key);
                    aesAlg.IV = Encoding.UTF8.GetBytes(iv);
                    aesAlg.Mode = CipherMode.CBC;
                    aesAlg.Padding = PaddingMode.PKCS7;
                    using (var msEncrypt = new MemoryStream())
                    using (var encryptor = aesAlg.CreateEncryptor())
                    using (var csEncrypt = new CryptoStream(msEncrypt, encryptor, CryptoStreamMode.Write))
                    using (var swEncrypt = new StreamWriter(csEncrypt))
                    {
                        await swEncrypt.WriteAsync(plainText);
                        await swEncrypt.FlushAsync();
                        csEncrypt.FlushFinalBlock();
                        return Convert.ToBase64String(msEncrypt.ToArray());
                    }
                }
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
                using (Aes aesAlg = Aes.Create())
                {
                    aesAlg.Key = Encoding.UTF8.GetBytes(key);
                    aesAlg.IV = Encoding.UTF8.GetBytes(iv);
                    aesAlg.Mode = CipherMode.CBC;
                    aesAlg.Padding = PaddingMode.PKCS7;
                    byte[] cipherBytes = Convert.FromBase64String(cipherText);
                    using (var msDecrypt = new MemoryStream(cipherBytes))
                    using (var decryptor = aesAlg.CreateDecryptor())
                    using (var csDecrypt = new CryptoStream(msDecrypt, decryptor, CryptoStreamMode.Read))
                    using (var srDecrypt = new StreamReader(csDecrypt))
                        return await srDecrypt.ReadToEndAsync();
                }
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Şifre Çözme Hatası: ", ex.Message);
                return null;
            }
        }
    }
}