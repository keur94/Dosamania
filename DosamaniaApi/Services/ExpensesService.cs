using DosamaniaApi.DTOs;
using DosamaniaApi.Mapping;
using DosamaniaApi.Models;
using DosamaniaApi.Repositories.Interfaces;
using DosamaniaApi.Services.Interfaces;

namespace DosamaniaApi.Services;

public class ExpensesService : IExpensesService
{
    private readonly IExpenseRepository _expenseRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ExpensesService(IExpenseRepository expenseRepository, IUnitOfWork unitOfWork)
    {
        _expenseRepository = expenseRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<List<ExpenseDto>> GetAllExpensesAsync(string? date, string? startDate, string? endDate, CancellationToken cancellationToken = default)
    {
        DateTime? start = null;
        DateTime? end = null;

        if (!string.IsNullOrEmpty(startDate) && DateTime.TryParse(startDate, out var parsedStartDate))
        {
            start = parsedStartDate.Date;
            end = (!string.IsNullOrEmpty(endDate) && DateTime.TryParse(endDate, out var parsedEndDate))
                ? parsedEndDate.Date.AddDays(1)
                : start.Value.AddDays(1);
        }
        else if (!string.IsNullOrEmpty(date) && DateTime.TryParse(date, out var parsedDate))
        {
            start = parsedDate.Date;
            end = start.Value.AddDays(1);
        }

        var expenses = await _expenseRepository.GetAllAsync(start, end, cancellationToken);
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

        await _expenseRepository.AddAsync(expense, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return expense.ToDto();
    }

    public async Task<ServiceResult> DeleteExpenseAsync(int id, CancellationToken cancellationToken = default)
    {
        var expense = await _expenseRepository.GetByIdAsync(id, cancellationToken);
        if (expense == null)
        {
            return ServiceResult.NotFound();
        }

        await _expenseRepository.DeleteAsync(expense, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }
}
