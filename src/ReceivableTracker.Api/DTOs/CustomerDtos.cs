using System.ComponentModel.DataAnnotations;

namespace ReceivableTracker.Api.DTOs;

public record CustomerDto(
    int Id,
    string Name,
    string? ContactName,
    string? Phone,
    string? Email,
    string? TaxId,
    int PaymentTermsDays,
    DateTime CreatedAt,
    string? Address);

/// <summary>新增與修改客戶共用</summary>
public class SaveCustomerRequest
{
    [Required(ErrorMessage = "客戶名稱必填")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(50)]
    public string? ContactName { get; set; }

    [StringLength(30)]
    public string? Phone { get; set; }

    [EmailAddress(ErrorMessage = "Email 格式不正確")]
    [StringLength(100)]
    public string? Email { get; set; }

    [RegularExpression(@"^\d{8}$", ErrorMessage = "統一編號必須是 8 位數字")]
    public string? TaxId { get; set; }

    [Range(0, 180, ErrorMessage = "付款天數必須在 0～180 天之間")]
    public int PaymentTermsDays { get; set; } = 30;

    [StringLength(200)]
    public string? Address { get; set; }
}
