using System.ComponentModel.DataAnnotations;

namespace BudgetTracker.Api.DTOs;

public class CreateBudgetDTO
{
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;
    
    public string Description { get; set; } = string.Empty;
    public bool IsFamilyBudget { get; set; }
}

public class BudgetResponseDTO
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsFamilyBudget { get; set; }
    public string OwnerId { get; set; } = string.Empty;
    public string OwnerEmail { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public int MembersCount { get; set; }
    public decimal TotalIncome { get; set; }
    public decimal TotalExpenses { get; set; }
    public List<BudgetMemberDTO> Members { get; set; } = new();
}

public class BudgetMemberDTO
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime JoinedAt { get; set; }
    public List<LinkedBudgetDTO> LinkedBudgets { get; set; } = new();
}

public class LinkedBudgetDTO
{
    public int LinkId { get; set; }
    public int BudgetId { get; set; }
    public string BudgetName { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    public DateTime LinkedAt { get; set; }
}

public class LinkPersonalBudgetDTO
{
    [Required]
    public int PersonalBudgetId { get; set; }
}

public class AddMemberWithBudgetsDTO
{
    [Required]
    [EmailAddress]
    public string UserEmail { get; set; } = string.Empty;
    
    public List<int>? PersonalBudgetIds { get; set; }
}

public class PersonalBudgetDTO
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Balance { get; set; }
}