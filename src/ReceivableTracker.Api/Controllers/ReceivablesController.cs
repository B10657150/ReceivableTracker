using Microsoft.AspNetCore.Mvc;
using ReceivableTracker.Api.DTOs;
using ReceivableTracker.Api.Services;

namespace ReceivableTracker.Api.Controllers;

[ApiController]
public class ReceivablesController : ControllerBase
{
    private readonly IReportService _service;

    public ReceivablesController(IReportService service)
    {
        _service = service;
    }

    /// <summary>應收總覽：未收總額、逾期、即將到期、本月收款</summary>
    [HttpGet("api/receivables/summary")]
    public async Task<ActionResult<ReceivableSummaryDto>> Summary([FromQuery] int dueSoonDays = 7) =>
        Ok(await _service.GetSummaryAsync(dueSoonDays));

    /// <summary>N 天內即將到期的請款單</summary>
    [HttpGet("api/receivables/upcoming")]
    public async Task<ActionResult<List<InvoiceSummaryDto>>> Upcoming([FromQuery] int days = 7) =>
        Ok(await _service.GetDueSoonAsync(days));

    /// <summary>帳齡分析，例如 ?asOf=2026-11-30 看上個月底的帳齡</summary>
    [HttpGet("api/receivables/aging")]
    public async Task<ActionResult<AgingReportDto>> Aging([FromQuery] DateOnly? asOf) =>
        Ok(await _service.GetAgingAsync(asOf));

    /// <summary>客戶月結對帳表，不填年月就是本月</summary>
    [HttpGet("api/customers/{customerId:int}/statement")]
    public async Task<ActionResult<CustomerStatementDto>> Statement(
        int customerId, [FromQuery] int? year, [FromQuery] int? month) =>
        Ok(await _service.GetStatementAsync(customerId, year, month));
}
