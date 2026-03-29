using Microsoft.EntityFrameworkCore;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;

namespace CoffeeXP_MIS.Services;

/// <summary>
/// Computes product availability and applies inventory decrements from ingredients (Inventory_Items + Product_Ingredients).
/// </summary>
public static class ProductStockHelper
{
    /// <summary>
    /// Available quantity = min over ingredients of floor(CurrentStock / QuantityRequired). If no ingredients, returns 999.
    /// </summary>
    public static async Task<int> GetAvailableQuantityAsync(ApplicationDbContext context, int productId, CancellationToken ct = default)
    {
        var ingredients = await context.ProductIngredients
            .Where(pi => pi.ProductId == productId)
            .Include(pi => pi.InventoryItem)
            .ToListAsync(ct);
        if (ingredients.Count == 0)
            return 999;
        int? min = null;
        foreach (var pi in ingredients)
        {
            if (pi.QuantityRequired <= 0) continue;
            int canMake = (int)Math.Floor(pi.InventoryItem.CurrentStock / pi.QuantityRequired);
            if (min == null || canMake < min.Value)
                min = canMake;
        }
        return min ?? 0;
    }

    /// <summary>
    /// Decrement inventory for a sale: for each ingredient of the product, reduce CurrentStock and add an InventoryLog.
    /// If product has no ingredients, no-op (sale still allowed).
    /// </summary>
    public static async Task DecrementInventoryForSaleAsync(
        ApplicationDbContext context,
        int productId,
        int quantity,
        string userId,
        CancellationToken ct = default)
    {
        var ingredients = await context.ProductIngredients
            .Where(pi => pi.ProductId == productId)
            .Include(pi => pi.InventoryItem)
            .ToListAsync(ct);
        foreach (var pi in ingredients)
        {
            var deduct = (int)Math.Ceiling(pi.QuantityRequired * quantity);
            if (deduct <= 0) continue;
            pi.InventoryItem.CurrentStock = Math.Max(0, pi.InventoryItem.CurrentStock - deduct);
            context.InventoryLogs.Add(new InventoryLog
            {
                InventoryItemId = pi.InventoryItemId,
                UserId = userId,
                ChangeType = "Sale",
                Quantity = -deduct,
                LogDate = DateTime.UtcNow
            });
        }
    }
}
