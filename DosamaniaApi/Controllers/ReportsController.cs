using Microsoft.AspNetCore.Mvc;
using DosamaniaApi.DTOs;
using DosamaniaApi.Services.Interfaces;

namespace DosamaniaApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReportsController : ControllerBase
{
    private readonly IReportsService _reportsService;

    public ReportsController(IReportsService reportsService)
    {
        _reportsService = reportsService;
    }

    [HttpGet("daily")]
    public async Task<ActionResult<DailySummaryDto>> GetDailySummary([FromQuery] string? date, CancellationToken cancellationToken)
    {
        var summary = await _reportsService.GetDailySummaryAsync(date, cancellationToken);
        return Ok(summary);
    }

    [HttpGet("range")]
    public async Task<ActionResult<DateRangeReportDto>> GetRangeReport(
        [FromQuery] string? startDate,
        [FromQuery] string? endDate,
        CancellationToken cancellationToken)
    {
        var report = await _reportsService.GetRangeReportAsync(startDate, endDate, cancellationToken);
        return Ok(report);
    }
}
