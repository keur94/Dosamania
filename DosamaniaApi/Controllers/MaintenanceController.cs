using Microsoft.AspNetCore.Mvc;
using DosamaniaApi.DTOs;
using DosamaniaApi.Services.Interfaces;

namespace DosamaniaApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MaintenanceController : ControllerBase
{
    private readonly IMaintenanceService _maintenanceService;

    public MaintenanceController(IMaintenanceService maintenanceService)
    {
        _maintenanceService = maintenanceService;
    }

    [HttpPost("reset-transactions")]
    public async Task<IActionResult> ResetTransactions(CancellationToken cancellationToken)
    {
        var result = await _maintenanceService.ResetTransactionsAsync(cancellationToken);
        return Ok(result);
    }

    [HttpPost("reset-today")]
    public async Task<IActionResult> ResetToday([FromQuery] string? date, CancellationToken cancellationToken)
    {
        var result = await _maintenanceService.ResetTodayTransactionsAsync(date, cancellationToken);
        return Ok(result);
    }
}
