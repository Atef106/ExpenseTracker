using System.ComponentModel.DataAnnotations;

namespace ExpenseTracker.Api.DTOs;

/// <summary>Payload for creating an account.</summary>
public class RegisterRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MinLength(6)]
    [MaxLength(100)]
    public string Password { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? DisplayName { get; set; }
}

/// <summary>Payload for signing in.</summary>
public class LoginRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

/// <summary>Public shape of the signed-in user.</summary>
public record UserDto(string Id, string Email, string DisplayName, bool IsAdmin);
