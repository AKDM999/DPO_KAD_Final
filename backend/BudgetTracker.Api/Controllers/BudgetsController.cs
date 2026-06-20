using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BudgetTracker.Api.DTOs;
using BudgetTracker.Api.Services;
using BudgetTracker.Api.Data;

namespace BudgetTracker.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class BudgetsController : ControllerBase
{
    private readonly IBudgetService _budgetService;
    private readonly ApplicationDbContext _context;

    public BudgetsController(IBudgetService budgetService, ApplicationDbContext context)
    {
        _budgetService = budgetService;
        _context = context;
    }

    private string GetUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpPost]
    public async Task<IActionResult> CreateBudget([FromBody] CreateBudgetDTO dto)
    {
        var result = await _budgetService.CreateBudget(GetUserId(), dto);
        return CreatedAtAction(nameof(GetBudget), new { id = result.Id }, result);
    }

    [HttpGet]
    public async Task<IActionResult> GetUserBudgets()
    {
        var budgets = await _budgetService.GetUserBudgets(GetUserId());
        return Ok(budgets);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetBudget(int id)
    {
        var budget = await _budgetService.GetBudget(id, GetUserId());
        if (budget == null)
            return NotFound();
        return Ok(budget);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteBudget(int id)
    {
        try
        {
            await _budgetService.DeleteBudget(id, GetUserId());
            return Ok(new { message = "Budget deleted successfully" });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (KeyNotFoundException)
        {
            return NotFound("Budget not found");
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    // Поиск пользователя по email
    [HttpGet("find-user")]
    public async Task<IActionResult> FindUser([FromQuery] string email)
    {
        var user = await _context.Users
            .Where(u => u.Email == email)
            .Select(u => new { u.Id, u.Email, u.FirstName, u.LastName })
            .FirstOrDefaultAsync();

        if (user == null)
            return NotFound(new { message = "Пользователь не найден" });

        var budgets = await _budgetService.GetPersonalBudgets(user.Id);
        
        return Ok(new
        {
            user.Id,
            user.Email,
            user.FirstName,
            user.LastName,
            budgets
        });
    }

    // Добавление участника с бюджетами
    [HttpPost("{familyBudgetId}/members")]
    public async Task<IActionResult> AddMember(int familyBudgetId, [FromBody] AddMemberWithBudgetsDTO dto)
    {
        try
        {
            var member = await _budgetService.AddMemberWithBudgets(
                familyBudgetId, 
                dto.UserEmail, 
                dto.PersonalBudgetIds ?? new List<int>(), 
                GetUserId()
            );
            return Ok(member);
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    // Прикрепление личного бюджета
    [HttpPost("{familyBudgetId}/members/{memberId}/link")]
    public async Task<IActionResult> LinkPersonalBudget(
        int familyBudgetId, 
        int memberId, 
        [FromBody] LinkPersonalBudgetDTO dto)
    {
        try
        {
            await _budgetService.LinkPersonalBudget(familyBudgetId, memberId, dto.PersonalBudgetId, GetUserId());
            return Ok(new { message = "Budget linked successfully" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    // Открепление личного бюджета
    [HttpDelete("{familyBudgetId}/links/{linkId}")]
    public async Task<IActionResult> UnlinkBudget(int familyBudgetId, int linkId)
    {
        try
        {
            await _budgetService.UnlinkPersonalBudget(familyBudgetId, linkId, GetUserId());
            return Ok(new { message = "Budget unlinked successfully" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    // Получение личных бюджетов текущего пользователя
    [HttpGet("personal")]
    public async Task<IActionResult> GetPersonalBudgets()
    {
        var budgets = await _budgetService.GetPersonalBudgets(GetUserId());
        return Ok(budgets);
    }

    // Получение личных бюджетов другого пользователя
    [HttpGet("user/{userId}/personal")]
    public async Task<IActionResult> GetUserPersonalBudgets(string userId)
    {
        try
        {
            var budgets = await _budgetService.GetPersonalBudgets(userId);
            return Ok(budgets);
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}