using Microsoft.AspNetCore.Mvc;
using ReceivableTracker.Api.Services;

namespace ReceivableTracker.Api.Controllers;

/// <summary>報價單、請款單的 PDF。瀏覽器直接開網址就能預覽，也能另存</summary>
[ApiController]
public class DocumentsController : ControllerBase
{
    private readonly IDocumentService _service;

    public DocumentsController(IDocumentService service)
    {
        _service = service;
    }

    [HttpGet("api/quotes/{id:int}/pdf")]
    public async Task<IActionResult> QuotePdf(int id)
    {
        var (pdf, fileName) = await _service.GetQuotePdfAsync(id);
        return Pdf(pdf, fileName);
    }

    [HttpGet("api/invoices/{id:int}/pdf")]
    public async Task<IActionResult> InvoicePdf(int id)
    {
        var (pdf, fileName) = await _service.GetInvoicePdfAsync(id);
        return Pdf(pdf, fileName);
    }

    /// <summary>inline：在瀏覽器分頁裡直接顯示，而不是強制下載</summary>
    private FileContentResult Pdf(byte[] pdf, string fileName)
    {
        Response.Headers.ContentDisposition = $"inline; filename=\"{fileName}\"";
        return File(pdf, "application/pdf");
    }
}
