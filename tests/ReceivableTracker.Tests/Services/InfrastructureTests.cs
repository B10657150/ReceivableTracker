using Npgsql;
using ReceivableTracker.Api.Infrastructure;
using ReceivableTracker.Api.Services;

namespace ReceivableTracker.Tests.Services;

public class InfrastructureTests
{
    // ───────── 時區 ─────────

    /// <summary>只覆寫 UTC 時間，時區交給 ZonedTimeProvider 決定</summary>
    private sealed class ZonedFixedTimeProvider(DateTimeOffset utcNow, TimeZoneInfo zone) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
        public override TimeZoneInfo LocalTimeZone => zone;
    }

    [Fact]
    public void Today_台灣早上7點時雲端主機還是前一天_但系統要算今天()
    {
        var taipei = ZonedTimeProvider.FindTimeZone("Asia/Taipei");
        // UTC 12/20 23:00 = 台北 12/21 07:00
        var time = new ZonedFixedTimeProvider(new DateTimeOffset(2026, 12, 20, 23, 0, 0, TimeSpan.Zero), taipei);

        Assert.Equal(new DateOnly(2026, 12, 21), time.Today());
    }

    [Fact]
    public void Today_台灣晚上11點半仍是當天()
    {
        var taipei = ZonedTimeProvider.FindTimeZone("Asia/Taipei");
        // UTC 12/21 15:30 = 台北 12/21 23:30
        var time = new ZonedFixedTimeProvider(new DateTimeOffset(2026, 12, 21, 15, 30, 0, TimeSpan.Zero), taipei);

        Assert.Equal(new DateOnly(2026, 12, 21), time.Today());
    }

    [Fact]
    public void ZonedTimeProvider_本地時區就是指定的時區()
    {
        var taipei = ZonedTimeProvider.FindTimeZone("Asia/Taipei");
        var time = new ZonedTimeProvider(taipei);

        Assert.Equal(TimeSpan.FromHours(8), time.LocalTimeZone.GetUtcOffset(DateTime.UtcNow));
    }

    // ───────── DATABASE_URL 轉連線字串 ─────────

    [Fact]
    public void FromDatabaseUrl_轉成Npgsql連線字串()
    {
        var cs = ConnectionStringHelper.FromDatabaseUrl("postgres://rt_user:s3cret@dpg-abc.oregon-postgres.render.com:6543/receivable");

        var b = new NpgsqlConnectionStringBuilder(cs);
        Assert.Equal("dpg-abc.oregon-postgres.render.com", b.Host);
        Assert.Equal(6543, b.Port);
        Assert.Equal("receivable", b.Database);
        Assert.Equal("rt_user", b.Username);
        Assert.Equal("s3cret", b.Password);
    }

    [Fact]
    public void FromDatabaseUrl_沒寫Port時用5432()
    {
        var b = new NpgsqlConnectionStringBuilder(
            ConnectionStringHelper.FromDatabaseUrl("postgresql://u:p@db.internal/app"));

        Assert.Equal(5432, b.Port);
    }

    [Fact]
    public void FromDatabaseUrl_密碼有特殊字元時會解碼()
    {
        var b = new NpgsqlConnectionStringBuilder(
            ConnectionStringHelper.FromDatabaseUrl("postgres://u:p%40ss%3Aword@host:5432/db"));

        Assert.Equal("p@ss:word", b.Password);
    }

    [Fact]
    public void FromDatabaseUrl_不是postgres網址時丟出例外()
    {
        Assert.Throws<ArgumentException>(() => ConnectionStringHelper.FromDatabaseUrl("mysql://u:p@host/db"));
    }

    [Fact]
    public void Resolve_有DATABASE_URL時優先使用()
    {
        var cs = ConnectionStringHelper.Resolve("postgres://u:p@cloud/db", "Host=localhost;Database=local");

        Assert.Equal("cloud", new NpgsqlConnectionStringBuilder(cs).Host);
    }

    [Fact]
    public void Resolve_沒有DATABASE_URL時用設定檔()
    {
        Assert.Equal("Host=localhost", ConnectionStringHelper.Resolve(null, "Host=localhost"));
    }

    [Fact]
    public void Resolve_兩個都沒有時丟出例外()
    {
        Assert.Throws<InvalidOperationException>(() => ConnectionStringHelper.Resolve("", null));
    }
}
