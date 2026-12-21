using Microsoft.AspNetCore.Mvc;
using ReceivableTracker.Api.DTOs;
using ReceivableTracker.Api.Services;

namespace ReceivableTracker.Api.Controllers;

[ApiController]
public class PaymentsController : ControllerBase
{
    private readonly IPaymentService _service;

    public PaymentsController(IPaymentService service)
    {
        _service = service;
    }

    /// <summary>新增收款，回傳更新後的請款單</summary>
    [HttpPost("api/invoices/{invoiceId:int}/payments")]
    public async Task<ActionResult<InvoiceDto>> Add(int invoiceId, AddPaymentRequest request) =>
        Ok(await _service.AddPaymentAsync(invoiceId, request));

    /// <summary>查詢某張請款單的收款紀錄</summary>
    [HttpGet("api/invoices/{invoiceId:int}/payments")]
    public async Task<ActionResult<List<PaymentDto>>> GetByInvoice(int invoiceId) =>
        Ok(await _service.GetPaymentsAsync(invoiceId));

    /// <summary>刪除收款紀錄</summary>
    [HttpDelete("api/payments/{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await _service.DeletePaymentAsync(id);
        return NoContent();
    }
}
