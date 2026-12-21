namespace ReceivableTracker.Api.Services;

public static class TimeProviderExtensions
{
    /// <summary>
    /// 取得「今天」的日期，依 TimeProvider 的 LocalTimeZone 計算。
    /// 正式執行時注入的是 ZonedTimeProvider（台北時間），部署到 UTC 主機也不會差一天。
    /// </summary>
    public static DateOnly Today(this TimeProvider timeProvider) =>
        DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
}
