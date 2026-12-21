using Microsoft.AspNetCore.Mvc;
using ReceivableTracker.Api.DTOs;
using ReceivableTracker.Api.Services;

namespace ReceivableTracker.Api.Controllers;

[ApiController]
[Route("api/invoices")]
public class InvoicesController : ControllerBase
{
    private readonly IInvoiceService _service;

    public InvoicesController(IInvoiceService service)
    {
        _service = service;
    }

    /// <summary>查詢請款單，例如 /api/invoices?status=Issued&amp;from=2026-12-01&amp;to=2026-12-31</summary>
    [HttpGet]
    public async Task<ActionResult<List<InvoiceSummaryDto>>> Query([FromQuery] InvoiceQuery query) =>
        Ok(await _service.QueryAsync(query));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<InvoiceDto>> GetById(int id) =>
        Ok(await _service.GetByIdAsync(id));

    /// <summary>建立請款單（草稿）</summary>
    [HttpPost]
    public async Task<ActionResult<InvoiceDto>> Create(SaveInvoiceRequest request)
    {
        var created = await _service.CreateDraftAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>修改草稿</summary>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<InvoiceDto>> Update(int id, SaveInvoiceRequest request) =>
        Ok(await _service.UpdateDraftAsync(id, request));

    /// <summary>刪除草稿</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await _service.DeleteDraftAsync(id);
        return NoContent();
    }

    /// <summary>開立：草稿 → 已開立</summary>
    [HttpPost("{id:int}/issue")]
    public async Task<ActionResult<InvoiceDto>> Issue(int id) =>
        Ok(await _service.IssueAsync(id));

    /// <summary>作廢：已開立 → 作廢</summary>
    [HttpPost("{id:int}/void")]
    public async Task<ActionResult<InvoiceDto>> Void(int id) =>
        Ok(await _service.VoidAsync(id));
}
