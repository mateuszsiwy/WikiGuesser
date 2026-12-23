using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace WikiGuesser.Server.Services;

public static class DatabaseSetup
{
    private const int MaxRetries = 6;
    private static readonly TimeSpan MaxRetryDelay = TimeSpan.FromSeconds(10);

    // Postgres in production, SQL Server LocalDB on a developer's machine
    public static void Configure(DbContextOptionsBuilder options, string? connectionString)
    {
        if (connectionString?.StartsWith("postgres") == true)
            options.UseNpgsql(FromUrl(connectionString), o => o.EnableRetryOnFailure(MaxRetries, MaxRetryDelay, null));
        else
            options.UseSqlServer(connectionString, o => o.EnableRetryOnFailure(MaxRetries, MaxRetryDelay, null));
    }

    // Hosting providers give a postgresql:// address, which Npgsql does not read
    private static string FromUrl(string url)
    {
        var uri = new Uri(url.Trim());
        var user = uri.UserInfo.Split(':', 2);
        return new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = uri.AbsolutePath.TrimStart('/'),
            Username = Uri.UnescapeDataString(user[0]),
            Password = user.Length > 1 ? Uri.UnescapeDataString(user[1]) : null,
            SslMode = SslMode.VerifyFull
        }.ConnectionString;
    }
}
