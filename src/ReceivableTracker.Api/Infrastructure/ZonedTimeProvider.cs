namespace ReceivableTracker.Api.Infrastructure;

/// <summary>
/// 固定用某個時區當「本地時間」的 TimeProvider。
///
/// 雲端主機的時區通常是 UTC：台灣時間早上 8 點以前，主機還在「昨天」，
/// 逾期天數、本月收款、報價有效期限都會差一天。
/// 改用這個 TimeProvider 後，「今天」一律以台北時間計算，不管程式跑在哪裡。
/// </summary>
public sealed class ZonedTimeProvider : TimeProvider
{
    private readonly TimeZoneInfo _zone;

    public ZonedTimeProvider(TimeZoneInfo zone)
    {
        _zone = zone;
    }

    public override TimeZoneInfo LocalTimeZone => _zone;

    /// <summary>
    /// 找時區；精簡版的 Docker 映像檔可能沒有時區資料，
    /// 台北沒有日光節約時間，找不到時直接用固定 UTC+8。
    /// </summary>
    public static TimeZoneInfo FindTimeZone(string id)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(id);
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            if (id == "Asia/Taipei")
                return TimeZoneInfo.CreateCustomTimeZone(id, TimeSpan.FromHours(8), "台北時間", "台北時間");

            throw;
        }
    }
}
