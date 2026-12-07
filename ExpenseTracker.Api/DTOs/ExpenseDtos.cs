using System.ComponentModel.DataAnnotations;

namespace ExpenseTracker.Api.DTOs;

/// <summary>Expense as returned by the API.</summary>
public record ExpenseDto(
    int Id,
    decimal Amount,
    string Description,
    DateOnly Date,
    int CategoryId,
    string CategoryName,
    string UserId,
    string UserEmail);

/// <summary>Payload for creating an expense.</summary>
public class ExpenseCreateRequest
{
    [Range(0.01, 100_000_000)]
    public decimal Amount { get; set; }

    [Required]
    [MaxLength(200)]
    public string Description { get; set; } = string.Empty;

    /// <summary>Optional; defaults to today when omitted.</summary>
    public DateOnly? Date { get; set; }

    [Range(1, int.MaxValue)]
    public int CategoryId { get; set; }
}

/// <summary>Payload for updating an expense. Same shape as create.</summary>
public class ExpenseUpdateRequest
{
    [Range(0.01, 100_000_000)]
    public decimal Amount { get; set; }

    [Required]
    [MaxLength(200)]
    public string Description { get; set; } = string.Empty;

    public DateOnly? Date { get; set; }

    [Range(1, int.MaxValue)]
    public int CategoryId { get; set; }
}

/// <summary>Category as returned by the API.</summary>
public record CategoryDto(int Id, string Name);

/// <summary>User row for the admin page.</summary>
public record AdminUserDto(
    string Id,
    string Email,
    string DisplayName,
    string[] Roles,
    int ExpenseCount,
    decimal TotalAmount,
    DateTime CreatedAt);
