namespace ReceivableTracker.Api.Services;

public static class TimeProviderExtensions
{
    /// <summary>
    /// 取得「今天」的日期。
    /// 注意：用的是伺服器的時區。之後部署到雲端（通常是 UTC）時，
    /// 要改成固定用台北時區，否則早上 8 點前會被當成前一天。
    /// </summary>
    public static DateOnly Today(this TimeProvider timeProvider) =>
        DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
}
