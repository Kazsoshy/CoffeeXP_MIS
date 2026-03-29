using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;

namespace CoffeeXP_MIS.Pages.Budgets;

[Authorize(Roles = "Manager,Admin,Accountant")]
public class IndexModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public IndexModel(ApplicationDbContext context)
    {
        _context = context;
    }

    public IList<Budget> Budgets { get; set; } = new List<Budget>();
    public bool ShowArchived { get; set; }

    public decimal ActualSalesThisMonth { get; set; }
    public decimal ProjectedSalesCurrent { get; set; }
    public decimal BudgetUtilizationPercent { get; set; }

    public decimal ActualCostThisMonth { get; set; }
    public decimal ProjectedCostCurrent { get; set; }
    public decimal CostUtilizationPercent { get; set; }

    public async Task OnGetAsync(bool? showArchived = false)
    {
        ShowArchived = showArchived == true;

        var query = _context.Budgets
            .OrderByDescending(b => b.StartDate)
            .AsQueryable();

        if (ShowArchived)
            query = query.Where(b => b.Status == "Archived");
        else
            query = query.Where(b => b.Status != "Archived");

        var list = await query.Take(100).ToListAsync();

        var now = DateTime.UtcNow;
        var oneYearAgo = now.AddYears(-1);

        // Auto-archive: periods with EndDate older than 1 year
        foreach (var b in list.Where(b => b.EndDate.ToDateTime(TimeOnly.MinValue) < oneYearAgo && b.Status != "Archived"))
        {
            b.Status = "Archived";
        }

        // Compute and store actual sales/cost per period from Sales, Expenses, and COGS
        foreach (var b in list)
        {
            var start = b.StartDate.ToDateTime(TimeOnly.MinValue);
            var end = b.EndDate.ToDateTime(TimeOnly.MaxValue);
            b.ActualSales = await _context.Sales
                .Where(s => s.Status != "Voided" && s.SaleDate >= start && s.SaleDate <= end)
                .SumAsync(s => s.TotalAmount);

            var periodExpenses = await _context.Expenses
                .Where(e => e.ExpenseDate >= start && e.ExpenseDate <= end)
                .SumAsync(e => e.Amount);

            var periodSaleIds = await _context.Sales
                .Where(s => s.Status != "Voided" && s.SaleDate >= start && s.SaleDate <= end)
                .Select(s => s.SaleId)
                .ToListAsync();

            var periodCogs = 0m;
            if (periodSaleIds.Count > 0)
            {
                periodCogs = await _context.SaleDetails
                    .Where(sd => periodSaleIds.Contains(sd.SaleId))
                    .Join(_context.ProductIngredients, sd => sd.ProductId, pi => pi.ProductId, (sd, pi) => new { sd, pi })
                    .Join(_context.InventoryItems, x => x.pi.InventoryItemId, ii => ii.InventoryItemId, (x, ii) => new { x.sd, x.pi, ii })
                    .SumAsync(x => x.sd.Quantity * x.pi.QuantityRequired * x.ii.UnitCost);
            }

            b.ActualCost = periodExpenses + periodCogs;
        }

        await _context.SaveChangesAsync();

        Budgets = list;

        var firstDay = new DateTime(now.Year, now.Month, 1);
        var lastDay = firstDay.AddMonths(1).AddDays(-1);

        ActualSalesThisMonth = await _context.Sales
            .Where(s => s.Status != "Voided" && s.SaleDate >= firstDay && s.SaleDate <= lastDay)
            .SumAsync(s => s.TotalAmount);

        var monthExpenses = await _context.Expenses
            .Where(e => e.ExpenseDate >= firstDay && e.ExpenseDate <= lastDay)
            .SumAsync(e => e.Amount);

        var monthSaleIds = await _context.Sales
            .Where(s => s.Status != "Voided" && s.SaleDate >= firstDay && s.SaleDate <= lastDay)
            .Select(s => s.SaleId)
            .ToListAsync();

        var monthCogs = 0m;
        if (monthSaleIds.Count > 0)
        {
            monthCogs = await _context.SaleDetails
                .Where(sd => monthSaleIds.Contains(sd.SaleId))
                .Join(_context.ProductIngredients, sd => sd.ProductId, pi => pi.ProductId, (sd, pi) => new { sd, pi })
                .Join(_context.InventoryItems, x => x.pi.InventoryItemId, ii => ii.InventoryItemId, (x, ii) => new { x.sd, x.pi, ii })
                .SumAsync(x => x.sd.Quantity * x.pi.QuantityRequired * x.ii.UnitCost);
        }

        ActualCostThisMonth = monthExpenses + monthCogs;

        var currentBudget = await _context.Budgets
            .Where(b => b.StartDate <= DateOnly.FromDateTime(now) && b.EndDate >= DateOnly.FromDateTime(now)
                && b.Status != "Archived")
            .OrderByDescending(b => b.BudgetId)
            .FirstOrDefaultAsync();
        ProjectedSalesCurrent = currentBudget?.ProjectedSales ?? 0;
        ProjectedCostCurrent = currentBudget?.ProjectedCost ?? 0;

        BudgetUtilizationPercent = ProjectedSalesCurrent > 0
            ? (ActualSalesThisMonth / ProjectedSalesCurrent) * 100
            : (ActualSalesThisMonth == 0 ? 0 : 100);

        CostUtilizationPercent = ProjectedCostCurrent > 0
            ? (ActualCostThisMonth / ProjectedCostCurrent) * 100
            : (ActualCostThisMonth == 0 ? 0 : 100);
    }

    public async Task<IActionResult> OnPostArchiveAsync(int id, bool? showArchived)
    {
        if (!User.IsInRole("Admin") && !User.IsInRole("SuperAdmin"))
            return Forbid();

        var budget = await _context.Budgets.FindAsync(id);
        if (budget == null) return NotFound();

        budget.Status = "Archived";
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Budget period archived.";
        return RedirectToPage(new { showArchived = showArchived == true });
    }
}
