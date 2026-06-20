using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BudgetTracker.Api.Data;
using BudgetTracker.Api.DTOs;
using BudgetTracker.Api.Models;
using BudgetTracker.Api.Services;

namespace BudgetTracker.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly UserManager<User> _userManager;
    private readonly SignInManager<User> _signInManager;
    private readonly IJwtService _jwtService;
    private readonly ApplicationDbContext _context;

    public AuthController(
        UserManager<User> userManager,
        SignInManager<User> signInManager,
        IJwtService jwtService,
        ApplicationDbContext context)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _jwtService = jwtService;
        _context = context;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDTO dto)
    {
        var user = new User
        {
            UserName = dto.Email,
            Email = dto.Email,
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            CreatedAt = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, dto.Password);

        if (!result.Succeeded)
            return BadRequest(result.Errors);

        var token = await _jwtService.GenerateToken(user);

        return Ok(new AuthResponseDTO
        {
            Id = user.Id,
            Token = token,
            Email = user.Email!,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Expiration = DateTime.UtcNow.AddHours(1)
        });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDTO dto)
    {
        var user = await _userManager.FindByEmailAsync(dto.Email);
        if (user == null)
            return Unauthorized(new { message = "Неверный email или пароль" });

        var result = await _signInManager.CheckPasswordSignInAsync(user, dto.Password, false);
        if (!result.Succeeded)
            return Unauthorized(new { message = "Неверный email или пароль" });

        var token = await _jwtService.GenerateToken(user);

        return Ok(new AuthResponseDTO
        {
            Id = user.Id,
            Token = token,
            Email = user.Email!,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Expiration = DateTime.UtcNow.AddHours(1)
        });
    }

    // НОВЫЙ МЕТОД: Получение профиля
    [Authorize]
    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var user = await _userManager.FindByIdAsync(userId!);

        if (user == null)
            return NotFound();

        return Ok(new
        {
            user.Id,
            user.Email,
            user.FirstName,
            user.LastName,
            user.CreatedAt,
            BudgetsCount = await _context.Budgets.CountAsync(b => b.OwnerId == userId)
        });
    }

    // НОВЫЙ МЕТОД: Удаление аккаунта
    [Authorize]
    [HttpDelete("account")]
    public async Task<IActionResult> DeleteAccount([FromBody] DeleteAccountDTO dto)
    {
        try
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var user = await _userManager.FindByIdAsync(userId!);

            if (user == null)
                return NotFound(new { message = "Пользователь не найден" });

            // Проверяем пароль перед удалением
            var passwordValid = await _userManager.CheckPasswordAsync(user, dto.Password);
            if (!passwordValid)
                return BadRequest(new { message = "Неверный пароль" });

            // 1. Удаляем связи BudgetMemberLinks для всех бюджетов пользователя
            var memberIds = await _context.BudgetMembers
                .Where(bm => bm.UserId == userId)
                .Select(bm => bm.Id)
                .ToListAsync();

            var links = await _context.BudgetMemberLinks
                .Where(l => memberIds.Contains(l.BudgetMemberId))
                .ToListAsync();
            
            _context.BudgetMemberLinks.RemoveRange(links);
            await _context.SaveChangesAsync();

            // 2. Удаляем участия в семейных бюджетах
            var memberships = await _context.BudgetMembers
                .Where(bm => bm.UserId == userId)
                .ToListAsync();
            
            _context.BudgetMembers.RemoveRange(memberships);
            await _context.SaveChangesAsync();

            // 3. Получаем все бюджеты пользователя
            var userBudgets = await _context.Budgets
                .Where(b => b.OwnerId == userId)
                .ToListAsync();

            foreach (var budget in userBudgets)
            {
                // Отвязываем категории от транзакций
                var transactions = await _context.Transactions
                    .Where(t => t.BudgetId == budget.Id)
                    .ToListAsync();
                
                foreach (var t in transactions)
                {
                    t.CategoryId = null;
                }
                await _context.SaveChangesAsync();

                // Удаляем категории бюджета
                var categories = await _context.Categories
                    .Where(c => c.BudgetId == budget.Id)
                    .ToListAsync();
                _context.Categories.RemoveRange(categories);

                // Удаляем транзакции бюджета
                _context.Transactions.RemoveRange(transactions);

                // Удаляем участников бюджета
                var budgetMembers = await _context.BudgetMembers
                    .Where(bm => bm.BudgetId == budget.Id)
                    .ToListAsync();
                
                var budgetLinks = await _context.BudgetMemberLinks
                    .Where(l => budgetMembers.Select(bm => bm.Id).Contains(l.BudgetMemberId))
                    .ToListAsync();
                
                _context.BudgetMemberLinks.RemoveRange(budgetLinks);
                _context.BudgetMembers.RemoveRange(budgetMembers);
            }

            await _context.SaveChangesAsync();

            // 4. Удаляем бюджеты
            _context.Budgets.RemoveRange(userBudgets);
            await _context.SaveChangesAsync();

            // 5. Удаляем транзакции пользователя в других бюджетах
            var userTransactions = await _context.Transactions
                .Where(t => t.UserId == userId)
                .ToListAsync();
            
            _context.Transactions.RemoveRange(userTransactions);
            await _context.SaveChangesAsync();

            // 6. Наконец, удаляем пользователя
            var result = await _userManager.DeleteAsync(user);
            if (!result.Succeeded)
                return BadRequest(result.Errors);

            return Ok(new { message = "Аккаунт успешно удален" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }
}