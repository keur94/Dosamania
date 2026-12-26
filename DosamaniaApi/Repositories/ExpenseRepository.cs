using Microsoft.EntityFrameworkCore;
using DosamaniaApi.Data;
using DosamaniaApi.Models;
using DosamaniaApi.Repositories.Interfaces;

namespace DosamaniaApi.Repositories;

public class ExpenseRepository : IExpenseRepository
{
    private readonly DosamaniaDbContext _db;

    public ExpenseRepository(DosamaniaDbContext db)
    {
        _db = db;
    }

    public Task<List<Expense>> GetAllAsync(DateTime? start = null, DateTime? end = null, CancellationToken cancellationToken = default)
    {
        var query = _db.Expenses.AsQueryable();

        if (start.HasValue && end.HasValue)
        {
            query = query.Where(e => e.Date >= start.Value && e.Date < end.Value);
        }

        return query
            .OrderByDescending(e => e.Date)
            .ToListAsync(cancellationToken);
    }

    public async Task<Expense?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _db.Expenses.FindAsync([id], cancellationToken);
    }

    public async Task<decimal> GetTotalAmountAsync(DateTime start, DateTime end, CancellationToken cancellationToken = default)
    {
        return await _db.Expenses
            .Where(e => e.Date >= start && e.Date < end)
            .SumAsync(e => (decimal?)e.Amount, cancellationToken) ?? 0m;
    }

    public Task AddAsync(Expense expense, CancellationToken cancellationToken = default)
    {
        _db.Expenses.Add(expense);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Expense expense, CancellationToken cancellationToken = default)
    {
        _db.Expenses.Update(expense);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Expense expense, CancellationToken cancellationToken = default)
    {
        _db.Expenses.Remove(expense);
        return Task.CompletedTask;
    }

    public Task DeleteRangeAsync(IEnumerable<Expense> expenses, CancellationToken cancellationToken = default)
    {
        _db.Expenses.RemoveRange(expenses);
        return Task.CompletedTask;
    }
}
