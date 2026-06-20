namespace BudgetTracker.Api.Models;

public class BudgetMember
{
    public int Id { get; set; }
    public int BudgetId { get; set; }
    public Budget Budget { get; set; } = null!;
    
    public string UserId { get; set; } = string.Empty;
    public User User { get; set; } = null!;
    
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
    
    // Новая связь - много прикрепленных бюджетов
    public ICollection<BudgetMemberLink> LinkedBudgets { get; set; } = new List<BudgetMemberLink>();
}