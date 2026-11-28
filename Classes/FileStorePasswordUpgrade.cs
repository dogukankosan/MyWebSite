using System.Data.SqlClient;

namespace MyWebSite.Classes
{
    internal static class FileStorePasswordUpgrade
    {
        // Call ONLY after the entered password was verified against storedHash.
        // Legacy unsalted SHA256 hashes are replaced with PBKDF2; the password itself does not change,
        // and VerifyPassword accepts both formats, so old links/passwords keep working.
        // Failure is harmless (old hash stays valid), so errors are only logged.
        internal static async Task UpgradeIfLegacyAsync(int fileId, string storedHash, string password)
        {
            if (!HashingControl.NeedsRehash(storedHash)) return;
            await SQLCrud.InsertUpdateDeleteAsync("dbo.FileStore_UpgradePasswordHash", new List<SqlParameter>
            {
                new("@Id", fileId),
                new("@OldHash", storedHash),
                new("@NewHash", HashingControl.HashPassword(password))
            });
        }
    }
}
