namespace BudgetTracker.Api.Models;

public class BudgetMemberLink
{
    public int Id { get; set; }
    public int BudgetMemberId { get; set; }
    public BudgetMember BudgetMember { get; set; } = null!;
    public int PersonalBudgetId { get; set; }
    public Budget PersonalBudget { get; set; } = null!;
    public DateTime LinkedAt { get; set; } = DateTime.UtcNow;
}