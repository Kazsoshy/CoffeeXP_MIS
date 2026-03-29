using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CoffeeXP_MIS.Data;
using Microsoft.AspNetCore.Authorization;
using CoffeeXP_MIS.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Pages.Reports
{
    [Authorize(Roles = "Accountant,Manager,Admin,SuperAdmin")]
    public class IndexModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public IndexModel(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public decimal DailySales { get; set; }
        public decimal WeeklySales { get; set; }
        public decimal MonthlySales { get; set; }
        public int TotalProducts { get; set; }
        public int LowStockCount { get; set; }
        public int TotalCategories { get; set; }

        /// <summary>Date filter: start of range (inclusive).</summary>
        [BindProperty(SupportsGet = true)]
        public DateTime? StartDate { get; set; }

        /// <summary>Date filter: end of range (inclusive, end of day).</summary>
        [BindProperty(SupportsGet = true)]
        public DateTime? EndDate { get; set; }

        /// <summary>Sales in the selected date range (or default period).</summary>
        public List<SalesRowViewModel> SalesInPeriod { get; set; } = new();

        /// <summary>Total revenue in the selected period.</summary>
        public decimal PeriodTotal { get; set; }

        /// <summary>Transaction count in the selected period.</summary>
        public int PeriodTransactionCount { get; set; }

        /// <summary>Cost of goods sold in the selected period (for profit margin).</summary>
        public decimal PeriodCogs { get; set; }

        /// <summary>Gross profit in period (Revenue - COGS).</summary>
        public decimal PeriodGrossProfit { get; set; }

        /// <summary>Gross margin % in period (0-100).</summary>
        public decimal PeriodMarginPercent { get; set; }

        public const int LowStockThreshold = 10;

        public async Task OnGetAsync()
        {
            var today = DateTime.UtcNow.Date;
            var startOfWeek = today.AddDays(-(int)today.DayOfWeek + (int)DayOfWeek.Monday);
            if (startOfWeek > today) startOfWeek = startOfWeek.AddDays(-7);
            var startOfMonth = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);

            DailySales = await _context.Sales
                .Where(s => s.Status != "Voided" && s.SaleDate >= today && s.SaleDate < today.AddDays(1))
                .SumAsync(s => s.TotalAmount);

            WeeklySales = await _context.Sales
                .Where(s => s.Status != "Voided" && s.SaleDate >= startOfWeek && s.SaleDate < startOfWeek.AddDays(7))
                .SumAsync(s => s.TotalAmount);

            MonthlySales = await _context.Sales
                .Where(s => s.Status != "Voided" && s.SaleDate >= startOfMonth && s.SaleDate < startOfMonth.AddMonths(1))
                .SumAsync(s => s.TotalAmount);

            TotalProducts = await _context.Products.CountAsync();
            TotalCategories = await _context.Categories.CountAsync();
            LowStockCount = await _context.InventoryItems.CountAsync(ii => ii.CurrentStock < LowStockThreshold);

            var periodStart = StartDate?.Date ?? startOfMonth;
            var periodEnd = (EndDate?.Date ?? today).Date.AddDays(1).AddTicks(-1);
            if (periodEnd < periodStart) periodEnd = periodStart.AddDays(1).AddTicks(-1);

            var salesQuery = _context.Sales
                .Where(s => s.Status != "Voided" && s.SaleDate >= periodStart && s.SaleDate <= periodEnd)
                .OrderByDescending(s => s.SaleDate);

            PeriodTransactionCount = await salesQuery.CountAsync();
            PeriodTotal = await salesQuery.SumAsync(s => s.TotalAmount);

            // COGS from product ingredients (QuantityRequired * UnitCost) * quantity sold
            var saleIdsInPeriod = await salesQuery.Select(s => s.SaleId).ToListAsync();
            PeriodCogs = 0m;
            if (saleIdsInPeriod.Count > 0)
            {
                PeriodCogs = await _context.SaleDetails
                    .Where(sd => saleIdsInPeriod.Contains(sd.SaleId))
                    .Join(_context.ProductIngredients, sd => sd.ProductId, pi => pi.ProductId, (sd, pi) => new { sd, pi })
                    .Join(_context.InventoryItems, x => x.pi.InventoryItemId, ii => ii.InventoryItemId, (x, ii) => new { x.sd, x.pi, ii })
                    .SumAsync(x => x.sd.Quantity * x.pi.QuantityRequired * x.ii.UnitCost);
            }
            PeriodGrossProfit = PeriodTotal - PeriodCogs;
            PeriodMarginPercent = PeriodTotal > 0 ? (PeriodGrossProfit / PeriodTotal) * 100 : 0;

            var salesData = await salesQuery
                .Select(s => new { s.SaleId, s.SaleDate, s.TotalAmount, s.UserId })
                .Take(500)
                .ToListAsync();

            var userIds = salesData.Select(s => s.UserId).Distinct().ToList();
            var userMap = new Dictionary<string, string>();
            foreach (var uid in userIds)
            {
                var user = await _userManager.FindByIdAsync(uid);
                userMap[uid] = user?.Email ?? uid;
            }

            SalesInPeriod = salesData.Select(s => new SalesRowViewModel
            {
                SaleId = s.SaleId,
                SaleDate = s.SaleDate,
                TotalAmount = s.TotalAmount,
                SoldByEmail = userMap.GetValueOrDefault(s.UserId, s.UserId)
            }).ToList();

            if (!StartDate.HasValue) StartDate = startOfMonth;
            if (!EndDate.HasValue) EndDate = today;
        }

        public async Task<IActionResult> OnGetExportCsvAsync(DateTime? startDate, DateTime? endDate)
        {
            var today = DateTime.UtcNow.Date;
            var startOfMonth = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var periodStart = startDate?.Date ?? startOfMonth;
            var periodEnd = (endDate?.Date ?? today).Date.AddDays(1).AddTicks(-1);
            if (periodEnd < periodStart) periodEnd = periodStart.AddDays(1).AddTicks(-1);

            var sales = await _context.Sales
                .Where(s => s.Status != "Voided" && s.SaleDate >= periodStart && s.SaleDate <= periodEnd)
                .OrderByDescending(s => s.SaleDate)
                .Select(s => new { s.SaleId, s.SaleDate, s.TotalAmount, s.UserId })
                .ToListAsync();

            var userIds = sales.Select(s => s.UserId).Distinct().ToList();
            var userMap = new Dictionary<string, string>();
            foreach (var uid in userIds)
            {
                var user = await _userManager.FindByIdAsync(uid);
                userMap[uid] = user?.Email ?? uid;
            }

            var csv = new System.Text.StringBuilder();
            csv.AppendLine("SaleId,SaleDate,TotalAmount,SoldBy");
            foreach (var s in sales)
                csv.AppendLine($"{s.SaleId},{s.SaleDate:yyyy-MM-dd HH:mm:ss},{s.TotalAmount:F2},{userMap.GetValueOrDefault(s.UserId, s.UserId)}");

            var bytes = System.Text.Encoding.UTF8.GetBytes(csv.ToString());
            var fileName = $"sales-{periodStart:yyyyMMdd}-{periodEnd:yyyyMMdd}.csv";
            return File(bytes, "text/csv", fileName);
        }

        /// <summary>Export accounting/finance summary for the period (for Accountant).</summary>
        public async Task<IActionResult> OnGetExportFinanceReportAsync(DateTime? startDate, DateTime? endDate)
        {
            var today = DateTime.UtcNow.Date;
            var startOfMonth = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var periodStart = startDate?.Date ?? startOfMonth;
            var periodEnd = (endDate?.Date ?? today).Date.AddDays(1).AddTicks(-1);
            if (periodEnd < periodStart) periodEnd = periodStart.AddDays(1).AddTicks(-1);

            var periodTotal = await _context.Sales
                .Where(s => s.Status != "Voided" && s.SaleDate >= periodStart && s.SaleDate <= periodEnd)
                .SumAsync(s => s.TotalAmount);
            var saleIds = await _context.Sales
                .Where(s => s.Status != "Voided" && s.SaleDate >= periodStart && s.SaleDate <= periodEnd)
                .Select(s => s.SaleId)
                .ToListAsync();
            var cogs = 0m;
            if (saleIds.Count > 0)
            {
                cogs = await _context.SaleDetails
                    .Where(sd => saleIds.Contains(sd.SaleId))
                    .Join(_context.ProductIngredients, sd => sd.ProductId, pi => pi.ProductId, (sd, pi) => new { sd, pi })
                    .Join(_context.InventoryItems, x => x.pi.InventoryItemId, ii => ii.InventoryItemId, (x, ii) => new { x.sd, x.pi, ii })
                    .SumAsync(x => x.sd.Quantity * x.pi.QuantityRequired * x.ii.UnitCost);
            }
            var profit = periodTotal - cogs;
            var marginPct = periodTotal > 0 ? (profit / periodTotal) * 100 : 0;
            var txCount = await _context.Sales.CountAsync(s => s.Status != "Voided" && s.SaleDate >= periodStart && s.SaleDate <= periodEnd);

            var csv = new System.Text.StringBuilder();
            csv.AppendLine("Finance Summary Report");
            csv.AppendLine($"Period,{periodStart:yyyy-MM-dd},{periodEnd:yyyy-MM-dd}");
            csv.AppendLine("Metric,Value");
            csv.AppendLine($"Revenue (₱),{periodTotal:F2}");
            csv.AppendLine($"COGS (₱),{cogs:F2}");
            csv.AppendLine($"Gross Profit (₱),{profit:F2}");
            csv.AppendLine($"Gross Margin (%),{marginPct:F1}");
            csv.AppendLine($"Transaction Count,{txCount}");

            var bytes = System.Text.Encoding.UTF8.GetBytes(csv.ToString());
            var fileName = $"finance-report-{periodStart:yyyyMMdd}-{periodEnd:yyyyMMdd}.csv";
            return File(bytes, "text/csv", fileName);
        }

        public class SalesRowViewModel
        {
            public int SaleId { get; set; }
            public DateTime SaleDate { get; set; }
            public decimal TotalAmount { get; set; }
            public string SoldByEmail { get; set; } = string.Empty;
        }
    }
}
