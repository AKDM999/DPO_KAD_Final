using System.ComponentModel.DataAnnotations;
using BudgetTracker.Api.Models;

namespace BudgetTracker.Api.DTOs;

public class CreateTransactionDTO
{
    [Required]
    [Range(0.01, double.MaxValue)]
    public decimal Amount { get; set; }
    
    public string Description { get; set; } = string.Empty;
    
    [Required]
    public TransactionType Type { get; set; }
    
    public int? CategoryId { get; set; }
    
    [Required]
    public DateTime Date { get; set; } = DateTime.UtcNow;
}

public class TransactionResponseDTO
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public TransactionType Type { get; set; }
    public int? CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public string SourceBudgetName { get; set; } = string.Empty;
}

public class UpdateTransactionDTO
{
    [Required]
    [Range(0.01, double.MaxValue)]
    public decimal Amount { get; set; }
    
    public string Description { get; set; } = string.Empty;
    
    [Required]
    public TransactionType Type { get; set; }
    
    public int? CategoryId { get; set; }
    
    [Required]
    public DateTime Date { get; set; }
}