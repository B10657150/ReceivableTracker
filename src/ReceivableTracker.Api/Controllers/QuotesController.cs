using Microsoft.AspNetCore.Mvc;
using ReceivableTracker.Api.DTOs;
using ReceivableTracker.Api.Services;

namespace ReceivableTracker.Api.Controllers;

[ApiController]
[Route("api/quotes")]
public class QuotesController : ControllerBase
{
    private readonly IQuoteService _service;

    public QuotesController(IQuoteService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<List<QuoteSummaryDto>>> Query([FromQuery] QuoteQuery query) =>
        Ok(await _service.QueryAsync(query));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<QuoteDto>> GetById(int id) =>
        Ok(await _service.GetByIdAsync(id));

    /// <summary>建立報價單（草稿）</summary>
    [HttpPost]
    public async Task<ActionResult<QuoteDto>> Create(SaveQuoteRequest request)
    {
        var created = await _service.CreateDraftAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<QuoteDto>> Update(int id, SaveQuoteRequest request) =>
        Ok(await _service.UpdateDraftAsync(id, request));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await _service.DeleteDraftAsync(id);
        return NoContent();
    }

    [HttpPost("{id:int}/send")]
    public async Task<ActionResult<QuoteDto>> Send(int id) =>
        Ok(await _service.SendAsync(id));

    [HttpPost("{id:int}/accept")]
    public async Task<ActionResult<QuoteDto>> Accept(int id) =>
        Ok(await _service.AcceptAsync(id));

    [HttpPost("{id:int}/reject")]
    public async Task<ActionResult<QuoteDto>> Reject(int id) =>
        Ok(await _service.RejectAsync(id));

    /// <summary>轉成請款單（草稿），回傳新的請款單</summary>
    [HttpPost("{id:int}/convert")]
    public async Task<ActionResult<InvoiceDto>> Convert(int id) =>
        Ok(await _service.ConvertToInvoiceAsync(id));
}
