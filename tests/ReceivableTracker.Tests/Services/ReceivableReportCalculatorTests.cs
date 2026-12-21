using ReceivableTracker.Api.DTOs;
using ReceivableTracker.Api.Entities;
using ReceivableTracker.Api.Services;

namespace ReceivableTracker.Tests.Services;

public class ReceivableReportCalculatorTests
{
    private static readonly DateOnly Today = new(2026, 12, 21);

    private static readonly Customer Daan = new() { Id = 1, Name = "大安水電行" };
    private static readonly Customer Xinyi = new() { Id = 2, Name = "信義裝潢工程" };

    private int _nextId = 1;

    /// <summary>直接組一張請款單，payments 是 (收款日, 金額)</summary>
    private Invoice MakeInvoice(
        Customer customer,
        DateOnly issueDate,
        DateOnly dueDate,
        decimal total,
        InvoiceStatus status = InvoiceStatus.Issued,
        string? note = null,
        (DateOnly Date, decimal Amount)[]? payments = null)
    {
        var id = _nextId++;
        var invoice = new Invoice
        {
            Id = id,
            InvoiceNo = $"INV-{issueDate:yyyyMM}-{id:D4}",
            Customer = customer,
            CustomerId = customer.Id,
            IssueDate = issueDate,
            DueDate = dueDate,
            Total = total,
            Status = status,
            Note = note
        };

        foreach (var (date, amount) in payments ?? Array.Empty<(DateOnly, decimal)>())
        {
            invoice.Payments.Add(new Payment
            {
                Id = _nextId++,
                Invoice = invoice,
                InvoiceId = id,
                PaidDate = date,
                Amount = amount,
                Method = PaymentMethod.BankTransfer
            });
        }

        return invoice;
    }

    private static DateOnly D(int y, int m, int d) => new(y, m, d);

    /// <summary>收款清單：Paid((日期, 金額), (日期, 金額))</summary>
    private static (DateOnly Date, decimal Amount)[] Paid(params (DateOnly Date, decimal Amount)[] payments) => payments;

    // ───────── 應收總覽 ─────────

    [Fact]
    public void Summarize_正確計算未收逾期即將到期與本月收款()
    {
        var invoices = new List<Invoice>
        {
            // 逾期：12/10 到期，收了 3000，還欠 7000
            MakeInvoice(Daan, D(2026, 11, 10), D(2026, 12, 10), 10000, payments: Paid((D(2026, 12, 15), 3000))),
            // 即將到期：12/25 到期，未收 5000
            MakeInvoice(Daan, D(2026, 11, 25), D(2026, 12, 25), 5000),
            // 還早：1/31 到期，未收 8000
            MakeInvoice(Xinyi, D(2026, 12, 1), D(2027, 1, 31), 8000),
            // 已收清：本月收了 2000，不算應收但算本月收款
            MakeInvoice(Xinyi, D(2026, 11, 1), D(2026, 12, 1), 2000, payments: Paid((D(2026, 12, 5), 2000))),
            // 上個月收清的，不算本月收款
            MakeInvoice(Xinyi, D(2026, 10, 1), D(2026, 10, 31), 1000, payments: Paid((D(2026, 11, 30), 1000))),
            // 草稿和作廢不算
            MakeInvoice(Daan, D(2026, 12, 1), D(2026, 12, 1), 99999, InvoiceStatus.Draft),
            MakeInvoice(Daan, D(2026, 12, 1), D(2026, 12, 1), 88888, InvoiceStatus.Void),
        };

        var result = ReceivableReportCalculator.Summarize(invoices, Today, dueSoonDays: 7);

        Assert.Equal(Today, result.AsOf);
        Assert.Equal(20000m, result.TotalReceivable);
        Assert.Equal(3, result.OpenInvoiceCount);
        Assert.Equal(7000m, result.OverdueAmount);
        Assert.Equal(1, result.OverdueInvoiceCount);
        Assert.Equal(5000m, result.DueSoonAmount);
        Assert.Equal(1, result.DueSoonInvoiceCount);
        Assert.Equal(5000m, result.CollectedThisMonth);   // 3000 + 2000
    }

    [Fact]
    public void Summarize_沒有任何請款單時全部為0()
    {
        var result = ReceivableReportCalculator.Summarize(new List<Invoice>(), Today, 7);

        Assert.Equal(0m, result.TotalReceivable);
        Assert.Equal(0, result.OpenInvoiceCount);
        Assert.Equal(0m, result.CollectedThisMonth);
    }

    [Fact]
    public void DueSoon_今天到期和第N天到期都算_第N加1天不算()
    {
        var dueToday = MakeInvoice(Daan, D(2026, 12, 1), Today, 1000);
        var dueDay7 = MakeInvoice(Daan, D(2026, 12, 1), Today.AddDays(7), 1000);
        var dueDay8 = MakeInvoice(Daan, D(2026, 12, 1), Today.AddDays(8), 1000);
        var overdue = MakeInvoice(Daan, D(2026, 11, 1), Today.AddDays(-1), 1000);

        var result = ReceivableReportCalculator.DueSoon(
            new[] { dueDay7, dueDay8, overdue, dueToday }, Today, days: 7);

        Assert.Equal(new[] { dueToday.Id, dueDay7.Id }, result.Select(i => i.Id));   // 依到期日排序
    }

    [Fact]
    public void DueSoon_已收清的不列入()
    {
        var paid = MakeInvoice(Daan, D(2026, 12, 1), Today.AddDays(3), 1000, payments: Paid((D(2026, 12, 10), 1000)));

        var result = ReceivableReportCalculator.DueSoon(new[] { paid }, Today, 7);

        Assert.Empty(result);
    }

    // ───────── 帳齡分組 ─────────

    [Theory]
    [InlineData(-10, AgingBucket.NotDue)]
    [InlineData(0, AgingBucket.NotDue)]       // 到期日當天
    [InlineData(1, AgingBucket.Days1To30)]
    [InlineData(30, AgingBucket.Days1To30)]
    [InlineData(31, AgingBucket.Days31To60)]
    [InlineData(60, AgingBucket.Days31To60)]
    [InlineData(61, AgingBucket.Days61To90)]
    [InlineData(90, AgingBucket.Days61To90)]
    [InlineData(91, AgingBucket.Over90)]
    [InlineData(400, AgingBucket.Over90)]
    public void GetBucket_依逾期天數分組(int daysOverdue, AgingBucket expected)
    {
        Assert.Equal(expected, ReceivableReportCalculator.GetBucket(daysOverdue));
    }

    // ───────── 帳齡分析 ─────────

    [Fact]
    public void Aging_各區間金額與總計正確()
    {
        var invoices = new List<Invoice>
        {
            MakeInvoice(Daan, D(2026, 12, 1), D(2026, 12, 31), 1000),                                // 未到期
            MakeInvoice(Daan, D(2026, 11, 1), D(2026, 12, 1), 2000),                                 // 逾期 20 天
            MakeInvoice(Xinyi, D(2026, 10, 1), D(2026, 11, 1), 3000, payments: Paid((D(2026, 12, 1), 500))), // 逾期 50 天，剩 2500
            MakeInvoice(Xinyi, D(2026, 9, 1), D(2026, 10, 1), 4000),                                 // 逾期 81 天
            MakeInvoice(Xinyi, D(2026, 6, 1), D(2026, 7, 1), 5000),                                  // 逾期 173 天
        };

        var result = ReceivableReportCalculator.Aging(invoices, Today);

        Assert.Equal(1000m, result.Totals.NotDue);
        Assert.Equal(2000m, result.Totals.Days1To30);
        Assert.Equal(2500m, result.Totals.Days31To60);
        Assert.Equal(4000m, result.Totals.Days61To90);
        Assert.Equal(5000m, result.Totals.Over90);
        Assert.Equal(14500m, result.Totals.Total);
    }

    [Fact]
    public void Aging_依客戶分組並依總額由大到小排序()
    {
        var invoices = new List<Invoice>
        {
            MakeInvoice(Daan, D(2026, 12, 1), D(2026, 12, 31), 1000),
            MakeInvoice(Xinyi, D(2026, 11, 1), D(2026, 12, 1), 6000),
            MakeInvoice(Xinyi, D(2026, 12, 1), D(2026, 12, 31), 500),
        };

        var result = ReceivableReportCalculator.Aging(invoices, Today);

        Assert.Equal(2, result.Customers.Count);
        Assert.Equal("信義裝潢工程", result.Customers[0].CustomerName);
        Assert.Equal(6500m, result.Customers[0].Amounts.Total);
        Assert.Equal(500m, result.Customers[0].Amounts.NotDue);
        Assert.Equal(6000m, result.Customers[0].Amounts.Days1To30);
        Assert.Equal("大安水電行", result.Customers[1].CustomerName);
    }

    [Fact]
    public void Aging_已收清的客戶不列出()
    {
        var invoices = new List<Invoice>
        {
            MakeInvoice(Daan, D(2026, 11, 1), D(2026, 12, 1), 1000, payments: Paid((D(2026, 12, 5), 1000))),
        };

        var result = ReceivableReportCalculator.Aging(invoices, Today);

        Assert.Empty(result.Customers);
        Assert.Equal(0m, result.Totals.Total);
    }

    [Fact]
    public void Aging_回看過去日期時不計入之後的收款與之後開立的請款單()
    {
        var asOf = D(2026, 11, 30);
        var invoices = new List<Invoice>
        {
            // 11/30 時還沒收款（12/5 才收），所以 11/30 的帳齡要算全額
            MakeInvoice(Daan, D(2026, 10, 1), D(2026, 10, 31), 3000, payments: Paid((D(2026, 12, 5), 3000))),
            // 12/1 才開立，11/30 時還不存在
            MakeInvoice(Daan, D(2026, 12, 1), D(2026, 12, 31), 9999),
        };

        var result = ReceivableReportCalculator.Aging(invoices, asOf);

        Assert.Equal(asOf, result.AsOf);
        Assert.Equal(3000m, result.Totals.Total);
        Assert.Equal(3000m, result.Totals.Days1To30);   // 10/31 到期，11/30 時逾期 30 天
    }

    // ───────── 客戶月結對帳表 ─────────

    [Fact]
    public void Statement_期初明細累計餘額與期末都正確()
    {
        var invoices = new List<Invoice>
        {
            // 11 月：請款 10000，11 月收 4000、12 月收 6000
            MakeInvoice(Daan, D(2026, 11, 5), D(2026, 12, 5), 10000, note: "浴室翻修",
                payments: Paid((D(2026, 11, 20), 4000), (D(2026, 12, 3), 6000))),
            // 12 月：請款 5000，12 月收 2000
            MakeInvoice(Daan, D(2026, 12, 10), D(2027, 1, 9), 5000,
                payments: Paid((D(2026, 12, 18), 2000))),
            // 1 月才開立，不在 12 月對帳表
            MakeInvoice(Daan, D(2027, 1, 3), D(2027, 2, 2), 7000),
            // 別的客戶，不列入
            MakeInvoice(Xinyi, D(2026, 12, 1), D(2026, 12, 31), 8000),
        };

        var result = ReceivableReportCalculator.Statement(Daan, invoices, 2026, 12);

        Assert.Equal(D(2026, 12, 1), result.PeriodStart);
        Assert.Equal(D(2026, 12, 31), result.PeriodEnd);
        Assert.Equal(6000m, result.OpeningBalance);     // 10000 − 4000
        Assert.Equal(5000m, result.InvoicedAmount);
        Assert.Equal(8000m, result.ReceivedAmount);     // 6000 + 2000
        Assert.Equal(3000m, result.ClosingBalance);     // 6000 + 5000 − 8000

        Assert.Equal(3, result.Lines.Count);
        Assert.Equal(StatementLineType.Payment, result.Lines[0].Type);   // 12/3 收款
        Assert.Equal(0m, result.Lines[0].Balance);
        Assert.Equal(StatementLineType.Invoice, result.Lines[1].Type);   // 12/10 請款
        Assert.Equal(5000m, result.Lines[1].Balance);
        Assert.Equal(StatementLineType.Payment, result.Lines[2].Type);   // 12/18 收款
        Assert.Equal(3000m, result.Lines[2].Balance);
    }

    [Fact]
    public void Statement_同一天先列請款再列收款()
    {
        var invoices = new List<Invoice>
        {
            MakeInvoice(Daan, D(2026, 12, 10), D(2027, 1, 9), 5000, payments: Paid((D(2026, 12, 10), 5000))),
        };

        var result = ReceivableReportCalculator.Statement(Daan, invoices, 2026, 12);

        Assert.Equal(StatementLineType.Invoice, result.Lines[0].Type);
        Assert.Equal(5000m, result.Lines[0].Balance);
        Assert.Equal(StatementLineType.Payment, result.Lines[1].Type);
        Assert.Equal(0m, result.Lines[1].Balance);
    }

    [Fact]
    public void Statement_說明文字包含備註與收款方式()
    {
        var invoices = new List<Invoice>
        {
            MakeInvoice(Daan, D(2026, 12, 10), D(2027, 1, 9), 5000, note: "廚房漏水", payments: Paid((D(2026, 12, 15), 1000))),
        };

        var result = ReceivableReportCalculator.Statement(Daan, invoices, 2026, 12);

        Assert.Equal("請款：廚房漏水", result.Lines[0].Description);
        Assert.Equal("收款（匯款）", result.Lines[1].Description);
    }

    [Fact]
    public void Statement_二月月底日期正確()
    {
        var result = ReceivableReportCalculator.Statement(Daan, new List<Invoice>(), 2028, 2);

        Assert.Equal(D(2028, 2, 29), result.PeriodEnd);   // 2028 是閏年
        Assert.Empty(result.Lines);
        Assert.Equal(0m, result.ClosingBalance);
    }

    [Fact]
    public void Statement_作廢的請款單不列入()
    {
        var invoices = new List<Invoice>
        {
            MakeInvoice(Daan, D(2026, 12, 10), D(2027, 1, 9), 5000, InvoiceStatus.Void),
        };

        var result = ReceivableReportCalculator.Statement(Daan, invoices, 2026, 12);

        Assert.Empty(result.Lines);
    }
}
