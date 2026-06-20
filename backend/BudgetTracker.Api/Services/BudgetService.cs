using Microsoft.EntityFrameworkCore;
using BudgetTracker.Api.Data;
using BudgetTracker.Api.DTOs;
using BudgetTracker.Api.Models;

namespace BudgetTracker.Api.Services;

public interface IBudgetService
{
    Task<BudgetResponseDTO> CreateBudget(string userId, CreateBudgetDTO dto);
    Task<List<BudgetResponseDTO>> GetUserBudgets(string userId);
    Task<BudgetResponseDTO?> GetBudget(int budgetId, string userId);
    Task DeleteBudget(int budgetId, string userId);
    Task AddMember(int familyBudgetId, string userEmail, string ownerId);
    Task<BudgetMemberDTO> AddMemberWithBudgets(int familyBudgetId, string userEmail, List<int> personalBudgetIds, string ownerId);
    Task LinkPersonalBudget(int familyBudgetId, int memberId, int personalBudgetId, string userId);
    Task UnlinkPersonalBudget(int familyBudgetId, int linkId, string userId);
    Task<List<PersonalBudgetDTO>> GetPersonalBudgets(string userId);
    Task InitializeDefaultCategories(int budgetId);
}

public class BudgetService : IBudgetService
{
    private readonly ApplicationDbContext _context;

    public BudgetService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<BudgetResponseDTO> CreateBudget(string userId, CreateBudgetDTO dto)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null)
            throw new Exception("User not found");

        var budget = new Budget
        {
            Name = dto.Name,
            Description = dto.Description,
            IsFamilyBudget = dto.IsFamilyBudget,
            OwnerId = userId,
            CreatedAt = DateTime.UtcNow
        };

        _context.Budgets.Add(budget);
        await _context.SaveChangesAsync();

        var member = new BudgetMember
        {
            BudgetId = budget.Id,
            UserId = userId,
            JoinedAt = DateTime.UtcNow
        };
        _context.BudgetMembers.Add(member);
        await _context.SaveChangesAsync();

        await InitializeDefaultCategories(budget.Id);

        return await GetBudgetResponse(budget.Id, userId);
    }

    public async Task DeleteBudget(int budgetId, string userId)
{
    var budget = await _context.Budgets.FindAsync(budgetId);

    if (budget == null)
        throw new KeyNotFoundException("Budget not found");

    if (budget.OwnerId != userId)
        throw new UnauthorizedAccessException("Only the owner can delete this budget");

    // Используем SQL для удаления в правильном порядке
    await _context.Database.ExecuteSqlRawAsync(@"
        DELETE FROM BudgetMemberLinks WHERE BudgetMemberId IN (SELECT Id FROM BudgetMembers WHERE BudgetId = {0});
        DELETE FROM BudgetMembers WHERE BudgetId = {0};
        UPDATE Transactions SET CategoryId = NULL WHERE BudgetId = {0};
        DELETE FROM Categories WHERE BudgetId = {0};
        DELETE FROM Transactions WHERE BudgetId = {0};
        DELETE FROM Budgets WHERE Id = {0};
    ", budgetId);
}

    public async Task<List<BudgetResponseDTO>> GetUserBudgets(string userId)
    {
        var budgetIds = await _context.BudgetMembers
            .Where(bm => bm.UserId == userId)
            .Select(bm => bm.BudgetId)
            .Union(_context.Budgets.Where(b => b.OwnerId == userId).Select(b => b.Id))
            .Distinct()
            .ToListAsync();

        var result = new List<BudgetResponseDTO>();
        foreach (var id in budgetIds)
        {
            var budget = await GetBudgetResponse(id, userId);
            if (budget != null)
                result.Add(budget);
        }

        return result;
    }

    public async Task<BudgetResponseDTO?> GetBudget(int budgetId, string userId)
    {
        return await GetBudgetResponse(budgetId, userId);
    }

    public async Task AddMember(int familyBudgetId, string userEmail, string ownerId)
    {
        var budget = await _context.Budgets.FindAsync(familyBudgetId);
        if (budget == null || !budget.IsFamilyBudget)
            throw new Exception("Family budget not found");
        
        if (budget.OwnerId != ownerId)
            throw new Exception("Only the owner can add members");

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == userEmail);
        if (user == null)
            throw new Exception("User not found");

        var existingMember = await _context.BudgetMembers
            .FirstOrDefaultAsync(bm => bm.BudgetId == familyBudgetId && bm.UserId == user.Id);
        
        if (existingMember != null)
            throw new Exception("User is already a member");

        var member = new BudgetMember
        {
            BudgetId = familyBudgetId,
            UserId = user.Id,
            JoinedAt = DateTime.UtcNow
        };

        _context.BudgetMembers.Add(member);
        await _context.SaveChangesAsync();
    }

    public async Task LinkPersonalBudget(int familyBudgetId, int memberId, int personalBudgetId, string userId)
    {
        var member = await _context.BudgetMembers
            .FirstOrDefaultAsync(m => m.Id == memberId && m.BudgetId == familyBudgetId);

        if (member == null)
            throw new Exception("Member not found");

        var personalBudget = await _context.Budgets
            .FirstOrDefaultAsync(b => b.Id == personalBudgetId && b.OwnerId == member.UserId && !b.IsFamilyBudget);

        if (personalBudget == null)
            throw new Exception("Personal budget not found or not owned by this user");

        // Проверяем, не прикреплен ли уже этот бюджет этим участником
        var existingLink = await _context.BudgetMemberLinks
            .AnyAsync(l => l.BudgetMemberId == memberId && l.PersonalBudgetId == personalBudgetId);

        if (existingLink)
            throw new Exception("This budget is already linked");

        var link = new BudgetMemberLink
        {
            BudgetMemberId = memberId,
            PersonalBudgetId = personalBudgetId,
            LinkedAt = DateTime.UtcNow
        };

        _context.BudgetMemberLinks.Add(link);
        await _context.SaveChangesAsync();
    }

    public async Task UnlinkPersonalBudget(int familyBudgetId, int linkId, string userId)
    {
        var link = await _context.BudgetMemberLinks
            .Include(l => l.BudgetMember)
            .FirstOrDefaultAsync(l => l.Id == linkId && l.BudgetMember.BudgetId == familyBudgetId);

        if (link == null)
            throw new Exception("Link not found");

        var budget = await _context.Budgets.FindAsync(familyBudgetId);
        if (budget == null)
            throw new Exception("Budget not found");

        // Проверяем права: владелец семейного бюджета или владелец личного бюджета
        if (budget.OwnerId != userId && link.BudgetMember.UserId != userId)
            throw new Exception("You don't have permission to unlink this budget");

        _context.BudgetMemberLinks.Remove(link);
        await _context.SaveChangesAsync();
    }

    public async Task<List<PersonalBudgetDTO>> GetPersonalBudgets(string userId)
    {
        return await _context.Budgets
            .Where(b => b.OwnerId == userId && !b.IsFamilyBudget)
            .Select(b => new PersonalBudgetDTO
            {
                Id = b.Id,
                Name = b.Name,
                Balance = b.Transactions
                    .Where(t => t.Type == TransactionType.Income)
                    .Sum(t => t.Amount) 
                    - b.Transactions
                    .Where(t => t.Type == TransactionType.Expense)
                    .Sum(t => t.Amount)
            })
            .ToListAsync();
    }

    public async Task<BudgetMemberDTO> AddMemberWithBudgets(
        int familyBudgetId, 
        string userEmail, 
        List<int> personalBudgetIds, 
        string ownerId)
    {
        var budget = await _context.Budgets.FindAsync(familyBudgetId);
        if (budget == null || !budget.IsFamilyBudget)
            throw new Exception("Family budget not found");
        
        if (budget.OwnerId != ownerId)
            throw new Exception("Only the owner can add members");

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == userEmail);
        if (user == null)
            throw new Exception("User not found");

        // Проверяем, не является ли уже участником
        var existingMember = await _context.BudgetMembers
            .FirstOrDefaultAsync(bm => bm.BudgetId == familyBudgetId && bm.UserId == user.Id);
        
        if (existingMember != null)
            throw new Exception("User is already a member");

        // Добавляем участника
        var member = new BudgetMember
        {
            BudgetId = familyBudgetId,
            UserId = user.Id,
            JoinedAt = DateTime.UtcNow
        };

        _context.BudgetMembers.Add(member);
        await _context.SaveChangesAsync();

        // Прикрепляем выбранные личные бюджеты
        var linkedBudgets = new List<LinkedBudgetDTO>();
        
        if (personalBudgetIds != null && personalBudgetIds.Any())
        {
            foreach (var budgetId in personalBudgetIds)
            {
                var personalBudget = await _context.Budgets
                    .FirstOrDefaultAsync(b => b.Id == budgetId && b.OwnerId == user.Id && !b.IsFamilyBudget);

                if (personalBudget != null)
                {
                    // Проверяем, не прикреплен ли уже этот бюджет
                    var existingLink = await _context.BudgetMemberLinks
                        .AnyAsync(l => l.BudgetMemberId == member.Id && l.PersonalBudgetId == budgetId);

                    if (!existingLink)
                    {
                        var link = new BudgetMemberLink
                        {
                            BudgetMemberId = member.Id,
                            PersonalBudgetId = budgetId,
                            LinkedAt = DateTime.UtcNow
                        };
                        _context.BudgetMemberLinks.Add(link);
                        
                        linkedBudgets.Add(new LinkedBudgetDTO
                        {
                            BudgetId = personalBudget.Id,
                            BudgetName = personalBudget.Name,
                            Balance = personalBudget.Transactions
                                .Where(t => t.Type == TransactionType.Income)
                                .Sum(t => t.Amount) 
                                - personalBudget.Transactions
                                .Where(t => t.Type == TransactionType.Expense)
                                .Sum(t => t.Amount),
                            LinkedAt = DateTime.UtcNow
                        });
                    }
                }
            }
            
            if (linkedBudgets.Any())
            {
                await _context.SaveChangesAsync();
                
                // Обновляем LinkId после сохранения
                var savedLinks = await _context.BudgetMemberLinks
                    .Where(l => l.BudgetMemberId == member.Id)
                    .ToListAsync();
                
                foreach (var link in linkedBudgets)
                {
                    var savedLink = savedLinks.FirstOrDefault(l => l.PersonalBudgetId == link.BudgetId);
                    if (savedLink != null)
                    {
                        link.LinkId = savedLink.Id;
                    }
                }
            }
        }

        return new BudgetMemberDTO
        {
            Id = member.Id,
            UserId = member.UserId,
            Email = user.Email ?? "",
            JoinedAt = member.JoinedAt,
            LinkedBudgets = linkedBudgets
        };
    }

    public async Task InitializeDefaultCategories(int budgetId)
    {
        var defaultCategories = new List<Category>
        {
            new() { Name = "Коммунальные услуги", Color = "#FF6384", IsDefault = true, BudgetId = budgetId },
            new() { Name = "Еда", Color = "#36A2EB", IsDefault = true, BudgetId = budgetId },
            new() { Name = "Одежда", Color = "#FFCE56", IsDefault = true, BudgetId = budgetId },
            new() { Name = "Транспорт", Color = "#4BC0C0", IsDefault = true, BudgetId = budgetId },
            new() { Name = "Развлечения", Color = "#9966FF", IsDefault = true, BudgetId = budgetId },
            new() { Name = "Здоровье", Color = "#FF9F40", IsDefault = true, BudgetId = budgetId },
            new() { Name = "Другое", Color = "#C9CBCF", IsDefault = true, BudgetId = budgetId }
        };

        _context.Categories.AddRange(defaultCategories);
        await _context.SaveChangesAsync();
    }

    private async Task<BudgetResponseDTO?> GetBudgetResponse(int budgetId, string userId)
    {
        var budget = await _context.Budgets
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == budgetId);

        if (budget == null)
            return null;

        var hasAccess = budget.OwnerId == userId || 
            await _context.BudgetMembers.AnyAsync(bm => bm.BudgetId == budgetId && bm.UserId == userId);

        if (!hasAccess)
            return null;

        var owner = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == budget.OwnerId);

        // Получаем все транзакции (семейные + из прикрепленных бюджетов)
        var allTransactions = await _context.Transactions
            .AsNoTracking()
            .Where(t => t.BudgetId == budgetId)
            .ToListAsync();

        if (budget.IsFamilyBudget)
        {
            var linkedBudgetIds = await _context.BudgetMemberLinks
                .Where(l => l.BudgetMember.BudgetId == budgetId)
                .Select(l => l.PersonalBudgetId)
                .ToListAsync();

            if (linkedBudgetIds.Any())
            {
                var linkedTransactions = await _context.Transactions
                    .AsNoTracking()
                    .Where(t => linkedBudgetIds.Contains(t.BudgetId))
                    .ToListAsync();
                
                allTransactions.AddRange(linkedTransactions);
            }
        }

        var totalIncome = allTransactions
            .Where(t => t.Type == TransactionType.Income)
            .Sum(t => t.Amount);

        var totalExpenses = allTransactions
            .Where(t => t.Type == TransactionType.Expense)
            .Sum(t => t.Amount);

        // Получаем участников с их прикрепленными бюджетами
        var members = await _context.BudgetMembers
            .AsNoTracking()
            .Where(bm => bm.BudgetId == budgetId)
            .Include(bm => bm.User)
            .Include(bm => bm.LinkedBudgets)
                .ThenInclude(lb => lb.PersonalBudget)
            .Select(bm => new BudgetMemberDTO
            {
                Id = bm.Id,
                UserId = bm.UserId,
                Email = bm.User.Email ?? "Unknown",
                JoinedAt = bm.JoinedAt,
                LinkedBudgets = bm.LinkedBudgets.Select(lb => new LinkedBudgetDTO
                {
                    LinkId = lb.Id,
                    BudgetId = lb.PersonalBudgetId,
                    BudgetName = lb.PersonalBudget.Name,
                    Balance = lb.PersonalBudget.Transactions
                        .Where(t => t.Type == TransactionType.Income)
                        .Sum(t => t.Amount) 
                        - lb.PersonalBudget.Transactions
                        .Where(t => t.Type == TransactionType.Expense)
                        .Sum(t => t.Amount),
                    LinkedAt = lb.LinkedAt
                }).ToList()
            })
            .ToListAsync();

        return new BudgetResponseDTO
        {
            Id = budget.Id,
            Name = budget.Name,
            Description = budget.Description,
            IsFamilyBudget = budget.IsFamilyBudget,
            OwnerId = budget.OwnerId,
            OwnerEmail = owner?.Email ?? "Unknown",
            CreatedAt = budget.CreatedAt,
            MembersCount = members.Count,
            TotalIncome = totalIncome,
            TotalExpenses = totalExpenses,
            Members = members
        };
    }
}