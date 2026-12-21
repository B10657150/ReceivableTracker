namespace ReceivableTracker.Api.Entities;

/// <summary>
/// 報價單狀態：草稿 → 已送出 → 已接受／已拒絕。
/// 「已轉成請款單」不另外存狀態，看 Quote.InvoiceId 有沒有值。
/// 「已過期」也不存，由有效期限即時判斷。
/// </summary>
public enum QuoteStatus
{
    Draft = 0,     // 草稿：可修改、可刪除
    Sent = 1,      // 已送出給客戶，等待回覆
    Accepted = 2,  // 客戶接受：可以轉成請款單
    Rejected = 3   // 客戶拒絕
}
