using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;

namespace CoffeeXP_MIS.Pages.Budgets;

[Authorize(Roles = "Manager,Admin,Accountant")]
public class DetailsModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public DetailsModel(ApplicationDbContext context)
    {
        _context = context;
    }

    public Budget? Budget { get; set; }
    public decimal ProjectedProfit => (Budget?.ProjectedSales ?? 0) - (Budget?.ProjectedCost ?? 0);
    public decimal ActualProfit => (Budget?.ActualSales ?? 0) - (Budget?.ActualCost ?? 0);
    public decimal ProfitVariance => ActualProfit - ProjectedProfit;
    public decimal SalesVariance => (Budget?.ActualSales ?? 0) - (Budget?.ProjectedSales ?? 0);
    public decimal CostVariance => (Budget?.ActualCost ?? 0) - (Budget?.ProjectedCost ?? 0);

    public async Task<IActionResult> OnGetAsync(int id)
    {
        Budget = await _context.Budgets.FindAsync(id);
        if (Budget == null) return NotFound();

        var start = Budget.StartDate.ToDateTime(TimeOnly.MinValue);
        var end = Budget.EndDate.ToDateTime(TimeOnly.MaxValue);
        Budget.ActualSales = await _context.Sales
            .Where(s => s.Status != "Voided" && s.SaleDate >= start && s.SaleDate <= end)
            .SumAsync(s => s.TotalAmount);

        var periodExpenses = await _context.Expenses
            .Where(e => e.ExpenseDate >= start && e.ExpenseDate <= end)
            .SumAsync(e => e.Amount);

        var saleIds = await _context.Sales
            .Where(s => s.Status != "Voided" && s.SaleDate >= start && s.SaleDate <= end)
            .Select(s => s.SaleId)
            .ToListAsync();

        var periodCogs = 0m;
        if (saleIds.Count > 0)
        {
            periodCogs = await _context.SaleDetails
                .Where(sd => saleIds.Contains(sd.SaleId))
                .Join(_context.ProductIngredients, sd => sd.ProductId, pi => pi.ProductId, (sd, pi) => new { sd, pi })
                .Join(_context.InventoryItems, x => x.pi.InventoryItemId, ii => ii.InventoryItemId, (x, ii) => new { x.sd, x.pi, ii })
                .SumAsync(x => x.sd.Quantity * x.pi.QuantityRequired * x.ii.UnitCost);
        }

        Budget.ActualCost = periodExpenses + periodCogs;
        await _context.SaveChangesAsync();

        return Page();
    }
}
