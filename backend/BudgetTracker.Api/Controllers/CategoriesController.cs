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
public class CategoriesController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public CategoriesController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetCategories(int budgetId)
    {
        var categories = await _context.Categories
            .AsNoTracking()
            .Where(c => c.BudgetId == budgetId)
            .Select(c => new CategoryResponseDTO
            {
                Id = c.Id,
                Name = c.Name,
                Color = c.Color,
                IsDefault = c.IsDefault,
                TransactionCount = c.Transactions.Count
            })
            .ToListAsync();

        return Ok(categories);
    }

    [HttpPost]
    public async Task<IActionResult> CreateCategory(int budgetId, [FromBody] CreateCategoryDTO dto)
    {
        try
        {
            var exists = await _context.Categories
                .AnyAsync(c => c.BudgetId == budgetId && c.Name == dto.Name);
            
            if (exists)
                return BadRequest(new { message = "Категория с таким названием уже существует" });

            var category = new Category
            {
                Name = dto.Name,
                Color = dto.Color,
                IsDefault = false,
                BudgetId = budgetId
            };

            _context.Categories.Add(category);
            await _context.SaveChangesAsync();

            var response = new CategoryResponseDTO
            {
                Id = category.Id,
                Name = category.Name,
                Color = category.Color,
                IsDefault = category.IsDefault,
                TransactionCount = 0
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpDelete("{categoryId}")]
    public async Task<IActionResult> DeleteCategory(int budgetId, int categoryId)
    {
        try
        {
            var category = await _context.Categories
                .FirstOrDefaultAsync(c => c.Id == categoryId && c.BudgetId == budgetId);

            if (category == null)
                return NotFound(new { message = "Категория не найдена" });

            if (category.IsDefault)
                return BadRequest(new { message = "Нельзя удалить стандартную категорию" });

            // Находим категорию "Другое" в этом бюджете
            var defaultOtherCategory = await _context.Categories
                .FirstOrDefaultAsync(c => c.BudgetId == budgetId && c.Name == "Другое" && c.IsDefault);

            if (defaultOtherCategory == null)
            {
                // Если категории "Другое" нет, создаем её
                defaultOtherCategory = new Category
                {
                    Name = "Другое",
                    Color = "#C9CBCF",
                    IsDefault = true,
                    BudgetId = budgetId
                };
                _context.Categories.Add(defaultOtherCategory);
                await _context.SaveChangesAsync();
            }

            // Переносим все транзакции в категорию "Другое"
            var transactions = await _context.Transactions
                .Where(t => t.CategoryId == categoryId)
                .ToListAsync();

            foreach (var transaction in transactions)
            {
                transaction.CategoryId = defaultOtherCategory.Id;
            }

            // Удаляем кастомную категорию
            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();

            return Ok(new 
            { 
                message = $"Категория удалена. {transactions.Count} транзакций перенесено в категорию 'Другое'",
                movedToCategoryId = defaultOtherCategory.Id,
                movedTransactionsCount = transactions.Count
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    // НОВЫЙ МЕТОД: Обновление категории
    [HttpPut("{categoryId}")]
    public async Task<IActionResult> UpdateCategory(int budgetId, int categoryId, [FromBody] CreateCategoryDTO dto)
    {
        try
        {
            var category = await _context.Categories
                .FirstOrDefaultAsync(c => c.Id == categoryId && c.BudgetId == budgetId);

            if (category == null)
                return NotFound(new { message = "Категория не найдена" });

            if (category.IsDefault)
                return BadRequest(new { message = "Нельзя изменить стандартную категорию" });

            // Проверяем уникальность имени
            var exists = await _context.Categories
                .AnyAsync(c => c.BudgetId == budgetId && c.Name == dto.Name && c.Id != categoryId);
            
            if (exists)
                return BadRequest(new { message = "Категория с таким названием уже существует" });

            category.Name = dto.Name;
            category.Color = dto.Color;
            await _context.SaveChangesAsync();

            var response = new CategoryResponseDTO
            {
                Id = category.Id,
                Name = category.Name,
                Color = category.Color,
                IsDefault = category.IsDefault,
                TransactionCount = category.Transactions.Count
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }
}