using Microsoft.EntityFrameworkCore;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;

namespace CoffeeXP_MIS.Services;

public sealed class InventoryService : IInventoryService
{
    private readonly ApplicationDbContext _db;

    public const string ChangeTypeStockOut = "STOCK_OUT";
    public const string ChangeTypeStockIn = "STOCK_IN";
    public const string ChangeTypeStockReversal = "STOCK_REVERSAL";

    public InventoryService(ApplicationDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<int> GetAvailableQuantityAsync(int productId, CancellationToken ct = default)
    {
        var ingredients = await _db.ProductIngredients
            .Where(pi => pi.ProductId == productId)
            .Include(pi => pi.InventoryItem)
            .ToListAsync(ct);
        if (ingredients.Count == 0)
            return 999;
        int? min = null;
        foreach (var pi in ingredients)
        {
            if (pi.QuantityRequired <= 0) continue;
            var item = pi.InventoryItem;
            if (item == null) continue;
            int canMake = (int)Math.Floor(item.CurrentStock / pi.QuantityRequired);
            if (min == null || canMake < min.Value)
                min = canMake;
        }
        return min ?? 0;
    }

    /// <inheritdoc />
    public async Task ValidateStockForSaleAsync(IReadOnlyList<SaleLineDto> lines, CancellationToken ct = default)
    {
        if (lines.Count == 0) return;

        var requiredByItem = await ComputeRequiredByInventoryItemAsync(lines, ct);
        foreach (var (inventoryItemId, required) in requiredByItem)
        {
            var item = await _db.InventoryItems.FindAsync(new object[] { inventoryItemId }, ct);
            if (item == null) continue;
            if (item.CurrentStock < required)
            {
                var productNames = await GetProductNamesUsingItemAsync(inventoryItemId, lines, ct);
                throw new InsufficientInventoryException(
                    $"Insufficient stock for '{item.ItemName}'. Required: {required:N2}, Available: {item.CurrentStock}. Used by: {string.Join(", ", productNames)}.",
                    productName: productNames.FirstOrDefault(),
                    itemName: item.ItemName,
                    required,
                    item.CurrentStock);
            }
        }
    }

    /// <inheritdoc />
    public async Task ProcessStockOutForSaleAsync(IReadOnlyList<SaleLineDto> lines, string userId, CancellationToken ct = default)
    {
        if (lines.Count == 0) return;

        await ValidateStockForSaleAsync(lines, ct);

        var requiredByItem = await ComputeRequiredByInventoryItemAsync(lines, ct);
        var now = DateTime.UtcNow;

        foreach (var (inventoryItemId, required) in requiredByItem)
        {
            var deduct = (int)Math.Ceiling(required);
            if (deduct <= 0) continue;

            var item = await _db.InventoryItems.FindAsync(new object[] { inventoryItemId }, ct);
            if (item == null) continue;

            if (item.CurrentStock < deduct)
                throw new InsufficientInventoryException(
                    $"Insufficient stock for '{item.ItemName}'. Required: {deduct}, Available: {item.CurrentStock}.",
                    productName: null,
                    itemName: item.ItemName,
                    required: deduct,
                    available: item.CurrentStock);

            item.CurrentStock -= deduct;
            if (item.CurrentStock < 0)
                item.CurrentStock = 0;

            _db.InventoryLogs.Add(new InventoryLog
            {
                InventoryItemId = inventoryItemId,
                UserId = userId,
                ChangeType = ChangeTypeStockOut,
                Quantity = -deduct,
                LogDate = now
            });
        }
    }

    /// <inheritdoc />
    public async Task ProcessStockInAsync(int inventoryItemId, int quantity, string userId, CancellationToken ct = default)
    {
        if (quantity <= 0)
            throw new ArgumentException("Quantity must be positive.", nameof(quantity));

        var item = await _db.InventoryItems.FindAsync(new object[] { inventoryItemId }, ct)
            ?? throw new InvalidOperationException($"Inventory item {inventoryItemId} not found.");

        item.CurrentStock += quantity;

        _db.InventoryLogs.Add(new InventoryLog
        {
            InventoryItemId = inventoryItemId,
            UserId = userId,
            ChangeType = ChangeTypeStockIn,
            Quantity = quantity,
            LogDate = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(ct);
    }

    /// <inheritdoc />
    public async Task ProcessStockReversalForSaleAsync(int saleId, string userId, CancellationToken ct = default)
    {
        var details = await _db.SaleDetails
            .Where(sd => sd.SaleId == saleId)
            .Select(sd => new { sd.ProductId, sd.Quantity })
            .ToListAsync(ct);
        if (details.Count == 0) return;

        var lines = details.Select(d => new SaleLineDto(d.ProductId, d.Quantity)).ToList();
        var addBackByItem = await ComputeRequiredByInventoryItemAsync(lines, ct);
        var now = DateTime.UtcNow;

        foreach (var (inventoryItemId, amount) in addBackByItem)
        {
            var addBack = (int)Math.Ceiling(amount);
            if (addBack <= 0) continue;

            var item = await _db.InventoryItems.FindAsync(new object[] { inventoryItemId }, ct);
            if (item == null) continue;

            item.CurrentStock += addBack;

            _db.InventoryLogs.Add(new InventoryLog
            {
                InventoryItemId = inventoryItemId,
                UserId = userId,
                ChangeType = ChangeTypeStockReversal,
                Quantity = addBack,
                LogDate = now
            });
        }

        await _db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Returns map: InventoryItemId -> total quantity required (sum over all sale lines).
    /// </summary>
    private async Task<Dictionary<int, decimal>> ComputeRequiredByInventoryItemAsync(
        IReadOnlyList<SaleLineDto> lines,
        CancellationToken ct)
    {
        var byItem = new Dictionary<int, decimal>();

        foreach (var line in lines)
        {
            var ingredients = await _db.ProductIngredients
                .Where(pi => pi.ProductId == line.ProductId)
                .ToListAsync(ct);
            foreach (var pi in ingredients)
            {
                var needed = pi.QuantityRequired * line.Quantity;
                if (needed <= 0) continue;
                byItem.TryGetValue(pi.InventoryItemId, out var current);
                byItem[pi.InventoryItemId] = current + needed;
            }
        }

        return byItem;
    }

    private async Task<List<string>> GetProductNamesUsingItemAsync(int inventoryItemId, IReadOnlyList<SaleLineDto> lines, CancellationToken ct)
    {
        var productIds = lines.Select(l => l.ProductId).Distinct().ToList();
        var productNames = await _db.Products
            .Where(p => productIds.Contains(p.ProductId)
                && _db.ProductIngredients.Any(pi => pi.ProductId == p.ProductId && pi.InventoryItemId == inventoryItemId))
            .Select(p => p.ProductName)
            .ToListAsync(ct);
        return productNames;
    }
}
