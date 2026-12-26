using DosamaniaApi.DTOs;

namespace DosamaniaApi.Services;

public interface IExpensesService
{
    Task<List<ExpenseDto>> GetAllExpensesAsync(string? date, string? startDate, string? endDate, CancellationToken cancellationToken = default);
    Task<ExpenseDto> CreateExpenseAsync(CreateExpenseRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult> DeleteExpenseAsync(int id, CancellationToken cancellationToken = default);
}
