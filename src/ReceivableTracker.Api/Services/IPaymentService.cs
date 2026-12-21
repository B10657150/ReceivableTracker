using ReceivableTracker.Api.DTOs;

namespace ReceivableTracker.Api.Services;

public interface IPaymentService
{
    /// <summary>新增收款，回傳更新後的請款單（含最新收款狀態）</summary>
    Task<InvoiceDto> AddPaymentAsync(int invoiceId, AddPaymentRequest request);

    Task<List<PaymentDto>> GetPaymentsAsync(int invoiceId);

    /// <summary>刪除收款紀錄（登錄錯誤時用）</summary>
    Task DeletePaymentAsync(int paymentId);
}
