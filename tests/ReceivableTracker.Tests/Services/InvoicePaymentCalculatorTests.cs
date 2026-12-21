using ReceivableTracker.Api.Entities;
using ReceivableTracker.Api.Services;

namespace ReceivableTracker.Tests.Services;

public class InvoicePaymentCalculatorTests
{
    private static readonly DateOnly DueDate = new(2026, 12, 20);

    // ───────── 收款狀態 ─────────

    [Theory]
    [InlineData(0, PaymentStatus.Unpaid)]
    [InlineData(1, PaymentStatus.PartiallyPaid)]
    [InlineData(9999, PaymentStatus.PartiallyPaid)]
    [InlineData(10000, PaymentStatus.Paid)]
    public void GetPaymentStatus_已開立時依已收金額判斷(decimal paid, PaymentStatus expected)
    {
        var result = InvoicePaymentCalculator.GetPaymentStatus(InvoiceStatus.Issued, 10000, paid);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(InvoiceStatus.Draft)]
    [InlineData(InvoiceStatus.Void)]
    public void GetPaymentStatus_草稿和作廢不適用(InvoiceStatus status)
    {
        var result = InvoicePaymentCalculator.GetPaymentStatus(status, 10000, 0);

        Assert.Equal(PaymentStatus.NotApplicable, result);
    }

    [Fact]
    public void GetPaymentStatus_總額為0的已開立請款單視為已收清()
    {
        var result = InvoicePaymentCalculator.GetPaymentStatus(InvoiceStatus.Issued, 0, 0);

        Assert.Equal(PaymentStatus.Paid, result);
    }

    // ───────── 逾期 ─────────

    [Fact]
    public void IsOverdue_到期日當天還不算逾期()
    {
        var result = InvoicePaymentCalculator.IsOverdue(InvoiceStatus.Issued, 5000, DueDate, today: DueDate);

        Assert.False(result);
    }

    [Fact]
    public void IsOverdue_超過到期日且有未收金額就算逾期()
    {
        var result = InvoicePaymentCalculator.IsOverdue(InvoiceStatus.Issued, 5000, DueDate, today: DueDate.AddDays(1));

        Assert.True(result);
    }

    [Fact]
    public void IsOverdue_已收清就不算逾期()
    {
        var result = InvoicePaymentCalculator.IsOverdue(InvoiceStatus.Issued, 0, DueDate, today: DueDate.AddDays(30));

        Assert.False(result);
    }

    [Theory]
    [InlineData(InvoiceStatus.Draft)]
    [InlineData(InvoiceStatus.Void)]
    public void IsOverdue_草稿和作廢不算逾期(InvoiceStatus status)
    {
        var result = InvoicePaymentCalculator.IsOverdue(status, 5000, DueDate, today: DueDate.AddDays(30));

        Assert.False(result);
    }

    // ───────── 綜合 ─────────

    [Fact]
    public void Summarize_部分收款且逾期時算出正確的金額與天數()
    {
        var today = new DateOnly(2027, 1, 4);   // 跨年，逾期 15 天

        var result = InvoicePaymentCalculator.Summarize(
            InvoiceStatus.Issued,
            total: 26250,
            dueDate: DueDate,
            paymentAmounts: new[] { 10000m, 5000m },
            today: today);

        Assert.Equal(15000m, result.PaidAmount);
        Assert.Equal(11250m, result.Balance);
        Assert.Equal(PaymentStatus.PartiallyPaid, result.Status);
        Assert.True(result.IsOverdue);
        Assert.Equal(15, result.OverdueDays);
    }

    [Fact]
    public void Summarize_沒有逾期時逾期天數為0()
    {
        var result = InvoicePaymentCalculator.Summarize(
            InvoiceStatus.Issued, 26250, DueDate, Array.Empty<decimal>(), today: DueDate);

        Assert.False(result.IsOverdue);
        Assert.Equal(0, result.OverdueDays);
        Assert.Equal(26250m, result.Balance);
    }
}
