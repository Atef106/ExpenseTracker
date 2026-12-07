using System.Security.Claims;
using ExpenseTracker.Api.Data;
using ExpenseTracker.Api.DTOs;
using ExpenseTracker.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseTracker.Api.Controllers;

/// <summary>
/// CRUD for expenses. A normal user only reaches their own rows; an admin reaches every row.
/// </summary>
[ApiController]
[Route("api/expenses")]
[Authorize]
public class ExpensesController : ControllerBase
{
    private readonly IExpenseService _expenseService;

    public ExpensesController(IExpenseService expenseService)
    {
        _expenseService = expenseService;
    }

    private string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("The request has no user identifier.");

    private bool IsAdmin => User.IsInRole(DbSeeder.AdminRole);

    /// <summary>Lists expenses: the caller's own, or every expense for an admin.</summary>
    [HttpGet]
    public async Task<ActionResult<List<ExpenseDto>>> GetAll()
    {
        var expenses = await _expenseService.GetExpensesAsync(CurrentUserId, IsAdmin);
        return Ok(expenses);
    }

    /// <summary>Returns one expense the caller is allowed to see.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ExpenseDto>> GetById(int id)
    {
        var expense = await _expenseService.GetExpenseAsync(id, CurrentUserId, IsAdmin);
        if (expense is null)
        {
            return NotFound(new { message = "Expense not found." });
        }

        return Ok(expense);
    }

    /// <summary>Creates an expense owned by the signed-in user.</summary>
    [HttpPost]
    public async Task<ActionResult<ExpenseDto>> Create([FromBody] ExpenseCreateRequest request)
    {
        var created = await _expenseService.CreateExpenseAsync(CurrentUserId, request);
        if (created is null)
        {
            return BadRequest(new { message = "Unknown category." });
        }

        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Updates an expense the caller owns (or any expense when the caller is an admin).</summary>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ExpenseDto>> Update(int id, [FromBody] ExpenseUpdateRequest request)
    {
        var updated = await _expenseService.UpdateExpenseAsync(id, CurrentUserId, IsAdmin, request);
        if (!updated)
        {
            return NotFound(new { message = "Expense not found or category is unknown." });
        }

        var expense = await _expenseService.GetExpenseAsync(id, CurrentUserId, IsAdmin);
        return Ok(expense);
    }

    /// <summary>Deletes an expense the caller owns (or any expense when the caller is an admin).</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _expenseService.DeleteExpenseAsync(id, CurrentUserId, IsAdmin);
        if (!deleted)
        {
            return NotFound(new { message = "Expense not found." });
        }

        return NoContent();
    }
}
