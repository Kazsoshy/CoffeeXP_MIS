using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CoffeeXP_MIS.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace CoffeeXP_MIS.Pages.Reports
{
    [Authorize(Roles = "Accountant,Manager,Admin,SuperAdmin")]
    public class FinanceDepartmentReportModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public FinanceDepartmentReportModel(ApplicationDbContext context)
        {
            _context = context;
        }

        [BindProperty(SupportsGet = true)]
        public DateTime? StartDate { get; set; }

        [BindProperty(SupportsGet = true)]
        public DateTime? EndDate { get; set; }

        public decimal Revenue { get; set; }
        public decimal Cogs { get; set; }
        public decimal GrossProfit { get; set; }
        public decimal GrossMarginPercent { get; set; }
        public decimal TotalExpenses { get; set; }
        public decimal ActualCost { get; set; }
        public decimal NetProfit { get; set; }

        public decimal BudgetTargetSales { get; set; }
        public decimal BudgetTargetCost { get; set; }
        public decimal SalesBudgetUtilizationPercent { get; set; }
        public decimal CostBudgetUtilizationPercent { get; set; }

        public List<ExpenseCategoryBreakdownRow> ExpenseByCategory { get; set; } = new();

        public async Task OnGetAsync()
        {
            var (periodStart, periodEnd, today, defaultStart) = GetPeriod();

            var salesQuery = _context.Sales
                .Where(s => s.Status != "Voided" && s.SaleDate >= periodStart && s.SaleDate <= periodEnd);

            Revenue = await salesQuery.SumAsync(s => s.TotalAmount);

            var saleIds = await salesQuery.Select(s => s.SaleId).ToListAsync();
            Cogs = 0m;
            if (saleIds.Count > 0)
            {
                Cogs = await _context.SaleDetails
                    .Where(sd => saleIds.Contains(sd.SaleId))
                    .Join(_context.ProductIngredients, sd => sd.ProductId, pi => pi.ProductId, (sd, pi) => new { sd, pi })
                    .Join(_context.InventoryItems, x => x.pi.InventoryItemId, ii => ii.InventoryItemId, (x, ii) => new { x.sd, x.pi, ii })
                    .SumAsync(x => x.sd.Quantity * x.pi.QuantityRequired * x.ii.UnitCost);
            }

            GrossProfit = Revenue - Cogs;
            GrossMarginPercent = Revenue > 0 ? (GrossProfit / Revenue) * 100 : 0;

            var expensesQuery = _context.Expenses
                .Where(e => e.ExpenseDate >= periodStart && e.ExpenseDate <= periodEnd)
                .Include(e => e.ExpenseCategory);

            TotalExpenses = await expensesQuery.SumAsync(e => e.Amount);
            ActualCost = TotalExpenses + Cogs;
            NetProfit = GrossProfit - TotalExpenses;

            ExpenseByCategory = await expensesQuery
                .GroupBy(e => e.ExpenseCategory != null ? e.ExpenseCategory.Name : (string.IsNullOrWhiteSpace(e.Category) ? "Uncategorized" : e.Category))
                .Select(g => new ExpenseCategoryBreakdownRow
                {
                    CategoryName = g.Key,
                    Amount = g.Sum(x => x.Amount)
                })
                .OrderByDescending(x => x.Amount)
                .ToListAsync();

            var periodStartDateOnly = DateOnly.FromDateTime(periodStart);
            var periodEndDateOnly = DateOnly.FromDateTime(periodEnd);
            var overlappingBudgets = await _context.Budgets
                .Where(b => b.Status != "Archived" && b.StartDate <= periodEndDateOnly && b.EndDate >= periodStartDateOnly)
                .ToListAsync();

            BudgetTargetSales = overlappingBudgets.Sum(b => b.ProjectedSales);
            BudgetTargetCost = overlappingBudgets.Sum(b => b.ProjectedCost);
            SalesBudgetUtilizationPercent = BudgetTargetSales > 0 ? (Revenue / BudgetTargetSales) * 100 : 0;
            CostBudgetUtilizationPercent = BudgetTargetCost > 0 ? (ActualCost / BudgetTargetCost) * 100 : 0;

            if (!StartDate.HasValue) StartDate = defaultStart;
            if (!EndDate.HasValue) EndDate = today;
        }

        public async Task<IActionResult> OnGetExportCsvAsync(DateTime? startDate, DateTime? endDate)
        {
            StartDate = startDate;
            EndDate = endDate;
            await OnGetAsync();

            var csv = new StringBuilder();
            csv.AppendLine("Finance Department Report");
            csv.AppendLine($"Period,{StartDate:yyyy-MM-dd},{EndDate:yyyy-MM-dd}");
            csv.AppendLine("Metric,Value");
            csv.AppendLine($"Revenue,{Revenue:F2}");
            csv.AppendLine($"COGS,{Cogs:F2}");
            csv.AppendLine($"Gross Profit,{GrossProfit:F2}");
            csv.AppendLine($"Gross Margin Percent,{GrossMarginPercent:F2}");
            csv.AppendLine($"Total Expenses,{TotalExpenses:F2}");
            csv.AppendLine($"Actual Cost (Expenses + COGS),{ActualCost:F2}");
            csv.AppendLine($"Net Profit,{NetProfit:F2}");
            csv.AppendLine($"Sales Budget Utilization,{SalesBudgetUtilizationPercent:F2}");
            csv.AppendLine($"Cost Budget Utilization,{CostBudgetUtilizationPercent:F2}");
            csv.AppendLine();
            csv.AppendLine("Expense Category Breakdown");
            csv.AppendLine("Category,Amount");
            foreach (var c in ExpenseByCategory)
                csv.AppendLine($"{EscapeCsv(c.CategoryName)},{c.Amount:F2}");

            var bytes = Encoding.UTF8.GetBytes(csv.ToString());
            return File(bytes, "text/csv", $"finance-department-report-{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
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

        public class ExpenseCategoryBreakdownRow
        {
            public string CategoryName { get; set; } = string.Empty;
            public decimal Amount { get; set; }
        }
    }
}
