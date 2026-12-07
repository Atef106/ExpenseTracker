using System.ComponentModel.DataAnnotations;

namespace ExpenseTracker.Api.Models;

/// <summary>
/// A spending category. Categories are shared by all users and seeded at startup.
/// </summary>
public class Category
{
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty;

    public ICollection<Expense> Expenses { get; set; } = new List<Expense>();
}
