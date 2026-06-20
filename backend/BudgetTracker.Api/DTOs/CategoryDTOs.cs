using System.ComponentModel.DataAnnotations;

namespace BudgetTracker.Api.DTOs;

public class CreateCategoryDTO
{
    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty;
    
    public string Color { get; set; } = "#6c757d";
}

public class CategoryResponseDTO
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
    public int TransactionCount { get; set; }
}