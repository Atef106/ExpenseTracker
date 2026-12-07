using ExpenseTracker.Api.DTOs;

namespace ExpenseTracker.Api.Services;

/// <summary>Admin-only user reporting.</summary>
public interface IUserService
{
    Task<List<AdminUserDto>> GetUsersAsync();
}
