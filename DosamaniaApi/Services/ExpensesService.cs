using Microsoft.EntityFrameworkCore;
using DosamaniaApi.Data;
using DosamaniaApi.DTOs;
using DosamaniaApi.Mapping;
using DosamaniaApi.Models;

namespace DosamaniaApi.Services;

public class ExpensesService : IExpensesService
{
    private readonly DosamaniaDbContext _db;

    public ExpensesService(DosamaniaDbContext db)
    {
        _db = db;
    }

    public async Task<List<ExpenseDto>> GetAllExpensesAsync(string? date, string? startDate, string? endDate, CancellationToken cancellationToken = default)
    {
        var query = _db.Expenses.AsQueryable();

        if (!string.IsNullOrEmpty(startDate) && DateTime.TryParse(startDate, out var parsedStartDate))
        {
            var start = parsedStartDate.Date;
            var end = (!string.IsNullOrEmpty(endDate) && DateTime.TryParse(endDate, out var parsedEndDate))
                ? parsedEndDate.Date.AddDays(1)
                : start.AddDays(1);
            query = query.Where(e => e.Date >= start && e.Date < end);
        }
        else if (!string.IsNullOrEmpty(date) && DateTime.TryParse(date, out var parsedDate))
        {
            var start = parsedDate.Date;
            var end = start.AddDays(1);
            query = query.Where(e => e.Date >= start && e.Date < end);
        }

        var expenses = await query
            .OrderByDescending(e => e.Date)
            .ToListAsync(cancellationToken);

        return expenses.Select(e => e.ToDto()).ToList();
    }

    public async Task<ExpenseDto> CreateExpenseAsync(CreateExpenseRequest request, CancellationToken cancellationToken = default)
    {
        var expense = new Expense
        {
            Description = request.Description,
            Amount = request.Amount,
            Date = request.Date ?? DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };

        _db.Expenses.Add(expense);
        await _db.SaveChangesAsync(cancellationToken);

        return expense.ToDto();
    }

    public async Task<ServiceResult> DeleteExpenseAsync(int id, CancellationToken cancellationToken = default)
    {
        var expense = await _db.Expenses.FindAsync(new object[] { id }, cancellationToken);
        if (expense == null)
        {
            return ServiceResult.NotFound();
        }

        _db.Expenses.Remove(expense);
        await _db.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }
}
