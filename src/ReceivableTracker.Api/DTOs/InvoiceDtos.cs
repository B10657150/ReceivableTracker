using System.ComponentModel.DataAnnotations;
using ReceivableTracker.Api.Entities;

namespace ReceivableTracker.Api.DTOs;

public record InvoiceItemDto(
    int Id,
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal Amount);

/// <summary>請款單明細（含品項）</summary>
public record InvoiceDto(
    int Id,
    string InvoiceNo,
    int CustomerId,
    string CustomerName,
    DateOnly IssueDate,
    DateOnly DueDate,
    decimal Subtotal,
    decimal Tax,
    decimal Total,
    InvoiceStatus Status,
    string? Note,
    DateTime CreatedAt,
    List<InvoiceItemDto> Items);

/// <summary>請款單列表用（不含品項，資料量較小）</summary>
public record InvoiceSummaryDto(
    int Id,
    string InvoiceNo,
    int CustomerId,
    string CustomerName,
    DateOnly IssueDate,
    DateOnly DueDate,
    decimal Total,
    InvoiceStatus Status);

public class InvoiceItemRequest
{
    [Required(ErrorMessage = "品項說明必填")]
    [StringLength(200)]
    public string Description { get; set; } = string.Empty;

    [Range(0.01, 1_000_000, ErrorMessage = "數量必須大於 0")]
    public decimal Quantity { get; set; }

    [Range(0, 100_000_000, ErrorMessage = "單價不可為負數")]
    public decimal UnitPrice { get; set; }
}

/// <summary>新增與修改請款單（草稿）共用</summary>
public class SaveInvoiceRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "請選擇客戶")]
    public int CustomerId { get; set; }

    /// <summary>開立日；不填就用今天</summary>
    public DateOnly? IssueDate { get; set; }

    /// <summary>是否加 5% 營業稅</summary>
    public bool IncludeTax { get; set; } = true;

    [StringLength(500)]
    public string? Note { get; set; }

    [MinLength(1, ErrorMessage = "請款單至少要有一個品項")]
    public List<InvoiceItemRequest> Items { get; set; } = new();
}

/// <summary>查詢條件</summary>
public class InvoiceQuery
{
    public InvoiceStatus? Status { get; set; }
    public int? CustomerId { get; set; }

    /// <summary>開立日起（含）</summary>
    public DateOnly? From { get; set; }

    /// <summary>開立日迄（含）</summary>
    public DateOnly? To { get; set; }
}
