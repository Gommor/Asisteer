using Npgsql;

namespace Asisteer.Data;

/// <summary>
/// Bağlantı cümlesi. "Host=...;Database=..." biçimi olduğu gibi kalır. Barındırma servislerinin verdiği
/// postgresql://kullanıcı:parola@sunucu:port/veritabanı?sslmode=require biçimi Npgsql'in biçimine çevrilir.
/// </summary>
public static class DbConnectionString
{
    public static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var v = value.Trim();
        if (!v.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
            && !v.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
            return v;

        var uri = new Uri(v);
        var b = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.IsDefaultPort || uri.Port <= 0 ? 5432 : uri.Port,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
        };
        var user = uri.UserInfo.Split(':', 2);
        b.Username = Uri.UnescapeDataString(user[0]);
        if (user.Length > 1) b.Password = Uri.UnescapeDataString(user[1]);

        // Uzak sunucu: şifreli bağlantı varsayılan. Adresteki sslmode varsa o geçerli.
        b.SslMode = SslMode.Require;
        foreach (var part in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = part.Split('=', 2);
            if (kv.Length == 2 && kv[0].Equals("sslmode", StringComparison.OrdinalIgnoreCase)
                && Enum.TryParse<SslMode>(kv[1].Replace("-", ""), true, out var mode))
                b.SslMode = mode;
        }
        return b.ConnectionString;
    }
}
