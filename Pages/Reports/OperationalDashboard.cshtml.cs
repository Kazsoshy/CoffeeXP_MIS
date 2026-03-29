using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Pages.Reports
{
    [Authorize(Roles = "Manager,Admin,SuperAdmin")]
    public class OperationalDashboardModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public OperationalDashboardModel(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // KPI Properties
        public int TodaysTransactionCount { get; set; }
        public decimal AverageOrderValue { get; set; }
        public int PeakHour { get; set; }
        public int LowStockItemCount { get; set; }
        public decimal AverageItemsPerTransaction { get; set; }

        // Chart Data
        public List<HourlyData> HourlySalesData { get; set; } = new();
        public List<TopProductData> TopProductsToday { get; set; } = new();
        public List<CategorySalesData> SalesByCategoryToday { get; set; } = new();
        public List<BaristaActivityData> BaristaActivityToday { get; set; } = new();

        public async Task OnGetAsync()
        {
            var today = DateTime.UtcNow.Date;
            var todayStart = today.ToUniversalTime();
            var todayEnd = today.AddDays(1).AddTicks(-1).ToUniversalTime();

            // Get all sales today (not voided) with User info
            var salesToday = await _context.Sales
                .Where(s => s.Status != "Voided" && s.SaleDate >= todayStart && s.SaleDate <= todayEnd)
                .Include(s => s.SaleDetails)
                .ThenInclude(sd => sd.Product)
                .ThenInclude(p => p.Category)
                .ToListAsync();

            // Get user info for barista names
            var userIds = salesToday.Select(s => s.UserId).Distinct().ToList();
            var users = await _context.Users
                .Where(u => userIds.Contains(u.Id))
                .Select(u => new { u.Id, u.FirstName, u.LastName, u.Email, u.UserName })
                .ToListAsync();
            
            var userNameMap = new Dictionary<string, string>();
            foreach (var user in users)
            {
                var displayName = string.IsNullOrWhiteSpace(user.FirstName) && string.IsNullOrWhiteSpace(user.LastName)
                    ? (user.Email ?? user.UserName ?? "Unknown")
                    : $"{user.FirstName?.Trim() ?? ""} {user.LastName?.Trim() ?? ""}".Trim();
                userNameMap[user.Id] = displayName;
            }

            // KPI 1: Today's Transaction Count
            TodaysTransactionCount = salesToday.Count;

            // KPI 2: Average Order Value
            AverageOrderValue = salesToday.Any() ? salesToday.Average(s => s.TotalAmount) : 0;

            // KPI 3: Peak Hour (hour with most sales)
            PeakHour = CalculatePeakHour(salesToday);

            // KPI 4: Low Stock Items
            LowStockItemCount = await _context.InventoryItems.CountAsync(ii => ii.CurrentStock < 10);

            // KPI 5: Average Items Per Transaction
            if (salesToday.Any())
            {
                var totalItems = salesToday.Sum(s => s.SaleDetails.Sum(sd => sd.Quantity));
                AverageItemsPerTransaction = (decimal)totalItems / salesToday.Count;
            }
            else
            {
                AverageItemsPerTransaction = 0;
            }

            // Chart 1: Hourly Sales Distribution
            HourlySalesData = CalculateHourlySales(salesToday);

            // Chart 2: Top 5 Products Today
            TopProductsToday = CalculateTopProducts(salesToday, 5);

            // Chart 3: Sales by Category Today
            SalesByCategoryToday = CalculateSalesByCategory(salesToday);

            // Chart 4: Barista Activity (with user names)
            BaristaActivityToday = CalculateBaristaActivity(salesToday, userNameMap);
        }

        private int CalculatePeakHour(List<Sale> sales)
        {
            if (!sales.Any()) return 0;

            var hourlyCount = sales.GroupBy(s => s.SaleDate.Hour)
                .Select(g => new { Hour = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .FirstOrDefault();

            return hourlyCount?.Hour ?? 0;
        }

        private List<HourlyData> CalculateHourlySales(List<Sale> sales)
        {
            var result = new List<HourlyData>();

            for (int hour = 6; hour <= 22; hour++) // Operating hours 6 AM to 10 PM
            {
                var hourlySales = sales
                    .Where(s => s.SaleDate.Hour == hour)
                    .Sum(s => s.TotalAmount);

                result.Add(new HourlyData { Hour = hour, Amount = hourlySales });
            }

            return result;
        }

        private List<TopProductData> CalculateTopProducts(List<Sale> sales, int topCount)
        {
            return sales
                .SelectMany(s => s.SaleDetails)
                .GroupBy(sd => sd.Product?.ProductName ?? "Unknown")
                .Select(g => new TopProductData
                {
                    ProductName = g.Key,
                    Quantity = g.Sum(sd => sd.Quantity),
                    Revenue = g.Sum(sd => sd.Subtotal)
                })
                .OrderByDescending(x => x.Revenue)
                .Take(topCount)
                .ToList();
        }

        private List<CategorySalesData> CalculateSalesByCategory(List<Sale> sales)
        {
            return sales
                .SelectMany(s => s.SaleDetails)
                .GroupBy(sd => sd.Product?.Category?.CategoryName ?? "Uncategorized")
                .Select(g => new CategorySalesData
                {
                    Label = g.Key,
                    Value = g.Sum(sd => sd.Subtotal)
                })
                .OrderByDescending(x => x.Value)
                .ToList();
        }

        private List<BaristaActivityData> CalculateBaristaActivity(List<Sale> sales, Dictionary<string, string> userNameMap)
        {
            return sales
                .GroupBy(s => s.UserId)
                .Select(g => new BaristaActivityData
                {
                    Name = userNameMap.ContainsKey(g.Key) ? userNameMap[g.Key] : "Unknown",
                    TransactionCount = g.Count(),
                    TotalSales = g.Sum(s => s.TotalAmount)
                })
                .OrderByDescending(x => x.TransactionCount)
                .ToList();
        }

        public class HourlyData
        {
            public int Hour { get; set; }
            public decimal Amount { get; set; }
        }

        public class TopProductData
        {
            public string ProductName { get; set; }
            public int Quantity { get; set; }
            public decimal Revenue { get; set; }
        }

        public class CategorySalesData
        {
            public string Label { get; set; }
            public decimal Value { get; set; }
        }

        public class BaristaActivityData
        {
            public string Name { get; set; }
            public int TransactionCount { get; set; }
            public decimal TotalSales { get; set; }
        }
    }
}
