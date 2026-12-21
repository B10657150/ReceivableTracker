namespace ReceivableTracker.Api.Services;

/// <summary>
/// 金額與日期的計算規則集中在這裡。
/// 寫成純靜態方法、不碰資料庫，第 2 步寫 xUnit 測試會很好測。
/// </summary>
public static class InvoiceCalculator
{
    /// <summary>台灣營業稅率 5%</summary>
    public const decimal TaxRate = 0.05m;

    /// <summary>品項金額 = 數量 × 單價，四捨五入到整數元</summary>
    public static decimal CalculateItemAmount(decimal quantity, decimal unitPrice) =>
        Math.Round(quantity * unitPrice, 0, MidpointRounding.AwayFromZero);

    /// <summary>稅額 = 小計 × 5%，四捨五入到整數元</summary>
    public static decimal CalculateTax(decimal subtotal, bool includeTax) =>
        includeTax
            ? Math.Round(subtotal * TaxRate, 0, MidpointRounding.AwayFromZero)
            : 0m;

    /// <summary>到期日 = 開立日 + 付款天數</summary>
    public static DateOnly CalculateDueDate(DateOnly issueDate, int paymentTermsDays) =>
        issueDate.AddDays(paymentTermsDays);

    /// <summary>
    /// 產生下一個單號。
    /// latestNo 為 null（本月第一張）→ INV-202612-0001
    /// latestNo 為 INV-202612-0007 → INV-202612-0008
    /// </summary>
    public static string NextInvoiceNo(string prefix, string? latestNo)
    {
        var next = 1;
        if (latestNo is not null && int.TryParse(latestNo[prefix.Length..], out var last))
            next = last + 1;

        return $"{prefix}{next:D4}";
    }

    /// <summary>單號前綴，例如 2026/12 → INV-202612-</summary>
    public static string InvoiceNoPrefix(DateOnly issueDate) =>
        $"INV-{issueDate:yyyyMM}-";

    /// <summary>報價單號前綴，例如 2026/12 → QT-202612-</summary>
    public static string QuoteNoPrefix(DateOnly quoteDate) =>
        $"QT-{quoteDate:yyyyMM}-";
}
