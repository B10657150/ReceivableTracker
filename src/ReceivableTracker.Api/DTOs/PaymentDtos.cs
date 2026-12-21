using System.ComponentModel.DataAnnotations;
using ReceivableTracker.Api.Entities;

namespace ReceivableTracker.Api.DTOs;

public record PaymentDto(
    int Id,
    int InvoiceId,
    DateOnly PaidDate,
    decimal Amount,
    PaymentMethod Method,
    string? Note,
    DateTime CreatedAt);

public class AddPaymentRequest
{
    /// <summary>收款日；不填就用今天</summary>
    public DateOnly? PaidDate { get; set; }

    [Range(typeof(decimal), "1", "100000000", ErrorMessage = "收款金額必須大於 0")]
    public decimal Amount { get; set; }

    public PaymentMethod Method { get; set; } = PaymentMethod.BankTransfer;

    [StringLength(500)]
    public string? Note { get; set; }
}
