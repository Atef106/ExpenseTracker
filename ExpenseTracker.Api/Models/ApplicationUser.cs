using Microsoft.AspNetCore.Identity;

namespace ExpenseTracker.Api.Models;

/// <summary>
/// Application user. Identity stores credentials, roles and the auth cookie for this type.
/// </summary>
public class ApplicationUser : IdentityUser
{
    /// <summary>Name shown in the UI and in the admin user list.</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>UTC timestamp of when the account was created.</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Expenses owned by this user.</summary>
    public ICollection<Expense> Expenses { get; set; } = new List<Expense>();
}
