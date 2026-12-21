using ReceivableTracker.Web.Models;

namespace ReceivableTracker.Web.Helpers;

/// <summary>畫面上的中文名稱與金額、日期格式</summary>
public static class Labels
{
    public static string Money(decimal value) => value.ToString("N0");

    public static string Date(DateOnly date) => date.ToString("yyyy/MM/dd");

    public static string Of(InvoiceStatus status) => status switch
    {
        InvoiceStatus.Draft => "草稿",
        InvoiceStatus.Issued => "已開立",
        InvoiceStatus.Void => "作廢",
        _ => status.ToString()
    };

    public static string Of(PaymentStatus status) => status switch
    {
        PaymentStatus.Unpaid => "未收款",
        PaymentStatus.PartiallyPaid => "部分收款",
        PaymentStatus.Paid => "已收清",
        _ => "—"
    };

    public static string Of(PaymentMethod method) => method switch
    {
        PaymentMethod.BankTransfer => "匯款",
        PaymentMethod.Cash => "現金",
        PaymentMethod.Check => "支票",
        _ => "其他"
    };

    public static string Of(QuoteStatus status) => status switch
    {
        QuoteStatus.Draft => "草稿",
        QuoteStatus.Sent => "已送出",
        QuoteStatus.Accepted => "已接受",
        QuoteStatus.Rejected => "已拒絕",
        _ => status.ToString()
    };

    /// <summary>數量＋單位，例如「2 組」</summary>
    public static string Qty(decimal quantity, string? unit) =>
        $"{quantity:0.##} {unit}".Trim();

    public static string Of(StatementLineType type) => type switch
    {
        StatementLineType.Invoice => "請款",
        _ => "收款"
    };

    /// <summary>瀏覽器所在時區的今天</summary>
    public static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);
}
