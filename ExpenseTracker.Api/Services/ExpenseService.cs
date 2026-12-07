using ExpenseTracker.Api.Data;
using ExpenseTracker.Api.DTOs;
using ExpenseTracker.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Api.Services;

/// <summary>
/// EF Core implementation of the expense rules: users only see and change their own rows,
/// admins see and change everything.
/// </summary>
public class ExpenseService : IExpenseService
{
    private readonly AppDbContext _db;

    public ExpenseService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<ExpenseDto>> GetExpensesAsync(string userId, bool isAdmin)
    {
        var query = _db.Expenses
            .AsNoTracking()
            .Include(e => e.Category)
            .Include(e => e.User)
            .AsQueryable();

        if (!isAdmin)
        {
            query = query.Where(e => e.UserId == userId);
        }

        var expenses = await query
            .OrderByDescending(e => e.Date)
            .ThenByDescending(e => e.Id)
            .ToListAsync();

        return expenses.Select(ToDto).ToList();
    }

    public async Task<ExpenseDto?> GetExpenseAsync(int id, string userId, bool isAdmin)
    {
        var expense = await _db.Expenses
            .AsNoTracking()
            .Include(e => e.Category)
            .Include(e => e.User)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (expense is null || (!isAdmin && expense.UserId != userId))
        {
            return null;
        }

        return ToDto(expense);
    }

    public async Task<ExpenseDto?> CreateExpenseAsync(string userId, ExpenseCreateRequest request)
    {
        var category = await _db.Categories.FindAsync(request.CategoryId);
        if (category is null)
        {
            return null;
        }

        var expense = new Expense
        {
            Amount = request.Amount,
            Description = request.Description.Trim(),
            Date = request.Date ?? DateOnly.FromDateTime(DateTime.UtcNow),
            CategoryId = category.Id,
            UserId = userId
        };

        _db.Expenses.Add(expense);
        await _db.SaveChangesAsync();

        var user = await _db.Users.FindAsync(userId);

        return new ExpenseDto(
            expense.Id,
            expense.Amount,
            expense.Description,
            expense.Date,
            category.Id,
            category.Name,
            expense.UserId,
            user?.Email ?? string.Empty);
    }

    public async Task<bool> UpdateExpenseAsync(int id, string userId, bool isAdmin, ExpenseUpdateRequest request)
    {
        var expense = await _db.Expenses.FirstOrDefaultAsync(e => e.Id == id);
        if (expense is null || (!isAdmin && expense.UserId != userId))
        {
            return false;
        }

        if (!await _db.Categories.AnyAsync(c => c.Id == request.CategoryId))
        {
            return false;
        }

        expense.Amount = request.Amount;
        expense.Description = request.Description.Trim();
        expense.Date = request.Date ?? expense.Date;
        expense.CategoryId = request.CategoryId;

        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteExpenseAsync(int id, string userId, bool isAdmin)
    {
        var expense = await _db.Expenses.FirstOrDefaultAsync(e => e.Id == id);
        if (expense is null || (!isAdmin && expense.UserId != userId))
        {
            return false;
        }

        _db.Expenses.Remove(expense);
        await _db.SaveChangesAsync();
        return true;
    }

    private static ExpenseDto ToDto(Expense expense) => new(
        expense.Id,
        expense.Amount,
        expense.Description,
        expense.Date,
        expense.CategoryId,
        expense.Category?.Name ?? string.Empty,
        expense.UserId,
        expense.User?.Email ?? string.Empty);
}
