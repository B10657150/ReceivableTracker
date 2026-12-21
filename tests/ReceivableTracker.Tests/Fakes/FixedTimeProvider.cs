namespace ReceivableTracker.Tests.Fakes;

/// <summary>
/// 把「現在時間」固定住，測試結果才不會因為哪天執行而不同。
/// </summary>
public class FixedTimeProvider : TimeProvider
{
    private readonly DateTimeOffset _now;

    public FixedTimeProvider(DateTimeOffset now)
    {
        _now = now;
    }

    public override DateTimeOffset GetUtcNow() => _now.ToUniversalTime();

    // 用 UTC 當本地時區，GetLocalNow() 就等於上面固定的時間
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}
