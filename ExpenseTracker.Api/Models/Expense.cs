using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ExpenseTracker.Api.Models;

/// <summary>
/// A single expense. Every expense belongs to exactly one user.
/// </summary>
public class Expense
{
    public int Id { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Amount { get; set; }

    [Required]
    [MaxLength(200)]
    public string Description { get; set; } = string.Empty;

    /// <summary>Date the money was spent (no time component).</summary>
    public DateOnly Date { get; set; }

    public int CategoryId { get; set; }

    public Category? Category { get; set; }

    /// <summary>Owner of the expense.</summary>
    public string UserId { get; set; } = string.Empty;

    public ApplicationUser? User { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
