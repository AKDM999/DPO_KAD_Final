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
public class TransactionsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public TransactionsController(ApplicationDbContext context)
    {
        _context = context;
    }

    private string GetUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> GetTransactions(int budgetId)
    {
        // Получаем транзакции основного бюджета
        var transactions = await _context.Transactions
            .AsNoTracking()
            .Include(t => t.Category)
            .Include(t => t.User)
            .Where(t => t.BudgetId == budgetId)
            .OrderByDescending(t => t.Date)
            .Select(t => new TransactionResponseDTO
            {
                Id = t.Id,
                Amount = t.Amount,
                Description = t.Description,
                Date = t.Date,
                Type = t.Type,
                CategoryId = t.CategoryId,
                CategoryName = t.Category != null ? t.Category.Name : null,
                UserId = t.UserId,
                UserEmail = t.User.Email ?? "",
                SourceBudgetName = "Основной бюджет"
            })
            .ToListAsync();

        // Проверяем, является ли бюджет семейным
        var budget = await _context.Budgets.FindAsync(budgetId);
        
        if (budget != null && budget.IsFamilyBudget)
        {
            // Получаем ID прикрепленных бюджетов через новую связь
            var linkedBudgetIds = await _context.BudgetMemberLinks
                .Where(l => l.BudgetMember.BudgetId == budgetId)
                .Select(l => l.PersonalBudgetId)
                .ToListAsync();

            if (linkedBudgetIds.Any())
            {
                var linkedTransactions = await _context.Transactions
                    .AsNoTracking()
                    .Include(t => t.Category)
                    .Include(t => t.User)
                    .Where(t => linkedBudgetIds.Contains(t.BudgetId))
                    .OrderByDescending(t => t.Date)
                    .Select(t => new TransactionResponseDTO
                    {
                        Id = t.Id,
                        Amount = t.Amount,
                        Description = t.Description,
                        Date = t.Date,
                        Type = t.Type,
                        CategoryId = t.CategoryId,
                        CategoryName = t.Category != null ? t.Category.Name : null,
                        UserId = t.UserId,
                        UserEmail = t.User.Email ?? "",
                        SourceBudgetName = t.Budget.Name
                    })
                    .ToListAsync();

                transactions.AddRange(linkedTransactions);
                transactions = transactions.OrderByDescending(t => t.Date).ToList();
            }
        }

        return Ok(transactions);
    }

    [HttpPost]
    public async Task<IActionResult> CreateTransaction(int budgetId, [FromBody] CreateTransactionDTO dto)
    {
        var transaction = new Transaction
        {
            Amount = dto.Amount,
            Description = dto.Description ?? "",
            Date = dto.Date,
            Type = dto.Type,
            BudgetId = budgetId,
            CategoryId = dto.CategoryId,
            UserId = GetUserId()
        };

        _context.Transactions.Add(transaction);
        await _context.SaveChangesAsync();

        var created = await _context.Transactions
            .AsNoTracking()
            .Include(t => t.Category)
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.Id == transaction.Id);

        return Ok(new TransactionResponseDTO
        {
            Id = created!.Id,
            Amount = created.Amount,
            Description = created.Description,
            Date = created.Date,
            Type = created.Type,
            CategoryId = created.CategoryId,
            CategoryName = created.Category?.Name,
            UserId = created.UserId,
            UserEmail = created.User?.Email ?? "",
            SourceBudgetName = "Основной бюджет"
        });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateTransaction(int budgetId, int id, [FromBody] UpdateTransactionDTO dto)
    {
        try
        {
            var transaction = await _context.Transactions
                .Include(t => t.Category)
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.Id == id && t.BudgetId == budgetId);

            if (transaction == null)
                return NotFound(new { message = "Транзакция не найдена" });

            // Проверяем права на редактирование
            var userId = GetUserId();
            if (transaction.UserId != userId)
                return Forbid();

            // Обновляем поля
            transaction.Amount = dto.Amount;
            transaction.Description = dto.Description ?? "";
            transaction.Date = dto.Date;
            transaction.Type = dto.Type;
            transaction.CategoryId = dto.CategoryId;

            await _context.SaveChangesAsync();

            var response = new TransactionResponseDTO
            {
                Id = transaction.Id,
                Amount = transaction.Amount,
                Description = transaction.Description,
                Date = transaction.Date,
                Type = transaction.Type,
                CategoryId = transaction.CategoryId,
                CategoryName = transaction.Category?.Name,
                UserId = transaction.UserId,
                UserEmail = transaction.User?.Email ?? ""
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteTransaction(int budgetId, int id)
    {
        var transaction = await _context.Transactions
            .FirstOrDefaultAsync(t => t.Id == id && t.BudgetId == budgetId);

        if (transaction == null)
            return NotFound();

        _context.Transactions.Remove(transaction);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}