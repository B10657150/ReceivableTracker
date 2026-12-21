using ReceivableTracker.Api.Entities;

namespace ReceivableTracker.Api.Services;

/// <summary>一張請款單的收款情況（即時計算的結果）</summary>
public record PaymentSummary(
    decimal PaidAmount,
    decimal Balance,
    PaymentStatus Status,
    bool IsOverdue,
    int OverdueDays);

/// <summary>
/// 收款狀態與逾期的判斷規則。
/// 和 InvoiceCalculator 一樣是純靜態方法，不碰資料庫，方便測試。
/// </summary>
public static class InvoicePaymentCalculator
{
    public static PaymentSummary Summarize(
        InvoiceStatus invoiceStatus,
        decimal total,
        DateOnly dueDate,
        IEnumerable<decimal> paymentAmounts,
        DateOnly today)
    {
        var paid = paymentAmounts.Sum();
        var balance = total - paid;

        var status = GetPaymentStatus(invoiceStatus, total, paid);
        var isOverdue = IsOverdue(invoiceStatus, balance, dueDate, today);
        var overdueDays = isOverdue ? today.DayNumber - dueDate.DayNumber : 0;

        return new PaymentSummary(paid, balance, status, isOverdue, overdueDays);
    }

    /// <summary>
    /// 只有「已開立」的請款單才有收款狀態；
    /// 已收金額 ≥ 總額就算收清（含總額為 0 的情況）。
    /// </summary>
    public static PaymentStatus GetPaymentStatus(InvoiceStatus invoiceStatus, decimal total, decimal paid)
    {
        if (invoiceStatus != InvoiceStatus.Issued)
            return PaymentStatus.NotApplicable;

        if (paid >= total)
            return PaymentStatus.Paid;

        return paid > 0 ? PaymentStatus.PartiallyPaid : PaymentStatus.Unpaid;
    }

    /// <summary>
    /// 逾期 = 已開立 + 還有未收金額 + 今天已經「超過」到期日。
    /// 到期日當天還不算逾期。
    /// </summary>
    public static bool IsOverdue(InvoiceStatus invoiceStatus, decimal balance, DateOnly dueDate, DateOnly today) =>
        invoiceStatus == InvoiceStatus.Issued && balance > 0 && today > dueDate;
}
