using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using BudgetTracker.Api.Models;

namespace BudgetTracker.Api.Data;

public class ApplicationDbContext : IdentityDbContext<User>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Budget> Budgets { get; set; } = null!;
    public DbSet<BudgetMember> BudgetMembers { get; set; } = null!;
    public DbSet<BudgetMemberLink> BudgetMemberLinks { get; set; } = null!;
    public DbSet<Category> Categories { get; set; } = null!;
    public DbSet<Transaction> Transactions { get; set; } = null!;

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        base.OnConfiguring(optionsBuilder);
        optionsBuilder.ConfigureWarnings(warnings => 
            warnings.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.MultipleCollectionIncludeWarning));
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Budget configuration
        builder.Entity<Budget>(entity =>
        {
            entity.HasOne(b => b.Owner)
                .WithMany(u => u.OwnedBudgets)
                .HasForeignKey(b => b.OwnerId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasIndex(b => new { b.OwnerId, b.Name }).IsUnique();
        });

        // BudgetMember configuration
        builder.Entity<BudgetMember>(entity =>
        {
            entity.HasOne(bm => bm.Budget)
                .WithMany(b => b.Members)
                .HasForeignKey(bm => bm.BudgetId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(bm => bm.User)
                .WithMany(u => u.BudgetMemberships)
                .HasForeignKey(bm => bm.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasIndex(bm => new { bm.BudgetId, bm.UserId }).IsUnique();
        });

        // BudgetMemberLink configuration
        builder.Entity<BudgetMemberLink>(entity =>
        {
            entity.HasOne(link => link.BudgetMember)
                .WithMany(bm => bm.LinkedBudgets)
                .HasForeignKey(link => link.BudgetMemberId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(link => link.PersonalBudget)
                .WithMany()
                .HasForeignKey(link => link.PersonalBudgetId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasIndex(link => new { link.BudgetMemberId, link.PersonalBudgetId }).IsUnique();
        });

        // Category configuration
        builder.Entity<Category>(entity =>
        {
            entity.HasOne(c => c.Budget)
                .WithMany(b => b.Categories)
                .HasForeignKey(c => c.BudgetId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasIndex(c => new { c.BudgetId, c.Name }).IsUnique();
        });

        // Transaction configuration
        builder.Entity<Transaction>(entity =>
        {
            entity.Property(t => t.Amount).HasPrecision(18, 2);

            entity.HasOne(t => t.Budget)
                .WithMany(b => b.Transactions)
                .HasForeignKey(t => t.BudgetId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(t => t.Category)
                .WithMany(c => c.Transactions)
                .HasForeignKey(t => t.CategoryId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(t => t.User)
                .WithMany()
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.NoAction);
        });
    }
}