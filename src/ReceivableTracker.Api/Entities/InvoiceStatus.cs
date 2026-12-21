namespace ReceivableTracker.Api.Entities;

/// <summary>
/// 資料庫只存這三種狀態。
/// 「部分收款、已收清、逾期」在第 2 步由收款紀錄和到期日即時計算，不存進資料庫。
/// </summary>
public enum InvoiceStatus
{
    Draft = 0,   // 草稿：可修改、可刪除
    Issued = 1,  // 已開立：不可改品項，可收款
    Void = 2     // 作廢：不可再做任何操作
}
