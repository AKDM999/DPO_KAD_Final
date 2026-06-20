namespace BudgetTracker.Api.DTOs;

public class AnalyticsResponseDTO
{
    public List<MonthlyDataDTO> IncomeTimeline { get; set; } = new();
    public List<MonthlyDataDTO> ExpenseTimeline { get; set; } = new();
    public List<CategoryExpenseDTO> ExpensePie { get; set; } = new();
    public decimal TotalIncome { get; set; }
    public decimal TotalExpenses { get; set; }
    public decimal Balance { get; set; }
}

public class MonthlyDataDTO
{
    public string Date { get; set; } = string.Empty;
    public decimal Total { get; set; }
}

public class CategoryExpenseDTO
{
    public string CategoryName { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public decimal Total { get; set; }
}

public class FamilyAnalyticsResponseDTO
{
    public BudgetAnalyticsDTO FamilyBudget { get; set; } = new();
    public List<BudgetAnalyticsDTO> LinkedPersonalBudgets { get; set; } = new();
}

public class BudgetAnalyticsDTO
{
    public int BudgetId { get; set; }
    public string BudgetName { get; set; } = string.Empty;
    public decimal TotalIncome { get; set; }
    public decimal TotalExpenses { get; set; }
    public decimal Balance { get; set; }
    public List<CategoryExpenseDTO> CategoryExpenses { get; set; } = new();
}