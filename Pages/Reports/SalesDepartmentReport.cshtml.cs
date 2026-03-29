using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace CoffeeXP_MIS.Pages.Reports
{
    [Authorize(Roles = "Manager,Accountant,Admin,SuperAdmin")]
    public class SalesDepartmentReportModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public SalesDepartmentReportModel(ApplicationDbContext context)
        {
            _context = context;
        }

        [BindProperty(SupportsGet = true)]
        public DateTime? StartDate { get; set; }

        [BindProperty(SupportsGet = true)]
        public DateTime? EndDate { get; set; }

        public decimal TotalSales { get; set; }
        public int TransactionCount { get; set; }
        public decimal AverageOrderValue { get; set; }
        public decimal AverageItemsPerTransaction { get; set; }

        public List<SalesStaffPerformanceRow> StaffPerformance { get; set; } = new();
        public List<TopProductRow> TopProducts { get; set; } = new();

        public async Task OnGetAsync()
        {
            var (periodStart, periodEnd, today, defaultStart) = GetPeriod();

            var sales = await _context.Sales
                .Where(s => s.Status != "Voided" && s.SaleDate >= periodStart && s.SaleDate <= periodEnd)
                .Include(s => s.SaleDetails)
                .ThenInclude(sd => sd.Product)
                .ToListAsync();

            TransactionCount = sales.Count;
            TotalSales = sales.Sum(s => s.TotalAmount);
            AverageOrderValue = TransactionCount > 0 ? TotalSales / TransactionCount : 0;

            var totalItems = sales.Sum(s => s.SaleDetails.Sum(sd => sd.Quantity));
            AverageItemsPerTransaction = TransactionCount > 0 ? (decimal)totalItems / TransactionCount : 0;

            var sellerIds = sales.Select(s => s.UserId).Distinct().ToList();
            var userMap = await _context.Users
                .Where(u => sellerIds.Contains(u.Id))
                .Select(u => new { u.Id, u.FirstName, u.LastName, u.Email, u.UserName })
                .ToDictionaryAsync(
                    x => x.Id,
                    x => string.IsNullOrWhiteSpace(x.FirstName) && string.IsNullOrWhiteSpace(x.LastName)
                        ? (x.Email ?? x.UserName ?? x.Id)
                        : $"{x.FirstName?.Trim() ?? ""} {x.LastName?.Trim() ?? ""}".Trim());

            StaffPerformance = sales
                .GroupBy(s => s.UserId)
                .Select(g => new SalesStaffPerformanceRow
                {
                    StaffName = userMap.GetValueOrDefault(g.Key, g.Key),
                    TransactionCount = g.Count(),
                    TotalSales = g.Sum(x => x.TotalAmount),
                    AverageTicket = g.Any() ? g.Average(x => x.TotalAmount) : 0
                })
                .OrderByDescending(x => x.TotalSales)
                .ThenByDescending(x => x.TransactionCount)
                .ToList();

            TopProducts = sales
                .SelectMany(s => s.SaleDetails)
                .GroupBy(sd => sd.Product?.ProductName ?? "Unknown")
                .Select(g => new TopProductRow
                {
                    ProductName = g.Key,
                    QuantitySold = g.Sum(x => x.Quantity),
                    Revenue = g.Sum(x => x.Subtotal)
                })
                .OrderByDescending(x => x.Revenue)
                .Take(10)
                .ToList();

            if (!StartDate.HasValue) StartDate = defaultStart;
            if (!EndDate.HasValue) EndDate = today;
        }

        public async Task<IActionResult> OnGetExportCsvAsync(DateTime? startDate, DateTime? endDate)
        {
            StartDate = startDate;
            EndDate = endDate;
            await OnGetAsync();

            var csv = new StringBuilder();
            csv.AppendLine("Sales Department Report");
            csv.AppendLine($"Period,{StartDate:yyyy-MM-dd},{EndDate:yyyy-MM-dd}");
            csv.AppendLine("Metric,Value");
            csv.AppendLine($"Total Sales,{TotalSales:F2}");
            csv.AppendLine($"Transaction Count,{TransactionCount}");
            csv.AppendLine($"Average Order Value,{AverageOrderValue:F2}");
            csv.AppendLine($"Average Items Per Transaction,{AverageItemsPerTransaction:F2}");
            csv.AppendLine();
            csv.AppendLine("Staff Performance");
            csv.AppendLine("Staff,Transactions,Total Sales,Average Ticket");
            foreach (var s in StaffPerformance)
                csv.AppendLine($"{EscapeCsv(s.StaffName)},{s.TransactionCount},{s.TotalSales:F2},{s.AverageTicket:F2}");
            csv.AppendLine();
            csv.AppendLine("Top Products");
            csv.AppendLine("Product,Quantity Sold,Revenue");
            foreach (var p in TopProducts)
                csv.AppendLine($"{EscapeCsv(p.ProductName)},{p.QuantitySold},{p.Revenue:F2}");

            var bytes = Encoding.UTF8.GetBytes(csv.ToString());
            return File(bytes, "text/csv", $"sales-department-report-{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
        }

        private (DateTime periodStart, DateTime periodEnd, DateTime today, DateTime defaultStart) GetPeriod()
        {
            var today = DateTime.UtcNow.Date;
            var defaultStart = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var periodStart = StartDate?.Date ?? defaultStart;
            var periodEnd = (EndDate?.Date ?? today).Date.AddDays(1).AddTicks(-1);
            if (periodEnd < periodStart) periodEnd = periodStart.AddDays(1).AddTicks(-1);
            return (periodStart, periodEnd, today, defaultStart);
        }

        private static string EscapeCsv(string value)
        {
            var safe = value.Replace("\"", "\"\"");
            return $"\"{safe}\"";
        }

        public class SalesStaffPerformanceRow
        {
            public string StaffName { get; set; } = string.Empty;
            public int TransactionCount { get; set; }
            public decimal TotalSales { get; set; }
            public decimal AverageTicket { get; set; }
        }

        public class TopProductRow
        {
            public string ProductName { get; set; } = string.Empty;
            public int QuantitySold { get; set; }
            public decimal Revenue { get; set; }
        }
    }
}
