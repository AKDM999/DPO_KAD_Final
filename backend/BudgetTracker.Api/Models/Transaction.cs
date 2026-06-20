namespace BudgetTracker.Api.Models;

public enum TransactionType
{
    Expense = 0,
    Income = 1
}

public class Transaction
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public TransactionType Type { get; set; }
    
    public int BudgetId { get; set; }
    public Budget Budget { get; set; } = null!;
    
    public int? CategoryId { get; set; }
    public Category? Category { get; set; }
    
    public string UserId { get; set; } = string.Empty;
    public User User { get; set; } = null!;
}