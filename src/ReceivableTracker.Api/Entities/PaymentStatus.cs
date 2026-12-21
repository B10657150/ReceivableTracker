namespace ReceivableTracker.Api.Entities;

/// <summary>
/// 收款狀態：【不存進資料庫】，每次由收款紀錄即時計算。
/// 這樣收款紀錄新增或刪除時，狀態永遠是對的，不會有「忘記更新狀態」的問題。
/// </summary>
public enum PaymentStatus
{
    NotApplicable = 0,  // 草稿或作廢，不適用
    Unpaid = 1,         // 未收款
    PartiallyPaid = 2,  // 部分收款
    Paid = 3            // 已收清
}
