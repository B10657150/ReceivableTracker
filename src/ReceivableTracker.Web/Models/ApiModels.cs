namespace ReceivableTracker.Web.Models;

// 前端自己的資料模型，欄位和 API 回傳的 JSON 對應。
// 前後端分開定義，API 內部改名或重構時不會直接影響前端。

// ───────── 列舉 ─────────

public enum InvoiceStatus { Draft, Issued, Void }

public enum PaymentStatus { NotApplicable, Unpaid, PartiallyPaid, Paid }

public enum PaymentMethod { BankTransfer, Cash, Check, Other }

public enum StatementLineType { Invoice, Payment }

public enum QuoteStatus { Draft, Sent, Accepted, Rejected }

// ───────── 客戶 ─────────

public class CustomerDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ContactName { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? TaxId { get; set; }
    public int PaymentTermsDays { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? Address { get; set; }
}

public class SaveCustomerRequest
{
    public string Name { get; set; } = string.Empty;
    public string? ContactName { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? TaxId { get; set; }
    public int PaymentTermsDays { get; set; } = 30;
    public string? Address { get; set; }
}

// ───────── 請款單 ─────────

/// <summary>品項（請款單與報價單共用）</summary>
public class InvoiceItemDto
{
    public int Id { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? Unit { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Amount { get; set; }
}

public class PaymentDto
{
    public int Id { get; set; }
    public int InvoiceId { get; set; }
    public DateOnly PaidDate { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class InvoiceSummaryDto
{
    public int Id { get; set; }
    public string InvoiceNo { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public DateOnly IssueDate { get; set; }
    public DateOnly DueDate { get; set; }
    public decimal Total { get; set; }
    public InvoiceStatus Status { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal Balance { get; set; }
    public PaymentStatus PaymentStatus { get; set; }
    public bool IsOverdue { get; set; }
    public int OverdueDays { get; set; }
}

public class InvoiceDto : InvoiceSummaryDto
{
    public decimal Subtotal { get; set; }
    public decimal Tax { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<InvoiceItemDto> Items { get; set; } = new();
    public List<PaymentDto> Payments { get; set; } = new();
}

/// <summary>新增品項（請款單與報價單共用）</summary>
public class LineItemRequest
{
    public string Description { get; set; } = string.Empty;
    public string? Unit { get; set; }
    public decimal Quantity { get; set; } = 1;
    public decimal UnitPrice { get; set; }
}

public class SaveInvoiceRequest
{
    public int CustomerId { get; set; }
    public DateOnly? IssueDate { get; set; }
    public bool IncludeTax { get; set; } = true;
    public string? Note { get; set; }
    public List<LineItemRequest> Items { get; set; } = new();
}

public class AddPaymentRequest
{
    public DateOnly? PaidDate { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; } = PaymentMethod.BankTransfer;
    public string? Note { get; set; }
}

// ───────── 報價單 ─────────

public class QuoteSummaryDto
{
    public int Id { get; set; }
    public string QuoteNo { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public DateOnly QuoteDate { get; set; }
    public DateOnly ValidUntil { get; set; }
    public decimal Total { get; set; }
    public QuoteStatus Status { get; set; }
    public bool IsExpired { get; set; }
    public int? InvoiceId { get; set; }
    public string? InvoiceNo { get; set; }
}

public class QuoteDto : QuoteSummaryDto
{
    public decimal Subtotal { get; set; }
    public decimal Tax { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<InvoiceItemDto> Items { get; set; } = new();
}

public class SaveQuoteRequest
{
    public int CustomerId { get; set; }
    public DateOnly? QuoteDate { get; set; }
    public int ValidDays { get; set; } = 30;
    public bool IncludeTax { get; set; } = true;
    public string? Note { get; set; }
    public List<LineItemRequest> Items { get; set; } = new();
}

// ───────── 報表 ─────────

public class ReceivableSummaryDto
{
    public DateOnly AsOf { get; set; }
    public decimal TotalReceivable { get; set; }
    public int OpenInvoiceCount { get; set; }
    public decimal OverdueAmount { get; set; }
    public int OverdueInvoiceCount { get; set; }
    public decimal DueSoonAmount { get; set; }
    public int DueSoonInvoiceCount { get; set; }
    public int DueSoonDays { get; set; }
    public decimal CollectedThisMonth { get; set; }
}

public class AgingAmounts
{
    public decimal NotDue { get; set; }
    public decimal Days1To30 { get; set; }
    public decimal Days31To60 { get; set; }
    public decimal Days61To90 { get; set; }
    public decimal Over90 { get; set; }
    public decimal Total { get; set; }
}

public class CustomerAgingDto
{
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public AgingAmounts Amounts { get; set; } = new();
}

public class AgingReportDto
{
    public DateOnly AsOf { get; set; }
    public AgingAmounts Totals { get; set; } = new();
    public List<CustomerAgingDto> Customers { get; set; } = new();
}

public class StatementLineDto
{
    public DateOnly Date { get; set; }
    public StatementLineType Type { get; set; }
    public string InvoiceNo { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
    public decimal Balance { get; set; }
}

public class CustomerStatementDto
{
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public int Year { get; set; }
    public int Month { get; set; }
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    public decimal OpeningBalance { get; set; }
    public decimal InvoicedAmount { get; set; }
    public decimal ReceivedAmount { get; set; }
    public decimal ClosingBalance { get; set; }
    public List<StatementLineDto> Lines { get; set; } = new();
}

// ───────── 錯誤 ─────────

/// <summary>API 回傳的錯誤格式（ProblemDetails / ValidationProblemDetails）</summary>
public class ApiProblem
{
    public string? Title { get; set; }
    public string? Detail { get; set; }
    public int? Status { get; set; }
    public Dictionary<string, string[]>? Errors { get; set; }
}
