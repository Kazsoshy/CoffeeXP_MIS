using System;
using System.Linq;
using System.Threading.Tasks;
using CoffeeXP_MIS.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Pages.Accountant
{
    /// <summary>
    /// Accountant Dashboard — financial monitoring only. No user/product/settings management.
    /// </summary>
    [Authorize(Roles = "Accountant")]
    public class DashboardModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public DashboardModel(ApplicationDbContext context)
        {
            _context = context;
        }

        public decimal TodayRevenue { get; set; }
        public decimal MonthlyRevenue { get; set; }
        public decimal MonthlyCogs { get; set; }
        public decimal MonthlyGrossProfit { get; set; }
        public decimal MonthlyMarginPercent { get; set; }
        public decimal? CurrentPeriodTarget { get; set; }
        public decimal? CurrentPeriodProjectedCost { get; set; }
        public string? BudgetVsActualMessage { get; set; }

        public async Task OnGetAsync()
        {
            var today = DateTime.UtcNow.Date;
            var startOfMonth = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var endOfMonth = startOfMonth.AddMonths(1);

            TodayRevenue = await _context.Sales
                .Where(s => s.Status != "Voided" && s.SaleDate >= today && s.SaleDate < today.AddDays(1))
                .SumAsync(s => s.TotalAmount);

            var monthSalesQuery = _context.Sales
                .Where(s => s.Status != "Voided" && s.SaleDate >= startOfMonth && s.SaleDate < endOfMonth);

            MonthlyRevenue = await monthSalesQuery.SumAsync(s => s.TotalAmount);

            var saleIdsInMonth = await monthSalesQuery.Select(s => s.SaleId).ToListAsync();
            MonthlyCogs = 0m;
            if (saleIdsInMonth.Count > 0)
            {
                MonthlyCogs = await _context.SaleDetails
                    .Where(sd => saleIdsInMonth.Contains(sd.SaleId))
                    .Join(_context.ProductIngredients, sd => sd.ProductId, pi => pi.ProductId, (sd, pi) => new { sd, pi })
                    .Join(_context.InventoryItems, x => x.pi.InventoryItemId, ii => ii.InventoryItemId, (x, ii) => new { x.sd, x.pi, ii })
                    .SumAsync(x => x.sd.Quantity * x.pi.QuantityRequired * x.ii.UnitCost);
            }
            MonthlyGrossProfit = MonthlyRevenue - MonthlyCogs;
            MonthlyMarginPercent = MonthlyRevenue > 0 ? (MonthlyGrossProfit / MonthlyRevenue) * 100 : 0;

            var todayDateOnly = DateOnly.FromDateTime(today);
            var activeBudget = await _context.Budgets
                .Where(b => b.StartDate <= todayDateOnly && b.EndDate >= todayDateOnly)
                .OrderByDescending(b => b.StartDate)
                .FirstOrDefaultAsync();

            if (activeBudget != null)
            {
                CurrentPeriodTarget = activeBudget.ProjectedSales;
                CurrentPeriodProjectedCost = activeBudget.ProjectedCost;
                var diff = MonthlyRevenue - activeBudget.ProjectedSales;
                var pct = activeBudget.ProjectedSales > 0
                    ? (MonthlyRevenue / activeBudget.ProjectedSales) * 100
                    : (MonthlyRevenue == 0 ? 0 : 100);
                BudgetVsActualMessage = $"Revenue this period: ₱{MonthlyRevenue:N2} vs target ₱{activeBudget.ProjectedSales:N2} ({pct:F0}%). " +
                    (diff >= 0 ? "On target." : $"₱{Math.Abs(diff):N2} below target.");
            }
            else
            {
                BudgetVsActualMessage = "No budget target set for current period.";
            }
        }
    }
}
