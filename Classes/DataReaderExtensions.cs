namespace MyWebSite.Classes
{
    internal static class DataReaderExtensions
    {
        // Null/DBNull-safe string conversion for SqlDataReader values: reader["Col"].Str()
        internal static string Str(this object? value)
            => value == null || value == DBNull.Value ? string.Empty : value.ToString() ?? string.Empty;
    }
}
