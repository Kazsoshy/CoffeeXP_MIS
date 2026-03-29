using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;
using System.Globalization;

namespace CoffeeXP_MIS.Pages.Barista;

[Authorize(Roles = "Barista")]
public class MyPerformanceModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public MyPerformanceModel(ApplicationDbContext context)
    {
        _context = context;
    }

    public decimal TotalSales { get; set; }
    public int TransactionCount { get; set; }
    public IList<SaleSummary> RecentSales { get; set; } = new List<SaleSummary>();
    
    public string TimePeriod { get; set; } = "monthly";
    public List<string> ChartLabels { get; set; } = new();
    public List<decimal> ChartData { get; set; } = new();
    
    public int CurrentPage { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int TotalPages { get; set; }
    public bool HasPreviousPage { get; set; }
    public bool HasNextPage { get; set; }

    public class SaleSummary
    {
        public int SaleId { get; set; }
        public DateTime SaleDate { get; set; }
        public decimal TotalAmount { get; set; }
    }

    public async Task OnGetAsync(string? timePeriod = "monthly", int? pageIndex = 1)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return;

        TimePeriod = timePeriod ?? "monthly";
        CurrentPage = pageIndex ?? 1;

        var allSales = await _context.Sales
            .Where(s => s.UserId == userId && s.Status != "Voided")
            .OrderByDescending(s => s.SaleDate)
            .ToListAsync();

        TotalSales = allSales.Sum(s => s.TotalAmount);
        TransactionCount = allSales.Count;

        // Calculate paginated recent sales
        TotalPages = (int)Math.Ceiling((double)allSales.Count / PageSize);
        CurrentPage = Math.Max(1, Math.Min(CurrentPage, TotalPages));
        HasPreviousPage = CurrentPage > 1;
        HasNextPage = CurrentPage < TotalPages;

        RecentSales = allSales
            .Skip((CurrentPage - 1) * PageSize)
            .Take(PageSize)
            .Select(s => new SaleSummary
            {
                SaleId = s.SaleId,
                SaleDate = s.SaleDate,
                TotalAmount = s.TotalAmount
            })
            .ToList();

        // Generate chart data based on time period
        GenerateChartData(allSales, TimePeriod);
    }

    private void GenerateChartData(List<Sale> sales, string timePeriod)
    {
        ChartLabels.Clear();
        ChartData.Clear();

        switch (timePeriod)
        {
            case "daily":
                GenerateDailyChart(sales);
                break;
            case "weekly":
                GenerateWeeklyChart(sales);
                break;
            case "monthly":
            default:
                GenerateMonthlyChart(sales);
                break;
        }
    }

    private void GenerateDailyChart(List<Sale> sales)
    {
        var now = DateTime.UtcNow;
        var thirtyDaysAgo = now.AddDays(-30);
        
        var groupedByDay = sales
            .Where(s => s.SaleDate >= thirtyDaysAgo)
            .GroupBy(s => s.SaleDate.Date)
            .OrderBy(g => g.Key)
            .ToList();

        var currentDate = thirtyDaysAgo.Date;
        while (currentDate <= now.Date)
        {
            ChartLabels.Add(currentDate.ToString("MMM dd", CultureInfo.InvariantCulture));
            var dayTotal = groupedByDay.FirstOrDefault(g => g.Key == currentDate)?.Sum(s => s.TotalAmount) ?? 0;
            ChartData.Add(dayTotal);
            currentDate = currentDate.AddDays(1);
        }
    }

    private void GenerateWeeklyChart(List<Sale> sales)
    {
        var now = DateTime.UtcNow;
        var twelveWeeksAgo = now.AddDays(-84);

        var groupedByWeek = sales
            .Where(s => s.SaleDate >= twelveWeeksAgo)
            .GroupBy(s =>
            {
                var day = (int)s.SaleDate.DayOfWeek;
                return s.SaleDate.AddDays(-(day == 0 ? 6 : day - 1)).Date;
            })
            .OrderBy(g => g.Key)
            .ToList();

        var currentWeekStart = twelveWeeksAgo.AddDays(-(int)twelveWeeksAgo.DayOfWeek == 0 ? 6 : (int)twelveWeeksAgo.DayOfWeek - 1).Date;
        var weekIndex = 0;
        
        while (currentWeekStart <= now.Date)
        {
            var weekEnd = currentWeekStart.AddDays(6);
            ChartLabels.Add($"W{weekIndex + 1} ({currentWeekStart:MMM dd})");
            var weekTotal = groupedByWeek.FirstOrDefault(g => g.Key == currentWeekStart)?.Sum(s => s.TotalAmount) ?? 0;
            ChartData.Add(weekTotal);
            
            currentWeekStart = currentWeekStart.AddDays(7);
            weekIndex++;
        }
    }

    private void GenerateMonthlyChart(List<Sale> sales)
    {
        var now = DateTime.UtcNow;
        var twelveMonthsAgo = now.AddMonths(-11);

        var groupedByMonth = sales
            .Where(s => s.SaleDate >= twelveMonthsAgo)
            .GroupBy(s => new { s.SaleDate.Year, s.SaleDate.Month })
            .OrderBy(g => g.Key.Year)
            .ThenBy(g => g.Key.Month)
            .ToList();

        var currentDate = new DateTime(twelveMonthsAgo.Year, twelveMonthsAgo.Month, 1);
        
        while (currentDate <= now)
        {
            ChartLabels.Add(currentDate.ToString("MMM yyyy", CultureInfo.InvariantCulture));
            var monthTotal = groupedByMonth.FirstOrDefault(g => g.Key.Year == currentDate.Year && g.Key.Month == currentDate.Month)?
                .Sum(s => s.TotalAmount) ?? 0;
            ChartData.Add(monthTotal);
            
            currentDate = currentDate.AddMonths(1);
        }
    }
}
