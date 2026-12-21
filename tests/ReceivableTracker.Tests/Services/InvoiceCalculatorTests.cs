using ReceivableTracker.Api.Services;

namespace ReceivableTracker.Tests.Services;

public class InvoiceCalculatorTests
{
    // ───────── 品項金額 ─────────

    [Theory]
    [InlineData(2, 3500, 7000)]
    [InlineData(1, 18000, 18000)]
    [InlineData(1.5, 333, 500)]   // 499.5 → 四捨五入成 500
    [InlineData(3, 0.5, 2)]       // 1.5   → 四捨五入成 2
    [InlineData(10, 0, 0)]        // 單價 0（例如贈品）
    public void CalculateItemAmount_數量乘單價並四捨五入到整數(
        decimal quantity, decimal unitPrice, decimal expected)
    {
        var result = InvoiceCalculator.CalculateItemAmount(quantity, unitPrice);

        Assert.Equal(expected, result);
    }

    // ───────── 稅額 ─────────

    [Theory]
    [InlineData(25000, 1250)]
    [InlineData(25010, 1251)]     // 1250.5 → 1251
    [InlineData(25009, 1250)]     // 1250.45 → 1250
    [InlineData(0, 0)]
    public void CalculateTax_含稅時以5趴計算並四捨五入(decimal subtotal, decimal expected)
    {
        var result = InvoiceCalculator.CalculateTax(subtotal, includeTax: true);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void CalculateTax_不含稅時稅額為0()
    {
        var result = InvoiceCalculator.CalculateTax(25000, includeTax: false);

        Assert.Equal(0m, result);
    }

    // ───────── 到期日 ─────────

    [Fact]
    public void CalculateDueDate_開立日加付款天數_可跨年()
    {
        var result = InvoiceCalculator.CalculateDueDate(new DateOnly(2026, 12, 21), 30);

        Assert.Equal(new DateOnly(2027, 1, 20), result);
    }

    [Fact]
    public void CalculateDueDate_付款天數為0時到期日等於開立日()
    {
        var issueDate = new DateOnly(2026, 12, 21);

        var result = InvoiceCalculator.CalculateDueDate(issueDate, 0);

        Assert.Equal(issueDate, result);
    }

    // ───────── 單號 ─────────

    [Fact]
    public void InvoiceNoPrefix_格式為INV加年月()
    {
        var result = InvoiceCalculator.InvoiceNoPrefix(new DateOnly(2026, 3, 5));

        Assert.Equal("INV-202603-", result);
    }

    [Theory]
    [InlineData(null, "INV-202612-0001")]               // 本月第一張
    [InlineData("INV-202612-0007", "INV-202612-0008")]
    [InlineData("INV-202612-0099", "INV-202612-0100")]  // 進位
    public void NextInvoiceNo_取最大號加1(string? latestNo, string expected)
    {
        var result = InvoiceCalculator.NextInvoiceNo("INV-202612-", latestNo);

        Assert.Equal(expected, result);
    }
}
