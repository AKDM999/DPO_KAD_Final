using System.ComponentModel.DataAnnotations;

namespace BudgetTracker.Api.DTOs;

public class RegisterDTO
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
    
    [Required]
    [MinLength(6)]
    public string Password { get; set; } = string.Empty;
    
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
}

public class LoginDTO
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
    
    [Required]
    public string Password { get; set; } = string.Empty;
}

public class AuthResponseDTO
{
    public string Id { get; set; } = string.Empty;  // ДОБАВЛЕНО
    public string Token { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public DateTime Expiration { get; set; }
}

public class DeleteAccountDTO
{
    [Required]
    public string Password { get; set; } = string.Empty;
}