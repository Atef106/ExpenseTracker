using ExpenseTracker.Api.DTOs;

namespace ExpenseTracker.Api.Services;

/// <summary>
/// Business rules for expenses. Every method is scoped to the calling user unless the caller is an admin.
/// </summary>
public interface IExpenseService
{
    Task<List<ExpenseDto>> GetExpensesAsync(string userId, bool isAdmin);

    Task<ExpenseDto?> GetExpenseAsync(int id, string userId, bool isAdmin);

    Task<ExpenseDto?> CreateExpenseAsync(string userId, ExpenseCreateRequest request);

    Task<bool> UpdateExpenseAsync(int id, string userId, bool isAdmin, ExpenseUpdateRequest request);

    Task<bool> DeleteExpenseAsync(int id, string userId, bool isAdmin);
}
