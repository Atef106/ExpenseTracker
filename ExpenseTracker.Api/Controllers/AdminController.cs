using ExpenseTracker.Api.Data;
using ExpenseTracker.Api.DTOs;
using ExpenseTracker.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseTracker.Api.Controllers;

/// <summary>Admin-only reporting endpoints. Every action requires the Admin role.</summary>
[ApiController]
[Route("api/admin")]
[Authorize(Roles = DbSeeder.AdminRole)]
public class AdminController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IExpenseService _expenseService;

    public AdminController(IUserService userService, IExpenseService expenseService)
    {
        _userService = userService;
        _expenseService = expenseService;
    }

    /// <summary>Lists every account with its roles and expense totals.</summary>
    [HttpGet("users")]
    public async Task<ActionResult<List<AdminUserDto>>> GetUsers()
    {
        return Ok(await _userService.GetUsersAsync());
    }

    /// <summary>Lists the expenses of every user.</summary>
    [HttpGet("expenses")]
    public async Task<ActionResult<List<ExpenseDto>>> GetExpenses()
    {
        return Ok(await _expenseService.GetExpensesAsync(string.Empty, isAdmin: true));
    }
}
