using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;

namespace CoffeeXP_MIS.Pages.Inventory;

[Authorize(Roles = "Barista,Manager,Admin")]
public class IndexModel : PageModel
{
    private readonly ApplicationDbContext _context;
    public const int LowStockThreshold = 10;

    public IndexModel(ApplicationDbContext context)
    {
        _context = context;
    }

    public IList<InventoryItem> InventoryItems { get; set; } = new List<InventoryItem>();
    public int LowStockCount { get; set; }
    public bool LowStockOnly { get; set; }
    public decimal TotalInventoryValueAtCost { get; set; }
    /// <summary>True for Manager, Admin — they can restock directly. Barista must use Request stock.</summary>
    public bool CanRestockDirectly { get; set; }
    /// <summary>True for Barista only — they request stock from Manager; Manager/Admin do not use request flow.</summary>
    public bool CanRequestStock { get; set; }
    /// <summary>True for Manager, Admin — they can manage inventory items. Barista is view-only.</summary>
    public bool CanManageItems { get; set; }
    /// <summary>True for Manager, Admin — Barista cannot open Inventory Logs.</summary>
    public bool CanViewLogs { get; set; }

    public async Task OnGetAsync(bool lowStockOnly = false)
    {
        CanRestockDirectly = User.IsInRole("Manager") || User.IsInRole("Admin");
        CanRequestStock = User.IsInRole("Barista");
        CanManageItems = User.IsInRole("Manager") || User.IsInRole("Admin");
        CanViewLogs = User.IsInRole("Manager") || User.IsInRole("Admin");
        LowStockOnly = lowStockOnly;
        var query = _context.InventoryItems.AsQueryable();
        if (lowStockOnly)
            query = query.Where(ii => ii.CurrentStock < LowStockThreshold);
        InventoryItems = await query.OrderBy(ii => ii.ItemName).ToListAsync();
        LowStockCount = await _context.InventoryItems.CountAsync(ii => ii.CurrentStock < LowStockThreshold);
        TotalInventoryValueAtCost = await _context.InventoryItems.SumAsync(ii => ii.CurrentStock * ii.UnitCost);
    }
}
