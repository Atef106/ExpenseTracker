using ExpenseTracker.Api.Data;
using ExpenseTracker.Api.DTOs;
using ExpenseTracker.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Api.Services;

/// <summary>
/// Builds the admin user list: every account with its roles and its expense totals.
/// Totals are summed in memory because SQLite cannot aggregate decimals on the server.
/// </summary>
public class UserService : IUserService
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public UserService(AppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<List<AdminUserDto>> GetUsersAsync()
    {
        var users = await _db.Users.AsNoTracking().OrderBy(u => u.Email).ToListAsync();

        var expenseRows = await _db.Expenses
            .AsNoTracking()
            .Select(e => new { e.UserId, e.Amount })
            .ToListAsync();

        var totals = expenseRows
            .GroupBy(e => e.UserId)
            .ToDictionary(g => g.Key, g => (Count: g.Count(), Amount: g.Sum(x => x.Amount)));

        var result = new List<AdminUserDto>(users.Count);
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            var (count, amount) = totals.TryGetValue(user.Id, out var value) ? value : (0, 0m);

            result.Add(new AdminUserDto(
                user.Id,
                user.Email ?? string.Empty,
                user.DisplayName,
                roles.ToArray(),
                count,
                amount,
                user.CreatedAt));
        }

        return result;
    }
}
