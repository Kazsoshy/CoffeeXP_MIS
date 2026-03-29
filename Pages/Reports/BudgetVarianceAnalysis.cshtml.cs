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
    [Authorize(Roles = "Accountant,Manager,Admin,SuperAdmin")]
    public class BudgetVarianceAnalysisModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public BudgetVarianceAnalysisModel(ApplicationDbContext context)
        {
            _context = context;
        }

        // Summary Properties
        public decimal TotalBudgetedSales { get; set; }
        public decimal TotalActualSales { get; set; }
        public decimal TotalVarianceAmount { get; set; }
        public decimal TotalVariancePercent { get; set; }
        public int BudgetCount { get; set; }

        // Detailed Data
        public List<BudgetVarianceData> BudgetVariances { get; set; } = new();

        public async Task OnGetAsync()
        {
            // Get all budgets
            var budgets = await _context.Budgets
                .OrderByDescending(b => b.EndDate)
                .ToListAsync();

            BudgetCount = budgets.Count;

            // Calculate variance for each budget
            foreach (var budget in budgets)
            {
                var budgetedAmount = budget.ProjectedSales;
                var actualAmount = budget.ActualSales;
                var varianceAmount = actualAmount - budgetedAmount;
                var variancePercent = budgetedAmount > 0 ? (varianceAmount / budgetedAmount) * 100 : 0;

                BudgetVariances.Add(new BudgetVarianceData
                {
                    BudgetId = budget.BudgetId,
                    PeriodLabel = $"{budget.StartDate:MMM yyyy} - {budget.EndDate:MMM yyyy}",
                    StartDate = budget.StartDate,
                    EndDate = budget.EndDate,
                    BudgetedAmount = budgetedAmount,
                    ActualAmount = actualAmount,
                    VarianceAmount = varianceAmount,
                    VariancePercent = (decimal)variancePercent,
                    Status = budget.Status ?? string.Empty
                });

                TotalBudgetedSales += budgetedAmount;
                TotalActualSales += actualAmount;
            }

            // Calculate totals
            TotalVarianceAmount = TotalActualSales - TotalBudgetedSales;
            TotalVariancePercent = TotalBudgetedSales > 0 ? (TotalVarianceAmount / TotalBudgetedSales) * 100 : 0;
        }

        public class BudgetVarianceData
        {
            public int BudgetId { get; set; }
            public string PeriodLabel { get; set; }
            public DateOnly StartDate { get; set; }
            public DateOnly EndDate { get; set; }
            public decimal BudgetedAmount { get; set; }
            public decimal ActualAmount { get; set; }
            public decimal VarianceAmount { get; set; }
            public decimal VariancePercent { get; set; }
            public string Status { get; set; } = string.Empty;
        }
    }
}
