using Npgsql;

namespace ReceivableTracker.Api.Infrastructure;

/// <summary>
/// Render、Railway 提供的資料庫連線是網址格式：
///   postgres://帳號:密碼@主機:5432/資料庫
/// Npgsql 看不懂這種格式，要轉成 Host=...;Username=... 的連線字串。
/// </summary>
public static class ConnectionStringHelper
{
    /// <summary>有 DATABASE_URL 就用它；沒有就用 appsettings 的 ConnectionStrings:Default</summary>
    public static string Resolve(string? databaseUrl, string? configured)
    {
        if (!string.IsNullOrWhiteSpace(databaseUrl))
            return FromDatabaseUrl(databaseUrl);

        if (!string.IsNullOrWhiteSpace(configured))
            return configured;

        throw new InvalidOperationException("找不到資料庫連線設定：請設定環境變數 DATABASE_URL 或 ConnectionStrings__Default。");
    }

    public static string FromDatabaseUrl(string databaseUrl)
    {
        var uri = new Uri(databaseUrl);

        if (uri.Scheme is not ("postgres" or "postgresql"))
            throw new ArgumentException($"DATABASE_URL 必須是 postgres:// 開頭，目前是 {uri.Scheme}://。", nameof(databaseUrl));

        var userInfo = uri.UserInfo.Split(':', 2);

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(userInfo[0]),
            Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : null,
            // 平台內部連線不一定有 SSL，外部連線通常要求 SSL；Prefer 兩種都能連
            SslMode = SslMode.Prefer
        };

        return builder.ConnectionString;
    }
}
