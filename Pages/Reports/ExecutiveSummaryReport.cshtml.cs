using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Pages.Reports
{
    [Authorize(Roles = "Manager,Accountant,Admin,SuperAdmin")]
    public class ExecutiveSummaryReportModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public ExecutiveSummaryReportModel(ApplicationDbContext context)
        {
            _context = context;
        }

        // Period Sales
        public decimal TodaysSales { get; set; }
        public decimal WeekSales { get; set; }
        public decimal MonthSales { get; set; }
        public decimal YearSales { get; set; }

        // Variance vs Previous Period
        public decimal TodayVariance { get; set; }
        public decimal WeekVariance { get; set; }
        public decimal MonthVariance { get; set; }
        public decimal YearVariance { get; set; }

        // Status Indicators
        public string TodayStatus { get; set; }
        public string WeekStatus { get; set; }
        public string MonthStatus { get; set; }
        public string YearStatus { get; set; }

        // Top Products & Categories
        public List<TopProductData> TopProducts { get; set; } = new();
        public List<TopCategoryData> TopCategories { get; set; } = new();

        // Trend Data
        public List<DailyTrendData> SalesTrendData { get; set; } = new();

        // Key Metrics
        public decimal MonthGrowthPercent { get; set; }
        public decimal AvgDailySalesThisMonth { get; set; }
        public int TransactionsTodayCount { get; set; }
        public decimal BudgetVariancePercent { get; set; }

        public async Task OnGetAsync()
        {
            var now = DateTime.UtcNow;
            var today = now.Date;

            // Get all sales data
            var allSales = await _context.Sales
                .Where(s => s.Status != "Voided")
                .Include(s => s.SaleDetails)
                .ThenInclude(sd => sd.Product)
                .ThenInclude(p => p.Category)
                .ToListAsync();

            // === PERIOD SALES ===
            TodaysSales = GetSalesForPeriod(allSales, today, today.AddDays(1));
            WeekSales = GetSalesForPeriod(allSales, today.AddDays(-6), today.AddDays(1));
            MonthSales = GetSalesForPeriod(allSales, new DateTime(today.Year, today.Month, 1), today.AddDays(1));
            YearSales = GetSalesForPeriod(allSales, new DateTime(today.Year, 1, 1), today.AddDays(1));

            // === VARIANCE CALCULATIONS ===
            var yesterdaySales = GetSalesForPeriod(allSales, today.AddDays(-1), today);
            TodayVariance = yesterdaySales > 0 ? ((TodaysSales - yesterdaySales) / yesterdaySales) * 100 : 0;

            var lastWeekSales = GetSalesForPeriod(allSales, today.AddDays(-13), today.AddDays(-6));
            WeekVariance = lastWeekSales > 0 ? ((WeekSales - lastWeekSales) / lastWeekSales) * 100 : 0;

            var lastMonthSales = GetSalesForPeriod(allSales, 
                new DateTime(today.Year, today.Month, 1).AddMonths(-1), 
                new DateTime(today.Year, today.Month, 1));
            MonthVariance = lastMonthSales > 0 ? ((MonthSales - lastMonthSales) / lastMonthSales) * 100 : 0;

            var lastYearSales = GetSalesForPeriod(allSales, 
                new DateTime(today.Year - 1, 1, 1), 
                new DateTime(today.Year, 1, 1));
            YearVariance = lastYearSales > 0 ? ((YearSales - lastYearSales) / lastYearSales) * 100 : 0;

            // === STATUS INDICATORS ===
            TodayStatus = DetermineStatus(TodayVariance);
            WeekStatus = DetermineStatus(WeekVariance);
            MonthStatus = DetermineStatus(MonthVariance);
            YearStatus = DetermineStatus(YearVariance);

            // === TOP PRODUCTS & CATEGORIES (THIS MONTH) ===
            TopProducts = CalculateTopProducts(allSales, today, 5);
            TopCategories = CalculateTopCategories(allSales, today, 5);

            // === SALES TREND (LAST 30 DAYS) ===
            SalesTrendData = CalculateSalesTrend(allSales, 30);

            // === KEY METRICS ===
            MonthGrowthPercent = lastMonthSales > 0 ? ((MonthSales - lastMonthSales) / lastMonthSales) * 100 : 0;

            var daysInMonth = DateTime.DaysInMonth(today.Year, today.Month);
            AvgDailySalesThisMonth = daysInMonth > 0 ? MonthSales / daysInMonth : 0;

            TransactionsTodayCount = allSales.Count(s => s.SaleDate.Date == today);

            // Budget Variance
            var currentBudget = await _context.Budgets
                .Where(b => b.StartDate <= DateOnly.FromDateTime(today) && b.EndDate >= DateOnly.FromDateTime(today))
                .FirstOrDefaultAsync();

            if (currentBudget != null && currentBudget.ProjectedSales > 0)
            {
                var variance = currentBudget.ActualSales - currentBudget.ProjectedSales;
                BudgetVariancePercent = (variance / currentBudget.ProjectedSales) * 100;
            }
        }

        private decimal GetSalesForPeriod(List<Sale> sales, DateTime startDate, DateTime endDate)
        {
            return sales
                .Where(s => s.SaleDate >= startDate && s.SaleDate < endDate)
                .Sum(s => s.TotalAmount);
        }

        private string DetermineStatus(decimal variance)
        {
            // On-Track: variance >= -10%
            // At-Risk: variance < -10% and >= -20%
            // Below-Target: variance < -20%
            if (variance >= -10)
                return "On-Track";
            else if (variance >= -20)
                return "At-Risk";
            else
                return "Below-Target";
        }

        private List<TopProductData> CalculateTopProducts(List<Sale> sales, DateTime monthStart, int topCount)
        {
            var monthEnd = monthStart.AddMonths(1);

            return sales
                .Where(s => s.SaleDate >= monthStart && s.SaleDate < monthEnd)
                .SelectMany(s => s.SaleDetails)
                .GroupBy(sd => sd.Product?.ProductName ?? "Unknown")
                .Select(g => new TopProductData
                {
                    Name = g.Key,
                    Quantity = g.Sum(sd => sd.Quantity),
                    Revenue = g.Sum(sd => sd.Subtotal)
                })
                .OrderByDescending(x => x.Revenue)
                .Take(topCount)
                .ToList();
        }

        private List<TopCategoryData> CalculateTopCategories(List<Sale> sales, DateTime monthStart, int topCount)
        {
            var monthEnd = monthStart.AddMonths(1);

            return sales
                .Where(s => s.SaleDate >= monthStart && s.SaleDate < monthEnd)
                .SelectMany(s => s.SaleDetails)
                .GroupBy(sd => sd.Product?.Category?.CategoryName ?? "Uncategorized")
                .Select(g => new TopCategoryData
                {
                    Name = g.Key,
                    Revenue = g.Sum(sd => sd.Subtotal)
                })
                .OrderByDescending(x => x.Revenue)
                .Take(topCount)
                .ToList();
        }

        private List<DailyTrendData> CalculateSalesTrend(List<Sale> sales, int days)
        {
            var result = new List<DailyTrendData>();
            var today = DateTime.UtcNow.Date;

            for (int i = days - 1; i >= 0; i--)
            {
                var date = today.AddDays(-i);
                var dailySales = sales
                    .Where(s => s.SaleDate.Date == date)
                    .Sum(s => s.TotalAmount);

                result.Add(new DailyTrendData
                {
                    Date = date.ToString("MMM dd"),
                    Amount = dailySales
                });
            }

            return result;
        }

        public class TopProductData
        {
            public string Name { get; set; }
            public int Quantity { get; set; }
            public decimal Revenue { get; set; }
        }

        public class TopCategoryData
        {
            public string Name { get; set; }
            public decimal Revenue { get; set; }
        }

        public class DailyTrendData
        {
            public string Date { get; set; }
            public decimal Amount { get; set; }
        }
    }
}
