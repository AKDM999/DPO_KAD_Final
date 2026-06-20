using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BudgetTracker.Api.Data;
using BudgetTracker.Api.DTOs;
using BudgetTracker.Api.Models;

namespace BudgetTracker.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/budgets/{budgetId}/[controller]")]
public class AnalyticsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public AnalyticsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet("overview")]
    public async Task<IActionResult> GetOverview(int budgetId, [FromQuery] string period = "month")
    {
        var now = DateTime.UtcNow;
        DateTime startDate = period switch
        {
            "halfyear" => now.AddMonths(-6),
            "year" => now.AddYears(-1),
            _ => new DateTime(now.Year, now.Month, 1)
        };

        // Получаем все транзакции семейного бюджета
        var transactions = await _context.Transactions
            .Include(t => t.Category)
            .Where(t => t.BudgetId == budgetId && t.Date >= startDate)
            .ToListAsync();

        // Если это семейный бюджет, добавляем транзакции из прикрепленных личных бюджетов
        var budget = await _context.Budgets
            .Include(b => b.Members)
                .ThenInclude(m => m.LinkedBudgets)
            .FirstOrDefaultAsync(b => b.Id == budgetId);

        if (budget != null && budget.IsFamilyBudget)
        {
            // Получаем ID всех прикрепленных бюджетов через новую связь
            var linkedBudgetIds = budget.Members
                .SelectMany(m => m.LinkedBudgets)
                .Select(lb => lb.PersonalBudgetId)
                .Distinct()
                .ToList();

            if (linkedBudgetIds.Any())
            {
                var linkedTransactions = await _context.Transactions
                    .Include(t => t.Category)
                    .Where(t => linkedBudgetIds.Contains(t.BudgetId) && t.Date >= startDate)
                    .ToListAsync();
                
                transactions.AddRange(linkedTransactions);
            }
        }

        // Income timeline
        var incomeTimeline = transactions
            .Where(t => t.Type == TransactionType.Income)
            .GroupBy(t => new { t.Date.Year, t.Date.Month })
            .Select(g => new MonthlyDataDTO
            {
                Date = $"{g.Key.Year}-{g.Key.Month:D2}",
                Total = g.Sum(t => t.Amount)
            })
            .OrderBy(g => g.Date)
            .ToList();

        // Expense timeline
        var expenseTimeline = transactions
            .Where(t => t.Type == TransactionType.Expense)
            .GroupBy(t => new { t.Date.Year, t.Date.Month })
            .Select(g => new MonthlyDataDTO
            {
                Date = $"{g.Key.Year}-{g.Key.Month:D2}",
                Total = g.Sum(t => t.Amount)
            })
            .OrderBy(g => g.Date)
            .ToList();

        // Expense pie
        var expensePie = transactions
            .Where(t => t.Type == TransactionType.Expense && t.CategoryId != null)
            .GroupBy(t => new { t.Category!.Name, t.Category.Color })
            .Select(g => new CategoryExpenseDTO
            {
                CategoryName = g.Key.Name,
                Color = g.Key.Color,
                Total = g.Sum(t => t.Amount)
            })
            .OrderByDescending(g => g.Total)
            .ToList();

        var totalIncome = transactions.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount);
        var totalExpenses = transactions.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount);

        return Ok(new AnalyticsResponseDTO
        {
            IncomeTimeline = incomeTimeline,
            ExpenseTimeline = expenseTimeline,
            ExpensePie = expensePie,
            TotalIncome = totalIncome,
            TotalExpenses = totalExpenses,
            Balance = totalIncome - totalExpenses
        });
    }

    [HttpGet("family-summary")]
    public async Task<IActionResult> GetFamilySummary(int budgetId)
    {
        try
        {
            var budget = await _context.Budgets.FindAsync(budgetId);
            if (budget == null)
                return NotFound("Budget not found");

            if (!budget.IsFamilyBudget)
                return BadRequest("This is not a family budget");

            // Получаем ID прикрепленных личных бюджетов через новую таблицу связей
            var linkedBudgets = await _context.BudgetMemberLinks
                .Where(l => l.BudgetMember.BudgetId == budgetId)
                .Select(l => new
                {
                    l.Id,
                    l.PersonalBudgetId,
                    BudgetName = l.PersonalBudget.Name,
                    MemberEmail = l.BudgetMember.User.Email ?? "Unknown",
                    TotalIncome = l.PersonalBudget.Transactions
                        .Where(t => t.Type == TransactionType.Income)
                        .Sum(t => t.Amount),
                    TotalExpenses = l.PersonalBudget.Transactions
                        .Where(t => t.Type == TransactionType.Expense)
                        .Sum(t => t.Amount),
                    l.LinkedAt
                })
                .ToListAsync();

            return Ok(new
            {
                BudgetId = budgetId,
                BudgetName = budget.Name,
                LinkedBudgetsCount = linkedBudgets.Count,
                LinkedBudgets = linkedBudgets
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }
}