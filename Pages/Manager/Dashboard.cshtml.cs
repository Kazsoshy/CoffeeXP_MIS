using System;
using System.Linq;
using System.Threading.Tasks;
using CoffeeXP_MIS.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Pages.Manager
{
    /// <summary>
    /// Manager Dashboard — operations monitoring and performance. Read-heavy; no system configuration.
    /// </summary>
    [Authorize(Roles = "Manager")]
    public class DashboardModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public DashboardModel(ApplicationDbContext context)
        {
            _context = context;
        }

        public decimal TodaySales { get; set; }
        public decimal WeeklySales { get; set; }
        public decimal MonthlySales { get; set; }
        public int LowStockCount { get; set; }
        public decimal? CurrentMonthTarget { get; set; }
        public string? SalesVsTargetMessage { get; set; }

        public const int LowStockThreshold = 10;

        public async Task OnGetAsync()
        {
            var today = DateTime.UtcNow.Date;
            var startOfWeek = today.AddDays(-(int)today.DayOfWeek + (int)DayOfWeek.Monday);
            if (startOfWeek > today) startOfWeek = startOfWeek.AddDays(-7);
            var startOfMonth = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);

            TodaySales = await _context.Sales
                .Where(s => s.Status != "Voided" && s.SaleDate >= today && s.SaleDate < today.AddDays(1))
                .SumAsync(s => s.TotalAmount);

            WeeklySales = await _context.Sales
                .Where(s => s.Status != "Voided" && s.SaleDate >= startOfWeek && s.SaleDate < startOfWeek.AddDays(7))
                .SumAsync(s => s.TotalAmount);

            MonthlySales = await _context.Sales
                .Where(s => s.Status != "Voided" && s.SaleDate >= startOfMonth && s.SaleDate < startOfMonth.AddMonths(1))
                .SumAsync(s => s.TotalAmount);

            LowStockCount = await _context.InventoryItems.CountAsync(ii => ii.CurrentStock < LowStockThreshold);

            var todayDateOnly = DateOnly.FromDateTime(today);
            var activeBudget = await _context.Budgets
                .Where(b => b.StartDate <= todayDateOnly && b.EndDate >= todayDateOnly)
                .OrderByDescending(b => b.StartDate)
                .FirstOrDefaultAsync();

            if (activeBudget != null)
            {
                CurrentMonthTarget = activeBudget.ProjectedSales;
                var diff = MonthlySales - activeBudget.ProjectedSales;
                var pct = activeBudget.ProjectedSales > 0
                    ? (MonthlySales / activeBudget.ProjectedSales) * 100
                    : (MonthlySales == 0 ? 0 : 100);
                SalesVsTargetMessage = $"This month: ₱{MonthlySales:N2} vs target ₱{activeBudget.ProjectedSales:N2} ({pct:F0}%). " +
                    (diff >= 0 ? "On track." : $"₱{Math.Abs(diff):N2} below target.");
            }
            else
            {
                SalesVsTargetMessage = "No budget target set for current period.";
            }
        }
    }
}
