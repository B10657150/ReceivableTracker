namespace ReceivableTracker.Api.DTOs;

// ───────── 應收總覽 ─────────

/// <summary>老闆一打開就想看的數字</summary>
public record ReceivableSummaryDto(
    DateOnly AsOf,
    decimal TotalReceivable,       // 未收總額
    int OpenInvoiceCount,          // 還沒收清的請款單張數
    decimal OverdueAmount,         // 逾期未收金額
    int OverdueInvoiceCount,
    decimal DueSoonAmount,         // N 天內即將到期的未收金額
    int DueSoonInvoiceCount,
    int DueSoonDays,
    decimal CollectedThisMonth);   // 本月已收款

// ───────── 帳齡分析 ─────────

public enum AgingBucket
{
    NotDue = 0,      // 未到期
    Days1To30 = 1,   // 逾期 1–30 天
    Days31To60 = 2,  // 逾期 31–60 天
    Days61To90 = 3,  // 逾期 61–90 天
    Over90 = 4       // 逾期 90 天以上
}

public record AgingAmounts(
    decimal NotDue,
    decimal Days1To30,
    decimal Days31To60,
    decimal Days61To90,
    decimal Over90,
    decimal Total);

public record CustomerAgingDto(
    int CustomerId,
    string CustomerName,
    AgingAmounts Amounts);

public record AgingReportDto(
    DateOnly AsOf,
    AgingAmounts Totals,
    List<CustomerAgingDto> Customers);

// ───────── 客戶月結對帳表 ─────────

public enum StatementLineType
{
    Invoice = 0,  // 請款（應收增加）
    Payment = 1   // 收款（應收減少）
}

public record StatementLineDto(
    DateOnly Date,
    StatementLineType Type,
    string InvoiceNo,
    string Description,
    decimal Debit,     // 借方：請款金額
    decimal Credit,    // 貸方：收款金額
    decimal Balance);  // 累計餘額

public record CustomerStatementDto(
    int CustomerId,
    string CustomerName,
    int Year,
    int Month,
    DateOnly PeriodStart,
    DateOnly PeriodEnd,
    decimal OpeningBalance,   // 期初餘額
    decimal InvoicedAmount,   // 本期請款
    decimal ReceivedAmount,   // 本期收款
    decimal ClosingBalance,   // 期末餘額
    List<StatementLineDto> Lines);
