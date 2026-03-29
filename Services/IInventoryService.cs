namespace CoffeeXP_MIS.Services;

/// <summary>
/// Inventory business logic: stock OUT (on sale) and stock IN (restocking).
/// All movements are logged; transactions and validation prevent negative stock.
/// </summary>
public interface IInventoryService
{
    /// <summary>
    /// Maximum number of units of a product that can be sold based on ingredient availability.
    /// Returns 999 if the product has no ingredients (no stock constraint).
    /// </summary>
    Task<int> GetAvailableQuantityAsync(int productId, CancellationToken ct = default);

    /// <summary>
    /// Validates that all lines can be fulfilled. Throws <see cref="InsufficientInventoryException"/> if not.
    /// </summary>
    Task ValidateStockForSaleAsync(IReadOnlyList<SaleLineDto> lines, CancellationToken ct = default);

    /// <summary>
    /// Deducts ingredients for the given sale lines and logs STOCK_OUT.
    /// Call within the same transaction as Sale + Sale_Details. Does not call SaveChanges.
    /// Throws <see cref="InsufficientInventoryException"/> if validation fails.
    /// </summary>
    Task ProcessStockOutForSaleAsync(IReadOnlyList<SaleLineDto> lines, string userId, CancellationToken ct = default);

    /// <summary>
    /// Increases inventory for an item and logs STOCK_IN. Commits via SaveChanges.
    /// </summary>
    Task ProcessStockInAsync(int inventoryItemId, int quantity, string userId, CancellationToken ct = default);

    /// <summary>
    /// Reverses inventory deduction for a sale (e.g. when sale is voided). Adds back ingredients and logs STOCK_REVERSAL.
    /// Call after setting sale status to Voided. Commits via SaveChanges.
    /// </summary>
    Task ProcessStockReversalForSaleAsync(int saleId, string userId, CancellationToken ct = default);
}

public record SaleLineDto(int ProductId, int Quantity);
