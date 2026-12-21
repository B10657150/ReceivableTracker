using ReceivableTracker.Api.DTOs;
using ReceivableTracker.Api.Entities;

namespace ReceivableTracker.Api.Services;

/// <summary>
/// 報表的計算規則。傳入請款單（含收款）和日期就能算出結果，不碰資料庫。
/// 只計算「已開立」的請款單；草稿和作廢不算應收。
/// </summary>
public static class ReceivableReportCalculator
{
    // ───────── 共用 ─────────

    /// <summary>某一天為止的未收金額：只扣掉那天（含）以前的收款</summary>
    public static decimal BalanceAsOf(Invoice invoice, DateOnly asOf) =>
        invoice.Total - invoice.Payments.Where(p => p.PaidDate <= asOf).Sum(p => p.Amount);

    private static IEnumerable<Invoice> OnlyIssued(IEnumerable<Invoice> invoices) =>
        invoices.Where(i => i.Status == InvoiceStatus.Issued);

    // ───────── 應收總覽 ─────────

    public static ReceivableSummaryDto Summarize(IEnumerable<Invoice> invoices, DateOnly today, int dueSoonDays)
    {
        var issued = OnlyIssued(invoices).ToList();

        var open = issued
            .Select(i => (Invoice: i, Balance: BalanceAsOf(i, today)))
            .Where(x => x.Balance > 0)
            .ToList();

        var overdue = open.Where(x => today > x.Invoice.DueDate).ToList();

        var dueSoonEnd = today.AddDays(dueSoonDays);
        var dueSoon = open
            .Where(x => x.Invoice.DueDate >= today && x.Invoice.DueDate <= dueSoonEnd)
            .ToList();

        var collectedThisMonth = issued
            .SelectMany(i => i.Payments)
            .Where(p => p.PaidDate.Year == today.Year && p.PaidDate.Month == today.Month && p.PaidDate <= today)
            .Sum(p => p.Amount);

        return new ReceivableSummaryDto(
            AsOf: today,
            TotalReceivable: open.Sum(x => x.Balance),
            OpenInvoiceCount: open.Count,
            OverdueAmount: overdue.Sum(x => x.Balance),
            OverdueInvoiceCount: overdue.Count,
            DueSoonAmount: dueSoon.Sum(x => x.Balance),
            DueSoonInvoiceCount: dueSoon.Count,
            DueSoonDays: dueSoonDays,
            CollectedThisMonth: collectedThisMonth);
    }

    /// <summary>N 天內即將到期（含今天到期）、還沒收清的請款單，依到期日排序</summary>
    public static List<Invoice> DueSoon(IEnumerable<Invoice> invoices, DateOnly today, int days)
    {
        var end = today.AddDays(days);

        return OnlyIssued(invoices)
            .Where(i => BalanceAsOf(i, today) > 0)
            .Where(i => i.DueDate >= today && i.DueDate <= end)
            .OrderBy(i => i.DueDate)
            .ThenBy(i => i.InvoiceNo)
            .ToList();
    }

    // ───────── 帳齡分析 ─────────

    /// <summary>
    /// 依「逾期天數」分組。到期日當天（0 天）和還沒到期（負數）都算未到期。
    /// </summary>
    public static AgingBucket GetBucket(int daysOverdue) => daysOverdue switch
    {
        <= 0 => AgingBucket.NotDue,
        <= 30 => AgingBucket.Days1To30,
        <= 60 => AgingBucket.Days31To60,
        <= 90 => AgingBucket.Days61To90,
        _ => AgingBucket.Over90
    };

    /// <summary>
    /// 計算某一天的帳齡。
    /// 那天之後才開立的請款單、那天之後才收到的款項都不算，這樣可以回頭看「上個月底」的帳齡。
    /// </summary>
    public static AgingReportDto Aging(IEnumerable<Invoice> invoices, DateOnly asOf)
    {
        var rows = OnlyIssued(invoices)
            .Where(i => i.IssueDate <= asOf)
            .Select(i => new
            {
                i.CustomerId,
                CustomerName = i.Customer.Name,
                Balance = BalanceAsOf(i, asOf),
                Bucket = GetBucket(asOf.DayNumber - i.DueDate.DayNumber)
            })
            .Where(x => x.Balance > 0)
            .ToList();

        var customers = rows
            .GroupBy(x => new { x.CustomerId, x.CustomerName })
            .Select(g => new CustomerAgingDto(
                g.Key.CustomerId,
                g.Key.CustomerName,
                ToAmounts(g.Select(x => (x.Bucket, x.Balance)))))
            .OrderByDescending(c => c.Amounts.Total)
            .ThenBy(c => c.CustomerName)
            .ToList();

        var totals = ToAmounts(rows.Select(x => (x.Bucket, x.Balance)));

        return new AgingReportDto(asOf, totals, customers);
    }

    private static AgingAmounts ToAmounts(IEnumerable<(AgingBucket Bucket, decimal Balance)> items)
    {
        var list = items.ToList();
        decimal Sum(AgingBucket b) => list.Where(x => x.Bucket == b).Sum(x => x.Balance);

        return new AgingAmounts(
            NotDue: Sum(AgingBucket.NotDue),
            Days1To30: Sum(AgingBucket.Days1To30),
            Days31To60: Sum(AgingBucket.Days31To60),
            Days61To90: Sum(AgingBucket.Days61To90),
            Over90: Sum(AgingBucket.Over90),
            Total: list.Sum(x => x.Balance));
    }

    // ───────── 客戶月結對帳表 ─────────

    /// <summary>
    /// 期初餘額 = 本月以前的請款總額 − 本月以前的收款總額
    /// 明細依日期排序；同一天先列請款、再列收款，累計餘額才不會出現負數。
    /// </summary>
    public static CustomerStatementDto Statement(Customer customer, IEnumerable<Invoice> invoices, int year, int month)
    {
        var start = new DateOnly(year, month, 1);
        var end = start.AddMonths(1).AddDays(-1);

        var issued = OnlyIssued(invoices).Where(i => i.CustomerId == customer.Id).ToList();
        var payments = issued.SelectMany(i => i.Payments.Select(p => (Invoice: i, Payment: p))).ToList();

        var opening =
            issued.Where(i => i.IssueDate < start).Sum(i => i.Total)
            - payments.Where(x => x.Payment.PaidDate < start).Sum(x => x.Payment.Amount);

        var invoiceLines = issued
            .Where(i => i.IssueDate >= start && i.IssueDate <= end)
            .Select(i => new
            {
                Date = i.IssueDate,
                Type = StatementLineType.Invoice,
                i.InvoiceNo,
                Description = string.IsNullOrWhiteSpace(i.Note) ? "請款" : $"請款：{i.Note}",
                Debit = i.Total,
                Credit = 0m,
                SortId = i.Id
            });

        var paymentLines = payments
            .Where(x => x.Payment.PaidDate >= start && x.Payment.PaidDate <= end)
            .Select(x => new
            {
                Date = x.Payment.PaidDate,
                Type = StatementLineType.Payment,
                x.Invoice.InvoiceNo,
                Description = string.IsNullOrWhiteSpace(x.Payment.Note)
                    ? $"收款（{MethodName(x.Payment.Method)}）"
                    : $"收款（{MethodName(x.Payment.Method)}）：{x.Payment.Note}",
                Debit = 0m,
                Credit = x.Payment.Amount,
                SortId = x.Payment.Id
            });

        var running = opening;
        var lines = invoiceLines
            .Concat(paymentLines)
            .OrderBy(x => x.Date)
            .ThenBy(x => x.Type)      // 同一天：Invoice(0) 在 Payment(1) 前面
            .ThenBy(x => x.SortId)
            .Select(x =>
            {
                running += x.Debit - x.Credit;
                return new StatementLineDto(x.Date, x.Type, x.InvoiceNo, x.Description, x.Debit, x.Credit, running);
            })
            .ToList();

        var invoiced = lines.Sum(l => l.Debit);
        var received = lines.Sum(l => l.Credit);

        return new CustomerStatementDto(
            customer.Id, customer.Name, year, month, start, end,
            OpeningBalance: opening,
            InvoicedAmount: invoiced,
            ReceivedAmount: received,
            ClosingBalance: opening + invoiced - received,
            Lines: lines);
    }

    public static string MethodName(PaymentMethod method) => method switch
    {
        PaymentMethod.BankTransfer => "匯款",
        PaymentMethod.Cash => "現金",
        PaymentMethod.Check => "支票",
        _ => "其他"
    };
}
