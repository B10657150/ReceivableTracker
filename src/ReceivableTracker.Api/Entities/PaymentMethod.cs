namespace ReceivableTracker.Api.Entities;

public enum PaymentMethod
{
    BankTransfer = 0,  // 匯款
    Cash = 1,          // 現金
    Check = 2,         // 支票
    Other = 3          // 其他
}
