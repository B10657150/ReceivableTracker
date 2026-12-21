using System.ComponentModel.DataAnnotations;
using ReceivableTracker.Api.Entities;

namespace ReceivableTracker.Api.DTOs;

/// <summary>報價單明細（含品項）</summary>
public record QuoteDto(
    int Id,
    string QuoteNo,
    int CustomerId,
    string CustomerName,
    DateOnly QuoteDate,
    DateOnly ValidUntil,
    decimal Subtotal,
    decimal Tax,
    decimal Total,
    QuoteStatus Status,
    bool IsExpired,
    string? Note,
    int? InvoiceId,
    string? InvoiceNo,
    DateTime CreatedAt,
    List<InvoiceItemDto> Items);

/// <summary>報價單列表用</summary>
public record QuoteSummaryDto(
    int Id,
    string QuoteNo,
    int CustomerId,
    string CustomerName,
    DateOnly QuoteDate,
    DateOnly ValidUntil,
    decimal Total,
    QuoteStatus Status,
    bool IsExpired,
    int? InvoiceId,
    string? InvoiceNo);

/// <summary>新增與修改報價單（草稿）共用；品項格式和請款單相同</summary>
public class SaveQuoteRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "請選擇客戶")]
    public int CustomerId { get; set; }

    /// <summary>報價日；不填就用今天</summary>
    public DateOnly? QuoteDate { get; set; }

    /// <summary>有效天數，預設 30 天</summary>
    [Range(1, 365, ErrorMessage = "有效天數必須在 1～365 天之間")]
    public int ValidDays { get; set; } = 30;

    public bool IncludeTax { get; set; } = true;

    [StringLength(500)]
    public string? Note { get; set; }

    [MinLength(1, ErrorMessage = "報價單至少要有一個品項")]
    public List<InvoiceItemRequest> Items { get; set; } = new();
}

public class QuoteQuery
{
    public QuoteStatus? Status { get; set; }
    public int? CustomerId { get; set; }
}
