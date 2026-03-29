using System;
using System.Linq;
using System.Threading.Tasks;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Services;
using Microsoft.AspNetCore.Authorization;
using CoffeeXP_MIS.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Pages.Admin
{
    [Authorize(Roles = "Admin")]
    public class DashboardModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ITenantProvider _tenantProvider;

        public DashboardModel(ApplicationDbContext context, UserManager<ApplicationUser> userManager, ITenantProvider tenantProvider)
        {
            _context = context;
            _userManager = userManager;
            _tenantProvider = tenantProvider;
        }

        public int UserCount { get; set; }
        public decimal TodaySales { get; set; }
        public decimal MonthlySales { get; set; }
        public int TotalProducts { get; set; }
        public int TotalCategories { get; set; }
        public int SalesCount { get; set; }
        public int LowStockCount { get; set; }
        public string? BudgetMessage { get; set; }
        public string? DataDiagnostic { get; set; }

        public const int LowStockThreshold = 10;

        public async Task OnGetAsync()
        {
            var today = DateTime.UtcNow.Date;
            var startOfMonth = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);

            var bid = _tenantProvider.CurrentBusinessId;
            UserCount = bid.HasValue
                ? await _userManager.Users.CountAsync(u => u.BusinessId == bid.Value)
                : 0;

            TodaySales = await _context.Sales
                .Where(s => s.Status != "Voided" && s.SaleDate >= today && s.SaleDate < today.AddDays(1))
                .SumAsync(s => s.TotalAmount);

            MonthlySales = await _context.Sales
                .Where(s => s.Status != "Voided" && s.SaleDate >= startOfMonth && s.SaleDate < startOfMonth.AddMonths(1))
                .SumAsync(s => s.TotalAmount);

            TotalProducts = await _context.Products.CountAsync();
            TotalCategories = await _context.Categories.CountAsync();
            SalesCount = await _context.Sales.CountAsync(s => s.Status != "Voided");
            LowStockCount = await _context.InventoryItems.CountAsync(ii => ii.CurrentStock < LowStockThreshold);

            var todayDateOnly = DateOnly.FromDateTime(today);
            var activeBudget = await _context.Budgets
                .Where(b => b.StartDate <= todayDateOnly && b.EndDate >= todayDateOnly)
                .OrderByDescending(b => b.StartDate)
                .FirstOrDefaultAsync();
            if (activeBudget != null)
                BudgetMessage = $"Active budget: ₱{activeBudget.ProjectedSales:N2} projected sales ({activeBudget.StartDate:MMM d} – {activeBudget.EndDate:MMM d})";
            else
                BudgetMessage = "No active budget for today.";

            var dbName = _context.Database.GetDbConnection().Database ?? "?";
            DataDiagnostic = $"DB: {dbName} | Categories: {TotalCategories} | Products: {TotalProducts} | Sales: {SalesCount}";
        }
    }
}
