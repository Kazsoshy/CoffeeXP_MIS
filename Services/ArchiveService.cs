using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;

namespace CoffeeXP_MIS.Services;

public sealed class ArchiveService : IArchiveService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public const string FinancialRecordsErrorMessage = "Financial records cannot be deleted.";

    public ArchiveService(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task SoftDeleteProductAsync(int productId, CancellationToken ct = default)
    {
        var product = await _db.Products.IgnoreQueryFilters().FirstOrDefaultAsync(p => p.ProductId == productId, ct)
            ?? throw new InvalidOperationException($"Product {productId} not found.");

        if (!product.IsActive)
            return; // Already soft-deleted

        product.IsActive = false;
        product.DeletedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task SoftDeleteCategoryAsync(int categoryId, CancellationToken ct = default)
    {
        var category = await _db.Categories.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.CategoryId == categoryId, ct)
            ?? throw new InvalidOperationException($"Category {categoryId} not found.");

        if (!category.IsActive)
            return;

        bool hasProducts = await _db.Products.AnyAsync(p => p.CategoryId == categoryId && p.IsActive, ct);
        if (hasProducts)
            throw new InvalidOperationException("Cannot archive a category that has products. Move or archive the products first.");

        category.IsActive = false;
        category.DeletedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task RestoreCategoryAsync(int categoryId, CancellationToken ct = default)
    {
        var category = await _db.Categories.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.CategoryId == categoryId, ct)
            ?? throw new InvalidOperationException($"Category {categoryId} not found.");

        if (category.IsActive)
            return;

        category.IsActive = true;
        category.DeletedAt = null;
        await _db.SaveChangesAsync(ct);
    }

    public async Task PermanentlyDeleteCategoryAsync(int categoryId, CancellationToken ct = default)
    {
        var category = await _db.Categories.IgnoreQueryFilters()
            .Include(c => c.Products)
            .FirstOrDefaultAsync(c => c.CategoryId == categoryId, ct)
            ?? throw new InvalidOperationException($"Category {categoryId} not found.");

        if (category.Products.Any())
            throw new InvalidOperationException("Cannot permanently delete a category that has products. Move products to another category or permanently delete them first.");

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeactivateUserAsync(string userId, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId)
            ?? throw new InvalidOperationException($"User {userId} not found.");

        if (!user.IsActive)
            return;

        user.IsActive = false;
        user.DeletedAt = DateTime.UtcNow;
        user.LockoutEnd = DateTimeOffset.MaxValue; // Prevent login
        user.LockoutEnabled = true;
        await _userManager.UpdateAsync(user);
    }

    public async Task ReactivateUserAsync(string userId, CancellationToken ct = default)
    {
        var user = await _db.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new InvalidOperationException($"User {userId} not found.");

        if (user.IsActive)
            return;

        user.IsActive = true;
        user.DeletedAt = null;
        user.LockoutEnd = null;
        user.LockoutEnabled = false;
        await _userManager.UpdateAsync(user);
    }

    public async Task RestoreProductAsync(int productId, CancellationToken ct = default)
    {
        var product = await _db.Products.IgnoreQueryFilters().FirstOrDefaultAsync(p => p.ProductId == productId, ct)
            ?? throw new InvalidOperationException($"Product {productId} not found.");

        if (product.IsActive)
            return;

        product.IsActive = true;
        product.DeletedAt = null;
        await _db.SaveChangesAsync(ct);
    }

    public async Task PermanentlyDeleteProductAsync(int productId, CancellationToken ct = default)
    {
        var product = await _db.Products.IgnoreQueryFilters()
            .Include(p => p.ProductIngredients)
            .Include(p => p.SaleDetails)
            .FirstOrDefaultAsync(p => p.ProductId == productId, ct)
            ?? throw new InvalidOperationException($"Product {productId} not found.");

        if (product.SaleDetails.Count > 0)
            throw new InvalidOperationException("Cannot permanently delete a product that has sales. Financial records must be retained.");

        _db.ProductIngredients.RemoveRange(product.ProductIngredients);
        _db.Products.Remove(product);
        await _db.SaveChangesAsync(ct);
    }
}
