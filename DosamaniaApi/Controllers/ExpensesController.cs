using Microsoft.AspNetCore.Mvc;
using DosamaniaApi.DTOs;
using DosamaniaApi.Services.Interfaces;

namespace DosamaniaApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ExpensesController : ControllerBase
{
    private readonly IExpensesService _expensesService;

    public ExpensesController(IExpensesService expensesService)
    {
        _expensesService = expensesService;
    }

    [HttpGet]
    public async Task<ActionResult<List<ExpenseDto>>> GetAll(
        [FromQuery] string? date,
        [FromQuery] string? startDate,
        [FromQuery] string? endDate,
        CancellationToken cancellationToken)
    {
        var expenses = await _expensesService.GetAllExpensesAsync(date, startDate, endDate, cancellationToken);
        return Ok(expenses);
    }

    [HttpPost]
    public async Task<ActionResult<ExpenseDto>> Create([FromBody] CreateExpenseRequest request, CancellationToken cancellationToken)
    {
        var expense = await _expensesService.CreateExpenseAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetAll), expense);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await _expensesService.DeleteExpenseAsync(id, cancellationToken);
        if (result.IsNotFound)
        {
            return NotFound();
        }

        return NoContent();
    }
}
