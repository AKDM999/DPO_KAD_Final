using Microsoft.AspNetCore.Identity;

namespace BudgetTracker.Api.Models;

public class User : IdentityUser
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public ICollection<Budget> OwnedBudgets { get; set; } = new List<Budget>();
    public ICollection<BudgetMember> BudgetMemberships { get; set; } = new List<BudgetMember>();
}