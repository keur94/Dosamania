using Microsoft.AspNetCore.Mvc;
using DosamaniaApi.DTOs;
using DosamaniaApi.Services.Interfaces;

namespace DosamaniaApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TablesController : ControllerBase
{
    private readonly ITablesService _tablesService;

    public TablesController(ITablesService tablesService)
    {
        _tablesService = tablesService;
    }

    [HttpGet]
    public async Task<ActionResult<List<TableDto>>> GetAll(CancellationToken cancellationToken)
    {
        var tables = await _tablesService.GetAllTablesAsync(cancellationToken);
        return Ok(tables);
    }

    [HttpPut("{id}/status")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] string status, CancellationToken cancellationToken)
    {
        var result = await _tablesService.UpdateTableStatusAsync(id, status, cancellationToken);
        if (result.IsNotFound)
        {
            return NotFound();
        }

        return NoContent();
    }
}
