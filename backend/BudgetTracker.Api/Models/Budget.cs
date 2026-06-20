namespace BudgetTracker.Api.Models;

public class Budget
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsFamilyBudget { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public string OwnerId { get; set; } = string.Empty;
    public User Owner { get; set; } = null!;
    
    public ICollection<BudgetMember> Members { get; set; } = new List<BudgetMember>();
    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
    public ICollection<Category> Categories { get; set; } = new List<Category>();
}